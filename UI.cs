global using System;
global using System.Linq;
global using System.Collections.Generic;
global using System.IO;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Controls.Primitives;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Windows.Input;
global using System.Threading;
global using System.Threading.Tasks;
global using System.Text;
global using System.Text.RegularExpressions;
global using System.Text.Json;
global using System.Diagnostics;
global using System.Runtime.InteropServices;
global using System.Windows.Interop;
global using F = System.Windows.Forms;
global using D = System.Drawing;
global using static UI;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

static class UI
{
    public const string Blue = "#2868EF", Ink = "#13294B", Muted = "#627797", Line = "#DFE8F6", Pale = "#E7F0FF";
    public static Color Col(string s) => (Color)ColorConverter.ConvertFromString(s);
    public static SolidColorBrush B(string s) => new(Col(s));
    public static LinearGradientBrush Fade(string a, string b, double angle = 35) => new(Col(a), Col(b), angle);
    public static T Gap<T>(this T o, double x = 0, double y = 0, double r = 0, double b = 0) where T : FrameworkElement { o.Margin = new(x, y, r, b); return o; }
    public static TextBlock L(string s, double n = 14, string c = Ink, bool bold = false) => new() { Text = s, FontSize = n, Foreground = B(c), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    public static TextBlock Note(string s) { var l = L(s, 13, Muted); l.TextWrapping = TextWrapping.Wrap; l.LineHeight = 23; return l; }
    public static TextBlock I(int code, double size = 17, string color = Muted) { var i = L(char.ConvertFromUtf32(code), size, color); i.FontFamily = new("Segoe Fluent Icons, Segoe MDL2 Assets"); return i; }
    public static StackPanel V(params UIElement[] items) { var s = new StackPanel(); foreach (var i in items) s.Children.Add(i); return s; }
    public static StackPanel H(params UIElement[] items) { var s = V(items); s.Orientation = Orientation.Horizontal; return s; }
    public static WrapPanel Row(params FrameworkElement[] items) { var r = new WrapPanel(); foreach (var i in items) r.Children.Add(i.Gap(0, 0, 10, 9)); return r; }
    public static Grid Split(UIElement left, UIElement right, double w = 0)
    {
        var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new() { Width = w == 0 ? GridLength.Auto : w < 0 ? new(-w, GridUnitType.Star) : new(w) });
        g.Children.Add(left); Grid.SetColumn(right, 1); g.Children.Add(right); return g;
    }
    public static Border PanelOf(UIElement child, double pad = 18, string bg = "#FFFFFF", double rad = 14) => new() { Child = child, Background = B(bg), Padding = new(pad), CornerRadius = new(rad), BorderBrush = B(Line), BorderThickness = new(1) };
    public static Button Btn(object s, Action click, bool primary = false)
    {
        var b = new Button { Content = s }; if (primary) { b.Background = Fade("#3985FF", "#215CE7"); b.Foreground = Brushes.White; b.BorderThickness = new(0); b.FontWeight = FontWeights.SemiBold; }
        b.Click += (_, _) => click(); return b;
    }
    public static Button Flat(object s, Action click) { var b = Btn(s, click); b.Background = Brushes.Transparent; b.BorderThickness = new(0); b.Foreground = B(Blue); b.Padding = new(8, 6, 8, 6); return b; }
    public static TextBox T(string s = "", double width = double.NaN, double height = 0)
    {
        var t = new TextBox { Text = s, Width = width, MinHeight = 36 };
        if (height > 0) { t.Height = height; t.TextWrapping = TextWrapping.Wrap; t.AcceptsReturn = true; t.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; t.VerticalContentAlignment = VerticalAlignment.Top; }
        return t;
    }
    public static ComboBox C(params string[] s) => new() { ItemsSource = s, SelectedIndex = 0, MinWidth = 105 };
    public static CheckBox Check(string s, bool on = false) => new() { Content = s, IsChecked = on, MinHeight = 34 };
    public static FrameworkElement Field(string s, FrameworkElement e) => V(L(s, 13, Muted).Gap(0, 0, 0, 6), e);
    public static int N(TextBox t, int min = 1, int max = 50000) => int.TryParse(t.Text, out var n) && n >= min && n <= max ? n : throw new Exception($"请输入 {min} 到 {max} 之间的整数");
    public static string[] Pick(string filter = "所有文件|*.*")
    {
        var d = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Filter = filter }; return d.ShowDialog() == true ? d.FileNames : [];
    }
    public static string Folder() { var d = new Microsoft.Win32.OpenFolderDialog(); return d.ShowDialog() == true ? d.FolderName : null; }
    public static string Save(string name) { var d = new Microsoft.Win32.SaveFileDialog { FileName = name, DefaultExt = Path.GetExtension(name) }; return d.ShowDialog() == true ? d.FileName : null; }
    public static void OpenDir(string path) { if (Directory.Exists(path)) Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path } }); }
    public static string Bytes(long n) => n < 1024 ? n + " B" : n < 1048576 ? $"{n / 1024d:0.#} KB" : $"{n / 1048576d:0.##} MB";
    public static void Copy(string text) { if (text.Length > 0) Clipboard.SetText(text); }
    public static BitmapSource Bitmap(byte[] data) { using var ms = new MemoryStream(data); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = ms; b.EndInit(); b.Freeze(); return b; }
    public static byte[] Png(BitmapSource b) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var ms = new MemoryStream(); e.Save(ms); return ms.ToArray(); }
    public static RenderTargetBitmap Render(FrameworkElement e, int w, int h)
    {
        e.Measure(new(w, h)); e.Arrange(new Rect(0, 0, w, h)); e.UpdateLayout();
        var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(e); return b;
    }
    public static void Appear(FrameworkElement e)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(.25, 1, TimeSpan.FromMilliseconds(165)));
        var t = new TranslateTransform(); e.RenderTransform = t; t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6, 0, TimeSpan.FromMilliseconds(185)) { EasingFunction = new QuadraticEase() });
    }
    public static DataGrid Table(double h = 305) => new() { Height = h, IsReadOnly = true, CanUserAddRows = false, SelectionMode = DataGridSelectionMode.Extended, ColumnWidth = new DataGridLength(1, DataGridLengthUnitType.Star) };
    public static FrameworkElement Art(bool mini = false)
    {
        var c = new Canvas { Width = 320, Height = 190 };
        void Path(string d, string a, string b, double angle = 70) { c.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(d), Fill = Fade(a, b, angle) }); }
        void Box(string a, string b) { Path("M52,84 L150,46 Q160,42 170,46 L268,84 165,133 52,84", a, b); }
        if (!mini)
        {
            Path("M18,69 Q71,28 145,62 T319,40 L320,186 H0 Z", "#EBF6FF", "#CFE4FF");
            Path("M85,159 C90,134 287,142 288,162 C293,187 80,187 85,159", "#CDDEFF", "#A3C7FC");
            Box("#245BCE", "#80C8FF");
            Path("M139,92 L166,24 Q169,16 177,19 L202,27 209,40 256,57 Q264,60 260,69 L231,127Z", "#FFE486", "#FFAC27");
            Path("M85,117 L72,53 Q71,45 79,43 L150,26 Q157,25 159,32 L179,108Z", "#FFFFFF", "#95C4FF");
            Path("M91,104 L82,57 150,40 165,98Z", "#69CAFF", "#3270EF");
            Path("M90,94 L111,65 133,80 148,62 168,94Z", "#FFFFFF", "#ABDEFF");
            Path("M150,104 L181,53 Q185,46 193,49 L242,76 221,132Z", "#FFFFFF", "#D1E6FF");
            Path("M184,70 L219,88 216,94 181,76Z M176,82 L205,97 202,103 173,88Z", "#92BEFF", "#609AFA");
            Path("M49,28 l4,10 10,4 -10,4 -4,10 -4,-10 -10,-4 10,-4Z M277,21 l3,7 7,3 -7,3 -3,7 -3,-7 -7,-3 7,-3Z", "#80D7FF", "#2F76FF");
        }
        else Path("M52,50 L160,2 268,50 160,104Z", "#8DE3FF", "#448BFF");
        Path(mini ? "M52,50 L160,104 V190 L52,140Z" : "M52,84 L160,122 V184 L64,151 Q58,149 57,143Z", "#74CDFF", "#2266F9");
        Path(mini ? "M160,104 L268,50 268,140 160,190Z" : "M160,122 L268,84 262,143 Q261,150 254,152 L160,184Z", "#4DABFF", "#184DD9");
        if (!mini) Path("M93,114 L124,125 V148 L93,137Z", "#F7FDFF", "#D5EBFF");
        return new Viewbox { Child = c, Width = mini ? 54 : 289, Height = mini ? 32 : 170 };
    }
}
