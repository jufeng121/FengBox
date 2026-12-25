record Change(string From, string To, long Size, long Time);
partial class Box
{
    bool busy; CancellationTokenSource cancel; Action retry;
    string status = "暂无运行中的任务", lastDir = ""; List<string> errors = []; double pct;
    TextBlock taskLine; ProgressBar meter; Button cancelTask;
    void Update(string s, double p = 0)
    {
        status = s; pct = p; if (taskLine != null) { taskLine.Text = s; meter.Value = p; cancelTask.Visibility = busy ? Visibility.Visible : Visibility.Collapsed; }
    }
    void Monitor()
    {
        taskLine = L(status, 13, Muted); meter = new ProgressBar { Maximum = 100, Height = 4, Value = pct, Foreground = B(Blue), Background = B(Pale), BorderThickness = new(0) };
        cancelTask = Flat("取消任务", () => cancel?.Cancel()); cancelTask.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        Add(V(Split(taskLine, cancelTask), meter.Gap(0, 7)));
    }
    void Batch(string name, string[] files, Action<string, CancellationToken> action, string dir = "", Action done = null, bool repeat = true)
    {
        if (files.Length == 0) { Tell("请先添加或选择文件"); return; }
        if (busy) { Tell("请等待正在运行的任务完成"); return; }
        busy = true; cancel = new(); var token = cancel.Token; errors = []; retry = null; lastDir = dir;
        List<string> failed = []; int ok = 0;
        Update($"{name}   ·   准备中");
        async Task Run()
        {
            try
            {
                await Task.Run(() =>
                {
                    var sw = Stopwatch.StartNew();
                    foreach (var f in files)
                    {
                        token.ThrowIfCancellationRequested();
                        try { action(f, token); ok++; } catch (OperationCanceledException) { throw; } catch (Exception e) { failed.Add(f); errors.Add(Path.GetFileName(f) + "   " + e.Message); }
                        if (sw.ElapsedMilliseconds > 90) { var count = ok + failed.Count; Dispatcher.Invoke(() => Update($"{name}   ·   {count} / {files.Length}", 100d * count / files.Length)); sw.Restart(); }
                    }
                });
            }
            catch (OperationCanceledException) { }
            finally
            {
                busy = false; cancel = null;
                var msg = $"{name}   ·   完成 {ok} 项，失败 {failed.Count} 项" + (token.IsCancellationRequested ? "，已取消" : "");
                if (errors.Count > 0) msg += "   ·   " + errors[0]; Update(msg, 100d * (ok + failed.Count) / files.Length); if (!test) Tell(msg); Log(msg.Split("   ·   ").Length > 2 ? string.Join("   ·   ", msg.Split("   ·   ").Take(2)) : msg);
                if (repeat && failed.Count > 0) retry = () => Batch(name, failed.ToArray(), action, dir, done);
                done?.Invoke(); if (page == -4) Go(-4);
            }
        }
        _ = Run();
    }
    static readonly string[] Hotkeys = ["关闭", "Ctrl + Alt + F", "Ctrl + Alt + B", "Alt + 空格"];
    IntPtr handle; bool registered;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr h);
    void Register()
    {
        if (handle == IntPtr.Zero)
        {
            handle = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle).AddHook((IntPtr h, int m, IntPtr w, IntPtr l, ref bool handled) =>
            {
                if (m == 0x312 && w.ToInt32() == 77 && IsEnabled) { if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Show(); Activate(); Go(-1); search.Focus(); }
                if (m == 0x31D && cfg.Watch) try { if (Clipboard.ContainsText()) { var t = Clipboard.GetText(); if (t.Length > 0 && t.Length <= 50000) { clips.Remove(t); clips.Insert(0, t); if (clips.Count > 30) clips.RemoveAt(30); if (page == 33) RefreshClips(); } } } catch { }
                return IntPtr.Zero;
            });
        }
        UnregisterHotKey(handle, 77); RemoveClipboardFormatListener(handle);
        registered = cfg.Key != 0 && RegisterHotKey(handle, 77, cfg.Key == 3 ? 1u : 3u, cfg.Key == 1 ? 70u : cfg.Key == 2 ? 66u : 32u);
        if (cfg.Watch) AddClipboardFormatListener(handle);
        if (!registered && cfg.Key != 0) Tell("快捷键被占用，请到设置中更换");
    }
    List<string> clips = []; StackPanel clipRows; TextBox clipQuery;
    void RefreshClips()
    {
        clipRows.Children.Clear(); foreach (var t in clips.Where(s => s.Contains(clipQuery.Text, StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            clipRows.Children.Add(PanelOf(Split(L(t.ReplaceLineEndings(" ")), H(Flat("复制", () => Copy(t)), Flat("整理", () => Go(19, null, t)), Flat("删除", () => { clips.Remove(t); RefreshClips(); }))), 10).Gap(0, 0, 0, 8));
        }
    }
    void Clips()
    {
        var toggle = Check("记录文本剪贴板", cfg.Watch);
        toggle.Click += (_, _) => { cfg.Watch = toggle.IsChecked == true; if (!cfg.Watch) clips.Clear(); if (!test) Register(); Persist(); RefreshClips(); };
        clipQuery = T(); clipRows = V(); clipQuery.TextChanged += (_, _) => RefreshClips();
        Add(PanelOf(V(Split(toggle, Flat("清空历史", () => { clips.Clear(); RefreshClips(); })), Note("仅在运行时保留最近 30 条文本，关闭记录或退出即清空。开启后可能包含你复制的密码等隐私内容。"))), Field("搜索记录", clipQuery), clipRows); RefreshClips();
    }
    void Manage(int id)
    {
        if (id == -4)
        {
            Head("任务中心"); Monitor(); Add(Note("同一时间执行一个批次，可切换到其他工具。取消会保留已完成的文件。"));
            if (!busy)
            {
                if (retry != null) Add(Btn("重试失败项", retry, true));
                if (lastDir != "") Add(Btn("打开输出目录", () => OpenDir(lastDir)));
                foreach (var s in errors.Take(100)) Add(Note(s));
            }
        }
        else if (id == -5)
        {
            Head("操作历史", Flat("清空记录", () => { if (Confirm("同时清除上次可撤销的操作？")) { cfg.Log.Clear(); cfg.Recent.Clear(); cfg.Undo.Clear(); Persist(); Go(-5); } }));
            if (cfg.Undo.Count > 0) Add(Btn($"撤销上次改名或分类（{cfg.Undo.Count} 项）", Undo, true));
            foreach (var s in cfg.Log) Add(PanelOf(L(s), 13));
            if (cfg.Log.Count == 0) Add(Note("暂无任务记录"));
        }
        else
        {
            if (id == -6) Head("设置");
            var nickname = T(cfg.DisplayName ?? "");
            nickname.MaxLength = 16;
            nickname.Name = "DisplayName";
            if (id == -6)
            {
                var preview = L(Greeting(nickname.Text), 20, Blue, true);
                nickname.TextChanged += (_, _) => preview.Text = Greeting(nickname.Text);
                Add(PanelOf(V(
                    Split(L("首页称呼", 16, Ink, true), Flat("恢复默认", () => { nickname.Clear(); nickname.Focus(); })),
                    nickname.Gap(0, 8, 0, 6),
                    Note("最多 16 个字符，留空显示通用问候。称呼只保存在本机。"),
                    PanelOf(V(L("首页预览", 12, Muted), preview.Gap(0, 5)), 14, Pale, 10).Gap(0, 12)
                )));
            }
            var hot = C(Hotkeys); hot.SelectedIndex = cfg.Key;
            var keep = Check("保留最近使用、操作记录和撤销信息", cfg.History);
            Add(PanelOf(V(Field("全局搜索快捷键", hot), Note("运行期间从任何应用唤起主窗口搜索。窗口内使用 Ctrl + K。").Gap(0, 8), keep.Gap(0, 16), Note("关闭此选项将清空上述记录。配置仅保存在本机。"), H(Btn("保存设置", () =>
            {
                if (id == -6) cfg.DisplayName = nickname.Text.Trim();
                cfg.Key = hot.SelectedIndex; cfg.History = keep.IsChecked == true; if (!cfg.History) { cfg.Recent.Clear(); cfg.Log.Clear(); cfg.Undo.Clear(); }
                Persist(); Tell("设置已保存"); if (!test) Register();
            }, true).Gap(0, 18)))), Note("FengBox  1.0.1     ·     云雾蓝浅色     ·     本地离线处理"));
        }
    }
    bool Confirm(string msg) => MessageBox.Show(this, msg, "FengBox", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}

