namespace Nishan;

public record Look(string Name, string Group, ColorSettings Colors);

public static class Looks
{
    public static readonly ColorSettings Neutral = new();

    static ColorSettings S(double sat, double vib, double con, double bri, double warm, double tint, double hue, double gam, double sha, double hig, double blk, double punch = 0, double start = 100) =>
        new() { Saturation = sat, Vibrance = vib, Contrast = con, Brightness = bri, Warmth = warm, Tint = tint, Hue = hue, Gamma = gam, Shadows = sha, Highlights = hig, Black = blk, Punch = punch, Strength = start };

    public const string Main = "الأساسية", More = "إضافية", See = "كشف الخصم", Film = "سينما", Easy = "راحة العين";

    // Main and More: same names as the original app, the numbers are ours. They were tuned on real ROB RUN pictures so that white stays white and detail survives.
    // The vivid ones start at 75%: at half strength people saw no difference between before and after. 100% is the loud version.
    public static readonly Look[] All =
    [
        new("Natural", Main, new()),
        new("Ultra", Main, S(260, 60, 116, 0, 0, 0, 0, 104, 14, 8, 0, start: 75)),
        new("Blaze", Main, S(240, 50, 110, -2, 30, 0, 0, 104, 10, 6, 0, start: 75)),
        new("Frost", Main, S(240, 50, 112, 0, -32, -4, 0, 106, 14, 8, 0, start: 75)),
        new("Sunset", Main, S(240, 50, 108, -4, 22, 20, -6, 104, 10, 4, 0, start: 75)),
        new("Miami", Main, S(240, 60, 108, 0, -14, 36, -4, 104, 12, 6, 0, start: 75)),
        new("Neon", Main, S(280, 80, 118, -3, -22, 14, 8, 98, 10, 8, 0, start: 75)),
        new("Toxic", Main, S(250, 50, 110, 0, -4, -52, -8, 108, 12, 6, 0, start: 75)),
        new("Enemy pop", Main, S(250, 100, 124, 0, 6, 4, 0, 108, 34, 2, 0, start: 75)),
        new("Teal & orange", Main, S(270, 40, 110, -4, -10, -14, -14, 104, 8, 10, 0, start: 75)),
        new("Night hunter", Main, S(200, 40, 104, 4, -8, -42, 0, 134, 50, 4, 0, start: 75)),
        new("Blackout", Main, S(250, 50, 126, -8, -6, 0, 0, 86, 0, 14, -4, start: 75)),
        new("Daylight", Main, S(150, 20, 106, 4, -4, 0, 0, 116, 10, 0, 0)),
        new("Midnight", Main, S(140, 20, 102, -10, -40, 6, 0, 92, 6, 0, -1)),

        new("Clean HD", More, S(140, 10, 110, 1, 0, 0, 0, 106, 10, 0, 0)),
        new("Cold steel", More, S(120, 0, 112, 0, -30, 0, 0, 100, 6, 0, 0)),
        new("Golden hour", More, S(150, 10, 104, 0, 30, 4, 0, 108, 8, 0, 0)),
        new("Cherry blossom", More, S(150, 20, 104, 2, 2, 28, 0, 108, 8, 2, 0)),
        new("City lights", More, S(250, 60, 114, -3, -20, 16, -6, 104, 12, 8, 0, start: 75)),
        new("Beach day", More, S(240, 50, 106, 4, -8, -12, 0, 122, 12, 4, 0, start: 75)),
        new("Crisp", More, S(135, 5, 122, 0, 0, 0, 0, 100, 6, 4, 0)),
        new("Deep ocean", More, S(230, 40, 108, -4, -44, -18, 0, 104, 10, 2, 0, start: 75)),

        new("كاشف الضل", See, S(130, 10, 100, 0, 0, 0, 0, 135, 55, 0, 4)),
        new("صياد الليل", See, S(110, 0, 96, 4, -6, -6, 0, 160, 70, -20, 6)),
        new("أحمر واضح", See, new() { Saturation = 190, Vibrance = 0, Red = 14, Green = -4, Blue = -10, Gamma = 112, Shadows = 24 }),
        new("أصفر واضح", See, new() { Saturation = 210, Red = 8, Green = 8, Blue = -14, Gamma = 110, Shadows = 18 }),
        new("بنفسجي واضح", See, new() { Saturation = 200, Vibrance = 40, Red = 8, Green = -10, Blue = 12, Gamma = 110, Shadows = 18 }),
        new("ضباب خفيف", See, S(150, 10, 128, -3, 0, 0, 0, 96, 10, -10, -12, 20)),
        new("تلج", See, S(160, 20, 112, -6, -4, 0, 0, 88, 0, -45, -4, 10)),
        new("صحرا", See, S(150, 40, 110, -4, -18, 6, 0, 100, 14, -25, -3, 10)),
        new("غابة", See, new() { Saturation = 170, Red = 10, Green = -8, Blue = 4, Gamma = 122, Shadows = 40 }),
        new("رمادي وهدف", See, S(35, 0, 118, 2, 0, 0, 0, 118, 30, 0, 0, 10)),

        new("فيلم قديم", Film, S(70, 0, 96, 2, 22, 4, 0, 104, 10, -20, 10, 20)),
        new("أبيض وأسود", Film, S(0, 0, 112, 0, 0, 0, 0, 104, 6, 0, -2, 25)),
        new("بني كلاسيك", Film, new() { Saturation = 18, Contrast = 104, Warmth = 60, Gamma = 106, Black = 5 }),
        new("مدينة مطر", Film, S(82, 10, 108, -4, -34, -4, 0, 98, 8, -10, 2, 25)),
        new("غروب ناعم", Film, S(140, 20, 98, 2, 34, 10, 0, 108, 12, -10, 5)),
        new("سايبر", Film, S(230, 80, 108, -5, -22, 34, -6, 104, 12, 12, 0, 20)),
        new("أكشن", Film, S(150, 30, 114, -2, 10, -4, -4, 102, 8, 6, -3, 35)),
        new("رعب", Film, S(45, 0, 112, -8, -14, -14, 0, 90, 0, -10, -5, 30)),
        new("كارتون", Film, S(240, 60, 110, 5, 4, 0, 0, 118, 16, 10, 0)),
        new("باستيل", Film, S(120, 20, 84, 8, 4, 10, 0, 118, 10, -10, 8)),

        new("قبل النوم", Easy, S(95, 0, 94, -6, 55, 0, 0, 96, 0, -25, 0)),
        new("ضوء شمعة", Easy, S(90, 0, 90, -10, 85, 4, 0, 94, 0, -35, 2)),
        new("هادي", Easy, S(110, 0, 92, 0, 10, 0, 0, 104, 8, -30, 3)),
        new("ضد الوهج", Easy, S(105, 0, 96, -8, 6, 0, 0, 92, 0, -60, 0)),
    ];
}
