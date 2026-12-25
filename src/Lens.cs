using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Nishan;

/// The marks of a scope, drawn around (0,0) inside a circle of radius r.
public static class Reticle
{
    public static readonly string[] Names = ["بتاعي", "خط رفيع", "قناص", "نقط", "سهم", "دايرة", "سلّم"];
    public static void Draw(DrawingContext dc, int kind, double r, double unit = 1)
    {
        if (kind == 0) return;
        foreach (var (ink, extra) in new[] { ((System.Windows.Media.Brush)new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, 0, 0, 0)), 2 * unit), (System.Windows.Media.Brushes.White, 0.0) })   // a dark edge, so it shows on snow too
        {
            System.Windows.Media.Pen thin = new(ink, unit + extra), thick = new(ink, 3 * unit + extra);
            void Line(System.Windows.Media.Pen p, double x1, double y1, double x2, double y2) => dc.DrawLine(p, new(x1 * r, y1 * r), new(x2 * r, y2 * r));
            void Dot(double x, double y, double size) => dc.DrawEllipse(ink, null, new(x * r, y * r), size * unit + extra / 2, size * unit + extra / 2);
            switch (kind)
            {
                case 1: Line(thin, -1, 0, 1, 0); Line(thin, 0, -1, 0, 1); break;
                case 2: Line(thin, -.4, 0, .4, 0); Line(thin, 0, -.4, 0, .4); Line(thick, -1, 0, -.4, 0); Line(thick, .4, 0, 1, 0); Line(thick, 0, .4, 0, 1); break;
                case 3: Line(thin, -1, 0, 1, 0); Line(thin, 0, -1, 0, 1); for (int i = -4; i <= 4; i++) if (i != 0) { Dot(i * .15, 0, 2); Dot(0, i * .15, 2); } break;
                case 4: Line(thick, -.1, .12, 0, 0); Line(thick, .1, .12, 0, 0); Line(thin, -1, 0, -.45, 0); Line(thin, .45, 0, 1, 0); for (int i = 1; i <= 3; i++) Dot(0, .12 + i * .14, 2); break;
                case 5: dc.DrawEllipse(null, thin, new(0, 0), r * .32, r * .32); Dot(0, 0, 2); Line(thin, -.55, 0, -.32, 0); Line(thin, .32, 0, .55, 0); Line(thin, 0, -.55, 0, -.32); Line(thin, 0, .32, 0, .55); break;
                case 6: Line(thin, -.5, 0, .5, 0); Line(thin, 0, -.3, 0, .85); for (int i = 1; i <= 5; i++) Line(thin, -.26 + i * .04, i * .16, .26 - i * .04, i * .16); break;
            }
        }
    }
}

/// What sits above the zoom: the scope marks, or the person's own crosshair when the zoom is not in the middle.
class Sight : Window
{
    class Marks : FrameworkElement { public int Kind; protected override void OnRender(DrawingContext dc) { dc.PushTransform(new TranslateTransform(Math.Floor(ActualWidth / 2) + .5, Math.Floor(ActualHeight / 2) + .5)); Reticle.Draw(dc, Kind, Math.Min(ActualWidth, ActualHeight) / 2); } }
    readonly Marks marks = new(); readonly CrosshairView mine = new(); readonly Grid all;
    public IntPtr Handle { get; private set; }
    public Sight()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = System.Windows.Media.Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; Topmost = true; IsHitTestVisible = false; Focusable = false; Title = "Crosshair + scope"; Width = Height = 64;
        Content = all = new Grid { Children = { marks, mine }, FlowDirection = System.Windows.FlowDirection.LeftToRight };
        SourceInitialized += (_, _) => { Handle = new WindowInteropHelper(this).Handle; Native.MakeOverlay(Handle); };
    }
    public void Open(int kind, Crosshair? cross) { var d = VisualTreeHelper.GetDpi(this); all.LayoutTransform = new ScaleTransform(1 / d.DpiScaleX, 1 / d.DpiScaleY); marks.Kind = kind; marks.InvalidateVisual(); mine.Shape = cross; Show(); }
}

/// The zoom: Windows' own magnifier control inside a click-through window.
public class Lens
{
    readonly HwndSource host; readonly IntPtr mag; readonly Sight sight = new();
    double now = 1, target = 1; bool shown, follow; int w, h, ring, side, atX = int.MinValue, atY; TimeSpan last, drawn;
    ZoomSet z = new(); Rectangle area; System.Drawing.Point aim;
    public bool Works => mag != IntPtr.Zero;
    public bool Shown => shown;
    public bool SightShown => sight.IsVisible;

