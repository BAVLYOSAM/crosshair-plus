using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text.Json;
using Microsoft.Win32;

namespace Nishan;

/// One registry value. Merge means the value is a "Key=1;Other=0;" list and only our part changes.
public record Reg(string Key, string Name, object Want, bool Merge = false)
{
    public bool Machine => Key.StartsWith("HKEY_LOCAL_MACHINE");
    public string Id => Key + "|" + Name;
    public object? Now => Registry.GetValue(Key, Name, null);
    public bool Done => Merge ? (Now as string ?? "").Contains((string)Want, StringComparison.OrdinalIgnoreCase) : Now is { } n && n.ToString() == Want.ToString();
    public object Next => !Merge ? Want : string.Concat((Now as string ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Where(p => p.Split('=')[0] != ((string)Want).Split('=')[0]).Select(p => p + ";")) + Want;
}

/// Off and On are the words shown before and after. Choice means it is a matter of taste, so the one-click boost leaves it alone.
public record Tweak(string Id, string Title, string Why, Reg[] Values, bool Restart = false, bool Card = false, string Group = "", string Off = "شغال", string On = "مقفول", bool Choice = false)
{
    public virtual bool Done => Values.All(v => v.Done);
}

/// Windows settings for games. The old value is written down before the first change, so everything can go back.
public static class Tweaks
{
    const string U = @"HKEY_CURRENT_USER\", M = @"HKEY_LOCAL_MACHINE\";
    const string Classes = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
    record Old(bool Existed, string Kind, string? Value);
    public static string UserBackup = Path.Combine(Store.Dir, "windows-original.json");
    static readonly string MachineBackup = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Nishan", "windows-original.json");
    static readonly Guid HighPower = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

