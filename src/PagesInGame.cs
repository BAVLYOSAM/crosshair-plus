using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using static Nishan.Ui;

namespace Nishan;

public partial class MainWindow
{
    // Tab numbers: 0 aiming and shooting, 1 weapons, 2..6 zoom (levels, picture, place, my games, Dark Boost), 7 shot sounds, 8 a crosshair per game
    static readonly string[] GameNames = ["التصويب والضرب", "الأسلحة", "الزووم وDark Boost", "أصوات الطلقات", "كروس هير لكل لعبة"];
    static readonly int[] GameFirst = [0, 1, 2, 7, 8];
    int slot, level; string? zoomGame;
    public void Edit(string? game) => zoomGame = game;

    (string, string, UIElement) GamePage()
    {
        var tabs = Pages(GameNames, Tab < 2 ? Tab : Tab < 7 ? 2 : Tab - 4, i => Go("game", GameFirst[i])).M(0, 8, 0, 0);
        UIElement tab = Tab switch { 0 => AimTab(), 1 => WeaponsTab(), 7 => SoundTab(), 8 => ProfilesTab(), _ => ZoomPage() };
        pinned = Col(tabs, pinned);
        return ("جوه اللعبة", "كله بيحصل فوق الشاشة. البرنامج بيشوف الزراير اللي بتدوسها بس، وما بيقراش اللعبة.", tab);
    }

