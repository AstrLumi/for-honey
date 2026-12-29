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
        private StackPanel _drawSection;
        private Border _textOnlyCard;
        private TextBox _padTextBox;
        private TextBlock _noteItStatus;
        private StackPanel _noteItFeedPanel;
        private Button _penModeBtn;
        private Button _eraserModeBtn;

        private List<NoteItStroke> _draftStrokes = new List<NoteItStroke>();
        private NoteItStroke _currentStroke;
        private Polyline _currentPolyline;
        private bool _isDrawing = false;

        private string _noteItMode = "draw"; // "draw" (dibujar + texto) o "text" (solo escribir)
        private bool _isEraserActive = false;
        private string _penColor = "#F472B6";
        private double _penSize = 4.5;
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
                if (norm.Length < 10)
                {
                    _noteItStatus.Text = "Por seguridad E2EE usa un código de al menos 10 caracteres (o pulsa el dado para generar uno seguro).";
                    return;
                }
                _settings.NoteItCode = norm;
                _settings.NoteItSenderName = string.IsNullOrWhiteSpace(nameBox.Text) ? "Amor" : nameBox.Text.Trim();
                codeBox.Text = norm;
                StorageService.SaveSettings(_settings);
                _noteItStatus.Text = "Vinculado con cifrado E2EE (AES-256 + HMAC). Buscando notitas…";
                await PollNoteItAsync(true);
            });
            saveCodeBtn.Margin = new Thickness(8, 0, 6, 0);
            linkBtns.Children.Add(saveCodeBtn);

            Button genCodeBtn = UiHelpers.IconOnly("\uE777", "Generar nuevo código criptográfico seguro", delegate
            {
                string fresh = NoteItService.GenerateSecureCode();
                codeBox.Text = fresh;
                _settings.NoteItCode = fresh;
                StorageService.SaveSettings(_settings);
                _noteItStatus.Text = "Nuevo código seguro E2EE generado. Compártelo con 'Link iPhone'.";
            });
            genCodeBtn.Margin = new Thickness(0, 0, 4, 0);
            linkBtns.Children.Add(genCodeBtn);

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

            // ----- Cuerpo 2 columnas: Compositor (izq) + Muro (der) -----
            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(UiHelpers.FS(390)) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // IZQUIERDA: Compositor (Escribir o Dibujar + Goma)
            Border composer = UiHelpers.Tile(new Thickness(16), 16);
            ScrollViewer compScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel cs = new StackPanel();

            DockPanel topMode = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            // Selector de fondo de tarjeta siempre visible
            StackPanel bgDots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            bgDots.Children.Add(UiHelpers.Label("Fondo:", 11, UiHelpers.SubC, FontWeights.Normal));
            foreach (string bgHex in CardBgPalette)
            {
                string bh = bgHex;
                Border dot = new Border
                {
                    Width = 17,
                    Height = 17,
                    CornerRadius = new CornerRadius(5),
                    Background = UiHelpers.Hex(bh),
                    BorderBrush = UiHelpers.Hex(UiHelpers.AccentC),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(5, 0, 0, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = "Cambiar color de fondo de la notita"
                };
                dot.MouseLeftButtonUp += delegate
                {
                    _cardBgColor = bh;
                    ApplyComposerCardBg();
                };
                bgDots.Children.Add(dot);
            }
            DockPanel.SetDock(bgDots, Dock.Right);
            topMode.Children.Add(bgDots);

            // Chips de modo: Dibujar / Escribir
            FrameworkElement modeChips = UiHelpers.Chips(
                new string[] { "draw", "text" },
                new string[] { "Dibujar", "Solo escribir" },
                _noteItMode,
                delegate(string m)
                {
                    _noteItMode = m;
                    UpdateNoteItComposerMode();
                });
            topMode.Children.Add(modeChips);
            cs.Children.Add(topMode);

            _cardBgColor = UiHelpers.TileBgHex;

            // --- SECCIÓN DE DIBUJO (Lápiz, Goma de borrar, Colores, Lienzo) ---
            _drawSection = new StackPanel();

            // Paleta de lápiz + botones Lápiz / Goma de borrar
            DockPanel penBar = new DockPanel { Margin = new Thickness(0, 2, 0, 8) };
            StackPanel toolToggle = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _penModeBtn = UiHelpers.BtnIcon("\uE70F", "Lápiz", "subtle", delegate
            {
                _isEraserActive = false;
                UpdatePenEraserStyle();
            });
            _penModeBtn.Padding = new Thickness(9, 4, 9, 4);
            _penModeBtn.Margin = new Thickness(0, 0, 5, 0);
            toolToggle.Children.Add(_penModeBtn);

            _eraserModeBtn = UiHelpers.BtnIcon("\uE75C", "Goma", "subtle", delegate
            {
                _isEraserActive = true;
                UpdatePenEraserStyle();
            });
            _eraserModeBtn.Padding = new Thickness(9, 4, 9, 4);
            _eraserModeBtn.ToolTip = "Goma de borrar para borrar trazos del dibujo";
            toolToggle.Children.Add(_eraserModeBtn);
            DockPanel.SetDock(toolToggle, Dock.Right);
            penBar.Children.Add(toolToggle);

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
                dot.MouseLeftButtonUp += delegate
                {
                    _penColor = ph;
                    _isEraserActive = false;
                    UpdatePenEraserStyle();
                };
                penDots.Children.Add(dot);
            }
            penBar.Children.Add(penDots);
            _drawSection.Children.Add(penBar);

            // Lienzo interactivo 320x220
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
            _drawSection.Children.Add(_padBorder);

            // Controles de grosor + deshacer + limpiar
            StackPanel toolsRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 10) };
            Button thinBtn = UiHelpers.Btn("Fino", "subtle", delegate { _penSize = 2.5; });
            thinBtn.Margin = new Thickness(0, 0, 6, 0);
            toolsRow.Children.Add(thinBtn);
            Button medBtn = UiHelpers.Btn("Medio", "subtle", delegate { _penSize = 4.5; });
            medBtn.Margin = new Thickness(0, 0, 6, 0);
            toolsRow.Children.Add(medBtn);
            Button thickBtn = UiHelpers.Btn("Grueso", "subtle", delegate { _penSize = 8.0; });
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
            _drawSection.Children.Add(toolsRow);
            cs.Children.Add(_drawSection);

            // --- SECCIÓN ESCRITA (visible siempre, y se agranda estilo tarjeta en modo "Solo escribir") ---
            TextBlock writeLbl = UiHelpers.Label("Escribe tu notita:", 12, UiHelpers.SubC, FontWeights.Medium);
            writeLbl.Margin = new Thickness(0, 0, 0, 5);
            cs.Children.Add(writeLbl);

            _textOnlyCard = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 0, 10)
            };
            _padTextBox = UiHelpers.Input("");
            _padTextBox.AcceptsReturn = true;
            _padTextBox.TextWrapping = TextWrapping.Wrap;
            _padTextBox.VerticalContentAlignment = VerticalAlignment.Top;
            _padTextBox.ToolTip = "Escribe aquí una notita bonita";
            _textOnlyCard.Child = _padTextBox;
            cs.Children.Add(_textOnlyCard);

            Button sendBtn = UiHelpers.BtnIcon("\uE724", "Enviar notita ♥", "primary", null);
            sendBtn.Click += async delegate
            {
                string msg = _padTextBox.Text.Trim();
                bool includeDrawing = (_noteItMode == "draw") && _draftStrokes.Count > 0;
                if (msg.Length == 0 && !includeDrawing)
                {
                    _noteItStatus.Text = _noteItMode == "text"
                        ? "Escribe una notita primero."
                        : "Dibuja algo o escribe un mensajito primero.";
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
                    s = includeDrawing ? new List<NoteItStroke>(_draftStrokes) : new List<NoteItStroke>()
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
                    _noteItStatus.Text = "¡Notita enviada! Le aparecerá el aviso en su PC en segundos.";
                }
                sendBtn.IsEnabled = true;
            };
            cs.Children.Add(sendBtn);

            _noteItStatus = UiHelpers.Label("Cifrado E2EE activo (AES-256 + HMAC)  ·  Sincronización cada 12s", 11.5, UiHelpers.SubC, FontWeights.Normal);
            _noteItStatus.Margin = new Thickness(0, 8, 0, 0);
            cs.Children.Add(_noteItStatus);

            compScroll.Content = cs;
            composer.Child = compScroll;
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

            UpdatePenEraserStyle();
            UpdateNoteItComposerMode();
            RedrawDraftCanvas();
            RenderNoteItFeed();
            return root;
        }

        private void ApplyComposerCardBg()
        {
            if (_padBorder != null) _padBorder.Background = UiHelpers.Hex(_cardBgColor);
            if (_noteItMode == "text" && _padTextBox != null)
            {
                bool lightBg = NoteItWidgetWindow.IsLightColor(_cardBgColor);
                _padTextBox.Background = UiHelpers.Hex(_cardBgColor);
                _padTextBox.Foreground = UiHelpers.Hex(lightBg ? "#2E2136" : "#FFFFFF");
            }
            RedrawDraftCanvas();
        }

        private void UpdateNoteItComposerMode()
        {
            if (_drawSection == null || _padTextBox == null) return;
            bool textOnly = (_noteItMode == "text");
            _drawSection.Visibility = textOnly ? Visibility.Collapsed : Visibility.Visible;

            if (textOnly)
            {
                _padTextBox.MinHeight = 200;
                _padTextBox.FontSize = UiHelpers.FS(16);
                ApplyComposerCardBg();
                _padTextBox.Focus();
            }
            else
            {
                _padTextBox.MinHeight = 52;
                _padTextBox.FontSize = UiHelpers.FS(13);
                _padTextBox.ClearValue(Control.BackgroundProperty);
                _padTextBox.ClearValue(Control.ForegroundProperty);
            }
        }

        private void UpdatePenEraserStyle()
        {
            if (_penModeBtn == null || _eraserModeBtn == null) return;
            _penModeBtn.Background = !_isEraserActive ? UiHelpers.ActiveNavBrush() : UiHelpers.SurfaceBrush();
            _penModeBtn.BorderBrush = !_isEraserActive ? UiHelpers.Hex(UiHelpers.AccentC) : UiHelpers.BorderBrushSubtle();
            _eraserModeBtn.Background = _isEraserActive ? UiHelpers.ActiveNavBrush() : UiHelpers.SurfaceBrush();
            _eraserModeBtn.BorderBrush = _isEraserActive ? UiHelpers.Hex("#F472B6") : UiHelpers.BorderBrushSubtle();
        }

        private void OnPadMouseDown(object sender, MouseButtonEventArgs e)
        {
            _isDrawing = true;
            Point pt = e.GetPosition(_padCanvas);
            string strokeCol = _isEraserActive ? "ERASE" : _penColor;
            double strokeWidth = _isEraserActive ? Math.Max(14.0, _penSize * 2.8) : _penSize;

            _currentStroke = new NoteItStroke { c = strokeCol, w = strokeWidth };
            _currentStroke.p.Add((int)Math.Round(pt.X));
            _currentStroke.p.Add((int)Math.Round(pt.Y));
            _draftStrokes.Add(_currentStroke);

            _currentPolyline = new Polyline
            {
                Stroke = UiHelpers.Hex(_isEraserActive ? _cardBgColor : _penColor),
                StrokeThickness = strokeWidth,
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
            NoteItWidgetWindow.RenderStrokesOnCanvas(_padCanvas, _draftStrokes, 1.0, 1.0, _cardBgColor);
        }

        private void AddToNoteItHistory(NoteItItem item, bool showPopupIfNew)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.id)) return;
            if (_noteItHistory.Any(x => x.id == item.id)) return;

            _noteItHistory.Insert(0, item);
            if (_noteItHistory.Count > 40) _noteItHistory.RemoveRange(40, _noteItHistory.Count - 40);
            NoteItService.SaveHistory(_noteItHistory);

            if (_page == "noteit") RenderNoteItFeed();
            if (showPopupIfNew) ShowNoteItToast(item);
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
                if (_noteItWidget != null && _noteItWidget.IsVisible)
                {
                    _noteItWidget.UpdateContent(newestNew);
                }
                ShowNoteItToast(newestNew);
                NotifyPet(_settings.PetBubbleNoteIt, "noteit");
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
                    "Todavía no hay notitas aquí.\n\n1. Comparte tu código (" + _settings.NoteItCode + ") con la otra persona o abre el Link iPhone en Safari.\n2. Elige Dibujar o Solo escribir, y pulsa Enviar ♥.",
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
                    NoteItWidgetWindow.RenderStrokesOnCanvas(c, item.s, 256.0 / NoteItService.CanvasWidth, 176.0 / NoteItService.CanvasHeight, bgHex);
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
