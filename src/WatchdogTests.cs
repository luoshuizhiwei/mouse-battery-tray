using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using MouseBattery;

// Contract test for the resident watchdog (src/Watchdog.cs), run against dummy
// processes under object names that are private to this run: the installed
// tool and its own watchdog are never touched. One binary plays two roles:
//   WatchdogTests.exe   orchestrator, and "watchdog <args>": Watchdog.Guard
//                       pointed at the dummy host
//   MouseBatteryDmy.exe a stand-in for MouseBattery.exe: owns the instance
//                       mutex, resets the suspend event at start, sets it on a
//                       graceful quit
// A copy of the binary under the host name is the dummy host, so the process
// name the watchdog searches for is its own.
internal static class WatchdogTests {
    const string HostName="MouseBatteryDmy";
    const string InstancePrefix=@"Local\MouseBatteryTray.WatchdogTest.Instance.";
    const string SuspendPrefix=@"Local\MouseBatteryTray.WatchdogTest.Suspend.";
    const string QuitPrefix=@"Local\MouseBatteryTray.WatchdogTest.Quit.";
    static int checks,failures;

    static int Main(string[] args) {
        string self=Process.GetCurrentProcess().MainModule.FileName;
        // The watchdog launches its host as "<host exe> --background", so the
        // dummy host can neither pick its role nor learn its names from the
        // command line: a copy under the host name reads both from its folder.
        if(string.Equals(Path.GetFileName(self),HostName+".exe",StringComparison.OrdinalIgnoreCase)) return Host(Path.GetDirectoryName(self));
        if(args.Length>0 && args[0]=="watchdog") {
            Follow(int.Parse(args[5]));
            return Watchdog.Guard(args[1],Path.Combine(args[1],HostName+".exe"),HostName,args[2],args[3],args[4]);
        }
        return Run(args.Length>0 ? args[0] : Path.Combine(Path.GetTempPath(),"mousebattery-watchdog-test"));
    }

    static int Host(string root) {
        // A deliberately slow start (fresh binary, scanner, busy machine): the
        // orchestrator's quit request may already be waiting when we get here.
        Thread.Sleep(400);
        string[] setup=File.ReadAllLines(Path.Combine(root,"host.txt")); // instance, suspend, quit, orchestrator pid
        Follow(int.Parse(setup[3]));
        bool created;
        using(var single=new Mutex(true,setup[0],out created)) {
            if(!created) return 3; // a duplicate launch; the real one signals the settings window and exits
            using(var suspend=new EventWaitHandle(false,EventResetMode.ManualReset,setup[1]))
            using(var quit=new EventWaitHandle(false,EventResetMode.AutoReset,setup[2])) {
                suspend.Reset();    // Program.Main does this first thing
                quit.WaitOne();
                suspend.Set();      // TrayContext.ExitThreadCore
            }
        }
        return 0;
    }
    // Children follow the orchestrator: a run that dies midway must not leave
    // a watchdog or a host behind.
    static void Follow(int parentPid) {
        var follower=new Thread(delegate() {
            try { using(var parent=Process.GetProcessById(parentPid)) parent.WaitForExit(); } catch { }
            Environment.Exit(0);
        });
        follower.IsBackground=true; follower.Start();
    }

    static int Run(string root) {
        string suffix=Process.GetCurrentProcess().Id.ToString();
        string instance=InstancePrefix+suffix,suspendName=SuspendPrefix+suffix,quitName=QuitPrefix+suffix;
        int me=Process.GetCurrentProcess().Id;
        string self=Process.GetCurrentProcess().MainModule.FileName;
        if(Directory.Exists(root)) Directory.Delete(root,true);
        Directory.CreateDirectory(root);
        File.Copy(self,Path.Combine(root,HostName+".exe"));
        File.WriteAllLines(Path.Combine(root,"host.txt"),new[]{instance,suspendName,quitName,me.ToString()});
        string log=Path.Combine(root,"watchdog.log");
        Process watchdog=null,host=null;
        // Held for the whole run: an auto-reset event nobody keeps a handle on
        // is destroyed as soon as the setter lets go, and a signal sent before
        // the relaunched host has opened it would be lost.
        using(var quit=new EventWaitHandle(false,EventResetMode.AutoReset,quitName)) try {
            // The tool is already running when the watchdog starts.
            host=Start(Path.Combine(root,HostName+".exe"),"");
            Thread.Sleep(500);
            watchdog=Start(self,WatchArgs(root,instance,suspendName,log,me));
            Thread.Sleep(3000);
            Check(Hosts().Length==1,"a running tool is not launched a second time");
            Check(Count(log,"relaunched")==0 && Count(log,"watching "+HostName+".exe pid="+host.Id)==1,"the watchdog attaches to the running tool and logs that once");

            // Hard kill: the instance mutex disappears and nothing is signalled.
            Process relaunched=KillAndWait(host,6.0);
            Check(relaunched!=null,"a hard-killed tool is relaunched");
            Check(WaitCount(log,"relaunched",1),"exactly one relaunch after the hard kill");
            host=relaunched;

            // Deliberate exit: the host sets the suspend event before it goes.
            if(host!=null) {
                int quitPid=host.Id;
                quit.Set();
                Check(Gone(5.0,quitPid),"the host leaves on the quit request");
                Check(NoOther(8.0,quitPid),"a deliberate exit is not relaunched");
                Check(Count(log,"relaunched")==1,"no relaunch entry after the deliberate exit");
            }

            // A watchdog that has never seen the tool running stays idle,
            // however long the tool stays away (the autostart switch wins).
            Kill(ref watchdog);
            watchdog=Start(self,WatchArgs(root,instance,suspendName,log,me));
            Thread.Sleep(5000);
            Check(Hosts().Length==0 && Count(log,"relaunched")==1,"does not start a tool it has never seen running");

            // Started by hand afterwards, then killed: guarded again.
            host=Start(Path.Combine(root,HostName+".exe"),"");
            Thread.Sleep(3000);
            Process again=KillAndWait(host,9.0);
            Check(again!=null && WaitCount(log,"relaunched",2),"a tool started by hand is guarded again after a quit");
            host=again;
        } catch(Exception e) { Check(false,"unexpected exception: "+e.GetType().Name+": "+e.Message); }
        finally {
            if(host!=null) { quit.Set(); Thread.Sleep(300); }
            Kill(ref host); Kill(ref watchdog);
            foreach(var p in Hosts()) { try { p.Kill(); } catch { } p.Dispose(); }
        }
        Console.WriteLine(failures==0 ? "PASS "+checks+" watchdog checks" : "FAIL watchdog: "+failures+" of "+checks+" checks");
        return failures==0 ? 0 : 1;
    }

