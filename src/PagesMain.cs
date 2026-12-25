using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Nishan.Ui;

namespace Nishan;

public partial class MainWindow
{
    // ---- home ----
    (string, string, UIElement) HomePage()
    {
        var hero = Stage(new BeforeAfter(300) { Source = () => (Scenes.Get(scene), C.ColorsOn ? E.ActiveColors : Looks.Neutral, 0) }, 300);
        var name = Big("", 24); var look = T("", 14, "Muted");
        live.Add(() => { hero.Cross = C.CrosshairOn ? C.Current : null; hero.Update(); name.Text = L(C.Current.Name); look.Text = C.ColorsOn ? L("الألوان: ") + L(C.LookName) : L("الألوان مقفولة"); });
        var bar = Bar(Col(name, look), SmallScenes(() => scene, n => scene = n));
        string[] picks = ["كلاسيك", "زائد بنقطة", "صغير نيون", "رفيع X", "نقطة 3", "نقطة مدورة 4", "دايرة 8", "أركان 9", "قناص 20", "قلب"];
        var quick = new Fit(74, [.. Library.All.Where(l => picks.Contains(l.Shape.Name)).DistinctBy(l => l.Shape.Name).Select(l => (UIElement)CrossTile(l.Shape)), .. C.Mine.Take(4).Select(CrossTile)]);
        var fav = C.Favourites.Count > 0 ? C.Favourites.Where(f => E.FindLook(f) != null) : ["Natural", "Ultra", "Enemy pop", "Clean HD", "Night hunter", "كاشف الضل"];

        var setups = Wrap([.. C.Setups.Select((s, i) => (UIElement)Card(Col(T(s.Name, 15, bold: true), T(s.Shape.Name + (s.ColorsOn ? L("، ") + s.LookName : L("، من غير ألوان")), 12, "Muted").M(0, 0, 0, 8),
            RowOf(Btn("شغّل", () => { Remember(); C.Current = s.Shape.Clone(); C.Colors = s.Colors.Clone(); C.ColorsOn = s.ColorsOn; C.LookName = s.LookName; E.Touch(); Again(); }, true), Btn("امسح", () => { if (Sure(Lf($"تمسح «{s.Name}»؟"))) { C.Setups.RemoveAt(i); E.Touch(); Again(); } }).M(6))), 12).M(0, 0, 8, 8)),
            C.Setups.Count < 9 ? Btn("احفظ الوضع الحالي", () => { if (Ask(this, "اسم الوضع", C.Game ?? L("وضعي")) is { } n) { C.Setups.Add(new() { Name = n, Shape = C.Current.Clone(), Colors = C.Colors.Clone(), ColorsOn = C.ColorsOn, LookName = C.LookName }); E.Touch(); Again(); } }, false, "\uE74E") : null]);

        return ("الرئيسية", "أي حاجة تدوس عليها بتظهر على شاشتك على طول.", Col(hero, bar, new Border { Padding = new(14, 0, 14, 5), Child = Strength() }.Res(Border.BackgroundProperty, "Panel"),
            Line("اللعبة", GamePicker(), "الألوان والزووم بيشتغلوا لما اللعبة دي تفتح.").M(0, 14, 0, 0),
            Head("كروس هير سريع", "كل الكروس هيرات", () => Go("cross")), quick, Head("ألوان سريعة", "كل المودات", () => Go("colors")), new Fit(150, [.. fav.Take(5).Select(f => (UIElement)LookTile(f, E.FindLook(f)!, true))]), Head("أوضاع كاملة"), setups));
    }

