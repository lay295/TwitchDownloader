using SkiaSharp;

namespace TwitchDownloaderCore.Models.Render
{
    public class UpdateFrame : IDisposable
    {
        public SKBitmap Image { get; set; }
        public DisposableList<CommentSection> Comments { get; set; } = [];
        public int CommentIndex { get; set; }

        public void Dispose()
        {
            Image?.Dispose();
            Comments?.Dispose();
        }
    }
}
