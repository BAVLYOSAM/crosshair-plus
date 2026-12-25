using System.Runtime.InteropServices;
using System.Text;

namespace Nishan;

[StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
struct DEVMODE
{
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
    public ushort SpecVersion, DriverVersion, Size, DriverExtra;
    public uint Fields;
    public int PosX, PosY;
    public uint Orientation, FixedOutput;
    public short Color, Duplex, YRes, TTOption, Collate;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
    public ushort LogPixels;
    public uint BitsPerPel, Width, Height, Flags, Frequency;
    public uint ICMMethod, ICMIntent, MediaType, DitherType, R1, R2, PanW, PanH;
}

static class Native
{
    [DllImport("Magnification.dll")] public static extern bool MagInitialize();
    [DllImport("Magnification.dll")] public static extern bool MagSetFullscreenColorEffect(float[] m);
    [DllImport("Magnification.dll")] public static extern bool MagGetFullscreenColorEffect([Out] float[] m);
    [DllImport("Magnification.dll")] public static extern bool MagSetWindowSource(IntPtr h, RECT r);
    [DllImport("Magnification.dll")] public static extern bool MagSetWindowTransform(IntPtr h, float[] m);
    [DllImport("Magnification.dll")] public static extern bool MagSetColorEffect(IntPtr h, float[]? m);
    [DllImport("Magnification.dll")] public static extern bool MagSetLensUseBitmapSmoothing(IntPtr h, bool on);
    [DllImport("Magnification.dll")] public static extern bool MagSetWindowFilterList(IntPtr h, int mode, int count, IntPtr[] list);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowEx(int ex, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr p);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettings(string? dev, int mode, ref DEVMODE dm);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsW")] public static extern int ChangeDisplaySettings(ref DEVMODE dm, uint flags);
    [DllImport("user32.dll", EntryPoint = "ChangeDisplaySettingsW")] public static extern int ResetDisplaySettings(IntPtr dm, uint flags);
    [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a, uint p, int[] v, uint f);

    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(System.Drawing.Point p);
    [DllImport("gdi32.dll")] public static extern bool GetDeviceGammaRamp(IntPtr dc, [Out] ushort[] ramp);
    [DllImport("gdi32.dll")] public static extern bool SetDeviceGammaRamp(IntPtr dc, ushort[] ramp);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateEllipticRgn(int l, int t, int r, int b);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string? name);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);

    [DllImport("powrprof.dll")] public static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr guid);
    [DllImport("powrprof.dll")] public static extern uint PowerSetActiveScheme(IntPtr root, ref Guid guid);
    [DllImport("kernel32.dll")] public static extern IntPtr LocalFree(IntPtr p);

    public static readonly IntPtr Topmost = new(-1);
    public const uint NoActivate = 0x10, NoSize = 1, NoMove = 2, NoOrder = 4, ShowWindow = 0x40, HideWindow = 0x80;

    /// Click-through, never focused, hidden from Alt+Tab.
    public static void MakeOverlay(IntPtr h) =>
        SetWindowLongPtr(h, -20, (nint)((long)GetWindowLongPtr(h, -20) | 0x80000 | 0x20 | 0x80 | 0x08000000));

    public static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    public static string ClassOf(IntPtr h) { var s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }

    /// Only asks for the "limited information" right: enough for the path, nothing that touches the game.
    public static string? PathOf(int pid)
    {
        var h = OpenProcess(0x1000, false, pid);
        if (h == IntPtr.Zero) return null;
        try { var s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString() : null; }
        finally { CloseHandle(h); }
    }

    [StructLayout(LayoutKind.Sequential)] struct RawDevice { public ushort Page, Usage; public uint Flags; public IntPtr Window; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RawDevice[] d, uint n, int size);
    /// Every single mouse report arrives as its own message while this is on.
    public static void MouseReports(IntPtr window, bool on, bool behind = false) => RegisterRawInputDevices([new() { Page = 1, Usage = 2, Flags = !on ? 1u : behind ? 0x100u : 0u, Window = on ? window : IntPtr.Zero }], 1, Marshal.SizeOf<RawDevice>());

    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr raw, uint what, byte[] to, ref int size, int head);
    /// Notches the wheel turned in one of those messages: up is positive.
    public static int Wheel(IntPtr raw) { var b = new byte[64]; int n = b.Length; return GetRawInputData(raw, 0x10000003, b, ref n, 24) >= 40 && n > 0 && b[0] == 0 && (BitConverter.ToUInt16(b, 28) & 0x400) != 0 ? BitConverter.ToInt16(b, 30) / 120 : 0; }

    [DllImport("user32.dll")] public static extern bool GetCursorPos(out System.Drawing.Point p);
    [StructLayout(LayoutKind.Sequential)] struct CursorInfo { public int Size, Flags; public IntPtr Cursor; public System.Drawing.Point At; }
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo c);
    public static bool PointerShown { get { var c = new CursorInfo { Size = Marshal.SizeOf<CursorInfo>() }; return GetCursorInfo(ref c) && (c.Flags & 1) != 0; } }
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool ReadPointer(uint what, uint a, out int v, uint f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool WritePointer(uint what, uint a, IntPtr v, uint f);
    /// Windows' own 1..20 slider. Not saved: it is back to normal at the next sign-in whatever happens.
    public static int PointerSpeed { get => ReadPointer(0x70, 0, out int v, 0) ? v : 10; set => WritePointer(0x71, 0, value, 0); }
    [StructLayout(LayoutKind.Sequential)] struct PadInfo { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint i, out PadInfo s);
    /// Buttons of the first controller, triggers included, or -1 when there is none.
    public static int PadState() => XInputGetState(0, out var s) != 0 ? -1 : s.Buttons & 0xF3FF | (s.LT > 60 ? 0x400 : 0) | (s.RT > 60 ? 0x800 : 0);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref System.Drawing.Point p);
    /// The part of a window the game draws in.
    public static System.Drawing.Rectangle? Inside(IntPtr h) { var p = new System.Drawing.Point(); return h != IntPtr.Zero && GetClientRect(h, out var r) && r.R > 200 && r.B > 200 && ClientToScreen(h, ref p) ? new(p.X, p.Y, r.R, r.B) : null; }

    public static DEVMODE NewMode() => new() { DeviceName = "", FormName = "", Size = (ushort)Marshal.SizeOf<DEVMODE>() };
}
