namespace Nishan;

public static class Library
{
    public static readonly string[] Groups = ["كروس", "حرف T", "علامة X", "نقط", "دواير", "إطارات", "سكوب", "بيكسل آرت"];
    // Art has to stay above All: static fields are filled in the order they are written.
    static readonly (string, string, string)[] Art =
    [
        ("قلب", "#FF3B5C", ".##.##./#w#####/#######/.#####./..###../...#..."),
        ("جمجمة", "#FFFFFF", ".#####./#######/#kk#kk#/#kk#kk#/###k###/.#####./.#.#.#."),
        ("وش ضاحك", "#FFD400", "..#####../.#######./##k###k##/##k###k##/#########/##k###k##/.##kkk##./..#####.."),
        ("نجمة", "#FFD400", "....#..../....#..../...###.../#########/..#####../..#####../.##...##./.#.....#."),
        ("شبح", "#B69CFF", "..####../.######./########/#ww##ww#/#wk##wk#/########/########/#.##.##."),
        ("صاروخ", "#E8EEF5", "...#.../..###../..#r#../..###../..###../.#####./#.yry.#/...y..."),
        ("برق", "#FFE94A", "....##/...##./..##../.#####/...##./..##../.##.../#....."),
        ("ماسة", "#4FE3FF", ".#####./#w#####/.#####./..###../...#..."),
        ("تاج", "#FFC629", "#..#..#/##.#.##/#######/#r#r#r#/#######"),
        ("قطة", "#FF9B45", "#.....#/##...##/#######/#k###k#/###r###/.#####."),
        ("زهرة", "#FF7AC8", "..##../.####./##yy##/##yy##/.####./..##.."),
        ("فضائي", "#5BFF6A", "..#...#../...#.#.../..#####../.##k#k##./#########/#.#####.#/#.#...#.#/...#.#..."),
        ("هدف", "#FF3B3B", "..####../.#wwww#./#w####w#/#w#ww#w#/#w#ww#w#/#w####w#/.#wwww#./..####.."),
        ("سيف", "#CFE3F5", "......##/.....##./....##../...##.../r.##..../.r#...../yr.r..../y......."),
        ("بكسل زائد", "#00FF9C", "..##../..##../##..##/##..##/..##../..##.."),
        ("عين", "#53C7FF", "..#####../.#wwwww#./#ww#k#ww#/#ww###ww#/.#wwwww#./..#####.."),
    ];

    public static readonly (string Group, Crosshair Shape)[] All = [.. Build()];

