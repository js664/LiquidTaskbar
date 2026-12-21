using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Diagnostics;
using System.IO;
using System.Linq;
using H = System.IntPtr;

[assembly:System.Reflection.AssemblyVersion("0.3.0.0")]
[assembly:System.Reflection.AssemblyTitle("Liquid Taskbar")]
[assembly:System.Reflection.AssemblyProduct("Liquid Taskbar")]
class Pane : NativeWindow, IDisposable
{
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(H h, H after, int x, int y, int w, int ht, int flags);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(H h, int n);
    [DllImport("user32.dll")]
    static extern bool UpdateLayeredWindow(H h, H dst, ref Point p, ref Size size, H src, ref Point origin, int key,
                                           ref int blend, int flags);
    [DllImport("gdi32.dll")]
    static extern H CreateCompatibleDC(H dc);
    [DllImport("gdi32.dll")]
    static extern H SelectObject(H dc, H obj);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(H obj);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(H dc);
    [DllImport("user32.dll")]
    static extern bool RegisterShellHookWindow(H hwnd);
    [DllImport("user32.dll")]
    static extern bool DeregisterShellHookWindow(H hwnd);
    [DllImport("user32.dll")]
    static extern int RegisterWindowMessage(string name);
    int shellMessage;
    public Action Changed;
    public void WatchShell(Action changed)
    {
        Changed = changed;
        shellMessage = RegisterWindowMessage("SHELLHOOK");
        RegisterShellHookWindow(Handle);
    }
    public Pane(bool layered)
    {
        CreateHandle(new CreateParams { Caption = "Liquid Taskbar", Style = unchecked((int)0x80000000),
                                        ExStyle = 0x080000a8 | (layered ? 0x80000 : 0x200000) });
    }
    protected override void WndProc(ref Message m)
    {
        if (shellMessage != 0 && m.Msg == shellMessage && (m.WParam == (H)1 || m.WParam == (H)2))
            Changed();
        if (m.Msg == 0x84)
        {
            m.Result = (H)(-1);
            return;
        }
        if (m.Msg == 0x14)
        {
            m.Result = (H)1;
            return;
        }
        base.WndProc(ref m);
    }
    [DllImport("Frost.dll")]
    static extern int ClipBlur(H hwnd, int index, int width, int height);
    [DllImport("Frost.dll")]
    public static extern void CloseBlur();
    public void Frost(int index, Size size)
    {
        int result = ClipBlur(Handle, index, size.Width, size.Height);
        if (result < 0)
            Trace.WriteLine("Backdrop unavailable: " + result.ToString("X8"));
    }
    public void Paint(Bitmap b, Point p)
    {
        H dc = CreateCompatibleDC(H.Zero), img = b.GetHbitmap(Color.FromArgb(0)), old = SelectObject(dc, img);
        Size size = b.Size;
        Point origin = Point.Empty;
        int blend = 0x01ff0000;
        UpdateLayeredWindow(Handle, H.Zero, ref p, ref size, dc, ref origin, 0, ref blend, 2);
        SelectObject(dc, old);
        DeleteObject(img);
        DeleteDC(dc);
    }
    public void Place(H after, Rectangle b)
    {
        SetWindowPos(Handle, after, b.X, b.Y, b.Width, b.Height, 0x50);
    }
    public void Hide()
    {
        ShowWindow(Handle, 0);
    }
    public void Dispose()
    {
        if (shellMessage != 0)
            DeregisterShellHookWindow(Handle);
        DestroyHandle();
    }
}

