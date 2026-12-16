using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace FolderSizeExplorer
{
    // Flow test inside a real message loop: cancel a scan, scan again, then close during a scan.
    // The form is kept off-screen so it does not disturb the desktop.
    // Usage: UiFlow <folder>
    internal static class UiFlow
    {
        private static int failed;
        private static MainForm form;
        private static System.Windows.Forms.Timer timer;
        private static int state;
        private static DateTime deadline;

        private static FieldInfo scanningField;
        private static FieldInfo resultField;
        private static FieldInfo workerField;
        private static FieldInfo messageField;
        private static MethodInfo startScan;
        private static MethodInfo requestCancel;

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.Error.WriteLine("usage: UiFlow <folder>");
                return 2;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            form = new MainForm("");
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-32000, -32000);
            form.ShowInTaskbar = false;

            InputBox pathInput = typeof(MainForm).GetField("pathInput", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form) as InputBox;
            pathInput.Text = args[0];

            scanningField = typeof(MainForm).GetField("isScanning", BindingFlags.Instance | BindingFlags.NonPublic);
            resultField = typeof(MainForm).GetField("result", BindingFlags.Instance | BindingFlags.NonPublic);
            workerField = typeof(MainForm).GetField("worker", BindingFlags.Instance | BindingFlags.NonPublic);
            messageField = typeof(MainForm).GetField("noResultMessage", BindingFlags.Instance | BindingFlags.NonPublic);
            startScan = typeof(MainForm).GetMethod("StartScan", BindingFlags.Instance | BindingFlags.NonPublic);
            requestCancel = typeof(MainForm).GetMethod("RequestCancel", BindingFlags.Instance | BindingFlags.NonPublic);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 25;
            timer.Tick += Tick;
            deadline = DateTime.UtcNow.AddSeconds(90);
            state = 0;
            timer.Start();

            Application.Run(form);

            timer.Stop();
            timer.Dispose();

            if (state == 3)
            {
                Check(form.IsDisposed, "window closes while a scan is running");
            }
            else
            {
                Check(false, "flow did not complete (state " + state + ")");
            }

            form.Dispose();
            Console.WriteLine(failed == 0 ? "UiFlow: all checks passed" : "UiFlow: " + failed + " check(s) failed");
            return failed == 0 ? 0 : 1;
        }

        private static void Tick(object sender, EventArgs e)
        {
            try
            {
                if (DateTime.UtcNow > deadline)
                {
                    Check(false, "flow timed out in state " + state);
                    timer.Stop();
                    if (!form.IsDisposed) form.Close();
                    return;
                }

                if (form.IsDisposed)
                {
                    timer.Stop();
                    return;
                }

                bool scanning = (bool)scanningField.GetValue(form);
                object result = resultField.GetValue(form);
                object worker = workerField.GetValue(form);

                if (state == 0)
                {
                    // Start a scan and cancel it at once.
                    startScan.Invoke(form, null);
                    requestCancel.Invoke(form, null);
                    state = 1;
                    return;
                }

                if (state == 1)
                {
                    if (!scanning && worker == null)
                    {
                        string message = (string)messageField.GetValue(form) ?? "";
                        Check(result == null, "cancel leaves no partial result");
                        Check(message == "Scan cancelled.", "cancel message is shown (got: " + message + ")");

                        // Scan the same folder again after cancelling.
                        startScan.Invoke(form, null);
                        state = 2;
                    }
                    return;
                }

                if (state == 2)
                {
                    if (!scanning && worker == null && result != null)
                    {
                        Type t = result.GetType();
                        long files = (long)t.GetField("TotalFiles").GetValue(result);
                        long bytes = (long)t.GetField("TotalBytes").GetValue(result);
                        Console.WriteLine("rescan total files: " + files + ", total bytes: " + bytes);
                        Check(files > 0, "scan works again after a cancel");
                        Check((string)messageField.GetValue(form) == "", "cancel message is cleared after success");

                        // Start a scan and close the window while it is running.
                        state = 3;
                        startScan.Invoke(form, null);
                        form.Close();
                    }
                    return;
                }
            }
            catch (Exception ex)
            {
                Check(false, "unexpected error: " + ex);
                timer.Stop();
                if (!form.IsDisposed) form.Close();
            }
        }

        private static void Check(bool condition, string name)
        {
            Console.WriteLine((condition ? "PASS  " : "FAIL  ") + name);
            if (!condition) failed++;
        }
    }
}
