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
                RenderStrokesOnCanvas(_drawCanvas, item.s, 260.0 / NoteItService.CanvasWidth, 179.0 / NoteItService.CanvasHeight);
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

        public static void RenderStrokesOnCanvas(Canvas canvas, List<NoteItStroke> strokes, double scaleX, double scaleY)
        {
            if (canvas == null || strokes == null) return;
            foreach (NoteItStroke st in strokes)
            {
                if (st == null || st.p == null || st.p.Count < 2) continue;
                SolidColorBrush brush = UiHelpers.Hex(string.IsNullOrWhiteSpace(st.c) ? "#F472B6" : st.c);
                double thickness = Math.Max(1.5, (st.w > 0 ? st.w : 3.0) * scaleX);

                if (st.p.Count == 2)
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
                for (int i = 0; i + 1 < st.p.Count; i += 2)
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
}
