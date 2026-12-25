using System.Windows.Media.Imaging;

namespace Nishan;

public class ColorSettings
{
    public double Saturation { get; set; } = 100;  // 0..300
    public double Vibrance { get; set; }           // 0..100
    public double Contrast { get; set; } = 100;    // 50..160
    public double Brightness { get; set; }         // -60..60
    public double Warmth { get; set; }             // -100..100
    public double Tint { get; set; }               // -100 green .. 100 pink
    public double Hue { get; set; }                // -180..180
    public double Red { get; set; }                // -50..50
    public double Green { get; set; }
    public double Blue { get; set; }
    public double Shadows { get; set; }            // 0..100
    public double Highlights { get; set; }         // -100..100
    public double Black { get; set; }              // -50..50
    public double Punch { get; set; }              // 0..100
    public double Gamma { get; set; } = 100;       // 50..200
    public int Vision { get; set; }                // 0 normal, 1 red-weak, 2 green-weak, 3 blue-weak
    public double Strength { get; set; } = 100;    // 0..100
    /// All, red, green, blue: output at inputs 0, .25, .5, .75, 1.
    public double[][] Curves { get; set; } = FlatCurves();

    public static double[][] FlatCurves() => [.. Enumerable.Range(0, 4).Select(_ => new[] { 0, .25, .5, .75, 1 })];
    public ColorSettings Clone() { var c = (ColorSettings)MemberwiseClone(); c.Curves = [.. Curves.Select(x => (double[])x.Clone())]; return c; }

    /// Codes and the settings file come from outside: force everything into its range.
    public ColorSettings Normalize()
    {
        Saturation = C(Saturation, 0, 300, 100); Vibrance = C(Vibrance, 0, 100); Contrast = C(Contrast, 50, 160, 100);
        Brightness = C(Brightness, -60, 60); Warmth = C(Warmth, -100, 100); Tint = C(Tint, -100, 100); Hue = C(Hue, -180, 180);
        Red = C(Red, -50, 50); Green = C(Green, -50, 50); Blue = C(Blue, -50, 50);
        Shadows = C(Shadows, 0, 100); Highlights = C(Highlights, -100, 100); Black = C(Black, -50, 50); Punch = C(Punch, 0, 100);
        Gamma = C(Gamma, 50, 200, 100); Strength = C(Strength, 0, 100, 100); Vision = Math.Clamp(Vision, 0, 3);
        if (Curves is not { Length: 4 } || Curves.Any(x => x is not { Length: 5 })) Curves = FlatCurves();
        foreach (var k in Curves) for (int i = 0; i < 5; i++) k[i] = C(k[i], 0, 1);
        return this;
    }
    internal static double C(double v, double lo, double hi, double bad = 0) => double.IsFinite(v) ? Math.Clamp(v, lo, hi) : bad;
}

/// Two stages, both done by Windows: a colour matrix over the whole picture, then a light curve per channel.
public static class ColorMath
{
    static readonly double[] L = [.2126, .7152, .0722];

