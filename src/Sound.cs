using System.Media;
using System.Windows.Media;

namespace Nishan;

/// Shot sounds made from noise and tones, so there is no recording to ship. The person can also bring one of their own.
public static class ShotSound
{
    /// Length in seconds, how fast it dies, how dull the noise is (small = dull), the thump's pitch, and how loud the echo is.
    static readonly (string Name, double Len, double Decay, double Low, double Thump, double Echo)[] Recipes =
    [
        ("كلاش", .4, 15, .42, 92, .25), ("بندقية", .3, 22, .6, 120, .2), ("كاتم", .2, 38, .1, 62, 0), ("تكتيكي", .5, 14, .5, 108, .35), ("مسدس", .28, 28, .7, 165, .15),
        ("ماجنوم", .6, 9, .38, 68, .3), ("خرطوش", .6, 9.5, .26, 52, .2), ("قناص", 1.1, 5, .3, 64, .5), ("ليزر", .4, 9, 0, 0, 0), ("ريترو", .22, 12, 0, 0, 0),
    ];
    public static readonly string[] Kinds = [.. Recipes.Select(r => r.Name)];
    public static double Length(int kind) => Recipes[kind].Len;

    static SoundPlayer? player; static (int, double) made = (-1, 0); static readonly MediaPlayer own = new(); static string? opened;
    public static string Folder => Path.Combine(Store.Dir, "sounds");

    /// kind -1 plays the person's own file.
    public static void Play(int kind, double volume, string? file = null)
    {
        if (kind < 0)
        {
            if (file == null) return; var path = Path.Combine(Folder, file); if (!File.Exists(path)) return;
            if (opened != path) { own.Open(new(path)); opened = path; }
            own.Volume = volume / 100; own.Position = TimeSpan.Zero; own.Play(); return;
        }
        if (made != (kind, volume)) { player = new SoundPlayer(new MemoryStream(Wav(kind, volume / 100))); player.Load(); made = (kind, volume); }
        player!.Play();
    }

    /// Copies the file in. Answers its name, or what to tell the person.
    public static async Task<(string? Name, string? Problem)> Import(string file)
    {
        var p = new MediaPlayer(); var done = new TaskCompletionSource<string?>();
        p.MediaOpened += (_, _) => done.TrySetResult(p.NaturalDuration.HasTimeSpan && p.NaturalDuration.TimeSpan <= TimeSpan.FromSeconds(3.05) ? null : "المقطع أطول من 3 ثواني. قصّه وجرب تاني."); p.MediaFailed += (_, _) => done.TrySetResult("مش قادر أشغّل الملف ده. جرب MP3 أو WAV.");
        p.Open(new(file)); var problem = await Task.WhenAny(done.Task, Task.Delay(4000)) == done.Task ? done.Task.Result : "الملف ما اتفتحش. جرب واحد تاني."; p.Close();
        if (problem != null) return (null, problem);
        Directory.CreateDirectory(Folder); var name = Path.GetFileName(file); var to = Path.Combine(Folder, name); if (opened == to) { own.Close(); opened = null; }
        try { if (!string.Equals(file, to, StringComparison.OrdinalIgnoreCase)) File.Copy(file, to, true); return (name, null); } catch (IOException e) { return (null, L("ما قدرتش أنسخ الملف: ") + e.Message); }
    }

    static double[] Samples(int kind)
    {
        const int rate = 44100; var (_, len, decay, low, thump, echo) = Recipes[kind]; int n = (int)(len * rate); var v = new double[n]; var rnd = new Random(7 + kind); double f = 0, phase = 0;
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / rate, env = Math.Exp(-t * decay), into = Math.Min(1, t * 2000);
            if (kind == 8) { phase += (300 + 1700 * Math.Exp(-t * 14)) / rate; v[i] = Math.Sin(2 * Math.PI * phase) * env * .7 * into; continue; }
            if (kind == 9) { phase += (90 + 700 * Math.Exp(-t * 18)) / rate; v[i] = (phase % 1 < .5 ? .45 : -.45) * env * into; continue; }
            f += (rnd.NextDouble() * 2 - 1 - f) * low;
            v[i] = (f * env * 1.15 + Math.Sin(2 * Math.PI * thump * t * Math.Exp(-t * 10)) * Math.Exp(-t * decay * .8) * .75) * into;
            if (kind == 3 && t is > .07 and < .085) v[i] += (rnd.NextDouble() - .5) * .5;      // the bolt
        }
        int late = (int)(.09 * rate); if (echo > 0) for (int i = n - 1; i >= late; i--) v[i] += v[i - late] * echo;
        double top = v.Max(Math.Abs); for (int i = 0; i < n; i++) v[i] *= .95 / top * Math.Min(1, (n - i) / 400.0);   // no click at the end
        return v;
    }
    /// The height of each bar of the little picture, 0..1.
    public static double[] Peaks(int kind, int bars) { var v = Samples(kind); return [.. Enumerable.Range(0, bars).Select(b => v[(v.Length * b / bars)..(v.Length * (b + 1) / bars)].Max(Math.Abs))]; }

    public static byte[] Wav(int kind, double vol)
    {
        const int rate = 44100; var v = Samples(kind);
        using var ms = new MemoryStream(); using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + v.Length * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(v.Length * 2);
        foreach (var x in v) w.Write((short)(Math.Clamp(x * vol, -1, 1) * 32000));
        return ms.ToArray();
    }
}
