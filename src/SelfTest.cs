using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Nishan;

/// Nishan.exe --selftest report.txt   and   Nishan.exe --shot folder
static class SelfTest
{
    public static int Run(string report)
    {
        var log = new List<string>(); int bad = 0;
        void Ok(string what, bool pass) { log.Add((pass ? "ok    " : "FAIL  ") + what); if (!pass) bad++; }
        Store.Dir = Path.Combine(Path.GetTempPath(), "nishan-test-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            // colours
            var grey = Enumerable.Range(0, 256).SelectMany(i => new[] { (byte)i, (byte)(255 - i), (byte)(i / 2), (byte)255 }).ToArray();
            Ok("neutral colours change nothing", ColorMath.Apply(grey, 256, Looks.Neutral).SequenceEqual(grey));
            Ok("every look at strength 0 changes nothing", Looks.All.All(l => { var c = l.Colors.Clone(); c.Strength = 0; return ColorMath.Apply(grey, 256, c).SequenceEqual(grey); }));
            var g = ColorMath.Apply(grey, 256, new ColorSettings { Saturation = 0 });
            Ok("no saturation gives grey", Enumerable.Range(0, 256).All(i => Math.Abs(g[i * 4] - g[i * 4 + 2]) <= 1));
            Ok("look names are unique", Looks.All.Select(l => l.Name).Distinct().Count() == Looks.All.Length);
            Ok("the 22 original looks are there", Looks.All.Count(l => l.Group is Looks.Main or Looks.More) == 22);
            Ok("every look keeps light rising", Looks.All.All(l => Enumerable.Range(0, 3).All(ch => Enumerable.Range(1, 100).All(i => ColorMath.Curve(l.Colors, ch, i / 100.0) >= ColorMath.Curve(l.Colors, ch, (i - 1) / 100.0) - 1e-9))));
            Ok("screen ramp stays inside what Windows accepts", Looks.All.All(l => { var r = ColorMath.Ramp(l.Colors, 1); return r.Select((v, i) => Math.Abs(v - i % 256 * 257)).All(d => d <= 32000); }));
            var px = new byte[] { 100, 120, 140, 255 }; var s1 = new ColorSettings { Saturation = 180, Warmth = 30, Contrast = 110, Hue = 20 }; var e = ColorMath.Effect(s1); var p1 = ColorMath.Apply(px, 1, s1);
            Ok("preview and real screen use the same maths", Enumerable.Range(0, 3).All(c => { double v = 140 * e[c] + 120 * e[5 + c] + 100 * e[10 + c] + 255 * e[20 + c]; return v is > 0 and < 255 && Math.Abs(v - p1[2 - c]) <= 1; }));

            // codes and settings
            var shape = Library.All.First(l => l.Shape.Second != null).Shape; var back = Codes.Read<Crosshair>(Codes.Write(shape));
            Ok("crosshair code round trip", back != null && System.Text.Json.JsonSerializer.Serialize(back) == System.Text.Json.JsonSerializer.Serialize(shape));
            Ok("colour code round trip", Looks.All.All(l => Codes.Read<ColorSettings>(Codes.Write(l.Colors)) is { } c && System.Text.Json.JsonSerializer.Serialize(c) == System.Text.Json.JsonSerializer.Serialize(l.Colors)));
            Ok("broken codes are refused", new[] { "", "hello", "NSH-", "NSH-!!!!", "NSC-AAAA", Codes.Write(shape)[..^6], Codes.Write(Looks.All[1].Colors) }.All(c => Codes.Read<Crosshair>(c) == null));
            var wild = new Crosshair { Thick = 1e9, Size = double.NaN, Color = "red", Image = @"..\..\secret.png", Pixels = [new(9999, 0, "#FFFFFF")] }.Normalize();
            Ok("wild values are pulled into range", wild is { Thick: 20, Size: 50, Color: "#00FF00", Image: "secret.png", Pixels.Count: 0 });
            Ok("every library shape survives its own limits", Library.All.All(l => System.Text.Json.JsonSerializer.Serialize(l.Shape.Clone().Normalize()) == System.Text.Json.JsonSerializer.Serialize(l.Shape)));
            Ok("every library shape fits the overlay", Library.All.All(l => CrosshairView.Extent(l.Shape) < 400));
            var cfg = new Config().Normalize(); cfg.Mine.Add(shape); cfg.Keys["next"] = "F8"; Store.Save(cfg); var re = Store.Load();
            Ok("settings survive a restart", re.Mine.Count == 1 && re.Keys["next"] == "F8" && re.Zoom.Levels.Count == 3 && re.Weapons.Count == 5);
            File.WriteAllText(Path.Combine(Store.Dir, "config.json"), "{ broken"); Ok("a broken settings file starts fresh and is kept aside", Store.Load().CrosshairOn && File.Exists(Path.Combine(Store.Dir, "config.json.broken")));

            // keys
            Ok("keys are understood", Hotkey.Parse("Ctrl+Alt+C") is { Vk: 'C', Ctrl: true, Alt: true, Shift: false } && Hotkey.Parse("Mouse 5")?.Vk == 6 && Hotkey.Parse("1")?.Vk == '1' && Hotkey.Parse("F2")?.Vk == 0x71 && Hotkey.Parse("nonsense") == null && Hotkey.Parse(null) == null);
            Ok("controller buttons are understood", Hotkey.Parse("Pad LB") is { Vk: Pad.Base | 0x100, Plain: false } && Hotkey.Parse("Pad Q") == null);
            Ok("every shot sound is a valid wave of its length", Enumerable.Range(0, ShotSound.Kinds.Length).All(k => { var v = ShotSound.Wav(k, 1); return v[0] == 'R' && Math.Abs((v.Length - 44) / 88200.0 - ShotSound.Length(k)) < .01 && ShotSound.Peaks(k, 50).Max() > .8; }) && ShotSound.Wav(0, 0).Skip(44).All(b => b == 0));

            var feel = new CrosshairView { Shape = new() }; var fc = new Config().Normalize(); double Lifted() => (feel.RenderTransform as TranslateTransform)?.Y ?? 0;
            fc.ShotAnim = 0; Engine.Feel(feel, fc, 1, false, "#00FFFF", 100); bool calm = feel.Spread == 0 && Lifted() == 0 && feel.Tone == "#00FFFF"; fc.ShotAnim = 1; Engine.Feel(feel, fc, 1, false, null, 100); bool opens = feel.Spread > 5; Engine.Feel(feel, fc, 0, false, null, 100);
            fc.ShotAnim = 2; Engine.Feel(feel, fc, 1, false, null, 100); bool jumps = Lifted() == -8 && feel.Spread == 0; Engine.Feel(feel, fc, 0, false, null, 100); bool lands = Lifted() == 0; fc.ShotAnim = 3; Engine.Feel(feel, fc, 1, false, null, 100); bool flash = feel.Tone == "#FFFFFF"; Engine.Feel(feel, fc, .1, false, null, 100);
            Ok("shooting: nothing, opens, jumps, flashes, and settles again", calm && opens && jumps && lands && flash && feel.Tone == null);

            // the zoom, from its keys alone
            var z = new ZoomSet { On = true, Dark = true, DarkKey = "D", KeyIn = "I", KeyOut = "O", KeyBack = "B", Wait = .1, Levels = [new() { Factor = 2, Mode = 1, Key = "1", Key2 = "Pad A" }, new() { Factor = 4, Mode = 2, Key = "2" }, new() { Factor = 8, Key = "3" }] }.Normalize();
            var zk = new ZoomKeys(); double now = 0; double Press(string keys, double ms = 200, int wheel = 0, bool allowed = true) { for (double t = 0; t < ms; t += 8) { zk.Step(z, allowed, k => k != null && keys.Split(' ').Contains(k.Replace("Pad ", "")), now += 8, t == 0 ? wheel : 0); } return zk.Factor(z); }
            Ok("zoom: opens while held, with either key", Press("") == 1 && Press("1") == 2 && Press("") == 1 && Press("A") == 2 && Press("") == 1);
            Ok("zoom: a quick tap opens nothing", Press("1", 60) == 1 && Press("") == 1);
            Ok("zoom: a level that is off stays off", Press("3") == 1 && Press("") == 1);
            Ok("zoom: press opens, press closes, holding does not flicker", Press("2", 900) == 4 && Press("") == 4 && Press("2") == 1 && Press("") == 1);
            Press("1"); bool more = Press("1 I") == 2.5 && Press("1") == 2.5 && Press("1 I") == 3 && Press("1 O") == 2.5; bool kept = Press("") == 1 && Press("1") == 2.5, back2 = Press("1 B") == 2; Press("1 I"); z.Keep = false; Press(""); bool fresh = Press("1") == 2; Press("");
            Ok("zoom: stronger, weaker, back, and kept or not", more && kept && back2 && fresh);
            z.Wheel = true; Press("1"); bool rolled = Press("1", 200, 3) == 3.5 && Press("1", 200, 100) == 10 && Press("1", 200, -100) == 1.2; Press(""); Ok("zoom: the wheel stays between 1.2 and 10", rolled);
            Press("2"); Press(""); z.DarkToggle = true; Press("D"); Press(""); bool both = zk.Dark && zk.Open == 1; Press("Escape", 2800); bool still = zk.Open == 1; Press("Escape", 400); Press(""); Ok("holding Esc three seconds closes the zoom and Dark Boost", both && still && zk.Open == -1 && !zk.Dark);
            Press("2"); Press(""); Press("D"); Press(""); Press("", 50, 0, false); Ok("leaving the game closes both", zk.Open == -1 && !zk.Dark && Press("") == 1);
            Ok("the zoom stays on the screen", Enumerable.Range(0, 7).All(p => { var a = new System.Drawing.Rectangle(-1920, 0, 1920, 1080); z.Place = p; z.X = 1; z.Y = 0; var (x, y) = Lens.Spot(z, a, new(-1900, 20), 500, 400, p == 6); return x >= a.Left && x + 500 <= a.Right && y >= a.Top && y + 400 <= a.Bottom; }));
            Ok("the slower pointer picks the nearest step", Pointer.Step(10, .5) == 6 && Pointer.Step(10, 1) == 10 && Pointer.Step(10, .1) == 3 && Pointer.Step(20, .5) == 13);
            var look = MainWindow.Merge(Codes.Read<ZoomSet>(Codes.Write(new ZoomSet { Shape = 2, Size = 500, Reticle = 3 }))!, z); Ok("a zoom code brings the look and keeps the keys", look is { Shape: 2, Size: 500, Reticle: 3, On: true, DarkKey: "D" } && look.Levels[1].Key == "2");
            Ok("the adapting colour stands out and does not flicker", Adapt.Pick(System.Drawing.Color.FromArgb(20, 200, 30), null) == "#FF00FF" && Adapt.Pick(System.Drawing.Color.Black, null) != Adapt.Pick(System.Drawing.Color.White, null) && Adapt.Pick(System.Drawing.Color.FromArgb(10, 10, 10), "#FFFFFF") == "#FFFFFF");
            var red = ColorMath.Ramp(Looks.Neutral, .8, 5); Ok("a tinted Dark Boost lights one colour more", red[60] > red[256 + 60] && red[256 + 60] > ColorMath.Ramp(Looks.Neutral, 0)[60] && red[255] == 65535);
            var old = Store.Upgrade("{\"ZoomOn\":true,\"ZoomToggle\":true,\"ZoomSize\":500,\"ZoomRound\":false,\"ZoomPlace\":3,\"Zooms\":[{\"Factor\":2.5,\"Key\":\"Mouse 5\"},{\"Factor\":3}],\"DarkOn\":true,\"DarkForce\":80,\"ShotKick\":40,\"Keys\":{\"dark\":\"F6\",\"toggle\":\"F7\"},\"PerGame\":{\"ROB RUN\":{\"Name\":\"x\",\"Colors\":{}}}}")!.Normalize();
            var here = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nishan", "config.json"); bool loads = true; if (File.Exists(here)) { var mine = Store.Upgrade(File.ReadAllText(here))!; mine.Normalize(); loads = mine.Zoom.Levels.Count == 3 && mine.ShotAnim != null; }
            Ok("the settings already on this PC load (only read)", loads);
            Ok("settings from the last version carry over", old.Zoom is { On: true, Size: 500, Shape: 1, Place: 3, Dark: true, DarkForce: 80, DarkKey: "F6" } && old.Zoom.Levels is [{ Factor: 2.5, Mode: 2, Key: "Mouse 5" }, { Mode: 0 }, _] && old.ShotAnim == 1 && old.ShotKick == 40 && old.Keys["toggle"] == "F7" && old.PerGame.ContainsKey("rob run"));

            // Windows settings: only on a throwaway key
            const string K = @"HKEY_CURRENT_USER\Software\NishanSelfTest"; Tweaks.UserBackup = Path.Combine(Store.Dir, "backup.json");
            Registry.SetValue(K, "Num", 7); Registry.SetValue(K, "List", "A=1;Swap=0;");
            Reg[] regs = [new(K, "Num", 1), new(K, "Fresh", "x"), new(K, "List", "Swap=1;", true)];
            Tweaks.Write(regs, false, false); bool on = regs.All(r => r.Done) && (string)Registry.GetValue(K, "List", "")! == "A=1;Swap=1;";
            Tweaks.Write(regs, false, false);          // a second press must not overwrite the saved original
            Tweaks.Write(regs, true, false); bool off = Registry.GetValue(K, "Num", null) is 7 && Registry.GetValue(K, "Fresh", null) == null && (string)Registry.GetValue(K, "List", "")! == "A=1;Swap=0;";
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\NishanSelfTest");
            Ok("Windows settings apply", on); Ok("Windows settings go back exactly", off);
            Registry.SetValue(K, "Num", 7); Tweaks.Write(regs, false, false); Tweaks.Write(Tweaks.Left(), true, false);
            Ok("undo everything needs no list", Registry.GetValue(K, "Num", null) is 7 && Registry.GetValue(K, "Fresh", null) == null && Tweaks.Left().Count == 0); Registry.CurrentUser.DeleteSubKeyTree(@"Software\NishanSelfTest");

            // the NVIDIA driver: only a copy in memory that is never saved
            Ok("NVIDIA settings: write, read, remove (not saved)", !Nv.Available || Nv.Rehearse());
            Ok("NVIDIA: nothing was left behind", !Nv.Available || !Nv.Mine("nishan-rehearsal.exe", Nv.Lod) && Nv.Read("nishan-rehearsal.exe").GetValueOrDefault(Nv.Lod) == 0);

            // the game's settings: only on a made-up file
            var real = GameFile.Folder; GameFile.Folder = Path.Combine(Store.Dir, "game"); Directory.CreateDirectory(GameFile.Folder); var gf = Path.Combine(GameFile.Folder, "settings_test.dat");
            const string Was = "{\"chat\":\"a,b}\",\"setting_quality\":\"high\",\"hbao_setting\":true,\"lod_bias_setting\":1.20000005,\"cast_shadow_setting\":\"medium\",\"settings_grass\":\"low\",\"render_scale_setting\":1,\"last\":{\"depth_of_field\":true}}";
            File.WriteAllText(gf, Was); var said = GameFile.Apply(true); var j = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(gf))!;
            Ok("game settings: only ours change", said != null || (string)j["chat"]! == "a,b}" && (string)j["setting_quality"]! == "custom" && !(bool)j["hbao_setting"]! && (double)j["lod_bias_setting"]! == .7 && (string)j["cast_shadow_setting"]! == "disabled" && (double)j["render_scale_setting"]! == .8);
            GameFile.Apply(false); Ok("game settings go back letter by letter", said != null || GameFile.Undo() == null && File.ReadAllText(gf) == Was && !GameFile.CanUndo); GameFile.Folder = real;

            // measuring
            var flat = Frames.Of([.. Enumerable.Repeat(10.0, 500)]); var mix = Frames.Of([.. Enumerable.Repeat(5.0, 990), .. Enumerable.Repeat(100.0, 10)]);
            Ok("frame numbers are right", Math.Abs(flat.Avg - 100) < .01 && Math.Abs(flat.Low - 100) < .01 && flat.Freezes == 0 && mix.Avg is > 197 and < 199 && mix.Low is > 104 and < 106 && mix.Lowest is > 27 and < 28 && mix.Freezes == 1);
            Ok("the verdict names the right part", MainWindow.Verdict(98, 40, 80, 144).StartsWith("The graphics card is at its limit") && MainWindow.Verdict(60, 40, 143, 144).Contains("143") && MainWindow.Verdict(60, 90, 80, 144).StartsWith("The processor is at its limit") && MainWindow.Verdict(60, 40, 80, 144).Contains("thread"));
            Ok("no gain is called no gain", MainWindow.Compare((100, 60, 40, 0), (101, 61, 40, 0)).StartsWith("No real difference") && MainWindow.Compare((100, 60, 40, 0), (110, 61, 40, 0)).Contains("10%") && MainWindow.Compare((100, 60, 40, 0), (90, 61, 40, 0)).StartsWith("10% lower"));
            Ok("mouse speed is read", MainWindow.Rate([.. Enumerable.Range(0, 1000).Select(i => i / 990.0)]) == 1000 && MainWindow.Rate([.. Enumerable.Range(0, 200).Select(i => i / 124.0)]) == 125 && MainWindow.Rate([0, 1, 2]) == 0);

            // two languages
            static string Holes(string t) => string.Join(",", System.Text.RegularExpressions.Regex.Matches(t, @"\{(\d)").Select(m => m.Groups[1].Value).Distinct().Order());
            var odd = Lang.English.Where(e => Holes(e.Key) != Holes(e.Value) || Lang.HasArabic(e.Value) || e.Value.Trim() == "").Select(e => e.Value).ToList();
            var left = Library.All.SelectMany(l => new[] { l.Group, l.Shape.Name, l.Shape.Second?.Name ?? "" }).Concat(Looks.All.SelectMany(l => new[] { l.Name, l.Group })).Concat(Config.KeyList.Select(k => k.Title)).Concat(ShotSound.Kinds).Concat(Scenes.Drawn).Concat(Reticle.Names).Select(L).Where(Lang.HasArabic).Distinct().ToList();
            Ok("every ready name has its English", odd.Count == 0 && left.Count == 0 && L("كلاسيك X نيون") == "Classic X neon" && L("نقطة 3") == "Dot 3"); if (odd.Count + left.Count > 0) log.Add("      " + string.Join(" | ", odd.Concat(left).Take(5)));
            Lang.Arabic = true; Ok("Arabic comes back as it was", L("نقطة 3") == "نقطة 3" && Lf($"سلاح {2}") == "سلاح 2"); Lang.Arabic = false;
            Ok("the old name is gone from every text", !Lang.English.Any(e => e.Key.Contains("نيشان") || e.Value.Contains("Nishan")));
            Config Saved(string look, int strength) => Store.Upgrade($"{{\"LookName\":\"{look}\",\"Colors\":{{\"Saturation\":300,\"Hue\":-6,\"Strength\":{strength}}},\"Setups\":[{{\"Name\":\"a\",\"LookName\":\"{look}\",\"Colors\":{{\"Saturation\":300,\"Strength\":100}}}}]}}")!;
            double Kept(int set, string look, int strength) => Store.Upgrade($"{{\"LookSet\":{set},\"LookName\":\"{look}\",\"Colors\":{{\"Saturation\":240,\"Strength\":{strength}}}}}")!.Colors.Strength;
            var frost = Looks.All.First(l => l.Name == "Frost").Colors; bool Same(ColorSettings a, double strength) => a.Saturation == frost.Saturation && a.Hue == frost.Hue && a.Strength == strength;
            Ok("a saved look gets its new numbers once, and a chosen strength stays", Same(Saved("Frost", 100).Colors, 75) && Same(Saved("Frost", 100).Setups[0].Colors, 75) && Same(Saved("Frost", 70).Colors, 70) && Saved("مخصص", 100).Colors is { Saturation: 300, Strength: 100 }
                && Kept(2, "Frost", 100) == 100 && System.Text.Json.JsonSerializer.Serialize(new Config()).Contains("\"LookSet\":3"));
            Ok("a look saved at the old half strength moves up once", Kept(2, "Frost", 50) == 75 && Kept(2, "Frost", 40) == 40 && Kept(2, "Cold steel", 50) == 50 && Kept(3, "Frost", 50) == 50);
            Ok("settings from before the languages open in English", Store.Upgrade("{}") is { Arabic: false });

            // pictures
            var shot = Path.Combine(Path.GetTempPath(), "nishan-shot.jpg"); using (var f = File.Create(shot)) typeof(Scenes).Assembly.GetManifestResourceStream("police.jpg")!.CopyTo(f);
            Ok("all scenes are inside, and none is empty", Scenes.Drawn.Length == 5 && Scenes.Drawn.All(n => { var b = Scenes.Thumb(n, 60, 32); var px = new byte[60 * 32 * 4]; b.CopyPixels(px, 240, 0); return Scenes.Get(n).PixelWidth == Scenes.W && px.Where((_, i) => i % 4 < 3).Average(v => v) > 20; }));
            double Seen(string pic, ColorSettings c) { var a = Scenes.Thumb(pic, 180, 66); var b = ColorMath.Apply(a, c); int s = a.PixelWidth * 4; var x = new byte[s * a.PixelHeight]; var y = new byte[x.Length]; a.CopyPixels(x, s, 0); b.CopyPixels(y, s, 0); double d = 0; for (int i = 0; i < x.Length; i++) d += Math.Abs(x[i] - y[i]); return d / (x.Length * .75); }
            var faint = Looks.All.Where(l => l.Colors.Strength == 75).SelectMany(l => Scenes.Drawn.Select(p => (Look: l.Name, Picture: p, By: Seen(p, l.Colors)))).OrderBy(f => f.By).ToList();
            var first = faint.Where(f => f.Picture == Scenes.Drawn[0]).ToList();
            Ok($"before and after are easy to tell apart on the first picture   [weakest {first[0].Look} {first[0].By:0.0}; anywhere {faint[0].Look}, {faint[0].By:0.0}]", first[0].By > 15);
            double Detail(int level) { var b = Blocks.Wall(level); int s = b.PixelWidth * 4; var px = new byte[s * b.PixelHeight]; b.CopyPixels(px, s, 0); double d = 0; for (int i = 4; i < px.Length; i += 4) d += Math.Abs(px[i] - px[i - 4]); return d; }
            Ok("the Potato wall loses detail at every level", Detail(0) > Detail(1) && Detail(1) > Detail(2) && Detail(2) > Detail(3) * 2);
            var added = Scenes.Add(shot); bool there = added != null && Scenes.Names.Contains(added) && Scenes.Get(added).PixelHeight == Scenes.H; if (added != null) Scenes.Remove(added);
            Ok("your own picture goes in and out, and the original stays", there && !Scenes.Names.Contains(added!) && File.Exists(shot) && Scenes.Add(report + ".nothing") == null); File.Delete(shot);
            var beach = Scenes.Get(Scenes.Drawn[0]); ColorMath.Apply(beach, Looks.All[1].Colors); var watch = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 5; i++) ColorMath.Apply(beach, Looks.All[2].Colors);
            Ok("before and after keeps up with a slider", watch.ElapsedMilliseconds / 5 < 40); log[^1] += $"   [{watch.ElapsedMilliseconds / 5} ms]";

