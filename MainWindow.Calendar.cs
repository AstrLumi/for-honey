using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MiAmorApp
{
    public partial class MainWindow
    {
        private static readonly CultureInfo Es = new CultureInfo("es-ES");

        private DateTime _calMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime _calSelected = DateTime.Today;
        private List<CalendarEvent> _googleEvents = new List<CalendarEvent>();

        private Border _calGridHost;
        private TextBlock _calMonthLabel;
        private TextBlock _calDayLabel;
        private TextBlock _calStatus;
        private StackPanel _dayEventsPanel;
        private StackPanel _eventFormHost;
        private StackPanel _googleBox;

        private static string Cap(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpper(s[0], Es) + s.Substring(1);
        }

        private List<CalendarEvent> GetAllCombinedEvents()
        {
            List<CalendarEvent> all = new List<CalendarEvent>();
            if (_localEvents != null) all.AddRange(_localEvents);
            if (_googleEvents != null) all.AddRange(_googleEvents);
            if (_icsEvents != null) all.AddRange(_icsEvents);
            return all.OrderBy(e => e.GetStartDateTime()).ToList();
        }

        private async Task RefreshIcsAsync(bool feedback)
        {
            if (_settings.CalendarSources == null || _settings.CalendarSources.Count == 0) return;
            if (feedback && _calStatus != null) _calStatus.Text = "Sincronizando enlaces .ics…";
            List<CalendarEvent> list = await CalendarService.SyncAllSourcesAsync(_settings.CalendarSources);
            if (list.Count > 0) _icsEvents = list;
            StorageService.SaveSettings(_settings);
            if (feedback && _calStatus != null) _calStatus.Text = "Calendario .ics sincronizado · " + DateTime.Now.ToString("HH:mm");
            RenderMonth();
            RenderDay();
        }

        private FrameworkElement BuildCalendarPage()
        {
            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(UiHelpers.FS(340)) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ----- Izquierda: mes + cuenta de Google -----
            Border left = UiHelpers.Tile(new Thickness(16), 16);
            StackPanel ls = new StackPanel();

            DockPanel mh = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            StackPanel nav = new StackPanel { Orientation = Orientation.Horizontal };
            nav.Children.Add(UiHelpers.IconOnly("\uE76B", "Mes anterior", delegate { ChangeMonth(-1); }));
            nav.Children.Add(UiHelpers.IconOnly("\uE76C", "Mes siguiente", delegate { ChangeMonth(1); }));
            DockPanel.SetDock(nav, Dock.Right);
            mh.Children.Add(nav);
            _calMonthLabel = UiHelpers.Label("", 16, UiHelpers.TextC, FontWeights.SemiBold);
            _calMonthLabel.VerticalAlignment = VerticalAlignment.Center;
            mh.Children.Add(_calMonthLabel);
            ls.Children.Add(mh);

            UniformGrid wd = new UniformGrid { Columns = 7 };
            string[] names = new string[] { "L", "M", "X", "J", "V", "S", "D" };
            foreach (string n in names)
            {
                TextBlock t = UiHelpers.Label(n, 11.5, UiHelpers.SubC, FontWeights.SemiBold);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                wd.Children.Add(t);
            }
            ls.Children.Add(wd);

            _calGridHost = new Border { Margin = new Thickness(0, 6, 0, 0) };
            ls.Children.Add(_calGridHost);

            _googleBox = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
            ls.Children.Add(_googleBox);

            left.Child = ls;
            Grid.SetColumn(left, 0);
            root.Children.Add(left);

            // ----- Derecha: eventos del dia -----
            Border right = UiHelpers.Tile(new Thickness(18), 16);
            DockPanel rd = new DockPanel();

            DockPanel rh = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            StackPanel rb = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            rb.Children.Add(UiHelpers.IconOnly("\uE72C", "Sincronizar calendarios", async delegate { await RefreshGoogleAsync(true); await RefreshIcsAsync(true); }));
            Button add = UiHelpers.BtnIcon("\uE710", "Evento", "primary", delegate { ShowEventForm(null); });
            add.Margin = new Thickness(6, 0, 0, 0);
            rb.Children.Add(add);
            DockPanel.SetDock(rb, Dock.Right);
            rh.Children.Add(rb);
            _calDayLabel = UiHelpers.Label("", 18, UiHelpers.TextC, FontWeights.SemiBold);
            _calDayLabel.VerticalAlignment = VerticalAlignment.Center;
            rh.Children.Add(_calDayLabel);
            DockPanel.SetDock(rh, Dock.Top);
            rd.Children.Add(rh);

            _calStatus = UiHelpers.Label("", 11.5, UiHelpers.SubC, FontWeights.Normal);
            _calStatus.Margin = new Thickness(0, 0, 0, 8);
            DockPanel.SetDock(_calStatus, Dock.Top);
            rd.Children.Add(_calStatus);

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel body = new StackPanel();
            _eventFormHost = new StackPanel();
            body.Children.Add(_eventFormHost);
            _dayEventsPanel = new StackPanel();
            body.Children.Add(_dayEventsPanel);
            sv.Content = body;
            rd.Children.Add(sv);

            right.Child = rd;
            Grid.SetColumn(right, 2);
            root.Children.Add(right);

            RenderMonth();
            RenderDay();
            RenderGoogleBox();
            if (GoogleService.IsSignedIn(_settings) && _googleEvents.Count == 0) { var _ = RefreshGoogleAsync(false); }
            return root;
        }

        private async void ChangeMonth(int delta)
        {
            _calMonth = _calMonth.AddMonths(delta);
            RenderMonth();
            if (GoogleService.IsSignedIn(_settings)) await RefreshGoogleAsync(false);
        }

        private void RenderMonth()
        {
            if (_calGridHost == null) return;
            _calMonthLabel.Text = Cap(_calMonth.ToString("MMMM yyyy", Es));

            UniformGrid grid = new UniformGrid { Columns = 7 };
            int offset = ((int)_calMonth.DayOfWeek + 6) % 7;
            DateTime start = _calMonth.AddDays(-offset);
            List<CalendarEvent> all = GetAllCombinedEvents();

            for (int i = 0; i < 42; i++)
            {
                DateTime day = start.AddDays(i);
                DateTime d = day;
                bool inMonth = d.Month == _calMonth.Month;
                bool selected = d.Date == _calSelected.Date;
                bool today = d.Date == DateTime.Today;
                bool hasEv = all.Any(e => e.GetStartDateTime().Date == d.Date);

                Border cell = new Border();
                cell.Height = UiHelpers.FS(40);
                cell.Margin = new Thickness(2);
                cell.CornerRadius = new CornerRadius(10);
                cell.Cursor = Cursors.Hand;
                cell.Background = selected ? (Brush)UiHelpers.Hex(UiHelpers.PrimaryHex) : Brushes.Transparent;
                if (today && !selected)
                {
                    cell.BorderBrush = UiHelpers.Hex(UiHelpers.AccentC);
                    cell.BorderThickness = new Thickness(1);
                }

                StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                TextBlock num = new TextBlock
                {
                    Text = d.Day.ToString(),
                    FontSize = UiHelpers.FS(13),
                    FontWeight = selected || today ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = selected ? Brushes.White : UiHelpers.Hex(inMonth ? UiHelpers.TextC : UiHelpers.MutedC),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                sp.Children.Add(num);
                Border dot = new Border
                {
                    Width = 4,
                    Height = 4,
                    CornerRadius = new CornerRadius(2),
                    Margin = new Thickness(0, 2, 0, 0),
                    Background = hasEv ? UiHelpers.Hex(selected ? "#FFFFFF" : UiHelpers.AccentC) : Brushes.Transparent
                };
                sp.Children.Add(dot);
                cell.Child = sp;

                cell.MouseLeftButtonUp += async delegate
                {
                    bool monthChanged = d.Month != _calMonth.Month;
                    _calSelected = d;
                    if (monthChanged)
                    {
                        _calMonth = new DateTime(d.Year, d.Month, 1);
                        if (GoogleService.IsSignedIn(_settings)) await RefreshGoogleAsync(false);
                    }
                    _eventFormHost.Children.Clear();
                    RenderMonth();
                    RenderDay();
                };
                grid.Children.Add(cell);
            }
            _calGridHost.Child = grid;
        }

        private void RenderDay()
        {
            if (_dayEventsPanel == null) return;
            _calDayLabel.Text = Cap(_calSelected.ToString("dddd d 'de' MMMM", Es));
            _dayEventsPanel.Children.Clear();

            List<CalendarEvent> evs = GetAllCombinedEvents().Where(e => e.GetStartDateTime().Date == _calSelected.Date).ToList();
            if (evs.Count == 0)
            {
                TextBlock empty = UiHelpers.Label("Sin eventos este día. Pulsa \"Evento\" para crear uno.", 13, UiHelpers.SubC, FontWeights.Normal);
                empty.Margin = new Thickness(0, 14, 0, 0);
                _dayEventsPanel.Children.Add(empty);
                return;
            }

            foreach (CalendarEvent ev in evs)
            {
                CalendarEvent captured = ev;
                Border row = UiHelpers.Surface(new Thickness(14, 10, 8, 10), 12);
                row.Margin = new Thickness(0, 0, 0, 8);

                DockPanel dp = new DockPanel();
                if (ev.IsLocal || !string.IsNullOrEmpty(ev.GoogleId))
                {
                    StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    btns.Children.Add(UiHelpers.IconOnly("\uE70F", "Editar", delegate { ShowEventForm(captured); }));
                    btns.Children.Add(UiHelpers.IconOnly("\uE74D", "Eliminar", delegate { DeleteEvent(captured); }));
                    DockPanel.SetDock(btns, Dock.Right);
                    dp.Children.Add(btns);
                }

                Border bar = new Border
                {
                    Width = 3,
                    CornerRadius = new CornerRadius(2),
                    Margin = new Thickness(0, 2, 12, 2),
                    Background = UiHelpers.Hex(string.IsNullOrEmpty(ev.GoogleId) ? "#F472B6" : "#60A5FA")
                };
                DockPanel.SetDock(bar, Dock.Left);
                dp.Children.Add(bar);

                StackPanel info = new StackPanel();
                string time;
                if (ev.AllDay) time = "Todo el día";
                else
                {
                    DateTime en;
                    time = ev.GetStartDateTime().ToString("HH:mm");
                    if (DateTime.TryParse(ev.EndIso, out en)) time += " – " + en.ToString("HH:mm");
                }
                string src = !string.IsNullOrEmpty(ev.GoogleId) ? "Google" : (ev.IsLocal ? "Local" : ev.SourceName);
                info.Children.Add(UiHelpers.Label(time + "  ·  " + src, 11.5, UiHelpers.SubC, FontWeights.Medium));
                info.Children.Add(UiHelpers.Label(ev.Title, 14, UiHelpers.TextC, FontWeights.SemiBold));
                if (!string.IsNullOrWhiteSpace(ev.Description))
                {
                    string desc = ev.Description.Length > 160 ? ev.Description.Substring(0, 160) + "…" : ev.Description;
                    info.Children.Add(UiHelpers.Label(desc, 12, UiHelpers.SubC, FontWeights.Normal));
                }
                dp.Children.Add(info);

                row.Child = dp;
                _dayEventsPanel.Children.Add(row);
            }
        }

        private void RenderGoogleBox()
        {
            if (_googleBox == null) return;
            _googleBox.Children.Clear();
            Border sep = new Border { Height = 1, Background = UiHelpers.DividerBrush(), Margin = new Thickness(0, 0, 0, 14) };
            _googleBox.Children.Add(sep);

            if (GoogleService.IsSignedIn(_settings))
            {
                _googleBox.Children.Add(UiHelpers.Label("Google Calendar conectado", 12.5, UiHelpers.SuccessC, FontWeights.SemiBold));
                string mail = string.IsNullOrEmpty(_settings.GoogleEmail) ? "Cuenta de Google" : _settings.GoogleEmail;
                _googleBox.Children.Add(UiHelpers.Label(mail, 12, UiHelpers.SubC, FontWeights.Normal));
                StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
                Button sync = UiHelpers.BtnIcon("\uE72C", "Sincronizar", "subtle", async delegate { await RefreshGoogleAsync(true); });
                sync.Margin = new Thickness(0, 0, 6, 0);
                row.Children.Add(sync);
                row.Children.Add(UiHelpers.Btn("Cerrar sesión", "ghost", delegate
                {
                    GoogleService.SignOut(_settings);
                    StorageService.SaveSettings(_settings);
                    _googleEvents.Clear();
                    RenderGoogleBox();
                    RenderMonth();
                    RenderDay();
                }));
                _googleBox.Children.Add(row);
            }
            else
            {
                _googleBox.Children.Add(UiHelpers.Label("Conecta tu calendario", 13.5, UiHelpers.TextC, FontWeights.SemiBold));
                string subTxt = GoogleService.HasCredentials(_settings)
                    ? "Credencial lista. Inicia sesión con Google en 1 clic."
                    : "Inicia sesión con Google (ver y editar) o usa un enlace .ics rápido en Ajustes.";
                _googleBox.Children.Add(UiHelpers.Label(subTxt, 11.5, UiHelpers.SubC, FontWeights.Normal));
                Button login = UiHelpers.BtnIcon("\uE77B", GoogleService.HasCredentials(_settings) ? "Iniciar sesión con Google" : "Configurar Google / .ics", "primary", delegate { StartGoogleSignIn(); });
                login.Margin = new Thickness(0, 10, 0, 0);
                _googleBox.Children.Add(login);
            }
        }

        private async void StartGoogleSignIn()
        {
            EnvLoader.ApplyToSettings(_settings);
            if (!GoogleService.HasCredentials(_settings))
            {
                ShowPage("settings");
                return;
            }
            if (_calStatus != null) _calStatus.Text = "Abriendo el navegador para iniciar sesión con Google…";
            string err = await GoogleService.SignInAsync(_settings);
            StorageService.SaveSettings(_settings);
            if (err != null)
            {
                if (_calStatus != null) _calStatus.Text = err;
            }
            else
            {
                if (_calStatus != null) _calStatus.Text = "Sesión iniciada correctamente.";
                await RefreshGoogleAsync(true);
            }
            RenderGoogleBox();
        }

        private async Task RefreshGoogleAsync(bool feedback)
        {
            if (!GoogleService.IsSignedIn(_settings)) return;
            if (feedback && _calStatus != null) _calStatus.Text = "Sincronizando con Google…";
            try
            {
                _googleEvents = await GoogleService.ListEventsAsync(_settings, _calMonth.AddMonths(-1), _calMonth.AddMonths(2));
                if (_calStatus != null) _calStatus.Text = "Sincronizado con Google · " + DateTime.Now.ToString("HH:mm");
            }
            catch (Exception ex)
            {
                if (_calStatus != null) _calStatus.Text = "No se pudo sincronizar: " + ex.Message;
            }
            RenderMonth();
            RenderDay();
        }

        // ----- Crear / editar / borrar -----

        private void ShowEventForm(CalendarEvent existing)
        {
            if (_eventFormHost == null) return;
            _eventFormHost.Children.Clear();

            bool isEdit = existing != null;
            bool googleOk = GoogleService.IsSignedIn(_settings);
            string dest = (isEdit ? (string.IsNullOrEmpty(existing.GoogleId) ? "local" : "google") : (googleOk ? "google" : "local"));

            Border card = UiHelpers.Surface(new Thickness(14), 12);
            card.Margin = new Thickness(0, 4, 0, 14);
            card.BorderBrush = UiHelpers.HexA(UiHelpers.AccentC, 120);
            card.BorderThickness = new Thickness(1);
            StackPanel sp = new StackPanel();
            sp.Children.Add(UiHelpers.Label(isEdit ? "Editar evento" : "Nuevo evento", 14, UiHelpers.TextC, FontWeights.SemiBold));

            TextBox title = UiHelpers.Input(isEdit ? existing.Title : "");
            title.Margin = new Thickness(0, 10, 0, 8);
            sp.Children.Add(title);

            DateTime st = isEdit ? existing.GetStartDateTime() : _calSelected.Date.AddHours(DateTime.Now.Hour + 1);
            DateTime en;
            if (!isEdit || !DateTime.TryParse(existing.EndIso, out en)) en = st.AddHours(1);

            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBox dateBox = UiHelpers.Input(st.ToString("dd/MM/yyyy"));
            dateBox.ToolTip = "Fecha dd/MM/aaaa";
            TextBox startBox = UiHelpers.Input(isEdit && existing.AllDay ? "" : st.ToString("HH:mm"));
            startBox.ToolTip = "Hora de inicio (vacío = todo el día)";
            TextBox endBox = UiHelpers.Input(isEdit && existing.AllDay ? "" : en.ToString("HH:mm"));
            endBox.ToolTip = "Hora de fin";
            Grid.SetColumn(dateBox, 0);
            Grid.SetColumn(startBox, 2);
            Grid.SetColumn(endBox, 4);
            g.Children.Add(dateBox);
            g.Children.Add(startBox);
            g.Children.Add(endBox);
            sp.Children.Add(g);
            sp.Children.Add(UiHelpers.Label("Fecha  ·  Inicio  ·  Fin   (deja la hora vacía para evento de todo el día)", 11, UiHelpers.SubC, FontWeights.Normal));

            TextBox desc = UiHelpers.Input(isEdit ? existing.Description : "");
            desc.Margin = new Thickness(0, 8, 0, 8);
            desc.ToolTip = "Descripción (opcional)";
            sp.Children.Add(desc);

            if (!isEdit && googleOk)
            {
                sp.Children.Add(UiHelpers.Label("Guardar en", 11.5, UiHelpers.SubC, FontWeights.Normal));
                sp.Children.Add(UiHelpers.Chips(new string[] { "google", "local" }, new string[] { "Google Calendar", "Solo en la app" }, dest, delegate(string v) { dest = v; }));
            }

            TextBlock msg = UiHelpers.Label("", 12, UiHelpers.DangerC, FontWeights.Normal);
            sp.Children.Add(msg);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            Button save = UiHelpers.Btn("Guardar", "primary", null);
            save.Margin = new Thickness(0, 0, 8, 0);
            save.Click += async delegate
            {
                string t = title.Text.Trim();
                if (t.Length == 0) { msg.Text = "Escribe un título."; return; }
                DateTime day;
                string[] fmts = new string[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" };
                if (!DateTime.TryParseExact(dateBox.Text.Trim(), fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
                {
                    msg.Text = "Fecha no válida. Usa dd/MM/aaaa.";
                    return;
                }
                bool allDay = startBox.Text.Trim().Length == 0;
                DateTime s = day.Date, e = day.Date.AddDays(1);
                if (!allDay)
                {
                    TimeSpan ts, te;
                    if (!TimeSpan.TryParse(startBox.Text.Trim(), out ts)) { msg.Text = "Hora de inicio no válida (HH:mm)."; return; }
                    s = day.Date.Add(ts);
                    if (endBox.Text.Trim().Length > 0 && TimeSpan.TryParse(endBox.Text.Trim(), out te)) e = day.Date.Add(te);
                    else e = s.AddHours(1);
                    if (e <= s) e = s.AddHours(1);
                }

                CalendarEvent target = isEdit ? existing : new CalendarEvent();
                target.Title = t;
                target.Description = desc.Text.Trim();
                target.AllDay = allDay;
                target.StartIso = s.ToString("o");
                target.EndIso = e.ToString("o");

                save.IsEnabled = false;
                msg.Foreground = UiHelpers.Hex(UiHelpers.SubC);
                msg.Text = "Guardando…";
                try
                {
                    if (isEdit)
                    {
                        if (!string.IsNullOrEmpty(target.GoogleId)) await GoogleService.UpdateEventAsync(_settings, target);
                        else StorageService.SaveLocalEvents(_localEvents);
                    }
                    else if (dest == "google")
                    {
                        CalendarEvent created = await GoogleService.InsertEventAsync(_settings, target);
                        if (created != null) _googleEvents.Add(created);
                    }
                    else
                    {
                        target.SourceName = "Local";
                        target.ColorHex = "#F472B6";
                        target.IsLocal = true;
                        _localEvents.Add(target);
                        StorageService.SaveLocalEvents(_localEvents);
                    }
                    _calSelected = s.Date;
                    _calMonth = new DateTime(s.Year, s.Month, 1);
                    _eventFormHost.Children.Clear();
                    RenderMonth();
                    RenderDay();
                }
                catch (Exception ex)
                {
                    save.IsEnabled = true;
                    msg.Foreground = UiHelpers.Hex(UiHelpers.DangerC);
                    msg.Text = "No se pudo guardar: " + ex.Message;
                }
            };
            btns.Children.Add(save);
            btns.Children.Add(UiHelpers.Btn("Cancelar", "ghost", delegate { _eventFormHost.Children.Clear(); }));
            sp.Children.Add(btns);

            card.Child = sp;
            _eventFormHost.Children.Add(card);
            title.Focus();
        }

        private async void DeleteEvent(CalendarEvent ev)
        {
            try
            {
                if (!string.IsNullOrEmpty(ev.GoogleId))
                {
                    _calStatus.Text = "Eliminando en Google…";
                    await GoogleService.DeleteEventAsync(_settings, ev);
                    _googleEvents.Remove(ev);
                    _calStatus.Text = "Evento eliminado.";
                }
                else
                {
                    _localEvents.Remove(ev);
                    StorageService.SaveLocalEvents(_localEvents);
                }
            }
            catch (Exception ex)
            {
                _calStatus.Text = "No se pudo eliminar: " + ex.Message;
            }
            RenderMonth();
            RenderDay();
        }
    }
}