    public static List<Tweak> Fps(Config c)
    {
        const string Cv = U + @"Software\Microsoft\Windows\CurrentVersion\", Ads = Cv + "ContentDeliveryManager", Adv = Cv + @"Explorer\Advanced";
        const string Game = "لعبتك", Hands = "الماوس والكيبورد", Screen = "كارت الشاشة والشاشة", Win = "ويندوز";
        var list = new List<Tweak>
        {
            new("mouse", "تسارع الماوس", "نفس حركة الإيد تدي نفس المسافة كل مرة. ده للتصويب، مش بيزود الفريمات.", [new(U + @"Control Panel\Mouse", "MouseSpeed", "0"), new(U + @"Control Panel\Mouse", "MouseThreshold1", "0"), new(U + @"Control Panel\Mouse", "MouseThreshold2", "0")], Group: Hands),
            new("sticky", "رسالة Sticky Keys", "بتطلع وتخرّجك من اللعبة لما تدوس Shift خمس مرات.", [new(U + @"Control Panel\Accessibility\StickyKeys", "Flags", "506")], Restart: true, Group: Hands, Off: "بتطلع", On: "مقفولة"),
            new("windowed", "تحسين الألعاب في Borderless", "تأخير أقل للألعاب اللي شغالة في نافذة أو Borderless.", [new(U + @"Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings", "SwapEffectUpgradeEnable=1;", true)], Group: Screen, Off: "مقفول", On: "شغال"),
            new("hags", "جدولة كارت الشاشة (HAGS)", "ممكن يقلل التأخير. لو حسيت بتقطيع رجّعه.", [new(M + @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2)], Restart: true, Group: Screen, Off: "مقفول", On: "شغال", Choice: true),
            new("dvr", "تسجيل Xbox في الخلفية", "تسجيل Game Bar المستمر بياخد من كارت الشاشة.", [new(U + @"System\GameConfigStore", "GameDVR_Enabled", 0), new(Cv + "GameDVR", "AppCaptureEnabled", 0)], Group: Win),
            new("gamemode", "وضع الألعاب", "ويندوز يدي اللعبة أولوية على البرامج التانية.", [new(U + @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1)], Group: Win, Off: "مقفول", On: "شغال"),
            new("glass", "شفافية ويندوز", "شغل أقل لكارت الشاشة. شكل القوايم هيبقى سادة.", [new(Cv + @"Themes\Personalize", "EnableTransparency", 0)], Group: Win, Off: "شغالة", On: "مقفولة"),
            new("tips", "نصايح وإعلانات ويندوز", "اقتراحات بتنزل وتظهر لوحدها.", [new(Ads, "SoftLandingEnabled", 0), new(Ads, "SilentInstalledAppsEnabled", 0), new(Ads, "SubscribedContent-338388Enabled", 0), new(Ads, "SubscribedContent-338389Enabled", 0)], Group: Win, Off: "شغالة", On: "مقفولة"),
            new("web", "نتايج النت في بحث ويندوز", "البحث يبقى في جهازك بس.", [new(Cv + "Search", "BingSearchEnabled", 0)], Restart: true, Group: Win, Off: "شغالة", On: "مقفولة"),
            new("start", "استنى قبل برامج البداية", "ويندوز بيستنى شوية قبل ما يفتح برامج البداية.", [new(Cv + @"Explorer\Serialize", "StartupDelayInMSec", 0)], Restart: true, Group: Win, Off: "بيستنى", On: "على طول"),
            new("anim", "حركة النوافذ", "النوافذ تفتح وتقفل من غير حركة.", [new(U + @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0")], Restart: true, Group: Win, Off: "شغالة", On: "مقفولة"),
            new("fx", "مؤثرات سطح المكتب", "ظل الأيقونات وحركة شريط المهام.", [new(Adv, "TaskbarAnimations", 0), new(Adv, "ListviewShadow", 0), new(Adv, "ListviewAlphaSelect", 0)], Restart: true, Group: Win, Off: "شغالة", On: "مقفولة", Choice: true),
            new("apps", "برامج المتجر في الخلفية", "ممكن إشعارات بعض البرامج تقف.", [new(Cv + "BackgroundAccessApplications", "GlobalUserDisabled", 1)], Restart: true, Group: Win, Off: "شغالة", On: "مقفولة", Choice: true),
        };
        if (c.GamePath == null) return list;
        list.Insert(0, new("gpu", "كارت الشاشة", "في اللاب توب ويندوز ساعات بيختار كارت Intel الضعيف.", [new(U + @"Software\Microsoft\DirectX\UserGpuPreferences", c.GamePath, "GpuPreference=2;", true)], Group: Game, Off: "تلقائي", On: "الأقوى"));
        var full = new Reg(U + @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", c.GamePath, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE");
        if (full.Now == null || full.Done) list.Add(new("fso", "تحسينات ملء الشاشة", "جرّبها بس لو اللعبة بتقطّع في Fullscreen. مالهاش لازمة في Borderless.", [full], Group: Game, Off: "شغالة", On: "مقفولة", Choice: true));
        return list;
    }

    public static NetworkInterface? Card() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet && CardKey(n.Id) != null && n.GetIPProperties().GatewayAddresses.Count > 0)
        .OrderBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 0 : 1).FirstOrDefault();

    /// Driver settings live under a numbered key; the adapter id says which. Virtual cards (VPN, VMware) have no PCI or USB device behind them.
    static string? CardKey(string id)
    {
        using var root = Registry.LocalMachine.OpenSubKey(Classes);
        foreach (var n in root?.GetSubKeyNames() ?? [])
        {
            if (n.Length != 4 || !int.TryParse(n, out _)) continue;
            using var k = root!.OpenSubKey(n);
            if (id.Equals(k?.GetValue("NetCfgInstanceId") as string, StringComparison.OrdinalIgnoreCase))
                return (k!.GetValue("DeviceInstanceID") as string ?? "").StartsWith("ROOT", StringComparison.OrdinalIgnoreCase) || (k.GetValue("MatchingDeviceId") as string ?? "") is var m && !m.StartsWith("pci", StringComparison.OrdinalIgnoreCase) && !m.StartsWith("usb", StringComparison.OrdinalIgnoreCase) ? null : n;
        }
        return null;
    }

    public static List<Tweak> Ping()
    {
        var list = new List<Tweak>();
        if (Card() is not { } card || CardKey(card.Id) is not { } key) return list;
        var path = M + Classes + "\\" + key;
        using var declared = Registry.LocalMachine.OpenSubKey(Classes + "\\" + key + @"\Ndi\params");
        void Add(string id, string name, string want, string title, string why)
        {
            using var p = declared?.OpenSubKey(name);      // only what this very driver offers, with a value it lists
            using var e = p?.OpenSubKey("enum");
            if (p != null && (e == null || e.GetValueNames().Contains(want))) list.Add(new(id, title, why, [new(path, name, want)], Card: true));
        }
        Add("coalesce", "*PacketCoalescing", "0", "وقف تجميع الباكتات", "الكارت بيستنى يجمع كذا باكت سوا عشان يوفر بطارية.");
        Add("mimo", "MIMOPowerSaveMode", "3", "الهوائيات شغالة على طول", "من غير توفير طاقة، يبقى مفيش وقت بيضيع في الصحيان.");
        Add("roam", "RoamAggressiveness", "0", "ماتدورش على شبكة تانية", "البحث عن راوتر تاني وقت اللعب بيعمل قفزات في البنج.");
        Add("band", "RoamingPreferredBandType", "2", "فضّل 5GHz", "زحمة وتداخل أقل من 2.4GHz لو الراوتر قريب.");
        Add("eee", "*EEE", "0", "قفل توفير طاقة الكابل", "كارت الشبكة السلكي بينام بين الباكتات.");
        Add("green", "EnableGreenEthernet", "0", "قفل Green Ethernet", "توفير طاقة بيزود التأخير في كروت Realtek.");
        list.Add(new("nagle", "ابعت الباكت فورًا", "بيفيد الألعاب اللي بتستخدم TCP بس. ألعاب UDP مش هتفرق معاها.",
            [new(M + @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + card.Id, "TcpAckFrequency", 1), new(M + @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + card.Id, "TCPNoDelay", 1)], Restart: true));
        return list;
    }

    static Dictionary<string, Old> ReadBackup(string file) { try { return JsonSerializer.Deserialize<Dictionary<string, Old>>(File.ReadAllText(file)) ?? []; } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return []; } }
    static void WriteBackup(string file, Dictionary<string, Old> b) { Directory.CreateDirectory(Path.GetDirectoryName(file)!); File.WriteAllText(file, JsonSerializer.Serialize(b)); }

