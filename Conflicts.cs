using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using H = System.IntPtr;

// Only known local apps in the current session are candidates for a close request.
// Startup entries are discovered afresh. Saved preferences cannot specify a target.
static class ConflictApps
{
    internal static readonly string[] Names = { "TranslucentTB", "TaskbarTB", "RoundedTB" };
    const string Settings = @"Software\LiquidTaskbar\ConflictProtection";
    const string Windows = @"Software\Microsoft\Windows\CurrentVersion\";
    const string Packages = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\";
    static readonly int session = Process.GetCurrentProcess().SessionId;

    [DllImport("user32.dll")] static extern H FindWindow(string cls, string name);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(H hwnd, out int pid);
    [DllImport("user32.dll")] static extern bool PostMessage(H hwnd, int message, H wparam, H lparam);

    internal static bool AutoClose(string name)
    {
        using (var key = Registry.CurrentUser.OpenSubKey(Settings))
            return key != null && Equals(key.GetValue(name), 1);
    }
    internal static void SetAutoClose(string name, bool enabled)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(Settings))
            key.SetValue(name, enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    internal static bool Running(string name, bool requestClose = false)
    {
        bool running = false;
        foreach (Process app in Process.GetProcessesByName(name))
        using (app)
        {
            try
            {
                if (app.SessionId != session || app.HasExited) continue;
                running = true;
                if (!requestClose) continue;
                int pid;
                H tray = name == "TranslucentTB" ? FindWindow("TrayWindow", name) : H.Zero;
                if (tray != H.Zero && GetWindowThreadProcessId(tray, out pid) != 0 && pid == app.Id)
                    PostMessage(tray, 0x10, H.Zero, H.Zero);
                else app.CloseMainWindow();
            }
            catch (InvalidOperationException) { } // Already closing.
            catch (System.ComponentModel.Win32Exception) { } // Respect process boundaries.
        }
        return running;
    }

    internal static bool Matches(string name, string command)
    {
        if (String.IsNullOrWhiteSpace(command) || !Names.Contains(name)) return false;
        string text = Environment.ExpandEnvironmentVariables(command.Trim());
        if (text.StartsWith("\""))
        {
            int end = text.IndexOf('"', 1);
            if (end < 0) return false;
            text = text.Substring(1, end - 1);
        }
        else
        {
            int end = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (end < 0 || (text.Length > end+4 && !Char.IsWhiteSpace(text[end+4]))) return false;
            text = text.Substring(0, end+4);
        }
        return String.Equals(text.Substring(text.LastIndexOf('\\')+1), name+".exe", StringComparison.OrdinalIgnoreCase);
    }

    // Use Windows startup approval flags, never move shortcuts or delete Run commands.
    internal class Entry
    {
        internal string Path, Value, Identity, Label;
        internal bool Store;
        internal object Read()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(Path))
                return key == null ? null : key.GetValue(Value);
        }
        internal static bool Enabled(bool store, object value)
        {
            if (store) return Equals(value, 2); // Enabled, excluding policy-managed states.
            var bytes = value as byte[];
            return value == null || (bytes != null && bytes.Length == 12 && BitConverter.ToInt32(bytes,0) == 2);
        }
        internal static byte[] DisabledBytes()
        {
            var bytes = new byte[12];
            bytes[0] = 3;
            BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(bytes,4);
            return bytes;
        }
        static string Encode(object val)
        {
            if (val == null) return "absent";
            if (val is byte[]) return Convert.ToBase64String((byte[])val);
            return val.ToString();
        }
        internal string BackupPath(string app)
        {
            using (var hash = System.Security.Cryptography.SHA256.Create())
            {
                byte[] id = System.Text.Encoding.UTF8.GetBytes(Path+"\n"+Value+"\n"+Identity);
                return Settings + "\\" + app + "\\" + BitConverter.ToString(hash.ComputeHash(id));
            }
        }
        internal bool CanRestore(string app)
        {
            using (var saved = Registry.CurrentUser.OpenSubKey(BackupPath(app)))
                return saved != null && Equals(saved.GetValue("Disabled"), Encode(Read()));
        }
        internal void Change(string app, bool restore)
        {
            if (!Entries(app).Any(e => e.BackupPath(app) == BackupPath(app)))
                throw new InvalidOperationException("The startup entry changed. Reopen this menu.");
            var old = Read();
            string backup = BackupPath(app);
            using (var target = Registry.CurrentUser.CreateSubKey(Path))
            {
                if (restore)
                {
                    if (!CanRestore(app)) throw new InvalidOperationException("Windows changed this entry. No changes were made.");
                    using (var saved = Registry.CurrentUser.OpenSubKey(backup))
                    {
                        string original = saved.GetValue("Original") as string;
                        if (Store && original=="2") target.SetValue(Value, 2, RegistryValueKind.DWord);
                        else if (!Store && original=="absent") target.DeleteValue(Value, false);
                        else if (!Store && Enabled(false, Convert.FromBase64String(original)))
                            target.SetValue(Value, Convert.FromBase64String(original), RegistryValueKind.Binary);
                        else throw new InvalidDataException("The saved startup value is invalid.");
                    }
                    Registry.CurrentUser.DeleteSubKey(backup, false);
                }
                else
                {
                    if (!Enabled(Store,old)) throw new InvalidOperationException("This startup entry is no longer enabled.");
                    object disabled = Store ? (object)1 : DisabledBytes();
                    using (var saved = Registry.CurrentUser.CreateSubKey(backup))
                    {
                        saved.SetValue("Original", Encode(old));
                        saved.SetValue("Disabled", Encode(disabled));
                    }
                    target.SetValue(Value, disabled, Store ? RegistryValueKind.DWord : RegistryValueKind.Binary);
                }
            }
        }
    }

    internal static IEnumerable<Entry> Entries(string app)
    {
        using (var packages = Registry.CurrentUser.OpenSubKey(Packages))
        {
            if (packages != null)
            foreach (var family in packages.GetSubKeyNames())
            {
                if (family.IndexOf(app, StringComparison.OrdinalIgnoreCase)<0) continue;
                string path=Packages+family;
                using(var root=Registry.CurrentUser.OpenSubKey(path))
                {
                    if (root==null) continue;
                    foreach(var task in root.GetSubKeyNames())
                    {
                        if (!task.Equals(app,StringComparison.OrdinalIgnoreCase) &&
                            !task.Equals(app+"Startup",StringComparison.OrdinalIgnoreCase)) continue;
                        var item=new Entry{Path=path+"\\"+task, Value="State", Identity=family, Label="Store", Store=true};
                        if(item.Read() is int)yield return item;
                    }
                }
            }
        }
        using(var run=Registry.CurrentUser.OpenSubKey(Windows+"Run"))
        {
            if(run!=null)
            foreach(string value in run.GetValueNames())
            {
                string cmd=run.GetValue(value) as string;
                if(Matches(app,cmd))
                    yield return new Entry{Path=Windows+@"Explorer\StartupApproved\Run",Value=value,Identity=cmd,Label="Run · "+value};
            }
        }
        string folder=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        if(!Directory.Exists(folder))yield break;
        foreach(string file in Directory.GetFiles(folder,"*.lnk"))
        {
            string target=ReadShortcut(file);
            if(Matches(app,"\""+target+"\""))
                yield return new Entry{Path=Windows+@"Explorer\StartupApproved\StartupFolder",Value=System.IO.Path.GetFileName(file),Identity=target,Label=System.IO.Path.GetFileName(file)};
        }
    }
    static string ReadShortcut(string file)
    {
        dynamic shell=null, link=null;
        try{
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            link=shell.CreateShortcut(file);
            return link.TargetPath;
        }catch(COMException){return null;}
        finally{
            if(link!=null)Marshal.ReleaseComObject(link);
            if(shell!=null)Marshal.ReleaseComObject(shell);
        }
    }
}

