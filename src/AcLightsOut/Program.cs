using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using AcLightsOut.Ui;

namespace AcLightsOut
{
    internal static class Program
    {
        private static readonly Color CalloutColor = Color.FromArgb(249, 115, 22);

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // AcLightsOut.exe --render out.png [pt|en]  ->  screenshot with sample data, no account needed.
            if (args.Length >= 2 && args[0] == "--render")
            {
                return Render(args[1], args.Length >= 3 ? args[2] : null);
            }

            // AcLightsOut.exe --render-guide <folder> pt|en  ->  annotated screenshots of each setup step.
            if (args.Length >= 3 && args[0] == "--render-guide")
            {
                return RenderGuide(args[1], args[2]);
            }

            var form = new MainForm();

            // AcLightsOut.exe --demo  ->  the real window with sample data; nothing is sent to SmartThings.
            if (args.Length >= 1 && args[0] == "--demo")
            {
                form.LoadDemo(false);
            }
            Application.Run(form);
            return 0;
        }

        private static int Render(string path, string language)
        {
            if (language != null)
            {
                Strings.Language = language;
            }
            using (var form = OpenOffscreen(false))
            using (var client = CaptureClient(form))
            {
                client.Save(path, ImageFormat.Png);
                form.Close();
            }
            return 0;
        }

        private static int RenderGuide(string folder, string language)
        {
            Strings.Language = language;
            var pt = language == Strings.Portuguese;
            Directory.CreateDirectory(folder);
            using (var form = OpenOffscreen(true))
            using (var client = CaptureClient(form))
            {
                var r = form.GuideRects();
                var margin = Theme.S(14);
                SaveStep(client, r["connectCard"], Path.Combine(folder, "app-1-connect-" + language + ".png"), margin,
                    Callout(r, "token", pt ? "1. Cole o token" : "1. Paste your token", true),
                    Callout(r, "connect", pt ? "2. Clique em Conectar" : "2. Click Connect"));
                SaveStep(client, r["deviceCard"], Path.Combine(folder, "app-2-device-" + language + ".png"), margin,
                    Callout(r, "devices", pt ? "3. Escolha o ar" : "3. Pick your AC"),
                    Callout(r, "conflict", pt ? "Regra antiga? Remova aqui" : "Old rule? Remove it here"));
                SaveStep(client, r["settingsCard"], Path.Combine(folder, "app-3-settings-" + language + ".png"), margin,
                    Callout(r, "fields", pt ? "4. Escolha o que acontece ao ligar" : "4. Choose what happens at power-on"));
                SaveStep(client, r["actionBar"], Path.Combine(folder, "app-4-save-" + language + ".png"), margin,
                    Callout(r, "save", pt ? "5. Salve" : "5. Save"));
                form.Close();
            }
            return 0;
        }

        private static MainForm OpenOffscreen(bool showConflict)
        {
            var form = new MainForm
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
                ShowInTaskbar = false
            };
            if (showConflict)
            {
                // Guide screenshots: tall enough that nothing scrolls under the sticky action bar.
                form.ClientSize = new Size(form.ClientSize.Width, Theme.S(1120));
            }
            form.Show();
            form.LoadDemo(true, showConflict);
            Application.DoEvents();
            return form;
        }

        /// <summary>Client area only: the off-screen title bar renders in the classic style.</summary>
        private static Bitmap CaptureClient(Form form)
        {
            using (var window = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(window, new Rectangle(Point.Empty, form.Size));
                var origin = form.PointToScreen(Point.Empty);
                var client = new Rectangle(origin.X - form.Left, origin.Y - form.Top, form.ClientSize.Width, form.ClientSize.Height);
                return window.Clone(client, window.PixelFormat);
            }
        }

        private sealed class Mark
        {
            public Rectangle Target;
            public string Label;
            public bool LabelLeft;
        }

        private static Mark Callout(Dictionary<string, Rectangle> rects, string key, string label, bool labelLeft = false)
        {
            Rectangle rect;
            return rects.TryGetValue(key, out rect) ? new Mark { Target = rect, Label = label, LabelLeft = labelLeft } : null;
        }

        /// <summary>Crops one part of the window and draws numbered orange callouts on it.</summary>
        private static void SaveStep(Bitmap client, Rectangle part, string path, int margin, params Mark[] callouts)
        {
            var crop = Rectangle.Intersect(Rectangle.Inflate(part, margin, margin), new Rectangle(Point.Empty, client.Size));
            using (var image = client.Clone(crop, client.PixelFormat))
            using (var g = Graphics.FromImage(image))
            using (var pen = new Pen(CalloutColor, Theme.S(3)))
            using (var fill = new SolidBrush(CalloutColor))
            using (var font = new Font(Theme.TextFamily, 10.5f, FontStyle.Bold))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                foreach (var item in callouts)
                {
                    if (item == null)
                    {
                        continue;
                    }
                    var target = item.Target;
                    target.Offset(-crop.X, -crop.Y);
                    var box = Rectangle.Inflate(target, Theme.S(4), Theme.S(4));
                    using (var path2 = Theme.Round(box, Theme.S(12)))
                    {
                        g.DrawPath(pen, path2);
                    }

                    var text = item.Label;
                    var size = g.MeasureString(text, font);
                    var label = new RectangleF(0, 0, size.Width + Theme.S(18), size.Height + Theme.S(8));
                    // Sit on the box's top edge, right-aligned, kept inside the image.
                    label.X = item.LabelLeft
                        ? box.Left + Theme.S(12)
                        : Math.Max(Theme.S(4), Math.Min(box.Right - label.Width, image.Width - label.Width - Theme.S(4)));
                    label.Y = Math.Max(Theme.S(2), box.Top - label.Height / 2f);
                    using (var labelPath = Theme.Round(label, label.Height / 2f))
                    {
                        g.FillPath(fill, labelPath);
                    }
                    g.DrawString(text, font, Brushes.White, label.X + Theme.S(9), label.Y + Theme.S(4));
                }
                image.Save(path, ImageFormat.Png);
            }
        }
    }
}
