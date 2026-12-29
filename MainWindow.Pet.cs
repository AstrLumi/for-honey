using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MiAmorApp
{
    public partial class MainWindow
    {
        private PetWindow _petWindow;
        private bool _calendarPetNotifiedToday = false;

        private void SyncPetWindow()
        {
            if (_settings.PetEnabled)
            {
                if (_petWindow == null || !_petWindow.IsLoaded)
                {
                    _petWindow = new PetWindow(_settings, delegate(string newMode)
                    {
                        _settings.PetMode = newMode;
                        StorageService.SaveSettings(_settings);
                        if (_page == "pet") ShowPage("pet");
                    });
                    _petWindow.Show();
                }
                else
                {
                    _petWindow.ApplySettings(_settings);
                    if (!_petWindow.IsVisible) _petWindow.Show();
                }
            }
            else
            {
                if (_petWindow != null)
                {
                    try { _petWindow.Hide(); } catch { }
                }
            }
        }

        private void NotifyPet(string message, string targetPage)
        {
            if (!_settings.PetEnabled || !_settings.PetBubbleEnabled) return;
            if (string.IsNullOrWhiteSpace(message)) return;
            this.Dispatcher.Invoke(new Action(delegate
            {
                SyncPetWindow();
                if (_petWindow != null)
                {
                    _petWindow.ShowSpeechBubble(message, delegate
                    {
                        ShowAndActivate();
                        if (!string.IsNullOrWhiteSpace(targetPage)) ShowPage(targetPage);
                    }, 10);
                }
            }));
        }

        private void CheckTodayCalendarForPet()
        {
            if (_calendarPetNotifiedToday || !_settings.PetEnabled || !_settings.PetBubbleEnabled) return;
            List<CalendarEvent> all = GetAllCombinedEvents();
            List<CalendarEvent> todayEvs = all.Where(e => e.GetStartDateTime().Date == DateTime.Today).ToList();
            if (todayEvs.Count > 0)
            {
                _calendarPetNotifiedToday = true;
                string extra = todayEvs.Count == 1
                    ? " (" + todayEvs[0].Title + ")"
                    : " (" + todayEvs.Count + " eventos hoy)";
                NotifyPet(_settings.PetBubbleCalendar + extra, "calendar");
            }
        }

        private FrameworkElement BuildPetPage()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel();

            // ===== 1. ACTIVAR + SELECCIÓN DE MASCOTA =====
            StackPanel topBody = new StackPanel();
            topBody.Children.Add(Row(
                "Activar mascota en el escritorio",
                "Se queda en el escritorio sin tapar tus ventanas abiertas. Puedes arrastrarla y al hacer clic salen 3 circulitos alrededor (caminar, sentarse, dar de comer).",
                UiHelpers.Toggle(_settings.PetEnabled, delegate(bool v)
                {
                    _settings.PetEnabled = v;
                    StorageService.SaveSettings(_settings);
                    SyncPetWindow();
                })));

            topBody.Children.Add(UiHelpers.Label("Elige tu mascota (diseño 4-bit original):", 12.5, UiHelpers.SubC, FontWeights.Medium));

            UniformGrid cards = new UniformGrid { Columns = 5, Margin = new Thickness(0, 10, 0, 12) };
            AddPetOptionCard(cards, "seal", "Foquita", "Come pescado");
            AddPetOptionCard(cards, "cow", "Vaquita", "Come césped");
            AddPetOptionCard(cards, "cat", "Gatito", "Come pescado");
            AddComingSoonCard(cards);
            AddComingSoonCard(cards);
            topBody.Children.Add(cards);

            // Tamaño + Modo
            topBody.Children.Add(Row(
                "Tamaño de la mascota",
                "Actual: " + _settings.PetSize + " px  (ajusta entre 64 px y 192 px)",
                Stepper("−", "+",
                    delegate { ChangePetSize(-12); },
                    delegate { ChangePetSize(12); })));

            topBody.Children.Add(Row(
                "Acción actual",
                "Al darle de comer, come unos segundos y luego se sienta a descansar automáticamente.",
                UiHelpers.Chips(
                    new string[] { "walk", "sit", "eat" },
                    new string[] { "Caminar libre", "Sentada", "Dar de comer" },
                    _settings.PetMode ?? "walk",
                    delegate(string m)
                    {
                        _settings.PetMode = m;
                        StorageService.SaveSettings(_settings);
                        SyncPetWindow();
                        if (m == "eat" && _petWindow != null) _petWindow.TriggerEat();
                    })));

            root.Children.Add(Section("\uE771", "Tu Mascota de Escritorio", topBody));

            // ===== 2. BURBUJA DE AVISOS MODIFICABLE =====
            StackPanel bp = new StackPanel();
            bp.Children.Add(Row(
                "Avisar con burbuja de texto",
                "Cuando la mascota esté activa, te avisará sobre NoteIts, eventos de calendario, respuestas de la IA minimizada y nuevos parches de LoL.",
                UiHelpers.Toggle(_settings.PetBubbleEnabled, delegate(bool v)
                {
                    _settings.PetBubbleEnabled = v;
                    StorageService.SaveSettings(_settings);
                })));

            TextBox bNoteIt = UiHelpers.Input(_settings.PetBubbleNoteIt);
            bNoteIt.Margin = new Thickness(0, 2, 0, 8);
            bp.Children.Add(UiHelpers.Label("Mensaje al recibir un NoteIt", 11.5, UiHelpers.SubC, FontWeights.Normal));
            bp.Children.Add(bNoteIt);

            TextBox bCal = UiHelpers.Input(_settings.PetBubbleCalendar);
            bCal.Margin = new Thickness(0, 2, 0, 8);
            bp.Children.Add(UiHelpers.Label("Mensaje al tener un evento de calendario hoy", 11.5, UiHelpers.SubC, FontWeights.Normal));
            bp.Children.Add(bCal);

            TextBox bAi = UiHelpers.Input(_settings.PetBubbleAiReply);
            bAi.Margin = new Thickness(0, 2, 0, 8);
            bp.Children.Add(UiHelpers.Label("Mensaje si la IA responde estando minimizada", 11.5, UiHelpers.SubC, FontWeights.Normal));
            bp.Children.Add(bAi);

            TextBox bLol = UiHelpers.Input(_settings.PetBubbleLolPatch);
            bLol.Margin = new Thickness(0, 2, 0, 10);
            bp.Children.Add(UiHelpers.Label("Mensaje cuando sale un nuevo parche del LoL", 11.5, UiHelpers.SubC, FontWeights.Normal));
            bp.Children.Add(bLol);

            TextBlock bStatus = UiHelpers.Label("", 12, UiHelpers.SuccessC, FontWeights.Normal);
            bStatus.Margin = new Thickness(0, 8, 0, 0);

            StackPanel bBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button saveBubbles = UiHelpers.Btn("Guardar mensajes", "primary", delegate
            {
                _settings.PetBubbleNoteIt = bNoteIt.Text.Trim();
                _settings.PetBubbleCalendar = bCal.Text.Trim();
                _settings.PetBubbleAiReply = bAi.Text.Trim();
                _settings.PetBubbleLolPatch = bLol.Text.Trim();
                StorageService.SaveSettings(_settings);
                bStatus.Text = "Mensajes de la burbuja guardados ♥";
            });
            saveBubbles.Margin = new Thickness(0, 0, 8, 0);
            bBtns.Children.Add(saveBubbles);

            bBtns.Children.Add(UiHelpers.Btn("Probar burbuja ahora", "subtle", delegate
            {
                _settings.PetEnabled = true;
                _settings.PetBubbleEnabled = true;
                _settings.PetBubbleCalendar = bCal.Text.Trim();
                StorageService.SaveSettings(_settings);
                SyncPetWindow();
                NotifyPet(_settings.PetBubbleCalendar, "calendar");
            }));

            bp.Children.Add(bBtns);
            bp.Children.Add(bStatus);

            root.Children.Add(Section("\uE8BD", "Burbuja de Avisos de la Mascota", bp));

            sv.Content = root;
            return sv;
        }

        private void AddPetOptionCard(UniformGrid grid, string petKey, string title, string foodDesc)
        {
            bool selected = (_settings.PetType == petKey);
            Border card = new Border
            {
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(10, 12, 10, 12),
                CornerRadius = new CornerRadius(14),
                Background = selected ? UiHelpers.ActiveNavBrush() : UiHelpers.SurfaceBrush(),
                BorderBrush = selected ? UiHelpers.Hex(UiHelpers.AccentC) : UiHelpers.BorderBrushSubtle(),
                BorderThickness = new Thickness(selected ? 1.8 : 1),
                Cursor = Cursors.Hand
            };

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            Image img = new Image
            {
                Width = 76,
                Height = 76,
                Stretch = Stretch.Uniform,
                Source = PetWindow.LoadPetSpriteStatic(petKey, "sit0"),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
            sp.Children.Add(img);

            TextBlock t = UiHelpers.Label(title, 14, UiHelpers.TextC, FontWeights.Bold);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 6, 0, 2);
            sp.Children.Add(t);

            TextBlock f = UiHelpers.Label(foodDesc, 11, UiHelpers.SubC, FontWeights.Normal);
            f.HorizontalAlignment = HorizontalAlignment.Center;
            sp.Children.Add(f);

            card.Child = sp;
            card.MouseLeftButtonUp += delegate
            {
                _settings.PetType = petKey;
                StorageService.SaveSettings(_settings);
                SyncPetWindow();
                ShowPage("pet");
            };
            grid.Children.Add(card);
        }

        private void AddComingSoonCard(UniformGrid grid)
        {
            Border card = new Border
            {
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(10, 12, 10, 12),
                CornerRadius = new CornerRadius(14),
                Background = UiHelpers.SurfaceBrush(),
                BorderBrush = UiHelpers.BorderBrushSubtle(),
                BorderThickness = new Thickness(1),
                Opacity = 0.62
            };

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Border badge = new Border
            {
                Width = 56,
                Height = 56,
                CornerRadius = new CornerRadius(28),
                Background = UiHelpers.HexA(UiHelpers.AccentC, 30),
                BorderBrush = UiHelpers.HexA(UiHelpers.AccentC, 80),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 10, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            TextBlock q = UiHelpers.Label("?", 24, UiHelpers.AccentC, FontWeights.Bold);
            q.HorizontalAlignment = HorizontalAlignment.Center;
            q.VerticalAlignment = VerticalAlignment.Center;
            badge.Child = q;
            sp.Children.Add(badge);

            TextBlock t = UiHelpers.Label("Próximamente", 12.5, UiHelpers.SubC, FontWeights.SemiBold);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.TextAlignment = TextAlignment.Center;
            sp.Children.Add(t);

            TextBlock sub = UiHelpers.Label("Nueva mascota", 10.5, UiHelpers.MutedC, FontWeights.Normal);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            sub.Margin = new Thickness(0, 2, 0, 0);
            sp.Children.Add(sub);

            card.Child = sp;
            grid.Children.Add(card);
        }

        private void ChangePetSize(int delta)
        {
            _settings.PetSize = Math.Max(64, Math.Min(192, _settings.PetSize + delta));
            StorageService.SaveSettings(_settings);
            SyncPetWindow();
            ShowPage("pet");
        }
    }
}
