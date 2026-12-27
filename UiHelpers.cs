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
        public static ResourceDictionary Res;

        public const string TextC = "#F6ECF8";
        public const string SubC = "#B9A0C3";
        public const string AccentC = "#E879F9";
        public static readonly FontFamily IconFont = new FontFamily("Segoe MDL2 Assets");

        public static double FS(double s) { return Math.Round(s * Scale, 1); }

        public static Color ColorFromHex(string hex)
        {
            try { return (Color)ColorConverter.ConvertFromString(hex); }
            catch { return Color.FromRgb(0x34, 0x15, 0x39); }
        }

        public static SolidColorBrush Hex(string hex) { return new SolidColorBrush(ColorFromHex(hex)); }

        public static SolidColorBrush HexA(string hex, byte alpha)
        {
            Color c = ColorFromHex(hex);
            return new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
        }

        // Fondo de los mosaicos: es lo UNICO que se vuelve translucido.
        public static Brush TileBrush()
        {
            if (!Transparent) return Hex("#43194A");
            byte a = (byte)Math.Max(20, Math.Min(250, (int)(CardAlpha * 255)));
            return new SolidColorBrush(Color.FromArgb(a, 0x2A, 0x0E, 0x30));
        }

        public static Brush WindowBrush()
        {
            if (!Transparent) return Hex("#341539");
            return new SolidColorBrush(Color.FromArgb(0x14, 0x34, 0x15, 0x39));
        }

        public static void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        // ---------- Elementos basicos ----------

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
            b.BorderBrush = HexA("#FFFFFF", 26);
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(radius);
            b.Padding = padding;
            return b;
        }

        // Superficie sutil dentro de un mosaico (adapta su color al fondo).
        public static Border Surface(Thickness padding, double radius)
        {
            Border b = new Border();
            b.Background = HexA("#FFFFFF", 16);
            b.CornerRadius = new CornerRadius(radius);
            b.Padding = padding;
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
                track.Background = v ? Hex("#C026D3") : HexA("#FFFFFF", 55);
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
                b.Background = on ? HexA(AccentC, 75) : HexA("#FFFFFF", 20);
                b.BorderBrush = on ? Hex(AccentC) : HexA("#FFFFFF", 30);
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
            StringBuilder sb = new StringBuilder();
            sb.Append("<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>");
            sb.Append(BtnStyle("BtnPrimary", "#C026D3", "#D946EF", "#FFFFFF", "#00000000", 12.5, "14,7", "SemiBold", "Center"));
            sb.Append(BtnStyle("BtnSubtle", "#14FFFFFF", "#2AFFFFFF", TextC, "#1EFFFFFF", 12.5, "13,7", "Medium", "Center"));
            sb.Append(BtnStyle("BtnGhost", "#00000000", "#22FFFFFF", TextC, "#00000000", 12.5, "9,7", "Medium", "Center"));
            sb.Append(BtnStyle("BtnDanger", "#14F87171", "#33F87171", "#FCA5A5", "#00000000", 12.5, "13,7", "Medium", "Center"));
            sb.Append(BtnStyle("BtnNav", "#00000000", "#1AFFFFFF", SubC, "#00000000", 13.5, "12,10", "Medium", "Left"));

            sb.Append("<Style x:Key='Input' TargetType='TextBox'>"
                + "<Setter Property='Background' Value='#14FFFFFF'/>"
                + "<Setter Property='Foreground' Value='" + TextC + "'/>"
                + "<Setter Property='CaretBrush' Value='#F0ABFC'/>"
                + "<Setter Property='SelectionBrush' Value='#C026D3'/>"
                + "<Setter Property='BorderBrush' Value='#26FFFFFF'/>"
                + "<Setter Property='BorderThickness' Value='1'/>"
                + "<Setter Property='Padding' Value='10,7'/>"
                + "<Setter Property='FontSize' Value='" + F(13) + "'/>"
                + "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>"
                + "<Border x:Name='bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='10'>"
                + "<ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}'/>"
                + "</Border>"
                + "<ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='" + AccentC + "'/></Trigger></ControlTemplate.Triggers>"
                + "</ControlTemplate></Setter.Value></Setter></Style>");

            sb.Append("<Style TargetType='ScrollBar'>"
                + "<Setter Property='Width' Value='6'/><Setter Property='Background' Value='Transparent'/>"
                + "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>"
                + "<Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb>"
                + "<Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#55FFFFFF' CornerRadius='3' Margin='1'/></ControlTemplate></Thumb.Template>"
                + "</Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");

            sb.Append("</ResourceDictionary>");
            Res = (ResourceDictionary)XamlReader.Parse(sb.ToString());
        }
    }
}