    // ---- colours ----
    string lookSearch = "";
    (string, string, UIElement) ColorsPage()
    {
        var hero = Stage(new BeforeAfter(350) { Source = () => (Scenes.Get(scene), C.Colors, 0) }, 350);
        live.Add(hero.Update);
        var problem = Live(T("", 13, "Accent"), t => { t.Text = Screen.Problem ?? ""; t.Visibility = Screen.Problem == null ? Visibility.Collapsed : Visibility.Visible; });
        var on = Near(Switch("شغّل الألوان", () => C.ColorsOn, v => { C.ColorsOn = v; DrawNav(); Commit(); })); live.Add(() => on.IsChecked = C.ColorsOn);      // the side bar has the same switch
        // the scenes and the switch lie on the picture itself, so the page below has more room
        var over = Col(SmallScenes(() => scene, n => scene = n).M(12, 0, 12, 6), new Border { Padding = new(14, 6, 14, 7), Background = new SolidColorBrush(Color.FromArgb(205, 8, 10, 12)), Child = Cols(8, (1, on), (0, Btn("انسخ كود", () => Copy(Codes.Write(C.Colors)))), (0, Btn("حط كود", PasteLook))) }); over.VerticalAlignment = VerticalAlignment.Bottom;
        pinned = Col(new Grid { Margin = new(0, 12, 0, 0), Children = { hero, over } }, problem, Blocks.Strip([("", "المودات"), ("", "تحكم كامل"), ("", "المنحنيات"), ("", "أزرار وخيارات")], Tab, i => Go("colors", i)).With(s => { s.HorizontalAlignment = HorizontalAlignment.Left; s.Margin = new(0, 10, 0, 2); }));
        UIElement tab = Tab switch { 1 => AdvancedColors(), 2 => CurvesTab(), 3 => ColorKeys(), _ => LooksTab() };
        return ("الألوان", "بتتغير على الشاشة كلها وقت اللعب، وبترجع لأصلها أول ما تخرج من اللعبة.",
            tab);
    }

    /// How strong the look is. It follows the look that is picked, and rests when there is nothing to make stronger.
    FrameworkElement Strength()
    {
        var e = Slide("قوة المود", 0, 100, 100, () => C.Colors.Strength, v => { C.Colors.Strength = v; Commit(); }, "%"); var s = ((StackPanel)e).Children.OfType<Slider>().First();
        live.Add(() => { s.Value = C.Colors.Strength; e.IsEnabled = C.ColorsOn && C.LookName != "Natural"; e.Opacity = e.IsEnabled ? 1 : .4; }); return e;
    }

    /// A slider moved: the look is the person's own from now on.
    void Edited() { C.LookName = "مخصص"; Commit(); }

    UIElement LooksTab()
    {
        var list = new StackPanel();
        void Fill()
        {
            list.Children.Clear();
            bool Hit(string n) => lookSearch == "" || L(n).Contains(lookSearch, StringComparison.OrdinalIgnoreCase);
            var mine = C.MyLooks.Where(l => Hit(l.Name)).ToList();
            if (mine.Count > 0) { list.Children.Add(Head("موداتي")); list.Children.Add(new Fit(150, [.. mine.Select(l => (UIElement)LookTile(l.Name, l.Colors, false))])); }
            foreach (var g in Looks.All.Where(l => Hit(l.Name)).GroupBy(l => l.Group)) { list.Children.Add(Head(g.Key)); list.Children.Add(new Fit(150, [.. g.Select(l => (UIElement)LookTile(l.Name, l.Colors, true))])); }
            if (list.Children.Count == 0) list.Children.Add(T("مفيش مود بالاسم ده. امسح البحث عشان تشوفهم كلهم.", 14, "Muted").M(0, 16));
        }
        var draw = Redraw(Fill); draw();
        var fav = Btn("ضيفه للمفضلة", () => { if (!C.Favourites.Remove(C.LookName)) C.Favourites.Add(C.LookName); Commit(); }, false, "\uE734");
        live.Add(() => { ((TextBlock)((StackPanel)fav.Content).Children[1]).Text = C.Favourites.Contains(C.LookName) ? L("شيله من المفضلة") : L("ضيفه للمفضلة"); fav.IsEnabled = E.FindLook(C.LookName) != null; });
        var del = Btn("امسح المود", () => { if (Sure(Lf($"تمسح «{C.LookName}»؟"))) { C.MyLooks.RemoveAll(l => l.Name == C.LookName); C.Favourites.Remove(C.LookName); C.LookName = "مخصص"; E.Touch(); Again(); } }); live.Add(() => del.Visibility = C.MyLooks.Any(l => l.Name == C.LookName) ? Visibility.Visible : Visibility.Collapsed);
        var name = Live(T("", 18, bold: true), t => t.Text = L(C.LookName));
        var search = Box(lookSearch, s => { lookSearch = s.Trim(); draw(); }, "دوّر على مود"); search.Width = 200;
        return Col(Card(Cols(24, (0, Col(T("المود الحالي", 12, "Muted"), name)), (1, Strength()),
                (0, RowOf(fav, Btn("احفظه عندي", SaveLook).M(6), del.M(6))))),
            new DockPanel { Margin = new(0, 12, 0, 0), LastChildFill = false, Children = { RowOf(T("بحث", 13, "Muted").M(0, 0, 8), search) } }, list);
    }

