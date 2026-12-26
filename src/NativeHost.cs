using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace MouseBattery {
internal sealed class NativeHost : IDisposable {
    const string HealthMap=@"Local\MouseBatteryTaskbar.NativeHealth.v3";
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate uint AttachFunction(uint owner);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate uint DetachFunction();
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate uint ProbeFunction(System.Text.StringBuilder fingerprint,uint chars);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Ansi,SetLastError=true)] static extern IntPtr GetProcAddress(IntPtr module,string name);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string name,string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    readonly IntPtr library;
    string dllPath; // kept for defensive re-loads before native calls
    readonly AttachFunction attach;
    readonly DetachFunction detach;
    readonly Stopwatch timer=Stopwatch.StartNew();
    // NativeAttach blocks up to 2x10s waiting for remote threads inside
    // Explorer. Running it here keeps a retry from freezing the tray menu, the
    // settings window and the status writer on the UI thread.
    readonly object gate=new object();
    readonly EventWaitHandle attachSignal=new EventWaitHandle(false,EventResetMode.AutoReset);
    Thread attachThread;
    volatile bool stopping;
    bool attachInFlight,attachFinished;
    uint attachError,attachTargetPid;
    MemoryMappedFile mapping;
    MemoryMappedViewAccessor view;
    uint explorerPid;
    uint healthPid; // taskbar owner the cached health view belongs to
    long nextCheck;
    long nextRetry;
    long staleSince;
    int retryDelay;
    int profileFails; // consecutive profile refusals since the last taskbar handover
    bool attached,healthStale,taskbarMissing;
    internal bool Frozen; // heartbeat stopped long enough that the pill is dead
    internal Action<string> Log;
    internal bool Attached { get { return attached; } }
    // True only while the pill is actually on screen and alive: attached, the
    // taskbar window exists, and its heartbeat is fresh.
    internal bool Available { get { return attached && !taskbarMissing && !healthStale; } }
    void Note(string message) {if(Log!=null) Log(message);}
    internal string Status="等待任务栏";
    internal uint StopResult;

    private static string HashFile(string path) {
        using(var sha=SHA256.Create()) using(var file=File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
    }
    internal static string EnsureNativeComponentFile(string directory,string nativeHash,byte[] bytes) {
        string path=Path.Combine(directory,"MouseBattery.Native.dll");
        string loadPath=path;
        if(File.Exists(path) && HashFile(path)!=nativeHash)
            loadPath=Path.Combine(directory,"MouseBattery.Native.recovered.dll");
        if(!File.Exists(loadPath)) {
            string staging=loadPath+".partial";
            using(var file=new FileStream(staging,FileMode.Create,FileAccess.Write,FileShare.None)) {
                file.Write(bytes,0,bytes.Length);
                file.Flush();
            }
            if(HashFile(staging)!=nativeHash) throw new IOException("应用内部组件写入后校验失败："+staging);
            File.Move(staging,loadPath);
        }
        if(HashFile(loadPath)!=nativeHash) throw new IOException("应用内部组件校验失败："+loadPath);
        return loadPath;
    }

    internal NativeHost() {
        string taskbar=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"taskbar.dll");
        string hash;
        using(var sha=SHA256.Create()) using(var file=File.OpenRead(taskbar)) hash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
        byte[] bytes;
        using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("MouseBattery.Native.dll"))
        using(var buffer=new MemoryStream()) {resource.CopyTo(buffer);bytes=buffer.ToArray();}
        string nativeHash;
        using(var sha=SHA256.Create()) nativeHash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
        string directory=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"components",nativeHash);
        Directory.CreateDirectory(directory);
        dllPath=EnsureNativeComponentFile(directory,nativeHash,bytes);
        library=LoadLibraryEx(dllPath,IntPtr.Zero,0x100|0x800);
        if(library==IntPtr.Zero) throw new Win32Exception();
        // Support gate lives in the native probe now: a known profile answers
        // from the static table, an unknown build runs the pattern-based
        // auto-adaptation scan, and only a double miss reports unsupported.
        IntPtr probePtr=GetProcAddress(library,"NativeProbeTaskbar");
        if(probePtr==IntPtr.Zero) {FreeLibrary(library);throw new EntryPointNotFoundException("Native probe entry point unavailable");}
        var probe=(ProbeFunction)Marshal.GetDelegateForFunctionPointer(probePtr,typeof(ProbeFunction));
        var fingerprint=new System.Text.StringBuilder(64);
        if(probe(fingerprint,64)!=0) throw new NotSupportedException("当前 Windows 任务栏版本尚未适配（自动适配未命中）。程序未修改任务栏；请保留系统版本和此指纹以便适配："+hash+"（探测指纹 "+fingerprint.ToString()+"）");
        IntPtr start=GetProcAddress(library,"NativeAttach"), stop=GetProcAddress(library,"NativeDetach");
        if(start==IntPtr.Zero || stop==IntPtr.Zero) {FreeLibrary(library);throw new EntryPointNotFoundException("Native component entry points unavailable");}
        attach=(AttachFunction)Marshal.GetDelegateForFunctionPointer(start,typeof(AttachFunction));
        detach=(DetachFunction)Marshal.GetDelegateForFunctionPointer(stop,typeof(DetachFunction));
        attachThread=new Thread(AttachLoop);
        attachThread.IsBackground=true;
        attachThread.Name="MouseBattery native attach";
        attachThread.Start();
    }

    // Single owner of the injection call: one thread, one call at a time.
    private void AttachLoop() {
        while(true) {
            if(!attachSignal.WaitOne(200)) {if(stopping) break;continue;}
            uint pid;
            lock(gate) {if(stopping) break;attachInFlight=true;pid=attachTargetPid;}
            IntPtr pin=LoadLibraryEx(dllPath,IntPtr.Zero,0x100|0x800); // +1 ref: guarantee mapped during the call
            uint error;
            try { error=attach((uint)Process.GetCurrentProcess().Id); }
            finally { if(pin!=IntPtr.Zero) FreeLibrary(pin); }
            lock(gate) {attachError=error;attachTargetPid=pid;attachFinished=true;attachInFlight=false;}
        }
    }

    private uint ReadHealth(out uint owner) {
        owner=0;
        if(view==null) {
            try {mapping=MemoryMappedFile.OpenExisting(HealthMap,MemoryMappedFileRights.Read);view=mapping.CreateViewAccessor(0,4096,MemoryMappedFileAccess.Read);}
            catch(FileNotFoundException) {Status="等待任务栏组件";return 0;}
        }
        int before=view.ReadInt32(4);
        if((before&1)!=0) return 0;
        Thread.MemoryBarrier();
        uint magic=view.ReadUInt32(0),state=view.ReadUInt32(8),pid=view.ReadUInt32(12);
        ulong tick=view.ReadUInt64(16);
        byte[] init=new byte[512],layout=new byte[2048];
        view.ReadArray(24,init,0,init.Length);view.ReadArray(536,layout,0,layout.Length);
        Thread.MemoryBarrier();
        if(before!=view.ReadInt32(4)) return 0;
        if(magic!=0x3348424D) {Status="等待任务栏组件初始化";return 0;}
        owner=pid;
        Status=Encoding.Unicode.GetString(init).Split('\0')[0]+" | "+Encoding.Unicode.GetString(layout).Split('\0')[0];
        healthStale=state==2 && GetTickCount64()-tick>10000;
        if(healthStale) Status="任务栏组件未响应 | "+Status;
        return state;
    }

    // The health mapping is a session-wide named object, so a view opened
    // against a previous Explorer keeps returning that process's last values
    // after Explorer restarts. Drop it whenever the taskbar window changes
    // hands, otherwise the next read reports a dead worker as "未响应".
    private void ResetHealth() {
        if(view!=null) view.Dispose();
        if(mapping!=null) mapping.Dispose();
        view=null;mapping=null;
    }

    internal void Maintain() {
        if(timer.ElapsedMilliseconds<nextCheck) return;
        nextCheck=timer.ElapsedMilliseconds+2000;
        IntPtr taskbar=FindWindow("Shell_TrayWnd",null);
        if(taskbar==IntPtr.Zero) {
            if(!taskbarMissing) {taskbarMissing=true;Note("taskbar-missing");}
            Status="等待 Windows 任务栏恢复";return;
        }
        if(taskbarMissing) {taskbarMissing=false;Note("taskbar-back");}
        uint pid;GetWindowThreadProcessId(taskbar,out pid);
        if(healthPid!=pid) {Note("taskbar-pid "+healthPid+"->"+pid);ResetHealth();healthPid=pid;attached=false;retryDelay=0;nextRetry=0;profileFails=0;}
        uint owner;uint state=ReadHealth(out owner);
        // Harvest the background attempt instead of blocking here.
        bool done;
        uint error=0,targetPid=0;
        lock(gate) {done=attachFinished;if(done) {error=attachError;targetPid=attachTargetPid;attachFinished=false;}}
        if(done) {
            if(error!=0) {
                // A freshly restarted shell (Explorer crash, kiosk/exam clients
                // that recycle the taskbar) refuses the injection for a few
                // seconds. That is transient, not a failure of the tool.
                attached=false;
                retryDelay=retryDelay==0 ? 2000 : Math.Min(retryDelay*2,30000);
                nextRetry=timer.ElapsedMilliseconds+retryDelay;
                state=ReadHealth(out owner);
                Status="连接任务栏失败（错误 "+error+"），"+retryDelay+"ms 后重试 | "+Status;
                Note("attach-failed error="+error+" retry="+retryDelay+"ms pid="+targetPid);
            } else {attached=true;explorerPid=targetPid;retryDelay=0;nextRetry=0;state=ReadHealth(out owner);Note("attach-ok pid="+targetPid);}
        }
        bool busy;
        lock(gate) busy=attachInFlight;
        bool need=!attached || explorerPid!=pid || state==3;
        if(need && !busy && timer.ElapsedMilliseconds>=nextRetry) {
            lock(gate) {attachTargetPid=pid;attachFinished=false;attachInFlight=true;}
            attachSignal.Set();
        }
        // Liveness watchdog: the native worker rewrites its heartbeat every
        // 500ms, so a frozen tick means the injected worker is stuck or gone
        // while the taskbar process is still alive. The pill would keep showing
        // a stale percentage, so give up on it instead of pretending.
        if(state==2 && healthStale) {if(staleSince==0) staleSince=timer.ElapsedMilliseconds;}
        else staleSince=0;
        if(attached && staleSince!=0 && timer.ElapsedMilliseconds-staleSince>=30000) {
            Frozen=true;attached=false;
            Status="任务栏胶囊心跳停止 "+((timer.ElapsedMilliseconds-staleSince)/1000)+"s | "+Status;
            Note("frozen stale="+((timer.ElapsedMilliseconds-staleSince)/1000)+"s");
        }
        if(state==4) {
            // The worker refused the profile. Right after an Explorer restart
            // the task band is still being built, so the runtime chain probe
            // can miss for a few seconds; that used to degrade the tool for
            // good on the first miss. Retry with backoff, then give up.
            attached=false;
            profileFails++;
            retryDelay=retryDelay==0 ? 2000 : Math.Min(retryDelay*2,30000);
            nextRetry=timer.ElapsedMilliseconds+retryDelay;
            Note("profile-retry attempt="+profileFails+" retry="+retryDelay+"ms");
            if(profileFails>=4) throw new NotSupportedException("任务栏组件初始化失败："+Status);
        } else profileFails=0;
    }

    public void Dispose() {
        lock(gate) stopping=true;
        attachSignal.Set();
        bool stopped=true;
        if(attachThread!=null) {stopped=attachThread.Join(25000);attachThread=null;}
        if(attached) {
            IntPtr pin=LoadLibraryEx(dllPath,IntPtr.Zero,0x100|0x800);
            try { StopResult=detach(); } finally { if(pin!=IntPtr.Zero) FreeLibrary(pin); }
        } else StopResult=0;
        try {
            string log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","native-lifecycle.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            File.WriteAllText(log,DateTimeOffset.Now.ToString("o")+"\nDetachResult="+StopResult,Encoding.UTF8);
        }
        // The lifecycle record is auxiliary; a locked data directory must not break teardown.
        catch(IOException) { } catch(UnauthorizedAccessException) { }
        if(view!=null) view.Dispose();if(mapping!=null) mapping.Dispose();
        attachSignal.Close();
        // A still-running injection call owns this module: the process is on its
        // way out, so leaking one reference beats unmapping code under it.
        if(stopped) FreeLibrary(library);
    }
}
}
