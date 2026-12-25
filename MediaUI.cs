using System.Windows.Threading;
partial class Box
{
    void MissingKit()
    {
        Add(PanelOf(V(L("当前为轻量版", 18, Blue, true), Note("音视频工具需要本地 FFmpeg 组件。请使用 FengBox Full 完整版，或把完整版的 ffmpeg.exe 和 ffprobe.exe 一起放在 FengBox.exe 旁边，重新打开此页面。两个版本共用收藏和设置。").Gap(0, 9),
            H(Btn("打开程序目录", () => OpenDir(AppContext.BaseDirectory)).Gap(0, 12)))));
    }
    void MediaCenter()
    {
        Head("音视频中心", PanelOf(L(MediaReady ? "本地处理  ·  已就绪" : "轻量版", 12, Blue, true), 9, Pale, 9));
        if (!MediaReady) { MissingKit(); return; }
        var banner = PanelOf(Split(H(I(0xe714, 27, Blue).Gap(0, 0, 16), V(L("把文件拖到这里", 18, Ink, true), Note("根据文件类型推荐工具，导出保留原件。").Gap(0, 5))),
            Btn("选择文件", () => Suggest(Pick(MediaFilter)), true)), 20, Pale);
        Add(banner, L("视频工具   ·   15", 17, Ink, true), Cards(Enumerable.Range(36, 15)), L("音频工具   ·   10", 17, Ink, true), Cards(Enumerable.Range(51, 10)));
    }
    static string MediaFilter => "音视频文件|" + string.Join(";", VideoTypes.Concat(AudioTypes).Select(x => "*." + x)) + "|所有文件|*.*";
    void MediaTool(int id)
    {
        if (!MediaReady) { MissingKit(); return; }
        var files = new List<string>();
        bool merge = id is 40 or 53, range = id is 36 or 39 or 41 or 52, seek = range || id == 45;
        var mode = C(Names.Skip(36).ToArray()); mode.SelectedIndex = id - 36; mode.Width = 180;
        mode.SelectionChanged += (_, _) => { if (mode.SelectedIndex >= 0) Go(36 + mode.SelectedIndex, files.ToArray()); };
        var pick = Btn("＋ 添加文件", () => receive(Pick(MediaFilter)));
        var count = L("尚未添加", 13, Muted);
        Add(Split(H(Flat("音视频中心  /", () => Go(117)), mode), H(count.Gap(0, 0, 14), pick)));
        var form = V(L(id == 49 ? "媒体详情" : "导出设置", 17, Ink, true).Gap(0, 0, 0, 14));
        void FieldOf(string label, FrameworkElement control) => form.Children.Add(Field(label, control).Gap(0, 0, 0, 12));
        void Hint(string s) => form.Children.Add(Note(s).Gap(0, 0, 0, 10));
        var format = C("MP4", "MOV", "MKV", "AVI", "WebM");
        var audioFmt = C("MP3", "WAV", "FLAC", "AAC", "M4A", "OGG");
        var bit = C("192", "320", "256", "160", "128", "96", "64"); var sample = C("48000", "44100", "32000", "24000", "16000");
        var res = C("原始分辨率", "1080", "720", "540", "480", "360");
        var quality = C("均衡", "高画质", "体积优先"); var target = T("0");
        var speed = C("1.5", "0.25", "0.5", "0.75", "1.25", "2", "3", "4");
        TextBox start = T("0"), end = T("0");
        TextBox rate = T("12"), width = T("480");
        var amount = T("0"); TextBox first = T("1"), last = T("1");
        TextBox title = T(), artist = T(), album = T();
        var place = C("右下", "右上", "左下", "左上", "居中"); var alpha = T("75");
        var orientation = C("顺时针 90°", "逆时针 90°", "180°", "左右翻转", "上下翻转");
        var sub = C("提取字幕", "嵌入软字幕"); var stream = T("1");
        var info = T("", double.NaN, 300); info.IsReadOnly = true;
        string aux = "", folder = null;
        void Attach(string label, string filter)
        {
            var desc = L("未选择", 12, Muted);
            form.Children.Add(Split(desc, Flat("清除", () => { aux = ""; desc.Text = "未选择"; })));
            form.Children.Add(Btn(label, () => { var f = Pick(filter).FirstOrDefault(); if (f != null) { aux = f; desc.Text = Path.GetFileName(f); desc.ToolTip = f; } }).Gap(0, 0, 0, 10));
        }
        var hw = Check("使用 NVIDIA 硬件编码"); hw.IsEnabled = false;
        async void Detect()
        {
            hw.Content = "检测硬件编码…";
            bool ok = await Task.Run(() => { try { Execute("ffmpeg", [.. BaseArgs, "-f", "lavfi", "-i", "color=size=256x144:duration=0.1", "-frames:v", "1", "-c:v", "h264_nvenc", "-f", "null", "-"], default); return true; } catch { return false; } });
            hw.Content = ok ? "启用 NVIDIA NVENC" : "自动使用 CPU 编码"; hw.IsEnabled = ok;
        }
        if (id is 36 or 51 or 52 or 53 or 54 or 55 or 56 or 57 or 58 or 60)
        {
            FieldOf("输出格式", audioFmt);
            if (id == 54) { bit.SelectedIndex = 4; sample.SelectedIndex = 1; }
            FieldOf("有损码率  ·  kbps", bit); FieldOf("采样率  ·  Hz", sample);
            audioFmt.SelectionChanged += (_, _) => bit.IsEnabled = audioFmt.SelectedIndex is not (1 or 2);
        }
        if (id == 36) Hint("默认提取首条音轨。可在左侧预览区拖动选择片段，终点为 0 时提取至片尾。");
        if (id == 37) FieldOf("输出格式", format);
        if (id is 37 or 38)
        {
            if (id == 38) { FieldOf("限制高度  ·  px", res); FieldOf("目标 MB（估算，0 为不限）", target); }
            FieldOf("画质", quality); form.Children.Add(hw); if (!test) Detect();
            format.SelectionChanged += (_, _) => hw.Visibility = format.SelectedIndex >= 3 ? Visibility.Collapsed : Visibility.Visible;
            Hint(id == 38 ? "导出 MP4。指定体积时优先控制码率，实际大小可能有偏差。" : "MP4、MOV、MKV 使用 H.264；WebM 使用 VP9；AVI 使用 MPEG-4。");
        }
        if (id is 39 or 52) Hint("拖动时间轴设置起止位置，也可输入秒数或 时:分:秒。结束填 0 表示直到末尾。");
        if (id == 39) Hint("输出 MP4，按选择区间重新编码。");
        if (merge) Hint(id == 40 ? "按列表顺序合并到 MP4，适配首段画面尺寸、30 fps。缺少音轨的片段用静音补齐。" : "按列表顺序合并音轨。可用下方箭头调整顺序。");
        if (id == 41) { FieldOf("宽度  ·  px", width); FieldOf("每秒帧数", rate); end.Text = "0"; Hint("循环播放，建议选取 10 秒以内片段。"); }
        if (id == 42) Hint("将动态 GIF 转为兼容常用播放器的 MP4，一个循环导出一次。");
        if (id == 43) Hint("移除全部音轨，保留画面，导出 MP4。");
        if (id == 44) { Attach("选择替换音频", MediaFilter); Hint("以视频时长为准，短音轨补静音，长音轨截断。输出 MP4。"); }
        if (id == 45) Hint("拖动时间轴或输入截取时间，按原始分辨率导出 PNG。");
        if (id == 46) FieldOf("画面方向", orientation);
        if (id is 47 or 58) { FieldOf("速度倍数", speed); Hint("调整播放速度，同时保持原音调。"); }
        if (id == 48)
        {
            title.Text = "FengBox"; FieldOf("文字", title); Attach("改用图片水印", "图片|*.png;*.jpg;*.jpeg;*.webp"); FieldOf("位置", place); FieldOf("不透明度  ·  %", alpha); Hint("已选图片时优先使用图片。");
        }
        if (id == 49) { form.Children.Add(info); form.Children.Add(Flat("复制当前详情", () => Copy(info.Text)).Gap(0, 8)); }
        if (id == 50)
        {
            FieldOf("操作", sub); FieldOf("提取第几条字幕", stream); Attach("选择嵌入字幕", "字幕|*.srt;*.ass;*.ssa");
            FieldOf("嵌入偏移  ·  秒", amount);
            Hint("文本字幕可提取为 SRT。添加外部字幕导出 MKV，正数延后，负数提前。");
        }
        if (id == 55) { amount.Text = "3"; FieldOf("增益（-60 至 +24 dB）", amount); Hint("正数放大，负数减小。过高增益可能导致失真。"); }
        if (id == 56) { amount.Text = "-16"; FieldOf("目标响度  ·  LUFS", amount); Hint("按 EBU R128 单遍标准化，真峰值上限 -1.5 dBTP。"); }
        if (id == 57) { FieldOf("淡入秒数", first); FieldOf("淡出秒数", last); }
        if (id == 59)
        {
            FieldOf("标题", title); FieldOf("作者", artist); FieldOf("专辑", album);
            Attach("选择新封面", "图片|*.jpg;*.jpeg;*.png"); Hint("另存为 MP3，空白字段沿用原标签。MP3 输入保留原音频流。");
        }
        if (id == 60) { amount.Text = "-40"; FieldOf("静音阈值  ·  dB", amount); FieldOf("最短停顿  ·  秒", last); Hint("自动检测并缩短长停顿，保留约 0.15 秒间隔。建议先用短录音试调。"); }
        var statusText = L("拖入音频或视频文件", 15, Blue, true); var details = L("本地预览  ·  不上传源文件", 13, Muted);
        var still = new Image { Stretch = Stretch.Uniform };
        var media = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, Visibility = Visibility.Hidden, Stretch = Stretch.Uniform };
        var screen = new Grid { Height = 210, Background = Fade("#EFF6FF", "#E1EDFF"), ClipToBounds = true };
        var intro = V(I(id >= 51 ? 0xe8d6 : 0xe714, 34, Blue), statusText.Gap(0, 13)); intro.HorizontalAlignment = HorizontalAlignment.Center; intro.VerticalAlignment = VerticalAlignment.Center; intro.Children[0].SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        screen.Children.Add(still); screen.Children.Add(media); screen.Children.Add(intro);
        var timeline = new Slider { Minimum = 0, Maximum = 1, IsEnabled = false, IsMoveToPointEnabled = true, Height = 28 };
        var label = L("00:00:00.00", 12, Blue, true); var duration = L("00:00:00.00", 12, Muted);
        var list = new ListBox { BorderThickness = new(0), Background = B("#F7FAFF"), Height = 85, Padding = new(4), HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var itemStyle = new Style(typeof(ListBoxItem));
        itemStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(8, 6, 8, 6)));
        itemStyle.Setters.Add(new Setter(ForegroundProperty, B(Ink)));
        itemStyle.Setters.Add(new Setter(CursorProperty, Cursors.Hand));
        list.ItemContainerStyle = itemStyle;
        var playerBtn = Flat("▶  播放", () => { }); bool playing = false, loading = false, disposed = false; Track current = null;
        var selection = new Border { Background = B("#303579FF"), BorderBrush = B(Blue), BorderThickness = new(2, 0, 2, 0), HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        var cursor = new Border { Background = B(Blue), Width = 2, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        screen.Children.Add(selection); screen.Children.Add(cursor);
        void Highlight()
        {
            selection.Visibility = Visibility.Collapsed;
            if (!range || current == null || current.Duration <= 0) return;
            try
            {
                var a = Sec(start.Text); var b = Sec(end.Text); if (b == 0) b = current.Duration;
                if (a >= b || b > current.Duration || a == 0 && b == current.Duration) return;
                selection.Margin = new(a / current.Duration * screen.ActualWidth, 0, 0, 0);
                selection.Width = (b - a) / current.Duration * screen.ActualWidth;
                selection.Visibility = Visibility.Visible;
            }
            catch { }
        }
        start.TextChanged += (_, _) => Highlight(); end.TextChanged += (_, _) => Highlight();
        screen.SizeChanged += (_, _) => Highlight();
        var tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        CancellationTokenSource loadingToken = null, seekToken = null;
        void Stop()
        {
            tick.Stop(); media.Close(); playing = false; playerBtn.Content = "▶  播放"; media.Visibility = Visibility.Hidden;
        }
        leave = () => { disposed = true; loadingToken?.Cancel(); seekToken?.Cancel(); Stop(); };
        string Selected() => list.SelectedIndex >= 0 && list.SelectedIndex < files.Count ? files[list.SelectedIndex] : null;
        async void Frame()
        {
            if (current == null || !current.Video || playing || loading || Selected() == null) return;
            seekToken?.Cancel(); seekToken = new(); var ct = seekToken.Token;
            var file = Selected(); var tr = current; double pos = Math.Min(timeline.Value, Math.Max(0, tr.Duration - .1));
            try { await Task.Delay(210, ct); var b = await Task.Run(() => MediaStill(file, tr, pos, ct), ct); if (!ct.IsCancellationRequested) still.Source = b; } catch { }
        }
        timeline.ValueChanged += (_, _) => { label.Text = Clock(timeline.Value); cursor.Margin = new(timeline.Value / timeline.Maximum * screen.ActualWidth, 0, 0, 0); if (!loading && !playing) Frame(); };
        timeline.PreviewMouseDown += (_, _) => { if (playing) Stop(); };
        if (seek)
        {
            screen.Cursor = Cursors.Cross; screen.ToolTip = range ? "左右拖动选择范围，单击定位" : "单击定位并设置截图时间";
            double Anchor(Point p) => Math.Round(Math.Clamp(p.X / Math.Max(1, screen.ActualWidth), 0, 1) * timeline.Maximum, 3);
            double at = 0;
            screen.MouseLeftButtonDown += (_, e) =>
            {
                if (current == null) return;
                Stop(); at = Anchor(e.GetPosition(screen)); timeline.Value = at; screen.CaptureMouse();
                if (!range) start.Text = Num(at);
            };
            screen.MouseMove += (_, e) =>
            {
                if (!screen.IsMouseCaptured || !range) return;
                var to = Anchor(e.GetPosition(screen)); if (Math.Abs(to - at) < .001) return;
                start.Text = Num(Math.Min(at, to)); end.Text = Num(Math.Max(at, to)); timeline.Value = to;
            };
            screen.MouseLeftButtonUp += (_, _) => screen.ReleaseMouseCapture();
        }
        playerBtn.Click += (_, _) =>
        {
            if (playing) { Stop(); Frame(); return; }
            if (current == null) return;
            if (timeline.Value >= current.Duration - .02) timeline.Value = 0;
            playing = true; playerBtn.Content = "Ⅱ  暂停"; media.Source = new Uri(Selected());
            media.Visibility = current.Video ? Visibility.Visible : Visibility.Hidden; media.Position = TimeSpan.FromSeconds(timeline.Value); media.Play(); tick.Start();
        };
        media.MediaFailed += (_, _) => { if (!disposed && playing) { Stop(); Tell("系统播放器不支持此格式，仍可使用时间轴预览和导出"); } };
        media.MediaEnded += (_, _) => { Stop(); timeline.Value = 0; };
        tick.Tick += (_, _) => { if (playing) timeline.Value = media.Position.TotalSeconds; };
        async void Load()
        {
            Stop(); loadingToken?.Cancel(); seekToken?.Cancel(); current = null; loading = true;
            cursor.Visibility = selection.Visibility = Visibility.Collapsed;
            timeline.IsEnabled = false; timeline.Value = 0; still.Source = null; info.Text = ""; duration.Text = "00:00:00.00";
            intro.Visibility = Visibility.Visible; statusText.Text = "拖入音频或视频文件"; details.Text = "本地预览  ·  不上传源文件";
            var file = Selected(); if (file == null) return;
            loadingToken = new(); var ct = loadingToken.Token; statusText.Text = "读取媒体信息…";
            try
            {
                var tr = await Task.Run(() => Inspect(file, ct), ct); if (ct.IsCancellationRequested) return;
                current = tr; info.Text = tr.Info; details.Text = tr.Info.Split('\n').ElementAtOrDefault(1) + "    " + (tr.Video ? $"{tr.Width} × {tr.Height}" : "音频");
                duration.Text = Clock(tr.Duration); timeline.Maximum = Math.Max(.01, tr.Duration); timeline.IsEnabled = true; loading = false; Highlight();
                cursor.Visibility = tr.Video ? Visibility.Collapsed : Visibility.Visible;
                var pic = await Task.Run(() => MediaStill(file, tr, 0, ct), ct); if (ct.IsCancellationRequested) return;
                if (timeline.Value == 0 || !tr.Video) still.Source = pic; still.Stretch = tr.Video ? Stretch.Uniform : Stretch.Fill; intro.Visibility = Visibility.Collapsed;
            }
            catch (Exception e) { if (!ct.IsCancellationRequested) { statusText.Text = current == null ? "暂时无法读取" : "暂无画面预览"; details.Text = e.Message; details.ToolTip = e.Message; } }
        }
        list.SelectionChanged += (_, _) => Load();
        void Fill(int index)
        {
            list.ItemsSource = files.Select((s, i) => $"  {i + 1:00}     {Path.GetFileName(s)}").ToArray();
            count.Text = files.Count + " 个文件"; list.SelectedIndex = Math.Min(files.Count - 1, Math.Max(0, index)); if (list.SelectedIndex < 0) Load();
        }
        void Move(int diff) { int i = list.SelectedIndex, j = i + diff; if (i < 0 || j < 0 || j >= files.Count) return; (files[i], files[j]) = (files[j], files[i]); Fill(j); }
        receive = paths =>
        {
            var accepted = paths.Where(f => File.Exists(f) && IsMedia(f)).ToArray();
            if (accepted.Length == 0) { Tell("请选择支持的音频或视频文件"); return; }
            int index = files.Count; files.AddRange(accepted); Fill(index);
        };
        var left = V(screen, Split(playerBtn, details), timeline, Split(label, duration));
        if (seek)
        {
            start.Width = end.Width = 92;
            var mark = Row(Flat(id == 45 ? "截取时间" : "设为起点", () => start.Text = Num(timeline.Value)), start);
            if (range) { mark.Children.Add(Flat("设为终点", () => end.Text = Num(timeline.Value))); mark.Children.Add(end); }
            if (range) mark.Children.Add(Flat("全段", () => { start.Text = "0"; end.Text = "0"; })); left.Children.Add(mark.Gap(0, 6));
        }
        left.Children.Add(Split(L("处理列表", 14, Ink, true), H(Flat("上移", () => Move(-1)), Flat("下移", () => Move(1)), Flat("移除", () => { int i = list.SelectedIndex; if (i >= 0) { files.RemoveAt(i); Fill(i); } }), Flat("清空", () => { files.Clear(); Fill(0); }))).Gap(0, 6, 0, 5));
        left.Children.Add(list);
        Add(Split(PanelOf(left, 14).Gap(0, 0, 14), PanelOf(form, 17), 280));
        var path = L("首个文件旁的 FengBox 文件夹", 13, Muted);
        void Export()
        {
            try
            {
                if (files.Count == 0) { Tell("请先添加文件"); return; }
                if (busy) { Tell("请等待当前任务结束"); return; }
                if (merge && files.Count < 2) { Tell("请添加两个或更多文件"); return; }
                Stop();
                string ext = id >= 51 || id == 36 ? audioFmt.Text.ToLowerInvariant() : id == 37 ? format.Text.ToLowerInvariant() : "mp4";
                double val = id switch { 55 => Sec(amount.Text, -60, 24), 56 => Sec(amount.Text, -70, -5), 60 => Sec(amount.Text, -90, -5), 50 => Sec(amount.Text, -86400, 86400), _ => 0 };
                var job = new MediaJob(id, ext, Sec(start.Text), Sec(end.Text), res.SelectedIndex == 0 ? 0 : int.Parse(res.Text), N(target, 0, 100000), new[] { 23, 18, 29 }[quality.SelectedIndex], N(rate, 1, 60), N(width, 16, 3840),
                    id == 50 ? sub.Text : orientation.Text, id == 50 && sub.SelectedIndex == 0 ? "" : aux, title.Text, int.Parse(bit.Text), int.Parse(sample.Text), Sec(speed.Text, .25, 4), val, Sec(first.Text, 0, 36000), Sec(last.Text, id == 60 ? .1 : 0, 36000),
                    place.Text, Sec(alpha.Text, 1, 100) / 100, artist.Text, album.Text, N(stream, 1, 255), hw.IsChecked == true && hw.IsVisible);
                string dir = folder ?? Path.Combine(Path.GetDirectoryName(files[0]), "FengBox");
                var inputs = files.ToArray(); string[] work = merge ? [inputs[0]] : inputs;
                int index = 0;
                Batch(Names[id], work, (f, ct) =>
                {
                    var n = index++;
                    ExportMedia(job, merge ? inputs : [f], dir, ct, p =>
                    {
                        double pct = 100 * (n + p) / work.Length;
                        Dispatcher.Invoke(() => Update($"{Names[id]}   ·   {n + 1}/{work.Length}    {pct:0}%    {Path.GetFileName(f)}", pct));
                    });
                }, dir, null, false);
            }
            catch (Exception e) { Tell(e.Message); }
        }
        if (!busy) Update("就绪   ·   原件保留，遇到同名文件自动另存");
        Add(PanelOf(Split(path, H(Flat("选择目录", () => { if (Folder() is string dir) { folder = dir; path.Text = dir; path.ToolTip = dir; } }), Flat("打开目录", () => { var dir = folder ?? (files.Count == 0 ? lastDir : Path.Combine(Path.GetDirectoryName(files[0]), "FengBox")); if (Directory.Exists(dir)) OpenDir(dir); else Tell("导出后可打开目录"); }), Btn(id == 49 ? "导出信息" : "开始处理", Export, true).Gap(8))), 12)); Monitor();
    }
}
