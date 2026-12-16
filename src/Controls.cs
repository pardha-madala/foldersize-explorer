using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FolderSizeExplorer
{
    public sealed class FlatButton : Button
    {
        public Color NormalBack;
        public Color HoverBack;
        public Color PressedBack;
        public Color SelectedBack;
        public Color SelectedHoverBack;
        public Color DisabledBack;
        public Color NormalFore;
        public Color HoverFore;
        public Color SelectedFore;
        public Color DisabledFore;
        public Color NormalBorder;
        public Color HoverBorder;
        public int Radius;

        private bool selected;
        private bool hover;
        private bool down;

        public bool Selected
        {
            get { return selected; }
            set
            {
                if (selected != value)
                {
                    selected = value;
                    Invalidate();
                }
            }
        }

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Font = Theme.UiFont(9.5f);
            Cursor = Cursors.Hand;
            TabStop = true;
            Radius = Dpi.Px(7);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                down = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            down = false;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parent = Parent != null ? Parent.BackColor : Theme.Window;
            g.Clear(parent);

            Color back;
            Color fore;
            Color border;

            if (!Enabled)
            {
                back = DisabledBack;
                fore = DisabledFore;
                border = NormalBorder;
            }
            else if (selected)
            {
                back = down ? SelectedHoverBack : SelectedBack;
                fore = SelectedFore;
                border = NormalBorder;
            }
            else if (down)
            {
                back = PressedBack;
                fore = HoverFore;
                border = HoverBorder;
            }
            else if (hover)
            {
                back = HoverBack;
                fore = HoverFore;
                border = HoverBorder;
            }
            else
            {
                back = NormalBack;
                fore = NormalFore;
                border = NormalBorder;
            }

            if (back.A == 0) back = parent;
            if (border.A == 0) border = parent;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(0f, Width - 1.5f), Math.Max(0f, Height - 1.5f));
            using (GraphicsPath path = Theme.RoundedRect(rect, Radius))
            {
                if (back.ToArgb() != parent.ToArgb())
                {
                    using (SolidBrush brush = new SolidBrush(back)) g.FillPath(brush, path);
                }
                if (border.ToArgb() != parent.ToArgb())
                {
                    using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, path);
                }
            }

            Rectangle textRect = new Rectangle(0, 0, Width, Height);
            TextRenderer.DrawText(g, Text, Font, textRect, fore,
                TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                Rectangle focusRect = new Rectangle(Dpi.Px(4), Dpi.Px(4), Math.Max(0, Width - Dpi.Px(8)), Math.Max(0, Height - Dpi.Px(8)));
                ControlPaint.DrawFocusRectangle(g, focusRect, fore, back);
            }
        }
    }

    public sealed class InputBox : Panel
    {
        public readonly TextBox Box;
        private bool focused;

        public InputBox()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Padding = new Padding(Dpi.Px(13), 0, Dpi.Px(13), 0);

            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.Font = Theme.UiFont(10f);
            Box.BackColor = Theme.Surface;
            Box.ForeColor = Theme.Text;
            Box.AutoSize = false;
            Box.ShortcutsEnabled = true;
            Box.Enter += delegate { focused = true; Invalidate(); };
            Box.Leave += delegate { focused = false; Invalidate(); };
            Controls.Add(Box);
        }

        public override string Text
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (Box != null)
            {
                int h = Box.PreferredHeight;
                int w = Math.Max(10, ClientSize.Width - Padding.Left - Padding.Right);
                Box.SetBounds(Padding.Left, Math.Max(0, (ClientSize.Height - h) / 2), w, h);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parent = Parent != null ? Parent.BackColor : Theme.Window;
            g.Clear(parent);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(0f, Width - 1.5f), Math.Max(0f, Height - 1.5f));
            using (GraphicsPath path = Theme.RoundedRect(rect, Dpi.Px(8)))
            {
                using (SolidBrush brush = new SolidBrush(Theme.Surface)) g.FillPath(brush, path);
                using (Pen pen = new Pen(focused ? Theme.Accent : Theme.BorderStrong, focused ? 1.6f : 1f)) g.DrawPath(pen, path);
            }
        }
    }

    public sealed class CardPanel : Panel
    {
        private readonly int radius;

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Padding = new Padding(1);
            radius = Dpi.Px(9);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (Width > 2 && Height > 2)
            {
                using (GraphicsPath path = Theme.RoundedRect(new RectangleF(0, 0, Width, Height), radius))
                {
                    Region = new Region(path);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Window);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(0f, Width - 1.5f), Math.Max(0f, Height - 1.5f));
            using (GraphicsPath path = Theme.RoundedRect(rect, radius))
            {
                using (SolidBrush brush = new SolidBrush(Theme.Surface)) g.FillPath(brush, path);
                using (Pen pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }
        }
    }

    public sealed class HeaderPanel : Control
    {
        public HeaderPanel()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = Math.Max(1, Width);
            int h = Math.Max(1, Height);

            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, w, h), Theme.Header, Theme.HeaderEnd, 0f))
            {
                g.FillRectangle(bg, 0, 0, w, h);
            }

            int pad = Dpi.Px(16);
            int tile = Dpi.Px(38);
            int tileX = pad;
            int tileY = (h - tile) / 2;

            using (GraphicsPath tilePath = Theme.RoundedRect(new RectangleF(tileX, tileY, tile, tile), Dpi.Px(9)))
            {
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(37, 99, 235))) g.FillPath(brush, tilePath);
            }
            Theme.DrawFolderIcon(g, tileX + tile * 0.21f, tileY + tile * 0.26f, tile * 0.58f, tile * 0.48f, Color.FromArgb(219, 234, 254));

            int titleX = tileX + tile + Dpi.Px(12);

            string badge = "Read-only  \u2022  no files are changed";
            int badgeTextW = 0;
            int badgeW = 0;
            bool showBadge = false;

            using (Font badgeFont = Theme.UiFont(8.75f))
            {
                Size badgeSize = TextRenderer.MeasureText(g, badge, badgeFont, new Size(int.MaxValue, h), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                badgeTextW = badgeSize.Width;
                badgeW = badgeTextW + Dpi.Px(16);
                int badgeX = w - pad - badgeW;
                showBadge = (badgeX - titleX) > Dpi.Px(330);

                if (showBadge)
                {
                    int badgeY = (h - badgeSize.Height) / 2;
                    using (SolidBrush dot = new SolidBrush(Color.FromArgb(52, 211, 153)))
                    {
                        g.FillEllipse(dot, badgeX, h / 2 - Dpi.Px(3), Dpi.Px(6), Dpi.Px(6));
                    }
                    TextRenderer.DrawText(g, badge, badgeFont, new Rectangle(badgeX + Dpi.Px(12), badgeY, badgeTextW + Dpi.Px(2), badgeSize.Height + Dpi.Px(2)),
                        Color.FromArgb(203, 213, 225), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
            }

            int titleW = (showBadge ? (w - pad - badgeW - Dpi.Px(16)) : (w - pad)) - titleX;
            titleW = Math.Max(Dpi.Px(40), titleW);

            using (Font titleFont = Theme.UiFont(14.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, "Folder Size Explorer", titleFont,
                    new Rectangle(titleX, Dpi.Px(6), titleW, Dpi.Px(28)), Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            using (Font subFont = Theme.UiFont(8.75f))
            {
                TextRenderer.DrawText(g, "See which folders and files use the most space", subFont,
                    new Rectangle(titleX, Dpi.Px(34), titleW, Dpi.Px(20)), Color.FromArgb(148, 163, 184),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    public sealed class SummaryStrip : Control
    {
        private string totalText = "\u2014";
        private string filesText = "\u2014";
        private string foldersText = "\u2014";
        private string skippedText = "\u2014";
        private bool skippedWarning;

        public SummaryStrip()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Window;
        }

        public void SetValues(string totalSize, string fileCount, string folderCount, string skippedCount, bool warnSkipped)
        {
            totalText = totalSize;
            filesText = fileCount;
            foldersText = folderCount;
            skippedText = skippedCount;
            skippedWarning = warnSkipped;
            Invalidate();
        }

        public void ResetValues()
        {
            SetValues("\u2014", "\u2014", "\u2014", "\u2014", false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Window);

            int padL = Dpi.Px(16);
            int padR = Dpi.Px(16);
            int padTop = Dpi.Px(4);
            int padBottom = Dpi.Px(10);
            int gap = Dpi.Px(12);
            int count = 4;
            int avail = Math.Max(40, Width - padL - padR);
            int cardW = (avail - gap * (count - 1)) / count;
            int cardH = Math.Max(20, Height - padTop - padBottom);

            string[] labels = { "TOTAL SIZE", "FILES", "FOLDERS", "SKIPPED" };
            string[] values = { totalText, filesText, foldersText, skippedText };

            using (Font labelFont = Theme.UiFont(8.25f, FontStyle.Bold))
            using (Font valueFont = Theme.UiFont(15.5f, FontStyle.Bold))
            {
                for (int i = 0; i < count; i++)
                {
                    int x = padL + i * (cardW + gap);
                    RectangleF card = new RectangleF(x, padTop, cardW, cardH);
                    using (GraphicsPath path = Theme.RoundedRect(card, Dpi.Px(9)))
                    {
                        using (SolidBrush brush = new SolidBrush(Theme.Surface)) g.FillPath(brush, path);
                        using (Pen pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
                    }

                    int textX = x + Dpi.Px(14);
                    int textW = Math.Max(10, cardW - Dpi.Px(28));
                    TextRenderer.DrawText(g, labels[i], labelFont, new Rectangle(textX, padTop + Dpi.Px(11), textW, Dpi.Px(16)),
                        Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    Color valueColor = Theme.Text;
                    if (i == 0) valueColor = Theme.Accent;
                    else if (i == 3 && skippedWarning) valueColor = Theme.Warning;

                    TextRenderer.DrawText(g, values[i], valueFont, new Rectangle(textX, padTop + Dpi.Px(29), textW, Dpi.Px(32)),
                        valueColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    public sealed class TreeHeaderPanel : Control
    {
        public TreeHeaderPanel()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.SectionBack);

            using (Pen line = new Pen(Theme.Border))
            {
                g.DrawLine(line, 0, Height - 1, Width, Height - 1);
            }

            int padL = Dpi.Px(12);
            int padR = Dpi.Px(12);
            int sizeW = Dpi.Px(96);
            int pctW = Dpi.Px(72);

            using (Font font = Theme.UiFont(8.5f, FontStyle.Bold))
            {
                Rectangle nameRect = new Rectangle(padL, 0, Math.Max(10, Width - padL - padR - sizeW - pctW - Dpi.Px(8)), Height - 1);
                TextRenderer.DrawText(g, "Folder", font, nameRect, Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                Rectangle sizeRect = new Rectangle(Width - padR - pctW - sizeW, 0, sizeW, Height - 1);
                TextRenderer.DrawText(g, "Size", font, sizeRect, Theme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

                Rectangle pctRect = new Rectangle(Width - padR - pctW, 0, pctW, Height - 1);
                TextRenderer.DrawText(g, "% of total", font, pctRect, Theme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
        }
    }

    public sealed class FolderDetailHeader : Control
    {
        private FolderNode folder;
        private long rootTotal;

        public FolderDetailHeader()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
        }

        public void SetFolder(FolderNode value, long scannedTotal)
        {
            folder = value;
            rootTotal = scannedTotal;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Surface);

            int pad = Dpi.Px(14);
            using (Pen line = new Pen(Theme.Border))
            {
                g.DrawLine(line, 0, Height - 1, Width, Height - 1);
            }

            if (folder == null)
            {
                using (Font titleFont = Theme.UiFont(11.5f, FontStyle.Bold))
                using (Font subFont = Theme.UiFont(8.75f))
                {
                    TextRenderer.DrawText(g, "No folder selected", titleFont,
                        new Rectangle(pad, Dpi.Px(7), Math.Max(10, Width - pad * 2), Dpi.Px(26)), Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, "Choose a folder above and click Scan.", subFont,
                        new Rectangle(pad, Dpi.Px(34), Math.Max(10, Width - pad * 2), Dpi.Px(20)), Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                return;
            }

            int rightW = Dpi.Px(176);
            int titleW = Math.Max(Dpi.Px(40), Width - pad * 2 - rightW - Dpi.Px(8));

            string sizeText = SizeFormat.Bytes(folder.TotalBytes);
            string pctText = SizeFormat.PercentText(SizeFormat.Percent(folder.TotalBytes, rootTotal)) + " of total";

            using (Font titleFont = Theme.UiFont(12f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, folder.Name, titleFont,
                    new Rectangle(pad, Dpi.Px(6), titleW, Dpi.Px(27)), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, sizeText, titleFont,
                    new Rectangle(Width - pad - rightW, Dpi.Px(6), rightW, Dpi.Px(27)), Theme.Accent,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
            using (Font subFont = Theme.UiFont(8.75f))
            {
                TextRenderer.DrawText(g, folder.FullPath, subFont,
                    new Rectangle(pad, Dpi.Px(34), titleW, Dpi.Px(20)), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, pctText, subFont,
                    new Rectangle(Width - pad - rightW, Dpi.Px(34), rightW, Dpi.Px(20)), Theme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }
    }

    public sealed class SectionHeader : Control
    {
        private string title = "";

        public SectionHeader(string text)
        {
            title = text;
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
        }

        public void SetText(string text)
        {
            if (title != text)
            {
                title = text;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.SectionBack);

            using (Pen line = new Pen(Theme.Border))
            {
                g.DrawLine(line, 0, 0, Width, 0);
                g.DrawLine(line, 0, Height - 1, Width, Height - 1);
            }

            using (Font font = Theme.UiFont(9f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, title, font,
                    new Rectangle(Dpi.Px(12), 0, Math.Max(10, Width - Dpi.Px(24)), Height - 1), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    public sealed class StatusBarControl : Control
    {
        private string leftText = "Ready.";
        private string rightText = "";

        public StatusBarControl()
        {
            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
        }

        public void SetText(string left, string right)
        {
            leftText = left != null ? left : "";
            rightText = right != null ? right : "";
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.SectionBack);

            using (Pen line = new Pen(Theme.Border))
            {
                g.DrawLine(line, 0, 0, Width, 0);
            }

            int pad = Dpi.Px(16);
            using (Font font = Theme.UiFont(8.75f))
            {
                int rightW = 0;
                if (rightText.Length > 0)
                {
                    Size size = TextRenderer.MeasureText(g, rightText, font, new Size(int.MaxValue, Height), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                    rightW = size.Width;
                    TextRenderer.DrawText(g, rightText, font,
                        new Rectangle(Math.Max(0, Width - pad - rightW), 1, rightW, Height - 1), Theme.Muted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                    rightW += Dpi.Px(18);
                }

                int leftW = Math.Max(10, Width - pad * 2 - rightW);
                TextRenderer.DrawText(g, leftText, font,
                    new Rectangle(pad, 1, leftW, Height - 1), Theme.BodyText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    public sealed class FolderTreeView : TreeView
    {
        public FolderTreeView()
        {
            DoubleBuffered = true;
        }
    }

    public sealed class ViewListView : ListView
    {
        public ViewListView()
        {
            DoubleBuffered = true;
            View = View.Details;
            FullRowSelect = true;
            HideSelection = false;
            MultiSelect = false;
            LabelEdit = false;
            BorderStyle = BorderStyle.None;
            HeaderStyle = ColumnHeaderStyle.Nonclickable;
            OwnerDraw = false;
            VirtualMode = true;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Font = Theme.UiFont(9.5f);
            UseCompatibleStateImageBehavior = false;
            ShowItemToolTips = false;
        }
    }
}
