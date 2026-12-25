using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Nishan;

/// Game pictures for trying colours on, plus any screenshots the person adds.
public static class Scenes
{
    public const int W = 1350, H = 495;
    static readonly Dictionary<string, BitmapSource> cache = [];
    public static readonly string[] Drawn = ["البيت", "الكازينو", "شارع", "المخبأ", "الشرطة"];
    static readonly string[] Files = ["house", "casino", "street", "hideout", "police"];
    static string Folder => Path.Combine(Store.Dir, "scenes");
    public static IEnumerable<string> Names => Drawn.Concat(Directory.Exists(Folder) ? Directory.GetFiles(Folder).Select(f => Path.GetFileName(f)!) : []);

    public static BitmapSource Get(string name)
    {
        if (cache.TryGetValue(name, out var b)) return b;
        int i = Array.IndexOf(Drawn, name); b = i >= 0 ? Own(Files[i]) : Load(Path.Combine(Folder, name)) ?? Get(Drawn[0]);
        return cache[name] = b;
    }

    static BitmapSource Own(string file)
    {
        using var s = typeof(Scenes).Assembly.GetManifestResourceStream(file + ".jpg")!;
        var i = new BitmapImage(); i.BeginInit(); i.StreamSource = s; i.CacheOption = BitmapCacheOption.OnLoad; i.EndInit(); return Render(dc => Cover(dc, i, W, H, .5), W, H);
    }
    /// Lets go of every picture. They load again when a page asks.
    public static void Forget() => cache.Clear();

    /// Small copy, cropped around the middle.
    public static BitmapSource Thumb(string name, int w, int h)
    {
        var key = $"{name}|{w}x{h}";
        return cache.TryGetValue(key, out var b) ? b : cache[key] = Render(dc => Cover(dc, Get(name), w, h, .36), w, h);
    }

    public static string? Add(string file)
    {
        if (Load(file) == null) return null;
        Directory.CreateDirectory(Folder);
        var name = Guid.NewGuid().ToString("N")[..8] + Path.GetExtension(file);
        File.Copy(file, Path.Combine(Folder, name));
        return name;
    }

    /// Takes a picture the person added out of the list. Their own file is somewhere else and stays.
    public static void Remove(string name) { if (Drawn.Contains(name)) return; try { File.Delete(Path.Combine(Folder, Path.GetFileName(name))); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } Forget(); }

    static BitmapSource? Load(string path)
    {
        try
        {
            var i = new BitmapImage(); i.BeginInit(); i.UriSource = new(path); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 1600; i.EndInit();
            return Render(dc => Cover(dc, i, W, H, .5), W, H);
        }
        catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException or ArgumentException) { return null; }
    }

    static void Cover(DrawingContext dc, BitmapSource i, double w, double h, double focus)
    {
        double k = Math.Max(w / i.PixelWidth, h / i.PixelHeight), iw = i.PixelWidth * k, ih = i.PixelHeight * k;
        dc.DrawImage(i, new Rect((w - iw) * focus, (h - ih) / 2, iw, ih));
    }

    static BitmapSource Render(Action<DrawingContext> draw, int w, int h)
    {
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
        using (var dc = v.RenderOpen()) { dc.PushClip(new RectangleGeometry(new(0, 0, w, h))); draw(dc); }
        var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze();
        return b;
    }
}
