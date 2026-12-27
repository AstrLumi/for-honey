using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MiAmorApp
{
    public class UpdateConfirmDialog : Window
    {
        public bool Accepted { get; private set; }

        public UpdateConfirmDialog(Window owner, string versionLabel)
        {
            Accepted = false;
            this.Owner = owner;
            this.WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.ResizeMode = ResizeMode.NoResize;
            this.ShowInTaskbar = false;
            this.Topmost = true;
            this.FontFamily = new FontFamily("Segoe UI");

            if (UiHelpers.Res != null)
            {
                this.Resources.MergedDictionaries.Add(UiHelpers.Res);
            }

            bool light = UiHelpers.IsLight();
            Border card = new Border();
            card.Margin = new Thickness(14);
            card.CornerRadius = new CornerRadius(18);
            card.Background = UiHelpers.Hex(UiHelpers.TileBgHex);
            card.BorderBrush = UiHelpers.Hex("#22C55E");
            card.BorderThickness = new Thickness(1.3);
            card.Padding = new Thickness(24, 18, 24, 20);
            card.MinWidth = 270;
            card.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 20,
                ShadowDepth = 4,
                Opacity = light ? 0.22 : 0.6
            };

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            // Flechita verde estilo Discord
            Border badge = new Border
            {
                Width = 42,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = UiHelpers.HexA("#22C55E", light ? (byte)45 : (byte)55),
                BorderBrush = UiHelpers.Hex("#22C55E"),
                BorderThickness = new Thickness(1.4),
                Margin = new Thickness(0, 0, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            TextBlock arrow = UiHelpers.Icon("\uE896", 18, light ? "#15803D" : "#4ADE80");
            arrow.HorizontalAlignment = HorizontalAlignment.Center;
            arrow.VerticalAlignment = VerticalAlignment.Center;
            badge.Child = arrow;
            sp.Children.Add(badge);

            TextBlock title = UiHelpers.Label("¿Actualizar?", 17, UiHelpers.TextC, FontWeights.Bold);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.TextAlignment = TextAlignment.Center;
            sp.Children.Add(title);

            if (!string.IsNullOrWhiteSpace(versionLabel))
            {
                TextBlock sub = UiHelpers.Label(versionLabel, 12, UiHelpers.SubC, FontWeights.Normal);
                sub.HorizontalAlignment = HorizontalAlignment.Center;
                sub.TextAlignment = TextAlignment.Center;
                sub.Margin = new Thickness(0, 3, 0, 0);
                sp.Children.Add(sub);
            }

            StackPanel btns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 16, 0, 0)
            };

            Button yesBtn = UiHelpers.Btn("Sí", "primary", delegate
            {
                Accepted = true;
                this.DialogResult = true;
                this.Close();
            });
            yesBtn.Background = UiHelpers.Hex("#22C55E");
            yesBtn.Foreground = Brushes.White;
            yesBtn.MinWidth = 84;
            yesBtn.Margin = new Thickness(0, 0, 10, 0);
            btns.Children.Add(yesBtn);

            Button noBtn = UiHelpers.Btn("No", "subtle", delegate
            {
                Accepted = false;
                this.DialogResult = false;
                this.Close();
            });
            noBtn.MinWidth = 84;
            btns.Children.Add(noBtn);

            sp.Children.Add(btns);
            card.Child = sp;
            this.Content = card;
        }
    }

    public class UpdateLoadingWindow : Window
    {
        private Image _catImg;
        private TextBlock _loadingText;
        private DispatcherTimer _animTimer;
        private List<BitmapSource> _gifFrames = new List<BitmapSource>();
        private int _frameIndex = 0;
        private int _tickCount = 0;
        private TranslateTransform _bounce;
        private RotateTransform _tilt;

        public UpdateLoadingWindow(Window owner)
        {
            this.Owner = owner;
            this.WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.ResizeMode = ResizeMode.NoResize;
            this.ShowInTaskbar = false;
            this.Topmost = true;
            this.FontFamily = new FontFamily("Segoe UI");

            bool light = UiHelpers.IsLight();
            Border card = new Border();
            card.Margin = new Thickness(14);
            card.CornerRadius = new CornerRadius(20);
            card.Background = UiHelpers.Hex(UiHelpers.TileBgHex);
            card.BorderBrush = UiHelpers.Hex(UiHelpers.AccentC);
            card.BorderThickness = new Thickness(1.3);
            card.Padding = new Thickness(32, 22, 32, 22);
            card.MinWidth = 230;
            card.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 22,
                ShadowDepth = 4,
                Opacity = light ? 0.22 : 0.6
            };

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            _bounce = new TranslateTransform(0, 0);
            _tilt = new RotateTransform(0);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(_tilt);
            tg.Children.Add(_bounce);

            _catImg = new Image();
            _catImg.Width = 112;
            _catImg.Height = 112;
            _catImg.Stretch = Stretch.Uniform;
            _catImg.RenderTransformOrigin = new Point(0.5, 0.5);
            _catImg.RenderTransform = tg;
            RenderOptions.SetBitmapScalingMode(_catImg, BitmapScalingMode.NearestNeighbor);
            LoadCatVisual();

            Border imgWrap = new Border
            {
                Height = 124,
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = _catImg
            };
            sp.Children.Add(imgWrap);

            _loadingText = UiHelpers.Label("cargando...", 14.5, UiHelpers.TextC, FontWeights.SemiBold);
            _loadingText.HorizontalAlignment = HorizontalAlignment.Center;
            _loadingText.TextAlignment = TextAlignment.Center;
            _loadingText.Margin = new Thickness(0, 6, 0, 0);
            sp.Children.Add(_loadingText);

            card.Child = sp;
            this.Content = card;

            _animTimer = new DispatcherTimer();
            _animTimer.Interval = TimeSpan.FromMilliseconds(140);
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();

            this.Closed += delegate
            {
                if (_animTimer != null) _animTimer.Stop();
            };
        }

        public void SetStatus(string text)
        {
            if (_loadingText != null && !string.IsNullOrWhiteSpace(text))
            {
                _loadingText.Text = text;
            }
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            _tickCount++;

            if (_gifFrames.Count > 1)
            {
                _frameIndex = (_frameIndex + 1) % _gifFrames.Count;
                _catImg.Source = _gifFrames[_frameIndex];
            }
            else
            {
                // Rebote suave y tierno para el gatito pixel art
                double phase = _tickCount * 0.65;
                _bounce.Y = -Math.Abs(Math.Sin(phase)) * 7.0;
                _tilt.Angle = Math.Sin(phase * 0.5) * 4.0;
            }

            string dots = new string('.', (_tickCount % 3) + 1);
            _loadingText.Text = "cargando" + dots;
        }

        private void LoadCatVisual()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
                string customGif = Path.Combine(exeDir, "loader.gif");
                if (File.Exists(customGif))
                {
                    using (FileStream fs = File.OpenRead(customGif))
                    {
                        GifBitmapDecoder decoder = new GifBitmapDecoder(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                        foreach (BitmapFrame f in decoder.Frames)
                        {
                            _gifFrames.Add(f);
                        }
                    }
                    if (_gifFrames.Count > 0)
                    {
                        _catImg.Source = _gifFrames[0];
                        return;
                    }
                }

                // Cargar el gatito pixel art incrustado dentro del ejecutable
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream st = asm.GetManifestResourceStream("loader_cat.png"))
                {
                    if (st != null)
                    {
                        BitmapImage bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.StreamSource = st;
                        bmp.EndInit();
                        bmp.Freeze();
                        _catImg.Source = bmp;
                        return;
                    }
                }

                // Fallback al archivo en disco junto al .exe
                string localPng = Path.Combine(exeDir, "loader_cat.png");
                if (File.Exists(localPng))
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(localPng, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    _catImg.Source = bmp;
                }
            }
            catch { }
        }
    }
}
