using System.ComponentModel;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Nishan;

/// A key like "Ctrl+Alt+C", "F2" or "Mouse 5", read by asking Windows if it is down. No keyboard hook is installed.
public record Hotkey(int Vk, bool Ctrl, bool Alt, bool Shift)
{
    public static Hotkey? Parse(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var p = s.Split('+', StringSplitOptions.TrimEntries); var k = p[^1];
        int vk = k.StartsWith("Mouse ") && int.TryParse(k[6..], out int m) && m is >= 1 and <= 5 ? new[] { 0, 1, 2, 4, 5, 6 }[m]
            : k.StartsWith("Pad ") ? (Pad.Buttons.FirstOrDefault(b => b.Name == k[4..]).Bit is var bit and > 0 ? Pad.Base | bit : 0)
            : k.Length == 1 && char.IsAsciiDigit(k[0]) ? k[0]
            : Enum.TryParse<Key>(k, out var key) ? KeyInterop.VirtualKeyFromKey(key) : 0;
        return vk == 0 ? null : new(vk, p.Contains("Ctrl"), p.Contains("Alt"), p.Contains("Shift"));
    }
    public static string Text(Key k, ModifierKeys m) => (m.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") + (m.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") + (m.HasFlag(ModifierKeys.Shift) ? "Shift+" : "") + (k is >= Key.D0 and <= Key.D9 ? ((int)(k - Key.D0)).ToString() : k.ToString());
    public bool Down => (Vk >= Pad.Base ? Pad.Down(Vk) : Native.Down(Vk)) && (!Ctrl || Native.Down(0x11)) && (!Alt || Native.Down(0x12)) && (!Shift || Native.Down(0x10));
    public bool Plain => !Ctrl && !Alt && Vk is > 6 and < Pad.Base;
}

/// An Xbox controller. Its buttons are written like keys: "Pad LB".
public static class Pad
{
    public const int Base = 0x10000;
    public static readonly (string Name, int Bit)[] Buttons = [("A", 0x1000), ("B", 0x2000), ("X", 0x4000), ("Y", 0x8000), ("LB", 0x100), ("RB", 0x200), ("LT", 0x400), ("RT", 0x800), ("L3", 0x40), ("R3", 0x80), ("Up", 1), ("Down", 2), ("Left", 4), ("Right", 8), ("Back", 0x20), ("Start", 0x10)];
    static int now; static long read, wait;
    static int Now
    {
        get
        {
            long t = Environment.TickCount64; if (t - read < Math.Max(4, wait)) return now; read = t;
            try { now = Native.PadState(); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { now = -1; }
            wait = now < 0 ? 2000 : 0; return now = Math.Max(0, now);          // asking for a controller that is not there is slow
        }
    }
    public static bool Down(int vk) => (Now & vk & 0xFFFF) != 0;
    public static string? Pressed => Now is var n && n != 0 ? "Pad " + Buttons.First(b => (n & b.Bit) != 0).Name : null;
}

/// Which zoom level is open and whether Dark Boost is held, worked out from the keys alone.
public class ZoomKeys
{
    readonly double[] since = new double[3]; readonly bool[] was = new bool[3], used = new bool[3]; readonly double[] bump = new double[3]; readonly HashSet<string> held = [];
    int latched = -1; bool blocked, darkOn, darkWas, darkBlocked; double esc = -1;
    public int Open { get; private set; } = -1;
    public bool Dark { get; private set; }
    public bool Follow { get; private set; }

