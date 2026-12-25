using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using static Nishan.Blocks;
using static Nishan.Ui;

namespace Nishan;

/// One line of the boost, wherever it lives: Windows, the NVIDIA driver, or this app itself. Go gets true to undo and returns null or what went wrong.
/// Skip says why it is not for this PC. Manual means only the person can change it, in Windows.
public record Boost(string Title, string Why, string Group, Func<bool> IsDone, Func<bool> Undoable, Func<bool, string?>? Go = null, Tweak? Tweak = null, string Off = "شغال", string On = "مقفول", bool Choice = false, bool Restart = false, string? Skip = null, bool Manual = false);

public partial class MainWindow
{
    // Tab numbers: 0 boost, 1 my game, 2 Potato, 3 my PC, 4 counter and limit, 5 FPS test, 6 resolution, 7 every setting, 8 cleaning, 9 startup, 10 session
    static readonly (string Icon, string Name)[] FpsNames = [("\uE945", "Boost"), ("", "Potato"), ("", "جهازي"), ("", "العداد والحد"), ("", "اختبار الفريمات"), ("", "الدقة"), ("", "متقدم")];
    static readonly int[] FpsFirst = [0, 2, 3, 4, 5, 6, 7];
    static readonly IFormatProvider Dot = CultureInfo.InvariantCulture;

    (string, string, UIElement) FpsPage()
    {
        pinned = Strip([("", "تسريع الفريمات"), ("", "الجلسة")], Tab == 10 ? 1 : 0, i => Go("fps", i == 0 ? 0 : 10)).With(s => { s.HorizontalAlignment = HorizontalAlignment.Left; s.Margin = new(0, 8, 0, 0); });
        if (Tab == 10) return ("الفريمات", "", SessionTab());
        var items = Boosts();
        var strip = Strip(FpsNames, Tab < 2 ? 0 : Tab < 7 ? Tab - 1 : 6, i => Go("fps", FpsFirst[i]));
        ((StackPanel)((Button)((WrapPanel)strip.Child).Children[0]).Content).Children[0].SetValue(MarginProperty, new Thickness(0, 0, 6, 0));
        ((Button)((WrapPanel)strip.Child).Children[1]).With(b => { var word = (UIElement)b.Content; b.Content = null; b.Content = RowOf(new Spud(1, Tab == 2 ? "Accent" : "Muted", 14).M(0, 0, 6), word); });
        var sub = Tab < 2 ? Strip([("\uE770", "النظام"), ("\uE7FC", "لعبتي")], Tab, i => Go("fps", i), true) : Tab >= 7 ? Strip([("", "الإعدادات"), ("", "التنضيف"), ("", "برامج البداية")], Tab - 7, i => Go("fps", 7 + i)) : null;
        UIElement tab = Tab switch { 1 => MyGameTab(), 2 => PotatoTab(), 3 => PcTab(), 4 => CounterTab(), 5 => TestTab(items), 6 => ResolutionTab(), 7 => AdvancedTab(items), 8 => CleanTab(), 9 => StartupTab(), _ => BoostTab(items) };
        return ("الفريمات", "", Col(strip, sub?.M(0, 10, 0, 0), GameBar(items).M(0, 12, 0, 14), tab));
    }