    void SaveLook()
    {
        if (Ask(this, "اسم المود", C.LookName is "مخصص" ? "مودي" : C.LookName + " 2") is not { } n) return;
        while (E.FindLook(n) != null) n += "+";
        C.MyLooks.Insert(0, new() { Name = n, Colors = C.Colors.Clone() }); C.LookName = n; E.Touch(); Again();
    }
    void PasteLook()
    {
        if (Ask(this, "حط كود الألوان (بيبدأ بـ NSC-)") is not { } t) return;
        if (Codes.Read<ColorSettings>(t) is { } s) { C.Colors = s; C.LookName = "مخصص"; C.ColorsOn = true; E.Touch(); Again(); } else Say("الكود ده مش كود ألوان من البرنامج. لازم يبدأ بـ NSC- ويتنسخ كامل.");
    }

    UIElement AdvancedColors()
    {
        FrameworkElement S(string l, double lo, double hi, double def, Func<ColorSettings, double> g, Action<ColorSettings, double> s, string u = "") => Slide(l, lo, hi, def, () => g(C.Colors), v => { s(C.Colors, v); Edited(); }, u);
        static FrameworkElement In(FrameworkElement e, params string[] colours) { ((StackPanel)e).Children.OfType<Slider>().First().Tinted(colours); return e; }
        return Col(
            Head("اللون"), Rows(3, In(S("التشبع", 0, 300, 100, c => c.Saturation, (c, v) => c.Saturation = v, "%"), "#808080", "#C04030", "#FF2A10"), In(S("الحيوية (بتحافظ على لون البشرة)", 0, 100, 0, c => c.Vibrance, (c, v) => c.Vibrance = v, "%"), "#6E7A80", "#2FB5C9", "#B14DFF"), In(S("التباين", 50, 160, 100, c => c.Contrast, (c, v) => c.Contrast = v, "%"), "#7A7A7A", "#5A5A5A", "#F5F5F5"),
                In(S("السطوع", -60, 60, 0, c => c.Brightness, (c, v) => c.Brightness = v), "#101010", "#F5F5F5"), In(S("الدفا", -100, 100, 0, c => c.Warmth, (c, v) => c.Warmth = v), "#3D8BFF", "#D0D0D0", "#FF9A2E"), In(S("أخضر / وردي", -100, 100, 0, c => c.Tint, (c, v) => c.Tint = v), "#33C25A", "#D0D0D0", "#FF5FB4"),
                In(S("لف الألوان", -180, 180, 0, c => c.Hue, (c, v) => c.Hue = v, "°"), "#00E5FF", "#3D5BFF", "#FF2EC8", "#FF2A2A", "#FFD400", "#2EE650", "#00E5FF")),
            Rows(3, In(S("أحمر", -50, 50, 0, c => c.Red, (c, v) => c.Red = v, "%"), "#203030", "#FF3B3B"), In(S("أخضر", -50, 50, 0, c => c.Green, (c, v) => c.Green = v, "%"), "#302030", "#3BE05A"), In(S("أزرق", -50, 50, 0, c => c.Blue, (c, v) => c.Blue = v, "%"), "#303020", "#3B82FF")),
            Head("الإضاءة"), Rows(3, In(S("المناطق الغامقة", 0, 100, 0, c => c.Shadows, (c, v) => c.Shadows = v), "#0A0A0A", "#8A8A8A"), In(S("المناطق الفاتحة", -100, 100, 0, c => c.Highlights, (c, v) => c.Highlights = v), "#6A6A6A", "#FFFFFF"), In(S("درجة الأسود", -50, 50, 0, c => c.Black, (c, v) => c.Black = v), "#000000", "#5A5A5A"),
                S("القوة (Punch)", 0, 100, 0, c => c.Punch, (c, v) => c.Punch = v), In(S("الجاما", 50, 200, 100, c => c.Gamma, (c, v) => c.Gamma = v, "%"), "#202020", "#E0E0E0")),
            Head("تمييز الألوان"), T("لو فيه ألوان بتلخبط بينها، اختار نوعك والبرنامج يباعد بينها.", 13, "Muted").M(0, 0, 0, 8),
            Tabs(["عادي", "ضعف الأحمر", "ضعف الأخضر", "ضعف الأزرق"], C.Colors.Vision, i => { C.Colors.Vision = i; Edited(); Again(); }),
            RowOf(Btn("رجّع كله للأصل", () => { C.Colors = new(); C.LookName = "Natural"; E.Touch(); Again(); }), Btn("احفظه مود", SaveLook, true).M(8)).M(0, 18));
    }

