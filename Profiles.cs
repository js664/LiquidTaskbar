using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Web.Script.Serialization;
using H = System.IntPtr;

public enum Finish
{
    Normal,
    Clear,
    Opaque,
    Acrylic,
    Blur,
    LiquidGlass
}
public class Style
{
    public bool Enabled = true;
    public string Mode = "LiquidGlass";
    public bool Border = false;
    public int Accent = unchecked((int)0x00304C68);
    public Finish Material()
    {
        Finish result;
        return Enum.TryParse(Mode, true, out result) && Enum.IsDefined(typeof(Finish), result) ? result : Finish.Normal;
    }
}
public class Rule
{
    public string Process = "", Title = "", ClassName = "";
    public Style Active = new Style(), Inactive = null;
    public bool Ignore;
    public bool Matches(string app, string caption, string cls)
    {
        return (!string.IsNullOrEmpty(Process) || !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(ClassName)) &&
               (string.IsNullOrEmpty(Process) ||
                String.Equals(Path.GetFileNameWithoutExtension(Process), app, StringComparison.OrdinalIgnoreCase)) &&
               (string.IsNullOrEmpty(Title) || caption.IndexOf(Title, StringComparison.OrdinalIgnoreCase) >= 0) &&
               (string.IsNullOrEmpty(ClassName) || ClassName.Equals(cls, StringComparison.OrdinalIgnoreCase));
    }
}
public class Preferences
{
    public Style Desktop = new Style(), Visible = Optional("Clear"), Maximized = Optional("Acrylic"),
                 Start = Optional("Normal"), Search = Optional("Normal"), Overview = Optional("Normal"),
                 Battery = Optional("Opaque");
    public bool ReduceOnBattery = true;
    public const int DefaultTint = 12;
    public int Tint = DefaultTint;
    public bool SingleBar, HideWidgets;
    public bool Hover = true, Refraction = true, Glow = true;
    public List<Rule> Rules = new List<Rule>();
    public static Style Optional(string name)
    {
        return new Style { Mode = name, Enabled = false, Accent = unchecked((int)0x80202A34) };
    }
    public Style[] All()
    {
        return new[] { Desktop, Visible, Maximized, Start, Search, Overview, Battery };
    }
    public void Validate()
    {
        if (All().Any(x => x == null) || Rules == null || Rules.Any(r => r == null || r.Active == null))
            throw new FormatException("Incomplete profile");
        Tint = Math.Max(0, Math.Min(100, Tint));
        Desktop.Enabled = true;
    }
}
static class States
{
    static readonly int ownPid = Process.GetCurrentProcess().Id;
    [DllImport("user32.dll")]
    static extern bool IsIconic(H h);
    [DllImport("user32.dll")]
    static extern bool IsZoomed(H h);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(H h);
    [DllImport("user32.dll")]
    static extern int GetWindowThreadProcessId(H h, out int pid);
    [DllImport("user32.dll")]
    static extern int GetWindowLong(H h, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(H h, StringBuilder name, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(H h, StringBuilder name, int n);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(H h, int id, out int flag, int size);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(Visitor visitor, H data);
    delegate bool Visitor(H h, H data);
    [DllImport("kernel32.dll")]
    static extern bool GetSystemPowerStatus(out Power info);
    [StructLayout(LayoutKind.Sequential)]
    struct Power
    {
        public byte plugged, battery, percent, saver;
        public uint remaining, total;
    }
    static string ClassOf(H h)
    {
        var s = new StringBuilder(256);
        GetClassName(h, s, 256);
        return s.ToString();
    }
    static string NameOf(H h)
    {
        int pid;
        GetWindowThreadProcessId(h, out pid);
        try
        {
            using (var p = Process.GetProcessById(pid)) return p.ProcessName;
        }
        catch
        {
            return "";
        }
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Frame
    {
        public int left, top, right, bottom;
    }
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    static extern int FrameBounds(H h, int id, out Frame frame, int size);
    public static bool ContentBelow(Rectangle bounds, H tray)
    {
        bool found = false;
        EnumWindows(
            (h, unused) =>
            {
                if (h == tray || !IsWindowVisible(h) || IsIconic(h) || IsZoomed(h) ||
                    (GetWindowLong(h, -20) & 0x8000080) != 0)
                    return true;
                Frame f;
                int cloaked;
                if (FrameBounds(h, 9, out f, 16) != 0 || f.bottom <= bounds.Top + 4 || f.top >= bounds.Bottom ||
                    f.left >= bounds.Right || f.right <= bounds.Left)
                    return true;
                if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0)
                    return true;
                string cls = ClassOf(h);
                if (cls == "WorkerW" || cls == "Progman" || cls == "Windows.UI.Core.CoreWindow" ||
                    cls == "Shell_SecondaryTrayWnd" || cls == "XamlExplorerHostIslandWindow")
                    return true;
                found = true;
                return false;
            },
            H.Zero);
        return found;
    }
    public static bool PowerSaver()
    {
        Power info;
        return GetSystemPowerStatus(out info) && info.saver == 1;
    }
    internal static bool IsSearch(string app)
    {
        return String.Equals(app, "SearchHost", StringComparison.OrdinalIgnoreCase) ||
               String.Equals(app, "SearchApp", StringComparison.OrdinalIgnoreCase) ||
               String.Equals(app, "SearchUI", StringComparison.OrdinalIgnoreCase);
    }
    public static Style ShellStyle(Preferences p, string app, string cls, Style prior, out bool flyout)
    {
        flyout = true;
        Style requested;
        if (IsSearch(app))
            requested = p.Search;
        else if (app == "StartMenuExperienceHost")
            requested = p.Start;
        else if (cls == "MultitaskingViewFrame" || cls == "TaskSwitcherWnd" ||
                 (cls == "XamlExplorerHostIslandWindow" && app == "explorer"))
            requested = p.Overview;
        else
        {
            flyout = false;
            return null;
        }
        return requested.Enabled ? requested : prior ?? p.Desktop;
    }
    public static Style Resolve(Preferences p, H fg, Style prior, out bool flyout)
    {
        var shell = ShellStyle(p, NameOf(fg), ClassOf(fg), prior, out flyout);
        if (flyout)
            return shell;
        if (!p.Visible.Enabled && !p.Maximized.Enabled && p.Rules.Count == 0)
            return p.Desktop;
        bool seen = false, max = false;
        Style rule = null;
        EnumWindows(
            (h, _) =>
            {
                int pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid == ownPid)
                    return true;
                if (!IsWindowVisible(h) || IsIconic(h) || (GetWindowLong(h, -20) & 0x8000080) != 0)
                    return true;
                int cloaked;
                if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0)
                    return true;
                var cls = ClassOf(h);
                if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "WorkerW" || cls == "Progman" ||
                    cls == "Windows.UI.Core.CoreWindow" || cls == "MultitaskingViewFrame")
                    return true;
                var title = new StringBuilder(1024);
                if (GetWindowText(h, title, title.Capacity) == 0)
                    return true;
                string app = NameOf(h);
                // Search can be visible before it owns keyboard focus.
                if (IsSearch(app) || app == "StartMenuExperienceHost" || cls == "TaskSwitcherWnd" ||
                    (cls == "XamlExplorerHostIslandWindow" && app == "explorer"))
                    return true;
                if (p.Rules.Count > 0)
                {
                    var r = p.Rules.FirstOrDefault(x => x.Matches(app, title.ToString(), cls));
                    if (r != null)
                    {
                        if (r.Ignore)
                            return true;
                        rule = h == fg ? r.Active : r.Inactive;
                        if (rule != null && rule.Enabled)
                            return false;
                        rule = null;
                    }
                }
                seen = true;
                max |= IsZoomed(h);
                return p.Rules.Count > 0 || (!max && p.Maximized.Enabled);
            },
            H.Zero);
        return rule ?? (max && p.Maximized.Enabled ? p.Maximized : seen && p.Visible.Enabled ? p.Visible : p.Desktop);
    }
}
