using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;

namespace TwitchDownloaderWPF.Services
{
    public static class FileService
    {
        [SupportedOSPlatform("windows")]
        public static void OpenExplorerForFile(FileInfo fileInfo)
        {
            var directoryInfo = fileInfo.Directory;
            if (directoryInfo is null || !directoryInfo.Exists)
            {
                return;
            }

            fileInfo.Refresh();

            // Explorer cannot select files whose full path exceeds MAX_PATH, even with LongPathsEnabled: 1
            const int MAX_SELECT_PATH_LENGTH = 260;
            var canSelectFile = fileInfo.Exists && fileInfo.FullName.Length < MAX_SELECT_PATH_LENGTH;
            var args = canSelectFile
                ? $"/select,\"{fileInfo.FullName}\""
                : $"\"{directoryInfo.FullName}\"";

            Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                Arguments = args,
                UseShellExecute = false
            });
        }
    }
}