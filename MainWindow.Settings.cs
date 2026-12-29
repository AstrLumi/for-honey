using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace MiAmorApp
{
    public partial class MainWindow
    {
        private Border Section(string glyph, string title, StackPanel body)
        {
            Border tile = UiHelpers.Tile(new Thickness(20, 16, 20, 18), 16);
            tile.Margin = new Thickness(0, 0, 0, 10);
            StackPanel sp = new StackPanel();
            StackPanel head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            head.Children.Add(UiHelpers.Icon(glyph, 15, UiHelpers.AccentC));
            TextBlock t = UiHelpers.Label(title, 15, UiHelpers.TextC, FontWeights.SemiBold);
            t.Margin = new Thickness(10, 0, 0, 0);
            head.Children.Add(t);
            sp.Children.Add(head);
            sp.Children.Add(body);
            tile.Child = sp;
            return tile;
        }

        private FrameworkElement Row(string label, string sub, FrameworkElement control)
        {
            DockPanel d = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            control.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(control, Dock.Right);
            d.Children.Add(control);
            StackPanel s = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
            s.Children.Add(UiHelpers.Label(label, 13.5, UiHelpers.TextC, FontWeights.Medium));
            if (!string.IsNullOrEmpty(sub)) s.Children.Add(UiHelpers.Label(sub, 11.5, UiHelpers.SubC, FontWeights.Normal));
            d.Children.Add(s);
            return d;
        }

        private FrameworkElement Stepper(string minusText, string plusText, Action minus, Action plus)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            Button m = UiHelpers.Btn(minusText, "subtle", minus);
            m.Margin = new Thickness(0, 0, 6, 0);
            sp.Children.Add(m);
            sp.Children.Add(UiHelpers.Btn(plusText, "subtle", plus));
            return sp;
        }

        private FrameworkElement BuildSettingsPage()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel();

            // ===== Apariencia =====
            StackPanel ap = new StackPanel();
            ap.Children.Add(Row("Tema de color", "Oscuro (negro grisáceo + moradito), Claro (blanco crema + morado pastel) o Morado clásico.",
                UiHelpers.Chips(
                    new string[] { "dark", "light", "purple" },
                    new string[] { "Oscuro", "Claro", "Morado" },
                    _settings.ThemeMode ?? "dark",
                    delegate(string v)
                    {
                        _settings.ThemeMode = v;
                        StorageService.SaveSettings(_settings);
                        RebuildUI();
                    })));
            ap.Children.Add(Row("Fondo transparente", "Solo los mosaicos se vuelven translúcidos, las letras no. Funciona con cualquiera de los 3 temas.",
                UiHelpers.Toggle(_settings.UseTransparentMode, delegate(bool v)
                {
                    _settings.UseTransparentMode = v;
                    StorageService.SaveSettings(_settings);
                    RebuildUI();
                })));
            ap.Children.Add(Row("Transparencia de los mosaicos", "Opacidad actual: " + (int)Math.Round(_settings.TransparencyOpacity * 100) + "%  (más bajo = más transparente)",
                Stepper("−", "+",
                    delegate { ChangeOpacity(-0.1); },
                    delegate { ChangeOpacity(0.1); })));
            ap.Children.Add(Row("Tamaño de letra", "Actual: " + (int)Math.Round(_settings.FontScale * 100) + "%",
                Stepper("A−", "A+",
                    delegate { ChangeFont(-0.1); },
                    delegate { ChangeFont(0.1); })));
            ap.Children.Add(Row("Ocultar barra de opciones", "También puedes usar el botón 'Ocultar barra' debajo del saludo.",
                UiHelpers.Toggle(_settings.SidebarHidden, delegate(bool v)
                {
                    SetSidebarHidden(v);
                })));
            root.Children.Add(Section("\uE771", "Apariencia", ap));

            // ===== Google Calendar =====
            StackPanel gp = new StackPanel();
            string gstate = GoogleService.IsSignedIn(_settings)
                ? "Conectado como " + (string.IsNullOrEmpty(_settings.GoogleEmail) ? "tu cuenta de Google" : _settings.GoogleEmail)
                : "Sin iniciar sesión con Google";
            TextBlock gs = UiHelpers.Label(gstate, 13, GoogleService.IsSignedIn(_settings) ? UiHelpers.SuccessC : UiHelpers.SubC, FontWeights.SemiBold);
            gs.Margin = new Thickness(0, 0, 0, 8);
            gp.Children.Add(gs);
            gp.Children.Add(UiHelpers.Label(
                "Opción 1 — Completa (ver y editar eventos con el chatbot):\n" +
                "Descarga el JSON de \"Aplicación de escritorio\" en Google Cloud Console (Google Calendar API activada) y súbelo en 1 clic con el botón de abajo:",
                12, UiHelpers.SubC, FontWeights.Normal));

            TextBox cid = UiHelpers.Input(_settings.GoogleClientId);
            PasswordBox csec = UiHelpers.SecretInput(_settings.GoogleClientSecret);
            TextBlock gmsg = UiHelpers.Label("", 12, UiHelpers.SubC, FontWeights.Normal);
            gmsg.Margin = new Thickness(0, 8, 0, 0);

            StackPanel gQuick = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 10) };
            Button importJson = UiHelpers.BtnIcon("\uE8E5", "Importar JSON de Google", "primary", delegate
            {
                OpenFileDialog ofd = new OpenFileDialog();
                ofd.Filter = "Archivo JSON de Google (*.json)|*.json|Todos (*.*)|*.*";
                if (ofd.ShowDialog() == true)
                {
                    string err;
                    string id, sec;
                    if (TryReadGoogleJson(ofd.FileName, out id, out sec, out err))
                    {
                        cid.Text = id;
                        csec.Password = sec;
                        _settings.GoogleClientId = id;
                        _settings.GoogleClientSecret = sec;
                        StorageService.SaveSettings(_settings);
                        gmsg.Foreground = UiHelpers.Hex("#86EFAC");
                        gmsg.Text = "¡Archivo leído y cifrado con DPAPI! Ahora pulsa \"Iniciar sesión con Google\".";
                    }
                    else
                    {
                        gmsg.Foreground = UiHelpers.Hex("#FCA5A5");
                        gmsg.Text = err;
                    }
                }
            });
            importJson.Margin = new Thickness(0, 0, 8, 0);
            gQuick.Children.Add(importJson);

            Button console = UiHelpers.BtnIcon("\uE8A7", "Abrir Google Cloud", "subtle", delegate { UiHelpers.OpenUrl("https://console.cloud.google.com/apis/credentials"); });
            console.Margin = new Thickness(0, 0, 8, 0);
            gQuick.Children.Add(console);

            Button openEnv = UiHelpers.BtnIcon("\uE7C3", "Abrir .env", "subtle", delegate { UiHelpers.OpenLocalTextFile(EnvLoader.GetEnvFilePath()); });
            gQuick.Children.Add(openEnv);
            gp.Children.Add(gQuick);

            cid.Margin = new Thickness(0, 0, 0, 8);
            gp.Children.Add(UiHelpers.Label("ID de cliente (se rellena solo al importar el JSON)", 11.5, UiHelpers.SubC, FontWeights.Normal));
            gp.Children.Add(cid);
            csec.Margin = new Thickness(0, 0, 0, 10);
            gp.Children.Add(UiHelpers.Label("Secreto de cliente", 11.5, UiHelpers.SubC, FontWeights.Normal));
            gp.Children.Add(csec);

            StackPanel gb = new StackPanel { Orientation = Orientation.Horizontal };
            Button login = UiHelpers.BtnIcon("\uE77B", "Iniciar sesión con Google", "primary", null);
            login.Margin = new Thickness(0, 0, 8, 0);
            login.Click += async delegate
            {
                EnvLoader.ApplyToSettings(_settings);
                if (!EnvLoader.IsPlaceholder(cid.Text)) _settings.GoogleClientId = cid.Text.Trim();
                if (!EnvLoader.IsPlaceholder(csec.Password)) _settings.GoogleClientSecret = csec.Password.Trim();
                cid.Text = _settings.GoogleClientId;
                csec.Password = _settings.GoogleClientSecret;
                StorageService.SaveSettings(_settings);
                if (!GoogleService.HasCredentials(_settings))
                {
                    gmsg.Foreground = UiHelpers.Hex("#FCA5A5");
                    gmsg.Text = "Primero completa GOOGLE_CLIENT_ID y GOOGLE_CLIENT_SECRET en .env, importa el JSON o pégalos aquí.";
                    return;
                }
                login.IsEnabled = false;
                gmsg.Foreground = UiHelpers.Hex(UiHelpers.SubC);
                gmsg.Text = "Se abrió tu navegador. Inicia sesión con Google y acepta los permisos…";
                string err = await GoogleService.SignInAsync(_settings);
                StorageService.SaveSettings(_settings);
                login.IsEnabled = true;
                if (err != null) { gmsg.Foreground = UiHelpers.Hex("#FCA5A5"); gmsg.Text = err; }
                else
                {
                    _googleEvents.Clear();
                    ShowPage("calendar");
                }
            };
            gb.Children.Add(login);
            if (GoogleService.IsSignedIn(_settings))
            {
                gb.Children.Add(UiHelpers.Btn("Cerrar sesión", "danger", delegate
                {
                    GoogleService.SignOut(_settings);
                    StorageService.SaveSettings(_settings);
                    _googleEvents.Clear();
                    ShowPage("settings");
                }));
            }
            gp.Children.Add(gb);
            gp.Children.Add(gmsg);

            // Opción 2: Enlace rápido .ics (sin Google Cloud)
            Border sepCal = new Border { Height = 1, Background = UiHelpers.DividerBrush(), Margin = new Thickness(0, 14, 0, 12) };
            gp.Children.Add(sepCal);
            gp.Children.Add(UiHelpers.Label(
                "Opción 2 — Rápida sin Google Cloud (solo ver eventos):\n" +
                "En Google Calendar web > Ajustes > tu calendario > Integrar calendario > copia \"Dirección secreta en formato iCal\" (.ics) y pégala aquí:",
                11.5, UiHelpers.SubC, FontWeights.Normal));
            string currentIcs = (_settings.CalendarSources != null && _settings.CalendarSources.Count > 0) ? _settings.CalendarSources[0].IcsUrl : "";
            Grid icsRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            icsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            icsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            icsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBox icsBox = UiHelpers.Input(currentIcs);
            icsBox.ToolTip = "https://calendar.google.com/calendar/ical/.../basic.ics";
            Grid.SetColumn(icsBox, 0);
            icsRow.Children.Add(icsBox);
            TextBlock icsMsg = UiHelpers.Label("", 11.5, UiHelpers.SuccessC, FontWeights.Normal);
            icsMsg.Margin = new Thickness(0, 6, 0, 0);
            Button icsSave = UiHelpers.Btn("Conectar .ics", "subtle", async delegate
            {
                string url = icsBox.Text.Trim();
                if (_settings.CalendarSources == null) _settings.CalendarSources = new List<CalendarSource>();
                _settings.CalendarSources.Clear();
                if (url.Length > 0)
                {
                    _settings.CalendarSources.Add(new CalendarSource { Name = "Google (.ics)", Provider = "Google Calendar", IcsUrl = url, ColorHex = "#38BDF8", Enabled = true });
                    StorageService.SaveSettings(_settings);
                    icsMsg.Text = "Sincronizando…";
                    await RefreshIcsAsync(false);
                    icsMsg.Text = "Listo: " + (_icsEvents != null ? _icsEvents.Count : 0) + " evento(s) cargados.";
                }
                else
                {
                    _icsEvents.Clear();
                    StorageService.SaveSettings(_settings);
                    icsMsg.Text = "Enlace .ics quitado.";
                }
            });
            Grid.SetColumn(icsSave, 2);
            icsRow.Children.Add(icsSave);
            gp.Children.Add(icsRow);
            gp.Children.Add(icsMsg);

            root.Children.Add(Section("\uE787", "Cuenta de Google (Calendario)", gp));

            // ===== Notion =====
            StackPanel np = new StackPanel();
            np.Children.Add(UiHelpers.Label(
                "1. Crea una integración interna en notion.so/my-integrations y copia su secreto.\n" +
                "2. En tu base de datos de Notion: menú \"...\" > Conexiones > agrega tu integración.\n" +
                "3. Pega el secreto aquí y pulsa \"Buscar bases de datos\" para elegir cuál usar como notas.",
                12, UiHelpers.SubC, FontWeights.Normal));
            Button nlink = UiHelpers.BtnIcon("\uE8A7", "Abrir Notion Integraciones", "subtle", delegate { UiHelpers.OpenUrl("https://www.notion.so/my-integrations"); });
            nlink.Margin = new Thickness(0, 10, 0, 10);
            nlink.HorizontalAlignment = HorizontalAlignment.Left;
            np.Children.Add(nlink);
            PasswordBox ntok = UiHelpers.SecretInput(_settings.NotionToken);
            ntok.Margin = new Thickness(0, 0, 0, 10);
            np.Children.Add(UiHelpers.Label("Secreto de la integración (oculto y cifrado con DPAPI)", 11.5, UiHelpers.SubC, FontWeights.Normal));
            np.Children.Add(ntok);
            TextBlock nstate = UiHelpers.Label(
                string.IsNullOrEmpty(_settings.NotionDatabaseId) ? "Base de datos: ninguna seleccionada" : "Base de datos: " + _settings.NotionDatabaseName,
                12.5, string.IsNullOrEmpty(_settings.NotionDatabaseId) ? UiHelpers.SubC : UiHelpers.SuccessC, FontWeights.SemiBold);
            nstate.Margin = new Thickness(0, 0, 0, 8);
            np.Children.Add(nstate);
            StackPanel dbHost = new StackPanel();
            Button search = UiHelpers.Btn("Buscar bases de datos", "primary", null);
            search.HorizontalAlignment = HorizontalAlignment.Left;
            search.Click += async delegate
            {
                _settings.NotionToken = ntok.Password.Trim();
                StorageService.SaveSettings(_settings);
                dbHost.Children.Clear();
                if (_settings.NotionToken.Length == 0) { dbHost.Children.Add(UiHelpers.Label("Pega primero el secreto.", 12, "#FCA5A5", FontWeights.Normal)); return; }
                search.IsEnabled = false;
                try
                {
                    List<NotionDb> dbs = await NotionService.ListDatabasesAsync(_settings.NotionToken);
                    if (dbs.Count == 0)
                        dbHost.Children.Add(UiHelpers.Label("No se encontró ninguna. Recuerda compartir la base con tu integración (Conexiones).", 12, "#FCA5A5", FontWeights.Normal));
                    WrapPanel wp = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
                    foreach (NotionDb db in dbs)
                    {
                        NotionDb d = db;
                        Button b = UiHelpers.Btn(d.Title, "subtle", delegate
                        {
                            _settings.NotionDatabaseId = d.Id;
                            _settings.NotionDatabaseName = d.Title;
                            StorageService.SaveSettings(_settings);
                            nstate.Text = "Base de datos: " + d.Title;
                            nstate.Foreground = UiHelpers.Hex("#86EFAC");
                            dbHost.Children.Clear();
                            dbHost.Children.Add(UiHelpers.Label("Listo. Ahora verás una pestaña \"Notion\" en Notas.", 12, "#86EFAC", FontWeights.Normal));
                        });
                        b.Margin = new Thickness(0, 0, 6, 6);
                        wp.Children.Add(b);
                    }
                    dbHost.Children.Add(wp);
                }
                catch (Exception ex)
                {
                    dbHost.Children.Add(UiHelpers.Label(ex.Message, 12, "#FCA5A5", FontWeights.Normal));
                }
                search.IsEnabled = true;
            };
            np.Children.Add(search);
            np.Children.Add(dbHost);
            root.Children.Add(Section("\uE70F", "Notion", np));

            // ===== IA =====
            StackPanel ip = new StackPanel();
            ip.Children.Add(UiHelpers.Label(
                "Sin API key funciona el chatbot integrado (sabe de LoL, Minecraft y Calendario). Al pegar tu API key gratuita de Google AI Studio (empieza con AIza...), funciona como IA completa con respaldo automático si un modelo está saturado.",
                12, UiHelpers.SubC, FontWeights.Normal));
            StackPanel ilinks = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 10) };
            Button gem = UiHelpers.BtnIcon("\uE8A7", "Conseguir key de Gemini (gratis)", "primary", delegate { UiHelpers.OpenUrl("https://aistudio.google.com/apikey"); });
            gem.Margin = new Thickness(0, 0, 8, 0);
            ilinks.Children.Add(gem);
            ilinks.Children.Add(UiHelpers.BtnIcon("\uE8A7", "OpenAI", "subtle", delegate { UiHelpers.OpenUrl("https://platform.openai.com/api-keys"); }));
            ip.Children.Add(ilinks);

            string prov = _settings.AiProvider ?? "local";
            PasswordBox akey = UiHelpers.SecretInput(_settings.AiApiKey);
            TextBox amodel = UiHelpers.Input(_settings.AiModel);
            ip.Children.Add(UiHelpers.Label("Motor", 11.5, UiHelpers.SubC, FontWeights.Normal));
            ip.Children.Add(UiHelpers.Chips(new string[] { "gemini", "openai", "ollama", "local" }, new string[] { "Gemini", "OpenAI", "Ollama (local)", "Chatbot integrado" }, prov, delegate(string v)
            {
                prov = v;
                if (v == "gemini") amodel.Text = "gemini-2.5-flash";
                else if (v == "openai") amodel.Text = "gpt-4o-mini";
                else if (v == "ollama") amodel.Text = "llama3.2";
            }));
            akey.Margin = new Thickness(0, 4, 0, 8);
            ip.Children.Add(UiHelpers.Label("API key", 11.5, UiHelpers.SubC, FontWeights.Normal));
            ip.Children.Add(akey);
            amodel.Margin = new Thickness(0, 0, 0, 10);
            ip.Children.Add(UiHelpers.Label("Modelo", 11.5, UiHelpers.SubC, FontWeights.Normal));
            ip.Children.Add(amodel);
            TextBlock imsg = UiHelpers.Label("", 12, UiHelpers.SubC, FontWeights.Normal);
            imsg.Margin = new Thickness(0, 8, 0, 0);
            Button isave = UiHelpers.Btn("Guardar y probar conexión", "primary", null);
            isave.HorizontalAlignment = HorizontalAlignment.Left;
            isave.Click += async delegate
            {
                _settings.AiProvider = prov;
                _settings.AiApiKey = AiChatService.CleanApiKey(akey.Password);
                _settings.AiModel = amodel.Text.Trim();
                _apiErrorShownThisSession = false;
                _apiNoticeDismissedThisSession = false;
                _pendingSystemNotice = null;
                StorageService.SaveSettings(_settings);
                if (prov == "local") { imsg.Foreground = UiHelpers.Hex(UiHelpers.SubC); imsg.Text = "Guardado. Se usará el chatbot integrado (LoL, Minecraft y Calendario)."; return; }
                isave.IsEnabled = false;
                imsg.Foreground = UiHelpers.Hex(UiHelpers.SubC);
                imsg.Text = "Probando conexión (con respaldo automático de modelos)…";
                AiReplyResult r = await AiChatService.SendMessageAsync("Responde solo con: conexión lista", _settings, new List<ChatMessage>(), new List<MemoryFact>(), new List<CalendarEvent>(), new List<NoteItem>(), _lolData);
                if (r.UsedExternalAi)
                {
                    if (!string.IsNullOrWhiteSpace(r.ActiveModelUsed))
                    {
                        _settings.AiModel = r.ActiveModelUsed;
                        amodel.Text = r.ActiveModelUsed;
                        StorageService.SaveSettings(_settings);
                    }
                    imsg.Foreground = UiHelpers.Hex("#86EFAC");
                    imsg.Text = "Conexión correcta (" + r.ActiveModelUsed + "): " + r.ReplyText;
                }
                else
                {
                    imsg.Foreground = UiHelpers.Hex("#FCA5A5");
                    imsg.Text = string.IsNullOrEmpty(r.ErrorNote) ? "Falta la API key." : r.ErrorNote;
                }
                isave.IsEnabled = true;
            };
            ip.Children.Add(isave);
            ip.Children.Add(imsg);
            root.Children.Add(Section("\uE8BD", "Asistente IA", ip));

            // ===== Gestión de Chats con la IA =====
            StackPanel cp = new StackPanel();
            cp.Children.Add(UiHelpers.Label(
                "Crea todos los chats que necesites o elimina los que ya no quieras. Eliminar un chat NO borra tus datos importantes.",
                12, UiHelpers.SubC, FontWeights.Normal));

            Grid newChatRow = new Grid { Margin = new Thickness(0, 10, 0, 10) };
            newChatRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            newChatRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            newChatRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBox newChatName = UiHelpers.Input("");
            newChatName.ToolTip = "Nombre del nuevo chat (opcional, ej: LoL, Minecraft, Estudios)";
            Grid.SetColumn(newChatName, 0);
            newChatRow.Children.Add(newChatName);
            Button createChatBtn = UiHelpers.BtnIcon("\uE710", "Crear nuevo chat", "primary", delegate
            {
                CreateNewChatSession(newChatName.Text);
                ShowPage("settings");
            });
            Grid.SetColumn(createChatBtn, 2);
            newChatRow.Children.Add(createChatBtn);
            cp.Children.Add(newChatRow);

            if (_chatSessions == null || _chatSessions.Count == 0)
            {
                cp.Children.Add(UiHelpers.Label("No hay chats guardados. Crea uno arriba o abre la pestaña Asistente IA.", 12, UiHelpers.SubC, FontWeights.Normal));
            }
            else
            {
                foreach (ChatSession sess in _chatSessions)
                {
                    ChatSession captured = sess;
                    Border item = UiHelpers.Surface(new Thickness(12, 8, 8, 8), 11);
                    item.Margin = new Thickness(0, 0, 0, 6);
                    DockPanel dp = new DockPanel();

                    StackPanel acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    Button openBtn = UiHelpers.Btn("Abrir", "subtle", delegate
                    {
                        _activeChat = captured;
                        ShowPage("chat");
                    });
                    openBtn.Margin = new Thickness(0, 0, 6, 0);
                    acts.Children.Add(openBtn);
                    acts.Children.Add(UiHelpers.Btn("Eliminar", "danger", delegate
                    {
                        DeleteChatSession(captured);
                        ShowPage("settings");
                    }));
                    DockPanel.SetDock(acts, Dock.Right);
                    dp.Children.Add(acts);

                    StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    string activeMark = (_activeChat == captured) ? "  (activo)" : "";
                    info.Children.Add(UiHelpers.Label((string.IsNullOrWhiteSpace(captured.Title) ? "Chat" : captured.Title) + activeMark, 13, UiHelpers.TextC, FontWeights.SemiBold));
                    int msgCount = captured.Messages != null ? captured.Messages.Count : 0;
                    info.Children.Add(UiHelpers.Label(msgCount + " mensaje(s)  ·  " + captured.UpdatedAt, 11, UiHelpers.SubC, FontWeights.Normal));
                    dp.Children.Add(info);

                    item.Child = dp;
                    cp.Children.Add(item);
                }

                if (_chatSessions.Count > 1)
                {
                    Button delAllChats = UiHelpers.Btn("Eliminar todos los chats", "danger", delegate
                    {
                        _chatSessions.Clear();
                        _activeChat = null;
                        StorageService.SaveChatSessions(_chatSessions);
                        ShowPage("settings");
                    });
                    delAllChats.HorizontalAlignment = HorizontalAlignment.Left;
                    delAllChats.Margin = new Thickness(0, 6, 0, 0);
                    cp.Children.Add(delAllChats);
                }
            }
            root.Children.Add(Section("\uE8F2", "Chats con el Asistente IA", cp));

            // ===== Datos Importantes (eliminables por separado) =====
            StackPanel mp = new StackPanel();
            mp.Children.Add(UiHelpers.Label(
                "Aquí puedes revisar y eliminar tus datos importantes uno por uno o todos a la vez, de forma totalmente separada a tus chats.",
                12, UiHelpers.SubC, FontWeights.Normal));

            if (_memories == null || _memories.Count == 0)
            {
                TextBlock emptyMem = UiHelpers.Label("No hay datos importantes guardados todavía.", 12, UiHelpers.SubC, FontWeights.Normal);
                emptyMem.Margin = new Thickness(0, 8, 0, 0);
                mp.Children.Add(emptyMem);
            }
            else
            {
                StackPanel memWrap = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
                for (int i = _memories.Count - 1; i >= 0; i--)
                {
                    MemoryFact fact = _memories[i];
                    Border item = UiHelpers.Surface(new Thickness(12, 8, 8, 8), 11);
                    item.Margin = new Thickness(0, 0, 0, 6);
                    DockPanel dp = new DockPanel();

                    Button delFact = UiHelpers.Btn("Eliminar", "danger", delegate
                    {
                        _memories.Remove(fact);
                        StorageService.SaveMemories(_memories);
                        ShowPage("settings");
                    });
                    delFact.VerticalAlignment = VerticalAlignment.Center;
                    DockPanel.SetDock(delFact, Dock.Right);
                    dp.Children.Add(delFact);

                    StackPanel info = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
                    info.Children.Add(UiHelpers.Label((fact.Category ?? "Dato").ToUpperInvariant() + "  ·  " + fact.SavedAt, 10.5, UiHelpers.AccentC, FontWeights.SemiBold));
                    info.Children.Add(UiHelpers.Label(fact.Content, 12.5, UiHelpers.TextC, FontWeights.Normal));
                    dp.Children.Add(info);

                    item.Child = dp;
                    memWrap.Children.Add(item);
                }
                mp.Children.Add(memWrap);

                Button delAllMem = UiHelpers.Btn("Eliminar todos los datos importantes", "danger", delegate
                {
                    _memories.Clear();
                    StorageService.SaveMemories(_memories);
                    ShowPage("settings");
                });
                delAllMem.HorizontalAlignment = HorizontalAlignment.Left;
                delAllMem.Margin = new Thickness(0, 6, 0, 0);
                mp.Children.Add(delAllMem);
            }
            root.Children.Add(Section("\uE946", "Datos importantes (Memoria)", mp));

            // ===== Actualizaciones =====
            StackPanel up = new StackPanel();
            up.Children.Add(UiHelpers.Label(
                "Versión instalada: v" + UpdateService.CurrentVersion + "  ·  Cuando haya una nueva versión en GitHub, aparecerá la flechita verde arriba a la derecha.",
                12, UiHelpers.SubC, FontWeights.Normal));
            TextBox repoBox = UiHelpers.Input(_settings.UpdateRepo);
            repoBox.ToolTip = "Ej: tu-usuario/for-honey";
            repoBox.Margin = new Thickness(0, 8, 0, 8);
            up.Children.Add(UiHelpers.Label("Repositorio de GitHub (usuario/repositorio)", 11.5, UiHelpers.SubC, FontWeights.Normal));
            up.Children.Add(repoBox);
            TextBlock upMsg = UiHelpers.Label("", 12, UiHelpers.SubC, FontWeights.Normal);
            upMsg.Margin = new Thickness(0, 6, 0, 0);

            StackPanel upBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button checkUp = UiHelpers.BtnIcon("\uE896", "Guardar y buscar actualizaciones", "primary", null);
            checkUp.Margin = new Thickness(0, 0, 8, 0);
            checkUp.Click += async delegate
            {
                _settings.UpdateRepo = UpdateService.NormalizeRepo(repoBox.Text);
                repoBox.Text = _settings.UpdateRepo;
                StorageService.SaveSettings(_settings);
                if (string.IsNullOrWhiteSpace(_settings.UpdateRepo))
                {
                    upMsg.Foreground = UiHelpers.Hex(UiHelpers.SubC);
                    upMsg.Text = "Escribe tu repo en formato usuario/repositorio (ej: nayel/for-honey).";
                    return;
                }
                checkUp.IsEnabled = false;
                upMsg.Foreground = UiHelpers.Hex(UiHelpers.SubC);
                upMsg.Text = "Buscando nueva versión en GitHub Releases…";
                UpdateInfo found = await UpdateService.CheckForUpdateAsync(_settings.UpdateRepo);
                if (found.Available)
                {
                    _pendingUpdate = found;
                    UpdateArrowStyle();
                    upMsg.Foreground = UiHelpers.Hex(UiHelpers.SuccessC);
                    upMsg.Text = "¡Hay una nueva versión disponible: v" + found.LatestVersion + "! Pulsa la flecha verde arriba para actualizar.";
                }
                else
                {
                    upMsg.Foreground = UiHelpers.Hex(UiHelpers.SuccessC);
                    upMsg.Text = "Ya tienes la versión más reciente (v" + UpdateService.CurrentVersion + ").";
                }
                checkUp.IsEnabled = true;
            };
            upBtns.Children.Add(checkUp);
            upBtns.Children.Add(UiHelpers.Btn("Probar actualización", "subtle", delegate { OnUpdateArrowClicked(); }));
            up.Children.Add(upBtns);
            up.Children.Add(upMsg);
            root.Children.Add(Section("\uE896", "Actualizaciones", up));

            // ===== Notificaciones y Sistema =====
            StackPanel sp = new StackPanel();
            sp.Children.Add(Row("Notificaciones cariñosas (cada 2 a 5 horas)", "Activa o desactiva los mensajitos emergentes aleatorios en la esquina de la pantalla.",
                UiHelpers.Toggle(_settings.NotificationsEnabled, delegate(bool v)
                {
                    _settings.NotificationsEnabled = v;
                    StorageService.SaveSettings(_settings);
                })));

            sp.Children.Add(UiHelpers.Label("Mensajes emergentes (uno por línea — puedes editarlos, añadir o quitar):", 11.5, UiHelpers.SubC, FontWeights.Normal));
            string[] currentCare = (_settings.CareMessages != null && _settings.CareMessages.Count > 0)
                ? _settings.CareMessages.ToArray()
                : CareNotifications.Messages;
            TextBox careBox = UiHelpers.Input(string.Join(Environment.NewLine, currentCare));
            careBox.AcceptsReturn = true;
            careBox.TextWrapping = TextWrapping.Wrap;
            careBox.VerticalContentAlignment = VerticalAlignment.Top;
            careBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            careBox.Height = UiHelpers.FS(154);
            careBox.Margin = new Thickness(0, 6, 0, 8);
            sp.Children.Add(careBox);

            TextBlock careMsgStatus = UiHelpers.Label("", 11.5, UiHelpers.SuccessC, FontWeights.Normal);
            careMsgStatus.Margin = new Thickness(0, 0, 0, 10);

            StackPanel careBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            Button saveCareBtn = UiHelpers.Btn("Guardar mensajes", "primary", delegate
            {
                string[] lines = (careBox.Text ?? "").Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                List<string> next = new List<string>();
                foreach (string ln in lines)
                {
                    string trimmed = ln.Trim();
                    if (trimmed.Length > 0) next.Add(trimmed);
                }
                if (next.Count == 0)
                {
                    careMsgStatus.Foreground = UiHelpers.Hex(UiHelpers.DangerC);
                    careMsgStatus.Text = "Escribe al menos un mensaje antes de guardar.";
                    return;
                }
                _settings.CareMessages = next;
                StorageService.SaveSettings(_settings);
                careMsgStatus.Foreground = UiHelpers.Hex(UiHelpers.SuccessC);
                careMsgStatus.Text = "Mensajes guardados ♥ (" + next.Count + " disponibles)";
            });
            saveCareBtn.Margin = new Thickness(0, 0, 8, 0);
            careBtns.Children.Add(saveCareBtn);

            Button resetCareBtn = UiHelpers.Btn("Restaurar predeterminados", "subtle", delegate
            {
                _settings.CareMessages = new List<string>(CareNotifications.Messages);
                careBox.Text = string.Join(Environment.NewLine, CareNotifications.Messages);
                StorageService.SaveSettings(_settings);
                careMsgStatus.Foreground = UiHelpers.Hex(UiHelpers.SuccessC);
                careMsgStatus.Text = "Mensajes predeterminados restaurados ♥";
            });
            careBtns.Children.Add(resetCareBtn);
            sp.Children.Add(careBtns);
            sp.Children.Add(careMsgStatus);

            sp.Children.Add(Row("Abrir al iniciar Windows", "Se abre sola cada vez que el computador se reinicia.",
                UiHelpers.Toggle(StorageService.IsAutoStartRegistered() || _settings.AutoStartEnabled, delegate(bool v)
                {
                    string m;
                    StorageService.SetAutoStart(v, out m);
                    _settings.AutoStartEnabled = v;
                    StorageService.SaveSettings(_settings);
                })));
            StackPanel sb = new StackPanel { Orientation = Orientation.Horizontal };
            Button testToast = UiHelpers.BtnIcon("\uEA8F", "Probar notificación", "primary", delegate { ShowCareNotification(); });
            testToast.Margin = new Thickness(0, 0, 8, 0);
            sb.Children.Add(testToast);

            Button data = UiHelpers.BtnIcon("\uE8B7", "Carpeta de datos", "subtle", delegate { UiHelpers.OpenLocalFolder(StorageService.DataDirectory); });
            data.Margin = new Thickness(0, 0, 8, 0);
            sb.Children.Add(data);
            sb.Children.Add(UiHelpers.Btn("Cerrar la app por completo", "danger", delegate
            {
                _forceExit = true;
                this.Close();
                Application.Current.Shutdown();
            }));
            sp.Children.Add(sb);
            root.Children.Add(Section("\uE713", "Notificaciones y Sistema", sp));

            sv.Content = root;
            return sv;
        }

        private bool TryReadGoogleJson(string filePath, out string clientId, out string clientSecret, out string error)
        {
            clientId = "";
            clientSecret = "";
            error = "";
            try
            {
                string raw = File.ReadAllText(filePath, Encoding.UTF8);
                Dictionary<string, object> root = J.D(new JavaScriptSerializer().DeserializeObject(raw));
                Dictionary<string, object> inner = J.C(root, "installed") ?? J.C(root, "web") ?? root;
                clientId = J.S(inner, "client_id");
                clientSecret = J.S(inner, "client_secret");
                if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
                {
                    error = "Ese archivo JSON no contiene 'client_id' y 'client_secret'. Descarga el JSON de un cliente OAuth tipo Aplicación de escritorio.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "No se pudo leer el archivo JSON: " + ex.Message;
                return false;
            }
        }

        private void ChangeOpacity(double delta)
        {
            _settings.TransparencyOpacity = Math.Round(Math.Max(0.1, Math.Min(0.95, _settings.TransparencyOpacity + delta)), 2);
            StorageService.SaveSettings(_settings);
            RebuildUI();
        }

        private void ChangeFont(double delta)
        {
            _settings.FontScale = Math.Round(Math.Max(0.8, Math.Min(1.5, _settings.FontScale + delta)), 1);
            StorageService.SaveSettings(_settings);
            RebuildUI();
        }
    }
}
