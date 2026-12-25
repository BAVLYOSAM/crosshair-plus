using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Nishan;

/// Short builders so each page reads like its layout.
public static class Ui
{
    public static T Res<T>(this T e, DependencyProperty p, string key) where T : FrameworkElement { e.SetResourceReference(p, key); return e; }
    public static T M<T>(this T e, double l = 0, double t = 0, double r = 0, double b = 0) where T : FrameworkElement { e.Margin = new(l, t, r, b); return e; }

    public static TextBlock T(string s, double size = 14, string color = "Text", bool bold = false) =>
        new TextBlock { Text = L(s), FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }.Res(TextBlock.ForegroundProperty, color);
    public static TextBlock Big(string s, double size) { var t = T(s, size, bold: true); t.FontFamily = new(Arabic ? "Dubai, Segoe UI" : "Segoe UI Variable Display, Segoe UI"); return t; }
    public static TextBlock Head(string s) => T(s, 17, bold: true).M(0, 18, 0, 8);
    /// A heading with a link to the page that has all of it.
    public static UIElement Head(string s, string more, Action go) { var b = Btn(more, go); b.Background = b.BorderBrush = Brushes.Transparent; b.Res(Control.ForegroundProperty, "Accent"); b.Padding = new(6, 2, 6, 3); return new DockPanel { LastChildFill = false, Margin = new(0, 18, 0, 8), Children = { T(s, 17, bold: true), b.M(8) } }; }
    public static T With<T>(this T e, Action<T> change) { change(e); return e; }
    /// Keeps numbers and English words in their own order inside an Arabic sentence.
    public static string Fix(string s) => !Arabic ? s : System.Text.RegularExpressions.Regex.Replace(s, @"[0-9A-Za-z][0-9A-Za-z.,:%×/_°()-]*( [0-9A-Za-z×°/(][0-9A-Za-z.,:%×/_°()-]*)*", m => "\u200E" + m.Value + "\u200E");
    public static TextBlock Icon(string glyph, double size = 16) => new() { Text = glyph, FontFamily = new("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = size, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight };
    public static TextBlock Num(string s, double size = 14, string color = "Text") { var t = T(s, size, color); t.FontFamily = new("Bahnschrift, Segoe UI"); t.FlowDirection = FlowDirection.LeftToRight; return t; }

    public static StackPanel Col(params UIElement?[] a) => Fill(new StackPanel(), a);
    public static StackPanel RowOf(params UIElement?[] a) => Fill(new StackPanel { Orientation = Orientation.Horizontal }, a);
    public static WrapPanel Wrap(params UIElement?[] a) => Fill(new WrapPanel(), a);
    static P Fill<P>(P p, UIElement?[] a) where P : Panel { foreach (var x in a) if (x != null) p.Children.Add(x); return p; }
    /// Columns that share the width: a positive number is a share, 0 is "as wide as it needs".
    public static Grid Cols(double gap, params (double Share, UIElement El)[] a)
    {
        var g = new Grid();
        for (int i = 0; i < a.Length; i++)
        {
            if (i > 0) g.ColumnDefinitions.Add(new() { Width = new(gap) });
            g.ColumnDefinitions.Add(new() { Width = a[i].Share > 0 ? new(a[i].Share, GridUnitType.Star) : GridLength.Auto });
            Grid.SetColumn(a[i].El, i * 2); g.Children.Add(a[i].El);
        }
        return g;
    }
    public static Border Card(UIElement e, double pad = 16) => new Border { Child = e, Padding = new(pad) }.Res(Border.BackgroundProperty, "Panel");

    public static Button Btn(string s, Action go, bool primary = false, string? icon = null)
    {
        var t = new TextBlock { Text = L(s), VerticalAlignment = VerticalAlignment.Center };
        var b = new Button { Content = icon == null ? t : RowOf(Icon(icon).M(0, 0, s == "" ? 0 : 8), t), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left }.Res(FrameworkElement.StyleProperty, primary ? "Primary" : "Btn");
        b.Click += (_, _) => go();
        return b;
    }

    public static CheckBox Switch(string label, Func<bool> get, Action<bool> set, string? hint = null)
    {
        var c = new CheckBox { Content = hint == null ? T(label) : Col(T(label), T(hint, 12, "Muted")), IsChecked = get(), Margin = new(0, 5, 0, 5) }.Res(FrameworkElement.StyleProperty, "Switch");
        c.Click += (_, _) => set(c.IsChecked == true);
        return c;
    }

    /// Double-click the number to go back to the default.
    public static FrameworkElement Slide(string label, double min, double max, double normal, Func<double> get, Action<double> set, string unit = "", double step = 1)
    {
        unit = L(unit); string F(double v) => (step < .1 ? v.ToString("0.00") : step < 1 ? v.ToString("0.0") : v.ToString("0")) + unit;
        var n = Num(F(get())); n.Cursor = Cursors.Hand; if (unit.Any(c => c > '\u0600' && c < '\u06FF')) n.FlowDirection = FlowDirection.RightToLeft; n.ToolTip = L("دوس مرتين عشان ترجع للأصل"); DockPanel.SetDock(n, Dock.Right);
        var s = new Slider { Minimum = min, Maximum = max, Value = get(), SmallChange = step, LargeChange = step * 5 };
        System.Windows.Automation.AutomationProperties.SetName(s, L(label));
        s.ValueChanged += (_, e) => { double v = Math.Round(e.NewValue / step) * step; n.Text = F(v); if (Math.Abs(v - get()) > step / 10) set(v); };
        n.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) s.Value = normal; };
        var top = new DockPanel(); top.Children.Add(n); top.Children.Add(T(label, 13, "Muted"));
        return Col(top, s).M(0, 3, 0, 5);
    }

