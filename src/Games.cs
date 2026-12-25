using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Nishan;

public record Installed(string Name, string Exe, string? Picture);

/// Games Steam has installed, read from Steam's own list files.
public static class Games
{
    static List<Installed>? found; static readonly Dictionary<string, string> ids = new(StringComparer.OrdinalIgnoreCase); static string? home;
    public static string? StorePage(string? exe) => exe != null && All.Count > 0 && ids.TryGetValue(exe, out var id) ? "https://store.steampowered.com/app/" + id : null;
    /// The newest picture the person took of this game with Steam's F12.
    public static string? LastShot(string? exe)
    {
        if (exe == null || All.Count == 0 || home == null || !ids.TryGetValue(exe, out var id)) return null;
        try { return Directory.GetDirectories(Path.Combine(home, "userdata")).Select(u => Path.Combine(u, "760", "remote", id, "screenshots")).Where(Directory.Exists).SelectMany(d => new DirectoryInfo(d).GetFiles("*.jpg")).MaxBy(f => f.LastWriteTime)?.FullName; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
    public static List<Installed> All => found ??= Find();
    public static Installed? Of(string? exe) => exe == null ? null : All.FirstOrDefault(g => g.Exe.Equals(exe, StringComparison.OrdinalIgnoreCase));
    static string One(string text, string key) => Regex.Match(text, $"\"{key}\"\\s+\"([^\"]*)\"").Groups[1].Value;

    static List<Installed> Find()
    {
        var list = new List<Installed>();
        if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is not string steam) return list; home = steam;
        try
        {
            foreach (Match lib in Regex.Matches(File.ReadAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf")), "\"path\"\\s+\"([^\"]+)\""))
            {
                var apps = Path.Combine(lib.Groups[1].Value.Replace(@"\\", @"\"), "steamapps"); if (!Directory.Exists(apps)) continue;
                foreach (var f in Directory.GetFiles(apps, "appmanifest_*.acf"))
                {
                    var t = File.ReadAllText(f); var dir = Path.Combine(apps, "common", One(t, "installdir")); string id = One(t, "appid"), name = One(t, "name");
                    if (id == "228980" || !Directory.Exists(dir) || Main(dir) is not { } exe) continue;
                    if (name.StartsWith("appid_")) name = Path.GetFileNameWithoutExtension(exe);
                    var cache = Path.Combine(steam, "appcache", "librarycache", id);
                    ids[exe] = id; list.Add(new(name, exe, Directory.Exists(cache) ? Directory.EnumerateFiles(cache, "*header.jpg", SearchOption.AllDirectories).FirstOrDefault() : null));
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return [.. list.OrderBy(g => g.Name)];
    }

    /// Unity games say it themselves (Game.exe next to Game_Data). Otherwise the biggest program that is not a helper.
    static string? Main(string dir)
    {
        var o = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 5, IgnoreInaccessible = true };
        var exes = Directory.EnumerateFiles(dir, "*.exe", o).Where(f => !Regex.IsMatch(Path.GetFileName(f), "crash|setup|unins|redist|launcher|protected|anticheat|_be\\.|helper|report|install", RegexOptions.IgnoreCase)).ToList();
        return exes.FirstOrDefault(f => Directory.Exists(f[..^4] + "_Data")) ?? exes.MaxBy(f => new FileInfo(f).Length);
    }
}

/// ROB RUN's own settings file. Only values its own menu offers are written, only while the game is closed, and only those values are put back.
public static class GameFile
{
    public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "Kefir", "ROB RUN", "settings");
    static string Backup => Path.Combine(Store.Dir, "robrun-original.json");
    public static string? Find() => Directory.Exists(Folder) ? new DirectoryInfo(Folder).GetFiles("settings_*.dat").MaxBy(f => f.LastWriteTime)?.FullName : null;
    public static bool Fits(Config c) => "ROB RUN".Equals(c.Game, StringComparison.OrdinalIgnoreCase) && Find() != null;

    /// key, name, the value for both presets, and the extra step "most frames" takes (null = same)
    public static readonly (string Key, string Title, string Clear, string? Most, bool Big)[] List =
    [
        ("cast_shadow_setting", "الظلال", "\"disabled\"", null, true), ("additional_lights_setting", "الأنوار الإضافية", "false", null, true),
        ("additional_cast_lights_setting", "ظلال الأنوار", "false", null, true), ("hbao_setting", "تظليل الزوايا (HBAO)", "false", null, true),
        ("screen_space_reflections_setting", "الانعكاسات", "false", null, false), ("depth_of_field", "غباش البعيد", "false", null, false),
        ("motion_blur_setting", "غباش الحركة", "false", null, false), ("lod_bias_setting", "تفاصيل الأجسام", "0.7", null, true),
        ("settings_grass", "العشب", "\"low\"", null, false), ("grass_vibile_distance_factor_setting", "مسافة العشب", "\"low\"", null, false),
        ("render_scale_setting", "دقة الرسم", "1", "0.8", true), ("setting_quality", "المستوى العام", "\"custom\"", null, false),
    ];
    static string Pattern(string key) => $"(?<=\"{key}\":)(\"[^\"]*\"|[^,}}]+)";
    public static string? Value(string text, string key) => Regex.Match(text, Pattern(key)) is { Success: true } m ? m.Value : null;
    public static string Put(string text, string key, string value) => new Regex(Pattern(key)).Replace(text, value.Replace("$", "$$"), 1);
    public static bool Same(string? a, string b) => a == b || double.TryParse(a, System.Globalization.CultureInfo.InvariantCulture, out var x) && double.TryParse(b, System.Globalization.CultureInfo.InvariantCulture, out var y) && Math.Abs(x - y) < .001;
    public static bool CanUndo => File.Exists(Backup);
    /// Empty while the game holds the file.
    public static string Read() { try { return Find() is { } f ? File.ReadAllText(f) : ""; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return ""; } }
    static bool Running => Process.GetProcessesByName("ROB RUN").Length > 0;

    static string? Write(Func<string, string> change)
    {
        if (Running) return "اقفل اللعبة الأول. اللعبة بتكتب إعداداتها وهي بتقفل، فالتغيير هيضيع.";
        if (Find() is not { } f) return "ملف إعدادات اللعبة مش موجود. افتح اللعبة مرة واقفلها وجرب تاني.";
        try { File.WriteAllText(f + ".nishan", change(File.ReadAllText(f))); File.Move(f + ".nishan", f, true); return null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return L("ما قدرتش أكتب ملف الإعدادات: ") + e.Message; }
    }
    public static string? Apply(bool most) => Write(t =>
    {
        if (!CanUndo) { Directory.CreateDirectory(Store.Dir); File.WriteAllText(Backup, JsonSerializer.Serialize(List.Select(l => (l.Key, Value(t, l.Key))).Where(p => p.Item2 != null).ToDictionary(p => p.Key, p => p.Item2))); }
        foreach (var l in List) t = Put(t, l.Key, most ? l.Most ?? l.Clear : l.Clear);
        return t;
    });
    public static string? Undo()
    {
        if (!CanUndo) return null;
        var r = Write(t => { foreach (var (k, v) in JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Backup))!) t = Put(t, k, v); return t; });
        if (r == null) File.Delete(Backup);
        return r;
    }
}

public class Played { public string Game { get; set; } = ""; public DateTime Start { get; set; } public double Minutes { get; set; } public int Clicks { get; set; } public double Aim { get; set; } public double Fps { get; set; } }

/// From the moment the chosen game opens until it closes: what to switch on, what to put back, and what to remember.
public class Session(Engine e)
{
    public int Pid { get; private set; }
    public int Clicks; public double AimMs;
    public event Action<Played>? Finished;
    readonly List<double> fps = []; readonly Dictionary<int, ProcessPriorityClass> calmed = []; readonly List<string> closed = [];
    DateTime start; string name = ""; Setup? before; int beat;
    static readonly string[] Quiet = ["chrome", "msedge", "brave", "opera", "firefox", "OneDrive", "GoogleDriveFS", "Dropbox", "wallpaper32", "wallpaper64", "Lively"];
    /// Never offered for closing: chat, music, game shops, drivers, security, and Windows itself.
    static readonly string[] Keep = ["discord", "spotify", "steam", "steamwebhelper", "epicgameslauncher", "riotclientservices", "explorer", "rtss", "msiafterburner", "nishan", "crosshairpatch", "applicationframehost", "systemsettings", "textinputhost", "taskmgr", "nvidia app", "nvcontainer", "claude"];

    static string FileName => Path.Combine(Store.Dir, "games.json");
    public static List<Played> History() { try { return JsonSerializer.Deserialize<List<Played>>(File.ReadAllText(FileName)) ?? []; } catch (Exception x) when (x is IOException or JsonException) { return []; } }

    public static List<(string Name, string Path, double Mb)> Heavy()
    {
        var l = new List<(string, string, double)>();
        foreach (var g in Process.GetProcesses().GroupBy(p => p.ProcessName))
        {
            double mb = g.Sum(p => p.WorkingSet64) / 1048576.0; var main = g.FirstOrDefault(p => p.MainWindowHandle != 0);
            if (mb < 400 || main == null || Keep.Contains(g.Key.ToLowerInvariant()) || Native.PathOf(main.Id) is not { } path || path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase)) continue;
            l.Add((g.Key, path, mb));
        }
        return [.. l.OrderByDescending(x => x.Item3)];
    }

    /// Four times a second, from the engine.
    public void Watch()
    {
        if (Pid == 0) { if (e.C.Game != null && e.InGame && e.C.Game.Equals(e.ActiveGame, StringComparison.OrdinalIgnoreCase)) Begin(e.ActivePid, e.C.Game); return; }
        if (e.InGame && Rtss.Read(Pid) is { } r) fps.Add(r.Fps);
        if (beat++ % 4 == 0 && !Alive(Pid)) End();
    }
    static bool Alive(int pid) { try { using var p = Process.GetProcessById(pid); return true; } catch (ArgumentException) { return false; } }

    void Begin(int pid, string game)
    {
        Pid = pid; name = game; start = DateTime.Now; Clicks = 0; AimMs = 0; fps.Clear(); var c = e.C;
        if (c.GameRes is { } want && Display.Modes().FirstOrDefault(m => $"{m.Width}x{m.Height}" == want) is { Width: > 0 } mode) { Display.Set(mode); e.Draw(); }
        foreach (var p in Process.GetProcesses())
            try
            {
                if (c.CalmApps && Quiet.Contains(p.ProcessName, StringComparer.OrdinalIgnoreCase) && p.PriorityClass == ProcessPriorityClass.Normal) { p.PriorityClass = ProcessPriorityClass.BelowNormal; calmed[p.Id] = ProcessPriorityClass.Normal; }
                if (c.CloseApps.Count > 0 && p.MainWindowHandle != 0 && Native.PathOf(p.Id) is { } path && c.CloseApps.Contains(path) && p.CloseMainWindow() && !closed.Contains(path)) closed.Add(path);   // asks politely, so unsaved work still gets its question
            }
            catch (Exception x) when (x is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        if (!c.AutoSession) return;
        if (c.Setups.FirstOrDefault(s => s.Name == c.SessionSetup) is { } setup) { before = new() { Shape = c.Current, Colors = c.Colors, ColorsOn = c.ColorsOn, LookName = c.LookName }; Use(setup); }
        c.CrosshairOn = true;
        e.Touch(); e.Notify();
    }
    void Use(Setup s) { e.C.Current = s.Shape.Clone(); e.C.Colors = s.Colors.Clone(); e.C.ColorsOn = s.ColorsOn; e.C.LookName = s.LookName; }

    /// Also called when Nishan closes in the middle of a game.
    public void End()
    {
        if (Pid == 0) return; Pid = 0;
        Display.Restore(); e.Draw();
        foreach (var (id, was) in calmed) try { using var p = Process.GetProcessById(id); p.PriorityClass = was; } catch (Exception x) when (x is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        foreach (var path in closed) if (!Process.GetProcesses().Any(p => p.MainWindowHandle != 0 && Native.PathOf(p.Id) == path)) try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); } catch (System.ComponentModel.Win32Exception) { }
        if (before != null) { Use(before); before = null; }
        calmed.Clear(); closed.Clear(); e.Touch(); e.Notify();
        var played = new Played { Game = name, Start = start, Minutes = (DateTime.Now - start).TotalMinutes, Clicks = Clicks, Aim = AimMs / 60000, Fps = fps.Count > 20 ? fps.Average() : 0 };
        if (played.Minutes < 1) return;
        try { Directory.CreateDirectory(Store.Dir); File.WriteAllText(FileName, JsonSerializer.Serialize(History().TakeLast(199).Append(played))); } catch (IOException) { }
        if (e.C.Recap) Finished?.Invoke(played);
    }
}

/// Files that only take up space. Only files nobody touched for a day, never links, never anything still open.
public static class Cleaner
{
    static string Local(params string[] p) => Path.Combine([Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), .. p]);
    public static readonly (string Title, string Why, bool On, string[] Folders)[] Kinds =
    [
        ("ملفات مؤقتة", "البرامج بتسيبها في فولدر Temp.", true, [Path.GetTempPath()]),
        ("تقارير الأعطال", "ملفات بتتكتب لما برنامج أو لعبة تقع.", true, [Local("CrashDumps"), Local("Microsoft", "Windows", "WER", "ReportArchive"), Local("Microsoft", "Windows", "WER", "ReportQueue")]),
        ("كاش ويندوز القديم", "كاش إنترنت، بيتعمل تاني لوحده.", true, [Local("Microsoft", "Windows", "INetCache")]),
        ("كاش الشيدرز", "DirectX وNVIDIA وAMD. امسحه بعد تحديث التعريف. أول لعبة بعده ممكن تقطّع كام ثانية.", false, [Local("D3DSCache"), Local("NVIDIA", "DXCache"), Local("NVIDIA", "GLCache"), Local("AMD", "DxCache")]),
    ];
    public static IEnumerable<FileInfo> Old(string folder)
    {
        if (!Directory.Exists(folder)) return [];
        var limit = DateTime.Now.AddDays(-1);
        return new DirectoryInfo(folder).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System }).Where(f => f.LastWriteTime < limit && f.CreationTime < limit);
    }
    public static long Size(int kind) => Kinds[kind].Folders.SelectMany(Old).Sum(f => f.Length);
    public static long Clean(int kind) { long n = 0; foreach (var f in Kinds[kind].Folders.SelectMany(Old)) try { long s = f.Length; f.Delete(); n += s; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } return n; }
}

