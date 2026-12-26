using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

namespace MouseBattery {
// A tiny resident helper that restarts the battery reader when an external
// process kills it outright (e.g. an exam client restarting Explorer). It owns
// no window, no tray icon and no taskbar injection: the only job is a PID
// check plus a restart. The host, not this helper, owns the battery/HID work,
// so a crash in the reader cannot take the watchdog down with it.
//
// Handshake with the host (src/Program.cs):
//   host start  -> Reset(WatchSuspendName): "I am alive, guard me"
//   host exit   -> Set  (WatchSuspendName): "I quit on purpose, do not relaunch"
//   host killed -> nothing is signalled, the event stays Reset -> relaunch.
// The event is session-scoped and stays alive as long as this helper holds a
// handle to it, which is exactly what distinguishes a hard kill from a quit.
internal static class Watchdog {
    const string WatchMutex=@"Local\MouseBatteryTray.Watch.1";
    internal const string WatchSuspendName=@"Local\MouseBatteryTray.WatchSuspend.1";
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName="HidMonitor";
    const int PollMs=2000;
    const int SuspendedPollMs=6000;
    const int RapidWindowSec=30;
    const int RapidLimit=3;

    [STAThread] static int Main(string[] args) {
        if(args.Length>0 && args[0]=="--uninstall") {
            try { using(var key=Registry.CurrentUser.OpenSubKey(RunKey,true)) if(key!=null) key.DeleteValue(RunName,false); }
            catch { }
            return 0;
        }
        bool created;
        using(var single=new Mutex(true,WatchMutex,out created)) {
            if(!created) return 0;
            EnsureStartup();
            string appDir=AppDomain.CurrentDomain.BaseDirectory;
            string target=Path.Combine(appDir,"MouseBattery.exe");
            string log=Path.Combine(appDir,"data","watchdog.log");
            using(var suspend=new EventWaitHandle(false,EventResetMode.ManualReset,WatchSuspendName)) {
                DateTime lastLaunch=DateTime.MinValue;
                int rapid=0;
                while(true) {
                    bool suspended=suspend.WaitOne(0);
                    Thread.Sleep(suspended ? SuspendedPollMs : PollMs);
                    // Re-read after sleeping: a deliberate host exit sets the
                    // event during this sleep, and acting on the stale pre-sleep
                    // value would relaunch a process the user just closed.
                    if(suspend.WaitOne(0)) continue;
                    if(!File.Exists(target)) continue;
                    if(IsRunning(target)) { rapid=0; continue; }
                    // Do not fight a client that kills the reader on sight: back
                    // off after a few quick relaunches instead of spinning.
                    DateTime now=DateTime.Now;
                    if((now-lastLaunch).TotalSeconds<RapidWindowSec) {
                        if(++rapid>RapidLimit) { Thread.Sleep(Math.Min(60000,rapid*15000)); continue; }
                    } else rapid=0;
                    lastLaunch=now;
                    try {
                        var psi=new ProcessStartInfo(target,"--background") {
                            WorkingDirectory=appDir, UseShellExecute=false, CreateNoWindow=true
                        };
                        Process.Start(psi);
                        Log(log,"relaunched MouseBattery.exe (rapid="+rapid+")");
                    } catch(Exception e) { Log(log,"start failed: "+e.Message); }
                }
            }
        }
    }

    static bool IsRunning(string target) {
        foreach(var p in Process.GetProcessesByName("MouseBattery")) {
            try { if(string.Equals(p.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase)) return true; }
            catch { }
        }
        return false;
    }
    static void EnsureStartup() {
        try {
            using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                string command="\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"hidmon.exe")+"\"";
                if((key.GetValue(RunName) as string)!=command) key.SetValue(RunName,command);
            }
        } catch { }
    }
    static void Log(string path,string message) {
        try {
            var dir=Path.GetDirectoryName(path);
            if(!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var info=new FileInfo(path);
            if(info.Exists && info.Length>64*1024) File.WriteAllText(path,"",System.Text.Encoding.UTF8);
            File.AppendAllText(path,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" "+message+Environment.NewLine,System.Text.Encoding.UTF8);
        } catch { }
    }
}
}