    /// Shows on the track itself what each end of the slider does.
    public static Slider Tinted(this Slider s, params string[] colours)
    {
        var g = new GradientStopCollection(colours.Select((c, i) => new GradientStop((Color)ColorConverter.ConvertFromString(c), i / (colours.Length - 1.0))));
        s.Background = new LinearGradientBrush(g, 0); s.Foreground = s.BorderBrush = Brushes.Transparent; return s;
    }

    /// Two or three sliders per line.
    public static UIElement Rows(int per, params UIElement[] a)
    {
        var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = per, Margin = new(-12, 0, -12, 0) };
        foreach (FrameworkElement e in a) { e.Margin = new(12, 2, 12, 4); g.Children.Add(e); }
        return g;
    }

    /// The tabs of a page. The boxed Tabs below are for choices inside it.
    public static Border Pages(string[] names, int now, Action<int> pick)
    {
        var p = RowOf();
        for (int i = 0; i < names.Length; i++)
        {
            int k = i; var b = Btn(names[i], () => pick(k)); b.Background = Brushes.Transparent; b.BorderThickness = new(0, 0, 0, 3); b.Padding = new(1, 7, 1, 8); b.Margin = new(0, 0, 24, 0); b.FontSize = 15;
            if (i == now) { b.Res(Control.BorderBrushProperty, "Accent"); b.FontWeight = FontWeights.SemiBold; } else { b.BorderBrush = Brushes.Transparent; b.Res(Control.ForegroundProperty, "Muted"); }
            p.Children.Add(b);
        }
        return new Border { Child = p, BorderThickness = new(0, 0, 0, 1) }.Res(Border.BorderBrushProperty, "Line");
    }

    public static StackPanel Tabs(string[] names, int now, Action<int> pick)
    {
        var p = RowOf().Res(Panel.BackgroundProperty, "Side"); p.HorizontalAlignment = HorizontalAlignment.Left;
        for (int i = 0; i < names.Length; i++)
        {
            int k = i; var b = Btn(names[i], () => pick(k)); b.Margin = new(3, 3, i == names.Length - 1 ? 3 : 0, 3); b.Padding = new(13, 4, 13, 5);
            if (i == now) { b.Res(Control.BorderBrushProperty, "Accent"); b.Res(Control.BackgroundProperty, "AccentSoft"); } else { b.Background = Brushes.Transparent; b.BorderBrush = Brushes.Transparent; }
            p.Children.Add(b);
        }
        return p;
    }

    public static Button Menu(string text, IEnumerable<(string Text, Action Go)> items)
    {
        Button b = null!;
        b = Btn(L(text) + "  ▾", () =>
        {
            var m = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, FlowDirection = Flow };
            foreach (var (t, go) in items) { var i = new MenuItem { Header = L(t) }; i.Click += (_, _) => go(); m.Items.Add(i); }
            m.IsOpen = true;
        });
        return b;
    }

    /// A box that listens for the next key or mouse button.
    public static FrameworkElement KeyBox(Engine e, Func<string?> get, Action<string?> set)
    {
        Button b = null!; bool listening = false; var pad = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        void Done(string? k, bool keep) { listening = false; pad.Stop(); e.KeysPaused = false; if (!keep) set(k); Show(); }
        void Show() => ((TextBlock)b.Content).Text = get() ?? L("اختار زرار");
        b = Btn("", () => { if (listening) return; listening = true; e.KeysPaused = true; pad.Start(); ((TextBlock)b.Content).Text = L("دوس الزرار... (Esc إلغاء)"); });
        b.MinWidth = 130; b.FlowDirection = FlowDirection.LeftToRight;
        b.PreviewKeyDown += (_, a) =>
        {
            if (!listening) return; a.Handled = true;
            var k = a.Key == Key.System ? a.SystemKey : a.Key;
            if (k == Key.Escape) Done(null, true);
            else if (k is not (Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)) Done(Hotkey.Text(k, Keyboard.Modifiers), false);
        };
        b.PreviewMouseDown += (_, a) =>
        {
            if (!listening) return; a.Handled = true;
            int n = a.ChangedButton switch { MouseButton.Middle => 3, MouseButton.XButton1 => 4, MouseButton.XButton2 => 5, _ => 0 };   // left and right stay for the game
            if (n > 0) Done("Mouse " + n, false);
        };
        pad.Tick += (_, _) => { if (Pad.Pressed is { } k) Done(k, false); };
        b.LostKeyboardFocus += (_, _) => { if (listening) Done(null, true); };
        Show();
        var x = Btn("×", () => { set(null); Show(); }); x.Padding = new(9, 6, 9, 6); x.ToolTip = L("شيل الزرار");
        return RowOf(b, x.M(4));
    }

    public static DockPanel Line(string label, FrameworkElement right, string? hint = null)
    {
        var d = new DockPanel { Margin = new(0, 5, 0, 5) }; DockPanel.SetDock(right, Dock.Right); right.VerticalAlignment = VerticalAlignment.Center; right.Margin = new(16, 0, 0, 0);
        d.Children.Add(right); d.Children.Add(hint == null ? T(label) : Col(T(label), T(hint, 12, "Muted")));
        return d;
    }

    public static TextBox Box(string value, Action<string> changed, string hint = "")
    {
        hint = L(hint);
        var b = new TextBox { Text = value, FontSize = 14, ToolTip = hint == "" ? null : hint };
        System.Windows.Automation.AutomationProperties.SetName(b, hint);
        b.TextChanged += (_, _) => changed(b.Text);
        return b;
    }

    /// One text field in its own small window.
    public static string? Ask(Window owner, string title, string value = "")
    {
        title = L(title); string v = value = L(value); bool ok = false; Window w = null!;
        var box = Box(value, s => v = s, title); box.MinWidth = 380; box.MaxHeight = 90; box.TextWrapping = TextWrapping.Wrap;
        var yes = Btn("تمام", () => { ok = true; w.Close(); }, true); yes.IsDefault = true; var no = Btn("إلغاء", () => w.Close()); no.IsCancel = true;
        w = new Window { Owner = owner, Title = title, SizeToContent = SizeToContent.WidthAndHeight, MaxWidth = 460, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, FlowDirection = Flow, FontFamily = owner.FontFamily, ShowInTaskbar = false, Topmost = owner.Topmost, Content = Col(T(title).M(0, 0, 0, 8), box, RowOf(yes, no.M(8)).M(0, 14)).M(20, 16, 20, 18) }.Res(Control.BackgroundProperty, "Panel");
        w.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        w.ShowDialog();
        return ok && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
    }
}

