using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace MiAmorApp
{
    public partial class MainWindow : Window
    {
        private AppSettings _settings;
        private List<NoteItem> _notes;
        private List<CalendarEvent> _localEvents;
        private List<CalendarEvent> _icsEvents;
        private List<ChatSession> _chatSessions;
        private ChatSession _activeChat;
        private List<MemoryFact> _memories;
        private LolPatchData _lolData;

        private Border _rootBorder;
        private Border _sidebar;
        private Button _showSidebarBtn;
        private ContentControl _pageHost;
        private TextBlock _titleText;
        private TextBlock _greetingText;
        private TextBlock _dailyText;
        private int _dailyOffset = 0;
        private string _page = "calendar";
        private Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private Forms.NotifyIcon _trayIcon;
        private bool _forceExit = false;

        private DispatcherTimer _clockTimer;
        private DispatcherTimer _careNotifyTimer;
        private DispatcherTimer _updateTimer;
        private DispatcherTimer _noteItTimer;
        private UpdateInfo _pendingUpdate;
        private Button _updateArrowBtn;
        private Random _rng = new Random();
        private int _lastCareIndex = -1;

        public MainWindow()
        {
            _settings = StorageService.LoadSettings();
            _notes = StorageService.LoadNotes();
            _localEvents = StorageService.LoadLocalEvents();
            _icsEvents = StorageService.LoadSyncedEventsCache();
            _chatSessions = StorageService.LoadChatSessions();
            _activeChat = _chatSessions.Count > 0 ? _chatSessions[0] : null;
            _memories = StorageService.LoadMemories();
            if (_activeChat != null && _activeChat.Messages.Count > 0 && _activeChat.Messages[0].Content != null && (_activeChat.Messages[0].Content.Contains("Configurar IA") || _activeChat.Messages[0].Content.Contains("MiAmorApp")))
            {
                _activeChat.Messages[0].Content = "¡Hola! Soy tu asistente de For honey. Pregúntame de LoL (parche y counters), Minecraft (crafteos y chunks), pídeme agregar/mover eventos de tu calendario o cuéntame datos importantes para recordar.";
                StorageService.SaveChatSessions(_chatSessions);
            }
            _lolData = StorageService.LoadLolCache() ?? LolService.GetDefaultPatchData();
            _noteItHistory = NoteItService.LoadHistory();

            this.Title = "For honey";
            this.Icon = Program.CreateWindowIconSource();
            this.Width = 1120;
            this.Height = 720;
            this.MinWidth = 900;
            this.MinHeight = 580;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.ResizeMode = ResizeMode.CanResizeWithGrip;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.Topmost = _settings.AlwaysOnTop;
            this.FontFamily = new FontFamily("Segoe UI");

            ApplyThemeStatics();
            BuildShell();
            SetupTray();
            SetupTimers();

            this.Loaded += OnWindowLoaded;
            this.Closing += OnWindowClosing;
        }

        private void SetupTimers()
        {
            // Updates time-of-day greeting & daily message automatically through the day
            _clockTimer = new DispatcherTimer();
            _clockTimer.Interval = TimeSpan.FromMinutes(1);
            _clockTimer.Tick += delegate
            {
                if (_greetingText != null) _greetingText.Text = DailyMessages.GetTimeGreeting();
                if (_dailyText != null) _dailyText.Text = DailyMessages.GetTodayMessage(_dailyOffset);
            };
            _clockTimer.Start();

            // Random care popup notifications every 2 to 5 hours (120..300 min)
            _careNotifyTimer = new DispatcherTimer();
            _careNotifyTimer.Tick += delegate
            {
                _careNotifyTimer.Stop();
                if (_settings.NotificationsEnabled)
                {
                    ShowCareNotification();
                }
                ScheduleNextCareNotification();
            };
            ScheduleNextCareNotification();

            // Periodic background check for updates on GitHub Releases
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromMinutes(30);
            _updateTimer.Tick += async delegate { await CheckUpdatesInBackgroundAsync(); };
            _updateTimer.Start();

            // Live NoteIt sync every 12 seconds
            _noteItTimer = new DispatcherTimer();
            _noteItTimer.Interval = TimeSpan.FromSeconds(12);
            _noteItTimer.Tick += async delegate { await PollNoteItAsync(false); };
            _noteItTimer.Start();
        }

        private async System.Threading.Tasks.Task CheckUpdatesInBackgroundAsync()
        {
            string repo = string.IsNullOrWhiteSpace(_settings.UpdateRepo) ? UpdateService.DefaultRepo : _settings.UpdateRepo;
            UpdateInfo info = await UpdateService.CheckForUpdateAsync(repo);
            if (info != null && info.Available)
            {
                _pendingUpdate = info;
                UpdateArrowStyle();
            }
        }

        private void UpdateArrowStyle()
        {
            if (_updateArrowBtn == null) return;
            bool hasNew = _pendingUpdate != null && _pendingUpdate.Available;
            _updateArrowBtn.Background = hasNew ? UiHelpers.Hex("#22C55E") : UiHelpers.HexA("#22C55E", UiHelpers.IsLight() ? (byte)42 : (byte)52);
            _updateArrowBtn.BorderBrush = UiHelpers.Hex("#22C55E");
            _updateArrowBtn.BorderThickness = new Thickness(1);
            _updateArrowBtn.Foreground = hasNew ? Brushes.White : UiHelpers.Hex(UiHelpers.IsLight() ? "#15803D" : "#4ADE80");
            _updateArrowBtn.ToolTip = hasNew
                ? "¡Actualización v" + _pendingUpdate.LatestVersion + " disponible! — clic para actualizar"
                : "Buscar actualización (instalada: v" + UpdateService.CurrentVersion + ")";
        }

        private async void OnUpdateArrowClicked()
        {
            string repo = string.IsNullOrWhiteSpace(_settings.UpdateRepo) ? UpdateService.DefaultRepo : _settings.UpdateRepo;

            // Si aún no sabíamos si había nueva versión, consultamos rápidamente antes de preguntar
            if (_pendingUpdate == null || !_pendingUpdate.Available)
            {
                UpdateInfo fresh = await UpdateService.CheckForUpdateAsync(repo);
                if (fresh != null && fresh.Available)
                {
                    _pendingUpdate = fresh;
                    UpdateArrowStyle();
                }
            }

            bool hasNew = _pendingUpdate != null && _pendingUpdate.Available;
            string shaShort = (_pendingUpdate != null && !string.IsNullOrEmpty(_pendingUpdate.ExpectedSha256) && _pendingUpdate.ExpectedSha256.Length >= 12)
                ? " · SHA-256: " + _pendingUpdate.ExpectedSha256.Substring(0, 12) + "…"
                : "";
            string sub = hasNew
                ? "Nueva versión v" + _pendingUpdate.LatestVersion + " (" + UpdateService.NormalizeRepo(repo) + ")" + shaShort
                : "Ya tienes la versión más reciente (v" + UpdateService.CurrentVersion + ").";

            if (!hasNew)
            {
                string extra = (_pendingUpdate != null && !string.IsNullOrEmpty(_pendingUpdate.ErrorMessage))
                    ? "\n\nDetalle: " + _pendingUpdate.ErrorMessage
                    : "";
                MessageBox.Show(this, sub + extra, "For honey — Actualizaciones", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            UpdateConfirmDialog dlg = new UpdateConfirmDialog(this, sub);
            dlg.ShowDialog();
            if (!dlg.Accepted) return;

            UpdateLoadingWindow loader = new UpdateLoadingWindow(this);
            loader.Show();

            try
            {
                string err = await UpdateService.DownloadAndPrepareRestartAsync(_pendingUpdate);
                if (!string.IsNullOrEmpty(err))
                {
                    loader.Close();
                    MessageBox.Show(this, err, "For honey — Actualización", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _forceExit = true;
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                loader.Close();
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                try { loader.Close(); } catch { }
                MessageBox.Show(this, "Ocurrió un error al actualizar: " + ex.Message, "For honey — Actualización", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ScheduleNextCareNotification()
        {
            if (_careNotifyTimer == null) return;
            _careNotifyTimer.Stop();
            int minutes = _rng.Next(120, 301); // 2 to 5 hours inclusive
            _careNotifyTimer.Interval = TimeSpan.FromMinutes(minutes);
            _careNotifyTimer.Start();
        }

        private void ShowCareNotification()
        {
            try
            {
                string[] pool = (_settings.CareMessages != null && _settings.CareMessages.Count > 0)
                    ? _settings.CareMessages.ToArray()
                    : CareNotifications.Messages;
                int idx = _rng.Next(pool.Length);
                if (pool.Length > 1 && idx == _lastCareIndex)
                {
                    idx = (idx + 1) % pool.Length;
                }
                _lastCareIndex = idx;
                string msg = pool[idx];

                this.Dispatcher.Invoke(new Action(delegate
                {
                    CareToastWindow toast = new CareToastWindow(msg, delegate { ShowAndActivate(); });
                    toast.Show();
                }));
            }
            catch { }
        }

        private void ApplyThemeStatics()
        {
            UiHelpers.ApplyPalette(_settings.ThemeMode);
            UiHelpers.Scale = _settings.FontScale;
            UiHelpers.Transparent = _settings.UseTransparentMode;
            UiHelpers.CardAlpha = _settings.TransparencyOpacity;
            UiHelpers.BuildResources();
            this.Resources.MergedDictionaries.Clear();
            this.Resources.MergedDictionaries.Add(UiHelpers.Res);
        }

        private void RebuildUI()
        {
            ApplyThemeStatics();
            BuildShell();
            if (_petWindow != null && _petWindow.IsLoaded) _petWindow.ApplySettings(_settings);
        }

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (_settings.AutoStartEnabled && !StorageService.IsAutoStartRegistered())
            {
                string msg;
                StorageService.SetAutoStart(true, out msg);
            }
            if (GoogleService.IsSignedIn(_settings)) await RefreshGoogleAsync(false);
            if (_settings.CalendarSources != null && _settings.CalendarSources.Count > 0) await RefreshIcsAsync(false);
            await RefreshLolDataAsync(false);
            await CheckUpdatesInBackgroundAsync();
            await PollNoteItAsync(false);
            SyncPetWindow();
            CheckTodayCalendarForPet();
        }

        // ================= Bandeja del sistema =================

        private void SetupTray()
        {
            try
            {
                _trayIcon = new Forms.NotifyIcon();
                _trayIcon.Icon = Program.CreatePurpleHeartIcon();
                _trayIcon.Text = "For honey";
                _trayIcon.Visible = true;
                Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
                menu.Items.Add("Abrir For honey", null, delegate { ShowAndActivate(); });
                menu.Items.Add("Enviar mensajito ahora", null, delegate { ShowCareNotification(); });
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add("Salir completamente", null, delegate
                {
                    _forceExit = true;
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                    Application.Current.Shutdown();
                });
                _trayIcon.ContextMenuStrip = menu;
                _trayIcon.DoubleClick += delegate { ShowAndActivate(); };
            }
            catch { }
        }

        private void ShowAndActivate()
        {
            this.Dispatcher.Invoke(new Action(delegate
            {
                this.Show();
                this.WindowState = WindowState.Normal;
                this.Activate();
            }));
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_forceExit)
            {
                e.Cancel = true;
                this.Hide();
            }
            else if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            if (_forceExit && _petWindow != null)
            {
                try { _petWindow.Close(); } catch { }
            }
        }

        // ================= Estructura principal =================

        private void BuildShell()
        {
            _navButtons.Clear();

            _rootBorder = new Border();
            _rootBorder.CornerRadius = new CornerRadius(20);
            _rootBorder.Background = UiHelpers.WindowBrush();
            _rootBorder.BorderBrush = UiHelpers.BorderBrushSubtle();
            _rootBorder.BorderThickness = new Thickness(1);
            _rootBorder.Padding = new Thickness(10);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _sidebar = BuildSidebar();
            _sidebar.Visibility = _settings.SidebarHidden ? Visibility.Collapsed : Visibility.Visible;
            Grid.SetColumn(_sidebar, 0);
            g.Children.Add(_sidebar);

            Grid right = new Grid();
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Border header = BuildHeader();
            Grid.SetRow(header, 0);
            right.Children.Add(header);
            _pageHost = new ContentControl();
            _pageHost.Margin = new Thickness(0, 10, 0, 0);
            Grid.SetRow(_pageHost, 1);
            right.Children.Add(_pageHost);
            Grid.SetColumn(right, 1);
            g.Children.Add(right);

            _rootBorder.Child = g;
            this.Content = _rootBorder;
            ShowPage(_page);
        }

        private void SetSidebarHidden(bool hidden)
        {
            _settings.SidebarHidden = hidden;
            if (_sidebar != null) _sidebar.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
            if (_showSidebarBtn != null) _showSidebarBtn.Visibility = hidden ? Visibility.Visible : Visibility.Collapsed;
            StorageService.SaveSettings(_settings);
        }

        private Border BuildSidebar()
        {
            Border b = UiHelpers.Tile(new Thickness(10), 16);
            b.Width = 215 + (UiHelpers.Scale - 1.0) * 120;
            b.Margin = new Thickness(0, 0, 10, 0);

            DockPanel dock = new DockPanel();

            StackPanel bottom = new StackPanel();
            AddNav(bottom, "settings", "\uE713", "Ajustes");
            DockPanel.SetDock(bottom, Dock.Bottom);
            dock.Children.Add(bottom);

            StackPanel top = new StackPanel();

            // Saludo dinámico según la hora del día ("buenos dias/tardes/noches cielito!!")
            DockPanel brand = new DockPanel { Margin = new Thickness(6, 4, 4, 8) };
            TextBlock heart = new TextBlock
            {
                Text = "\u2665",
                FontSize = UiHelpers.FS(16),
                Foreground = UiHelpers.Hex(UiHelpers.HeartHex),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 7, 0)
            };
            DockPanel.SetDock(heart, Dock.Left);
            brand.Children.Add(heart);

            _greetingText = UiHelpers.Label(DailyMessages.GetTimeGreeting(), 14, UiHelpers.TextC, FontWeights.Bold);
            _greetingText.VerticalAlignment = VerticalAlignment.Center;
            brand.Children.Add(_greetingText);
            top.Children.Add(brand);

            // Botón de ocultar la barra justo debajo del saludo
            Button hideBtn = UiHelpers.BtnIcon("\uE76B", "Ocultar barra", "subtle", delegate { SetSidebarHidden(true); });
            hideBtn.HorizontalContentAlignment = HorizontalAlignment.Left;
            hideBtn.Margin = new Thickness(0, 0, 0, 12);
            hideBtn.Padding = new Thickness(10, 6, 10, 6);
            top.Children.Add(hideBtn);

            AddNav(top, "calendar", "\uE787", "Calendario");
            AddNav(top, "noteit", "\uEB51", "NoteIt");
            AddNav(top, "pet", "\uED53", "Mascota");
            AddNav(top, "chat", "\uE8BD", "Asistente IA");
            AddNav(top, "lol", "\uE7FC", "League of Legends");
            AddNav(top, "notes", "\uE70F", "Notas");
            dock.Children.Add(top);

            b.Child = dock;
            return b;
        }

        private void AddNav(StackPanel parent, string key, string glyph, string label)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            TextBlock icon = UiHelpers.Icon(glyph, 15, null);
            icon.Width = UiHelpers.FS(26);
            sp.Children.Add(icon);
            TextBlock t = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(t);

            Button btn = UiHelpers.Btn(null, "nav", delegate { ShowPage(key); });
            btn.Content = sp;
            btn.Margin = new Thickness(0, 0, 0, 4);
            _navButtons[key] = btn;
            parent.Children.Add(btn);
        }

        private Border BuildHeader()
        {
            Border header = UiHelpers.Tile(new Thickness(10, 8, 10, 8), 16);
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs ev)
            {
                if (ev.ClickCount == 2) return;
                if (ev.LeftButton == MouseButtonState.Pressed) { try { this.DragMove(); } catch { } }
            };

            DockPanel dock = new DockPanel();

            // Controles de ventana (derecha) + flechita verde estilo Discord
            StackPanel controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _updateArrowBtn = UiHelpers.IconOnly("\uE896", "Actualizar For honey", delegate { OnUpdateArrowClicked(); });
            _updateArrowBtn.Padding = new Thickness(8, 5, 8, 5);
            _updateArrowBtn.Margin = new Thickness(0, 0, 6, 0);
            UpdateArrowStyle();
            controls.Children.Add(_updateArrowBtn);

            Button pin = UiHelpers.IconOnly("\uE718", "Mantener encima de otras ventanas", null);
            pin.Foreground = _settings.AlwaysOnTop ? UiHelpers.Hex(UiHelpers.AccentC) : UiHelpers.Hex(UiHelpers.SubC);
            pin.Click += delegate
            {
                _settings.AlwaysOnTop = !_settings.AlwaysOnTop;
                this.Topmost = _settings.AlwaysOnTop;
                pin.Foreground = _settings.AlwaysOnTop ? UiHelpers.Hex(UiHelpers.AccentC) : UiHelpers.Hex(UiHelpers.SubC);
                StorageService.SaveSettings(_settings);
            };
            controls.Children.Add(pin);
            controls.Children.Add(UiHelpers.IconOnly("\uE921", "Minimizar", delegate { this.WindowState = WindowState.Minimized; }));
            controls.Children.Add(UiHelpers.IconOnly("\uE8BB", "Ocultar (sigue en la bandeja)", delegate { this.Close(); }));
            DockPanel.SetDock(controls, Dock.Right);
            dock.Children.Add(controls);

            // Mensajito diario (arriba a la derecha)
            Border pill = new Border();
            pill.Background = UiHelpers.PillBgBrush();
            pill.CornerRadius = new CornerRadius(12);
            pill.Padding = new Thickness(12, 5, 12, 5);
            pill.Margin = new Thickness(10, 0, 10, 0);
            pill.Cursor = Cursors.Hand;
            pill.VerticalAlignment = VerticalAlignment.Center;
            pill.ToolTip = "Clic para ver otro mensaje";
            StackPanel ps = new StackPanel { Orientation = Orientation.Horizontal };
            ps.Children.Add(new TextBlock { Text = "\u2665 ", Foreground = UiHelpers.Hex(UiHelpers.HeartHex), FontSize = UiHelpers.FS(13), VerticalAlignment = VerticalAlignment.Center });
            _dailyText = new TextBlock
            {
                Text = DailyMessages.GetTodayMessage(_dailyOffset),
                Foreground = UiHelpers.Hex(UiHelpers.PillTextC),
                FontSize = UiHelpers.FS(12.5),
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            ps.Children.Add(_dailyText);
            pill.Child = ps;
            pill.MouseLeftButtonUp += delegate
            {
                _dailyOffset = (_dailyOffset + 1) % DailyMessages.Messages.Length;
                _dailyText.Text = DailyMessages.GetTodayMessage(_dailyOffset);
            };
            DockPanel.SetDock(pill, Dock.Right);
            dock.Children.Add(pill);

            // Izquierda: botón ☰ solo visible cuando la barra está oculta + título de la sección
            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _showSidebarBtn = UiHelpers.IconOnly("\uE700", "Mostrar barra de opciones", delegate { SetSidebarHidden(false); });
            _showSidebarBtn.Visibility = _settings.SidebarHidden ? Visibility.Visible : Visibility.Collapsed;
            left.Children.Add(_showSidebarBtn);

            _titleText = UiHelpers.Label("", 17, UiHelpers.TextC, FontWeights.SemiBold);
            _titleText.Margin = new Thickness(8, 0, 0, 0);
            _titleText.VerticalAlignment = VerticalAlignment.Center;
            left.Children.Add(_titleText);
            dock.Children.Add(left);

            header.Child = dock;
            return header;
        }

        private void ShowPage(string key)
        {
            _page = key;
            foreach (KeyValuePair<string, Button> kv in _navButtons)
            {
                bool active = kv.Key == key;
                kv.Value.Background = active ? UiHelpers.ActiveNavBrush() : Brushes.Transparent;
                kv.Value.Foreground = active ? UiHelpers.ActiveNavTextBrush() : UiHelpers.Hex(UiHelpers.SubC);
            }

            string title = "Calendario";
            FrameworkElement page;
            if (key == "chat") { title = "Asistente IA"; page = BuildChatPage(); }
            else if (key == "noteit") { title = "NoteIt"; page = BuildNoteItPage(); }
            else if (key == "pet") { title = "Mascota"; page = BuildPetPage(); }
            else if (key == "lol") { title = "League of Legends"; page = BuildLolPage(); }
            else if (key == "notes") { title = "Notas"; page = BuildNotesPage(); }
            else if (key == "settings") { title = "Ajustes"; page = BuildSettingsPage(); }
            else { page = BuildCalendarPage(); }

            _titleText.Text = title;
            _pageHost.Content = page;
        }

        private ChatSession EnsureActiveChat()
        {
            if (_chatSessions == null) _chatSessions = new List<ChatSession>();
            if (_chatSessions.Count == 0)
            {
                ChatSession created = StorageService.CreateDefaultChatSession("Chat principal");
                _chatSessions.Add(created);
                StorageService.SaveChatSessions(_chatSessions);
            }
            if (_activeChat == null || !_chatSessions.Contains(_activeChat))
            {
                _activeChat = _chatSessions[0];
            }
            return _activeChat;
        }

        private ChatSession CreateNewChatSession(string customTitle)
        {
            if (_chatSessions == null) _chatSessions = new List<ChatSession>();
            string title = string.IsNullOrWhiteSpace(customTitle)
                ? "Chat " + (_chatSessions.Count + 1)
                : customTitle.Trim();
            ChatSession s = StorageService.CreateDefaultChatSession(title);
            _chatSessions.Insert(0, s);
            _activeChat = s;
            StorageService.SaveChatSessions(_chatSessions);
            return s;
        }

        private void DeleteChatSession(ChatSession session)
        {
            if (session == null || _chatSessions == null) return;
            _chatSessions.Remove(session);
            if (_activeChat == session)
            {
                _activeChat = _chatSessions.Count > 0 ? _chatSessions[0] : null;
            }
            StorageService.SaveChatSessions(_chatSessions);
        }
    }
}
