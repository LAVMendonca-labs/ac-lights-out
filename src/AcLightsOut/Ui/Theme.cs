using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;

namespace AcLightsOut.Ui
{
    /// <summary>Colours, fonts and DPI scaling shared by every custom control.</summary>
    internal static class Theme
    {
        public static readonly Color Page = Color.FromArgb(241, 245, 249);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color FieldBorder = Color.FromArgb(203, 213, 225);
        public static readonly Color FieldBorderHover = Color.FromArgb(148, 163, 184);
        public static readonly Color FieldDisabled = Color.FromArgb(248, 250, 252);
        public static readonly Color Text = Color.FromArgb(15, 23, 42);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color AccentSoft = Color.FromArgb(219, 234, 254);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color DangerSoft = Color.FromArgb(254, 226, 226);
        public static readonly Color Amber = Color.FromArgb(251, 191, 36);
        public static readonly Color AmberHover = Color.FromArgb(245, 158, 11);
        public static readonly Color AmberText = Color.FromArgb(69, 26, 3);
        public static readonly Color WarnBack = Color.FromArgb(255, 251, 235);
        public static readonly Color WarnBorder = Color.FromArgb(253, 230, 138);
        public static readonly Color WarnText = Color.FromArgb(146, 64, 14);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color HeaderTop = Color.FromArgb(11, 18, 32);
        public static readonly Color HeaderBottom = Color.FromArgb(30, 58, 138);
        public static readonly Color HeaderText = Color.FromArgb(203, 213, 225);
        public static readonly Color Link = Color.FromArgb(125, 211, 252);
        public static readonly Color Disabled = Color.FromArgb(203, 213, 225);
        public static readonly Color DisabledText = Color.FromArgb(148, 163, 184);
        public static readonly Color Chip = Color.FromArgb(241, 245, 249);

        public static readonly string TextFamily = Pick("Segoe UI Variable Text", "Segoe UI");
        public static readonly string DisplayFamily = Pick("Segoe UI Variable Display", "Segoe UI");

        private static float _scale = -1f;

        /// <summary>Screen DPI relative to 96.</summary>
        public static float Scale
        {
            get
            {
                if (_scale < 0f)
                {
                    using (var g = Graphics.FromHwnd(IntPtr.Zero))
                    {
                        _scale = g.DpiX / 96f;
                    }
                }
                return _scale;
            }
        }

        /// <summary>Converts 96-DPI pixels to screen pixels.</summary>
        public static int S(int pixels)
        {
            return (int)Math.Round(pixels * Scale);
        }

        public static Font Font(float points, FontStyle style = FontStyle.Regular)
        {
            return new Font(TextFamily, points, style);
        }

        public static Font Display(float points, FontStyle style = FontStyle.Bold)
        {
            return new Font(DisplayFamily, points, style);
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            var d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        private static string Pick(string preferred, string fallback)
        {
            using (var fonts = new InstalledFontCollection())
            {
                return fonts.Families.Any(f => f.Name == preferred) ? preferred : fallback;
            }
        }
    }
}
