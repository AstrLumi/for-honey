using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiAmorApp
{
    public partial class MainWindow
    {
        private string _lolRole = "Top";
        private StackPanel _lolCardsHost;
        private StackPanel _lolPatchHost;
        private TextBlock _lolStatus;

        private FrameworkElement BuildLolPage()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel();

            // ----- Cabecera del parche -----
            Border hero = UiHelpers.Tile(new Thickness(20, 16, 16, 16), 16);
            hero.Margin = new Thickness(0, 0, 0, 10);
            DockPanel hd = new DockPanel();

            StackPanel hb = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            hb.Children.Add(UiHelpers.IconOnly("\uE72C", "Actualizar datos desde Riot", async delegate { await RefreshLolDataAsync(true); }));
            Button notes = UiHelpers.BtnIcon("\uE8A7", "Notas oficiales", "primary", delegate
            {
                string safeUrl = LolService.IsSafeOfficialNotesUrl(_lolData.OfficialNotesUrl)
                    ? _lolData.OfficialNotesUrl
                    : "https://www.leagueoflegends.com/es-mx/news/tags/patch-notes/";
                UiHelpers.OpenUrl(safeUrl);
            });
            notes.Margin = new Thickness(6, 0, 6, 0);
            hb.Children.Add(notes);
            hb.Children.Add(UiHelpers.BtnIcon("\uE8A7", "Tier list en vivo", "subtle", delegate { UiHelpers.OpenUrl("https://u.gg/lol/tier-list"); }));
            DockPanel.SetDock(hb, Dock.Right);
            hd.Children.Add(hb);

            StackPanel ht = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock ver = new TextBlock
            {
                Text = _lolData.PatchVersion,
                FontSize = UiHelpers.FS(38),
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.Hex(UiHelpers.AccentC),
                VerticalAlignment = VerticalAlignment.Center
            };
            ht.Children.Add(ver);
            StackPanel hi = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            hi.Children.Add(UiHelpers.Label("Parche actual", 12, UiHelpers.SubC, FontWeights.Medium));
            hi.Children.Add(UiHelpers.Label(_lolData.ReleaseDate, 15, UiHelpers.TextC, FontWeights.SemiBold));
            _lolStatus = UiHelpers.Label("Revisado: " + _lolData.LastChecked, 11, UiHelpers.SubC, FontWeights.Normal);
            hi.Children.Add(_lolStatus);
            ht.Children.Add(hi);
            hd.Children.Add(ht);
            hero.Child = hd;
            root.Children.Add(hero);

            // ----- Selector de linea -----
            Border roleTile = UiHelpers.Tile(new Thickness(12, 10, 12, 4), 16);
            roleTile.Margin = new Thickness(0, 0, 0, 10);
            StackPanel rs = new StackPanel();
            rs.Children.Add(UiHelpers.Label("Top 5 campeones top-tier por línea", 12.5, UiHelpers.SubC, FontWeights.Medium));
            FrameworkElement chips = UiHelpers.Chips(
                new string[] { "Top", "Jungla", "Mid", "ADC", "Support" },
                new string[] { "Top", "Jungla", "Mid", "ADC", "Support" },
                _lolRole,
                delegate(string v) { _lolRole = v; RenderLolCards(); });
            chips.Margin = new Thickness(0, 8, 0, 0);
            rs.Children.Add(chips);
            roleTile.Child = rs;
            root.Children.Add(roleTile);

            // ----- Tarjetas de campeones -----
            _lolCardsHost = new StackPanel();
            root.Children.Add(_lolCardsHost);

            // ----- Notas del parche -----
            Border patch = UiHelpers.Tile(new Thickness(18), 16);
            patch.Margin = new Thickness(0, 10, 0, 4);
            _lolPatchHost = new StackPanel();
            patch.Child = _lolPatchHost;
            root.Children.Add(patch);

            sv.Content = root;
            RenderLolCards();
            RenderLolPatch();
            return sv;
        }

        private async Task RefreshLolDataAsync(bool feedback)
        {
            string prevPatch = _lolData != null ? _lolData.PatchVersion : "";
            if (feedback && _lolStatus != null) _lolStatus.Text = "Consultando a Riot…";
            _lolData = await LolService.RefreshLiveDataAsync(_lolData);
            if (_lolStatus != null) _lolStatus.Text = "Actualizado: " + _lolData.LastChecked + " (v" + _lolData.DDragonVersion + ")";
            if (!string.IsNullOrEmpty(prevPatch) && _lolData != null && _lolData.PatchVersion != prevPatch)
            {
                NotifyPet(_settings.PetBubbleLolPatch + " (" + _lolData.PatchVersion + ")", "lol");
            }
            if (_page == "lol") ShowPage("lol");
        }

        private void RenderLolCards()
        {
            if (_lolCardsHost == null) return;
            _lolCardsHost.Children.Clear();

            List<LolChampionTier> champs = _lolData.Champions.Where(c => c.Role == _lolRole).OrderBy(c => c.Rank).Take(5).ToList();
            UniformGrid grid = new UniformGrid { Columns = 5 };

            foreach (LolChampionTier c in champs)
            {
                Border card = new Border();
                card.Margin = new Thickness(0, 0, 8, 0);
                card.Height = UiHelpers.FS(290);
                card.CornerRadius = new CornerRadius(14);
                card.Background = UiHelpers.Hex("#2A0E30");
                card.BorderBrush = UiHelpers.HexA(c.Tier == "S+" ? "#FACC15" : "#FFFFFF", c.Tier == "S+" ? (byte)150 : (byte)40);
                card.BorderThickness = new Thickness(1);
                UiHelpers.RoundClip(card, 14);

                Grid g = new Grid();

                Image art = new Image();
                art.Stretch = Stretch.UniformToFill;
                art.VerticalAlignment = VerticalAlignment.Top;
                g.Children.Add(art);
                LoadChampionArt(art, c.DDragonId);

                Border shade = new Border();
                LinearGradientBrush lg = new LinearGradientBrush();
                lg.StartPoint = new Point(0, 0);
                lg.EndPoint = new Point(0, 1);
                lg.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0x1B, 0x08, 0x20), 0.35));
                lg.GradientStops.Add(new GradientStop(Color.FromArgb(235, 0x1B, 0x08, 0x20), 0.78));
                lg.GradientStops.Add(new GradientStop(Color.FromArgb(250, 0x1B, 0x08, 0x20), 1.0));
                shade.Background = lg;
                g.Children.Add(shade);

                // Rango + tier (arriba)
                DockPanel top = new DockPanel { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10) };
                Border tier = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 2, 8, 2),
                    Background = c.Tier == "S+" ? UiHelpers.Hex("#FACC15") : UiHelpers.Hex("#C026D3"),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                tier.Child = UiHelpers.Label(c.Tier, 12, c.Tier == "S+" ? "#2A0E30" : "#FFFFFF", FontWeights.Bold);
                DockPanel.SetDock(tier, Dock.Right);
                top.Children.Add(tier);
                Border rank = new Border
                {
                    Background = UiHelpers.HexA("#000000", 120),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 2, 8, 2),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                rank.Child = UiHelpers.Label("#" + c.Rank, 12, "#FFFFFF", FontWeights.Bold);
                top.Children.Add(rank);
                g.Children.Add(top);

                // Nombre + consejo (abajo)
                StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(12, 0, 12, 12) };
                info.Children.Add(UiHelpers.Label(c.Name, 17, "#FFFFFF", FontWeights.Bold));
                TextBlock tip = UiHelpers.Label(c.Tip, 11, "#E4D0EA", FontWeights.Normal);
                tip.Margin = new Thickness(0, 4, 0, 0);
                tip.MaxHeight = UiHelpers.FS(62);
                tip.TextTrimming = TextTrimming.CharacterEllipsis;
                info.Children.Add(tip);
                g.Children.Add(info);

                card.Child = g;
                grid.Children.Add(card);
            }
            _lolCardsHost.Children.Add(grid);
        }

        private async void LoadChampionArt(Image img, string ddragonId)
        {
            string path = await LolService.GetChampionArtPathAsync(ddragonId);
            if (path == null) return;
            try
            {
                BitmapImage bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                img.Source = bmp;
            }
            catch { }
        }

        private void RenderLolPatch()
        {
            if (_lolPatchHost == null) return;
            _lolPatchHost.Children.Clear();
            _lolPatchHost.Children.Add(UiHelpers.Label("Últimas notas del parche", 16, UiHelpers.TextC, FontWeights.SemiBold));
            TextBlock sub = UiHelpers.Label(_lolData.Title, 12, UiHelpers.SubC, FontWeights.Normal);
            sub.Margin = new Thickness(0, 2, 0, 12);
            _lolPatchHost.Children.Add(sub);

            foreach (string raw in _lolData.PatchHighlights)
            {
                bool light = UiHelpers.IsLight();
                string tag = "NOVEDAD";
                string tagColor = light ? "#6D28D9" : "#A78BFA";
                string text = raw;
                if (raw.StartsWith("BUFF ")) { tag = "BUFF"; tagColor = light ? "#15803D" : "#34D399"; text = raw.Substring(5); }
                else if (raw.StartsWith("NERF ")) { tag = "NERF"; tagColor = light ? "#DC2626" : "#F87171"; text = raw.Substring(5); }
                else if (raw.StartsWith("Mapa")) { tag = "MAPA"; tagColor = light ? "#2563EB" : "#60A5FA"; }
                else if (raw.StartsWith("Ajustes")) { tag = "SISTEMA"; tagColor = light ? "#B45309" : "#FBBF24"; }

                DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
                Border chip = new Border
                {
                    Background = UiHelpers.HexA(tagColor, 45),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(8, 2, 8, 2),
                    VerticalAlignment = VerticalAlignment.Top,
                    Width = UiHelpers.FS(78),
                    Margin = new Thickness(0, 1, 12, 0)
                };
                TextBlock tl = UiHelpers.Label(tag, 10.5, tagColor, FontWeights.Bold);
                tl.TextAlignment = TextAlignment.Center;
                chip.Child = tl;
                DockPanel.SetDock(chip, Dock.Left);
                row.Children.Add(chip);
                row.Children.Add(UiHelpers.Label(text, 13, UiHelpers.TextC, FontWeights.Normal));
                _lolPatchHost.Children.Add(row);
            }
        }
    }
}
