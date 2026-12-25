using ImageMagick;
record Recipe(int Format, int Quality, int Width, int Height, int Target, bool Strip, bool Scale);
partial class Box
{
    static readonly string[] fmts = ["jpg", "png", "webp", "bmp", "ico"];
    static bool IsPic(string f) => fmts.Concat(["jpeg"]).Contains(Path.GetExtension(f).TrimStart('.').ToLowerInvariant());
    static MagickImage ReadImage(string f)
    {
        if (f == null || !IsPic(f) || !File.Exists(f)) throw new Exception("不支持的图片");
        var bytes = File.ReadAllBytes(f); if (Path.GetExtension(f).ToLowerInvariant() == ".ico") return new MagickImage(bytes, MagickFormat.Ico); var info = new MagickImageInfo(bytes);
        if (info.Format is not (MagickFormat.Jpeg or MagickFormat.Png or MagickFormat.WebP or MagickFormat.Bmp or MagickFormat.Ico or MagickFormat.Bmp3 or MagickFormat.Png24 or MagickFormat.Png32 or MagickFormat.Png8) || info.Width * (double)info.Height > 60000000) throw new Exception("图片超出范围");
        var m = new MagickImage(bytes); m.AutoOrient(); return m;
    }
    static BitmapSource Thumb(IMagickImage<byte> m, int size = 1100)
    {
        using var a = m.Clone(); a.Resize(new MagickGeometry((uint)size, (uint)size) { Greater = true }); return Bitmap(a.ToByteArray(MagickFormat.Png));
    }
    static byte[] ConvertPic(MagickImage m, Recipe r)
    {
        if (r.Scale) m.Resize(new MagickGeometry((uint)r.Width, (uint)(r.Height == 0 ? r.Width : r.Height)));
        if (r.Strip) m.Strip();
        if (r.Format == 4) m.Resize(new MagickGeometry(256, 256) { Greater = true });
        if (r.Format == 0) { m.BackgroundColor = MagickColors.White; m.Alpha(AlphaOption.Remove); }
        m.Format = new[] { MagickFormat.Jpeg, MagickFormat.Png, MagickFormat.WebP, MagickFormat.Bmp, MagickFormat.Ico }[r.Format];
        m.Quality = (uint)r.Quality; var data = m.ToByteArray();
        if (r.Target > 0 && r.Format is 0 or 2)
        {
            int lo = 1, hi = r.Quality - 1;
            while (lo <= hi) { var mid = (hi + lo) / 2; m.Quality = (uint)mid; var d = m.ToByteArray(); if (d.Length <= r.Target * 1024L) { data = d; lo = mid + 1; } else hi = mid - 1; }
            if (data.Length > r.Target * 1024L) throw new Exception("未达到目标大小，请降低分辨率或调整格式");
        }
        return data;
    }
    void Pictures(int id)
    {
        var fs = new List<string>(); string selected = null, dir = null, logo = null;
        var picks = new WrapPanel(); var before = new Image(); var after = new Image();
        var clip = new RectangleGeometry(); var processed = new Grid { Clip = clip, Background = B("#EDF3FB") }; processed.Children.Add(after);
        var view = new Grid { Height = 322, Background = B("#EDF3FB"), ClipToBounds = true, Cursor = Cursors.SizeWE };
        var divider = new Border { Background = Brushes.White, Width = 3, HorizontalAlignment = HorizontalAlignment.Left };
        var handleIcon = PanelOf(I(0xe8ab, 15, Blue), 6, "#FFFFFF", 17); handleIcon.HorizontalAlignment = HorizontalAlignment.Left; handleIcon.VerticalAlignment = VerticalAlignment.Center;
        var empty = V(I(0xeb9f, 38, Blue), L("拖入图片，或点击添加", 16, Muted).Gap(0, 16)); empty.HorizontalAlignment = HorizontalAlignment.Center; empty.VerticalAlignment = VerticalAlignment.Center; empty.Children[0].SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var tags = Split(H(PanelOf(L("原图", 12, "#FFFFFF"), 7, "#314974", 6)), PanelOf(L("处理后", 12, "#FFFFFF"), 7, "#314974", 6)).Gap(12, 12, 12); tags.VerticalAlignment = VerticalAlignment.Top;
        view.Children.Add(before); view.Children.Add(processed); view.Children.Add(divider); view.Children.Add(handleIcon); view.Children.Add(tags); view.Children.Add(empty);
        var stats = Note("支持 JPG、PNG、WebP、BMP、ICO");
        void Slide(double x) { x = Math.Clamp(x, 0, view.ActualWidth); clip.Rect = new(x, 0, view.ActualWidth - x, view.ActualHeight); divider.Margin = new(x, 0, 0, 0); handleIcon.Margin = new(Math.Max(x - 14, 0), 0, 0, 0); }
        view.SizeChanged += (_, _) => Slide(view.ActualWidth / 2);
        view.MouseLeftButtonDown += (_, e) => { if (selected == null) { receive(Pick()); return; } view.CaptureMouse(); Slide(e.GetPosition(view).X); };
        view.MouseMove += (_, e) => { if (view.IsMouseCaptured) Slide(e.GetPosition(view).X); }; view.MouseLeftButtonUp += (_, _) => view.ReleaseMouseCapture();
        int rev = 0;
        var fmt = C("JPG", "PNG", "WebP", "BMP", "ICO"); if (id is 11 or 12 or 13 or 14 or 16) fmt.SelectedIndex = 1; var quality = new Slider { Minimum = 5, Maximum = 100, Value = 85, Height = 26, IsSnapToTickEnabled = true };
        var q = L("85%", 14, Blue, true); var scale = Check("等比例调整尺寸", id == 10); var w = T("1920", 88); var h = T("0", 80); var target = T("0"); var strip = Check("清除元数据", id == 16);
        var crop = T("0,0,640,480"); var ratio = C("自定义坐标", "居中 1:1", "居中 4:3", "居中 16:9");
        var mark = T("FengBox"); var opacity = T("60"); var tile = Check("平铺水印"); var turn = C("顺时针 90°", "180°", "逆时针 90°", "左右翻转", "上下翻转"); var cols = T("2"); var join = C("横向", "纵向", "网格");
        var gate = new SemaphoreSlim(1); var meta = T("", double.NaN, 375); var form = V(); void Fld(string s, FrameworkElement a) => form.Children.Add(Field(s, a).Gap(0, 0, 0, 12));
        Recipe Read() => new(fmt.SelectedIndex, (int)quality.Value, N(w, 1, 12000), N(h, 0, 12000), N(target, 0, 500000), strip.IsChecked == true, scale.IsChecked == true);
        var presets = C("自定义"); var title = T("日常分享", 128);
        void LoadNames() { presets.ItemsSource = new[] { "自定义" }.Concat(cfg.Recipes.Keys).ToArray(); presets.SelectedIndex = 0; }
        LoadNames();
        presets.SelectionChanged += (_, _) =>
        {
            if (presets.SelectedItem is string key && cfg.Recipes.TryGetValue(key, out var a))
            {
                fmt.SelectedIndex = a.Format; quality.Value = a.Quality; w.Text = a.Width + ""; h.Text = a.Height + ""; target.Text = a.Target + ""; strip.IsChecked = a.Strip; scale.IsChecked = a.Scale; title.Text = key;
            }
        };
        if (id == 8) Fld("处理方案", presets);
        if (id == 11) { Fld("裁剪范围", ratio); Fld("左、上、宽、高（像素）", crop); }
        if (id == 12) { Fld("文字水印", mark); Fld("不透明度 %", opacity); form.Children.Add(Row(tile, Btn("图片水印", () => { logo = Pick().FirstOrDefault(); mark.Text = logo == null ? "FengBox" : ""; Preview(); }))); }
        if (id == 13) { Fld("拼接方式", join); Fld("网格列数", cols); }
        if (id == 14) Fld("操作", turn);
        meta.IsReadOnly = true;
        if (id == 15) form.Children.Add(meta);
        else
        {
            Fld("输出格式", fmt);
            if (id == 8) { form.Children.Add(Split(L("图片质量"), q)); form.Children.Add(quality.Gap(0, 9)); Fld("目标 KB（0 为不限，JPG / WebP）", target); }
            form.Children.Add(scale); form.Children.Add(H(w, L(" × ").Gap(6, 0, 6), h)); form.Children.Add(Note("高度填 0 时，宽度为最长边。").Gap(0, 4)); form.Children.Add(strip);
            if (id == 8) form.Children.Add(H(title, Flat("保存方案", () => { if (title.Text.Trim().Length == 0) return; cfg.Recipes[title.Text] = Read(); Persist(); LoadNames(); Tell("方案已保存"); })).Gap(0, 9));
        }
        Func<string, byte[]> Plan()
        {
            var r = Read(); var turnId = turn.SelectedIndex; var rect = crop.Text; var ra = ratio.SelectedIndex; var txt = mark.Text; var pic = logo; var op = N(opacity, 1, 100); bool repeat = tile.IsChecked == true;
            var inputs = fs.ToArray(); int columns = join.SelectedIndex == 0 ? inputs.Length : join.SelectedIndex == 1 ? 1 : N(cols, 1, 100);
            return f =>
            {
                using var m = ReadImage(f);
                if (id == 11)
                {
                    int[] t = rect.Split(',', '，').Select(int.Parse).ToArray();
                    if (ra > 0) { double aspect = new[] { 1, 1, 4d / 3, 16d / 9 }[ra]; int cw = (int)Math.Min(m.Width, m.Height * aspect), ch = (int)(cw / aspect); t = [((int)m.Width - cw) / 2, ((int)m.Height - ch) / 2, cw, ch]; }
                    if (t.Length != 4 || t.Min() < 0 || t[2] * 1d + t[0] > m.Width || t[3] * 1d + t[1] > m.Height || t[2] * t[3] == 0) throw new Exception("裁剪区域超出图片");
                    m.Crop(new MagickGeometry(t[0], t[1], (uint)t[2], (uint)t[3])); m.ResetPage();
                }
                if (id == 12)
                {
                    using var a = txt != "" ? new MagickImage(MagickColors.Transparent, 640, 100) : ReadImage(pic ?? "");
                    if (txt != "") new ImageMagick.Drawing.Drawables().Font(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "msyh.ttc")).FontPointSize(46).FillColor(MagickColors.White).StrokeColor(MagickColors.Black).StrokeWidth(1).Text(10, 70, txt).Draw(a);
                    a.Resize(Math.Max(1, m.Width / 4), 0); a.Alpha(AlphaOption.Set); a.Evaluate(Channels.Alpha, EvaluateOperator.Multiply, op / 100d);
                    if (repeat) { for (int x = 0; x < m.Width; x += (int)a.Width + 20) for (int y = 0; y < m.Height; y += (int)a.Height + 40) m.Composite(a, x, y, CompositeOperator.Over); }
                    else m.Composite(a, Gravity.Southeast, CompositeOperator.Over);
                }
                if (id == 14) { if (turnId < 3) m.Rotate((turnId + 1) * 90); else if (turnId == 3) m.Flop(); else m.Flip(); }
                if (id == 13)
                {
                    int cw = (int)m.Width, ch = (int)m.Height; int rows = (inputs.Length + columns - 1) / columns;
                    if (cw * (double)ch * rows * columns > 60000000) throw new Exception("拼接尺寸过大，请先缩小图片");
                    using var canvas = new MagickImage(MagickColors.White, (uint)(cw * columns), (uint)(ch * rows));
                    for (int j = 0; j < inputs.Length; j++) { using var part = ReadImage(inputs[j]); part.Resize((uint)cw, (uint)ch); canvas.Composite(part, j % columns * cw, j / columns * ch, CompositeOperator.Over); }
                    return ConvertPic(canvas, r);
                }
                return ConvertPic(m, r);
            };
        }