    public Lens()
    {
        host = new HwndSource(new HwndSourceParameters("Crosshair + zoom", 100, 100) { WindowStyle = unchecked((int)0x82000000), ExtendedWindowStyle = 0x80000 | 0x20 | 0x80 | 0x8 | 0x08000000, PositionX = 0, PositionY = 0 });
        Native.SetLayeredWindowAttributes(host.Handle, 0, 255, 2);
        mag = Native.CreateWindowEx(0, "Magnifier", "", 0x50000000, 0, 0, 100, 100, host.Handle, IntPtr.Zero, Native.GetModuleHandle(null), IntPtr.Zero);
    }

    /// These never show inside the lens.
    public void Hide(params IntPtr[] windows) { new WindowInteropHelper(sight).EnsureHandle(); mine = [.. windows, sight.Handle]; Filter(); }
    void Filter() => Filtered = Native.MagSetWindowFilterList(mag, 0, mine.Length, mine);
    IntPtr[] mine = []; public bool Filtered { get; private set; }

    /// Colours inside the lens only. The lens has no light curve, just the matrix, so the previews use the same numbers.
    public static readonly (string Name, float[] Fx)[] Filters =
    [
        ("من غير", ColorMath.Effect(new())), ("تباين", ColorMath.Effect(new() { Contrast = 145 })), ("ألوان", ColorMath.Effect(new() { Saturation = 180, Vibrance = 40 })), ("أفتح", ColorMath.Effect(new() { Brightness = 45, Contrast = 110 })),
        ("رؤية ليلية", Green(ColorMath.Effect(new() { Saturation = 0, Brightness = 35, Contrast = 140 }))), ("أبيض وأسود", ColorMath.Effect(new() { Saturation = 0, Contrast = 115 })),
    ];
    static float[] Green(float[] fx) { for (int row = 0; row < 25; row += 5) { fx[row] *= .15f; fx[row + 2] *= .2f; } return fx; }
    /// Where the zoom sits. centre is where the person aims.
    public static (int X, int Y) Spot(ZoomSet z, Rectangle a, System.Drawing.Point centre, int w, int h, bool follow)
    {
        const int Edge = 24; var (x, y) = z.Shape == 3 ? (a.X, a.Y) : follow ? (centre.X - w / 2, centre.Y - h / 2) : z.Place switch
        {
            1 => (a.Right - w - Edge, a.Top + Edge), 2 => (a.Left + Edge, a.Top + Edge), 3 => (a.Right - w - Edge, a.Bottom - h - Edge), 4 => (a.Left + Edge, a.Bottom - h - Edge),
            5 => (a.X + (int)(a.Width * z.X) - w / 2, a.Y + (int)(a.Height * z.Y) - h / 2), _ => (centre.X - w / 2, centre.Y - h / 2),
        };
        return (Math.Clamp(x, a.Left, Math.Max(a.Left, a.Right - w)), Math.Clamp(y, a.Top, Math.Max(a.Top, a.Bottom - h)));
    }
    public static (int W, int H) SizeOf(ZoomSet z, int areaW, int areaH) => z.Shape == 3 ? (areaW, areaH) : ((int)Math.Min(z.Shape == 2 ? z.Size * 1.6 : z.Size, areaW), (int)Math.Min(z.Size, areaH));

    public void Set(double factor, ZoomSet set, Rectangle on, System.Drawing.Point centre, bool followMouse, Crosshair? cross)
    {
        if (!Works) return;
        area = on; aim = centre; follow = followMouse;
        if (factor == target) return;
        target = factor;
        if (factor > 1 && !shown)
        {
            z = set; (w, h) = SizeOf(z, area.Width, area.Height); ring = z.Shape == 3 ? 0 : (int)z.RingSize; side = Math.Min(Math.Min(w, h), 900); atX = int.MinValue; drawn = default;
            now = z.Smooth ? 1 : factor;
            host.CompositionTarget!.BackgroundColor = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(z.Ring);
            Native.SetLayeredWindowAttributes(host.Handle, 0, (byte)(z.Alpha * 2.55), 2);
            Native.SetWindowPos(mag, IntPtr.Zero, ring, ring, w - 2 * ring, h - 2 * ring, Native.NoActivate);
            Native.SetWindowRgn(host.Handle, z.Shape == 0 ? Native.CreateEllipticRgn(0, 0, w + 1, h + 1) : IntPtr.Zero, false);
            Native.SetWindowRgn(mag, z.Shape == 0 ? Native.CreateEllipticRgn(0, 0, w - 2 * ring + 1, h - 2 * ring + 1) : IntPtr.Zero, false);
            Native.MagSetColorEffect(mag, z.Filter == 0 ? null : Filters[z.Filter].Fx);
            try { Native.MagSetLensUseBitmapSmoothing(mag, z.Soft); } catch (EntryPointNotFoundException) { }   // not in every Windows
            shown = true; last = TimeSpan.Zero; Frame(null, EventArgs.Empty);
            Native.SetWindowPos(host.Handle, Native.Topmost, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize | Native.ShowWindow);
            bool apart = z.Reticle == 0 && z.ShowCross && cross != null && z.Shape != 3 && z.Place is > 0 and < 6 && !follow;
            if (z.Reticle > 0 || apart) { sight.Open(z.Reticle, apart ? cross : null); atX = int.MinValue; Frame(null, EventArgs.Empty); }
            Filter(); CompositionTarget.Rendering += Frame;      // Windows only leaves out windows that exist on the screen by now
        }
        else if (factor <= 1 && !z.Smooth) Close();
    }

