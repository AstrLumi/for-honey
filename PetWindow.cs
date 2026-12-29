using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MiAmorApp
{
    public class PetWindow : Window
    {
        private const int WM_WINDOWPOSCHANGING = 0x0046;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        private const int SpriteFrameCount = 6;
        private const int EatTotalFrames = 30; // 5 ciclos fluidos (~3.15 s) y luego se sienta a descansar

        private AppSettings _settings;
        private Action<string> _onModeChanged;

        private Canvas _stage;
        private Image _spriteImg;
        private ScaleTransform _flipTransform;
        private RotateTransform _headTiltTransform;
        private TranslateTransform _bobTransform;

        private Border _walkCircleBtn;
        private Border _sitCircleBtn;
        private Border _foodCircleBtn;
        private bool _menuOpen = false;

        private Border _bubbleBorder;
        private TextBlock _bubbleText;
        private Action _bubbleClickAction;
        private DispatcherTimer _bubbleHideTimer;

        private DispatcherTimer _animTimer;
        private DispatcherTimer _moveTimer;
        private Random _rng = new Random();

        private Dictionary<string, BitmapImage> _spriteCache = new Dictionary<string, BitmapImage>();
        private int _animTick = 0;
        private int _walkDir = 1; // 1 = right (sprites face right), -1 = left
        private int _pauseTicks = 0;
        private int _idleTicks = 0;
        private int _eatFrameCount = 0;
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
            this.Topmost = false; // Se queda en el escritorio sin tapar ventanas abiertas
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.ResizeMode = ResizeMode.NoResize;
            this.SizeToContent = SizeToContent.Manual;
            this.FontFamily = new FontFamily("Segoe UI");

            BuildVisualTree();
            ApplySettings(_settings);

            this.SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                    SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);
                    HwndSource src = HwndSource.FromHwnd(hwnd);
                    if (src != null) src.AddHook(DesktopBottomWndProc);
                    SendToDesktopBottom();
                }
            };

            this.Activated += delegate { SendToDesktopBottom(); };

            this.Loaded += delegate
            {
                Rect area = SystemParameters.WorkArea;
                this.Left = area.Right - this.Width - 24;
                this.Top = area.Bottom - this.Height;
                ClampToWorkArea();
                SendToDesktopBottom();
            };

            _animTimer = new DispatcherTimer();
            _animTimer.Interval = TimeSpan.FromMilliseconds(105); // Ritmo real de 0.10 s por cuadro de los videos
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();

            _moveTimer = new DispatcherTimer();
            _moveTimer.Interval = TimeSpan.FromMilliseconds(36);
            _moveTimer.Tick += OnMoveTick;
            _moveTimer.Start();

            this.Closed += delegate
            {
                if (_animTimer != null) _animTimer.Stop();
                if (_moveTimer != null) _moveTimer.Stop();
                if (_bubbleHideTimer != null) _bubbleHideTimer.Stop();
            };
        }

        private IntPtr DesktopBottomWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_WINDOWPOSCHANGING && lParam != IntPtr.Zero)
            {
                WINDOWPOS wp = (WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(WINDOWPOS));
                if ((wp.flags & SWP_NOZORDER) == 0)
                {
                    wp.hwndInsertAfter = HWND_BOTTOM;
                    Marshal.StructureToPtr(wp, lParam, true);
                }
            }
            return IntPtr.Zero;
        }

        private void SendToDesktopBottom()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
            }
            catch { }
        }

        private void BuildVisualTree()
        {
            // Background = null so transparent empty areas are 100% click-through to desktop!
            _stage = new Canvas { Background = null };

            // ===== 1. BURBUJA DE TEXTO (arriba del arco, nunca mueve al animal) =====
            _bubbleBorder = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 8, 12, 8),
                MaxWidth = 240,
                Cursor = Cursors.Hand,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 12, ShadowDepth = 2, Opacity = 0.42 }
            };
            _bubbleText = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center
            };
            _bubbleBorder.Child = _bubbleText;
            _bubbleBorder.SizeChanged += delegate { PositionBubble(); };
            _bubbleBorder.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                HideSpeechBubble();
                if (_bubbleClickAction != null) _bubbleClickAction();
            };
            _stage.Children.Add(_bubbleBorder);

            // ===== 2. LOS 3 CIRCULITOS EN ARCO ALREDEDOR DE LA MASCOTA =====
            _walkCircleBtn = CreateCircleAction(DrawPawIcon(), "Caminar libre por el escritorio", delegate
            {
                SetMode("walk");
                SetMenuOpen(false);
            });
            _sitCircleBtn = CreateCircleAction(DrawSittingAnimalIcon(), "Sentarse y quedarse aquí", delegate
            {
                SetMode("sit");
                SetMenuOpen(false);
            });
            _foodCircleBtn = CreateCircleAction(DrawFoodIcon("cat"), "Dar de comer", delegate
            {
                SetMode("eat");
                SetMenuOpen(false);
            });

            _stage.Children.Add(_walkCircleBtn);
            _stage.Children.Add(_sitCircleBtn);
            _stage.Children.Add(_foodCircleBtn);

            // ===== 3. SPRITE PIXEL ART 4-BIT FIJO EN LA BASE (nunca se desplaza al abrir opciones!) =====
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
                RenderTransformOrigin = new Point(0.5, 0.78),
                RenderTransform = tg,
                Cursor = Cursors.Hand
            };
            RenderOptions.SetBitmapScalingMode(_spriteImg, BitmapScalingMode.NearestNeighbor);
            _spriteImg.MouseLeftButtonDown += OnPetMouseDown;
            _spriteImg.MouseMove += OnPetMouseMove;
            _spriteImg.MouseLeftButtonUp += OnPetMouseUp;
            _stage.Children.Add(_spriteImg);

            SetMenuOpen(false);
            this.Content = _stage;
        }

        private void LayoutStage()
        {
            double petSize = Math.Max(64, Math.Min(192, _settings.PetSize));
            double winW = Math.Max(268, petSize + 128);
            double topReserve = 132; // Fixed space above pet for arc circles + speech bubble
            double winH = petSize + topReserve;

            double oldBottom = this.Top + this.Height;
            bool wasPositioned = this.IsLoaded && this.Height > 0;

            this.Width = winW;
            this.Height = winH;
            _stage.Width = winW;
            _stage.Height = winH;

            // Keep feet anchored at exact same Y when resizing!
            if (wasPositioned)
            {
                this.Top = oldBottom - winH;
            }

            // Pet image sits flush at bottom-center of stage
            double petLeft = (winW - petSize) / 2.0;
            double petTop = winH - petSize;
            _spriteImg.Width = petSize;
            _spriteImg.Height = petSize;
            Canvas.SetLeft(_spriteImg, petLeft);
            Canvas.SetTop(_spriteImg, petTop);

            // Position the 3 circles in a graceful arc around the pet's head (without ever moving the pet!)
            double cx = winW / 2.0;
            double headY = petTop + petSize * 0.22;
            double radiusX = Math.Max(52, petSize * 0.54);
            double radiusY = Math.Max(42, petSize * 0.36);

            // Left-upper circle (huellas)
            Canvas.SetLeft(_walkCircleBtn, cx - radiusX - 18);
            Canvas.SetTop(_walkCircleBtn, headY - radiusY * 0.45 - 18);

            // Top-center circle (sentarse)
            Canvas.SetLeft(_sitCircleBtn, cx - 18);
            Canvas.SetTop(_sitCircleBtn, headY - radiusY - 22);

            // Right-upper circle (platito comida)
            Canvas.SetLeft(_foodCircleBtn, cx + radiusX - 18);
            Canvas.SetTop(_foodCircleBtn, headY - radiusY * 0.45 - 18);

            PositionBubble();
            if (this.IsLoaded) ClampToWorkArea();
        }

        private void PositionBubble()
        {
            if (_bubbleBorder == null || _stage == null) return;
            double bw = _bubbleBorder.ActualWidth > 0 ? _bubbleBorder.ActualWidth : 180;
            double bh = _bubbleBorder.ActualHeight > 0 ? _bubbleBorder.ActualHeight : 36;
            double topY = Math.Max(4, Canvas.GetTop(_sitCircleBtn) - bh - 8);
            Canvas.SetLeft(_bubbleBorder, Math.Max(4, (_stage.Width - bw) / 2.0));
            Canvas.SetTop(_bubbleBorder, topY);
        }

        private void ClampToWorkArea()
        {
            Rect area = SystemParameters.WorkArea;
            double petSize = Math.Max(64, Math.Min(192, _settings.PetSize));
            double sidePad = (this.Width - petSize) / 2.0;

            double minLeft = area.Left - sidePad + 4;
            double maxLeft = area.Right - this.Width + sidePad - 4;
            double minTop = area.Top;
            double maxTop = area.Bottom - this.Height; // Never goes below taskbar!

            if (this.Left < minLeft) this.Left = minLeft;
            if (this.Left > maxLeft) this.Left = maxLeft;
            if (this.Top < minTop) this.Top = minTop;
            if (this.Top > maxTop) this.Top = maxTop;
        }

        private void SetMenuOpen(bool open)
        {
            _menuOpen = open;
            Visibility vis = open ? Visibility.Visible : Visibility.Collapsed;
            _walkCircleBtn.Visibility = vis;
            _sitCircleBtn.Visibility = vis;
            _foodCircleBtn.Visibility = vis;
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

        // Opción 1: Huellas (caminar libre)
        private UIElement DrawPawIcon()
        {
            Canvas c = new Canvas { Width = 22, Height = 22 };
            Brush br = UiHelpers.Hex("#F472B6");
            AddEllipse(c, 7, 11, 8, 7, br);
            AddEllipse(c, 3, 7, 4, 4.5, br);
            AddEllipse(c, 7, 4, 4, 4.5, br);
            AddEllipse(c, 11.5, 4, 4, 4.5, br);
            AddEllipse(c, 15, 7, 4, 4.5, br);
            return c;
        }

        // Opción 2: Silueta de animalito sentado
        private UIElement DrawSittingAnimalIcon()
        {
            Canvas c = new Canvas { Width = 22, Height = 22 };
            Brush br = UiHelpers.Hex("#C084FC");
            Polygon earL = new Polygon { Fill = br, Points = new PointCollection { new Point(6, 7), new Point(7, 2), new Point(10, 6) } };
            Polygon earR = new Polygon { Fill = br, Points = new PointCollection { new Point(12, 6), new Point(15, 2), new Point(16, 7) } };
            c.Children.Add(earL);
            c.Children.Add(earR);
            AddEllipse(c, 6, 5, 10, 8, br);
            AddEllipse(c, 5.5, 11, 11, 9, br);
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

        // Opción 3: Platito con pescado (foquita y gatito) o césped (vaquita)
        private UIElement DrawFoodIcon(string petType)
        {
            Canvas c = new Canvas { Width = 24, Height = 24 };
            AddEllipse(c, 3, 15, 18, 5, UiHelpers.Hex("#E2E8F0"));
            AddEllipse(c, 5, 16, 14, 3, UiHelpers.Hex("#CBD5E1"));

            if (petType == "seal" || petType == "cat")
            {
                Brush fish = UiHelpers.Hex("#38BDF8");
                AddEllipse(c, 6, 8, 10, 7, fish);
                Polygon tail = new Polygon { Fill = fish, Points = new PointCollection { new Point(15, 11.5), new Point(20, 8), new Point(20, 15) } };
                c.Children.Add(tail);
                AddEllipse(c, 8.5, 10.2, 2, 2, UiHelpers.Hex("#0F172A"));
            }
            else
            {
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
            LayoutStage();

            if (_foodCircleBtn != null)
            {
                _foodCircleBtn.Child = DrawFoodIcon(settings.PetType);
                _foodCircleBtn.ToolTip = (settings.PetType == "seal" || settings.PetType == "cat")
                    ? "Dar pescadito"
                    : "Dar césped";
            }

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

        public void TriggerEat()
        {
            SetMode("eat");
        }

        public void SetMode(string mode)
        {
            _settings.PetMode = mode;
            if (mode == "eat")
            {
                _eatFrameCount = 0;
            }
            _idleTicks = 0;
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
                _bubbleBorder.UpdateLayout();
                PositionBubble();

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

        // ===== Drag para mover la mascota (sin pasar jamás la barra de tareas) vs Click =====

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
                SetMenuOpen(false);
            }
            if (_dragging)
            {
                this.Left = _startWinLeft + dx;
                this.Top = _startWinTop + dy;
                ClampToWorkArea();
            }
        }

        private void OnPetMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_mouseDown) return;
            _mouseDown = false;
            _spriteImg.ReleaseMouseCapture();
            if (!_dragging)
            {
                // Click simple: muestra los 3 circulitos en arco alrededor sin mover a la mascota ni 1 px!
                SetMenuOpen(!_menuOpen);
            }
            else
            {
                ClampToWorkArea();
            }
            _dragging = false;
        }

        // ===== Animación fluida de 6 cuadros (caminar / sentada descansando / comer una vez y sentarse) =====

        private void OnAnimTick(object sender, EventArgs e)
        {
            _animTick++;
            if ((_settings.PetMode ?? "walk") == "eat")
            {
                _eatFrameCount++;
                if (_eatFrameCount >= EatTotalFrames)
                {
                    // Al terminar de comer, se queda sentada descansando (no en loop)
                    SetMode("sit");
                    return;
                }
            }
            UpdateCurrentSprite();
        }

        private void OnMoveTick(object sender, EventArgs e)
        {
            if (_dragging || _menuOpen) return;
            if ((_settings.PetMode ?? "walk") != "walk") return;

            if (_pauseTicks > 0)
            {
                _pauseTicks--;
                return;
            }

            if (_rng.Next(260) == 0)
            {
                _pauseTicks = _rng.Next(25, 65);
                if (_rng.Next(2) == 0) _walkDir = -_walkDir;
                return;
            }

            Rect area = SystemParameters.WorkArea;
            double petSize = Math.Max(64, Math.Min(192, _settings.PetSize));
            double sidePad = (this.Width - petSize) / 2.0;
            double minLeft = area.Left - sidePad + 6;
            double maxLeft = area.Right - this.Width + sidePad - 6;

            double nextLeft = this.Left + (_walkDir * 1.5);
            if (nextLeft <= minLeft)
            {
                nextLeft = minLeft;
                _walkDir = 1;
            }
            else if (nextLeft >= maxLeft)
            {
                nextLeft = maxLeft;
                _walkDir = -1;
            }
            this.Left = nextLeft;
            ClampToWorkArea();
        }

        private void UpdateCurrentSprite()
        {
            string pet = _settings.PetType ?? "cat";
            if (pet != "seal" && pet != "cow" && pet != "cat") pet = "cat";
            string mode = _settings.PetMode ?? "walk";

            if (mode == "walk")
            {
                bool paused = _pauseTicks > 0 || _menuOpen;
                string pose = paused ? "sit0" : ("walk" + (_animTick % SpriteFrameCount));
                _spriteImg.Source = LoadPetSprite(pet, pose);
                _flipTransform.ScaleX = paused ? 1 : _walkDir;
                _headTiltTransform.Angle = 0;
                _bobTransform.Y = 0;
            }
            else if (mode == "sit")
            {
                _idleTicks++;
                // Ciclo suave de 6 cuadros en reposo (parpadeo y movimiento fluido del video original)
                int sitFrame = (_idleTicks / 2) % SpriteFrameCount;
                _spriteImg.Source = LoadPetSprite(pet, "sit" + sitFrame);
                _flipTransform.ScaleX = 1;

                if (_idleTicks % 28 == 0)
                {
                    int r = _rng.Next(3);
                    _idleTiltAngle = (r == 0) ? -3.0 : ((r == 1) ? 3.0 : 0.0);
                }
                else if (_idleTicks % 28 == 8)
                {
                    _idleTiltAngle = 0.0;
                }
                _headTiltTransform.Angle = _idleTiltAngle;
                _bobTransform.Y = 0;
            }
            else // "eat" (se detiene automáticamente tras EatTotalFrames y pasa a "sit")
            {
                int eatFrame = _eatFrameCount % SpriteFrameCount;
                _spriteImg.Source = LoadPetSprite(pet, "eat" + eatFrame);
                _flipTransform.ScaleX = 1;
                _headTiltTransform.Angle = 0;
                _bobTransform.Y = 0;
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