/// Tiles that share the whole width, as many in a line as fit.
public class Fit : Panel
{
    readonly double min, gap; public Fit(double min, IEnumerable<UIElement> all, double gap = 8)
    {
        (this.min, this.gap) = (min, gap);
        foreach (var e in all) { if (e is Button b) { b.Margin = new(0); b.HorizontalAlignment = b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalAlignment = VerticalAlignment.Top; } Children.Add(e); }
    }
    Size Lay(double all, Action<UIElement, Rect>? put)
    {
        int n = Math.Max(1, (int)((all + gap) / (min + gap))); double w = (all - gap * (n - 1)) / n, y = 0;
        for (int i = 0; i < Children.Count; i += n)
        {
            var line = Children.Cast<UIElement>().Skip(i).Take(n).ToList(); if (put == null) foreach (var e in line) e.Measure(new(w, double.PositiveInfinity));
            double h = line.Max(e => e.DesiredSize.Height); if (put != null) for (int k = 0; k < line.Count; k++) put(line[k], new(k * (w + gap), y, w, h)); y += h + gap;
        }
        return new(all, Math.Max(0, y - gap));
    }
    protected override Size MeasureOverride(Size s) => Lay(double.IsInfinity(s.Width) ? 800 : s.Width, null);
    protected override Size ArrangeOverride(Size s) { Lay(s.Width, (e, r) => e.Arrange(r)); return s; }
}