    public void Close()
    {
        if (!shown) return;
        CompositionTarget.Rendering -= Frame; sight.Hide();
        Native.SetWindowPos(host.Handle, IntPtr.Zero, 0, 0, 0, 0, Native.NoActivate | Native.NoMove | Native.NoSize | Native.HideWindow);
        shown = false; target = 1;
    }

    void Frame(object? _, EventArgs e)
    {
        if (e is RenderingEventArgs r)
        {
            if (r.RenderingTime == last) return;
            double dt = last == TimeSpan.Zero ? 0 : (r.RenderingTime - last).TotalMilliseconds; last = r.RenderingTime;
            now = z.Smooth ? now + (target - now) * Math.Min(1, dt / Math.Max(1, z.Time * 280)) : target;   // about "Time" seconds until it looks finished
            if (target <= 1 && now < 1.03) { Close(); return; }
            if (z.Light && r.RenderingTime - drawn < TimeSpan.FromMilliseconds(30)) return;
            drawn = r.RenderingTime;
        }
        var c = aim; if (follow) { Native.GetCursorPos(out var m); c = m; }
        var (x, y) = Spot(z, area, c, w, h, follow);
        if (x != atX || y != atY)
        {
            atX = x; atY = y; Native.SetWindowPos(host.Handle, IntPtr.Zero, x, y, w, h, Native.NoActivate | Native.NoOrder);
            if (sight.IsVisible) Native.SetWindowPos(sight.Handle, Native.Topmost, x + (w - side) / 2, y + (h - side) / 2, side, side, Native.NoActivate | Native.NoOrder);
        }
        double f = Math.Max(1, now); int iw = w - 2 * ring, ih = h - 2 * ring, sw = Math.Max(1, (int)(iw / f)), sh = Math.Max(1, (int)(ih / f)); int l = c.X - sw / 2, t = c.Y - sh / 2;
        Native.MagSetWindowTransform(mag, [(float)f, 0, 0, 0, (float)f, 0, 0, 0, 1]);
        Native.MagSetWindowSource(mag, new RECT { L = l, T = t, R = l + sw, B = t + sh });
    }
}

/// A slower Windows pointer while the zoom is open. The old speed is written down first, and Windows itself forgets ours at the next sign-in.
public static class Pointer
{
    static string Saved => Path.Combine(Store.Dir, "mouse-original.txt"); static int was, now;
    static readonly double[] Pace = [0, .03125, .0625, .125, .25, .375, .5, .625, .75, .875, 1, 1.25, 1.5, 1.75, 2, 2.25, 2.5, 2.75, 3, 3.25, 3.5];
    /// The step of Windows' 1..20 slider that is nearest to "this many times slower".
    public static int Step(int from, double times) { double want = Pace[Math.Clamp(from, 1, 20)] * times; return Enumerable.Range(1, 20).MinBy(i => Math.Abs(Pace[i] - want)); }
    public static void Slow(double times)
    {
        if (was == 0) { was = now = Native.PointerSpeed; Directory.CreateDirectory(Store.Dir); File.WriteAllText(Saved, was.ToString()); }
        int step = Step(was, Math.Min(1, times)); if (step != now) Native.PointerSpeed = now = step;
    }
    /// Also run at the start, in case the last run died with the zoom open.
    public static void Restore()
    {
        try { if (File.Exists(Saved)) { if (int.TryParse(File.ReadAllText(Saved), out int v) && v is >= 1 and <= 20) Native.PointerSpeed = v; File.Delete(Saved); } } catch (IOException) { }
        was = 0;
    }
}
