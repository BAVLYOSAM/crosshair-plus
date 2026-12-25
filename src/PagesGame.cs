using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using static Nishan.Ui;

namespace Nishan;

/// Screen size and refresh rate. A try lasts 5 seconds. A change never outlives the game or the app.
static class Display
{
    static bool changed;
    public static DEVMODE Now() { var d = Native.NewMode(); Native.EnumDisplaySettings(null, -1, ref d); return d; }
    /// The size Windows itself uses, also while a game has its own.
    public static DEVMODE Usual() { var d = Native.NewMode(); return Native.EnumDisplaySettings(null, -2, ref d) ? d : Now(); }
    public static List<DEVMODE> Modes()
    {
        var l = new List<DEVMODE>(); var d = Native.NewMode();
        for (int i = 0; Native.EnumDisplaySettings(null, i, ref d); i++) { if (d.BitsPerPel == 32 && d.Width >= 1024) l.Add(d); d = Native.NewMode(); }
        return [.. l.GroupBy(m => (m.Width, m.Height)).Select(g => g.MaxBy(m => m.Frequency)).OrderByDescending(m => m.Width * m.Height)];
    }
    public static bool Set(DEVMODE d) { d.Fields = 0x80000 | 0x100000 | 0x400000; if (Native.ChangeDisplaySettings(ref d, 4) != 0) return false; changed = true; return true; }
    public static void Restore() { if (changed) Native.ResetDisplaySettings(IntPtr.Zero, 0); changed = false; }
}

public partial class MainWindow
{
    // ---- shared by FPS and ping ----
    UIElement TweakList(List<Tweak> list, bool power, string empty)
    {
        if (list.Count == 0) return Card(T(empty));
        void Do(IReadOnlyList<Tweak> l, bool undo) { var r = Tweaks.Run(l, undo); Again(); if (r != null) Say(r); else if (l.Any(t => t.Restart)) Say("تمام. فيه إعداد هيشتغل بعد ما تعمل ريستارت للجهاز."); }
        void Pow(bool undo) { var r = Tweaks.Power(undo); Again(); if (r != null) Say(r); }
        UIElement Item(string title, string why, bool done, bool canUndo, bool admin, Action apply, Action undo)
        {
            var mark = Icon(done ? "\uE73E" : "\uE711", 14); mark.Res(TextBlock.ForegroundProperty, done ? "Accent" : "Muted");
            return Line(title, RowOf(canUndo ? Btn("رجّعه", undo).M(0, 0, 6) : null, done ? T("مظبوط", 13, "Accent") : Btn(admin ? "ظبّطه (محتاج إذن)" : "ظبّطه", apply)), why).M(0, 6, 0, 6);
        }
        int bad = list.Count(t => !t.Done) + (power && !Tweaks.PowerDone ? 1 : 0);
        var undoable = list.Where(Tweaks.CanUndo).ToList();
        return Col(Card(new DockPanel { LastChildFill = false, Children = { T(bad == 0 ? "كله مظبوط" : Lf($"حاجات ممكن تتظبط: {bad}"), 20, bold: true),
                RowOf(bad > 0 ? Btn("ظبّط كله", () => { if (Sure(L("هغيّر الإعدادات اللي مش مظبوطة. القيم القديمة هتتحفظ وتقدر ترجعها. ") + (list.Any(t => t.Card) ? L("النت هيقطع كام ثانية. ") : "") + L("تمام؟"))) { if (power && !Tweaks.PowerDone) Tweaks.Power(false); Do([.. list.Where(t => !t.Done)], false); } }, true) : null,
                    undoable.Count > 0 ? Btn("رجّع كله زي الأول", () => { if (Tweaks.PowerCanUndo && power) Tweaks.Power(true); Do(undoable, true); }).M(8) : null).M(20) } }),
            Card(Col([.. (power ? new[] { Item("خطة الأداء العالي", "المعالج مايبطأش عشان يوفر كهربا. على البطارية هتخلص أسرع.", Tweaks.PowerDone, Tweaks.PowerCanUndo, false, () => Pow(false), () => Pow(true)) } : []),
                .. list.Select(t => Item(t.Title, t.Why, t.Done, Tweaks.CanUndo(t), t.Values.Any(v => v.Machine), () => Do([t], false), () => Do([t], true)))])).M(0, 10));
    }

