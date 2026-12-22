using TwitchDownloaderCore.Extensions;
using TwitchDownloaderCore.Models;

namespace TwitchDownloaderCore.Tests.ExtensionTests
{
    public class M3U8WithUnavailableMediaTests
    {
        [Fact]
        public void DeterminesSourceLandscapeQualityAsChunked()
        {
            const string EXAMPLE_M3U8 =
                "#EXTM3U" +
                "\n#EXT-X-SESSION-DATA:DATA-ID=\"com.amazon.ivs.unavailable-media\",VALUE=\"W3siU1RBQkxFLVZBUklBTlQtSUQiOiIxNDQwcDYwIiwiSVZTX05BTUUiOiIxNDQwcDYwIiwiQkFORFdJRFRIIjo5MDA1Mjc0LCJDT0RFQ1MiOiJoZXYxLjEuMi5MMTUwLjkwLjAuMC4wLjAuMCxtcDRhLjQwLjIiLCJSRVNPTFVUSU9OIjoiMjU2MHgxNDQwIiwiRklMVEVSX1JFQVNPTlMiOltdLCJBVVRIT1JJWkFUSU9OX1JFQVNPTlMiOlsiQVVUSFpfTk9UX0xPR0dFRF9JTiJdLCJGUkFNRS1SQVRFIjo1OS45OTk5OTE2NzY1NTE5MTUsIklWUy1WQVJJQU5ULVNPVVJDRSI6InNvdXJjZSJ9LHsiU1RBQkxFLVZBUklBTlQtSUQiOiJhdWRpb19vbmx5IiwiSVZTX05BTUUiOiJBdWRpbyBPbmx5IiwiQkFORFdJRFRIIjoyMDAzMTgsIkNPREVDUyI6Im1wNGEuNDAuMiIsIlJFU09MVVRJT04iOiIiLCJGSUxURVJfUkVBU09OUyI6WyJGUl9BVURJT19ESVNBTExPV0VEIl0sIkFVVEhPUklaQVRJT05fUkVBU09OUyI6W10sIkZSQU1FLVJBVEUiOjAsIklWUy1WQVJJQU5ULVNPVVJDRSI6InRyYW5zY29kZSJ9XQ==\"" +
                "\n#EXT-X-TWITCH-INFO:ORIGIN=\"s3\",B=\"false\",REGION=\"NA\",USER-IP=\"255.255.255.255\",SERVING-ID=\"123abc456def789ghi012jkl345mno67\",CLUSTER=\"cloudfront_vod\",USER-COUNTRY=\"US\",MANIFEST-CLUSTER=\"cloudfront_vod\"" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=5898203,CODECS=\"avc1.64002A,mp4a.40.2\",RESOLUTION=1920x1080,FRAME-RATE=59.995,STABLE-VARIANT-ID=\"1080p60\",IVS-NAME=\"1080p60\",IVS-VARIANT-SOURCE=\"source\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/1080p60/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=3443956,CODECS=\"avc1.4D0020,mp4a.40.2\",RESOLUTION=1280x720,FRAME-RATE=59.995,STABLE-VARIANT-ID=\"720p60\",IVS-NAME=\"720p60\",IVS-VARIANT-SOURCE=\"transcode\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/720p60/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=1454397,CODECS=\"avc1.4D001F,mp4a.40.2\",RESOLUTION=852x480,FRAME-RATE=29.998,STABLE-VARIANT-ID=\"480p30\",IVS-NAME=\"480p\",IVS-VARIANT-SOURCE=\"transcode\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/480p30/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=220328,CODECS=\"mp4a.40.2\",STABLE-VARIANT-ID=\"audio_only\",IVS-NAME=\"Audio Only\",IVS-VARIANT-SOURCE=\"source\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/audio_only/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=708016,CODECS=\"avc1.4D001E,mp4a.40.2\",RESOLUTION=640x360,FRAME-RATE=29.998,STABLE-VARIANT-ID=\"360p30\",IVS-NAME=\"360p\",IVS-VARIANT-SOURCE=\"transcode\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/360p30/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=288409,CODECS=\"avc1.4D000C,mp4a.40.2\",RESOLUTION=284x160,FRAME-RATE=29.998,STABLE-VARIANT-ID=\"160p30\",IVS-NAME=\"160p\",IVS-VARIANT-SOURCE=\"transcode\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/160p30/index-dvr.m3u8";

            var m3u8 = M3U8.Parse(EXAMPLE_M3U8);
            m3u8.SortStreamsByQuality();

            Assert.EndsWith("/1080p60/index-dvr.m3u8", m3u8.Streams[0].Path);

            m3u8 = m3u8.WithUnavailableMedia();

            Assert.EndsWith("/chunked/index-dvr.m3u8", m3u8.Streams[0].Path);
            Assert.EndsWith("/1080p60/index-dvr.m3u8", m3u8.Streams[1].Path);
        }

