using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static Nishan.Ui;

namespace Nishan;

/// The outlined boxes, icon tiles and rows that the FPS and Colours pages are built from.
public static class Blocks
{
    public static Border Box(UIElement e, double pad = 14) => new Border { Child = e, Padding = new(pad), BorderThickness = new(1) }.Res(Border.BackgroundProperty, "Panel").Res(Border.BorderBrushProperty, "Line");
    /// A small heading in capitals. Arabic has none, so there it is only bold.
    public static TextBlock Caps(string s, double size = 13) { var t = T(s, size, "Muted", true); t.Text = Lang.Arabic ? t.Text : t.Text.ToUpperInvariant(); return t; }
    public static Border Square(string glyph, double size = 34, bool lit = true) => new Border { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, Child = Icon(glyph, size * .47).Res(TextBlock.ForegroundProperty, lit ? "Accent" : "Muted").With(i => i.HorizontalAlignment = HorizontalAlignment.Center) }.Res(Border.BackgroundProperty, lit ? "AccentSoft" : "Raised");
    public static Border Chip(string s, bool lit = true) => new Border { Padding = new(8, 1, 8, 2), VerticalAlignment = VerticalAlignment.Center, Child = T(s, 12, lit ? "Accent" : "Muted").With(t => t.TextWrapping = TextWrapping.NoWrap) }.Res(Border.BackgroundProperty, lit ? "AccentSoft" : "Raised");
    /// A line of a box: something in front, a title, a word about it, and what to press.
    public static Grid Item(UIElement? lead, string title, string? why = null, UIElement? right = null, string ink = "Muted")
    {
        var a = new List<(double, UIElement)>(); if (lead != null) a.Add((0, lead)); a.Add((1, Col(T(title, 14, bold: true), why == null ? null : T(why, 12, ink).M(0, 1)).With(c => c.VerticalAlignment = VerticalAlignment.Center))); if (right != null) a.Add((0, right));
        return Cols(14, [.. a]);
    }
    /// Lines under each other with a thin rule between them.
    public static StackPanel Lines(params UIElement?[] all)
    {
        var p = new StackPanel(); foreach (var e in all.OfType<UIElement>()) { if (p.Children.Count > 0) p.Children.Add(new Border { Height = 1, Margin = new(0, 10, 0, 10) }.Res(Border.BackgroundProperty, "Line")); p.Children.Add(e); }
        return p;
    }
    public static CheckBox Toggle(Func<bool> get, Action<bool> set, string name) { var c = Switch("", get, set).With(s => { s.Margin = new(0); s.VerticalAlignment = VerticalAlignment.Center; }); System.Windows.Automation.AutomationProperties.SetName(c, L(name)); return c; }
    public static Button Wide(string s, Action go, string glyph, double height = 52)
    {
        var b = Btn("", go, true); b.Content = RowOf(Icon(glyph, 17).M(0, 0, 10), new TextBlock { Text = Lang.Arabic ? L(s) : L(s).ToUpperInvariant(), FontSize = 16, VerticalAlignment = VerticalAlignment.Center });
        b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Height = height; System.Windows.Automation.AutomationProperties.SetName(b, L(s)); return b;
    }
    /// The tabs of the FPS page. share: they fill the line together.
    public static Border Strip((string Icon, string Name)[] all, int now, Action<int> pick, bool share = false)
    {
        Panel p = share ? new UniformGrid { Rows = 1 } : new WrapPanel();
        for (int i = 0; i < all.Length; i++)
        {
            int k = i; var b = Btn(all[i].Name, () => pick(k), false, all[i].Icon == "" ? null : all[i].Icon); b.Padding = new(14, 6, 14, 7); b.HorizontalAlignment = share ? HorizontalAlignment.Stretch : HorizontalAlignment.Left; b.HorizontalContentAlignment = HorizontalAlignment.Center;
            if (i == now) { b.Res(Control.BackgroundProperty, "AccentSoft"); b.Res(Control.BorderBrushProperty, "Accent"); b.Res(Control.ForegroundProperty, "Accent"); } else { b.Background = b.BorderBrush = Brushes.Transparent; b.Res(Control.ForegroundProperty, "Muted"); }
            p.Children.Add(b);
        }
        return new Border { Child = p }.Res(Border.BackgroundProperty, "Side");
    }
    /// Done, not yet, or not for this PC.
    public static UIElement Mark(bool? done)
    {
        var ring = new System.Windows.Shapes.Ellipse { Width = 18, Height = 18, StrokeThickness = 1.4 }.Res(System.Windows.Shapes.Shape.StrokeProperty, done == true ? "Accent" : "Muted"); if (done == true) ring.Res(System.Windows.Shapes.Shape.FillProperty, "Accent");
        return new Grid { Width = 18, Height = 18, VerticalAlignment = VerticalAlignment.Center, Children = { ring, Icon(done == true ? "\uE73E" : done == null ? "\uE738" : "", 10).Res(TextBlock.ForegroundProperty, done == true ? "OnAccent" : "Muted").With(i => i.HorizontalAlignment = HorizontalAlignment.Center) } };
    }

