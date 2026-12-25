using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System.Windows.Shapes;
using Path = System.IO.Path;
partial class Box
{
    static void DoPdf(string[] files, string path, int group, CancellationToken ct)
    {
        var sources = new List<PdfDocument>();
        try
        {
            foreach (var f in files) sources.Add(PdfReader.Open(f, PdfDocumentOpenMode.Import));
            if (group == 0)
            {
                using var dest = new PdfDocument();
                foreach (var doc in sources) for (int i = 0; i < doc.PageCount; i++) { ct.ThrowIfCancellationRequested(); dest.AddPage(doc.Pages[i]); }
                WriteNew(Unique(Path.Combine(path, "合并.pdf")), s => dest.Save(s, false));
            }
            else foreach (var doc in sources) for (int i = 0; i < doc.PageCount; i += group)
                    {
                        ct.ThrowIfCancellationRequested(); using var dest = new PdfDocument();
                        for (int j = i; j < Math.Min(i + group, doc.PageCount); j++) dest.AddPage(doc.Pages[j]);
                        WriteNew(Unique(Path.Combine(path, Path.GetFileNameWithoutExtension(files[sources.IndexOf(doc)]) + $"_{i + 1:D3}.pdf")), s => dest.Save(s, false));
                    }
        }
        finally { foreach (var d in sources) d.Dispose(); }
    }
    void Pdf()
    {
        List<string> fs = []; var list = new ListBox { Height = 260, BorderThickness = new(0) }; var count = T("1", 85);
        void Update(int i = 0) { list.ItemsSource = fs.ToArray(); list.SelectedIndex = i; }
        receive = f => { fs.AddRange(f.Where(x => x.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))); Update(); };
        void Move(int offset) { int i = list.SelectedIndex, j = i + offset; if (i < 0 || j < 0 || j >= fs.Count) return; (fs[i], fs[j]) = (fs[j], fs[i]); Update(j); }
        void Run(int n) { if (fs.Count > 0 && Folder() is string dir) { var items = fs.ToArray(); Batch(n == 0 ? "合并 PDF" : "拆分 PDF", ["PDF"], (_, ct) => DoPdf(items, dir, n, ct), dir, null, false); } }
        Add(PanelOf(V(Row(Btn("添加 PDF", () => receive(Pick("PDF|*.pdf"))), Btn("上移", () => Move(-1)), Btn("下移", () => Move(1)), Btn("移除", () => { if (list.SelectedIndex >= 0) { fs.RemoveAt(list.SelectedIndex); Update(); } })), list)), PanelOf(Split(Note("依照上方顺序合并为一个 PDF"), Btn("合并并导出", () => Run(0), true))), PanelOf(Split(H(L("每  "), count, L("  页拆为一个文件")), Btn("拆分并导出", () => Run(N(count)), true)))); Monitor();
    }
    static BitmapSource Capture(D.Rectangle rect)
    {
        using var bmp = new D.Bitmap(rect.Width, rect.Height); using (var g = D.Graphics.FromImage(bmp)) g.CopyFromScreen(rect.Location, D.Point.Empty, rect.Size);
        using var ms = new MemoryStream(); bmp.Save(ms, D.Imaging.ImageFormat.Png); return Bitmap(ms.ToArray());
    }
    void Overlay(bool color, Action<BitmapSource> done)
    {
        Hide(); try
        {
            Thread.Sleep(160); var bounds = F.SystemInformation.VirtualScreen;
            using var overlay = new F.Form { FormBorderStyle = F.FormBorderStyle.None, StartPosition = F.FormStartPosition.Manual, Bounds = bounds, Opacity = .018, TopMost = true, Cursor = F.Cursors.Cross, ShowInTaskbar = false, KeyPreview = true };
            D.Point start = default; D.Rectangle rect = default; bool down = false;
            overlay.KeyDown += (_, e) => { if (e.KeyCode == F.Keys.Escape) overlay.Close(); };
            overlay.MouseDown += (_, e) => { if (e.Button != F.MouseButtons.Left) { overlay.Close(); return; } start = F.Cursor.Position; down = true; };
            void ToggleRect() { if (rect.Width > 1 && rect.Height > 1) F.ControlPaint.DrawReversibleFrame(rect, D.Color.White, F.FrameStyle.Thick); }
            overlay.MouseMove += (_, _) => { if (!down || color) return; ToggleRect(); var p = F.Cursor.Position; rect = new(Math.Min(p.X, start.X), Math.Min(p.Y, start.Y), Math.Abs(p.X - start.X), Math.Abs(p.Y - start.Y)); ToggleRect(); };
            overlay.MouseUp += (_, _) => { if (!down) return; ToggleRect(); if (color) rect = new(start, new D.Size(1, 1)); overlay.DialogResult = F.DialogResult.OK; };
            if (overlay.ShowDialog() == F.DialogResult.OK && rect.Width > 0 && rect.Height > 0) { Thread.Sleep(80); done(Capture(rect)); } else ToggleRect();
        }
        finally { Show(); Activate(); }
    }
    List<string> palette = [];
    void Picker()
    {
        var samples = V(); void Fill()
        {
            samples.Children.Clear(); foreach (var saved in palette)
            {
                string hex = saved; var c = Col(hex); var d = D.Color.FromArgb(c.R, c.G, c.B);
                samples.Children.Add(PanelOf(Split(H(new Border { Background = B(hex), Width = 52, Height = 46, CornerRadius = new(8) }, V(L(hex, 16, Ink, true), Note($"RGB  {c.R}, {c.G}, {c.B}      HSL  {d.GetHue():0}°, {d.GetSaturation():P0}, {d.GetBrightness():P0}")).Gap(15)), Btn("复制 HEX", () => Copy(hex)))).Gap(0, 0, 0, 10));
            }
        }
        Add(Note("点击取色后，在屏幕任意位置单击。按 Esc 取消。颜色记录仅在本次运行中保留。"), H(Btn("从屏幕取色", () => Overlay(true, b => { var x = new byte[4]; new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0).CopyPixels(x, 4, 0); palette.Insert(0, $"#{x[2]:X2}{x[1]:X2}{x[0]:X2}"); Fill(); }), true)), samples); Fill();
    }
    void Shot()
    {
        var canvas = new Canvas { ClipToBounds = true, Width = 900, Height = 400, Background = B(Pale) };
        var viewer = new Viewbox { Child = canvas, MaxHeight = 480, StretchDirection = StretchDirection.DownOnly };
        var kind = C("画笔", "矩形", "文字", "箭头"); var color = C("红色", "蓝色", "白色", "黑色"); var content = T("标注", 140);
        void Load(BitmapSource b) { canvas.Children.Clear(); canvas.Width = b.PixelWidth; canvas.Height = b.PixelHeight; canvas.Background = new ImageBrush(b); }
        BitmapSource Result() => Render(canvas, (int)canvas.Width, (int)canvas.Height);
        Shape shape = null; Point origin = new(); canvas.MouseLeftButtonDown += (_, e) =>
        {
            origin = e.GetPosition(canvas); var brush = B(new[] { "#FF4339", Blue, "#FFFFFF", Ink }[color.SelectedIndex]); double w = Math.Max(3, canvas.Width / 300);
            if (kind.SelectedIndex == 2) { var t = L(content.Text, w * 7, "#FFFFFF", true); t.Foreground = brush; Canvas.SetLeft(t, origin.X); Canvas.SetTop(t, origin.Y); canvas.Children.Add(t); return; }
            shape = kind.SelectedIndex == 1 ? new Rectangle() : new Polyline { Points = new() { origin } }; shape.Stroke = brush; shape.StrokeThickness = w; shape.StrokeLineJoin = PenLineJoin.Round; canvas.Children.Add(shape); canvas.CaptureMouse();
        };
        canvas.MouseMove += (_, e) =>
        {
            if (shape == null) return; var p = e.GetPosition(canvas);
            if (shape is Polyline line) { if (kind.SelectedIndex == 0) line.Points.Add(p); else { var v = origin - p; if (v.Length < 1) return; v.Normalize(); v *= shape.StrokeThickness * 5; var u = new Vector(-v.Y, v.X) * .5; line.Points = new() { origin, p, p + v + u, p, p + v - u }; } }
            else { Canvas.SetLeft(shape, Math.Min(origin.X, p.X)); Canvas.SetTop(shape, Math.Min(origin.Y, p.Y)); shape.Width = Math.Abs(origin.X - p.X); shape.Height = Math.Abs(origin.Y - p.Y); }
        };
        canvas.MouseLeftButtonUp += (_, _) => { shape = null; canvas.ReleaseMouseCapture(); };
        Add(Note("开始截图后拖动鼠标框选区域，Esc 取消。也可以粘贴已有图片。"), Row(Btn("开始截图", () => Overlay(false, Load), true), Btn("粘贴图片", () => { if (Clipboard.ContainsImage()) Load(Clipboard.GetImage()); }), kind, color, content, Btn("撤销标注", () => { if (canvas.Children.Count > 0) canvas.Children.RemoveAt(canvas.Children.Count - 1); })), PanelOf(viewer), Row(Btn("复制图片", () => Clipboard.SetImage(Result())), Btn("保存为 PNG", () => { if (Save("截图.png") is string f) File.WriteAllBytes(f, Png(Result())); }, true)));
    }
}