    bool TryMode(DEVMODE m)
    {
        if (!Display.Set(m)) { Say("الشاشة رفضت الدقة دي."); return false; }
        bool keep = false; int left = 5; Window w = null!; var t = T("", 15);
        var yes = Btn("عجبتني، شغّلها مع اللعبة", () => { keep = true; w.Close(); }, true);
        w = new Window { Owner = this, Title = L("الدقة"), SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen, FlowDirection = Flow, FontFamily = FontFamily, Topmost = true, Content = Col(t, RowOf(yes, Btn(L("لأ"), () => w.Close()).M(8)).M(0, 14)).M(24, 18, 24, 20) }.Res(BackgroundProperty, "Panel");
        void Show() => t.Text = Lf($"الصورة تمام؟ هترجع لوحدها بعد {left} ثانية."); Show();
        var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; tick.Tick += (_, _) => { if (--left <= 0) w.Close(); else Show(); }; tick.Start();
        w.ShowDialog(); tick.Stop(); Display.Restore(); E.Draw(); return keep;
    }

    // ---- ping ----
    string pingHost = "1.1.1.1"; CancellationTokenSource? pinging;
    (string, string, UIElement) PingPage()
    {
        pinging?.Cancel(); pinging = null;
        var card = Tweaks.Card();
        var out1 = T("لسه ما اتقاسش.", 14, "Muted"); var out2 = T("", 14, "Muted"); var graph = new PingGraph { Height = 130, Margin = new(0, 12, 0, 0) };
        Button go = null!; go = Btn("ابدأ القياس", async () =>
        {
            if (pinging != null) { pinging.Cancel(); return; }
            var stop = pinging = new(); ((TextBlock)go.Content).Text = L("وقّف القياس"); graph.Clear();
            var router = card?.GetIPProperties().GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.Address.ToString(); var a = new List<long?>(); var b = new List<long?>();
            while (!stop.IsCancellationRequested && a.Count < 600)
            {
                var both = await Task.WhenAll(One(pingHost), router == null ? Task.FromResult<long?>(null) : One(router));
                a.Add(both[0]); b.Add(both[1]); graph.Add(both[0]);
                out1.Text = L("لحد السيرفر: ") + Sum(a); out2.Text = router == null ? "" : L("لحد الراوتر: ") + Sum(b);
                try { await Task.Delay(500, stop.Token); } catch (OperationCanceledException) { }
            }
            if (pinging == stop) pinging = null; ((TextBlock)go.Content).Text = L("ابدأ القياس");
        }, true);
        static async Task<long?> One(string h) { try { using var p = new System.Net.NetworkInformation.Ping(); var r = await p.SendPingAsync(h, 1500); return r.Status == IPStatus.Success ? r.RoundtripTime : null; } catch (Exception e) when (e is PingException or ArgumentException) { return null; } }
        static string Sum(List<long?> l)
        {
            var ok = l.Where(x => x != null).Select(x => (double)x!.Value).ToList(); int lost = (int)Math.Round(100.0 * (l.Count - ok.Count) / l.Count);
            if (ok.Count == 0) return "مفيش رد.";
            double jit = ok.Count > 1 ? ok.Zip(ok.Skip(1), (x, y) => Math.Abs(x - y)).Average() : 0; return Fix(Lf($"{ok.Average():0} ms في المتوسط، تذبذب {jit:0.0} ms، ضايع {lost}%"));
        }
        return ("البنج", "اعرف التأخير جاي من بيتك ولا من برّه، وظبّط كارت النت.", Col(
            Card(Col(new DockPanel { LastChildFill = false, Children = { Col(T(card?.Description ?? L("مفيش اتصال"), 17, bold: true), T(card == null ? "وصّل النت وافتح الصفحة تاني." : (card.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? L("واي فاي") : L("كابل")) + Fix(Lf($"، {card.Speed / 1_000_000} Mbps")), 13, "Muted")) } },
                RowOf(T("السيرفر", 13, "Muted").M(0, 0, 8), Box(pingHost, s => pingHost = s.Trim(), "عنوان السيرفر"), go.M(8)).M(0, 12), graph, out1.M(0, 8), out2,
                T("لو رقم الراوتر عالي أو بيتذبذب فالمشكلة من الواي فاي عندك. لو الراوتر كويس والسيرفر عالي فالمشكلة من الشركة أو بعد السيرفر.", 13, "Muted").M(0, 8))),
            Head("كارت النت"), TweakList(Tweaks.Ping(), false, "مش لاقي كارت نت أقدر أظبطه.")));
    }