    static void Check(bool valid,string name) {
        checks++;
        if(valid) { Console.WriteLine("PASS: "+name); return; }
        failures++; Console.WriteLine("FAIL: "+name);
    }
    static Process Start(string file,string arguments) {
        return Process.Start(new ProcessStartInfo(file,arguments) { UseShellExecute=false, CreateNoWindow=true });
    }
    static string WatchArgs(string root,string instance,string suspendName,string log,int parent) {
        return "watchdog \""+root+"\" \""+instance+"\" \""+suspendName+"\" \""+log+"\" "+parent;
    }
    static void Kill(ref Process process) {
        if(process==null) return;
        try { process.Kill(); } catch(SystemException) { }
        process.Dispose(); process=null;
    }
    static Process[] Hosts() { return Process.GetProcessesByName(HostName); }
    static string ReadLog(string path) {
        try { return File.Exists(path) ? File.ReadAllText(path) : ""; } catch(IOException) { return ""; }
    }
    static int Count(string path,string text) {
        string all=ReadLog(path); int found=0,at=0;
        while((at=all.IndexOf(text,at,StringComparison.Ordinal))>=0) { found++; at+=text.Length; }
        return found;
    }
    // The watchdog logs just after the new process is visible, so give the
    // line a moment instead of racing it.
    static bool WaitCount(string path,string text,int expected) {
        DateTime begin=DateTime.UtcNow;
        while((DateTime.UtcNow-begin).TotalSeconds<3) {
            if(Count(path,text)==expected) return true;
            Thread.Sleep(50);
        }
        return false;
    }
    static bool Alive(Process process) {
        try { return !process.HasExited; } catch(SystemException) { return false; }
    }
    // Kills the process and waits for a different one to take its place.
    static Process KillAndWait(Process victim,double seconds) {
        int pid=victim.Id; DateTime begin=DateTime.UtcNow;
        Kill(ref victim);
        while((DateTime.UtcNow-begin).TotalSeconds<seconds) {
            foreach(var p in Hosts()) {
                if(p.Id!=pid && Alive(p)) {
                    Console.WriteLine("      successor appeared {0:F1} s after the kill",(DateTime.UtcNow-begin).TotalSeconds);
                    return p;
                }
                p.Dispose();
            }
            Thread.Sleep(100);
        }
        return null;
    }
    // True when the process named by pid is gone within the window.
    static bool Gone(double seconds,int pid) {
        DateTime begin=DateTime.UtcNow;
        while((DateTime.UtcNow-begin).TotalSeconds<seconds) {
            bool alive=false;
            foreach(var p in Hosts()) { if(p.Id==pid && Alive(p)) alive=true; p.Dispose(); }
            if(!alive) return true;
            Thread.Sleep(100);
        }
        return false;
    }
    // True when no process other than the one named by oldPid shows up within
    // the window.
    static bool NoOther(double seconds,int oldPid) {
        DateTime begin=DateTime.UtcNow;
        while((DateTime.UtcNow-begin).TotalSeconds<seconds) {
            foreach(var p in Hosts()) {
                if(p.Id!=oldPid && Alive(p)) { p.Dispose(); return false; }
                p.Dispose();
            }
            Thread.Sleep(100);
        }
        return true;
    }
}
