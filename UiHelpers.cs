using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace MiAmorApp
{
    public static class UiHelpers
    {
        public static double Scale = 1.0;
        public static bool Transparent = false;
        public static double CardAlpha = 0.55;
        public static string Theme = "dark"; // "dark" | "light" | "purple"
        public static ResourceDictionary Res;

        // Paleta dinámica según el tema activo
        public static string WinBgHex = "#18181D";
        public static string TileBgHex = "#22222A";
        public static string TileTransHex = "#1B1B22";
        public static string TextC = "#F4F2F7";
        public static string SubC = "#A69FB5";
        public static string MutedC = "#6F687E";
        public static string AccentC = "#C084FC";
        public static string PrimaryHex = "#9333EA";
        public static string PrimaryHoverHex = "#A855F7";
        public static string UserBubbleHex = "#7E22CE";
        public static string HeartHex = "#E879F9";
        public static string PillTextC = "#F3E8FF";
        public static string SuccessC = "#4ADE80";
        public static string DangerC = "#F87171";

        public static readonly FontFamily IconFont = new FontFamily("Segoe MDL2 Assets");

        public static bool IsLight() { return Theme == "light"; }

        public static void ApplyPalette(string themeMode)
        {
            Theme = (themeMode == "light" || themeMode == "purple") ? themeMode : "dark";

            if (Theme == "light")
            {
                // Modo claro: blanco crema + detalles morado pastel
                WinBgHex = "#FAF6F0";
                TileBgHex = "#FFFDF9";
                TileTransHex = "#FAF4EC";
                TextC = "#2E2136";
                SubC = "#766485";
                MutedC = "#B4A5C2";
                AccentC = "#9F7AEA";
                PrimaryHex = "#A78BFA";
                PrimaryHoverHex = "#9272F5";
                UserBubbleHex = "#9A77EA";
                HeartHex = "#C084FC";
                PillTextC = "#5B3E7A";
                SuccessC = "#15803D";
                DangerC = "#DC2626";
            }
            else if (Theme == "purple")
            {
                // Predeterminado clásico morado (#341539)
                WinBgHex = "#341539";
                TileBgHex = "#43194A";
                TileTransHex = "#2A0E30";
                TextC = "#F6ECF8";
                SubC = "#B9A0C3";
                MutedC = "#7E6288";
                AccentC = "#E879F9";
                PrimaryHex = "#C026D3";
                PrimaryHoverHex = "#D946EF";
                UserBubbleHex = "#A21CAF";
                HeartHex = "#F472B6";
                PillTextC = "#FBE4FF";
                SuccessC = "#86EFAC";
                DangerC = "#FCA5A5";
            }
            else
            {
                // Principal (Modo oscuro): negro grisáceo + detalles moraditos
                WinBgHex = "#17171C";
                TileBgHex = "#22222A";
                TileTransHex = "#1C1B24";
                TextC = "#F4F2F8";
                SubC = "#A69FB5";
                MutedC = "#696378";
                AccentC = "#C084FC";
                PrimaryHex = "#9333EA";
                PrimaryHoverHex = "#A855F7";
                UserBubbleHex = "#7E22CE";
                HeartHex = "#D8B4FE";
                PillTextC = "#F3E8FF";
                SuccessC = "#86EFAC";
                DangerC = "#FCA5A5";
            }
        }

        public static double FS(double s) { return Math.Round(s * Scale, 1); }

        public static Color ColorFromHex(string hex)
        {
            try { return (Color)ColorConverter.ConvertFromString(hex); }
            catch { return Color.FromRgb(0x17, 0x17, 0x1C); }
        }

        public static SolidColorBrush Hex(string hex) { return new SolidColorBrush(ColorFromHex(hex)); }

        public static SolidColorBrush HexA(string hex, byte alpha)
        {
            Color c = ColorFromHex(hex);
            return new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
        }

        // Fondo de los mosaicos: es lo ÚNICO que se vuelve translúcido en modo transparente.
        public static Brush TileBrush()
        {
            if (!Transparent) return Hex(TileBgHex);
            byte a = (byte)Math.Max(26, Math.Min(245, (int)(CardAlpha * 255)));
            return HexA(TileTransHex, a);
        }

        public static Brush WindowBrush()
        {
            if (!Transparent) return Hex(WinBgHex);
            return HexA(WinBgHex, IsLight() ? (byte)0x18 : (byte)0x14);
        }

        public static Brush BorderBrushSubtle()
        {
            return IsLight() ? HexA("#B794F4", 90) : (Theme == "dark" ? HexA("#C084FC", 36) : HexA("#FFFFFF", 28));
        }

        public static Brush DividerBrush()
        {
            return IsLight() ? HexA("#B794F4", 75) : HexA("#FFFFFF", 26);
        }

        public static Brush SurfaceBrush()
        {
            if (IsLight()) return Transparent ? HexA("#EDE4F7", 170) : Hex("#F5EEF9");
            return HexA("#FFFFFF", 16);
        }

        public static Brush ActiveNavBrush()
        {
            return IsLight() ? HexA("#C4B5FD", 120) : HexA(AccentC, 46);
        }

        public static Brush ActiveNavTextBrush()
        {
            return IsLight() ? Hex("#4C2A73") : Brushes.White;
        }

        public static Brush PillBgBrush()
        {
            return IsLight() ? Hex("#EFE6FA") : HexA(AccentC, 38);
        }

        public static Brush AssistantBubbleBrush()
        {
            return IsLight() ? Hex("#F3EBF9") : HexA("#FFFFFF", 22);
        }

        public static Brush ToggleOffBrush()
        {
            return IsLight() ? Hex("#D8CCE6") : HexA("#FFFFFF", 55);
        }

        public static void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri)) return;
            if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                !uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); } catch { }
        }

        public static void OpenLocalFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || folderPath.StartsWith("\\\\")) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("explorer.exe", "\"" + folderPath + "\"");
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }

        public static void OpenLocalTextFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || filePath.StartsWith("\\\\")) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("notepad.exe", "\"" + filePath + "\"");
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }

        // ---------- Elementos básicos ----------

        public static TextBlock Label(string text, double size, string color, FontWeight weight)
        {
            TextBlock t = new TextBlock();
            t.Text = text;
            t.FontSize = FS(size);
            t.Foreground = Hex(color ?? TextC);
            t.FontWeight = weight;
            t.TextWrapping = TextWrapping.Wrap;
            return t;
        }

        public static TextBlock Icon(string glyph, double size, string color)
        {
            TextBlock t = new TextBlock();
            t.Text = glyph;
            t.FontFamily = IconFont;
            t.FontSize = FS(size);
            if (color != null) t.Foreground = Hex(color);
            t.VerticalAlignment = VerticalAlignment.Center;
            return t;
        }

        public static Border Tile(Thickness padding, double radius)
        {
            Border b = new Border();
            b.Background = TileBrush();
            b.BorderBrush = BorderBrushSubtle();
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(radius);
            b.Padding = padding;
            return b;
        }

        public static Border Surface(Thickness padding, double radius)
        {
            Border b = new Border();
            b.Background = SurfaceBrush();
            b.CornerRadius = new CornerRadius(radius);
            b.Padding = padding;
            if (IsLight())
            {
                b.BorderBrush = HexA("#C4B5FD", 85);
                b.BorderThickness = new Thickness(1);
            }
            return b;
        }

        public static void RoundClip(Border b, double radius)
        {
            b.SizeChanged += delegate
            {
                if (b.ActualWidth > 0 && b.ActualHeight > 0)
                {
                    b.Clip = new RectangleGeometry(new Rect(0, 0, b.ActualWidth, b.ActualHeight), radius, radius);
                }
            };
        }

        private static Style StyleFor(string kind)
        {
            string key = "BtnSubtle";
            if (kind == "primary") key = "BtnPrimary";
            else if (kind == "danger") key = "BtnDanger";
            else if (kind == "ghost") key = "BtnGhost";
            else if (kind == "nav") key = "BtnNav";
            return (Style)Res[key];
        }

        public static Button Btn(string text, string kind, Action onClick)
        {
            Button b = new Button();
            b.Content = text;
            b.Style = StyleFor(kind);
            if (onClick != null) b.Click += delegate { onClick(); };
            return b;
        }

        public static Button BtnIcon(string glyph, string text, string kind, Action onClick)
        {
            Button b = Btn(null, kind, onClick);
            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.Children.Add(Icon(glyph, 12.5, null));
            if (!string.IsNullOrEmpty(text))
            {
                TextBlock t = new TextBlock();
                t.Text = text;
                t.Margin = new Thickness(8, 0, 0, 0);
                t.VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(t);
            }
            b.Content = sp;
            return b;
        }

        public static Button IconOnly(string glyph, string tip, Action onClick)
        {
            Button b = BtnIcon(glyph, null, "ghost", onClick);
            b.ToolTip = tip;
            return b;
        }

        public static TextBox Input(string text)
        {
            TextBox t = new TextBox();
            t.Style = (Style)Res["Input"];
            t.Text = text ?? "";
            return t;
        }

        public static PasswordBox SecretInput(string initial)
        {
            PasswordBox p = new PasswordBox();
            p.Style = (Style)Res["SecretInput"];
            p.Password = initial ?? "";
            return p;
        }

        public static FrameworkElement Toggle(bool on, Action<bool> changed)
        {
            Border track = new Border();
            track.Width = 40;
            track.Height = 22;
            track.CornerRadius = new CornerRadius(11);
            track.Cursor = Cursors.Hand;
            track.VerticalAlignment = VerticalAlignment.Center;
            Border knob = new Border();
            knob.Width = 16;
            knob.Height = 16;
            knob.CornerRadius = new CornerRadius(8);
            knob.Background = Brushes.White;
            knob.Margin = new Thickness(3);
            track.Child = knob;
            bool state = on;
            Action<bool> apply = delegate(bool v)
            {
                track.Background = v ? (Brush)Hex(PrimaryHex) : ToggleOffBrush();
                knob.HorizontalAlignment = v ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            };
            apply(state);
            track.MouseLeftButtonUp += delegate
            {
                state = !state;
                apply(state);
                if (changed != null) changed(state);
            };
            return track;
        }

        public static FrameworkElement Chips(string[] values, string[] labels, string selected, Action<string> onSelect)
        {
            WrapPanel wp = new WrapPanel();
            List<Button> list = new List<Button>();
            string current = selected;
            for (int i = 0; i < values.Length; i++)
            {
                string val = values[i];
                Button b = Btn(labels[i], "subtle", null);
                b.Margin = new Thickness(0, 0, 6, 6);
                b.Tag = val;
                list.Add(b);
                b.Click += delegate
                {
                    current = val;
                    RestyleChips(list, current);
                    if (onSelect != null) onSelect(val);
                };
                wp.Children.Add(b);
            }
            RestyleChips(list, current);
            return wp;
        }

        private static void RestyleChips(List<Button> list, string current)
        {
            foreach (Button b in list)
            {
                bool on = (string)b.Tag == current;
                if (IsLight())
                {
                    b.Background = on ? Hex("#E5D8FA") : Hex("#F4EEF9");
                    b.BorderBrush = on ? Hex(PrimaryHex) : Hex("#DDD1EC");
                    b.Foreground = on ? Hex("#4C2A73") : Hex(TextC);
                }
                else
                {
                    b.Background = on ? HexA(AccentC, 75) : HexA("#FFFFFF", 20);
                    b.BorderBrush = on ? Hex(AccentC) : HexA("#FFFFFF", 30);
                    b.Foreground = Hex(TextC);
                }
            }
        }

        // ---------- Recursos (estilos) ----------

        private static string F(double v) { return FS(v).ToString(CultureInfo.InvariantCulture); }

        private static string BtnStyle(string key, string bg, string hv, string fg, string bd, double size, string pad, string weight, string halign)
        {
            return "<Style x:Key='" + key + "' TargetType='Button'>"
                + "<Setter Property='Foreground' Value='" + fg + "'/>"
                + "<Setter Property='Background' Value='" + bg + "'/>"
                + "<Setter Property='BorderBrush' Value='" + bd + "'/>"
                + "<Setter Property='BorderThickness' Value='1'/>"
                + "<Setter Property='Padding' Value='" + pad + "'/>"
                + "<Setter Property='FontSize' Value='" + F(size) + "'/>"
                + "<Setter Property='FontWeight' Value='" + weight + "'/>"
                + "<Setter Property='Cursor' Value='Hand'/>"
                + "<Setter Property='HorizontalContentAlignment' Value='" + halign + "'/>"
                + "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>"
                + "<Border x:Name='bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='10' Padding='{TemplateBinding Padding}'>"
                + "<ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/>"
                + "</Border>"
                + "<ControlTemplate.Triggers>"
                + "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Background' Value='" + hv + "'/></Trigger>"
                + "<Trigger Property='IsEnabled' Value='False'><Setter TargetName='bd' Property='Opacity' Value='0.4'/></Trigger>"
                + "</ControlTemplate.Triggers>"
                + "</ControlTemplate></Setter.Value></Setter></Style>";
        }

        public static void BuildResources()
        {
            bool light = IsLight();
            string subtleBg = light ? "#F3EBF9" : "#14FFFFFF";
            string subtleHv = light ? "#E6D9F5" : "#2AFFFFFF";
            string subtleBd = light ? "#DDD0ED" : "#1EFFFFFF";
            string ghostHv  = light ? "#EDE4F7" : "#22FFFFFF";
            string navHv    = light ? "#EFE7F8" : "#1AFFFFFF";
            string dangerBg = light ? "#FDECEC" : "#14F87171";
            string dangerHv = light ? "#FAD4D4" : "#33F87171";
            string dangerFg = light ? "#B91C1C" : "#FCA5A5";
            string inputBg  = light ? "#F6F0FA" : "#14FFFFFF";
            string inputBd  = light ? "#D8C7EB" : "#26FFFFFF";
            string scrollBg = light ? "#669F7AEA" : "#55FFFFFF";

            StringBuilder sb = new StringBuilder();
            sb.Append("<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>");
            sb.Append(BtnStyle("BtnPrimary", PrimaryHex, PrimaryHoverHex, "#FFFFFF", "#00000000", 12.5, "14,7", "SemiBold", "Center"));
            sb.Append(BtnStyle("BtnSubtle", subtleBg, subtleHv, TextC, subtleBd, 12.5, "13,7", "Medium", "Center"));
            sb.Append(BtnStyle("BtnGhost", "#00000000", ghostHv, TextC, "#00000000", 12.5, "9,7", "Medium", "Center"));
            sb.Append(BtnStyle("BtnDanger", dangerBg, dangerHv, dangerFg, "#00000000", 12.5, "13,7", "Medium", "Center"));
            sb.Append(BtnStyle("BtnNav", "#00000000", navHv, SubC, "#00000000", 13.5, "12,10", "Medium", "Left"));

            sb.Append("<Style x:Key='Input' TargetType='TextBox'>"
                + "<Setter Property='Background' Value='" + inputBg + "'/>"
                + "<Setter Property='Foreground' Value='" + TextC + "'/>"
                + "<Setter Property='CaretBrush' Value='" + AccentC + "'/>"
                + "<Setter Property='SelectionBrush' Value='" + PrimaryHex + "'/>"
                + "<Setter Property='BorderBrush' Value='" + inputBd + "'/>"
                + "<Setter Property='BorderThickness' Value='1'/>"
                + "<Setter Property='Padding' Value='10,7'/>"
                + "<Setter Property='FontSize' Value='" + F(13) + "'/>"
                + "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>"
                + "<Border x:Name='bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='10'>"
                + "<ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}'/>"
                + "</Border>"
                + "<ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='" + AccentC + "'/></Trigger></ControlTemplate.Triggers>"
                + "</ControlTemplate></Setter.Value></Setter></Style>");

            sb.Append("<Style x:Key='SecretInput' TargetType='PasswordBox'>"
                + "<Setter Property='Background' Value='" + inputBg + "'/>"
                + "<Setter Property='Foreground' Value='" + TextC + "'/>"
                + "<Setter Property='CaretBrush' Value='" + AccentC + "'/>"
                + "<Setter Property='SelectionBrush' Value='" + PrimaryHex + "'/>"
                + "<Setter Property='BorderBrush' Value='" + inputBd + "'/>"
                + "<Setter Property='BorderThickness' Value='1'/>"
                + "<Setter Property='Padding' Value='10,7'/>"
                + "<Setter Property='FontSize' Value='" + F(13) + "'/>"
                + "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='PasswordBox'>"
                + "<Border x:Name='bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='10'>"
                + "<ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}'/>"
                + "</Border>"
                + "<ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='" + AccentC + "'/></Trigger></ControlTemplate.Triggers>"
                + "</ControlTemplate></Setter.Value></Setter></Style>");

            sb.Append("<Style TargetType='ScrollBar'>"
                + "<Setter Property='Width' Value='6'/><Setter Property='Background' Value='Transparent'/>"
                + "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>"
                + "<Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb>"
                + "<Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='" + scrollBg + "' CornerRadius='3' Margin='1'/></ControlTemplate></Thumb.Template>"
                + "</Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");

            sb.Append("</ResourceDictionary>");
            Res = (ResourceDictionary)XamlReader.Parse(sb.ToString());
        }
    }
}
