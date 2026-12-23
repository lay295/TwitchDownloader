using System.IO.Compression;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text;
using TwitchDownloaderCore.Chat;
using TwitchDownloaderCore.Interfaces;
using TwitchDownloaderCore.Models;
using TwitchDownloaderCore.Options;
using TwitchDownloaderCore.Services;
using TwitchDownloaderCore.Tools;
using TwitchDownloaderCore.TwitchObjects;
using TwitchDownloaderCore.TwitchObjects.Gql;

namespace TwitchDownloaderCore
{
    public sealed class ChatDownloader
    {
        private readonly ChatDownloadOptions downloadOptions;
        private readonly ITaskProgress _progress;
        private readonly string _cacheDir;

        private static readonly HttpClient HttpClient = new(new PreferHttp2Handler())
        {
            BaseAddress = new Uri("https://gql.twitch.tv/gql"),
            DefaultRequestHeaders = { { "Client-ID", "kd1unb4b3q4t58fwlpcbzcbnm76a8fp" } }
        };

        // Chat rate limit (#1685): Twitch allows ~100 comment operations per ~10s per IP (each op in
        // a batch counts), then returns HTTP 200 with an empty page until the ~10s window resets,
        // which used to cut multi-threaded downloads short. Wait just past the window, and fail
        // loudly after 6 waits in a row instead of silently saving a partial chat.
        private static readonly TimeSpan RateLimitWait = TimeSpan.FromSeconds(10.5);
        private const int MAX_RATE_LIMIT_RETRIES = 6;
        private volatile bool _receivedAnyComments;
        private int _rateLimitWarningLogged;
        private readonly SemaphoreSlim _noChatCheckLock = new(1, 1);
        private bool _confirmedNoChat;

        private enum DownloadType
        {
            Clip,
            Video
        }

        public ChatDownloader(ChatDownloadOptions chatDownloadOptions, ITaskProgress progress)
        {
            downloadOptions = chatDownloadOptions;
            _progress = progress;
            _cacheDir = CacheDirectoryService.GetCacheDirectory(downloadOptions.TempFolder);
        }

