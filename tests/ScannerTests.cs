using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace FolderSizeExplorer
{
    internal static class ScannerTests
    {
        private static int passed;
        private static int failed;

        private static void Check(bool condition, string name)
        {
            if (condition)
            {
                passed++;
                Console.WriteLine("PASS  " + name);
            }
            else
            {
                failed++;
                Console.WriteLine("FAIL  " + name);
            }
        }

        private static void CheckEqual(object expected, object actual, string name)
        {
            bool ok = object.Equals(expected, actual);
            if (ok)
            {
                passed++;
                Console.WriteLine("PASS  " + name);
            }
            else
            {
                failed++;
                Console.WriteLine("FAIL  " + name + "  (expected: " + expected + ", actual: " + actual + ")");
            }
        }

        private static void WriteFile(string path, int bytes)
        {
            File.WriteAllBytes(path, new byte[bytes]);
        }

        private static int Main()
        {
            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            }
            catch { }

            string root = Path.Combine(Path.GetTempPath(), "FolderSizeExplorerTests_" + Guid.NewGuid().ToString("N"));
            string junction = Path.Combine(root, "link_root");
            bool junctionCreated = false;

            try
            {
                Directory.CreateDirectory(root);
                Directory.CreateDirectory(Path.Combine(root, "sub1", "deep"));
                Directory.CreateDirectory(Path.Combine(root, "sub2", "empty"));
                Directory.CreateDirectory(Path.Combine(root, "empty"));

                WriteFile(Path.Combine(root, "a.bin"), 1000);
                WriteFile(Path.Combine(root, "space name.txt"), 42);
                WriteFile(Path.Combine(root, "zero.txt"), 0);
                WriteFile(Path.Combine(root, "sub1", "b.bin"), 5000);
                WriteFile(Path.Combine(root, "sub1", "deep", "c.bin"), 2500);
                WriteFile(Path.Combine(root, "sub2", "d.bin"), 7000);

                lastProgress = null;
                ScanResult r = Scanner.Scan(root, delegate(ScanProgress p) { lastProgress = p; }, null);

                CheckEqual(15542L, r.TotalBytes, "total bytes");
                CheckEqual(6L, r.TotalFiles, "total files");
                CheckEqual(5L, r.TotalFolders, "total subfolders");
                CheckEqual(0L, r.SkippedCount, "no skipped items");
                CheckEqual(3, r.Root.Children.Count, "root direct subfolders");
                CheckEqual(root, r.RootPath, "root path");
                CheckEqual(Path.GetFileName(root), r.Root.Name, "root name");
                CheckEqual(15542L, r.Root.TotalBytes, "root total matches");
                CheckEqual(1042L, r.Root.OwnBytes, "root own bytes");
                CheckEqual(6L, r.Root.FileCount, "root file count");

                CheckEqual("sub1", r.Root.Children[0].Name, "largest child first");
                CheckEqual(7500L, r.Root.Children[0].TotalBytes, "sub1 total");
                CheckEqual(5000L, r.Root.Children[0].OwnBytes, "sub1 own bytes");
                CheckEqual(2L, r.Root.Children[0].FileCount, "sub1 recursive file count");
                CheckEqual("sub2", r.Root.Children[1].Name, "second child");
                CheckEqual(7000L, r.Root.Children[1].TotalBytes, "sub2 total");
                CheckEqual("empty", r.Root.Children[2].Name, "empty child last");

                CheckEqual("b.bin", r.Root.Children[0].Files[0].Name, "sub1 direct files only");
                CheckEqual(3, r.Root.Files.Count, "no files duplicated into root");
                CheckEqual("space name.txt", r.Root.Files[1].Name, "files sorted by size");
                CheckEqual(42L, r.Root.Files[1].Size, "file size");
                CheckEqual(0L, r.Root.Files[2].Size, "zero byte file kept");
                CheckEqual(Path.Combine(root, "sub1", "deep", "c.bin"), r.Root.Children[0].Children[0].Files[0].FullPath, "full path");

                CheckEqual(5, r.AllFolders.Count, "all folders count");
                CheckEqual("sub1", r.AllFolders[0].Name, "largest folder first");
                CheckEqual(7500L, r.AllFolders[0].TotalBytes, "largest folder size");
                CheckEqual("sub2", r.AllFolders[1].Name, "second largest folder");
                CheckEqual("deep", r.AllFolders[2].Name, "third largest folder");
                Check(r.AllFolders[3].TotalBytes == 0L && r.AllFolders[4].TotalBytes == 0L, "empty folders at end");

                string[] expectedFiles = { "d.bin", "b.bin", "c.bin", "a.bin", "space name.txt", "zero.txt" };
                long[] expectedSizes = { 7000, 5000, 2500, 1000, 42, 0 };
                CheckEqual(6, r.AllFiles.Count, "all files count");
                for (int i = 0; i < expectedFiles.Length; i++)
                {
                    CheckEqual(expectedFiles[i], r.AllFiles[i].Name, "all files order " + i);
                    CheckEqual(expectedSizes[i], r.AllFiles[i].Size, "all files size " + i);
                }

                long sum = 0;
                for (int i = 0; i < r.AllFiles.Count; i++) sum += r.AllFiles[i].Size;
                CheckEqual(r.TotalBytes, sum, "file sizes add up to total");

                Check(lastProgress != null, "progress was reported");
                if (lastProgress != null)
                {
                    CheckEqual(r.TotalFiles, lastProgress.Files, "final progress files");
                    CheckEqual(r.TotalFolders, lastProgress.Folders, "final progress folders");
                    CheckEqual(r.TotalBytes, lastProgress.Bytes, "final progress bytes");
                }

                // Normalization.
                CheckEqual(root, Scanner.NormalizePath("\"" + root + "\""), "quoted path normalized");
                CheckEqual(root, Scanner.NormalizePath(root + Path.DirectorySeparatorChar), "trailing slash removed");
                CheckEqual("", Scanner.NormalizePath("   "), "blank path");

                // Size formatting.
                CheckEqual("0 B", SizeFormat.Bytes(0), "format 0 B");
                CheckEqual("1,023 B", SizeFormat.Bytes(1023), "format bytes");
                CheckEqual("1.00 KB", SizeFormat.Bytes(1024), "format 1 KB");
                CheckEqual("1.50 KB", SizeFormat.Bytes(1536), "format 1.5 KB");
                CheckEqual("10.0 KB", SizeFormat.Bytes(10L * 1024), "format 10 KB");
                CheckEqual("150 KB", SizeFormat.Bytes(150L * 1024), "format 150 KB");
                CheckEqual("1.00 MB", SizeFormat.Bytes(1024L * 1024), "format 1 MB");
                CheckEqual("5.00 MB", SizeFormat.Bytes(5L * 1024 * 1024), "format 5 MB");
                CheckEqual("1.00 GB", SizeFormat.Bytes(1024L * 1024 * 1024), "format 1 GB");
                CheckEqual("1.00 TB", SizeFormat.Bytes(1024L * 1024 * 1024 * 1024), "format 1 TB");

                // Percent formatting.
                CheckEqual("0%", SizeFormat.PercentText(SizeFormat.Percent(0, 100)), "percent zero");
                CheckEqual("50.0%", SizeFormat.PercentText(SizeFormat.Percent(50, 100)), "percent half");
                CheckEqual("100%", SizeFormat.PercentText(SizeFormat.Percent(100, 100)), "percent all");
                CheckEqual("33.3%", SizeFormat.PercentText(SizeFormat.Percent(1, 3)), "percent third");
                CheckEqual("0.10%", SizeFormat.PercentText(SizeFormat.Percent(1, 1000)), "percent small");
                CheckEqual("<0.01%", SizeFormat.PercentText(SizeFormat.Percent(1, 1000000)), "percent tiny");
                CheckEqual("0%", SizeFormat.PercentText(SizeFormat.Percent(10, 0)), "percent total zero");

                // Empty folder.
                string emptyRoot = Path.Combine(root, "empty");
                ScanResult empty = Scanner.Scan(emptyRoot, null, null);
                CheckEqual(0L, empty.TotalBytes, "empty folder bytes");
                CheckEqual(0L, empty.TotalFiles, "empty folder files");
                CheckEqual(0L, empty.TotalFolders, "empty folder subfolders");
                CheckEqual(0, empty.AllFolders.Count, "empty folder list");
                CheckEqual(0, empty.AllFiles.Count, "empty file list");

                // Cancellation.
                bool cancelFlag = false;
                bool cancelled = false;
                try
                {
                    Scanner.Scan(root, delegate(ScanProgress p) { cancelFlag = true; }, delegate { return cancelFlag; });
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }
                Check(cancelled, "scan can be cancelled");

                // Missing folder and file path errors.
                bool missing = false;
                try { Scanner.Scan(Path.Combine(root, "does_not_exist"), null, null); }
                catch (DirectoryNotFoundException) { missing = true; }
                Check(missing, "missing folder throws");

                bool fileAsFolder = false;
                try { Scanner.Scan(Path.Combine(root, "a.bin"), null, null); }
                catch (IOException) { fileAsFolder = true; }
                Check(fileAsFolder, "file path throws");

                // Optional junction test. Junctions normally work without admin rights.
                junctionCreated = TryCreateJunction(junction, root);
                if (junctionCreated)
                {
                    ScanResult withLink = Scanner.Scan(root, null, null);
                    CheckEqual(15542L, withLink.TotalBytes, "junction is not double counted");
                    CheckEqual(6L, withLink.TotalFiles, "junction files are not followed");
                    CheckEqual(5L, withLink.TotalFolders, "junction folders are not followed");
                    CheckEqual(1L, withLink.SkippedCount, "junction counted as skipped");
                }
                else
                {
                    Console.WriteLine("SKIP  junction test (could not create a junction here)");
                }
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("FAIL  unexpected exception: " + ex);
            }
            finally
            {
                if (junctionCreated)
                {
                    try { Directory.Delete(junction, false); }
                    catch { }
                }
                try { Directory.Delete(root, true); }
                catch { }
            }

            Console.WriteLine();
            Console.WriteLine("Passed: " + passed + "  Failed: " + failed);
            return failed == 0 ? 0 : 1;
        }

        private static ScanProgress lastProgress;

        private static bool TryCreateJunction(string linkPath, string targetPath)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "cmd.exe";
                info.Arguments = "/c mklink /J \"" + linkPath + "\" \"" + targetPath + "\"";
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
                using (Process process = Process.Start(info))
                {
                    process.StandardOutput.ReadToEnd();
                    process.StandardError.ReadToEnd();
                    process.WaitForExit(10000);
                    return process.ExitCode == 0 && Directory.Exists(linkPath);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
