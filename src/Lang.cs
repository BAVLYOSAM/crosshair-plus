using System.Globalization;
using System.Text.RegularExpressions;

namespace Nishan;

/// The texts in the code are Arabic, and some of them are names saved in people's settings, so they stay as they are and work as keys.
/// English (en.txt) is what shows, unless the person picks Arabic.
public static partial class Lang
{
    public static bool Arabic;
    public static readonly IReadOnlyDictionary<string, string> English = Read();
    public static CultureInfo Days => new(Arabic ? "ar-EG" : "en-GB");
    public static System.Windows.FlowDirection Flow => Arabic ? System.Windows.FlowDirection.RightToLeft : System.Windows.FlowDirection.LeftToRight;

    static Dictionary<string, string> Read()
    {
        using var r = new StreamReader(typeof(Lang).Assembly.GetManifestResourceStream("en.txt")!); var d = new Dictionary<string, string>();
        while (r.ReadLine() is { } l) { var p = l.Split('\t'); d[p[0].Replace("\\n", "\n")] = p[1].Replace("\\n", "\n"); }
        return d;
    }

    public static string L(string s) => Arabic || s.Length == 0 ? s : English.TryGetValue(s, out var e) ? e : Made(s);
    /// For texts with numbers or names in them. A text that is filled in gets translated too.
    public static string Lf(FormattableString s) => string.Format(CultureInfo.InvariantCulture, L(s.Format), [.. s.GetArguments().Select(a => a is string t ? L(t) : a)]);

    static readonly string[] Ends = [" X نيون", " بنقطة", " نيون", " مزدوج", " T", " X"];
    /// The library puts its names together: "نقطة 3", "كلاسيك نيون".
    static string Made(string s)
    {
        if (!HasArabic(s)) return s;
        if (Counted().Match(s) is { Success: true } m && English.TryGetValue(m.Groups[1].Value + " {0}", out var t)) return t.Replace("{0}", m.Groups[2].Value);
        foreach (var end in Ends) if (s.EndsWith(end) && English.TryGetValue(s[..^end.Length], out var b)) return b + English.GetValueOrDefault(end, end);
        return s;
    }
    public static bool HasArabic(string s) => s.Any(c => c is >= '\u0600' and <= '\u06FF');
    [GeneratedRegex(@"^(.+) (\d+)$")] private static partial Regex Counted();
}
