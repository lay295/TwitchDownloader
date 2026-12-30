using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;
using TwitchDownloaderCore.Interfaces;
using TwitchDownloaderCore.Models;

namespace TwitchDownloaderCore.Tools
{
    public static class DownloadTools
    {
        private const long RETRY_NO_THROTTLE = int.MinValue - 1L;

        /// <summary>
        /// Downloads the requested <paramref name="url"/> to the <paramref name="destinationFile"/> without storing it in memory.
        /// </summary>
        /// <param name="httpClient">The <see cref="HttpClient"/> to perform the download operation.</param>
        /// <param name="url">The url of the file to download.</param>
        /// <param name="destinationFile">The path to the file where download will be saved.</param>
        /// <param name="headerFile">Path to a file whose contents will be written to the start of the destination file.</param>
        /// <param name="throttleKib">The maximum download speed in kibibytes per second, or -1 for no maximum.</param>
        /// <param name="logger">Logger.</param>
        /// <param name="cancellationTokenSource">A <see cref="CancellationTokenSource"/> containing a <see cref="CancellationToken"/> to cancel the operation.</param>
        /// <returns>The expected length of the downloaded file, or -1 if the content length header is not present.</returns>
        /// <remarks>The <paramref name="cancellationTokenSource"/> may be canceled by this method.</remarks>
        public static async Task<long> DownloadFileAsync(HttpClient httpClient, Uri url, string destinationFile, [AllowNull] string headerFile, int throttleKib, ITaskLogger logger, CancellationTokenSource cancellationTokenSource = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            // For some reason tryUnmute fails when we don't explicitly define Accept-Encoding
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("deflate"));
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));

            var result = await DownloadFileAsyncInternal(httpClient, request, destinationFile, headerFile, throttleKib, logger, cancellationTokenSource);
            if (result == RETRY_NO_THROTTLE)
            {
                // Retry without throttle if the download failed
                result = await DownloadFileAsyncInternal(httpClient, request, destinationFile, headerFile, -1, logger, cancellationTokenSource);
            }

            return result;
        }

        private static async Task<long> DownloadFileAsyncInternal(HttpClient httpClient, HttpRequestMessage request, string destinationFile, [AllowNull] string headerFile, int throttleKib, ITaskLogger logger, CancellationTokenSource cancellationTokenSource = null)
        {
            var cancellationToken = cancellationTokenSource?.Token ?? CancellationToken.None;

            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var fileMode = FileMode.Create;
            var headerLength = 0L;
            if (!string.IsNullOrWhiteSpace(headerFile))
            {
                headerLength = new FileInfo(headerFile).Length;
                await using var headerFs = new FileStream(headerFile, FileMode.Open, FileAccess.Read, FileShare.Read);
                await using var destinationFs = new FileStream(destinationFile, FileMode.Create, FileAccess.Write, FileShare.Read);
                await headerFs.CopyToAsync(destinationFs, cancellationToken);
                fileMode = FileMode.Append;
            }

            // Why are we setting a CTS CancelAfter timer? See lay295#265
            const int SIXTY_SECONDS = 60;
            if (throttleKib <= 0 || !response.Content.Headers.ContentLength.HasValue)
            {
                cancellationTokenSource?.CancelAfter(TimeSpan.FromSeconds(SIXTY_SECONDS));
            }
            else
            {
                const double ONE_KIBIBYTE = 1024d;
                cancellationTokenSource?.CancelAfter(TimeSpan.FromSeconds(Math.Max(
                    SIXTY_SECONDS,
                    response.Content.Headers.ContentLength.Value / ONE_KIBIBYTE / throttleKib * 8 // Allow up to 8x the shortest download time given the thread bandwidth
                )));
            }

            switch (throttleKib)
            {
                case > 0:
                {
                    try
                    {
                        await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                        await using var throttledStream = new ThrottledStream(contentStream, throttleKib);
                        await using var fs = new FileStream(destinationFile, fileMode, FileAccess.Write, FileShare.Read);
                        await throttledStream.CopyToAsync(fs, cancellationToken).ConfigureAwait(false);
                    }
                    catch (IOException ex) when (ex.Message.Contains("EOF"))
                    {
                        // If we get an exception for EOF, it may be related to the throttler. Try again without it.
                        logger.LogVerbose($"Unexpected EOF, retrying without bandwidth throttle. Message: {ex.Message}");
                        await Task.Delay(2_000, cancellationToken);
                        return RETRY_NO_THROTTLE;
                    }
                    break;
                }
                default:
                {
                    await using var fs = new FileStream(destinationFile, fileMode, FileAccess.Write, FileShare.Read);
                    await response.Content.CopyToAsync(fs, cancellationToken).ConfigureAwait(false);
                    break;
                }
            }

            // Reset the cts timer so it can be reused for the next download on this thread.
            // Is there a friendlier way to do this? Yes. Does it involve creating and destroying 4,000 CancellationTokenSources that are almost never cancelled? Also Yes.
            cancellationTokenSource?.CancelAfter(TimeSpan.FromMilliseconds(uint.MaxValue - 1));

            return response.Content.Headers.ContentLength.HasValue
                ? response.Content.Headers.ContentLength.Value + headerLength
                : -1;
        }

        /// <summary>
        /// Some old twitch VODs have files with a query string at the end such as 1.ts?offset=blah which isn't a valid filename
        /// </summary>
        public static string RemoveQueryString(string inputString)
        {
            var queryIndex = inputString.IndexOf('?');
            if (queryIndex == -1)
            {
                return inputString;
            }

            return inputString[..queryIndex];
        }
    }
}