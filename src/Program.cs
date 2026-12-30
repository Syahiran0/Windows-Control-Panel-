using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Kommand")]
[assembly: AssemblyProduct("Kommand")]
[assembly: AssemblyVersion("4.0.0.0")]
[assembly: AssemblyFileVersion("4.0.0.0")]
[assembly: AssemblyInformationalVersion("4.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]

namespace PanelApp
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first; // these three names stay as they were, so this version can close an older one
            using (var only = new Mutex(true, @"Local\PCControlPanel.Running", out first))
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PCControlPanel.Show"))
            using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PCControlPanel.Quit"))
            {
                bool asksQuit = args.Contains("--quit");
                if (!first)
                {
                    if (!asksQuit && !OtherVersionRunning()) { show.Set(); return; }
                    quit.Set(); bool gone; try { gone = only.WaitOne(8000); } catch (AbandonedMutexException) { gone = true; }
                    if (asksQuit || !gone) return; // otherwise the old version has closed and this one takes over
                }
                if (asksQuit) return;
                Run(args.Contains("--hidden"), show, quit);
                GC.KeepAlive(only);
            }
        }

        const string OldName = "PC Control Panel"; // what the app was called before version 4

        /// Brings buttons, allowed phones and settings over from the old name, once.
        static string SettingsFolder(string root)
        {
            string now = Path.Combine(root, "Kommand"), old = Path.Combine(root, OldName);
            try { if (!Directory.Exists(now) && Directory.Exists(old)) Directory.Move(old, now); }
            catch (IOException) { try { Directory.CreateDirectory(now); File.Copy(Path.Combine(old, "settings.json"), Path.Combine(now, "settings.json"), false); } catch (IOException) { } }
            return now;
        }

        static bool OtherVersionRunning()
        {
            using (var me = Process.GetCurrentProcess())
                foreach (var p in Process.GetProcessesByName(me.ProcessName).Concat(Process.GetProcessesByName(OldName)))
                    using (p) try { if (p.Id != me.Id && p.SessionId == me.SessionId && p.MainModule.FileVersionInfo.FileVersion != me.MainModule.FileVersionInfo.FileVersion) return true; } catch (Exception) { }
            return false;
        }

        static void Run(bool hidden, WaitHandle show, WaitHandle quit)
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) { var room = Screen.PrimaryScreen.WorkingArea; Look.Scale = Pc.Real ? Math.Max(.7f, Math.Min(g.DpiX / 96f, Math.Min((room.Width - 16) / 1080f, (room.Height - 48) / 664f))) : 1; } // always fits the screen
            var folder = SettingsFolder(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            Store.Load(folder); Pc.Start();
            new Thread(() => { Pc.AppsReady.WaitOne(); Store.MakeFirstTiles(); }) { IsBackground = true }.Start();
            while (true)
                try { Server.Listen(); break; }
                catch (SocketException)
                {
                    if (MessageBox.Show("Another program is using the control panel's connection. This is probably the earlier version: close its black window, then choose Retry.", "Kommand", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry) return;
                }
            var form = new MainForm(hidden);
            new Thread(() => { while (true) { int i = WaitHandle.WaitAny(new[] { show, quit }); try { form.BeginInvoke(i == 0 ? new Action(form.Open) : form.Quit); } catch (InvalidOperationException) { } if (i == 1) return; } }) { IsBackground = true }.Start();
            Application.Run(form);
        }
    }
}