    int curve;
    UIElement CurvesTab()
    {
        var ed = new CurveEditor(() => C.Colors, Edited) { Channel = curve };
        return Col(new DockPanel { LastChildFill = false, Margin = new(0, 0, 0, 10), Children = { Tabs(["الكل", "أحمر", "أخضر", "أزرق"], curve, i => { curve = i; Again(); }), Btn("افرد المنحنى", () => { C.Colors.Curves[curve] = [0, .25, .5, .75, 1]; Edited(); Again(); }).M(12) } }, ed,
            T("على الشمال الغامق وعلى اليمين الفاتح. اسحب أي نقطة لفوق عشان تنوّر المنطقة دي، ولتحت عشان تغمّقها.", 13, "Muted").M(0, 8));
    }

    FrameworkElement Key(string id) => KeyBox(E, () => C.Keys[id], v => { C.Keys[id] = v; E.Touch(); });
    UIElement ColorKeys() => Col(
        Head("الأزرار"), Card(Col([.. Config.KeyList.Where(k => k.Id is "colors" or "next" or "compare").Select(k => (UIElement)Line(k.Title, Key(k.Id)))])),
        Head("تشتغل فين"), Card(Col(Line("اللعبة", GamePicker()), Switch("شغّلها على سطح المكتب كمان", () => C.Everywhere, v => { C.Everywhere = v; Commit(); }, "بتنطبق على الألوان والزووم وDark Boost. كويسة للتجربة."))),
        Head("ألوان لكل لعبة"), Card(Col(
            T(C.Game == null ? "اختار لعبة من فوق عشان تثبت لها ألوان لوحدها." : Lf($"الألوان الحالية ({C.LookName}) تتثبت على {C.Game}، وتشتغل لوحدها لما تفتحها."), 13, "Muted"),
            C.Game == null ? null : Btn(L("ثبّتها على ") + C.Game, () => { C.PerGame[C.Game!] = new() { Name = C.LookName, Colors = C.Colors.Clone() }; E.Touch(); Again(); }, true).M(0, 8),
            Col([.. C.PerGame.Select(p => (UIElement)Line(p.Key + ": " + L(p.Value.Name), Btn("شيلها", () => { C.PerGame.Remove(p.Key); E.Touch(); Again(); })))]))));

    // ---- crosshair ----
    bool second; string crossGroup = "الكل", crossSearch = "", ink = "#00FF00"; bool painting;
    readonly List<Crosshair> undo = [], redo = []; DateTime lastEdit;
    Crosshair Target => second ? C.Current.Second ??= new() { Name = "التاني" } : C.Current;