/// Programs that open with Windows, with the same on/off switch Task Manager uses. Nothing is deleted.
public static class Startup
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Say = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public static List<(string Name, string Command, bool On, bool Everyone)> All()
    {
        var l = new List<(string, string, bool, bool)>();
        foreach (var (hive, everyone) in new[] { (Registry.CurrentUser, false), (Registry.LocalMachine, true) })
        {
            using var run = hive.OpenSubKey(Run); using var say = hive.OpenSubKey(Say);
            foreach (var n in run?.GetValueNames().Where(n => n != "") ?? []) l.Add((n, run!.GetValue(n) as string ?? "", say?.GetValue(n) is not byte[] { Length: > 0 } b || b[0] % 2 == 0, everyone));
        }
        return [.. l.OrderBy(x => x.Item1)];
    }
    public static void Set(string name, bool on)
    {
        using var k = Registry.CurrentUser.CreateSubKey(Say); var b = new byte[12]; b[0] = (byte)(on ? 2 : 3);
        if (!on) BitConverter.TryWriteBytes(b.AsSpan(4), DateTime.Now.ToFileTime());
        k.SetValue(name, b, RegistryValueKind.Binary);
    }
}

/// What is inside this computer, and how busy it is.
public static class Pc
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint GetSystemFirmwareTable(uint provider, uint id, byte[]? b, uint n);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    /// Memory sticks from the BIOS table: how many, their total, their speed and their kind.
    public static (int Sticks, double Gb, int Mhz, string Kind) Memory()
    {
        uint n = GetSystemFirmwareTable(0x52534D42, 0, null, 0); if (n < 16) return default;
        var b = new byte[n]; GetSystemFirmwareTable(0x52534D42, 0, b, n); int sticks = 0, mhz = 0; double gb = 0; string kind = "";
        for (int i = 8; i + 4 < b.Length && b[i + 1] >= 4;)
        {
            int len = b[i + 1], end = i + len;
            if (b[i] == 17 && len >= 0x22 && BitConverter.ToUInt16(b, i + 0x0C) is var size and > 0 and < 0xFFFF)
            {
                sticks++; gb += size == 0x7FFF ? BitConverter.ToUInt32(b, i + 0x1C) / 1024.0 : size / 1024.0; mhz = BitConverter.ToUInt16(b, i + 0x20);
                kind = b[i + 0x12] switch { 0x18 => "DDR3", 0x1A => "DDR4", 0x1E => "LPDDR4", 0x22 => "DDR5", 0x23 => "LPDDR5", _ => "" };
            }
            while (end + 1 < b.Length && (b[end] | b[end + 1]) != 0) end++;
            i = end + 2;
        }
        return (sticks, gb, mhz, kind);
    }
    static long lastIdle, lastAll;
    public static int Cpu() { GetSystemTimes(out long i, out long k, out long u); long all = k + u, di = i - lastIdle, da = all - lastAll; lastIdle = i; lastAll = all; return da <= 0 ? 0 : (int)Math.Clamp(100 - 100.0 * di / da, 0, 100); }
    public static (double Used, double All) Ram() { var all = new Microsoft.VisualBasic.Devices.ComputerInfo(); return ((all.TotalPhysicalMemory - all.AvailablePhysicalMemory) / 1073741824.0, all.TotalPhysicalMemory / 1073741824.0); }
    public static string Bios(string name) => Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS", name, "") as string ?? "";
    public static bool Laptop => (System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) == 0;
}