        [Fact]
        public void DeterminesSourcePortraitQualityAsChunked()
        {
            // 1440p portrait may not exist, but it's good to be future-proof
            const string EXAMPLE_M3U8 =
                "#EXTM3U" +
                "\n#EXT-X-SESSION-DATA:DATA-ID=\"com.amazon.ivs.unavailable-media\",VALUE=\"W3siU1RBQkxFLVZBUklBTlQtSUQiOiIxNDQwcDYwLXBvcnRyYWl0IiwiSVZTX05BTUUiOiIxNDQwcDYwIiwiQkFORFdJRFRIIjo5MDA1Mjc0LCJDT0RFQ1MiOiJoZXYxLjEuMi5MMTUwLjkwLjAuMC4wLjAuMCxtcDRhLjQwLjIiLCJSRVNPTFVUSU9OIjoiMTQ0MHgyNTYwIiwiRklMVEVSX1JFQVNPTlMiOlsiRlJfRFVBTEZPUk1BVF9JTkNPTVBBVElCTEUiXSwiQVVUSE9SSVpBVElPTl9SRUFTT05TIjpbIkFVVEhaX05PVF9MT0dHRURfSU4iXSwiRlJBTUUtUkFURSI6NTkuOTk5OTkxNjc2NTUxOTE1LCJJVlMtVkFSSUFOVC1TT1VSQ0UiOiJzb3VyY2UifSx7IlNUQUJMRS1WQVJJQU5ULUlEIjoiMTA4MHA2MC1wb3J0cmFpdCIsIklWU19OQU1FIjoiMTA4MHA2MCIsIkJBTkRXSURUSCI6OTAwNTI3NCwiQ09ERUNTIjoiaGV2MS4xLjIuTDE1MC45MC4wLjAuMC4wLjAsbXA0YS40MC4yIiwiUkVTT0xVVElPTiI6IjEwODB4MTAyMCIsIkZJTFRFUl9SRUFTT05TIjpbIkZSX0RVQUxGT1JNQVRfSU5DT01QQVRJQkxFIl0sIkFVVEhPUklaQVRJT05fUkVBU09OUyI6W10sIkZSQU1FLVJBVEUiOjU5Ljk5OTk5MTY3NjU1MTkxNSwiSVZTLVZBUklBTlQtU09VUkNFIjoic291cmNlIn0seyJTVEFCTEUtVkFSSUFOVC1JRCI6ImF1ZGlvX29ubHkiLCJJVlNfTkFNRSI6IkF1ZGlvIE9ubHkiLCJCQU5EV0lEVEgiOjE3OTc1MywiQ09ERUNTIjoibXA0YS40MC4yIiwiUkVTT0xVVElPTiI6IiIsIkZJTFRFUl9SRUFTT05TIjpbIkZSX0FVRElPX0RJU0FMTE9XRUQiXSwiQVVUSE9SSVpBVElPTl9SRUFTT05TIjpbXSwiRlJBTUUtUkFURSI6MCwiSVZTLVZBUklBTlQtU09VUkNFIjoidHJhbnNjb2RlIn1d\"" +
                "\n#EXT-X-TWITCH-INFO:ORIGIN=\"s3\",B=\"false\",REGION=\"NA\",USER-IP=\"255.255.255.255\",SERVING-ID=\"123abc456def789ghi012jkl345mno67\",CLUSTER=\"cloudfront_vod\",USER-COUNTRY=\"US\",MANIFEST-CLUSTER=\"cloudfront_vod\"" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=3443956,CODECS=\"avc1.4D0020,mp4a.40.2\",RESOLUTION=720x1280,FRAME-RATE=59.995,STABLE-VARIANT-ID=\"720p60\",IVS-NAME=\"720p60\",IVS-VARIANT-SOURCE=\"source\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/720p60-portrait/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=1454397,CODECS=\"avc1.4D001F,mp4a.40.2\",RESOLUTION=480x852,FRAME-RATE=29.998,STABLE-VARIANT-ID=\"480p30\",IVS-NAME=\"480p\",IVS-VARIANT-SOURCE=\"source\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/480p30-portrait/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=220328,CODECS=\"mp4a.40.2\",STABLE-VARIANT-ID=\"audio_only\",IVS-NAME=\"Audio Only\",IVS-VARIANT-SOURCE=\"source\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/audio_only/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=708016,CODECS=\"avc1.4D001E,mp4a.40.2\",RESOLUTION=360x640,FRAME-RATE=29.998,STABLE-VARIANT-ID=\"360p30\",IVS-NAME=\"360p\",IVS-VARIANT-SOURCE=\"source\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/360p30-portrait/index-dvr.m3u8" +
                "\n#EXT-X-STREAM-INF:BANDWIDTH=288409,CODECS=\"avc1.4D000C,mp4a.40.2\",RESOLUTION=160x284,FRAME-RATE=29.998,STABLE-VARIANT-ID=\"160p30\",IVS-NAME=\"160p\",IVS-VARIANT-SOURCE=\"source\"" +
                "\nhttps://abc123def456gh.cloudfront.net/123abc456def789ghi01_streamer42_12345678901_1234567890/160p30-portrait/index-dvr.m3u8";

            var m3u8 = M3U8.Parse(EXAMPLE_M3U8);
            m3u8.SortStreamsByQuality();

            Assert.EndsWith("/720p60-portrait/index-dvr.m3u8", m3u8.Streams[0].Path);

            m3u8 = m3u8.WithUnavailableMedia();

            Assert.EndsWith("/chunked/index-dvr.m3u8", m3u8.Streams[0].Path);
            Assert.EndsWith("/1080p60-portrait/index-dvr.m3u8", m3u8.Streams[1].Path);
            Assert.EndsWith("/720p60-portrait/index-dvr.m3u8", m3u8.Streams[2].Path);
        }
    }
}