using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using H = System.IntPtr;

// A single windowed Magnifier provides the taskbar strip. The callback
// samples that frame through a cached Glisse lens map. No frames are retained.
sealed class Refraction : NativeWindow, IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Source
    {
        public int left, top, right, bottom;
    }
    [DllImport("Magnification.dll")]
    static extern bool MagInitialize();
    [DllImport("Magnification.dll")]
    static extern bool MagUninitialize();
    [DllImport("Magnification.dll")]
    static extern bool MagSetImageScalingCallback(H h, Scale callback);
    [StructLayout(LayoutKind.Sequential)]
    struct Header
    {
        public uint width, height;
        public Guid format;
        public uint stride, offset;
        public UIntPtr size;
    }
    delegate bool Scale(H hwnd, H src, Header input, H dst, Header output, Source raw, Source clipped, H dirty);
    [DllImport("Magnification.dll")]
    static extern bool MagSetWindowSource(H h, Source bounds);
    [DllImport("Magnification.dll")]
    static extern bool MagSetWindowFilterList(H h, int mode, int count, H[] windows);
    [DllImport("user32.dll")]
    static extern H CreateWindowEx(int ex, string cls, string text, int style, int x, int y, int w, int h, H parent,
                                   H menu, H app, H args);
    [DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(H hwnd, int color, byte alpha, int flags);
    [DllImport("user32.dll")]
    static extern int SetWindowRgn(H hwnd, H region, bool repaint);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(H hwnd, H after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(H hwnd, int cmd);
    [DllImport("gdi32.dll")]
    static extern H CreateRoundRectRgn(int x, int y, int r, int b, int w, int h);
    [DllImport("gdi32.dll")]
    static extern int CombineRgn(H dest, H first, H second, int op);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(H obj);
    H surface;
    Source source;
    readonly Scale scale;
    int[] map;
    int width, height;
    volatile bool received;
    uint fingerprint;
    int stillFrames;
    public int Interval
    {
        get {
            return stillFrames >= 10 ? 80 : 15;
        }
    }
    public void Wake()
    {
        if (stillFrames >= 10)
            due = Environment.TickCount;
        stillFrames = 0;
    }
    int started;
    public Refraction()
    {
        scale = Draw;
    }

    // Glisse profile and normal displacement, Kelvin Zhang (MIT).
    // The quartic bevel curves at the rim and becomes flat at the center.
    internal static double Bend(double t, double bezel, double thickness)
    {
        double u = 1 - Math.Max(.001, Math.Min(1, t));
        double surface = Math.Pow(1 - u * u * u * u, .25);
        double incident = Math.Atan(u * u * u / (surface * surface * surface));
        double refracted = Math.Asin(Math.Sin(incident) / 1.5);
        return Math.Tan(incident - refracted) * (thickness + surface * bezel);
    }
    internal static int[] Map(Size size, List<Rectangle> boxes)
    {
        int w = size.Width, h = size.Height;
        var pixels = new int[checked(w * h)];
        foreach (var b in boxes)
        {
            double radius = b.Height * .5;
            double bezel = radius * .75;
            var curve = new double[128];
            for (int i = 0; i < curve.Length; i++)
                curve[i] = Bend(i / 127.0, bezel, radius * .50);
            for (int y = b.Top; y < b.Bottom; y++)
            {
                double dy = y + .5 - b.Y - radius;
                for (int x = b.Left; x < b.Right; x++)
                {
                    double dx = Math.Min(0, x + .5 - b.Left - radius) + Math.Max(0, x + .5 - b.Right + radius);
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > radius)
                        continue;
                    double depth = (radius - d) / bezel;
                    // A slight convex center blends into the stronger edge refraction.
                    double shift = .065 + (depth >= 1 ? 0 : curve[(int)(depth * 127)] / Math.Max(d, .01));
                    // Inward samples keep the lens inside the physical display.
                    int sx = Math.Max(1, Math.Min(w - 2, (int)Math.Round(x - dx * shift)));
                    int sy = Math.Max(1, Math.Min(h - 2, (int)Math.Round(y - dy * shift)));
                    pixels[y * w + x] = sy * w + sx;
                }
            }
        }
        return pixels;
    }
    static bool Valid(Header h, int w, int rows)
    {
        return h.width == w && h.height == rows && h.stride == w * 4 && h.offset == 0 &&
               h.size.ToUInt64() >= (ulong)w * (ulong)rows * 4;
    }
    unsafe bool Draw(H hwnd, H src, Header input, H dst, Header output, Source raw, Source clipped, H dirty)
    {
        var field = map;
        int w = width, rows = height;
        if (field == null || field.Length != w * rows || src == H.Zero || dst == H.Zero || src == dst ||
            input.format != output.format || !Valid(input, w, rows) || !Valid(output, w, rows))
            return false;
        uint *a = (uint *)src, b = (uint *)dst;
        // Cheap motion detection. A static strip still refreshes so a newly
        // moving window can bring the refresh rate back up automatically.
        uint sample = 2166136261;
        for (int i = 0; i < field.Length; i += 37)
            sample = unchecked((sample ^ a[i]) * 16777619);
        stillFrames = sample == fingerprint ? Math.Min(10, stillFrames + 1) : 0;
        fingerprint = sample;
        for (int i = 0; i < field.Length; i++)
        {
            int k = field[i];
            if (k == 0)
            {
                b[i] = a[i];
                continue;
            }
            // Four taps soften small text without blurring the actual taskbar icons.
            uint l = a[k - 1], r = a[k + 1], u = a[k - w], v = a[k + w];
            const uint mask = 0x00ff00ff;
            uint rb = ((l & mask) + (r & mask) + (u & mask) + (v & mask)) >> 2;
            uint g = ((l & 0xff00) + (r & 0xff00) + (u & 0xff00) + (v & 0xff00)) >> 2;
            b[i] = 0xff000000 | (rb & mask) | (g & 0xff00);
        }
        received = true;
        return true;
    }
    bool initialized, failed, visible;
    int due, releaseAt;
    public bool Failed
    {
        get {
            return failed;
        }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x84)
        {
            m.Result = (H)(-1);
            return;
        }
        base.WndProc(ref m);
    }
    public bool Configure(Rectangle bar, List<Rectangle> boxes, H tray, H lens)
    {
        if (failed)
            return false;
        if (!initialized)
        {
            if (!MagInitialize())
                return Fail();
            initialized = true;
            CreateHandle(new CreateParams { Caption = "Liquid Taskbar optics", Style = unchecked((int)0x80000000),
                                            ExStyle = 0x80800a8 });
            if (!SetLayeredWindowAttributes(Handle, 0, 241, 2))
                return Fail();
            surface = CreateWindowEx(0, "Magnifier", "", 0x50000000, 0, 0, 1, 1, Handle, H.Zero, H.Zero, H.Zero);
            if (surface == H.Zero || !MagSetImageScalingCallback(surface, scale))
                return Fail();
        }
        H region = H.Zero;
        foreach (var b in boxes)
        {
            int d = b.Height - 2;
            var part = CreateRoundRectRgn(b.Left + 1, b.Top + 1, b.Right, b.Bottom, d, d);
            if (region == H.Zero)
                region = part;
            else
            {
                CombineRgn(region, region, part, 2);
                DeleteObject(part);
            }
        }
        if (region == H.Zero || SetWindowRgn(Handle, region, true) == 0)
        {
            DeleteObject(region);
            return Fail();
        }
        width = bar.Width;
        height = bar.Height;
        map = Map(bar.Size, boxes);
        source = new Source { left = bar.Left, top = bar.Top, right = bar.Right, bottom = bar.Bottom };
        received = false;
        stillFrames = 0;
        if (!SetWindowPos(surface, H.Zero, 0, 0, width, height, 0x14) ||
            !MagSetWindowFilterList(surface, 0, 2, new[] { tray, lens }))
            return Fail();
        return true;
    }
    bool Fail()
    {
        failed = true;
        Hide();
        return false;
    }
    public void Hide()
    {
        if (visible)
        {
            ShowWindow(Handle, 0);
            visible = false;
            releaseAt = unchecked(Environment.TickCount + 1600);
        }
    }
    public void Trim()
    {
        if (initialized && !visible && unchecked(Environment.TickCount - releaseAt) >= 0)
            Dispose();
    }
    public bool Update(H after, Rectangle bar, int now, bool place)
    {
        if (!visible || place)
        {
            if (!visible)
            {
                if (!MagSetWindowSource(surface, source))
                    return Fail();
                due = unchecked(now + 10);
            }
            if (!SetWindowPos(Handle, after, bar.Left, bar.Top, bar.Width, bar.Height, 0x50))
                return Fail();
            if (!visible)
                started = now;
            visible = true;
        }
        if (unchecked(now - due) >= 0)
        {
            due = unchecked(now + (Interval == 80 ? 65 : 10));
            if (!MagSetWindowSource(surface, source) || (!received && unchecked(now - started) > 350))
                return Fail();
        }
        return true;
    }
    public void Dispose()
    {
        map = null;
        if (Handle != H.Zero)
            DestroyHandle();
        if (initialized)
        {
            MagUninitialize();
            initialized = false;
        }
    }
}