        private async Task<List<Comment>> DownloadSection(Range downloadRange, string videoId, DateTime videoCreatedAt, bool runToEnd, IProgress<int> downloadProgress, CancellationToken cancellationToken)
        {
            var comments = new List<Comment>();
            int videoStart = downloadRange.Start.Value;
            int videoEnd = downloadRange.End.Value;
            int videoDuration = videoEnd - videoStart;
            double latestMessage = videoStart - 1;
            bool isFirst = true;
            string cursor = "";
            double errorCount = 0;
            double nullCount = 0;
            int rateLimitCount = 0;

            while (runToEnd || latestMessage < videoEnd)
            {
                cancellationToken.ThrowIfCancellationRequested();

                GqlCommentResponse commentResponse;
                try
                {
                    var request = new HttpRequestMessage()
                    {
                        Method = HttpMethod.Post
                    };

                    if (isFirst)
                    {
                        request.Content = new StringContent(
                            "{\"operationName\":\"VideoCommentsByOffsetOrCursor\",\"variables\":{\"videoID\":\"" + videoId + "\",\"contentOffsetSeconds\":" + videoStart + "},\"extensions\":{\"persistedQuery\":{\"version\":1,\"sha256Hash\":\"b70a3591ff0f4e0313d126c6a1502d79a1c02baebb288227c582044aa76adf6a\"}}}",
                            Encoding.UTF8, "application/json");
                    }
                    else
                    {
                        request.Content = new StringContent(
                            "{\"operationName\":\"VideoCommentsByOffsetOrCursor\",\"variables\":{\"videoID\":\"" + videoId + "\",\"cursor\":\"" + cursor + "\"},\"extensions\":{\"persistedQuery\":{\"version\":1,\"sha256Hash\":\"b70a3591ff0f4e0313d126c6a1502d79a1c02baebb288227c582044aa76adf6a\"}}}",
                            Encoding.UTF8, "application/json");
                    }

                    using (var httpResponse = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                    {
                        httpResponse.EnsureSuccessStatusCode();
                        commentResponse = await httpResponse.Content.ReadFromJsonAsync<GqlCommentResponse>(options: null, cancellationToken);
                    }
                }
                catch (HttpRequestException ex)
                {
                    if (++errorCount > 10)
                    {
                        throw;
                    }

                    _progress.LogVerbose($"Exception '{ex.Message}' thrown at {latestMessage}s ({cursor}) in range {downloadRange}. Current error factor: {errorCount}.");
                    await Task.Delay((int)(1_000 * errorCount), cancellationToken);
                    continue;
                }

                // video.comments can be null for some dumb reason
                if (commentResponse.data?.video?.comments?.edges is null)
                {
                    if (++nullCount > 10)
                    {
                        throw new Exception("Received too many null comment lists. Try reducing your download threads.");
                    }

                    _progress.LogVerbose($"Received null comment list at {latestMessage}s ({cursor}) in range {downloadRange}. Current null factor: {nullCount}.");
                    await Task.Delay((int)(100 * nullCount), cancellationToken);
                    continue;
                }

                // A chatless video and a rate-limited request return the exact same empty page
                // (byte for byte), so the response alone can't tell them apart.
                var commentPage = commentResponse.data.video.comments;
                if (commentPage.edges.Count == 0 && !commentPage.pageInfo.hasNextPage && !commentPage.pageInfo.hasPreviousPage)
                {
                    // Once we've seen any chat for this video, an empty page can only be the rate limit
                    // (a real last page still has messages, and asking past the end returns an error).
                    // Otherwise, probe Twitch to confirm whether the video actually has no chat.
                    if (!_receivedAnyComments && await ConfirmNoChat(videoId, videoStart, cancellationToken))
                    {
                        _progress.LogVerbose($"No chat found for {videoId} in range {downloadRange}.");
                        break;
                    }

                    if (++rateLimitCount > MAX_RATE_LIMIT_RETRIES)
                    {
                        throw new Exception("Twitch kept limiting chat requests and the download could not continue. Try again in a minute, or reduce your download threads.");
                    }

                    if (Interlocked.Exchange(ref _rateLimitWarningLogged, 1) == 0)
                    {
                        _progress.LogWarning("Twitch is temporarily limiting chat requests, so this download will pause briefly and continue automatically. Reducing your download threads can help avoid this.");
                    }

                    _progress.LogVerbose($"Rate limited at {latestMessage}s ({cursor}) in range {downloadRange}. Waiting {RateLimitWait.TotalSeconds}s, attempt {rateLimitCount}.");
                    await Task.Delay(RateLimitWait, cancellationToken);
                    continue;
                }

                rateLimitCount = 0;
                if (commentPage.edges.Count > 0)
                {
                    _receivedAnyComments = true;
                }

                const double BACK_OFF_FACTOR = 0.1;
                nullCount = Math.Max(0, nullCount - BACK_OFF_FACTOR);
                errorCount = Math.Max(0, errorCount - BACK_OFF_FACTOR);

                var convertedComments = ConvertComments(commentResponse.data.video, videoCreatedAt);
                foreach (var comment in convertedComments)
                {
                    if (comment.content_offset_seconds >= videoStart && (runToEnd || comment.content_offset_seconds < videoEnd))
                    {
                        comments.Add(comment);
                    }

                    if (comment.content_offset_seconds > latestMessage)
                    {
                        latestMessage = comment.content_offset_seconds;
                    }
                }

                if (!commentResponse.data.video.comments.pageInfo.hasNextPage)
                    break;

                cursor = commentResponse.data.video.comments.edges.Last().cursor;

                var percent = (int)Math.Floor((latestMessage - videoStart) / videoDuration * 100);
                if (runToEnd)
                    percent = Math.Min(percent, 99);

                downloadProgress.Report(percent);

                if (isFirst)
                {
                    isFirst = false;
                }
            }

            return comments;
        }

        // Only one section probes at a time, and its "no chat" answer is shared by every section;
        // otherwise high thread counts would fire enough multi-request probes at once to trip the
        // rate limit themselves. One check covers the whole video because Twitch only sends this
        // empty page for chatless videos when not rate limited, and we re-check if any chat arrived.
        private async Task<bool> ConfirmNoChat(string videoId, int offset, CancellationToken cancellationToken)
        {
            await _noChatCheckLock.WaitAsync(cancellationToken);
            try
            {
                if (!_confirmedNoChat && !_receivedAnyComments)
                {
                    _confirmedNoChat = !await IsRateLimited(videoId, offset, cancellationToken);
                }

                return _confirmedNoChat && !_receivedAnyComments;
            }
            finally
            {
                _noChatCheckLock.Release();
            }
        }

        // Batches the real request with a nonsense-cursor probe for the same video.
        // Normally Twitch rejects the bad cursor with an error (comments: null), but when rate
        // limited it returns the same empty page instead. So empty + error means no chat, while
        // empty + empty (or any other surprise) means rate limited. Runs twice because a batch
        // sent right as the limit trips can split across the boundary.
        // Note: relies on undocumented Twitch check ordering; revisit here if Twitch changes it.
        private static async Task<bool> IsRateLimited(string videoId, int offset, CancellationToken cancellationToken)
        {
            var offsetRequest = "{\"operationName\":\"VideoCommentsByOffsetOrCursor\",\"variables\":{\"videoID\":\"" + videoId + "\",\"contentOffsetSeconds\":" + offset + "},\"extensions\":{\"persistedQuery\":{\"version\":1,\"sha256Hash\":\"b70a3591ff0f4e0313d126c6a1502d79a1c02baebb288227c582044aa76adf6a\"}}}";
            var probeRequest = "{\"operationName\":\"VideoCommentsByOffsetOrCursor\",\"variables\":{\"videoID\":\"" + videoId + "\",\"cursor\":\"abc\"},\"extensions\":{\"persistedQuery\":{\"version\":1,\"sha256Hash\":\"b70a3591ff0f4e0313d126c6a1502d79a1c02baebb288227c582044aa76adf6a\"}}}";

            for (var i = 0; i < 2; i++)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, "");
                    request.Content = new StringContent("[" + offsetRequest + "," + probeRequest + "]", Encoding.UTF8, "application/json");
                    using var httpResponse = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
                    httpResponse.EnsureSuccessStatusCode();
                    var responses = await httpResponse.Content.ReadFromJsonAsync<GqlCommentResponse[]>(options: null, cancellationToken);

                    if (responses is not [var target, var probe]
                        || target?.data?.video?.comments is not { edges.Count: 0, pageInfo: { hasNextPage: false, hasPreviousPage: false } }
                        || probe?.data?.video is not { comments: null })
                    {
                        return true;
                    }
                }
                catch (Exception e) when (e is HttpRequestException or System.Text.Json.JsonException)
                {
                    return true;
                }
            }

