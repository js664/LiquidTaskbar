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

class TrayRenderer : ToolStripProfessionalRenderer
{
    public TrayRenderer()
    {
        RoundedEdges = false;
    }
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        e.Graphics.Clear(Color.FromArgb(36, 37, 42));
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
    }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Color.WhiteSmoke;
        base.OnRenderArrow(e);
    }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var r = e.ImageRectangle;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(Brushes.LightSkyBlue, r.Left + r.Width / 2 - 3, r.Top + r.Height / 2 - 3, 7, 7);
    }
    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using (var pen = new Pen(Color.FromArgb(65, 65, 68))) e.Graphics.DrawLine(pen, 8, 2, e.Item.Width - 8, 2);
    }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item.Selected)
        {
            using (var b = new SolidBrush(Color.FromArgb(61, 62, 69)))
                e.Graphics.FillRectangle(b, 4, 1, e.Item.Width - 8, e.Item.Height - 2);
        }
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Color.WhiteSmoke : Color.LightGray;
        base.OnRenderItemText(e);
    }
}
partial class Glass
{
    [DllImport("Backdrop.dll")]
    static extern int ConnectTaskbar();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SetProp(H window, string key, H data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern H GetProp(H window, string key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern H RemoveProp(H window, string key);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(H h, int attr, ref int value, int size);
    const string Owner = "LiquidTaskbar.Control.01";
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
    ContextMenuStrip menu;
    TrayRenderer renderer = new TrayRenderer();
    JavaScriptSerializer json = new JavaScriptSerializer();
    void Save()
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
        dirty = true;
        stateDue = 0;
        refresh = 0;
        Tick();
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
        connected = H.Zero;
    }
    bool SelectStyle(H task, H fg)
    {
        int now = Environment.TickCount;
        if (task != connected)
        {
            Detach();
            connected = task;
            connectionDue = 0;
            dirty = true;
        }
        if (GetProp(task, "LiquidTaskbar.Attached.01") == H.Zero &&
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
            var selected = States.Resolve(prefs, fg);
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
            hover = prefs.Hover && !flat;
            int accent = active.Accent;
            if (mode == Finish.Opaque)
                accent |= unchecked((int)0xff000000);
            SetProp(lens.Handle, "LT.Color", (H)accent);
            SetProp(lens.Handle, "LT.Style", (H)((int)mode + (active.Border ? 0 : 256)));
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
    void Prepare(ToolStripDropDown popup)
    {
        popup.Renderer = renderer;
        popup.ImageScalingSize = new Size(21, 21);
        popup.BackColor = Color.FromArgb(36, 37, 42);
        popup.Font = new Font("Segoe UI", 10);
        popup.Padding = new Padding(3, 5, 3, 5);
        popup.Opened += (s, e) =>
        {
            int round = 2;
            DwmSetWindowAttribute(popup.Handle, 33, ref round, 4);
        };
        popup.ItemAdded += (s, e) =>
        {
            e.Item.ForeColor = Color.WhiteSmoke;
            if (!(e.Item is ToolStripSeparator))
                e.Item.Padding = new Padding(3, 6, 6, 6);
        };
    }
    void ColorPicker(Style style)
    {
        int old = style.Accent;
        using (var form =
                   new Form { Text = "Accent color", Icon = icon.Icon, StartPosition = FormStartPosition.CenterScreen,
                              FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                              AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new SizeF(96, 96),
                              ClientSize = new Size(370, 300), Font = new Font("Segoe UI", 10) })
        {
            var swatch = new Button { Left = 18, Top = 15, Width = 330, Height = 46, FlatStyle = FlatStyle.Flat };
            var sliders = new TrackBar[4];
            var vals = new Label[4];
            int[] channels = { 16, 8, 0, 24 };
            Action paint = () =>
            {
                int value = 0;
                for (int j = 0; j < 4; j++)
                {
                    value |= sliders[j].Value << channels[j];
                    vals[j].Text = sliders[j].Value.ToString();
                }
                style.Accent = value;
                swatch.BackColor = Color.FromArgb(value | unchecked((int)0xff000000));
                swatch.ForeColor = swatch.BackColor.GetBrightness() > .53 ? Color.Black : Color.White;
                swatch.Text = "Choose color   #" + value.ToString("X8");
                dirty = true;
                Tick();
            };
            for (int i = 0; i < 4; i++)
            {
                var y = 78 + i * 40;
                sliders[i] = new TrackBar { Left = 88,
                                            Top = y,
                                            Width = 218,
                                            Minimum = 0,
                                            Maximum = 255,
                                            TickStyle = TickStyle.None,
                                            Value = (old >> channels[i]) & 255 };
                vals[i] = new Label { Left = 312, Top = y, Width = 44 };
                form.Controls.AddRange(new Control[] {
                    new Label { Text = new[] { "Red", "Green", "Blue", "Opacity" }[i], Left = 18, Top = y, Width = 69 },
                    sliders[i], vals[i]
                });
                sliders[i].Scroll += (s, e) => paint();
            }
            swatch.Click += (s, e) =>
            {
                using (var dialog =
                           new ColorDialog { FullOpen = true, Color = swatch.BackColor }) if (dialog.ShowDialog() ==
                                                                                              DialogResult.OK)
                {
                    for (int i = 0; i < 3; i++)
                        sliders[i].Value = (dialog.Color.ToArgb() >> channels[i]) & 255;
                    paint();
                }
            };
            var apply = new Button { Text = "Apply", Left = 150,  Top = 248,
                                     Width = 92,     Height = 34, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", Left = 254,  Top = 248,
                                      Width = 92,      Height = 34, DialogResult = DialogResult.Cancel };
            form.Controls.AddRange(new Control[] { swatch, apply, cancel });
            form.AcceptButton = apply;
            form.CancelButton = cancel;
            paint();
            if (form.ShowDialog() != DialogResult.OK)
                style.Accent = old;
        }
        Save();
    }
    ToolStripMenuItem Profile(string name, Style st, bool primary)
    {
        var parent = new ToolStripMenuItem(name);
        string glyph = new Dictionary<string, string>
        {
            { "Desktop", "\uE770" }, { "Visible window", "\uE737" }, { "Maximized window", "\uE740" },
                { "Start opened", "\uE782" }, { "Search opened", "\uE721" }, { "Task View opened", "\uE7C4" },
            {
                "Battery saver", "\uEBA0"
            }
        }
        [name]
        ;
        var image = new Bitmap(24, 24);
        using (var g = Graphics.FromImage(image)) using (var font =
                                                             new Font("Segoe Fluent Icons", 16, GraphicsUnit.Pixel))
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawString(glyph, font, Brushes.White, 0, 2);
        }
        parent.Image = image;
        var popup = parent.DropDown;
        Prepare(popup);
        if (!primary)
        {
            var enable = new ToolStripMenuItem("Enabled") { Checked = st.Enabled, CheckOnClick = true };
            enable.Click += (s, e) =>
            {
                st.Enabled = enable.Checked;
                Save();
            };
            popup.Items.Add(enable);
            parent.DropDownOpening += (s, e) => enable.Checked = st.Enabled;
        }
        var legacy = new ToolStripMenuItem("Legacy options");
        Prepare(legacy.DropDown);
        foreach (var m in new[] { Finish.Normal, Finish.LiquidGlass, Finish.Opaque, Finish.Clear, Finish.Blur,
                                  Finish.Acrylic })
        {
            var item = new ToolStripMenuItem(Label(m)) { Checked = m == st.Material() };
            parent.DropDownOpening += (s, e) => item.Checked = m == st.Material();
            item.Click += (s, e) =>
            {
                st.Mode = m.ToString();
                st.Enabled = true;
                Save();
            };
            if (m == Finish.Normal || m == Finish.LiquidGlass)
                popup.Items.Add(item);
            else
                legacy.DropDownItems.Add(item);
        }
        parent.DropDownOpening += (s, e) => legacy.Checked =
            st.Material() != Finish.Normal && st.Material() != Finish.LiquidGlass;
        popup.Items.Add(legacy);
        popup.Items.Add(new ToolStripSeparator());
        var edge = new ToolStripMenuItem("Show taskbar border") { Checked = st.Border, CheckOnClick = true };
        edge.Click += (s, e) =>
        {
            st.Border = edge.Checked;
            Save();
        };
        popup.Items.Add(edge);
        var color = popup.Items.Add("Accent color…", null, (s, e) => ColorPicker(st));
        parent.DropDownOpening += (s, e) =>
        { color.Enabled = edge.Enabled = st.Material() != Finish.Normal; };
        return parent;
    }
    void BuildMenu()
    {
        var oldMenu = menu;
        menu = new ContextMenuStrip();
        Prepare(menu);
        var names = new[] { "Desktop",       "Visible window",   "Maximized window", "Start opened",
                            "Search opened", "Task View opened", "Battery saver" };
        var styles = prefs.All();
        for (int i = 0; i < styles.Length; i++)
            menu.Items.Add(Profile(names[i], styles[i], i == 0));
        menu.Items.Add(new ToolStripSeparator());
        var advanced = new ToolStripMenuItem("Advanced");
        menu.Items.Add(advanced);
        Prepare(advanced.DropDown);
        var shine = new ToolStripMenuItem("Hover highlights") { Checked = prefs.Hover, CheckOnClick = true };
        shine.Click += (s, e) =>
        {
            prefs.Hover = shine.Checked;
            Save();
        };
        advanced.DropDownItems.Add(shine);
        var glow = new ToolStripMenuItem("Prismatic glow") { Checked = prefs.Glow, CheckOnClick = true };
        glow.Click += (s, e) =>
        {
            prefs.Glow = glow.Checked;
            Save();
        };
        advanced.DropDownItems.Add(glow);
        var refract =
            new ToolStripMenuItem("Refract windows behind glass") { Checked = prefs.Refraction, CheckOnClick = true };
        refract.Click += (s, e) =>
        {
            prefs.Refraction = refract.Checked;
            Save();
        };
        advanced.DropDownItems.Add(refract);
        advanced.DropDownItems.Add(
            "Edit profiles and rules…", null,
            (s, e) => Process.Start(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + config + "\""));
        advanced.DropDownItems.Add("Reload settings", null,
                                   (s, e) =>
                                   {
                                       Read();
                                       BuildMenu();
                                       dirty = true;
                                       stateDue = 0;
                                       Tick();
                                   });
        advanced.DropDownItems.Add("Refresh layout", null,
                                   (s, e) =>
                                   {
                                       refresh = 0;
                                       connectionDue = 0;
                                       dirty = true;
                                       Tick();
                                   });
        advanced.DropDownItems.Add("Reset settings…", null,
                                   (s, e) =>
                                   {
                                       if (MessageBox.Show("Restore the default Liquid Glass profile?",
                                                           "Liquid Taskbar",
                                                           MessageBoxButtons.OKCancel) == DialogResult.OK)
                                       {
                                           prefs = new Preferences();
                                           BuildMenu();
                                           Save();
                                       }
                                   });
        advanced.DropDownItems.Add("Help and updates", null,
                                   (s, e) => Process.Start("https://github.com/js664/LiquidTaskbar"));
        var pause = new ToolStripMenuItem("Pause effects") { CheckOnClick = true, Checked = paused };
        pause.Click += (s, e) =>
        {
            paused = pause.Checked;
            Tick();
        };
        menu.Items.Add(pause);
        string startup =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Liquid Taskbar.lnk");
        var launch = new ToolStripMenuItem("Start at sign-in") { Checked = File.Exists(startup) };
        launch.Click += (s, e) =>
        {
            try
            {
                if (File.Exists(startup))
                    File.Delete(startup);
                else
                {
                    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                    dynamic link = shell.CreateShortcut(startup);
                    link.TargetPath = Application.ExecutablePath;
                    link.WorkingDirectory = home;
                    link.Save();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Could not change startup");
            }
            launch.Checked = File.Exists(startup);
        };
        menu.Items.Add(launch);

        menu.Items.Add("Exit Liquid Taskbar", null, (s, e) => ExitThread());
        icon.ContextMenuStrip = menu;
        if (oldMenu != null)
            oldMenu.Dispose();
    }
}
