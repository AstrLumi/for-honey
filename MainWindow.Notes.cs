using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MiAmorApp
{
    public partial class MainWindow
    {
        private string _noteSource = "local";
        private List<NoteItem> _notionNotes = new List<NoteItem>();
        private NoteItem _activeNote;
        private bool _noteLoading = false;

        private TextBox _noteSearch;
        private StackPanel _noteList;
        private TextBox _noteTitle;
        private TextBox _noteBody;
        private TextBlock _noteMeta;
        private StackPanel _noteTools;
        private Border _noteEditor;

        private static readonly string[] NoteColors = new string[] { "#C026D3", "#8B5CF6", "#EC4899", "#3B82F6", "#10B981", "#F59E0B" };

        private bool NotionReady() { return NotionService.IsConfigured(_settings); }

        private FrameworkElement BuildNotesPage()
        {
            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(UiHelpers.FS(280)) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ----- Lista -----
            Border left = UiHelpers.Tile(new Thickness(14), 16);
            DockPanel ld = new DockPanel();

            StackPanel top = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            DockPanel th = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button add = UiHelpers.BtnIcon("\uE710", "Nueva", "primary", delegate { CreateNote(); });
            DockPanel.SetDock(add, Dock.Right);
            th.Children.Add(add);
            if (NotionReady())
            {
                FrameworkElement chips = UiHelpers.Chips(new string[] { "local", "notion" }, new string[] { "Locales", "Notion" }, _noteSource, delegate(string v)
                {
                    _noteSource = v;
                    _activeNote = null;
                    if (v == "notion") LoadNotionNotes(); else { _activeNote = _notes.FirstOrDefault(); }
                    RenderNoteList();
                    LoadNoteIntoEditor();
                });
                chips.VerticalAlignment = VerticalAlignment.Center;
                th.Children.Add(chips);
            }
            else
            {
                TextBlock lbl = UiHelpers.Label("Mis notas", 15, UiHelpers.TextC, FontWeights.SemiBold);
                lbl.VerticalAlignment = VerticalAlignment.Center;
                th.Children.Add(lbl);
            }
            top.Children.Add(th);
            _noteSearch = UiHelpers.Input("");
            _noteSearch.ToolTip = "Buscar…";
            _noteSearch.TextChanged += delegate { RenderNoteList(); };
            top.Children.Add(_noteSearch);
            DockPanel.SetDock(top, Dock.Top);
            ld.Children.Add(top);

            ScrollViewer ls = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _noteList = new StackPanel();
            ls.Content = _noteList;
            ld.Children.Add(ls);
            left.Child = ld;
            Grid.SetColumn(left, 0);
            root.Children.Add(left);

            // ----- Editor -----
            _noteEditor = UiHelpers.Tile(new Thickness(18), 16);
            DockPanel ed = new DockPanel();

            _noteTitle = UiHelpers.Input("");
            _noteTitle.FontSize = UiHelpers.FS(17);
            _noteTitle.FontWeight = FontWeights.SemiBold;
            _noteTitle.Margin = new Thickness(0, 0, 0, 10);
            _noteTitle.TextChanged += delegate { AutoSaveNote(); };
            DockPanel.SetDock(_noteTitle, Dock.Top);
            ed.Children.Add(_noteTitle);

            DockPanel foot = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            _noteTools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(_noteTools, Dock.Right);
            foot.Children.Add(_noteTools);
            _noteMeta = UiHelpers.Label("", 11, UiHelpers.SubC, FontWeights.Normal);
            _noteMeta.VerticalAlignment = VerticalAlignment.Center;
            foot.Children.Add(_noteMeta);
            DockPanel.SetDock(foot, Dock.Bottom);
            ed.Children.Add(foot);

            _noteBody = UiHelpers.Input("");
            _noteBody.AcceptsReturn = true;
            _noteBody.AcceptsTab = true;
            _noteBody.TextWrapping = TextWrapping.Wrap;
            _noteBody.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _noteBody.VerticalContentAlignment = VerticalAlignment.Top;
            _noteBody.TextChanged += delegate { AutoSaveNote(); };
            ed.Children.Add(_noteBody);

            _noteEditor.Child = ed;
            Grid.SetColumn(_noteEditor, 2);
            root.Children.Add(_noteEditor);

            if (_noteSource == "notion" && NotionReady()) LoadNotionNotes();
            else { _noteSource = "local"; if (_activeNote == null || !_notes.Contains(_activeNote)) _activeNote = _notes.FirstOrDefault(); }
            RenderNoteList();
            LoadNoteIntoEditor();
            return root;
        }

        private List<NoteItem> CurrentNotes() { return _noteSource == "notion" ? _notionNotes : _notes; }

        private async void LoadNotionNotes()
        {
            _noteMeta.Text = "Cargando desde Notion…";
            try
            {
                _notionNotes = await NotionService.QueryNotesAsync(_settings.NotionToken, _settings.NotionDatabaseId);
                if (_noteSource != "notion") return;
                _activeNote = _notionNotes.FirstOrDefault();
                RenderNoteList();
                LoadNoteIntoEditor();
            }
            catch (Exception ex)
            {
                _noteMeta.Text = ex.Message;
            }
        }

        private async void CreateNote()
        {
            if (_noteSource == "notion")
            {
                try
                {
                    _noteMeta.Text = "Creando en Notion…";
                    string id = await NotionService.CreatePageAsync(_settings.NotionToken, _settings.NotionDatabaseId, "Nueva nota", "");
                    NoteItem n = new NoteItem { NotionId = id, Title = "Nueva nota", Content = "", ColorHex = "#6D28D9" };
                    _notionNotes.Insert(0, n);
                    _activeNote = n;
                }
                catch (Exception ex) { _noteMeta.Text = ex.Message; return; }
            }
            else
            {
                NoteItem n = new NoteItem { Title = "Nueva nota", Content = "", ColorHex = NoteColors[_notes.Count % NoteColors.Length] };
                _notes.Insert(0, n);
                StorageService.SaveNotes(_notes);
                _activeNote = n;
            }
            RenderNoteList();
            LoadNoteIntoEditor();
            _noteTitle.Focus();
            _noteTitle.SelectAll();
        }

        private void AutoSaveNote()
        {
            if (_noteLoading || _activeNote == null || _noteSource == "notion") return;
            _activeNote.Title = string.IsNullOrWhiteSpace(_noteTitle.Text) ? "Sin título" : _noteTitle.Text;
            _activeNote.Content = _noteBody.Text;
            _activeNote.UpdatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            _noteMeta.Text = "Guardado · " + _activeNote.UpdatedAt;
            StorageService.SaveNotes(_notes);
            RenderNoteList();
        }

        private async void LoadNoteIntoEditor()
        {
            _noteLoading = true;
            _noteTools.Children.Clear();
            if (_activeNote == null)
            {
                _noteTitle.Text = "";
                _noteBody.Text = "";
                _noteTitle.IsEnabled = false;
                _noteBody.IsEnabled = false;
                _noteMeta.Text = "Crea una nota con \"Nueva\".";
                _noteLoading = false;
                return;
            }

            _noteTitle.IsEnabled = true;
            _noteBody.IsEnabled = true;
            _noteTitle.Text = _activeNote.Title;
            _noteBody.Text = _activeNote.Content;
            _noteLoading = false;

            NoteItem current = _activeNote;
            bool notion = _noteSource == "notion";
            _noteMeta.Text = notion ? "Notion · " + current.UpdatedAt : "Última edición · " + current.UpdatedAt;

            if (!notion)
            {
                foreach (string hex in NoteColors)
                {
                    string h = hex;
                    Border dot = new Border
                    {
                        Width = 16,
                        Height = 16,
                        CornerRadius = new CornerRadius(8),
                        Background = UiHelpers.Hex(h),
                        Margin = new Thickness(0, 0, 6, 0),
                        Cursor = Cursors.Hand,
                        BorderBrush = current.ColorHex == h ? UiHelpers.Hex(UiHelpers.TextC) : Brushes.Transparent,
                        BorderThickness = new Thickness(1.5)
                    };
                    dot.MouseLeftButtonUp += delegate
                    {
                        current.ColorHex = h;
                        StorageService.SaveNotes(_notes);
                        RenderNoteList();
                        LoadNoteIntoEditor();
                    };
                    _noteTools.Children.Add(dot);
                }
                Button pin = UiHelpers.IconOnly("\uE718", current.Pinned ? "Quitar de fijadas" : "Fijar arriba", delegate
                {
                    current.Pinned = !current.Pinned;
                    StorageService.SaveNotes(_notes);
                    RenderNoteList();
                    LoadNoteIntoEditor();
                });
                pin.Foreground = UiHelpers.Hex(current.Pinned ? UiHelpers.AccentC : UiHelpers.SubC);
                _noteTools.Children.Add(pin);
            }
            else
            {
                Button save = UiHelpers.BtnIcon("\uE74E", "Guardar en Notion", "primary", null);
                save.Margin = new Thickness(0, 0, 6, 0);
                save.Click += async delegate
                {
                    save.IsEnabled = false;
                    try
                    {
                        string t = string.IsNullOrWhiteSpace(_noteTitle.Text) ? "Sin título" : _noteTitle.Text;
                        await NotionService.UpdatePageAsync(_settings.NotionToken, _settings.NotionDatabaseId, current.NotionId, t, _noteBody.Text);
                        current.Title = t;
                        current.Content = _noteBody.Text;
                        current.UpdatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                        _noteMeta.Text = "Guardado en Notion · " + current.UpdatedAt;
                        RenderNoteList();
                    }
                    catch (Exception ex) { _noteMeta.Text = ex.Message; }
                    save.IsEnabled = true;
                };
                _noteTools.Children.Add(save);
            }

            Button del = UiHelpers.IconOnly("\uE74D", "Eliminar", null);
            del.Click += async delegate
            {
                try
                {
                    if (notion)
                    {
                        await NotionService.ArchiveAsync(_settings.NotionToken, current.NotionId);
                        _notionNotes.Remove(current);
                    }
                    else
                    {
                        _notes.Remove(current);
                        StorageService.SaveNotes(_notes);
                    }
                    _activeNote = CurrentNotes().FirstOrDefault();
                    RenderNoteList();
                    LoadNoteIntoEditor();
                }
                catch (Exception ex) { _noteMeta.Text = ex.Message; }
            };
            _noteTools.Children.Add(del);

            if (notion && string.IsNullOrEmpty(current.Content))
            {
                try
                {
                    _noteMeta.Text = "Cargando contenido…";
                    string text = await NotionService.GetPageTextAsync(_settings.NotionToken, current.NotionId);
                    current.Content = text;
                    if (_activeNote == current)
                    {
                        _noteLoading = true;
                        _noteBody.Text = text;
                        _noteLoading = false;
                        _noteMeta.Text = "Notion · " + current.UpdatedAt;
                    }
                }
                catch (Exception ex) { _noteMeta.Text = ex.Message; }
            }
        }

        private void RenderNoteList()
        {
            if (_noteList == null) return;
            _noteList.Children.Clear();
            string q = _noteSearch != null ? _noteSearch.Text.Trim().ToLowerInvariant() : "";
            List<NoteItem> items = CurrentNotes()
                .Where(n => q.Length == 0 || (n.Title ?? "").ToLowerInvariant().Contains(q) || (n.Content ?? "").ToLowerInvariant().Contains(q))
                .OrderByDescending(n => n.Pinned)
                .ToList();

            if (items.Count == 0)
            {
                TextBlock e = UiHelpers.Label("No hay notas.", 12.5, UiHelpers.SubC, FontWeights.Normal);
                e.Margin = new Thickness(2, 10, 0, 0);
                _noteList.Children.Add(e);
                return;
            }

            foreach (NoteItem n in items)
            {
                NoteItem cap = n;
                bool sel = _activeNote == n;
                Border card = new Border();
                card.CornerRadius = new CornerRadius(12);
                card.Padding = new Thickness(12, 9, 10, 9);
                card.Margin = new Thickness(0, 0, 0, 6);
                card.Cursor = Cursors.Hand;
                card.Background = sel ? UiHelpers.ActiveNavBrush() : UiHelpers.SurfaceBrush();
                card.BorderBrush = UiHelpers.Hex(string.IsNullOrEmpty(n.ColorHex) ? "#C026D3" : n.ColorHex);
                card.BorderThickness = new Thickness(3, 0, 0, 0);

                StackPanel sp = new StackPanel();
                string title = (n.Pinned ? "\u2022 " : "") + (string.IsNullOrWhiteSpace(n.Title) ? "Sin título" : n.Title);
                sp.Children.Add(UiHelpers.Label(title, 13, UiHelpers.TextC, FontWeights.SemiBold));
                string prev = string.IsNullOrWhiteSpace(n.Content) ? "" : n.Content.Replace("\r", "").Replace("\n", " ");
                if (prev.Length > 50) prev = prev.Substring(0, 50) + "…";
                if (prev.Length > 0) sp.Children.Add(UiHelpers.Label(prev, 11.5, UiHelpers.SubC, FontWeights.Normal));
                card.Child = sp;
                card.MouseLeftButtonUp += delegate
                {
                    _activeNote = cap;
                    RenderNoteList();
                    LoadNoteIntoEditor();
                };
                _noteList.Children.Add(card);
            }
        }
    }
}
