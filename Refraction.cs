using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using H = System.IntPtr;

// A windowed Windows magnifier samples only the taskbar strip. Five adjacent
// vertical scales form a cylindrical lens. Windows keeps all pixels in the
// native controls. There is no desktop readback or image callback.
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
    static extern bool MagSetWindowTransform(H h, float[] matrix);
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
    readonly H[] bands = new H[5];
    readonly Source[] sources = new Source[5];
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
            for (int i = 0; i < bands.Length; i++)
            {
                bands[i] = CreateWindowEx(0, "Magnifier", "", 0x50000000, 0, 0, 1, 1, Handle, H.Zero, H.Zero, H.Zero);
                if (bands[i] == H.Zero)
                    return Fail();
            }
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
        int height = boxes[0].Height, top = boxes[0].Top;
        int a = Math.Max(2, height / 8), bnd = height / 3;
        int[] dest = { 0, a, bnd, height - bnd, height - a, height };
        int edge = Math.Max(1, a / 2);
        int[] src = { a + edge, a * 2, bnd, height - bnd, height - a * 2, height - a - edge };
        for (int i = 0; i < bands.Length; i++)
        {
            int h = dest[i + 1] - dest[i], span = Math.Max(1, src[i + 1] - src[i]);
            if (!SetWindowPos(bands[i], H.Zero, 0, top + dest[i], bar.Width, h, 0x14) ||
                !MagSetWindowFilterList(bands[i], 0, 2, new[] { tray, lens }) ||
                !MagSetWindowTransform(bands[i], new float[] { 1, 0, 0, 0, (float)h / span, 0, 0, 0, 1 }))
                return Fail();
            sources[i] = new Source { left = bar.Left, right = bar.Right, top = bar.Top + top + src[i],
                                      bottom = bar.Top + top + src[i + 1] };
        }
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
            if (!SetWindowPos(Handle, after, bar.Left, bar.Top, bar.Width, bar.Height, 0x50))
                return Fail();
            visible = true;
            due = now;
        }
        if (unchecked(now - due) >= 0)
        {
            due = unchecked(now + 48);
            for (int i = 0; i < bands.Length; i++)
                if (!MagSetWindowSource(bands[i], sources[i]))
                    return Fail();
        }
        return true;
    }
    public void Dispose()
    {
        if (Handle != H.Zero)
            DestroyHandle();
        if (initialized)
        {
            MagUninitialize();
            initialized = false;
        }
    }
}
