using System.Collections.Concurrent;
using System.Net;
using System.Runtime.CompilerServices;
using TwitchDownloaderCore.Interfaces;
using TwitchDownloaderCore.Models;
using TwitchDownloaderCore.Tools;

namespace TwitchDownloaderCore.Tests.ToolTests
{
    public sealed class VideoDownloadThreadTests : IDisposable
    {
        private const int HEADER_SIZE = 1218;
        private const int PART_COUNT = 5;

        private readonly string _cacheFolder = Directory.CreateTempSubdirectory("TwitchDownloaderCoreTests_").FullName;

        public void Dispose()
        {
            Directory.Delete(_cacheFolder, true);
        }

        [Fact]
        public async Task RetriesPartWhenWritingThePartFileFails()
        {
            var state = CreateState();
            var lockedPart = Path.Combine(_cacheFolder, "2.mp4");
            var partLock = new FileStream(lockedPart, FileMode.Create, FileAccess.Write, FileShare.None);
            var handler = new FakeHandler((part, attempt) =>
            {
                // Release the file once the first attempt has failed to open it
                if (part == 2 && attempt == 2)
                    partLock.Dispose();

                return FakeHandler.Ok(part);
            });

            try
            {
                await RunThread(state, handler, TestContext.Current.CancellationToken);
            }
            finally
            {
                await partLock.DisposeAsync();
            }

            Assert.Equal(2, handler.Attempts(2));
            AssertAllPartsComplete(state);
        }

        [Fact]
        public async Task RetriesPartWhenItsDownloadIsCanceledByTheTimeout()
        {
            var state = CreateState();
            var handler = new FakeHandler((part, attempt) => part == 1 && attempt == 1
                ? FakeHandler.Ok(part, new OperationCanceledException()) // As if DownloadFileAsync's timer fired during the body
                : FakeHandler.Ok(part));

            await RunThread(state, handler, TestContext.Current.CancellationToken);

            Assert.Equal(2, handler.Attempts(1));
            AssertAllPartsComplete(state);
        }

        [Fact]
        public async Task GivesUpOnPartAfterMaxAttemptsAndKeepsDownloading()
        {
            var state = CreateState();
            var handler = new FakeHandler((part, _) => part == 0
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : FakeHandler.Ok(part));

            await RunThread(state, handler, TestContext.Current.CancellationToken);

            Assert.Equal(5, handler.Attempts(0));
            Assert.False(state.IsPartComplete("0.mp4", _cacheFolder));
            for (var i = 1; i < PART_COUNT; i++)
            {
                Assert.True(state.IsPartComplete($"{i}.mp4", _cacheFolder));
            }
        }

        [Fact]
        public async Task StopsWhenCanceled()
        {
            var state = CreateState();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var handler = new FakeHandler((part, _) =>
            {
                cts.Cancel();
                return FakeHandler.Ok(part);
            });

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunThread(state, handler, cts.Token));
        }

        [Fact]
        public void HeaderOnlyFileOfUnfinishedPartIsNotComplete()
        {
            var state = CreateState();
            File.WriteAllBytes(Path.Combine(_cacheFolder, "3.mp4"), new byte[HEADER_SIZE]);

            // The part never finished, so its expected size is unknown and the file only holds the header
            Assert.False(state.IsPartComplete("3.mp4", _cacheFolder));
        }

        [Fact]
        public void FinishedPartIsCompleteOnlyWithExpectedSize()
        {
            var state = CreateState();
            var partState = state.PartStates["3.mp4"];
            partState.ExpectedFileSize = 1000;
            partState.Completed = true;
            var partFile = Path.Combine(_cacheFolder, "3.mp4");

            File.WriteAllBytes(partFile, new byte[HEADER_SIZE + 1000]);
            Assert.True(state.IsPartComplete("3.mp4", _cacheFolder));

            File.WriteAllBytes(partFile, new byte[HEADER_SIZE + 500]);
            Assert.False(state.IsPartComplete("3.mp4", _cacheFolder));

            File.Delete(partFile);
            Assert.False(state.IsPartComplete("3.mp4", _cacheFolder));
        }

        private VideoDownloadState CreateState()
        {
            var headerFile = Path.Combine(_cacheFolder, "init-0.mp4");
            File.WriteAllBytes(headerFile, new byte[HEADER_SIZE]);

            var streams = Enumerable.Range(0, PART_COUNT)
                .Select(i => new M3U8.Stream(new M3U8.Stream.ExtPartInfo(10, false), default, default, $"{i}.mp4"))
                .ToArray();

            return new VideoDownloadState(["chunked"], streams, Range.All, new Uri("https://example.invalid/chunked/"), headerFile, DateTimeOffset.UtcNow.AddDays(-7));
        }

        private async Task RunThread(VideoDownloadState state, FakeHandler handler, CancellationToken cancellationToken = default)
        {
            using var httpClient = new HttpClient(handler);
            var thread = new VideoDownloadThread(state, httpClient, _cacheFolder, -1, new NullLogger(), cancellationToken);
            await thread.ThreadTask;
        }

        private void AssertAllPartsComplete(VideoDownloadState state)
        {
            for (var i = 0; i < PART_COUNT; i++)
            {
                Assert.True(state.IsPartComplete($"{i}.mp4", _cacheFolder), $"{i}.mp4 is not complete");
            }
        }

        private sealed class FakeHandler(Func<int, int, HttpResponseMessage> respond) : HttpMessageHandler
        {
            private readonly ConcurrentDictionary<int, int> _attempts = new();

            public int Attempts(int part) => _attempts.GetValueOrDefault(part);

            public static int BodySize(int part) => 1000 + part;

            public static HttpResponseMessage Ok(int part, Exception? bodyException = null)
            {
                var body = new byte[BodySize(part)];
                HttpContent content = bodyException is null
                    ? new ByteArrayContent(body)
                    : new StreamContent(new ThrowingStream(bodyException));
                content.Headers.ContentLength = body.Length;
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var part = int.Parse(Path.GetFileNameWithoutExtension(request.RequestUri!.AbsolutePath));
                var attempt = _attempts.AddOrUpdate(part, 1, (_, count) => count + 1);
                var response = respond(part, attempt);
                response.RequestMessage = request;
                return Task.FromResult(response);
            }
        }

        private sealed class ThrowingStream(Exception exception) : Stream
        {
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => 0; set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) => throw exception;
            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => throw exception;
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        private sealed class NullLogger : ITaskLogger
        {
            public void LogVerbose(string logMessage) { }
            public void LogVerbose(DefaultInterpolatedStringHandler logMessage) => logMessage.ToStringAndClear();
            public void LogInfo(string logMessage) { }
            public void LogInfo(DefaultInterpolatedStringHandler logMessage) => logMessage.ToStringAndClear();
            public void LogWarning(string logMessage) { }
            public void LogWarning(DefaultInterpolatedStringHandler logMessage) => logMessage.ToStringAndClear();
            public void LogError(string logMessage) { }
            public void LogError(DefaultInterpolatedStringHandler logMessage) => logMessage.ToStringAndClear();
            public void LogFfmpeg(string logMessage) { }
        }
    }
}