        async void Preview()
        {
            int ticket = ++rev; string f = selected; empty.Visibility = f == null ? Visibility.Visible : Visibility.Collapsed;
            tags.Visibility = divider.Visibility = handleIcon.Visibility = f == null || id == 15 ? Visibility.Collapsed : Visibility.Visible;
            if (f == null) { before.Source = after.Source = null; stats.Text = "拖入图片开始处理"; return; }
            await Task.Delay(230); if (ticket != rev) return;
            await gate.WaitAsync(); try
            {
                if (ticket != rev) return;
                stats.Text = "正在生成预览…"; var fn = Plan();
                var data = await Task.Run(() =>
                {
                    using var m = ReadImage(f); var src = Thumb(m); string desc = $"{m.Width} × {m.Height}   ·   {m.Format}   ·   {Bytes(new FileInfo(f).Length)}";
                    if (id == 15) { var exif = m.GetExifProfile(); return (src, src, desc, desc + "\n" + string.Join("\n", exif?.Values.Select(x => x.Tag + ": " + x.GetValue()) ?? Array.Empty<string>()) + "\n" + string.Join("\n", m.AttributeNames.Take(60).Select(x => x + ": " + m.GetAttribute(x)))); }
                    var bytes = fn(f); using var to = new MagickImage(bytes, bytes.Length > 4 && bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 1 ? MagickFormat.Ico : MagickFormat.Unknown); return (src, Thumb(to), desc + "    →    " + Bytes(bytes.Length) + $"    ({(bytes.Length / (double)new FileInfo(f).Length - 1):+0%;-0%;0%})", "");
                });
                if (ticket != rev) return; before.Source = data.Item1; after.Source = data.Item2; stats.Text = data.Item3; meta.Text = data.Item4;
            }
            catch (Exception e) { if (ticket == rev) { stats.Text = "预览失败：" + e.Message; if (test) File.AppendAllText("tests.txt", stats.Text + "\n"); } }
            finally { gate.Release(); }
        }
        leave = () => rev++; quality.ValueChanged += (_, _) => { q.Text = quality.Value + "%"; Preview(); };
        form.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler((_, _) => Preview()));
        form.AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler((_, _) => Preview()));
        form.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, _) => Preview()));
        var export = Btn("批量导出", () =>
        {
            if (fs.Count == 0) { Tell("请添加图片"); return; }
            var fn = Plan(); string ext = fmts[fmt.SelectedIndex]; string output = dir ?? Path.Combine(Path.GetDirectoryName(fs[0]), "FengBox");
            if (temp.Contains(fs[0]) && dir == null) { output = Folder(); if (output == null) return; }
            Batch(Names[id], id == 13 ? [fs[0]] : fs.ToArray(), (f, c) => { var a = fn(f); c.ThrowIfCancellationRequested(); WriteNew(Unique(Path.Combine(output, Path.GetFileNameWithoutExtension(f) + "." + ext)), s => s.Write(a)); }, output);
        }, true); export.Visibility = id == 15 ? Visibility.Collapsed : Visibility.Visible;
        var pathLabel = L("首张原图目录下新建 FengBox，保留原图", 13, Muted);
        receive = f =>
        {
            foreach (var file in f.Where(IsPic).Where(File.Exists).Except(fs).ToArray())
            {
                fs.Add(file); var b = Btn(Path.GetFileName(file), () => { selected = file; Preview(); }); b.ToolTip = file; b.MaxWidth = 138; picks.Children.Add(b.Gap(0, 0, 6, 5));
                if (fs.Count <= 24) LoadThumb(file, b);
            }
            selected = fs.FirstOrDefault(); export.Content = "批量导出 (" + fs.Count + ")"; Preview();
        };
        async void LoadThumb(string f, Button b) { try { await gate.WaitAsync(); try { if (!fs.Contains(f) || page != id) return; b.Content = new Image { Source = await Task.Run(() => { using var im = ReadImage(f); return Thumb(im, 112); }), Width = 68, Height = 48, Stretch = Stretch.UniformToFill }; b.Padding = new(4); } finally { gate.Release(); } } catch { } }
        Add(Split(L("拖动分隔线对比原图和处理结果", 13, Muted), H(Flat("清空", () => { fs.Clear(); picks.Children.Clear(); selected = null; Preview(); }), Btn("＋ 添加图片", () => receive(Pick())))),
         Split(PanelOf(V(view, stats.Gap(0, 12, 0, 12), new ScrollViewer { Content = picks, MaxHeight = 132, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }), 14).Gap(0, 0, 15), PanelOf(form), 284),
         PanelOf(Split(Split(pathLabel, Flat("选择目录", () => { if (Folder() is string d) { dir = d; pathLabel.Text = d; } })), export), 12)); Monitor(); Preview();
    }
}