    // ---- shared pieces ----
    /// Tiles that share the width evenly.
    static UniformGrid Even(int columns, IEnumerable<FrameworkElement> all, double gap = 10)
    {
        var g = new UniformGrid { Columns = columns, Margin = new(0, 0, -gap, 0) };
        foreach (var e in all) { e.Margin = new(0, 0, gap, gap); e.HorizontalAlignment = HorizontalAlignment.Stretch; if (e is Button b) { b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalAlignment = VerticalAlignment.Top; } g.Children.Add(e); }
        return g;
    }
    FrameworkElement Option(UIElement picture, string title, string? why, Func<bool> on, Action pick) => Tile(Col(picture, Col(T(title, 14, bold: true), why == null ? null : T(why, 12, "Muted")).M(10, 6, 10, 8)), pick, on, title);
    static T Near<T>(T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }
    static T Center<T>(T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }
    static Grid Two(UIElement?[] a, UIElement?[] b) => Cols(16, (1, Col(a)), (1, Col(b)));
    /// A card with an icon, a title and a word about it.
    static Border Part(string icon, string title, string? why, params UIElement?[] inside) =>
        Card(Col([Cols(10, (0, Icon(icon, 17).Res(TextBlock.ForegroundProperty, "Accent")), (1, T(title, 15, bold: true))), why == null ? null : T(why, 13, "Muted").M(0, 4), new Border { Height = 8 }, .. inside])).M(0, 0, 0, 12);
    static Grid Point(string s, string icon = "\uE946", string color = "Muted") => Cols(8, (0, Icon(icon, 13).Res(TextBlock.ForegroundProperty, color).With(i => { i.VerticalAlignment = VerticalAlignment.Top; i.Margin = new(0, 4, 0, 0); })), (1, T(s, 13, color)));
    /// Runs while the element is on the page.
    static void Every(FrameworkElement e, int ms, Action go) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (_, _) => go(); e.Loaded += (_, _) => t.Start(); e.Unloaded += (_, _) => t.Stop(); }

    static readonly Dictionary<string, BitmapSource?> covers = [];
    static FrameworkElement Picture(Installed? g, double w, double h)
    {
        BitmapSource? Load(string file) { try { var i = new BitmapImage(); i.BeginInit(); i.UriSource = new(file); i.DecodePixelWidth = 460; i.CacheOption = BitmapCacheOption.OnLoad; i.EndInit(); i.Freeze(); return i; } catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException) { return null; } }
        if (g?.Picture is { } file && (covers.TryGetValue(file, out var pic) ? pic : covers[file] = Load(file)) is { } img) return new Image { Source = img, Width = w, Height = h, Stretch = Stretch.UniformToFill, FlowDirection = FlowDirection.LeftToRight };
        return new Border { Width = w, Height = h, Child = Center(Icon("\uE7FC", 22).Res(TextBlock.ForegroundProperty, "Muted")) }.Res(Border.BackgroundProperty, "Raised");
    }
    static Installed? GameOf(string process) => Games.All.FirstOrDefault(g => Path.GetFileNameWithoutExtension(g.Exe).Equals(process, StringComparison.OrdinalIgnoreCase));
    static string TitleOf(string process) => GameOf(process)?.Name ?? process;
    static Button AddGame(Func<string, bool> has, Action<string> add) => Ui.Menu("زوّد لعبة", Apps().Where(a => !has(a.Process)).Select(a => (a.Name, (Action)(() => add(a.Process)))));
    Brush[] Backs() => [new ImageBrush(Scenes.Get(scene)) { Stretch = Stretch.UniformToFill }, new SolidColorBrush(Color.FromRgb(16, 20, 28)), Brushes.Gray, new SolidColorBrush(Color.FromRgb(225, 232, 240))];

    // ---- 0: aiming and shooting ----
    /// The board moves like the crosshair will in the game: click to shoot, right click to aim, WASD to walk.
    StackPanel TryBoard()
    {
        var view = new CrosshairView { Shape = C.Current, Zoom = 2 }; var stage = Stage(new Grid { ClipToBounds = true, FlowDirection = FlowDirection.LeftToRight, Cursor = Cursors.Cross, Background = Backs()[backdrop], Children = { view } }, 200);
        double kick = 0; bool fire = false, aim = false; var clock = System.Diagnostics.Stopwatch.StartNew(); double last = 0, next = 0;
        void Shot() { kick = 1; next = clock.Elapsed.TotalMilliseconds + (C.ShotRate > 0 ? 1000 / C.ShotRate : 0); if (C.ShotSound) ShotSound.Play(C.ShotKind, C.ShotVolume, C.ShotFile); }
        stage.MouseLeftButtonDown += (_, e) => { fire = true; stage.CaptureMouse(); Shot(); e.Handled = true; }; stage.MouseLeftButtonUp += (_, _) => { fire = false; stage.ReleaseMouseCapture(); };
        stage.MouseRightButtonDown += (_, _) => aim = true; stage.MouseRightButtonUp += (_, _) => aim = false; stage.MouseLeave += (_, _) => aim = false;
        Every(view, 15, () =>
        {
            double now = clock.Elapsed.TotalMilliseconds, dt = Math.Min(100, now - last); last = now;
            if (fire && C.ShotRate > 0 && now >= next) Shot();
            var shape = aim && C.OnAim == 2 && C.AimShape != null ? C.AimShape : C.Current; if (view.Shape != shape) view.Shape = shape;
            view.Visibility = aim && C.OnAim == 1 ? Visibility.Hidden : Visibility.Visible; kick = Math.Max(0, kick - dt / 180);
            Engine.Feel(view, C, kick, IsActive && Keyboard.FocusedElement is not TextBox && new[] { System.Windows.Input.Key.W, System.Windows.Input.Key.A, System.Windows.Input.Key.S, System.Windows.Input.Key.D }.Any(Keyboard.IsKeyDown), null, dt);
        });
        return Col(stage, new Border { Padding = new(14, 8, 14, 8), Child = Cols(12, (1, T("جرّب هنا: كليك يضرب، كليك يمين يصوّب، وWASD يمشي.", 13, "Muted")), (0, Tabs(["المشهد", "ليل", "رمادي", "نهار"], backdrop, i => { backdrop = i; Again(); }))) }.Res(Border.BackgroundProperty, "Panel"));
    }

    static readonly string[] AimShapes = ["نقطة 3", "نقطة مدورة 4", "صغير نيون", "رفيع X", "دايرة 8", "قناص 20"];
    UIElement AimTab()
    {
        pinned = TryBoard().M(0, 14, 0, 0);
        UIElement Look(Crosshair s) => new Grid { Height = 64, ClipToBounds = true, Children = { new CrosshairView { Shape = s } } }.Res(Panel.BackgroundProperty, "Side");
        UIElement Move(int kind) { var v = new CrosshairView { Shape = C.Current, Zoom = 1.4 }; var one = new Config { ShotAnim = kind, ShotKick = 60 }; double t = 0; Every(v, 30, () => { t += 30; Engine.Feel(v, one, Math.Max(0, 1 - t % 1400 / 260), false, null, 30); }); return new Grid { Height = 64, ClipToBounds = true, Children = { v } }.Res(Panel.BackgroundProperty, "Side"); }
        string[] kinds = ["ولا حاجة", "يفتح", "ينط لفوق", "يبيضّ لحظة"];
        return Two(
            [Head("بيظهر فين").M(0, 0, 0, 8), Card(Col(Tabs(["في كل مكان", "جوه اللعبة بس"], C.CrosshairOnlyInGame ? 1 : 0, i => { C.CrosshairOnlyInGame = i == 1; E.Touch(); Again(); }))),
                Head("في نص إيه"), Card(Col(Tabs(["الشاشة", "شباك اللعبة"], C.CenterOnWindow ? 1 : 0, i => { C.CenterOnWindow = i == 1; E.Touch(); Again(); }), T("لو بتلعب في شباك مش مالي الشاشة، اختار شباك اللعبة.", 12, "Muted").M(0, 8))),
                Head("وقت التصويب (كليك يمين)"), Card(Col(Tabs(["سيبه زي ما هو", "اخفيه", "غيّره"], C.OnAim, i => { C.OnAim = i; if (i == 2) C.AimShape ??= Library.All.First(l => l.Shape.Name == AimShapes[0]).Shape.Clone(); E.Touch(); Again(); }),
                    C.OnAim != 2 ? null : Even(3, AimShapes.Select(n => Library.All.FirstOrDefault(l => l.Shape.Name == n).Shape).OfType<Crosshair>().Select(s => Option(Look(s), s.Name, null, () => C.AimShape?.Name == s.Name, () => { C.AimShape = s.Clone(); Commit(); }))).M(0, 10, -10),
                    C.OnAim != 2 ? null : Line(L("دلوقتي: ") + L(C.AimShape?.Name ?? ""), Btn("حط الكروس هير الحالي", () => { C.AimShape = C.Current.Clone(); E.Touch(); Again(); }))))],
            [Head("لما تضرب").M(0, 0, 0, 8), Even(2, kinds.Select((k, i) => Option(Move(i), k, null, () => C.ShotAnim == i, () => { C.ShotAnim = i; E.Touch(); Again(); }))),
                Card(Col(C.ShotAnim == 0 ? null : Slide("قد إيه", 0, 100, 50, () => C.ShotKick, v => { C.ShotKick = v; Commit(); }, "%"), Slide("يفتح مع المشي (WASD)", 0, 100, 0, () => C.MoveSpread, v => { C.MoveSpread = v; Commit(); }, "%"))),
                Head("اللون"), Card(Switch("يتغير لوحده عشان يبان", () => C.AdaptColor, v => { C.AdaptColor = v; Commit(); }, "بيبص على الشاشة حوالين الكروس هير ويختار أكتر لون باين."))]);
    }

    // ---- 1: weapons ----
    UIElement WeaponsTab()
    {
        slot = Math.Clamp(slot, 0, C.Weapons.Count - 1); var w = C.Weapons[slot]; var ghost = new CrosshairView { Shape = w.Shape ?? C.Current, Zoom = 2, Opacity = w.Shape == null ? .45 : 1 };
        var stage = Stage(new Grid { ClipToBounds = true, FlowDirection = FlowDirection.LeftToRight, Background = Backs()[backdrop], Children = { ghost } }, 200);
        pinned = Col(stage, new Border { Padding = new(14, 8, 14, 8), Child = Cols(12, (1, Near(Switch("كروس هير لكل سلاح", () => C.WeaponsOn, v => { C.WeaponsOn = v; Commit(); }, "بيتغير لما تدوس زرار السلاح في اللعبة."))), (0, Tabs(["المشهد", "ليل", "رمادي", "نهار"], backdrop, i => { backdrop = i; Again(); }))) }.Res(Border.BackgroundProperty, "Panel")).M(0, 14, 0, 0);
        FrameworkElement Slot(int i) { var x = C.Weapons[i]; return Option(new Grid { Height = 84, ClipToBounds = true, Children = { x.Shape == null ? Center(Icon("\uE710", 18).Res(TextBlock.ForegroundProperty, "Muted")) : new CrosshairView { Shape = x.Shape } } }.Res(Panel.BackgroundProperty, "Side"), Lf($"سلاح {i + 1}"), x.Shape == null ? "الكروس هير العادي" : x.Shape.Name, () => slot == i, () => { slot = i; Again(); }); }
        void Put(Crosshair? s) { w.Shape = s?.Clone(); if (s != null) C.WeaponsOn = true; E.Touch(); Again(); }
        return Col(Even(5, Enumerable.Range(0, C.Weapons.Count).Select(Slot)), Two(
            [Part("\uE765", Lf($"زرار سلاح {slot + 1}"), "نفس الزرار اللي بتختار بيه السلاح في اللعبة.", KeyBox(E, () => w.Key, v => { w.Key = v; E.Touch(); })),
                Point("البرنامج ما بيقراش اللعبة، بيشوف الزرار اللي دوسته بس. فلو غيّرت السلاح ببكرة الماوس مش هيعرف.")],
            [Part("\uF272", "الكروس هير بتاعه", null, RowOf(Btn("حط الكروس هير الحالي", () => Put(C.Current), true), w.Shape == null ? null : Btn("شيله", () => Put(null)).M(8)), new Border { Height = 10 },
                new Fit(74, [.. new[] { "كلاسيك", "زائد بنقطة", "صغير نيون", "نقطة 3", "نقطة مدورة 4", "دايرة 8", "أركان 9", "قناص 20" }.Select(n => Library.All.FirstOrDefault(l => l.Shape.Name == n).Shape).OfType<Crosshair>().Concat(C.Mine.Take(8)).Select(s => (UIElement)Tile(new Grid { Height = 64, ClipToBounds = true, Children = { new CrosshairView { Shape = s } } }, () => Put(s), () => w.Shape?.Name == s.Name && w.Shape.Color == s.Color, s.Name))]))]));
    }

    // ---- 2..6: the zoom ----
    ZoomSet Z => zoomGame != null && C.ZoomFor.TryGetValue(zoomGame, out var z) ? z : C.Zoom;
    /// Someone else's look with the person's own keys and switches.
    public static ZoomSet Merge(ZoomSet look, ZoomSet mine)
    {
        var z = look.Clone(); (z.On, z.Dark, z.DarkKey, z.DarkKey2, z.DarkToggle, z.KeyIn, z.KeyOut, z.KeyBack, z.KeyFollow, z.Wheel, z.Mouse, z.MouseSpeed) = (mine.On, mine.Dark, mine.DarkKey, mine.DarkKey2, mine.DarkToggle, mine.KeyIn, mine.KeyOut, mine.KeyBack, mine.KeyFollow, mine.Wheel, mine.Mouse, mine.MouseSpeed);
        for (int i = 0; i < 3; i++) (z.Levels[i].Key, z.Levels[i].Key2, z.Levels[i].Mode) = (mine.Levels[i].Key, mine.Levels[i].Key2, mine.Levels[i].Mode);
        return z.Normalize();
    }
    static ZoomSet NoKeys(ZoomSet z) => Merge(z, new ZoomSet().Normalize());

    UIElement ZoomPage()
    {
        if (zoomGame != null && !C.ZoomFor.ContainsKey(zoomGame)) zoomGame = null; var z = Z;
        pinned = Col(Tab == 6 ? DarkHero(z) : ZoomHero(z), Tabs(["المستويات والزراير", "الصورة", "المكان", "ألعابي", "Dark Boost"], Tab - 2, i => Go("game", i + 2)).M(0, 10, 0, 0)).M(0, 14, 0, 0);
        var warn = Col(E.Lens.Works ? null : Point("ويندوز رفض يشغّل العدسة. اقفل مكبّر ويندوز لو شغال، وافتح البرنامج تاني.", "\uE7BA", "Accent").M(0, 0, 0, 10),
            zoomGame == null ? null : new Border { Padding = new(14, 8, 14, 8), Child = Cols(12, (1, T(Lf($"بتعدّل زووم {TitleOf(zoomGame)} لوحدها."), 13)), (0, Btn("ارجع لزووم كل الألعاب", () => { zoomGame = null; Again(); }))) }.Res(Border.BackgroundProperty, "AccentSoft").M(0, 0, 0, 12));
        return Col(warn, Tab switch { 3 => ZoomPicture(z), 4 => ZoomPlace(z), 5 => ZoomGames(z), 6 => DarkTab(z), _ => ZoomLevels(z) });
    }

    static FrameworkElement Corner(FrameworkElement e, HorizontalAlignment h, VerticalAlignment v) { e.HorizontalAlignment = h; e.VerticalAlignment = v; e.Margin = new(12); return e; }
    UIElement ZoomHero(ZoomSet z)
    {
        var stage = Stage(new ZoomStage { Set = () => Z, Factor = () => Z.Levels[level].Factor, Scene = () => scene, Cross = C.Current, Changed = Commit, Done = Again }, 290); live.Add(stage.Update);
        Border Glass(UIElement e) => new() { Background = new SolidColorBrush(Color.FromArgb(200, 10, 14, 20)), Padding = new(4, 2, 4, 2), Child = e, FlowDirection = Flow };
        var chips = Tabs(["", "", ""], level, i => { level = i; Again(); }); chips.Background = Brushes.Transparent; var levels = Glass(chips);
        live.Add(() => { for (int i = 0; i < 3; i++) ((TextBlock)((Button)chips.Children[i]).Content).Text = $"{Z.Levels[i].Factor:0.0}x"; });
        var hint = Glass(T(z.Shape == 3 ? "الزووم مالي الشاشة كلها." : "اسحب العدسة لأي مكان، واسحب النقطة البيضا عشان تكبّرها.", 12).M(8, 3, 8, 4));
        var bar = Bar(Near(Switch("شغّل الزووم", () => z.On, v => { z.On = v; Commit(); })), SmallScenes(() => scene, n => scene = n), Btn("شغّل الفتحة", stage.Play, false, "\uE768"));
        return Col(new Grid { Children = { stage, Corner(hint, HorizontalAlignment.Left, VerticalAlignment.Bottom), Corner(levels, HorizontalAlignment.Right, VerticalAlignment.Top) } }, bar);
    }

    UIElement ZoomLevels(ZoomSet z)
    {
        FrameworkElement Keyed(string title, string? why, Func<string?> get, Action<string?> set) => Line(title, KeyBox(E, get, v => { set(v); E.Touch(); }), why);
        Border One(int i)
        {
            var l = z.Levels[i];
            return Part("\uE71E", Lf($"المستوى {i + 1}"), null, Tabs(["مقفول", "طول ما أنا دايس", "دوسة تفتح ودوسة تقفل"], l.Mode, m => { l.Mode = m; level = i; E.Touch(); Again(); }),
                l.Mode == 0 ? null : Col(Keyed("الزرار", l.Key == null && l.Key2 == null ? "اختار زرار عشان يشتغل." : null, () => l.Key, v => l.Key = v), Keyed("زرار تاني", "زرار دراع مثلًا.", () => l.Key2, v => l.Key2 = v)).M(0, 8, 0, 0),
                Slide("التكبير", 1.2, 10, 2, () => l.Factor, v => { l.Factor = v; level = i; Commit(); }, "x", .1));
        }
        return Two([One(0), One(1), One(2)],
            [Part("\uE8A3", "وإنت فاتح الزووم", null, Keyed("كبّر أكتر", null, () => z.KeyIn, v => z.KeyIn = v), Keyed("صغّر", null, () => z.KeyOut, v => z.KeyOut = v), Keyed("ارجع للتكبير الأصلي", null, () => z.KeyBack, v => z.KeyBack = v),
                    Keyed("يمشي مع الماوس", "دوسة تشغّلها ودوسة تقفلها.", () => z.KeyFollow, v => z.KeyFollow = v), Switch("بكرة الماوس تكبّر وتصغّر", () => z.Wheel, v => { z.Wheel = v; Commit(); }, "اللعبة هتحس بالبكرة هي كمان."), Slide("كل دوسة بتزوّد", .1, 2, .5, () => z.Step, v => { z.Step = v; Commit(); }, "x", .1),
                    Switch("افتكر آخر تكبير", () => z.Keep, v => { z.Keep = v; Commit(); }, "المرة الجاية يفتح على نفس اللي سبته.")),
                Head("سرعة الماوس مع الزووم"), Card(Col(Tabs(["عادية", "على قد الزووم", "أنا أحدد"], z.Mouse, i => { z.Mouse = i; E.Touch(); Again(); }), z.Mouse == 2 ? Slide("من السرعة العادية", 5, 100, 50, () => z.MouseSpeed, v => { z.MouseSpeed = v; Commit(); }, "%") : null,
                    T("بيغيّر سرعة مؤشر ويندوز، فمش كل الألعاب بتتأثر. بترجع زي ما كانت أول ما الزووم يقفل.", 12, "Muted").M(0, 8))),
                Head("الحركة"), Card(Col(Switch("فتحة ناعمة", () => z.Smooth, v => { z.Smooth = v; E.Touch(); Again(); }), z.Smooth ? Slide("المدة", .02, 1, .16, () => z.Time, v => { z.Time = v; Commit(); }, " ث", .02) : null,
                    Slide("استنى قبل ما يفتح", 0, 1, 0, () => z.Wait, v => { z.Wait = v; Commit(); }, " ث", .05), T("الدوسة الأقصر من كده مش هتفتح حاجة.", 12, "Muted")))]);
    }

    static readonly string[] Rings = ["#000000", "#FFFFFF", "#F5B82E", "#3ED598", "#4DB8FF", "#FF3B3B"];
    UIElement ZoomPicture(ZoomSet z)
    {
        var rings = Wrap([.. Rings.Select(h => { var b = Btn("", () => { z.Ring = h; Commit(); }); b.Width = b.Height = 28; b.Padding = new(0); b.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(h)); b.BorderThickness = new(2); System.Windows.Automation.AutomationProperties.SetName(b, h); live.Add(() => b.Res(BorderBrushProperty, z.Ring == h ? "Accent" : "Line")); return (UIElement)b.M(0, 0, 6, 6); }),
            Btn("لون تاني", () => { if (PickColor(z.Ring) is { } c) { z.Ring = c; Commit(); } })]);
        return Two(
            [Part("\uE71E", "شكل العدسة", null, Even(4, new[] { "مدورة", "مربعة", "عريضة", "الشاشة كلها" }.Select((n, i) => Option(new ZoomIcon(i, -1, 0), n, null, () => z.Shape == i, () => { z.Shape = i; E.Touch(); Again(); }))),
                    z.Shape == 3 ? null : Slide("الحجم", 120, 1000, 320, () => z.Size, v => { z.Size = v; Commit(); }, " px"), Slide("الوضوح", 20, 100, 100, () => z.Alpha, v => { z.Alpha = v; Commit(); }, "%")),
                z.Shape == 3 ? null : Part("\uE790", "الإطار", null, Slide("التخانة", 0, 12, 3, () => z.RingSize, v => { z.RingSize = v; Commit(); }, " px"), rings),
                Part("\uE9D9", "جودة الصورة", z.Soft ? "ناعمة: مفيش مربعات باينة وقت التكبير." : "حادة: كل بيكسل زي ما هو، من غير تنعيم.", Tabs(["ناعمة", "حادة"], z.Soft ? 0 : 1, i => { z.Soft = i == 0; E.Touch(); Again(); }), Switch("خفيف على الجهاز", () => z.Light, v => { z.Light = v; Commit(); }, "صور أقل في الثانية جوه العدسة بس.").M(0, 10))],
            [Part("\uF272", "علامة النص", null, Even(4, Reticle.Names.Select((n, i) => Option(new ZoomIcon(-1, i, 0), n, null, () => z.Reticle == i, () => { z.Reticle = i; E.Touch(); Again(); }))),
                    z.Reticle > 0 ? null : Switch("سيب الكروس هير بتاعي باين", () => z.ShowCross, v => { z.ShowCross = v; Commit(); })),
                Part("\uE706", "فلتر جوه العدسة", "الألوان دي جوه العدسة بس.", Even(3, Lens.Filters.Select((f, i) => Option(new Image { Source = ColorMath.Apply(Scenes.Thumb(scene, 138, 70), f.Fx), Height = 62, Stretch = Stretch.UniformToFill, FlowDirection = FlowDirection.LeftToRight }, f.Name, null, () => z.Filter == i, () => { z.Filter = i; Commit(); }))))]);
    }

    UIElement ZoomPlace(ZoomSet z)
    {
        void Put(int p) { z.Place = p; E.Touch(); Again(); }
        if (z.Shape == 3) return Card(T("الزووم مالي الشاشة كلها، فمالوش مكان تختاره. غيّر الشكل من تاب الصورة.", 14, "Muted"));
        return Col(Even(4, new[] { ("في النص", "فوق الكروس هير بالظبط.", 7, 0), ("في ركن", "اللعبة تفضل باينة.", 1, 1), ("مكان بتاعي", "اسحبها في الصورة اللي فوق.", 5, 5), ("مع الماوس", "بتكبّر اللي المؤشر عليه.", 6, 6) }
                .Select(p => Option(new ZoomIcon(0, 0, p.Item3), p.Item1, p.Item2, () => p.Item4 == 1 ? z.Place is >= 1 and <= 4 : z.Place == p.Item4, () => Put(p.Item4)))),
            Card(Col(
                z.Place is >= 1 and <= 4 ? Tabs(["فوق يمين", "فوق شمال", "تحت يمين", "تحت شمال"], z.Place - 1, i => Put(i + 1)) : null,
                z.Place == 5 ? Rows(2, Slide("يمين وشمال", 0, 100, 50, () => z.X * 100, v => { z.X = v / 100; Commit(); }, "%"), Slide("فوق وتحت", 0, 100, 50, () => z.Y * 100, v => { z.Y = v / 100; Commit(); }, "%")) : null,
                Point("العدسة دايمًا بتكبّر النقطة اللي الكروس هير عليها، حتى لو هي نفسها في مكان تاني.").M(0, 6))));
    }

    UIElement ZoomGames(ZoomSet z)
    {
        void Give(string n) { C.ZoomFor[n] = C.Zoom.Clone(); zoomGame = n; E.GameChanged(); Again(); }
        FrameworkElement Game(string? n) => Option(n == null ? new Border { Height = 92, Child = Center(Icon("\uE909", 26)) }.Res(Border.BackgroundProperty, "Raised") : Picture(GameOf(n) ?? new(n, "", null), double.NaN, 92), n == null ? "كل الألعاب" : TitleOf(n), n == null ? "لأي لعبة مالهاش زووم لوحدها." : "ليها زووم لوحدها.", () => zoomGame == n, () => { zoomGame = n; Again(); });
        return Col(Part("\uE7FC", "زووم لكل لعبة", "اللي مختارها هي اللي بتتعدّل في التابات التانية.", RowOf(AddGame(C.ZoomFor.ContainsKey, Give), zoomGame == null ? null : Btn(L("شيل زووم ") + TitleOf(zoomGame), () => { C.ZoomFor.Remove(zoomGame!); zoomGame = null; E.GameChanged(); Again(); }).M(8))),
            Even(4, C.ZoomFor.Keys.Select(k => (string?)k).Prepend(null).Select(Game)),
            Head("مشاركة"), Card(Line("ابعت الزووم ده لصاحبك", RowOf(Btn("انسخ كودي", () => Copy(Codes.Write(NoKeys(z)))), Btn("حط كود", PasteZoom).M(6)), "الكود فيه الشكل والإعدادات. زراير كل واحد بتفضل بتاعته.")));
    }
    void PasteZoom()
    {
        if (Ask(this, "حط كود الزووم (بيبدأ بـ NSZ-)") is not { } t) return;
        if (Codes.Read<ZoomSet>(t) is not { } look) { Say("الكود ده مش كود زووم من البرنامج. لازم يبدأ بـ NSZ- ويتنسخ كامل."); return; }
        var z = Merge(look, Z); if (zoomGame != null) C.ZoomFor[zoomGame] = z; else C.Zoom = z; E.Touch(); Again();
    }

    string darkScene = Scenes.Drawn[3];
    UIElement DarkHero(ZoomSet z)
    {
        var hero = Stage(new BeforeAfter(290) { Source = () => (Scenes.Get(darkScene), Looks.Neutral, Z.DarkForce / 100), Tint = () => Z.DarkTint, Split = .5 }, 290); live.Add(hero.Update);
        var see = Btn("دوس مطوّل وشوفه كله", () => { }, true); see.PreviewMouseLeftButtonDown += (_, _) => hero.Split = 0; see.PreviewMouseLeftButtonUp += (_, _) => hero.Split = .5; see.MouseLeave += (_, _) => { if (hero.Split == 0) hero.Split = .5; };
        return Col(hero, Bar(Near(Switch("Dark Boost", () => z.Dark, v => { z.Dark = v; Commit(); })), SmallScenes(() => darkScene, n => darkScene = n), see));
    }

    UIElement DarkTab(ZoomSet z)
    {
        static UIElement Shade(double[] part) => new Border { Height = 56, FlowDirection = FlowDirection.LeftToRight, Background = new LinearGradientBrush(Color.FromRgb(10, 14, 20), Color.FromRgb((byte)(60 + 130 * part[0]), (byte)(60 + 130 * part[1]), (byte)(60 + 130 * part[2])), 0), Child = Center(Icon("\uE708", 18)) };
        return Two(
            [Part("\uE765", "زرارك", z.DarkKey == null && z.DarkKey2 == null ? "اختار زرار عشان يشتغل." : null, Line("الزرار", KeyBox(E, () => z.DarkKey, v => { z.DarkKey = v; E.Touch(); Dispatcher.BeginInvoke(Again); })), Line("زرار تاني", KeyBox(E, () => z.DarkKey2, v => { z.DarkKey2 = v; E.Touch(); Dispatcher.BeginInvoke(Again); }), "زرار دراع مثلًا."),
                    Tabs(["طول ما أنا دايس", "دوسة تفتح ودوسة تقفل"], z.DarkToggle ? 1 : 0, i => { z.DarkToggle = i == 1; E.Touch(); Again(); }).M(0, 8, 0, 0)),
                Part("\uE946", "مهم تعرف", null, Point("بيتحط فوق الألوان اللي إنت مختارها، ووقت اللعب بس. سطح المكتب مش بيتغير."), Point("الصورة اللي فوق مثال. مفيش أي تعديل في ملفات اللعبة."))],
            [Part("\uE706", "قوة Dark Boost", "الأماكن الضلمة بس بتنوّر، والأبيض يفضل أبيض.", Slide("الأماكن الضلمة", 10, 100, 60, () => z.DarkForce, v => { z.DarkForce = v; Commit(); }, "%")),
                Part("\uE790", "لون الضل", null, Even(3, ColorMath.DarkTints.Select((t, i) => Option(Shade(t.Part), t.Name, null, () => z.DarkTint == i, () => { z.DarkTint = i; Commit(); })))),
                Part("\uE916", "بيدخل ويخرج في قد إيه", null, Slide("المدة", .02, .6, .16, () => z.DarkTime, v => { z.DarkTime = v; Commit(); }, " ث", .02))]);
    }

    // ---- 7: shot sounds ----
    static readonly Dictionary<int, double[]> peaks = [];
    static double[] Peaks(int kind) => peaks.TryGetValue(kind, out var p) ? p : peaks[kind] = ShotSound.Peaks(kind, 120);
    static string Seconds(double s) => Lf($"{s:0.0} ث");

    UIElement SoundTab()
    {
        bool own = C.ShotKind < 0;
        void Pick(int i) { C.ShotKind = i; E.Touch(); ShotSound.Play(i, C.ShotVolume, C.ShotFile); Again(); }
        Button Row(int i)
        {
            var b = Btn("", () => Pick(i)); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new(12, 7, 12, 7); b.Margin = new(0, 0, 0, 4); System.Windows.Automation.AutomationProperties.SetName(b, L(ShotSound.Kinds[i]));
            b.Content = Cols(12, (0, new Border { Width = 20, Child = Num($"{i + 1}", 13, "Muted") }), (1, T(ShotSound.Kinds[i])), (0, new Wave(Peaks(i), 30) { Width = 96, Height = 22 }), (0, new Border { Width = 42, Child = T(Seconds(ShotSound.Length(i)), 12, "Muted") }));
            if (C.ShotKind == i) { b.Res(BorderBrushProperty, "Accent"); b.Res(BackgroundProperty, "AccentSoft"); } else b.Res(BackgroundProperty, "Panel"); return b;
        }
        async void Import()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = L("صوت|*.mp3;*.wav") }; if (d.ShowDialog(this) != true) return;
            var (name, problem) = await ShotSound.Import(d.FileName); if (name == null) { Say(problem!); return; } C.ShotFile = name; Pick(-1);
        }
        var mine = Card(Col(Line("صوتك إنت", Btn(C.ShotFile == null ? "هات ملف" : "غيّره", Import, false, "\uE8E5"), C.ShotFile == null ? "MP3 أو WAV لحد 3 ثواني. بيفضل على جهازك." : Fix(C.ShotFile)), C.ShotFile == null || own ? null : Btn("استخدمه", () => Pick(-1)).M(0, 6)), 14).M(0, 8);
        if (own) { mine.BorderThickness = new(1); mine.Res(Border.BorderBrushProperty, "Accent"); }
        var play = Btn("", () => ShotSound.Play(C.ShotKind, C.ShotVolume, C.ShotFile), true, "\uE768"); play.Padding = new(16); System.Windows.Automation.AutomationProperties.SetName(play, L("اسمع"));
        return Two([Head("الصوت. دوس عشان تسمع").M(0, 0, 0, 8), .. Enumerable.Range(0, ShotSound.Kinds.Length).Select(Row), mine],
            [Card(Cols(14, (0, play), (1, Col(T(own ? C.ShotFile ?? "" : ShotSound.Kinds[C.ShotKind], 18, bold: true), own ? T("الملف بتاعك", 13, "Muted") : new Wave(Peaks(C.ShotKind), 90) { Height = 58, Margin = new(0, 6, 0, 0) })))).M(0, 0, 0, 12),
                Card(Col(Switch("صوت مع كل ضربة", () => C.ShotSound, v => { C.ShotSound = v; Commit(); }, "فوق صوت اللعبة نفسها، وإنت بس اللي بتسمعه."), Slide("علوّ الصوت", 0, 100, 40, () => C.ShotVolume, v => { C.ShotVolume = v; Commit(); }, "%"))).M(0, 0, 0, 12),
                Card(Col(T("لو فضلت دايس", 15, bold: true).M(0, 0, 0, 8), Tabs(["طلقة مع كل كليك", "بيفضل يضرب"], C.ShotRate > 0 ? 1 : 0, i => { C.ShotRate = i == 0 ? 0 : C.ShotRate > 0 ? C.ShotRate : 10; E.Touch(); Again(); }), C.ShotRate > 0 ? Slide("طلقات في الثانية", 1, 15, 10, () => C.ShotRate, v => { C.ShotRate = v; Commit(); }) : null)).M(0, 0, 0, 12),
                Card(Col(Switch("حتى لو مؤشر الماوس ظاهر", () => C.ShotAlways, v => { C.ShotAlways = v; Commit(); }, "مقفولة: ساكت في القوايم والمخزن."), Point("البرنامج بيشوف الكليك بس، فمش هيعرف إن الذخيرة خلصت أو إنك ماسك سكينة.").M(0, 8)))]);
    }

    // ---- 8: a crosshair per game ----
    UIElement ProfilesTab()
    {
        void Give(string n) { C.CrossFor[n] = new() { Shape = C.Current.Clone(), X = C.OffsetX, Y = C.OffsetY }; E.GameChanged(); Again(); }
        FrameworkElement Game(string n)
        {
            bool has = C.CrossFor.TryGetValue(n, out var g); var pic = new Grid { Height = 104, ClipToBounds = true, Children = { Picture(GameOf(n) ?? new(n, "", null), double.NaN, 104) } };
            if (has) { pic.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(150, 8, 11, 16)) }); pic.Children.Add(new CrosshairView { Shape = g!.Shape, Zoom = 2 }); }
            var open = Btn("", () => { if (!has) Give(n); }); open.Content = pic; open.Padding = new(0); open.BorderThickness = new(0); open.HorizontalAlignment = HorizontalAlignment.Stretch; open.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(open, L(TitleOf(n))); open.IsHitTestVisible = !has; open.Focusable = !has;
            var b = new Mark { On = has, Child = Col(open, Col(T(TitleOf(n), 15, bold: true), T(has ? g!.Shape.Name : "دوس تديها الكروس هير بتاعك", 12, "Muted"), !has ? null : RowOf(Btn("حدّثه", () => { if (Sure(Lf($"تحط الكروس هير بتاعك دلوقتي مكان بتاع {TitleOf(n)}؟"))) Give(n); }), Btn("شيله", () => { C.CrossFor.Remove(n); E.GameChanged(); Again(); }).M(6)).M(0, 8, 0, 2)).M(12, 8, 12, 10)) }.Res(Border.BackgroundProperty, "Panel");
            return b;
        }
        var all = C.CrossFor.Keys.Concat(Games.All.Select(g => Path.GetFileNameWithoutExtension(g.Exe))).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return Col(Part("\uE7FC", "كروس هير لكل لعبة", "بيتحط لوحده بمكانه لما اللعبة تيجي قدامك، وبتاعك يرجع لما تخرج منها.", AddGame(C.CrossFor.ContainsKey, Give)), Head(C.CrossFor.Count == 0 ? "على جهازك" : "ألعابك"), Even(4, all.Select(Game)),
            all.Count == 0 ? T("ما لقيتش ألعاب Steam. افتح لعبتك وزوّدها من الزرار اللي فوق.", 14, "Muted") : null);
    }
}