    public void Step(ZoomSet z, bool allowed, Func<string?, bool> down, double ms, int wheel = 0)
    {
        if (!down("Escape")) esc = -1; else if (esc < 0) esc = ms; else if (ms - esc >= 3000) { latched = -1; blocked = darkBlocked = true; darkOn = false; }      // the way out of a stuck zoom
        int hold = -1; bool any = false;
        for (int i = 0; i < 3; i++)
        {
            var l = z.Levels[i]; bool d = allowed && z.On && l.Mode > 0 && (down(l.Key) || down(l.Key2)); any |= d;
            if (d && !was[i]) { since[i] = ms; used[i] = false; }
            if (d && !blocked && ms - since[i] >= z.Wait * 1000) { if (l.Mode == 1) hold = i; else if (!used[i]) latched = latched == i ? -1 : i; used[i] = true; }
            was[i] = d;
        }
        if (!any) blocked = false;
        if (!allowed || !z.On || latched >= 0 && z.Levels[latched].Mode != 2) latched = -1;
        Open = hold >= 0 ? hold : latched;
        bool Tap(string id, string? key) => down(key) ? held.Add(id) : held.Remove(id) && false;
        bool more = Tap("in", z.KeyIn), less = Tap("out", z.KeyOut), back = Tap("back", z.KeyBack), follow = Tap("follow", z.KeyFollow);
        if (Open < 0) { if (!z.Keep) { Array.Clear(bump); Follow = false; } }
        else
        {
            double f = z.Levels[Open].Factor, b = back ? 0 : bump[Open] + ((more ? 1 : 0) - (less ? 1 : 0) + (z.Wheel ? wheel : 0)) * z.Step;
            bump[Open] = Math.Clamp(f + b, 1.2, 10) - f; if (follow) Follow = !Follow;
        }

        bool k = allowed && z.Dark && (down(z.DarkKey) || down(z.DarkKey2)); if (!k) darkBlocked = false;
        if (z.DarkToggle) { if (k && !darkWas && !darkBlocked) darkOn = !darkOn; if (!allowed || !z.Dark) darkOn = false; Dark = darkOn; } else { darkOn = false; Dark = k && !darkBlocked; }
        darkWas = k;
    }
    public double Factor(ZoomSet z) => Open < 0 ? 1 : z.Levels[Open].Factor + bump[Open];
}

/// The colour that stands out most from what is behind the crosshair.
public static class Adapt
{
    static readonly System.Drawing.Color[] Choices = [.. new[] { "#00FF00", "#FF00FF", "#00FFFF", "#FFFF00", "#FF2020", "#FFFFFF" }.Select(System.Drawing.ColorTranslator.FromHtml)];
    static double Far(System.Drawing.Color a, System.Drawing.Color b) { double r = (a.R + b.R) / 2.0, x = a.R - b.R, y = a.G - b.G, z = a.B - b.B; return Math.Sqrt((2 + r / 256) * x * x + 4 * y * y + (2 + (255 - r) / 256) * z * z); }
    static string Hex(System.Drawing.Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    /// Stays with the colour it has unless another one is clearly better, so it does not flicker.
    public static string Pick(System.Drawing.Color behind, string? now)
    {
        var best = Choices.MaxBy(c => Far(c, behind)); return now != null && Far(System.Drawing.ColorTranslator.FromHtml(now), behind) * 1.2 >= Far(best, behind) ? now : Hex(best);
    }
    /// The average of a small ring of the screen around the crosshair, not the crosshair itself.
    public static System.Drawing.Color? Behind(System.Drawing.Point centre, int inner)
    {
        int half = inner + 10; using var b = new System.Drawing.Bitmap(half * 2, half * 2);
        try { using var g = System.Drawing.Graphics.FromImage(b); g.CopyFromScreen(centre.X - half, centre.Y - half, 0, 0, b.Size); } catch (Win32Exception) { return null; }
        long r = 0, gr = 0, bl = 0, n = 0;
        for (int y = 0; y < half * 2; y += 3) for (int x = 0; x < half * 2; x += 3) if (Math.Abs(x - half) > inner || Math.Abs(y - half) > inner) { var p = b.GetPixel(x, y); r += p.R; gr += p.G; bl += p.B; n++; }
        return System.Drawing.Color.FromArgb((int)(r / n), (int)(gr / n), (int)(bl / n));
    }
}

/// Small text in the corner: the frame counter and short notices.
public class Hud : Window
{
    readonly TextBlock text = new() { FontFamily = new("Bahnschrift, Segoe UI"), FontSize = 18, Foreground = Brushes.White };
    DateTime until; string notice = "", fps = "";
    public IntPtr Handle { get; private set; }
    public Hud()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; IsHitTestVisible = false; Focusable = false;
        SizeToContent = SizeToContent.WidthAndHeight; Left = 16; Top = 16; Title = "Crosshair + text";
        Content = new Border { Background = new SolidColorBrush(Color.FromArgb(170, 8, 12, 18)), Padding = new(10, 4, 10, 4), Child = text };
        SourceInitialized += (_, _) => { Handle = new WindowInteropHelper(this).Handle; Native.MakeOverlay(Handle); };
    }
    public void Notice(string s, double seconds = 1.8) { notice = L(s); until = DateTime.Now.AddSeconds(seconds); Refresh(); }
    public void Fps(string s, Config c) { fps = L(s); Refresh(c); }
    public static readonly string[] Colors = ["#FFFFFF", "#3DDC84", "#3CD7FF", "#FFE04A", "#FF7AC6"];
    public static readonly double[] Sizes = [14, 18, 26];
    public void Refresh(Config? c = null)
    {
        if (c != null) { corner = c.HudCorner; text.FontSize = Sizes[c.HudSize]; text.Foreground = (Brush)new BrushConverter().ConvertFromString(Colors[c.HudColor])!; }
        text.Text = DateTime.Now < until ? notice : fps;
        if (text.Text == "") { if (IsVisible) Hide(); return; }
        if (!IsVisible) Show();
        UpdateLayout(); Left = corner % 2 == 0 ? 16 : SystemParameters.PrimaryScreenWidth - ActualWidth - 16; Top = corner < 2 ? 16 : SystemParameters.PrimaryScreenHeight - ActualHeight - 16;
    }
    int corner;
}

/// Frames per second from RivaTuner, when it is running. We never measure inside the game ourselves.
public static class Rtss
{
    public static bool Running { get { try { using var f = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read); return true; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } } }
    public static (int Pid, double Fps, double FrameMs)? Read(int wanted)
    {
        try
        {
            using var f = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read);
            using var v = f.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
            if (v.ReadUInt32(0) != 0x52545353) return null;
            uint size = v.ReadUInt32(8), at = v.ReadUInt32(12), n = v.ReadUInt32(16);
            for (uint i = 0; i < n && at + (i + 1) * (long)size <= v.Capacity; i++)
            {
                long o = at + i * (long)size; int pid = v.ReadInt32(o);
                if (pid == 0 || pid != wanted) continue;
                uint t0 = v.ReadUInt32(o + 268), t1 = v.ReadUInt32(o + 272), frames = v.ReadUInt32(o + 276), us = v.ReadUInt32(o + 280);
                if (unchecked((uint)Environment.TickCount - t1) > 3000 || t1 == t0) return null;
                return (pid, 1000.0 * frames / (t1 - t0), us / 1000.0);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
        return null;
    }
}

/// Frame times turned into the numbers people talk about. The samples are evenly spaced in time, so a slow frame is met more often: dividing by its length undoes that.
public static class Frames
{
    public static (double Avg, double Low, double Lowest, int Freezes) Of(IReadOnlyCollection<double> ms)
    {
        if (ms.Count == 0) return default;
        double all = ms.Sum(x => 1 / x); var slow = ms.OrderDescending().ToList();
        double Low(double part) { double w = 0; int n = 0; while (n < slow.Count && (n == 0 || w < all * part)) w += 1 / slow[n++]; return 1000 * w / n; }
        double usual = slow[slow.Count / 2], last = 0; int freezes = 0; foreach (var x in ms) { if (x > 50 && x > usual * 3 && x != last) freezes++; last = x; }
        return (1000 * all / ms.Count, Low(.01), Low(.001), freezes);
    }
}

public class Engine
{
    public readonly Session Session; readonly Queue<double> recent = [];
    public readonly Config C;
    public readonly Overlay Overlay = new();
    public readonly Lens Lens;
    public readonly Hud Hud = new();
    public event Action? Changed;           // something was switched by a key: the open page redraws its switches
    public event Action? PanelKey;
    public bool KeysPaused;
    public bool InGame { get; private set; }
    public string? ActiveGame { get; private set; }
    public int ActivePid { get; private set; }