    // ---- the wall that shows what Potato does ----
    static readonly BitmapSource?[] walls = new BitmapSource?[4];
    /// level 0 is the wall as it is. The others lose as much detail as the driver setting takes: 1.5, 3 and 6 halvings.
    public static BitmapSource Wall(int level)
    {
        if (walls[level] is { } done) return done;
        const int w = 384, h = 256; var v = new DrawingVisual(); var luck = new Random(7);
        using (var dc = v.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(104, 78, 62)), null, new(0, 0, w, h));
            for (int row = 0; row < 8; row++) for (int k = -1; k < 6; k++)
                {
                    double x = k * 78 + (row % 2) * 39, y = row * 32; int t = luck.Next(-16, 17); var r = new Rect(x + 2, y + 2, 73, 27);
                    dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb((byte)(184 + t), (byte)(98 + t / 2), (byte)(66 + t / 3)), Color.FromRgb((byte)(150 + t), (byte)(74 + t / 2), (byte)(50 + t / 3)), 90), null, r);
                    for (int s = 0; s < 7; s++) dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(110, 70, 34, 24)), null, new(r.X + luck.NextDouble() * r.Width, r.Y + luck.NextDouble() * r.Height), 1 + luck.NextDouble() * 2.4, 1 + luck.NextDouble());
                }
        }
        var full = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); full.Render(v); full.Freeze(); if (level == 0) return walls[0] = full;
        double less = Math.Pow(2, new[] { 0, 1.5, 3, 6 }[level]); int sw = Math.Max(3, (int)(w / less)), sh = Math.Max(2, (int)(h / less));
        BitmapSource Size(BitmapSource s, int tw, int th) { var d = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(d, BitmapScalingMode.HighQuality); using (var dc = d.RenderOpen()) dc.DrawImage(s, new(0, 0, tw, th)); var b = new RenderTargetBitmap(tw, th, 96, 96, PixelFormats.Pbgra32); b.Render(d); b.Freeze(); return b; }
        return walls[level] = Size(Size(full, sw, sh), w, h);
    }
}

/// A potato. How many of them stand for how strong it is.
public class Spud : FrameworkElement
{
    readonly int count; readonly string ink; public Spud(int n, string color = "Muted", double size = 15) { (count, ink) = (n, color); Height = size; Width = size * (.8 + (n - 1) * .95); FlowDirection = FlowDirection.LeftToRight; VerticalAlignment = VerticalAlignment.Center; }
    protected override void OnRender(DrawingContext dc)
    {
        var b = (Brush)FindResource(ink); double s = Height;
        for (int i = 0; i < count; i++)
        {
            dc.PushTransform(new TranslateTransform(i * s * .95, 0)); dc.PushTransform(new RotateTransform(24, s * .4, s * .5));
            dc.DrawGeometry(null, new Pen(b, Math.Max(1, s * .085)), new EllipseGeometry(new(s * .4, s * .5), s * .3, s * .43));
            foreach (var (x, y) in new[] { (.32, .3), (.5, .48), (.34, .68) }) dc.DrawEllipse(b, null, new(s * x, s * y), s * .045, s * .045);
            dc.Pop(); dc.Pop();
        }
    }
}

/// How much of the boost is on.
public class Ring : FrameworkElement
{
    readonly double part; public Ring(double p) { part = Math.Clamp(p, 0, 1); Width = Height = 136; }
    protected override void OnRender(DrawingContext dc)
    {
        const double r = 60; var c = new Point(68, 68); dc.DrawEllipse(null, new Pen((Brush)FindResource("Raised"), 12), c, r, r); if (part <= 0) return;
        var pen = new Pen((Brush)FindResource("Accent"), 12); if (part >= .999) { dc.DrawEllipse(null, pen, c, r, r); return; }
        double a = part * 2 * Math.PI; var g = new StreamGeometry(); using (var x = g.Open()) { x.BeginFigure(new(68, 8), false, false); x.ArcTo(new(68 + r * Math.Sin(a), 68 - r * Math.Cos(a)), new(r, r), 0, part > .5, SweepDirection.Clockwise, true, false); }
        dc.DrawGeometry(null, pen, g);
    }
}

/// A thin bar that is filled up to a part.
public class Meter : FrameworkElement
{
    double part; readonly Brush ink; public Meter(Brush b) { ink = b; Height = 5; }
    public double Part { set { part = Math.Clamp(value, 0, 1); InvalidateVisual(); } }
    protected override void OnRender(DrawingContext dc) { dc.DrawRectangle((Brush)FindResource("Raised"), null, new(0, 0, ActualWidth, Height)); dc.DrawRectangle(ink, null, new(0, 0, ActualWidth * part, Height)); }
}

/// How busy the processor and the graphics card were over the last minute.
class UsageGraph : FrameworkElement
{
    public static readonly Brush CpuInk = new SolidColorBrush(Color.FromRgb(77, 160, 255)), GpuInk = new SolidColorBrush(Color.FromRgb(255, 176, 0)), RamInk = new SolidColorBrush(Color.FromRgb(168, 122, 255));
    readonly List<(int Cpu, int? Gpu)> data = []; public UsageGraph() => FlowDirection = FlowDirection.LeftToRight;
    public void Add(int cpu, int? gpu) { data.Add((cpu, gpu)); if (data.Count > 60) data.RemoveAt(0); InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight - 4; if (w <= 0 || h <= 0) return; var line = new Pen((Brush)FindResource("Line"), 1);
        double Y(double v) => 2 + h * (1 - v / 100); double X(int i) => w * (60 - data.Count + i) / 59;
        foreach (var v in new[] { 0, 25, 50, 75, 100 }) dc.DrawLine(line, new(0, Math.Floor(Y(v)) + .5), new(w, Math.Floor(Y(v)) + .5));
        void Draw(Brush ink, Func<(int Cpu, int? Gpu), int?> of) { var p = new Pen(ink, 2); for (int i = 1; i < data.Count; i++) if (of(data[i - 1]) is { } a && of(data[i]) is { } b) dc.DrawLine(p, new(X(i - 1), Y(a)), new(X(i), Y(b))); }
        Draw(CpuInk, d => d.Cpu); Draw(GpuInk, d => d.Gpu);
    }
}