// Adapted from Kelvin Zhang's Glisse (MIT, see Glisse-LICENSE.txt).
static class Optics
{
    static double Sat(double t)
    {
        return Math.Max(0, Math.Min(1, t));
    }
    public static unsafe Bitmap Make(Size size, List<Rectangle> boxes, bool glow = true)
    {
        Bitmap img = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        var bits = img.LockBits(new Rectangle(Point.Empty, size), ImageLockMode.WriteOnly, img.PixelFormat);
        foreach (Rectangle b in boxes)
        {
            double r = b.Height * .5, scale = r / 22;
            for (int y = 0; y < size.Height; y++)
            {
                byte *row = (byte *)bits.Scan0 + y * bits.Stride;
                double dy = y + .5 - b.Top - r;
                for (int x = Math.Max(0, b.Left - 5); x < Math.Min(size.Width, b.Right + 5); x++)
                {
                    double dx = Math.Min(0, x + .5 - b.Left - r) + Math.Max(0, x + .5 - b.Right + r);
                    double d = Math.Sqrt(dx * dx + dy * dy), depth = (r - d) / scale;
                    double face = Math.Abs(dx + dy) / Math.Max(.001, d);
                    double along = Math.Max(0, depth) / (1.22 * Math.Sqrt(Math.Max(1, face)));
                    double cover = Sat(depth * scale + .5);
                    double rim = .55 * Math.Pow(Math.Min(1, face), 1.5) * (1 - Math.Pow(Sat(along), 1.5)) * cover;
                    double t = Sat(depth / 8), pull = 1 - Math.Sqrt((2 - t) * t);
                    double reflection = (.045 * Math.Pow(Sat(.5 - dy / (2 * r)), 4) + .19 * pull * face) * cover;
                    double white = rim + (1 - rim) * reflection;
                    // Coloured light catches the two sides of the bevel at different angles.
                    double phase = (x - b.Left) / (double)b.Width * 8.6 + dy / r;
                    double cyan = .5 + .5 * Math.Cos(phase);
                    double band = glow ? (.48 * pull + .13 * Math.Exp(-Math.Max(0, depth) * .24)) * cover : 0;
                    double bloom = glow ? .15 * Sat(1 + depth / 4) * (1 - cover) : 0;
                    double shine = band + bloom;
                    double shadow = .28 * Sat(1 + depth / 4) * (1 - cover);
                    double alpha = white + (1 - white) * shadow;
                    double lit = shine * (1 - alpha);
                    alpha += lit;
                    byte *pixel = row + x * 4;
                    pixel[0] = (byte)(255 * white + 14 * (alpha - white - lit) + 255 * lit);
                    pixel[1] = (byte)(251 * white + 7 * (alpha - white - lit) + (142 + 109 * cyan) * lit);
                    pixel[2] = (byte)(246 * white + 4 * (alpha - white - lit) + (225 - 142 * cyan) * lit);
                    pixel[3] = (byte)(255 * alpha);
                }
            }
        }
        img.UnlockBits(bits);
        return img;
    }
    // Critical damping branch of Glisse spring.advance.
    public static bool Step(ref double pos, ref double velocity, double goal, double dt)
    {
        double x = pos - goal, v = velocity, k = 24, decay = Math.Exp(-k * dt), b = v + k * x;
        pos = goal + decay * (x + b * dt);
        velocity = decay * (v - k * b * dt);
        if (Math.Abs(pos - goal) < .002 && Math.Abs(velocity) < .03)
        {
            pos = goal;
            velocity = 0;
            return false;
        }
        return true;
    }
}
partial class Glass : ApplicationContext
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(H ctx);
    [DllImport("user32.dll")]
    static extern H FindWindow(string cls, string title);
    [DllImport("user32.dll")]
    static extern H FindWindowEx(H parent, H after, string cls, string title);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(H h, out Bounds b);
    [DllImport("user32.dll")]
    static extern H GetWindow(H h, int cmd);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(H h);
    [DllImport("user32.dll")]
    static extern H GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern H WindowFromPoint(Point p);
    [DllImport("user32.dll")]
    static extern H GetAncestor(H h, int kind);
    struct Bounds
    {
        public int l, t, r, b;
    }
    static Rectangle Rect(H h)
    {
        Bounds b;
        GetWindowRect(h, out b);
        return Rectangle.FromLTRB(b.l, b.t, b.r, b.b);
    }
    Refraction optics = new Refraction();
    bool refracting;
    int inspectDue;
    Rectangle cachedBar;
    List<Rectangle> cachedGroups;
    Pane lens = new Pane(true);
    Pane[] frost = { new Pane(false), new Pane(false), new Pane(false) };
    Timer timer = new Timer();
    NotifyIcon icon = new NotifyIcon();
    List<Rectangle> boxes = new List<Rectangle>();
    Bitmap idle, clearRim;
    H tray;
    Rectangle bar, rebar, notify;
    bool visible, hover = true;
    int refresh, previous = -1, spot;
    double[] power = new double[3], speed = new double[3];
    Stopwatch watch = Stopwatch.StartNew();
    string home =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LiquidTaskbar") +
        Path.DirectorySeparatorChar;
    bool insideTick;
    int nextLayout, settleLayout, shellPlacementDue;
    H lastForeground, lastPlaced;
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(H h);
    static Icon TrayIcon()
    {
        using (var b = new Bitmap(32, 32)) using (var g = Graphics.FromImage(b)) using (
            var blue = new LinearGradientBrush(new Point(4, 3), new Point(24, 30), Color.FromArgb(155, 248, 255),
                                               Color.FromArgb(36, 86, 213))) using (var edge = new Pen(Color.White, 2))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillEllipse(blue, 2, 2, 28, 28);
            g.DrawEllipse(edge, 2, 2, 28, 28);
            g.DrawArc(edge, 7, 7, 18, 18, 195, 73);
            g.FillEllipse(Brushes.White, 19, 19, 5, 5);
            H raw = b.GetHicon();
            try
            {
                return (Icon)Icon.FromHandle(raw).Clone();
            }
            finally
            {
                DestroyIcon(raw);
            }
        }
    }
    public Glass()
    {
        Directory.CreateDirectory(home);
        Read();
        icon.Icon = TrayIcon();
        icon.Text = "Liquid Taskbar";
        icon.Visible = true;
        icon.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
                ShowQuick();
        };
        lens.WatchShell(() =>
                        {
                            if (!prefs.SingleBar && !flat)
                            {
                                nextLayout = unchecked(Environment.TickCount + 160);
                                settleLayout = unchecked(Environment.TickCount + 590);
                            }
                        });
        StartConflictCheck();

        timer.Tick += (s, e) => Tick();
        if (!File.Exists(config))
            Save();
        Tick();
        timer.Start();
    }
    void Hide()
    {
        if (visible)
        {
            optics.Hide();
            lens.Hide();
            foreach (var f in frost)
                f.Hide();
            visible = false;
        }
    }
    List<Rectangle> Layout()
    {
        int start = int.MaxValue, end = 0, wr = 0, right = bar.Width;
        var request = new CacheRequest();
        request.Add(AutomationElement.BoundingRectangleProperty);
        request.Add(AutomationElement.AutomationIdProperty);
        request.Add(AutomationElement.ClassNameProperty);
        request.AutomationElementMode = AutomationElementMode.None;
        var root = AutomationElement.FromHandle(tray);
        using (request.Activate())
        {
            foreach (AutomationElement a in root.FindAll(TreeScope.Descendants, Condition.TrueCondition))
            {
                var c = a.Cached;
                var r = c.BoundingRectangle;
                if (r.IsEmpty || r.Width <= 0 || r.Width >= bar.Width || r.Right <= bar.Left || r.Left >= bar.Right)
                    continue;
                int l = (int)r.Left - bar.X, h = (int)r.Right - bar.X;
                string id = c.AutomationId, cls = c.ClassName;
                if (id == "WidgetsButton" && !prefs.HideWidgets)
                {
                    wr = h;
                }
                else if (id == "SystemTrayIcon" || cls == "TrayNotifyWnd")
                    right = Math.Min(right, l);
                else if (id == "StartButton" || id == "SearchButton" || id == "TaskViewButton" ||
                         cls.Contains("TaskListButton") || id == "OverflowButton")
                {
                    start = Math.Min(l, start);
                    end = Math.Max(h, end);
                }
            }
        }
        return Groups(bar.Size, start, end, wr, right);
    }
    internal static List<Rectangle> Groups(Size bar, int start, int end, int wr, int right)
    {
        var result = new List<Rectangle>();
        if (end <= start || bar.Width < 300 || bar.Height < 16)
            return result;
        start = Math.Max(0, start);
        end = Math.Min(bar.Width, end);
        right = Math.Max(0, Math.Min(bar.Width, right));
        int pad = Math.Max(2, bar.Height / 16), gap = pad * 2, extra = pad * 3;
        int left = Math.Max(pad, start - extra), finish = Math.Min(bar.Width - pad, end + extra);
        // Merge crowded groups before the rounded end caps would clip Start.
        if (wr > 0 && wr <= start && start - wr < gap + extra * 2)
            left = pad;
        else if (wr > 0 && wr <= start)
        {
            int edge = Math.Min(wr + extra, (wr + start - gap) / 2);
            left = Math.Max(left, edge + gap);
            result.Add(Rectangle.FromLTRB(pad, pad, edge, bar.Height - pad));
        }
        int split = Math.Max(right - extra, (right + end + gap) / 2);
        if (right < bar.Width && right - end < gap + extra * 2)
        {
            finish = bar.Width - pad;
            right = bar.Width;
        }
        else if (right < bar.Width)
            finish = Math.Min(finish, split - gap);
        if (finish > left)
            result.Add(Rectangle.FromLTRB(left, pad, finish, bar.Height - pad));
        if (right < bar.Width && split < bar.Width - pad)
            result.Add(Rectangle.FromLTRB(split, pad, bar.Width - pad, bar.Height - pad));
        // Very narrow groups have no room for semicircular end caps.
        result.RemoveAll(b => b.Width < b.Height || b.Left < 0 || b.Right > bar.Width);
        return result;
    }
    // Search moves Explorer into a different z-order band. Its UIA children
    // disappear briefly even though the same taskbar is still visible.
    internal static List<Rectangle> ChooseLayout(Rectangle bar, List<Rectangle> current, Rectangle lastBar,
                                                 List<Rectangle> previous)
    {
        if (current.Count == 0 && previous != null && bar == lastBar)
            return previous;
        return current;
    }
    internal static List<Rectangle> SingleGroup(Size size)
    {
        int pad = Math.Max(2, size.Height / 16);
        return new List<Rectangle> { new Rectangle(pad, pad, size.Width - pad * 2, size.Height - pad * 2) };
    }
    List<Rectangle> StableLayout()
    {
        if (prefs.SingleBar)
            return SingleGroup(bar.Size);
        // The Search flyout may expose an incomplete UIA tree with the same taskbar handle.
        if (shellFlyout && cachedGroups != null && bar == cachedBar)
            return cachedGroups;
        var list = new List<Rectangle>();
        try
        {
            list = Layout();
        }
        catch (ElementNotAvailableException)
        {
        }
        catch (COMException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        if (list.Count == 0)
        {
            nextLayout = unchecked(Environment.TickCount + 850);
            return ChooseLayout(bar, list, cachedBar, cachedGroups);
        }
        cachedGroups = list;
        cachedBar = bar;
        return list;
    }
    bool ClearBackground
    {
        get {
            return active.Material() == Finish.Clear || (!flat && prefs.Tint == 0 && !refracting);
        }
    }
    [StructLayout(LayoutKind.Sequential)] struct GuiState
    {
        public int size, flags;
        public H active, focus, capture, menu, move, caret;
        public Bounds caretRect;
    }
    [DllImport("user32.dll")]
    static extern bool GetGUIThreadInfo(int thread, ref GuiState state);
    static bool Moving()
    {
        var info = new GuiState { size = Marshal.SizeOf(typeof(GuiState)) };
        return GetGUIThreadInfo(0, ref info) && (info.flags & 2) != 0;
    }
    void Tick()
    {
        if (insideTick)
            return;
        insideTick = true;
        int interval = 100;
        try
        {
            optics.Trim();
            if (paused || blockedBy.Length != 0 || SystemInformation.HighContrast)
            {
                Detach();
                dirty = true;
                Hide();
                timer.Interval = 1000;
                return;
            }
            H task = FindWindow("Shell_TrayWnd", null);
            Rectangle bounds = Rect(task);
            if (task == H.Zero || !IsWindowVisible(task) || bounds.Height < 16 || bounds.Height > 200 ||
                bounds.Width < 300)
            {
                Hide();
                return;
            }
            var screen = Screen.FromHandle(task).Bounds;
            H fg = GetForegroundWindow();
            // Prime the cache even when a non-glass profile is active at launch.
            // A Search-specific glass profile can then start without a UIA tree.
            if (task != tray || bounds != bar)
            {
                if (bounds.Size != cachedBar.Size)
                    cachedGroups = null;
                else
                    cachedBar = bounds;
                tray = task;
                bar = bounds;
                dirty = true;
                StableLayout();
            }
            if (!SelectStyle(task, fg))
            {
                dirty = false;
                Hide();
                timer.Interval = 125;
                return;
            }
            if (!screen.Contains(new Point(bounds.Left + 10, bounds.Top + bounds.Height / 2)) ||
                (fg != task && fg != FindWindow("Progman", null) && fg != FindWindow("WorkerW", null) &&
                 Rect(fg).Contains(screen) && !shellFlyout &&
                 GetAncestor(WindowFromPoint(new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2)),
                             2) != task))
            {
                Hide();
                return;
            }
            Rectangle rb = Rect(FindWindowEx(task, H.Zero, "ReBarWindow32", null)),
                      nt = Rect(FindWindowEx(task, H.Zero, "TrayNotifyWnd", null));
            bool changed = rb != rebar || nt != notify;
            tray = task;
            bar = bounds;
            rebar = rb;
            notify = nt;
            int now = Environment.TickCount;
            bool moving = !flat && prefs.Refraction && !savingPower && !shellFlyout && Moving();
            if (moving)
                interval = 15;
            bool lensChanged = false;
            if (changed || dirty || lastForeground != fg || unchecked(now - inspectDue) >= 0)
            {
                inspectDue = unchecked(now + (moving && !refracting ? 32 : refracting ? 240 : 160));
                bool want = !flat && prefs.Refraction && !savingPower && !shellFlyout && !optics.Failed &&
                            States.ContentBelow(bar, task);
                if (want != refracting)
                {
                    refracting = want;
                    lensChanged = true;
                }
            }
            if (lastForeground != fg)
            {
                lastForeground = fg;
                nextLayout = unchecked(now + 160);
                settleLayout = unchecked(now + 590);
            }
            if (settleLayout != 0 && unchecked(now - settleLayout) >= 0)
            {
                settleLayout = 0;
                nextLayout = now;
            }
            if (lensChanged || dirty || changed || refresh == 0 || unchecked(now - refresh) >= 0 ||
                (nextLayout != 0 && unchecked(now - nextLayout) >= 0))
            {
                bool reuse = lensChanged && !dirty && !changed && boxes.Count > 0 && refresh != 0;
                if (!reuse)
                    nextLayout = 0;
                var list = reuse  ? boxes
                           : flat ? new List<Rectangle> { new Rectangle(Point.Empty, bar.Size) }
                                  : StableLayout();
                if (list.Count == 0)
                {
                    // With no usable geometry, let Windows draw its bar until UIA returns.
                    RemoveProp(task, Owner);
                    dirty = true;
                    Hide();
                    refresh = 0;
                    timer.Interval = 750;
                    return;
                }
                if (!reuse)
                    refresh = unchecked(now + 10000);
                if (lensChanged || dirty || changed || !boxes.SequenceEqual(list) || idle == null)
                {
                    boxes = list;
                    if (clearRim != null)
                        clearRim.Dispose();
                    clearRim = flat ? new Bitmap(bar.Width, bar.Height, PixelFormat.Format32bppPArgb)
                                    : Optics.Make(bar.Size, boxes, prefs.Glow && !savingPower);
                    var next = Tinted();
                    optics.Hide();
                    if (refracting && !optics.Configure(bar, boxes, task, lens.Handle))
                        refracting = false;
                    dirty = false;
                    if (idle != null)
                        idle.Dispose();
                    idle = next;
                    Array.Clear(power, 0, power.Length);
                    Array.Clear(speed, 0, speed.Length);
                    for (int j = 0; j < frost.Length; j++)
                    {
                        if (refracting || j >= boxes.Count || ClearBackground)
                            frost[j].Hide();
                        else
                            frost[j].Frost(j, boxes[j].Size);
                    }
                    lens.Paint(idle, bar.Location);
                    visible = false;
                    previous = -1;
                }
            }
            // Explorer may reorder the tray again at the end of the Search animation.
            bool shellMoved = shellFlyout && (shellPlacementDue == 0 || unchecked(now - shellPlacementDue) >= 0) &&
                              GetWindow(tray, 2) != lens.Handle;
            if (shellMoved)
                shellPlacementDue = unchecked(now + 350);
            bool place =
                !visible || lastPlaced != fg || shellMoved ||
                (!ClearBackground && GetWindow(lens.Handle, 2) != (refracting ? optics.Handle : frost[0].Handle));
            if (place)
            {
                lens.Place(tray, bar);
                lastPlaced = fg;
                for (int j = 0; !refracting && j < boxes.Count && !ClearBackground; j++)
                {
                    Rectangle b = boxes[j];
                    b.Offset(bar.Location);
                    frost[j].Place(j == 0 ? lens.Handle : frost[j - 1].Handle, b);
                }
                visible = true;
            }
            if (refracting)
            {
                if (moving)
                    optics.Wake();
                interval = optics.Interval;
                if (!optics.Update(lens.Handle, bar, now, place))
                {
                    dirty = true;
                    refracting = false;
                }
            }
            Point p = Cursor.Position;
            int hit = -1;
            if (hover && bar.Contains(p) && GetAncestor(WindowFromPoint(p), 2) == tray)
            {
                p.Offset(-bar.X, -bar.Y);
                hit = boxes.FindIndex(b => b.Contains(p));
                interval = Math.Min(interval, 20);
            }
            double dt = Math.Min(.035, watch.Elapsed.TotalSeconds);
            watch.Restart();
            bool draw = hit != previous || (hit >= 0 && spot != p.X);
            previous = hit;
            if (hit >= 0)
                spot = p.X;
            for (int i = 0; i < boxes.Count; i++)
            {
                double old = power[i];
                if (Optics.Step(ref power[i], ref speed[i], hit == i ? 1 : 0, dt))
                    interval = 15;
                draw |= old != power[i];
            }
            if (draw)
                Render();
            timer.Interval = interval;
        }
        catch (Exception ex)
        {
            Hide();
            timer.Interval = 2500;
            refresh = 0;
            try
            {
                File.WriteAllText(home + "error.log", ex.ToString());
            }
            catch
            {
            }
        }
        finally
        {
            insideTick = false;
        }
    }
    internal static Color GlassTint(int accent, int percent)
    {
        Color chosen = Color.FromArgb(accent);
        // Keep a profile's chosen hue. Tint is the sole opacity for Liquid Glass.
        return Color.FromArgb((percent * 255 + 50) / 100, chosen.A == 0 ? Color.FromArgb(15, 27, 42) : chosen);
    }
    Bitmap Tinted()
    {
        var next = clearRim.Clone(new Rectangle(Point.Empty, clearRim.Size), clearRim.PixelFormat);
        var color = flat ? Color.FromArgb(active.Accent) : GlassTint(active.Accent, prefs.Tint);
        if (color.A == 0)
            return next;
        using (var g = Graphics.FromImage(next)) using (var tint = new SolidBrush(color))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (flat)
                g.FillRectangle(tint, boxes[0]);
            else
                foreach (var box in boxes)
                    using (var mask = new GraphicsPath())
                    {
                        var b = Rectangle.Inflate(box, -1, -1);
                        int h = b.Height;
                        mask.AddArc(b.Left, b.Top, h, h, 90, 180);
                        mask.AddArc(b.Right - h, b.Top, h, h, 270, 180);
                        mask.CloseFigure();
                        g.FillPath(tint, mask);
                    }
        }
        return next;
    }
    void PreviewTint(int value)
    {
        bool crossedZero = (prefs.Tint == 0) != (value == 0);
        prefs.Tint = value;
        if (!visible || flat || clearRim == null || active == null)
            return;
        if (crossedZero && !refracting)
        {
            for (int i = 0; i < boxes.Count; i++)
                if (value == 0)
                    frost[i].Hide();
                else
                    frost[i].Frost(i, boxes[i].Size);
            if (value != 0)
                lastPlaced = H.Zero;
        }
        var next = Tinted();
        idle.Dispose();
        idle = next;
        lens.Paint(idle, bar.Location);
    }
    void Render()
    {
        using (Bitmap frame = idle.Clone(new Rectangle(Point.Empty, bar.Size), idle.PixelFormat))
        {
            using (Graphics g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < boxes.Count; i++)
                {
                    if (power[i] <= 0)
                        continue;
                    var b = boxes[i];
                    int h = b.Height;
                    using (var shape = new GraphicsPath())
                    {
                        shape.AddArc(b.X, b.Y, h, h, 90, 180);
                        shape.AddArc(b.Right - h, b.Y, h, h, 270, 180);
                        shape.CloseFigure();
                        using (var pen = new Pen(Color.FromArgb((int)(86 * power[i]), Color.White), 1.3f)) using (
                            var tint = new SolidBrush(Color.FromArgb((int)(16 * power[i]), Color.White)))
                        {
                            if ((prefs.Glow && !savingPower))
                            {
                                using (var glow = new Pen(Color.FromArgb((int)(49 * power[i]), 120, 206, 255), 4f))
                                    g.DrawPath(glow, shape);
                            }
                            g.DrawPath(pen, shape);
                            g.FillPath(tint, shape);
                        }
                        g.SetClip(shape);
                        using (var path = new GraphicsPath())
                        {
                            path.AddEllipse(spot - h * 3, b.Y - h, 6 * h, h * 2);
                            using (var light = new PathGradientBrush(path))
                            {
                                light.CenterColor = Color.FromArgb((int)(62 * power[i]), Color.White);
                                light.SurroundColors = new[] { Color.Transparent };
                                g.FillPath(light, path);
                            }
                        }
                        if ((prefs.Glow && !savingPower))
                        {
                            using (var stripe =
                                       new LinearGradientBrush(new Point(spot - h * 3, 0), new Point(spot + h * 3, 0),
                                                               Color.Transparent, Color.Transparent))
                            {
                                int intensity = (int)(185 * power[i]);
                                stripe.InterpolationColors = new ColorBlend {
                                    Positions = new float[] { 0, .32f, .5f, .68f, 1 },
                                    Colors = new[] { Color.Transparent, Color.FromArgb(intensity, 118, 233, 255),
                                                     Color.FromArgb(intensity, 255, 255, 255),
                                                     Color.FromArgb(intensity, 219, 146, 255), Color.Transparent }
                                };
                                stripe.WrapMode = WrapMode.TileFlipX;
                                using (var line = new Pen(stripe, 3f))
                                {
                                    g.SetClip(new Rectangle(spot - h * 3, b.Top, 6 * h, b.Height),
                                              CombineMode.Intersect);
                                    g.DrawPath(line, shape);
                                }
                            }
                        }
                        g.ResetClip();
                    }
                }
            }
            lens.Paint(frame, bar.Location);
        }
    }
    protected override void ExitThreadCore()
    {
        timer.Stop();
        conflictTimer.Dispose();
        Detach();
        CloseQuick();
        icon.Dispose();
        optics.Dispose();
        Pane.CloseBlur();
        lens.Dispose();
        foreach (var f in frost)
            f.Dispose();
        if (clearRim != null)
            clearRim.Dispose();
        if (idle != null)
            idle.Dispose();
        base.ExitThreadCore();
    }
    [STAThread]
    static void Main()
    {
        bool first;
        using (var mutex = new System.Threading.Mutex(true, "Local\\LiquidTaskbar-v1", out first))
        {
            if (!first)
            {
                MessageBox.Show("Right-click the blue bubble in the notification area to open settings.",
                                "Liquid Taskbar");
                return;
            }
            SetProcessDpiAwarenessContext((H)(-4));
            Application.EnableVisualStyles();
            Application.Run(new Glass());
        }
    }
}
