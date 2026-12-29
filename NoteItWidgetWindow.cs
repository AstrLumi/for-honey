using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace MiAmorApp
{
    public class NoteItWidgetWindow : Window
    {
        private Border _card;
        private TextBlock _fromLabel;
        private TextBlock _timeLabel;
        private Canvas _drawCanvas;
        private TextBlock _msgText;
        private Border _canvasWrap;
        private Action _onOpenNoteIt;

        public NoteItWidgetWindow(NoteItItem item, Action onOpenNoteIt)
        {
            _onOpenNoteIt = onOpenNoteIt;

            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.ResizeMode = ResizeMode.NoResize;
            this.FontFamily = new FontFamily("Segoe UI");

            _card = new Border();
            _card.Margin = new Thickness(12);
            _card.CornerRadius = new CornerRadius(18);
            _card.BorderBrush = UiHelpers.Hex(UiHelpers.AccentC);
            _card.BorderThickness = new Thickness(1.3);
            _card.Padding = new Thickness(14, 12, 14, 14);
            _card.Width = 290;
            _card.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 18,
                ShadowDepth = 4,
                Opacity = 0.45
            };
            _card.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2)
                {
                    if (_onOpenNoteIt != null) _onOpenNoteIt();
                }
                else if (e.LeftButton == MouseButtonState.Pressed)
                {
                    try { this.DragMove(); } catch { }
                }
            };

            StackPanel sp = new StackPanel();

            // Cabecera del widget
            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            StackPanel rightCtrls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock replyBtn = new TextBlock
            {
                Text = "Responder",
                Foreground = UiHelpers.Hex(UiHelpers.AccentC),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand
            };
            replyBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (_onOpenNoteIt != null) _onOpenNoteIt();
            };
            rightCtrls.Children.Add(replyBtn);

            TextBlock closeX = new TextBlock
            {
                Text = "\u2715",
                Foreground = UiHelpers.Hex("#A69FB5"),
                FontSize = 11.5,
                Cursor = Cursors.Hand
            };
            closeX.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                this.Hide();
            };
            rightCtrls.Children.Add(closeX);
            DockPanel.SetDock(rightCtrls, Dock.Right);
            head.Children.Add(rightCtrls);

            StackPanel leftHead = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            leftHead.Children.Add(new TextBlock
            {
                Text = "\u2665 ",
                Foreground = UiHelpers.Hex("#F472B6"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
            _fromLabel = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            leftHead.Children.Add(_fromLabel);
            _timeLabel = new TextBlock
            {
                FontSize = 10.5,
                Margin = new Thickness(6, 1, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            leftHead.Children.Add(_timeLabel);
            head.Children.Add(leftHead);
            sp.Children.Add(head);

            // Lienzo del dibujo (escala proporcional de 320x220 -> 260x179)
            _canvasWrap = new Border
            {
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true,
                Margin = new Thickness(0, 0, 0, 8),
                Width = 260,
                Height = 179
            };
            _drawCanvas = new Canvas { Width = 260, Height = 179 };
            _canvasWrap.Child = _drawCanvas;
            sp.Children.Add(_canvasWrap);

            _msgText = new TextBlock
            {
                FontSize = 13.5,
                FontWeight = FontWeights.Medium,
                TextWrapping = TextWrapping.Wrap
            };
            sp.Children.Add(_msgText);

            _card.Child = sp;
            this.Content = _card;

            UpdateContent(item);

            this.Loaded += delegate
            {
                Rect area = SystemParameters.WorkArea;
                this.Left = area.Right - this.ActualWidth - 10;
                this.Top = area.Bottom - this.ActualHeight - 10;
            };
        }

        public void UpdateContent(NoteItItem item)
        {
            if (item == null) return;
            string bgHex = string.IsNullOrWhiteSpace(item.bg) ? UiHelpers.TileBgHex : item.bg;
            bool isLightBg = IsLightColor(bgHex);

            _card.Background = UiHelpers.HexA(bgHex, 246);
            _fromLabel.Text = string.IsNullOrWhiteSpace(item.from) ? "For honey" : item.from;
            _fromLabel.Foreground = UiHelpers.Hex(isLightBg ? "#2E2136" : "#F4F2F8");
            _timeLabel.Text = item.ts ?? "";
            _timeLabel.Foreground = UiHelpers.Hex(isLightBg ? "#766485" : "#A69FB5");

            _drawCanvas.Children.Clear();
            bool hasDrawing = item.s != null && item.s.Count > 0;
            _canvasWrap.Visibility = hasDrawing ? Visibility.Visible : Visibility.Collapsed;
            _canvasWrap.Background = UiHelpers.HexA(isLightBg ? "#000000" : "#FFFFFF", 12);

            if (hasDrawing)
            {
                RenderStrokesOnCanvas(_drawCanvas, item.s, 260.0 / NoteItService.CanvasWidth, 179.0 / NoteItService.CanvasHeight, bgHex);
            }

            if (string.IsNullOrWhiteSpace(item.text))
            {
                _msgText.Visibility = Visibility.Collapsed;
            }
            else
            {
                _msgText.Visibility = Visibility.Visible;
                _msgText.Text = item.text;
                _msgText.Foreground = UiHelpers.Hex(isLightBg ? "#2E2136" : "#FFFFFF");
            }
        }

        public static void RenderStrokesOnCanvas(Canvas canvas, List<NoteItStroke> strokes, double scaleX, double scaleY, string cardBgHex)
        {
            if (canvas == null || strokes == null) return;
            string eraseHex = NoteItService.IsSafeHexColor(cardBgHex) ? cardBgHex : "#22222A";
            int limitS = Math.Min(NoteItService.MaxStrokes, strokes.Count);
            for (int sIdx = 0; sIdx < limitS; sIdx++)
            {
                NoteItStroke st = strokes[sIdx];
                if (st == null || st.p == null || st.p.Count < 2) continue;
                string colHex = (st.c == "ERASE") ? eraseHex : (NoteItService.IsSafeHexColor(st.c) ? st.c : "#F472B6");
                SolidColorBrush brush = UiHelpers.Hex(colHex);
                double clampedW = Math.Max(1.0, Math.Min(20.0, st.w > 0 ? st.w : 3.0));
                double thickness = Math.Max(1.5, clampedW * scaleX);
                int maxPts = Math.Min(NoteItService.MaxPointsPerStroke * 2, st.p.Count);

                if (maxPts == 2)
                {
                    Ellipse dot = new Ellipse
                    {
                        Width = thickness,
                        Height = thickness,
                        Fill = brush
                    };
                    Canvas.SetLeft(dot, st.p[0] * scaleX - thickness / 2.0);
                    Canvas.SetTop(dot, st.p[1] * scaleY - thickness / 2.0);
                    canvas.Children.Add(dot);
                    continue;
                }

                Polyline line = new Polyline
                {
                    Stroke = brush,
                    StrokeThickness = thickness,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round
                };
                PointCollection pts = new PointCollection();
                for (int i = 0; i + 1 < maxPts; i += 2)
                {
                    pts.Add(new Point(st.p[i] * scaleX, st.p[i + 1] * scaleY));
                }
                line.Points = pts;
                canvas.Children.Add(line);
            }
        }

        public static bool IsLightColor(string hex)
        {
            Color c = UiHelpers.ColorFromHex(hex);
            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
            return lum > 150;
        }
    }

    public class NoteItToastWindow : Window
    {
        private System.Windows.Threading.DispatcherTimer _autoClose;

        public NoteItToastWindow(NoteItItem item, Action onOpenNoteIt, Action onPinWidget)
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

            bool lightApp = UiHelpers.IsLight();
            Border root = new Border();
            root.Margin = new Thickness(12);
            root.CornerRadius = new CornerRadius(18);
            root.Background = UiHelpers.HexA(UiHelpers.TileBgHex, 248);
            root.BorderBrush = UiHelpers.Hex("#F472B6");
            root.BorderThickness = new Thickness(1.4);
            root.Padding = new Thickness(14, 12, 14, 12);
            root.Width = 315;
            root.Cursor = Cursors.Hand;
            root.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 20,
                ShadowDepth = 4,
                Opacity = lightApp ? 0.24 : 0.55
            };

            StackPanel sp = new StackPanel();

            // Encabezado: "Tienes una nueva nota!! <3"
            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            TextBlock closeX = new TextBlock
            {
                Text = "\u2715",
                Foreground = UiHelpers.Hex(UiHelpers.SubC),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Top,
                Cursor = Cursors.Hand
            };
            closeX.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                SafeClose();
            };
            DockPanel.SetDock(closeX, Dock.Right);
            head.Children.Add(closeX);

            StackPanel titleWrap = new StackPanel();
            StackPanel titleLine = new StackPanel { Orientation = Orientation.Horizontal };
            titleLine.Children.Add(new TextBlock
            {
                Text = "\u2665 ",
                Foreground = UiHelpers.Hex("#F472B6"),
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center
            });
            titleLine.Children.Add(new TextBlock
            {
                Text = "Tienes una nueva nota!! <3",
                Foreground = UiHelpers.Hex(UiHelpers.TextC),
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            titleWrap.Children.Add(titleLine);

            string who = string.IsNullOrWhiteSpace(item.from) ? "For honey" : "De: " + item.from;
            if (!string.IsNullOrWhiteSpace(item.ts)) who += "  ·  " + item.ts;
            titleWrap.Children.Add(new TextBlock
            {
                Text = who,
                Foreground = UiHelpers.Hex(UiHelpers.SubC),
                FontSize = 11,
                Margin = new Thickness(0, 1, 0, 0)
            });
            head.Children.Add(titleWrap);
            sp.Children.Add(head);

            // Mini vista previa (imagen pequeña del NoteIt enviado)
            string bgHex = string.IsNullOrWhiteSpace(item.bg) ? "#22222A" : item.bg;
            bool lightCard = NoteItWidgetWindow.IsLightColor(bgHex);
            Border previewCard = new Border
            {
                Background = UiHelpers.Hex(bgHex),
                BorderBrush = UiHelpers.HexA(UiHelpers.AccentC, 120),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 8)
            };

            StackPanel pvStack = new StackPanel();
            if (item.s != null && item.s.Count > 0)
            {
                double w = 220.0;
                double h = 151.0;
                Border cw = new Border
                {
                    Width = w,
                    Height = h,
                    CornerRadius = new CornerRadius(9),
                    Background = UiHelpers.HexA(lightCard ? "#000000" : "#FFFFFF", 12),
                    ClipToBounds = true,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, string.IsNullOrWhiteSpace(item.text) ? 0 : 6)
                };
                Canvas miniCanvas = new Canvas { Width = w, Height = h };
                NoteItWidgetWindow.RenderStrokesOnCanvas(miniCanvas, item.s, w / NoteItService.CanvasWidth, h / NoteItService.CanvasHeight, bgHex);
                cw.Child = miniCanvas;
                pvStack.Children.Add(cw);
            }

            if (!string.IsNullOrWhiteSpace(item.text))
            {
                string shortText = item.text.Length > 120 ? item.text.Substring(0, 120) + "…" : item.text;
                pvStack.Children.Add(new TextBlock
                {
                    Text = shortText,
                    Foreground = UiHelpers.Hex(lightCard ? "#2E2136" : "#FFFFFF"),
                    FontSize = 12.5,
                    FontWeight = FontWeights.Medium,
                    TextWrapping = TextWrapping.Wrap
                });
            }
            previewCard.Child = pvStack;
            sp.Children.Add(previewCard);

            // Acciones rápidas
            DockPanel foot = new DockPanel();
            TextBlock pinLink = new TextBlock
            {
                Text = "Fijar widget",
                Foreground = UiHelpers.Hex(UiHelpers.SubC),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            pinLink.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                SafeClose();
                if (onPinWidget != null) onPinWidget();
            };
            DockPanel.SetDock(pinLink, Dock.Right);
            foot.Children.Add(pinLink);

            TextBlock openLink = new TextBlock
            {
                Text = "Abrir y responder →",
                Foreground = UiHelpers.Hex(UiHelpers.AccentC),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            foot.Children.Add(openLink);
            sp.Children.Add(foot);

            root.Child = sp;
            root.MouseLeftButtonUp += delegate
            {
                SafeClose();
                if (onOpenNoteIt != null) onOpenNoteIt();
            };
            this.Content = root;

            this.Loaded += delegate
            {
                Rect area = SystemParameters.WorkArea;
                this.Left = area.Right - this.ActualWidth - 10;
                this.Top = area.Bottom - this.ActualHeight - 10;
                try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
            };

            _autoClose = new System.Windows.Threading.DispatcherTimer();
            _autoClose.Interval = TimeSpan.FromSeconds(14);
            _autoClose.Tick += delegate { SafeClose(); };
            _autoClose.Start();
        }

        private void SafeClose()
        {
            try
            {
                if (_autoClose != null) _autoClose.Stop();
                this.Close();
            }
            catch { }
        }
    }
}
