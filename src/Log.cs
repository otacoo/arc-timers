using System;
using System.IO;
using System.Text;

namespace ArcTimers
{
    internal static class Log
    {
        private static readonly object Sync = new object();

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message)
        {
            Write("ERROR", message);
        }

        public static void Error(string message, Exception exception)
        {
            Write("ERROR", message + Environment.NewLine + exception);
        }

        private static void Write(string level, string message)
        {
            lock (Sync)
            {
                try
                {
                    Directory.CreateDirectory(AppPaths.DataDirectory);
                    string path = AppPaths.LogFile;
                    var info = new FileInfo(path);
                    if (info.Exists && info.Length > 512 * 1024)
                    {
                        string oldPath = path + ".old";
                        try
                        {
                            if (File.Exists(oldPath))
                            {
                                File.Delete(oldPath);
                            }

                            File.Move(path, oldPath);
                        }
                        catch
                        {
                            // Logging must never take the app down.
                        }
                    }

                    string line = string.Format(
                        "{0:yyyy-MM-dd HH:mm:ss} [{1}] {2}{3}",
                        DateTime.Now,
                        level,
                        message,
                        Environment.NewLine);
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
                catch
                {
                    // Logging must never take the app down.
                }
            }
        }
    }
}
