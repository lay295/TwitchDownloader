using System.Text.Json;

namespace TwitchDownloaderCore.Tests.ToolTests
{
    public class VideoRequestTests
    {
        private const long VodId = 2893298667;
        private const string Thumbnail = "https://example.com/thumb.jpg";

        [Fact]
        public async Task UsesOriginalThumbnailsWhenTwitchReturnsVideo()
        {
            using var handler = new TwitchHandler(
                ("thumbnailURLs(height:180,width:320)", """{"data":{"video":{"title":"Public VOD","thumbnailURLs":["https://example.com/thumb.jpg"]}}}"""));
            using var client = new HttpClient(handler);

            var response = await TwitchHelper.GetVideoInfo(VodId, client);

            Assert.Equal(Thumbnail, Assert.Single(response.data.video.thumbnailURLs));
            Assert.Equal(0, handler.RemainingResponses);
        }

        [Theory]
        [InlineData("""{"data":{"video":{"title":"Public VOD","previewThumbnailURL":"https://example.com/thumb.jpg"}}}""", Thumbnail)]
        [InlineData("""{"data":{"video":{"title":"Public VOD","previewThumbnailURL":null}}}""", null)]
        [InlineData("""{"data":{"video":{"title":"Public VOD"}}}""", null)]
        public async Task UsesPreviewQueryWhenTwitchReturnsEmptyData(string fallbackResponse, string? expectedThumbnail)
        {
            using var handler = new TwitchHandler(
                ("thumbnailURLs(height:180,width:320)", """{"data":{}}"""),
                ("previewThumbnailURL(width:320,height:180)", fallbackResponse));
            using var client = new HttpClient(handler);

            var response = await TwitchHelper.GetVideoInfo(VodId, client);

            Assert.Equal("Public VOD", response.data.video.title);
            Assert.Equal(expectedThumbnail, response.data.video.thumbnailURLs.FirstOrDefault());
            Assert.Equal(0, handler.RemainingResponses);
        }

        [Fact]
        public async Task LeavesVideoUnavailableWhenNeitherQueryFindsIt()
        {
            using var handler = new TwitchHandler(
                ("thumbnailURLs(height:180,width:320)", """{"data":{}}"""),
                ("previewThumbnailURL(width:320,height:180)", """{"data":{"video":null}}"""));
            using var client = new HttpClient(handler);

            var response = await TwitchHelper.GetVideoInfo(VodId, client);

            Assert.Null(response.data.video);
            Assert.Equal(0, handler.RemainingResponses);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task UsesVodOnlyTokenQueryWhenTwitchReturnsEmptyData(bool useFallback)
        {
            const string tokenResponse = """{"data":{"videoPlaybackAccessToken":{"value":"token-value","signature":"token-signature"}}}""";
            using var handler = new TwitchHandler(useFallback
                ? [("@include(if: $isVod)", """{"data":{}}"""), ("($vodID: ID!, $playerType: String!)", tokenResponse)]
                : [("@include(if: $isVod)", tokenResponse)])
            {
                ExpectedAuthorization = "OAuth test-token"
            };
            using var client = new HttpClient(handler);

            var response = await TwitchHelper.GetVideoToken(VodId, "test-token", client);

            Assert.Equal("token-value", response.data.videoPlaybackAccessToken.value);
            Assert.Equal("token-signature", response.data.videoPlaybackAccessToken.signature);
            Assert.Equal(0, handler.RemainingResponses);
        }

        private sealed class TwitchHandler(params (string Field, string Response)[] responses) : HttpMessageHandler
        {
            private readonly Queue<(string Field, string Response)> _responses = new(responses);

            public int RemainingResponses => _responses.Count;
            public string? ExpectedAuthorization { get; init; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var (field, response) = _responses.Dequeue();
                var body = await request.Content!.ReadAsStringAsync(cancellationToken);
                using var payload = JsonDocument.Parse(body);
                Assert.Contains(VodId.ToString(), body);
                Assert.Contains(field, payload.RootElement.GetProperty("query").GetString());
                Assert.Equal(ExpectedAuthorization, request.Headers.Authorization?.ToString());
                return new HttpResponseMessage { Content = new StringContent(response) };
            }
        }
    }
}
