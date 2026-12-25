using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using static Nishan.Ui;

namespace Nishan;

public partial class MainWindow : Window
{
    readonly Engine E; Config C => E.C;
    ContentControl body = null!, side = null!; StackPanel nav = null!;
    /// Small updates the open page registers, run after any change so nothing has to be rebuilt.
    readonly List<Action> live = [];
    public static readonly (string Id, string Title, string Icon)[] PageList = [("home", "الرئيسية", "\uE80F"), ("cross", "الكروس هير", "\uF272"), ("colors", "الألوان", "\uE790"), ("game", "جوه اللعبة", "\uE7FC"), ("fps", "الفريمات", "\uEC4A"), ("ping", "البنج", "\uE774"), ("settings", "الإعدادات", "\uE713")];
    public string Page = "home"; public int Tab; bool panel;
    string scene = Scenes.Drawn[0];

    public MainWindow(Engine e)
    {
        E = e; Title = "Crosshair +"; Width = 1160; Height = 860; MinWidth = 980; MinHeight = 640; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontSize = 14; WindowStyle = WindowStyle.None; UseLayoutRounding = true;
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/logo.ico"));
        WindowChrome.SetWindowChrome(this, new() { CaptionHeight = 40, ResizeBorderThickness = new(6), GlassFrameThickness = new(1), CornerRadius = new(0) });
        this.Res(BackgroundProperty, "Bg"); this.Res(ForegroundProperty, "Text");
        ApplyStyle();
        Speak(C.Arabic);
        E.Changed += () => { if (IsVisible && !resting) Go(Page, Tab); else if (IsVisible) DrawNav(); }; E.PanelKey += TogglePanel;
        E.Session.Finished += p => E.Hud.Notice(Lf($"{p.Game}: {p.Minutes:0} دقيقة") + (p.Fps > 0 ? Lf($"، متوسط {p.Fps:0} فريم") : ""), 8);
        E.Watched += () => { bool away = !IsVisible || E.InGame && !IsActive; idle = away ? idle + 1 : 0; if (idle >= 3) Rest(); else if (!away && !E.InGame) Wake(); };
        Activated += (_, _) => Wake(); IsVisibleChanged += (_, _) => { if (IsVisible) Wake(); }; SizeChanged += (_, _) => { foreach (var (e, most) in stages) e.Height = StageHeight(most); };
        StateChanged += (_, _) => ((FrameworkElement)Content).Margin = new(WindowState == WindowState.Maximized ? 7 : 0);
    }

    static readonly (string Name, string Color)[] Styles = [("دهبي", "#FFB000"), ("أخضر", "#3ED598"), ("أحمر", "#FF6B62"), ("سماوي", "#4DB8FF")];
    void ApplyStyle()
    {
        var c = (Color)ColorConverter.ConvertFromString(Styles.FirstOrDefault(s => s.Name == C.Style, Styles[0]).Color); var r = Application.Current.Resources;
        r["Accent"] = new SolidColorBrush(c); r["AccentSoft"] = new SolidColorBrush(Color.FromArgb(46, c.R, c.G, c.B));
    }

    /// Changes the language of everything that is on screen.
    public void Speak(bool arabic)
    {
        Lang.Arabic = C.Arabic = arabic; Title = "Crosshair +"; FlowDirection = Flow; FontFamily = new(arabic ? "Dubai, Segoe UI" : "Segoe UI Variable Text, Segoe UI");
        Content = Shell(); Go(Page, Tab);
    }

    // ---- the page lets go of its pictures while a game is in front, or while the window is in the tray ----
    bool resting; double restedAt; int idle; public bool Resting => resting;
    void Rest()
    {
        if (resting) return;
        restedAt = scroller?.VerticalOffset ?? 0; resting = true; live.Clear(); stages.Clear(); pinned = null; scroller = null; thumbs.Clear(); Scenes.Forget();
        var b = Btn("البرنامج مريّح وإنت بتلعب. دوس هنا عشان الصفحة ترجع.", Wake); b.Background = b.BorderBrush = Brushes.Transparent; b.Res(ForegroundProperty, "Muted"); b.HorizontalAlignment = HorizontalAlignment.Center;
        body.Content = b; DrawNav(); GC.Collect();
    }
    void Wake() { if (!resting) return; idle = 0; resting = false; Go(Page, Tab); }

