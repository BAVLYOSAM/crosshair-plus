using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Nishan;

public record struct Px(int X, int Y, string C);

public class Crosshair
{
    public string Name { get; set; } = "كروس هير";
    public string Color { get; set; } = "#00FF00";
    public double Opacity { get; set; } = 100;
    public double Size { get; set; } = 100;      // percent, 50..400
    public double Rotation { get; set; }
    public double Outline { get; set; } = 1;
    public double Neon { get; set; }             // 0..100
    public double NeonSpread { get; set; } = 6;
    public string? NeonColor { get; set; }

    public bool Arms { get; set; } = true;
    public bool NoTop { get; set; }              // T shape
    public double LenH { get; set; } = 6;
    public double LenV { get; set; } = 6;
    public double Thick { get; set; } = 2;
    public double Gap { get; set; } = 3;
    public bool Outer { get; set; }
    public double OuterLen { get; set; } = 3;
    public double OuterGap { get; set; } = 12;

    public bool Dot { get; set; }
    public double DotSize { get; set; } = 2;
    public bool DotRound { get; set; }
    public bool Circle { get; set; }
    public double CircleR { get; set; } = 10;
    public double CircleThick { get; set; } = 1;
    public int CircleParts { get; set; }         // 0 = full ring
    public bool Square { get; set; }
    public bool Diamond { get; set; }
    public bool Corners { get; set; }
    public double FrameSize { get; set; } = 10;
    public double FrameThick { get; set; } = 1;
    public bool Chevron { get; set; }
    public double ChevronSize { get; set; } = 7;

    public List<Px> Pixels { get; set; } = [];
    public string? Text { get; set; }
    public double TextSize { get; set; } = 12;
    public double TextOffset { get; set; } = 22;
    public string? Image { get; set; }           // file inside Store.Images
    public double ImageSize { get; set; } = 48;
    public Crosshair? Second { get; set; }

    public Crosshair Clone() => JsonSerializer.Deserialize<Crosshair>(JsonSerializer.Serialize(this))!;

    public Crosshair Normalize(bool nested = false)
    {
        static double C(double v, double lo, double hi) => ColorSettings.C(v, lo, hi, lo);
        Name = string.IsNullOrWhiteSpace(Name) ? "كروس هير" : Name.Length > 40 ? Name[..40] : Name;
        Color = Hex(Color) ?? "#00FF00"; NeonColor = Hex(NeonColor);
        Opacity = C(Opacity, 5, 100); Size = C(Size, 50, 400); Rotation = C(Rotation, -180, 180); Outline = C(Outline, 0, 4);
        Neon = C(Neon, 0, 100); NeonSpread = C(NeonSpread, 1, 20);
        LenH = C(LenH, 0, 60); LenV = C(LenV, 0, 60); Thick = C(Thick, 1, 20); Gap = C(Gap, 0, 60); OuterLen = C(OuterLen, 0, 40); OuterGap = C(OuterGap, 0, 80);
        DotSize = C(DotSize, 1, 30); CircleR = C(CircleR, 2, 80); CircleThick = C(CircleThick, 1, 12); CircleParts = Math.Clamp(CircleParts, 0, 12);
        FrameSize = C(FrameSize, 2, 80); FrameThick = C(FrameThick, 1, 12); ChevronSize = C(ChevronSize, 2, 60);
        Pixels = [.. (Pixels ?? []).Where(p => Math.Abs(p.X) <= 16 && Math.Abs(p.Y) <= 16 && Hex(p.C) != null).Take(33 * 33)];
        Text = string.IsNullOrWhiteSpace(Text) ? null : Text.Length > 40 ? Text[..40] : Text;
        TextSize = C(TextSize, 6, 60); TextOffset = C(TextOffset, -150, 150); ImageSize = C(ImageSize, 8, 256);
        if (Image != null) Image = Path.GetFileName(Image);   // never a path that leaves our folder
        Second = nested ? null : Second?.Normalize(true);
        return this;
    }
    public static string? Hex(string? s) => s != null && Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}$") ? s.ToUpperInvariant() : null;
}

