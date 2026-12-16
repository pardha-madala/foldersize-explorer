using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace FolderSizeExplorer
{
    // Test helper: renders the real form off-screen and saves bitmap images.
    // Usage:
    //   UiRender --empty <output-prefix>
    //   UiRender <folder> <output-prefix> [min]
    internal static class UiRender
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("usage: UiRender --empty <output-prefix>");
                Console.Error.WriteLine("       UiRender <folder> <output-prefix> [min]");
                return 2;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args[0] == "--empty")
            {
                using (MainForm form = ShowOffscreen(""))
                {
                    Pump(350);
                    Capture(form, args[1] + "-empty.png");
                    form.Close();
                    Application.DoEvents();
                }
                return 0;
            }

            string folder = args[0];
            string prefix = args[1];
            bool minSize = args.Length > 2 && args[2] == "min";

            using (MainForm form = ShowOffscreen(folder))
            {
                FieldInfo scanningField = typeof(MainForm).GetField("isScanning", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo resultField = typeof(MainForm).GetField("result", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo messageField = typeof(MainForm).GetField("noResultMessage", BindingFlags.Instance | BindingFlags.NonPublic);

                DateTime start = DateTime.UtcNow;
                DateTime deadline = start.AddSeconds(30);
                bool sawScanning = false;

                while (DateTime.UtcNow < deadline)
                {
                    Application.DoEvents();
                    bool scanning = (bool)scanningField.GetValue(form);
                    if (scanning) sawScanning = true;
                    bool hasResult = resultField.GetValue(form) != null;
                    string message = (string)messageField.GetValue(form);
                    if (sawScanning && !scanning) break;
                    if (!sawScanning && !scanning && (hasResult || !string.IsNullOrEmpty(message))) break;
                    if (!sawScanning && !scanning && (DateTime.UtcNow - start).TotalMilliseconds > 1200 && hasResult) break;
                    Thread.Sleep(10);
                }

                Pump(300);

                object finalResult = resultField.GetValue(form);
                Console.WriteLine("result present: " + (finalResult != null) + "; message: " + ((string)messageField.GetValue(form) ?? ""));
                if (finalResult == null)
                {
                    form.Close();
                    return 1;
                }

                DumpResult(finalResult);

                if (minSize)
                {
                    form.Size = form.MinimumSize;
                    Pump(250);
                    Console.WriteLine("size set to minimum: " + form.Width + "x" + form.Height);
                }

                MethodInfo switchView = typeof(MainForm).GetMethod("SwitchView", BindingFlags.Instance | BindingFlags.NonPublic);
                string[] names = { "folders", "largest-folders", "all-files" };

                for (int view = 0; view < 3; view++)
                {
                    switchView.Invoke(form, new object[] { view });
                    Pump(200);
                    DumpLists(form);
                    Capture(form, prefix + "-" + names[view] + ".png");
                }

                switchView.Invoke(form, new object[] { 0 });
                MethodInfo showInTree = typeof(MainForm).GetMethod("ShowFolderInTree", BindingFlags.Instance | BindingFlags.NonPublic);
                IList allFolders = finalResult.GetType().GetField("AllFolders").GetValue(finalResult) as IList;
                if (allFolders != null && allFolders.Count > 1)
                {
                    object chosen = null;
                    for (int i = 0; i < allFolders.Count; i++)
                    {
                        object candidate = allFolders[i];
                        string name = candidate.GetType().GetField("Name").GetValue(candidate) as string;
                        IList files = candidate.GetType().GetField("Files").GetValue(candidate) as IList;
                        IList children = candidate.GetType().GetField("Children").GetValue(candidate) as IList;
                        if (name == "Photos" && files != null && files.Count > 0 && children != null && children.Count > 0)
                        {
                            chosen = candidate;
                            break;
                        }
                    }
                    if (chosen == null) chosen = allFolders[Math.Min(2, allFolders.Count - 1)];
                    showInTree.Invoke(form, new object[] { chosen });
                    Pump(200);
                    Capture(form, prefix + "-folders-nested.png");
                }

                form.Close();
                Application.DoEvents();
            }
            return 0;
        }

        private static MainForm ShowOffscreen(string folder)
        {
            MainForm form = new MainForm(folder);
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-32000, -32000);
            form.ShowInTaskbar = false;
            form.Show();
            return form;
        }

        private static void Pump(int milliseconds)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (DateTime.UtcNow < end)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
        }

        private static void DumpLists(MainForm form)
        {
            string[] names = { "allFoldersList", "allFilesList", "detailFoldersList", "detailFilesList" };
            for (int i = 0; i < names.Length; i++)
            {
                ListView lv = typeof(MainForm).GetField(names[i], BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form) as ListView;
                if (lv == null) continue;
                int sum = 0;
                string widths = "";
                for (int c = 0; c < lv.Columns.Count; c++)
                {
                    sum += lv.Columns[c].Width;
                    if (c > 0) widths += ",";
                    widths += lv.Columns[c].Width;
                }
                Console.WriteLine(names[i] + ": visible=" + lv.Visible + " client=" + lv.ClientSize.Width + "x" + lv.ClientSize.Height + " items=" + lv.VirtualListSize + " widths=[" + widths + "] sum=" + sum);
            }
        }

        private static void DumpResult(object scan)
        {
            Type t = scan.GetType();
            Console.WriteLine("total bytes: " + t.GetField("TotalBytes").GetValue(scan));
            Console.WriteLine("total files: " + t.GetField("TotalFiles").GetValue(scan));
            Console.WriteLine("total folders: " + t.GetField("TotalFolders").GetValue(scan));
            Console.WriteLine("skipped: " + t.GetField("SkippedCount").GetValue(scan));
            IList folders = t.GetField("AllFolders").GetValue(scan) as IList;
            IList files = t.GetField("AllFiles").GetValue(scan) as IList;
            Console.WriteLine("all folders listed: " + (folders != null ? folders.Count : -1));
            Console.WriteLine("all files listed: " + (files != null ? files.Count : -1));
        }

        private static void Capture(Form form, string path)
        {
            using (Bitmap bmp = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                bmp.Save(path, ImageFormat.Png);
                Console.WriteLine("wrote " + path + " (" + bmp.Width + "x" + bmp.Height + ")");
            }
        }
    }
}
