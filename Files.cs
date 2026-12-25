using System.Security.Cryptography;
using Microsoft.VisualBasic.FileIO;
partial class Box
{
    static bool Exists(string s) => File.Exists(s) || Directory.Exists(s);
    static string Hash(string s, string alg = "SHA256")
    {
        using HashAlgorithm h = alg == "MD5" ? MD5.Create() : alg == "SHA1" ? SHA1.Create() : SHA256.Create();
        using var f = File.OpenRead(s); return Convert.ToHexString(h.ComputeHash(f));
    }
    static string Unique(string s)
    {
        if (!Exists(s)) return s;
        for (int i = 1; ; i++) { var p = Path.Combine(Path.GetDirectoryName(s), Path.GetFileNameWithoutExtension(s) + $" ({i})" + Path.GetExtension(s)); if (!Exists(p)) return p; }
    }
    static void WriteNew(string path, Action<Stream> action)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)); var tmp = path + "." + Guid.NewGuid() + ".tmp";
        try { using (var s = new FileStream(tmp, FileMode.CreateNew)) action(s); File.Move(tmp, path); }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    static Change Stamp(string f, string t) { var a = new FileInfo(f); return new(f, t, a.Length, a.LastWriteTimeUtc.Ticks); }
    static void MoveChecked(Change c)
    {
        if (Stamp(c.From, c.To) != c || Exists(c.To)) throw new IOException("文件已变动或目标存在");
        Directory.CreateDirectory(Path.GetDirectoryName(c.To)); File.Move(c.From, c.To);
    }
    void Undo()
    {
        if (busy || !Confirm("仅恢复未改动且原路径没有被占用的文件，继续吗？")) return;
        int n = 0;
        foreach (var c in cfg.Undo.ToArray()) try { MoveChecked(c); cfg.Undo.Remove(c); n++; } catch { }
        Log($"已撤销 {n} 项，跳过 {cfg.Undo.Count} 项"); Go(-5);
    }
    record Entry(string 原路径, string 结果, string 状态) { internal Change change; internal string group; }
    static IEnumerable<string> Walk(string path, bool deep, bool dirs = false)
    {
        if (File.Exists(path)) { yield return path; yield break; }
        var opt = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = deep, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System };
        foreach (var f in Directory.EnumerateFileSystemEntries(path, "*", opt)) if (dirs || !Directory.Exists(f)) yield return f;
    }
    void Files(int id)
    {
        if (id == 7) { Parts(); return; }
        List<string> sources = []; var label = L("拖入文件或文件夹", 13, Muted);
        var deep = Check("包含子目录", id >= 2);
        void AddFiles(string[] f) { sources.AddRange(f.Where(Exists)); sources = sources.Distinct(StringComparer.OrdinalIgnoreCase).ToList(); label.Text = $"已添加 {sources.Count} 项   " + Path.GetFileName(sources.FirstOrDefault()); label.ToolTip = string.Join("\n", sources.Take(30)); }
        receive = AddFiles;
        var grid = Table(272); var info = L("等待预览", 13, Muted);
        var prefix = T("旅行_", 136); var start = T("1", 80); var digits = T("3", 80); var find = T("", 170); var sub = T("", 150); var regex = Check("正则"); var mode = C("前缀 + 序号", "查找替换", "修改日期 + 序号", "原名 + 序号"); mode.Width = 168;
        var rule = C("按扩展名", "按修改月份", "按类型", "自定义扩展名"); var custom = T("jpg,png=照片;pdf,docx=文档", 280); var limit = T("100", 120); var alg = C("SHA256", "MD5", "SHA1");
        var controls = V();
        if (id == 0) { controls.Children.Add(Row(Field("规则", mode), Field("前缀", prefix), Field("起始序号", start), Field("位数", digits))); var extra = Row(Field("查找", find), Field("替换为", sub), regex); extra.Visibility = Visibility.Collapsed; controls.Children.Add(extra); mode.SelectionChanged += (_, _) => extra.Visibility = mode.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed; }
        if (id == 1) controls.Children.Add(Row(Field("在各文件原目录下分类", rule), Field("自定义规则", custom)));
        if (id == 3) controls.Children.Add(Field("最小体积（MB）", limit));
        if (id == 5) controls.Children.Add(Field("算法", alg));
        if (id == 6) controls.Children.Add(Note("依次添加两个文件夹，按相对路径和文件内容对比。"));
        int revision = 0; var run = Btn(id < 2 ? "生成预览" : "开始扫描", () => Scan(), true);
        var reset = Flat("清空", () => { sources.Clear(); label.Text = "拖入文件或文件夹"; grid.ItemsSource = null; info.Text = "等待预览"; });
        var line = Row(Btn("＋ 添加文件夹", () => { if (Folder() is string f) AddFiles([f]); }), Btn("＋ 添加文件", () => AddFiles(Pick())), deep, reset);
        Add(PanelOf(V(line, label, controls.Gap(0, 13))), Split(info, run), PanelOf(grid, 6));
        var actions = Row(Btn("定位目录", () => { if (grid.SelectedItem is Entry e) OpenDir(Path.GetDirectoryName(e.change?.From ?? e.原路径)); }), Btn("复制结果", () => { if (grid.ItemsSource is List<Entry> list) Copy(string.Join("\n", list.Select(x => $"{x.原路径}\t{x.结果}\t{x.状态}"))); }));
        Button apply = null;
        if (id < 2 || id is 2 or 4)
        {
            apply = Btn(id < 2 ? "执行预览中的可用项" : "将选中项移至回收站", () => Apply(), true); actions.Children.Add(apply);
        }
        Add(actions, Note(id is 2 or 4 ? "按 Ctrl 多选。仅手动选择的项目会移至回收站。重复文件每组至少保留一份。" : "双击行可复制结果。扫描将跳过无权限的子目录和系统目录。")); Monitor();
        grid.AutoGeneratingColumn += (_, e) => { if (e.PropertyName == "状态") e.Column.Width = new DataGridLength(138); if (e.PropertyName == "原路径" && id == 0) e.Column.Header = "原文件名"; if (e.PropertyName == "结果" && id == 0) e.Column.Header = "新文件名"; };
        grid.MouseDoubleClick += (_, _) => { if (grid.SelectedItem is Entry e) { Copy(e.结果); Tell("已复制"); } };
        grid.LoadingRow += (_, e) => { if (e.Row.Item is Entry r) e.Row.Foreground = B(r.状态.Contains("冲突") ? "#BE6300" : Ink); };

        void Invalidate() { revision++; grid.ItemsSource = null; info.Text = "等待生成预览"; }
        foreach (var t in new[] { prefix, start, digits, find, sub, limit, custom }) t.TextChanged += (_, _) => Invalidate();
        foreach (var c in new[] { mode, rule, alg }) c.SelectionChanged += (_, _) => Invalidate();
        deep.Click += (_, _) => Invalidate(); regex.Click += (_, _) => Invalidate(); line.AddHandler(Button.ClickEvent, new RoutedEventHandler((_, _) => Invalidate()));
        receive = f => { AddFiles(f); Invalidate(); };
        void Scan()
        {
            if (sources.Count == 0 || id == 6 && (sources.Count != 2 || sources.Any(x => !Directory.Exists(x)))) { Tell("请检查输入项目数量和类型"); return; }
            if (busy) { Tell("已有运行中的任务"); return; }
            int rev = ++revision; grid.ItemsSource = null;
            var paths = sources.ToArray(); var recursive = deep.IsChecked == true; var pattern = find.Text; var replace = sub.Text; var pre = prefix.Text; var kind = mode.SelectedIndex; var type = rule.SelectedIndex; var spec = custom.Text; var hash = alg.Text;
            int number = N(start, 0, 99999999), width = N(digits, 1, 10); long min = N(limit, 0, 1000000) * 1048576L;
            var re = regex.IsChecked == true ? new Regex(pattern, RegexOptions.None, TimeSpan.FromSeconds(1)) : null;
            var rows = new List<Entry>(); info.Text = "正在扫描…";
            Batch(Names[id] + "预览扫描", ["扫描"], (_, ct) =>
            {
                var fs = paths.SelectMany(f => Walk(f, recursive, id == 4)).Distinct(StringComparer.OrdinalIgnoreCase).Select(x => { ct.ThrowIfCancellationRequested(); return x; }).ToArray();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (id == 2)
                {
                    foreach (var g in fs.GroupBy(f => new FileInfo(f).Length).Where(g => g.Count() > 1))
                    {
                        foreach (var a in g.GroupBy(f => { ct.ThrowIfCancellationRequested(); return Hash(f); }).Where(g => g.Count() > 1))
                            foreach (var f in a) rows.Add(new(f, Bytes(g.Key), "重复组 " + a.Key[..8]) { group = a.Key });
                    }
                    return;
                }
                if (id == 6)
                {
                    var sets = paths.Select(dir => Walk(dir, recursive).ToDictionary(f => Path.GetRelativePath(dir, f), StringComparer.OrdinalIgnoreCase)).ToArray();
                    foreach (var k in sets[0].Keys.Union(sets[1].Keys, StringComparer.OrdinalIgnoreCase))
                    {
                        ct.ThrowIfCancellationRequested(); sets[0].TryGetValue(k, out var a); sets[1].TryGetValue(k, out var b);
                        if (a == null || b == null || Hash(a) != Hash(b)) rows.Add(new(a ?? b, k, a == null ? "仅右侧" : b == null ? "仅左侧" : "内容不同"));
                    }
                    return;
                }
                if (id == 3) fs = fs.OrderByDescending(f => new FileInfo(f).Length).ToArray();
                foreach (string f in fs)
                {
                    ct.ThrowIfCancellationRequested(); var fi = new FileInfo(f);
                    if (id == 4) { bool dir = Directory.Exists(f); if (dir ? !Directory.EnumerateFileSystemEntries(f).Any() : fi.Length == 0) rows.Add(new(f, "空", dir ? "文件夹" : "文件")); continue; }
                    if (id == 5) { rows.Add(new(f, Hash(f, hash), hash)); continue; }
                    if (id == 3) { if (fi.Length >= min) rows.Add(new(f, Bytes(fi.Length), "大文件")); continue; }
                    var stem = Path.GetFileNameWithoutExtension(f); var ext = fi.Extension.TrimStart('.').ToLowerInvariant();
                    var num = (number++).ToString("D" + width);
                    string part = id == 0 ? (kind switch { 0 => pre + num, 1 => re == null ? stem.Replace(pattern, replace) : re.Replace(stem, replace), 2 => pre + fi.LastWriteTime.ToString("yyyyMMdd_") + num, _ => pre + stem + "_" + num }) + fi.Extension :
                    type switch { 0 => ext == "" ? "无扩展名" : ext, 1 => fi.LastWriteTime.ToString("yyyy-MM"), 2 => IsPic(f) ? "图片" : ext is "doc" or "docx" or "pdf" or "txt" ? "文档" : ext is "mp4" or "mov" ? "视频" : "其他", _ => spec.Split(';').Select(x => x.Split('=')).FirstOrDefault(x => x.Length == 2 && x[0].Split(',').Contains(ext, StringComparer.OrdinalIgnoreCase))?[1] ?? "其他" };
                    if (part.Length == 0 || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.EndsWith('.') || part.EndsWith(' ') || part is "." or "..") throw new Exception("名称无效");
                    string target = id == 0 ? Path.Combine(fi.DirectoryName, part) : Path.Combine(fi.DirectoryName, part, fi.Name);
                    bool ok = !Exists(target) && seen.Add(target);
                    rows.Add(new(id == 0 ? fi.Name : f, id == 0 ? part : target, ok ? "可用" : "同名冲突") { change = ok ? Stamp(f, target) : null });
                }
            }, "", () => { if (rev != revision) return; if (errors.Count > 0 || pct < 100) { info.Text = errors.FirstOrDefault() ?? "已取消"; return; } grid.ItemsSource = rows; Update($"扫描结束   ·   {rows.Count} 项结果", 100); info.Text = $"{rows.Count} 项结果" + (id < 2 ? $"   ·   可执行 {rows.Count(x => x.change != null)} 项" : ""); }, false);
        }
        void Apply()
        {
            if (busy || grid.ItemsSource is not List<Entry> list) return;
            var todo = id < 2 ? list.Where(e => e.change != null).ToArray() : grid.SelectedItems.Cast<Entry>().ToArray();
            if (todo.Length == 0 || !Confirm(id < 2 ? $"即将移动或重命名 {todo.Length} 项，替换上次撤销记录。继续吗？" : $"确认将选中的 {todo.Length} 项移至回收站？")) return;
            var map = todo.ToDictionary(x => x.change?.From ?? x.原路径); List<Change> undo = [];
            Batch(Names[id], map.Keys.ToArray(), (f, ct) =>
            {
                var r = map[f];
                if (id < 2) { var c = r.change; MoveChecked(c); undo.Add(c with { From = c.To, To = c.From }); return; }
                if (id == 2 && (!list.Any(x => x.group == r.group && !map.ContainsKey(x.原路径) && File.Exists(x.原路径) && Hash(x.原路径) == x.group) || Hash(f) != r.group)) throw new Exception("必须保留一份相同内容");
                if (Directory.Exists(f)) { if (id != 4 || Directory.EnumerateFileSystemEntries(f).Any()) throw new Exception("目录已改变"); FileSystem.DeleteDirectory(f, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); }
                else { if (id == 4 && new FileInfo(f).Length > 0) throw new Exception("文件已改变"); FileSystem.DeleteFile(f, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); }
            }, "", () => { if (undo.Count > 0 && cfg.History) cfg.Undo = undo; Persist(); Invalidate(); }, false);
        }
    }
    void Parts()
    {
        string[] fs = []; var size = T("100", 120); var msg = Note("选择一个文件进行分割，或选择分割生成的 .parts 清单进行合并。");
        receive = f => { fs = f; msg.Text = string.Join("\n", f); };
        Add(PanelOf(V(Row(Btn("选择文件", () => receive(Pick())), Field("每卷 MB", size)), msg)), Btn("开始处理", () =>
        {
            if (fs.Length != 1) { Tell("请选择一个文件或清单"); return; }
            long bytes = N(size, 1, 100000) * 1048576L;
            Batch(Names[7], fs, (f, ct) => SplitMerge(f, bytes, ct), Path.GetDirectoryName(fs[0]), null, false);
        }, true)); Monitor();
    }
    static void SplitMerge(string f, long bytes, CancellationToken ct)
    {
        if (f.EndsWith(".parts"))
        {
            var manifest = File.ReadAllLines(f); int n = int.Parse(manifest[0]); if (n < 0 || n > 1000000) throw new Exception("清单无效");
            var output = Unique(f[..^6]); var tmp = output + "." + Guid.NewGuid();
            try
            {
                using (var s = File.Create(tmp)) for (int i = 0; i < n; i++) { ct.ThrowIfCancellationRequested(); using var part = File.OpenRead(f + $".{i:D5}"); part.CopyTo(s); }
                if (Hash(tmp) != manifest[1]) throw new Exception("合并校验失败"); File.Move(tmp, output);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        else
        {
            using var s = File.OpenRead(f); var data = new byte[1024 * 1024]; int i = 0;
            while (s.Position < s.Length) { ct.ThrowIfCancellationRequested(); WriteNew(f + $".parts.{i++:D5}", o => { long left = bytes; while (left > 0) { int n = s.Read(data, 0, (int)Math.Min(left, data.Length)); if (n == 0) break; left -= n; o.Write(data, 0, n); } }); }
            WriteNew(f + ".parts", o => o.Write(Encoding.UTF8.GetBytes(i + "\n" + Hash(f))));
        }
    }
}