public class NamedColors { public string Name { get; set; } = ""; public ColorSettings Colors { get; set; } = new(); }
public class ZoomLevel { public double Factor { get; set; } = 2; public string? Key { get; set; } public string? Key2 { get; set; } public int Mode { get; set; } }   // 0 off, 1 while held, 2 one press to open and a second press to close

/// Everything about the zoom and Dark Boost. One for all games, plus one for each game that wants its own.
public class ZoomSet
{
    public bool On { get; set; }
    public List<ZoomLevel> Levels { get; set; } = [new() { Factor = 2, Mode = 1, Key = "Mouse 5" }, new() { Factor = 4 }, new() { Factor = 8 }];
    public bool Smooth { get; set; } = true;
    public double Time { get; set; } = .16;      // seconds
    public double Wait { get; set; }             // a tap shorter than this opens nothing
    public string? KeyIn { get; set; }
    public string? KeyOut { get; set; }
    public string? KeyBack { get; set; }
    public string? KeyFollow { get; set; }
    public double Step { get; set; } = .5;
    public bool Wheel { get; set; }
    public bool Keep { get; set; } = true;
    public int Mouse { get; set; }               // 0 normal, 1 as slow as the zoom is strong, 2 MouseSpeed
    public double MouseSpeed { get; set; } = 50;

    public int Shape { get; set; }               // 0 round, 1 square, 2 wide, 3 whole screen
    public double Size { get; set; } = 320;
    public double Alpha { get; set; } = 100;
    public string Ring { get; set; } = "#000000";
    public double RingSize { get; set; } = 3;
    public bool Soft { get; set; } = true;
    public bool Light { get; set; }              // fewer pictures per second inside the zoom
    public int Reticle { get; set; }
    public bool ShowCross { get; set; } = true;
    public int Filter { get; set; }
    public int Place { get; set; }               // 0 centre, 1 top right, 2 top left, 3 bottom right, 4 bottom left, 5 X and Y, 6 follows the mouse
    public double X { get; set; } = .5;
    public double Y { get; set; } = .5;

    public bool Dark { get; set; }
    public string? DarkKey { get; set; }
    public string? DarkKey2 { get; set; }
    public bool DarkToggle { get; set; }
    public double DarkForce { get; set; } = 60;
    public int DarkTint { get; set; }
    public double DarkTime { get; set; } = .16;

    public ZoomSet Clone() => JsonSerializer.Deserialize<ZoomSet>(JsonSerializer.Serialize(this))!;
    public ZoomSet Normalize()
    {
        static double C(double v, double lo, double hi, double bad) => ColorSettings.C(v, lo, hi, bad);
        Levels = [.. (Levels ?? []).Where(x => x != null).Take(3)]; while (Levels.Count < 3) Levels.Add(new() { Factor = 4 });
        foreach (var l in Levels) { l.Factor = C(l.Factor, 1.2, 10, 2); l.Mode = Math.Clamp(l.Mode, 0, 2); }
        Time = C(Time, .02, 1, .16); Wait = C(Wait, 0, 1, 0); Step = C(Step, .1, 2, .5); Mouse = Math.Clamp(Mouse, 0, 2); MouseSpeed = C(MouseSpeed, 5, 100, 50);
        Shape = Math.Clamp(Shape, 0, 3); Size = C(Size, 120, 1000, 320); Alpha = C(Alpha, 20, 100, 100); Ring = Crosshair.Hex(Ring) ?? "#000000"; RingSize = C(RingSize, 0, 12, 3);
        Reticle = Math.Clamp(Reticle, 0, 6); Filter = Math.Clamp(Filter, 0, Lens.Filters.Length - 1); Place = Math.Clamp(Place, 0, 6); X = C(X, 0, 1, .5); Y = C(Y, 0, 1, .5);
        DarkForce = C(DarkForce, 10, 100, 60); DarkTint = Math.Clamp(DarkTint, 0, ColorMath.DarkTints.Length - 1); DarkTime = C(DarkTime, .02, 1, .16);
        return this;
    }
}
public class GameCross { public Crosshair Shape { get; set; } = new(); public int X { get; set; } public int Y { get; set; } }
public class Weapon { public string? Key { get; set; } public Crosshair? Shape { get; set; } }
public class Setup { public string Name { get; set; } = ""; public Crosshair Shape { get; set; } = new(); public ColorSettings Colors { get; set; } = new(); public bool ColorsOn { get; set; } public string LookName { get; set; } = ""; }

