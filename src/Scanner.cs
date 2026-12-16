using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;

namespace FolderSizeExplorer
{
    public static class Scanner
    {
        private static readonly string[] NoPaths = new string[0];
        private const int MaxSkippedSamples = 50;

        private sealed class Frame
        {
            public FolderNode Node;
            public string[] Dirs;
            public string[] Files;
            public int DirIndex;
            public int FileIndex;
        }

        public static string NormalizePath(string input)
        {
            if (input == null) return "";
            string p = input.Trim().Trim('"').Trim();
            if (p.Length == 0) return "";
            p = Environment.ExpandEnvironmentVariables(p);
            p = Path.GetFullPath(p);
            string root = Path.GetPathRoot(p);
            if (!string.IsNullOrEmpty(root) && p.Length > root.Length)
            {
                p = p.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            return p;
        }

        // Scans rootPath and returns all file and folder sizes.
        // Unreadable items and folder links are skipped so the scan can continue.
        public static ScanResult Scan(string rootPath, Action<ScanProgress> progress, Func<bool> isCancelled)
        {
            string path = NormalizePath(rootPath);
            if (path.Length == 0) throw new ArgumentException("No folder path was given.");

            if (!Directory.Exists(path))
            {
                if (File.Exists(path)) throw new IOException("That path is a file, not a folder.");
                throw new DirectoryNotFoundException("The folder does not exist: " + path);
            }

            Stopwatch stopwatch = Stopwatch.StartNew();

            string rootName = Path.GetFileName(path);
            if (string.IsNullOrEmpty(rootName)) rootName = path;

            FolderNode root = new FolderNode();
            root.Name = rootName;
            root.FullPath = path;
            root.Parent = null;

            List<FolderNode> allFolders = new List<FolderNode>();
            List<FileEntry> allFiles = new List<FileEntry>();
            List<string> skippedSamples = new List<string>();

            long totalBytes = 0;
            long totalFiles = 0;
            long totalFolders = 0;
            long skipped = 0;
            long lastReport = -1000;

            Action<string, bool> report = delegate(string currentPath, bool force)
            {
                if (progress == null) return;
                long now = stopwatch.ElapsedMilliseconds;
                if (!force && now - lastReport < 120) return;
                lastReport = now;

                ScanProgress p = new ScanProgress();
                p.CurrentPath = currentPath;
                p.Bytes = totalBytes;
                p.Files = totalFiles;
                p.Folders = totalFolders;
                p.Skipped = skipped;
                p.Elapsed = stopwatch.Elapsed;
                progress(p);
            };

            Frame first = OpenFrame(root, true, ref skipped, skippedSamples);
            Stack<Frame> stack = new Stack<Frame>();
            stack.Push(first);

            report(path, true);

            while (stack.Count > 0)
            {
                if (isCancelled != null && isCancelled()) throw new OperationCanceledException();

                Frame frame = stack.Peek();

                if (frame.FileIndex < frame.Files.Length)
                {
                    string filePath = frame.Files[frame.FileIndex++];

                    try
                    {
                        FileInfo info = new FileInfo(filePath);

                        // A file link is not counted. Its target may be counted again elsewhere.
                        if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            skipped++;
                            AddSample(skippedSamples, filePath);
                        }
                        else
                        {
                            long length = info.Length;
                            FileEntry entry = new FileEntry();
                            entry.Name = info.Name;
                            entry.DirectoryPath = frame.Node.FullPath;
                            entry.Size = length;

                            frame.Node.Files.Add(entry);
                            frame.Node.OwnBytes += length;
                            frame.Node.TotalBytes += length;
                            frame.Node.FileCount++;

                            totalBytes += length;
                            totalFiles++;
                            allFiles.Add(entry);
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!IsRecoverable(ex)) throw;
                        skipped++;
                        AddSample(skippedSamples, filePath);
                    }

                    report(frame.Node.FullPath, false);
                }
                else if (frame.DirIndex < frame.Dirs.Length)
                {
                    string dirPath = frame.Dirs[frame.DirIndex++];

                    try
                    {
                        DirectoryInfo info = new DirectoryInfo(dirPath);

                        // Do not follow folder links. They can loop, and their target is counted on its own.
                        if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            skipped++;
                            AddSample(skippedSamples, dirPath);
                            continue;
                        }

                        FolderNode child = new FolderNode();
                        child.Name = info.Name;
                        child.FullPath = dirPath;
                        child.Parent = frame.Node;

                        frame.Node.Children.Add(child);
                        allFolders.Add(child);
                        totalFolders++;

                        Frame childFrame = OpenFrame(child, false, ref skipped, skippedSamples);
                        stack.Push(childFrame);
                    }
                    catch (Exception ex)
                    {
                        if (!IsRecoverable(ex)) throw;
                        skipped++;
                        AddSample(skippedSamples, dirPath);
                    }

                    report(frame.Node.FullPath, false);
                }
                else
                {
                    stack.Pop();

                    if (frame.Node.Parent != null)
                    {
                        frame.Node.Parent.TotalBytes += frame.Node.TotalBytes;
                        frame.Node.Parent.FileCount += frame.Node.FileCount;
                    }
                }
            }

