// Owned hover card: a self-drawn layered popup replacing the read-only stock
// ToolTip. It reuses the menu's GDI+ pipeline and lives on its own thread, so
// the card can take clicks (tabs, device chips) while never activating
// (WS_EX_NOACTIVATE). Data comes from two read-only shared mappings: the
// 512-byte live snapshot and the 1 MB battery history. The card never touches
// XAML; the XAML side only tells it where the pill is and that the pointer
// entered/left the pill.
#pragma once
#include <vector>
#include <mutex>
#include <algorithm>
#include <cmath>
#include <cstdio>

namespace card {

struct HPoint { long long ms=0; int percent=0; int charging=0; };
struct HDevice { std::wstring key, name; std::vector<HPoint> points; };

const UINT MsgPublish=WM_APP+11, MsgArm=WM_APP+12, MsgReset=WM_APP+13, MsgShutdown=WM_APP+14;
const UINT_PTR TimerTrack=1, TimerFade=2;
const int HoverDelayMs=350, CooldownMs=300, FadeInMs=140, FadeOutMs=110, TabFadeMs=90, TabFadeFrom=130;
const long long GapBreakMs=4LL*3600*1000, MaxJumpPct=25;
const long long DayMs=24LL*3600*1000;

inline Gdiplus::Color Gp(Color c) { return Gdiplus::Color(c.A,c.R,c.G,c.B); }

struct RectF { float l=0,t=0,r=0,b=0; bool has(float x,float y) const { return x>=l && x<r && y>=t && y<b; } };

struct State {
    HWND hwnd=nullptr; DWORD threadId=0; HANDLE ready=nullptr;
    std::mutex lock;
    Snapshot pending{}; bool hasPending=false; bool pendingLight=true;
    RECT pill{}; bool pillValid=false; int dpi=96;
    std::atomic<ULONGLONG> enterTick{0};
    // card-thread only below
    Snapshot snap{}; bool snapLight=true;
    std::vector<HDevice> devices; uint32_t histSeq=0; bool histValid=false;
    int tab=0; std::wstring selName;
    bool drawCaption=true;
    HDC cacheDc=nullptr; HBITMAP cacheBmp=nullptr; HGDIOBJ cacheOld=nullptr; int cacheW=0, cacheH=0;
    std::atomic<bool> shownFlag{false};
    int phase=0; // 0 hidden, 1 shown, 2 fading out
    int alpha=0; ULONGLONG fadeStart=0, cooldownUntil=0;
    RECT rect{}; int w=0, h=0;
    bool trackOn=false; bool wasInPill=false;
    bool hover=false; long long hoverT=0;
    int hoverTab=-1; float captionY=0.0f;
    int lastTab=2; ULONGLONG tabFadeStart=0;
    bool trendOpen=false; RectF trendEntry{}, backRect{}; std::vector<RectF> rangeRects;
    int hoverRange=-1, hoverChip=-1; bool hoverEntry=false, hoverBack=false;
    bool suppressHover=false; POINT suppressAt{};
    std::vector<RectF> chipRects;
    RectF plot{};
    std::vector<HPoint> visible; long long rangeStart=0, rangeEnd=0;
    std::vector<HPoint> mini;   // last 24h of the displayed device, for the now card's preview
    uint64_t lastSig=0;
    unsigned long long paints=0, shows=0, trackTicks=0;
    std::wstring diag;
};
inline State g;

inline void SetDiag(std::wstring const& text) {
    std::lock_guard<std::mutex> lk(g.lock);
    g.diag=text;
}
inline std::wstring GetDiag() {
    std::lock_guard<std::mutex> lk(g.lock);
    return g.diag;
}

inline long long NowWallMs() {
    FILETIME ft; GetSystemTimeAsFileTime(&ft);
    ULARGE_INTEGER u; u.LowPart=ft.dwLowDateTime; u.HighPart=ft.dwHighDateTime;
    return (long long)(u.QuadPart/10000ULL)-11644473600000LL;
}
inline SYSTEMTIME LocalTime(long long ms) {
    FILETIME ft; ULARGE_INTEGER u; u.QuadPart=(unsigned long long)(ms+11644473600000LL)*10000ULL;
    ft.dwLowDateTime=u.LowPart; ft.dwHighDateTime=u.HighPart;
    SYSTEMTIME utc{}; FileTimeToSystemTime(&ft,&utc);
    SYSTEMTIME loc{}; SystemTimeToTzSpecificLocalTime(nullptr,&utc,&loc);
    return loc;
}
inline std::wstring FormatTime(long long ms, wchar_t const* pattern, bool withDate) {
    SYSTEMTIME t=LocalTime(ms); wchar_t buf[64];
    _snwprintf_s(buf,64,_TRUNCATE,pattern,t.wMonth,t.wDay,t.wHour,t.wMinute);
    return buf;
}
inline std::wstring TimeLabel(long long ms, bool withDate) {
    SYSTEMTIME t=LocalTime(ms); wchar_t buf[24];
    if(withDate) _snwprintf_s(buf,24,_TRUNCATE,L"%02d-%02d",t.wMonth,t.wDay);
    else _snwprintf_s(buf,24,_TRUNCATE,L"%02d:%02d",t.wHour,t.wMinute);
    return buf;
}

// ---- history mapping reader -------------------------------------------------
inline unsigned short U16(unsigned char const* p) { unsigned short v; memcpy(&v,p,2); return v; }
inline unsigned int U32(unsigned char const* p) { unsigned int v; memcpy(&v,p,4); return v; }
inline long long I64(unsigned char const* p) { long long v; memcpy(&v,p,8); return v; }

inline bool DecodeHistory(unsigned char const* buf,size_t bytes,uint32_t expectedSeq,std::vector<HDevice>& out,uint32_t& seqOut) {
    if(!buf || bytes<16 || (expectedSeq&1) || U32(buf)!=0x48495354u || U32(buf+4)!=expectedSeq) return false;
    uint32_t count=U32(buf+8);
    if(count>4) return false;
    size_t pos=16; std::vector<HDevice> parsed;
    for(uint32_t i=0;i<count;i++) {
        if(pos+2>bytes) return false;
        unsigned short kl=U16(buf+pos); pos+=2;
        if(kl==0 || (kl%2) || pos+kl+2>bytes) return false;
        HDevice d;
        d.key.assign((wchar_t const*)(buf+pos),kl/2); pos+=kl;
        unsigned short nl=U16(buf+pos); pos+=2;
        if((nl%2) || pos+nl+4>bytes) return false;
        d.name.assign((wchar_t const*)(buf+pos),nl/2); pos+=nl;
        uint32_t pc=U32(buf+pos); pos+=4;
        if(pc>1500 || pos+(size_t)pc*11>bytes) return false;
        d.points.reserve(pc);
        for(uint32_t j=0;j<pc;j++) {
            HPoint p; p.ms=I64(buf+pos); int16_t pct; memcpy(&pct,buf+pos+8,2);
            p.percent=pct; p.charging=buf[pos+10]; pos+=11;
            if(p.percent<0 || p.percent>100) return false;
            d.points.push_back(p);
        }
        std::stable_sort(d.points.begin(),d.points.end(),[](HPoint const& a,HPoint const& b){ return a.ms<b.ms; });
        parsed.push_back(std::move(d));
    }
    out=std::move(parsed); seqOut=expectedSeq; return true;
}

inline bool ReadHistory(std::vector<HDevice>& out, uint32_t& seqOut) {
    HANDLE map=OpenFileMappingW(FILE_MAP_READ,FALSE,L"Local\\MouseBatteryHistory.v1");
    if(!map) return false;
    auto data=(unsigned char const*)MapViewOfFile(map,FILE_MAP_READ,0,0,0);
    if(!data) { CloseHandle(map); return false; }
    bool ok=false;
    static unsigned char buf[96*1024];
    uint32_t seq0=*(volatile uint32_t const*)(data+4);
    if(!(seq0&1)) {
        MemoryBarrier(); memcpy(buf,data,sizeof(buf)); MemoryBarrier();
        uint32_t seq1=*(volatile uint32_t const*)(data+4);
        if(seq0==seq1) ok=DecodeHistory(buf,sizeof(buf),seq0,out,seqOut);
    }
    UnmapViewOfFile(data); CloseHandle(map); return ok;
}

// Read only the committed sequence counter (8 bytes) so the card can skip the
// full 1 MB payload read when nothing changed. The publisher rewrites the
// mapping on every poll; parsing it 500 ms later even while the card is hidden
// was pure overhead on the card thread.
inline uint32_t HistorySeq() {
    HANDLE map=OpenFileMappingW(FILE_MAP_READ,FALSE,L"Local\\MouseBatteryHistory.v1");
    if(!map) return 0;
    auto data=(unsigned char const*)MapViewOfFile(map,FILE_MAP_READ,0,0,0);
    uint32_t seq=0;
    if(data) seq=*(volatile uint32_t const*)(data+4);
    if(data) UnmapViewOfFile(data);
    CloseHandle(map);
    return seq;
}

inline bool Charging(HPoint const& p) { return p.charging>=1 && p.charging<=3; }

// ---- state helpers ----------------------------------------------------------
inline std::wstring DisplayName() {
    std::wstring d=g.snap.tooltip; size_t nl=d.find(L'\n'); if(nl!=std::wstring::npos) d=d.substr(0,nl); return d;
}
inline std::wstring CompanionLine() {
    std::wstring d=g.snap.tooltip; size_t nl=d.find(L'\n'); if(nl==std::wstring::npos || nl+1>=d.size()) return L"";
    std::wstring other=d.substr(nl+1);
    std::wstring const longName=L"Bolt 接收器"; size_t at=other.find(longName);
    if(at!=std::wstring::npos) other.replace(at,longName.size(),L"Bolt");
    return other;
}
inline int SelectedIndex() {
    for(size_t i=0;i<g.devices.size();i++) if(g.devices[i].name==g.selName) return (int)i;
    return -1;
}
inline bool SelectedIsDisplayed() { return g.selName==DisplayName(); }
inline bool SelectedGaming() {
    bool displayedGaming=g.snap.reserved!=0;
    return SelectedIsDisplayed() ? displayedGaming : !displayedGaming;
}
inline void RefreshHistory() {
    uint32_t seq=HistorySeq();
    if(g.histValid && seq==g.histSeq) return;
    std::vector<HDevice> parsed;
    if(!ReadHistory(parsed,seq)) return;
    g.devices=std::move(parsed); g.histSeq=seq; g.histValid=true;
    if(g.selName.empty()) g.selName=DisplayName();
    bool found=false; for(auto& d:g.devices) if(d.name==g.selName) found=true;
    if(!found) g.selName=g.devices.empty()?L"":g.devices[0].name;
}
inline uint64_t Signature() {
    uint64_t h=1469598103934665603ULL;
    auto mix=[&](uint64_t v) { h^=v; h*=1099511628211ULL; };
    mix((uint64_t)g.snap.state); mix((uint64_t)g.snap.percent); mix((uint64_t)g.snap.charging);
    mix((uint64_t)g.snap.transport); mix(g.snapLight?1:0); mix((uint64_t)g.histSeq); mix((uint64_t)g.tab);
    for(wchar_t const* p=g.snap.tooltip;*p;++p) mix((uint16_t)*p);
    for(wchar_t c:g.selName) mix((uint16_t)c);
    return h;
}

// ---- geometry ---------------------------------------------------------------
// One fixed card size for every tab, kept at the original compact hover-card
// size (240x244 DIP): switching tabs must not resize the window, and the card
// must stay small like the original hover card.
inline void SizeForTab(int tab, int dpi, int& w, int& h) {
    (void)tab;
    double s=dpi/96.0;
    w=(int)std::lround(240*s); h=(int)std::lround(244*s);
}
inline RECT PlaceRect(int w, int h, RECT pill, int dpi) {
    double s=dpi/96.0; int gap=(int)std::lround(8*s);
    MONITORINFO mi{}; mi.cbSize=sizeof(mi);
    HMONITOR hm=MonitorFromRect(&pill,MONITOR_DEFAULTTONEAREST);
    if(!GetMonitorInfoW(hm,&mi)) { mi.rcWork=pill; mi.rcWork.left-=4000; mi.rcWork.top-=4000; mi.rcWork.right+=4000; mi.rcWork.bottom+=4000; }
    RECT work=mi.rcWork;
    int cx=(pill.left+pill.right)/2;
    int x=cx-w/2;
    int y=pill.top-h-gap;
    if(y<work.top) y=pill.bottom+gap;
    int margin=(int)std::lround(6*s);
    if(x<work.left+margin) x=work.left+margin;
    if(x+w>work.right-margin) x=work.right-margin-w;
    if(x<work.left) x=work.left;
    if(y<work.top+margin) y=work.top+margin;
    if(y+h>work.bottom-margin) y=work.bottom-margin-h;
    if(y<work.top) y=work.top;
    RECT r={x,y,x+w,y+h};
    return r;
}
inline bool InKeep(POINT p, RECT pill, RECT rc) {
    if(PtInRect(&pill,p) || PtInRect(&rc,p)) return true;
    // corrider between the two rectangles: vertical when one sits above the
    // other, horizontal when they are side by side.
    RECT top, bottom;
    if(pill.bottom<=rc.top) { top=pill; bottom=rc; }
    else if(rc.bottom<=pill.top) { top=rc; bottom=pill; }
    else {
        RECT left, right;
        if(pill.right<=rc.left) { left=pill; right=rc; }
        else if(rc.right<=pill.left) { left=rc; right=pill; }
        else return false;
        return p.x>=left.right && p.x<=right.left && p.y>=std::min(left.top,right.top) && p.y<std::max(left.bottom,right.bottom);
    }
    int x1=std::min(top.left,bottom.left), x2=std::max(top.right,bottom.right);
    return p.x>=x1 && p.x<=x2 && p.y>=top.bottom && p.y<=bottom.top;
}

// ---- ETA (BatteryHub-style conservative gate) --------------------------------
enum EtaState { EtaInsufficient, EtaReady, EtaCharging, EtaStale, EtaTimeInvalid, EtaShortHistory, EtaLowDischarge, EtaHighDischarge, EtaNoHistory };
struct Eta { EtaState state=EtaInsufficient; double hours=0; };
inline bool IsOnPower(HPoint const& p) { return p.charging>=1 && p.charging<=3; }
inline double EtaHours(std::vector<HPoint> const& pts, long long nowMs, EtaState& state) {
    state=EtaInsufficient;
    if(pts.empty()) { state=EtaNoHistory; return 0; }
    HPoint latest=pts.back();
    if(latest.ms>nowMs+300000) { state=EtaTimeInvalid; return 0; }
    if(nowMs-latest.ms>3LL*3600*1000) { state=EtaStale; return 0; }
    if(IsOnPower(latest)) { state=EtaCharging; return 0; }
    if(latest.percent==0) { state=EtaReady; return 0; }
    size_t start=pts.size()-1;
    while(start>0) {
        HPoint const& prev=pts[start-1]; HPoint const& cur=pts[start];
        long long gap=cur.ms-prev.ms; int diff=cur.percent-prev.percent;
        if(IsOnPower(prev) || IsOnPower(cur) || gap<=0 || gap>4LL*3600*1000 || diff>1 || diff<-25) break;
        --start;
    }
    size_t samples=pts.size()-start;
    if(samples<4) { state=EtaShortHistory; return 0; }
    double hours=(latest.ms-pts[start].ms)/3600000.0;
    if(hours<2.0) { state=EtaShortHistory; return 0; }
    int drop=pts[start].percent-latest.percent;
    if(drop<3) { state=EtaLowDischarge; return 0; }
    double rate=drop/hours;
    if(rate<0.02) { state=EtaLowDischarge; return 0; }
    if(rate>12.0) { state=EtaHighDischarge; return 0; }
    double left=latest.percent/rate;
    if(!(left>=0.0)) return 0;
    if(left>90.0*24.0) { state=EtaLowDischarge; return 0; }
    state=EtaReady; return left;
}
inline std::wstring EtaText(HDevice const& d, long long nowMs) {
    EtaState st=EtaInsufficient; double hours=EtaHours(d.points,nowMs,st);
    if(st==EtaReady) {
        if(hours<1.0/6.0) return L"约 0 分钟";
        if(hours<1.0) return L"约 "+std::to_wstring((int)std::lround(hours*60.0))+L" 分钟";
        if(hours<48.0) return L"约 "+std::to_wstring((int)std::lround(hours))+L" 小时";
        return L"约 "+std::to_wstring((int)std::lround(hours/24.0))+L" 天";
    }
    switch(st) {
        case EtaCharging: return L"正在充电";
        case EtaStale: return L"读数过旧";
        case EtaTimeInvalid: return L"时间异常";
        case EtaShortHistory: return L"记录较少";
        case EtaLowDischarge: return L"耗电太慢";
        case EtaHighDischarge: return L"耗电过快";
        case EtaNoHistory: return L"暂无记录";
        default: return L"数据不足";
    }
}
inline std::wstring LastChargeText(HDevice const& d) {
    for(size_t i=d.points.size();i>0;i--) if(IsOnPower(d.points[i-1])) return FormatTime(d.points[i-1].ms,L"%02d-%02d %02d:%02d",true);
    return L"暂无";
}
inline bool Connected(HPoint const& a, HPoint const& b) {
    if(b.ms<=a.ms) return false;
    if(b.ms-a.ms>GapBreakMs) return false;
    if(std::abs(b.percent-a.percent)>MaxJumpPct) return false;
    return true;
}
inline size_t ConnectedSegmentEnd(std::vector<HPoint> const& points,size_t start) {
    if(start>=points.size()) return start;
    size_t end=start+1;
    while(end<points.size() && Connected(points[end-1],points[end])) end++;
    return end;
}

// ---- drawing primitives ------------------------------------------------------
inline float Width(Gdiplus::Graphics& gfx, std::wstring const& t, Gdiplus::Font& f) {
    Gdiplus::RectF box(0,0,0,0);
    Gdiplus::StringFormat fmt(Gdiplus::StringFormat::GenericTypographic());
    gfx.MeasureString(t.c_str(),(INT)t.size(),&f,Gdiplus::PointF(0,0),&fmt,&box);
    return box.Width;
}
inline void Text(Gdiplus::Graphics& gfx, std::wstring const& t, Gdiplus::Font& f, float x, float y, Color col, Gdiplus::StringAlignment align=Gdiplus::StringAlignmentNear) {
    if(t.empty()) return;
    Gdiplus::StringFormat fmt(Gdiplus::StringFormat::GenericTypographic());
    fmt.SetAlignment(align);
    Gdiplus::SolidBrush br(Gp(col));
    gfx.DrawString(t.c_str(),(INT)t.size(),&f,Gdiplus::PointF(x,y),&fmt,&br);
}
inline void FillRound(Gdiplus::Graphics& gfx, float x, float y, float w, float h, float r, Color col) {
    Gdiplus::GraphicsPath p; RoundPath(p,x,y,w,h,r);
    Gdiplus::SolidBrush b(Gp(col)); gfx.FillPath(&b,&p);
}
inline void StrokeRound(Gdiplus::Graphics& gfx, float x, float y, float w, float h, float r, Color col, float width) {
    Gdiplus::GraphicsPath p; RoundPath(p,x,y,w,h,r);
    Gdiplus::Pen pen(Gp(col),width); gfx.DrawPath(&pen,&p);
}
inline Color CatGreen(bool light) { return light ? Color{255,64,160,43} : Color{255,166,227,161}; }
// Trim a label to a pixel width, appending an ellipsis. Device names come from
// the device itself, so an unusually long product string must never run past
// the card's right padding.
inline std::wstring Ellipsize(Gdiplus::Graphics& gfx, std::wstring const& t, Gdiplus::Font& f, float maxW) {
    if(Width(gfx,t,f)<=maxW) return t;
    size_t n=t.size();
    while(n>1 && Width(gfx,t.substr(0,n)+L"…",f)>maxW) n--;
    return t.substr(0,n)+L"…";
}

// ---- panels -----------------------------------------------------------------
// Tabs: four text labels with a 2px underline under the active one. Geometry is
// recorded in physical pixels so hit-testing and painting share one layout.
inline std::wstring ChargeText(bool stale, bool gaming, int charging) {
    if(stale) return L"正在重连 · 上次读数";
    if(!gaming) return L"AA 电池供电";
    switch(charging) {
        case 0: return L"未充电"; case 1: return L"正在充电"; case 2: return L"慢速充电";
        case 3: return L"已充满"; case 4: return L"充电异常";
        default: return L"未知充电状态 ("+std::to_wstring(charging)+L")";
    }
}
inline std::wstring TransportText(int transport) {
    switch(transport) { case 1: return L"USB 有线"; case 3: return L"蓝牙"; case 0: return L""; default: return L"2.4G 无线"; }
}


inline HDevice const* DeviceByName(std::wstring const& name) {
    for(auto& d:g.devices) if(d.name==name) return &d;
    return nullptr;
}
inline bool ChangeInWindow(HDevice const* d,long long nowMs,long long windowMs,int& delta) {
    if(!d) return false;
    long long since=nowMs-windowMs;
    bool have=false; int first=0,last=0,count=0;
    for(auto& p:d->points) {
        if(p.ms<since || p.ms>nowMs+60000) continue;
        if(!have) { first=p.percent; have=true; }
        last=p.percent; count++;
    }
    if(count<2) return false;
    delta=last-first; return true;
}
// Shared bottom status line for every page: how many samples are stored and
// when the latest one was recorded.
inline void PaintNow(Gdiplus::Graphics& gfx, float s, float pad, int W, int H, bool light) {
    bool gaming=g.snap.reserved!=0; bool stale=g.snap.state==2;
    Color identity=CatIdentity(gaming,light);
    bool warnYellow=g.snap.percent>10 && g.snap.percent<=20, warnRed=g.snap.percent<=10;
    float x=pad, right=(float)W-pad;
    long long nowMs=NowWallMs();
    HDevice const* dev=DeviceByName(DisplayName());

    // ---- identity row: dot + device name. It starts at 18 DIP: the old tab row
    // is gone, so nothing may be left blank above it.
    float y=18*s;
    Gdiplus::SolidBrush halo(Gp(WithAlphaA(identity,36)));
    gfx.FillEllipse(&halo,x-3*s,y-1*s,16*s,16*s);
    Gdiplus::SolidBrush dot(Gp(identity));
    gfx.FillEllipse(&dot,x+1*s,y+3*s,8*s,8*s);
    Gdiplus::Font nameFont(L"Microsoft YaHei UI",12.5f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
    std::wstring name=DisplayName();
    Text(gfx,Ellipsize(gfx,name,nameFont,(float)W-2*pad-18*s),nameFont,x+18*s,y,WithAlphaA(CatText(light),235));

    // ---- hero figure: the one number that leads the card
    Gdiplus::Font numFont(L"Segoe UI",46.0f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
    Gdiplus::Font unitFont(L"Segoe UI",15.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
    Color valueColor=warnRed?CatCritInk(light):warnYellow?CatWarnInk(light):identity;
    if(stale) valueColor=WithAlphaA(valueColor,190);
    std::wstring num=std::to_wstring(g.snap.percent);
    Text(gfx,num,numFont,x,42*s,valueColor);
    float nw=Width(gfx,num,numFont);
    Text(gfx,L"%",unitFont,x+nw+5*s,70*s,CatSubtext(light));

    // ---- status + transport (right column, quieter than the hero)
    bool showWell=false, wellRed=false;
    if(!stale && gaming && g.snap.charging==4) { showWell=true; wellRed=true; }
    else if(!stale && gaming && (g.snap.charging==1 || g.snap.charging==2)) showWell=true;
    Gdiplus::Font stFont(L"Microsoft YaHei UI",11.5f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
    std::wstring stText=ChargeText(stale,gaming,g.snap.charging);
    Color stColor=stale?CatWarnInk(light):(wellRed?CatCritInk(light):(showWell?WithAlphaA(CatText(light),235):(!gaming?WithAlphaA(CatSubtext(light),220):WithAlphaA(CatText(light),g.snap.charging==3?235:220))));
    float stW=Width(gfx,stText,stFont);
    if(showWell) {
        float wx=right-stW-22*s, wy=55*s;
        Color wc=wellRed?CatRed(light):identity;
        FillRound(gfx,wx,wy,17*s,17*s,6*s,WithAlphaA(wc,34));
        StrokeRound(gfx,wx+0.5f*s,wy+0.5f*s,16*s,16*s,6*s,WithAlphaA(wc,90),1.0f*s);
        Gdiplus::Font glyph(L"Segoe MDL2 Assets",11.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
        Text(gfx,L"\uE945",glyph,wx+3*s,wy+1*s,wc);
    }
    Text(gfx,stText,stFont,right,56*s,stColor,Gdiplus::StringAlignmentFar);
    if(!stale) {
        std::wstring tp=TransportText(g.snap.transport);
        if(!tp.empty()) {
            Gdiplus::Font tf(L"Microsoft YaHei UI",10.5f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
            Text(gfx,tp,tf,right,76*s,CatSubtext(light),Gdiplus::StringAlignmentFar);
        }
    }

    // ---- battery track
    float trackW=(float)W-2*pad; float ty=104*s, th=8*s;
    FillRound(gfx,x,ty,trackW,th,4*s,CatBorder(light));
    float pct=std::max(0,std::min(100,g.snap.percent));
    if(pct>0) {
        float fw=trackW*pct/100.0f; if(fw<8*s) fw=8*s;
        Color fill=warnRed?CatRed(light):warnYellow?CatYellow(light):identity;
        FillRound(gfx,x,ty,fw,th,4*s,fill);
    }
    Color neutralTick=light?CatSurface(light):CatBase(light);
    Color highTick=g.snap.percent<=20?CatYellow(light):neutralTick;
    Color critTick=warnRed?CatRed(light):neutralTick;
    Gdiplus::SolidBrush hb(Gp(highTick)), cb(Gp(critTick));
    gfx.FillRectangle(&hb,x+trackW*0.2f-1*s,ty,2*s,th);
    gfx.FillRectangle(&cb,x+trackW*0.1f-1*s,ty,2*s,th);

    // ---- trend preview: the one entry into the trend view. One summary line
    // plus a tiny 24-hour sparkline; the whole block is the click target, so the
    // hover card stays the "now" card and its lower half is not dead space.
    // With a single mouse there is no companion line below, so the block takes
    // that room instead of leaving the bottom of the card empty.
    std::wstring other=CompanionLine();
    float by=126*s, bh=(other.empty()?104.f:78.f)*s;
    g.trendEntry=RectF{x,by,right,by+bh};
    FillRound(gfx,x,by,trackW,bh,10*s,WithAlphaA(CatAccent(light),g.hoverEntry?40:18));
    StrokeRound(gfx,x+0.5f*s,by+0.5f*s,trackW-1.0f*s,bh-1.0f*s,10*s,WithAlphaA(CatAccent(light),g.hoverEntry?110:50),1.0f*s);
    {
        Gdiplus::Font lab(L"Microsoft YaHei UI",10.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
        Gdiplus::Font val(L"Microsoft YaHei UI",11.0f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
        float tx=x+10*s, ty=by+7*s;
        std::wstring const range=L"近 24 小时";
        Text(gfx,range,lab,tx,ty,CatSubtext(light));
        int delta=0; bool have=ChangeInWindow(dev,nowMs,DayMs,delta);
        std::wstring v=have ? (delta<0 ? L"掉 "+std::to_wstring(-delta)+L"%" : delta>0 ? L"升 "+std::to_wstring(delta)+L"%" : L"持平") : L"暂无记录";
        Text(gfx,v,val,tx+Width(gfx,range,lab)+6*s,ty-0.5f*s,have?WithAlphaA(CatText(light),238):CatSubtext(light));
        Text(gfx,L"查看趋势 ›",lab,right-10*s,ty,CatAccent(light),Gdiplus::StringAlignmentFar);
        float sx=x+8*s, sw=trackW-16*s, sy=by+26*s, sh=bh-34*s;
        if(g.mini.size()>=2) {
            long long start=nowMs-DayMs;
            auto X=[&](long long t) -> float { double f=(double)(t-start)/(double)DayMs; if(f<0) f=0; if(f>1) f=1; return (float)(sx+f*sw); };
            auto Y=[&](int pct) -> float { return (float)(sy+sh-(double)pct/100.0*sh); };
            size_t i=0, n=g.mini.size();
            while(i<n) {
                size_t j=ConnectedSegmentEnd(g.mini,i);
                if(j-i>=2) {
                    std::vector<Gdiplus::PointF> poly;
                    for(size_t k=i;k<j;k++) poly.push_back(Gdiplus::PointF(X(g.mini[k].ms),Y(g.mini[k].percent)));
                    Gdiplus::GraphicsPath area; std::vector<Gdiplus::PointF> ap=poly;
                    ap.push_back(Gdiplus::PointF(poly.back().X,sy+sh)); ap.push_back(Gdiplus::PointF(poly.front().X,sy+sh));
                    area.AddLines(ap.data(),(INT)ap.size()); area.CloseFigure();
                    Gdiplus::SolidBrush fill(Gp(WithAlphaA(identity,14))); gfx.FillPath(&fill,&area);
                    for(size_t k=i+1;k<j;k++) {
                        bool chg=Charging(g.mini[k-1])||Charging(g.mini[k]);
                        Gdiplus::Pen pen(Gp(chg?CatGreen(light):identity),2.0f*s);
                        pen.SetStartCap(Gdiplus::LineCapRound); pen.SetEndCap(Gdiplus::LineCapRound);
                        gfx.DrawLine(&pen,X(g.mini[k-1].ms),Y(g.mini[k-1].percent),X(g.mini[k].ms),Y(g.mini[k].percent));
                    }
                }
                i=j;
            }
            HPoint const& last=g.mini.back();
            Gdiplus::SolidBrush d(Gp(Charging(last)?CatGreen(light):identity));
            float r=3.0f*s; gfx.FillEllipse(&d,X(last.ms)-r,Y(last.percent)-r,r*2,r*2);
        } else {
            Text(gfx,L"记录还太少",lab,(x+right)*0.5f,sy+sh*0.5f-7*s,CatSubtext(light),Gdiplus::StringAlignmentCenter);
        }
    }

    // ---- companion mouse (quiet metadata line)
    if(!other.empty()) {
        std::wstring line=L"另一只："+other;
        Gdiplus::Font of(L"Microsoft YaHei UI",10.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
        if(Width(gfx,line,of)>trackW) {
            size_t n=line.size(); while(n>1 && Width(gfx,line.substr(0,n)+L"…",of)>trackW) n--; line=line.substr(0,n)+L"…";
        }
        Color oc=other.find(L"旧读数")!=std::wstring::npos?WithAlphaA(CatWarnInk(light),220):CatSubtext(light);
        Text(gfx,line,of,x,214*s,oc);
    }
}

inline int HoverIndex();
inline void PaintChart(Gdiplus::Graphics& gfx, float s, float pad, int W, int H, bool light) {
    bool gaming=SelectedGaming();
    Color identity=CatIdentity(gaming,light);
    bool hasData=g.visible.size()>=2;
    long long nowMs=NowWallMs();
    float right=(float)W-pad;

    // ---- top bar: back to the now card (left) + time range pills (right)
    {
        Gdiplus::Font bf(L"Microsoft YaHei UI",10.5f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
        std::wstring back=L"‹ 返回";
        float bw=Width(gfx,back,bf);
        g.backRect=RectF{pad-4*s,14*s,pad+bw+8*s,34*s};
        if(g.hoverBack) FillRound(gfx,pad-4*s,15*s,bw+12*s,20*s,6*s,WithAlphaA(CatText(light),16));
        Text(gfx,back,bf,pad,18*s,CatAccent(light));
    }
    {
        wchar_t const* rl[3]={L"24 小时",L"7 天",L"30 天"};
        Gdiplus::Font rf(L"Microsoft YaHei UI",11.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
        Gdiplus::Font rb(L"Microsoft YaHei UI",11.0f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
        g.rangeRects.clear();
        for(int i=0;i<3;i++) {
            float rx=88*s+i*46*s, ry=15*s, rw=44*s, rh=20*s;
            RectF rr; rr.l=rx; rr.t=ry; rr.r=rx+rw; rr.b=ry+rh;
            g.rangeRects.push_back(rr);
            bool active=(g.tab==i+1);
            if(active) FillRound(gfx,rx,ry,rw,rh,9*s,WithAlphaA(CatAccent(light),30));
            else if(g.hoverRange==i) FillRound(gfx,rx,ry,rw,rh,9*s,WithAlphaA(CatText(light),16));
            Text(gfx,rl[i],active?rb:rf,rx+rw*0.5f,ry+3*s,active?CatAccent(light):(g.hoverRange==i?CatText(light):CatSubtext(light)),Gdiplus::StringAlignmentCenter);
        }
    }
    // ---- device chips: pill toggles; hover + hand cursor make them read as buttons
    g.chipRects.clear();
    float chipH=16*s;
    float cy=40*s;
    {
        float cx=pad;
        float gap=4*s;
        bool twoDevices=g.devices.size()==2;
        Gdiplus::Font rf(L"Microsoft YaHei UI",9.5f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
        Gdiplus::Font bf(L"Microsoft YaHei UI",9.5f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
        float slotW[2]={0.0f,0.0f};
        if(twoDevices) {
            float need[2];
            for(size_t i=0;i<2;i++) {
                Gdiplus::Font& f=g.devices[i].name==g.selName?bf:rf;
                need[i]=Width(gfx,g.devices[i].name,f)+18*s;
            }
            float available=right-pad-gap;
            if(need[0]+need[1]<=available) { slotW[0]=need[0]; slotW[1]=need[1]; }
            else {
                size_t shortIndex=need[0]<=need[1]?0:1, longIndex=1-shortIndex;
                slotW[shortIndex]=std::min(need[shortIndex],available*0.5f);
                slotW[longIndex]=available-slotW[shortIndex];
            }
        }
        for(size_t i=0;i<g.devices.size();i++) {
            bool sel=g.devices[i].name==g.selName;
            Gdiplus::Font& f=sel?bf:rf;
            float total=0.0f;
            std::wstring nm;
            if(twoDevices) {
                cx=pad+(i==0?0.0f:slotW[0]+gap);
                nm=Ellipsize(gfx,g.devices[i].name,f,slotW[i]-18*s);
                total=slotW[i];
            } else {
                nm=Ellipsize(gfx,g.devices[i].name,f,right-pad-18*s);
                total=Width(gfx,nm,f)+18*s;
                if(cx>pad && cx+total>right) { cx=pad; cy+=chipH+2*s; }
            }
            if(sel) FillRound(gfx,cx,cy,total,chipH,8*s,WithAlphaA(CatAccent(light),26));
            else if(g.hoverChip==(int)i) FillRound(gfx,cx,cy,total,chipH,8*s,WithAlphaA(CatText(light),16));
            Color dc=sel?CatAccent(light):CatSubtext(light);
            Gdiplus::SolidBrush db(Gp(dc));
            gfx.FillEllipse(&db,cx+6*s,cy+5*s,5*s,5*s);
            Text(gfx,nm,f,cx+14*s,cy+1.5f*s,sel?CatAccent(light):CatSubtext(light));
            RectF r; r.l=cx-2*s; r.t=cy-2*s; r.r=cx+total+2*s; r.b=cy+chipH+2*s;
            g.chipRects.push_back(r);
            if(!twoDevices) cx+=total+gap;
        }
    }
    // Keep the hero summary and two detail columns on a shared vertical grid.
    float headY=cy+chipH+2*s;
    g.captionY=cy+chipH+54*s;
    Gdiplus::Font small(L"Microsoft YaHei UI",10.5f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
    Gdiplus::Font tiny(L"Microsoft YaHei UI",10.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
    float left=pad+30*s, top=g.captionY+33*s, bottom=212*s;
    float plotW=right-left, plotH=bottom-top;
    g.plot.l=left; g.plot.t=top; g.plot.r=right; g.plot.b=bottom;
    FillRound(gfx,pad,g.captionY-2*s,(float)W-2*pad,27*s,7*s,WithAlphaA(CatAccent(light),14));
    StrokeRound(gfx,pad+0.5f*s,g.captionY-1.5f*s,(float)W-2*pad-1*s,26*s,7*s,WithAlphaA(CatBorder(light),90),0.75f*s);
    // hover caption
    if(g.hover && g.drawCaption) {
        int idx=HoverIndex();
        std::wstring cap;
        if(idx>=0) cap=FormatTime(g.visible[idx].ms,L"%02d-%02d %02d:%02d",true)+L" · "+std::to_wstring(g.visible[idx].percent)+L"%";
        else if(hasData) cap=L"此时段无记录";
        if(!cap.empty()) Text(gfx,cap,small,right,g.captionY,idx>=0?WithAlphaA(CatText(light),235):WithAlphaA(CatSubtext(light),225),Gdiplus::StringAlignmentFar);
    }
    // grid + y labels
    Gdiplus::Pen gridPen(Gp(WithAlphaA(CatBorder(light),110)),1.0f*s);
    for(int i=0;i<=4;i++) {
        int pct=(4-i)*25;
        float y=top+plotH*i/4.0f;
        if(i<4) gfx.DrawLine(&gridPen,left,y,right,y);
        Text(gfx,std::to_wstring(pct),tiny,left-5*s,y-4*s,CatSubtext(light),Gdiplus::StringAlignmentFar);
    }
    // x labels
    long long span=std::max(1LL,g.rangeEnd-g.rangeStart);
    bool withDate=g.tab>=2;
    for(int i=0;i<=4;i++) {
        long long t=g.rangeStart+span*i/4;
        float x=left+plotW*i/4.0f;
        Gdiplus::StringAlignment al=i==0?Gdiplus::StringAlignmentNear:(i==4?Gdiplus::StringAlignmentFar:Gdiplus::StringAlignmentCenter);
        std::wstring label=g.tab==1?(i==0?L"昨日":i==4?L"现在":TimeLabel(t,false)):TimeLabel(t,withDate);
        Text(gfx,label,tiny,x,bottom+4*s,CatSubtext(light),al);
    }
    // curve
    Color green=CatGreen(light);
    if(hasData) {
        auto X=[&](long long t) -> float { return (float)(left+(double)(t-g.rangeStart)/(double)span*plotW); };
        auto Y=[&](int pct) -> float { return (float)(bottom-(double)pct/100.0*plotH); };
        size_t i=0, n=g.visible.size();
        while(i<n) {
            size_t j=ConnectedSegmentEnd(g.visible,i);
            if(j-i>=2) {
                std::vector<Gdiplus::PointF> poly;
                for(size_t k=i;k<j;k++) poly.push_back(Gdiplus::PointF(X(g.visible[k].ms),Y(g.visible[k].percent)));
                {
                    Gdiplus::GraphicsPath area;
                    std::vector<Gdiplus::PointF> ap=poly;
                    ap.push_back(Gdiplus::PointF(poly.back().X,bottom));
                    ap.push_back(Gdiplus::PointF(poly.front().X,bottom));
                    area.AddLines(ap.data(),(INT)ap.size()); area.CloseFigure();
                    Gdiplus::SolidBrush fill(Gp(WithAlphaA(identity,14)));
                    gfx.FillPath(&fill,&area);
                }
                for(size_t k=i+1;k<j;k++) {
                    bool chg=Charging(g.visible[k-1])||Charging(g.visible[k]);
                    Gdiplus::Pen pen(Gp(chg?green:identity),2.0f*s);
                    pen.SetStartCap(Gdiplus::LineCapRound); pen.SetEndCap(Gdiplus::LineCapRound);
                    gfx.DrawLine(&pen,X(g.visible[k-1].ms),Y(g.visible[k-1].percent),X(g.visible[k].ms),Y(g.visible[k].percent));
                }
            }
            i=j;
        }
        {
            HPoint const& last=g.visible.back();
            float lx=X(last.ms), ly=Y(last.percent);
            Gdiplus::SolidBrush dot(Gp(Charging(last)?green:identity));
            float r=3.0f*s;
            gfx.FillEllipse(&dot,lx-r,ly-r,r*2,r*2);
        }
    } else {
        std::wstring msg=DisplayName().empty()||g.selName.empty()?L"还没有电量记录":L"记录还太少";
        Text(gfx,msg,small,(left+right)/2.0f,(top+bottom)/2.0f-12*s,CatSubtext(light),Gdiplus::StringAlignmentCenter);
        Text(gfx,L"数据从开启记录后开始积累",tiny,(left+right)/2.0f,(top+bottom)/2.0f+3*s,WithAlphaA(CatSubtext(light),215),Gdiplus::StringAlignmentCenter);
    }
    // Keep the current battery value close to the "now" page's hero size. The
    // selected range summary shares a fixed right edge for all three lines.
    HDevice const* dev=nullptr;
    int si=SelectedIndex(); if(si>=0) dev=&g.devices[si];
    float maxW=(float)W-2*pad;
    Gdiplus::Font metric(L"Segoe UI",40.0f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
    Gdiplus::Font unit(L"Segoe UI",15.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
    Gdiplus::Font rangeLabel(L"Microsoft YaHei UI",10.0f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
    Gdiplus::Font deltaFont(L"Microsoft YaHei UI",12.5f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
    if(hasData) {
        int a=g.visible.front().percent, b=g.visible.back().percent, d=b-a;
        std::wstring current=std::to_wstring(b);
        std::wstring delta=d<0?L"掉 "+std::to_wstring(-d)+L"%":d>0?L"升 "+std::to_wstring(d)+L"%":L"持平";
        bool warnYellow=b>10 && b<=20, warnRed=b<=10;
        Color valueColor=warnRed?CatCritInk(light):warnYellow?CatWarnInk(light):identity;
        Text(gfx,current,metric,pad,headY-2*s,valueColor);
        float currentW=Width(gfx,current,metric);
        Text(gfx,L"%",unit,pad+currentW+5*s,headY+22*s,CatSubtext(light));
        float summaryRight=right;
        std::wstring label=g.tab==1?L"24 小时变化":g.tab==2?L"7 天变化":L"30 天变化";
        Text(gfx,label,rangeLabel,summaryRight,headY+10*s,CatSubtext(light),Gdiplus::StringAlignmentFar);
        Color deltaColor=d>0?CatGreen(light):CatSubtext(light);
        Text(gfx,delta,deltaFont,summaryRight,headY+27*s,deltaColor,Gdiplus::StringAlignmentFar);
    } else {
        Gdiplus::Font emptyFont(L"Microsoft YaHei UI",18.0f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
        Text(gfx,L"记录还太少",emptyFont,pad,headY,CatSubtext(light));
    }
    // Equal-width stacked columns align both labels and values independently.
    if(!g.hover) {
        Gdiplus::Font label(L"Microsoft YaHei UI",9.5f*s,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
        Gdiplus::Font value(L"Microsoft YaHei UI",11.0f*s,Gdiplus::FontStyleBold,Gdiplus::UnitPixel);
        std::wstring charge=dev?LastChargeText(*dev):std::wstring(L"暂无");
        std::wstring eta=dev?EtaText(*dev,nowMs):std::wstring(L"数据不足");
        float half=maxW*0.5f, colInset=10*s, colW=half-2*colInset, rightCol=pad+half+colInset;
        charge=Ellipsize(gfx,charge,value,colW);
        eta=Ellipsize(gfx,eta,value,colW);
        Text(gfx,L"最近充电",label,pad+colInset,g.captionY,CatSubtext(light));
        Text(gfx,charge,value,pad+colInset,g.captionY+12*s,CatText(light));
        Text(gfx,L"续航",label,rightCol,g.captionY,CatSubtext(light));
        Text(gfx,eta,value,rightCol,g.captionY+12*s,CatText(light));
        Gdiplus::Pen divider(Gp(WithAlphaA(CatBorder(light),120)),0.75f*s);
        gfx.DrawLine(&divider,pad+half,g.captionY+3*s,pad+half,g.captionY+22*s);
    }
}

inline void Paint(HDC hdc, int W, int H, float ox=0.0f, float oy=0.0f) {
    double s=g.dpi/96.0; float sf=(float)s;
    bool light=g.snapLight; bool gaming=g.snap.reserved!=0;
    bool warnYellow=g.snap.percent>10 && g.snap.percent<=20, warnRed=g.snap.percent<=10;
    Gdiplus::Graphics gfx(hdc);
    // Partial repaint (e.g. the hover caption strip) renders the same card into
    // a smaller bitmap shifted by the invalidated region's origin, so only that
    // strip of pixels is actually rasterised.
    if(ox!=0.0f || oy!=0.0f) gfx.TranslateTransform(ox,oy);
    gfx.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
    gfx.SetTextRenderingHint(Gdiplus::TextRenderingHintAntiAliasGridFit);
    // card body (dark uses the Surface→Scrim gradient, light stays flat)
    float radius=12.0f*sf;
    Gdiplus::GraphicsPath body; RoundPath(body,0,0,(float)W,(float)H,radius);
    if(light) { Gdiplus::SolidBrush b(Gp(CatSurface(true))); gfx.FillPath(&b,&body); }
    else {
        Gdiplus::LinearGradientBrush lg(Gdiplus::Point(0,0),Gdiplus::Point(0,H),Gp(CatSurface(false)),Gp(CatScrim(false)));
        gfx.FillPath(&lg,&body);
    }
    int edgeA=gaming?(light?210:255):(light?0:90);
    if(warnYellow||warnRed) edgeA=200;
    if(light && !gaming) edgeA=0;
    if(edgeA>0) {
        Color edge=light&&gaming?CatMauve(true):(warnYellow?CatYellow(light):(warnRed?CatRed(light):(gaming?CatMauve(light):CatSapphire(light))));
        Gdiplus::Pen pen(Gp(WithAlphaA(edge,edgeA)),1.0f);
        gfx.DrawPath(&pen,&body);
    }
    float pad=16.0f*sf;
    if(!g.trendOpen) PaintNow(gfx,sf,pad,W,H,light);
    else PaintChart(gfx,sf,pad,W,H,light);
}

// Index of the sample nearest to the cursor inside the hover tolerance, or -1.
inline int HoverIndex() {
    long long span=g.rangeEnd-g.rangeStart;
    if(span<=0 || g.visible.empty()) return -1;
    long long tol=span/120;
    long long bestDist=tol+1; int best=-1;
    for(size_t i=0;i<g.visible.size();i++) {
        long long d=g.visible[i].ms-g.hoverT; if(d<0) d=-d;
        if(d<bestDist) { bestDist=d; best=(int)i; }
    }
    return best;
}
// Draw only the hover caption line on top of the cached card bitmap. Called
// on caption-strip repaints so moving the mouse over the curve never re-runs
// the full card paint (curves, grid, text metrics).
inline void DrawCaption(HDC hdc, RECT clip) {
    if(!g.hover || g.tab==0) return;
    double s=g.dpi/96.0; float sf=(float)s;
    bool light=g.snapLight;
    int W=g.w;
    Gdiplus::Graphics gfx(hdc);
    gfx.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
    gfx.SetTextRenderingHint(Gdiplus::TextRenderingHintAntiAliasGridFit);
    if(clip.right>clip.left && clip.bottom>clip.top)
        gfx.SetClip(Gdiplus::RectF((float)clip.left,(float)clip.top,(float)(clip.right-clip.left),(float)(clip.bottom-clip.top)));
    bool hasData=g.visible.size()>=2;
    int idx=HoverIndex();
    std::wstring cap;
    if(idx>=0) cap=FormatTime(g.visible[idx].ms,L"%02d-%02d %02d:%02d",true)+L" · "+std::to_wstring(g.visible[idx].percent)+L"%";
    else if(hasData) cap=L"此时段无记录";
    if(cap.empty()) return;
    Gdiplus::Font small(L"Microsoft YaHei UI",10.0f*sf,Gdiplus::FontStyleRegular,Gdiplus::UnitPixel);
    float right=(float)W-16.0f*sf;
    Text(gfx,cap,small,right,g.captionY,idx>=0?WithAlphaA(CatText(light),235):WithAlphaA(CatSubtext(light),225),Gdiplus::StringAlignmentFar);
}
// Hover guide: a thin vertical line through the nearest sample plus a ringed
// dot on it, so the caption number can be matched to a point on the curve.
inline void DrawGuide(HDC hdc, RECT clip) {
    if(!g.hover || g.tab==0) return;
    int idx=HoverIndex(); if(idx<0) return;
    double s=g.dpi/96.0; float sf=(float)s;
    bool light=g.snapLight;
    Gdiplus::Graphics gfx(hdc);
    gfx.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
    if(clip.right>clip.left && clip.bottom>clip.top)
        gfx.SetClip(Gdiplus::RectF((float)clip.left,(float)clip.top,(float)(clip.right-clip.left),(float)(clip.bottom-clip.top)));
    long long span=g.rangeEnd-g.rangeStart; if(span<=0) return;
    float plotW=g.plot.r-g.plot.l, plotH=g.plot.b-g.plot.t;
    HPoint const& pt=g.visible[idx];
    float fx=(float)((double)(pt.ms-g.rangeStart)/(double)span);
    float px=g.plot.l+fx*plotW;
    float py=g.plot.b-(float)pt.percent/100.0f*plotH;
    Color identity=CatIdentity(SelectedGaming(),light);
    Color dotCol=Charging(pt)?CatGreen(light):identity;
    Gdiplus::Pen pen(Gp(WithAlphaA(dotCol,110)),1.0f*sf);
    gfx.DrawLine(&pen,px,g.plot.t,px,g.plot.b);
    Gdiplus::SolidBrush halo(Gp(CatSurface(light)));
    float r=5.0f*sf; gfx.FillEllipse(&halo,px-r,py-r,r*2,r*2);
    Gdiplus::SolidBrush dot(Gp(dotCol));
    float rd=3.2f*sf; gfx.FillEllipse(&dot,px-rd,py-rd,rd*2,rd*2);
}

// ---- state machine -----------------------------------------------------------
inline void DoShow(ULONGLONG now);
inline void ShowNow(HWND h,UINT msg,WPARAM wp,LPARAM lp);
inline void ApplyGeometry(HWND h, int dpi, RECT pill) {
    int w,hg; SizeForTab(g.tab,dpi,w,hg);
    RECT r=PlaceRect(w,hg,pill,dpi);
    g.w=w; g.h=hg; g.rect=r;
    SetWindowPos(h,HWND_TOPMOST,r.left,r.top,w,hg,SWP_NOACTIVATE|SWP_NOOWNERZORDER);
    HRGN rgn=CreateRoundRectRgn(0,0,w+1,hg+1,(int)std::lround(24.0*dpi/96.0),(int)std::lround(24.0*dpi/96.0));
    SetWindowRgn(h,rgn,TRUE);
}
inline void DoShow(ULONGLONG now) {
    Snapshot snap; bool light; RECT pill; int dpi=96;
    { std::lock_guard<std::mutex> lk(g.lock); if(!g.hasPending) return; snap=g.pending; light=g.pendingLight; pill=g.pill; dpi=g.dpi; }
    g.dpi=dpi;
    g.snap=snap; g.snapLight=light;
    RefreshHistory();
    g.trendOpen=false;
    g.tab=(g.lastTab>=1 && g.lastTab<=3)?g.lastTab:2;
    g.hover=false; g.hoverTab=-1; g.hoverRange=-1; g.hoverChip=-1; g.hoverEntry=false; g.hoverBack=false; g.tabFadeStart=0;
    g.selName=DisplayName();
    bool found=false; for(auto& d:g.devices) if(d.name==g.selName) found=true;
    if(!found) g.selName=g.devices.empty()?L"":g.devices[0].name;
    g.phase=1; g.fadeStart=now; g.alpha=0;
    g.lastSig=Signature();
    // The tracking timer was stopped while the card was hidden; restart it so
    // the keep-region check runs again while the card is on screen.
    if(!g.trackOn) { g.trackOn=true; SetTimer(g.hwnd,TimerTrack,80,nullptr); }
    ApplyGeometry(g.hwnd,g.dpi,pill);
    SetLayeredWindowAttributes(g.hwnd,0,0,LWA_ALPHA);
    g.shownFlag.store(true);
    ShowWindow(g.hwnd,SW_SHOWNOACTIVATE);
    InvalidateRect(g.hwnd,nullptr,FALSE);
    SetTimer(g.hwnd,TimerFade,16,nullptr);
    g.shows++;
    wchar_t b[96]; _snwprintf_s(b,96,_TRUNCATE,L"visible view=now w=%d h=%d",g.w,g.h);
    SetDiag(b);
    WorkerDiag(L"card-shown");
}
inline void HideInstant(HWND h) {
    KillTimer(h,TimerFade);
    if(g.phase!=0) { ShowWindow(h,SW_HIDE); }
    g.shownFlag.store(false);
    g.phase=0; g.hover=false; g.hoverTab=-1; g.alpha=0; g.tabFadeStart=0;
    g.enterTick.store(0);
    g.cooldownUntil=GetTickCount64()+CooldownMs;
    SetDiag(L"hidden");
}
inline void StartFadeOut(ULONGLONG now) {
    if(g.phase!=1) return;
    g.phase=2; g.fadeStart=now; g.tabFadeStart=0;
    SetTimer(g.hwnd,TimerFade,16,nullptr);
}
inline void Tick() {
    g.trackTicks++;
    ULONGLONG now=GetTickCount64();
    POINT p{}; GetCursorPos(&p);
    RECT pill{}; bool pillValid;
    { std::lock_guard<std::mutex> lk(g.lock); pill=g.pill; pillValid=g.pillValid; }
    bool inPill=pillValid && PtInRect(&pill,p);
    // Own hover detection: poll the cursor against the pill's screen rect. This
    // does not depend on XAML pointer events (which synthetic input never
    // raises) and matches how the tracker in razer-taskbar works.
    if(inPill) {
        if(!g.wasInPill) { g.wasInPill=true; g.enterTick.store(now); }
    } else {
        g.wasInPill=false; g.enterTick.store(0);
    }
    if(g.phase==0) {
        ULONGLONG armed=g.enterTick.load();
        if(!g_menu.visible && armed && now>=armed && now-armed>=(ULONGLONG)HoverDelayMs && inPill && now>=g.cooldownUntil) DoShow(now);
    } else if(g.phase==1) {
        if(g_menu.visible || !InKeep(p,pill,g.rect)) StartFadeOut(now);
        else if(GetAsyncKeyState(VK_ESCAPE)&0x8000) HideInstant(g.hwnd);
        else if(!PtInRect(&g.rect,p) && (g.hover || g.hoverRange!=-1 || g.hoverChip!=-1 || g.hoverEntry || g.hoverBack)) {
            // Pointer jumped off the card (e.g. back to the pill): clear hover
            // visuals so no stale guide line / highlight stays behind.
            g.hover=false; g.hoverRange=-1; g.hoverChip=-1; g.hoverEntry=false; g.hoverBack=false;
            if(g.hwnd) InvalidateRect(g.hwnd,nullptr,FALSE);
        }
    }
}
inline void FadeTick() {
    ULONGLONG now=GetTickCount64();
    if(g.phase==1) {
        // Short content fade after a tab switch: alpha ramps TabFadeFrom -> 255
        // without moving anything. Takes precedence over the show fade-in.
        if(g.tabFadeStart!=0) {
            double tf=(now>=g.tabFadeStart)?(now-g.tabFadeStart)/(double)TabFadeMs:1.0; if(tf>1.0) tf=1.0;
            int a=(int)(TabFadeFrom+(255-TabFadeFrom)*tf);
            if(a!=g.alpha) { g.alpha=a; SetLayeredWindowAttributes(g.hwnd,0,(BYTE)a,LWA_ALPHA); }
            if(tf>=1.0) { g.tabFadeStart=0; KillTimer(g.hwnd,TimerFade); }
            return;
        }
        double t=(now>=g.fadeStart)?(now-g.fadeStart)/(double)FadeInMs:1.0; if(t>1.0) t=1.0;
        int a=(int)(255.0*t);
        if(a!=g.alpha) { g.alpha=a; SetLayeredWindowAttributes(g.hwnd,0,(BYTE)a,LWA_ALPHA); }
        if(t>=1.0) KillTimer(g.hwnd,TimerFade);
    } else if(g.phase==2) {
        double t=(now>=g.fadeStart)?(now-g.fadeStart)/(double)FadeOutMs:1.0; if(t>1.0) t=1.0;
        int a=(int)(255.0*(1.0-t)); if(a<0) a=0;
        if(a!=g.alpha) { g.alpha=a; SetLayeredWindowAttributes(g.hwnd,0,(BYTE)a,LWA_ALPHA); }
        if(t>=1.0) { KillTimer(g.hwnd,TimerFade); ShowWindow(g.hwnd,SW_HIDE); g.shownFlag.store(false); g.phase=0; g.hover=false; g.hoverTab=-1; g.cooldownUntil=now+CooldownMs; SetDiag(L"hidden"); }
    }
}
// Short alpha fade used when the card content changes (range switch, entering
// or leaving the trend view). No movement, only the layered-window alpha.
inline void StartContentFade() {
    if(g.phase==1) {
        g.tabFadeStart=GetTickCount64(); g.alpha=TabFadeFrom;
        SetLayeredWindowAttributes(g.hwnd,0,(BYTE)g.alpha,LWA_ALPHA);
        SetTimer(g.hwnd,TimerFade,16,nullptr);
    }
}
inline void OnTab(int tab) { // switch the trend time range (only inside the trend view)
    if(!g.trendOpen || tab<1 || tab>3 || tab==g.tab) return;
    g.tab=tab; g.lastTab=tab; g.hover=false; g.hoverRange=-1;
    g.suppressHover=true; GetCursorPos(&g.suppressAt);
    g.lastSig=Signature();
    InvalidateRect(g.hwnd,nullptr,FALSE);
    StartContentFade();
    wchar_t b[96]; _snwprintf_s(b,96,_TRUNCATE,L"visible trend=%d w=%d h=%d",g.tab,g.w,g.h);
    SetDiag(b);
}
inline void OpenTrend() {
    g.trendOpen=true;
    g.tab=(g.lastTab>=1 && g.lastTab<=3)?g.lastTab:2;
    g.hover=false; g.hoverTab=-1; g.hoverRange=-1; g.hoverChip=-1; g.hoverEntry=false; g.hoverBack=false;
    g.suppressHover=true; GetCursorPos(&g.suppressAt);
    g.lastSig=Signature();
    InvalidateRect(g.hwnd,nullptr,FALSE);
    StartContentFade();
    wchar_t b[96]; _snwprintf_s(b,96,_TRUNCATE,L"visible trend=%d w=%d h=%d",g.tab,g.w,g.h);
    SetDiag(b);
}
inline void CloseTrend() {
    g.trendOpen=false;
    g.hover=false; g.hoverTab=-1; g.hoverRange=-1; g.hoverChip=-1; g.hoverEntry=false; g.hoverBack=false;
    g.suppressHover=true; GetCursorPos(&g.suppressAt);
    g.lastSig=Signature();
    InvalidateRect(g.hwnd,nullptr,FALSE);
    StartContentFade();
    wchar_t b[96]; _snwprintf_s(b,96,_TRUNCATE,L"visible view=now w=%d h=%d",g.w,g.h);
    SetDiag(b);
}
inline void OnChip(int index) {
    if(index<0 || index>=(int)g.devices.size()) return;
    if(g.devices[index].name==g.selName) return;
    g.selName=g.devices[index].name; g.hover=false; g.hoverChip=-1;
    g.suppressHover=true; GetCursorPos(&g.suppressAt);
    g.lastSig=Signature();
    InvalidateRect(g.hwnd,nullptr,FALSE);
}
// Hovering the curve only changes the one caption line near the top-right.
// Repainting that strip instead of the whole card keeps mouse movement smooth:
// the curve, grid and summary are all static while the pointer sweeps.
inline void InvalidateCaption(HWND h) {
    double s=g.dpi/96.0;
    int pad=(int)(16.0*s);
    if(g.captionY<=0.0f) { InvalidateRect(h,nullptr,FALSE); return; }
    int top=(int)g.captionY;
    int bottom=(int)(g.plot.b+2.0*s);
    if(bottom<=top+8) bottom=(int)(g.captionY+16.0*s);
    RECT r{pad,top,g.w-pad,bottom};
    InvalidateRect(h,&r,FALSE);
}

inline LRESULT CALLBACK CardProc(HWND h,UINT msg,WPARAM wp,LPARAM lp) {
    switch(msg) {
    case WM_ERASEBKGND: return 1;
    case WM_PAINT: {
        PAINTSTRUCT ps; HDC dc=BeginPaint(h,&ps);
        RECT rc{}; GetClientRect(h,&rc);
        if(rc.right>0 && rc.bottom>0) {
            g.paints++;
            // g.visible for the chart page is derived here so the hover hit test
            // and the painter share one filtered sequence.
            if(g.tab>0) {
                long long now=NowWallMs();
                long long span=g.tab==1?DayMs:(g.tab==2?7*DayMs:30*DayMs);
                g.rangeEnd=now; g.rangeStart=now-span;
                g.visible.clear();
                int si=SelectedIndex();
                if(si>=0) {
                    for(auto& pt:g.devices[si].points) if(pt.ms>=g.rangeStart && pt.ms<=g.rangeEnd+60000) g.visible.push_back(pt);
                }
            }
            if(!g.trendOpen) {
                // now card: the displayed device's last 24 hours feed the preview
                long long now=NowWallMs();
                g.mini.clear();
                HDevice const* d=DeviceByName(DisplayName());
                if(d) for(auto& pt:d->points) if(pt.ms>=now-DayMs && pt.ms<=now+60000) g.mini.push_back(pt);
            }
            // Full paints render the card once into a cached bitmap. Caption
            // strip repaints then only blit that strip from the cache and draw
            // the one caption line on top: moving the mouse over the curve no
            // longer re-runs the full card paint.
            RECT pr=ps.rcPaint;
            bool partial=(pr.left>rc.left || pr.top>rc.top || pr.right<rc.right || pr.bottom<rc.bottom)
                && pr.right>pr.left && pr.bottom>pr.top;
            bool haveCache=(g.cacheDc && g.cacheW==rc.right && g.cacheH==rc.bottom);
            if(partial && haveCache) {
                int pw=pr.right-pr.left, ph=pr.bottom-pr.top;
                BitBlt(dc,pr.left,pr.top,pw,ph,g.cacheDc,pr.left,pr.top,SRCCOPY);
                DrawCaption(dc,pr);
                DrawGuide(dc,pr);
            } else {
                if(g.cacheDc && (g.cacheW!=rc.right || g.cacheH!=rc.bottom)) {
                    SelectObject(g.cacheDc,g.cacheOld); DeleteDC(g.cacheDc); DeleteObject(g.cacheBmp);
                    g.cacheDc=nullptr; g.cacheBmp=nullptr; g.cacheOld=nullptr;
                }
                if(!g.cacheDc) {
                    g.cacheDc=CreateCompatibleDC(dc);
                    g.cacheBmp=CreateCompatibleBitmap(dc,rc.right,rc.bottom);
                    g.cacheOld=SelectObject(g.cacheDc,g.cacheBmp); // stays selected for the cache's lifetime
                    g.cacheW=rc.right; g.cacheH=rc.bottom;
                }
                g.drawCaption=false;
                Paint(g.cacheDc,rc.right,rc.bottom);
                g.drawCaption=true;
                BitBlt(dc,0,0,rc.right,rc.bottom,g.cacheDc,0,0,SRCCOPY);
                if(g.tab>0 && g.hover) { DrawCaption(dc,rc); DrawGuide(dc,rc); }
            }
        }
        EndPaint(h,&ps); return 0;
    }
    case WM_APP+11: { // publish: adopt the pending snapshot, repaint only on change
        bool changed=false;
        {
            std::lock_guard<std::mutex> lk(g.lock);
            if(g.hasPending) {
                g.snap=g.pending; g.snapLight=g.pendingLight; changed=true;
            }
        }
        if(changed) {
            // Only touch history while the card is on screen. When it is hidden
            // the snapshot is still adopted (cheap), but the 1 MB history
            // mapping is left alone so the card thread does no work between
            // shows.
            if(g.phase==1) {
                RefreshHistory();
                uint64_t sig=Signature();
                if(sig!=g.lastSig) { g.lastSig=sig; InvalidateRect(h,nullptr,FALSE); }
            }
        }
        return 0;
    }
    case WM_APP+12: return 0;
    case WM_APP+13: HideInstant(h); return 0;
    case WM_APP+14: // owner/view gone: destroy this window and end the thread
        KillTimer(h,TimerTrack); KillTimer(h,TimerFade);
        g.phase=0; g.hover=false; g.wasInPill=false; g.enterTick.store(0); g.shownFlag.store(false);
        if(g.cacheDc) { SelectObject(g.cacheDc,g.cacheOld); DeleteDC(g.cacheDc); DeleteObject(g.cacheBmp); g.cacheDc=nullptr; g.cacheBmp=nullptr; g.cacheOld=nullptr; }
        g.hwnd=nullptr; InterlockedExchange(reinterpret_cast<volatile LONG*>(&g.threadId),0);
        DestroyWindow(h);
        return 0;
    case WM_TIMER:
        if(wp==TimerTrack) { Tick(); return 0; }
        if(wp==TimerFade) { FadeTick(); return 0; }
        return 0;
    case WM_LBUTTONUP: {
        POINT pt{GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};
        float mx=(float)pt.x, my=(float)pt.y;
        if(!g.trendOpen) {
            if(g.trendEntry.has(mx,my)) OpenTrend();
            return 0;
        }
        if(g.backRect.has(mx,my)) { CloseTrend(); return 0; }
        for(size_t i=0;i<g.rangeRects.size();i++) if(g.rangeRects[i].has(mx,my)) { OnTab((int)i+1); return 0; }
        for(size_t i=0;i<g.chipRects.size();i++) if(g.chipRects[i].has(mx,my)) { OnChip((int)i); return 0; }
        return 0;
    }
    case WM_MOUSEWHEEL: {
        if(!g.trendOpen) return 0;
        int delta=GET_WHEEL_DELTA_WPARAM(wp);
        if(delta==0) return 0;
        int step=delta>0?-1:1;
        int idx=g.tab-1; idx=(idx+step+3)%3;
        OnTab(idx+1);
        return 0;
    }
    case WM_MOUSEMOVE: {
        if(g.suppressHover) {
            POINT sp{}; GetCursorPos(&sp);
            if(sp.x==g.suppressAt.x && sp.y==g.suppressAt.y) return 0;
            g.suppressHover=false;
        }
        float mx=(float)GET_X_LPARAM(lp), my=(float)GET_Y_LPARAM(lp);
        if(!g.trendOpen) {
            bool he=g.trendEntry.has(mx,my);
            if(he!=g.hoverEntry) { g.hoverEntry=he; InvalidateRect(h,nullptr,FALSE); }
            return 0;
        }
        int hr=-1;
        for(size_t i=0;i<g.rangeRects.size();i++) if(g.rangeRects[i].has(mx,my)) { hr=(int)i; break; }
        int hc=-1;
        for(size_t i=0;i<g.chipRects.size();i++) if(g.chipRects[i].has(mx,my)) { hc=(int)i; break; }
        bool hb=g.backRect.has(mx,my);
        if(hr!=g.hoverRange || hc!=g.hoverChip || hb!=g.hoverBack) {
            g.hoverRange=hr; g.hoverChip=hc; g.hoverBack=hb;
            InvalidateRect(h,nullptr,FALSE);
        }
        if(g.plot.l<g.plot.r) {
            bool inside=mx>=g.plot.l && mx<g.plot.r && my>=g.plot.t && my<g.plot.b;
            long long t=0; if(inside) { double frac=(mx-g.plot.l)/(g.plot.r-g.plot.l); t=g.rangeStart+(long long)(frac*(double)(g.rangeEnd-g.rangeStart)); }
            // Entering/leaving swaps the row under the headline, so it needs a
            // full repaint; sweeping inside the plot stays a strip repaint.
            if(inside!=g.hover) { g.hover=inside; g.hoverT=t; InvalidateRect(h,nullptr,FALSE); }
            else if(inside && t!=g.hoverT) { g.hoverT=t; InvalidateCaption(h); }
        } else if(g.hover) { g.hover=false; InvalidateCaption(h); }
        return 0;
    }
    case WM_MOUSELEAVE:
        if(g.hover) { g.hover=false; InvalidateRect(h,nullptr,FALSE); }
        if(g.hoverTab!=-1 || g.hoverRange!=-1 || g.hoverChip!=-1 || g.hoverEntry || g.hoverBack) {
            g.hoverTab=-1; g.hoverRange=-1; g.hoverChip=-1; g.hoverEntry=false; g.hoverBack=false;
            InvalidateRect(h,nullptr,FALSE);
        }
        return 0;
    case WM_SETCURSOR: {
        if(LOWORD(lp)==HTCLIENT) {
            POINT cp{}; GetCursorPos(&cp); ScreenToClient(h,&cp);
            float mx=(float)cp.x, my=(float)cp.y;
            bool hand=false;
            if(!g.trendOpen) hand=g.trendEntry.has(mx,my);
            else {
                if(g.backRect.has(mx,my)) hand=true;
                for(size_t i=0;i<g.rangeRects.size() && !hand;i++) if(g.rangeRects[i].has(mx,my)) hand=true;
                for(size_t i=0;i<g.chipRects.size() && !hand;i++) if(g.chipRects[i].has(mx,my)) hand=true;
            }
            if(hand) { SetCursor(LoadCursorW(nullptr,IDC_HAND)); return TRUE; }
        }
        break;
    }
    case WM_MOUSEACTIVATE: return MA_NOACTIVATE;
    case WM_DESTROY: PostQuitMessage(0); return 0;
    }
    return DefWindowProcW(h,msg,wp,lp);
}
inline DWORD WINAPI CardThread(void*) {
    ULONG_PTR token=0; Gdiplus::GdiplusStartupInput input;
    Gdiplus::GdiplusStartup(&token,&input,nullptr);
    WNDCLASSEXW wc{}; wc.cbSize=sizeof(wc); wc.lpfnWndProc=CardProc; wc.hInstance=g_instance;
    wc.hCursor=LoadCursorW(nullptr,IDC_ARROW); wc.lpszClassName=L"MouseBatteryOwnedCard";
    RegisterClassExW(&wc);
    HWND h=CreateWindowExW(WS_EX_TOOLWINDOW|WS_EX_TOPMOST|WS_EX_NOACTIVATE|WS_EX_LAYERED,
        L"MouseBatteryOwnedCard",L"",WS_POPUP,0,0,10,10,nullptr,nullptr,g_instance,nullptr);
    if(!h) { WorkerDiag(L"card-window-failed"); if(g.ready) SetEvent(g.ready); return 1; }
    g.hwnd=h;
    g.trackOn=true;
    SetTimer(h,TimerTrack,80,nullptr);
    SetDiag(L"hidden");
    if(g.ready) SetEvent(g.ready);
    MSG msg;
    while(GetMessageW(&msg,nullptr,0,0)>0) { TranslateMessage(&msg); DispatchMessageW(&msg); }
    Gdiplus::GdiplusShutdown(token);
    return 0;
}
inline void EnsureThread() {
    if(g.threadId) return;
    g.ready=CreateEventW(nullptr,TRUE,FALSE,nullptr);
    HANDLE thread=CreateThread(nullptr,0,CardThread,nullptr,0,&g.threadId);
    if(thread) CloseHandle(thread);
    if(g.ready) WaitForSingleObject(g.ready,3000);
    if(g.ready) { CloseHandle(g.ready); g.ready=nullptr; }
}

// ---- XAML-side hooks (called on the Explorer UI thread) ----------------------
inline bool ComputePill(View& v, RECT& out, int& dpi) {
    HWND taskbar=TaskbarWindow(); if(!taskbar) return false;
    RECT tbr{}; if(!GetWindowRect(taskbar,&tbr)) return false;
    dpi=GetDpiForWindow(taskbar); if(dpi<=0) dpi=96;
    double scale=dpi/96.0;
    auto content=v.host.XamlRoot().Content(); if(!content) return false;
    auto point=v.host.TransformToVisual(content).TransformPoint({0,0});
    double w=v.host.ActualWidth(), h=v.host.ActualHeight();
    if(w<=0||h<=0) return false;
    out.left=(LONG)std::lround(tbr.left+point.X*scale);
    out.top=(LONG)std::lround(tbr.top+point.Y*scale);
    out.right=(LONG)std::lround(tbr.left+(point.X+w)*scale);
    out.bottom=(LONG)std::lround(tbr.top+(point.Y+h)*scale);
    return out.right>out.left && out.bottom>out.top;
}
inline void NotePill(View& v) {
    RECT r{}; int dpi=96;
    if(!ComputePill(v,r,dpi)) return;
    std::lock_guard<std::mutex> lk(g.lock);
    g.pill=r; g.dpi=dpi; g.pillValid=true;
}
inline void Publish(Snapshot const& s, bool light) {
    {
        std::lock_guard<std::mutex> lk(g.lock);
        g.pending=s; g.pendingLight=light; g.hasPending=true;
    }
    EnsureThread();
    // While the card is hidden it needs no wake-up: DoShow reads g.pending and
    // refreshes from it. This keeps the card thread completely idle between
    // shows instead of waking every 500 ms.
    if(g.hwnd && g.shownFlag.load()) PostMessageW(g.hwnd,MsgPublish,0,0);
}
inline void Reset() {
    g.enterTick.store(0);
    if(g.hwnd) PostMessageW(g.hwnd,MsgReset,0,0);
}
// Remove(): the taskbar view is going away (Explorer restart / detach). Hide
// the card at once AND tear the window/thread down, otherwise a stale module
// loaded into Explorer would keep polling the cursor and re-show an old card.
inline void Shutdown() {
    g.enterTick.store(0);
    g.wasInPill=false; g.phase=0;
    if(g.hwnd) PostMessageW(g.hwnd,MsgShutdown,0,0);
}
inline std::wstring DiagText() {
    std::wstring d=GetDiag();
    wchar_t b[96]; _snwprintf_s(b,96,_TRUNCATE,L" paints=%llu shows=%llu",g.paints,g.shows);
    return d+b;
}
} // namespace card
