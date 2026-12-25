using System.Windows.Threading;
class Settings
{
    public List<int> Stars { get; set; } = [8, 0, 34, 32, 2, 24, 33, 25];
    public List<int> Recent { get; set; } = [];
    public List<string> Log { get; set; } = [];
    public List<Change> Undo { get; set; } = [];
    public Dictionary<string, Recipe> Recipes { get; set; } = new();
    public int Key { get; set; } = 1;
    public bool Watch { get; set; }
    public string DisplayName { get; set; } = "";
    public bool History { get; set; } = true;
}
partial class Box : Window
{
    static string[] Names = "批量重命名 文件分类整理 重复文件查找 大文件查找 空文件及文件夹 文件校验 文件夹对比 文件分割合并 图片压缩 格式转换 调整尺寸 图片裁剪 添加水印 图片拼接 旋转翻转 图片信息 清除图片隐私 屏幕取色器 文本对比 文本整理 字数统计 批量文本替换 大小写转换 文本编码转换 二维码 JSON格式化 时间戳转换 Base64编解码 URL编解码 UUID生成 进制转换 正则表达式 截图与标注 剪贴板 PDF合并拆分 全局快捷搜索 视频提取音频 视频格式转换 视频压缩 视频剪切 视频合并 视频转GIF GIF转视频 视频去声音 视频替换音频 视频截图 旋转与翻转 视频倍速 视频添加水印 视频信息查看 字幕处理 音频格式转换 音频剪切 音频合并 音频压缩 音量调整 音量标准化 淡入淡出 音频倍速 音频信息编辑 静音片段处理".Split();
    static string[] Aliases = "plcmm.rename wjfl.organize cfwj.file.查重.dedupe dwj.large kwj.empty wjjy.hash.sha256.md5 wjjdb.compare wjfg.split tpys.compress gszh.format.webp.jpg.png.ico tzcc.resize tpcj.crop tjsy.watermark tppj.join xzfz.rotate tpxx.exif qctpys.gps pmqsq.color.hex.rgb wbdb.diff wbzl.clean.zl.去重 zstj.count plwbth.replace dxxzh.case wbbmzh.gbk.utf8 ewm.qr json.gsh sjc.timestamp base64 url uuid jzzh.hex zzbds.regex jtybz.screenshot jtb.clipboard pdf.hb.cf qjkjss.search sptqyp.extract.mp3 spgszh.mp4.mov.mkv.avi.webm spys.compress spjq.cut.spcj sphb.merge spzgif gifzsp.mp4 spqsy.mute.静音 spthyp.replace spjt.png.cover.封面 spxzfz.rotate spbs.speed sptjsy.watermark spxxck.probe.码率 zmcl.srt.subtitle.字幕提取 ypgszh.mp3.flac.wav.aac.m4a.ogg ypjq.cut yphb.merge ypys.compress yltz.volume ylbzh.loudnorm drdc.fade ypbs.speed ypxxbj.tag.封面 jypdcl.silence".Split();
    static string[] Cats = "文件工具 图片工具 文本工具 开发工具 PDF工具 截图与标注 剪贴板 音视频中心".Split();
    static int Cat(int i) => i >= 36 ? 7 : i < 8 ? 0 : i < 18 ? 1 : i < 25 ? 2 : i < 32 ? 3 : i == 34 ? 4 : i == 32 ? 5 : 6;
    static int[] Symbols = [0xe8ac, 0xe8b7, 0xe8c8, 0xe9d9, 0xe74d, 0xe73e, 0xe8b4, 0xe8a4, 0xeb9f, 0xe8ab, 0xe740, 0xe7a8, 0xe8d2, 0xe80a, 0xe7ad, 0xe946, 0xe72e, 0xe790, 0xe8b4, 0xe75c, 0xe8d2, 0xe8ab, 0xe8d2, 0xe943, 0xed14, 0xe943, 0xe823, 0xe8a5, 0xe71b, 0xe8c8, 0xe8ef, 0xe721, 0xe722, 0xe77f, 0xea90, 0xe721, 0xe8d6, 0xe8ab, 0xe740, 0xe8c6, 0xe8c8, 0xe8b2, 0xe714, 0xe74f, 0xe8ab, 0xe722, 0xe7ad, 0xe916, 0xe790, 0xe946, 0xe8bd, 0xe8ab, 0xe8c6, 0xe8c8, 0xe740, 0xe767, 0xe9d9, 0xe9d9, 0xe916, 0xe70f, 0xe74f];
    static string[] Colors = ["#3173F2", "#0A9E92", "#8153D6", "#5465D9", "#E25465", "#217DE8", "#8B62DB", "#446DED"];
    readonly Grid root = new(); readonly StackPanel nav = new(); readonly StackPanel body = V(); readonly ScrollViewer sc = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly TextBlock toast = L("", 13, "#FFFFFF"); readonly DispatcherTimer fade = new() { Interval = TimeSpan.FromSeconds(4) };
    readonly string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FengBox");
    string Config => Path.Combine(home, "settings.json");
    Settings cfg = new(); int page = -1; bool test; Action<string[]> receive; Action leave;
    TextBox search; string pasted = ""; List<string> temp = [];
    [STAThread]
    static int Main(string[] args)
    {
        bool testing = args.SequenceEqual(new[] { "--test" });
        using var mutex = new Mutex(true, testing ? "FengBox.Tests" : "FengBox.Desktop", out var first);
        if (!first) { F.MessageBox.Show("FengBox 已在运行。"); return 0; }
        var app = new Application(); app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/FengBox;component/Theme.xaml", UriKind.Relative) });
        app.DispatcherUnhandledException += (_, e) => { if (testing) { File.WriteAllText("failure.txt", e.Exception.ToString()); Environment.Exit(2); } e.Handled = true; MessageBox.Show(e.Exception.Message, "FengBox"); };
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var b = new Box(testing); if (testing) b.Loaded += async (_, _) => await b.Test();
        return app.Run(b);
    }
    Box(bool testing)
    {
        test = testing; if (test) home = Path.Combine(Path.GetFullPath("sandbox"), Guid.NewGuid().ToString());
        Directory.CreateDirectory(home);
        try { if (File.Exists(Config)) cfg = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Config)) ?? new(); } catch { }
        Title = "FengBox   枫工具箱"; Width = 1210; Height = 842; MinWidth = 960; MinHeight = 650; WindowStartupLocation = WindowStartupLocation.CenterScreen; Width = Math.Min(Width, SystemParameters.WorkArea.Width); Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        FontFamily = new("Microsoft YaHei UI"); FontSize = 14; Foreground = B(Ink); Background = B("#F5F8FE"); UseLayoutRounding = true;
        var side = new DockPanel { Background = Fade("#E7F0FF", "#F0F5FE", 83) };
        var brand = H(Art(true), L("FengBox", 21, Ink, true), L("枫工具箱", 11, Muted).Gap(6, 4)).Gap(2, 21, 0, 21);
        DockPanel.SetDock(brand, Dock.Top); side.Children.Add(brand);
        var set = Nav("设置", 0xe713, -6); DockPanel.SetDock(set, Dock.Bottom); side.Children.Add(set);
        side.Children.Add(new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        root.ColumnDefinitions.Add(new() { Width = new(212) }); root.ColumnDefinitions.Add(new());
        root.Children.Add(side); sc.Content = body; body.Margin = new(29, 24, 29, 28); Grid.SetColumn(sc, 1); root.Children.Add(sc);
        var pop = PanelOf(toast, 12, "#18365D", 10); pop.HorizontalAlignment = HorizontalAlignment.Center; pop.VerticalAlignment = VerticalAlignment.Bottom; pop.MaxWidth = 700; pop.Margin = new(0, 0, 0, 18); pop.Visibility = Visibility.Collapsed;
        Grid.SetColumn(pop, 1); root.Children.Add(pop); fade.Tick += (_, _) => { pop.Visibility = Visibility.Collapsed; fade.Stop(); };
        root.Background = Background; Content = root; AllowDrop = true;
        PreviewDragOver += (_, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.Copy; e.Handled = true; } };
        PreviewDrop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] fs) { e.Handled = true; if (receive != null) receive(fs); else Suggest(fs); } };
        PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.K) { Go(-1); search.Focus(); e.Handled = true; }
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.V && page == -1) { e.Handled = true; Paste(); }
            if (e.Key == Key.Escape && page != -1) Go(-1);
        };
        SourceInitialized += (_, _) => { if (!test) Register(); };
        Closing += (_, e) => { if (busy) { Tell("请先取消或等待当前任务完成"); e.Cancel = true; } };
        Closed += (_, _) => { leave?.Invoke(); Persist(); foreach (var f in temp) try { File.Delete(f); } catch { } };
        Go(-1);
    }
    void Tell(string msg) { if (test) return; toast.Text = msg; ((Border)toast.Parent).Visibility = Visibility.Visible; fade.Stop(); fade.Start(); }
    void Persist() { File.WriteAllText(Config + ".tmp", JsonSerializer.Serialize(cfg)); File.Move(Config + ".tmp", Config, true); }
    void Log(string s) { if (cfg.History) { cfg.Log.Insert(0, DateTime.Now.ToString("MM-dd  HH:mm   ·   ") + s); cfg.Log = cfg.Log.Take(100).ToList(); } Persist(); }
    Button Nav(string name, int icon, int id)
    {
        bool sel = page == id || (page >= 0 && id == 10 + Cat(page) + 100);
        var b = Flat(H(I(icon, 17, sel ? Blue : Muted), L(name, 14, sel ? Blue : Ink, sel).Gap(14)), () => Go(id));
        b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new(16, 10, 4, 10); if (sel) b.Background = B("#D3E5FF"); return b.Gap(12, 1, 12, 1);
    }
    void Add(params FrameworkElement[] es) { foreach (var e in es) { body.Children.Add(e); var m = e.Margin; e.Margin = new(m.Left, m.Top, m.Right, m.Bottom + 15); } }
    void Head(string s, FrameworkElement end = null) { Add(Split(L(s, 26, Ink, true), end ?? L(""))); }
    void Go(int id, string[] files = null, string input = "")
    {
        leave?.Invoke(); leave = null; receive = null; page = id; pasted = input; sc.ScrollToTop(); body.Children.Clear(); nav.Children.Clear();
        void A(string n, int i, int x) => nav.Children.Add(Nav(n, i, x));
        A("首页", 0xe80f, -1); A("我的收藏", 0xe734, -2); A("最近使用", 0xe823, -3);
        nav.Children.Add(L("工具分类", 12, Muted).Gap(27, 16, 0, 6));
        int[] ic = [0xe8b7, 0xeb9f, 0xe8d2, 0xe943, 0xea90, 0xe722, 0xe77f];
        for (int j = 0; j < 7; j++) { if (j == 2) A("音视频中心", 0xe714, 117); A(Cats[j], ic[j], j < 4 ? 110 + j : j == 4 ? 34 : j == 5 ? 32 : 33); }
        nav.Children.Add(new Border { Height = 1, Background = B("#D5E2F5") }.Gap(23, 12, 23, 12)); A(busy ? "任务中心  ·  运行中" : "任务中心", 0xe9f5, -4); A("操作历史", 0xe81c, -5);
        if (id == -1) Home();
        else if (id == 117) MediaCenter();
        else if (id == -2 || id == -3 || id >= 110)
        {
            Head(id == -2 ? "我的收藏" : id == -3 ? "最近使用" : Cats[id - 110]);
            Add(Cards(id == -2 ? cfg.Stars : id == -3 ? cfg.Recent : Enumerable.Range(0, Names.Length).Where(i => Cat(i) == id - 110 && i != 35)));
        }
        else if (id < 0) Manage(id);
        else
        {
            if (cfg.History) { cfg.Recent.Remove(id); cfg.Recent.Insert(0, id); }
            var star = Flat(I(cfg.Stars.Contains(id) ? 0xe735 : 0xe734, 20, Blue), () => { });
            star.Click += (_, _) => { if (!cfg.Stars.Remove(id)) cfg.Stars.Add(id); star.Content = I(cfg.Stars.Contains(id) ? 0xe735 : 0xe734, 20, Blue); Persist(); };
            Add(Split(H(Flat(I(0xe72b), () => Go(-1)), L(Names[id], 25, Ink, true).Gap(6, 0, 8), star), Flat("搜索工具   Ctrl K", () => { Go(-1); search.Focus(); })));
            if (id >= 36) MediaTool(id); else if (id < 8) Files(id); else if (id < 17) Pictures(id); else if (id == 17) Picker(); else if (id < 32) Texts(id); else if (id == 32) Shot(); else if (id == 33) Clips(); else if (id == 34) Pdf(); else Manage(-6);
            if (files?.Length > 0) receive?.Invoke(files);
        }
        if (!test) Appear(body);
    }
    FrameworkElement Cards(IEnumerable<int> ids)
    {
        var grid = new UniformGrid { Columns = page == 117 && ActualWidth >= 1150 ? 5 : ActualWidth > 0 && ActualWidth < 1100 ? 3 : 4 }; foreach (var n in ids.Distinct())
        {
            string col = n >= 51 ? "#0A9E92" : Colors[Cat(n)]; var icon = new Border { Width = 38, Height = 38, Background = Fade(col, "#91BCFF", 65), CornerRadius = new(11), Child = I(Symbols[n], 20, "#FFFFFF") }; icon.Child.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
            var b = Btn(Names[n], () => Go(n));
            var d = new DockPanel(); d.Children.Add(icon); d.Children.Add(L(Names[n], 14, Ink, true).Gap(9)); b.Content = d; b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.ToolTip = Names[n]; b.Padding = page == 117 ? new(11, 13, 6, 13) : new(14, 17, 7, 17); grid.Children.Add(b.Gap(0, 0, 12, 12));
        }
        return grid.Children.Count == 0 ? Note("暂无记录。打开工具后，点标题旁的星标即可收藏。") : grid.Gap(0, 0, -12);
    }
    static string Greeting(string name) => string.IsNullOrWhiteSpace(name) ? "欢迎使用 FengBox" : "你好，" + name.Trim();
    void Home()
    {
        Head(Greeting(cfg.DisplayName), Flat(H(I(0xe721, 15, Blue), L("  全局搜索", 13, Blue)), () => Go(35)));
        search = T(); search.Height = 48; search.Padding = new(42, 9, 75, 9); search.FontSize = 16;
        var hint = L("搜索工具、拼音首字母或关键词", 15, Muted).Gap(46); var bar = new Grid(); bar.Children.Add(search);
        var dec = Split(H(I(0xe721).Gap(15)), L("Ctrl K", 13, Muted, true).Gap(0, 0, 18)); dec.IsHitTestVisible = hint.IsHitTestVisible = false; bar.Children.Add(hint); bar.Children.Add(dec);
        var main = V(); var result = V(); Add(bar, main, result);
        var hero = PanelOf(Split(V(L("拖入文件，即刻处理", 24, Ink, true), L("也可以按 Ctrl + V 粘贴图片或文本", 14, Muted).Gap(0, 8, 0, 19), H(Btn("选择文件", () => Suggest(Pick()), true), Flat("粘贴内容", Paste).Gap(12))).Gap(16, 18), Art()), 15);
        hero.Background = Fade("#E8F3FF", "#D0E5FF"); hero.BorderBrush = B("#BBD6FF"); main.Children.Add(hero);
        main.Children.Add(Split(L("常用工具", 18, Ink, true), Flat("管理收藏  ›", () => Go(-2))).Gap(0, 21, 0, 12));
        main.Children.Add(Cards(cfg.Stars.Take(8)));
        main.Children.Add(L("最近使用", 18, Ink, true).Gap(0, 10, 0, 12));
        main.Children.Add(cfg.Recent.Count > 0 ? Cards(cfg.Recent.Take(4)) : PanelOf(Note("打开过的工具会显示在这里。按 Ctrl + K 可随时返回搜索。")));
        int[] found = [];
        search.TextChanged += (_, _) =>
        {
            var q = search.Text.Trim().ToLowerInvariant(); hint.Visibility = main.Visibility = q == "" ? Visibility.Visible : Visibility.Collapsed; result.Children.Clear();
            if (q != "") { found = Enumerable.Range(0, Names.Length).Where(i => (Names[i] + " " + Aliases[i]).ToLowerInvariant().Contains(q)).ToArray(); result.Children.Add(found.Length == 0 ? Note("没有找到对应工具，试试「图片」或「PDF」。") : Cards(found)); }
        };
        search.KeyDown += (_, e) => { if (e.Key == Key.Enter && found.Length > 0) Go(found[0]); };
    }
    void Paste()
    {
        if (Clipboard.ContainsFileDropList()) Suggest(Clipboard.GetFileDropList().Cast<string>().ToArray());
        else if (Clipboard.ContainsImage()) { string f = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png"); File.WriteAllBytes(f, Png(Clipboard.GetImage())); temp.Add(f); Suggest([f]); }
        else if (Clipboard.ContainsText()) { var t = Clipboard.GetText(); Suggest([], t); } else Tell("未发现可处理的内容");
    }
    void Suggest(string[] files, string text = "")
    {
        if (files.Length == 0 && text == "") return;
        Go(-1); body.Children.Clear(); Head("选择处理方式", Flat("返回首页", () => Go(-1)));
        Add(Note(text != "" ? $"已粘贴 {text.Length} 个字符" : $"已选择 {files.Length} 项   ·   {Path.GetFileName(files[0])}"));
        int[] ids = text != "" ? (Regex.IsMatch(text, @"^\d{10}(\d{3})?$") ? [26, 30, 24] : text.TrimStart().StartsWith("{") || text.TrimStart().StartsWith("[") ? [25, 19, 20, 24] : [24, 19, 20, 21, 22, 27, 28, 31, 25]) : files.All(IsVideo) ? (files.All(x => Ext(x) == "gif") ? [42, 41, 45, 49] : [36, 37, 38, 39, 40, 41, 43, 44, 45, 46, 47, 48, 49, 50]) : files.All(IsAudio) ? [51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 49] : files.All(IsPic) ? [8, 9, 10, 11, 12, 13, 14, 15, 16, 24, 0, 5] : files.All(x => x.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) ? [34, 0, 5] : files.All(Directory.Exists) ? [1, 2, 3, 4, 6, 0] : [0, 1, 2, 3, 5, 7, 23];
        if (files.Length > 0 && files.All(IsMedia) && !MediaReady) { MissingKit(); return; }
        var r = new WrapPanel(); foreach (int i in ids) r.Children.Add(Btn(Names[i], () => Go(i, files, text)).Gap(0, 0, 10, 10)); Add(r);
    }
}




