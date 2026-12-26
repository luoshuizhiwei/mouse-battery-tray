using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
namespace MouseBattery {
internal sealed class TaskbarPublisher : IDisposable {
    internal const string MapName=@"Local\MouseBatteryTaskbar.v3";
    internal const int Capacity=512;
    internal const string HistoryMapName=@"Local\MouseBatteryHistory.v1";
    internal const int HistoryCapacity=1024*1024;
    readonly MemoryMappedFile mapping;
    readonly MemoryMappedViewAccessor view;
    MemoryMappedFile historyMapping;
    MemoryMappedViewAccessor historyView;
    readonly int processId=System.Diagnostics.Process.GetCurrentProcess().Id;
    int sequence;
    ulong lastSuccessTick;
    int historySequence;
    byte[] lastHistoryPayload;
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    internal TaskbarPublisher(string mapName=MapName) {
        mapping=MemoryMappedFile.CreateOrOpen(mapName,Capacity,MemoryMappedFileAccess.ReadWrite);
        view=mapping.CreateViewAccessor(0,Capacity);
    }
    // The history mapping is opened lazily: the product publishes history every
    // poll, but the publisher is also constructed by the standalone IPC tests
    // that never publish history. Opening a 1 MB named object there is pure
    // overhead and made that test process unstable, so the mapping only exists
    // once PublishHistory is actually called.
    void EnsureHistory() {
        if(historyView!=null) return;
        historyMapping=MemoryMappedFile.CreateOrOpen(HistoryMapName,HistoryCapacity,MemoryMappedFileAccess.ReadWrite);
        historyView=historyMapping.CreateViewAccessor(0,HistoryCapacity);
    }
    // History payload is only rewritten when its bytes actually changed, so a
    // steady device that records a heartbeat every 30 minutes does not make the
    // native reader re-parse the mapping on every 500 ms dispatch.
    // Layout mirrors the snapshot: bytes 0..4 magic, bytes 4..8 the sequence
    // counter (never overwritten by the payload), payload from byte 8 on.
    internal void PublishHistory(BatteryHistory history) {
        byte[] payload=history.Serialize();
        if(payload==null || payload.Length<16) return;
        byte[] previous=lastHistoryPayload;
        if(previous!=null && previous.Length==payload.Length) {
            bool same=true; for(int i=0;i<payload.Length;i++) if(payload[i]!=previous[i]) { same=false; break; }
            if(same) return;
        }
        lastHistoryPayload=payload;
        EnsureHistory();
        historyView.Write(4,++historySequence); Thread.MemoryBarrier();
        historyView.WriteArray(0,payload,0,4);
        historyView.WriteArray(8,payload,8,payload.Length-8);
        Thread.MemoryBarrier(); historyView.Write(4,++historySequence);
    }
    internal void MarkSuccess() { lastSuccessTick=GetTickCount64(); }
    internal void Publish(DisplayState state,long now,int position,bool startup,int themeOverride=0) {
        byte[] payload=new byte[Capacity];
        bool visible=state.Visible(now);
        var shown=state.Displayed(now);
        bool failed=state.DisplayedFailed(now);
        Buffer.BlockCopy(BitConverter.GetBytes(0x3254424Du),0,payload,0,4);
        Buffer.BlockCopy(BitConverter.GetBytes(lastSuccessTick),0,payload,8,8);
        Buffer.BlockCopy(BitConverter.GetBytes(visible ? (failed ? 2 : 1) : 0),0,payload,16,4);
        if(shown!=null) {
            Buffer.BlockCopy(BitConverter.GetBytes(shown.Percent),0,payload,20,4);
            Buffer.BlockCopy(BitConverter.GetBytes(shown.Charging),0,payload,24,4);
            Buffer.BlockCopy(BitConverter.GetBytes(shown.Connection=="有线" ? 1 : shown.Connection=="蓝牙" ? 3 : 2),0,payload,28,4);
        }
        Buffer.BlockCopy(BitConverter.GetBytes(processId),0,payload,32,4);
        Buffer.BlockCopy(BitConverter.GetBytes(position),0,payload,36,4);
        Buffer.BlockCopy(BitConverter.GetBytes(startup ? 1 : 0),0,payload,40,4);
        // Device personality rides the reserved field (ABI-compatible): native
        // reads it for the product-line chip instead of parsing tooltip lines.
        Buffer.BlockCopy(BitConverter.GetBytes(shown!=null && shown.Gaming ? 1 : 0),0,payload,44,4);
        byte[] text=Encoding.Unicode.GetBytes(state.Tooltip(now));
        Buffer.BlockCopy(text,0,payload,48,Math.Min(text.Length,480-48-2));
        // Probe-only theme override at 480; 0 keeps the host theme.
        Buffer.BlockCopy(BitConverter.GetBytes(themeOverride<0||themeOverride>2?0:themeOverride),0,payload,480,4);
        view.Write(4,++sequence); Thread.MemoryBarrier();
        view.WriteArray(0,payload,0,4); view.WriteArray(8,payload,8,Capacity-8);
        Thread.MemoryBarrier(); view.Write(4,++sequence);
    }
    public void Dispose() {
        view.Write(4,++sequence); Thread.MemoryBarrier(); view.Write(16,0);
        Thread.MemoryBarrier(); view.Write(4,++sequence);
        view.Dispose(); mapping.Dispose();
        if(historyView!=null) historyView.Dispose();
        if(historyMapping!=null) historyMapping.Dispose();
    }
}
}