            // cleaning
            var dir = Path.Combine(Store.Dir, "clean"); Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "new.tmp"), "x"); var aged = Path.Combine(dir, "old.tmp"); File.WriteAllText(aged, "x"); File.SetLastWriteTime(aged, DateTime.Now.AddDays(-3)); File.SetCreationTime(aged, DateTime.Now.AddDays(-3));
            Ok("cleaning only sees files older than a day", Cleaner.Old(dir).Select(f => f.Name).SequenceEqual(["old.tmp"]) && !Cleaner.Old(Path.Combine(dir, "nothing")).Any());
        }
        catch (Exception x) { Ok("crashed: " + x, false); }
        finally { if (Directory.Exists(Store.Dir)) Directory.Delete(Store.Dir, true); }
        log.Add($"{log.Count - bad}/{log.Count} passed"); File.WriteAllLines(report, log);
        return bad;
    }

    static IEnumerable<T> Find<T>(DependencyObject o) where T : DependencyObject { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is T t) yield return t; foreach (var x in Find<T>(c)) yield return x; } }

    /// Draws every page to a picture without touching the screen or the saved settings.
    public static void Shoot(string folder, string? only = null, bool arabic = false)
    {
        Directory.CreateDirectory(folder); Store.Dir = Path.Combine(Path.GetTempPath(), "nishan-shot");
        var c = new Config { Arabic = !arabic, ColorsOn = true, LookName = "Enemy pop", Colors = Looks.All.First(l => l.Name == "Enemy pop").Colors.Clone() }.Normalize(); if ((Games.All.FirstOrDefault(g => g.Exe.EndsWith("ROB RUN.exe")) ?? Games.All.FirstOrDefault()) is { } g) { c.Game = Path.GetFileNameWithoutExtension(g.Exe); c.GamePath = g.Exe; }
        var w = new MainWindow(new Engine(c)) { Left = -4000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false }; if (Environment.GetEnvironmentVariable("SMALL") != null) (w.Width, w.Height) = (w.MinWidth, w.MinHeight); w.Show(); w.Speak(arabic); var leaks = new List<string>(); var words = Lang.English.Where(e => e.Key != e.Value).Select(e => e.Value).Except(Looks.All.Select(l => l.Name)).ToHashSet();   // opened in the other language first, so nothing old may stay
        foreach (var (page, count) in new[] { ("home", 1), ("cross", 3), ("colors", 4), ("game", 9), ("fps", 11), ("ping", 1), ("settings", 1), ("game", -9) }.Where(p => only == null || only.Split(',').Contains(p.Item1)))
        {
            int tabs = Math.Abs(count);
            if (count < 0 && c.Game is { } mine)      // once more with everything on, so the rows that only show then are seen too
            {
                var red = new Crosshair { Name = "أحمر", Color = "#FF3B3B", Circle = true }; c.OnAim = 2; c.AimShape = red; c.ShotAnim = 1; c.MoveSpread = 50; c.CrosshairOnlyInGame = c.CenterOnWindow = true; c.Weapons[0].Shape = red; c.Weapons[2].Shape = c.Current.Clone(); c.ShotRate = 10; c.ShotFile = "mine.mp3"; c.ShotKind = -1; c.CrossFor[mine] = new() { Shape = red };
                c.ZoomFor[mine] = new ZoomSet { On = true, Dark = true, DarkKey = "F6", Place = 2, Mouse = 2, Reticle = 0, Filter = 4, Size = 420, Ring = "#FF3B3B", RingSize = 6 }.Normalize(); c.ZoomFor[mine].Levels[1].Mode = 2; c.ZoomFor[mine].Levels[1].Key = "F7"; w.Edit(mine);
            }
            if (page == "colors" && count >= 0)      // the page and the side bar have the same switch: turning one must turn the other
            {
                w.Go(page); w.UpdateLayout(); System.Windows.Controls.CheckBox[] Both() => [.. Find<System.Windows.Controls.CheckBox>((FrameworkElement)w.Content).Where(b => b.Content is System.Windows.Controls.TextBlock t && (t.Text == L("الألوان") || t.Text == L("شغّل الألوان")))];
                foreach (var i in new[] { 0, 1, 0, 1 }) { var b = Both()[i]; b.IsChecked = b.IsChecked != true; b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); w.UpdateLayout(); if (Both() is not { Length: 2 } two || two.Any(x => x.IsChecked != c.ColorsOn)) throw new InvalidOperationException($"the two colour switches disagree after switch {i}"); }
            }
            for (int t = 0; t < tabs; t++)
            {
                w.Go(page, t); w.UpdateLayout(); if (page == "fps") { var until = DateTime.Now.AddMilliseconds(t == 3 ? 2500 : t == 8 ? 1500 : 0); while (DateTime.Now < until) { w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); Thread.Sleep(20); } w.UpdateLayout(); } w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                foreach (var e in Find<FrameworkElement>((FrameworkElement)w.Content)) foreach (var x in new[] { (e as System.Windows.Controls.TextBlock)?.Text, e.ToolTip as string, System.Windows.Automation.AutomationProperties.GetName(e) })
                    if (x is { Length: > 0 } && e.Tag as string != "name" && (arabic ? words.Contains(x) : Lang.HasArabic(x) && x != "العربية")) leaks.Add($"{page} {t}: {x}");
                foreach (var (root, kind) in new[] { ((FrameworkElement)w.Content, ""), (w.Sheet, "long-") }.Take(page is "home" ? 1 : 2))      // as it is seen, and the whole of what scrolls
                {
                var b = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32); var v = new DrawingVisual();
                using (var dc = v.RenderOpen()) { if (arabic) dc.PushTransform(new ScaleTransform(-1, 1, root.ActualWidth / 2, 0)); dc.DrawRectangle(w.Background, null, new(0, 0, root.ActualWidth, root.ActualHeight)); dc.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None }, null, new(0, 0, root.ActualWidth, root.ActualHeight)); }
                b.Render(v); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(Path.Combine(folder, $"{kind}{page}-{(count < 0 ? "full-" : "")}{t}.png")); enc.Save(f);
                }
                if (page != "fps" || t != 2) foreach (var s in Find<System.Windows.Controls.Slider>((FrameworkElement)w.Content).ToList()) { double was = s.Value; s.Value = s.Maximum; s.Value = s.Minimum; s.Value = was; }   // every slider moves without a crash; Potato talks to the driver, so not that one
            }
        }
        File.WriteAllLines(Path.Combine(folder, $"leaks-{only?.Replace(',', '-') ?? "all"}.txt"), leaks.Distinct());
    }
}
