using System.Text;
using TwitchDownloaderCore.Extensions;
using TwitchDownloaderCore.Models;

namespace TwitchDownloaderCore.Tests.ExtensionTests
{
    public static class M3U8AuthorizationRestrictedStreamsTests
    {
        private const string BASE_PATH = "https://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890";

        private const string UNAVAILABLE_MEDIA_JSON =
            "[{\"STABLE-VARIANT-ID\":\"1440p60\",\"IVS_NAME\":\"1440p60\",\"BANDWIDTH\":9046030,\"CODECS\":\"hev1.1.6.L150.90.0.0.0.0.0,mp4a.40.2\",\"RESOLUTION\":\"2560x1440\",\"FILTER_REASONS\":[],\"AUTHORIZATION_REASONS\":[\"AUTHZ_NOT_LOGGED_IN\"],\"FRAME-RATE\":60,\"IVS-VARIANT-SOURCE\":\"source\"}," +
            "{\"STABLE-VARIANT-ID\":\"1080p60-av1\",\"IVS_NAME\":\"1080p60\",\"BANDWIDTH\":5000000,\"CODECS\":\"av01.0.09M.08,mp4a.40.2\",\"RESOLUTION\":\"1920x1080\",\"FILTER_REASONS\":[\"FILTER_CODEC\"],\"AUTHORIZATION_REASONS\":[],\"FRAME-RATE\":60,\"IVS-VARIANT-SOURCE\":\"transcode\"}]";

        private static string BuildPlaylist(bool includeSourceStream)
        {
            var unavailableMedia = Convert.ToBase64String(Encoding.UTF8.GetBytes(UNAVAILABLE_MEDIA_JSON));

            var sb = new StringBuilder();
            sb.AppendLine("#EXTM3U");
            sb.AppendLine($"#EXT-X-SESSION-DATA:DATA-ID=\"com.amazon.ivs.unavailable-media\",VALUE=\"{unavailableMedia}\"");

            if (includeSourceStream)
            {
                sb.AppendLine("#EXT-X-STREAM-INF:BANDWIDTH=9046030,CODECS=\"hev1.1.6.L150.90.0.0.0.0.0,mp4a.40.2\",RESOLUTION=2560x1440,FRAME-RATE=60.000,STABLE-VARIANT-ID=\"1440p60\",IVS-NAME=\"1440p60\",IVS-VARIANT-SOURCE=\"source\"");
                sb.AppendLine($"{BASE_PATH}/1440p60/index-dvr.m3u8");
            }

            sb.AppendLine("#EXT-X-STREAM-INF:BANDWIDTH=7710342,CODECS=\"avc1.4D402A,mp4a.40.2\",RESOLUTION=1920x1080,FRAME-RATE=60.000,STABLE-VARIANT-ID=\"1080p60\",IVS-NAME=\"1080p60\",IVS-VARIANT-SOURCE=\"transcode\"");
            sb.AppendLine($"{BASE_PATH}/1080p60/index-dvr.m3u8");
            sb.AppendLine("#EXT-X-STREAM-INF:BANDWIDTH=3250315,CODECS=\"avc1.4D4020,mp4a.40.2\",RESOLUTION=1280x720,FRAME-RATE=60.000,STABLE-VARIANT-ID=\"720p60\",IVS-NAME=\"720p60\",IVS-VARIANT-SOURCE=\"transcode\"");
            sb.AppendLine($"{BASE_PATH}/720p60/index-dvr.m3u8");

            return sb.ToString();
        }

        [Fact]
        public static void ReturnsStreamsWithAuthorizationReasons_WhenNotAuthorized()
        {
            var m3u8 = M3U8.Parse(BuildPlaylist(false));

            var restricted = m3u8.GetAuthorizationRestrictedStreams();

            var (path, reasons) = Assert.Single(restricted);
            Assert.Equal($"{BASE_PATH}/1440p60/index-dvr.m3u8", path);
            Assert.Equal(["AUTHZ_NOT_LOGGED_IN"], reasons);
        }

        [Fact]
        public static void RestrictedStreamPath_MatchesQualityFromUnavailableMedia()
        {
            var m3u8 = M3U8.Parse(BuildPlaylist(false));

            var restricted = m3u8.GetAuthorizationRestrictedStreams();
            var source = VideoQualities.FromM3U8(m3u8).GetQuality("Source");

            Assert.NotNull(source);
            Assert.Equal("1440p60", source.Name);
            Assert.True(restricted.ContainsKey(source.Item.Path));
        }

        [Fact]
        public static void ReturnsEmpty_WhenRestrictedStreamIsAvailable()
        {
            var m3u8 = M3U8.Parse(BuildPlaylist(true));

            var restricted = m3u8.GetAuthorizationRestrictedStreams();

            Assert.Empty(restricted);
        }

        [Fact]
        public static void ReturnsEmpty_WhenNoUnavailableMedia()
        {
            var m3u8 = new M3U8(new M3U8.Metadata(), [
                new M3U8.Stream(
                    new M3U8.Stream.ExtStreamInfo(0, 1, ["avc1.4D401F", "mp4a.40.2"], (1920, 1080), 60, "1080p60", "1080p60", [], "source"),
                    $"{BASE_PATH}/1080p60/index-dvr.m3u8"),
            ]);

            var restricted = m3u8.GetAuthorizationRestrictedStreams();

            Assert.Empty(restricted);
        }

        [Fact]
        public static void WithUnavailableMedia_StillAddsAllUnavailableStreams()
        {
            var m3u8 = M3U8.Parse(BuildPlaylist(false));

            var withUnavailable = m3u8.WithUnavailableMedia();

            Assert.Equal(4, withUnavailable.Streams.Length);
            Assert.Contains(withUnavailable.Streams, x => x.StreamInfo.StableVariantId == "1440p60");
            Assert.Contains(withUnavailable.Streams, x => x.StreamInfo.StableVariantId == "1080p60-av1");
        }
    }
}