public class Config
{
    public bool Arabic { get; set; }             // English unless picked
    public string Style { get; set; } = "دهبي";
    public Crosshair Current { get; set; } = new() { Name = "كروس كلاسيك" };
    public bool CrosshairOn { get; set; } = true;
    public bool CrosshairOnlyInGame { get; set; }
    public int OffsetX { get; set; }
    public int OffsetY { get; set; }
    public List<Crosshair> Mine { get; set; } = [];

    public string? Game { get; set; }            // process name; null = any fullscreen game
    public string? GamePath { get; set; }
    public bool Everywhere { get; set; }         // colours, zoom and Dark Boost on the desktop too

    public bool ColorsOn { get; set; }
    public ColorSettings Colors { get; set; } = new();
    public string LookName { get; set; } = "Natural";
    public int LookSet { get; set; } = 3;        // which edition of the ready looks the saved numbers come from
    public List<NamedColors> MyLooks { get; set; } = [];
    public List<string> Favourites { get; set; } = [];
    public Dictionary<string, NamedColors> PerGame { get; set; } = [];

    public ZoomSet Zoom { get; set; } = new();
    public Dictionary<string, ZoomSet> ZoomFor { get; set; } = [];       // process name of the game
    public Dictionary<string, GameCross> CrossFor { get; set; } = [];

    public bool WeaponsOn { get; set; }
    public List<Weapon> Weapons { get; set; } = [.. Enumerable.Range(1, 5).Select(i => new Weapon { Key = i.ToString() })];
    public int OnAim { get; set; }               // 0 nothing, 1 hide, 2 AimShape
    public Crosshair? AimShape { get; set; }
    public int? ShotAnim { get; set; }           // 0 nothing, 1 opens up, 2 jumps, 3 flashes white
    public double ShotKick { get; set; }         // how strong, 0..100
    public double MoveSpread { get; set; }       // 0..100
    public bool CenterOnWindow { get; set; }     // the middle of the game's window instead of the screen
    public bool AdaptColor { get; set; }
    public bool ShotAlways { get; set; }         // also while the mouse pointer shows
    public string? ShotFile { get; set; }        // the person's own sound, in the sounds folder
    public bool ShotSound { get; set; }
    public int ShotKind { get; set; }
    public double ShotVolume { get; set; } = 40;
    public double ShotRate { get; set; }         // shots per second while held, 0 = single

    public bool FpsCounter { get; set; }
    public bool HudLow { get; set; } = true;     // the slowest 1% next to the average
    public int HudCorner { get; set; }           // 0 top left, 1 top right, 2 bottom left, 3 bottom right
    public int HudSize { get; set; } = 1;
    public int HudColor { get; set; }

    public string? GameRes { get; set; }         // "1440x1080" while the game is open
    public bool CalmApps { get; set; }
    public List<string> CloseApps { get; set; } = [];
    public bool AutoSession { get; set; }
    public string? SessionSetup { get; set; }
    public bool Recap { get; set; } = true;
    public List<Setup> Setups { get; set; } = [];

    public Dictionary<string, string?> Keys { get; set; } = [];
    public static readonly (string Id, string Title, string? Default)[] KeyList =
    [
        ("toggle", "إظهار وإخفاء الكروس هير", "Ctrl+Alt+C"), ("panel", "فتح البرنامج فوق اللعبة", "F2"),
        ("colors", "تشغيل وقفل الألوان", null), ("next", "المود المفضل اللي بعده", null), ("compare", "شوف قبل وبعد (وإنت دايس)", null),
        ("fps", "إظهار وإخفاء عداد الفريمات", null),
    ];