    readonly DispatcherTimer timer = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(8) };
    readonly Dictionary<string, Hotkey?> parsed = [];
    readonly HashSet<string> held = [];
    IntPtr lastWindow; bool colorsDirty = true, saveDirty, comparing, lensWas; double dark, kick; long watchAt; int weapon = -1, wheel; Crosshair? drawn;
    readonly ZoomKeys zoom = new(); System.Drawing.Rectangle area; System.Drawing.Point centre; volatile string? tone; volatile bool looking; long lookAt;
    long lastMs, nextShot, saveAt;
    readonly Stopwatch clock = Stopwatch.StartNew();

    public Engine(Config c)
    {
        Screen.Start();          // the magnifier has to be awake before a lens can exist
        C = c; Lens = new(); Session = new(this);
        timer.Tick += (_, _) => Tick();
    }

    public void Start()
    {
        new WindowInteropHelper(Overlay).EnsureHandle(); new WindowInteropHelper(Hud).EnsureHandle();
        Lens.Hide(Overlay.Handle, Hud.Handle); Pointer.Restore(); Where();
        HwndSource.FromHwnd(Hud.Handle).AddHook((IntPtr h, int m, IntPtr a, IntPtr b, ref bool done) => { if (m == 0xFF) wheel += Native.Wheel(b); return IntPtr.Zero; });
        Draw(); timer.Start();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Overlay.Dispatcher.BeginInvoke(Draw);   // a new size moves the middle of the screen
    }

