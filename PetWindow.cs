using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MiAmorApp
{
    public class PetWindow : Window
    {
        private AppSettings _settings;
        private Action<string> _onModeChanged;

        private Image _spriteImg;
        private ScaleTransform _flipTransform;
        private RotateTransform _headTiltTransform;
        private TranslateTransform _bobTransform;

        private StackPanel _menuCircles;
        private Border _foodCircleBtn;
        private Border _walkCircleBtn;
        private Border _sitCircleBtn;

        private Border _bubbleBorder;
        private TextBlock _bubbleText;
        private Action _bubbleClickAction;
        private DispatcherTimer _bubbleHideTimer;

        private DispatcherTimer _animTimer;
        private DispatcherTimer _moveTimer;
        private Random _rng = new Random();

        private Dictionary<string, BitmapImage> _spriteCache = new Dictionary<string, BitmapImage>();
        private int _animTick = 0;
        private int _walkDir = 1; // 1 = right (original sprite faces right), -1 = left
        private int _pauseTicks = 0;
        private int _idleHeadTicks = 0;
        private double _idleTiltAngle = 0;

        // Drag vs click tracking
        private bool _mouseDown = false;
        private bool _dragging = false;
        private Point _downScreenPos;
        private double _startWinLeft;
        private double _startWinTop;

        public PetWindow(AppSettings settings, Action<string> onModeChanged)
        {
            _settings = settings;
            _onModeChanged = onModeChanged;

            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.ResizeMode = ResizeMode.NoResize;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.FontFamily = new FontFamily("Segoe UI");

            BuildVisualTree();
            ApplySettings(_settings);

            this.Loaded += delegate
            {
                Rect area = SystemParameters.WorkArea;
                this.Left = area.Right - Math.Max(220, this.ActualWidth) - 40;
                this.Top = area.Bottom - this.ActualHeight + 4;
            };

            _animTimer = new DispatcherTimer();
            _animTimer.Interval = TimeSpan.FromMilliseconds(260);
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();

            _moveTimer = new DispatcherTimer();
            _moveTimer.Interval = TimeSpan.FromMilliseconds(40);
            _moveTimer.Tick += OnMoveTick;
            _moveTimer.Start();

            this.Closed += delegate
            {
                if (_animTimer != null) _animTimer.Stop();
                if (_moveTimer != null) _moveTimer.Stop();
                if (_bubbleHideTimer != null) _bubbleHideTimer.Stop();
            };
        }

        private void BuildVisualTree()
        {
            StackPanel root = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(8, 8, 8, 2)
            };

            // ===== 1. BURBUJA DE TEXTO (notificaciones modificables) =====
            _bubbleBorder = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 8, 12, 8),
                MaxWidth = 230,
                Margin = new Thickness(0, 0, 0, 6),
                HorizontalAlignment = HorizontalAlignment.Center,
                Cursor = Cursors.Hand,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 12, ShadowDepth = 2, Opacity = 0.4 }
            };
            _bubbleText = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center
            };
            _bubbleBorder.Child = _bubbleText;
            _bubbleBorder.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                HideSpeechBubble();
                if (_bubbleClickAction != null) _bubbleClickAction();
            };
            root.Children.Add(_bubbleBorder);

            // ===== 2. LOS 3 CIRCULITOS SOBRE SU CABEZA (al hacer clic) =====
            _menuCircles = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 0, 0, 6)
            };

            _walkCircleBtn = CreateCircleAction(DrawPawIcon(), "Caminar libre por el escritorio", delegate
            {
                SetMode("walk");
                _menuCircles.Visibility = Visibility.Collapsed;
            });
            _walkCircleBtn.Margin = new Thickness(0, 0, 8, 0);
            _menuCircles.Children.Add(_walkCircleBtn);

            _sitCircleBtn = CreateCircleAction(DrawSittingAnimalIcon(), "Sentarse y quedarse aquí", delegate
            {
                SetMode("sit");
                _menuCircles.Visibility = Visibility.Collapsed;
            });
            _sitCircleBtn.Margin = new Thickness(0, 0, 8, 0);
            _menuCircles.Children.Add(_sitCircleBtn);

            _foodCircleBtn = CreateCircleAction(DrawFoodIcon("cat"), "Dar de comer", delegate
            {
                SetMode("eat");
                _menuCircles.Visibility = Visibility.Collapsed;
            });
            _menuCircles.Children.Add(_foodCircleBtn);

            root.Children.Add(_menuCircles);

            // ===== 3. SPRITE PIXEL ART 4-BIT DE LA MASCOTA =====
            _flipTransform = new ScaleTransform(1, 1);
            _headTiltTransform = new RotateTransform(0);
            _bobTransform = new TranslateTransform(0, 0);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(_flipTransform);
            tg.Children.Add(_headTiltTransform);
            tg.Children.Add(_bobTransform);

            _spriteImg = new Image
            {
                Width = 112,
                Height = 112,
                Stretch = Stretch.Uniform,
                RenderTransformOrigin = new Point(0.5, 0.75),
                RenderTransform = tg,
                Cursor = Cursors.Hand
            };
            RenderOptions.SetBitmapScalingMode(_spriteImg, BitmapScalingMode.NearestNeighbor);
            _spriteImg.MouseLeftButtonDown += OnPetMouseDown;
            _spriteImg.MouseMove += OnPetMouseMove;
            _spriteImg.MouseLeftButtonUp += OnPetMouseUp;

            root.Children.Add(_spriteImg);
            this.Content = root;
        }

        private Border CreateCircleAction(UIElement iconVisual, string tooltip, Action onClick)
        {
            Border b = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = UiHelpers.HexA("#22222A", 242),
                BorderBrush = UiHelpers.Hex("#C084FC"),
                BorderThickness = new Thickness(1.4),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Child = iconVisual,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 2, Opacity = 0.45 }
            };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (onClick != null) onClick();
            };
            return b;
        }

        // Ícono 1: Huellas (caminar libre)
        private UIElement DrawPawIcon()
        {
            Canvas c = new Canvas { Width = 22, Height = 22 };
            Brush br = UiHelpers.Hex("#F472B6");
            AddEllipse(c, 7, 11, 8, 7, br);   // main pad
            AddEllipse(c, 3, 7, 4, 4.5, br);  // toe 1
            AddEllipse(c, 7, 4, 4, 4.5, br);  // toe 2
            AddEllipse(c, 11.5, 4, 4, 4.5, br);// toe 3
            AddEllipse(c, 15, 7, 4, 4.5, br); // toe 4
            return c;
        }

        // Ícono 2: Silueta de animalito sentado
        private UIElement DrawSittingAnimalIcon()
        {
            Canvas c = new Canvas { Width = 22, Height = 22 };
            Brush br = UiHelpers.Hex("#C084FC");
            // Orejitas
            Polygon earL = new Polygon { Fill = br, Points = new PointCollection { new Point(6, 7), new Point(7, 2), new Point(10, 6) } };
            Polygon earR = new Polygon { Fill = br, Points = new PointCollection { new Point(12, 6), new Point(15, 2), new Point(16, 7) } };
            c.Children.Add(earL);
            c.Children.Add(earR);
            // Cabecita y cuerpo sentadito
            AddEllipse(c, 6, 5, 10, 8, br);
            AddEllipse(c, 5.5, 11, 11, 9, br);
            // Colita curva
            Polyline tail = new Polyline
            {
                Stroke = br,
                StrokeThickness = 2.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Points = new PointCollection { new Point(15.5, 18), new Point(19, 16), new Point(19.5, 12) }
            };
            c.Children.Add(tail);
            return c;
        }

        // Ícono 3: Platito con pescado (foca y gato) o platito con césped (vaca y caballo)
        private UIElement DrawFoodIcon(string petType)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            // Platito abajo
            AddEllipse(c, 3, 15, 18, 5, UiHelpers.Hex("#E2E8F0"));
            AddEllipse(c, 5, 16, 14, 3, UiHelpers.Hex("#CBD5E1"));

            if (petType == "seal" || petType == "cat")
            {
                // Pescado azul sobre el platito
                Brush fish = UiHelpers.Hex("#38BDF8");
                AddEllipse(c, 6, 8, 10, 7, fish);
                Polygon tail = new Polygon { Fill = fish, Points = new PointCollection { new Point(15, 11.5), new Point(20, 8), new Point(20, 15) } };
                c.Children.Add(tail);
                AddEllipse(c, 8.5, 10.2, 2, 2, UiHelpers.Hex("#0F172A")); // ojito
            }
            else
            {
                // Césped verde fresco sobre el platito (vaca y caballo)
                Brush g1 = UiHelpers.Hex("#22C55E");
                Brush g2 = UiHelpers.Hex("#4ADE80");
                Polygon b1 = new Polygon { Fill = g1, Points = new PointCollection { new Point(9, 16), new Point(5, 7), new Point(11, 15) } };
                Polygon b2 = new Polygon { Fill = g2, Points = new PointCollection { new Point(11, 16), new Point(12, 5), new Point(14, 16) } };
                Polygon b3 = new Polygon { Fill = g1, Points = new PointCollection { new Point(13, 16), new Point(19, 7), new Point(16, 16) } };
                c.Children.Add(b1);
                c.Children.Add(b2);
                c.Children.Add(b3);
            }
            return c;
        }

        private static void AddEllipse(Canvas c, double x, double y, double w, double h, Brush fill)
        {
            Ellipse e = new Ellipse { Width = w, Height = h, Fill = fill };
            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);
            c.Children.Add(e);
        }

        public void ApplySettings(AppSettings settings)
        {
            _settings = settings;
            double sz = Math.Max(64, Math.Min(200, settings.PetSize));
            _spriteImg.Width = sz;
            _spriteImg.Height = sz;

            // Actualizar ícono del platito según mascota (pescado vs césped)
            if (_foodCircleBtn != null)
            {
                _foodCircleBtn.Child = DrawFoodIcon(settings.PetType);
                _foodCircleBtn.ToolTip = (settings.PetType == "seal" || settings.PetType == "cat")
                    ? "Dar pescadito"
                    : "Dar césped";
            }

            // Actualizar colores de burbuja y circulitos al tema activo
            bool light = UiHelpers.IsLight();
            _bubbleBorder.Background = UiHelpers.HexA(UiHelpers.TileBgHex, 246);
            _bubbleBorder.BorderBrush = UiHelpers.Hex(UiHelpers.AccentC);
            _bubbleBorder.BorderThickness = new Thickness(1.3);
            _bubbleText.Foreground = UiHelpers.Hex(UiHelpers.TextC);

            Brush circBg = light ? UiHelpers.HexA("#FFFDF9", 248) : UiHelpers.HexA(UiHelpers.TileBgHex, 244);
            _walkCircleBtn.Background = circBg;
            _sitCircleBtn.Background = circBg;
            _foodCircleBtn.Background = circBg;

            HighlightActiveModeCircle();
            UpdateCurrentSprite();
        }

        private void SetMode(string mode)
        {
            _settings.PetMode = mode;
            _idleTiltAngle = 0;
            _headTiltTransform.Angle = 0;
            _bobTransform.Y = 0;
            HighlightActiveModeCircle();
            UpdateCurrentSprite();
            if (_onModeChanged != null) _onModeChanged(mode);
        }

        private void HighlightActiveModeCircle()
        {
            string m = _settings.PetMode ?? "walk";
            _walkCircleBtn.BorderBrush = UiHelpers.Hex(m == "walk" ? "#F472B6" : UiHelpers.AccentC);
            _walkCircleBtn.BorderThickness = new Thickness(m == "walk" ? 2.2 : 1.2);
            _sitCircleBtn.BorderBrush = UiHelpers.Hex(m == "sit" ? "#F472B6" : UiHelpers.AccentC);
            _sitCircleBtn.BorderThickness = new Thickness(m == "sit" ? 2.2 : 1.2);
            _foodCircleBtn.BorderBrush = UiHelpers.Hex(m == "eat" ? "#F472B6" : UiHelpers.AccentC);
            _foodCircleBtn.BorderThickness = new Thickness(m == "eat" ? 2.2 : 1.2);
        }

        public void ShowSpeechBubble(string message, Action onClick, int durationSeconds)
        {
            if (!_settings.PetBubbleEnabled || string.IsNullOrWhiteSpace(message)) return;
            this.Dispatcher.Invoke(new Action(delegate
            {
                _bubbleText.Text = message;
                _bubbleClickAction = onClick;
                _bubbleBorder.Visibility = Visibility.Visible;

                if (_bubbleHideTimer != null) _bubbleHideTimer.Stop();
                _bubbleHideTimer = new DispatcherTimer();
                _bubbleHideTimer.Interval = TimeSpan.FromSeconds(Math.Max(4, durationSeconds));
                _bubbleHideTimer.Tick += delegate { HideSpeechBubble(); };
                _bubbleHideTimer.Start();
            }));
        }

        public void HideSpeechBubble()
        {
            if (_bubbleHideTimer != null) _bubbleHideTimer.Stop();
            if (_bubbleBorder != null) _bubbleBorder.Visibility = Visibility.Collapsed;
        }

        // ===== Drag para mover la mascota vs Click para mostrar los 3 circulitos =====

        private void OnPetMouseDown(object sender, MouseButtonEventArgs e)
        {
            _mouseDown = true;
            _dragging = false;
            _downScreenPos = this.PointToScreen(e.GetPosition(this));
            _startWinLeft = this.Left;
            _startWinTop = this.Top;
            _spriteImg.CaptureMouse();
        }

        private void OnPetMouseMove(object sender, MouseEventArgs e)
        {
            if (!_mouseDown) return;
            Point cur = this.PointToScreen(e.GetPosition(this));
            double dx = cur.X - _downScreenPos.X;
            double dy = cur.Y - _downScreenPos.Y;
            if (!_dragging && (Math.Abs(dx) > 5 || Math.Abs(dy) > 5))
            {
                _dragging = true;
                _menuCircles.Visibility = Visibility.Collapsed;
            }
            if (_dragging)
            {
                this.Left = _startWinLeft + dx;
                this.Top = _startWinTop + dy;
            }
        }

        private void OnPetMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_mouseDown) return;
            _mouseDown = false;
            _spriteImg.ReleaseMouseCapture();
            if (!_dragging)
            {
                // Click simple: alternar los 3 circulitos sobre su cabeza!
                _menuCircles.Visibility = (_menuCircles.Visibility == Visibility.Visible) ? Visibility.Collapsed : Visibility.Visible;
            }
            _dragging = false;
        }

        // ===== Animación (caminar / sentada moviendo cabecita / comiendo) =====

        private void OnAnimTick(object sender, EventArgs e)
        {
            _animTick++;
            UpdateCurrentSprite();
        }

        private void OnMoveTick(object sender, EventArgs e)
        {
            if (_dragging || _menuCircles.Visibility == Visibility.Visible) return;
            if ((_settings.PetMode ?? "walk") != "walk") return;

            if (_pauseTicks > 0)
            {
                _pauseTicks--;
                return;
            }

            // Pausita espontánea ocasional para verse natural
            if (_rng.Next(260) == 0)
            {
                _pauseTicks = _rng.Next(25, 65);
                if (_rng.Next(2) == 0) _walkDir = -_walkDir;
                return;
            }

            Rect area = SystemParameters.WorkArea;
            double speed = 1.6;
            double nextLeft = this.Left + (_walkDir * speed);
            if (nextLeft < area.Left + 8)
            {
                nextLeft = area.Left + 8;
                _walkDir = 1;
            }
            else if (nextLeft + this.ActualWidth > area.Right - 8)
            {
                nextLeft = area.Right - this.ActualWidth - 8;
                _walkDir = -1;
            }
            this.Left = nextLeft;
        }

        private void UpdateCurrentSprite()
        {
            string pet = _settings.PetType ?? "cat";
            string mode = _settings.PetMode ?? "walk";

            if (mode == "walk")
            {
                bool paused = _pauseTicks > 0 || _menuCircles.Visibility == Visibility.Visible;
                string pose = paused ? "sit" : ((_animTick % 2 == 0) ? "walk1" : "walk2");
                _spriteImg.Source = LoadPetSprite(pet, pose);
                _flipTransform.ScaleX = paused ? 1 : _walkDir;
                _headTiltTransform.Angle = 0;
                _bobTransform.Y = paused ? 0 : ((_animTick % 2 == 0) ? -2.0 : 0.0);
            }
            else if (mode == "sit")
            {
                _spriteImg.Source = LoadPetSprite(pet, "sit");
                _flipTransform.ScaleX = 1;

                // Pequeña animación de espera en su lugar: respiración suave y de vez en cuando inclina la cabecita!
                _idleHeadTicks++;
                if (_idleHeadTicks % 14 == 0)
                {
                    int r = _rng.Next(3);
                    _idleTiltAngle = (r == 0) ? -5.5 : ((r == 1) ? 5.5 : 0.0);
                }
                else if (_idleHeadTicks % 14 == 4)
                {
                    _idleTiltAngle = 0.0;
                }
                _headTiltTransform.Angle = _idleTiltAngle;
                _bobTransform.Y = (_animTick % 4 < 2) ? 0.0 : -1.8;
            }
            else // "eat"
            {
                string pose = (_animTick % 2 == 0) ? "eat1" : "eat2";
                _spriteImg.Source = LoadPetSprite(pet, pose);
                _flipTransform.ScaleX = 1;
                _headTiltTransform.Angle = (_animTick % 2 == 0) ? -2.5 : 2.5;
                _bobTransform.Y = (_animTick % 2 == 0) ? 0.0 : -1.5;
            }
        }

        public static BitmapImage LoadPetSpriteStatic(string pet, string pose)
        {
            string resName = "pet_" + pet + "_" + pose + ".png";
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream st = asm.GetManifestResourceStream(resName))
                {
                    if (st != null)
                    {
                        BitmapImage bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.StreamSource = st;
                        bmp.EndInit();
                        bmp.Freeze();
                        return bmp;
                    }
                }
            }
            catch { }
            return null;
        }

        private BitmapImage LoadPetSprite(string pet, string pose)
        {
            string key = pet + "_" + pose;
            BitmapImage cached;
            if (_spriteCache.TryGetValue(key, out cached)) return cached;
            BitmapImage loaded = LoadPetSpriteStatic(pet, pose);
            if (loaded != null) _spriteCache[key] = loaded;
            return loaded;
        }
    }
}
