using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace AcLightsOut
{
    internal static class Program
    {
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
            using (var form = new MainForm())
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-32000, -32000);
                form.ShowInTaskbar = false;
                form.Show();
                form.LoadDemo(true);
                Application.DoEvents();
                using (var window = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(window, new Rectangle(Point.Empty, form.Size));

                    // Keep only the client area: the off-screen title bar renders in the classic style.
                    var origin = form.PointToScreen(Point.Empty);
                    var client = new Rectangle(origin.X - form.Left, origin.Y - form.Top, form.ClientSize.Width, form.ClientSize.Height);
                    using (var cropped = window.Clone(client, window.PixelFormat))
                    {
                        cropped.Save(path, ImageFormat.Png);
                    }
                }
                form.Close();
            }
            return 0;
        }
    }
}