    public void Stop() { timer.Stop(); Session.End(); Lens.Close(); Pointer.Restore(); Screen.Reset(); Store.Save(C); }

    /// Call after changing any setting.
    public void Touch() { colorsDirty = true; drawn = null; saveDirty = true; saveAt = clock.ElapsedMilliseconds + 400; }
    public void Notify() => Changed?.Invoke();
    public event Action? Watched;                // four times a second

    public ColorSettings ActiveColors => InGame && ActiveGame != null && C.PerGame.TryGetValue(ActiveGame, out var p) ? p.Colors : C.Colors;
    bool Live => InGame || C.Everywhere;
    public ZoomSet Zoom => InGame && ActiveGame != null && C.ZoomFor.TryGetValue(ActiveGame, out var z) ? z : C.Zoom;
    GameCross? Own => InGame && ActiveGame != null && C.CrossFor.TryGetValue(ActiveGame, out var g) ? g : null;

    /// The screen the game is on, and the pixel the person aims with.
    void Where()
    {
        area = InGame ? System.Windows.Forms.Screen.FromHandle(lastWindow).Bounds : System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        var r = C.CenterOnWindow && InGame && Native.Inside(lastWindow) is { } inside ? inside : area; var own = Own;
        var c = new System.Drawing.Point(r.X + r.Width / 2 + (own?.X ?? C.OffsetX), r.Y + r.Height / 2 + (own?.Y ?? C.OffsetY));
        if (c != centre) { centre = c; if (Overlay.IsVisible) Overlay.Place(c); }
    }

    /// How a crosshair answers shooting and walking. Also used by the board on the page.
    public static void Feel(CrosshairView v, Config c, double kick, bool moving, string? tone, double dt)
    {
        double spread = (c.ShotAnim == 1 ? kick * c.ShotKick * .12 : 0) + (moving ? c.MoveSpread * .08 : 0);
        v.Spread += (spread - v.Spread) * Math.Min(1, dt / 30);
        v.Lift = c.ShotAnim == 2 ? kick * c.ShotKick * .16 : 0;
        v.Tone = c.ShotAnim == 3 && kick > .35 ? "#FFFFFF" : tone;
    }

    bool Down(string? key)
    {
        if (key == null) return false;
        if (!parsed.TryGetValue(key, out var h)) parsed[key] = h = Hotkey.Parse(key);
        if (h == null || KeysPaused) return false;
        if (h.Plain && Keyboard.FocusedElement is TextBox) return false;
        return h.Down;
    }
    /// True once per press.
    bool Pressed(string id, string? key) => Down(key) ? held.Add(id) : held.Remove(id) && false;