    public Config Normalize()
    {
        Current = (Current ?? new()).Normalize(); Colors = (Colors ?? new()).Normalize(); AimShape = AimShape?.Normalize();
        Mine = [.. (Mine ?? []).Where(x => x != null).Select(x => x.Normalize())];
        MyLooks = [.. (MyLooks ?? []).Where(x => x?.Colors != null)]; foreach (var l in MyLooks) l.Colors.Normalize();
        static Dictionary<string, T> Ours<T>(Dictionary<string, T>? d, Func<T, bool> good) { var r = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase); foreach (var (k, v) in d ?? []) if (v != null && good(v)) r[k] = v; return r; }   // game names do not care about capitals
        PerGame = Ours(PerGame, p => p.Colors != null); foreach (var g in PerGame.Values) g.Colors.Normalize();
        Setups = [.. (Setups ?? []).Where(x => x?.Shape != null && x.Colors != null)]; foreach (var s in Setups) { s.Shape.Normalize(); s.Colors.Normalize(); }
        Favourites ??= []; Keys ??= []; CloseApps ??= []; HudCorner = Math.Clamp(HudCorner, 0, 3); HudSize = Math.Clamp(HudSize, 0, 2); HudColor = Math.Clamp(HudColor, 0, 4);
        foreach (var k in KeyList) Keys.TryAdd(k.Id, k.Default);
        Zoom = (Zoom ?? new()).Normalize(); ZoomFor = Ours(ZoomFor, _ => true); foreach (var z in ZoomFor.Values) z.Normalize();
        CrossFor = Ours(CrossFor, p => p.Shape != null); foreach (var g in CrossFor.Values) { g.Shape.Normalize(); g.X = Math.Clamp(g.X, -500, 500); g.Y = Math.Clamp(g.Y, -500, 500); }
        Weapons = [.. (Weapons ?? []).Where(x => x != null).Take(5)]; while (Weapons.Count < 5) Weapons.Add(new());
        foreach (var w in Weapons) w.Shape?.Normalize();
        if (ShotAnim == null) { ShotAnim = ShotKick > 0 ? 1 : 0; if (ShotKick == 0) ShotKick = 50; }
        ShotAnim = Math.Clamp(ShotAnim.Value, 0, 3); if (ShotFile != null) ShotFile = Path.GetFileName(ShotFile);
        OnAim = Math.Clamp(OnAim, 0, 2); ShotKick = ColorSettings.C(ShotKick, 0, 100); MoveSpread = ColorSettings.C(MoveSpread, 0, 100);
        ShotKind = Math.Clamp(ShotKind, ShotFile == null ? 0 : -1, Nishan.ShotSound.Kinds.Length - 1); ShotVolume = ColorSettings.C(ShotVolume, 0, 100, 40); ShotRate = ColorSettings.C(ShotRate, 0, 15);
        OffsetX = Math.Clamp(OffsetX, -500, 500); OffsetY = Math.Clamp(OffsetY, -500, 500);
        return this;
    }
}

public static class Store
{
    public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nishan");
    public static string Images => Path.Combine(Dir, "images");
    static string FileName => Path.Combine(Dir, "config.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static Config Load()
    {
        try { return (Upgrade(File.ReadAllText(FileName)) ?? new()).Normalize(); }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return new Config().Normalize(); }
        catch (JsonException) { File.Copy(FileName, FileName + ".broken", true); return new Config().Normalize(); }
    }

