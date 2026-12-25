partial class Box
{
    async Task TestMedia(string dir, Action<bool, string> ok, Action<string> snap)
    {
        string video = Path.Combine(dir, "片段 A 01.mp4"), wav = Path.Combine(dir, "静音.wav"), sub = Path.Combine(dir, "示例.srt");
        string sample = Path.Combine(dir, "sample.png");
        File.WriteAllText(sub, "1\n00:00:00,100 --> 00:00:01,500\nFengBox\n");
        // Silent PCM frames exercise the codec paths without any personal media.
        using (var w = new BinaryWriter(File.Create(wav)))
        {
            int n = 48000 * 3 * 2;
            w.Write("RIFF"u8); w.Write(n + 36); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(48000); w.Write(96000); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n); w.Write(new byte[n]);
        }
        await Task.Run(() => Execute("ffmpeg", [.. BaseArgs, "-loop", "1", "-framerate", "15", "-i", sample, "-i", wav, "-vf", "scale=480:286,format=yuv420p", "-c:v", "libx264", "-t", "3", "-c:a", "aac", video], default));
        Go(36, [video]); await Task.Delay(1000); snap("extract");
        Go(52, [wav]); await Task.Delay(800); snap("audio");
        Go(117);
        await Task.Run(() =>
        {
            string Export(MediaJob j, params string[] items) => ExportMedia(j, items, dir, default);
            string gif = "", mp3 = ""; List<string> failed = new();
            for (int id = 36; id <= 60; id++)
            {
                try
                {
                    string src = id >= 51 ? wav : video;
                    string ext = id >= 51 || id == 36 ? "mp3" : "mp4";
                    MediaJob task = new(id, ext);
                    task = id switch
                    {
                        37 => task with { Format = "webm" },
                        38 => task with { Height = 240, Target = 1 },
                        39 or 52 => task with { Start = .5, End = 1.5 },
                        41 => task with { End = 1 },
                        44 => task with { Auxiliary = wav },
                        45 => task with { Start = 1 },
                        47 or 58 => task with { Speed = 2 },
                        48 => task with { Label = "小枫 % 测试" },
                        50 => task with { Choice = "嵌入软字幕", Auxiliary = sub, Amount = .2 },
                        55 => task with { Amount = 3 },
                        56 => task with { Amount = -16 },
                        57 => task with { FadeIn = .5, FadeOut = .5 },
                        59 => task with { Artist = "FengBox", Label = "Test", Album = "Suite", Auxiliary = sample },
                        60 => task with { Amount = -40, Format = "wav" },
                        _ => task
                    };
                    string result = id switch { 40 or 53 => Export(task, src, src), 42 => Export(task, gif), 59 => Export(task, mp3), _ => Export(task, src) };
                    if (id == 41) gif = result; if (id == 36) mp3 = result;
                    if (id == 49) { ok(File.ReadAllText(result).Contains("fps"), Names[id]); continue; }
                    var t = Inspect(result, default);
                    bool valid = id switch
                    {
                        36 => t.Audio && !t.Video,
                        38 => t.Height == 240,
                        39 or 52 => Math.Abs(t.Duration - 1) < .18,
                        40 or 53 => Math.Abs(t.Duration - 6) < .3,
                        43 => !t.Audio,
                        44 => t.Audio && t.Video,
                        46 => t.Width == 286,
                        47 or 58 => Math.Abs(t.Duration - 1.5) < .24,
                        50 => t.Subtitles == 1 && File.ReadAllText(Export(new(50, Choice: "提取字幕"), result)).Contains("FengBox"),
                        59 => t.Info.Contains("Suite"),
                        60 => t.Duration < 1,
                        _ => id >= 51 ? t.Audio : t.Video
                    };
                    ok(valid, Names[id]);
                }
                catch (Exception e) when (id == 60 && e.Message.Contains("没有保留任何声音")) { ok(true, "静音片段处理：全静音保护"); }
                catch (Exception e) { failed.Add(id + " " + Names[id] + " " + e.Message); }
            }
            foreach (var fmt in new[] { "flac", "m4a", "wav", "ogg", "aac" })
            {
                try { ok(Inspect(Export(new(51, fmt), wav), default).Audio, fmt); } catch (Exception e) { failed.Add(fmt + e.Message); }
            }
            foreach (var fmt in new[] { "avi", "mov", "mkv" })
            {
                try { ok(Inspect(Export(new(37, fmt), video), default).Video, fmt); } catch (Exception e) { failed.Add(fmt + e.Message); }
            }
            ok(Inspect(Export(new(48, Auxiliary: sample), video), default).Video, "image watermark");
            ok(Inspect(Export(new(58, "flac", Speed: .25), wav), default).Duration > 11, "quarter speed");
            if (failed.Count > 0) throw new Exception(string.Join("\n", failed));
        });
    }
}