    public static bool CanUndo(Tweak t) { var u = ReadBackup(UserBackup); var m = ReadBackup(MachineBackup); return t.Values.Any(v => (v.Machine ? m : u).ContainsKey(v.Id)); }

    /// Writes (or puts back) the values this process is allowed to touch.
    public static void Write(IEnumerable<Reg> values, bool undo, bool machine)
    {
        var file = machine ? MachineBackup : UserBackup; var old = ReadBackup(file);
        foreach (var v in values.Where(v => v.Machine == machine))
        {
            var (hive, sub) = (machine ? Registry.LocalMachine : Registry.CurrentUser, v.Key[(v.Key.IndexOf('\\') + 1)..]);
            using var k = hive.CreateSubKey(sub);
            if (undo)
            {
                if (!old.Remove(v.Id, out var o)) continue;
                if (!o.Existed) k.DeleteValue(v.Name, false);
                else if (o.Kind == "DWord") k.SetValue(v.Name, int.Parse(o.Value!), RegistryValueKind.DWord);
                else k.SetValue(v.Name, o.Value!, RegistryValueKind.String);
                WriteBackup(file, old);
            }
            else if (!v.Done)
            {
                var now = k.GetValue(v.Name);
                if (!old.ContainsKey(v.Id)) { old[v.Id] = new(now != null, now is int ? "DWord" : "String", now?.ToString()); WriteBackup(file, old); }   // written down before it is changed
                k.SetValue(v.Name, v.Next, v.Want is int ? RegistryValueKind.DWord : RegistryValueKind.String);
            }
        }
    }

