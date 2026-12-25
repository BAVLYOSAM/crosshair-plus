using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Nishan;

/// A see-through, click-through window. It sits above the game and never touches it.
public class Overlay : Window
{
    public readonly CrosshairView View = new();
    int size;
    public IntPtr Handle { get; private set; }

    public Overlay()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false;
        ResizeMode = ResizeMode.NoResize; Topmost = true; Title = "Crosshair + overlay"; Width = Height = 64; Left = Top = 0;
        IsHitTestVisible = false; Focusable = false; Content = View;
        SourceInitialized += (_, _) => { Handle = new WindowInteropHelper(this).Handle; Native.MakeOverlay(Handle); };
    }

    public void Update(Crosshair s, System.Drawing.Point centre)
    {
        View.Shape = s;
        size = Math.Min(900, (int)Math.Ceiling(CrosshairView.Extent(s) + 24) * 2);   // 24: room for recoil
        Place(centre);
    }

    /// centre: the exact pixel the person aims with.
    public void Place(System.Drawing.Point centre)
    {
        if (Handle == IntPtr.Zero || size == 0) return;
        View.LayoutTransform = new ScaleTransform(1 / VisualTreeHelper.GetDpi(this).DpiScaleX, 1 / VisualTreeHelper.GetDpi(this).DpiScaleY);   // one unit = one real pixel
        Native.SetWindowPos(Handle, Native.Topmost, centre.X - size / 2, centre.Y - size / 2, size, size, Native.NoActivate);
    }
}
