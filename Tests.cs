partial class Box
{
    async Task Test()
    {
        try
        {
            string dir = Path.Combine(home, Guid.NewGuid().ToString()); Directory.CreateDirectory(dir);
            void Ok(bool flag, string msg) { if (!flag) throw new Exception(msg); File.AppendAllText("tests.txt", msg + "\n"); }
            File.WriteAllText("tests.txt", "");
            void Snap(string s) { root.UpdateLayout(); File.WriteAllBytes(s + ".png", Png(Render(root, (int)root.ActualWidth, (int)root.ActualHeight))); }
            await Task.Delay(240); Snap("start");
            Ok(Find<TextBlock>(root).Any(t => t.Text == "欢迎使用 FengBox"), "default greeting");
            Go(-6); root.UpdateLayout();
            Find<TextBox>(root).First(t => t.Name == "DisplayName").Text = "  小枫  ";
            Snap("settings");
            Click("保存设置");
            cfg = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Config));
            Go(-1); root.UpdateLayout();
            Ok(Find<TextBlock>(root).Any(t => t.Text == "你好，小枫"), "saved greeting");
            Go(-6); Click("恢复默认"); Click("保存设置");
            Ok(JsonSerializer.Deserialize<Settings>(File.ReadAllText(Config)).DisplayName == "", "reset greeting");
            var icon = Art(true); icon.Width = icon.Height = 128; var data = Png(Render(icon, 128, 128));
            using (var w = new BinaryWriter(File.Create("box.ico"))) { w.Write(new byte[] { 0, 0, 1, 0, 1, 0, 128, 128, 0, 0, 1, 0, 32, 0 }); w.Write(data.Length); w.Write(22); w.Write(data); }
            Ok(Names.Length == 61 && Aliases.Length == 61 && Symbols.Length == 61, "catalog");
            Ok(Decode(QR("枫工具箱 123")) == "枫工具箱 123", "QR");
            var f = Path.Combine(dir, "Feng.png"); File.WriteAllBytes(f, data);
            for (int i = 0; i < 5; i++) { using var m = ReadImage(f); var a = ConvertPic(m, new(i, 85, 64, 0, 0, true, true)); string path = Path.Combine(dir, "test." + fmts[i]); File.WriteAllBytes(path, a); using var n = ReadImage(path); Ok(n.Width == 64, "convert " + fmts[i]); }
            var ch = Stamp(f, f + "2"); MoveChecked(ch); MoveChecked(ch with { From = ch.To, To = f }); Ok(Exists(f), "move");
            SplitMerge(f, 200, default); SplitMerge(f + ".parts", 200, default); Ok(Hash(f) == Hash(Path.Combine(dir, "Feng (1).png")), "parts");
            string pdf = Path.Combine(dir, "a.pdf"); using (var doc = new PdfSharp.Pdf.PdfDocument()) { doc.AddPage(); doc.AddPage(); doc.Save(pdf); }
            DoPdf([pdf, pdf], dir, 0, default); DoPdf([Path.Combine(dir, "合并.pdf")], dir, 1, default); Ok(Directory.GetFiles(dir, "合并_*.pdf").Length == 4, "pdf");
            for (int i = -6; i < Names.Length; i++) { Go(i); root.UpdateLayout(); if (i == 0 || i == 8 || i == 25) Snap("tool" + i); await Task.Delay(12); }
            var art = Art(); art.Width = 960; art.Height = 570; var sample = Path.Combine(dir, "sample.png"); File.WriteAllBytes(sample, Png(Render(art, 960, 570))); for (int i = 8; i <= 16; i++) { Go(i, [sample]); await Task.Delay(680); if (i == 8) Snap("image"); }
            Ok(!File.ReadAllText("tests.txt").Contains("失败"), "image previews");
            IEnumerable<T> Find<T>(DependencyObject parent) where T : DependencyObject { for (int j = 0; j < VisualTreeHelper.GetChildrenCount(parent); j++) { var child = VisualTreeHelper.GetChild(parent, j); if (child is T hit) yield return hit; foreach (var n in Find<T>(child)) yield return n; } }
            File.Copy(f, Path.Combine(dir, "旅行_002.png"));
            Go(0, [f, Path.Combine(dir, "Feng (1).png")]); root.UpdateLayout();
            Find<Button>(root).First(x => x.Content as string == "生成预览").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Task.Delay(300); Snap("rename"); Ok(Find<DataGrid>(root).First().Items.Count == 2, "rename preview");
            void Click(string name) { root.UpdateLayout(); Find<Button>(root).First(x => x.Content as string == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
            async Task Wait() { for (int j = 0; j < 100 && busy; j++) await Task.Delay(40); if (busy || errors.Count > 0) throw new Exception(status); }
            foreach (var i in new[] { 1, 2, 3, 4, 5, 6 })
            {
                Go(i, i == 6 ? [dir, Directory.CreateDirectory(Path.Combine(dir, "compare")).FullName] : [dir]);
                Click(i == 1 ? "生成预览" : "开始扫描"); await Wait(); Ok(Find<DataGrid>(root).First().ItemsSource != null, "scan " + i);
            }
            foreach (var pair in new (int index, string button, string input, string expected)[]{
    (19,"行去重","a\na","a"),(22,"全大写","hello","HELLO"),(25,"压缩","{ \"a\" : true }","{\"a\":true}"),(26,"日期 / 时间戳互转","1700000000","2023"),(27,"编码","Feng","RmVuZw=="),(28,"URL 编码","x y","x%20y"),(29,"生成 UUID","","-"),(30,"转换","12","1100")})
            {
                Go(pair.index, null, pair.input); Click(pair.button); Ok(Find<TextBox>(root).Any(t => t.Text.Contains(pair.expected)), pair.button);
            }
            Go(8, [f]); Click("批量导出 (1)"); await Wait(); Ok(File.Exists(Path.Combine(dir, "FengBox", "Feng.jpg")), "export");
            Go(-1); search.Text = "tpys"; root.UpdateLayout(); Ok(Find<Button>(root).Any(x => x.ToolTip as string == "图片压缩"), "search");
            Go(117); Snap("center");
            if (MediaReady)
            {
                await TestMedia(dir, Ok, Snap);
                var movie = Path.Combine(dir, "片段 A 01.mp4");
                Go(36, [movie, movie]); Click("开始处理");
                for (int j = 0; j < 250 && busy; j++) await Task.Delay(60);
                Ok(!busy && errors.Count == 0 && Directory.GetFiles(Path.Combine(dir, "FengBox"), "*.mp3").Length == 2, "batch and unique names");
                Go(37, [movie]); Click("开始处理"); cancel.Cancel();
                for (int j = 0; j < 150 && busy; j++) await Task.Delay(40);
                Ok(!busy && status.Contains("已取消") && !Directory.GetFiles(Path.Combine(dir, "FengBox"), ".fb-*").Any(), "cancel");
            }
            else Ok(Find<TextBlock>(root).Any(x => x.Text.Contains("当前为轻量版")), "Lite");
            Ok(true, "views"); Application.Current.Shutdown(0);
        }
        catch (Exception e) { File.WriteAllText("failure.txt", e.ToString()); Application.Current.Shutdown(1); }
    }
}