            SortTree(root);
            allFolders.Sort(CompareFolders);
            allFiles.Sort(CompareFiles);

            stopwatch.Stop();

            ScanResult result = new ScanResult();
            result.RootPath = path;
            result.Root = root;
            result.TotalBytes = root.TotalBytes;
            result.TotalFiles = root.FileCount;
            result.TotalFolders = totalFolders;
            result.SkippedCount = skipped;
            result.Elapsed = stopwatch.Elapsed;
            result.AllFolders = allFolders;
            result.AllFiles = allFiles;
            result.SkippedSamples = skippedSamples;

            report(path, true);
            return result;
        }

        private static Frame OpenFrame(FolderNode node, bool isRoot, ref long skipped, List<string> skippedSamples)
        {
            string[] dirs = null;
            string[] files = null;
            int errors = 0;

            try
            {
                dirs = Directory.GetDirectories(node.FullPath);
            }
            catch (Exception ex)
            {
                if (!IsRecoverable(ex)) throw;
                errors++;
            }

            try
            {
                files = Directory.GetFiles(node.FullPath);
            }
            catch (Exception ex)
            {
                if (!IsRecoverable(ex)) throw;
                errors++;
            }

            if (errors > 0)
            {
                if (isRoot && errors == 2)
                {
                    if (!Directory.Exists(node.FullPath))
                    {
                        throw new DirectoryNotFoundException("The folder no longer exists: " + node.FullPath);
                    }
                    throw new UnauthorizedAccessException("Windows denied access to this folder.");
                }

                skipped++;
                AddSample(skippedSamples, node.FullPath);
            }

            Frame frame = new Frame();
            frame.Node = node;
            frame.Dirs = dirs != null ? dirs : NoPaths;
            frame.Files = files != null ? files : NoPaths;
            return frame;
        }

        private static bool IsRecoverable(Exception ex)
        {
            return ex is UnauthorizedAccessException
                || ex is IOException
                || ex is SecurityException
                || ex is NotSupportedException
                || ex is ArgumentException;
        }

        private static void AddSample(List<string> samples, string path)
        {
            if (samples.Count < MaxSkippedSamples) samples.Add(path);
        }

        private static void SortTree(FolderNode root)
        {
            Stack<FolderNode> stack = new Stack<FolderNode>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                FolderNode node = stack.Pop();
                if (node.Children.Count > 1) node.Children.Sort(CompareFolders);
                if (node.Files.Count > 1) node.Files.Sort(CompareFiles);
                for (int i = 0; i < node.Children.Count; i++) stack.Push(node.Children[i]);
            }
        }

        private static int CompareFolders(FolderNode a, FolderNode b)
        {
            int c = b.TotalBytes.CompareTo(a.TotalBytes);
            if (c != 0) return c;
            c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            return string.Compare(a.FullPath, b.FullPath, StringComparison.OrdinalIgnoreCase);
        }

        private static int CompareFiles(FileEntry a, FileEntry b)
        {
            int c = b.Size.CompareTo(a.Size);
            if (c != 0) return c;
            c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            return string.Compare(a.DirectoryPath, b.DirectoryPath, StringComparison.OrdinalIgnoreCase);
        }
    }
}