    // ---- shared by the tabs ----
    static TextBlock Mid(TextBlock t) { t.HorizontalAlignment = HorizontalAlignment.Center; t.TextAlignment = TextAlignment.Center; return t; }
    static void Open(string what) { try { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true })?.Dispose(); } catch (System.ComponentModel.Win32Exception) { } }
    static Border Small(Installed? g) => new() { Width = 64, Height = 36, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center, Child = Picture(g, 64, 36) };
    static Button Do1(string s, Action go, bool primary = false) => Btn(s, go, primary).With(b => { b.MinWidth = 104; b.Height = 34; b.HorizontalContentAlignment = HorizontalAlignment.Center; });
    static StackPanel Below(string caps, UIElement box, UIElement? right = null) => Col(new DockPanel { LastChildFill = false, Margin = new(0, 18, 0, 8), Children = { right == null ? new Border().With(b => DockPanel.SetDock(b, Dock.Right)) : right.With(b => DockPanel.SetDock(b, Dock.Right)), Caps(caps) } }, box);
    /// Text to press, without a frame.
    static Button Link(string s, Action go) => Btn(s, go).With(b => { b.Background = b.BorderBrush = Brushes.Transparent; b.Padding = new(6, 1, 6, 2); b.Res(ForegroundProperty, "Muted"); });

    static (DEVMODE Now, DEVMODE Best) Speed() { var now = Display.Usual(); var best = Display.Modes().FirstOrDefault(m => m.Width == now.Width && m.Height == now.Height); return (now, best.Frequency > now.Frequency ? best : now); }

    List<Boost> Boosts()
    {
        string Group(Tweak t) => t.Choice || t.Id == "mouse" ? "على ذوقك" : t.Group;
        var l = Tweaks.Fps(C).Select(t => new Boost(t.Title, t.Why, Group(t), () => t.Done, () => Tweaks.CanUndo(t), null, t, t.Off, t.On, t.Choice || t.Id == "mouse", t.Restart)).ToList();
        var (now, best) = Speed();
        l.Add(new("سرعة الشاشة", "الشاشة تشتغل على أعلى سرعة ليها. بتتغير من إعدادات العرض في ويندوز.", "كارت الشاشة والشاشة", () => best.Frequency <= now.Frequency + 1, () => false, back => { if (!back) Open("ms-settings:display-advanced"); return null; }, Off: Fix($"{now.Frequency} Hz"), On: Fix($"{best.Frequency} Hz"), Manual: true));
        if (C.GamePath is { } exe && Nv.Available)
            l.Add(new("تعريف NVIDIA على أقصى أداء", "الكارت مايبطأش وإنت في اللعبة دي بس.", "كارت الشاشة والشاشة", () => Nv.Has(Nv.Read(exe), Nv.MaxSpeed), () => Nv.Mine(exe, [.. Nv.MaxSpeed.Keys]), back => back ? Nv.Undo(exe, [.. Nv.MaxSpeed.Keys]) : Nv.Set(exe, Nv.MaxSpeed), Off: "عادي", On: "أقصى أداء"));
        l.Add(new("هدّي البرامج التانية وأنا بلعب", "المتصفحات وبرامج المزامنة تاخد أولوية أقل، وترجع بعد اللعبة.", "المعالج والطاقة", () => C.CalmApps, () => C.CalmApps, back => { C.CalmApps = !back; E.Touch(); return null; }, Off: "عادية", On: "هادية"));
        l.Add(new("خطة الأداء العالي", "المعالج مايبطأش عشان يوفر كهربا.", "المعالج والطاقة", () => Tweaks.PowerDone, () => Tweaks.PowerCanUndo, Tweaks.Power, Off: "عادية", On: "أداء عالي", Skip: Pc.Laptop ? "للأجهزة المكتبية بس" : null));
        return l;
    }
    static readonly (string Icon, string Name)[] LeftGroups = [("\uE7FC", "لعبتك"), ("\uE945", "المعالج والطاقة"), ("\uE765", "الماوس والكيبورد"), ("\uE8D7", "على ذوقك")], RightGroups = [("\uE7F4", "كارت الشاشة والشاشة"), ("\uE782", "ويندوز")];
    static IEnumerable<Boost> Counted(List<Boost> items) => items.Where(b => !b.Choice && b.Skip == null);

    /// Applies or takes back a group. Windows' own settings go together, so there is one permission prompt and not ten.
    bool Do(IReadOnlyList<Boost> list, bool undo)
    {
        var said = new List<string>(); var tweaks = list.Select(b => b.Tweak).OfType<Tweak>().ToList();
        if (tweaks.Count > 0 && Tweaks.Run(tweaks, undo) is { } r) said.Add(r);
        foreach (var b in list) if (b.Go?.Invoke(undo) is { } s) said.Add(s);
        Again();
        if (said.Count > 0) Say(string.Join("\n\n", said)); else if (list.Any(b => b.Restart)) Say("تمام. فيه حاجات هتبان بعد ما تعمل ريستارت للجهاز.");
        return said.Count == 0;
    }

    Border GameBar(List<Boost> items)
    {
        int on = items.Count(b => b.Undoable());
        var undo = Btn("رجّع كل حاجة", () => { if (!Sure("هرجّع كل حاجة البرنامج غيّرها في صفحة الفريمات لأصلها، في كل الألعاب. تمام؟")) return; var r = UndoEverything(); Again(); if (r != null) Say(r); else Toast("كله رجع زي الأول."); }, false, "\uE7A7");
        undo.IsEnabled = Tweaks.AnyLeft || Nv.Count > 0 || GameFile.CanUndo || C.CalmApps || C.GameRes != null;
        var pick = GamePicker(); pick.Background = pick.BorderBrush = Brushes.Transparent; pick.FontWeight = FontWeights.SemiBold; pick.Padding = new(6, 6, 6, 6);
        return Box(Cols(12, (0, Small(Games.Of(C.GamePath))), (0, pick), (1, T(on > 0 ? Lf($"تغييرات شغالة دلوقتي: {on}. القيم القديمة محفوظة.") : "مفيش حاجة شغالة لسه: جهازك زي ما هو.", 13, "Muted")), (0, undo)), 8);
    }
    string? UndoEverything()
    {
        var said = new[] { Tweaks.UndoAll(), Nv.Count > 0 ? Nv.UndoAll() : null, GameFile.Undo() }.OfType<string>().ToList(); C.CalmApps = false; C.GameRes = null; E.Touch();
        return said.Count == 0 ? null : string.Join("\n\n", said);
    }
    static UIElement PickGame() => Box(Item(Square("\uE7FC"), "اختار لعبتك من فوق الأول", "الإعدادات دي بتتحط للعبة واحدة بس."));

    // ---- 0: the boost ----
    static readonly (string Process, string Name)[] Eaters = [("RTSS", "RivaTuner"), ("MSIAfterburner", "MSI Afterburner"), ("obs64", "OBS"), ("wallpaper64", "Wallpaper Engine"), ("wallpaper32", "Wallpaper Engine"), ("Medal", "Medal"), ("Overwolf", "Overwolf"), ("Lively", "Lively")];
    static string? Eating() { var open = Process.GetProcesses().Select(p => p.ProcessName).ToHashSet(StringComparer.OrdinalIgnoreCase); var l = Eaters.Where(e => open.Contains(e.Process)).Select(e => e.Name).Distinct().ToList(); return l.Count == 0 ? null : string.Join(L("، "), l); }
    static Border Warn(string s) => new Border { BorderThickness = new(1), Padding = new(12, 6, 12, 7), Margin = new(0, 8, 0, 0), Child = Cols(12, (0, T("!", 14, "Accent", true)), (1, T(s, 13))) }.Res(Border.BorderBrushProperty, "Accent").Res(Border.BackgroundProperty, "Side");

    UIElement BoostTab(List<Boost> items)
    {
        var all = Counted(items).ToList(); int done = all.Count(b => b.IsDone()); var left = all.Where(b => !b.IsDone() && !b.Manual).ToList(); var ours = all.Where(b => b.Undoable()).ToList(); double part = all.Count == 0 ? 0 : (double)done / all.Count;
        var press = left.Count > 0
            ? Wide("شغّل التسريع", () => { if (Sure(Lf($"هغيّر {left.Count} إعدادات. القيم القديمة هتتحفظ وتقدر ترجعها. ويندوز ممكن يطلب إذنك مرة. تمام؟"))) Do(left, false); }, "\uE945")
            : Wide("اقفل التسريع", () => { if (Sure("هرجّع إعدادات التسريع لأصلها. تمام؟")) Do(ours, true); }, "\uE7E8").With(b => b.IsEnabled = ours.Count > 0);
        var gauge = Col(new Grid { Children = { new Ring(part), Center(Col(Mid(Num($"{part * 100:0}%", 26)), Mid(T(Lf($"{done} من {all.Count} إعدادات"), 12, "Muted")))) } }, Mid(Caps("التحسين", 12)).M(0, 8, 0, 0));
        Border? latency = null;
        if (C.GamePath is { } exe && Nv.Available)
        {
            var want = new Dictionary<uint, uint> { [Nv.Ahead] = 1 }; bool on = Nv.Has(Nv.Read(exe), want), mine = Nv.Mine(exe, Nv.Ahead);
            latency = new Border { BorderThickness = new(1), Padding = new(14, 10, 14, 10), Margin = new(0, 12, 0, 0), Child = Item(Icon("\uE962", 19).Res(TextBlock.ForegroundProperty, "Accent"), "تأخير أقل", on && !mine ? "شغال من الأول في إعدادات NVIDIA عندك." : "المعالج بيجهّز صورة واحدة بس قدام، في اللعبة دي بس.", Toggle(() => on, v => Report(v ? Nv.Set(exe, want) : Nv.Undo(exe, Nv.Ahead)), "تأخير أقل").With(c => c.IsEnabled = !on || mine), "Accent") }.Res(Border.BorderBrushProperty, "Accent").Res(Border.BackgroundProperty, "AccentSoft");
        }
        var hero = Box(Col(Cols(26, (1, Col(Near(Chip("تسريع الفريمات")), Big("فريمات أكتر بضغطة واحدة", 23).M(0, 8), T("إعدادات في ويندوز وكارت الشاشة ولعبتك قليل اللي بيغيّرها. القديم بيتكتب الأول، وضغطة ترجّع كله.", 13, "Muted").M(0, 4, 0, 12), press, latency)), (0, gauge)),
            Pc.Laptop ? Warn("لاب توب؟ وصّله بالكهربا وشغّل وضع الأداء من برنامج الجهاز. الوضع الهادي بياخد جزء كبير من الفريمات.") : null, Eating() is { } b1 ? Warn(L("شغالين في الخلفية: ") + b1 + L(". بياخدوا من الفريمات، اقفل اللي مش محتاجه.")) : null), 18);
        Border Table((string Icon, string Name) g)
        {
            Grid Line4(UIElement a, UIElement b, UIElement c, UIElement d) { var x = new Grid(); foreach (var w in new[] { new GridLength(1.7, GridUnitType.Star), new(1, GridUnitType.Star), new(1.1, GridUnitType.Star), new(24) }) x.ColumnDefinitions.Add(new() { Width = w }); ((FrameworkElement)a).Margin = new(0, 0, 10, 0); int i = 0; foreach (var e in new[] { a, b, c, d }) { Grid.SetColumn(e, i++); x.Children.Add(e); } return x; }
            var rows = Counted(items).Concat(items.Where(b => b.Skip != null)).Where(b => b.Group == g.Name).ToList();
            return Box(Col([Line4(Cols(8, (0, Icon(g.Icon, 14).Res(TextBlock.ForegroundProperty, "Muted")), (1, Caps(g.Name, 12).With(t => t.Res(TextBlock.ForegroundProperty, "Text")))), T("دلوقتي", 11, "Muted"), T("مع التسريع", 11, "Muted"), new Border()).M(4, 0, 4, 6),
                .. rows.Select(b => { bool ok = b.IsDone(); return (UIElement)new Border { Padding = new(4, 6, 4, 6), Child = b.Skip != null ? Line4(T(b.Title, 13, "Muted"), T(b.Skip, 12, "Muted").With(t => Grid.SetColumnSpan(t, 2)), new Border(), Mark(null)) : Line4(T(b.Title, 13), T(ok ? b.On : b.Off, 13, ok ? "Text" : "Muted"), T(b.On, 13, "Accent", true), Mark(ok)) }.Res(Border.BackgroundProperty, "Side").M(0, 0, 0, 2); })]), 10).M(0, 0, 0, 12);
        }
        bool Any((string Icon, string Name) g) => items.Any(b => b.Group == g.Name && !b.Choice); var card = Nv.About()?.Name;
        return Col(hero, Two([.. LeftGroups.Where(Any).Select(Table)], [.. RightGroups.Where(Any).Select(Table)]).M(0, 12, 0, 0),
            card == null ? null : RowOf(new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = Brushes.LimeGreen, VerticalAlignment = VerticalAlignment.Center }, T(L("كارت الشاشة: ") + "NVIDIA " + card, 13, "Muted").M(10)).M(4, 0, 0, 12),
            Box(Lines(
                Item(Small(Games.Of(C.GamePath)), "إعدادات لعبتك بضغطة", "بيكتب في ملف إعدادات اللعبة نفسها، بقيم من قوايمها.", Do1("افتح", () => Go("fps", 1))),
                Item(Square("\uE9E9"), "كل إعداد لوحده", "شوف كل واحد بيعمل إيه، وشغّله أو اقفله.", Do1("افتح", () => Go("fps", 7))),
                Item(Square("\uE7E8"), "اقفل البرامج التقيلة وأنا بلعب", "بتفتح تاني لما تقفل اللعبة.", Do1("اختار", () => Go("fps", 3))),
                Item(Square("\uE946"), "بيفرق معاك قد إيه؟", "أكتر فرق بيبقى في اللاب توب والأجهزة اللي راماتها قليلة. قيس بنفسك بدل ما تخمّن.", Do1("اختبر", () => Go("fps", 5))),
                Point("قبل ما تمسح البرنامج دوس «رجّع كل حاجة» فوق، وإلا الإعدادات هتفضل على جهازك."))));
    }
    bool Report(string? problem) { Again(); if (problem != null) Say(problem); else Toast("اتحفظ. هيبان لما تفتح اللعبة من الأول."); return problem == null; }

    // ---- 1: the game's own settings ----
    bool showMost;
    UIElement MyGameTab()
    {
        if (!GameFile.Fits(C)) return Col(Box(Item(Small(Games.Of(C.GamePath)), "الإعدادات بضغطة شغالة مع ROB RUN بس", "في أي لعبة تانية ابدأ بالظلال، وبعدها الانعكاسات ودقة الرسم: دول أكتر حاجات بتاخد فريمات.")));
        var text = GameFile.Read(); string Of((string Key, string Title, string Clear, string? Most, bool Big) l, bool most) => most ? l.Most ?? l.Clear : l.Clear;
        bool Is(bool most) => text != "" && GameFile.List.All(l => GameFile.Value(text, l.Key) is not { } v || GameFile.Same(v, Of(l, most)));
        void Put(Func<string?> go) { var r = go(); Again(); if (r != null) Say(r); else Toast("اتكتب في إعدادات اللعبة."); }
        static string Word(string v) => v.Trim('"') switch { "false" or "disabled" => L("مقفول"), "true" => L("شغال"), "low" => L("قليل"), "medium" => L("متوسط"), "high" => L("عالي"), "custom" => L("مخصص"), var x => double.TryParse(x, CultureInfo.InvariantCulture, out var d) ? d.ToString("0.##", CultureInfo.InvariantCulture) : x };
        Button Apply(bool most) => Is(most) ? Do1("شغال", () => { }).With(b => b.IsEnabled = false) : Do1("طبّق", () => Put(() => GameFile.Apply(most)));
        FrameworkElement Change((string Key, string Title, string Clear, string? Most, bool Big) l)
        {
            var now = GameFile.Value(text, l.Key); bool same = now != null && GameFile.Same(now, Of(l, showMost));
            return new Border { Padding = new(12, 7, 10, 8), Child = Cols(8, (1, RowOf(l.Big ? Icon("\uE945", 11).M(0, 0, 6) : null, T(l.Title, 13))), (0, Chip(same || now == null ? "✓ " + Word(Of(l, showMost)) : Fix(Word(now) + " → " + Word(Of(l, showMost))), !same))) }.Res(Border.BackgroundProperty, "Panel");
        }
        return Col(Caps("إعدادات ROB RUN بضغطة").M(0, 0, 0, 8), Box(Lines(
                Item(Small(Games.Of(C.GamePath)), "ROB RUN بضغطة واحدة", "بيكتب في ملف إعدادات اللعبة وهي مقفولة، بقيم من قوايمها. مع أي كارت شاشة."),
                Item(Square("\uE945"), "أكتر فريمات", "هدف واحد: أعلى فريمات ممكنة. شكل اللعبة هيقل.", Apply(true)),
                Item(Square("\uE9E9"), "تنافسي", "فريمات كتير، ولسه شايف الخصم بوضوح.", Apply(false)),
                GameFile.CanUndo ? Item(Square("\uE7A7"), "إعداداتي القديمة", "محفوظة من قبل أول تغيير.", Do1("رجّعها", () => Put(GameFile.Undo))) : null,
                Col(Point("القيم كلها من قوايم اللعبة، بس صنّاعها ما قالوش رأيهم في كده. استخدمها على مسؤوليتك.", "\uE946", "Accent"), Games.StorePage(C.GamePath) is { } page ? Cols(8, (1, Point("عايز تتأكد من قوانين اللعبة؟", "\uE8A5")), (0, Link("صفحة اللعبة", () => Open(page)))).M(0, 6) : null))),
            Below(showMost ? "اللي بيتغير مع أكتر فريمات" : "اللي بيتغير مع تنافسي", Even(2, GameFile.List.Select(Change), 8), Link(showMost ? "شوف تنافسي" : "شوف أكتر فريمات", () => { showMost = !showMost; Again(); })), Point("العلامة ⚡ للحاجات اللي بتفرق أكتر.").M(0, 4));
    }

    // ---- 2: Potato ----
    int potato = 1;
    UIElement PotatoTab()
    {
        if (C.GamePath is not { } exe) return PickGame();
        if (!Nv.Available) return Box(Item(new Spud(1, "Accent", 26), "Potato لكروت NVIDIA بس", "مش لاقي التعريف بتاعها على الجهاز ده."));
        var now = Nv.Read(exe); bool on = Nv.Mine(exe, Nv.PotatoIds); if (on) for (int i = 0; i < 3; i++) if (Nv.Has(now, Nv.Potato(i))) potato = i;
        string[] names = ["خفيف", "بطاطس", "بطاطس على الآخر"]; var under = new TextBlock[3]; var picture = new Image { Stretch = Stretch.UniformToFill }; var word = Mid(T("", 12, bold: true));
        void Show() { for (int i = 0; i < 3; i++) { under[i].Res(TextBlock.ForegroundProperty, i == potato ? "Text" : "Muted"); under[i].FontWeight = i == potato ? FontWeights.SemiBold : FontWeights.Normal; } picture.Source = Wall(potato + 1); word.Text = L(names[potato]); }
        var s = new Slider { Minimum = 0, Maximum = 2, Value = potato, IsSnapToTickEnabled = true, TickFrequency = 1, SmallChange = 1, LargeChange = 1 }; System.Windows.Automation.AutomationProperties.SetName(s, L("قوة Potato")); s.Tinted("#5A6062", "#FFD060", "#FF8A00");
        void Keep() { if (on && !Nv.Has(Nv.Read(exe), Nv.Potato(potato))) Report(Nv.Set(exe, Nv.Potato(potato))); }      // only when the person lets go, not on every step
        s.ValueChanged += (_, _) => { potato = (int)Math.Round(s.Value); Show(); }; s.LostMouseCapture += (_, _) => Keep(); s.PreviewMouseLeftButtonUp += (_, _) => Dispatcher.BeginInvoke(Keep); s.KeyUp += (_, _) => Keep();
        Grid Three(Func<int, FrameworkElement> of) { var g = new Grid(); for (int i = 0; i < 3; i++) { var e = of(i); e.HorizontalAlignment = i == 0 ? HorizontalAlignment.Left : i == 1 ? HorizontalAlignment.Center : HorizontalAlignment.Right; g.Children.Add(e); } return g; }
        var tag = new Border { Padding = new(8, 2, 8, 3), VerticalAlignment = VerticalAlignment.Center, Background = new SolidColorBrush(Color.FromRgb(38, 56, 10)), Child = new TextBlock { Text = "NVIDIA", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(148, 214, 30)) } };
        var one = new Border { Width = 92, Height = 92, BorderThickness = new(1), Child = new Grid { Children = { picture, new Border { VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)), Padding = new(2, 2, 2, 3), Child = word } } } }.Res(Border.BorderBrushProperty, "Line");
        var box = Box(Col(Cols(12, (0, new Spud(1, "Text", 24)), (0, Big("جرافيكس البطاطس", 20)), (0, tag), (1, new Border()), (0, Toggle(() => on, v => Report(v ? Nv.Set(exe, Nv.Potato(potato)) : Nv.Undo(exe, Nv.PotatoIds)), "شغّل Potato").With(c => c.LayoutTransform = new ScaleTransform(1.25, 1.25)))),
            T("الأرض والحيطان بتبقى سادة من غير تفاصيل، من تعريف NVIDIA وللعبة دي بس. فالخصم بيبان أسرع والكارت بيرتاح.", 13, "Muted").M(0, 6, 0, 16),
            Cols(22, (1, Col(Three(i => new Spud(i + 1, i == potato ? "Text" : "Muted", 16)), s.M(0, 6), Three(i => under[i] = T(names[i], 13)).M(0, 6))), (0, one))), 18); Show();
        var walls = Even(4, Enumerable.Range(0, 4).Select(i =>
        {
            var pic = new Grid { Height = 128, ClipToBounds = true, Children = { new Image { Source = Wall(i), Stretch = Stretch.UniformToFill }, new Border { VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)), Padding = new(4, 4, 4, 5), Child = Mid(T(i == 0 ? "عادي" : names[i - 1], 13)) } } };
            var b = Btn("", () => { if (i == 0) { if (on) Report(Nv.Undo(exe, Nv.PotatoIds)); } else { potato = i - 1; if (on) Report(Nv.Set(exe, Nv.Potato(potato))); else Again(); } }); b.Content = pic; b.Padding = new(0); b.BorderThickness = new(2); b.Res(BorderBrushProperty, (on ? potato + 1 : 0) == i ? "Accent" : "Line"); System.Windows.Automation.AutomationProperties.SetName(b, L(i == 0 ? "عادي" : names[i - 1])); return (FrameworkElement)b;
        }));
        return Col(box, Box(Col(Point("كل لعبة ليها قوانينها، وبعضها ممكن يمنع تغيير الجرافيكس بالشكل ده. اقرا قوانين لعبتك الأول، والاستخدام على مسؤوليتك.", "\uE946", "Accent"),
                Point("البرنامج ما بيلمسش اللعبة ولا ملفاتها: بيغيّر إعداد في التعريف، وقفل السويتش بيرجّعه زي ما كان.").M(0, 8), Point("بيشتغل من المرة الجاية اللي تفتح فيها اللعبة.").M(0, 8), Point("شغال مع DirectX 9 لحد 11. في DirectX 12 وVulkan مش هيفرق.").M(0, 8), Point("قلّل جودة الجرافيكس من جوه اللعبة كمان عشان الشكل يكمل.").M(0, 8),
                Games.StorePage(C.GamePath) is { } page ? Cols(8, (1, Point("عايز تتأكد من قوانين اللعبة؟", "\uE8A5")), (0, Link("صفحة اللعبة", () => Open(page)))).M(0, 8) : null)).M(0, 12), Below("نفس الحيطة في كل درجة", walls));
    }

    // ---- 3: this PC ----
    static string? found;
    UIElement PcTab()
    {
        var (sticks, gb, mhz, kind) = Pc.Memory(); var (now, best) = Speed(); string cpu = Regex2.Replace((Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "") as string ?? "").Trim());
        var cards = new List<(string Name, string Date)>(); using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
            foreach (var n in k?.GetSubKeyNames().Where(n => n.Length == 4) ?? []) try { using var s = k!.OpenSubKey(n); if (s?.GetValue("DriverDesc") is string desc) cards.Add((desc, s.GetValue("DriverDate") as string ?? "")); } catch (System.Security.SecurityException) { }
        var about = Nv.About(); var card = cards.Where(c => about == null || c.Name.Contains("NVIDIA")).DefaultIfEmpty(("?", "")).Last(); bool good = best.Frequency <= now.Frequency + 1;
        string When(string d) => DateTime.TryParse(d, CultureInfo.InvariantCulture, out var t) ? t.ToString("MMMM yyyy", Lang.Days) : ""; var heat = Num("", 12, "Muted");
        FrameworkElement Thing(string glyph, string caps, string name, string number, string unit, UIElement? under, bool? well = null) => Box(Cols(14, (0, Square(glyph, 44, well == true).With(t => t.VerticalAlignment = VerticalAlignment.Top)), (1, Col(Caps(caps, 11), T(Fix(name), 14, bold: true).M(0, 1), RowOf(well == true ? Chip("تمام").M(0, 0, 8) : null, under).M(0, 4))), (0, RowOf(Num(number, 24), Num(unit, 13, "Muted").M(5, 6)).With(r => { r.FlowDirection = FlowDirection.LeftToRight; r.VerticalAlignment = VerticalAlignment.Top; }))), 14).With(b => b.MinHeight = 88);
        FrameworkElement[] parts = [
            Thing("\uE950", "الرامات", sticks > 0 ? $"{gb:0} GB {kind}" : $"{Pc.Ram().All:0} GB", sticks > 0 ? $"{mhz}" : "", sticks > 0 ? "MHz" : "", T(sticks == 0 ? "" : sticks == 1 ? "قطعة واحدة. قطعتين أسرع في الألعاب." : sticks == 2 ? "قطعتين" : sticks + L(" قطع"), 12, "Muted")),
            Thing("\uE7F4", "كارت الشاشة", about?.Name ?? card.Item1, about is { } a1 ? $"{a1.Gb:0}" : "", about != null ? "GB" : "", RowOf(T(When(card.Item2) is { Length: > 0 } w ? L("تعريف ") + w : "", 12, "Muted"), heat.M(8)), about != null),
            Thing("\uE964", "المعالج", cpu, $"{Environment.ProcessorCount}", L("خيط"), null),
            Thing("\uE7F8", "الشاشة", $"{now.Width} × {now.Height}", $"{now.Frequency}", "Hz", good ? T(Fix(Lf($"لحد {best.Frequency} Hz")), 12, "Muted") : Link(Fix(Lf($"تقدر على {best.Frequency} Hz. غيّرها")), () => Open("ms-settings:display-advanced")), good),
            Thing("\uE9F9", "اللوحة الأم والـ BIOS", Pc.Bios("BaseBoardProduct"), "", "", T(When(Pc.Bios("BIOSReleaseDate")) is { Length: > 0 } b1 ? L("BIOS من ") + b1 : "", 12, "Muted"))];
        (Border All, TextBlock Text, Meter Bar) Dial(string caps, string unit, string under, Brush ink) { var t = Num("", 21); var m = new Meter(ink); return (new Border { Padding = new(12, 10, 12, 12), Child = Col(Caps(caps, 11), RowOf(t, Num(unit, 12, "Muted").M(5, 5)).With(r => { r.FlowDirection = FlowDirection.LeftToRight; r.HorizontalAlignment = HorizontalAlignment.Left; }).M(0, 4, 0, 0), T(under, 11, "Muted"), m.M(0, 6)) }.Res(Border.BackgroundProperty, "Panel"), t, m); }
        var disk = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!); var a = Dial("المعالج", "%", "مستخدم دلوقتي", UsageGraph.CpuInk); var b = Dial("كارت الشاشة", "%", "مستخدم دلوقتي", UsageGraph.GpuInk); var c = Dial("الرامات", "GB", Fix(Lf($"من {Pc.Ram().All:0} GB")), UsageGraph.RamInk); var d = Dial($"C:", "GB", "فاضي", UsageGraph.GpuInk);
        d.Text.Text = $"{disk.AvailableFreeSpace / 1073741824.0:0}"; d.Bar.Part = 1 - (double)disk.AvailableFreeSpace / disk.TotalSize;
        var graph = new UsageGraph { Height = 110, Margin = new(0, 10, 0, 0) }; void Beat() { int p = Pc.Cpu(); var n = Nv.Load1(); var (used, all) = Pc.Ram(); a.Text.Text = $"{p}"; a.Bar.Part = p / 100.0; b.Text.Text = n is { } x ? $"{x.Use}" : "?"; b.Bar.Part = (n?.Use ?? 0) / 100.0; heat.Text = n is { } y ? $"{y.Heat} °C" : ""; c.Text.Text = $"{used:0.0}"; c.Bar.Part = used / all; graph.Add(p, n?.Use); }
        Every(graph, 1000, Beat); Beat();
        UIElement Key2(Brush ink, string s) => RowOf(new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = ink, VerticalAlignment = VerticalAlignment.Center }, T(s, 12, "Muted").M(6, 0, 14));
        said = T(test != null ? Waiting : found ?? "البرنامج بيراقب الكارت والمعالج 20 ثانية وإنت بتلعب، وبعدها يقولك تغيّر إيه.", 12, found == null ? "Muted" : "Accent");
        var measure = Wide("قيس", () => Measure((ms, cpuUse, gpuUse) => { found = Verdict((int)gpuUse, (int)cpuUse, (int)Frames.Of(ms).Avg, (int)Display.Now().Frequency); said.Text = found; said.Res(TextBlock.ForegroundProperty, "Accent"); }), "\uE721", 40).With(x => x.MinWidth = 150);
        var tips = new List<string>(); if (Pc.Laptop) tips.Add(L("وصّل اللاب توب بالكهربا وشغّل وضع الأداء من برنامج الجهاز.")); if (Eating() is { } eat) tips.Add(L("شغالين في الخلفية: ") + eat + L(". بياخدوا من الفريمات، اقفل اللي مش محتاجه.")); if (!good) tips.Add(Lf($"شاشتك شغالة على {now.Frequency} Hz وتقدر على {best.Frequency}.")); if (sticks == 1) tips.Add(L("عندك قطعة رامات واحدة. التانية بتفرق في الألعاب.")); if (cards.Select(x => x.Name).Distinct().Count() > 1) tips.Add(L("عندك كارتين شاشة. اتأكد إن اللعبة على القوي من «Boost»."));
        var check = Box(Col([Item(Square(tips.Count == 0 ? "\uE73E" : "\uE946"), tips.Count == 0 ? "كله تمام" : Lf($"حاجات تبص عليها: {tips.Count}"), "دي نصايح بس، مفيش حاجة بتتغير لوحدها.", null, "Accent"), .. tips.Select(t => (UIElement)Point(t, "\uE946", "Accent").M(0, 10))]));
        return Col(NeedRtss(), Caps("إيه اللي ماسك الفريمات؟").M(0, 0, 0, 8), Box(Cols(14, (0, Square("\uE721")), (1, Col(T("اعرف من لعبة واحدة", 14, bold: true), said.M(0, 1)).With(x => x.VerticalAlignment = VerticalAlignment.Center)), (0, measure))),
            Below("قطع جهازك", Even(2, parts, 12)), Even(4, new FrameworkElement[] { a.All, b.All, c.All, d.All }, 8),
            new Border { Padding = new(14, 10, 14, 12), Child = Col(Cols(8, (1, T("الاستخدام في آخر 60 ثانية", 13, bold: true)), (0, RowOf(Key2(UsageGraph.CpuInk, "المعالج"), Key2(UsageGraph.GpuInk, "كارت الشاشة")))), graph) }.Res(Border.BackgroundProperty, "Panel"),
            Two([Below("فحص الجهاز", check), Below("اقفلها وأنا بلعب", AppsBox())], [Below("سرعة استجابة الماوس", MouseCard()), GameFile.Fits(C) ? Below("أحسن إعدادات في ROB RUN", BestSettings()) : null]));
    }
    static class Regex2 { public static string Replace(string s) => System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(s, @"\((R|TM)\)|\d+th Gen | CPU| Processor|@.*$", ""), @"\s+", " ").Trim(); }
    UIElement BestSettings() => Col(T("اللعبة تقيلة على المعالج. دي القيم اللي بتدي أكتر فريمات من إعدادات الجرافيكس، و⚡ أكترهم فرق.", 13, "Muted").M(0, 0, 0, 8),
        Even(2, GameFile.List.Where(l => l.Key != "setting_quality").Select(l => (FrameworkElement)new Border { Padding = new(10, 6, 8, 7), Child = Cols(6, (1, RowOf(l.Big ? Icon("\uE945", 11).M(0, 0, 5) : null, T(l.Title, 12))), (0, Chip((l.Most ?? l.Clear).Trim('"') switch { "false" or "disabled" => "مقفول", "low" => "قليل", var v => v }))) }.Res(Border.BackgroundProperty, "Panel")), 6), Near(Link("طبّقهم بضغطة", () => Go("fps", 1))));

    /// What holds the frames back, said in one sentence.
    public static string Verdict(int gpu, int cpu, int fps, int hz) =>
        fps >= hz - 3 ? Lf($"إنت واصل لسرعة شاشتك ({fps} فريم على {hz} Hz). مفيش حاجة معطّلاك.")
        : gpu >= 95 ? Lf($"كارت الشاشة على آخره ({gpu}%). قلّل الدقة أو الظلال، أو جرّب Potato.")
        : cpu >= 85 ? Lf($"المعالج على آخره ({cpu}%). اقفل البرامج التقيلة، وقلّل مسافة الرؤية وعدد الحاجات في اللعبة.")
        : Lf($"لا الكارت ({gpu}%) ولا المعالج ({cpu}%) على آخرهم. غالبًا خيط واحد من اللعبة هو اللي واصل لآخره، أو فيه حد للفريمات.");

    UIElement AppsBox()
    {
        var heavy = Session.Heavy(); var gone = C.CloseApps.Where(p => !heavy.Any(h => h.Path == p)).ToList();
        Grid Row(string name, string path, string why) => Item(new Border { Width = 34 }, name, why, Toggle(() => C.CloseApps.Contains(path), v => { if (v) C.CloseApps.Add(path); else C.CloseApps.Remove(path); Commit(); }, name));
        return Box(Col([Item(Square("\uE7E8"), "اختار البرامج التقيلة", heavy.Count == 0 ? "مفيش برامج تقيلة مفتوحة دلوقتي." : "بنطلب منها تقفل لما اللعبة تبدأ، وتفتح تاني لما تخلص. لو فيها شغل مش محفوظ هتسألك."),
            .. heavy.Select(h => (UIElement)Row(h.Name, h.Path, h.Mb >= 1024 ? Lf($"{h.Mb / 1024:0.0} GB من الرامات") : Lf($"{h.Mb:0} MB من الرامات")).M(0, 10)), .. gone.Select(p => (UIElement)Row(Path.GetFileNameWithoutExtension(p), p, "مش مفتوح دلوقتي.").M(0, 10)),
            C.Game == null && C.CloseApps.Count > 0 ? Point("اختار لعبة من فوق عشان ده يشتغل.", "\uE7BA", "Accent").M(0, 10) : null, Point("Discord والموسيقى وSteam وبرامج الحماية والتعريفات مش بتظهر هنا أبدًا.").M(0, 10)]));
    }

    // ---- the mouse ----
    /// How many times a second the mouse reports, from the moments its reports came in. 0 when there is too little to tell.
    public static int Rate(IReadOnlyList<double> at)
    {
        if (at.Count < 50) return 0;
        var gaps = at.Zip(at.Skip(1), (a, b) => b - a).Where(g => g > 0).Order().ToList(); if (gaps.Count < 25) return 0;
        double hz = 1 / gaps[gaps.Count / 2]; int near = new[] { 125, 250, 500, 1000, 2000, 4000, 8000 }.MinBy(r => Math.Abs(Math.Log(hz / r))); return Math.Abs(Math.Log(hz / near)) < .25 ? near : (int)Math.Round(hz);
    }
    UIElement MouseCard()
    {
        var big = Num("— Hz", 26, "Muted"); var say = T("الماوس اللي بيبعت مكانه 2000 مرة أو أكتر في الثانية بيشغّل المعالج مع كل حركة، وده بياخد فريمات. الاختبار 4 ثواني.", 13); Button go = null!;
        go = Btn("اختبر الماوس", async () =>
        {
            var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle); if (source == null) return; var at = new List<double>(); var clock = Stopwatch.StartNew();
            IntPtr Hook(IntPtr h, int m, IntPtr a, IntPtr b, ref bool done) { if (m == 0xFF) at.Add(clock.Elapsed.TotalSeconds); return IntPtr.Zero; }
            go.IsEnabled = false; source.AddHook(Hook); Native.MouseReports(source.Handle, true); say.Text = L("حرّك الماوس بسرعة...");
            try { await Task.Delay(4000); } finally { Native.MouseReports(source.Handle, false); source.RemoveHook(Hook); go.IsEnabled = true; }
            int r = Rate(at); big.Text = r == 0 ? "— Hz" : $"{r} Hz"; big.Res(TextBlock.ForegroundProperty, r == 0 ? "Muted" : "Text");
            say.Text = L(r == 0 ? "الحركة كانت قليلة. جرب تاني وحرّكه بسرعة طول الوقت." : r < 500 ? "بطيء شوية. لو برنامج الماوس فيه Polling Rate خليه 1000." : r <= 1000 ? "تمام للألعاب." : "عالي. لو الفريمات بتقع وإنت بتحرّك الماوس، نزّله لـ 1000 من برنامج الماوس.");
        }, true, "\uE962");
        var scale = new Grid { Height = 9, FlowDirection = FlowDirection.LeftToRight, Margin = new(0, 14, 0, 4) }; foreach (var (w, i) in new[] { 4.0, 1, 2 }.Select((w, i) => (w, i))) { scale.ColumnDefinitions.Add(new() { Width = new(w, GridUnitType.Star) }); var bar = new Border { Margin = new(0, 0, i < 2 ? 1 : 0, 0), Background = i == 0 ? UsageGraph.GpuInk : new SolidColorBrush(i == 1 ? Color.FromRgb(240, 150, 40) : Color.FromRgb(240, 86, 86)) }; Grid.SetColumn(bar, i); scale.Children.Add(bar); }
        var marks = new UniformGrid { Rows = 1, FlowDirection = FlowDirection.LeftToRight }; foreach (var m in new[] { "125", "250", "500", "1K", "2K", "4K", "8K" }) marks.Children.Add(Mid(Num(m, 11, "Muted")));
        return new Border { Padding = new(14), Child = Col(Cols(12, (0, big), (1, T("", 12)), (0, go)), scale, marks, say.M(0, 12)) }.Res(Border.BackgroundProperty, "Panel");
    }

    // ---- measuring, for the tabs that need it ----
    DispatcherTimer? test; TextBlock said = new(); const string Waiting = "مستني اللعبة... ارجع لها والعب عادي.";
    /// Waits for the game, listens for 20 seconds, then says it is done.
    void Measure(Action<List<double>, double, double> done)
    {
        test?.Stop(); var ms = new List<double>(); var cpu = new List<double>(); var gpu = new List<double>(); DateTime? start = null; var asked = DateTime.Now; long beat = 0; Pc.Cpu();
        test = new() { Interval = TimeSpan.FromMilliseconds(15) }; said.Text = L(Waiting);
        test.Tick += (_, _) =>
        {
            if (E.InGame && !IsActive && Rtss.Read(E.ActivePid) is { FrameMs: > 0 } r) { if (start == null) { start = DateTime.Now; E.Hud.Notice("بقيس..."); } ms.Add(r.FrameMs); if (Environment.TickCount64 - beat > 1000) { beat = Environment.TickCount64; cpu.Add(Pc.Cpu()); if (Nv.Load1() is { } n) gpu.Add(n.Use); } }
            bool full = start != null && DateTime.Now - start > TimeSpan.FromSeconds(20), none = start == null && DateTime.Now - asked > TimeSpan.FromMinutes(2);
            if (!full && !none) return;
            test!.Stop(); test = null;
            if (none || ms.Count < 50) { said.Text = L(none ? "ما لقيتش أرقام. شغّل RivaTuner وافتح اللعبة وجرب تاني." : "العينة قليلة. جرب تاني وخليك في اللعبة."); return; }
            E.Hud.Notice("القياس خلص، ارجع للبرنامج"); done(ms, cpu.DefaultIfEmpty().Average(), gpu.DefaultIfEmpty().Average());
        };
        test.Start();
    }
    Border? NeedRtss() => Rtss.Running ? null : Box(Item(Square("\uE7BA"), "RivaTuner مش شغال", "العداد والقياس بياخدوا الأرقام منه، لأن البرنامج مش بيدخل جوه اللعبة.", Do1("إزاي؟", () => Say("افتح MSI Afterburner، وRivaTuner بيفتح معاه. الأرقام بتيجي منه، لأن البرنامج مش بيدخل جوه اللعبة عشان يقيس.")))).M(0, 0, 0, 14);

    // ---- 4: counter and limit ----
    int limit;
    UIElement CounterTab()
    {
        // what the counter will look like, in its corner
        var show = new TextBlock { FontFamily = new("Bahnschrift, Segoe UI") }; var small = new TextBlock { FontFamily = new("Bahnschrift, Segoe UI"), VerticalAlignment = VerticalAlignment.Center }; var plate = new Border { Background = new SolidColorBrush(Color.FromArgb(190, 8, 12, 14)), Padding = new(12, 5, 12, 6), Margin = new(12), Child = RowOf(show, small.M(12)) };
        live.Add(() => { var ink = (Brush)new BrushConverter().ConvertFromString(Hud.Colors[C.HudColor])!; show.Foreground = small.Foreground = ink; show.Text = "144 FPS"; small.Text = "1%  98"; show.FontSize = Hud.Sizes[C.HudSize] + 4; small.FontSize = Hud.Sizes[C.HudSize] * .72; small.Visibility = C.HudLow ? Visibility.Visible : Visibility.Collapsed; plate.HorizontalAlignment = C.HudCorner % 2 == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right; plate.VerticalAlignment = C.HudCorner < 2 ? VerticalAlignment.Top : VerticalAlignment.Bottom; plate.Opacity = C.FpsCounter ? 1 : .5; });
        var screen = new Border { Height = 168, ClipToBounds = true, FlowDirection = FlowDirection.LeftToRight, Child = new Grid { Children = { new Image { Source = Scenes.Get(scene), Stretch = Stretch.UniformToFill, Opacity = .55 }, plate } } }.Res(Border.BackgroundProperty, "Raised");
        var corner = new UniformGrid { Rows = 2, Columns = 2, Width = 84, Height = 46, FlowDirection = FlowDirection.LeftToRight }; string[] corners = ["فوق شمال", "فوق يمين", "تحت شمال", "تحت يمين"];
        for (int i = 0; i < 4; i++) { int k = i; var b = Btn("", () => { C.HudCorner = k; Commit(); }); b.Content = new Border { Width = 22, Height = 12 }.With(x => live.Add(() => x.Res(Border.BackgroundProperty, C.HudCorner == k ? "Accent" : "Line"))); b.Padding = new(4, 3, 4, 3); b.Background = b.BorderBrush = Brushes.Transparent; b.HorizontalAlignment = i % 2 == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right; b.ToolTip = L(corners[i]); System.Windows.Automation.AutomationProperties.SetName(b, L(corners[i])); corner.Children.Add(b); }
        var pick = new Border { BorderThickness = new(1), Child = corner, VerticalAlignment = VerticalAlignment.Center }.Res(Border.BorderBrushProperty, "Line").Res(Border.BackgroundProperty, "Side");
        var inks = RowOf([.. Hud.Colors.Select((c, i) =>
        {
            var dot = new System.Windows.Shapes.Ellipse { Width = 16, Height = 16, Fill = (Brush)new BrushConverter().ConvertFromString(c)! }; var ring = new System.Windows.Shapes.Ellipse { Width = 26, Height = 26, StrokeThickness = 2 }; live.Add(() => ring.Res(System.Windows.Shapes.Shape.StrokeProperty, C.HudColor == i ? "Accent" : "Panel"));
            var b = Btn("", () => { C.HudColor = i; Commit(); }); b.Content = new Grid { Children = { ring, dot } }; b.Padding = new(2); b.Background = b.BorderBrush = Brushes.Transparent; string n = new[] { "أبيض", "أخضر", "سماوي", "أصفر", "وردي" }[i]; b.ToolTip = L(n); System.Windows.Automation.AutomationProperties.SetName(b, L(n)); return (UIElement)b;
        })]);
        var left = Col(Caps("العداد جوه اللعبة").M(0, 0, 0, 8), screen, Box(Col(Lines(
            Item(Square("\uE9D9"), "عداد الفريمات", "فريماتك الحقيقية في ركن اللعبة. وهو مقفول مفيش حاجة بتشتغل.", Toggle(() => C.FpsCounter, v => { C.FpsCounter = v; Commit(); }, "عداد الفريمات")),
            Item(Square("\uE9D2"), "أسوأ اللحظات (1%)", "أبطأ فريمات في آخر نص دقيقة: هنا التقطيع بيبان.", Toggle(() => C.HudLow, v => { C.HudLow = v; Commit(); }, "أسوأ اللحظات (1%)")),
            Item(Square("\uE80A"), "الركن", "اختار ركن لعبتك مش بتكتب فيه حاجة.", pick),
            Item(Square("\uE9E9"), "الحجم", null, Tabs(["S", "M", "L"], C.HudSize, i => { C.HudSize = i; E.Touch(); Again(); })),
            Item(Square("\uE790"), "اللون", null, inks),
            Item(Square("\uE765"), "زرار يظهره ويخفيه", "من غير ما تخرج من اللعبة.", Key("fps"))),
            Point("بيبان في Borderless وWindowed. مفيش أي حاجة بتتحط جوه اللعبة.").M(0, 12))).M(0, 10));
        int hz = (int)Speed().Now.Frequency, good = Math.Max(30, hz - 6);
        UIElement right;
        if (C.GamePath is not { } exe) right = Col(Caps("حد الفريمات للعبة دي").M(0, 0, 0, 8), PickGame());
        else if (!Nv.Available) right = Col(Caps("حد الفريمات للعبة دي").M(0, 0, 0, 8), Box(Item(Square("\uE946"), "ده من تعريف NVIDIA", "مش لاقيه على الجهاز ده. أغلب الألعاب فيها حد للفريمات في إعداداتها.")));
        else
        {
            uint set = Nv.Read(exe).GetValueOrDefault(Nv.Limit); bool on = set > 0, mine = Nv.Mine(exe, Nv.Limit); if (limit == 0) limit = on ? (int)set : good;
            void Put(int n) { limit = n; Report(Nv.Set(exe, new() { [Nv.Limit] = (uint)n })); } void Keep() { if (on && mine && limit != (int)set) Put(limit); }
            var slide = Slide("الحد", 30, Math.Max(240, hz), good, () => limit, v => limit = (int)v, " FPS"); slide.LostMouseCapture += (_, _) => Keep(); slide.PreviewMouseLeftButtonUp += (_, _) => Dispatcher.BeginInvoke(Keep); slide.KeyUp += (_, _) => Keep();
            right = Col(Caps("حد الفريمات للعبة دي").M(0, 0, 0, 8), Box(Col(Lines(
                Item(Small(Games.Of(exe)), on ? Lf($"الحد: {set} فريم") : "من غير حد", "تعريف NVIDIA بيثبّت اللعبة دي على سرعة واحدة.", Toggle(() => on, v => { if (v) Put(limit); else Report(Nv.Undo(exe, Nv.Limit)); }, "حد الفريمات للعبة دي").With(c => c.IsEnabled = !on || mine)),
                Col(Item(Square("\uE916"), "كام فريم؟", "اختار رقم جهازك بيوصله دايمًا."), slide.M(0, 10)),
                Item(Square("\uE734"), Lf($"{good} مناسب لشاشة {hz} Hz"), "أقل من سرعة الشاشة بشوية، فكل صورة بتبان.", Do1(Lf($"استخدم {good}"), () => Put(good)))),
                Point("الحد مش بيزود فريمات. بيخليها ثابتة، والجهاز أبرد وأهدى.").M(0, 12), Point("عايز أعلى فريمات ممكنة؟ سيبه مقفول.").M(0, 8))));
        }
        return Col(NeedRtss(), Two([left], [right]));
    }

    // ---- 5: the FPS test ----
    static (double Avg, double Low, double Lowest, int Freezes)? first, after; static int step, tryWhat, oldPid;
    UIElement TestTab(List<Boost> items)
    {
        string[] whats = ["التسريع كله", "Potato", "حاجة هغيّرها بنفسي"], names = ["من غير التغيير", "شغّل التغيير", "افتح اللعبة من الأول", "مع التغيير", "النتيجة"]; bool open = E.ActivePid != 0 || C.Game != null && Process.GetProcessesByName(C.Game).Length > 0; int Pid() => C.Game == null ? E.ActivePid : Process.GetProcessesByName(C.Game).FirstOrDefault()?.Id ?? 0;
        said = T(test != null ? Waiting : "", 13, "Muted"); void Next(int n) { step = n; if (!resting && Page == "fps" && Tab == 5) Again(); }
        var left1 = Counted(items).Where(b => !b.IsDone() && !b.Manual).ToList(); bool early = step == 0 && (tryWhat == 0 ? left1.Count == 0 : tryWhat == 1 && Nv.Mine(C.GamePath, Nv.PotatoIds));
        UIElement Step(int i)
        {
            bool now = step == i, past = step > i; var ring = new Grid { Width = 26, Height = 26, Children = { new System.Windows.Shapes.Ellipse { StrokeThickness = 1.6 }.Res(System.Windows.Shapes.Shape.StrokeProperty, now || past ? "Accent" : "Line"), Center(past ? Icon("\uE73E", 11).Res(TextBlock.ForegroundProperty, "Accent") : Num($"{i + 1}", 13, now ? "Accent" : "Muted")) } };
            return new Border { Padding = new(8, 6, 8, 6), Child = Cols(14, (0, ring), (1, T(names[i], 14, now ? "Text" : "Muted", now))) }.With(b => { if (now) b.Res(Border.BackgroundProperty, "AccentSoft"); });
        }
        var (head, tell, press, go) = step switch
        {
            0 => ("الأول، فريماتك دلوقتي", early ? "ده شغال من الأول. اقفله قبل ما تقيس، وإلا المرتين هيبقوا زي بعض." : "ادخل ماتش، دوس الزرار، وارجع العب 20 ثانية.", "قيس", (Action)(() => Measure((ms, _, _) => { first = Frames.Of(ms); after = null; oldPid = Pid(); Next(1); }))),
            1 => ("دلوقتي شغّل التغيير", tryWhat == 0 ? "القيم القديمة بتتحفظ الأول." : tryWhat == 1 ? "هيشتغل على الدرجة اللي اخترتها في تاب Potato." : "غيّر اللي عايز تختبره، وبعدها كمّل.", tryWhat == 2 ? "غيّرته" : "شغّله", () => { if (tryWhat == 0 ? Do(left1, false) : tryWhat == 2 || C.GamePath is { } exe && Report(Nv.Set(exe, Nv.Potato(potato)))) Next(2); }),
            2 => ("اقفل اللعبة وافتحها", "فيه إعدادات بتتقري لما اللعبة تفتح بس.", "فتحتها من الأول", () => { if (Pid() == oldPid && oldPid != 0) Say("اللعبة لسه هي هي، ماتقفلتش. اقفلها وافتحها تاني."); else Next(3); }),
            3 => ("نفس المكان، تاني", "ارجع لنفس المكان في اللعبة والعب 20 ثانية.", "قيس", () => Measure((ms, _, _) => { after = Frames.Of(ms); Next(4); })),
            _ => ("خلصنا", "النتيجة على الجنب.", "اختبار جديد", () => { first = after = null; Next(0); }),
        };
        var start = Wide(open || step is 1 or 4 ? press : "افتح اللعبة الأول", go, "\uE768", 42).With(b => b.IsEnabled = open || step is 1 or 4);
        var left = Box(Col(Big(head, 20), T(tell, 13, "Muted").M(0, 4, 0, 14), Cols(10, (0, Icon("\uE945", 14).Res(TextBlock.ForegroundProperty, "Accent")), (0, T("بنختبر", 13, "Muted")), (0, Ui.Menu(whats[tryWhat], whats.Select((w, i) => (w, (Action)(() => { tryWhat = i; first = after = null; Next(0); }))))), (1, new Border())), Col([.. Enumerable.Range(0, 5).Select(Step)]).M(0, 14, 0, 14), start, said.M(0, 10)), 20);
        string N(double? v) => v is { } x ? $"{x:0}" : "–"; UIElement Row(string t, string why, string a, string b) => Item(null, t, why, RowOf(Num(a, 17, "Muted"), Icon(Arabic ? "\uE76B" : "\uE76C", 11).Res(TextBlock.ForegroundProperty, "Muted").M(14, 0, 14), Num(b, 17)));
        var right = Box(Col(Caps("نتيجتك هتبان هنا"), Cols(16, (0, Icon(first != null && after != null ? "\uE73E" : "\uE9CE", 26).Res(TextBlock.ForegroundProperty, first != null && after != null ? "Accent" : "Muted")), (1, T(first is { } f && after is { } g ? Compare(f, g) : "لو التغيير ما فرقش معاك، البرنامج هيقولك كده بصراحة.", 14, first != null && after != null ? "Text" : "Muted"))).M(0, 16, 0, 18),
            Lines(Row("المتوسط", "اللي بتشوفه معظم الوقت.", N(first?.Avg), N(after?.Avg)), Row("أسوأ اللحظات (1%)", "أبطأ فريم من كل 100: الخناقات والانفجارات.", N(first?.Low), N(after?.Low)), Row("الأسوأ خالص (0.1%)", "أبطأ فريم من كل 1000.", N(first?.Lowest), N(after?.Lowest)), Row("الوقفات", "الصورة وقفت كام مرة.", N(first?.Freezes), N(after?.Freezes))),
            Point("القياس بيختلف كام في المية من مرة للتانية لوحده. فرق أقل من 3% مش فرق حقيقي.").M(0, 16)), 20);
        return Col(NeedRtss(), C.Game == null ? PickGame() : Two([left], [right]));
    }
    public static string Compare((double Avg, double Low, double Lowest, int Freezes) b, (double Avg, double Low, double Lowest, int Freezes) a)
    {
        double avg = (a.Avg / b.Avg - 1) * 100, low = (a.Low / b.Low - 1) * 100;
        return avg >= 3 ? Lf($"زاد {avg:0}% في المتوسط.") : low >= 5 ? Lf($"المتوسط زي ما هو، بس أسوأ اللحظات اتحسنت {low:0}%: تقطيع أقل.") : avg <= -3 ? Lf($"قل {-avg:0}%. رجّع القديم من زرار «رجّع كل حاجة».") : L("مفيش فرق حقيقي على جهازك في المكان ده.");
    }

    // ---- 6: resolution ----
    int res = -1;
    UIElement ResolutionTab()
    {
        var now = Display.Usual(); static string Id(DEVMODE m) => $"{m.Width}x{m.Height}"; static string Say2(DEVMODE m) => $"{m.Width} × {m.Height}";
        var modes = Display.Modes().Where(m => m.Width * m.Height <= now.Width * now.Height).OrderBy(m => m.Width * m.Height).ToList(); if (modes.Count == 0) return Box(T("مش قادر أقرا دقات الشاشة دي.", 14, "Muted"));
        if (res < 0 || res >= modes.Count) res = Math.Max(0, modes.FindIndex(m => Id(m) == (C.GameRes ?? Id(now))));
        double Shape(DEVMODE m) => (double)m.Width / m.Height; string Name(DEVMODE m) => Id(m) == Id(now) ? "عادية" : Shape(m) < Shape(now) - .02 ? "ممطوطة" : "أقل";
        UIElement Stand(Func<DEVMODE> of)
        {
            var img = new Image { Stretch = Stretch.Fill }; var tag = T("", 13); var size = Mid(Num("", 12, "Muted")); var cross = new CrosshairView { Shape = C.Current };
            live.Add(() => { var m = of(); int h = 200; img.Source = Scenes.Thumb(scene, (int)(h * Shape(m)), h); tag.Text = L(Name(m)); size.Text = Say2(m); });
            return Col(new Border { BorderThickness = new(5), BorderBrush = new SolidColorBrush(Color.FromRgb(4, 5, 6)), Child = new Grid { Height = 118, ClipToBounds = true, FlowDirection = FlowDirection.LeftToRight, Children = { img, cross, new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new(8), Padding = new(9, 2, 9, 3), Background = new SolidColorBrush(Color.FromArgb(210, 8, 11, 13)), Child = tag } } } },
                new Border { Width = 16, Height = 9 }.Res(Border.BackgroundProperty, "Raised"), new Border { Width = 70, Height = 5 }.Res(Border.BackgroundProperty, "Raised"), size.M(0, 6));
        }
        var title = T("", 14, bold: true); var value = Num("", 13); var gain = T("", 12, "Muted"); Button tryIt = null!, apply = null!;
        live.Add(() => { var m = modes[res]; bool same = Id(m) == Id(now); double part = 100.0 * m.Width * m.Height / (now.Width * (double)now.Height); title.Text = C.GameRes == null ? L("الدقة العادية دلوقتي") : L("مع اللعبة: ") + Fix(C.GameRes.Replace("x", " × ")); value.Text = Say2(m); gain.Text = same ? L("حرّك المؤشر شمال عشان تقلّلها.") : Lf($"الكارت هيرسم {part:0}% من البيكسلات. فريمات أكتر وصورة أقل وضوح."); tryIt.IsEnabled = !same; apply.IsEnabled = Id(m) != (C.GameRes ?? Id(now)); });
        var s = new Slider { Minimum = 0, Maximum = modes.Count - 1, Value = res, IsSnapToTickEnabled = true, TickFrequency = 1, SmallChange = 1, LargeChange = 1, FlowDirection = FlowDirection.LeftToRight }; System.Windows.Automation.AutomationProperties.SetName(s, L("الدقة جوه اللعبة")); s.ValueChanged += (_, _) => { res = (int)Math.Round(s.Value); Refresh(); };
        void Use(string? id) { C.GameRes = id; E.Touch(); Again(); Toast(id == null ? "اللعبة هتفتح بالدقة العادية." : "هتتغير لما اللعبة تبدأ، وترجع لما تقفل."); }
        tryIt = Btn("جرّبها 5 ثواني", () => { if (TryMode(modes[res])) Use(Id(modes[res])); else Again(); }); apply = Btn("طبّق", () => Use(Id(modes[res]) == Id(now) ? null : Id(modes[res])), true).With(b => { b.MinWidth = 120; b.HorizontalContentAlignment = HorizontalAlignment.Center; });
        var left = Col(Cols(10, (1, Stand(() => now)), (0, Icon(Arabic ? "\uE76B" : "\uE76C", 15).Res(TextBlock.ForegroundProperty, "Accent").M(0, 0, 0, 30)), (1, Stand(() => modes[res]))),
            Box(Col(Item(Square("\uE7F4"), "").With(g => { g.Children.RemoveAt(1); var c = Col(title, T("بتتغير لما اللعبة تبدأ، وترجع لما تقفل.", 12, "Muted")); Grid.SetColumn(c, 2); g.Children.Add(c); }), Cols(8, (1, T("الدقة جوه اللعبة", 13, "Muted")), (0, value)).M(0, 14, 0, 2), s, gain.M(0, 4, 0, 12), RowOf(tryIt, apply.M(8)).With(r => r.HorizontalAlignment = HorizontalAlignment.Right))).M(0, 14));
        var right = Box(Lines(
            Item(Square("\uE7B3"), "إيه اللي بيتغير", "كل ما الدقة تقل الكارت يرسم أقل. والدقات المربعة بتمطّ الصورة، فاللاعبين يبانوا أعرض."),
            Item(Square("\uE7F8"), "إعدادات العرض", "سرعة الشاشة والحجم من ويندوز.", Do1("افتح", () => Open("ms-settings:display"))),
            Item(Square("\uE946"), "شريط أسود على الجنبين؟", "من لوحة تحكم كارت الشاشة: حجم سطح المكتب ومكانه، واختار ملء الشاشة.")));
        return Cols(16, (1.35, left), (1, right.With(b => b.VerticalAlignment = VerticalAlignment.Top)));
    }

    // ---- 7: every setting ----
    UIElement AdvancedTab(List<Boost> items)
    {
        var count = Counted(items).ToList();
        UIElement Line1(Boost i)
        {
            bool done = i.IsDone(), already = done && !i.Undoable(); var title = Wrap(T(i.Title, 14, i.Skip != null ? "Muted" : "Text", true).M(0, 0, 8), already && i.Skip == null ? Chip("✓ " + L("مظبوط من الأول")).M(0, 0, 6) : null, i.Tweak?.Values.Any(v => v.Machine) == true ? Chip("محتاج إذن", false).M(0, 0, 6) : null, i.Restart ? Chip("بعد ريستارت", false).M(0, 0, 6) : null, i.Skip != null ? Chip(i.Skip, false) : null);
            UIElement end = i.Skip != null ? Mark(null) : already ? Mark(true) : i.Manual ? Do1("افتح", () => i.Go!(false)) : Toggle(() => done, v => Do([i], !v), i.Title); return Cols(16, (1, Col(title, T(i.Why, 12, "Muted").M(0, 2))), (0, end));
        }
        UIElement? Group((string Icon, string Name) g)
        {
            var l = items.Where(b => b.Group == g.Name).ToList(); if (l.Count == 0) return null; var off = l.Where(b => !b.IsDone() && b.Skip == null && !b.Manual).ToList();
            return Below(g.Name, Box(Lines([.. l.Select(Line1)])), g.Name == "على ذوقك" || off.Count < 2 ? null : Link("شغّلهم كلهم", () => Do(off, false)));
        }
        return Col(Box(Col(Item(Square("\uE9D9"), Lf($"{count.Count(b => b.IsDone())} من {count.Count} إعدادات"), "شوف كل واحد بيعمل إيه، وشغّله أو اقفله."), Point("اللي مكتوب جنبه «محتاج إذن» ويندوز بيسألك عنه مرة. و«بعد ريستارت» بيبان لما تعيد تشغيل الجهاز. كله بيرجع.").M(0, 12))),
            Two([.. LeftGroups.Select(Group)], [.. RightGroups.Select(Group)]));
    }

    // ---- 8: cleaning ----
    static string Mb(long? n) => n is not { } v ? "..." : v >= 1L << 30 ? $"{v / 1073741824.0:0.0} GB" : v >= 1 << 20 ? $"{v / 1048576.0:0} MB" : $"{v / 1024.0:0} KB";
    readonly bool[] picks = [.. Cleaner.Kinds.Select(k => k.On)];
    UIElement CleanTab()
    {
        var sizes = new long?[Cleaner.Kinds.Length]; var word = new TextBlock { FontSize = 14, VerticalAlignment = VerticalAlignment.Center }; Button go = null!;
        go = Btn("", async () =>
        {
            var pick = Enumerable.Range(0, picks.Length).Where(i => picks[i]).ToList(); if (pick.Count == 0) { Say("علّم على حاجة الأول."); return; }
            if (!Sure(Lf($"هتتمسح نهائيًا الملفات القديمة بتاعة: {string.Join(L("، "), pick.Select(i => L(Cleaner.Kinds[i].Title)))}. تمام؟"))) return;
            go.IsEnabled = false; long freed = await Task.Run(() => pick.Sum(Cleaner.Clean)); Again(); Toast(Lf($"اتفضّى {Mb(freed)}."));
        }, true); go.Content = word; go.MinWidth = 150; go.Height = 40; go.HorizontalContentAlignment = HorizontalAlignment.Center;
        live.Add(() => word.Text = L("نضّف ") + (sizes.Any(s => s == null) ? "" : Mb(Enumerable.Range(0, sizes.Length).Where(i => picks[i]).Sum(i => sizes[i] ?? 0))));
        UIElement One(int i)
        {
            var k = Cleaner.Kinds[i]; var tick = new Border { Width = 20, Height = 20, BorderThickness = new(1.4), Child = Icon("\uE73E", 12).Res(TextBlock.ForegroundProperty, "OnAccent").With(x => x.HorizontalAlignment = HorizontalAlignment.Center) }; live.Add(() => { tick.Res(Border.BorderBrushProperty, picks[i] ? "Accent" : "Muted"); if (picks[i]) tick.Res(Border.BackgroundProperty, "Accent"); else tick.Background = Brushes.Transparent; });
            var b = new CheckBox { IsChecked = picks[i], Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 2, 0, 0), Template = new ControlTemplate(typeof(CheckBox)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) }, Content = tick }; b.Click += (_, _) => { picks[i] = b.IsChecked == true; Refresh(); }; System.Windows.Automation.AutomationProperties.SetName(b, L(k.Title));
            return Item(b, k.Title, k.Why, Live(Num("", 14), t => t.Text = Mb(sizes[i])));
        }
        var list = Two([Box(Lines(One(0), One(1), One(2)))], [Box(Lines([.. Enumerable.Range(3, Cleaner.Kinds.Length - 3).Select(One), Item(new Border { Width = 20 }, "سلة المحذوفات", "مش بنمسحها من هنا. بص فيها الأول وفضّيها بنفسك.", Do1("افتح", () => Open("shell:RecycleBinFolder")))]))]);
        list.Loaded += async (_, _) => { if (sizes[0] != null) return; var got = await Task.Run(() => Enumerable.Range(0, sizes.Length).Select(Cleaner.Size).ToList()); for (int i = 0; i < got.Count; i++) sizes[i] = got[i]; if (list.IsLoaded) Refresh(); };
        return Col(Box(Col(Item(Square("\uE74E"), "فضّي شوية مساحة", "ملفات واخدة مكان وبس. اللي أقدم من يوم بس بيتمسح، واللي مفتوح بيتساب. ده مش بيزود الفريمات.", go), Point("اللي بيتنضّف مش بيرجع.", "\uE946", "Accent").M(0, 12))), list.M(0, 14));
    }

    // ---- 9: startup ----
    UIElement StartupTab()
    {
        var l = Startup.All(); int on = l.Count(a => a.On);
        UIElement Row((string Name, string Command, bool On, bool Everyone) a)
        {
            var path = T(a.Command.Length > 60 ? a.Command[..60] + "..." : a.Command, 11, "Muted"); path.FlowDirection = FlowDirection.LeftToRight; path.TextWrapping = TextWrapping.NoWrap; path.TextTrimming = TextTrimming.CharacterEllipsis; Near(path); path.ToolTip = a.Command;
            return Cols(14, (1, Col(Wrap(T(a.Name, 14, bold: true).M(0, 0, 8), a.Everyone ? Chip("لكل المستخدمين", false) : null), path.M(0, 2))), (0, Toggle(() => a.On, v => { Startup.Set(a.Name, v); Again(); }, a.Name).With(c => c.IsEnabled = !a.Everyone)));
        }
        StackPanel Side(string caps, bool want) { var some = l.Where(a => a.On == want).ToList(); return Below(caps, Box(some.Count == 0 ? T("مفيش برامج.", 13, "Muted") : Lines([.. some.Select(Row)]))); }
        return Col(Box(Col(Item(Square("\uE7E8"), Lf($"{on} برامج بتفتح مع ويندوز"), "كل واحد بيبطّأ فتح الجهاز وبياخد رامات. قفله بيمنعه يفتح لوحده بس، والبرنامج نفسه بيفضل موجود.", Do1("إعدادات ويندوز", () => Open("ms-settings:startupapps"))), Point("«لكل المستخدمين» بيتغير من إعدادات ويندوز. سيب برامج الصوت والماوس والحماية شغالة.").M(0, 12))), Two([Side("بتفتح مع ويندوز", true)], [Side("مقفولة", false)]));
    }

    // ---- 10: session ----
    UIElement SessionTab()
    {
        (string Glyph, string Name)[] flow = [("\uE7FC", C.Game == null ? "اللعبة تفتح" : Lf($"{TitleOf(C.Game)} تفتح")), ("\uF272", "إعدادك يشتغل"), ("\uE945", "البرامج تهدى"), ("\uE768", "إنت بتلعب"), ("\uE7A7", "كله يرجع")];
        var steps = new Grid { Margin = new(0, 22, 0, 0) };
        for (int i = 0; i < 5; i++)
        {
            bool lit = C.AutoSession && (i != 2 || C.CalmApps); steps.ColumnDefinitions.Add(new());
            var tile = new Border { Width = 46, Height = 46, BorderThickness = new(1), HorizontalAlignment = HorizontalAlignment.Center, Child = Center(Icon(flow[i].Glyph, 18).Res(TextBlock.ForegroundProperty, lit ? "Accent" : "Muted")) }.Res(Border.BorderBrushProperty, lit ? "Accent" : "Line").Res(Border.BackgroundProperty, "Side");
            var line = new System.Windows.Shapes.Line { X1 = 0, X2 = 1, Stretch = Stretch.Fill, StrokeThickness = 1.4, StrokeDashArray = [2, 2], VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 22, 0, 0) }.Res(System.Windows.Shapes.Shape.StrokeProperty, "Line"); if (i < 4) { Grid.SetColumn(line, i); Grid.SetColumnSpan(line, 2); line.Margin = new(74, 22, 74, 0); steps.Children.Add(line); }
            var cell = Col(tile, Mid(T(flow[i].Name, 12, lit ? "Text" : "Muted")).M(2, 6, 2)); Grid.SetColumn(cell, i); steps.Children.Add(cell);
        }
        var big = Cols(16, (1, Col(Big("سيب البرنامج يظبط كل حاجة", 21), T("إعدادك بيشتغل لما اللعبة تبدأ، وكله بيرجع لما تقفل.", 13, "Muted").M(0, 3))), (0, Toggle(() => C.AutoSession, v => { C.AutoSession = v; E.Touch(); Again(); }, "سيب البرنامج يظبط كل حاجة").With(c => { c.IsEnabled = C.Game != null; c.LayoutTransform = new ScaleTransform(1.6, 1.6); })));
        FrameworkElement Setup1(string? name, Crosshair shape) { bool on = C.SessionSetup == name; var b = Btn("", () => { C.SessionSetup = name; E.Touch(); Again(); }); b.Content = RowOf(new Grid { Width = 44, Height = 44, ClipToBounds = true, Children = { new CrosshairView { Shape = shape } } }.Res(Panel.BackgroundProperty, "Side"), T(name ?? "اللي شغال دلوقتي", 13, bold: true).M(10, 0, 8)); b.Padding = new(5); b.BorderThickness = new(on ? 2 : 1); b.Res(BorderBrushProperty, on ? "Accent" : "Line"); b.Res(BackgroundProperty, on ? "AccentSoft" : "Side"); System.Windows.Automation.AutomationProperties.SetName(b, L(name ?? "اللي شغال دلوقتي")); return b.M(0, 0, 8, 8); }
        Border Opt(string glyph, string title, string why, Func<bool> get, Action<bool> set) => new Border { Padding = new(14, 11, 14, 12), Margin = new(0, 0, 0, 8), Child = Item(Icon(glyph, 17).Res(TextBlock.ForegroundProperty, get() ? "Accent" : "Muted"), title, why, Toggle(get, v => { set(v); E.Touch(); Again(); }, title)) }.Res(Border.BackgroundProperty, "Side");
        var pick = GamePicker(); pick.HorizontalAlignment = HorizontalAlignment.Stretch; pick.HorizontalContentAlignment = HorizontalAlignment.Left; pick.Height = 38;
        var left = Col(Box(Col(big, steps), 20), Box(Col(Caps("اللعبة", 12), pick.M(0, 8, 0, 0), C.Game == null ? T("لازم تختار لعبة عشان ده يشتغل.", 12, "Accent").M(0, 6) : null, Caps("الإعداد اللي هيشتغل", 12).M(0, 16, 0, 8), Wrap([Setup1(null, C.Current), .. C.Setups.Select(s => (UIElement)Setup1(s.Name, s.Shape))]), C.Setups.Count == 0 ? T("احفظ كروس هير وألوان مع بعض من الرئيسية عشان تختارهم هنا.", 12, "Muted").M(0, 0, 0, 10) : null,
            Opt("\uE945", "هدّي البرامج التانية وأنا بلعب", "المتصفحات والمزامنة بأولوية أقل. بترجع لما تقفل اللعبة.", () => C.CalmApps, v => C.CalmApps = v), Opt("\uE8BD", "ملخص بعد كل لعبة", "المدة والفريمات في سطر صغير. بيفضل على جهازك.", () => C.Recap, v => C.Recap = v), Opt("\uE9D9", "عداد الفريمات", "فريماتك في ركن اللعبة. وهو مقفول مفيش حاجة بتشتغل.", () => C.FpsCounter, v => C.FpsCounter = v)), 18).M(0, 12));

        var all = Session.History(); var week = Enumerable.Range(0, 7).Select(i => DateTime.Today.AddDays(i - 6)).Select(d => (Day: d, L: all.Where(p => p.Start.Date == d).ToList())).ToList(); double top = Math.Max(1, week.Max(w => w.L.Sum(p => p.Minutes)));
        var bars = new UniformGrid { Rows = 1, Height = 130, FlowDirection = FlowDirection.LeftToRight };
        foreach (var (day, l) in week)
        {
            double m = l.Sum(p => p.Minutes); var bar = new Border { Margin = new(5, 0, 5, 0), Height = m >= 1 ? Math.Max(4, m / top * 92) : 5 }.Res(Border.BackgroundProperty, m >= 1 ? "Accent" : "Line");
            var name = Mid(T(day.ToString("ddd", Lang.Days), 11, day == DateTime.Today ? "Text" : "Muted")); name.TextWrapping = TextWrapping.NoWrap; bars.Children.Add(new Border { Background = Brushes.Transparent, ToolTip = Lf($"{m:0} دقيقة، {l.Sum(p => p.Clicks)} ضربة، {l.Sum(p => p.Aim):0} دقيقة تصويب"), Child = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Children = { bar, name.M(0, 6) } } });
        }
        var a = Num("", 19).Res(TextBlock.ForegroundProperty, "Accent"); var b2 = Num("", 19); b2.Foreground = UsageGraph.CpuInk; void Beat() { var (used, of) = Pc.Ram(); a.Text = Pc.Cpu() + "%"; b2.Text = $"{100 * used / of:0}%"; } Every(bars, 1500, Beat); Beat();
        double mins = week.Sum(w => w.L.Sum(p => p.Minutes));
        var right = Col(Box(Col(Caps("آخر 7 أيام", 12), RowOf(Num($"{mins:0}", 30), T("دقيقة", 18, bold: true).M(7, 6)).M(0, 6, 0, 10), bars, T(Lf($"{week.Sum(w => w.L.Sum(p => p.Clicks))} ضربة · {week.Sum(w => w.L.Sum(p => p.Aim)):0} دقيقة تصويب"), 12, "Muted").M(0, 14)), 18),
            Box(Col([Caps("آخر الألعاب", 12).M(0, 0, 0, 8), all.Count == 0 ? T("ألعابك هتظهر هنا بعد أول جلسة.", 13, "Muted") : null, .. all.AsEnumerable().Reverse().Take(6).Select(p => (UIElement)Line(p.Game, Num(p.Fps > 0 ? $"{p.Fps:0} FPS" : "", 13), Lf($"{p.Start.ToString("yyyy/M/d HH:mm", Dot)}، {p.Minutes:0} دقيقة")))]), 18).M(0, 12),
            Box(Cols(16, (1, Col(Caps("CPU", 11), a)), (1, Col(Caps("RAM", 11), b2))), 14).M(0, 12));
        return Cols(12, (1.65, left), (1, right));
    }
}
