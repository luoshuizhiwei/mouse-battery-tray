using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("鼠标电量")]
[assembly: System.Reflection.AssemblyVersion("4.6.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("4.6.0.0")]
namespace MouseBattery {
internal static class Startup {
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string SettingsKey=@"Software\MouseBatteryTray";
    internal static bool Enabled {
        get { using(var key=Registry.CurrentUser.OpenSubKey(RunKey)) return key!=null && (key.GetValue("MouseBatteryTray") as string)==Command; }
    }
    internal static string Command { get { return "\""+Application.ExecutablePath+"\" --background"; } }
    internal static void Set(bool enabled) {
        using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
            if(enabled) key.SetValue("MouseBatteryTray",Command);
            else key.DeleteValue("MouseBatteryTray",false);
        }
    }
    internal static void Initialize() {
        using(var settings=Registry.CurrentUser.CreateSubKey(SettingsKey)) {
            if(settings.GetValue("Initialized")==null) {
                Set(true); settings.SetValue("Initialized",1,RegistryValueKind.DWord);
            }
        }
    }
}
internal static class Program {
    internal const string EventName=@"Local\MouseBatteryTray.Show.1";
    internal const string ExitEventName=@"Local\MouseBatteryTray.Exit.2";
    internal const string ToggleEventName=@"Local\MouseBatteryTray.ToggleStartup.2";
    [STAThread] static int Main(string[] args) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length==2 && args[0]=="--diagnose") {
            var trace=new StringBuilder(); var source=new BatterySource { Trace=delegate(string line) { trace.AppendLine(line); } };
            var readings=source.Poll(0);
            trace.AppendLine(readings.Count==0 ? "ERROR="+source.LastError : string.Join("\n",Array.ConvertAll(readings.ToArray(),delegate(BatteryReading r) { return string.Format("OK {0} {1}% {2} {3} unit={4}",r.Name,r.Percent,r.ChargeText,r.Connection,r.UnitId); })));
            File.WriteAllText(args[1],trace.ToString(),Encoding.UTF8); return readings.Count==0 ? 1 : 0;
        }
        bool created;
        using(var single=new Mutex(true,@"Local\MouseBatteryTray.Instance.1",out created)) {
            if(!created) {
                string eventName=args.Length>0 && args[0]=="--exit" ? ExitEventName : args.Length>0 && args[0]=="--toggle-startup" ? ToggleEventName : EventName;
                using(var evt=new EventWaitHandle(false,EventResetMode.AutoReset,eventName)) evt.Set();
                return 0;
            }
            if(args.Length>0 && args[0]=="--exit") return 0;
            // Tell the resident watchdog this is a real launch worth guarding.
            // On a deliberate exit ExitThreadCore sets it again. A hard kill
            // leaves it Reset, which is the signal the watchdog relaunches on.
            using(var guard=new EventWaitHandle(false,EventResetMode.ManualReset,Watchdog.WatchSuspendName)) {
                guard.Reset();
            using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,EventName)) {
                try { Startup.Initialize(); }
                catch(UnauthorizedAccessException e) { MessageBox.Show("无法设置开机启动："+e.Message,"鼠标电量"); }
                catch(SecurityException e) { MessageBox.Show("无法设置开机启动："+e.Message,"鼠标电量"); }
                catch(FileNotFoundException e) { MessageBox.Show("无法设置开机启动："+e.Message,"鼠标电量"); }
                try { using(var context=new TrayContext(show,args.Length>0 && args[0]=="--manage")) Application.Run(context); }
                catch(NotSupportedException e) { MessageBox.Show(e.Message,"鼠标电量",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1; }
                catch(Win32Exception e) { MessageBox.Show(e.Message,"鼠标电量",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1; }
            }
            }
        }
        return 0;
    }
}
// Mini-taskbar schematic: the four position presets are spatial anchors on a
// drawn taskbar, replacing a text dropdown for a spatial concept. Keyboard and
// an accessible name/description keep parity with the previous combo box.
internal sealed class PositionPicker : Control {
    internal static readonly string[] PositionNames={"系统托盘与时钟区域左侧","紧邻时钟左侧","时钟右侧","任务栏最左侧"};
    static readonly int[] VisualOrder={3,0,1,2};
    const float BarWidth=480f,BandWidth=432f,BarHeight=40f;
    float PaintScale() { return (float)Width/BarWidth; } // control is manager.Scale-d; artwork is not
    int position,hover=-1,percent=-1;
    bool light=true,gaming=false,pressed=false;
    string clockMinute="";
    readonly System.Windows.Forms.Timer clockTimer=new System.Windows.Forms.Timer();
    internal event Action PositionChanged;
    public PositionPicker() {
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);
        BackColor=Color.Transparent; TabStop=true; Cursor=Cursors.Hand;
        AccessibleName="任务栏显示位置";
        AccessibleDescription="迷你任务栏示意图：点击四个落点，或用左右方向键切换电量显示位置";
        clockTimer.Interval=15000;
        clockTimer.Tick+=delegate { if(DateTime.Now.ToString("HH:mm")!=clockMinute) Invalidate(); };
        clockTimer.Start();
    }
    protected override void Dispose(bool disposing) {
        if(disposing) clockTimer.Dispose();
        base.Dispose(disposing);
    }
    internal static System.Drawing.Drawing2D.GraphicsPath RoundPath(RectangleF bounds,float radius) {
        var path=new System.Drawing.Drawing2D.GraphicsPath();
        float d=radius*2;
        path.AddArc(bounds.Left,bounds.Top,d,d,180,90);
        path.AddArc(bounds.Right-d,bounds.Top,d,d,270,90);
        path.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90);
        path.AddArc(bounds.Left,bounds.Bottom-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }
    internal int Position { get { return position; } set { position=Math.Max(0,Math.Min(3,value)); Invalidate(); } }
    internal int Percent { set { percent=value; Invalidate(); } }
    internal bool Gaming { set { gaming=value; Invalidate(); } }
    internal void SetTheme(bool lightTheme) { light=lightTheme; Invalidate(); }
    // Zones follow the real taskbar order: right-most is the clock's right side.
    // Artwork sits in the gaps so a drawn element never covers a click target.
    RectangleF[] Zones() {
        return new RectangleF[]{
            new RectangleF(188,0,52,BarHeight),
            new RectangleF(292,0,52,BarHeight),
            new RectangleF(392,0,40,BarHeight),
            new RectangleF(0,0,52,BarHeight)
        };
    }
    static Color Mix(Color background,Color top,int alpha) { return Ui.Overlay(background,255,Ui.WithAlpha(top,alpha)); }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics; g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.ScaleTransform(PaintScale(),PaintScale());
        Color baseColor=Ui.Base(light),border=Ui.Border(light),text=Ui.Text(light),muted=Ui.Subtext(light),accent=Ui.Accent(light);
        Color identity=Ui.Identity(gaming,light);
        Color barFill=Mix(baseColor,border,120);
        var bar=new RectangleF(0,0,BandWidth,BarHeight);
        using(var path=RoundPath(bar,10)) {
            using(var b=new SolidBrush(barFill)) g.FillPath(b,path);
            using(var p=new Pen(Ui.WithAlpha(border,190))) g.DrawPath(p,path);
        }
        // A recognizable taskbar, not a skeleton row: start mark, search, app
        // and tray glyphs, live clock, show-desktop sliver. Artwork stays clear
        // of the four zones so a drawn element never covers a click target.
        Color ink=Ui.WithAlpha(muted,200);
        using(var b=new SolidBrush(accent)) {
            using(var p1=RoundPath(new RectangleF(60,11,8,8),2)) g.FillPath(b,p1);
            using(var p2=RoundPath(new RectangleF(70,11,8,8),2)) g.FillPath(b,p2);
            using(var p3=RoundPath(new RectangleF(60,21,8,8),2)) g.FillPath(b,p3);
            using(var p4=RoundPath(new RectangleF(70,21,8,8),2)) g.FillPath(b,p4);
        }
        using(var pen=new Pen(ink,1.5f)) {
            g.DrawEllipse(pen,90,13,11,11); g.DrawLine(pen,99,22,104,27);
            using(var p=RoundPath(new RectangleF(112,14,18,13),2)) g.DrawPath(pen,p);
            g.DrawLine(pen,112,18,130,18);
            g.DrawEllipse(pen,140,13,14,14); g.DrawLine(pen,140,20,154,20); g.DrawEllipse(pen,144,13,6,14);
            using(var p=RoundPath(new RectangleF(164,13,16,12),3)) g.DrawPath(pen,p);
            g.DrawLine(pen,168,25,166,28); g.DrawLine(pen,166,28,172,25);
            g.DrawLine(pen,246,22,251,17); g.DrawLine(pen,251,17,256,22);
            g.DrawArc(pen,260,17,14,14,225,90); g.DrawArc(pen,263,20,8,8,225,90);
            g.DrawLine(pen,276,18,279,18); g.DrawLine(pen,279,18,283,14); g.DrawLine(pen,283,14,283,26);
            g.DrawLine(pen,283,26,279,22); g.DrawLine(pen,279,22,276,22); g.DrawLine(pen,276,22,276,18);
            g.DrawArc(pen,285,16,6,8,300,120);
        }
        using(var b=new SolidBrush(ink)) g.FillEllipse(b,266,24,2.5f,2.5f);
        using(var b=new SolidBrush(Ui.WithAlpha(border,190))) g.FillRectangle(b,428,12,2,16);
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
        var right=(StringFormat)StringFormat.GenericTypographic.Clone();
        right.Alignment=StringAlignment.Far; right.LineAlignment=StringAlignment.Center;
        clockMinute=DateTime.Now.ToString("HH:mm");
        using(var font=new Font(Font.FontFamily,10f,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(ink)) g.DrawString(clockMinute,font,b,new RectangleF(346,6,44,13),right);
        using(var font=new Font(Font.FontFamily,8.5f,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(Ui.WithAlpha(muted,160))) g.DrawString(DateTime.Now.ToString("MM/dd"),font,b,new RectangleF(346,19,44,12),right);
        var zones=Zones();
        for(int i=0;i<4;i++) {
            if(i==position) continue;
            var slot=zones[i];
            // Unselected slots mirror the pill's own shape, dashed: the user
            // sees where the pill can move, not anonymous ghost squares.
            float sw=Math.Min(52,slot.Width-8),sh=24;
            var ghost=new RectangleF(slot.X+(slot.Width-sw)/2f,(BarHeight-sh)/2f,sw,sh);
            bool isHover=hover==i;
            using(var path=RoundPath(ghost,8)) {
                if(isHover) using(var b=new SolidBrush(Ui.WithAlpha(identity,pressed?62:34))) g.FillPath(b,path);
                using(var p=new Pen(isHover?Ui.WithAlpha(identity,210):Ui.WithAlpha(muted,150),1)) {
                    if(!isHover) { p.DashStyle=System.Drawing.Drawing2D.DashStyle.Custom; p.DashPattern=new float[]{3,3}; }
                    g.DrawPath(p,path);
                }
            }
        }
        var sel=zones[position];
        float pw=Math.Min(52,sel.Width-8),ph=24;
        var pill=new RectangleF(sel.X+(sel.Width-pw)/2f,(BarHeight-ph)/2f,pw,ph);
        using(var path=RoundPath(pill,8)) {
            using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(
                new RectangleF(pill.X,pill.Y,pill.Width,Math.Max(1,pill.Height)),
                Ui.WithAlpha(identity,150),Ui.WithAlpha(identity,66),
                System.Drawing.Drawing2D.LinearGradientMode.Vertical)) g.FillPath(brush,path);
            using(var p=new Pen(Ui.WithAlpha(identity,175))) g.DrawPath(p,path);
        }
        string label=percent<0 ? "--" : percent.ToString();
        Color numberColor=percent<0 ? muted : percent<=10 ? Ui.CritInk(light) : percent<=20 ? Ui.WarnInk(light) : text;
        // GDI+ only: TextRenderer ignores the ScaleTransform above and would
        // paint the mirror number and hint at unscaled device coordinates.
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
        var center=(StringFormat)StringFormat.GenericTypographic.Clone();
        center.Alignment=StringAlignment.Center; center.LineAlignment=StringAlignment.Center;
        using(var font=new Font(Font.FontFamily,Ui.SizePillNumber,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(numberColor)) g.DrawString(label,font,b,pill,center);
        if(Focused) using(var p=new Pen(Ui.WithAlpha(accent,235),1.5f))
            using(var path=RoundPath(new RectangleF(pill.X-2,pill.Y-2,pill.Width+4,pill.Height+4),10)) g.DrawPath(p,path);
        using(var font=new Font(Font.FontFamily,Ui.SizeFaint,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(Ui.WithAlpha(muted,175))) g.DrawString("点击落点或用 ← → 切换",font,b,new PointF(0,BarHeight+6),StringFormat.GenericTypographic);
    }
    int ZoneAt(Point location) {
        float k=PaintScale(); if(k>0) location=new Point((int)(location.X/k),(int)(location.Y/k));
        var zones=Zones();
        for(int i=0;i<4;i++) {
            var hit=zones[i];
            if(i==2) hit=new RectangleF(hit.X-6,hit.Y-6,hit.Width+12,hit.Height+12); // narrow right zone gets a 6 DIP grace margin (§3.5)
            if(hit.Contains(location)) return i;
        }
        return -1;
    }
    void Apply(int value) {
        bool changed=value!=position;
        position=value; Focus(); Invalidate();
        if(changed && PositionChanged!=null) PositionChanged();
    }
    protected override void OnMouseMove(MouseEventArgs e) { int z=ZoneAt(e.Location); if(z!=hover) { hover=z; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { if(hover!=-1) { hover=-1; Invalidate(); } base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if(ZoneAt(e.Location)>=0) { pressed=true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { if(pressed) { pressed=false; Invalidate(); } base.OnMouseUp(e); }
    protected override void OnMouseClick(MouseEventArgs e) { int z=ZoneAt(e.Location); if(z>=0) Apply(z); base.OnMouseClick(e); }
    protected override bool IsInputKey(Keys keyData) { var k=keyData&Keys.KeyCode; if(k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down) return true; return base.IsInputKey(keyData); }
    protected override void OnKeyDown(KeyEventArgs e) {
        int idx=Array.IndexOf(VisualOrder,position);
        if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Up) idx=(idx+VisualOrder.Length-1)%VisualOrder.Length;
        else if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Down) idx=(idx+1)%VisualOrder.Length;
        else { base.OnKeyDown(e); return; }
        e.Handled=true; Apply(VisualOrder[idx]);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { hover=-1; pressed=false; Invalidate(); base.OnLostFocus(e); }
}
// Shared rounded surface for cards and the degraded banner: soft fill with a
// 1 px mist-blue stroke, matching the taskbar pill geometry.
internal sealed class RoundedPanel : Panel {
    readonly Color fillColor,strokeColor;
    public RoundedPanel(Color fill,Color stroke) { fillColor=fill; strokeColor=stroke; SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true); }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics; g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using(var path=PositionPicker.RoundPath(new RectangleF(0.5f,0.5f,Width-1,Height-1),MouseBattery.Ui.CornerCard)) {
            using(var b=new SolidBrush(fillColor)) g.FillPath(b,path);
            using(var p=new Pen(strokeColor)) g.DrawPath(p,path);
        }
    }
}
// Owner-drawn switch on CheckBox semantics: Checked stays authoritative, so
// WinForms automation keeps reporting the real ToggleState while the paint
// carries the full rest/hover/pressed/disabled/focus state machine.
internal sealed class ToggleSwitch : CheckBox {
    const int TrackW=40,TrackH=20,KnobSize=14;
    bool light,hover,pressed;
    public ToggleSwitch(bool lightTheme) {
        light=lightTheme;
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);
        Size=new Size(232,26);
    }
    internal void SetTheme(bool lightTheme) { light=lightTheme; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        Color parent=Parent!=null?Parent.BackColor:SystemColors.Control;
        g.Clear(parent);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        // TrackW/TrackH/KnobSize are 96-DPI design units, but the window scales
        // every control once (manager.Scale). Painting raw device pixels shrank
        // the switch to 2/3 size at 150%; keep the design transform instead.
        // TextRenderer ignores ScaleTransform, so the label is drawn last.
        float k=Height/26f;
        if(k<=0) return;
        g.ScaleTransform(k,k);
        float w=Width/k;
        Color accent=Ui.Accent(light),onKnob=Ui.OnAccent(light),border=Ui.Border(light),text=Ui.Text(light),muted=Ui.Subtext(light);
        int textW=0;
        if(!string.IsNullOrEmpty(Text)) textW=(int)Math.Ceiling(TextRenderer.MeasureText(Text,Font).Width/k);
        int trackX=textW>0?Math.Min(textW+12,(int)w-TrackW):0;
        float trackY=(26-TrackH)/2f;
        Color fill,stroke,knob;
        if(!Enabled) {
            fill=Ui.Overlay(parent,255,Ui.WithAlpha(border,45));
            stroke=Ui.WithAlpha(border,45);
            knob=Ui.WithAlpha(muted,45);
        } else if(Checked) {
            fill=pressed?Ui.Overlay(Ui.AccentPlus(light),255,Ui.WithAlpha(text,20)):(hover?Ui.AccentPlus(light):accent);
            stroke=fill; knob=onKnob;
        } else {
            fill=Ui.Overlay(parent,255,Ui.WithAlpha(border,pressed?205:150));
            stroke=hover?Ui.WithAlpha(muted,210):border;
            knob=hover?text:muted;
        }
        var track=new RectangleF(trackX,trackY,TrackW,TrackH);
        using(var path=PositionPicker.RoundPath(track,10)) {
            using(var b=new SolidBrush(fill)) g.FillPath(b,path);
            using(var p=new Pen(stroke)) g.DrawPath(p,path);
        }
        int knobSize=pressed?12:KnobSize;
        float knobX=Checked?trackX+TrackW-3-knobSize:trackX+3;
        float knobY=trackY+(TrackH-knobSize)/2f;
        using(var b=new SolidBrush(knob)) g.FillEllipse(b,knobX,knobY,knobSize,knobSize);
        if(Focused) using(var p=new Pen(Ui.WithAlpha(accent,235),1.5f))
            using(var path=PositionPicker.RoundPath(new RectangleF(trackX-3,trackY-3,TrackW+6,TrackH+6),13)) g.DrawPath(p,path);
        if(textW>0) {
            g.ResetTransform();
            int boxW=Math.Min(Width,(int)Math.Ceiling((textW+2)*k));
            TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,boxW,Height),Enabled?text:Ui.WithAlpha(text,110),TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        }
    }
    protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover=false; pressed=false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { pressed=true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed=false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
}
// Owner-drawn command button: the flat WinForms button cannot carry the
// shared 10 DIP radius, so rest/hover/pressed/disabled/focus are painted here
// from the same token table as the cards (design doc §3.8).
internal sealed class RoundedButton : Button {
    readonly bool light,primary;
    bool hover,pressed;
    public RoundedButton(bool lightTheme,bool isPrimary) {
        light=lightTheme; primary=isPrimary;
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);
        FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        Color parent=Parent!=null?Parent.BackColor:SystemColors.Control;
        g.Clear(parent);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float k=Height/34f;
        Color accent=Ui.Accent(light),text=Ui.Text(light),muted=Ui.Subtext(light),border=Ui.Border(light);
        Color fill,stroke,ink;
        if(primary) {
            fill=!Enabled ? Ui.WithAlpha(accent,90) : pressed ? Ui.Overlay(accent,255,Ui.WithAlpha(text,54)) : hover ? Ui.AccentPlus(light) : accent;
            stroke=fill;
            ink=!Enabled ? Ui.WithAlpha(Ui.OnAccent(light),90) : Ui.OnAccent(light);
        } else {
            fill=!Enabled ? parent : pressed ? Ui.GhostPressed(light) : hover ? Ui.GhostHover(light) : parent;
            stroke=!Enabled ? Ui.WithAlpha(border,110) : hover||pressed ? Ui.WithAlpha(muted,175) : Ui.WithAlpha(border,235);
            ink=!Enabled ? Ui.WithAlpha(muted,110) : hover||pressed ? text : muted;
        }
        var box=new RectangleF(0.5f*k,0.5f*k,Width-1*k,Height-1*k);
        using(var path=PositionPicker.RoundPath(box,10f*k)) {
            using(var b=new SolidBrush(fill)) g.FillPath(b,path);
            using(var p=new Pen(stroke,1f*k)) g.DrawPath(p,path);
        }
        TextRenderer.DrawText(g,Text,Font,ClientRectangle,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        if(Focused) using(var p=new Pen(Ui.WithAlpha(accent,235),Ui.StrokeFocus*k))
            using(var path=PositionPicker.RoundPath(new RectangleF(box.X-3*k,box.Y-3*k,box.Width+6*k,box.Height+6*k),13f*k)) g.DrawPath(p,path);
    }
    protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover=false; pressed=false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { pressed=true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed=false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}
// Never shown; exists to receive WM_INPUT while other windows have focus
// (RIDEV_INPUTSINK) so the tool can tell which mouse the user is moving.
internal sealed class MessageWindow : Form {
    public Action<Message> OnMessage;
    public int Total, Raw;
    // A hidden Form never receives WM_INPUT: RIDEV_INPUTSINK needs a real window.
    // Keep it a 1x1 borderless window parked off-screen instead, out of the
    // taskbar, so raw input has somewhere to land without anything visible.
    public MessageWindow() {
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;
        Location=new Point(-30000,-30000); // park off-screen; WM_INPUT never arrives either way on this build
        Size=new Size(1,1);
    }
    protected override void WndProc(ref Message m) { Total++; if(m.Msg==0x00FF) Raw++; if(OnMessage!=null) OnMessage(m); base.WndProc(ref m); }
}
// Append-only event trail. The last status.txt snapshot cannot explain a
// sequence like "Explorer restarted -> injection refused -> retried -> pill
// came back"; a few timestamped lines can.
internal static class EventLog {
    static readonly object gate=new object();
    static readonly string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","events.log");
    internal static void Write(string message) {
        lock(gate) {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var info=new FileInfo(path);
                if(info.Exists && info.Length>256*1024) {
                    string old=path+".1";
                    if(File.Exists(old)) File.Delete(old);
                    File.Move(path,old);
                }
                File.AppendAllText(path,DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" "+message+Environment.NewLine,Encoding.UTF8);
            }
            // Logging is best effort: a locked or read-only data directory must
            // never take the resident process down.
            catch(IOException) { } catch(UnauthorizedAccessException) { }
        }
    }
}
internal sealed class TrayContext : ApplicationContext {
    // Identity of the build actually running, so a status snapshot can never be
    // read against the wrong binary again.
    static readonly string buildId=BuildIdentity();
    static string BuildIdentity() {
        string version=typeof(TrayContext).Assembly.GetName().Version.ToString();
        try {
            using(var sha=SHA256.Create()) using(var file=File.OpenRead(Application.ExecutablePath)) {
                string hash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
                return version+"-"+hash.Substring(0,8);
            }
        }
        catch(IOException) { return version; }
        catch(UnauthorizedAccessException) { return version; }
    }
    readonly BatterySource source=new BatterySource();
    readonly DisplayState state=new DisplayState();
    readonly Stopwatch uptime=Stopwatch.StartNew();
    readonly TaskbarPublisher publisher=new TaskbarPublisher();
    readonly BatteryHistory history;
    readonly string historyPath;
    NativeHost native;
    NotifyIcon trayIcon; Icon trayIconImage;
    bool degraded,trayIconLight,startupEnabled,degradedAnnounced,trayPromoted;
    string degradedReason;
    int trayPercent=int.MinValue,trayPromoteAttempts;
    long nextTrayPromote;
    long fallbackSince,pillBackSince;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    readonly MessageWindow dispatcher=new MessageWindow();
    readonly Dictionary<IntPtr,string> rawNames=new Dictionary<IntPtr,string>();
    bool rawInputOk;
    string rawInputError;
    int rawSeen;
    int deviceNodesChanged;
    string rawLast="";
    string rawRegInfo="";
    readonly EventWaitHandle show;
    readonly EventWaitHandle quit=new EventWaitHandle(false,EventResetMode.AutoReset,Program.ExitEventName);
    readonly EventWaitHandle toggleStartup=new EventWaitHandle(false,EventResetMode.AutoReset,Program.ToggleEventName);
    readonly string statusPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","status.txt");
    Form manager; Label managerDevice, managerConnection, managerCharge, managerCompanion; Panel chip, managerReadout; CheckBox managerStartup; ToggleSwitch managerHistory; RoundedButton historyClear; PositionPicker positionPicker;
    string readoutText="--"; Color readoutColor;
    int chipDesignWidth=120; string chipKey;
    // Content fingerprint of the last card paint; the equal-string case is the
    // normal one, so the sets below stay allocation-free on the hot path.
    string lastPaintKey;
    Panel managerTrack;
    const float NotchHalf=1f; // notch centers on the 20%/10% mark (width 2)
    bool managerLight;
    int managerLevel;
    bool busy,closing,updatingSettings,disposed;
    long nextPoll; int pollInterval=5000;
    // Repaint tallies for the two self-drawn card surfaces. They are the only
    // elements that can flash the settings card, so the resident diagnostics
    // keep them visible instead of guessing from the outside.
    internal int readoutPaints,trackPaints;
    string lastStatus="",failure="尚未读取";
    int position;
    bool showOnStart;
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    [StructLayout(LayoutKind.Sequential)] struct RawInputDevice { public ushort UsagePage,Usage; public uint Flags; public IntPtr Target; }
    [StructLayout(LayoutKind.Sequential)] struct RawInputHeader { public uint Type,Size; public IntPtr Device,WParam; }
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(RawInputDevice[] devices,uint count,uint size);
    [DllImport("user32.dll",SetLastError=true)] static extern uint GetRegisteredRawInputDevices([In,Out] RawInputDevice[] devices,ref uint count,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr hRawInput,uint command,byte[] data,ref uint size,uint headerSize);
    [DllImport("user32.dll",SetLastError=true)] static extern uint GetRawInputDeviceInfoW(IntPtr hDevice,uint command,IntPtr data,ref uint size);
    internal TrayContext(EventWaitHandle signal,bool manage) {
        show=signal; showOnStart=manage;
        // A taskbar.dll fingerprint mismatch degrades to tray-icon display
        // instead of exiting; every other native failure stays fatal.
        try { native=new NativeHost(); native.Log=delegate(string m) { EventLog.Write(m); }; }
        catch(NotSupportedException e) { EnterDegraded(e.Message); }
        EventLog.Write("start build="+buildId+" manage="+manage+" native="+(native==null ? "degraded" : "loaded"));
        startupEnabled=Startup.Enabled;
        using(var key=Registry.CurrentUser.OpenSubKey(@"Software\MouseBatteryTray")) {
            object value=key==null ? null : key.GetValue("TaskbarPosition");
            position=value is int ? (int)value : 0;
            if(position<0 || position>3) throw new InvalidDataException("Invalid TaskbarPosition setting");
        }
        historyPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","history.tsv");
        Directory.CreateDirectory(Path.GetDirectoryName(historyPath));
        history=new BatteryHistory(Path.GetDirectoryName(historyPath));
        history.Load();
        history.MarkDirty();
        using(var key=Registry.CurrentUser.OpenSubKey(@"Software\MouseBatteryTray")) {
            object hv=key==null ? null : key.GetValue("HistoryEnabled");
            history.Enabled=hv is int ? (int)hv!=0 : true;
        }
        // Establish the UI synchronization context before starting asynchronous HID work.
        dispatcher.Show(); // off-screen 1x1; required before raw input can target it
        var handle=dispatcher.Handle;
        // Raw input sink: every mouse movement reports its device so the pill
        // can follow whichever mouse the user is actually holding.
        var rid=new RawInputDevice[1];
        rid[0]=new RawInputDevice { UsagePage=1,Usage=2,Flags=0x100,Target=handle }; // usagePage 1 generic desktop, usage 2 mouse, INPUTSINK
        uint ridSize=(uint)Marshal.SizeOf(typeof(RawInputDevice));
        rawInputOk=RegisterRawInputDevices(rid,1,ridSize);
        // Ask the system back what it recorded: a TRUE from the call plus an empty
        // registry would mean the registration was quietly dropped.
        {
            var probe=new RawInputDevice[8]; uint probeCount=8;
            uint got=GetRegisteredRawInputDevices(probe,ref probeCount,ridSize);
            rawRegInfo="got="+got+" count="+probeCount+(probeCount>0 ? (" firstTarget="+probe[0].Target+" flags="+probe[0].Flags+" usage="+probe[0].UsagePage+","+probe[0].Usage) : "");
        }
        dispatcher.OnMessage=delegate(Message m) {
            if(m.Msg==0x00FF) HandleRawInput(m);
            else if(m.Msg==0x0219 && (int)m.WParam==0x0007) { deviceNodesChanged++; state.NotifyDeviceChange(); nextPoll=0; } // DBT_DEVNODES_CHANGED
        };
        Microsoft.Win32.SystemEvents.UserPreferenceChanged+=OnPreferenceChanged;
        // A mouse pulled off the receiver should flip the pill now, not at the
        // next 5 s poll. .NET Framework has no SystemEvents device events, so the
        // dispatcher window watches WM_DEVICECHANGE / DBT_DEVNODES_CHANGED.
        // (handled in OnMessage below)
        timer.Interval=250; timer.Tick+=Tick; timer.Start();
        Directory.CreateDirectory(Path.GetDirectoryName(statusPath));
    }
    // The settings window and the degraded tray icon pick their palette once;
    // follow a live light/dark switch by rebuilding both from the fresh theme.
    private void OnPreferenceChanged(object sender,Microsoft.Win32.UserPreferenceChangedEventArgs e) {
        dispatcher.BeginInvoke((MethodInvoker)delegate {
            bool light=AppsUseLightTheme();
            if(light==managerLight) return;
            managerLight=light;
            if(trayIcon!=null) { trayIconLight=light; trayPercent=int.MinValue; UpdateTrayIcon(state.Visible(uptime.ElapsedMilliseconds),state.Tooltip(uptime.ElapsedMilliseconds)); }
            if(manager!=null && !manager.IsDisposed) { manager.Close(); ShowManager(); }
        });
    }
    void HandleRawInput(Message m) {
        rawSeen++;
        try {
            // RID_INPUT needs header + RAWMOUSE, not just the header; an
            // undersized buffer plus a busy UI thread (settings opening) is a
            // heap-corruption recipe this build actually hit (0xC0000374).
            uint headerSize=(uint)Marshal.SizeOf(typeof(RawInputHeader));
            var data=new byte[256]; uint got=(uint)data.Length;
            if(GetRawInputData(m.LParam,0x10000005,data,ref got,headerSize)==unchecked((uint)-1)) return;
            if(got<headerSize) return;
            IntPtr hDevice=(IntPtr)Marshal.ReadInt64(data,8);
            if(hDevice==IntPtr.Zero) return;
            string path;
            if(!rawNames.TryGetValue(hDevice,out path)) {
                uint size=0;
                if(GetRawInputDeviceInfoW(hDevice,0x20000007,IntPtr.Zero,ref size)==unchecked((uint)-1)) { rawInputError="Raw device name size: "+Marshal.GetLastWin32Error(); return; }
                if(size<2) { rawInputError="Raw device name is empty"; return; }
                // RIDI_DEVICENAME counts UTF-16 characters while AllocHGlobal counts
                // bytes: size+16 bytes let the API write ~2x past the block and ntdll
                // aborted the process with 0xC0000374 within minutes of real mouse
                // input. 9993e95 fixed this, 033c229 rolled it back - never regress.
                var buf=Marshal.AllocHGlobal(checked(((int)size+16)*sizeof(char)));
                try {
                    uint cap=size+16;
                    if(GetRawInputDeviceInfoW(hDevice,0x20000007,buf,ref cap)==unchecked((uint)-1)) { rawInputError="Raw device name: "+Marshal.GetLastWin32Error(); return; }
                    if(cap>size+16) { rawInputError="Raw device name exceeds capacity"; return; }
                    path=Marshal.PtrToStringUni(buf);
                } finally { Marshal.FreeHGlobal(buf); }
                if(path==null) { rawInputError="Raw device name is null"; return; }
                rawNames[hDevice]=path;
            }
            if(path==null) return;
            string key=state.KeyForRawPath(path.ToLowerInvariant());
            rawLast=path+" => "+(key ?? "(unmatched)");
            if(key!=null) state.SetActive(key);
        } catch { }
    }
    internal static string ShortHash(string reason) {
        if(reason==null) return "详见 data\\status.txt";
        var match=System.Text.RegularExpressions.Regex.Match(reason,"[0-9A-Fa-f]{64}");
        if(!match.Success) return "详见 data\\status.txt";
        string hash=match.Value.ToUpperInvariant();
        return hash.Substring(0,8)+"…"+hash.Substring(60,4);
    }
    private void Tick(object sender,EventArgs e) {
        if(quit.WaitOne(0)) { ExitThread(); return; }
        if(toggleStartup.WaitOne(0)) SetStartup(!Startup.Enabled);
        if(show.WaitOne(0) || showOnStart) { showOnStart=false; ShowManager(); }
        if(degraded) TryPromoteTrayIcon();
        RefreshDisplay();
        if(closing) return;
        if(!busy && uptime.ElapsedMilliseconds>=nextPoll) Poll();
    }
    private async void Poll() {
        busy=true;
        try {
            List<BatteryReading> result=await Task.Run(delegate { return source.Poll(uptime.ElapsedMilliseconds); });
            if(closing) return;
            state.Apply(result.ToArray(),uptime.ElapsedMilliseconds);
            state.MarkFailed(source.FailedPaths.ToArray(),uptime.ElapsedMilliseconds);
            history.Record(result.ToArray(),DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            if(result.Count>0) publisher.MarkSuccess();
            failure=source.LastError;
            // Per-device backoff lives inside BatterySource; the outer cadence
            // only reacts to whether anything at all answered this cycle.
            pollInterval=result.Count>0 ? 5000 : Math.Min(10000,pollInterval+5000);
        } catch(Exception e) {
            // An unexpected escape from the poll task must not tear down the
            // resident process; route it to the same visible error surface as
            // ordinary device failures.
            failure="读取线程异常："+e.Message;
        }
        if(closing) return;
        nextPoll=uptime.ElapsedMilliseconds+pollInterval; busy=false;
        RefreshDisplay();
    }
    private void RefreshDisplay() {
        long now=uptime.ElapsedMilliseconds;
        bool visible=state.Visible(now);
        string text=state.Tooltip(now);
        if(history.Dirty) { publisher.PublishHistory(history); history.Save(); }
        if(degraded) UpdateTrayIcon(visible,text);
        else {
            publisher.Publish(state,now,position,startupEnabled);
            try { native.Maintain(); }
            catch(Win32Exception e) { EnterDegraded("任务栏连接异常："+e.Message);return; }
            catch(NotSupportedException e) { EnterDegraded(e.Message);return; }
            if(native.Frozen) { EventLog.Write("frozen "+native.Status); EnterDegraded("任务栏胶囊已停止响应（心跳停更 30 秒以上），已切到托盘显示；重启资源管理器可恢复胶囊。");return; }
            UpdateFallbackIcon(visible);
        }
        string status=visible ? text : "未连接或电量暂不可用\n"+failure;
        if(manager!=null && !manager.IsDisposed) UpdateManagerDisplay(visible);
        string diagnostic="Build="+buildId+"\nTaskbarDataVisible="+visible+"\nPosition="+position+"\n"+status+"\nStartup="+startupEnabled+"\nReadError="+failure+"\nActiveKey="+(state.ActiveKey??"(none)")+"\nRawInput="+(rawInputOk?"on":"off")+"\nDispatcherMsgs="+dispatcher.Total+"\nDispatcherRaw="+dispatcher.Raw+"\nRawSeen="+rawSeen+"\nRawReg="+rawRegInfo+"\nDevNodesChanged="+deviceNodesChanged+"\nTokens="+state.TokenDump+"\nRawLast="+rawLast+"\nRawInputError="+rawInputError+"\nDevices="+state.Describe(now)+"\nPollInterval="+pollInterval+"\nHistory="+(history.Enabled?"on":"off")+"\nNative="+(native!=null ? native.Status : "降级托盘（"+degradedReason+"）");
        diagnostic+=Environment.NewLine+"Repaints="+readoutPaints+"/"+trackPaints;
        if(diagnostic!=lastStatus) {
            try { File.WriteAllText(statusPath,DateTimeOffset.Now.ToString("o")+"\n"+diagnostic,Encoding.UTF8); }
            catch(IOException ex) { ShowFileError(ex.Message); }
            catch(UnauthorizedAccessException ex) { ShowFileError(ex.Message); }
            lastStatus=diagnostic;
        }
    }
    private void ShowFileError(string message) {
        timer.Stop();
        MessageBox.Show("无法写入运行状态："+message,"鼠标电量",MessageBoxButtons.OK,MessageBoxIcon.Error);
        ExitThread();
    }
    // A native-side error must never take the resident process down: the
    // taskbar link can be refused for seconds after Explorer restarts, and a
    // modal box over whatever the user is doing is worse than a tray icon.
    private void EnterDegraded(string reason) {
        degraded=true; degradedReason=reason;
        EventLog.Write("degraded "+reason);
        if(native!=null) { native.Dispose(); native=null; }
        EnsureTrayIcon();
        UpdateTrayIcon(state.Visible(uptime.ElapsedMilliseconds),state.Tooltip(uptime.ElapsedMilliseconds));
        if(!degradedAnnounced) { degradedAnnounced=true; trayIcon.ShowBalloonTip(8000,"鼠标电量",reason,ToolTipIcon.Warning); }
    }
    // One tray icon implementation, shared by the permanent degraded mode and
    // the temporary fallback shown while the taskbar pill cannot be drawn.
    private void EnsureTrayIcon() {
        if(trayIcon!=null) return;
        trayIconLight=AppsUseLightTheme();
        trayPercent=int.MinValue; // force the first UpdateTrayIcon to paint
        trayIcon=new NotifyIcon { Text="鼠标电量",Visible=true };
        var menu=new ContextMenuStrip();
        menu.Items.Add("打开设置",null,delegate { ShowManager(); });
        menu.Items.Add("退出工具",null,delegate { ExitThread(); });
        trayIcon.ContextMenuStrip=menu;
        trayIcon.DoubleClick+=delegate { ShowManager(); };
    }
    private void DropTrayIcon() {
        if(trayIcon==null) return;
        trayIcon.Visible=false;trayIcon.Dispose();trayIcon=null;
        if(trayIconImage!=null) {trayIconImage.Dispose();trayIconImage=null;}
        trayPercent=int.MinValue;
    }
    // Live reading while the pill cannot be drawn: the taskbar is gone, the
    // injection is being retried, or Explorer is restarting. Removed again a few
    // seconds after the pill is back, so it never becomes permanent clutter.
    private void UpdateFallbackIcon(bool visible) {
        long now=uptime.ElapsedMilliseconds;
        if(native!=null && native.Available) {
            fallbackSince=0;
            if(trayIcon==null) return;
            if(pillBackSince==0) pillBackSince=now;
            else if(now-pillBackSince>=5000) { EventLog.Write("tray-fallback off"); DropTrayIcon(); }
            return;
        }
        pillBackSince=0;
        if(fallbackSince==0) fallbackSince=now;
        if(now-fallbackSince<20000) return;
        if(trayIcon==null) { EventLog.Write("tray-fallback on "+native.Status); EnsureTrayIcon(); }
        UpdateTrayIcon(visible,state.Tooltip(now));
    }
    private void UpdateTrayIcon(bool visible,string text) {
        string tip=visible ? text.Replace("\n"," · ") : "鼠标电量不可用";
        if(tip.Length>63) tip=tip.Substring(0,63);
        trayIcon.Text=tip;
        int percent=visible && state.Displayed(uptime.ElapsedMilliseconds)!=null ? state.Displayed(uptime.ElapsedMilliseconds).Percent : -1;
        if(percent==trayPercent) return;
        trayPercent=percent;
        if(trayIconImage!=null) trayIconImage.Dispose();
        trayIconImage=TrayIcon.Create(percent,trayIconLight,SystemInformation.SmallIconSize.Width);
        trayIcon.Icon=trayIconImage;
    }
    // Windows 11 parks new tray icons in the overflow flyout; a degraded fallback
    // must be visible at a glance, so promote the entry the shell already created.
    private void TryPromoteTrayIcon() {
        if(trayPromoted || trayPromoteAttempts>=10) return;
        long now=uptime.ElapsedMilliseconds;
        if(now<nextTrayPromote) return;
        nextTrayPromote=now+2000; trayPromoteAttempts++;
        try {
            using(var key=Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings",true)) {
                if(key==null) { trayPromoted=true; return; }
                string exe=Application.ExecutablePath;
                foreach(string name in key.GetSubKeyNames()) {
                    string path;
                    using(var sub=key.OpenSubKey(name)) { if(sub==null) continue; path=sub.GetValue("ExecutablePath") as string; }
                    if(!string.Equals(path,exe,StringComparison.OrdinalIgnoreCase)) continue;
                    using(var sub=key.OpenSubKey(name,true)) if(sub!=null) sub.SetValue("IsPromoted",1,RegistryValueKind.DWord);
                    trayPromoted=true; return;
                }
            }
        }
        // Promotion is a courtesy; an inaccessible key must not break the fallback.
        catch(SecurityException) { trayPromoted=true; }
        catch(UnauthorizedAccessException) { trayPromoted=true; }
        catch(IOException) { trayPromoted=true; }
    }
    internal static bool AppsUseLightTheme() {
        using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return key!=null && (key.GetValue("AppsUseLightTheme") is int) && (int)key.GetValue("AppsUseLightTheme")!=0;
    }
    private void SetStartup(bool value) {
        try { Startup.Set(value); }
        catch(UnauthorizedAccessException e) { MessageBox.Show("无法修改开机启动："+e.Message,"鼠标电量"); }
        catch(SecurityException e) { MessageBox.Show("无法修改开机启动："+e.Message,"鼠标电量"); }
        catch(FileNotFoundException e) { MessageBox.Show("无法修改开机启动："+e.Message,"鼠标电量"); }
        startupEnabled=Startup.Enabled;
        updatingSettings=true;
        if(managerStartup!=null && !managerStartup.IsDisposed) managerStartup.Checked=startupEnabled;
        updatingSettings=false;
    }
    private void UpdateManagerDisplay(bool visible) {
        bool light=managerLight;
        Color surface=MouseBattery.Ui.Surface(light);
        Color subtext=MouseBattery.Ui.Subtext(light);
        Color amberText=MouseBattery.Ui.WarnInk(light);
        Color redText=MouseBattery.Ui.CritInk(light);
        Color quietInk=MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(subtext,220));

        var shown=visible ? state.Displayed(uptime.ElapsedMilliseconds) : null;
        bool reconnecting=visible && state.DisplayedFailed(uptime.ElapsedMilliseconds);
        if(shown!=null) {
            managerDevice.Text=shown.Name;
            readoutText=shown.Percent+"";
            // §3.6 shared threshold table: healthy numerals carry the product
            // line identity; warnings override it; offline is Subtext.
            readoutColor=shown.Percent<=10 ? redText : shown.Percent<=20 ? amberText : MouseBattery.Ui.Identity(shown.Gaming,light);
            managerCharge.Text=shown.Gaming ? shown.ChargeText : "AA 电池供电";
            managerConnection.Text=reconnecting ? "正在重连 · 上次读数" : shown.Connection; // F8: product line lives in the chip, not the connection string
            managerLevel=shown.Percent;
            // §2.3 state matrix as precomposed solid inks (GDI labels drop alpha).
            Color chargeInk=quietInk;
            if(reconnecting) chargeInk=amberText;
            else if(shown.Charging==4) chargeInk=redText;
            else if(shown.Gaming && (shown.Charging==1 || shown.Charging==2 || shown.Charging==3))
                chargeInk=MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(MouseBattery.Ui.Text(light),235));
            managerCharge.ForeColor=chargeInk;
        } else {
            managerDevice.Text="鼠标设备未连接";
            readoutText="--";
            readoutColor=subtext;
            managerCharge.Text="暂无电量";
            managerCharge.ForeColor=quietInk;
            managerConnection.Text=string.IsNullOrEmpty(failure) ? "等待设备连接" : failure;
            managerLevel=-1; // F7: "--" alone, never "-- %"
        }
        // Companion device line (design doc §3.1 priority 5): tooltip line 2.
        string tip=state.Tooltip(uptime.ElapsedMilliseconds);
        int nl=tip.IndexOf('\n');
        bool hasCompanion=visible && nl>=0 && nl+1<tip.Length;
        managerCompanion.Visible=hasCompanion;
        if(hasCompanion) {
            managerCompanion.Text=tip.Substring(nl+1);
            managerCompanion.ForeColor=tip.IndexOf("旧读数")>=0 ? amberText : MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(subtext,190));
        }
        // Repaint the self-drawn surfaces only when something they draw actually
        // changed. This used to invalidate on every 250 ms tick, which repainted
        // two transparent, non-buffered panels four times a second and made the
        // card visibly flash (measured 42 repaints per 10 s while completely idle).
        string paintKey=(shown==null ? "-" : shown.UnitId)+"|"+readoutText+"|"+readoutColor.ToArgb()+"|"+managerLevel+"|"+(reconnecting?1:0)+"|"+managerDevice.Text+"|"+managerCharge.Text+"|"+managerConnection.Text+"|"+(hasCompanion?managerCompanion.Text:"")+"|"+(shown!=null&&shown.Gaming?1:0);
        if(paintKey!=lastPaintKey) {
            lastPaintKey=paintKey;
            managerReadout.Invalidate();
            managerTrack.Invalidate();
            if(positionPicker!=null && !positionPicker.IsDisposed) { positionPicker.Gaming=shown!=null&&shown.Gaming; positionPicker.Percent=managerLevel; positionPicker.Invalidate(); }
        }
        if(manager!=null && !manager.IsDisposed) {
            // Chip hugs its text and pins its right edge to the shared 500 rail
            // (§3.3); remeasure only when the product line flips.
            chip.Visible=shown!=null;
            if(shown!=null) {
                string key=shown.Gaming ? "g" : "o";
                bool chipChanged=key!=chipKey;
                if(chipChanged) {
                    chipKey=key;
                    float k;
                    using(var gg=manager.CreateGraphics()) k=gg.DpiX/96f;
                    string chipText=shown.Gaming ? "PRO X" : "Signature";
                    int textW;
                    using(var f=new Font("Segoe UI",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeFaint)))
                        textW=(int)Math.Ceiling(TextRenderer.MeasureText(chipText,f,Size.Empty,TextFormatFlags.NoPadding).Width/k);
                    chipDesignWidth=8+6+6+textW+8;
                    chip.Size=new Size((int)Math.Ceiling(chipDesignWidth*k),(int)Math.Ceiling(20*k));
                    chip.Location=new Point((int)Math.Round((500-chipDesignWidth)*k),(int)Math.Round(18*k));
                }
                // Only a product-line flip changes what this chip draws.
                if(chipChanged) chip.Invalidate();
            }
        }
    }
    private void ShowManager() {
        if(manager==null || manager.IsDisposed) {
            bool light=AppsUseLightTheme();
            managerLight=light;
            chipKey=null; // theme/DPI may differ from the previous window instance
            lastPaintKey=null; // a rebuilt window must paint its card once
            System.Drawing.Icon appIcon=null;
            try { appIcon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch(System.ArgumentException) { }
            Color background=MouseBattery.Ui.Base(light);
            Color surface=MouseBattery.Ui.Surface(light);
            Color foreground=MouseBattery.Ui.Text(light);
            Color muted=MouseBattery.Ui.Subtext(light);
            Color accent=MouseBattery.Ui.Accent(light);
            Color border=MouseBattery.Ui.Border(light);
            Color scrim=MouseBattery.Ui.Scrim(light);
            manager=new Form { Text="鼠标电量", AutoScaleMode=AutoScaleMode.None, Font=new Font("Microsoft YaHei UI",9f), ClientSize=new Size(MouseBattery.Ui.WidthWindow,degraded ? MouseBattery.Ui.HeightWindowDegraded : MouseBattery.Ui.HeightWindowNormal), BackColor=background,ForeColor=foreground, FormBorderStyle=FormBorderStyle.FixedDialog, MaximizeBox=false, MinimizeBox=false, StartPosition=FormStartPosition.CenterScreen, Icon=appIcon };
            var controls=new List<Control>();
            int headerY=20;
            var mark=new Panel { Location=new Point(20,headerY),Size=new Size(26,26) };
            mark.Paint+=delegate(object sender,PaintEventArgs e) {
                var g=e.Graphics; g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                // Live battery mark (design doc §3.3): the window's own gauge,
                // never the static exe icon - the shell fills with the reading.
                // manager.Scale already enlarged the panel, so paint inside the
                // 26 DIP design space; raw device pixels drew it at 2/3 size at
                // 150% and left a 20 DIP gap before the heading.
                float mk=mark.Width/26f;
                if(mk>0) g.ScaleTransform(mk,mk);
                int level=Math.Max(0,managerLevel);
                Color shell=level<=0 ? border : level<=10 ? MouseBattery.Ui.Red(light) : level<=20 ? MouseBattery.Ui.Yellow(light) : accent;
                using(var pen=new Pen(shell,1.6f)) using(var path=PositionPicker.RoundPath(new RectangleF(1,2,20,20),5f)) g.DrawPath(pen,path);
                using(var b=new SolidBrush(shell)) { g.FillRectangle(b,22,8,3,7); if(level>0) { int h=(int)(16*level/100f); if(h>1) using(var path=PositionPicker.RoundPath(new RectangleF(4.5f,3+16-h,13,h),2f)) g.FillPath(b,path); } }
            };
            var heading=new Label { Text="鼠标电量",Font=new Font("Microsoft YaHei UI",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeDisplayTitle),FontStyle.Bold),Location=new Point(58,headerY),AutoSize=true };
            var subtitle=new Label { Text="任务栏与启动设置",Font=new Font("Microsoft YaHei UI",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeMeta)),ForeColor=MouseBattery.Ui.Overlay(background,255,MouseBattery.Ui.WithAlpha(muted,210)),Location=new Point(58,headerY+26),AutoSize=true };
            controls.Add(mark); controls.Add(heading); controls.Add(subtitle);
            int bodyY=76;
            if(degraded) {
                Color bannerBg=MouseBattery.Ui.Overlay(background,255,MouseBattery.Ui.WithAlpha(MouseBattery.Ui.Yellow(light),light?22:26));
                Color bannerLine=MouseBattery.Ui.WithAlpha(MouseBattery.Ui.Yellow(light),105);
                Color bannerText=light ? MouseBattery.Ui.YellowLight : MouseBattery.Ui.WithAlpha(MouseBattery.Ui.YellowDark,245);
                var banner=new RoundedPanel(bannerBg,bannerLine) { Location=new Point(20,bodyY),Size=new Size(MouseBattery.Ui.WidthCardWindow,58) };
                var rail=new Panel { Location=new Point(0,0),Size=new Size(3,58),BackColor=MouseBattery.Ui.WithAlpha(MouseBattery.Ui.Yellow(light),210) };
                banner.Controls.Add(rail);
                var bannerLabel=new Label { Text="任务栏版本未适配，当前以托盘图标显示电量（指纹 "+ShortHash(degradedReason)+"），适配后自动恢复",Location=new Point(20,6),Size=new Size(470,46),Font=new Font("Microsoft YaHei UI",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeMeta)),ForeColor=bannerText ,BackColor=Color.Transparent};
                banner.Controls.Add(bannerLabel);
                controls.Add(banner);
                bodyY+=70;
            }
            // Card A reserves its bottom 48 DIP for the companion line
            // (design doc §3.4). With a single mouse that row is collapsed and
            // the card bottom reads as an empty band, so centre the block.
            long layoutNow=uptime.ElapsedMilliseconds;
            string layoutTip=state.Tooltip(layoutNow);
            int layoutNl=layoutTip.IndexOf('\n');
            bool layoutCompanion=!degraded && state.Visible(layoutNow) && layoutNl>=0 && layoutNl+1<layoutTip.Length;
            int aPad=layoutCompanion ? 0 : 14;
            var statusCard=new RoundedPanel(surface,border) { Location=new Point(20,bodyY),Size=new Size(MouseBattery.Ui.WidthCardWindow,172) };
            managerDevice=new Label { Location=new Point(20,20+aPad),Size=new Size(320,24),Font=new Font("Segoe UI Variable Text",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeHeading),FontStyle.Bold),ForeColor=MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(foreground,235)),AutoEllipsis=true ,BackColor=Color.Transparent};
            chip=new Panel { Location=new Point(380,18+aPad),Size=new Size(120,20),BackColor=Color.Transparent };
            chip.Paint+=delegate(object sender,PaintEventArgs e) {
                var g=e.Graphics; g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
                float k=chip.Height/20f;
                g.ScaleTransform(k,k);
                float w=chip.Width/k;
                var shownNow=state.Displayed(uptime.ElapsedMilliseconds);
                bool gamingNow=shownNow!=null && shownNow.Gaming;
                Color id=MouseBattery.Ui.Identity(gamingNow,light);
                using(var b=new SolidBrush(MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(id,26)))) using(var path=PositionPicker.RoundPath(new RectangleF(0.5f,0.5f,w-1,19),10f)) g.FillPath(b,path);
                using(var p=new Pen(MouseBattery.Ui.WithAlpha(id,110))) using(var path=PositionPicker.RoundPath(new RectangleF(0.5f,0.5f,w-1,19),10f)) g.DrawPath(p,path);
                using(var b=new SolidBrush(id)) g.FillEllipse(b,8,7,6,6);
                var mid=(StringFormat)StringFormat.GenericTypographic.Clone();
                mid.LineAlignment=StringAlignment.Center;
                using(var font=new Font("Segoe UI",MouseBattery.Ui.SizeFaint,FontStyle.Regular,GraphicsUnit.Pixel))
                using(var b=new SolidBrush(MouseBattery.Ui.IdentityInk(gamingNow,light))) g.DrawString(gamingNow?"PRO X":"Signature",font,b,new RectangleF(20,0,w-28,20),mid);
            };
            managerReadout=new Panel { Location=new Point(20,46+aPad),Size=new Size(220,56),BackColor=Color.Transparent };
            managerReadout.Paint+=delegate(object sender,PaintEventArgs e) {
                readoutPaints++;
                var g=e.Graphics; g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
                if(string.IsNullOrEmpty(readoutText)) return;
                // Paint in DIP space: the control bounds are DPI-scaled but the
                // offsets below are design constants, so mixing them clipped the
                // unit at 150%. Pixel-unit fonts + one shared baseline keep the
                // numeral and % glued at every scale.
                float k=managerReadout.Width/220f;
                g.ScaleTransform(k,k);
                var fmt=StringFormat.GenericTypographic;
                using(var numFont=new Font("Segoe UI Variable Display",MouseBattery.Ui.SizeNumeral,FontStyle.Bold,GraphicsUnit.Pixel))
                using(var unitFont=new Font("Segoe UI Variable Display",MouseBattery.Ui.SizeUnit,FontStyle.Regular,GraphicsUnit.Pixel))
                using(var nb=new SolidBrush(readoutColor)) {
                    const float baseline=44f;
                    float ascent=numFont.FontFamily.GetCellAscent(FontStyle.Bold)/(float)numFont.FontFamily.GetEmHeight(FontStyle.Bold)*MouseBattery.Ui.SizeNumeral;
                    g.DrawString(readoutText,numFont,nb,new PointF(0,baseline-ascent),fmt);
                    if(readoutText!="--") {
                        float unitAscent=unitFont.FontFamily.GetCellAscent(FontStyle.Regular)/(float)unitFont.FontFamily.GetEmHeight(FontStyle.Regular)*MouseBattery.Ui.SizeUnit;
                        float numWidth=g.MeasureString(readoutText,numFont,PointF.Empty,fmt).Width;
                        using(var ub=new SolidBrush(MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(muted,205))))
                            g.DrawString("%",unitFont,ub,new PointF(numWidth+4,baseline-unitAscent),fmt);
                    }
                }
            };
            managerCharge=new Label { Location=new Point(300,55+aPad),Size=new Size(200,18),Font=new Font("Segoe UI Variable Text",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeBody)),ForeColor=MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(muted,220)),TextAlign=ContentAlignment.MiddleRight ,BackColor=Color.Transparent};
            managerConnection=new Label { Location=new Point(300,75+aPad),Size=new Size(200,16),Font=new Font("Segoe UI Variable Text",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeMeta)),ForeColor=MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(muted,190)),TextAlign=ContentAlignment.MiddleRight,AutoEllipsis=true ,BackColor=Color.Transparent};
            managerTrack=new Panel { Location=new Point(20,110+aPad),Size=new Size(MouseBattery.Ui.WidthCardContent,MouseBattery.Ui.HeightTrackBand),BackColor=Color.Transparent,AccessibleName="当前电量刻度" };
            managerCompanion=new Label { Location=new Point(20,134+aPad),Size=new Size(480,17),Font=new Font("Segoe UI Variable Text",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeMeta)),ForeColor=MouseBattery.Ui.Overlay(surface,255,MouseBattery.Ui.WithAlpha(muted,190)),Visible=false ,BackColor=Color.Transparent};
            managerTrack.Paint+=delegate(object sender,PaintEventArgs e) {
                trackPaints++;
                var g=e.Graphics; g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                float k=managerTrack.Width/(float)MouseBattery.Ui.WidthCardContent;
                g.ScaleTransform(k,k);
                int level=Math.Max(0,managerLevel);
                var shownNow=state.Displayed(uptime.ElapsedMilliseconds);
                bool gamingNow=shownNow!=null && shownNow.Gaming;
                Color fill=level<0 ? muted : level<=10 ? MouseBattery.Ui.Red(light) : level<=20 ? MouseBattery.Ui.Yellow(light) : MouseBattery.Ui.Identity(gamingNow,light);
                float w=MouseBattery.Ui.WidthCardContent;
                using(var bg=PositionPicker.RoundPath(new RectangleF(0,4,w,MouseBattery.Ui.HeightTrack),MouseBattery.Ui.HeightTrack/2f)) using(var b=new SolidBrush(border)) g.FillPath(b,bg);
                if(level>0) {
                    float fw=w*level/100f;
                    if(fw<MouseBattery.Ui.HeightTrack) fw=MouseBattery.Ui.HeightTrack;
                    using(var path=PositionPicker.RoundPath(new RectangleF(0,4,fw,MouseBattery.Ui.HeightTrack),MouseBattery.Ui.HeightTrack/2f)) using(var b=new SolidBrush(fill)) g.FillPath(b,path);
                }
                // In-slot segment marks: neutral takes the card surface so the
                // track reads as cut at 20%/10%; crossing lights Yellow/Red.
                // Proud ticks read as scratches at arm's length (user redline).
                Color neutralTick=surface;
                Color highTick=level>=0&&level<=20 ? MouseBattery.Ui.Yellow(light) : neutralTick;
                Color critTick=level>=0&&level<=10 ? MouseBattery.Ui.Red(light) : neutralTick;
                using(var b=new SolidBrush(highTick)) g.FillRectangle(b,w*0.2f-NotchHalf,4,MouseBattery.Ui.NotchWidth,MouseBattery.Ui.NotchHeight);
                using(var b=new SolidBrush(critTick)) g.FillRectangle(b,w*0.1f-NotchHalf,4,MouseBattery.Ui.NotchWidth,MouseBattery.Ui.NotchHeight);
            };
            statusCard.Controls.AddRange(new Control[]{managerDevice,chip,managerReadout,managerCharge,managerConnection,managerTrack,managerCompanion});
            controls.Add(statusCard);
            int cardAEnd=bodyY+172;
            bodyY=cardAEnd+12;
            int railY;
            if(!degraded) {
                var cardB=new RoundedPanel(scrim,MouseBattery.Ui.WithAlpha(border,150)) { Location=new Point(20,bodyY),Size=new Size(MouseBattery.Ui.WidthCardWindow,134) };
                var pickerLabel=new Label { Text="显示位置",Font=new Font("Microsoft YaHei UI",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeBody)),Location=new Point(20,16),AutoSize=true ,BackColor=Color.Transparent};
                var pickerValue=new Label { Text=PositionPicker.PositionNames[position],Location=new Point(300,16),Size=new Size(200,18),Font=new Font("Microsoft YaHei UI",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeMeta)),ForeColor=accent,BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleRight };
                cardB.Controls.Add(pickerLabel); cardB.Controls.Add(pickerValue);
                positionPicker=new PositionPicker { Location=new Point(20,40),Size=new Size(480,68) };
                positionPicker.SetTheme(light);
                positionPicker.Position=position;
                positionPicker.PositionChanged+=delegate {
                    int selected=positionPicker.Position;
                    try { using(var key=Registry.CurrentUser.CreateSubKey(@"Software\MouseBatteryTray")) key.SetValue("TaskbarPosition",selected,RegistryValueKind.DWord); position=selected; }
                    catch(UnauthorizedAccessException e) { MessageBox.Show("无法保存位置："+e.Message,"鼠标电量"); }
                    catch(SecurityException e) { MessageBox.Show("无法保存位置："+e.Message,"鼠标电量"); }
                    pickerValue.Text=PositionPicker.PositionNames[selected];
                };
                cardB.Controls.Add(positionPicker);
                controls.Add(cardB);
                railY=bodyY+134+20;
            } else railY=cardAEnd+20;
            // Command band: one hairline, then toggle left / actions right on a
            // single row, note beneath (design doc §3.2 grid).
            var hairline=new Panel { Location=new Point(20,railY),Size=new Size(MouseBattery.Ui.WidthCardWindow,1),BackColor=MouseBattery.Ui.WithAlpha(border,115) };
            controls.Add(hairline);
            int commandY=railY+14;
            managerStartup=new ToggleSwitch(light) { Text="登录 Windows 后自动启动",AccessibleName="登录 Windows 后自动启动",AccessibleDescription="控制鼠标电量工具是否在登录后后台运行",Location=new Point(20,commandY+4),Checked=Startup.Enabled };
            managerStartup.CheckedChanged+=delegate { if(!updatingSettings) SetStartup(managerStartup.Checked); };
            controls.Add(managerStartup);
            var note=new Label { Text=degraded ? "关闭窗口后继续在托盘显示" : "关闭窗口后继续在任务栏显示",Font=new Font("Microsoft YaHei UI",MouseBattery.Ui.PtFromDip(MouseBattery.Ui.SizeMicro)),ForeColor=muted,Location=new Point(20,commandY+42),AutoSize=true };
            var exit=new RoundedButton(light,false) { Text="退出工具",Location=new Point(MouseBattery.Ui.WidthWindow-20-96-12-96,commandY),Size=new Size(96,34) };
            exit.Click+=delegate { ExitThread(); };
            var close=new RoundedButton(light,true) { Text="完成",AccessibleName="完成设置并关闭窗口",Location=new Point(MouseBattery.Ui.WidthWindow-20-96,commandY),Size=new Size(96,34) };
            close.Click+=delegate { manager.Close(); };
            // Enter/Esc close the window only; exiting the resident tool stays an explicit click.
            manager.AcceptButton=close; manager.CancelButton=close;
            controls.Add(note); controls.Add(exit); controls.Add(close);
            // Battery history controls: one toggle to stop recording (existing
            // points are kept until cleared) and one confirm-guarded clear.
            managerHistory=new ToggleSwitch(light) { Text="记录电量历史",AccessibleName="记录电量历史",AccessibleDescription="控制是否把鼠标电量记录到本地历史，用于查看电量趋势",Location=new Point(20,commandY+64),Checked=history.Enabled };
            managerHistory.CheckedChanged+=delegate {
                if(updatingSettings) return;
                history.Enabled=managerHistory.Checked;
                try { using(var key=Registry.CurrentUser.CreateSubKey(@"Software\MouseBatteryTray")) key.SetValue("HistoryEnabled",managerHistory.Checked?1:0,RegistryValueKind.DWord); }
                catch(UnauthorizedAccessException e) { MessageBox.Show("无法保存历史记录设置："+e.Message,"鼠标电量"); }
                catch(SecurityException e) { MessageBox.Show("无法保存历史记录设置："+e.Message,"鼠标电量"); }
            };
            historyClear=new RoundedButton(light,false) { Text="清空历史",AccessibleName="清空历史",Location=new Point(MouseBattery.Ui.WidthWindow-20-96,commandY+62),Size=new Size(96,34) };
            historyClear.Click+=delegate {
                if(MessageBox.Show("清空后，所有鼠标的电量历史都会被删除，且无法恢复。确定清空吗？","清空电量历史",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes) return;
                history.Clear();
                publisher.PublishHistory(history);
                history.Save();
            };
            controls.Add(managerHistory); controls.Add(historyClear);
            manager.Controls.AddRange(controls.ToArray());
            // This programmatic layout is measured in 96-DPI units. Scale its
            // bounds once; the font already uses the current display DPI.
            using(var graphics=manager.CreateGraphics()) {
                float uiScale=graphics.DpiX/96f;
                manager.Scale(new SizeF(uiScale,uiScale));
            }
            RefreshDisplay(); manager.Show();
            ShowWindow(manager.Handle,1); manager.Activate();
        }
        RefreshDisplay(); manager.Show();
        ShowWindow(manager.Handle,1); manager.Activate();
    }
    protected override void ExitThreadCore() {
        closing=true; timer.Stop();
        try { history.Save(); publisher.PublishHistory(history); } catch(IOException) { } catch(UnauthorizedAccessException) { }
        EventLog.Write("exit");
        // Deliberate quit (menu, --exit, settings): tell the watchdog not to
        // relaunch. A hard kill never reaches here, so the event stays Reset.
        try { using(var guard=new EventWaitHandle(false,EventResetMode.ManualReset,Watchdog.WatchSuspendName)) guard.Set(); } catch { }
        if(manager!=null) manager.Close();
        base.ExitThreadCore();
    }
    protected override void Dispose(bool disposing) {
        if(disposing && !disposed) {
            disposed=true; timer.Dispose();
            Microsoft.Win32.SystemEvents.UserPreferenceChanged-=OnPreferenceChanged;
            if(trayIcon!=null) { trayIcon.Visible=false; trayIcon.Dispose(); }
            if(trayIconImage!=null) trayIconImage.Dispose();
            publisher.Dispose(); if(native!=null) native.Dispose(); quit.Dispose(); toggleStartup.Dispose(); dispatcher.Dispose(); if(manager!=null) manager.Dispose();
        }
        base.Dispose(disposing);
    }
}
}
