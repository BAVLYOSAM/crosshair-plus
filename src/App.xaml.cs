using System.Windows;

namespace Nishan;

public partial class App : Application
{
    Engine? engine; System.Windows.Forms.NotifyIcon? tray; Mutex? single; MainWindow? window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length > 2 && e.Args[0] == "--windows") { Shutdown(Tweaks.Elevated(e.Args[1..])); return; }
        if (e.Args.Length > 2 && e.Args[0] == "--nvidia") { Shutdown(Nv.Elevated(e.Args[1..])); return; }
        if (e.Args.Length > 1 && e.Args[0] == "--selftest") { Shutdown(SelfTest.Run(e.Args[1])); return; }
        if (e.Args.Length > 0 && e.Args[0] == "--fake-game") { LiveTest.FakeGame(); return; }
        if (e.Args.Length > 1 && e.Args[0] == "--live") { LiveTest.Run(e.Args[1]); return; }
        if (e.Args.Length > 1 && e.Args[0] == "--shot") { try { SelfTest.Shoot(e.Args[1], e.Args.ElementAtOrDefault(2), e.Args.ElementAtOrDefault(3) == "ar"); Shutdown(0); } catch (Exception x) { File.WriteAllText(Path.Combine(e.Args[1], "crash.txt"), x.ToString()); Shutdown(1); } return; }

        single = new Mutex(true, "Nishan-one-window", out bool first);
        var wake = new EventWaitHandle(false, EventResetMode.AutoReset, "Nishan-show");
        if (!first)
        {
            // the version from before the new name holds the same lock, and would only show its own window
            if (System.Diagnostics.Process.GetProcessesByName("Nishan").Any(p => p.Id != Environment.ProcessId) && Path.GetFileNameWithoutExtension(Environment.ProcessPath) != "Nishan") MessageBox.Show("The old version, Nishan, is still running.\nRight-click its icon near the clock, choose Quit, then open Crosshair + again.", "Crosshair +"); else wake.Set();
            Shutdown(0); return;
        }

        engine = new Engine(Store.Load());
        SessionEnding += (_, _) => engine.Stop();
        DispatcherUnhandledException += (_, x) =>
        {
            Screen.Reset(); Pointer.Restore();     // whatever broke, the screen goes back to normal first
            Directory.CreateDirectory(Store.Dir); File.AppendAllText(Path.Combine(Store.Dir, "errors.txt"), $"{DateTime.Now}\n{x.Exception}\n\n");
            MessageBox.Show(L("حصلت مشكلة ورجّعت ألوان الشاشة لأصلها.\n\n") + x.Exception.Message, "Crosshair +");
            x.Handled = true;
        };
        engine.Start();
        window = new MainWindow(engine);
        window.Show();
        ThreadPool.RegisterWaitForSingleObject(wake, (_, _) => Dispatcher.BeginInvoke(window.Front), null, -1, false);

        using var ico = GetResourceStream(new Uri("logo.ico", UriKind.Relative)).Stream;
        tray = new() { Icon = new System.Drawing.Icon(ico), Text = "Crosshair +", Visible = true, ContextMenuStrip = new() };
        tray.ContextMenuStrip.Items.Add("افتح Crosshair +‎", null, (_, _) => window.Front());
        tray.ContextMenuStrip.Items.Add("اقفل البرنامج", null, (_, _) => Quit());
        tray.ContextMenuStrip.Opening += (_, _) => { tray.ContextMenuStrip.Items[0].Text = L("افتح Crosshair +‎"); tray.ContextMenuStrip.Items[1].Text = L("اقفل البرنامج"); };
        tray.MouseClick += (_, a) => { if (a.Button == System.Windows.Forms.MouseButtons.Left) window.Front(); };
    }

    public void Quit() { Display.Restore(); engine?.Stop(); if (tray != null) tray.Visible = false; Shutdown(0); }
}
