using System.Globalization;
partial class Box
{
    static readonly string[] VideoTypes = "mp4 mov mkv avi webm m4v wmv flv ts mts m2ts mpg mpeg 3gp gif".Split();
    static readonly string[] AudioTypes = "mp3 flac wav aac m4a ogg opus wma aiff aif m4b ac3".Split();
    static string Ext(string f) => Path.GetExtension(f).TrimStart('.').ToLowerInvariant();
    static bool IsVideo(string f) => VideoTypes.Contains(Ext(f));
    static bool IsAudio(string f) => AudioTypes.Contains(Ext(f));
    static bool IsMedia(string f) => IsAudio(f) || IsVideo(f);
    static string Engine(string exe) => Path.Combine(AppContext.BaseDirectory, exe + ".exe");
    static bool MediaReady => File.Exists(Engine("ffmpeg")) && File.Exists(Engine("ffprobe"));
    static string Num(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);
    static double Sec(string str, double min = 0, double max = 1e8)
    {
        double v = 0;
        var fields = str.Trim().Split(':', '：');
        if (fields.Length > 3) throw new Exception("时间格式应为秒或 时:分:秒");
        foreach (var p in fields)
        {
            if (!double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) || !double.IsFinite(x)) throw new Exception("数值格式有误：" + str);
            v = v * 60 + x;
        }
        return v >= min && v <= max ? v : throw new Exception($"请输入 {min} 至 {max} 之间的数值");
    }
    static string Clock(double v) => $"{(int)v / 3600:00}:{(int)v / 60 % 60:00}:{v % 60:00.00}";
    // Native executables are shipped alongside the application. No shell interpolation.
    static string Execute(string exe, IEnumerable<string> args, CancellationToken ct, string cwd = null, Action<double> progress = null, Action<string> diagnostic = null)
    {
        ct.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo(Engine(exe))
        {
            WorkingDirectory = cwd ?? AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardErrorEncoding = Encoding.UTF8,
            StandardOutputEncoding = Encoding.UTF8
        };
        foreach (var x in args) start.ArgumentList.Add(x);
        using var p = Process.Start(start);
        using var registration = ct.Register(() => { try { p.Kill(true); } catch { } });
        var stderr = p.StandardError.ReadToEndAsync();
        var output = new StringBuilder();
        while (p.StandardOutput.ReadLine() is string line)
        {
            if (progress != null)
            {
                if (line.StartsWith("out_time_us=") && long.TryParse(line[12..], out var time)) progress(time / 1000000d);
            }
            else output.AppendLine(line);
        }
        p.WaitForExit(); ct.ThrowIfCancellationRequested();
        var err = stderr.GetAwaiter().GetResult(); diagnostic?.Invoke(err);
        if (p.ExitCode != 0) throw new Exception(err.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "处理失败，请检查输入文件与参数");
        return output.ToString();
    }
    record Track(double Duration, int Width, int Height, bool Audio, bool Video, string Info, int Subtitles);
    static Track Inspect(string f, CancellationToken token)
    {
        if (!File.Exists(f)) throw new Exception("请先选择有效的本地文件");
        var json = Execute("ffprobe", ["-v", "error", "-protocol_whitelist", "file", "-show_format", "-show_streams", "-of", "json", f], token);
        using var data = JsonDocument.Parse(json);
        string Str(JsonElement e, string k, string fallback = "") => e.TryGetProperty(k, out var value) ? value.ToString() : fallback;
        var fmt = data.RootElement.GetProperty("format");
        double.TryParse(Str(fmt, "duration"), NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds);
        long.TryParse(Str(fmt, "bit_rate"), out long rate);
        var sb = new StringBuilder($"{Path.GetFileName(f)}\n{Clock(seconds)}    ·    {Bytes(new FileInfo(f).Length)}    ·    {rate / 1000} kbps\n");
        if (fmt.TryGetProperty("tags", out var tags)) foreach (var key in new[] { "title", "artist", "album", "comment" }) if (Str(tags, key) != "") sb.AppendLine(key + "    " + Str(tags, key));
        int w = 0, h = 0, subs = 0; bool audio = false;
        foreach (var s in data.RootElement.GetProperty("streams").EnumerateArray())
        {
            var kind = Str(s, "codec_type"); var codec = Str(s, "codec_name");
            var lang = s.TryGetProperty("tags", out var meta) ? Str(meta, "language") : "";
            if (kind == "video" && (!s.TryGetProperty("disposition", out var d) || Str(d, "attached_pic") != "1"))
            {
                if (w == 0) { w = s.GetProperty("width").GetInt32(); h = s.GetProperty("height").GetInt32(); }
                string[] fr = Str(s, "avg_frame_rate").Split('/');
                double fps = fr.Length == 2 && double.TryParse(fr[1], out double div) && div > 0 ? double.Parse(fr[0]) / div : 0;
                sb.AppendLine($"视频    {codec}    {w} × {h}    {fps:0.##} fps");
            }
            else if (kind == "audio")
            {
                audio = true; sb.AppendLine($"音频    {codec}    {Str(s, "sample_rate")} Hz    {Str(s, "channels")} 声道    {lang}");
            }
            else if (kind == "subtitle") sb.AppendLine($"字幕 {++subs}    {codec}    {lang}");
        }
        return new(seconds, w, h, audio, w > 0, sb.ToString(), subs);
    }
    static string[] Input(string file) => ["-protocol_whitelist", "file", "-i", file];
    static string[] BaseArgs => ["-hide_banner", "-nostdin", "-v", "error", "-n"];
    static BitmapSource MediaStill(string file, Track tr, double when, CancellationToken token)
    {
        var dest = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png");
        try
        {
            var args = new List<string>(BaseArgs);
            if (tr.Video)
            {
                args.AddRange(["-ss", Num(when), .. Input(file), "-map", "0:V:0", "-vf", "scale=900:460:force_original_aspect_ratio=decrease"]);
            }
            else args.AddRange([.. Input(file), "-filter_complex", "[0:a:0]aresample=4000,showwavespic=s=1000x260:colors=0x3377EF:scale=sqrt"]);
            args.AddRange(["-frames:v", "1", dest]); Execute("ffmpeg", args, token);
            return Bitmap(File.ReadAllBytes(dest));
        }
        finally { File.Delete(dest); }
    }
    record MediaJob(int Id, string Format = "mp4", double Start = 0, double End = 0, int Height = 0, int Target = 0, int Quality = 23, int Fps = 12, int Width = 480,
        string Choice = "", string Auxiliary = "", string Label = "", int Bitrate = 192, int Rate = 48000, double Speed = 1, double Amount = 0, double FadeIn = 1, double FadeOut = 1,
        string Position = "右下", double Opacity = .75, string Artist = "", string Album = "", int Stream = 1, bool Hardware = false);
    static string Tempo(double speed)
    {
        var chain = new List<string>();
        while (speed < .5) { chain.Add("atempo=0.5"); speed *= 2; }
        while (speed > 2) { chain.Add("atempo=2"); speed /= 2; }
        chain.Add("atempo=" + Num(speed)); return string.Join(",", chain);
    }
    static void EncodeAudio(List<string> a, string ext, int br, int rate)
    {
        var codec = ext switch { "wav" => "pcm_s16le", "flac" => "flac", "mp3" => "libmp3lame", "ogg" => "libvorbis", "m4a" or "aac" => "aac", _ => throw new Exception("不支持的音频格式") };
        a.AddRange(["-c:a", codec, "-ar", rate + "", "-ac", "2"]);
        if (ext is not ("wav" or "flac")) a.AddRange(["-b:a", br + "k"]);
    }
    static void EncodeVideo(List<string> a, string ext, MediaJob job, double duration)
    {
        if (ext == "webm") a.AddRange(["-c:v", "libvpx-vp9", "-deadline", "realtime", "-cpu-used", "5", "-crf", job.Quality + "", "-b:v", "0", "-c:a", "libopus", "-b:a", "128k"]);
        else if (ext == "avi") a.AddRange(["-c:v", "mpeg4", "-q:v", "4", "-c:a", "libmp3lame"]);
        else
        {
            if (job.Hardware) a.AddRange(["-c:v", "h264_nvenc", "-cq", job.Quality + ""]);
            else a.AddRange(["-c:v", "libx264", "-preset", "veryfast"]);
            if (job.Id == 38 && job.Target > 0)
            {
                int kb = (int)(job.Target * 8192d * .94 / Math.Max(.05, duration) - 144);
                if (kb < 90) throw new Exception("体积目标过小，请调大目标 MB");
                a.AddRange(["-b:v", kb + "k", "-maxrate", kb + "k", "-bufsize", kb * 2 + "k"]);
            }
            else if (!job.Hardware) a.AddRange(["-crf", job.Quality + ""]);
            a.AddRange(["-c:a", "aac", "-b:a", "128k"]);
            if (ext is "mp4" or "mov") a.AddRange(["-movflags", "+faststart"]);
        }
        a.AddRange(["-pix_fmt", "yuv420p"]);
    }
    static string JoinFilter(string[] files, Track[] tr, bool video, List<string> args)
    {
        var s = new StringBuilder(); var concat = new StringBuilder();
        bool sound = tr.Any(t => t.Audio);
        if (tr.Any(t => video ? !t.Video : !t.Audio)) throw new Exception("列表内有文件缺少所需轨道");
        int w = tr[0].Width / 2 * 2, h = tr[0].Height / 2 * 2;
        for (int i = 0; i < files.Length; i++)
        {
            if (video)
            {
                s.Append($"[{i}:V:0]scale={w}:{h}:force_original_aspect_ratio=decrease,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2,setsar=1,fps=30,setpts=PTS-STARTPTS[v{i}];");
                concat.Append($"[v{i}]");
            }
            if (sound)
            {
                if (tr[i].Audio) s.Append($"[{i}:a:0]aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo,asetpts=PTS-STARTPTS[a{i}];");
                else s.Append($"anullsrc=r=48000:cl=stereo:d={Num(tr[i].Duration)}[a{i}];");
                concat.Append($"[a{i}]");
            }
        }
        s.Append(concat).Append($"concat=n={files.Length}:v={(video ? 1 : 0)}:a={(sound ? 1 : 0)}" + (video ? "[outv]" : "") + (sound ? "[outa]" : ""));
        args.AddRange(["-filter_complex", s.ToString()]);
        if (video) args.AddRange(["-map", "[outv]"]);
        if (sound) args.AddRange(["-map", "[outa]"]);
        return s.ToString();
    }
    static string ExportMedia(MediaJob job, string[] files, string dir, CancellationToken token, Action<double> progress = null)
    {
        int id = job.Id; string file = files[0];
        var tracks = files.Select(x => Inspect(x, token)).ToArray(); var t = tracks[0];
        bool audio = id == 36 || id >= 51, merge = id is 40 or 53;
        if (id != 49 && (audio ? !t.Audio : !t.Video)) throw new Exception(audio ? "未找到音轨" : "未找到视频轨道");
        if (merge && files.Length < 2) throw new Exception("合并至少需要两个文件");
        var ext = id switch { 41 => "gif", 45 => "png", 49 => "txt", 50 when job.Choice == "提取字幕" => "srt", 50 => "mkv", 59 => "mp3", _ => job.Format };
        Directory.CreateDirectory(dir);
        string dest = Unique(Path.Combine(dir, Path.GetFileNameWithoutExtension(file) + "_" + Names[id] + "." + ext));
        if (id == 49) { WriteNew(dest, s => s.Write(Encoding.UTF8.GetBytes(t.Info))); return dest; }
        string temp = Path.Combine(dir, ".fb-" + Guid.NewGuid() + "." + ext);
        string scratch = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "FengBox-" + Guid.NewGuid())).FullName;
        try
        {
            var args = new List<string>(BaseArgs) { "-progress", "pipe:1", "-nostats" };
            double length = tracks.Sum(x => x.Duration);
            bool range = id is 36 or 39 or 41 or 45 or 52;
            if (range)
            {
                if (job.Start >= t.Duration && t.Duration > 0) throw new Exception("起点超出时长");
                if (job.End > 0 && (job.End <= job.Start || job.End > t.Duration + .05)) throw new Exception("请检查结束时间");
                length = (job.End > 0 ? job.End : t.Duration) - job.Start;
                if (job.Start > 0) args.AddRange(["-ss", Num(job.Start)]);
            }
            foreach (var f in files) args.AddRange(Input(f));
            if (id is 44 or 48 or 50 or 59 && job.Auxiliary != "")
            {
                if (!File.Exists(job.Auxiliary)) throw new Exception("找不到附加文件");
                if (id == 50) args.AddRange(["-itsoffset", Num(job.Amount)]);
                args.AddRange(Input(job.Auxiliary));
            }
            if (range && job.End > 0) args.AddRange(["-t", Num(length)]);
            if (merge) JoinFilter(files, tracks, id == 40, args);
            if (id == 50)
            {
                if (job.Choice == "提取字幕")
                {
                    if (job.Stream > t.Subtitles) throw new Exception("没有所选字幕轨道，请检查视频信息");
                    args.AddRange(["-map", $"0:s:{job.Stream - 1}", "-c:s", "srt"]);
                }
                else
                {
                    if (job.Auxiliary == "") throw new Exception("请添加 SRT / ASS 字幕");
                    args.AddRange(["-map", "0:V:0", "-map", "0:a?", "-map", "1:s:0", "-c", "copy"]);
                }
            }
            else if (audio)
            {
                if (!merge) args.AddRange(["-map", "0:a:0"]);
                string filter = id switch
                {
                    55 => "volume=" + Num(job.Amount) + "dB",
                    56 => "loudnorm=I=" + Num(job.Amount) + ":TP=-1.5:LRA=11",
                    57 => $"afade=t=in:d={Num(job.FadeIn)},afade=t=out:st={Num(length - job.FadeOut)}:d={Num(job.FadeOut)}",
                    58 => Tempo(job.Speed),
                    60 => $"silenceremove=start_periods=1:start_duration=0.02:start_threshold={Num(job.Amount)}dB:stop_periods=-1:stop_duration={Num(job.FadeOut)}:stop_threshold={Num(job.Amount)}dB:stop_silence=0.15",
                    _ => ""
                };
                if (id == 57 && job.FadeIn + job.FadeOut > length) throw new Exception("淡入与淡出之和超过音频时长");
                if (filter != "") args.AddRange(["-af", filter]);
                if (id == 58) length /= job.Speed;
                if (id == 59)
                {
                    if (job.Auxiliary != "") args.AddRange(["-map", "1:v:0", "-c:v", "mjpeg", "-disposition:v:0", "attached_pic"]);
                    else args.AddRange(["-map", "0:v:0?", "-c:v", "copy"]);
                    args.AddRange(["-id3v2_version", "3"]);
                    foreach (var (k, v) in new[] { ("title", job.Label), ("artist", job.Artist), ("album", job.Album) })
                        if (v != "") args.AddRange(["-metadata", k + "=" + v]);
                }
                if (id == 59 && Ext(file) == "mp3") args.AddRange(["-c:a", "copy"]);
                else EncodeAudio(args, ext, job.Bitrate, job.Rate);
            }
            else if (id == 45) args.AddRange(["-map", "0:V:0", "-frames:v", "1", "-an", "-update", "1"]);
            else if (id == 41)
            {
                args.AddRange(["-filter_complex", $"[0:V:0]fps={job.Fps},scale={job.Width}:-1:flags=lanczos,split[x][y];[x]palettegen[p];[y][p]paletteuse=dither=bayer", "-an", "-loop", "0"]);
            }
            else
            {
                string vf = "pad=ceil(iw/2)*2:ceil(ih/2)*2";
                if (id == 38 && job.Height > 0) vf += ",scale=-2:'min(" + job.Height + ",ih)'";
                if (id == 46) vf += "," + (job.Choice switch { "左右翻转" => "hflip", "上下翻转" => "vflip", "180°" => "hflip,vflip", "逆时针 90°" => "transpose=cclock", _ => "transpose=clock" });
                if (id == 47) { vf += ",setpts=PTS/" + Num(job.Speed); length /= job.Speed; if (t.Audio) args.AddRange(["-af", Tempo(job.Speed)]); }
                if (id == 48)
                {
                    bool image = job.Auxiliary != "";
                    var pos = job.Position switch { "左上" => "12:12", "右上" => "W-w-12:12", "左下" => "12:H-h-12", "居中" => "(W-w)/2:(H-h)/2", _ => "W-w-12:H-h-12" };
                    if (image)
                    {
                        args.AddRange(["-filter_complex", $"[1:v]scale={Math.Max(10, t.Width / 5)}:-1,format=rgba,colorchannelmixer=aa={Num(job.Opacity)}[logo];[0:V:0]{vf}[base];[base][logo]overlay={pos}[marked]", "-map", "[marked]"]);
                    }
                    else
                    {
                        if (string.IsNullOrWhiteSpace(job.Label)) throw new Exception("请输入水印文字");
                        File.WriteAllText(Path.Combine(scratch, "label.txt"), job.Label, new UTF8Encoding(false));
                        var font = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "msyh.ttc");
                        if (!File.Exists(font)) font = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                        File.Copy(font, Path.Combine(scratch, "font.ttf"));
                        var xy = pos.Replace("W", "main_w").Replace("H", "main_h").Replace("-w", "-text_w").Replace("-h", "-text_h").Split(':');
                        vf += $",drawtext=fontfile=font.ttf:textfile=label.txt:expansion=none:fontsize={Math.Max(14, t.Height / 22)}:fontcolor=white@{Num(job.Opacity)}:shadowx=1:shadowy=1:x={xy[0]}:y={xy[1]}";
                    }
                }
                if (!merge)
                {
                    if (id != 48 || job.Auxiliary == "") args.AddRange(["-map", "0:V:0", "-vf", vf]);
                    if (id == 44)
                    {
                        if (job.Auxiliary == "") throw new Exception("请选择替换音频");
                        args.AddRange(["-map", "1:a:0", "-af", "apad", "-shortest"]);
                    }
                    else if (id != 43) args.AddRange(["-map", "0:a:0?"]);
                }
                EncodeVideo(args, ext, job, length);
            }
            args.Add(temp);
            Execute("ffmpeg", args, token, scratch, seconds => progress?.Invoke(Math.Clamp(seconds / Math.Max(length, .01), 0, .998)));
            token.ThrowIfCancellationRequested();
            if (!File.Exists(temp) || new FileInfo(temp).Length < 1) throw new Exception("没有生成有效输出，检查时间范围和轨道");
            if (id == 60 && Inspect(temp, token).Duration <= 0) throw new Exception("没有保留任何声音，请调低静音阈值");
            File.Move(temp, dest); return dest;
        }
        finally
        {
            File.Delete(temp);
            foreach (var name in new[] { "font.ttf", "label.txt" }) File.Delete(Path.Combine(scratch, name));
            Directory.Delete(scratch);
        }
    }
}