    void Remember()
    {
        redo.Clear(); lastEdit = DateTime.Now;
        undo.Add(C.Current.Clone()); if (undo.Count > 60) undo.RemoveAt(0);
    }
    /// One undo step per burst of slider moves.
    void Edit(Action change) { if (DateTime.Now - lastEdit > TimeSpan.FromMilliseconds(700)) Remember(); lastEdit = DateTime.Now; change(); Commit(); }
    void Step(List<Crosshair> from, List<Crosshair> to) { if (from.Count == 0) return; to.Add(C.Current.Clone()); C.Current = from[^1]; from.RemoveAt(from.Count - 1); if (C.Current.Second == null) second = false; E.Touch(); Again(); }

    (string, string, UIElement) CrossPage()
    {
        pinned = Pages(["المكتبة", "المحرر", "صور وكلام"], Tab, i => Go("cross", i)).M(0, 8, 0, 0);
        UIElement main = Tab switch { 1 => EditorTab(), 2 => PictureTab(), _ => LibraryTab() };
        return ("الكروس هير", "مكتبة جاهزة، أو اعمل واحد بإيدك.", Cols(20, (1, main), (0, new Border { Width = 340, Child = CrossPanel(), VerticalAlignment = VerticalAlignment.Top })));
    }

    UIElement LibraryTab()
    {
        var list = new StackPanel();
        void Fill()
        {
            list.Children.Clear();
            bool Hit(Crosshair s) => crossSearch == "" || L(s.Name).Contains(crossSearch, StringComparison.OrdinalIgnoreCase);
            var mine = C.Mine.Where(Hit).ToList();
            if (mine.Count > 0 && crossGroup is "الكل" or "بتوعي") { list.Children.Add(Head("بتوعي")); list.Children.Add(new Fit(74, [.. mine.Select(CrossTile)])); }
            foreach (var g in Library.All.Where(l => (crossGroup == "الكل" || l.Group == crossGroup) && Hit(l.Shape)).GroupBy(l => l.Group)) { list.Children.Add(Head(g.Key)); list.Children.Add(new Fit(74, [.. g.Select(l => (UIElement)CrossTile(l.Shape))])); }
            if (list.Children.Count == 0 || crossGroup == "بتوعي" && mine.Count == 0) list.Children.Add(T(crossGroup == "بتوعي" ? "لسه ما حفظتش حاجة. ظبّط كروس هير ودوس احفظ." : "مفيش كروس هير بالاسم ده.", 14, "Muted").M(0, 16));
        }
        var draw = Redraw(Fill); draw();
        var search = Box(crossSearch, s => { crossSearch = s.Trim(); draw(); }, "دوّر على كروس هير"); search.Width = 200; search.HorizontalAlignment = HorizontalAlignment.Left;
        return Col(RowOf(T("بحث", 13, "Muted").M(0, 0, 8), search), Wrap([.. new[] { "الكل", "بتوعي" }.Concat(Library.Groups).Select(g => { var b = Btn(g, () => { crossGroup = g; Again(); }); b.Padding = new(10, 3, 10, 3); if (g == crossGroup) b.Res(Control.BorderBrushProperty, "Accent"); return (UIElement)b.M(0, 0, 6, 6); })]).M(0, 10), list);
    }