    /// Before 25 December the zoom settings sat loose in the file; now they live together under "Zoom".
    public static Config? Upgrade(string text)
    {
        var j = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
        if (!j.ContainsKey("Zoom") && j.ContainsKey("Zooms"))
        {
            var z = new System.Text.Json.Nodes.JsonObject(); bool press = j["ZoomToggle"]?.GetValue<bool>() == true;
            foreach (var (old, now) in new[] { ("ZoomOn", "On"), ("ZoomSmooth", "Smooth"), ("ZoomSize", "Size"), ("ZoomPlace", "Place"), ("Zooms", "Levels"), ("DarkOn", "Dark"), ("DarkToggle", "DarkToggle"), ("DarkForce", "DarkForce") }) if (j[old] is { } v) z[now] = v.DeepClone();
            if (j["ZoomRound"]?.GetValue<bool>() == false) z["Shape"] = 1;
            if (j["Keys"]?["dark"] is { } key) z["DarkKey"] = key.DeepClone();
            foreach (var l in z["Levels"] as System.Text.Json.Nodes.JsonArray ?? []) if (l?["Key"] != null) l["Mode"] = press ? 2 : 1;
            j["Zoom"] = z;
        }
        var c = j.Deserialize<Config>();
        int set = j["LookSet"]?.GetValue<int>() ?? 1;
        if (c != null && set < 3)      // some looks got new numbers (2) and a new starting strength (3): a saved one takes them once, and keeps a strength the person chose
        {
            ColorSettings Fresh(string name, ColorSettings s) { if (s == null || Looks.All.FirstOrDefault(l => l.Name == name)?.Colors.Clone() is not { } now) return s!; if (set == 2) { if (s.Strength == 50 && now.Strength == 75) s.Strength = 75; return s; } if (s.Strength != 100) now.Strength = s.Strength; return now; }
            c.Colors = Fresh(c.LookName, c.Colors); foreach (var s in c.Setups ?? []) if (s != null) s.Colors = Fresh(s.LookName, s.Colors); foreach (var p in c.PerGame?.Values.ToList() ?? []) if (p != null) p.Colors = Fresh(p.Name, p.Colors);
            c.LookSet = 3;
        }
        return c;
    }

    public static void Save(Config c)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(c, Json));
        File.Move(FileName + ".tmp", FileName, true);   // a crash mid-write never eats the old settings
    }
}

/// Share codes: a prefix that says what is inside, then the settings that differ from default, squeezed.
public static class Codes
{
    static readonly Dictionary<Type, string> Prefix = new() { [typeof(Crosshair)] = "NSH-", [typeof(ColorSettings)] = "NSC-", [typeof(ZoomSet)] = "NSZ-" };

    public static string Write<T>(T value) where T : new()
    {
        var plain = JsonSerializer.SerializeToNode(new T())!.AsObject();
        var mine = JsonSerializer.SerializeToNode(value)!.AsObject();
        foreach (var p in plain) if (System.Text.Json.Nodes.JsonNode.DeepEquals(p.Value, mine[p.Key])) mine.Remove(p.Key);
        mine.Remove("Image"); (mine["Second"] as System.Text.Json.Nodes.JsonObject)?.Remove("Image");   // pictures stay on this PC
        using var ms = new MemoryStream();
        using (var z = new DeflateStream(ms, CompressionLevel.SmallestSize)) z.Write(Encoding.UTF8.GetBytes(mine.ToJsonString()));
        return Prefix[typeof(T)] + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static T? Read<T>(string? code) where T : class
    {
        code = code?.Trim();
        if (code == null || code.Length > 20000 || !code.StartsWith(Prefix[typeof(T)])) return null;
        try
        {
            var b = code[4..].Replace('-', '+').Replace('_', '/');
            using var z = new DeflateStream(new MemoryStream(Convert.FromBase64String(b.PadRight((b.Length + 3) / 4 * 4, '='))), CompressionMode.Decompress);
            var buf = new byte[200_000];
            int n = z.ReadAtLeast(buf, buf.Length, false);
            if (n == buf.Length) return null;
            var v = JsonSerializer.Deserialize<T>(buf.AsSpan(0, n));
            if (v is Crosshair c) { c.Image = null; c.Normalize(); }
            if (v is ColorSettings s) s.Normalize();
            if (v is ZoomSet x) x.Normalize();
            return v;
        }
        catch (Exception e) when (e is FormatException or InvalidDataException or JsonException) { return null; }
    }
}
