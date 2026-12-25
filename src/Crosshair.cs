using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Nishan;

/// Draws a crosshair around its own centre. One unit is one screen pixel; Zoom enlarges it for previews.
public class CrosshairView : FrameworkElement
{
    readonly DrawingVisual glow = new(), body = new();
    readonly VisualCollection kids;
    readonly DispatcherTimer gif = new();
    Crosshair? shape; double zoom = 1, spread; int frame;

    public CrosshairView()
    {
        kids = new(this) { glow, body };
        FlowDirection = FlowDirection.LeftToRight; IsHitTestVisible = false;
        gif.Tick += (_, _) => { frame++; Redraw(); };
        Unloaded += (_, _) => gif.Stop();
        Loaded += (_, _) => Redraw();
    }

    public Crosshair? Shape { get => shape; set { shape = value; frame = 0; Redraw(); } }
    public double Zoom { get => zoom; set { zoom = value; Redraw(); } }
    public double Spread { get => spread; set { if (Math.Abs(spread - value) < .05) return; spread = value; Redraw(); } }

    /// Pixels up, for the jump of a shot. Moves the finished picture, so nothing is drawn again.
    public double Lift { set { double v = -Math.Round(value) * zoom; if (RenderTransform is TranslateTransform t && t.Y == v || v == 0 && RenderTransform == Transform.Identity) return; RenderTransform = v == 0 ? Transform.Identity : new TranslateTransform(0, v); } }
    /// One colour for everything, instead of the shape's own.
    public string? Tone { get => tone; set { if (tone == value) return; tone = value; Redraw(); } }
    string? tone;

    protected override int VisualChildrenCount => kids.Count;
    protected override Visual GetVisualChild(int i) => kids[i];
    protected override Size MeasureOverride(Size a) => new(0, 0);
    protected override Size ArrangeOverride(Size s)
    {
        // Land on a whole pixel, otherwise every line turns into two grey ones.
        glow.Offset = body.Offset = new Vector(Math.Floor(s.Width / 2), Math.Floor(s.Height / 2));
        return s;
    }

    public void Redraw()
    {
        gif.Stop();
        using var g = glow.RenderOpen(); using var b = body.RenderOpen();
        glow.Effect = null;
        if (shape == null) return;
        Opacity = shape.Opacity / 100;
        var t = new ScaleTransform(zoom, zoom);
        g.PushTransform(t); b.PushTransform(t);
        foreach (var s in new[] { shape, shape.Second })
        {
            if (s == null) continue;
            if (s.Rotation != 0) { g.PushTransform(new RotateTransform(s.Rotation)); b.PushTransform(new RotateTransform(s.Rotation)); }
            if (s.Neon > 0)
            {
                var c = Brush(tone ?? s.NeonColor ?? s.Color); c.Opacity = s.Neon / 100;
                var pen = new Pen(c, 2 + s.NeonSpread / 3) { LineJoin = PenLineJoin.Round };
                foreach (var (geo, _) in Pieces(s, spread)) g.DrawGeometry(c, pen, geo);
                glow.Effect = new BlurEffect { Radius = s.NeonSpread * 2.2 * zoom, KernelType = KernelType.Gaussian };
            }
            var pieces = Pieces(s, spread).ToList();
            if (s.Outline > 0) { var pen = new Pen(Brushes.Black, s.Outline * 2); foreach (var (geo, _) in pieces) b.DrawGeometry(Brushes.Black, pen, geo); }
            foreach (var (geo, col) in pieces) b.DrawGeometry(Brush(tone ?? col), null, geo);
            if (Pictures.Get(s.Image) is { } p)
            {
                var img = p.Frames[frame % p.Frames.Length];
                double k = s.ImageSize * s.Size / 100 / Math.Max(img.PixelWidth, img.PixelHeight), w = Math.Round(img.PixelWidth * k), h = Math.Round(img.PixelHeight * k);
                b.DrawImage(img, new Rect(-Math.Floor(w / 2), -Math.Floor(h / 2), w, h));
                if (p.Frames.Length > 1 && IsLoaded) { gif.Interval = p.Delay; gif.Start(); }
            }
            if (s.Rotation != 0) { g.Pop(); b.Pop(); }
        }
    }

