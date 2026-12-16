using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace FolderSizeExplorer
{
    public sealed class MainForm : Form
    {
        private InputBox pathInput;
        private FlatButton browseButton;
        private FlatButton scanButton;
        private FlatButton cancelButton;
        private SummaryStrip summaryStrip;
        private Panel pathBar;
        private Panel viewBar;
        private Panel contentHost;
        private Panel viewFolders;
        private Panel viewFoldersRank;
        private Panel viewFilesRank;
        private FlatButton btnViewFolders;
        private FlatButton btnViewFoldersRank;
        private FlatButton btnViewFilesRank;
        private Label viewHint;
        private FolderTreeView tree;
        private Label treeEmptyLabel;
        private TreeNode hoverNode;
        private TableLayoutPanel rightLayout;
        private SectionHeader subfoldersHeader;
        private SectionHeader filesHeader;
        private FolderDetailHeader detailHeader;
        private ViewListView detailFoldersList;
        private ViewListView detailFilesList;
        private ViewListView allFoldersList;
        private ViewListView allFilesList;
        private Label detailFoldersEmpty;
        private Label detailFilesEmpty;
        private Label allFoldersEmpty;
        private Label allFilesEmpty;
        private StatusBarControl statusBar;
        private ToolTip toolTip;

        private BackgroundWorker worker;
        private ScanResult result;
        private FolderNode selectedFolder;
        private List<FolderNode> detailFolders = new List<FolderNode>();
        private List<FileEntry> detailFiles = new List<FileEntry>();
        private int currentView;
        private bool isScanning;
        private bool closeAfterCancel;
        private bool autoScan;
        private string initialStartPath = "";
        private string scanningPath = "";
        private string noResultMessage = "";

        public MainForm(string initialPath)
        {
            Text = "Folder Size Explorer";
            BackColor = Theme.Window;
            ForeColor = Theme.Text;
            Font = Theme.UiFont(9.5f);
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            string defaultDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(defaultDir)) defaultDir = Environment.CurrentDirectory;

            if (!string.IsNullOrEmpty(initialPath))
            {
                string normalized = "";
                try { normalized = Scanner.NormalizePath(initialPath); }
                catch { }
                if (normalized.Length > 0 && Directory.Exists(normalized))
                {
                    initialStartPath = normalized;
                    autoScan = true;
                }
                else
                {
                    initialStartPath = initialPath.Trim();
                }
            }
            else
            {
                initialStartPath = defaultDir;
            }

            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            int minW = Math.Min(Dpi.Px(940), workArea.Width);
            int minH = Math.Min(Dpi.Px(660), workArea.Height);
            MinimumSize = new Size(minW, minH);

            int width = Math.Min(Dpi.Px(1240), workArea.Width - Dpi.Px(40));
            int height = Math.Min(Dpi.Px(840), workArea.Height - Dpi.Px(40));
            if (width < minW) width = minW;
            if (height < minH) height = minH;
            Size = new Size(width, height);

            BuildLayout();

            pathInput.Text = initialStartPath;
            toolTip = new ToolTip();
            toolTip.InitialDelay = 350;
            toolTip.ReshowDelay = 100;
            toolTip.SetToolTip(pathInput, "Type or paste a folder path, then click Scan.");
            toolTip.SetToolTip(browseButton, "Choose a folder");
            toolTip.SetToolTip(scanButton, "Scan this folder (F5)");
            toolTip.SetToolTip(cancelButton, "Stop the scan (Esc)");

            UpdateDetails(null);
            UpdateOverlays();
            SwitchView(0);
            statusBar.SetText("Ready. Choose a folder and click Scan.", "Results are sorted largest first");
        }

        private void BuildLayout()
        {
            HeaderPanel header = new HeaderPanel();
            header.Dock = DockStyle.Fill;
            header.Margin = Padding.Empty;

            pathBar = new Panel();
            pathBar.Dock = DockStyle.Fill;
            pathBar.Margin = Padding.Empty;
            pathBar.BackColor = Theme.Window;

            pathInput = new InputBox();
            pathInput.Height = Dpi.Px(40);
            pathInput.Box.KeyDown += PathBoxKeyDown;
            pathBar.Controls.Add(pathInput);

            browseButton = Theme.SecondaryButton("Browse...");
            scanButton = Theme.PrimaryButton("Scan");
            cancelButton = Theme.SecondaryButton("Cancel");
            cancelButton.Enabled = false;

            browseButton.Click += delegate { BrowseFolder(); };
            scanButton.Click += delegate { StartScan(); };
            cancelButton.Click += delegate { RequestCancel(); };

            pathBar.Controls.Add(browseButton);
            pathBar.Controls.Add(scanButton);
            pathBar.Controls.Add(cancelButton);
            pathBar.Resize += delegate { LayoutPathBar(); };

            summaryStrip = new SummaryStrip();
            summaryStrip.Dock = DockStyle.Fill;
            summaryStrip.Margin = Padding.Empty;

            viewBar = new Panel();
            viewBar.Dock = DockStyle.Fill;
            viewBar.Margin = Padding.Empty;
            viewBar.BackColor = Theme.Window;

            btnViewFolders = Theme.SegmentButton("Folders");
            btnViewFoldersRank = Theme.SegmentButton("Largest folders");
            btnViewFilesRank = Theme.SegmentButton("All files");
            btnViewFolders.Click += delegate { SwitchView(0); };
            btnViewFoldersRank.Click += delegate { SwitchView(1); };
            btnViewFilesRank.Click += delegate { SwitchView(2); };

            viewHint = new Label();
            viewHint.AutoSize = false;
            viewHint.AutoEllipsis = true;
            viewHint.BackColor = Theme.Window;
            viewHint.ForeColor = Theme.Muted;
            viewHint.Font = Theme.UiFont(9f);
            viewHint.TextAlign = ContentAlignment.MiddleRight;

            viewBar.Controls.Add(btnViewFolders);
            viewBar.Controls.Add(btnViewFoldersRank);
            viewBar.Controls.Add(btnViewFilesRank);
            viewBar.Controls.Add(viewHint);
            viewBar.Resize += delegate { LayoutViewBar(); };

            contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.Margin = Padding.Empty;
            contentHost.BackColor = Theme.Window;
            contentHost.Padding = new Padding(Dpi.Px(16), Dpi.Px(2), Dpi.Px(16), Dpi.Px(10));

            allFoldersList = CreateListView(
                new string[] { "#", "Folder", "Total size", "% of total", "Files" },
                new bool[] { false, false, true, true, true });
            allFoldersEmpty = MakeEmptyLabel("No scan yet.");
            allFoldersList.RetrieveVirtualItem += AllFoldersRetrieve;
            allFoldersList.ItemActivate += AllFoldersActivate;
            allFoldersList.Resize += delegate { LayoutAllFoldersColumns(); };
            allFoldersList.VisibleChanged += delegate { if (allFoldersList.Visible) LayoutAllFoldersColumns(); };

            allFilesList = CreateListView(
                new string[] { "#", "File", "Folder", "Size", "% of total" },
                new bool[] { false, false, false, true, true });
            allFilesEmpty = MakeEmptyLabel("No scan yet.");
            allFilesList.RetrieveVirtualItem += AllFilesRetrieve;
            allFilesList.ItemActivate += AllFilesActivate;
            allFilesList.Resize += delegate { LayoutAllFilesColumns(); };
            allFilesList.VisibleChanged += delegate { if (allFilesList.Visible) LayoutAllFilesColumns(); };

            viewFolders = BuildFoldersView();
            viewFoldersRank = MakeListCard(allFoldersList, allFoldersEmpty);
            viewFilesRank = MakeListCard(allFilesList, allFilesEmpty);

            contentHost.Controls.Add(viewFolders);
            contentHost.Controls.Add(viewFoldersRank);
            contentHost.Controls.Add(viewFilesRank);

            statusBar = new StatusBarControl();
            statusBar.Dock = DockStyle.Fill;
            statusBar.Margin = Padding.Empty;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = Padding.Empty;
            root.Padding = Padding.Empty;
            root.BackColor = Theme.Window;
            root.ColumnCount = 1;
            root.RowCount = 6;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(64)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(58)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(94)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(42)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(28)));

            Control[] rows = new Control[] { header, pathBar, summaryStrip, viewBar, contentHost, statusBar };
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].Dock = DockStyle.Fill;
                rows[i].Margin = Padding.Empty;
                root.Controls.Add(rows[i], 0, i);
            }

            Controls.Add(root);
        }

        private ViewListView CreateListView(string[] titles, bool[] rightAligned)
        {
            ViewListView list = new ViewListView();
            list.Dock = DockStyle.Fill;
            list.Margin = Padding.Empty;

            for (int i = 0; i < titles.Length; i++)
            {
                ColumnHeader column = new ColumnHeader();
                column.Text = titles[i];
                column.Width = Dpi.Px(90);
                column.TextAlign = (i < rightAligned.Length && rightAligned[i])
                    ? HorizontalAlignment.Right
                    : HorizontalAlignment.Left;
                list.Columns.Add(column);
            }
            return list;
        }

        private Label MakeEmptyLabel(string text)
        {
            Label label = new Label();
            label.Dock = DockStyle.Fill;
            label.Margin = Padding.Empty;
            label.BackColor = Theme.Surface;
            label.ForeColor = Theme.Muted;
            label.Font = Theme.UiFont(9.5f);
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.Padding = new Padding(Dpi.Px(16));
            label.Text = text;
            label.Visible = false;
            return label;
        }

        private void SetEmptyState(Control dataControl, Label emptyLabel, bool empty, string text)
        {
            if (dataControl == null || emptyLabel == null) return;
            if (empty)
            {
                if (text != null) emptyLabel.Text = text;
                dataControl.Visible = false;
                emptyLabel.Visible = true;
                emptyLabel.BringToFront();
            }
            else
            {
                emptyLabel.Visible = false;
                dataControl.Visible = true;
                dataControl.BringToFront();
            }
        }

        private Panel MakeListCard(ViewListView list, Label overlay)
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = Padding.Empty;
            card.Padding = new Padding(1);
            card.Controls.Add(list);
            card.Controls.Add(overlay);
            return card;
        }

        private Panel BuildFoldersView()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = Padding.Empty;
            card.Padding = new Padding(1);

            TableLayoutPanel split = new TableLayoutPanel();
            split.Dock = DockStyle.Fill;
            split.Margin = Padding.Empty;
            split.Padding = Padding.Empty;
            split.BackColor = Theme.Surface;
            split.ColumnCount = 3;
            split.RowCount = 1;
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 1f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Left: folder tree.
            TableLayoutPanel leftLayout = new TableLayoutPanel();
            leftLayout.Dock = DockStyle.Fill;
            leftLayout.Margin = Padding.Empty;
            leftLayout.Padding = Padding.Empty;
            leftLayout.BackColor = Theme.Surface;
            leftLayout.ColumnCount = 1;
            leftLayout.RowCount = 2;
            leftLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(32)));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            TreeHeaderPanel treeHeader = new TreeHeaderPanel();
            treeHeader.Dock = DockStyle.Fill;
            treeHeader.Margin = Padding.Empty;

            Panel treeHost = new Panel();
            treeHost.Dock = DockStyle.Fill;
            treeHost.Margin = Padding.Empty;
            treeHost.BackColor = Theme.Surface;

            tree = new FolderTreeView();
            tree.Dock = DockStyle.Fill;
            tree.Margin = Padding.Empty;
            tree.BackColor = Theme.Surface;
            tree.ForeColor = Theme.Text;
            tree.Font = Theme.UiFont(9.5f);
            tree.BorderStyle = BorderStyle.None;
            tree.FullRowSelect = true;
            tree.HideSelection = false;
            tree.ShowLines = false;
            tree.ShowPlusMinus = true;
            tree.ShowRootLines = false;
            tree.ShowNodeToolTips = false;
            tree.ItemHeight = Dpi.Px(28);
            tree.Indent = Dpi.Px(18);
            tree.DrawMode = TreeViewDrawMode.OwnerDrawText;
            tree.AfterSelect += TreeAfterSelect;
            tree.BeforeExpand += TreeBeforeExpand;
            tree.DrawNode += TreeDrawNode;
            tree.MouseMove += TreeMouseMove;
            tree.MouseLeave += delegate
            {
                if (hoverNode != null)
                {
                    hoverNode = null;
                    tree.Invalidate();
                }
            };
            tree.GotFocus += delegate { tree.Invalidate(); };
            tree.LostFocus += delegate { tree.Invalidate(); };

            treeEmptyLabel = MakeEmptyLabel("Choose a folder above and click Scan.");

            treeHost.Controls.Add(tree);
            treeHost.Controls.Add(treeEmptyLabel);

            leftLayout.Controls.Add(treeHeader, 0, 0);
            leftLayout.Controls.Add(treeHost, 0, 1);

            Panel left = new Panel();
            left.Dock = DockStyle.Fill;
            left.Margin = Padding.Empty;
            left.BackColor = Theme.Surface;
            left.Controls.Add(leftLayout);

            Panel divider = new Panel();
            divider.Dock = DockStyle.Fill;
            divider.Margin = Padding.Empty;
            divider.BackColor = Theme.Border;

            // Right: selected folder details.
            rightLayout = new TableLayoutPanel();
            rightLayout.Dock = DockStyle.Fill;
            rightLayout.Margin = Padding.Empty;
            rightLayout.Padding = Padding.Empty;
            rightLayout.BackColor = Theme.Surface;
            rightLayout.ColumnCount = 1;
            rightLayout.RowCount = 3;
            rightLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(62)));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 46f));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 54f));

            detailHeader = new FolderDetailHeader();
            detailHeader.Dock = DockStyle.Fill;
            detailHeader.Margin = Padding.Empty;

            // Subfolders section.
            subfoldersHeader = new SectionHeader("Subfolders");
            subfoldersHeader.Dock = DockStyle.Fill;
            subfoldersHeader.Margin = Padding.Empty;

            detailFoldersList = CreateListView(
                new string[] { "Name", "Size", "% of folder", "Files" },
                new bool[] { false, true, true, true });
            detailFoldersList.RetrieveVirtualItem += DetailFoldersRetrieve;
            detailFoldersList.ItemActivate += DetailFoldersActivate;
            detailFoldersList.Resize += delegate { LayoutDetailFoldersColumns(); };
            detailFoldersList.VisibleChanged += delegate { if (detailFoldersList.Visible) LayoutDetailFoldersColumns(); };
            detailFoldersEmpty = MakeEmptyLabel("No folder selected.");

            Panel subHost = new Panel();
            subHost.Dock = DockStyle.Fill;
            subHost.Margin = Padding.Empty;
            subHost.BackColor = Theme.Surface;
            subHost.Controls.Add(detailFoldersList);
            subHost.Controls.Add(detailFoldersEmpty);

            TableLayoutPanel subSection = new TableLayoutPanel();
            subSection.Dock = DockStyle.Fill;
            subSection.Margin = Padding.Empty;
            subSection.Padding = Padding.Empty;
            subSection.BackColor = Theme.Surface;
            subSection.ColumnCount = 1;
            subSection.RowCount = 2;
            subSection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            subSection.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(30)));
            subSection.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            subSection.Controls.Add(subfoldersHeader, 0, 0);
            subSection.Controls.Add(subHost, 0, 1);

            // Files section.
            filesHeader = new SectionHeader("Files");
            filesHeader.Dock = DockStyle.Fill;
            filesHeader.Margin = Padding.Empty;

            detailFilesList = CreateListView(
                new string[] { "Name", "Size", "% of folder" },
                new bool[] { false, true, true });
            detailFilesList.RetrieveVirtualItem += DetailFilesRetrieve;
            detailFilesList.ItemActivate += DetailFilesActivate;
            detailFilesList.Resize += delegate { LayoutDetailFilesColumns(); };
            detailFilesList.VisibleChanged += delegate { if (detailFilesList.Visible) LayoutDetailFilesColumns(); };
            detailFilesEmpty = MakeEmptyLabel("No folder selected.");

            Panel fileHost = new Panel();
            fileHost.Dock = DockStyle.Fill;
            fileHost.Margin = Padding.Empty;
            fileHost.BackColor = Theme.Surface;
            fileHost.Controls.Add(detailFilesList);
            fileHost.Controls.Add(detailFilesEmpty);

            TableLayoutPanel filesSection = new TableLayoutPanel();
            filesSection.Dock = DockStyle.Fill;
            filesSection.Margin = Padding.Empty;
            filesSection.Padding = Padding.Empty;
            filesSection.BackColor = Theme.Surface;
            filesSection.ColumnCount = 1;
            filesSection.RowCount = 2;
            filesSection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            filesSection.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi.Px(30)));
            filesSection.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            filesSection.Controls.Add(filesHeader, 0, 0);
            filesSection.Controls.Add(fileHost, 0, 1);

            rightLayout.Controls.Add(detailHeader, 0, 0);
            rightLayout.Controls.Add(subSection, 0, 1);
            rightLayout.Controls.Add(filesSection, 0, 2);

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.Margin = Padding.Empty;
            right.BackColor = Theme.Surface;
            right.Controls.Add(rightLayout);

            split.Controls.Add(left, 0, 0);
            split.Controls.Add(divider, 1, 0);
            split.Controls.Add(right, 2, 0);

            card.Controls.Add(split);
            return card;
        }

        private void LayoutPathBar()
        {
            if (pathBar == null || pathInput == null) return;

            int pad = Dpi.Px(16);
            int gap = Dpi.Px(8);
            int y = Dpi.Px(9);
            int h = Dpi.Px(40);
            int browseW = Dpi.Px(98);
            int scanW = Dpi.Px(104);
            int cancelW = Dpi.Px(92);

            int x = pathBar.ClientSize.Width - pad;

            cancelButton.Size = new Size(cancelW, h);
            cancelButton.Location = new Point(Math.Max(0, x - cancelW), y);
            x -= cancelW + gap;

            scanButton.Size = new Size(scanW, h);
            scanButton.Location = new Point(Math.Max(0, x - scanW), y);
            x -= scanW + gap;

            browseButton.Size = new Size(browseW, h);
            browseButton.Location = new Point(Math.Max(0, x - browseW), y);
            x -= browseW + gap;

            pathInput.Location = new Point(pad, y);
            pathInput.Size = new Size(Math.Max(Dpi.Px(120), x - pad), h);
        }

        private void LayoutViewBar()
        {
            if (viewBar == null || btnViewFolders == null) return;

            int pad = Dpi.Px(16);
            int gap = Dpi.Px(4);
            int y = Dpi.Px(5);
            int h = Dpi.Px(32);
            int x = pad;

            btnViewFolders.Size = new Size(Dpi.Px(94), h);
            btnViewFolders.Location = new Point(x, y);
            x += Dpi.Px(94) + gap;

            btnViewFoldersRank.Size = new Size(Dpi.Px(146), h);
            btnViewFoldersRank.Location = new Point(x, y);
            x += Dpi.Px(146) + gap;

            btnViewFilesRank.Size = new Size(Dpi.Px(100), h);
            btnViewFilesRank.Location = new Point(x, y);
            x += Dpi.Px(100) + Dpi.Px(12);

            viewHint.Location = new Point(x, 0);
            viewHint.Size = new Size(Math.Max(0, viewBar.ClientSize.Width - pad - x), viewBar.ClientSize.Height);
        }

        private void LayoutAllFoldersColumns()
        {
            if (allFoldersList == null || allFoldersList.Columns.Count < 5) return;
            int avail = allFoldersList.ClientSize.Width - (allFoldersList.VirtualListSize > 0 ? SystemInformation.VerticalScrollBarWidth : 0);
            if (avail < 80) return;

            int numW = Dpi.Px(46);
            int sizeW = Dpi.Px(96);
            int pctW = Dpi.Px(82);
            int filesW = Dpi.Px(72);
            int folderW = Math.Max(Dpi.Px(120), avail - numW - sizeW - pctW - filesW);

            ApplyColumnWidths(allFoldersList, new int[] { numW, folderW, sizeW, pctW, filesW });
        }

        private void LayoutAllFilesColumns()
        {
            if (allFilesList == null || allFilesList.Columns.Count < 5) return;
            int avail = allFilesList.ClientSize.Width - (allFilesList.VirtualListSize > 0 ? SystemInformation.VerticalScrollBarWidth : 0);
            if (avail < 80) return;

            int numW = Dpi.Px(46);
            int sizeW = Dpi.Px(96);
            int pctW = Dpi.Px(82);
            int flex = Math.Max(Dpi.Px(240), avail - numW - sizeW - pctW);
            int nameW = (int)(flex * 0.36f);
            int folderW = flex - nameW;

            ApplyColumnWidths(allFilesList, new int[] { numW, nameW, folderW, sizeW, pctW });
        }

        private void LayoutDetailFoldersColumns()
        {
            if (detailFoldersList == null || detailFoldersList.Columns.Count < 4) return;
            int avail = detailFoldersList.ClientSize.Width - (detailFoldersList.VirtualListSize > 0 ? SystemInformation.VerticalScrollBarWidth : 0);
            if (avail < 60) return;

            int sizeW = Dpi.Px(92);
            int pctW = Dpi.Px(86);
            int filesW = Dpi.Px(58);
            int nameW = Math.Max(Dpi.Px(70), avail - sizeW - pctW - filesW);

            ApplyColumnWidths(detailFoldersList, new int[] { nameW, sizeW, pctW, filesW });
        }

        private void LayoutDetailFilesColumns()
        {
            if (detailFilesList == null || detailFilesList.Columns.Count < 3) return;
            int avail = detailFilesList.ClientSize.Width - (detailFilesList.VirtualListSize > 0 ? SystemInformation.VerticalScrollBarWidth : 0);
            if (avail < 60) return;

            int sizeW = Dpi.Px(92);
            int pctW = Dpi.Px(86);
            int nameW = Math.Max(Dpi.Px(70), avail - sizeW - pctW);

            ApplyColumnWidths(detailFilesList, new int[] { nameW, sizeW, pctW });
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        private const int SB_HORZ = 0;

        // A ListView can keep a horizontal scrollbar after its columns shrink. Set the widths,
        // then show or hide the horizontal scrollbar to match the new total column width.
        private static void ApplyColumnWidths(ListView list, int[] widths)
        {
            if (list.Columns.Count < widths.Length) return;

            bool changed = false;
            for (int i = 0; i < widths.Length; i++)
            {
                if (list.Columns[i].Width != widths[i]) { changed = true; break; }
            }
            if (changed)
            {
                for (int i = 0; i < widths.Length; i++) list.Columns[i].Width = widths[i];
            }

            if (list.IsHandleCreated)
            {
                int total = 0;
                for (int i = 0; i < list.Columns.Count; i++) total += list.Columns[i].Width;
                ShowScrollBar(list.Handle, SB_HORZ, total > list.ClientSize.Width);
            }
        }

        private void SetVirtualCount(ViewListView list, int count)
        {
            try { list.SelectedIndices.Clear(); }
            catch { }
            list.VirtualListSize = count;
            list.Invalidate();
        }

        private void AllFoldersRetrieve(object sender, RetrieveVirtualItemEventArgs e)
        {
            if (result == null || e.ItemIndex < 0 || e.ItemIndex >= result.AllFolders.Count)
            {
                e.Item = new ListViewItem(new string[] { "", "", "", "", "" });
                return;
            }

            FolderNode f = result.AllFolders[e.ItemIndex];
            e.Item = new ListViewItem(new string[]
            {
                (e.ItemIndex + 1).ToString("N0"),
                f.FullPath,
                SizeFormat.Bytes(f.TotalBytes),
                SizeFormat.PercentText(SizeFormat.Percent(f.TotalBytes, result.TotalBytes)),
                f.FileCount.ToString("N0")
            });
        }

        private void AllFilesRetrieve(object sender, RetrieveVirtualItemEventArgs e)
        {
            if (result == null || e.ItemIndex < 0 || e.ItemIndex >= result.AllFiles.Count)
            {
                e.Item = new ListViewItem(new string[] { "", "", "", "", "" });
                return;
            }

            FileEntry f = result.AllFiles[e.ItemIndex];
            e.Item = new ListViewItem(new string[]
            {
                (e.ItemIndex + 1).ToString("N0"),
                f.Name,
                f.DirectoryPath,
                SizeFormat.Bytes(f.Size),
                SizeFormat.PercentText(SizeFormat.Percent(f.Size, result.TotalBytes))
            });
        }

        private void DetailFoldersRetrieve(object sender, RetrieveVirtualItemEventArgs e)
        {
            if (selectedFolder == null || e.ItemIndex < 0 || e.ItemIndex >= detailFolders.Count)
            {
                e.Item = new ListViewItem(new string[] { "", "", "", "" });
                return;
            }

            FolderNode f = detailFolders[e.ItemIndex];
            e.Item = new ListViewItem(new string[]
            {
                f.Name,
                SizeFormat.Bytes(f.TotalBytes),
                SizeFormat.PercentText(SizeFormat.Percent(f.TotalBytes, selectedFolder.TotalBytes)),
                f.FileCount.ToString("N0")
            });
        }

        private void DetailFilesRetrieve(object sender, RetrieveVirtualItemEventArgs e)
        {
            if (selectedFolder == null || e.ItemIndex < 0 || e.ItemIndex >= detailFiles.Count)
            {
                e.Item = new ListViewItem(new string[] { "", "", "" });
                return;
            }

            FileEntry f = detailFiles[e.ItemIndex];
            e.Item = new ListViewItem(new string[]
            {
                f.Name,
                SizeFormat.Bytes(f.Size),
                SizeFormat.PercentText(SizeFormat.Percent(f.Size, selectedFolder.TotalBytes))
            });
        }

        private void AllFoldersActivate(object sender, EventArgs e)
        {
            if (result == null || allFoldersList.SelectedIndices.Count == 0) return;
            int i = allFoldersList.SelectedIndices[0];
            if (i >= 0 && i < result.AllFolders.Count) ShowFolderInTree(result.AllFolders[i]);
        }

        private void AllFilesActivate(object sender, EventArgs e)
        {
            if (result == null || allFilesList.SelectedIndices.Count == 0) return;
            int i = allFilesList.SelectedIndices[0];
            if (i >= 0 && i < result.AllFiles.Count) OpenFileInExplorer(result.AllFiles[i]);
        }

        private void DetailFoldersActivate(object sender, EventArgs e)
        {
            if (selectedFolder == null || detailFoldersList.SelectedIndices.Count == 0) return;
            int i = detailFoldersList.SelectedIndices[0];
            if (i >= 0 && i < detailFolders.Count) ShowFolderInTree(detailFolders[i]);
        }

        private void DetailFilesActivate(object sender, EventArgs e)
        {
            if (selectedFolder == null || detailFilesList.SelectedIndices.Count == 0) return;
            int i = detailFilesList.SelectedIndices[0];
            if (i >= 0 && i < detailFiles.Count) OpenFileInExplorer(detailFiles[i]);
        }

        private TreeNode CreateTreeNode(FolderNode folder)
        {
            TreeNode node = new TreeNode(folder.Name);
            node.Tag = folder;
            if (folder.Children.Count > 0)
            {
                TreeNode placeholder = new TreeNode("");
                placeholder.Tag = null;
                node.Nodes.Add(placeholder);
            }
            return node;
        }

        private void EnsureTreeChildren(TreeNode node)
        {
            if (node == null) return;
            FolderNode folder = node.Tag as FolderNode;
            if (folder == null) return;
            if (node.Nodes.Count == 1 && node.Nodes[0].Tag == null)
            {
                tree.BeginUpdate();
                try
                {
                    node.Nodes.Clear();
                    for (int i = 0; i < folder.Children.Count; i++)
                    {
                        node.Nodes.Add(CreateTreeNode(folder.Children[i]));
                    }
                }
                finally
                {
                    tree.EndUpdate();
                }
            }
        }

        private void TreeBeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            EnsureTreeChildren(e.Node);
        }

        private void TreeAfterSelect(object sender, TreeViewEventArgs e)
        {
            FolderNode folder = e.Node != null ? e.Node.Tag as FolderNode : null;
            UpdateDetails(folder);
        }

        private void TreeMouseMove(object sender, MouseEventArgs e)
        {
            TreeNode node = tree.GetNodeAt(e.X, e.Y);
            if (node != hoverNode)
            {
                hoverNode = node;
                tree.Invalidate();
            }
        }

        private void TreeDrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null) return;
            FolderNode folder = e.Node.Tag as FolderNode;
            if (folder == null) return;

            int rowH = tree.ItemHeight;
            int y = e.Bounds.Y;
            int x0 = e.Bounds.X;
            int right = tree.ClientSize.Width;
            int padR = Dpi.Px(12);
            int sizeW = Dpi.Px(96);
            int pctW = Dpi.Px(72);

            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            bool focused = tree.Focused;

            Color back = Theme.Surface;
            Color fore = Theme.Text;
            Color iconColor = Theme.FolderIcon;

            if (selected)
            {
                if (focused)
                {
                    back = Theme.Accent;
                    fore = Color.White;
                    iconColor = Theme.FolderIconSelected;
                }
                else
                {
                    back = Theme.AccentSoft;
                    iconColor = Theme.FolderIcon;
                }
            }
            else if (e.Node == hoverNode)
            {
                back = Theme.RowHover;
            }

            int fillX = Math.Max(0, x0);
            int fillW = Math.Max(0, right - fillX);
            if (fillW > 0)
            {
                using (SolidBrush brush = new SolidBrush(back))
                {
                    e.Graphics.FillRectangle(brush, fillX, y, fillW, rowH);
                }
            }

            int sizeLeft = right - padR - pctW - sizeW;
            int iconX = x0 + Dpi.Px(2);
            int iconY = y + (rowH - Dpi.Px(14)) / 2;
            Theme.DrawFolderIcon(e.Graphics, iconX, iconY, Dpi.Px(16), Dpi.Px(13), iconColor);

            int textX = iconX + Dpi.Px(22);
            int nameW = sizeLeft - textX - Dpi.Px(8);
            if (nameW > 0)
            {
                TextRenderer.DrawText(e.Graphics, folder.Name, tree.Font,
                    new Rectangle(textX, y, nameW, rowH), fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            string sizeText = SizeFormat.Bytes(folder.TotalBytes);
            string pctText = result != null
                ? SizeFormat.PercentText(SizeFormat.Percent(folder.TotalBytes, result.TotalBytes))
                : "0%";
            Color secondary = selected && focused ? Color.FromArgb(239, 246, 255) : Theme.BodyText;

            TextRenderer.DrawText(e.Graphics, sizeText, tree.Font,
                new Rectangle(sizeLeft, y, sizeW, rowH), fore,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(e.Graphics, pctText, tree.Font,
                new Rectangle(right - padR - pctW, y, pctW, rowH), secondary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        private void UpdateDetails(FolderNode folder)
        {
            selectedFolder = folder;
            detailHeader.SetFolder(folder, result != null ? result.TotalBytes : 0);

            if (folder == null)
            {
                detailFolders = new List<FolderNode>();
                detailFiles = new List<FileEntry>();
                SetVirtualCount(detailFoldersList, 0);
                SetVirtualCount(detailFilesList, 0);
                subfoldersHeader.SetText("Subfolders");
                filesHeader.SetText("Files");
                string text = isScanning ? "Scanning..." : "No folder selected.";
                SetEmptyState(detailFoldersList, detailFoldersEmpty, true, text);
                SetEmptyState(detailFilesList, detailFilesEmpty, true, text);
                SetDetailRowStyles(0, 0, true);
                LayoutDetailFoldersColumns();
                LayoutDetailFilesColumns();
                return;
            }

            detailFolders = folder.Children;
            detailFiles = folder.Files;

            subfoldersHeader.SetText("Subfolders (" + folder.Children.Count.ToString("N0") + ")");
            filesHeader.SetText("Files (" + folder.Files.Count.ToString("N0") + ")");

            SetVirtualCount(detailFoldersList, detailFolders.Count);
            SetVirtualCount(detailFilesList, detailFiles.Count);

            SetEmptyState(detailFoldersList, detailFoldersEmpty, folder.Children.Count == 0, "No subfolders in this folder.");
            SetEmptyState(detailFilesList, detailFilesEmpty, folder.Files.Count == 0, "No files in this folder.");

            SetDetailRowStyles(folder.Children.Count, folder.Files.Count, false);
            LayoutDetailFoldersColumns();
            LayoutDetailFilesColumns();
        }

        private void SetDetailRowStyles(int childCount, int fileCount, bool noSelection)
        {
            if (noSelection)
            {
                rightLayout.RowStyles[1].SizeType = SizeType.Percent;
                rightLayout.RowStyles[1].Height = 50f;
                rightLayout.RowStyles[2].SizeType = SizeType.Percent;
                rightLayout.RowStyles[2].Height = 50f;
            }
            else if (childCount == 0)
            {
                rightLayout.RowStyles[1].SizeType = SizeType.Absolute;
                rightLayout.RowStyles[1].Height = Dpi.Px(100);
                rightLayout.RowStyles[2].SizeType = SizeType.Percent;
                rightLayout.RowStyles[2].Height = 100f;
            }
            else if (fileCount == 0)
            {
                rightLayout.RowStyles[1].SizeType = SizeType.Percent;
                rightLayout.RowStyles[1].Height = 100f;
                rightLayout.RowStyles[2].SizeType = SizeType.Absolute;
                rightLayout.RowStyles[2].Height = Dpi.Px(100);
            }
            else
            {
                rightLayout.RowStyles[1].SizeType = SizeType.Percent;
                rightLayout.RowStyles[1].Height = 46f;
                rightLayout.RowStyles[2].SizeType = SizeType.Percent;
                rightLayout.RowStyles[2].Height = 54f;
            }
            rightLayout.PerformLayout();
        }

        private void UpdateOverlays()
        {
            if (result == null)
            {
                string scanning = isScanning ? "Scanning..." : null;
                SetEmptyState(tree, treeEmptyLabel, true, scanning != null ? scanning : "Choose a folder above and click Scan.");

                string rankText;
                if (scanning != null) rankText = scanning;
                else if (noResultMessage.Length > 0) rankText = noResultMessage + "\nChoose a folder above and click Scan.";
                else rankText = "No scan yet.\nChoose a folder above and click Scan.";

                SetEmptyState(allFoldersList, allFoldersEmpty, true, rankText);
                SetEmptyState(allFilesList, allFilesEmpty, true, rankText);
            }
            else
            {
                SetEmptyState(tree, treeEmptyLabel, false, null);
                SetEmptyState(allFoldersList, allFoldersEmpty, result.AllFolders.Count == 0, "No subfolders were found in this folder.");
                SetEmptyState(allFilesList, allFilesEmpty, result.AllFiles.Count == 0, "No files were found in this folder.");
            }
        }

        private void UpdateViewHint()
        {
            if (viewHint == null) return;

            string text;
            if (result == null)
            {
                if (isScanning) text = "Scanning...";
                else if (noResultMessage.Length > 0) text = noResultMessage;
                else text = "No scan yet";
            }
            else if (currentView == 0)
            {
                text = "Select a folder in the tree to see its contents";
            }
            else if (currentView == 1)
            {
                text = result.AllFolders.Count.ToString("N0") + " folders, largest first";
            }
            else
            {
                text = result.AllFiles.Count.ToString("N0") + " files, largest first";
            }
            viewHint.Text = text;
        }

        private void SwitchView(int index)
        {
            if (index < 0 || index > 2) return;
            currentView = index;

            viewFolders.Visible = (index == 0);
            viewFoldersRank.Visible = (index == 1);
            viewFilesRank.Visible = (index == 2);

            if (index == 0) viewFolders.BringToFront();
            else if (index == 1) viewFoldersRank.BringToFront();
            else viewFilesRank.BringToFront();

            btnViewFolders.Selected = (index == 0);
            btnViewFoldersRank.Selected = (index == 1);
            btnViewFilesRank.Selected = (index == 2);

            if (index == 0)
            {
                LayoutDetailFoldersColumns();
                LayoutDetailFilesColumns();
            }
            else if (index == 1)
            {
                LayoutAllFoldersColumns();
            }
            else
            {
                LayoutAllFilesColumns();
            }

            UpdateViewHint();
        }

        private void ResetResultsView()
        {
            result = null;
            selectedFolder = null;
            detailFolders = new List<FolderNode>();
            detailFiles = new List<FileEntry>();

            tree.BeginUpdate();
            try { tree.Nodes.Clear(); }
            finally { tree.EndUpdate(); }
            hoverNode = null;

            SetVirtualCount(allFoldersList, 0);
            SetVirtualCount(allFilesList, 0);

            UpdateDetails(null);
            UpdateOverlays();
            UpdateViewHint();
        }

        private void SetInputEnabled(bool enabled)
        {
            scanButton.Enabled = enabled;
            browseButton.Enabled = enabled;
            cancelButton.Enabled = !enabled;
            pathInput.Box.ReadOnly = !enabled;
        }

        private void StartScan()
        {
            if (isScanning || worker != null) return;

            string raw = pathInput.Text;
            if (raw == null || raw.Trim().Length == 0)
            {
                ShowMessage("Choose a folder first.", MessageBoxIcon.Information);
                pathInput.Box.Focus();
                return;
            }

            string path;
            try
            {
                path = Scanner.NormalizePath(raw);
            }
            catch (Exception ex)
            {
                ShowMessage("That path is not valid.\n\n" + ex.Message, MessageBoxIcon.Warning);
                pathInput.Box.Focus();
                return;
            }

            if (path.Length == 0)
            {
                ShowMessage("Choose a folder first.", MessageBoxIcon.Information);
                pathInput.Box.Focus();
                return;
            }

            if (File.Exists(path))
            {
                ShowMessage("That path is a file. Choose a folder.", MessageBoxIcon.Warning);
                pathInput.Box.Focus();
                return;
            }

            if (!Directory.Exists(path))
            {
                ShowMessage("That folder does not exist.\n\n" + path, MessageBoxIcon.Warning);
                pathInput.Box.Focus();
                return;
            }

            pathInput.Text = path;
            scanningPath = path;
            isScanning = true;
            closeAfterCancel = false;
            noResultMessage = "";
            SetInputEnabled(false);
            summaryStrip.ResetValues();
            ResetResultsView();
            statusBar.SetText("Scanning " + path, "Elapsed 0.0 s");

            BackgroundWorker bw = new BackgroundWorker();
            bw.WorkerReportsProgress = true;
            bw.WorkerSupportsCancellation = true;
            bw.DoWork += WorkerDoWork;
            bw.ProgressChanged += WorkerProgressChanged;
            bw.RunWorkerCompleted += WorkerRunCompleted;
            worker = bw;
            bw.RunWorkerAsync(path);
        }

        private void RequestCancel()
        {
            if (!isScanning || worker == null) return;
            cancelButton.Enabled = false;
            statusBar.SetText("Stopping scan...", "");
            worker.CancelAsync();
        }

        private void WorkerDoWork(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker bw = (BackgroundWorker)sender;
            string path = (string)e.Argument;

            Action<ScanProgress> report = delegate(ScanProgress progress)
            {
                bw.ReportProgress(0, progress);
            };
            Func<bool> cancelled = delegate
            {
                return bw.CancellationPending;
            };

            try
            {
                e.Result = Scanner.Scan(path, report, cancelled);
            }
            catch (OperationCanceledException)
            {
                e.Cancel = true;
            }
        }

        private void WorkerProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            if (!isScanning) return;
            ScanProgress progress = e.UserState as ScanProgress;
            if (progress == null) return;

            summaryStrip.SetValues(
                SizeFormat.Bytes(progress.Bytes),
                progress.Files.ToString("N0"),
                progress.Folders.ToString("N0"),
                progress.Skipped.ToString("N0"),
                progress.Skipped > 0);

            statusBar.SetText("Scanning " + scanningPath, "Elapsed " + FormatElapsed(progress.Elapsed));
        }

        private void WorkerRunCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            BackgroundWorker bw = (BackgroundWorker)sender;
            worker = null;
            bw.Dispose();

            if (closeAfterCancel)
            {
                Close();
                return;
            }

            isScanning = false;
            SetInputEnabled(true);

            if (e.Cancelled)
            {
                summaryStrip.ResetValues();
                noResultMessage = "Scan cancelled.";
                statusBar.SetText("Scan cancelled. No results to show.", "");
                ResetResultsView();
                return;
            }

            if (e.Error != null)
            {
                summaryStrip.ResetValues();
                noResultMessage = "";
                statusBar.SetText("Scan failed.", "");
                ResetResultsView();
                ShowScanError(e.Error);
                return;
            }

            ScanResult scan = e.Result as ScanResult;
            if (scan == null)
            {
                summaryStrip.ResetValues();
                noResultMessage = "";
                statusBar.SetText("Scan failed.", "");
                ResetResultsView();
                return;
            }

            PopulateResults(scan);
        }

        private void PopulateResults(ScanResult scan)
        {
            result = scan;
            noResultMessage = "";

            summaryStrip.SetValues(
                SizeFormat.Bytes(result.TotalBytes),
                result.TotalFiles.ToString("N0"),
                result.TotalFolders.ToString("N0"),
                result.SkippedCount.ToString("N0"),
                result.SkippedCount > 0);

            // Show the folders view before filling its tree, so the tree has a window handle.
            UpdateOverlays();
            SwitchView(0);

            tree.BeginUpdate();
            try
            {
                tree.Nodes.Clear();
                hoverNode = null;
                TreeNode rootNode = CreateTreeNode(result.Root);
                tree.Nodes.Add(rootNode);
                EnsureTreeChildren(rootNode);
                rootNode.Expand();
                tree.SelectedNode = rootNode;
            }
            finally
            {
                tree.EndUpdate();
            }

            SetVirtualCount(allFoldersList, result.AllFolders.Count);
            SetVirtualCount(allFilesList, result.AllFiles.Count);
            LayoutAllFoldersColumns();
            LayoutAllFilesColumns();

            UpdateDetails(result.Root);
            UpdateOverlays();

            string statusLeft = "Scanned " + result.TotalFiles.ToString("N0") + " files in " + FormatElapsed(result.Elapsed) + ".";
            if (result.SkippedCount > 0)
            {
                statusLeft += " " + result.SkippedCount.ToString("N0") + " items skipped (no access or links).";
            }
            statusBar.SetText(statusLeft, "Double-click a row to open it in File Explorer");
            UpdateViewHint();
        }

        private void ShowFolderInTree(FolderNode folder)
        {
            if (folder == null || result == null || tree.Nodes.Count == 0) return;

            if (currentView != 0) SwitchView(0);

            List<FolderNode> chain = new List<FolderNode>();
            for (FolderNode f = folder; f != null; f = f.Parent) chain.Add(f);
            chain.Reverse();
            if (chain.Count == 0 || !object.ReferenceEquals(chain[0], result.Root)) return;

            TreeNode node = tree.Nodes[0];
            EnsureTreeChildren(node);

            for (int i = 1; i < chain.Count; i++)
            {
                if (!node.IsExpanded) node.Expand();
                TreeNode next = null;
                for (int j = 0; j < node.Nodes.Count; j++)
                {
                    if (object.ReferenceEquals(node.Nodes[j].Tag, chain[i]))
                    {
                        next = node.Nodes[j];
                        break;
                    }
                }
                if (next == null) break;
                node = next;
                EnsureTreeChildren(node);
            }

            tree.SelectedNode = node;
            node.EnsureVisible();
            UpdateDetails(folder);
            tree.Focus();
        }

        private void OpenFileInExplorer(FileEntry entry)
        {
            if (entry == null) return;
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "explorer.exe";
                info.Arguments = "/select,\"" + entry.FullPath + "\"";
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                ShowMessage("Could not open File Explorer.\n\n" + ex.Message, MessageBoxIcon.Warning);
            }
        }

        private void BrowseFolder()
        {
            if (isScanning) return;

            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose a folder to scan";
                dialog.ShowNewFolderButton = false;
                try { dialog.RootFolder = Environment.SpecialFolder.MyComputer; }
                catch { }

                string current = "";
                try { current = Scanner.NormalizePath(pathInput.Text); }
                catch { }
                if (current.Length > 0 && Directory.Exists(current)) dialog.SelectedPath = current;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    pathInput.Text = dialog.SelectedPath;
                    StartScan();
                }
            }
        }

        private void PathBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                if (!isScanning) StartScan();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Control && e.KeyCode == Keys.D1)
            {
                SwitchView(0);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.D2)
            {
                SwitchView(1);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.D3)
            {
                SwitchView(2);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F5)
            {
                if (!isScanning) StartScan();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape && isScanning)
            {
                RequestCancel();
                e.Handled = true;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (autoScan)
            {
                autoScan = false;
                BeginInvoke(new MethodInvoker(delegate { StartScan(); }));
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (worker != null && worker.IsBusy)
            {
                e.Cancel = true;
                if (!closeAfterCancel)
                {
                    closeAfterCancel = true;
                    scanButton.Enabled = false;
                    browseButton.Enabled = false;
                    cancelButton.Enabled = false;
                    pathInput.Box.ReadOnly = true;
                    statusBar.SetText("Stopping scan...", "");
                    worker.CancelAsync();
                }
                return;
            }
            base.OnFormClosing(e);
        }

        private void ShowMessage(string text, MessageBoxIcon icon)
        {
            MessageBox.Show(this, text, "Folder Size Explorer", MessageBoxButtons.OK, icon);
        }

        private void ShowScanError(Exception ex)
        {
            string text;
            if (ex is UnauthorizedAccessException)
            {
                text = "Windows denied access to this folder.\n\nChoose a folder you can open.";
            }
            else if (ex is DirectoryNotFoundException)
            {
                text = "The folder no longer exists.\n\n" + ex.Message;
            }
            else if (ex is IOException)
            {
                text = "Windows could not read this folder.\n\n" + ex.Message;
            }
            else
            {
                text = "The scan could not be completed.\n\n" + ex.Message;
            }
            ShowMessage(text, MessageBoxIcon.Warning);
        }

        private static string FormatElapsed(TimeSpan elapsed)
        {
            if (elapsed.TotalSeconds < 60.0)
            {
                return elapsed.TotalSeconds.ToString("0.0") + " s";
            }
            return ((int)elapsed.TotalMinutes) + " min " + elapsed.Seconds + " s";
        }
    }
}
