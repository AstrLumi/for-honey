using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace MiAmorApp
{
    public class CareToastWindow : Window
    {
        private DispatcherTimer _closeTimer;

        public CareToastWindow(string message, Action onOpenApp)
        {
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.ResizeMode = ResizeMode.NoResize;
            this.FontFamily = new FontFamily("Segoe UI");

            bool light = UiHelpers.IsLight();
            Border root = new Border();
            root.Margin = new Thickness(12);
            root.CornerRadius = new CornerRadius(16);
            root.Background = UiHelpers.HexA(UiHelpers.TileBgHex, 245);
            root.BorderBrush = UiHelpers.Hex(UiHelpers.AccentC);
            root.BorderThickness = new Thickness(1.2);
            root.Padding = new Thickness(16, 12, 14, 12);
            root.MinWidth = 280;
            root.MaxWidth = 360;
            root.Cursor = Cursors.Hand;
            root.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 16,
                ShadowDepth = 3,
                Opacity = light ? 0.22 : 0.55
            };

            DockPanel dp = new DockPanel();

            Border heartCircle = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                Background = light ? UiHelpers.Hex("#EFE6FA") : UiHelpers.Hex(UiHelpers.WinBgHex),
                BorderBrush = UiHelpers.Hex(UiHelpers.AccentC),
                BorderThickness = new Thickness(1.4),
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock heart = new TextBlock
            {
                Text = "\u2665",
                Foreground = UiHelpers.Hex(UiHelpers.HeartHex),
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            heartCircle.Child = heart;
            DockPanel.SetDock(heartCircle, Dock.Left);
            dp.Children.Add(heartCircle);

            TextBlock closeX = new TextBlock
            {
                Text = "\u2715",
                Foreground = UiHelpers.Hex(UiHelpers.SubC),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(8, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            closeX.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                SafeClose();
            };
            DockPanel.SetDock(closeX, Dock.Right);
            dp.Children.Add(closeX);

            StackPanel texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock
            {
                Text = "For honey",
                Foreground = UiHelpers.Hex(UiHelpers.AccentC),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold
            });
            texts.Children.Add(new TextBlock
            {
                Text = message,
                Foreground = UiHelpers.Hex(UiHelpers.TextC),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            dp.Children.Add(texts);

            root.Child = dp;
            root.MouseLeftButtonUp += delegate
            {
                SafeClose();
                if (onOpenApp != null) onOpenApp();
            };

            this.Content = root;

            this.Loaded += delegate
            {
                Rect area = SystemParameters.WorkArea;
                this.Left = area.Right - this.ActualWidth - 8;
                this.Top = area.Bottom - this.ActualHeight - 8;
            };

            _closeTimer = new DispatcherTimer();
            _closeTimer.Interval = TimeSpan.FromSeconds(9);
            _closeTimer.Tick += delegate { SafeClose(); };
            _closeTimer.Start();
        }

        private void SafeClose()
        {
            try
            {
                if (_closeTimer != null) _closeTimer.Stop();
                this.Close();
            }
            catch { }
        }
    }
}