/// The picture with the zoom on it. It can be dragged and pulled, and shows every setting before a game is open.
class ZoomStage : Grid
{
    static readonly DependencyProperty PartProperty = DependencyProperty.Register("Part", typeof(double), typeof(ZoomStage), new PropertyMetadata(1.0, (d, _) => ((ZoomStage)d).Update()));
    public Func<ZoomSet> Set = null!; public Func<double> Factor = null!; public Func<string> Scene = null!; public Action Changed = null!, Done = null!; public Crosshair Cross { set => aimed.Shape = inside.Shape = value; }
    readonly CrosshairView aimed = new(), inside = new(); readonly Grid glass = new(); readonly Paper paper; Rect at; Point aim, from; int drag; bool moved; Point? mouse; (string, int, BitmapSource)? tinted;

    public ZoomStage()
    {
        FlowDirection = FlowDirection.LeftToRight; ClipToBounds = true; Background = Brushes.Black; paper = new(this); glass.Children.Add(inside); Children.Add(paper); Children.Add(aimed); Children.Add(glass); SizeChanged += (_, _) => Update();
        MouseLeftButtonDown += (_, e) => { var p = Real(e); if (Set().Shape == 3) return; drag = (p - Handle).Length < 26 ? 2 : at.Contains(p) && Set().Place != 6 ? 1 : 0; if (drag > 0) { from = p; CaptureMouse(); } };
        MouseMove += (_, e) => Move(Real(e)); MouseLeave += (_, _) => { mouse = null; Update(); };
        MouseLeftButtonUp += (_, _) => { ReleaseMouseCapture(); drag = 0; if (moved) { moved = false; Done(); } };
    }
    /// The stage stands for a screen 1920 pixels wide.
    double K => Math.Max(1, ActualWidth) / 1920; Point Real(MouseEventArgs e) { var p = e.GetPosition(this); return new(p.X / K, p.Y / K); }
    Point Middle => new(at.X + at.Width / 2, at.Y + at.Height / 2); Point Handle => Set().Shape == 0 ? Middle + new Vector(.707, .707) * (at.Width / 2) : at.BottomRight;
    void Move(Point p)
    {
        var z = Set(); mouse = p; Cursor = z.Shape == 3 ? Cursors.Arrow : (p - Handle).Length < 26 ? Cursors.SizeNWSE : at.Contains(p) ? Cursors.SizeAll : Cursors.Arrow;
        if (drag == 1 && (moved || (p - from).Length > 4)) { var m = Middle + (p - from); from = p; z.Place = 5; z.X = Math.Clamp(m.X / 1920, 0, 1); z.Y = Math.Clamp(m.Y / (ActualHeight / K), 0, 1); moved = true; Changed(); }
        else if (drag == 2) { var d = p - Middle; z.Size = Math.Round(Math.Clamp(2 * (z.Shape == 0 ? d.Length : z.Shape == 1 ? Math.Max(Math.Abs(d.X), Math.Abs(d.Y)) : Math.Abs(d.Y)), 120, 1000)); moved = true; Changed(); }
        else if (z.Place == 6) Update();
    }
    public void Play() => BeginAnimation(PartProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Set().Smooth ? Set().Time * 2 : .01)) { EasingFunction = new ExponentialEase { Exponent = 4 }, BeginTime = TimeSpan.FromSeconds(.35), FillBehavior = FillBehavior.Stop });
    public void Update()
    {
        var z = Set(); int h = (int)(Math.Max(1, ActualHeight) / K); var area = new System.Drawing.Rectangle(0, 0, 1920, h); bool follow = z.Place == 6 && mouse != null; aim = follow ? mouse!.Value : new(960, h / 2);
        var (gw, gh) = Lens.SizeOf(z, 1920, h); var (x, y) = Lens.Spot(z, area, new((int)aim.X, (int)aim.Y), gw, gh, z.Place == 6); at = new(x, y, gw, gh);
        bool middle = z.Shape == 3 || z.Place is 0 or 6; aimed.Visibility = middle && (z.Reticle > 0 || !z.ShowCross) || follow ? Visibility.Hidden : Visibility.Visible;
        glass.Visibility = !middle && z.Reticle == 0 && z.ShowCross ? Visibility.Visible : Visibility.Hidden; glass.RenderTransform = new TranslateTransform(Math.Round((Middle.X - 960) * K), Math.Round((Middle.Y - h / 2.0) * K)); paper.InvalidateVisual();
    }
    BitmapSource Through(int filter)
    {
        if (filter == 0) return Scenes.Get(Scene()); if (tinted is { } t && t.Item1 == Scene() && t.Item2 == filter) return t.Item3;
        var b = ColorMath.Apply(Scenes.Get(Scene()), Lens.Filters[filter].Fx); tinted = (Scene(), filter, b); return b;
    }

    class Paper(ZoomStage s) : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            var z = s.Set(); double k = s.K, w = 1920, h = ActualHeight / k; var img = Scenes.Get(s.Scene()); double fill = Math.Max(w / img.PixelWidth, h / img.PixelHeight); var whole = new Rect((w - img.PixelWidth * fill) / 2, (h - img.PixelHeight * fill) / 2, img.PixelWidth * fill, img.PixelHeight * fill);
            dc.PushTransform(new ScaleTransform(k, k)); dc.DrawImage(img, whole); double part = (double)s.GetValue(PartProperty), f = 1 + (s.Factor() - 1) * part; if (part < .01) return;
            Geometry Shape(Rect r) => z.Shape == 0 ? new EllipseGeometry(r) : new RectangleGeometry(r); var c = s.Middle; double ring = z.Shape == 3 ? 0 : z.RingSize; var hole = s.at; hole.Inflate(-ring, -ring);
            dc.PushOpacity(z.Alpha / 100); if (ring > 0) dc.DrawGeometry(new SolidColorBrush((Color)ColorConverter.ConvertFromString(z.Ring)), null, Shape(s.at));
            dc.PushClip(Shape(hole)); dc.PushTransform(new MatrixTransform(f, 0, 0, f, c.X - s.aim.X * f, c.Y - s.aim.Y * f)); dc.DrawImage(s.Through(z.Filter), whole); dc.Pop(); dc.Pop(); dc.Pop();
            dc.PushTransform(new TranslateTransform(c.X, c.Y)); Reticle.Draw(dc, z.Reticle, Math.Min(s.at.Width, s.at.Height) / 2, 1 / k * .8); dc.Pop();
            if (z.Shape != 3) dc.DrawEllipse(Brushes.White, new Pen(Brushes.Black, 3), s.Handle, 13, 13);
        }
    }
}