    UIElement EditorTab()
    {
        var board = new Board(() => Target, () => { if (DateTime.Now - lastEdit > TimeSpan.FromMilliseconds(700)) Remember(); lastEdit = DateTime.Now; Commit(); }) { Ink = () => ink, Paint = painting };
        live.Add(() => board.Update(C.Current));
        var starts = Wrap([.. new (string, Action<Crosshair>)[] {
            ("كروس", s => s.Arms = !s.Arms), ("حرف T", s => s.NoTop = !s.NoTop), ("خط تاني", s => s.Outer = !s.Outer), ("نقطة", s => s.Dot = !s.Dot), ("نقطة مدورة", s => { s.DotRound = !s.DotRound; s.Dot = true; }), ("دايرة", s => s.Circle = !s.Circle),
            ("مربع", s => s.Square = !s.Square), ("معين", s => s.Diamond = !s.Diamond), ("أركان", s => s.Corners = !s.Corners), ("سهم", s => s.Chevron = !s.Chevron) }.Select(x =>
            {
                Func<bool> on = () => { var s = Target; return x.Item1 switch { "كروس" => s.Arms, "حرف T" => s.NoTop, "خط تاني" => s.Outer, "نقطة" => s.Dot, "نقطة مدورة" => s.DotRound, "دايرة" => s.Circle, "مربع" => s.Square, "معين" => s.Diamond, "أركان" => s.Corners, _ => s.Chevron }; };
                var b = Btn(x.Item1, () => { Remember(); x.Item2(Target); E.Touch(); Again(); }); live.Add(() => { b.Res(Control.BorderBrushProperty, on() ? "Accent" : "Line"); b.Res(Control.BackgroundProperty, on() ? "AccentSoft" : "Raised"); });
                return (UIElement)b.M(0, 0, 6, 6);
            })]);
        return Col(
            Tabs(["الأساسي", "كروس هير تاني فوقه"], second ? 1 : 0, i => { second = i == 1; E.Touch(); Again(); }),
            second ? Btn("شيل التاني", () => { Remember(); second = false; C.Current.Second = null; E.Touch(); Again(); }).M(0, 8) : null,
            T("الأشكال", 13, "Muted").M(0, 12, 0, 6), starts, board.M(0, 6),
            new DockPanel { Margin = new(0, 10, 0, 0), LastChildFill = false, Children = {
                Switch("ارسم بيكسل بيكسل", () => painting, v => { painting = v; Again(); }, "شمال يرسم، يمين يمسح"),
                painting ? RowOf(Btn("لون القلم", () => { if (PickColor(ink) is { } c) { ink = c; Again(); } }).M(16), Btn("امسح الرسمة", () => { Remember(); Target.Pixels.Clear(); Commit(); }).M(6)) : new Border() } });
    }

    UIElement PictureTab()
    {
        var s = Target;
        return Col(Head("صورة أو GIF"), Card(Col(
                T("الصورة بتتحط في نص الشاشة. الخلفية الشفافة (PNG) أحلى. الصور بتفضل على جهازك ومش بتدخل في الكود.", 13, "Muted"),
                RowOf(Btn("اختار صورة", () => { if (OpenFile() is not { } f) return; if (Pictures.Import(f) is { } n) { Remember(); s.Image = n; E.Touch(); Again(); } else Say("الملف ده مش صورة أقدر أفتحها. جرب PNG أو JPG أو GIF."); }, true), s.Image != null ? Btn("شيل الصورة", () => { Remember(); s.Image = null; E.Touch(); Again(); }).M(8) : null).M(0, 10),
                s.Image != null ? Slide("حجم الصورة", 8, 256, 48, () => s.ImageSize, v => Edit(() => s.ImageSize = v), " px") : null,
                s.Image != null ? Switch("خلي الصورة لوحدها", () => !s.Arms, v => { Edit(() => s.Arms = !v); }) : null)),
            Head("كلام"), Card(Col(T("اسمك أو أي كلمة جنب الكروس هير.", 13, "Muted").M(0, 0, 0, 8), Box(s.Text ?? "", v => Edit(() => s.Text = string.IsNullOrWhiteSpace(v) ? null : v.Length > 40 ? v[..40] : v), L("الكلام")),
                Rows(2, Slide("حجم الكلام", 6, 60, 12, () => s.TextSize, v => Edit(() => s.TextSize = v)), Slide("بعده عن النص", -150, 150, 22, () => s.TextOffset, v => Edit(() => s.TextOffset = v), " px")).M2())));
    }

