using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Hosting;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Automation;
using WF = System.Windows.Forms;
using H = System.IntPtr;
using Color = Windows.UI.Color;
using Point = System.Drawing.Point;

partial class Glass
{
    WindowsXamlManager xaml;
    QuickPanel quick;
    void ShowQuick()
    {
        if (quick != null && !quick.IsDisposed && quick.Visible)
        {
            quick.Hide();
            return;
        }
        try
        {
            if (xaml == null)
                xaml = WindowsXamlManager.InitializeForCurrentThread();
            if (quick == null || quick.IsDisposed)
                quick = new QuickPanel(this);
            quick.Open(WF.Cursor.Position);
        }
        catch (Exception ex)
        {
            WF.MessageBox.Show(ex.Message, "Could not open Liquid Taskbar");
        }
    }
    void CloseQuick()
    {
        if (quick != null)
            quick.Dispose();
        if (xaml != null)
            xaml.Dispose();
    }

    sealed class QuickPanel : WF.Form, WF.IMessageFilter
    {
        [ComImport, Guid("e3dcd8c7-3057-4692-99c3-7b7720afda31"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IIsland
        {
            void AttachToWindow(H parent);
            H GetWindowHandle();
            void PreTranslateMessage(ref NativeMessage msg, [MarshalAs(UnmanagedType.Bool)] out bool handled);
        }
        [StructLayout(LayoutKind.Sequential)]
        struct NativeMessage
        {
            public H Window;
            public int Message;
            public H WParam, LParam;
            public uint Time;
            public Point Position;
            public uint Private;
        }
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(H h, H after, int x, int y, int w, int height, int flags);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(H h);
        [DllImport("user32.dll")]
        static extern uint GetDpiForWindow(H h);
        [DllImport("user32.dll")]
        static extern bool IsChild(H parent, H child);
        [DllImport("user32.dll")]
        static extern H SetFocus(H h);
        readonly Glass app;
        readonly DesktopWindowXamlSource source;
        readonly IIsland island;
        readonly H child;
        readonly bool dark;
        readonly string startup =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Liquid Taskbar.lnk");
        StackPanel body;
        Action current, back;
        bool dialog;
        int maxHeight, bottom;
        double scale;
        static readonly Finish[] modes = { Finish.LiquidGlass, Finish.Normal, Finish.Opaque,
                                           Finish.Clear,       Finish.Blur,   Finish.Acrylic };
        static SolidColorBrush PaintColor(byte a, byte r, byte g, byte b)
        {
            return new SolidColorBrush(Color.FromArgb(a, r, g, b));
        }
        public QuickPanel(Glass owner)
        {
            app = owner;
            Text = "Liquid Taskbar";
            ShowInTaskbar = false;
            TopMost = true;
            FormBorderStyle = WF.FormBorderStyle.None;
            StartPosition = WF.FormStartPosition.Manual;
            dark = Convert.ToInt32(Microsoft.Win32.Registry.GetValue(
                       @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                       "AppsUseLightTheme", 1)) == 0;
            BackColor = dark ? System.Drawing.Color.FromArgb(33, 33, 36) : System.Drawing.Color.FromArgb(247, 247, 249);
            source = new DesktopWindowXamlSource();
            island = (IIsland)(object)source;
            island.AttachToWindow(Handle);
            child = island.GetWindowHandle();
            int corner = 2, theme = dark ? 1 : 0;
            DwmSetWindowAttribute(Handle, 33, ref corner, 4);
            DwmSetWindowAttribute(Handle, 20, ref theme, 4);
            WF.Application.AddMessageFilter(this);
            Deactivate += (s, e) =>
            {
                if (!dialog)
                    Hide();
            };
        }
        protected override WF.CreateParams CreateParams
        {
            get {
                var p = base.CreateParams;
                p.ExStyle |= 128;
                p.ClassStyle |= 0x20000;
                return p;
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && !IsDisposed)
            {
                WF.Application.RemoveMessageFilter(this);
                if (source != null)
                    source.Dispose();
            }
            base.Dispose(disposing);
        }
        public bool PreFilterMessage(ref WF.Message m)
        {
            if (!Visible || m.Msg < 0x100 || m.Msg > 0x109 || !(m.HWnd == Handle || IsChild(Handle, m.HWnd)))
                return false;
            if (m.Msg == 0x100 && m.WParam == (H)27)
            {
                if (back == null)
                    Hide();
                else
                    back();
                return true;
            }
            var msg = new NativeMessage { Window = m.HWnd, Message = m.Msg, WParam = m.WParam, LParam = m.LParam };
            bool handled;
            island.PreTranslateMessage(ref msg, out handled);
            return handled;
        }
        public void Open(Point pt)
        {
            var area = WF.Screen.FromPoint(pt).WorkingArea;
            Location = new Point(area.Left + 5, area.Top + 5);
            scale = GetDpiForWindow(Handle) / 96d;
            int w = Math.Min(area.Width - 16, (int)Math.Round(374 * scale));
            int h = Math.Min(area.Height - 16, (int)Math.Round(546 * scale));
            Bounds = new System.Drawing.Rectangle(Math.Max(area.Left + 8, Math.Min(pt.X - w / 2, area.Right - w - 10)),
                                                  Math.Max(area.Top + 8, area.Bottom - h - 12), w, h);
            maxHeight = h;
            bottom = Bottom;
            SetWindowPos(child, H.Zero, 0, 0, ClientSize.Width, ClientSize.Height, 0x54);
            Home();
            Show();
            Activate();
            SetForegroundWindow(Handle);
            SetFocus(child);
        }
        static TextBlock TextLine(string text, int size = 14, bool bold = false)
        {
            var label = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
                                        VerticalAlignment = VerticalAlignment.Center };
            if (bold)
                label.FontWeight = Windows.UI.Text.FontWeights.SemiBold;
            return label;
        }
        static FontIcon Glyph(string symbol, int size = 16)
        {
            return new FontIcon { Glyph = symbol, FontSize = size, FontFamily = new FontFamily("Segoe Fluent Icons"),
                                  VerticalAlignment = VerticalAlignment.Center };
        }
        static Grid Pair(FrameworkElement left, FrameworkElement right)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(right, 1);
            g.Children.Add(left);
            g.Children.Add(right);
            return g;
        }
        static StackPanel Line(string glyph, string label, int size = 14)
        {
            var panel = new StackPanel { Spacing = 12, Orientation = Orientation.Horizontal,
                                         VerticalAlignment = VerticalAlignment.Center };
            panel.Children.Add(Glyph(glyph));
            panel.Children.Add(TextLine(label, size));
            return panel;
        }
        Button Clicker(string name, FrameworkElement content, Action click, bool flat = false)
        {
            var b = new Button { Content = content,
                                 MinHeight = 38,
                                 CornerRadius = new CornerRadius(7),
                                 BorderThickness = new Thickness(0),
                                 HorizontalAlignment = HorizontalAlignment.Stretch,
                                 HorizontalContentAlignment = HorizontalAlignment.Stretch,
                                 Padding = new Thickness(12, 7, 12, 7) };
            b.Background = flat   ? PaintColor(0, 0, 0, 0)
                           : dark ? PaintColor(19, 255, 255, 255)
                                  : PaintColor(255, 255, 255, 255);
            AutomationProperties.SetName(b, name);
            b.Click += (s, e) => BeginInvoke((Action)(() =>
                                                      {
                                                          if (!IsDisposed)
                                                              Try(click);
                                                      }));
            return b;
        }
        void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                dialog = true;
                try
                {
                    WF.MessageBox.Show(this, e.Message, "Liquid Taskbar");
                }
                finally
                {
                    dialog = false;
                }
            }
        }
        void Page(string title, Action here, Action parent = null)
        {
            current = here;
            back = parent;
            var grid = new Grid { RequestedTheme = dark ? ElementTheme.Dark : ElementTheme.Light,
                                  Background = PaintColor(255, BackColor.R, BackColor.G, BackColor.B),
                                  Padding = new Thickness(14, 12, 14, 12) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (parent != null)
                heading.Children.Add(Clicker("Back", Glyph("\uE72B"), parent, true));
            else
                heading.Children.Add(
                    new Image { Width = 24, Height = 24, Margin = new Thickness(6, 0, 0, 0), Source = AppImage() });
            heading.Children.Add(TextLine(title, 19, true));
            var top = Pair(heading, Clicker("Close", Glyph("\uE711", 13), Hide, true));
            top.Margin = new Thickness(0, 0, 0, 8);
            grid.Children.Add(top);
            body = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Spacing = 5,
                                    Padding = new Thickness(2, 1, 2, 3) };
            var scroll = new ScrollViewer { Content = body, HorizontalScrollMode = ScrollMode.Disabled,
                                            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                                            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetRow(scroll, 1);
            grid.Children.Add(scroll);
            var contents = body;
            Action fit = () =>
            {
                if (contents != body || !IsHandleCreated || top.ActualHeight <= 0)
                    return;
                int height =
                    Math.Min(maxHeight, (int)Math.Ceiling((contents.ActualHeight + top.ActualHeight + 36) * scale));
                if (height == Height)
                    return;
                BeginInvoke((Action)(() =>
                                     {
                                         if (contents != body || IsDisposed)
                                             return;
                                         Bounds = new System.Drawing.Rectangle(Left, bottom - height, Width, height);
                                         SetWindowPos(child, H.Zero, 0, 0, ClientSize.Width, ClientSize.Height, 0x54);
                                     }));
            };
            contents.Loaded += (s, e) => fit();
            contents.SizeChanged += (s, e) => fit();
            source.Content = grid;
        }
        static ImageSource AppImage()
        {
            using (var icon = TrayIcon()) using (var bmp = icon.ToBitmap()) using (var stream = new MemoryStream())
            {
                bmp.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                stream.Position = 0;
                var img = new Windows.UI.Xaml.Media.Imaging.BitmapImage();
                using (var ras = stream.AsRandomAccessStream()) img.SetSource(ras);
                return img;
            }
        }
        void Note(string text)
        {
            var label = TextLine(text, 13);
            label.Opacity = .77;
            label.Margin = new Thickness(6, 1, 6, 6);
            body.Children.Add(label);
        }
        void Section(string text)
        {
            var label = TextLine(text, 13, true);
            label.Margin = new Thickness(6, 7, 6, 2);
            body.Children.Add(label);
        }
        void Go(string glyph, string name, Action action)
        {
            body.Children.Add(Clicker(name, Pair(Line(glyph, name), Glyph("\uE76C", 11)), action));
        }
        void Toggle(string label, bool value, Action<bool> apply)
        {
            var toggle =
                new ToggleSwitch { OnContent = "", OffContent = "", MinWidth = 0,
                                   Width = 52,     IsOn = value,    HorizontalAlignment = HorizontalAlignment.Right };
            AutomationProperties.SetName(toggle, label);
            toggle.Toggled += (s, e) => Try(() => apply(toggle.IsOn));
            var row = Pair(TextLine(label), toggle);
            row.Margin = new Thickness(10, 0, 3, 0);
            body.Children.Add(row);
        }
        void Choose(Style style, Finish mode)
        {
            style.Mode = mode.ToString();
            style.Enabled = true;
            app.Save();
            current();
        }
        void Choice(Style style, Finish mode)
        {
            bool selected = style.Material() == mode;
            var label = Label(mode);
            var row = Pair(Line(mode == Finish.LiquidGlass ? "\uE81E" : "\uE7F4", label, 15),
                           Glyph(selected ? "\uE73E" : "", 15));
            var button = Clicker(label + (selected ? ", selected" : ""), row, () => Choose(style, mode));
            if (selected)
            {
                var accent = new Windows.UI.ViewManagement.UISettings().GetColorValue(
                    Windows.UI.ViewManagement.UIColorType.Accent);
                button.Background = PaintColor(dark ? (byte)86 : (byte)48, accent.R, accent.G, accent.B);
            }
            body.Children.Add(button);
        }
        void Home()
        {
            Page("Liquid Taskbar", Home);
            var st = app.prefs.Desktop;
            string state = app.blockedBy.Length > 0 ? "Paused by " + app.blockedBy
                           : app.paused             ? "Effects paused"
                                                    : "Active: " + Label((app.active ?? st).Material()) +
                                                          (app.savingPower ? " · Saving power" : "");
            Note(state);
            Section("Default style");
            if (app.active != null && app.active != st && !app.paused)
                Note("An automatic change is active. Review Automatic changes below.");
            Choice(st, Finish.LiquidGlass);
            Choice(st, Finish.Normal);
            Go("\uE81E",
               "Legacy options" + (st.Material() == Finish.Normal || st.Material() == Finish.LiquidGlass
                                       ? ""
                                       : " · " + Label(st.Material())),
               Legacy);
            Section("Customize");
            Go("\uE790", st.Material() == Finish.Normal ? "Glass effects" : "Effects and appearance",
               () => Customize(st, Home));
            Go("\uE8B7", "Automatic changes", Automation);
            Go("\uE713", "Settings", Settings);
            var actions = new Grid { Margin = new Thickness(0, 7, 0, 0), ColumnSpacing = 6 };
            actions.ColumnDefinitions.Add(new ColumnDefinition());
            actions.ColumnDefinitions.Add(new ColumnDefinition());
            var pause =
                Clicker("Pause or resume", Line(app.paused ? "\uE768" : "\uE769", app.paused ? "Resume" : "Pause"),
                        () =>
                        {
                            app.paused = !app.paused;
                            app.Tick();
                            Home();
                        });
            var quit = Clicker("Quit Liquid Taskbar", Line("\uE7E8", "Quit"),
                               () =>
                               {
                                   Hide();
                                   app.ExitThread();
                               });
            Grid.SetColumn(quit, 1);
            actions.Children.Add(pause);
            actions.Children.Add(quit);
            body.Children.Add(actions);
        }
        void Legacy()
        {
            Page("Legacy options", Legacy, Home);
            Note("Choose a full-width taskbar finish.");
            foreach (var m in modes.Skip(2))
                Choice(app.prefs.Desktop, m);
            if (modes.Skip(2).Contains(app.prefs.Desktop.Material()))
                Go("\uE790", "Accent and border", () => Appearance(app.prefs.Desktop, Legacy, false));
        }
        void Customize(Style st, Action parent)
        {
            Appearance(st, parent, true);
        }
        void Appearance(Style st, Action parent, bool global)
        {
            Action here = () => Appearance(st, parent, global);
            Page(global ? "Effects and appearance" : "Accent and border", here, parent);
            if (global)
            {
                Section("Liquid Glass effects");
                Toggle("Hover highlights", app.prefs.Hover,
                       v =>
                       {
                           app.prefs.Hover = v;
                           app.Save();
                       });
                Toggle("Prismatic glow", app.prefs.Glow,
                       v =>
                       {
                           app.prefs.Glow = v;
                           app.Save();
                       });
                Toggle("Refract windows behind glass", app.prefs.Refraction,
                       v =>
                       {
                           app.prefs.Refraction = v;
                           app.Save();
                       });
                Note("These switches apply wherever Liquid Glass is active.");
            }
            Section(Label(st.Material()));
            if (st.Material() == Finish.Normal)
            {
                Note("Windows controls the default color and border.");
                return;
            }
            Toggle("Show taskbar border", st.Border,
                   v =>
                   {
                       st.Border = v;
                       app.Save();
                   });
            Go("\uE2B1", "Accent color", () => ColorPage(st, here));
        }
        void ColorPage(Style st, Action parent)
        {

            Page("Accent color", () => ColorPage(st, parent), parent);
            var input = new ColorPicker { IsAlphaEnabled = st.Material() != Finish.Opaque,
                                          IsMoreButtonVisible = true,
                                          IsColorChannelTextInputVisible = false,
                                          IsHexInputVisible = true,
                                          IsColorPreviewVisible = true,
                                          Color = Color.FromArgb((byte)(st.Accent >> 24), (byte)(st.Accent >> 16),
                                                                 (byte)(st.Accent >> 8), (byte)st.Accent),
                                          HorizontalAlignment = HorizontalAlignment.Center };
            if (st.Material() != Finish.Opaque)
                Note("Move the opacity slider right to make the tint visible.");

            body.Children.Add(Clicker("Apply color", Line("\uE73E", "Apply color"),
                                      () =>
                                      {
                                          var c = input.Color;
                                          st.Accent = (c.A << 24) | (c.R << 16) | (c.G << 8) | c.B;
                                          app.Save();
                                          parent();
                                      }));
            body.Children.Add(input);
        }
        void Automation()
        {
            Page("Automatic changes", Automation, Home);
            Note("Choose when an app or Windows panel should override your taskbar style.");
            var names = new[] { "App visible", "App maximized", "Start menu", "Search", "Task View" };
            int i = 0;
            var prefs = app.prefs;
            foreach (var style in new[] { prefs.Visible, prefs.Maximized, prefs.Start, prefs.Search, prefs.Overview })
            {
                string label = names[i++];
                var status = TextLine(style.Enabled ? Label(style.Material()) : "Keep current", 13);
                status.Opacity = .75;
                var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
                right.Children.Add(status);
                right.Children.Add(Glyph("\uE76C", 11));
                body.Children.Add(Clicker(label, Pair(TextLine(label), right), () => Override(label, style)));
            }
        }
        void Override(string label, Style st)
        {
            Page(label, () => Override(label, st), Automation);
            Note("Choose Keep current to turn off this override.");
            body.Children.Add(Clicker("Keep current", Pair(TextLine("Keep current"), Glyph(st.Enabled ? "" : "\uE73E")),
                                      () =>
                                      {
                                          st.Enabled = false;
                                          app.Save();
                                          Automation();
                                      }));
            foreach (var m in modes.Take(2))
            {
                var name = Label(m);
                body.Children.Add(Clicker(name,
                                          Pair(TextLine(name), Glyph(st.Enabled && st.Material() == m ? "\uE73E" : "")),
                                          () =>
                                          {
                                              st.Mode = m.ToString();
                                              st.Enabled = true;
                                              app.Save();
                                              Automation();
                                          }));
            }
            Go("\uE81E", "Legacy options", () => LegacyOverride(label, st));
            if (st.Enabled && st.Material() != Finish.Normal)
                Go("\uE790", "Accent and border", () => Appearance(st, () => Override(label, st), false));
        }
        void LegacyOverride(string label, Style st)
        {
            Page("Legacy options", () => LegacyOverride(label, st), () => Override(label, st));
            Note(label);
            foreach (var m in modes.Skip(2))
                Choice(st, m);
        }
        void Settings()
        {
            Page("Settings", Settings, Home);
            Toggle("Start at sign-in", File.Exists(startup),
                   v =>
                   {
                       if (v)
                       {
                           dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                           dynamic link = shell.CreateShortcut(startup);
                           link.TargetPath = WF.Application.ExecutablePath;
                           link.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                           link.Save();
                       }
                       else if (File.Exists(startup))
                           File.Delete(startup);
                   });
            Section("Power");
            Toggle("Reduce effects on battery saver", app.prefs.ReduceOnBattery,
                   v =>
                   {
                       app.prefs.ReduceOnBattery = v;
                       app.Save();
                   });
            Note("Keeps your style and pauses highlights, glow and refraction while Windows saves power.");
            Section("Troubleshooting");
            Go("\uE7BA", "Conflict protection", Conflicts);
            Go("\uE895", "Refresh taskbar layout",
               () =>
               {
                   app.refresh = app.connectionDue = 0;
                   app.dirty = true;
                   app.Tick();
                   Hide();
               });
            Go("\uE897", "Help and updates", () => Process.Start("https://github.com/js664/LiquidTaskbar"));
            Section("Advanced");
            Go("\uE70F", "Edit profiles and rules",
               () => Process.Start(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + app.config + "\""));
            Go("\uE72C", "Reload settings",
               () =>
               {
                   app.Read();
                   app.dirty = true;
                   app.stateDue = 0;
                   app.Tick();
                   Home();
               });
            Go("\uE777", "Reset settings…",
               () =>
               {
                   dialog = true;
                   try
                   {
                       if (WF.MessageBox.Show(this, "Reset appearance, automatic changes and window rules?",
                                              "Liquid Taskbar", WF.MessageBoxButtons.OKCancel) == WF.DialogResult.OK)
                       {
                           app.prefs = new Preferences();
                           app.lastAppStyle = null;
                           app.Save();
                           Home();
                       }
                   }
                   finally
                   {
                       dialog = false;
                   }
               });
        }
        void Conflicts()
        {
            Page("Conflict protection", Conflicts, Settings);
            app.ScanConflicts(false);
            Note(app.blockedBy.Length == 0 ? "No other known taskbar tools are running."
                                           : "Effects paused while " + app.blockedBy + " is running.");
            foreach (string name in ConflictApps.Names)
                Go("\uECAA", name, () => Conflict(name));
            Go("\uE713", "Windows startup settings", () => Process.Start("ms-settings:startupapps"));
        }
        void Conflict(string name)
        {
            Page(name, () => Conflict(name), Conflicts);
            Toggle("Request close at launch", ConflictApps.AutoClose(name), v => ConflictApps.SetAutoClose(name, v));
            Note("Sends a normal request to close this app when Liquid Taskbar starts.");
            if (ConflictApps.Running(name))
                Go("\uE711", "Request close now",
                   () =>
                   {
                       ConflictApps.Running(name, true);
                       Conflicts();
                   });
            Section("Startup entries");
            var list = ConflictApps.Entries(name).ToList();
            if (list.Count == 0)
                Note("No supported startup entry.");
            foreach (var entry in list)
            {
                bool restore = entry.CanRestore(name);
                if (!restore && !ConflictApps.Entry.Enabled(entry.Store, entry.Read()))
                {
                    Note("Off or managed · " + entry.Label);
                    continue;
                }
                Go("\uE713", (restore ? "Restore startup" : "Disable startup") + " · " + entry.Label,
                   () =>
                   {
                       entry.Change(name, restore);
                       Conflict(name);
                   });
            }
        }
    }
}
