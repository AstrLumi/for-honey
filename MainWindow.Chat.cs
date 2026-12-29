using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MiAmorApp
{
    public partial class MainWindow
    {
        private StackPanel _chatMsgs;
        private ScrollViewer _chatScroll;
        private TextBox _chatInput;
        private Button _chatSend;
        private StackPanel _memPanel;
        private bool _chatBusy = false;

        private bool AiReady()
        {
            string p = (_settings.AiProvider ?? "local").ToLowerInvariant();
            bool hasKey = AiChatService.CleanApiKey(_settings.AiApiKey).Length >= 8;
            return ((p == "gemini" || p == "openai") && hasKey) || p == "ollama";
        }

        private FrameworkElement BuildChatPage()
        {
            EnsureActiveChat();

            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(UiHelpers.FS(270)) });

            // ----- Conversacion -----
            Border chat = UiHelpers.Tile(new Thickness(16), 16);
            DockPanel cd = new DockPanel();

            // Barra de chats activos
            DockPanel chatBar = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button newChatQuick = UiHelpers.BtnIcon("\uE710", "Nuevo chat", "subtle", delegate
            {
                CreateNewChatSession(null);
                ShowPage("chat");
            });
            DockPanel.SetDock(newChatQuick, Dock.Right);
            chatBar.Children.Add(newChatQuick);

            string[] ids = _chatSessions.Select(s => s.Id).ToArray();
            string[] names = _chatSessions.Select(s => string.IsNullOrWhiteSpace(s.Title) ? "Chat" : s.Title).ToArray();
            FrameworkElement sessionChips = UiHelpers.Chips(ids, names, _activeChat.Id, delegate(string selectedId)
            {
                ChatSession found = _chatSessions.FirstOrDefault(s => s.Id == selectedId);
                if (found != null)
                {
                    _activeChat = found;
                    RenderChat();
                }
            });
            chatBar.Children.Add(sessionChips);
            DockPanel.SetDock(chatBar, Dock.Top);
            cd.Children.Add(chatBar);

            if (!AiReady()) cd.Children.Add(BuildAiBanner());

            Grid inputRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _chatInput = UiHelpers.Input("");
            _chatInput.VerticalContentAlignment = VerticalAlignment.Center;
            _chatInput.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; SendChat(); }
            };
            Grid.SetColumn(_chatInput, 0);
            inputRow.Children.Add(_chatInput);
            _chatSend = UiHelpers.BtnIcon("\uE724", "Enviar", "primary", delegate { SendChat(); });
            Grid.SetColumn(_chatSend, 2);
            inputRow.Children.Add(_chatSend);
            DockPanel.SetDock(inputRow, Dock.Bottom);
            cd.Children.Add(inputRow);

            _chatScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _chatMsgs = new StackPanel();
            _chatScroll.Content = _chatMsgs;
            cd.Children.Add(_chatScroll);

            chat.Child = cd;
            Grid.SetColumn(chat, 0);
            root.Children.Add(chat);

            // ----- Memoria -----
            Border mem = UiHelpers.Tile(new Thickness(14), 16);
            DockPanel md = new DockPanel();
            StackPanel mh = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            StackPanel mt = new StackPanel { Orientation = Orientation.Horizontal };
            mt.Children.Add(UiHelpers.Icon("\uE946", 14, UiHelpers.AccentC));
            TextBlock mtl = UiHelpers.Label("Datos importantes", 14, UiHelpers.TextC, FontWeights.SemiBold);
            mtl.Margin = new Thickness(8, 0, 0, 0);
            mt.Children.Add(mtl);
            mh.Children.Add(mt);
            mh.Children.Add(UiHelpers.Label("Se guardan solos mientras conversas.", 11, UiHelpers.SubC, FontWeights.Normal));
            DockPanel.SetDock(mh, Dock.Top);
            md.Children.Add(mh);

            Grid add = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            add.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            add.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            add.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBox addBox = UiHelpers.Input("");
            addBox.ToolTip = "Añadir un dato a mano";
            Grid.SetColumn(addBox, 0);
            add.Children.Add(addBox);
            Button addBtn = UiHelpers.IconOnly("\uE710", "Añadir", delegate
            {
                string t = addBox.Text.Trim();
                if (t.Length == 0) return;
                _memories.Add(new MemoryFact { Category = "Importante", Content = t });
                StorageService.SaveMemories(_memories);
                addBox.Text = "";
                RenderMemories();
            });
            Grid.SetColumn(addBtn, 2);
            add.Children.Add(addBtn);
            DockPanel.SetDock(add, Dock.Bottom);
            md.Children.Add(add);

            ScrollViewer ms = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _memPanel = new StackPanel();
            ms.Content = _memPanel;
            md.Children.Add(ms);

            mem.Child = md;
            Grid.SetColumn(mem, 2);
            root.Children.Add(mem);

            RenderChat();
            RenderMemories();
            return root;
        }

        private FrameworkElement BuildAiBanner()
        {
            Border b = UiHelpers.Surface(new Thickness(14), 12);
            b.Margin = new Thickness(0, 0, 0, 12);
            b.BorderBrush = UiHelpers.HexA(UiHelpers.AccentC, 120);
            b.BorderThickness = new Thickness(1);
            StackPanel sp = new StackPanel();
            sp.Children.Add(UiHelpers.Label("Conectar IA completa (opcional — el chatbot ya sabe de LoL, Minecraft y Calendario)", 13.5, UiHelpers.TextC, FontWeights.SemiBold));
            TextBlock t = UiHelpers.Label("Pega tu API key gratuita de Google AI Studio (empieza con AIza...) para conversar sobre cualquier tema.", 12, UiHelpers.SubC, FontWeights.Normal);
            t.Margin = new Thickness(0, 2, 0, 10);
            sp.Children.Add(t);

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            PasswordBox key = UiHelpers.SecretInput(_settings.AiApiKey);
            key.ToolTip = "Pega tu API key de Gemini (AIza...) — se guarda cifrada con DPAPI";
            Grid.SetColumn(key, 0);
            row.Children.Add(key);
            Button get = UiHelpers.BtnIcon("\uE8A7", "Obtener key", "subtle", delegate { UiHelpers.OpenUrl("https://aistudio.google.com/apikey"); });
            Grid.SetColumn(get, 2);
            row.Children.Add(get);

            TextBlock status = UiHelpers.Label("", 11.5, UiHelpers.DangerC, FontWeights.Normal);
            status.Margin = new Thickness(0, 6, 0, 0);

            Button save = UiHelpers.Btn("Guardar", "primary", delegate
            {
                string clean = AiChatService.CleanApiKey(key.Password);
                if (clean.Length < 8)
                {
                    status.Text = "Pega una API key válida (por ejemplo AIzaSy...).";
                    return;
                }
                _settings.AiProvider = "gemini";
                _settings.AiApiKey = clean;
                _settings.AiModel = "gemini-2.5-flash";
                StorageService.SaveSettings(_settings);
                ShowPage("chat");
            });
            Grid.SetColumn(save, 4);
            row.Children.Add(save);
            sp.Children.Add(row);
            sp.Children.Add(status);
            b.Child = sp;
            DockPanel.SetDock(b, Dock.Top);
            return b;
        }

        private async void SendChat()
        {
            string text = _chatInput.Text.Trim();
            if (text.Length == 0 || _chatBusy) return;
            _chatBusy = true;
            _chatInput.Text = "";
            _chatSend.IsEnabled = false;

            ChatSession active = EnsureActiveChat();
            active.Messages.Add(new ChatMessage { Role = "user", Content = text });
            active.UpdatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            StorageService.SaveChatSessions(_chatSessions);
            RenderChat();
            AddBubble("Pensando…", false, null, true);
            _chatScroll.ScrollToEnd();

            AiReplyResult res = await AiChatService.SendMessageAsync(text, _settings, active.Messages, _memories, GetAllCombinedEvents(), _notes, _lolData);

            List<string> notices = new List<string>();
            if (res.NewMemories != null && res.NewMemories.Count > 0)
            {
                List<string> saved = new List<string>();
                foreach (MemoryFact f in res.NewMemories)
                {
                    _memories.Add(f);
                    saved.Add(f.Content);
                }
                StorageService.SaveMemories(_memories);
                RenderMemories();
                notices.Add("Guardado en memoria: " + string.Join(" | ", saved.ToArray()));
            }

            if (res.CalendarActions != null && res.CalendarActions.Count > 0)
            {
                foreach (CalendarAction act in res.CalendarActions)
                {
                    if (res.UsedExternalAi)
                    {
                        string summary = DescribeCalendarAction(act);
                        MessageBoxResult confirm = MessageBox.Show(
                            this,
                            "El asistente IA quiere modificar tu calendario:\n\n" + summary + "\n\n¿Deseas autorizar este cambio?",
                            "Confirmar acción en Calendario — For honey",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);
                        if (confirm != MessageBoxResult.Yes)
                        {
                            notices.Add("Acción de calendario cancelada por ti.");
                            continue;
                        }
                    }
                    string calNote = await ExecuteCalendarActionFromChatAsync(act);
                    if (!string.IsNullOrEmpty(calNote)) notices.Add(calNote);
                }
            }

            string finalNotice = notices.Count > 0 ? string.Join("\n", notices.ToArray()) : null;
            active.Messages.Add(new ChatMessage { Role = "assistant", Content = res.ReplyText, SavedMemoryNotice = finalNotice });
            active.UpdatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            StorageService.SaveChatSessions(_chatSessions);
            RenderChat();
            if (this.WindowState == WindowState.Minimized || !this.IsVisible)
            {
                NotifyPet(_settings.PetBubbleAiReply, "chat");
            }
            _chatBusy = false;
            _chatSend.IsEnabled = true;
            _chatInput.Focus();
        }

        private async Task<string> ExecuteCalendarActionFromChatAsync(CalendarAction act)
        {
            try
            {
                if (act.Action == "add")
                {
                    DateTime day;
                    if (!DateTime.TryParseExact(act.DateIso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
                    {
                        day = DateTime.Today;
                    }
                    bool allDay = string.IsNullOrWhiteSpace(act.StartTime);
                    DateTime start = day.Date;
                    DateTime end = day.Date.AddDays(1);
                    if (!allDay)
                    {
                        TimeSpan ts;
                        if (TimeSpan.TryParse(act.StartTime, out ts)) start = day.Date.Add(ts);
                        TimeSpan te;
                        if (!string.IsNullOrWhiteSpace(act.EndTime) && TimeSpan.TryParse(act.EndTime, out te)) end = day.Date.Add(te);
                        else end = start.AddHours(1);
                        if (end <= start) end = start.AddHours(1);
                    }

                    CalendarEvent ev = new CalendarEvent
                    {
                        Title = string.IsNullOrWhiteSpace(act.Title) ? "Evento nuevo" : act.Title,
                        Description = act.Description ?? "",
                        AllDay = allDay,
                        StartIso = start.ToString("o"),
                        EndIso = end.ToString("o")
                    };

                    if (GoogleService.IsSignedIn(_settings))
                    {
                        CalendarEvent created = await GoogleService.InsertEventAsync(_settings, ev);
                        if (created != null) _googleEvents.Add(created);
                        return "Calendario (Google): creado \"" + ev.Title + "\"";
                    }
                    else
                    {
                        ev.SourceName = "Local";
                        ev.ColorHex = "#F472B6";
                        ev.IsLocal = true;
                        _localEvents.Add(ev);
                        StorageService.SaveLocalEvents(_localEvents);
                        return "Calendario: creado \"" + ev.Title + "\"";
                    }
                }
                else if (act.Action == "edit")
                {
                    CalendarEvent target = FindEventByTitle(act.TargetTitle);
                    if (target == null) return "No encontré el evento \"" + act.TargetTitle + "\" para editarlo.";

                    if (!string.IsNullOrWhiteSpace(act.Title)) target.Title = act.Title;
                    if (!string.IsNullOrWhiteSpace(act.Description)) target.Description = act.Description;

                    DateTime baseDay = target.GetStartDateTime().Date;
                    DateTime parsedDay;
                    if (!string.IsNullOrWhiteSpace(act.DateIso) && DateTime.TryParseExact(act.DateIso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDay))
                    {
                        baseDay = parsedDay.Date;
                    }
                    TimeSpan ts;
                    if (!string.IsNullOrWhiteSpace(act.StartTime) && TimeSpan.TryParse(act.StartTime, out ts))
                    {
                        target.AllDay = false;
                        DateTime newStart = baseDay.Add(ts);
                        target.StartIso = newStart.ToString("o");
                        TimeSpan te;
                        if (!string.IsNullOrWhiteSpace(act.EndTime) && TimeSpan.TryParse(act.EndTime, out te)) target.EndIso = baseDay.Add(te).ToString("o");
                        else target.EndIso = newStart.AddHours(1).ToString("o");
                    }
                    else
                    {
                        DateTime oldStart = target.GetStartDateTime();
                        DateTime newStart = target.AllDay ? baseDay : baseDay.Add(oldStart.TimeOfDay);
                        target.StartIso = newStart.ToString("o");
                        target.EndIso = (target.AllDay ? baseDay.AddDays(1) : newStart.AddHours(1)).ToString("o");
                    }

                    if (!string.IsNullOrEmpty(target.GoogleId) && GoogleService.IsSignedIn(_settings))
                    {
                        await GoogleService.UpdateEventAsync(_settings, target);
                        return "Calendario (Google): actualizado \"" + target.Title + "\"";
                    }
                    else
                    {
                        StorageService.SaveLocalEvents(_localEvents);
                        return "Calendario: actualizado \"" + target.Title + "\"";
                    }
                }
                else if (act.Action == "delete")
                {
                    CalendarEvent target = FindEventByTitle(act.TargetTitle);
                    if (target == null) return "No encontré el evento \"" + act.TargetTitle + "\" para eliminarlo.";
                    if (!string.IsNullOrEmpty(target.GoogleId) && GoogleService.IsSignedIn(_settings))
                    {
                        await GoogleService.DeleteEventAsync(_settings, target);
                        _googleEvents.Remove(target);
                        return "Calendario (Google): eliminado \"" + target.Title + "\"";
                    }
                    else
                    {
                        _localEvents.Remove(target);
                        StorageService.SaveLocalEvents(_localEvents);
                        return "Calendario: eliminado \"" + target.Title + "\"";
                    }
                }
            }
            catch (Exception ex)
            {
                return "No se pudo actualizar el calendario: " + ex.Message;
            }
            return null;
        }

        private string DescribeCalendarAction(CalendarAction act)
        {
            if (act == null) return "";
            if (act.Action == "add")
                return "CREAR evento: \"" + act.Title + "\"\nFecha: " + act.DateIso + (string.IsNullOrWhiteSpace(act.StartTime) ? " (todo el día)" : " a las " + act.StartTime);
            if (act.Action == "edit")
                return "EDITAR evento: \"" + act.TargetTitle + "\" → \"" + act.Title + "\"\nNueva fecha: " + act.DateIso + " " + act.StartTime;
            if (act.Action == "delete")
                return "ELIMINAR evento: \"" + act.TargetTitle + "\"";
            return act.Action;
        }

        private CalendarEvent FindEventByTitle(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;
            string q = query.Trim().ToLowerInvariant();
            if (q.Length < 3) return null;
            List<CalendarEvent> editable = new List<CalendarEvent>();
            editable.AddRange(_googleEvents);
            editable.AddRange(_localEvents);
            CalendarEvent exact = editable.FirstOrDefault(e => (e.Title ?? "").Trim().ToLowerInvariant() == q);
            if (exact != null) return exact;
            return editable.FirstOrDefault(e => (e.Title ?? "").Trim().ToLowerInvariant().StartsWith(q));
        }

        private void AddBubble(string content, bool isUser, string notice, bool dim)
        {
            Border bubble = new Border();
            bubble.CornerRadius = new CornerRadius(14);
            bubble.Padding = new Thickness(13, 9, 13, 9);
            bubble.Margin = isUser ? new Thickness(60, 3, 2, 6) : new Thickness(2, 3, 60, 6);
            bubble.HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            bubble.Background = isUser ? (Brush)UiHelpers.Hex(UiHelpers.UserBubbleHex) : UiHelpers.AssistantBubbleBrush();
            if (!isUser && UiHelpers.IsLight())
            {
                bubble.BorderBrush = UiHelpers.HexA("#C4B5FD", 90);
                bubble.BorderThickness = new Thickness(1);
            }

            StackPanel sp = new StackPanel();
            TextBlock body = new TextBlock();
            body.Text = content;
            body.TextWrapping = TextWrapping.Wrap;
            body.FontSize = UiHelpers.FS(13);
            body.Foreground = isUser ? Brushes.White : UiHelpers.Hex(dim ? UiHelpers.SubC : UiHelpers.TextC);
            sp.Children.Add(body);
            if (!string.IsNullOrWhiteSpace(notice))
            {
                TextBlock n = UiHelpers.Label(notice, 11, UiHelpers.SuccessC, FontWeights.Medium);
                n.Margin = new Thickness(0, 6, 0, 0);
                sp.Children.Add(n);
            }
            bubble.Child = sp;
            _chatMsgs.Children.Add(bubble);
        }

        private void RenderChat()
        {
            if (_chatMsgs == null) return;
            _chatMsgs.Children.Clear();
            ChatSession active = EnsureActiveChat();
            foreach (ChatMessage m in active.Messages)
            {
                AddBubble(m.Content, m.Role == "user", m.SavedMemoryNotice, false);
            }
            _chatScroll.ScrollToEnd();
        }

        private void RenderMemories()
        {
            if (_memPanel == null) return;
            _memPanel.Children.Clear();
            if (_memories.Count == 0)
            {
                _memPanel.Children.Add(UiHelpers.Label("Aún no hay datos. Prueba: \"Recuerda que mi cumpleaños es el 14 de febrero\" o \"Mi main es Ahri\".", 12, UiHelpers.SubC, FontWeights.Normal));
                return;
            }
            for (int i = _memories.Count - 1; i >= 0; i--)
            {
                MemoryFact mem = _memories[i];
                Border item = UiHelpers.Surface(new Thickness(10, 8, 4, 8), 10);
                item.Margin = new Thickness(0, 0, 0, 6);
                DockPanel dp = new DockPanel();
                Button del = UiHelpers.IconOnly("\uE711", "Quitar", delegate
                {
                    _memories.Remove(mem);
                    StorageService.SaveMemories(_memories);
                    RenderMemories();
                });
                del.VerticalAlignment = VerticalAlignment.Top;
                DockPanel.SetDock(del, Dock.Right);
                dp.Children.Add(del);
                StackPanel sp = new StackPanel();
                sp.Children.Add(UiHelpers.Label(mem.Category.ToUpperInvariant() + "  ·  " + mem.SavedAt, 10, UiHelpers.AccentC, FontWeights.SemiBold));
                sp.Children.Add(UiHelpers.Label(mem.Content, 12, UiHelpers.TextC, FontWeights.Normal));
                dp.Children.Add(sp);
                item.Child = dp;
                _memPanel.Children.Add(item);
            }
        }
    }
}
