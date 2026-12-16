using System;
using System.Collections.Generic;
using System.IO;

namespace FolderSizeExplorer
{
    public sealed class FileEntry
    {
        public string Name;
        public string DirectoryPath;
        public long Size;

        public string FullPath
        {
            get { return Path.Combine(DirectoryPath, Name); }
        }
    }

    public sealed class FolderNode
    {
        public string Name;
        public string FullPath;
        public FolderNode Parent;

        // Size of all files in this folder and in all folders below it.
        public long TotalBytes;

        // Size of files directly in this folder.
        public long OwnBytes;

        // Number of files in this folder and in all folders below it.
        public long FileCount;

        public List<FolderNode> Children = new List<FolderNode>();
        public List<FileEntry> Files = new List<FileEntry>();
    }

    public sealed class ScanProgress
    {
        public string CurrentPath;
        public long Bytes;
        public long Files;
        public long Folders;
        public long Skipped;
        public TimeSpan Elapsed;
    }

    public sealed class ScanResult
    {
        public string RootPath;
        public FolderNode Root;
        public long TotalBytes;
        public long TotalFiles;

        // Subfolders below the scanned folder. The scanned folder itself is not counted.
        public long TotalFolders;
        public long SkippedCount;
        public TimeSpan Elapsed;

        // All subfolders, largest first.
        public List<FolderNode> AllFolders;

        // All files, largest first.
        public List<FileEntry> AllFiles;

        public List<string> SkippedSamples;
    }
}
