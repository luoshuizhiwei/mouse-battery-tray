using System;
using System.Drawing;
using System.IO;
using MouseBattery;
internal static class Tests {
    static int count;
    static void Check(bool valid,string name) { if(!valid) throw new Exception("FAIL: "+name); count++; Console.WriteLine("PASS: "+name); }
    static int HistoryDeviceCount(byte[] payload) {
        using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(payload))) {
            uint magic=r.ReadUInt32(); if(magic!=0x48495354u) throw new Exception("bad history magic");
            r.ReadUInt32(); return (int)r.ReadUInt32();
        }
    }
    static int Main(string[] args) {
        var wired=BatteryReading.Parse(new byte[]{0x5F,8,1,1},"PRO X 2 DEX","unit-prox","有线");
        wired.Path="\\\\?\\hid#vid_046d&pid_c54d&mi_02#test"; wired.Gaming=true;
        var wireless=BatteryReading.Parse(new byte[]{0x5F,8,0,0},"PRO X 2 DEX","unit-prox","2.4G");
        wireless.Path=wired.Path; wireless.Gaming=true;
        Check(wired.Percent==95 && wired.ChargeText=="正在充电","captured wired report: 95%, charging");
        Check(wireless.Percent==95 && wireless.ChargeText=="未充电","captured wireless report: 95%, discharging");
        foreach(var bad in new[]{new byte[0],new byte[]{95,8,1},new byte[]{101,8,0,0},new byte[]{255,8,0,0}}) {
            bool rejected=false; try { BatteryReading.Parse(bad,"","",""); } catch(IOException) { rejected=true; }
            Check(rejected,"reject malformed/out-of-range external battery payload "+BitConverter.ToString(bad));
        }
        Check(BatteryReading.Parse(new byte[]{0,1,0,0},"","","").Percent==0,"zero is a valid percentage, not missing");
        Check(BatteryReading.Parse(new byte[]{100,8,3,1},"","","").ChargeText=="已充满","full charge status");
        Check(BatteryReading.Parse(new byte[]{80,4,99,0},"","","").ChargeText.Contains("未知"),"unknown charging status stays explicitly unknown");
        var state=new DisplayState();
        Check(!state.Visible(0),"cold start with no device stays hidden");
        state.Apply(new[]{wired},1000);
        Check(state.Visible(1000) && state.Tooltip(1000).Contains("PRO X 2 DEX") && state.Tooltip(1000).IndexOf('\n')<0,"valid device shows a clean single-line tooltip (personality rides reserved field)");
        state.MarkFailed(new[]{wired.Path},6000);
        Check(state.Visible(15999) && state.DisplayedFailed(15999),"a failed read keeps the last reading, already dimmed");
        Check(state.Visible(16000) && state.DisplayedFailed(16000),"a sleeping mouse keeps its last reading instead of blanking the pill");
        state.Apply(new[]{wireless},17000);
        Check(state.Visible(17000) && !state.DisplayedFailed(17000) && state.Displayed(17000).Connection=="2.4G","reconnect restores icon and current transport");
        Check(state.Visible(32000) && state.DisplayedFailed(32000),"stale data stays visible but dimmed");
        Check(!state.Visible(17000+DisplayState.HideMs),"a reading older than 15 minutes is retired");
        var m750=BatteryReading.Parse(new byte[]{85,8,0,0},"Signature Plus M750 L","unit-m750","蓝牙"); m750.Gaming=false;
        m750.Path="\\\\?\\hid#{00001812-0000-1000-8000-00805f9b34fb}_dev_vid&02046d_pid&b02c_rev&0014";
        var proX=BatteryReading.Parse(new byte[]{95,8,0,0},"PRO X 2 DEX","unit-prox","2.4G"); proX.Gaming=true;
        proX.Path=wired.Path;
        state.Apply(new[]{proX,m750},40000);
        Check(state.Tooltip(40000).Contains("PRO X 2 DEX") && state.Tooltip(40000).Contains("M750"),"hover lists every known mouse");
        Check(state.Tooltip(40000).Contains("PRO X 2 DEX") && state.Tooltip(40000).Contains("Signature Plus M750 L") && state.Tooltip(40000).Contains("95% · 2.4G") && state.Displayed(40000).Percent==85 && !state.Tooltip(40000).Contains("办公"),"tooltip lists both mice without any category word");
        state.SetActive("unit-m750");
        Check(state.Displayed(40000).UnitId=="unit-m750","raw-input active device wins the pill");
        state.Apply(new[]{m750},52000);
        Check(state.Displayed(52000).UnitId=="unit-m750","active device keeps priority while its reading is fresh");
        state.Apply(new[]{proX},58000);
        state.SetActive("unit-prox");
        Check(state.Displayed(58000).UnitId=="unit-prox","switching mice moves the pill");
        Check(state.Tooltip(58000).Contains("\nSignature Plus M750 L · 85% · 蓝牙"),"idle companion stays listed while its reading is recent");
        state.SetActive("unit-m750");
        Check(state.Displayed(70000).UnitId=="unit-m750","a stale active keeps its last reading for up to 15 minutes");
        Check(state.Visible(86000),"a reading younger than 15 minutes stays visible");
        Check(state.KeyForRawPath(@"\\?\hid#vid_046d&pid_c54d&mi_00#8&77f4c7&0&0000")=="unit-prox","raw input maps the receiver by pid token");
        Check(state.KeyForRawPath(@"\\?\hid#{00001812-0000-1000-8000-00805f9b34fb}_dev_vid&02046d_pid&b02c_rev&0014_8&befd420")=="unit-m750","raw input maps the BLE gatt form");
        Check(TrayIcon.Foreground(21,false)==Color.White && TrayIcon.Foreground(20,false)!=Color.White,"20 percent warning boundary");
        Check(TrayIcon.Foreground(10,false)!=TrayIcon.Foreground(11,false),"10 percent critical boundary");
        Check(TrayIcon.Foreground(-1,false)==TrayIcon.Foreground(95,false),"missing reading keeps the normal color, not a threshold");
        using(var missing=TrayIcon.Create(-1,false,24)) Check(missing.Width==24 && missing.Height==24,"missing-reading placeholder icon renders");
        Check(TrayIcon.Render(-1,true,16)!=null,"missing-reading placeholder bitmap renders");
        using(var sheet=new Bitmap(700,180)) using(var g=Graphics.FromImage(sheet)) {
            g.Clear(Color.FromArgb(42,42,42)); g.FillRectangle(Brushes.White,0,90,700,90);
            int[] levels={-1,0,9,10,11,20,21,95,100};
            for(int row=0;row<2;row++) for(int i=0;i<levels.Length;i++) {
                using(var b=TrayIcon.Render(levels[i],row==1,16)) g.DrawImageUnscaled(b,16+i*72,10+row*90);
                using(var b=TrayIcon.Render(levels[i],row==1,24)) g.DrawImageUnscaled(b,12+i*72,40+row*90);
                using(var icon=TrayIcon.Create(levels[i],row==1,24)) Check(icon.Width==24,"native icon created "+levels[i]+" light="+(row==1));
            }
            sheet.Save(args[0],System.Drawing.Imaging.ImageFormat.Png);
        }
        // --- battery history ---
        var histRoot=Path.Combine(Path.GetDirectoryName(args[0]),"hist-test"); Directory.CreateDirectory(histRoot);
        var hReading=BatteryReading.Parse(new byte[]{95,4,0,0},"PRO X 2 DEX","unit-prox","2.4G");
        var history=new BatteryHistory(histRoot); history.Load();
        history.Record(new[]{hReading},1000);
        Check(HistoryDeviceCount(history.Serialize())==1 && history.PointCount("unit-prox")==1,"history records one device with one point");
        history.Record(new[]{hReading},2000);
        Check(history.PointCount("unit-prox")==1,"same reading inside 60s is not re-recorded");
        history.Record(new[]{BatteryReading.Parse(new byte[]{90,4,0,0},"PRO X 2 DEX","unit-prox","2.4G")},3000);
        Check(history.PointCount("unit-prox")==2,"a changed level records immediately");
        history.Record(new[]{hReading},3000+BatteryHistory.HeartbeatMs+1);
        Check(history.PointCount("unit-prox")==3,"a steady level still gets a 30-minute heartbeat");
        var jumpDir=Path.Combine(histRoot,"jump"); Directory.CreateDirectory(jumpDir);
        var jump=new BatteryHistory(jumpDir); jump.Load();
        jump.Record(new[]{hReading},1000);
        var jumpTo85=BatteryReading.Parse(new byte[]{85,4,0,0},"PRO X 2 DEX","unit-prox","2.4G");
        jump.Record(new[]{jumpTo85},2000);
        Check(jump.PointCount("unit-prox")==1,"a ten-point jump is held for confirmation");
        jump.Record(new[]{jumpTo85},3000);
        Check(jump.PointCount("unit-prox")==2,"a repeated ten-point jump is recorded");
        var spikeDir=Path.Combine(histRoot,"jump-spike"); Directory.CreateDirectory(spikeDir);
        var spike=new BatteryHistory(spikeDir); spike.Load(); spike.Record(new[]{hReading},1000);
        spike.Record(new[]{BatteryReading.Parse(new byte[]{70,4,0,0},"PRO X 2 DEX","unit-prox","2.4G")},2000);
        spike.Record(new[]{hReading},3000);
        Check(spike.PointCount("unit-prox")==1,"a one-poll jump that returns to baseline is discarded");
        var movingDir=Path.Combine(histRoot,"jump-moving"); Directory.CreateDirectory(movingDir);
        var moving=new BatteryHistory(movingDir); moving.Load(); moving.Record(new[]{hReading},1000);
        moving.Record(new[]{BatteryReading.Parse(new byte[]{80,4,0,0},"PRO X 2 DEX","unit-prox","2.4G")},2000);
        var jumpTo79=BatteryReading.Parse(new byte[]{79,4,0,0},"PRO X 2 DEX","unit-prox","2.4G");
        moving.Record(new[]{jumpTo79},3000);
        Check(moving.PointCount("unit-prox")==1,"a changing jump candidate must restart confirmation");
        moving.Record(new[]{jumpTo79},4000);
        Check(moving.PointCount("unit-prox")==2,"the replacement jump candidate is recorded after repetition");
        var chargingDir=Path.Combine(histRoot,"jump-charging"); Directory.CreateDirectory(chargingDir);
        var charging=new BatteryHistory(chargingDir); charging.Load(); charging.Record(new[]{hReading},1000);
        charging.Record(new[]{BatteryReading.Parse(new byte[]{95,4,1,0},"PRO X 2 DEX","unit-prox","2.4G")},2000);
        Check(charging.PointCount("unit-prox")==2,"a charging-state change is recorded immediately");
        // Prune only runs when a new point is added; a point 30 days older than
        // the new reading is dropped on that same add.
        var pruneDir=Path.Combine(histRoot,"prune"); Directory.CreateDirectory(pruneDir);
        var prune=new BatteryHistory(pruneDir); prune.Load();
        prune.Record(new[]{hReading},0);
        prune.Record(new[]{hReading},(long)BatteryHistory.RetentionDays*24*3600*1000+1);
        Check(prune.PointCount("unit-prox")==1,"points older than 30 days are pruned when a new reading is added");
        // Point cap: alternate the level so every step is a real change (a same
        // value would need a 30-minute gap and would hit the 30-day prune first).
        var capDir=Path.Combine(histRoot,"cap"); Directory.CreateDirectory(capDir);
        var cap=new BatteryHistory(capDir); cap.Load();
        for(int i=0;i<BatteryHistory.MaxPointsPerDevice+5;i++) {
            var r=BatteryReading.Parse(new byte[]{(byte)(i%2==0?95:90),4,0,0},"PRO X 2 DEX","unit-prox","2.4G");
            cap.Record(new[]{r},(long)(i+1)*1000);
        }
        Check(cap.PointCount("unit-prox")==BatteryHistory.MaxPointsPerDevice,"points are capped per device");
        cap.Enabled=false;
        cap.Record(new[]{BatteryReading.Parse(new byte[]{80,4,0,0},"PRO X 2 DEX","unit-prox","2.4G")},(long)(BatteryHistory.MaxPointsPerDevice+10)*(BatteryHistory.HeartbeatMs+1));
        Check(cap.PointCount("unit-prox")==BatteryHistory.MaxPointsPerDevice,"recording is stopped while the switch is off");
        cap.Enabled=true; cap.Clear();
        Check(HistoryDeviceCount(cap.Serialize())==0,"clearing history removes every device");
        Check(BatteryHistory.KeyFor(hReading)=="unit-prox","device history key is the stable serial unit id");
        // Save/load roundtrip: the on-disk column order must match what Load parses.
        var rtDir=Path.Combine(histRoot,Guid.NewGuid().ToString("N")); Directory.CreateDirectory(rtDir);
        var rt=new BatteryHistory(rtDir); rt.Load(); rt.Record(new[]{hReading},1000); rt.Save();
        var rt2=new BatteryHistory(rtDir); rt2.Load();
        Check(rt2.PointCount("unit-prox")==1 && HistoryDeviceCount(rt2.Serialize())==1,"history survives a save/load roundtrip");

        Console.WriteLine("PASS "+count+" checks"); return 0;
    }
}