/// The frame of a tile. The one in use is held by four sight corners.
public class Mark : Border
{
    bool on; public bool On { set { if (on == value) return; on = value; InvalidateVisual(); } }
    public Mark() { BorderThickness = new(3); this.Res(BackgroundProperty, "Panel"); this.Res(BorderBrushProperty, "Panel"); }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc); if (!on) return;
        var b = (Brush)FindResource("Accent"); double w = ActualWidth, h = ActualHeight, l = Math.Min(20, Math.Min(w, h) * .3);
        foreach (var (x, y) in new[] { (0.0, 0.0), (w, 0), (0, h), (w, h) }) { dc.DrawRectangle(b, null, new(x == 0 ? 0 : w - l, y == 0 ? 0 : h - 3, l, 3)); dc.DrawRectangle(b, null, new(x == 0 ? 0 : w - 3, y == 0 ? 0 : h - l, 3, l)); }
    }
}

/// Before and after, with a line the person drags.
public class BeforeAfter : Grid
{
    readonly Image img = new() { Stretch = Stretch.UniformToFill }; readonly Border bar = new() { Width = 3, HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.White };
    readonly Grid grip = new() { Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Children = { new System.Windows.Shapes.Ellipse { Fill = Brushes.White }, new TextBlock { Text = "‹ ›", FontSize = 15, FontWeight = FontWeights.Bold, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 0, 3) } } };
    readonly CrosshairView cross = new() { Zoom = 2 }; double split = .36; public Func<int> Tint = () => 0;
    public Func<(System.Windows.Media.Imaging.BitmapSource Img, ColorSettings Colors, double Dark)> Source = null!;
    public BeforeAfter(double height)
    {
        Height = height; FlowDirection = FlowDirection.LeftToRight; ClipToBounds = true; Cursor = Cursors.SizeWE; Background = Brushes.Black;
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);      // the quick way leaves steps on every edge
        Children.Add(img); Children.Add(bar); Children.Add(grip); Children.Add(cross);
        Children.Add(Label("قبل", HorizontalAlignment.Left)); Children.Add(Label("بعد", HorizontalAlignment.Right));
        MouseLeftButtonDown += (_, e) => { CaptureMouse(); Move(e); }; MouseMove += (_, e) => { if (IsMouseCaptured) Move(e); }; MouseLeftButtonUp += (_, _) => ReleaseMouseCapture();
        SizeChanged += (_, _) => Update();
    }
    public double Split { get => split; set { split = value; Update(); } }
    static Border Label(string s, HorizontalAlignment a) => new() { Background = new SolidColorBrush(Color.FromArgb(190, 10, 14, 20)), Padding = new(12, 3, 12, 4), Margin = new(12), HorizontalAlignment = a, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Child = new TextBlock { Text = L(s), FontSize = 15, Foreground = Brushes.White } };
    void Move(MouseEventArgs e) { split = Math.Clamp(e.GetPosition(this).X / ActualWidth, 0, 1); Update(); }
    public Crosshair? Cross { set => cross.Shape = value; }
    public void Update()
    {
        if (Source == null) return;
        var (b, c, d) = Source();
        double aw = ActualWidth > 0 ? ActualWidth : 700, k = Math.Max(aw / b.PixelWidth, Height / b.PixelHeight);
        img.Source = ColorMath.Apply(b, c, d, Math.Clamp((split * aw + (b.PixelWidth * k - aw) / 2) / (b.PixelWidth * k), 0, 1), Tint());   // the picture is cropped evenly on both sides
        img.HorizontalAlignment = HorizontalAlignment.Center;
        bar.Margin = new(Math.Max(0, split * aw - 1), 0, 0, 0); grip.Margin = new(Math.Clamp(split * aw - 15, 0, Math.Max(0, aw - 30)), 0, 0, 0);
    }
}

