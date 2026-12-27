using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MiAmorApp
{
    public partial class MainWindow
    {
        private List<NoteItItem> _noteItHistory = new List<NoteItItem>();
        private NoteItWidgetWindow _noteItWidget;

        private Canvas _padCanvas;
        private Border _padBorder;
        private TextBox _padTextBox;
        private TextBlock _noteItStatus;
        private StackPanel _noteItFeedPanel;

        private List<NoteItStroke> _draftStrokes = new List<NoteItStroke>();
        private NoteItStroke _currentStroke;
        private Polyline _currentPolyline;
        private bool _isDrawing = false;

        private string _penColor = "#F472B6";
        private double _penSize = 4.0;
        private string _cardBgColor = "#22222A";

        private static readonly string[] PenPalette = new string[]
        {
            "#F472B6", "#C084FC", "#FFFFFF", "#FDE047", "#38BDF8", "#4ADE80", "#F87171", "#2E2136"
        };

        private static readonly string[] CardBgPalette = new string[]
        {
            "#22222A", "#341539", "#FAF6F0", "#3B1D36"
        };

        private FrameworkElement BuildNoteItPage()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // ----- Barra superior: Código de vinculación + enlace para iPhone + widget -----
            Border linkBar = UiHelpers.Tile(new Thickness(16, 12, 16, 12), 16);
            linkBar.Margin = new Thickness(0, 0, 0, 10);

            Grid lg = new Grid();
            lg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            lg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(145) });
            lg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            lg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            lg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            lg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock codeLbl = UiHelpers.Label("Código:", 12.5, UiHelpers.SubC, FontWeights.Medium);
            codeLbl.VerticalAlignment = VerticalAlignment.Center;
            codeLbl.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(codeLbl, 0);
            lg.Children.Add(codeLbl);

            TextBox codeBox = UiHelpers.Input(_settings.NoteItCode);
            codeBox.FontWeight = FontWeights.Bold;
            codeBox.ToolTip = "Usa el mismo código en tu iPhone o PC y en el PC de la otra persona";
            Grid.SetColumn(codeBox, 1);
            lg.Children.Add(codeBox);

            TextBlock nameLbl = UiHelpers.Label("Tu nombre:", 12.5, UiHelpers.SubC, FontWeights.Medium);
            nameLbl.VerticalAlignment = VerticalAlignment.Center;
            nameLbl.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(nameLbl, 3);
            lg.Children.Add(nameLbl);

            TextBox nameBox = UiHelpers.Input(_settings.NoteItSenderName);
            Grid.SetColumn(nameBox, 4);
            lg.Children.Add(nameBox);

            StackPanel linkBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Button saveCodeBtn = UiHelpers.Btn("Vincular", "primary", async delegate
            {
                string norm = NoteItService.NormalizeCode(codeBox.Text);
                if (norm.Length < 4)
                {
                    _noteItStatus.Text = "Usa un código de al menos 4 letras/números (ej: HONEY-4821).";
                    return;
                }
                _settings.NoteItCode = norm;
                _settings.NoteItSenderName = string.IsNullOrWhiteSpace(nameBox.Text) ? "Amor" : nameBox.Text.Trim();
                codeBox.Text = norm;
                StorageService.SaveSettings(_settings);
                _noteItStatus.Text = "Vinculado al código " + norm + ". Buscando notitas…";
                await PollNoteItAsync(true);
            });
            saveCodeBtn.Margin = new Thickness(8, 0, 6, 0);
            linkBtns.Children.Add(saveCodeBtn);

            Button copyIphoneBtn = UiHelpers.BtnIcon("\uE8C8", "Link iPhone", "subtle", delegate
            {
                string url = NoteItService.GetMobileWebUrl(_settings.UpdateRepo, _settings.NoteItCode);
                try { Clipboard.SetText(url); } catch { }
                _noteItStatus.Text = "Enlace copiado para tu iPhone: " + url;
            });
            copyIphoneBtn.ToolTip = "Copia el enlace para abrir NoteIt desde Safari en tu iPhone (ya incluye tu código)";
            copyIphoneBtn.Margin = new Thickness(0, 0, 6, 0);
            linkBtns.Children.Add(copyIphoneBtn);

            Button widgetBtn = UiHelpers.BtnIcon("\uE718", "Widget", "subtle", delegate
            {
                ShowLatestNoteItWidget(true);
            });
            widgetBtn.ToolTip = "Mostrar u ocultar la última notita como widget flotante en el escritorio";
            linkBtns.Children.Add(widgetBtn);

            Grid.SetColumn(linkBtns, 6);
            lg.Children.Add(linkBtns);

            linkBar.Child = lg;
            Grid.SetRow(linkBar, 0);
            root.Children.Add(linkBar);

            // ----- Cuerpo 2 columnas: Lienzo para enviar (izq) + Muro de notitas (der) -----
            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(UiHelpers.FS(375)) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // IZQUIERDA: Dibujar y escribir notita
            Border composer = UiHelpers.Tile(new Thickness(16), 16);
            StackPanel cs = new StackPanel();
            cs.Children.Add(UiHelpers.Label("Mandar una notita o dibujo", 15, UiHelpers.TextC, FontWeights.SemiBold));

            // Paleta de lápiz + fondo
            DockPanel paletteRow = new DockPanel { Margin = new Thickness(0, 10, 0, 8) };
            StackPanel bgDots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            bgDots.Children.Add(UiHelpers.Label("Fondo:", 11, UiHelpers.SubC, FontWeights.Normal));
            foreach (string bgHex in CardBgPalette)
            {
                string bh = bgHex;
                Border dot = new Border
                {
                    Width = 16,
                    Height = 16,
                    CornerRadius = new CornerRadius(4),
                    Background = UiHelpers.Hex(bh),
                    BorderBrush = UiHelpers.Hex(UiHelpers.AccentC),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(5, 0, 0, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = "Cambiar color de la tarjeta"
                };
                dot.MouseLeftButtonUp += delegate
                {
                    _cardBgColor = bh;
                    if (_padBorder != null) _padBorder.Background = UiHelpers.Hex(bh);
                };
                bgDots.Children.Add(dot);
            }
            DockPanel.SetDock(bgDots, Dock.Right);
            paletteRow.Children.Add(bgDots);

            StackPanel penDots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (string hex in PenPalette)
            {
                string ph = hex;
                Border dot = new Border
                {
                    Width = 18,
                    Height = 18,
                    CornerRadius = new CornerRadius(9),
                    Background = UiHelpers.Hex(ph),
                    BorderBrush = UiHelpers.Hex(UiHelpers.SubC),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 0, 5, 0),
                    Cursor = Cursors.Hand
                };
                dot.MouseLeftButtonUp += delegate { _penColor = ph; };
                penDots.Children.Add(dot);
            }
            paletteRow.Children.Add(penDots);
            cs.Children.Add(paletteRow);

            // Lienzo interactivo 320x220
            _cardBgColor = UiHelpers.TileBgHex;
            _padBorder = new Border
            {
                Width = NoteItService.CanvasWidth,
                Height = NoteItService.CanvasHeight,
                CornerRadius = new CornerRadius(14),
                Background = UiHelpers.Hex(_cardBgColor),
                BorderBrush = UiHelpers.HexA(UiHelpers.AccentC, 120),
                BorderThickness = new Thickness(1.2),
                ClipToBounds = true,
                HorizontalAlignment = HorizontalAlignment.Center,
                Cursor = Cursors.Cross
            };
            _padCanvas = new Canvas
            {
                Width = NoteItService.CanvasWidth,
                Height = NoteItService.CanvasHeight,
                Background = Brushes.Transparent
            };
            _padCanvas.MouseLeftButtonDown += OnPadMouseDown;
            _padCanvas.MouseMove += OnPadMouseMove;
            _padCanvas.MouseLeftButtonUp += OnPadMouseUp;
            _padCanvas.MouseLeave += delegate { _isDrawing = false; };
            _padBorder.Child = _padCanvas;
            cs.Children.Add(_padBorder);

            // Controles del lienzo (grosor, deshacer, limpiar)
            StackPanel toolsRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 8) };
            Button thinBtn = UiHelpers.Btn("Fino", "subtle", delegate { _penSize = 2.5; });
            thinBtn.Margin = new Thickness(0, 0, 6, 0);
            toolsRow.Children.Add(thinBtn);
            Button medBtn = UiHelpers.Btn("Medio", "subtle", delegate { _penSize = 4.5; });
            medBtn.Margin = new Thickness(0, 0, 6, 0);
            toolsRow.Children.Add(medBtn);
            Button thickBtn = UiHelpers.Btn("Grueso", "subtle", delegate { _penSize = 7.5; });
            thickBtn.Margin = new Thickness(0, 0, 10, 0);
            toolsRow.Children.Add(thickBtn);
            Button undoBtn = UiHelpers.Btn("Deshacer", "ghost", delegate
            {
                if (_draftStrokes.Count > 0)
                {
                    _draftStrokes.RemoveAt(_draftStrokes.Count - 1);
                    RedrawDraftCanvas();
                }
            });
            undoBtn.Margin = new Thickness(0, 0, 4, 0);
            toolsRow.Children.Add(undoBtn);
            toolsRow.Children.Add(UiHelpers.Btn("Limpiar", "ghost", delegate
            {
                _draftStrokes.Clear();
                RedrawDraftCanvas();
            }));
            cs.Children.Add(toolsRow);

            // Mensaje escrito opcional
            _padTextBox = UiHelpers.Input("");
            _padTextBox.ToolTip = "Escribe una notita bonita (opcional si hiciste un dibujo)";
            _padTextBox.Margin = new Thickness(0, 0, 0, 8);
            cs.Children.Add(_padTextBox);

            Button sendBtn = UiHelpers.BtnIcon("\uE724", "Enviar notita ♥", "primary", null);
            sendBtn.Click += async delegate
            {
                string msg = _padTextBox.Text.Trim();
                if (msg.Length == 0 && _draftStrokes.Count == 0)
                {
                    _noteItStatus.Text = "Dibuja algo o escribe un mensajito primero.";
                    return;
                }
                sendBtn.IsEnabled = false;
                _noteItStatus.Text = "Enviando notita…";
                NoteItItem item = new NoteItItem
                {
                    from = _settings.NoteItSenderName,
                    text = msg,
                    bg = _cardBgColor,
                    ts = DateTime.Now.ToString("dd/MM HH:mm"),
                    s = new List<NoteItStroke>(_draftStrokes)
                };
                string err = await NoteItService.SendNoteItAsync(_settings.NoteItCode, item);
                if (err != null)
                {
                    _noteItStatus.Text = err;
                }
                else
                {
                    AddToNoteItHistory(item, false);
                    _draftStrokes.Clear();
                    RedrawDraftCanvas();
                    _padTextBox.Text = "";
                    _noteItStatus.Text = "¡Notita enviada! Aparecerá en el PC vinculado en segundos.";
                }
                sendBtn.IsEnabled = true;
            };
            cs.Children.Add(sendBtn);

            _noteItStatus = UiHelpers.Label("Código activo: " + _settings.NoteItCode + "  ·  Sincronización en vivo cada 12s", 11.5, UiHelpers.SubC, FontWeights.Normal);
            _noteItStatus.Margin = new Thickness(0, 8, 0, 0);
            cs.Children.Add(_noteItStatus);

            composer.Child = cs;
            Grid.SetColumn(composer, 0);
            body.Children.Add(composer);

            // DERECHA: Muro de notitas recibidas / enviadas
            Border feedTile = UiHelpers.Tile(new Thickness(16), 16);
            DockPanel fd = new DockPanel();
            DockPanel fh = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button refreshFeed = UiHelpers.IconOnly("\uE72C", "Buscar notitas ahora", async delegate { await PollNoteItAsync(true); });
            DockPanel.SetDock(refreshFeed, Dock.Right);
            fh.Children.Add(refreshFeed);
            TextBlock fTitle = UiHelpers.Label("Muro de notitas ♥", 15, UiHelpers.TextC, FontWeights.SemiBold);
            fTitle.VerticalAlignment = VerticalAlignment.Center;
            fh.Children.Add(fTitle);
            DockPanel.SetDock(fh, Dock.Top);
            fd.Children.Add(fh);

            ScrollViewer fs = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _noteItFeedPanel = new StackPanel();
            fs.Content = _noteItFeedPanel;
            fd.Children.Add(fs);
            feedTile.Child = fd;

            Grid.SetColumn(feedTile, 2);
            body.Children.Add(feedTile);

            Grid.SetRow(body, 1);
            root.Children.Add(body);

            RedrawDraftCanvas();
            RenderNoteItFeed();
            return root;
        }

        private void OnPadMouseDown(object sender, MouseButtonEventArgs e)
        {
            _isDrawing = true;
            Point pt = e.GetPosition(_padCanvas);
            _currentStroke = new NoteItStroke { c = _penColor, w = _penSize };
            _currentStroke.p.Add((int)Math.Round(pt.X));
            _currentStroke.p.Add((int)Math.Round(pt.Y));
            _draftStrokes.Add(_currentStroke);

            _currentPolyline = new Polyline
            {
                Stroke = UiHelpers.Hex(_penColor),
                StrokeThickness = _penSize,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            _currentPolyline.Points.Add(pt);
            _padCanvas.Children.Add(_currentPolyline);
        }

        private void OnPadMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDrawing || _currentStroke == null || _currentPolyline == null) return;
            if (e.LeftButton != MouseButtonState.Pressed) { _isDrawing = false; return; }
            Point pt = e.GetPosition(_padCanvas);
            int x = (int)Math.Max(0, Math.Min(NoteItService.CanvasWidth, Math.Round(pt.X)));
            int y = (int)Math.Max(0, Math.Min(NoteItService.CanvasHeight, Math.Round(pt.Y)));
            int cnt = _currentStroke.p.Count;
            if (cnt >= 2 && Math.Abs(x - _currentStroke.p[cnt - 2]) + Math.Abs(y - _currentStroke.p[cnt - 1]) < 3) return;
            _currentStroke.p.Add(x);
            _currentStroke.p.Add(y);
            _currentPolyline.Points.Add(new Point(x, y));
        }

        private void OnPadMouseUp(object sender, MouseButtonEventArgs e)
        {
            _isDrawing = false;
            if (_currentStroke != null && _currentStroke.p.Count == 2)
            {
                RedrawDraftCanvas();
            }
            _currentStroke = null;
            _currentPolyline = null;
        }

        private void RedrawDraftCanvas()
        {
            if (_padCanvas == null) return;
            _padCanvas.Children.Clear();
            NoteItWidgetWindow.RenderStrokesOnCanvas(_padCanvas, _draftStrokes, 1.0, 1.0);
        }

        private void AddToNoteItHistory(NoteItItem item, bool showPopupIfNew)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.id)) return;
            if (_noteItHistory.Any(x => x.id == item.id)) return;

            _noteItHistory.Insert(0, item);
            if (_noteItHistory.Count > 40) _noteItHistory.RemoveRange(40, _noteItHistory.Count - 40);
            NoteItService.SaveHistory(_noteItHistory);

            if (_page == "noteit") RenderNoteItFeed();
            if (showPopupIfNew) ShowNoteItPopup(item);
        }

        private async Task PollNoteItAsync(bool manual)
        {
            if (string.IsNullOrWhiteSpace(_settings.NoteItCode)) return;
            List<NoteItItem> remote = await NoteItService.FetchRemoteNotesAsync(_settings.NoteItCode);
            NoteItItem newestNew = null;
            foreach (NoteItItem item in remote)
            {
                if (!_noteItHistory.Any(x => x.id == item.id))
                {
                    _noteItHistory.Insert(0, item);
                    newestNew = item;
                }
            }

            if (newestNew != null)
            {
                if (_noteItHistory.Count > 40) _noteItHistory.RemoveRange(40, _noteItHistory.Count - 40);
                NoteItService.SaveHistory(_noteItHistory);
                if (_page == "noteit") RenderNoteItFeed();
                // Si el widget flotante ya está visible en pantalla, actualízalo también
                if (_noteItWidget != null && _noteItWidget.IsVisible)
                {
                    _noteItWidget.UpdateContent(newestNew);
                }
                // Mostrar la notificación emergente "Tienes una nueva nota!! <3" con la mini imagen del NoteIt
                ShowNoteItToast(newestNew);
            }
            else if (manual && _noteItStatus != null)
            {
                _noteItStatus.Text = "Al día (" + _noteItHistory.Count + " notita(s) en el muro).";
            }
        }

        private void ShowNoteItToast(NoteItItem item)
        {
            if (item == null) return;
            this.Dispatcher.Invoke(new Action(delegate
            {
                NoteItToastWindow toast = new NoteItToastWindow(
                    item,
                    delegate
                    {
                        ShowAndActivate();
                        ShowPage("noteit");
                    },
                    delegate
                    {
                        ShowNoteItPopup(item);
                    });
                toast.Show();
            }));
        }

        private void ShowNoteItPopup(NoteItItem item)
        {
            if (item == null) return;
            this.Dispatcher.Invoke(new Action(delegate
            {
                if (_noteItWidget == null || !_noteItWidget.IsLoaded)
                {
                    _noteItWidget = new NoteItWidgetWindow(item, delegate
                    {
                        ShowAndActivate();
                        ShowPage("noteit");
                    });
                    _noteItWidget.Show();
                }
                else
                {
                    _noteItWidget.UpdateContent(item);
                    _noteItWidget.Show();
                }
            }));
        }

        private void ShowLatestNoteItWidget(bool toggleIfVisible)
        {
            if (_noteItWidget != null && _noteItWidget.IsVisible && toggleIfVisible)
            {
                _noteItWidget.Hide();
                return;
            }
            NoteItItem latest = _noteItHistory.FirstOrDefault();
            if (latest == null)
            {
                if (_noteItStatus != null) _noteItStatus.Text = "Envía o recibe una notita primero para mostrarla en el widget.";
                return;
            }
            ShowNoteItPopup(latest);
        }

        private void RenderNoteItFeed()
        {
            if (_noteItFeedPanel == null) return;
            _noteItFeedPanel.Children.Clear();

            if (_noteItHistory.Count == 0)
            {
                _noteItFeedPanel.Children.Add(UiHelpers.Label(
                    "Todavía no hay notitas aquí.\n\n1. Comparte tu código (" + _settings.NoteItCode + ") con la otra persona o abre el Link iPhone en Safari.\n2. Dibuja o escribe algo lindo y pulsa Enviar ♥.",
                    12.5, UiHelpers.SubC, FontWeights.Normal));
                return;
            }

            foreach (NoteItItem item in _noteItHistory)
            {
                NoteItItem cap = item;
                string bgHex = string.IsNullOrWhiteSpace(item.bg) ? UiHelpers.TileBgHex : item.bg;
                bool lightBg = NoteItWidgetWindow.IsLightColor(bgHex);

                Border card = new Border
                {
                    Background = UiHelpers.Hex(bgHex),
                    BorderBrush = UiHelpers.HexA(UiHelpers.AccentC, 110),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                StackPanel sp = new StackPanel();
                DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
                StackPanel acts = new StackPanel { Orientation = Orientation.Horizontal };
                Button pinW = UiHelpers.IconOnly("\uE718", "Fijar en el widget del escritorio", delegate { ShowNoteItPopup(cap); });
                pinW.Foreground = UiHelpers.Hex(lightBg ? "#5B3E7A" : "#D8B4FE");
                acts.Children.Add(pinW);
                Button del = UiHelpers.IconOnly("\uE74D", "Borrar del muro", delegate
                {
                    _noteItHistory.Remove(cap);
                    NoteItService.SaveHistory(_noteItHistory);
                    RenderNoteItFeed();
                });
                del.Foreground = UiHelpers.Hex(lightBg ? "#766485" : "#A69FB5");
                acts.Children.Add(del);
                DockPanel.SetDock(acts, Dock.Right);
                head.Children.Add(acts);

                TextBlock who = UiHelpers.Label("\u2665 " + (string.IsNullOrWhiteSpace(item.from) ? "Amor" : item.from) + "  ·  " + item.ts, 11.5, lightBg ? "#5B3E7A" : "#E9D5FF", FontWeights.SemiBold);
                who.VerticalAlignment = VerticalAlignment.Center;
                head.Children.Add(who);
                sp.Children.Add(head);

                if (item.s != null && item.s.Count > 0)
                {
                    Border cw = new Border
                    {
                        Width = 256,
                        Height = 176,
                        CornerRadius = new CornerRadius(10),
                        Background = UiHelpers.HexA(lightBg ? "#000000" : "#FFFFFF", 12),
                        ClipToBounds = true,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Margin = new Thickness(0, 0, 0, 6)
                    };
                    Canvas c = new Canvas { Width = 256, Height = 176 };
                    NoteItWidgetWindow.RenderStrokesOnCanvas(c, item.s, 256.0 / NoteItService.CanvasWidth, 176.0 / NoteItService.CanvasHeight);
                    cw.Child = c;
                    sp.Children.Add(cw);
                }

                if (!string.IsNullOrWhiteSpace(item.text))
                {
                    sp.Children.Add(UiHelpers.Label(item.text, 13.5, lightBg ? "#2E2136" : "#FFFFFF", FontWeights.Medium));
                }

                card.Child = sp;
                _noteItFeedPanel.Children.Add(card);
            }
        }
    }
}
