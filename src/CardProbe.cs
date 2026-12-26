using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using MouseBattery;

// Interactive smoke harness for the owned hover card. Publishes a synthetic
// live snapshot plus a synthetic 30-day history to the real taskbar component,
// then keeps the pill alive long enough for tools/card-smoke.ps1 to hover and
// click it. Explicitly simulated integration probe, never part of the product.
class CardProbe {
    static long NowMs { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } }
    [STAThread] static int Main(string[] args) {
        string dir=args.Length>0 ? args[0] : Path.Combine(Path.GetTempPath(),"card-probe");
        int seconds=args.Length>1 ? int.Parse(args[1]) : 90;
        int theme=args.Length>2 ? int.Parse(args[2]) : 0; // 0 follow system, 1 force light, 2 force dark
        Directory.CreateDirectory(dir);
        if(Process.GetProcessesByName("MouseBattery").Length!=0) throw new Exception("Stop the real reader first");
        long now=NowMs;
        var history=new BatteryHistory(dir);
        history.Clear();
        // Two devices: PRO X 2 DEX (gaming, mauve) discharging with charging
        // cycles and a deliberate 6-hour gap; Signature M750 (office, sapphire).
        AddSeries(history,"unit-prox","PRO X 2 DEX",0,now,true);
        AddSeries(history,"unit-m750","Signature Plus M750 L",1,now,false);
        history.MarkDirty();
        var publisher=new TaskbarPublisher();
        publisher.PublishHistory(history);
        var host=new NativeHost();
        var state=new DisplayState();
        var clock=Stopwatch.StartNew();
        string statusPath=Path.Combine(dir,"status.txt");
        string lastStatus=null;
        try {
            while(clock.Elapsed.TotalSeconds<seconds) {
                long el=clock.ElapsedMilliseconds;
                var r1=BatteryReading.Parse(new byte[]{77,4,0,0},"PRO X 2 DEX","unit-prox","2.4G");
                r1.Path="hid#vid_046d&pid_c54d&mi_02#probe1"; r1.Gaming=true;
                var r2=BatteryReading.Parse(new byte[]{85,4,0,0},"Signature Plus M750 L","unit-m750","蓝牙");
                r2.Path="hid#vid_046d&pid_b02c&mi_02#probe2"; r2.Gaming=false;
                state.Apply(new[]{r1,r2},el);
                state.SetActive("unit-prox");
                publisher.MarkSuccess();
                publisher.Publish(state,el,0,false,theme);
                try { host.Maintain(); } catch(Win32Exception e) { lastStatus="ERROR "+e.Message; }
                string st=clock.ElapsedMilliseconds+"\n"+host.Status;
                if(st!=lastStatus) {
                    try { File.WriteAllText(statusPath,st,Encoding.UTF8); } catch(IOException) { }
                    lastStatus=st;
                }
                Thread.Sleep(250);
            }
        } finally {
            try { publisher.Dispose(); } catch { }
            try { host.Dispose(); } catch { }
        }
        return 0;
    }
    static void AddSeries(BatteryHistory history,string unit,string name,int variant,long now,bool gaming) {
        long start=now-30L*24*3600*1000;
        long step=3L*3600*1000;
        long gapStart=now-9*3600*1000, gapEnd=now-3*3600*1000; // 6h gap in the last 24h
        for(long t=start;t<=now;t+=step) {
            double ageDays=(t-start)/(24.0*3600*1000);
            double cycle=(ageDays+(variant==0?0.0:1.7))%4.2;
            int pct=(int)Math.Round(100.0-(cycle/4.2)*92.0);
            if(pct<4) pct=4;
            int chg=cycle>3.75 ? 1 : 0;
            if(t>=gapStart && t<gapEnd) continue;
            var bits=new byte[]{(byte)pct,0,(byte)chg,0};
            var r=BatteryReading.Parse(bits,name,unit,"2.4G"); r.Gaming=gaming;
            history.Record(new[]{r},t);
        }
        // final live point: displayed device is at 77% (probe snapshot matches)
        int finalPct=variant==0?77:85;
        var last=BatteryReading.Parse(new byte[]{(byte)finalPct,0,0,0},name,unit,"2.4G"); last.Gaming=gaming;
        history.Record(new[]{last},now);
    }
}
