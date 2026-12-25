using System.Windows.Documents;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using ZXing;
using ZXing.Common;
using System.Text.Encodings.Web;
partial class Box
{
    static BitmapSource QR(string text)
    {
        var p = new BarcodeWriterPixelData { Format = BarcodeFormat.QR_CODE, Options = new ZXing.QrCode.QrCodeEncodingOptions { Width = 500, Height = 500, Margin = 4, CharacterSet = "UTF-8" } }.Write(text);
        return BitmapSource.Create(p.Width, p.Height, 96, 96, PixelFormats.Bgra32, null, p.Pixels, p.Width * 4);
    }
    static string Decode(BitmapSource b)
    {
        var a = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); var stride = a.PixelWidth * 4; var buf = new byte[stride * a.PixelHeight]; a.CopyPixels(buf, stride, 0);
        return new BarcodeReaderGeneric { Options = new DecodingOptions { TryHarder = true } }.Decode(buf, a.PixelWidth, a.PixelHeight, RGBLuminanceSource.BitmapFormat.BGRA32)?.Text ?? "未识别到二维码";
    }
    static string TimeText(string s)
    {
        if (long.TryParse(s, out var v)) return (s.TrimStart('-').Length <= 10 ? DateTimeOffset.FromUnixTimeSeconds(v) : DateTimeOffset.FromUnixTimeMilliseconds(v)).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff zzz");
        var t = DateTimeOffset.Parse(s); return $"秒   {t.ToUnixTimeSeconds()}\n毫秒   {t.ToUnixTimeMilliseconds()}";
    }
    static TreeViewItem Tree(JsonElement v, string name)
    {
        bool obj = v.ValueKind == JsonValueKind.Object, arr = v.ValueKind == JsonValueKind.Array;
        var it = new TreeViewItem { Header = name + "    " + (obj ? "{ }" : arr ? "[ ]" : v.ToString()), Padding = new(3) };
        if (obj || arr)
        {
            it.Items.Add("…"); it.Expanded += (_, e) =>
            {
                if (it.Items.Count == 1 && it.Items[0] is string) { it.Items.Clear(); if (obj) foreach (var p in v.EnumerateObject()) it.Items.Add(Tree(p.Value, p.Name)); else { int i = 0; foreach (var x in v.EnumerateArray()) it.Items.Add(Tree(x, (i++).ToString())); } }
            };
        }
        return it;
    }
    void Texts(int id)
    {
        var a = T(pasted, double.NaN, 182); var b = T("", double.NaN, 210);
        var buttons = new WrapPanel(); var output = V(); var opts = V();
        void Act(string title, Action run) { buttons.Children.Add(Btn(title, () => { try { run(); } catch (Exception e) { Tell(e.Message); } }, buttons.Children.Count == 0).Gap(0, 0, 9, 8)); }
        void Do(string label, Func<string, string> fn) => Act(label, () => b.Text = fn(a.Text));
        var clear = Flat("清空", () => { a.Clear(); b.Clear(); output.Children.Clear(); });
        var top = Split(L("输入", 16, Ink, true), H(Flat("粘贴", () => a.Text = Clipboard.GetText()), clear));
        var copy = H(Flat("用作输入", () => a.Text = b.Text), Flat("复制结果", () => { Copy(b.Text); Tell("已复制"); }), Flat("另存为", () => { if (Save("结果.txt") is string s) File.WriteAllText(s, b.Text); }));
        var result = V(Split(L("结果", 16, Ink, true), copy), b);
        if (id == 18)
        {
            var other = T("", double.NaN, 182);
            Add(Split(Field("原文", a).Gap(0, 0, 10), Field("对照文本", other), -1));
            Act("对比文本", () =>
            {
                var d = new SideBySideDiffBuilder(new DiffPlex.Differ()).BuildDiffModel(a.Text, other.Text, false);
                var rows = V(); TextBlock Line(DiffPiece p) { var l = Note(p.Text ?? " "); l.Background = B(p.Type == ChangeType.Unchanged ? "#FFFFFF" : p.Type == ChangeType.Inserted ? "#D9F8ED" : p.Type == ChangeType.Deleted ? "#FFE2DD" : "#FFF1BD"); return l; }
                for (int i = 0; i < d.OldText.Lines.Count; i++) rows.Children.Add(Split(Line(d.OldText.Lines[i]), Line(d.NewText.Lines[i]), -1));
                output.Children.Clear(); output.Children.Add(PanelOf(rows));
            }); Add(buttons, output); return;
        }
        if (id == 19)
        {
            Do("行去重", s => string.Join("\n", s.ReplaceLineEndings("\n").Split('\n').Distinct()));
            Do("按行排序", s => string.Join("\n", s.ReplaceLineEndings("\n").Split('\n').Order()));
            Do("删除空行", s => string.Join("\n", s.ReplaceLineEndings("\n").Split('\n').Where(l => !string.IsNullOrWhiteSpace(l))));
            Do("整理空格", s => Regex.Replace(s.Trim(), @"[ \t]+", " "));
        }
        if (id == 20)
        {
            void Count() { var x = a.Text; b.Text = $"字符总数     {x.Length}\n中文汉字     {Regex.Matches(x, @"[\u3400-\u9fff]").Count}\n英文单词     {Regex.Matches(x, @"[A-Za-z]+").Count}\n行数     {(x == "" ? 0 : x.ReplaceLineEndings("\n").Split('\n').Length)}\n段落     {(x.Trim() == "" ? 0 : Regex.Split(x.Trim(), @"\r?\n\s*\r?\n").Length)}"; }
            a.TextChanged += (_, _) => Count(); Count();
        }
        if (id == 21)
        {
            var rules = T("", double.NaN, 90); opts.Children.Add(Field("每行一条规则，例如 苹果=>橙子", rules));
            Do("预览替换", s => { foreach (var r in rules.Text.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries)) { var z = r.Split("=>", 2); if (z.Length != 2 || z[0] == "") throw new Exception("请检查替换规则"); s = s.Replace(z[0], z[1]); } return s; });
        }
        if (id == 22) { Do("全大写", s => s.ToUpper()); Do("全小写", s => s.ToLower()); Do("首字母大写", s => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLower())); Do("下划线", s => Regex.Replace(s.Trim(), @"[\s-]+", "_").ToLower()); Do("驼峰", s => Regex.Replace(s.ToLower(), @"[\s_-]+(\w)", m => m.Groups[1].Value.ToUpper())); }
        if (id == 23)
        {
            string[] enc = ["utf-8", "gbk", "utf-16", "utf-16BE", "gb18030"]; var from = C(enc); var to = C(enc); to.SelectedIndex = 1; var names = Note("先选源编码，再打开文件。批处理结果写入各文件旁的 FengBox 目录。"); string[] input = [];
            Encoding Code(string code) => Encoding.GetEncoding(code, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            opts.Children.Add(Row(Field("源编码", from), Field("目标编码", to))); opts.Children.Add(names);
            receive = f => { input = f; names.Text = $"已选 {f.Length} 个文件"; if (f.Length > 0 && new FileInfo(f[0]).Length < 1000000) a.Text = File.ReadAllText(f[0], Code(from.Text)); };
            Act("打开文件", () => receive(Pick())); Act("按目标编码保存文本", () => { var bytes = Code(to.Text).GetBytes(a.Text); if (Save("文本.txt") is string file) File.WriteAllBytes(file, bytes); });
            Act("批量转码", () => { var x = Code(from.Text); var y = Code(to.Text); Batch(Names[23], input, (f, c) => { var bytes = y.GetBytes(File.ReadAllText(f, x)); WriteNew(Unique(Path.Combine(Path.GetDirectoryName(f), "FengBox", Path.GetFileName(f))), s => s.Write(bytes)); }); }); result.Visibility = Visibility.Collapsed;
        }
        if (id == 24)
        {
            var img = new Image { Height = 260 }; output.Children.Add(img); a.Height = 105; b.Height = 75;
            Act("生成二维码", () => img.Source = QR(a.Text));
            receive = fs => { using var m = ReadImage(fs.First()); img.Source = Thumb(m, 1800); b.Text = Decode((BitmapSource)img.Source); };
            Act("从图片识别", () => { var f = Pick(); if (f.Length > 0) receive(f); }); Act("粘贴识别", () => b.Text = Decode(Clipboard.GetImage() ?? throw new Exception("请先复制图片")));
            Act("保存图片", () => { if (img.Source is BitmapSource src && Save("二维码.png") is string p) File.WriteAllBytes(p, Png(src)); }); Act("复制图片", () => { if (img.Source is BitmapSource src) Clipboard.SetImage(src); });
        }
        if (id == 25)
        {
            void Format(bool indent) { var el = JsonDocument.Parse(a.Text).RootElement.Clone(); b.Text = JsonSerializer.Serialize(el, new JsonSerializerOptions { WriteIndented = indent, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }); output.Children.Clear(); Tell("JSON 校验通过"); }
            Act("校验并格式化", () => Format(true)); Act("压缩", () => Format(false)); Act("树状查看", () => { Format(true); var tree = new TreeView { Height = 260 }; tree.Items.Add(Tree(JsonDocument.Parse(a.Text).RootElement.Clone(), "JSON")); output.Children.Add(tree); });
        }
        if (id == 26) { a.Height = 65; if (a.Text == "") a.Text = DateTimeOffset.Now.ToUnixTimeMilliseconds().ToString(); Do("日期 / 时间戳互转", TimeText); Act("当前时间", () => { a.Text = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss"); b.Text = TimeText(a.Text); }); }
        if (id == 27)
        {
            Do("编码", s => Convert.ToBase64String(Encoding.UTF8.GetBytes(s))); Do("解码", s => Encoding.UTF8.GetString(Convert.FromBase64String(s)));
            Act("图片转 Base64", () => { if (Pick().FirstOrDefault() is string f && IsPic(f)) b.Text = Convert.ToBase64String(File.ReadAllBytes(f)); });
            Act("还原为 PNG", () => { using var m = new ImageMagick.MagickImage(Convert.FromBase64String(a.Text.Split(',').Last())); if (Save("图片.png") is string path) File.WriteAllBytes(path, m.ToByteArray(ImageMagick.MagickFormat.Png)); });
        }
        if (id == 28) { Do("URL 编码", Uri.EscapeDataString); Do("URL 解码", Uri.UnescapeDataString); }
        if (id == 29) { a.Text = "10"; a.Height = 44; top = Split(L("生成数量（1–10000）"), L("")); var format = C("D", "N", "B", "P"); var upper = Check("大写"); opts.Children.Add(Row(format, upper)); Do("生成 UUID", s => string.Join("\n", Enumerable.Range(0, N(a, 1, 10000)).Select(_ => { var g = Guid.NewGuid().ToString(format.Text); return upper.IsChecked == true ? g.ToUpper() : g; }))); }
        if (id == 30) { a.Height = 66; var n = C("10", "2", "8", "16"); opts.Children.Add(Field("输入进制", n)); Do("转换", s => string.Join("\n", new[] { 2, 8, 10, 16 }.Select(k => k + " 进制     " + Convert.ToString(Convert.ToInt64(s.Trim(), int.Parse(n.Text)), k)))); }
        if (id == 31)
        {
            var pattern = T(@"\d+"); var repl = T(""); opts.Children.Add(Split(Field("正则表达式", pattern).Gap(0, 0, 12), Field("替换为", repl), -1));
            void Run()
            {
                output.Children.Clear();
                try
                {
                    if (a.Text.Length > 100000 || pattern.Text == "") { b.Text = "请输入表达式及不超过 10 万字符的文本"; return; }
                    var r = new Regex(pattern.Text, RegexOptions.None, TimeSpan.FromMilliseconds(180)); var tb = new TextBlock { TextWrapping = TextWrapping.Wrap }; int pos = 0;
                    foreach (Match m in r.Matches(a.Text).Take(500)) { tb.Inlines.Add(a.Text[pos..m.Index]); tb.Inlines.Add(new Run(m.Value) { Background = B("#FFE285") }); pos = m.Index + m.Length; }
                    tb.Inlines.Add(a.Text[pos..]); output.Children.Add(PanelOf(tb)); b.Text = r.Replace(a.Text, repl.Text);
                }
                catch (Exception e) { b.Text = e.Message; }
            }
            foreach (var t in new[] { a, pattern, repl }) t.TextChanged += (_, _) => Run(); Run();
        }
        Add(PanelOf(V(top, a, opts.Gap(0, 10))), buttons, output, result); if (id == 23) Monitor();
    }
}