/// Five points the person drags up and down.
public class CurveEditor : FrameworkElement
{
    readonly Func<ColorSettings> get; readonly Action changed; int drag = -1; public int Channel;
    public CurveEditor(Func<ColorSettings> g, Action c) { get = g; changed = c; Height = 260; FlowDirection = FlowDirection.LeftToRight; Cursor = Cursors.Hand; ClipToBounds = true; }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { CaptureMouse(); drag = (int)Math.Round(Math.Clamp(e.GetPosition(this).X / ActualWidth, 0, 1) * 4); Move(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (drag >= 0) Move(e); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { drag = -1; ReleaseMouseCapture(); }
    void Move(MouseEventArgs e) { get().Curves[Channel][drag] = Math.Clamp(1 - e.GetPosition(this).Y / ActualHeight, 0, 1); InvalidateVisual(); changed(); }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; var line = new Pen((Brush)FindResource("Line"), 1);
        dc.DrawRectangle((Brush)FindResource("Side"), line, new(0, 0, w, h));
        for (int i = 1; i < 4; i++) { dc.DrawLine(line, new(w * i / 4, 0), new(w * i / 4, h)); dc.DrawLine(line, new(0, h * i / 4), new(w, h * i / 4)); }
        dc.DrawLine(new Pen(line.Brush, 1) { DashStyle = DashStyles.Dash }, new(0, h), new(w, 0));
        var p = get().Curves[Channel]; var only = new ColorSettings(); only.Curves[0] = p;
        var b = Channel switch { 1 => Brushes.Tomato, 2 => Brushes.LimeGreen, 3 => Brushes.DodgerBlue, _ => (Brush)FindResource("Accent") };
        dc.DrawGeometry(null, new Pen(b, 2.5), new PathGeometry([new PathFigure(new(0, h * (1 - p[0])), [new PolyLineSegment(Enumerable.Range(1, 80).Select(i => new Point(w * i / 80, h * (1 - ColorMath.Curve(only, 0, i / 80.0)))), true)], false)]));
        for (int i = 0; i < 5; i++) dc.DrawEllipse((Brush)FindResource("Text"), new Pen(b, 2), new(w * i / 4, h * (1 - p[i])), 6, 6);
    }
}

/// The big editing board: shows the crosshair 11 times larger and paints single pixels.
public class Board : Grid
{
    const int Cell = 11, N = 33;
    readonly CrosshairView view = new() { Zoom = Cell }; readonly Func<Crosshair> get; readonly Action changed;
    public bool Paint; public Func<string> Ink = () => "#00FF00";
    public Board(Func<Crosshair> g, Action c)
    {
        get = g; changed = c; Width = Height = Cell * (N + 1); FlowDirection = FlowDirection.LeftToRight; ClipToBounds = true;
        this.Res(BackgroundProperty, "Side"); Children.Add(new Lines()); Children.Add(view);
        MouseDown += (_, e) => Dab(e); MouseMove += (_, e) => Dab(e);
    }
    public void Update(Crosshair whole) { view.Shape = whole; Cursor = Paint ? Cursors.Pen : Cursors.Arrow; }
    void Dab(MouseEventArgs e)
    {
        bool add = e.LeftButton == MouseButtonState.Pressed, del = e.RightButton == MouseButtonState.Pressed;
        if (!Paint || !(add || del)) return;
        var p = e.GetPosition(this); int x = (int)Math.Floor((p.X - Width / 2) / Cell), y = (int)Math.Floor((p.Y - Height / 2) / Cell);
        var s = get(); if (Math.Abs(x) > 16 || Math.Abs(y) > 16) return;
        int at = s.Pixels.FindIndex(q => q.X == x && q.Y == y);
        if (add && at >= 0 && s.Pixels[at].C == Ink()) return;
        if (del && at < 0) return;
        if (at >= 0) s.Pixels.RemoveAt(at);
        if (add) s.Pixels.Add(new(x, y, Ink()));
        changed();
    }
    class Lines : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            var thin = new Pen(new SolidColorBrush(Color.FromArgb(40, 160, 180, 205)), 1); var mid = new Pen(new SolidColorBrush(Color.FromArgb(120, 160, 180, 205)), 1);
            for (int i = 0; i <= N + 1; i++) { var p = i == (N + 1) / 2 ? mid : thin; double v = i * Cell + .5; dc.DrawLine(p, new(v, 0), new(v, ActualHeight)); dc.DrawLine(p, new(0, v), new(ActualWidth, v)); }
        }
    }
}