/// The small drawings on the zoom's buttons. shape -1: only the marks; marks -1: only the shape.
class ZoomIcon : FrameworkElement
{
    readonly int shape, marks, place; public ZoomIcon(int s, int m, int p) { (shape, marks, place) = (s, m, p); FlowDirection = FlowDirection.LeftToRight; }
    protected override Size MeasureOverride(Size a) => new(0, 56);
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; dc.DrawRectangle((Brush)FindResource("Side"), null, new(0, 0, w, h)); var pen = new Pen((Brush)FindResource("Text"), 1.6); var c = new Point(w / 2, h / 2);
        if (place > 0) { dc.DrawRectangle(null, new Pen((Brush)FindResource("Line"), 1.5), new(w / 2 - 34, 8, 68, 40)); c = place switch { 1 => new(w / 2 + 22, 20), 5 => new(w / 2 - 18, 34), _ => new(w / 2 - 6, 26) }; }
        double r = place > 0 ? 9 : 20; var fill = (Brush)FindResource("Raised");
        if (shape == 0) dc.DrawEllipse(fill, pen, c, r, r); else if (shape >= 1) { double hw = shape switch { 1 => r * .9, 2 => 32, _ => Math.Min(44, w / 2 - 4) }, hh = shape == 3 ? 24 : r * .9; dc.DrawRectangle(fill, pen, new(c.X - hw, c.Y - hh, hw * 2, hh * 2)); }
        if (place == 6) dc.DrawText(new("\uE8B0", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new("Segoe Fluent Icons, Segoe MDL2 Assets"), 15, (Brush)FindResource("Accent"), 1), new(w / 2 + 6, 24));
        dc.PushTransform(new TranslateTransform(Math.Floor(c.X) + .5, Math.Floor(c.Y) + .5));
        if (marks > 0) Reticle.Draw(dc, marks, shape < 0 ? 26 : r); else if (marks == 0) { var a = new Pen((Brush)FindResource("Accent"), 1.6); dc.DrawLine(a, new(-5, 0), new(5, 0)); dc.DrawLine(a, new(0, -5), new(0, 5)); }
    }
}

/// How loud a sound is over its length.
class Wave : FrameworkElement
{
    readonly double[] peaks; readonly int bars; public Wave(double[] p, int n) { (peaks, bars) = (p, n); FlowDirection = FlowDirection.LeftToRight; }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth / bars, h = ActualHeight; var b = (Brush)FindResource("Accent");
        for (int i = 0; i < bars; i++) { double v = Math.Max(1.5, peaks[(peaks.Length * i / bars)..(peaks.Length * (i + 1) / bars)].Max() * h); dc.DrawRectangle(b, null, new(i * w, (h - v) / 2, Math.Max(1, w * .6), v)); }
    }
}