    void Tick()
    {
        long ms = clock.ElapsedMilliseconds; double dt = Math.Min(100, ms - lastMs); lastMs = ms;
        if (ms >= watchAt)
        {
            watchAt = ms + 240; Watch(); Watched?.Invoke(); if (Screen.Refused) colorsDirty = true;
            var pace = TimeSpan.FromMilliseconds(Live ? 8 : 25); if (timer.Interval != pace) timer.Interval = pace;      // on the desktop only the switch keys matter, and those are held longer than this
        }

        if (Pressed("toggle", C.Keys["toggle"])) { C.CrosshairOn = !C.CrosshairOn; Touch(); Notify(); }
        if (Pressed("panel", C.Keys["panel"])) PanelKey?.Invoke();
        if (Pressed("colors", C.Keys["colors"])) { C.ColorsOn = !C.ColorsOn; Touch(); Hud.Notice(C.ColorsOn ? "الألوان شغالة" : "الألوان مقفولة"); Notify(); }
        if (Pressed("fps", C.Keys["fps"])) { C.FpsCounter = !C.FpsCounter; Touch(); Notify(); }
        if (Pressed("next", C.Keys["next"])) NextLook();
        if (C.FpsCounter && C.HudLow && InGame && Rtss.Read(ActivePid) is { FrameMs: > 0 } now) { recent.Enqueue(now.FrameMs); if (recent.Count > 1500) recent.Dequeue(); }
        bool cmp = Down(C.Keys["compare"]); if (cmp != comparing) { comparing = cmp; colorsDirty = true; }

        var z = Zoom; zoom.Step(z, Live, Down, ms, Interlocked.Exchange(ref wheel, 0));
        double goal = zoom.Dark ? z.DarkForce / 100 : 0, step = dt / (z.DarkTime * 1000);      // slides in and out instead of flashing
        if (dark != goal) { dark = goal > dark ? Math.Min(goal, dark + step) : Math.Max(goal, dark - step); colorsDirty = true; }

        double factor = zoom.Factor(z); bool follow = zoom.Follow != (z.Place == 6), middle = z.Shape == 3 || z.Place == 0 && !follow;
        Lens.Set(factor, z, area, centre, follow, Own?.Shape ?? C.Current);
        bool open = zoom.Open >= 0 && Lens.Works;
        if (open != lensWas)
        {
            lensWas = open; if (z.Wheel || !open) Native.MouseReports(Hud.Handle, open, true); if (!open) Pointer.Restore();
            if (open && Overlay.IsVisible) Native.SetWindowPos(Overlay.Handle, Native.Topmost, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize);   // the crosshair stays above the glass
        }
        if (open && z.Mouse > 0) Pointer.Slow(z.Mouse == 1 ? 1 / factor : z.MouseSpeed / 100);

        bool aim = InGame && Native.Down(2), fire = InGame && Native.Down(1);
        if (aim) Session.AimMs += dt;
        if (fire && !held.Contains("fire")) Session.Clicks++;
        if (C.WeaponsOn && InGame) for (int i = 0; i < C.Weapons.Count; i++) if (C.Weapons[i].Shape != null && Pressed("w" + i, C.Weapons[i].Key)) weapon = i;
        if (!C.WeaponsOn) weapon = -1;
        if (fire ? held.Add("fire") || (C.ShotRate > 0 && ms >= nextShot) : held.Remove("fire") && false)
        {
            nextShot = ms + (long)(C.ShotRate > 0 ? 1000 / C.ShotRate : 0); kick = 1;
            if (C.ShotSound && (C.ShotAlways || !Native.PointerShown)) ShotSound.Play(C.ShotKind, C.ShotVolume, C.ShotFile);
        }
        kick = Math.Max(0, kick - dt / 180);
        bool moving = InGame && C.MoveSpread > 0 && (Native.Down('W') || Native.Down('A') || Native.Down('S') || Native.Down('D'));
        Feel(Overlay.View, C, kick, moving, C.AdaptColor ? tone : null, dt);

        bool show = C.CrosshairOn && (InGame || !C.CrosshairOnlyInGame) && !(aim && C.OnAim == 1) && !(open && middle && (z.Reticle > 0 || !z.ShowCross));
        var shape = aim && C.OnAim == 2 && C.AimShape != null ? C.AimShape : weapon >= 0 && C.Weapons[weapon].Shape is { } w ? w : Own?.Shape ?? C.Current;
        if (shape != drawn) { drawn = shape; Where(); Overlay.Update(shape, centre); }
        if (show != Overlay.IsVisible) { if (show) { Overlay.Show(); Overlay.Place(centre); } else Overlay.Hide(); }

        if (colorsDirty) { colorsDirty = false; Screen.Set(C.ColorsOn && Live && !comparing ? ActiveColors : null, dark, z.DarkTint); }
        if (C.AdaptColor && show && !looking && ms >= lookAt)
        {
            looking = true; lookAt = ms + 200; var at = centre; int inner = Math.Min(200, (int)CrosshairView.Extent(shape) + 20);
            Task.Run(() => { try { if (Adapt.Behind(at, inner) is { } b) tone = Adapt.Pick(b, tone); } finally { looking = false; } });
        }
        if (saveDirty && ms > saveAt) { saveDirty = false; try { Store.Save(C); } catch (IOException) { saveDirty = true; saveAt = ms + 2000; } }
    }

