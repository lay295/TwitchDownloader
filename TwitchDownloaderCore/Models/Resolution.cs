using System.Globalization;

namespace TwitchDownloaderCore.Models
{
    public readonly record struct Resolution(uint Width, uint Height)
    {
        public Resolution(uint height) : this(0, height) { }

        public bool HasWidth => Width > 0;

        public uint Pixels => Math.Max(1, Width) * Height;

        public override string ToString() => $"{Width}x{Height}";

        public static Resolution Parse(ReadOnlySpan<char> text)
        {
            if (TryParse(text, out var resolution))
                return resolution;

            throw new FormatException($"Unable to parse Resolution from {text}.");
        }

        public static bool TryParse(ReadOnlySpan<char> text, out Resolution resolution)
        {
            text = text.Trim();
            if (!text.IsEmpty)
            {
                // 1920x1080
                var separatorIndex = text.IndexOf('x');
                if (separatorIndex != -1
                    && uint.TryParse(text[..separatorIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var width)
                    && uint.TryParse(text[(separatorIndex + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var height))
                {
                    resolution = new Resolution(width, height);
                    return true;
                }

                // 1080p / 1080i / 1080
                if (uint.TryParse(text.TrimEnd("pi"), NumberStyles.Integer, CultureInfo.InvariantCulture, out height))
                {
                    resolution = new Resolution(height);
                    return true;
                }
            }

            resolution = default;
            return false;
        }

        public static implicit operator Resolution((uint width, uint height) tuple) => new(tuple.width, tuple.height);

        public static implicit operator Resolution(M3U8.Stream.ExtStreamInfo.StreamResolution sr) => new(sr.Width, sr.Height);

        public static implicit operator M3U8.Stream.ExtStreamInfo.StreamResolution(Resolution res) => new(res.Width, res.Height);
    }
}