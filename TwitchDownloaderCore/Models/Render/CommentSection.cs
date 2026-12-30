using SkiaSharp;

namespace TwitchDownloaderCore.Models.Render
{
    public class CommentSection : IDisposable
    {
        public SKImage Image { get; set; }
        public List<EmotePosition> Emotes { get; set; }
        public int CommentIndex { get; set; }

        public void Dispose()
        {
            Image?.Dispose();
        }
    }
}
