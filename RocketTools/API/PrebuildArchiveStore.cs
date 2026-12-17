using System;
using System.IO;
using System.IO.Compression;

namespace RocketTools.API
{
    internal static class PrebuildArchiveStore
    {
        internal static void DeleteArchives(string directory, string keepFileName = null)
        {
            if (keepFileName != null)
            {
                if (Path.GetFileName(keepFileName) != keepFileName || !IsArchiveName(keepFileName))
                    throw new ArgumentException("Invalid prebuild archive name.", "keepFileName");
                var keepPath = Path.Combine(directory, keepFileName);
                using (var archive = ZipFile.OpenRead(keepPath))
                {
                    foreach (var entry in archive.Entries)
                    {
                        if (entry.FullName.Length == 0) throw new InvalidDataException("Invalid prebuild archive entry.");
                    }
                }
            }
            else if (!Directory.Exists(directory)) return;

            foreach (var path in Directory.GetFiles(directory))
            {
                var name = Path.GetFileName(path);
                if (IsArchiveName(name) && !String.Equals(name, keepFileName, StringComparison.OrdinalIgnoreCase))
                    File.Delete(path);
            }
        }

        internal static bool IsArchiveName(string name)
        {
            if (!name.StartsWith("DNN_Prebuild_", StringComparison.OrdinalIgnoreCase)) return false;
            var extension = Path.GetExtension(name);
            return extension.Length == 0 || String.Equals(extension, ".zip", StringComparison.OrdinalIgnoreCase);
        }
    }
}