    static readonly string[] Swatches = ["#00FF00", "#00FFFF", "#FFFF00", "#FF3B3B", "#FF00FF", "#FF9100", "#FFFFFF", "#101010", "#7CFF00", "#ADFF2F", "#FFD400", "#00BFFF", "#1E6BFF", "#A259FF", "#FF69B4", "#FF7F50"];
    static string? PickColor(string now)
    {
        using var d = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.ColorTranslator.FromHtml(now) };
        return d.ShowDialog() == System.Windows.Forms.DialogResult.OK ? $"#{d.Color.R:X2}{d.Color.G:X2}{d.Color.B:X2}" : null;
    }

    /// A button that is only an icon still says its name.
    static Button Small(string glyph, string name, Action go) => Btn("", go, false, glyph).With(b => { b.Padding = new(9, 5, 9, 5); b.ToolTip = L(name); System.Windows.Automation.AutomationProperties.SetName(b, L(name)); });
    int backdrop;
    UIElement CrossPanel()
    {
        FrameworkElement S(string l, double lo, double hi, double def, Func<Crosshair, double> g, Action<Crosshair, double> set, string u = "") => Slide(l, lo, hi, def, () => g(Target), v => Edit(() => set(Target, v)), u);
        var view = new CrosshairView { Zoom = 2 }; var stage = new Grid { Height = 170, ClipToBounds = true, FlowDirection = FlowDirection.LeftToRight, Children = { view } };
        stage.Background = Backs()[backdrop];
        var name = T("", 18, bold: true); live.Add(() => { view.Shape = C.Current; name.Text = L(C.Current.Name); });

        var colors = Wrap([.. Swatches.Select(h => { var b = Btn("", () => Edit(() => { Target.Color = h; ink = h; })); b.Width = b.Height = 28; b.Padding = new(0); b.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(h)); b.BorderThickness = new(2); System.Windows.Automation.AutomationProperties.SetName(b, L(h)); live.Add(() => b.Res(Control.BorderBrushProperty, Target.Color == h ? "Text" : "Panel")); return (UIElement)b.M(0, 0, 6, 6); }),
            Btn("لون تاني", () => { if (PickColor(Target.Color) is { } c) Edit(() => { Target.Color = c; ink = c; }); })]);

        var s = Target; var rows = new List<UIElement> { S("الحجم", 50, 400, 100, x => x.Size, (x, v) => x.Size = v, "%"), Slide("الوضوح", 5, 100, 100, () => C.Current.Opacity, v => Edit(() => C.Current.Opacity = v), "%") };
        if (s.Arms) rows.AddRange([S("طول بالعرض", 0, 60, 6, x => x.LenH, (x, v) => x.LenH = v), S("طول بالطول", 0, 60, 6, x => x.LenV, (x, v) => x.LenV = v), S("الفراغ", 0, 60, 3, x => x.Gap, (x, v) => x.Gap = v)]);
        if (s.Arms || s.Chevron) rows.Add(S("التخانة", 1, 20, 2, x => x.Thick, (x, v) => x.Thick = v));
        if (s.Arms && s.Outer) rows.AddRange([S("طول الخط التاني", 0, 40, 3, x => x.OuterLen, (x, v) => x.OuterLen = v), S("بعد الخط التاني", 0, 80, 12, x => x.OuterGap, (x, v) => x.OuterGap = v)]);
        if (s.Dot) rows.Add(S("حجم النقطة", 1, 30, 2, x => x.DotSize, (x, v) => x.DotSize = v));
        if (s.Circle) rows.AddRange([S("نص قطر الدايرة", 2, 80, 10, x => x.CircleR, (x, v) => x.CircleR = v), S("تخانة الدايرة", 1, 12, 1, x => x.CircleThick, (x, v) => x.CircleThick = v), S("تقطيع الدايرة", 0, 12, 0, x => x.CircleParts, (x, v) => x.CircleParts = (int)v)]);
        if (s.Square || s.Diamond || s.Corners) rows.AddRange([S("حجم الإطار", 2, 80, 10, x => x.FrameSize, (x, v) => x.FrameSize = v), S("تخانة الإطار", 1, 12, 1, x => x.FrameThick, (x, v) => x.FrameThick = v)]);
        if (s.Chevron) rows.Add(S("حجم السهم", 2, 60, 7, x => x.ChevronSize, (x, v) => x.ChevronSize = v));
        rows.AddRange([S("الإطار الأسود", 0, 4, 1, x => x.Outline, (x, v) => x.Outline = v), S("اللف", -180, 180, 0, x => x.Rotation, (x, v) => x.Rotation = v, "°"), S("النيون", 0, 100, 0, x => x.Neon, (x, v) => x.Neon = v, "%"), S("انتشار النيون", 1, 20, 6, x => x.NeonSpread, (x, v) => x.NeonSpread = v)]);

        var own = E.ActiveGame ?? C.Game;      // changes here would seem to do nothing in a game that has its own
        return Card(Col(own != null && C.CrossFor.ContainsKey(own) ? Col(Point(Lf($"{TitleOf(own)} ليها كروس هير لوحدها، فاللي هتغيّره هنا مش هيبان فيها."), "\uE7BA", "Accent"), Btn("افتح كروس هير لكل لعبة", () => Go("game", 8)).M(0, 0, 0, 10)) : null,
            stage, new DockPanel { Margin = new(0, 8, 0, 8), Children = { RowOf(Small("\uE7A7", "ارجع خطوة", () => Step(undo, redo)), Small("\uE7A6", "قدّم خطوة", () => Step(redo, undo)).M(4)).With(r => DockPanel.SetDock(r, Dock.Right)), name } },
            Tabs(["المشهد", "ليل", "رمادي", "نهار"], backdrop, i => { backdrop = i; Again(); }),
            RowOf(Btn("انسخ كود", () => { if (C.Current.Image != null) Say("الصورة مش هتدخل في الكود، باقي الشكل بس."); Copy(Codes.Write(C.Current)); }), Btn("حط كود", PasteCross).M(6)).M(0, 10, 0, 12),
            second ? T("بتعدل الكروس هير التاني", 13, "Accent").M(0, 0, 0, 6) : null, colors, Rows(2, [.. rows]).M2(),
            Head("المكان على الشاشة"), Rows(2, Slide("يمين وشمال", -200, 200, 0, () => C.OffsetX, v => { C.OffsetX = (int)v; Commit(); }, " px"), Slide("فوق وتحت", -200, 200, 0, () => C.OffsetY, v => { C.OffsetY = (int)v; Commit(); }, " px")),
            Switch("اظهره جوه اللعبة بس", () => C.CrosshairOnlyInGame, v => { C.CrosshairOnlyInGame = v; Commit(); }),
            RowOf(Btn("احفظه عندي", () => { if (Ask(this, "اسم الكروس هير", C.Current.Name) is { } n) { var c = C.Current.Clone(); c.Name = n; c.Normalize(); C.Mine.Insert(0, c); C.Current = c.Clone(); E.Touch(); Again(); } }, true),
                C.Mine.Any(m => m.Name == C.Current.Name) ? Btn("امسحه من عندي", () => { if (Sure(Lf($"تمسح «{C.Current.Name}»؟"))) { C.Mine.RemoveAll(m => m.Name == C.Current.Name); E.Touch(); Again(); } }).M(6) : null).M(0, 12)));
    }

    void PasteCross()
    {
        if (Ask(this, "حط كود الكروس هير (بيبدأ بـ NSH-)") is not { } t) return;
        if (Codes.Read<Crosshair>(t) is { } s) { Remember(); second = false; C.Current = s; E.Touch(); Again(); } else Say("الكود ده مش كود كروس هير من البرنامج. لازم يبدأ بـ NSH- ويتنسخ كامل.");
    }
}

static class PageExtras { public static UIElement M2(this UIElement e) { ((FrameworkElement)e).Margin = new(-12, 8, -12, 0); return e; } }
