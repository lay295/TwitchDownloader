using System.Diagnostics;
using TwitchDownloaderCore.Interfaces;

namespace TwitchDownloaderCore.Tools
{
    public static class DriveHelper
    {
        public static DriveInfo GetOutputDrive(string outputPath)
        {
            var path = Path.GetFullPath(outputPath);
            var comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            DriveInfo outputDrive = null;
            var longestMatch = -1;
            foreach (var drive in DriveInfo.GetDrives())
            {
                var mount = Path.TrimEndingDirectorySeparator(drive.Name);

                if (!path.StartsWith(mount, comparison))
                    continue;

                var isBoundary = path.Length == mount.Length
                                 || Path.EndsInDirectorySeparator(mount) // Needed for '/' on Linux
                                 || path[mount.Length] == Path.DirectorySeparatorChar
                                 || path[mount.Length] == Path.AltDirectorySeparatorChar;

                if (isBoundary && mount.Length > longestMatch)
                {
                    outputDrive = drive;
                    longestMatch = mount.Length;
                }
            }

            return outputDrive ?? DriveInfo.GetDrives()[0];
        }

        /// <summary>
        /// Blocks the thread until the <paramref name="drive"/> is ready.
        /// Mostly only needed by slow USB drives or hard drives getting pegged at 100% by other processes.
        /// </summary>
        public static void WaitForDrive(DriveInfo drive, ITaskLogger logger)
        {
            var waitStart = Stopwatch.GetTimestamp();
            var logMillis = 250d;
            while (!drive.IsReady)
            {
                var millis = Stopwatch.GetElapsedTime(waitStart).TotalMilliseconds;
                if (millis >= logMillis)
                {
                    logger.LogInfo($"Waiting for output drive ({millis:F0}ms)");
                    logMillis += 250;
                }

                Thread.Sleep(10);

                if (millis >= 10_000)
                {
                    throw new DriveNotFoundException("The output drive disconnected for 10 or more consecutive seconds.");
                }
            }
        }
    }
}