    // ---- the picture at the top of a page stays in view while the settings scroll under it ----
    UIElement? pinned; ScrollViewer? scroller; readonly List<(FrameworkElement El, double Most)> stages = [];
    double StageHeight(double most) => Math.Clamp((ActualHeight > 0 ? ActualHeight : Height) * most / 860, 150, most * 1.35);
    T Stage<T>(T e, double most) where T : FrameworkElement { stages.Add((e, most)); e.Height = StageHeight(most); return e; }
    /// What belongs to a stage, under it: its switch, the scenes (on two lines when the window is narrow), then buttons.
    static Border Bar(FrameworkElement left, WrapPanel scenes, params FrameworkElement[] more)
    {
        left.MaxWidth = 280; scenes.HorizontalAlignment = HorizontalAlignment.Right; scenes.VerticalAlignment = VerticalAlignment.Center;
        return new Border { Padding = new(14, 7, 14, 7), Child = Cols(12, [(0, left), (1, scenes), .. more.Select(e => (0.0, (UIElement)e))]) }.Res(Border.BackgroundProperty, "Panel");
    }

    Border toast = null!; TextBlock toastText = null!; int toasts;
    /// A short word at the bottom that goes away by itself.
    async void Toast(string s) { toastText.Text = L(s); toast.Visibility = Visibility.Visible; int me = ++toasts; await Task.Delay(2600); if (me == toasts) toast.Visibility = Visibility.Collapsed; }

