using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Nishan;

/// Nishan.exe --live folder: about ten seconds on the real screen, in front of a pretend full-screen game.
static class LiveTest
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool on);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    /// Windows keeps new windows behind when nobody has touched the PC for a while, so the pretend game asks through the window that is in front.
    static void ToFront(Window w)
    {
        uint me = GetCurrentThreadId(), front = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out _); bool joined = front != 0 && front != me && AttachThreadInput(me, front, true);
        SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(w).Handle); w.Activate(); if (joined) AttachThreadInput(me, front, false);
    }

    public static void FakeGame()
    {
        var w = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, WindowState = WindowState.Maximized, Title = "Nishan fake game", Topmost = true, Content = new Image { Source = Scenes.Get(Scenes.Drawn[3]), Stretch = Stretch.UniformToFill } };
        w.Loaded += async (_, _) => { ToFront(w); await Task.Delay(50000); Application.Current.Shutdown(); };
        w.Show();
    }

    public static async void Run(string folder)
    {
        var log = new List<string>(); int bad = 0; Directory.CreateDirectory(folder);
        void Ok(string what, bool pass, string more = "") { log.Add((pass ? "ok    " : "FAIL  ") + what + (more == "" ? "" : "   [" + more + "]")); if (!pass) bad++; }
        Store.Dir = Path.Combine(Path.GetTempPath(), "nishan-live"); if (Directory.Exists(Store.Dir)) Directory.Delete(Store.Dir, true); Directory.CreateDirectory(Store.Dir);
        ushort[] Ramp() { var r = new ushort[768]; var dc = Native.GetDC(IntPtr.Zero); Native.GetDeviceGammaRamp(dc, r); Native.ReleaseDC(IntPtr.Zero, dc); return r; }
        float[] Fx() { var m = new float[25]; Native.MagGetFullscreenColorEffect(m); return m; }
        static bool Near(float[] a, float[] b) => a.Zip(b).All(p => Math.Abs(p.First - p.Second) < .001);
        System.Drawing.Bitmap Grab(int x, int y, int w, int h) { var b = new System.Drawing.Bitmap(w, h); using var g = System.Drawing.Graphics.FromImage(b); g.CopyFromScreen(x, y, 0, 0, b.Size); return b; }
        async Task Hold(byte vk, Func<Task> body) { Native.keybd_event(vk, 0, 0, 0); await Task.Delay(500); try { await body(); } finally { Native.keybd_event(vk, 0, 2, 0); } await Task.Delay(500); }

        static async Task<double> Busy(int ms) { using var p = Process.GetCurrentProcess(); var t = p.TotalProcessorTime; await Task.Delay(ms); p.Refresh(); return (p.TotalProcessorTime - t).TotalMilliseconds / ms * 100; }
        static long Memory() { using var p = Process.GetCurrentProcess(); return p.PrivateMemorySize64 >> 20; }

        Process? game = null; Engine? e = null; var before = Ramp();
        try
        {
            var look = Looks.All.First(l => l.Name == "Enemy pop");
            var c = new Config { ColorsOn = true, Colors = look.Colors.Clone(), LookName = look.Name, AdaptColor = false, Zoom = new() { On = true, Size = 400, Dark = true, DarkKey = "F15" }, Game = Path.GetFileNameWithoutExtension(Environment.ProcessPath!), AutoSession = true, SessionSetup = "x", CalmApps = false, Current = new() { Color = "#0000FF" } }.Normalize();
            c.CrossFor[c.Game!] = new() { X = 300, Y = -200, Shape = new() { Color = "#FF0000", LenH = 20, LenV = 20, Thick = 4, Gap = 4 } };      // the red one belongs to the game only
            c.Keys["colors"] = "F13"; c.Zoom.Levels[0].Key = "F14"; (c.Zoom.Levels[1].Key, c.Zoom.Levels[1].Mode) = ("F17", 2); c.Keys["compare"] = "F16"; c.Keys["toggle"] = null; c.Keys["panel"] = null;
            e = new Engine(c); e.Start(); await Task.Delay(600);
            Ok("colours wait for a game", !e.InGame && Near(Fx(), ColorMath.Effect(Looks.Neutral)));

            var win = new MainWindow(e) { ShowActivated = false }; win.Show(); win.Go("colors"); await Task.Delay(1500); long open = Memory(); bool awake = !win.Resting;
            game = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--fake-game"))!; await Task.Delay(3000);
            var front = Native.GetForegroundWindow(); Native.GetWindowThreadProcessId(front, out int frontPid); Native.GetWindowRect(front, out var fr);
            Ok("the full-screen game is noticed", e.InGame, $"{e.ActiveGame ?? "none"}; game window in front: {frontPid == game.Id}, class {Native.ClassOf(front)}, {fr.L},{fr.T},{fr.R},{fr.B}");
            if (e.InGame)
            {
                double play = await Busy(12000);      // Windows counts processor time in steps of 15.6 ms, so a short look says little
                Ok("Nishan's page rests while the game is in front", awake && win.Resting, $"{open} MB with the page, {Memory()} MB resting"); Ok("next to nothing is used while playing", play < 6, $"{play:0.0}% of one core");
                Ok("the look is on the real screen", Near(Fx(), ColorMath.Effect(look.Colors)), Screen.Problem ?? "");
                var lit = Ramp(); Ok("the light curve is on the real screen", !Ramp().SequenceEqual(before) && File.Exists(Path.Combine(Store.Dir, "screen-original.bin")));
                var b = System.Windows.Forms.Screen.PrimaryScreen!.Bounds; int cx = b.Width / 2 + 300, cy = b.Height / 2 - 200;
                using (var pic = Grab(cx - 40, cy - 40, 80, 80))
                {
                    bool Red(int x, int y) { var p = pic.GetPixel(40 + x, 40 + y); return p.R > 200 && p.G < 60 && p.B < 60; } bool Black(int x, int y) { var p = pic.GetPixel(40 + x, 40 + y); return p.R + p.G + p.B < 30; }
                    Ok("the game's own crosshair is there, pixel exact", Red(4, -2) && Red(23, 1) && Red(-5, 0) && Red(-24, 0) && Red(0, 4) && Red(0, -5) && Black(3, 0) && Black(24, 0) && Black(10, 2) && Black(10, -3) && !Red(0, 0));
                    pic.Save(Path.Combine(folder, "crosshair.png"));
                }
                Native.GetWindowThreadProcessId(Native.WindowFromPoint(new(cx + 10, cy)), out int under); Ok("clicks go through to the game", under == game.Id);
                await Hold(0x7F, () => { Ok("compare shows the original colours", Near(Fx(), ColorMath.Effect(Looks.Neutral))); return Task.CompletedTask; });
                Ok("the light comes back after compare", Ramp().SequenceEqual(lit), $"{lit[40]} before, {Ramp()[40]} after; {(Screen.Refused ? "refused" : "not refused")}"); var normal = Ramp(); await Hold(0x7E, () => { Ok("Dark Boost brightens the dark", Ramp()[40] > normal[40] + 2000, $"{normal[40]} to {Ramp()[40]}"); return Task.CompletedTask; }); var gone = System.Diagnostics.Stopwatch.StartNew(); int off() => Ramp().Zip(normal, (a, b) => Math.Abs(a - b)).Max(); int late = off(); while (off() > 0 && gone.ElapsedMilliseconds < 2500) await Task.Delay(50); Ok("Dark Boost lets go", late == 0, $"off by {late} after 500 ms, {off()} after {500 + gone.ElapsedMilliseconds} ms; {Screen.Problem ?? "no refusal"}");
                using (var plain = Grab(cx - 200, cy - 200, 400, 400)) await Hold(0x7D, () =>
                {
                    using var zoomed = Grab(cx - 200, cy - 200, 400, 400); zoomed.Save(Path.Combine(folder, "zoom.png")); plain.Save(Path.Combine(folder, "no-zoom.png"));
                    double diff = 0; int n = 0; int detail = 0; for (int y = -180; y < 180; y += 4) for (int x = -180; x < 180; x += 4) { if (x * x + y * y > 180 * 180 || Math.Abs(x) < 60 && Math.Abs(y) < 60) continue;      // the crosshair itself does not grow
                        if (zoomed.GetPixel(200 + x, 200 + y).R > 120) detail++; var p = zoomed.GetPixel(200 + x, 200 + y); var q = plain.GetPixel(200 + x / 2, 200 + y / 2); diff += Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B); n += 3; }
                    { var p = zoomed.GetPixel(210, 200); Ok("the crosshair stays above the lens", p.R > 200 && p.G < 60 && p.B < 60); p = zoomed.GetPixel(236, 200); Ok("the lens leaves out our own crosshair", p.R < 150, $"filter accepted: {e.Lens.Filtered}, seen {p.R},{p.G},{p.B}"); }
                    Ok("the lens shows what the crosshair points at, at 2x", e.Lens.Shown && diff / n < 14 && detail > 20, $"difference {diff / n:0.0}, {detail} bright samples"); return Task.CompletedTask;
                });
                Ok("the lens closes", !e.Lens.Shown);
                async Task Tap(byte vk) { Native.keybd_event(vk, 0, 0, 0); await Task.Delay(100); Native.keybd_event(vk, 0, 2, 0); await Task.Delay(600); }
                c.Zoom.Reticle = 2; c.Zoom.Filter = 4; await Tap(0x80); bool opened = e.Lens.Shown && e.Lens.SightShown && !e.Overlay.IsVisible;
                using (var night = Grab(cx - 200, cy - 200, 400, 400)) { night.Save(Path.Combine(folder, "scope.png")); long g = 0, r = 0; for (int i = 40; i < 160; i += 5) { var p = night.GetPixel(i + 40, 260); g += p.G; r += p.R; } Ok("one press opens it with scope marks and a green filter", opened && g > r * 2, $"green {g}, red {r}"); var q = night.GetPixel(260, 204); Ok("the scope marks are not magnified", q.G > 12, $"seen {q.R},{q.G},{q.B}"); }
                await Tap(0x80); Ok("one press closes it and the crosshair is back", !e.Lens.Shown && !e.Lens.SightShown && e.Overlay.IsVisible); c.Zoom.Reticle = c.Zoom.Filter = 0;
                c.AdaptColor = true; await Task.Delay(700); var want = e.Overlay.View.Tone; using (var one = Grab(cx + 8, cy - 2, 4, 4)) { var p = one.GetPixel(2, 2); Ok("the adapting colour is on the screen", want != null && Math.Abs(p.R - Convert.ToInt32(want[1..3], 16)) < 60 && Math.Abs(p.G - Convert.ToInt32(want[3..5], 16)) < 60, $"{want}, seen {p.R},{p.G},{p.B}"); } c.AdaptColor = false; await Task.Delay(100);
                Native.keybd_event(0x7C, 0, 0, 0); await Task.Delay(120); Native.keybd_event(0x7C, 0, 2, 0); await Task.Delay(300); Ok("the colour key switches it off", !c.ColorsOn && Ramp().SequenceEqual(before)); c.ColorsOn = true; e.Touch(); await Task.Delay(200);
            }
            Ok("the session starts with the game", !e.InGame || e.Session.Pid == game.Id);
            game.Kill(); await Task.Delay(2500); Ok("the session ends with it", e.Session.Pid == 0); Ok("the page comes back after the game", !win.Resting && win.Sheet.ActualHeight > 100); win.Hide(); await Task.Delay(1200); Ok("the page rests in the tray too", win.Resting); Ok("your own crosshair comes back", e.Overlay.View.Shape == c.Current); Ok("colours leave with the game", !e.InGame && Near(Fx(), ColorMath.Effect(Looks.Neutral)) && Ramp().SequenceEqual(before));
            double used = await Busy(4000);
            Ok("almost no processor use when idle", used < 5, $"{used:0.0}% of one core");
            var wav = Path.Combine(Store.Dir, "a.wav"); File.WriteAllBytes(wav, ShotSound.Wav(0, 1)); var good = await ShotSound.Import(wav); var fake = Path.Combine(Store.Dir, "b.mp3"); File.WriteAllText(fake, "hello"); var refused = await ShotSound.Import(fake); Ok("your own sound: a real one is taken, a fake one is refused", good.Name == "a.wav" && File.Exists(Path.Combine(ShotSound.Folder, "a.wav")) && refused.Name == null, good.Problem ?? refused.Problem ?? "");
        }
        catch (Exception x) { Ok("crashed: " + x, false); }
        finally { if (game is { HasExited: false }) game.Kill(); e?.Stop(); }
        Ok("the screen is exactly as it was", Ramp().SequenceEqual(before) && Near(Fx(), ColorMath.Effect(Looks.Neutral)));
        log.Add($"{log.Count - bad}/{log.Count} passed"); File.WriteAllLines(Path.Combine(folder, "live.txt"), log); Application.Current.Shutdown(bad);
    }
}
