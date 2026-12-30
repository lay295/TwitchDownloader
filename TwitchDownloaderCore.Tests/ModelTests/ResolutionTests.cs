using TwitchDownloaderCore.Models;

namespace TwitchDownloaderCore.Tests.ModelTests
{
    public class ResolutionTests
    {
        [Theory]
        [InlineData(100, 200, "100x200")]
        [InlineData(100, 200, "\t 100x200 \t")]
        [InlineData(0, 0, "0x0")]
        [InlineData(99999999, 99999999, "99999999x99999999")]
        [InlineData(0, 1080, "1080")]
        [InlineData(0, 1080, "1080p")]
        [InlineData(0, 1080, "1080i")]
        [InlineData(0, 1080, "\t 1080 \t")]
        [InlineData(0, 1080, "\t 1080p \t")]
        [InlineData(0, 1080, "\t 1080i \t")]
        [InlineData(0, 0, "0")]
        public void CorrectlyParsesResolution(uint width, uint height, string resolutionString)
        {
            var expected = new Resolution(width, height);

            var actual = Resolution.Parse(resolutionString);

            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData("429496729500x1")]
        [InlineData("1x429496729500")]
        [InlineData("42949672950000")]
        [InlineData("42949672x")]
        [InlineData("-1x-1")]
        [InlineData("-1")]
        [InlineData("-1p")]
        [InlineData("-1i")]
        [InlineData("")]
        public void ThrowsFormatExceptionForBadResolutionString(string resolutionString)
        {
            Assert.Throws<FormatException>(() => Resolution.Parse(resolutionString));
        }
    }
}