    /// Returns null when it worked, or what to tell the person.
    public static string? Run(IReadOnlyList<Tweak> list, bool undo)
    {
        try
        {
            Write(list.SelectMany(t => t.Values), undo, false);
            if (list.Any(t => t.Id == "mouse")) ApplyMouse();
            var admin = list.Where(t => t.Values.Any(v => v.Machine)).ToList();
            if (admin.Count == 0) return null;
            var info = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
            foreach (var a in new[] { "--windows", undo ? "undo" : "apply" }.Concat(admin.Select(t => t.Id))) info.ArgumentList.Add(a);
            using var p = Process.Start(info)!;
            p.WaitForExit();
            return p.ExitCode == 0 ? null : "ويندوز رفض جزء من التغيير. اللي اتغير تقدر ترجعه من زرار الرجوع.";
        }
        catch (Win32Exception e) when (e.NativeErrorCode == 1223) { return "إنت رفضت إذن ويندوز، فالإعدادات اللي محتاجاه ما اتغيرتش."; }
        catch (Exception e) when (e is Win32Exception or IOException or UnauthorizedAccessException or System.Security.SecurityException) { return L("التغيير ما كملش: ") + e.Message; }
    }

    /// The elevated copy. It only takes names from our own list, never a path from outside.
    public static int Elevated(string[] args)
    {
        try
        {
            bool undo = args[0] == "undo";
            var list = Fps(new Config()).Concat(Ping()).Where(t => args.Skip(1).Contains(t.Id)).ToList();
            Write(list.SelectMany(t => t.Values), undo, true);
            if (list.Any(t => t.Card) && Card() is { } card)
            {
                var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe")) { CreateNoWindow = true };
                foreach (var a in new[] { "-NoProfile", "-Command", $"Restart-NetAdapter -Name '{card.Name.Replace("'", "''")}' -Confirm:$false" }) info.ArgumentList.Add(a);
                Process.Start(info)!.WaitForExit(30000);
            }
            return 0;
        }
        catch (Exception) { return 1; }
    }

    /// Everything this app ever changed in the person's own settings, also for games that are not picked any more.
    public static List<Reg> Left() => [.. ReadBackup(UserBackup).Keys.Select(k => new Reg(k[..k.LastIndexOf('|')], k[(k.LastIndexOf('|') + 1)..], 0))];
    public static bool AnyLeft => ReadBackup(UserBackup).Count > 0 || PowerCanUndo || Fps(new()).Any(CanUndo);
    public static string? UndoAll()
    {
        try { Write(Left(), true, false); ApplyMouse(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return L("الرجوع ما كملش: ") + e.Message; }
        var admin = Fps(new()).Where(t => t.Values.Any(v => v.Machine) && CanUndo(t)).ToList();
        return (admin.Count > 0 ? Run(admin, true) : null) ?? (PowerCanUndo ? Power(true) : null);
    }

    static void ApplyMouse()
    {
        int V(string n) => int.TryParse(Registry.GetValue(U + @"Control Panel\Mouse", n, "0") as string, out int v) ? v : 0;
        Native.SystemParametersInfo(4, 0, [V("MouseThreshold1"), V("MouseThreshold2"), V("MouseSpeed")], 0);
    }

    // The power plan is not a registry value, so it has its own pair.
    static Guid Plan() { if (Native.PowerGetActiveScheme(IntPtr.Zero, out var p) != 0) return Guid.Empty; var g = System.Runtime.InteropServices.Marshal.PtrToStructure<Guid>(p); Native.LocalFree(p); return g; }
    static string PlanFile => Path.Combine(Store.Dir, "power-original.txt");
    public static bool PowerDone => Plan() == HighPower;
    public static bool PowerCanUndo => File.Exists(PlanFile);
    public static string? Power(bool undo)
    {
        var g = HighPower;
        if (undo) { if (!File.Exists(PlanFile) || !Guid.TryParse(File.ReadAllText(PlanFile), out g)) return "مفيش خطة طاقة قديمة محفوظة."; }
        else if (!File.Exists(PlanFile)) { Directory.CreateDirectory(Store.Dir); File.WriteAllText(PlanFile, Plan().ToString()); }
        if (Native.PowerSetActiveScheme(IntPtr.Zero, ref g) != 0) { if (!undo) File.Delete(PlanFile); return "خطة الأداء العالي مش موجودة على الجهاز ده."; }
        if (undo) File.Delete(PlanFile);
        return null;
    }
}
