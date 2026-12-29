using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiAmorApp
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "ForHoney_SingleInstance_Mutex_v1", out createdNew);
            if (!createdNew)
            {
                return;
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            MainWindow win = new MainWindow();
            app.MainWindow = win;
            win.Show();

            app.Run();
        }

        public static Bitmap RenderHeartBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(System.Drawing.Color.Transparent);

                float s = size / 32f;
                using (SolidBrush bg = new SolidBrush(System.Drawing.Color.FromArgb(255, 0x34, 0x15, 0x39)))
                using (System.Drawing.Pen border = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 0xE8, 0x79, 0xF9), 2.1f * s))
                {
                    g.FillEllipse(bg, 1.2f * s, 1.2f * s, 29.6f * s, 29.6f * s);
                    g.DrawEllipse(border, 1.2f * s, 1.2f * s, 29.6f * s, 29.6f * s);
                }

                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddBezier(16f * s, 24.2f * s, 6f * s, 17f * s, 7f * s, 9f * s, 13f * s, 10f * s);
                    path.AddBezier(13f * s, 10f * s, 15f * s, 10f * s, 16f * s, 12f * s, 16f * s, 13f * s);
                    path.AddBezier(16f * s, 13f * s, 16f * s, 12f * s, 17f * s, 10f * s, 19f * s, 10f * s);
                    path.AddBezier(19f * s, 10f * s, 25f * s, 9f * s, 26f * s, 17f * s, 16f * s, 24.2f * s);
                    using (SolidBrush heart = new SolidBrush(System.Drawing.Color.FromArgb(255, 0xF4, 0x72, 0xB6)))
                    {
                        g.FillPath(heart, path);
                    }
                }
            }
            return bmp;
        }

        public static Icon CreatePurpleHeartIcon()
        {
            using (Bitmap bmp = RenderHeartBitmap(32))
            {
                IntPtr hIcon = bmp.GetHicon();
                return Icon.FromHandle(hIcon);
            }
        }

        public static ImageSource CreateWindowIconSource()
        {
            try
            {
                using (Bitmap bmp = RenderHeartBitmap(128))
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    ms.Position = 0;
                    BitmapImage img = new BitmapImage();
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.StreamSource = ms;
                    img.EndInit();
                    img.Freeze();
                    return img;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
