using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FolderSizeExplorer
{
    // The app is system-DPI aware. Dpi.S scales fixed sizes from 96 DPI pixels.
    public static class Dpi
    {
        public static readonly float S;

        static Dpi()
        {
            float dpi = 96f;
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { dpi = g.DpiX; }
            }
            catch { }
            if (dpi < 96f) dpi = 96f;
            S = dpi / 96f;
        }

        public static int Px(float value)
        {
            return (int)Math.Round(value * S);
        }
    }

    public static class Theme
    {
        public static readonly Color Window = Color.FromArgb(243, 245, 248);
        public static readonly Color Surface = Color.White;
        public static readonly Color SectionBack = Color.FromArgb(248, 250, 252);
        public static readonly Color RowHover = Color.FromArgb(241, 245, 249);
        public static readonly Color Header = Color.FromArgb(15, 23, 42);
        public static readonly Color HeaderEnd = Color.FromArgb(30, 41, 59);
        public static readonly Color Text = Color.FromArgb(15, 23, 42);
        public static readonly Color BodyText = Color.FromArgb(71, 85, 105);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Faint = Color.FromArgb(148, 163, 184);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color BorderStrong = Color.FromArgb(203, 213, 225);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color AccentPressed = Color.FromArgb(30, 64, 175);
        public static readonly Color AccentSoft = Color.FromArgb(219, 234, 254);
        public static readonly Color AccentSoftPressed = Color.FromArgb(191, 219, 254);
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);
        public static readonly Color FolderIcon = Color.FromArgb(245, 158, 11);
        public static readonly Color FolderIconSelected = Color.FromArgb(253, 230, 138);

        public static Font UiFont(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }

        public static Font UiFont(float size)
        {
            return UiFont(size, FontStyle.Regular);
        }

        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = radius * 2f;
            float maxDiameter = Math.Min(rect.Width, rect.Height);
            if (diameter > maxDiameter) diameter = maxDiameter;
            if (diameter <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }

            RectangleF arc = new RectangleF(rect.X, rect.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void DrawFolderIcon(Graphics g, float x, float y, float w, float h, Color color)
        {
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(color))
            {
                using (GraphicsPath tab = RoundedRect(new RectangleF(x, y, w * 0.48f, h * 0.42f), h * 0.12f))
                {
                    g.FillPath(brush, tab);
                }
                using (GraphicsPath body = RoundedRect(new RectangleF(x, y + h * 0.26f, w, h * 0.74f), h * 0.14f))
                {
                    g.FillPath(brush, body);
                }
            }
            g.SmoothingMode = oldMode;
        }

        public static FlatButton PrimaryButton(string text)
        {
            FlatButton b = new FlatButton();
            b.Text = text;
            b.Font = UiFont(9.5f, FontStyle.Bold);
            b.NormalBack = Accent;
            b.HoverBack = AccentHover;
            b.PressedBack = AccentPressed;
            b.SelectedBack = Accent;
            b.SelectedHoverBack = AccentHover;
            b.DisabledBack = Color.FromArgb(203, 213, 225);
            b.NormalFore = Color.White;
            b.HoverFore = Color.White;
            b.SelectedFore = Color.White;
            b.DisabledFore = Color.FromArgb(248, 250, 252);
            b.NormalBorder = Color.Transparent;
            b.HoverBorder = Color.Transparent;
            return b;
        }

        public static FlatButton SecondaryButton(string text)
        {
            FlatButton b = new FlatButton();
            b.Text = text;
            b.Font = UiFont(9.5f, FontStyle.Regular);
            b.NormalBack = Surface;
            b.HoverBack = SectionBack;
            b.PressedBack = Border;
            b.SelectedBack = Surface;
            b.SelectedHoverBack = SectionBack;
            b.DisabledBack = Surface;
            b.NormalFore = Text;
            b.HoverFore = Text;
            b.SelectedFore = Text;
            b.DisabledFore = Faint;
            b.NormalBorder = BorderStrong;
            b.HoverBorder = Faint;
            return b;
        }

        public static FlatButton SegmentButton(string text)
        {
            FlatButton b = new FlatButton();
            b.Text = text;
            b.Font = UiFont(9.5f, FontStyle.Bold);
            b.NormalBack = Color.Transparent;
            b.HoverBack = Border;
            b.PressedBack = BorderStrong;
            b.SelectedBack = AccentSoft;
            b.SelectedHoverBack = AccentSoftPressed;
            b.DisabledBack = Color.Transparent;
            b.NormalFore = Muted;
            b.HoverFore = Text;
            b.SelectedFore = Accent;
            b.DisabledFore = Faint;
            b.NormalBorder = Color.Transparent;
            b.HoverBorder = Color.Transparent;
            return b;
        }
    }
}
