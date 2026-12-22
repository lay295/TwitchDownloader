using System.Text.Json;
using System.Text.RegularExpressions;
using TwitchDownloaderCore.Models;
using TwitchDownloaderCore.Tools;
using TwitchDownloaderCore.TwitchObjects.Api;

namespace TwitchDownloaderCore.Extensions
{
    public static partial class M3U8Extensions
    {
        public static void SortStreamsByQuality(this M3U8 m3u8)
        {
            var streams = m3u8.Streams;
            if (streams.Length == 0)
            {
                return;
            }

            if (m3u8.Streams.Any(x => x.IsPlaylist))
            {
                Array.Sort(m3u8.Streams, new M3U8StreamQualityComparer());
            }
        }

        [GeneratedRegex("""\d{3,4}p\d{2,3}""")]
        private static partial Regex ResolutionFramerateRegex { get; }

        [GeneratedRegex("""[\dp]-portrait/""")]
        private static partial Regex PortraitPathRegex { get; }

        /// <returns>
        /// A <see cref="string"/> representing the <paramref name="stream"/>'s <see cref="M3U8.Stream.ExtStreamInfo.Resolution"/>
        /// and <see cref="M3U8.Stream.ExtStreamInfo.Framerate"/> in the format of "{resolution}p{framerate}" or <see langword="null"/>
        /// </returns>
        public static string GetResolutionFramerateString(this M3U8.Stream stream, bool appendSource = true)
        {
            var streamInfo = stream.StreamInfo;
            if (stream.IsAudioOnly())
            {
                return streamInfo.IvsName;
            }

            if (ResolutionFramerateRegex.IsMatch(streamInfo.StableVariantId))
            {
                return streamInfo.StableVariantId;
            }

            if (streamInfo.Resolution == default || streamInfo.Framerate == 0)
            {
                var urlId = stream.Path.GetNthOccurrence('/', ^2);
                if (ResolutionFramerateRegex.IsMatch(urlId))
                {
                    return appendSource && stream.IsSource()
                        ? $"{urlId} (Source)"
                        : urlId.ToString();
                }
            }

            var frameHeight = streamInfo.Resolution.Height;

            if (streamInfo.Framerate == 0)
            {
                return appendSource && stream.IsSource()
                    ? $"{frameHeight}p (Source)"
                    : $"{frameHeight}p";
            }

            // Some M3U8 responses have framerate values up to 2fps more/less than the typical framerate.
            var frameRate = (uint)(Math.Round(streamInfo.Framerate / 10) * 10);

            return appendSource && stream.IsSource()
                ? $"{frameHeight}p{frameRate} (Source)"
                : $"{frameHeight}p{frameRate}";
        }

        public static bool IsSource(this M3U8.Stream stream)
            => stream.Path.Contains("/chunked/", StringComparison.OrdinalIgnoreCase) ||
               stream.StreamInfo.IvsVariantSource.Contains("source", StringComparison.OrdinalIgnoreCase);

        public static bool IsAudioOnly(this M3U8.Stream stream)
            => stream.Path.Contains("/audio_only/", StringComparison.OrdinalIgnoreCase) ||
               stream.StreamInfo.StableVariantId.Contains("audio", StringComparison.OrdinalIgnoreCase) ||
               stream.StreamInfo.IvsName.Contains("audio", StringComparison.OrdinalIgnoreCase);

        public static VideoOrientation Orientation(this M3U8.Stream stream)
        {
            if (stream.IsAudioOnly())
                return VideoOrientation.None;

            if (stream.StreamInfo.IvsGroups.Contains("landscape", StringComparer.OrdinalIgnoreCase))
                return VideoOrientation.Landscape;

            if (stream.StreamInfo.IvsGroups.Contains("portrait", StringComparer.OrdinalIgnoreCase)
                || PortraitPathRegex.IsMatch(stream.Path)
                || stream.StreamInfo.StableVariantId.Contains("-portrait", StringComparison.OrdinalIgnoreCase))
                return VideoOrientation.Portrait;

            return stream.StreamInfo.StableVariantId.Length > 0
                ? VideoOrientation.Landscape
                : VideoOrientation.None;
        }

        public static M3U8 WithUnavailableMedia(this M3U8 m3u8)
        {
            if (m3u8.Streams.Length is 0)
            {
                return m3u8;
            }

            const string UNAVAILABLE_MEDIA_KEY = "com.amazon.ivs.unavailable-media";
            if (!m3u8.FileMetadata.SessionData.TryGetValue(UNAVAILABLE_MEDIA_KEY, out var unavailableMediaBase64))
            {
                return m3u8;
            }

            var unavailableMedia = JsonSerializer.Deserialize<UnavailableMedia[]>(Convert.FromBase64String(unavailableMediaBase64));
            if (unavailableMedia is not { Length: > 0 })
            {
                return m3u8;
            }

            var isPortraitOnlyVod =
                m3u8.Streams
                    .Where(x => x.Orientation() is not VideoOrientation.None)
                    .All(x => x.Orientation() is VideoOrientation.Portrait)
                && unavailableMedia
                    .Where(x => Resolution.TryParse(x.Resolution, out _))
                    .All(x => x.StableVariantId.Contains("-portrait", StringComparison.OrdinalIgnoreCase));

            // Get the highest resolution, filtering out portrait streams for non-portrait VODs
            var sourceMedia = unavailableMedia
                .Index()
                .Where(x => string.Equals(x.Item.VariantSource, "source", StringComparison.OrdinalIgnoreCase))
                .WhereOnlyIf(x => !x.Item.StableVariantId.Contains("-portrait", StringComparison.OrdinalIgnoreCase), !isPortraitOnlyVod)
                .Select(x => (x.Index, Resolution.TryParse(x.Item.Resolution, out var res) ? res : default))
                .Cast<(int Index, Resolution Resolution)?>() // Nullable tuple so .MaxBy() doesn't throw
                .MaxBy(x => x!.Value.Resolution.Pixels)
                .GetValueOrDefault((-1, default));

            // Build unavailable m3u8 streams
            var pathFormat = m3u8.Streams.First().Path.ReplaceNthOccurrence('/', ^2, "{0}");
            var unavailableStreams = unavailableMedia
                .Index()
                .Select(x =>
                {
                    var media = x.Item;
                    var isSource = x.Index == sourceMedia.Index;
                    var resolution = Resolution.TryParse(media.Resolution, out var resolution1) ? resolution1 : default;

                    var streamInfo = new M3U8.Stream.ExtStreamInfo(0, media.Bandwidth, media.Codecs.Split(','), resolution, media.FrameRate, media.StableVariantId, media.IvsName, media.IvsGroups, media.VariantSource);
                    var useChunkedPathId = isSource && (media.AuthorizationReasons?.Contains("AUTHZ_NOT_LOGGED_IN") ?? false);
                    var path = string.Format(pathFormat, useChunkedPathId ? "chunked" : media.StableVariantId); // Usher v2 doesn't return GROUP-ID. Assume the highest resolution uses /chunked/
                    return new M3U8.Stream(streamInfo, path);
                });

            var allStreams = unavailableStreams
                .Where(x => m3u8.Streams.All(y => x.Path != y.Path))
                .Concat(m3u8.Streams);

            var newM3u8 = m3u8 with { Streams = allStreams.ToArray() };
            newM3u8.SortStreamsByQuality();
            return newM3u8;
        }
    }
}