    static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));

    /// Half the width of everything drawn, so the overlay window can stay small.
    public static double Extent(Crosshair s)
    {
        double e = s.Second is { } two ? Extent(two) : 0;
        foreach (var (g, _) in Pieces(s, 0)) { var r = g.Bounds; if (!r.IsEmpty) e = Math.Max(e, Math.Max(Math.Max(-r.Left, r.Right), Math.Max(-r.Top, r.Bottom))); }
        if (s.Image != null) e = Math.Max(e, s.ImageSize * s.Size / 200);
        return e * (s.Rotation != 0 ? 1.42 : 1) + s.Outline + (s.Neon > 0 ? s.NeonSpread * 4 : 0) + 2;
    }

    public static IEnumerable<(Geometry Geo, string Color)> Pieces(Crosshair s, double spread)
    {
        double k = s.Size / 100;
        double S(double v) => Math.Round(v * k);
        double t = Math.Max(1, S(s.Thick)), odd = t % 2, a = -Math.Floor(t / 2);   // odd widths own the pixel right and below the centre
        double gap = S(s.Gap) + Math.Round(spread), mid = odd / 2;
        var c = s.Color;
        static Geometry R(double x, double y, double w, double h) => new RectangleGeometry(new Rect(x, y, Math.Max(0, w), Math.Max(0, h)));

        if (s.Arms)
            foreach (var (g, h, v) in s.Outer ? new[] { (gap, S(s.LenH), S(s.LenV)), (S(s.OuterGap) + Math.Round(spread), S(s.OuterLen), S(s.OuterLen)) } : [(gap, S(s.LenH), S(s.LenV))])
            {
                if (h > 0) { yield return (R(g + odd, a, h, t), c); yield return (R(-g - h, a, h, t), c); }
                if (v > 0) { yield return (R(a, g + odd, t, v), c); if (!s.NoTop) yield return (R(a, -g - v, t, v), c); }
            }
        if (s.Dot)
        {
            double d = Math.Max(1, S(s.DotSize)), o = -Math.Floor(d / 2);
            yield return (s.DotRound ? new EllipseGeometry(new Rect(o, o, d, d)) : R(o, o, d, d), c);
        }
        if (s.Circle)
        {
            double r = S(s.CircleR), w = Math.Max(1, S(s.CircleThick)); var o = new Point(mid, mid);
            if (s.CircleParts < 2) yield return (new GeometryGroup { Children = { new EllipseGeometry(o, r + w, r + w), new EllipseGeometry(o, r, r) } }, c);
            else for (int i = 0; i < s.CircleParts; i++)
                {
                    double from = (i + .2) * 2 * Math.PI / s.CircleParts - Math.PI / 2, to = from + .6 * 2 * Math.PI / s.CircleParts;
                    Point P(double q, double ang) => new(mid + q * Math.Cos(ang), mid + q * Math.Sin(ang));
                    var f = new PathFigure(P(r, from), [new LineSegment(P(r + w, from), true), new ArcSegment(P(r + w, to), new(r + w, r + w), 0, false, SweepDirection.Clockwise, true),
                        new LineSegment(P(r, to), true), new ArcSegment(P(r, from), new(r, r), 0, false, SweepDirection.Counterclockwise, true)], true);
                    yield return (new PathGeometry([f]), c);
                }
        }
        double z = S(s.FrameSize), ft = Math.Max(1, S(s.FrameThick));
        if (s.Square) yield return (new GeometryGroup { Children = { R(-z - ft, -z - ft, 2 * (z + ft) + odd, 2 * (z + ft) + odd), R(-z, -z, 2 * z + odd, 2 * z + odd) } }, c);
        if (s.Diamond)
        {
            Geometry D(double q) => new PathGeometry([new PathFigure(new(mid, mid - q), [new PolyLineSegment([new(mid + q, mid), new(mid, mid + q), new(mid - q, mid)], true)], true)]);
            yield return (new GeometryGroup { Children = { D(z + ft * 1.5), D(z) } }, c);
        }
        if (s.Corners)
        {
            double n = Math.Max(2, Math.Round(z * .5)), e = z + ft;
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
                {
                    double x = sx < 0 ? -e : e + odd, y = sy < 0 ? -e : e + odd;
                    yield return (R(sx < 0 ? x : x - n, sy < 0 ? y : y - ft, n, ft), c);
                    yield return (R(sx < 0 ? x : x - ft, sy < 0 ? y : y - n, ft, n), c);
                }
        }
        if (s.Chevron)
        {
            double q = S(s.ChevronSize); var line = new PathGeometry([new PathFigure(new(mid - q, mid + q), [new PolyLineSegment([new(mid, mid), new(mid + q, mid + q)], true)], false)]);
            yield return (line.GetWidenedPathGeometry(new Pen(Brushes.Black, t)), c);
        }
        double px = Math.Max(1, Math.Round(k));
        foreach (var p in s.Pixels) yield return (R(p.X * px, p.Y * px, px, px), p.C);
        if (s.Text != null)
        {
            var f = new FormattedText(s.Text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new("Dubai, Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), s.TextSize * k, Brushes.Black, 1);
            yield return (f.BuildGeometry(new(-f.WidthIncludingTrailingWhitespace / 2, S(s.TextOffset) - f.Height / 2)), c);
        }
    }
}

/// Imported pictures. GDI+ puts GIF frames together properly, WPF alone does not.
public record Picture(BitmapSource[] Frames, TimeSpan Delay);
public static class Pictures
{
    static readonly Dictionary<string, Picture?> cache = [];

    public static Picture? Get(string? file)
    {
        if (file == null) return null;
        if (!cache.TryGetValue(file, out var p)) cache[file] = p = Load(Path.Combine(Store.Images, Path.GetFileName(file)));
        return p;
    }

    static Picture? Load(string path)
    {
        try
        {
            using var img = System.Drawing.Image.FromFile(path);
            var dim = new System.Drawing.Imaging.FrameDimension(img.FrameDimensionsList[0]);
            int n = Math.Min(img.GetFrameCount(dim), 200);
            double k = Math.Min(1, 256.0 / Math.Max(img.Width, img.Height));
            int w = Math.Max(1, (int)(img.Width * k)), h = Math.Max(1, (int)(img.Height * k)), delay = 100;
            if (n > 1 && img.PropertyIdList.Contains(0x5100)) delay = Math.Max(20, BitConverter.ToInt32(img.GetPropertyItem(0x5100)!.Value!, 0) * 10);
            var frames = new BitmapSource[n];
            for (int i = 0; i < n; i++)
            {
                img.SelectActiveFrame(dim, i);
                using var bmp = new System.Drawing.Bitmap(img, w, h);
                var d = bmp.LockBits(new(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                frames[i] = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, d.Scan0, d.Stride * h, d.Stride);
                bmp.UnlockBits(d); frames[i].Freeze();
            }
            return new(frames, TimeSpan.FromMilliseconds(delay));
        }
        catch (Exception e) when (e is IOException or OutOfMemoryException or ArgumentException or System.Runtime.InteropServices.ExternalException) { return null; }   // GDI+ says "out of memory" for a broken picture
    }

    /// Copies a picture in under a new name; null if it is not a picture.
    public static string? Import(string path)
    {
        var name = Guid.NewGuid().ToString("N")[..12] + Path.GetExtension(path).ToLowerInvariant();
        Directory.CreateDirectory(Store.Images);
        File.Copy(path, Path.Combine(Store.Images, name));
        if (Get(name) != null) return name;
        File.Delete(Path.Combine(Store.Images, name));
        return null;
    }
}