    UIElement Shell()
    {
        body = new(); side = new(); nav = new();
        Button Cap(string glyph, string tip, Action go) { var b = Btn("", go); b.Content = Icon(glyph, 10); b.BorderThickness = new(0); b.Background = Brushes.Transparent; b.Padding = new(16, 11, 16, 11); b.ToolTip = L(tip); WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }
        var top = RowOf(Cap("\uE8BB", "اخفيه جنب الساعة", Close), Cap("\uE922", "تكبير", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized), Cap("\uE921", "تصغير", () => WindowState = WindowState.Minimized));
        top.HorizontalAlignment = HorizontalAlignment.Right; top.VerticalAlignment = VerticalAlignment.Top; top.Margin = new(0, 0, 12, 0); top.FlowDirection = FlowDirection.RightToLeft;
        var left = new DockPanel { Width = 204 }.Res(Panel.BackgroundProperty, "Side");
        var word = Big("Crosshair", 21).M(10); word.FlowDirection = FlowDirection.LeftToRight; word.Tag = "name"; word.FontFamily = new("Bahnschrift, Segoe UI"); word.Inlines.Add(new System.Windows.Documents.Run(" +") { FontSize = 24, FontWeight = FontWeights.Bold }.With(x => x.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Accent")));
        var logo = new Image { Source = ((System.Windows.Media.Imaging.BitmapFrame)Icon).Decoder.Frames.MaxBy(f => f.PixelWidth), Width = 34, Height = 34, FlowDirection = FlowDirection.LeftToRight }; RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        var brand = RowOf(logo, word).M(16, 14, 6, 20); DockPanel.SetDock(brand, Dock.Top); DockPanel.SetDock(side, Dock.Bottom);
        left.Children.Add(brand); left.Children.Add(side); left.Children.Add(nav);
        toast = new Border { Child = toastText = T("", 14), Padding = new(18, 9, 18, 10), Margin = new(0, 0, 0, 26), BorderThickness = new(3, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Collapsed, IsHitTestVisible = false }.Res(Border.BackgroundProperty, "Raised").Res(Border.BorderBrushProperty, "Accent");
        var g = Cols(0, (0, left), (1, body)); g.Children.Add(top); Grid.SetColumnSpan(top, 3); g.Children.Add(toast); Grid.SetColumn(toast, 2);
        return g;
    }

    void DrawNav()
    {
        nav.Children.Clear();
        foreach (var (id, title, icon) in PageList)
        {
            var b = Btn(title, () => Go(id), false, icon); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new(16, 9, 12, 9); b.BorderThickness = new(3, 0, 0, 0); b.FontSize = 15;
            if (id == Page) { b.Res(BackgroundProperty, "Panel"); b.Res(BorderBrushProperty, "Accent"); } else { b.Background = Brushes.Transparent; b.BorderBrush = Brushes.Transparent; b.Res(ForegroundProperty, "Muted"); }
            nav.Children.Add(b);
        }
        var game = Games.Of(C.GamePath);
        side.Content = Col(
            Col(Switch("الكروس هير", () => C.CrosshairOn, v => { C.CrosshairOn = v; Commit(); }), Switch("الألوان", () => C.ColorsOn, v => { C.ColorsOn = v; Commit(); })).M(18, 0, 16, 10),
            game?.Picture == null || resting ? null : new Border { Height = 78, ClipToBounds = true, Child = Picture(game, 204, 95) },
            new Border { Padding = new(18, 8, 12, 8), Child = Cols(9, (0, new System.Windows.Shapes.Rectangle { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center }.Res(System.Windows.Shapes.Shape.FillProperty, E.InGame ? "Accent" : "Line")),
                (1, T(E.InGame ? L("اللعبة شغالة: ") + (game?.Name ?? E.ActiveGame) : C.Game == null ? "مستني أي لعبة تملا الشاشة" : L("مستني ") + (game?.Name ?? C.Game), 12, "Muted"))) }.Res(Border.BackgroundProperty, "Panel"),
            OtherLanguage().M(18, 10, 16, 14));
    }
    /// The button is written in the language it switches to.
    Button OtherLanguage() { var b = Btn(Arabic ? "English" : "العربية", () => { Speak(!Arabic); E.Touch(); }, false, "\uE774"); b.Background = b.BorderBrush = Brushes.Transparent; b.Padding = new(0, 4, 8, 4); return b; }

    public void Go(string page, int tab = 0)
    {
        var at = Page == page && Tab == tab ? scroller?.VerticalOffset ?? restedAt : 0;
        resting = false; Page = page; Tab = tab; live.Clear(); stages.Clear(); pinned = null; DrawNav();
        var (title, sub, content) = page switch { "cross" => CrossPage(), "colors" => ColorsPage(), "game" => GamePage(), "fps" => FpsPage(), "ping" => PingPage(), "settings" => SettingsPage(), _ => HomePage() };
        Above = Col(Big(title, 30), sub == "" ? null : T(sub, 14, "Muted").M(0, 1), pinned).M(28, 16, 34);
        scroller = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = Col(content).M(28, 14, 24, 28) };
        var all = new DockPanel(); DockPanel.SetDock(Above, Dock.Top); all.Children.Add(Above); all.Children.Add(scroller);
        body.Content = all; scroller.ScrollToVerticalOffset(at);
        Refresh();
    }
    void Again() => Go(Page, Tab);
    public FrameworkElement Above { get; private set; } = null!;
    public FrameworkElement Sheet => (FrameworkElement)scroller!.Content;

    /// Redraws a list and forgets the tiles it replaces, so typing in a search box does not pile them up.
    Action Redraw(Action fill) { Action[] old = []; return () => { foreach (var a in old) live.Remove(a); int keep = live.Count; fill(); old = live.Skip(keep).ToArray(); foreach (var a in old) a(); }; }
    void Refresh() { foreach (var a in live.ToArray()) a(); }
    /// Something changed: apply it, save it, update what is on screen.
    void Commit() { E.Touch(); Refresh(); }
    T Live<T>(T e, Action<T> update) where T : UIElement { live.Add(() => update(e)); return e; }

    public void Front() { Show(); if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); }
    void TogglePanel()
    {
        if (IsVisible && IsActive) { Topmost = false; panel = false; Hide(); return; }
        panel = true; Topmost = true; Front(); Again();
    }
    protected override void OnClosing(CancelEventArgs e) { e.Cancel = true; panel = false; Topmost = false; Hide(); }
    protected override void OnDeactivated(EventArgs e) { base.OnDeactivated(e); if (panel) { panel = false; Topmost = false; } }

    static MessageBoxOptions Box => Arabic ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : 0;
    void Say(string s) => MessageBox.Show(this, string.Join("\n\n", s.Split("\n\n").Select(L)), Title, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.OK, Box);
    bool Sure(string s) => MessageBox.Show(this, L(s), Title, MessageBoxButton.YesNo, MessageBoxImage.None, MessageBoxResult.No, Box) == MessageBoxResult.Yes;
    void Copy(string s) { try { Clipboard.SetText(s); Toast("الكود اتنسخ. ابعته لأي حد عنده البرنامج."); } catch (System.Runtime.InteropServices.COMException) { Say("برنامج تاني ماسك الحافظة. جرب تاني."); } }

    Button GamePicker() => Ui.Menu(Games.Of(C.GamePath)?.Name ?? C.Game ?? L("أي لعبة"), GameChoices());
    void Pick(string exe) { C.Game = Path.GetFileNameWithoutExtension(exe); C.GamePath = exe; E.GameChanged(); Again(); }
    IEnumerable<(string, Action)> GameChoices()
    {
        yield return ("أي لعبة تملا الشاشة", () => { C.Game = C.GamePath = null; E.GameChanged(); Again(); });
        foreach (var a in Apps()) yield return (a.Name, () => { C.Game = a.Process; C.GamePath = a.Exe(); E.GameChanged(); Again(); });
    }
    /// Steam's games first, then whatever has a window open.
    static IEnumerable<(string Name, string Process, Func<string?> Exe)> Apps()
    {
        foreach (var g in Games.All) yield return (g.Name, Path.GetFileNameWithoutExtension(g.Exe), () => g.Exe);
        foreach (var p in Process.GetProcesses().Where(p => p.MainWindowHandle != IntPtr.Zero && p.Id != Environment.ProcessId && p.ProcessName is not ("explorer" or "TextInputHost" or "ApplicationFrameHost" or "SystemSettings")).Where(p => !Games.All.Any(g => Path.GetFileNameWithoutExtension(g.Exe) == p.ProcessName)).DistinctBy(p => p.ProcessName).OrderBy(p => p.ProcessName))
        { string n = p.ProcessName; int id = p.Id; yield return (n, n, () => Native.PathOf(id)); }
    }

    // ---- shared tiles ----

    Button Tile(UIElement content, Action pick, Func<bool> selected, string name)
    {
        var frame = new Mark { Child = content };
        var b = Btn("", pick); b.Content = frame; b.Padding = new(0); b.BorderThickness = new(1); b.BorderBrush = Brushes.Transparent; b.Margin = new(0, 0, 6, 6); b.ToolTip = name = L(name);
        System.Windows.Automation.AutomationProperties.SetName(b, name);
        live.Add(() => frame.On = selected());
        return b;
    }
    Button CrossTile(Crosshair s) => Tile(new Grid { Height = 72, ClipToBounds = true, Children = { new CrosshairView { Shape = s } } }, () => { Remember(); C.Current = s.Clone(); second = false; Commit(); }, () => C.Current.Name == s.Name && C.Current.Color == s.Color, s.Name);

    static readonly Dictionary<string, ImageSource> thumbs = [];
    Button LookTile(string name, ColorSettings s, bool fixedLook)
    {
        var key = scene + "|" + name;
        if (!fixedLook || !thumbs.TryGetValue(key, out var img)) { img = ColorMath.Apply(Scenes.Thumb(scene, 216, 118), s); if (fixedLook) thumbs[key] = img; }
        return Tile(Col(new Image { Source = img, Stretch = Stretch.UniformToFill, FlowDirection = FlowDirection.LeftToRight }, new Border { Child = T(name, 13).M(8, 2, 8, 4) }), () => { C.Colors = s.Clone(); C.LookName = name; C.ColorsOn = true; DrawNav(); Commit(); }, () => C.LookName == name, name);
    }

    /// The scenes to try things on, and the person's own pictures.
    WrapPanel SmallScenes(Func<string> get, Action<string> set, int size = 60)
    {
        void Add(string? f) { if (f == null) return; if (Scenes.Add(f) is { } n) { set(n); Again(); } else Say("الملف ده مش صورة أقدر أفتحها. جرب PNG أو JPG."); }
        IEnumerable<(string, Action)> From() { if (Games.LastShot(C.GamePath) is { } shot) yield return ("آخر صورة خدتها في اللعبة بـ F12 (Steam)", () => Add(shot)); yield return ("صورة من الجهاز", () => Add(OpenFile())); }
        var more = Ui.Menu("صورة من لعبتك", From()); more.ToolTip = L("صوّر لعبتك بـ F12 وشوف الألوان عليها هي.");
        return Wrap([.. Scenes.Names.Take(9).Select(n => (UIElement)Tile(new Image { Source = Scenes.Thumb(n, size, size * 32 / 60), Width = size, Height = size * 32 / 60, FlowDirection = FlowDirection.LeftToRight }, () => { set(n); Again(); }, () => get() == n, Scenes.Drawn.Contains(n) ? n : "صورة من لعبتك").M(0, 2, 3, 2)),
            more.M(6), Scenes.Drawn.Contains(get()) ? null : Small("\uE74D", "شيل الصورة", () => { var gone = get(); set(Scenes.Drawn[0]); Scenes.Remove(gone); Again(); }).M(6)]);
    }

    string? OpenFile() { var d = new Microsoft.Win32.OpenFileDialog { Filter = L("صور|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp") }; return d.ShowDialog(this) == true ? d.FileName : null; }
}
