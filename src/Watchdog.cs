using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace MouseBattery {
// A tiny resident helper that restarts the battery reader when an external
// process kills it outright (e.g. an exam client restarting Explorer). It owns
// no window, no tray icon and no taskbar injection: the only job is to notice
// that the reader died and start it again. The host, not this helper, owns the
// battery/HID work, so a crash in the reader cannot take the watchdog down
// with it.
//
// Handshake with the host (src/Program.cs):
//   host start  -> Reset(WatchSuspendName): "I am alive, guard me"
//   host exit   -> Set  (WatchSuspendName): "I quit on purpose, do not relaunch"
//   host killed -> nothing is signalled, the event stays Reset -> relaunch.
// The event is session-scoped and stays alive as long as this helper holds a
// handle to it, which is exactly what distinguishes a hard kill from a quit.
//
// The helper never starts the tool on its own: it only brings back a tool it
// has seen running. "Is the tool running" is the existence of the host's
// single-instance mutex, which is true for an instance started from any
// folder, and while the tool is alive the helper blocks on its process handle
// instead of polling.
internal static class Watchdog {
    const string WatchMutex=@"Local\MouseBatteryTray.Watch.1";
    internal const string WatchSuspendName=@"Local\MouseBatteryTray.WatchSuspend.1";
    // The host's single-instance mutex (Program.Main). While a handle to it is
    // open anywhere, some MouseBattery.exe owns the tool.
    internal const string InstanceName=@"Local\MouseBatteryTray.Instance.1";
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName="HidMonitor";
    const int PollMs=2000;
    const int SuspendedPollMs=6000;
    const int RapidWindowSec=30;
    const int RapidLimit=3;
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);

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
            return Guard(appDir,Path.Combine(appDir,"MouseBattery.exe"),"MouseBattery",InstanceName,WatchSuspendName,
                Path.Combine(appDir,"data","watchdog.log"));
        }
    }

    // The whole watchdog loop, with every name it touches passed in so the
    // contract test (src/WatchdogTests.cs) can run it against dummy processes.
    internal static int Guard(string appDir,string target,string processName,string instanceName,string suspendName,string logPath) {
        using(var suspend=new EventWaitHandle(false,EventResetMode.ManualReset,suspendName)) {
            bool seen=false; // the tool was running at least once since this helper started
            int watchedPid=0;
            DateTime lastLaunch=DateTime.MinValue;
            int rapid=0;
            while(true) {
                // Read the suspend state after waiting, never before: a
                // deliberate host exit sets the event while we were blocked,
                // and acting on a stale earlier value would relaunch a process
                // the user just closed.
                if(suspend.WaitOne(0)) { Thread.Sleep(SuspendedPollMs); continue; }
                Process host=null;
                if(HostRunning(instanceName)) {
                    seen=true;
                    host=FindHost(processName);
                    if(host!=null && host.Id!=watchedPid) { watchedPid=host.Id; Log(logPath,"watching "+processName+".exe pid="+watchedPid); }
                } else {
                    // Never start the tool on our own. At logon the host's own
                    // Run entry starts it; a helper that launches a host it has
                    // never seen running defeats the "start with Windows"
                    // switch and races that launch (the losing instance signals
                    // the settings window open).
                    if(!seen) { Thread.Sleep(PollMs); continue; }
                    // A logoff ends the host without the handshake. Do not fight it.
                    if(IsShuttingDown()) { Thread.Sleep(SuspendedPollMs); continue; }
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
                        host=Process.Start(psi);
                        watchedPid=host.Id;
                        Log(logPath,"relaunched "+processName+".exe pid="+watchedPid+" (rapid="+rapid+")");
                    } catch(Exception e) { Log(logPath,"start failed: "+e.Message); }
                }
                // While the tool is alive, block on its process handle instead
                // of polling: nothing wakes up until it really exits.
                if(host!=null) { WaitOn(host,logPath); host.Dispose(); }
                else Thread.Sleep(PollMs);
            }
        }
    }

    // The host's single-instance mutex exists exactly while some instance
    // holds it, from any folder. The handle is dropped at once: kept, it would
    // hold the mutex open after the host exits and read as "still running".
    static bool HostRunning(string instanceName) {
        Mutex holder;
        if(!Mutex.TryOpenExisting(instanceName,out holder)) return false;
        holder.Dispose();
        return true;
    }
    // The process to wait on. With the single-instance mutex held there is one
    // that matters; a second instance (the user double-clicked the exe) exits
    // at once, so waiting on it just returns early and the next pass picks the
    // right one. No module list is read: that enumeration was the whole cost
    // of the old 2 s poll and failed intermittently for processes that were
    // still starting.
    static Process FindHost(string processName) {
        foreach(var p in Process.GetProcessesByName(processName)) {
            bool alive=false;
            try { alive=!p.HasExited; } catch(InvalidOperationException) { } catch(Win32Exception) { }
            if(alive) return p;
            p.Dispose();
        }
        return null;
    }
    static bool waitFailureLogged;
    // No handle to wait on (access denied, process already gone): let the next
    // pass look again instead of spinning. Logged once - a steady failure is a
    // condition to read in the log, not a line per poll.
    static void WaitOn(Process host,string logPath) {
        try { host.WaitForExit(Timeout.Infinite); }
        catch(Win32Exception e) { WaitFailed(logPath,e.Message); }
        catch(InvalidOperationException e) { WaitFailed(logPath,e.Message); }
    }
    static void WaitFailed(string logPath,string message) {
        if(!waitFailureLogged) { waitFailureLogged=true; Log(logPath,"wait failed: "+message); }
        Thread.Sleep(PollMs);
    }
    // SM_SHUTTINGDOWN is nonzero once a shutdown or logoff is in progress.
    internal static bool IsShuttingDown() { return GetSystemMetrics(0x2000)!=0; }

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