    static double[,] Mul(double[,] a, double[,] b)
    {
        var r = new double[3, 3];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) for (int k = 0; k < 3; k++) r[i, j] += a[i, k] * b[k, j];
        return r;
    }

    /// out = M * in + offset
    public static (double[,] M, double Offset) Matrix(ColorSettings s)
    {
        double w = s.Warmth / 100, t = s.Tint / 100;
        double[] gain = [(1 + s.Red / 100) * (1 + .25 * w + .12 * t), (1 + s.Green / 100) * (1 + .04 * w - .15 * t), (1 + s.Blue / 100) * (1 - .30 * w + .12 * t)];
        double[] sat = [s.Saturation / 100 + s.Vibrance / 100 * .35, s.Saturation / 100 + s.Vibrance / 100 * .7, s.Saturation / 100 + s.Vibrance / 100];
        var m = new double[3, 3];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m[i, j] = ((i == j ? sat[i] : 0) + (1 - sat[i]) * L[j]) * gain[j];

        double c = Math.Cos(s.Hue * Math.PI / 180), q = Math.Sin(s.Hue * Math.PI / 180);
        m = Mul(new[,] {
            { .213 + c * .787 - q * .213, .715 - c * .715 - q * .715, .072 - c * .072 + q * .928 },
            { .213 - c * .213 + q * .143, .715 + c * .285 + q * .140, .072 - c * .072 - q * .283 },
            { .213 - c * .213 - q * .787, .715 - c * .715 + q * .715, .072 + c * .928 + q * .072 } }, m);
        if (s.Vision > 0) m = Mul(Daltonize(s.Vision), m);

        double k = s.Contrast / 100, o = .5 - .5 * k + s.Brightness / 100 * .3, f = s.Strength / 100;
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m[i, j] = m[i, j] * k * f + (i == j ? 1 - f : 0);
        return (m, o * f);
    }

    /// Moves the difference the eye misses into channels it does see.
    static double[,] Daltonize(int kind)
    {
        var sim = kind switch
        {
            1 => new[,] { { .152286, 1.052583, -.204868 }, { .114503, .786281, .099216 }, { -.003882, -.048116, 1.051998 } },
            2 => new[,] { { .367322, .860646, -.227968 }, { .280085, .672501, .047413 }, { -.011820, .042940, .968881 } },
            _ => new[,] { { 1.255528, -.076749, -.178779 }, { -.078411, .930809, .147602 }, { .004733, .691367, .303900 } }
        };
        var shift = kind == 3 ? new[,] { { 1, 0, .7 }, { 0, 1, .7 }, { 0, 0, 0 } } : new[,] { { 0, 0, 0 }, { .7, 1, 0 }, { .7, 0, 1.0 } };
        var err = new double[3, 3];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) err[i, j] = (i == j ? 1 : 0) - sim[i, j];
        var r = Mul(shift, err);
        for (int i = 0; i < 3; i++) r[i, i] += 1;
        return r;
    }

    /// Light curve of one channel (0 red, 1 green, 2 blue) at x in 0..1. dark is how far Dark Boost is in, 0..1.
    public static double Curve(ColorSettings s, int ch, double x, double dark = 0)
    {
        double y = Spline(s.Curves[ch + 1], Spline(s.Curves[0], x));
        double b = s.Black / 100 * .3;
        y = b >= 0 ? b + (1 - b) * y : Math.Clamp((y + b) / (1 + b), 0, 1);
        y = Math.Pow(y, 100 / s.Gamma);
        y += s.Shadows / 100 * 1.2 * y * Math.Pow(1 - y, 3) + s.Highlights / 100 * 1.2 * y * y * y * (1 - y);
        double p = s.Punch / 100;
        y = y * (1 - p) + y * y * (3 - 2 * y) * p;
        y = x + (y - x) * s.Strength / 100;
        if (dark > 0) y = Math.Pow(Math.Clamp(y, 0, 1), 1 / (1 + dark));
        return Math.Clamp(y, 0, 1);
    }

    /// Monotone cubic through five evenly spaced points, so a curve never overshoots its points.
    static double Spline(double[] p, double x)
    {
        int i = Math.Min((int)(x * 4), 3);
        double t = x * 4 - i;
        double d(int k) => p[k + 1] - p[k];
        double slope(int k) { double a = d(Math.Max(k - 1, 0)), b = d(Math.Min(k, 3)); return k is 0 or 4 ? (k == 0 ? b : a) : a * b <= 0 ? 0 : 2 * a * b / (a + b); }
        double m0 = slope(i), m1 = slope(i + 1), t2 = t * t, t3 = t2 * t;
        return Math.Clamp((2 * t3 - 3 * t2 + 1) * p[i] + (t3 - 2 * t2 + t) * m0 + (3 * t2 - 2 * t3) * p[i + 1] + (t3 - t2) * m1, 0, 1);
    }

    /// How much of Dark Boost each colour gets. The names are what the person picks from.
    public static readonly (string Name, double[] Part)[] DarkTints = [("عادي", [1, 1, 1]), ("دافي", [1, .85, .6]), ("بارد", [.6, .85, 1]), ("أخضر", [.55, 1, .55]), ("بنفسجي", [.9, .55, 1]), ("أحمر", [1, .5, .5])];

    public static ushort[] Ramp(ColorSettings s, double dark, int tint = 0)
    {
        var r = new ushort[768];
        for (int ch = 0; ch < 3; ch++) for (int i = 0; i < 256; i++)
            {
                int v = (int)Math.Round(Curve(s, ch, i / 255.0, dark * DarkTints[tint].Part[ch]) * 65535);
                r[ch * 256 + i] = (ushort)Math.Clamp(v, Math.Max(0, i * 257 - 32000), Math.Min(65535, i * 257 + 32000)); // Windows refuses ramps further than this from normal
            }
        return r;
    }

    /// The 5x5 layout Windows wants: one row per input channel, offsets in the last row.
    public static float[] Effect(ColorSettings s)
    {
        var (m, o) = Matrix(s);
        var e = new float[25];
        for (int i = 0; i < 3; i++) { for (int j = 0; j < 3; j++) e[j * 5 + i] = (float)m[i, j]; e[20 + i] = (float)o; }
        e[18] = e[24] = 1;
        return e;
    }

    /// Same maths on a picture, for the previews. BGRA in, BGRA out, columns before fromX untouched.
    public static byte[] Apply(byte[] src, int width, ColorSettings s, double dark = 0, int fromX = 0, int tint = 0)
    {
        var (m, o) = Matrix(s);
        var lut = new byte[3][];
        for (int ch = 0; ch < 3; ch++) lut[ch] = [.. Enumerable.Range(0, 256).Select(i => (byte)Math.Round(Curve(s, ch, i / 255.0, dark * DarkTints[tint].Part[ch]) * 255))];
        var dst = (byte[])src.Clone();
        double off = o * 255;
        Parallel.For(0, src.Length / (width * 4), y =>
        {
            for (int i = (y * width + fromX) * 4, end = (y + 1) * width * 4; i < end; i += 4)
            {
                double b = src[i], g = src[i + 1], r = src[i + 2];
                for (int ch = 0; ch < 3; ch++)
                    dst[i + 2 - ch] = lut[ch][(int)Math.Clamp(m[ch, 0] * r + m[ch, 1] * g + m[ch, 2] * b + off, 0, 255)];
            }
        });
        return dst;
    }

    /// A picture through nothing but a matrix, the way the zoom's filters work.
    public static BitmapSource Apply(BitmapSource img, float[] fx)
    {
        int w = img.PixelWidth, h = img.PixelHeight; var px = new byte[w * h * 4]; new FormatConvertedBitmap(img, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(px, w * 4, 0);
        for (int i = 0; i < px.Length; i += 4) { double b = px[i], g = px[i + 1], r = px[i + 2]; for (int c = 0; c < 3; c++) px[i + 2 - c] = (byte)Math.Clamp(r * fx[c] + g * fx[5 + c] + b * fx[10 + c] + 255 * fx[20 + c], 0, 255); }
        var o = BitmapSource.Create(w, h, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, px, w * 4); o.Freeze(); return o;
    }

    public static BitmapSource Apply(BitmapSource img, ColorSettings s, double dark = 0, double split = 0, int tint = 0)
    {
        int w = img.PixelWidth, h = img.PixelHeight;
        var px = new byte[w * h * 4];
        new FormatConvertedBitmap(img, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(px, w * 4, 0);
        var r = BitmapSource.Create(w, h, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, Apply(px, w, s, dark, (int)(split * w), tint), w * 4);
        r.Freeze();
        return r;
    }
}

/// Puts the colours on the real screen and always gives the original back.
public static class Screen
{
    static readonly string Saved = Path.Combine(Store.Dir, "screen-original.bin");
    static ushort[]? original;
    static bool matrixOn, ready;
    static ushort[]? lastRamp;
    static float[]? lastFx;
    public static string? Problem { get; private set; }
    /// Windows sometimes says no once. The engine then asks again, or the screen would keep the old light until the next change.
    public static bool Refused { get; private set; }
    const string BadLight = "كارت الشاشة رفض قيم الإضاءة دي. قلّل الجاما أو المناطق الغامقة.";

    /// If the last run died with the colours on, the light curve is still bent: straighten it first.
    public static void Start()
    {
        ready = Native.MagInitialize();
        if (!ready) Problem = "ويندوز رفض يشغّل الألوان. اقفل أي مكبّر شاشة شغال وجرب تاني.";
        try
        {
            if (!File.Exists(Saved)) return;
            var b = File.ReadAllBytes(Saved);
            if (b.Length == 1536) { var r = new ushort[768]; Buffer.BlockCopy(b, 0, r, 0, 1536); SetRamp(r); }
            File.Delete(Saved);
        }
        catch (IOException) { }
    }

    public static void Set(ColorSettings? s, double dark, int tint = 0)
    {
        Refused = false; var fx = ColorMath.Effect(s ?? Looks.Neutral);
        if (ready && (s != null || matrixOn) && (lastFx == null || !fx.AsSpan().SequenceEqual(lastFx)))
        {
            if (Native.MagSetFullscreenColorEffect(fx)) { matrixOn = s != null; lastFx = fx; Problem = null; }
            else { Problem = "ويندوز رفض تغيير الألوان على الشاشة دي."; Refused = true; }
        }

        var ramp = ColorMath.Ramp(s ?? Looks.Neutral, dark, tint);
        bool flat = ramp.AsSpan().SequenceEqual(FlatRamp);
        if (flat && original == null) return;
        if (lastRamp != null && ramp.AsSpan().SequenceEqual(lastRamp)) return;
        if (flat) { RestoreRamp(); Refused |= original != null; return; }
        if (original == null)
        {
            var now = new ushort[768];
            var dc = Native.GetDC(IntPtr.Zero);
            bool ok = Native.GetDeviceGammaRamp(dc, now);
            Native.ReleaseDC(IntPtr.Zero, dc);
            if (!ok) { Problem = "كارت الشاشة مش بيسمح بتغيير الإضاءة والجاما."; return; }
            var b = new byte[1536]; Buffer.BlockCopy(now, 0, b, 0, 1536);
            Directory.CreateDirectory(Store.Dir);
            File.WriteAllBytes(Saved, b);
            original = now;
        }
        if (SetRamp(ramp)) { lastRamp = ramp; if (Problem == BadLight) Problem = null; } else { Problem = BadLight; Refused = true; }
    }

    static readonly ushort[] FlatRamp = ColorMath.Ramp(Looks.Neutral, 0);

    static bool SetRamp(ushort[] r)
    {
        var dc = Native.GetDC(IntPtr.Zero);
        try { return Native.SetDeviceGammaRamp(dc, r); } finally { Native.ReleaseDC(IntPtr.Zero, dc); }
    }

    static void RestoreRamp()
    {
        if (original == null || !SetRamp(original)) return;
        original = null; lastRamp = null;
        try { File.Delete(Saved); } catch (IOException) { }
    }

    public static void Reset()
    {
        if (ready && matrixOn) { Native.MagSetFullscreenColorEffect(ColorMath.Effect(Looks.Neutral)); matrixOn = false; lastFx = null; }
        RestoreRamp();
    }
}
