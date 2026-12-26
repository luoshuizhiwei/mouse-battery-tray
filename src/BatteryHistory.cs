using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MouseBattery {
// Per-device battery history. Records only real readings, never estimates, and
// never interpolates: a point is written when the level or charging state
// changes, or on a 30-minute heartbeat while the level is steady. A level jump
// of ten points or more must repeat once before it enters history. The file is
// kept at a bounded size (30 days / 1500 points per device) so history cannot
// grow without limit, and it is written atomically so a hard kill never leaves
// a half-written row that a later load would have to distrust.
internal sealed class BatteryHistory {
    internal const int RetentionDays=30;
    internal const long MinGapMs=60000;      // same reading is not re-recorded inside a minute
    internal const long HeartbeatMs=1800000; // a steady level still gets one point every 30 minutes
    internal const int MaxPointsPerDevice=1500;
    internal const int MaxDevices=4;

    sealed class Device {
        public string Key, Name;
        public List<Point> Points=new List<Point>();
        public long LastMs;
        public int LastPercent;
        public int LastCharging;
        public bool HasPendingJump;
        public int PendingPercent, PendingCharging;
    }
    sealed class Point { public long Ms; public int Percent; public int Charging; }

    readonly Dictionary<string,Device> devices=new Dictionary<string,Device>(StringComparer.OrdinalIgnoreCase);
    string filePath;
    bool enabled=true;
    bool dirty;
    bool loaded;

    internal BatteryHistory(string directory) {
        filePath=Path.Combine(directory,"history.tsv");
    }
    internal bool Enabled { get { return enabled; } set { enabled=value; } }
    internal bool Dirty { get { return dirty; } }
    // Loaded history from a previous run must be published once even before a
    // new reading arrives, so the card shows it immediately after a restart.
    internal void MarkDirty() { dirty=true; }
    internal int PointCount(string key) { Device d; return devices.TryGetValue(key,out d) ? d.Points.Count : 0; }

    // Stable identity: the serial-derived UnitId. The device name rides along
    // for display but never changes the key, so re-enumeration does not split
    // one physical mouse into two histories.
    internal static string KeyFor(BatteryReading r) { return r.UnitId; }
    internal static string DisplayName(BatteryReading r) { return string.IsNullOrEmpty(r.Name) ? r.UnitId : r.Name; }

    internal void Load() {
        if(loaded) return;
        loaded=true;
        if(!File.Exists(filePath)) return;
        try {
            foreach(string line in File.ReadLines(filePath,Encoding.UTF8)) {
                string[] parts=line.Split('\t');
                if(parts.Length<5) continue;
                long ms; int percent,charging;
                if(!long.TryParse(parts[0],NumberStyles.None,CultureInfo.InvariantCulture,out ms)) continue;
                if(!int.TryParse(parts[3],NumberStyles.None,CultureInfo.InvariantCulture,out percent)) continue;
                if(!int.TryParse(parts[4],NumberStyles.None,CultureInfo.InvariantCulture,out charging)) continue;
                if(percent<0||percent>100) continue;
                Device d; if(!devices.TryGetValue(parts[1],out d)) { d=new Device(); d.Key=parts[1]; devices[parts[1]]=d; }
                d.Name=parts[2];
                d.Points.Add(new Point{Ms=ms,Percent=percent,Charging=charging});
            }
        } catch(IOException) { } catch(UnauthorizedAccessException) { }
        dirty=false;
    }

    // Called once per poll with every successfully read device. nowMs must be
    // wall-clock (Unix epoch milliseconds): the history outlives the process,
    // so an uptime-based clock would restart at zero after every launch.
    internal void Record(BatteryReading[] readings,long nowMs) {
        if(!enabled||readings==null) return;
        Load();
        bool added=false;
        foreach(var r in readings) {
            if(r==null||r.UnitId==null||r.Percent<0||r.Percent>100) continue;
            string key=KeyFor(r);
            Device d; if(!devices.TryGetValue(key,out d)) { d=new Device(); d.Key=key; devices[key]=d; }
            d.Name=DisplayName(r);
            int charging=r.Charging<0 ? 0 : r.Charging;
            if(d.Points.Count>0) {
                var last=d.Points[d.Points.Count-1];
                bool changed=last.Percent!=r.Percent||last.Charging!=charging;
                if(last.Percent!=r.Percent && System.Math.Abs(last.Percent-r.Percent)>=10) {
                    if(!d.HasPendingJump || d.PendingPercent!=r.Percent || d.PendingCharging!=charging) {
                        d.HasPendingJump=true; d.PendingPercent=r.Percent; d.PendingCharging=charging;
                        continue;
                    }
                }
                d.HasPendingJump=false;
                if(!changed && nowMs-last.Ms<HeartbeatMs) continue; // dedupe + heartbeat
            }
            d.Points.Add(new Point{Ms=nowMs,Percent=r.Percent,Charging=charging});
            d.LastMs=nowMs; d.LastPercent=r.Percent; d.LastCharging=charging;
            Prune(nowMs,d);
            added=true;
        }
        if(added) dirty=true;
    }

    void Prune(long nowMs,Device d) {
        long cutoff=nowMs-RetentionDays*24L*3600L*1000L;
        int remove=0;
        while(d.Points.Count>remove && d.Points[remove].Ms<cutoff) remove++;
        if(remove>0) d.Points.RemoveRange(0,remove);
        if(d.Points.Count>MaxPointsPerDevice) d.Points.RemoveRange(0,d.Points.Count-MaxPointsPerDevice);
    }

    internal void Clear() {
        devices.Clear(); loaded=true; dirty=true;
    }

    internal void Save() {
        if(!dirty) return;
        try {
            var sb=new StringBuilder();
            foreach(var kv in devices) {
                var d=kv.Value;
                foreach(var p in d.Points) {
                    sb.Append(p.Ms.ToString(CultureInfo.InvariantCulture)).Append('\t')
                      .Append(d.Key).Append('\t')
                      .Append((d.Name??"").Replace('\t',' ')).Append('\t')
                      .Append(p.Percent.ToString(CultureInfo.InvariantCulture)).Append('\t')
                      .Append(p.Charging.ToString(CultureInfo.InvariantCulture)).Append('\n');
                }
            }
            string tmp=filePath+".tmp";
            File.WriteAllText(tmp,sb.ToString(),Encoding.UTF8);
            if(File.Exists(filePath)) File.Replace(tmp,filePath,null);
            else File.Move(tmp,filePath);
        } catch(IOException) { } catch(UnauthorizedAccessException) { }
        dirty=false;
    }

    // Binary layout shared with native/TaskbarView.h. Header 16 bytes, then per
    // device: keyLen u16 + key UTF-16, nameLen u16 + name UTF-16, pointCount u32,
    // then pointCount * 11 bytes (time ms i64, percent i16, charging u8).
    internal byte[] Serialize() {
        var outb=new MemoryStream();
        var w=new BinaryWriter(outb,Encoding.UTF8,true);
        int count=0; foreach(var kv in devices) if(kv.Value.Points.Count>0 || !string.IsNullOrEmpty(kv.Value.Name)) count++;
        if(count>MaxDevices) count=MaxDevices;
        w.Write((uint)0x48495354); // 'HIST'
        w.Write((uint)0);          // reserved
        w.Write((uint)count);
        w.Write((uint)0);
        int written=0;
        foreach(var kv in devices) {
            if(written>=MaxDevices) break;
            var d=kv.Value;
            string key=d.Key??""; string name=d.Name??"";
            byte[] keyBytes=Encoding.Unicode.GetBytes(key);
            byte[] nameBytes=Encoding.Unicode.GetBytes(name);
            if(keyBytes.Length>ushort.MaxValue) continue;
            w.Write((ushort)keyBytes.Length); w.Write(keyBytes);
            w.Write((ushort)nameBytes.Length); w.Write(nameBytes);
            int pcount=d.Points.Count; if(pcount>MaxPointsPerDevice) pcount=MaxPointsPerDevice;
            w.Write((uint)pcount);
            for(int i=0;i<pcount;i++) {
                var p=d.Points[i];
                w.Write(p.Ms); w.Write((short)p.Percent); w.Write((byte)p.Charging);
            }
            written++;
        }
        w.Flush();
        return outb.ToArray();
    }
}
}
