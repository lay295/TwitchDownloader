using System.Net;

namespace TwitchDownloaderCore.Tools
{
    // Workaround for #1687: on Windows 11, gql.twitch.tv answers the first request on a fresh TLS
    // connection with HTTP 200 and {"data":{}} when the TLS hello offers TLS 1.2 and 1.3 without
    // ALPN (what .NET sends for HTTP/1.1). Reused sessions succeed, which made this look random;
    // Windows 10 (TLS 1.2 only) and Linux are unaffected.
    // Requesting HTTP/2 makes .NET send ALPN while still falling back to HTTP/1.1 if needed.
    // Done as a handler because explicit HttpRequestMessage objects ignore HttpClient.DefaultRequestVersion.
    internal sealed class PreferHttp2Handler : DelegatingHandler
    {
        public PreferHttp2Handler() : base(new SocketsHttpHandler()) { }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Version < HttpVersion.Version20)
            {
                request.Version = HttpVersion.Version20;
                request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
