using System;
using System.Windows.Forms;

namespace FolderSizeExplorer
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string initialPath = (args != null && args.Length > 0) ? args[0] : "";
            Application.Run(new MainForm(initialPath));
        }
    }
}