    static IEnumerable<(string, Crosshair)> Build()
    {
        string[] col = ["#00FF00", "#00FFFF", "#FF3B3B", "#FF00FF", "#FFFF00", "#FFFFFF", "#FF9100", "#1E6BFF"];
        int n = 0;
        string Next() => col[n++ % col.Length];

        foreach (var (len, gap, th, name) in new[] { (6, 3, 2, "كلاسيك"), (8, 0, 2, "زائد"), (4, 2, 2, "صغير"), (3, 1, 1, "دقيق"), (5, 4, 1, "رفيع"), (10, 5, 2, "واسع"), (12, 6, 3, "كبير"), (4, 2, 4, "تخين"), (16, 8, 2, "طويل"), (6, 10, 2, "مفتوح") })
        {
            yield return (Groups[0], new() { Name = name, Color = Next(), LenH = len, LenV = len, Gap = gap, Thick = th });
            yield return (Groups[0], new() { Name = name + " بنقطة", Color = Next(), LenH = len, LenV = len, Gap = Math.Max(gap, 3), Thick = th, Dot = true, DotSize = th });
            yield return (Groups[0], new() { Name = name + " نيون", Color = Next(), LenH = len, LenV = len, Gap = gap, Thick = th, Neon = 85, NeonSpread = 5 });
            yield return (Groups[0], new() { Name = name + " مزدوج", Color = Next(), LenH = len, LenV = len, Gap = gap, Thick = th, Outer = true, OuterLen = 3, OuterGap = gap + len + 3 });
            yield return (Groups[1], new() { Name = name + " T", Color = Next(), LenH = len, LenV = len, Gap = gap, Thick = th, NoTop = true });
            yield return (Groups[2], new() { Name = name + " X", Color = Next(), LenH = len, LenV = len, Gap = gap, Thick = th, Rotation = 45 });
            yield return (Groups[2], new() { Name = name + " X نيون", Color = Next(), LenH = len, LenV = len, Gap = gap, Thick = th, Rotation = 45, Neon = 80 });
        }
        foreach (int d in new[] { 1, 2, 3, 4, 6, 8, 10 })
        {
            yield return (Groups[3], new() { Name = $"نقطة {d}", Color = Next(), Arms = false, Dot = true, DotSize = d });
            yield return (Groups[3], new() { Name = $"نقطة مدورة {d + 2}", Color = Next(), Arms = false, Dot = true, DotSize = d + 2, DotRound = true, Neon = d % 2 == 0 ? 80 : 0 });
        }
        foreach (int r in new[] { 5, 8, 11, 15, 20 }) foreach (int parts in new[] { 0, 3, 4, 8 })
            {
                yield return (Groups[4], new() { Name = $"دايرة {r}", Color = Next(), Arms = false, Circle = true, CircleR = r, CircleParts = parts, Dot = true, DotSize = 2 });
                yield return (Groups[4], new() { Name = $"دايرة نيون {r}", Color = Next(), Arms = false, Circle = true, CircleR = r, CircleParts = parts, CircleThick = 2, Neon = 75 });
            }
        foreach (int z in new[] { 6, 9, 13 })
        {
            yield return (Groups[5], new() { Name = $"مربع {z}", Color = Next(), Arms = false, Square = true, FrameSize = z, Dot = true });
            yield return (Groups[5], new() { Name = $"معين {z}", Color = Next(), Arms = false, Diamond = true, FrameSize = z, Dot = true });
            yield return (Groups[5], new() { Name = $"أركان {z}", Color = Next(), Arms = false, Corners = true, FrameSize = z, FrameThick = 2, Dot = true });
            yield return (Groups[5], new() { Name = $"كاميرا {z}", Color = Next(), Corners = true, FrameSize = z + 3, Gap = 2, LenH = 3, LenV = 3 });
            yield return (Groups[5], new() { Name = $"سهم {z}", Color = Next(), Arms = false, Chevron = true, ChevronSize = z });
            yield return (Groups[5], new() { Name = $"سهم ونقطة {z}", Color = Next(), Arms = false, Chevron = true, ChevronSize = z, Dot = true, Neon = 70 });
        }
        foreach (int r in new[] { 14, 20, 28 })
        {
            yield return (Groups[6], new() { Name = $"قناص {r}", Color = Next(), Circle = true, CircleR = r, Gap = 4, LenH = r - 4, LenV = r - 4, Thick = 1 });
            yield return (Groups[6], new() { Name = $"هولو {r}", Color = Next(), Circle = true, CircleR = r, Gap = r - 3, LenH = 6, LenV = 6, Thick = 2, Dot = true });
            yield return (Groups[6], new() { Name = $"رادار {r}", Color = Next(), Circle = true, CircleR = r, CircleParts = 4, Gap = 3, LenH = 4, LenV = 4, Second = new() { Name = "داخلي", Arms = false, Circle = true, CircleR = r / 2, Color = Next() } });
            yield return (Groups[6], new() { Name = $"ACOG {r}", Color = Next(), Arms = false, Chevron = true, ChevronSize = 5, Circle = true, CircleR = r, Neon = 60 });
        }
        foreach (var (name, color, rows) in Art) yield return (Groups[7], new() { Name = name, Arms = false, Outline = 1, Color = color, Pixels = [.. Pixels(rows, color)] });
    }

    static IEnumerable<Px> Pixels(string rows, string color)
    {
        var r = rows.Split('/');
        for (int y = 0; y < r.Length; y++) for (int x = 0; x < r[y].Length; x++)
                if (r[y][x] != '.') yield return new(x - r[y].Length / 2, y - r.Length / 2, r[y][x] switch { 'w' => "#FFFFFF", 'k' => "#101010", 'y' => "#FFD400", 'r' => "#FF3B3B", _ => color });
    }
}