            return false;
        }

        private List<Comment> ConvertComments(CommentVideo video, DateTime videoCreatedAt)
        {
            List<Comment> returnList = new List<Comment>(video.comments.edges.Count);

            foreach (var comment in video.comments.edges)
            {
                //Commenter can be null for some reason, skip (deleted account?)
                if (comment.node.commenter == null)
                    continue;

                var oldComment = comment.node;

                // As of April 2025, Twitch returns comment.createdAt as local time but uses UTC formatting in the request
                var newCreatedAt = oldComment.createdAt - videoCreatedAt < TimeSpan.FromMinutes(-5) // Sometimes Twitch takes a few minutes to register the creation of a video
                    ? DateTime.SpecifyKind(oldComment.createdAt, DateTimeKind.Local).ToUniversalTime()
                    : oldComment.createdAt;

                var newComment = new Comment
                {
                    _id = oldComment.id,
                    created_at = newCreatedAt,
                    channel_id = video.creator?.id ?? "", // Deliberate empty string for ChatJson.UpgradeChatJson
                    content_type = "video",
                    content_id = video.id,
                    content_offset_seconds = oldComment.contentOffsetSeconds,
                    commenter = new Commenter
                    {
                        display_name = oldComment.commenter.displayName.Trim(),
                        _id = oldComment.commenter.id,
                        name = oldComment.commenter.login
                    }
                };
                var message = new Message();

                const int AVERAGE_WORD_LENGTH = 5; // The average english word is ~4.7 chars. Round up to partially account for spaces
                var bodyStringBuilder = new StringBuilder(oldComment.message.fragments.Count * AVERAGE_WORD_LENGTH);
                if (downloadOptions.DownloadFormat == ChatFormat.Text)
                {
                    // Optimize allocations for writing text chats
                    foreach (var fragment in oldComment.message.fragments)
                    {
                        if (fragment.text == null)
                            continue;

                        bodyStringBuilder.Append(fragment.text);
                    }
                }
                else
                {
                    var fragments = new List<Fragment>(oldComment.message.fragments.Count);
                    var emoticons = new List<Emoticon2>();
                    foreach (var fragment in oldComment.message.fragments)
                    {
                        if (fragment.text == null)
                            continue;

                        bodyStringBuilder.Append(fragment.text);

                        var newFragment = new Fragment
                        {
                            text = fragment.text
                        };
                        if (fragment.emote != null)
                        {
                            newFragment.emoticon = new Emoticon
                            {
                                emoticon_id = fragment.emote.emoteID
                            };

                            var newEmote = new Emoticon2
                            {
                                _id = fragment.emote.emoteID,
                                begin = fragment.emote.from
                            };
                            newEmote.end = newEmote.begin + fragment.text.Length + 1;
                            emoticons.Add(newEmote);
                        }

                        fragments.Add(newFragment);
                    }

                    message.fragments = fragments;
                    message.emoticons = emoticons;
                    var badges = new List<UserBadge>(oldComment.message.userBadges.Count);
                    foreach (var badge in oldComment.message.userBadges)
                    {
                        if (string.IsNullOrEmpty(badge.setID) && string.IsNullOrEmpty(badge.version))
                            continue;

                        var newBadge = new UserBadge
                        {
                            _id = badge.setID,
                            version = badge.version
                        };
                        badges.Add(newBadge);
                    }

                    message.user_badges = badges;
                    message.user_color = oldComment.message.userColor;
                }

                message.body = bodyStringBuilder.ToString();

                var bitMatch = TwitchRegex.BitsRegex.Match(message.body);
                if (bitMatch.Success && int.TryParse(bitMatch.ValueSpan, out var result))
                {
                    message.bits_spent = result;
                }

                newComment.message = message;

                returnList.Add(newComment);
            }

            return returnList;
        }

        public async Task DownloadAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(downloadOptions.Id))
            {
                throw new NullReferenceException("Null or empty video/clip ID");
            }

            var outputFileInfo = TwitchHelper.ClaimFile(downloadOptions.Filename, downloadOptions.FileCollisionCallback, _progress);
            downloadOptions.Filename = outputFileInfo.FullName;

            // Open the destination file so that it exists in the filesystem.
            await using var outputFs = outputFileInfo.Open(FileMode.Create, FileAccess.Write, FileShare.Read);

            try
            {
                await DownloadAsyncImpl(outputFileInfo, outputFs, cancellationToken);
            }
            catch
            {
                await Task.Delay(100, CancellationToken.None);

                TwitchHelper.CleanUpClaimedFile(outputFileInfo, outputFs, _progress);

                throw;
            }
        }

        private async Task DownloadAsyncImpl(FileInfo outputFileInfo, FileStream outputFs, CancellationToken cancellationToken)
        {
            DownloadType downloadType = downloadOptions.Id.All(char.IsDigit) ? DownloadType.Video : DownloadType.Clip;

            var (chatRoot, connectionCount) = await InitChatRoot(downloadType);

            chatRoot.comments = await DownloadComments(downloadType, chatRoot.video, connectionCount, cancellationToken);

            // Sometimes the API returns a video length of 0. Assume the last comment is when the video ends
            if (chatRoot.video.length <= 0 && chatRoot.comments.LastOrDefault() is { } lastComment)
            {
                chatRoot.video.length = lastComment.content_offset_seconds;
                if (chatRoot.video.end <= 0)
                {
                    chatRoot.video.end = lastComment.content_offset_seconds;
                }
            }

            if (downloadOptions.EmbedData && (downloadOptions.DownloadFormat is ChatFormat.Json or ChatFormat.Html))
            {
                await EmbedImages(chatRoot, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (downloadOptions.DownloadFormat is ChatFormat.Json)
            {
                await BackfillUserInfo(chatRoot);
            }

            _progress.SetStatus("Writing Output File");

            Stream outputStream = downloadOptions.Compression switch
            {
                ChatCompression.None => outputFs,
                ChatCompression.Gzip => new GZipStream(outputFs, CompressionLevel.SmallestSize),
                _ => throw new NotSupportedException($"{downloadOptions.Compression} is not a supported chat compression.")
            };

            try
            {
                switch (downloadOptions.DownloadFormat)
                {
                    case ChatFormat.Json:
                        await ChatJson.SerializeAsync(outputStream, chatRoot, cancellationToken);
                        break;
                    case ChatFormat.Html:
                        await ChatHtml.SerializeAsync(outputStream, outputFileInfo.FullName, chatRoot, _cacheDir, _progress, downloadOptions.EmbedData, cancellationToken);
                        break;
                    case ChatFormat.Text:
                        await ChatText.SerializeAsync(outputStream, chatRoot, downloadOptions.TimeFormat);
                        break;
                    default:
                        throw new NotSupportedException($"{downloadOptions.DownloadFormat} is not a supported output format.");
                }
            }
            finally
            {
                if (outputStream is GZipStream gzipStream)
                {
                    // GZipStream finishes writing on disposal, not flush.
                    await gzipStream.DisposeAsync();
                }
            }
        }

        private async Task<(ChatRoot chatRoot, int connectionCount)> InitChatRoot(DownloadType downloadType)
        {
            var chatRoot = new ChatRoot
            {
                FileInfo = new ChatRootInfo { Version = ChatRootVersion.CurrentVersion, CreatedAt = DateTime.Now },
                streamer = new Streamer(),
                video = new Video(),
                comments = new List<Comment>()
            };

            string videoId = downloadOptions.Id;
            int connectionCount;

            if (downloadType == DownloadType.Video)
            {
                GqlVideoResponse videoInfoResponse = await TwitchHelper.GetVideoInfo(long.Parse(videoId));
                if (videoInfoResponse.data.video == null)
                {
                    throw new NullReferenceException("Invalid VOD, deleted/expired VOD possibly?");
                }

                chatRoot.streamer.name = videoInfoResponse.data.video.owner?.displayName;
                chatRoot.streamer.login = videoInfoResponse.data.video.owner?.login;
                chatRoot.streamer.id = int.Parse(videoInfoResponse.data.video.owner?.id ?? "0");
                chatRoot.video.description = videoInfoResponse.data.video.description?.Replace("  \n", "\n").Replace("\n\n", "\n").TrimEnd();
                chatRoot.video.title = videoInfoResponse.data.video.title;
                chatRoot.video.created_at = videoInfoResponse.data.video.createdAt;
                chatRoot.video.start = downloadOptions.TrimBeginning ? Math.Max(0, downloadOptions.TrimBeginningTime) : 0.0;
                chatRoot.video.end = downloadOptions.TrimEnding ? Math.Min(downloadOptions.TrimEndingTime, videoInfoResponse.data.video.lengthSeconds) : videoInfoResponse.data.video.lengthSeconds;
                chatRoot.video.length = videoInfoResponse.data.video.lengthSeconds;
                chatRoot.video.viewCount = videoInfoResponse.data.video.viewCount;
                chatRoot.video.game = videoInfoResponse.data.video.game?.displayName ?? "Unknown";
                var downloadLength = chatRoot.video.end - chatRoot.video.start;
                connectionCount = downloadLength / downloadOptions.DownloadThreads < 1
                    ? Math.Max((int)downloadLength, 1)
                    : downloadOptions.DownloadThreads;

                GqlVideoChapterResponse videoChapterResponse = await TwitchHelper.GetOrGenerateVideoChapters(long.Parse(videoId), videoInfoResponse.data.video, _progress);
                chatRoot.video.chapters.EnsureCapacity(videoChapterResponse.data.video.moments.edges.Count);
                foreach (var responseChapter in videoChapterResponse.data.video.moments.edges)
                {
                    chatRoot.video.chapters.Add(new VideoChapter
                    {
                        id = responseChapter.node.id,
                        startMilliseconds = responseChapter.node.positionMilliseconds,
                        lengthMilliseconds = responseChapter.node.durationMilliseconds,
                        _type = responseChapter.node._type,
                        description = responseChapter.node.description,
                        subDescription = responseChapter.node.subDescription,
                        thumbnailUrl = responseChapter.node.thumbnailURL,
                        gameId = responseChapter.node.details.game?.id,
                        gameDisplayName = responseChapter.node.details.game?.displayName,
                        gameBoxArtUrl = responseChapter.node.details.game?.boxArtURL
                    });
                }
            }
            else
            {
                var clipInfoResponse = await TwitchHelper.GetShareClipRenderStatus(videoId);
                if (clipInfoResponse.data.clip.video == null || clipInfoResponse.data.clip.videoOffsetSeconds == null)
                {
                    throw new NullReferenceException("Invalid VOD for clip, deleted/expired VOD possibly?");
                }

                videoId = clipInfoResponse.data.clip.video.id;
                chatRoot.streamer.name = clipInfoResponse.data.clip.broadcaster?.displayName;
                chatRoot.streamer.login = clipInfoResponse.data.clip.broadcaster?.login;
                chatRoot.streamer.id = int.Parse(clipInfoResponse.data.clip.broadcaster?.id ?? "0");
                chatRoot.clipper = new Clipper
                {
                    name = clipInfoResponse.data.clip.curator?.displayName,
                    login = clipInfoResponse.data.clip.curator?.login,
                    id = int.Parse(clipInfoResponse.data.clip.curator?.id ?? "0"),
                };
                chatRoot.video.title = clipInfoResponse.data.clip.title;
                chatRoot.video.created_at = clipInfoResponse.data.clip.createdAt;
                chatRoot.video.start = (double)clipInfoResponse.data.clip.videoOffsetSeconds + (downloadOptions.TrimBeginning ? downloadOptions.TrimBeginningTime : 0);
                chatRoot.video.end = (double)clipInfoResponse.data.clip.videoOffsetSeconds + (downloadOptions.TrimEnding ? downloadOptions.TrimEndingTime : clipInfoResponse.data.clip.durationSeconds);
                chatRoot.video.length = clipInfoResponse.data.clip.durationSeconds;
                chatRoot.video.viewCount = clipInfoResponse.data.clip.viewCount;
                chatRoot.video.game = clipInfoResponse.data.clip.game?.displayName ?? "Unknown";
                connectionCount = 1;

                var clipChapter = TwitchHelper.GenerateClipChapter(clipInfoResponse.data.clip);
                chatRoot.video.chapters.Add(new VideoChapter
                {
                    id = clipChapter.node.id,
                    startMilliseconds = clipChapter.node.positionMilliseconds,
                    lengthMilliseconds = clipChapter.node.durationMilliseconds,
                    _type = clipChapter.node._type,
                    description = clipChapter.node.description,
                    subDescription = clipChapter.node.subDescription,
                    thumbnailUrl = clipChapter.node.thumbnailURL,
                    gameId = clipChapter.node.details.game?.id,
                    gameDisplayName = clipChapter.node.details.game?.displayName,
                    gameBoxArtUrl = clipChapter.node.details.game?.boxArtURL
                });
            }

            chatRoot.video.id = videoId;

            return (chatRoot, connectionCount);
        }

        private async Task<List<Comment>> DownloadComments(DownloadType downloadType, Video video, int connectionCount, CancellationToken cancellationToken)
        {
            _progress.SetTemplateStatus("Downloading {0}%", 0);

            var videoStart = (int)Math.Floor(video.start);
            var videoEnd = (int)Math.Ceiling(video.end) + 1; // Exclusive end
            var videoDuration = videoEnd - videoStart;

            var downloadTasks = new List<Task<List<Comment>>>(connectionCount);
            var percentages = new int[connectionCount];

            var chunkSize = (int)Math.Ceiling(videoDuration / (double)connectionCount);
            for (var i = 0; i < connectionCount; i++)
            {
                var tc = i;

                var taskProgress = new Progress<int>(percent =>
                {
                    percentages[tc] = Math.Clamp(percent, 0, 100);

                    var reportPercent = percentages.Sum() / connectionCount;
                    _progress.ReportProgress(reportPercent);
                });

                var start = videoStart + chunkSize * i;
                var end = Math.Min(videoEnd, start + chunkSize);
                var downloadRange = new Range(start, end);

                var runToEnd = downloadType is DownloadType.Video && !downloadOptions.TrimEnding && i == connectionCount - 1;

                downloadTasks.Add(DownloadSection(downloadRange, video.id, video.created_at, runToEnd, taskProgress, cancellationToken));
            }

            await Task.WhenAll(downloadTasks);

            _progress.ReportProgress(100);

            var commentList = downloadTasks
                .SelectMany(task => task.Result)
                .ToHashSet(new CommentIdEqualityComparer())
                .ToList();

            if (downloadType is DownloadType.Video)
            {
                AdjustCommentOffsets(video, commentList);
            }

            commentList.Sort(new CommentOffsetComparer());
            return commentList;
        }

        // Some old VODs have comments offset by up to an hour. Try to fix them based on the creation times
        private void AdjustCommentOffsets(Video video, List<Comment> commentList)
        {
            if (commentList.Count == 0)
            {
                return;
            }

            var estimatedOffset = TimeSpan.FromSeconds(commentList[0].content_offset_seconds) - (commentList[0].created_at - video.created_at);
            estimatedOffset = TimeSpan.FromTicks(
                (long)Math.Min(estimatedOffset.Ticks, commentList[0].content_offset_seconds * TimeSpan.TicksPerSecond)
            );

            // If comments are within a few seconds, they're probably roughly in sync with the video
            if (estimatedOffset.TotalSeconds < 5)
            {
                return;
            }

            _progress.LogInfo($"Video comments are offset by ~{estimatedOffset.TotalSeconds:F0} seconds. Adjusting offsets...");

            var commentSpan = CollectionsMarshal.AsSpan(commentList);
            foreach (var comment in commentSpan)
            {
                comment.content_offset_seconds -= estimatedOffset.TotalSeconds;
            }
        }

        private async Task EmbedImages(ChatRoot chatRoot, CancellationToken cancellationToken)
        {
            _progress.SetTemplateStatus("Downloading Embed Images {0}%", 0);
            chatRoot.embeddedData = new EmbeddedData();

            // This is the exact same process as in ChatUpdater.cs but not in a task oriented manner
            // TODO: Combine this with ChatUpdater in a different file
            List<TwitchEmote> thirdPartyEmotes = await TwitchHelper.GetThirdPartyEmotes(chatRoot.comments, chatRoot.streamer.id, _cacheDir, _progress, bttv: downloadOptions.BttvEmotes, ffz: downloadOptions.FfzEmotes, stv: downloadOptions.StvEmotes, cancellationToken: cancellationToken);
            _progress.ReportProgress(20);
            List<TwitchEmote> firstPartyEmotes = await TwitchHelper.GetEmotes(chatRoot.comments, _cacheDir, _progress, cancellationToken: cancellationToken);
            _progress.ReportProgress(40);
            List<ChatBadge> twitchBadges = await TwitchHelper.GetChatBadges(chatRoot.comments, chatRoot.streamer.id, _cacheDir, _progress, cancellationToken: cancellationToken);
            _progress.ReportProgress(60);
            List<CheerEmote> twitchBits = await TwitchHelper.GetBits(chatRoot.comments, _cacheDir, chatRoot.streamer.id.ToString(), _progress, cancellationToken: cancellationToken);
            _progress.ReportProgress(80);
            // Only json carries embedded GIFs, so an html download must not pay to fetch images it cannot keep
            List<TwitchEmote> chatGifs = downloadOptions.GiphyGifs && downloadOptions.DownloadFormat is ChatFormat.Json
                ? await DownloadGiphyGifs(chatRoot, cancellationToken)
                : [];
            _progress.ReportProgress(100);

            _progress.SetTemplateStatus("Embedding Images {0}%", 0);

            var totalImageCount = thirdPartyEmotes.Count + firstPartyEmotes.Count + twitchBadges.Count + twitchBits.Count + chatGifs.Count;
            var imagesProcessed = 0;

            foreach (TwitchEmote emote in thirdPartyEmotes)
            {
                var newEmote = new EmbedEmoteData
                {
                    id = emote.Id,
                    imageScale = emote.ImageScale,
                    data = emote.ImageData,
                    name = emote.Name,
                    width = emote.Width / emote.ImageScale,
                    height = emote.Height / emote.ImageScale,
                    isZeroWidth = emote.IsZeroWidth,
                };

                chatRoot.embeddedData.thirdParty.Add(newEmote);
                _progress.ReportProgress(++imagesProcessed * 100 / totalImageCount);
            }

            cancellationToken.ThrowIfCancellationRequested();

            foreach (TwitchEmote emote in firstPartyEmotes)
            {
                var newEmote = new EmbedEmoteData
                {
                    id = emote.Id,
                    imageScale = emote.ImageScale,
                    data = emote.ImageData,
                    width = emote.Width / emote.ImageScale,
                    height = emote.Height / emote.ImageScale,
                };

                chatRoot.embeddedData.firstParty.Add(newEmote);
                _progress.ReportProgress(++imagesProcessed * 100 / totalImageCount);
            }

            cancellationToken.ThrowIfCancellationRequested();

            foreach (ChatBadge badge in twitchBadges)
            {
                var newBadge = new EmbedChatBadge
                {
                    name = badge.Name,
                    versions = badge.VersionsData
                };

                chatRoot.embeddedData.twitchBadges.Add(newBadge);
                _progress.ReportProgress(++imagesProcessed * 100 / totalImageCount);
            }

            cancellationToken.ThrowIfCancellationRequested();

            foreach (CheerEmote bit in twitchBits)
            {
                var newBit = new EmbedCheerEmote
                {
                    prefix = bit.prefix,
                    tierList = new Dictionary<int, EmbedEmoteData>()
                };

                foreach (KeyValuePair<int, TwitchEmote> emotePair in bit.tierList)
                {
                    EmbedEmoteData newEmote = new EmbedEmoteData
                    {
                        id = emotePair.Value.Id,
                        imageScale = emotePair.Value.ImageScale,
                        data = emotePair.Value.ImageData,
                        name = emotePair.Value.Name,
                        width = emotePair.Value.Width / emotePair.Value.ImageScale,
                        height = emotePair.Value.Height / emotePair.Value.ImageScale
                    };
                    newBit.tierList.Add(emotePair.Key, newEmote);
                }

                chatRoot.embeddedData.twitchBits.Add(newBit);
                _progress.ReportProgress(++imagesProcessed * 100 / totalImageCount);
            }

            cancellationToken.ThrowIfCancellationRequested();

            foreach (TwitchEmote gif in chatGifs)
            {
                var newGif = new EmbedEmoteData
                {
                    id = gif.Id,
                    imageScale = 1,
                    data = gif.ImageData,
                    name = gif.Name,
                    url = gif.Url,
                    width = gif.Width,
                    height = gif.Height,
                };

                chatRoot.embeddedData.gifs.Add(newGif);
                gif.Dispose();
                _progress.ReportProgress(++imagesProcessed * 100 / totalImageCount);
            }
        }

        private async Task<List<TwitchEmote>> DownloadGiphyGifs(ChatRoot chatRoot, CancellationToken cancellationToken)
        {
            try
            {
                return await TwitchHelper.GetGiphyGifs(chatRoot.comments, _cacheDir, _progress, reportProgress: p => _progress.ReportProgress(80 + p / 5), cancellationToken: cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A broken Giphy must not cost the user the chat itself
                _progress.LogWarning($"Unable to resolve chat GIFs: {ex.Message} Continuing without them.");
                return [];
            }
        }

        private async Task BackfillUserInfo(ChatRoot chatRoot)
        {
            // Best effort, but if we fail oh well
            _progress.SetTemplateStatus("Backfilling Commenter Info {0}%", 0);

            var userIds = chatRoot.comments.Select(x => x.commenter._id).Distinct().ToArray();
            var userInfo = new Dictionary<string, User>(userIds.Length);

            var failedInfo = false;
            const int BATCH_SIZE = 100;
            for (var i = 0; i < userIds.Length; i += BATCH_SIZE)
            {
                try
                {
                    var userSubset = userIds.Skip(i).Take(BATCH_SIZE);

                    GqlUserInfoResponse userInfoResponse = await TwitchHelper.GetUserInfo(userSubset);
                    foreach (var user in userInfoResponse.data.users)
                    {
                        userInfo[user.id] = user;
                    }

                    var percent = Math.Min(i + BATCH_SIZE, userIds.Length) * 100f / userIds.Length;
                    _progress.ReportProgress((int)percent);
                }
                catch (Exception e)
                {
                    _progress.LogVerbose($"An error occurred while backfilling commenters {i}-{Math.Min(i + BATCH_SIZE, userIds.Length - 1)}: {e.Message}");
                    failedInfo = true;
                }
            }

            _progress.ReportProgress(100);

            if (failedInfo)
            {
                _progress.LogInfo("Failed to backfill some commenter info");
            }

            foreach (var comment in chatRoot.comments)
            {
                if (userInfo.TryGetValue(comment.commenter._id, out var user))
                {
                    comment.commenter.updated_at = user.updatedAt;
                    comment.commenter.created_at = user.createdAt;
                    comment.commenter.bio = user.description;
                    comment.commenter.logo = user.profileImageURL;
                }
            }
        }
    }
}