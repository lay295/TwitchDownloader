using System.Runtime.CompilerServices;
using SkiaSharp;
using TwitchDownloaderCore.Models;
using TwitchDownloaderCore.Models.Render;
using TwitchDownloaderCore.Options;
using TwitchDownloaderCore.TwitchObjects;

namespace TwitchDownloaderCore.Tests.RenderTests
{
    public class UsernameRenderingTests
    {
        [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "GetInterTypeface")]
        private static extern SKTypeface GetInterTypeface(ChatRenderer? _, SKFontStyle style);

        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "nameFont")]
        private static extern ref SKPaint GetNameFont(ChatRenderer renderer);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "DrawUsername")]
        private static extern void DrawUsername(ChatRenderer renderer, Comment comment, List<SectionImage> sections,
            ref Point position, Point defaultPosition, bool appendColon, SKColor? colorOverride, int commentIndex);

        [Fact]
        public void DrawUsernameUsesConfiguredFontWhenItSupportsAccentedName()
        {
            var options = new ChatRenderOptions { ChatWidth = 600, UsernameFontScale = 2 };
            using var typeface = GetInterTypeface(null, SKFontStyle.Bold);
            using var renderer = new ChatRenderer(options, StubTaskProgress.Instance);
            using var section = new SectionImage(options.ChatWidth, options.SectionHeight);
            var nameFont = GetNameFont(renderer);
            nameFont.Typeface = typeface;

            const string username = "Élise";
            Assert.True(nameFont.ContainsGlyphs(username));
            var comment = new Comment { commenter = new Commenter { display_name = username } };
            var position = new Point();

            DrawUsername(renderer, comment, [section], ref position, default, true, SKColors.White, 0);

            var expectedWidth = (int)Math.Floor(nameFont.MeasureText(username + ":") + options.WordSpacing);
            Assert.Equal(expectedWidth, position.X);
        }
    }
}