    class PingGraph : FrameworkElement
    {
        readonly List<long?> data = []; public PingGraph() => FlowDirection = FlowDirection.LeftToRight;
        public void Clear() { data.Clear(); InvalidateVisual(); }
        public void Add(long? v) { data.Add(v); if (data.Count > 120) data.RemoveAt(0); InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight; dc.DrawRectangle((Brush)FindResource("Side"), null, new(0, 0, w, h));
            if (data.Count == 0) return;
            double top = Math.Max(50, data.Max() ?? 0) * 1.15, bw = w / 120;
            for (int i = 0; i < data.Count; i++) { double v = data[i] is { } x ? Math.Max(2, x / top * h) : h; dc.DrawRectangle(data[i] == null ? Brushes.IndianRed : (Brush)FindResource("Accent"), null, new(i * bw, h - v, Math.Max(1, bw - 1), v)); }
        }
    }

    // ---- settings ----
    (string, string, UIElement) SettingsPage() => ("الإعدادات", "", Col(
        Head("الأزرار"), Card(Col([.. Config.KeyList.Select(k => (UIElement)Line(k.Title, Key(k.Id))), T("لو الأزرار مش شغالة جوه اللعبة، غالبًا اللعبة شغالة كمسؤول. شغّل البرنامج كمسؤول هو كمان. في اللاب توب ممكن F2 تحتاج Fn.", 13, "Muted").M(0, 8)])),
        Head("اللغة"), Tabs(["English", "العربية"], Arabic ? 1 : 0, i => { Speak(i == 1); E.Touch(); }),
        Head("لون البرنامج"), Tabs([.. Styles.Select(s => s.Name)], Array.FindIndex(Styles, s => s.Name == C.Style), i => { C.Style = Styles[i].Name; ApplyStyle(); E.Touch(); Again(); }),
        Head("طريقة العرض"), Card(T("خلي اللعبة على Borderless أو Windowed Fullscreen من إعداداتها. في Exclusive Fullscreen الكروس هير والزووم مش هيبانوا.")),
        Head("مسموح في لعبتي؟"), Card(T("البرنامج مش بيقرأ اللعبة ولا بيعدل فيها، كله من ويندوز. بس كل لعبة ليها قوانينها، والزووم وDark Boost بالذات ممكن يتمنعوا في بعض الألعاب التنافسية. راجع قوانين لعبتك الأول.")),
        Head("بياناتك"), Card(Col(T("كله محفوظ على جهازك بس. البرنامج مش بيبعت أي حاجة على النت، غير البنج لما تدوس ابدأ القياس.", 14), RowOf(Btn("افتح المجلد", () => { Directory.CreateDirectory(Store.Dir); Process.Start(new ProcessStartInfo(Store.Dir) { UseShellExecute = true }); }), Btn("اقفل البرنامج خالص", () => ((App)Application.Current).Quit()).M(8)).M(0, 10)))));
}
