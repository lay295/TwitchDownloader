using System.Runtime.CompilerServices;

namespace TwitchDownloaderCore.Tests.ToolTests
{
    public class VideoCopyArgsTests
    {
        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "GetVideoCopyArgs")]
        private static extern List<string> GetVideoCopyArgs(VideoDownloader? @null, FileInfo outputFile, string concatListPath, string metadataPath, decimal startOffset,
            decimal endDuration, TimeSpan videoLength, bool disableAudioCopy);

        // FFmpeg drops everything after a '#' when resolving the parts against the concat list's directory
        [Theory]
        [InlineData("cache")]
        [InlineData("#cache")]
        [InlineData("my ##cache")]
        public void ConcatListIsRelativeToCacheDirectory(string folderName)
        {
            var cacheDir = Path.Combine(Path.GetTempPath(), folderName, "TwitchDownloader");
            var metadataPath = Path.Combine(cacheDir, "metadata.txt");
            var outputFile = new FileInfo(Path.Combine(cacheDir, "video.mp4"));

            var args = GetVideoCopyArgs(null, outputFile, Path.Combine(cacheDir, "concat.txt"), metadataPath, 0, 0, TimeSpan.FromSeconds(10), false);

            var concatInput = args.IndexOf("-i", args.IndexOf("concat"));
            Assert.Equal(["-i", "concat.txt", "-i", metadataPath], args.Skip(concatInput).Take(4));
            Assert.Equal(outputFile.FullName, args[^1]);
        }

        [Theory]
        [InlineData(0, 0, false, new[] { "-stats" }, "-c")]
        [InlineData(1.5, 0, false, new[] { "-ss", "1.5", "-stats" }, "-c")]
        [InlineData(0, 2, false, new[] { "-t", "10.25", "-stats" }, "-c")]
        [InlineData(1.5, 2, true, new[] { "-ss", "1.5", "-t", "10.25", "-stats" }, "-c:v")]
        public void AppliesTrimAndAudioCopyOptions(double startOffset, double endDuration, bool disableAudioCopy, string[] expectedStart, string expectedCodecArg)
        {
            var args = GetVideoCopyArgs(null, new FileInfo("video.mp4"), "concat.txt", "metadata.txt", (decimal)startOffset, (decimal)endDuration,
                TimeSpan.FromSeconds(10.25), disableAudioCopy);

            Assert.Equal(expectedStart, args.Take(expectedStart.Length));
            Assert.Equal([expectedCodecArg, "copy"], args.TakeLast(3).Take(2));
        }
    }
}
