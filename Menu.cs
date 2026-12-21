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

partial class Glass
{
    [DllImport("GlassHost.dll")]
    static extern int ConnectTaskbar();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SetProp(H window, string key, H data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern H GetProp(H window, string key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern H RemoveProp(H window, string key);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(H h, int attr, ref int value, int size);
    const string PreviewOwner = "LiquidTaskbar.Previews.05";
    const string Owner = "LiquidTaskbar.Control.05";
    H connected, profileForeground;
    string config
    {
        get {
            return home + "profiles.json";
        }
    }
    Preferences prefs = new Preferences();
    Style active;
    int stateDue, connectionDue;
    bool flat, paused, dirty = true;
    bool shellFlyout, savingPower;
    Style lastAppStyle;
    JavaScriptSerializer json = new JavaScriptSerializer();
    void Save()
    {
        Persist();
        dirty = true;
        stateDue = 0;
        refresh = 0;
        Tick();
    }
    void Persist()
    {
        try
        {
            string tmp = config + ".tmp";
            File.WriteAllText(tmp, json.Serialize(prefs).Replace("},\"", "},\r\n\""));
            if (File.Exists(config))
                File.Replace(tmp, config, config + ".bak");
            else
                File.Move(tmp, config);
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Could not save settings");
        }
    }
    void Read()
    {
        if (!File.Exists(config))
            return;
        try
        {
            var data = json.Deserialize<Preferences>(File.ReadAllText(config));
            data.Validate();
            prefs = data;
            lastAppStyle = null;
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Could not read profiles.json");
        }
    }
    void Detach()
    {
        if (connected != H.Zero && GetProp(connected, Owner) == lens.Handle)
            RemoveProp(connected, Owner);
        if (connected != H.Zero && GetProp(connected, PreviewOwner) == lens.Handle)
            RemoveProp(connected, PreviewOwner);
        connected = H.Zero;
    }
    bool SelectStyle(H task, H fg)
    {
        int now = Environment.TickCount;
        if (task != connected)
        {
            Detach();
            connected = task;
            SetProp(lens.Handle, "LT.Previews", (H)1);
            SetProp(task, PreviewOwner, lens.Handle);
            connectionDue = 0;
            dirty = true;
        }
        if (GetProp(task, "LiquidTaskbar.Attached.05") == H.Zero &&
            (connectionDue == 0 || unchecked(now - connectionDue) >= 0))
        {
            if (connectionDue != 0)
            {
                icon.ShowBalloonTip(4500, "Windows could not attach the taskbar",
                                    "Try Refresh layout after signing out and back in.", ToolTipIcon.Warning);
                connectionDue = unchecked(now + 600000);
                return false;
            }
            connectionDue = unchecked(now + 30000);
            int status = ConnectTaskbar();
            if (status < 0)
                icon.ShowBalloonTip(5000, "Taskbar unavailable", "Use Refresh layout to retry after Windows starts.",
                                    ToolTipIcon.Warning);
        }
        if (fg != profileForeground || stateDue == 0 || unchecked(now - stateDue) >= 0)
        {
            profileForeground = fg;
            stateDue = unchecked(now + 600);
            bool wasFlyout = shellFlyout;
            var selected = States.Resolve(prefs, fg, lastAppStyle, out shellFlyout);
            if (!shellFlyout)
                lastAppStyle = selected;
            if (wasFlyout != shellFlyout)
            {
                refresh = 0;
                inspectDue = Environment.TickCount;
            }
            bool reduce = prefs.ReduceOnBattery && States.PowerSaver();
            if (savingPower != reduce)
            {
                savingPower = reduce;
                dirty = true;
            }
            if (selected != active)
            {
                active = selected;
                dirty = true;
            }
        }
        if (dirty)
        {
            Hide();
            previous = -1;
            refresh = 0;
            var mode = active.Material();
            flat = mode == Finish.Blur || mode == Finish.Clear;
            hover = prefs.Hover && !flat && !savingPower;
            int accent = active.Accent;
            if (mode == Finish.Opaque)
                accent |= unchecked((int)0xff000000);
            SetProp(lens.Handle, "LT.Color", (H)accent);
            int flags = (int)mode | (active.Border ? 0 : 256);
            if (mode == Finish.LiquidGlass && prefs.HideWidgets)
                flags |= 512;
            SetProp(lens.Handle, "LT.Style", (H)flags);
            nextLayout = unchecked(now + 400);
            if (mode == Finish.Normal)
                RemoveProp(task, Owner);
            else
                SetProp(task, Owner, lens.Handle);
            icon.Text = "Liquid Taskbar · " + Label(mode);
        }
        return flat || active.Material() == Finish.LiquidGlass;
    }
    static string Label(Finish m)
    {
        return m == Finish.Normal ? "Windows Default" : m == Finish.LiquidGlass ? "Liquid Glass" : m.ToString();
    }
}
