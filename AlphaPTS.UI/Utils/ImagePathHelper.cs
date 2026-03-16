using System;
using System.IO;

namespace AlphaPTS.UI.Utils
{
    internal static class ImagePathHelper
    {
        public static string ResolvePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            path = path.Trim().Replace('/', '\\');

            // ✅ MUTLAK YOL KONTROLÜ (database'de C:\Resimler\... şeklinde varsa)
            if (Path.IsPathRooted(path) && path.Contains(":\\"))
            {
                if (File.Exists(path))
                    return path;
                // Mutlak yol belirtilmiş ama dosya yok, diğer yolları dene
            }

            if (Path.IsPathRooted(path))
            {
                // Handles cases like "\Resimler\2026\..." which are rooted but have no drive letter.
                // Treat these as app-relative paths (common when paths are stored starting with '/').
                var pathRoot = Path.GetPathRoot(path);
                if (string.Equals(pathRoot, "\\", StringComparison.Ordinal))
                {
                    path = path.TrimStart('\\');
                }
                else
                {
                    return path;
                }
            }

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;

            // 1) Relative to base directory (installed layouts)
            var candidate = Path.GetFullPath(Path.Combine(baseDir, path));
            if (File.Exists(candidate))
                return candidate;

            // 2) Relative to a folder that contains "Resimler" (repo/dev layouts)
            var root = FindAncestorContainingFolder(baseDir, "Resimler");
            if (!string.IsNullOrEmpty(root))
            {
                candidate = Path.GetFullPath(Path.Combine(root, path));
                if (File.Exists(candidate))
                    return candidate;
            }

            return candidate;
        }

        public static string ResolveExistingPath(string path)
        {
            var resolved = ResolvePath(path);
            return !string.IsNullOrWhiteSpace(resolved) && File.Exists(resolved) ? resolved : null;
        }

        private static string FindAncestorContainingFolder(string startDir, string folderName)
        {
            try
            {
                var dir = new DirectoryInfo(startDir);
                for (int i = 0; i < 10 && dir != null; i++)
                {
                    var candidate = Path.Combine(dir.FullName, folderName);
                    if (Directory.Exists(candidate))
                        return dir.FullName;

                    dir = dir.Parent;
                }
            }
            catch
            {
                // ignore
            }

            return null;
        }
    }
}
