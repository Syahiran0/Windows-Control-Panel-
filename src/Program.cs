using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("PC Control Panel")]
[assembly: AssemblyProduct("PC Control Panel")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]
[assembly: AssemblyInformationalVersion("3.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]

namespace PanelApp
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first; using (var only = new Mutex(true, @"Local\PCControlPanel.Running", out first))
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PCControlPanel.Show"))
            using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PCControlPanel.Quit"))
            {
                bool asksQuit = args.Contains("--quit");
                if (!first)
                {
                    if (asksQuit) { quit.Set(); try { only.WaitOne(8000); } catch (AbandonedMutexException) { } } else show.Set();
                    return;
                }
                if (asksQuit) return;
                Run(args.Contains("--hidden"), show, quit);
                GC.KeepAlive(only);
            }
        }

        static void Run(bool hidden, WaitHandle show, WaitHandle quit)
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) { var room = Screen.PrimaryScreen.WorkingArea; Look.Scale = Pc.Real ? Math.Max(.7f, Math.Min(g.DpiX / 96f, Math.Min((room.Width - 16) / 1080f, (room.Height - 48) / 664f))) : 1; } // always fits the screen
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PC Control Panel");
            Store.Load(folder); Pc.Start();
            new Thread(() => { Pc.AppsReady.WaitOne(); Store.MakeFirstTiles(); }) { IsBackground = true }.Start();
            while (true)
                try { Server.Listen(); break; }
                catch (SocketException)
                {
                    if (MessageBox.Show("Another program is using the control panel's connection. This is probably the earlier version: close its black window, then choose Retry.", "PC Control Panel", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry) return;
                }
            var form = new MainForm(hidden);
            new Thread(() => { while (true) { int i = WaitHandle.WaitAny(new[] { show, quit }); try { form.BeginInvoke(i == 0 ? new Action(form.Open) : form.Quit); } catch (InvalidOperationException) { } if (i == 1) return; } }) { IsBackground = true }.Start();
            Application.Run(form);
        }
    }
}