    public void Draw() { drawn = null; Where(); Overlay.Update(C.Current, centre); }

    void NextLook()
    {
        var names = C.Favourites.Count > 0 ? C.Favourites : [.. Looks.All.Where(l => l.Group == Looks.Main).Select(l => l.Name)];
        var name = names[(names.IndexOf(C.LookName) + 1) % names.Count];
        if (FindLook(name) is not { } s) { C.Favourites.Remove(name); return; }
        C.Colors = s.Clone(); C.LookName = name; C.ColorsOn = true; Touch(); Hud.Notice(name); Notify();
    }
    public ColorSettings? FindLook(string name) => Looks.All.FirstOrDefault(l => l.Name == name)?.Colors ?? C.MyLooks.FirstOrDefault(l => l.Name == name)?.Colors;

    /// Four times a second: which window is in front, and is it the game?
    void Watch()
    {
        var h = Native.GetForegroundWindow();
        Native.GetWindowThreadProcessId(h, out int pid);
        bool ours = pid == Environment.ProcessId, was = InGame;
        if (!ours)                                        // our own panel over the game keeps the game's settings on
        {
            if (h != lastWindow || C.Game == null)
            {
                lastWindow = h;
                string? name = null;
                try { if (pid > 0) { using var p = Process.GetProcessById(pid); name = p.ProcessName; } } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { }
                InGame = name != null && (C.Game != null && name.Equals(C.Game, StringComparison.OrdinalIgnoreCase) || C.CrossFor.ContainsKey(name) || C.ZoomFor.ContainsKey(name) || C.PerGame.ContainsKey(name) || C.Game == null && name != "explorer" && FillsScreen(h));
                ActiveGame = InGame ? name : null; ActivePid = InGame ? pid : 0;
            }
        }
        if (was != InGame) { colorsDirty = true; drawn = null; }      // this game may have its own crosshair
        Where();
        if (Overlay.IsVisible) Native.SetWindowPos(Overlay.Handle, Native.Topmost, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize);
        Hud.Fps(C.FpsCounter && ActivePid != 0 ? Rtss.Read(ActivePid) is { } r ? $"{r.Fps:0} FPS" + (C.HudLow && recent.Count > 200 ? $"   1%  {Frames.Of(recent).Low:0}" : "") : "شغّل RivaTuner عشان العداد" : "", C);
        Session.Watch();
    }

    public void GameChanged() { lastWindow = IntPtr.Zero; InGame = false; ActiveGame = null; ActivePid = 0; recent.Clear(); Touch(); }

    static bool FillsScreen(IntPtr h)
    {
        if (h == IntPtr.Zero || Native.ClassOf(h) is "Progman" or "WorkerW" or "XamlExplorerHostIslandWindow" || !Native.GetWindowRect(h, out var r)) return false;
        var b = System.Windows.Forms.Screen.FromHandle(h).Bounds;
        return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
    }
}
