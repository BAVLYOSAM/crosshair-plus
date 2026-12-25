using System.Runtime.InteropServices;
using System.Text.Json;

namespace Nishan;

/// Per-game settings in the NVIDIA driver, through NVIDIA's public NVAPI. Old values are written down first. The game and its files are never opened.
public static unsafe class Nv
{
    // ids and values from NVIDIA's own NvApiDriverSettings.h
    public const uint Lod = 0x00738E8F, AutoLod = 0x00638E8F, Replay = 0x10D48A85, Power = 0x1057EB71, Quality = 0x00CE2691, Vsync = 0x00A879CF, Ahead = 0x007BA09E, Limit = 0x10835002;
    public static readonly Dictionary<uint, uint> MaxSpeed = new() { [Power] = 1, [Quality] = 0x14, [Vsync] = 0x08416747 };
    public static readonly uint[] PotatoIds = [Lod, AutoLod, Replay];
    /// The bias is in eighths of a mip level: 1.5, 3 and 6 levels blurrier.
    public static Dictionary<uint, uint> Potato(int level) => new() { [Lod] = new uint[] { 12, 24, 48 }[level], [AutoLod] = 0, [Replay] = 8 };

    class Old { public bool Created { get; set; } public Dictionary<uint, uint?> Values { get; set; } = []; }
    static string Backup => Path.Combine(Store.Dir, "nvidia-original.json");
    static Dictionary<string, Old> Load() { try { return JsonSerializer.Deserialize<Dictionary<string, Old>>(File.ReadAllText(Backup)) ?? []; } catch (Exception e) when (e is IOException or JsonException) { return []; } }
    static void Keep(Dictionary<string, Old> b) { Directory.CreateDirectory(Store.Dir); File.WriteAllText(Backup + ".tmp", JsonSerializer.Serialize(b)); File.Move(Backup + ".tmp", Backup, true); }

    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)] static extern nint Query(uint id);
    static bool? ready;
    public static bool Available { get { try { return ready ??= Query(0x0150e828) is var f && f != 0 && ((delegate* unmanaged[Cdecl]<int>)f)() == 0; } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { return (ready = false).Value; } } }

    const int SettingSize = 12320, ProfileSize = 4116, AppSize = 12296, IdAt = 4100, PlaceAt = 4108, GivenAt = 4112, ValueAt = 8220;
    static byte[] Blank(int size, int version) { var b = new byte[size]; BitConverter.TryWriteBytes(b, size | version << 16); return b; }
    static void Text(byte[] b, int at, string s) => System.Text.Encoding.Unicode.GetBytes(s, b.AsSpan(at, 4094));

    /// Runs one piece of work on a fresh copy of the driver's settings. The work returns 0 when it went well.
    static int With(Func<nint, int> work, bool save)
    {
        if (!Available) return -1;
        nint s; int r = ((delegate* unmanaged[Cdecl]<nint*, int>)Query(0x0694d52e))(&s); if (r != 0) return r;
        try
        {
            if ((r = ((delegate* unmanaged[Cdecl]<nint, int>)Query(0x375dbd6b))(s)) != 0 || (r = work(s)) != 0) return r;
            return save ? ((delegate* unmanaged[Cdecl]<nint, int>)Query(0xfcbc7e14))(s) : 0;
        }
        finally { ((delegate* unmanaged[Cdecl]<nint, int>)Query(0xdad9cff8))(s); }
    }
    static nint Profile(nint s, string exe)
    {
        foreach (var name in new[] { exe.ToLowerInvariant(), Path.GetFileName(exe).ToLowerInvariant() })
        {
            var n = new byte[4096]; Text(n, 0, name); var a = Blank(AppSize, 1); nint p = 0;
            fixed (byte* np = n, ap = a) if (((delegate* unmanaged[Cdecl]<nint, byte*, nint*, byte*, int>)Query(0xeee566b2))(s, np, &p, ap) == 0 && p != 0) return p;
        }
        return 0;
    }
    static nint Base(nint s) { nint p = 0; ((delegate* unmanaged[Cdecl]<nint, nint*, int>)Query(0xda8466a0))(s, &p); return p; }
    /// The value in force, and whether this very profile holds it because a person (or we) put it there.
    static (uint Value, bool Own)? Get(nint s, nint p, uint id)
    {
        var b = Blank(SettingSize, 1); int r; fixed (byte* bp = b) r = ((delegate* unmanaged[Cdecl]<nint, nint, uint, byte*, int>)Query(0x73bf8338))(s, p, id, bp);
        return r != 0 ? null : (BitConverter.ToUInt32(b, ValueAt), BitConverter.ToInt32(b, PlaceAt) == 0 && BitConverter.ToInt32(b, GivenAt) == 0);
    }
    static int Put(nint s, nint p, uint id, uint value)
    {
        var b = Blank(SettingSize, 1); BitConverter.TryWriteBytes(b.AsSpan(IdAt), id); BitConverter.TryWriteBytes(b.AsSpan(ValueAt), value);
        fixed (byte* bp = b) return ((delegate* unmanaged[Cdecl]<nint, nint, byte*, int>)Query(0x577dd202))(s, p, bp);
    }

    /// What the driver will use for this game right now.
    public static Dictionary<uint, uint> Read(string exe)
    {
        var d = new Dictionary<uint, uint>();
        With(s => { var p = Profile(s, exe); if (p == 0) p = Base(s); foreach (var id in Known) if (Get(s, p, id) is { } v) d[id] = v.Value; return 0; }, false);
        return d;
    }
    public static bool Has(Dictionary<uint, uint> now, Dictionary<uint, uint> want) => want.All(w => now.TryGetValue(w.Key, out var v) && v == w.Value);
    public static bool Mine(string? exe, params uint[] ids) => exe != null && Load().TryGetValue(exe.ToLowerInvariant(), out var o) && ids.Any(o.Values.ContainsKey);
    public static int Count => Load().Count;

    const int NeedsAdmin = -137; static readonly uint[] Known = [Lod, AutoLod, Replay, Power, Quality, Vsync, Ahead, Limit];
    public static string? Set(string exe, Dictionary<uint, uint> want) => Finish(SetHere(exe, want), ["set", exe, .. want.Select(w => $"{w.Key}={w.Value}")]);
    public static string? Undo(string exe, params uint[] ids) => Finish(UndoHere(exe, ids), ["undo", exe, .. ids.Select(i => i.ToString())]);
    /// Some driver installs only save for an administrator. Then the same small job is asked again through Windows' own permission window.
    static string? Finish(int r, string[] job)
    {
        if (r == NeedsAdmin)
            try
            {
                var info = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" }; foreach (var x in job.Prepend("--nvidia")) info.ArgumentList.Add(x);
                using var p = System.Diagnostics.Process.Start(info)!; p.WaitForExit(); r = p.ExitCode;
            }
            catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 1223) { return "إنت رفضت إذن ويندوز، فتعريف NVIDIA ما اتغيرش."; }
        return r == 0 ? null : Lf($"تعريف NVIDIA رفض التغيير (كود {r})، فمفيش حاجة اتغيرت فيه.");
    }
    /// The elevated copy only takes setting numbers from our own list.
    public static int Elevated(string[] a)
    {
        try
        {
            if (a[0] == "undo") return UndoHere(a[1], [.. a.Skip(2).Select(uint.Parse)]);
            var want = a.Skip(2).Select(x => x.Split('=')).ToDictionary(x => uint.Parse(x[0]), x => uint.Parse(x[1]));
            return want.Keys.All(Known.Contains) ? SetHere(a[1], want) : 2;
        }
        catch (Exception) { return 1; }
    }

    static int SetHere(string exe, Dictionary<uint, uint> want)
    {
        Dictionary<string, Old> was = Load(), all = Load(); var key = exe.ToLowerInvariant(); all.TryGetValue(key, out var old); old ??= new();
        int end = With(s =>
        {
            var p = Profile(s, exe); int r;
            if (p == 0)
            {
                var pr = Blank(ProfileSize, 1); Text(pr, 4, "Nishan " + Path.GetFileName(exe)); pr[4100] = 1;
                fixed (byte* pp = pr) if ((r = ((delegate* unmanaged[Cdecl]<nint, byte*, nint*, int>)Query(0xcc176068))(s, pp, &p)) != 0) return r;
                var a = Blank(AppSize, 1); Text(a, 8, Path.GetFileName(exe).ToLowerInvariant());
                fixed (byte* ap = a) if ((r = ((delegate* unmanaged[Cdecl]<nint, nint, byte*, int>)Query(0x4347a9de))(s, p, ap)) != 0) return r;
                old.Created = true;
            }
            foreach (var (id, _) in want) if (!old.Values.ContainsKey(id)) old.Values[id] = Get(s, p, id) is { Own: true } v ? v.Value : null;
            all[key] = old; Keep(all);                                    // written down before the driver hears about it
            foreach (var (id, v) in want) if ((r = Put(s, p, id, v)) != 0) return r;
            return 0;
        }, true);
        if (end != 0) Keep(was);                                          // the driver said no: there is nothing to put back
        return end;
    }

    static int UndoHere(string exe, uint[] ids)
    {
        var all = Load(); var key = exe.ToLowerInvariant(); if (!all.TryGetValue(key, out var old)) return 0;
        var mine = old.Values.Where(v => ids.Length == 0 || ids.Contains(v.Key)).ToList();
        int end = With(s =>
        {
            var p = Profile(s, exe); if (p == 0) return 0;              // the driver was reinstalled: nothing of ours is left in it
            if (old.Created && mine.Count == old.Values.Count) return ((delegate* unmanaged[Cdecl]<nint, nint, int>)Query(0x17093206))(s, p);
            int r = 0; foreach (var (id, v) in mine) { if (v is { } was) r = Put(s, p, id, was); else ((delegate* unmanaged[Cdecl]<nint, nint, uint, int>)Query(0xe4a26362))(s, p, id); if (r != 0) return r; }
            return 0;
        }, true);
        if (end != 0) return end;
        foreach (var m in mine) old.Values.Remove(m.Key);
        if (old.Values.Count == 0) all.Remove(key);
        Keep(all); return 0;
    }
    public static string? UndoAll() => Load().Keys.ToList().Select(k => Undo(k)).FirstOrDefault(r => r != null);

    /// Writes, reads and removes one setting in a copy of the driver's list that is thrown away: nothing is ever saved.
    public static bool Rehearse() => With(s =>
    {
        var pr = Blank(ProfileSize, 1); Text(pr, 4, "Nishan rehearsal"); pr[4100] = 1; nint p; int r;
        fixed (byte* pp = pr) if ((r = ((delegate* unmanaged[Cdecl]<nint, byte*, nint*, int>)Query(0xcc176068))(s, pp, &p)) != 0) return r;
        var a = Blank(AppSize, 1); Text(a, 8, "nishan-rehearsal.exe"); fixed (byte* ap = a) if ((r = ((delegate* unmanaged[Cdecl]<nint, nint, byte*, int>)Query(0x4347a9de))(s, p, ap)) != 0) return r;
        if (Profile(s, @"C:\x\Nishan-Rehearsal.exe") != p) return 1001;
        foreach (var (id, v) in Potato(2).Concat(MaxSpeed).Append(new(Limit, 138)).Append(new(Ahead, 1))) { if ((r = Put(s, p, id, v)) != 0) return r; if (Get(s, p, id) != (v, true)) return 1002; }
        ((delegate* unmanaged[Cdecl]<nint, nint, uint, int>)Query(0xe4a26362))(s, p, Lod); return Get(s, p, Lod) is { Own: true } ? 1003 : 0;
    }, false) is var end && (end == 0 || Tell(end));
    static bool Tell(int r) { Console.Error.WriteLine("nvidia code " + r); File.WriteAllText(Path.Combine(Store.Dir, "nvidia.txt"), r.ToString()); return false; }

    // ---- card readings, from the driver's own monitor library ----
    struct Use { public uint Gpu, Mem; } struct Memory { public ulong Total, Free, Used; }
    [DllImport("nvml.dll")] static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out nint d);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetName(nint d, byte[] name, uint n);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetUtilizationRates(nint d, out Use u);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetMemoryInfo(nint d, out Memory m);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetTemperature(nint d, int kind, out uint t);
    static nint card; static bool asked;
    static bool Card { get { if (!asked) { asked = true; try { if (nvmlInit_v2() != 0 || nvmlDeviceGetHandleByIndex_v2(0, out card) != 0) card = 0; } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { card = 0; } } return card != 0; } }
    public static (string Name, double Gb)? About() { if (!Card) return null; var b = new byte[96]; nvmlDeviceGetName(card, b, 96); nvmlDeviceGetMemoryInfo(card, out var m); return (System.Text.Encoding.ASCII.GetString(b).TrimEnd('\0').Replace("NVIDIA ", ""), m.Total / 1073741824.0); }
    public static (int Use, int Heat)? Load1() => Card && nvmlDeviceGetUtilizationRates(card, out var u) == 0 ? ((int)u.Gpu, nvmlDeviceGetTemperature(card, 0, out var t) == 0 ? (int)t : 0) : null;
}