partial class Glass
{
    readonly Timer conflictTimer=new Timer{Interval=3000};
    readonly Stopwatch startupClock=new Stopwatch();
    readonly HashSet<string> requested=new HashSet<string>();
    string blockedBy="";
    void StartConflictCheck()
    {
        startupClock.Start();
        conflictTimer.Tick+=(s,e)=>{ScanConflicts(true);Tick();};
        ScanConflicts(true);
    }
    void ScanConflicts(bool startup)
    {
        // Catch apps launched slightly later at sign-in without polling all session.
        bool initial=startup && startupClock.Elapsed.TotalSeconds<16;
        var found=new List<string>();
        foreach(var name in ConflictApps.Names)
        {
            if(!ConflictApps.Running(name))continue;
            found.Add(name);
            if(initial && ConflictApps.AutoClose(name) && requested.Add(name))
                ConflictApps.Running(name,true);
        }
        var previous=blockedBy;
        blockedBy=String.Join(", ",found);
        conflictTimer.Enabled=initial||found.Count!=0;
        if(previous==blockedBy)return;
        if(found.Count!=0)
        {
            icon.Text="Liquid Taskbar · Conflict detected";
            icon.ShowBalloonTip(4500,"Taskbar effects paused",blockedBy+" is running. Open Conflict protection in the tray menu.",ToolTipIcon.Warning);
        }
        else
        {
            dirty=true;
            icon.Text="Liquid Taskbar";
        }
    }
}
