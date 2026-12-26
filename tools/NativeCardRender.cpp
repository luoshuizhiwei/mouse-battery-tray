// Offline renderer for the owned hover card's painting code.
// It compiles the real native/TaskbarView.h (which includes OwnedCard.h), fills
// the card state with synthetic data and rasterises Paint() into PNG files.
// Nothing here touches Explorer, the shared mappings or the user's data.
#include <windows.h>
#include <string>
#include <vector>
#include <cmath>
#include <cstdio>
#include <cstring>
#include <cstdint>

// Symbols normally provided by NativeHost.cpp. They are declared before the
// header so its references resolve exactly as they do in the product build.
namespace { HMODULE g_instance=nullptr; }
void NativeLog(wchar_t const* format,...);
#include "TaskbarView.h"
void NativeLog(wchar_t const* format,...) { (void)format; }
void WorkerDiag(wchar_t const* step) { (void)step; }

namespace {

// Resolve the PNG encoder from the installed codecs instead of trusting the
// ImageFormatPNG constant (which resolved to a missing codec here).
bool PngClsid(CLSID* clsid) {
    UINT num=0,size=0;
    if(Gdiplus::GetImageEncodersSize(&num,&size)!=Gdiplus::Ok || size==0) return false;
    std::vector<BYTE> buf(size);
    Gdiplus::ImageCodecInfo* info=(Gdiplus::ImageCodecInfo*)buf.data();
    if(Gdiplus::GetImageEncoders(num,size,info)!=Gdiplus::Ok) return false;
    for(UINT i=0;i<num;i++) if(wcscmp(info[i].MimeType,L"image/png")==0) { *clsid=info[i].Clsid; return true; }
    return false;
}

void AddSeries(std::vector<card::HDevice>& devs,wchar_t const* key,wchar_t const* name,int variant,long long now,int flat) {
    card::HDevice d; d.key=key; d.name=name;
    if(flat>0) {
        // the user's real shape: a steady level, a point every 30 minutes
        for(int i=flat;i>=1;i--) d.points.push_back(card::HPoint{now-(long long)i*1800000LL,70,0});
        d.points.push_back(card::HPoint{now,70,0});
        devs.push_back(d); return;
    }
    long long start=now-30LL*24*3600*1000, step=3LL*3600*1000;
    long long gapStart=now-9*3600*1000, gapEnd=now-3*3600*1000;
    for(long long t=start;t<=now;t+=step) {
        double ageDays=(double)(t-start)/(24.0*3600*1000);
        double cycle=std::fmod(ageDays+(variant==0?0.0:1.7),4.2);
        int pct=(int)std::lround(100.0-(cycle/4.2)*92.0); if(pct<4) pct=4;
        int chg=cycle>3.75?1:0;
        if(t>=gapStart && t<gapEnd) continue;
        d.points.push_back(card::HPoint{t,pct,chg});
    }
    d.points.push_back(card::HPoint{now,variant==0?77:85,0});
    devs.push_back(d);
}

void AddEtaPoint(card::HDevice& d,long long ms,int percent,int charging=0) {
    d.points.push_back(card::HPoint{ms,percent,charging});
}
bool ExpectEta(char const* name,card::HDevice const& d,long long now,wchar_t const* expected) {
    std::wstring actual=card::EtaText(d,now);
    if(actual!=expected) {
        fprintf(stderr,"ETA test failed: %s\n",name);
        return false;
    }
    printf("PASS ETA %s\n",name);
    return true;
}
bool ExpectBool(char const* name,bool actual,bool expected) {
    if(actual!=expected) { fprintf(stderr,"Card math test failed: %s\n",name); return false; }
    printf("PASS card math %s\n",name);
    return true;
}
bool ExpectDelta(char const* name,card::HDevice const* d,long long now,long long window,int expected) {
    int delta=0; bool found=card::ChangeInWindow(d,now,window,delta);
    if(!found || delta!=expected) { fprintf(stderr,"Card math test failed: %s\n",name); return false; }
    printf("PASS card math %s\n",name);
    return true;
}
void Append16(std::vector<unsigned char>& bytes,uint16_t value) {
    bytes.push_back((unsigned char)value); bytes.push_back((unsigned char)(value>>8));
}
void Append32(std::vector<unsigned char>& bytes,uint32_t value) {
    for(int i=0;i<4;i++) bytes.push_back((unsigned char)(value>>(i*8)));
}
void Append64(std::vector<unsigned char>& bytes,uint64_t value) {
    for(int i=0;i<8;i++) bytes.push_back((unsigned char)(value>>(i*8)));
}
std::vector<unsigned char> EncodeHistory(uint32_t seq,std::vector<card::HDevice> const& devices) {
    std::vector<unsigned char> bytes;
    Append32(bytes,0x48495354u); Append32(bytes,seq); Append32(bytes,(uint32_t)devices.size()); Append32(bytes,0);
    for(auto const& d:devices) {
        Append16(bytes,(uint16_t)(d.key.size()*2));
        for(wchar_t c:d.key) Append16(bytes,(uint16_t)c);
        Append16(bytes,(uint16_t)(d.name.size()*2));
        for(wchar_t c:d.name) Append16(bytes,(uint16_t)c);
        Append32(bytes,(uint32_t)d.points.size());
        for(auto const& p:d.points) {
            Append64(bytes,(uint64_t)p.ms); Append16(bytes,(uint16_t)(int16_t)p.percent);
            bytes.push_back((unsigned char)p.charging);
        }
    }
    return bytes;
}
bool VerifyHistory() {
    bool ok=true;
    card::HDevice first; first.key=L"unit-a"; first.name=L"Mouse A";
    first.points.push_back(card::HPoint{2000,80,0}); first.points.push_back(card::HPoint{1000,82,1});
    card::HDevice second; second.key=L"unit-b"; second.name=L"Mouse B";
    second.points.push_back(card::HPoint{3000,55,0});
    auto valid=EncodeHistory(12,{first,second});
    std::vector<card::HDevice> parsed; uint32_t seq=0;
    bool decoded=card::DecodeHistory(valid.data(),valid.size(),12,parsed,seq);
    ok=ExpectBool("decodes multiple shared-history devices",decoded,true)&&ok;
    ok=ExpectBool("keeps sequence and sorts each device by time",seq==12 && parsed.size()==2 && parsed[0].points.size()==2 && parsed[0].points[0].ms==1000 && parsed[0].points[1].ms==2000,true)&&ok;
    auto empty=EncodeHistory(18,{});
    ok=ExpectBool("accepts an empty committed history",card::DecodeHistory(empty.data(),empty.size(),18,parsed,seq) && parsed.empty(),true)&&ok;

    auto wrongMagic=valid; wrongMagic[0]=0;
    ok=ExpectBool("rejects wrong shared-history magic",card::DecodeHistory(wrongMagic.data(),wrongMagic.size(),12,parsed,seq),false)&&ok;
    auto inProgress=EncodeHistory(13,{first,second});
    ok=ExpectBool("rejects an odd in-progress sequence",card::DecodeHistory(inProgress.data(),inProgress.size(),13,parsed,seq),false)&&ok;
    ok=ExpectBool("rejects a sequence mismatch",card::DecodeHistory(valid.data(),valid.size(),14,parsed,seq),false)&&ok;
    ok=ExpectBool("rejects a truncated header",card::DecodeHistory(valid.data(),15,12,parsed,seq),false)&&ok;
    ok=ExpectBool("rejects a truncated device payload",card::DecodeHistory(valid.data(),valid.size()-1,12,parsed,seq),false)&&ok;
    auto oddKeyLength=valid; oddKeyLength[16]=11; oddKeyLength[17]=0;
    ok=ExpectBool("rejects an odd UTF-16 key length",card::DecodeHistory(oddKeyLength.data(),oddKeyLength.size(),12,parsed,seq),false)&&ok;

    auto invalidPercent=EncodeHistory(20,{card::HDevice{L"unit-c",L"Mouse C",{card::HPoint{4000,101,0}}}});
    std::vector<card::HDevice> preserved{card::HDevice{L"preserved",L"Existing",{}}}; uint32_t preservedSeq=99;
    bool invalidAccepted=card::DecodeHistory(invalidPercent.data(),invalidPercent.size(),20,preserved,preservedSeq);
    ok=ExpectBool("rejects an out-of-range battery percentage",invalidAccepted,false)&&ok;
    ok=ExpectBool("invalid data leaves the prior snapshot untouched",preserved.size()==1 && preserved[0].key==L"preserved" && preservedSeq==99,true)&&ok;

    std::vector<card::HDevice> tooMany(5);
    for(size_t i=0;i<tooMany.size();i++) { tooMany[i].key=L"unit"+std::to_wstring(i); tooMany[i].name=L"Mouse"; }
    auto tooManyDevices=EncodeHistory(22,tooMany);
    ok=ExpectBool("rejects too many shared-history devices",card::DecodeHistory(tooManyDevices.data(),tooManyDevices.size(),22,parsed,seq),false)&&ok;
    card::HDevice maxPoints; maxPoints.key=L"unit-e"; maxPoints.name=L"Mouse E";
    for(int i=0;i<1500;i++) maxPoints.points.push_back(card::HPoint{i,70,0});
    auto atCap=EncodeHistory(24,{maxPoints});
    ok=ExpectBool("accepts the per-device point cap",card::DecodeHistory(atCap.data(),atCap.size(),24,parsed,seq) && parsed.size()==1 && parsed[0].points.size()==1500,true)&&ok;
    card::HDevice tooManyPoints; tooManyPoints.key=L"unit-d"; tooManyPoints.name=L"Mouse D";
    for(int i=0;i<1501;i++) tooManyPoints.points.push_back(card::HPoint{i,70,0});
    auto oversized=EncodeHistory(26,{tooManyPoints});
    ok=ExpectBool("rejects a point count above the supported cap",card::DecodeHistory(oversized.data(),oversized.size(),26,parsed,seq),false)&&ok;
    return ok;
}
bool VerifySegments() {
    long long t=1000000000LL;
    std::vector<card::HPoint> pts{
        {t,80,0},{t+3600000,75,0},{t+2*3600000,76,0},{t+6*3600000,70,0},
        {t+10*3600000+1,66,0},{t+11*3600000,35,0},{t+12*3600000,34,0},
        {t+12*3600000,30,0},{t+13*3600000,28,0}
    };
    bool ok=true;
    ok=ExpectBool("segment includes the exact four-hour gap boundary",card::ConnectedSegmentEnd(pts,0)==4,true)&&ok;
    ok=ExpectBool("segment breaks just beyond the gap boundary",card::ConnectedSegmentEnd(pts,4)==5,true)&&ok;
    ok=ExpectBool("segment breaks above the jump threshold then resumes",card::ConnectedSegmentEnd(pts,5)==7,true)&&ok;
    ok=ExpectBool("segment breaks on duplicate timestamps",card::ConnectedSegmentEnd(pts,7)==9,true)&&ok;
    ok=ExpectBool("segment end at input size stays bounded",card::ConnectedSegmentEnd(pts,pts.size())==pts.size(),true)&&ok;
    return ok;
}
bool VerifyCardMath() {
    long long now=card::NowWallMs();
    bool ok=true;
    card::HPoint a{now-3600000,75,0}, b{now,50,0};
    ok=ExpectBool("connected at 25-point jump",card::Connected(a,b),true)&&ok;
    b.percent=49;
    ok=ExpectBool("breaks above 25-point jump",card::Connected(a,b),false)&&ok;
    b=card::HPoint{a.ms+card::GapBreakMs,75,0};
    ok=ExpectBool("connected at four-hour boundary",card::Connected(a,b),true)&&ok;
    b.ms++;
    ok=ExpectBool("breaks after four-hour boundary",card::Connected(a,b),false)&&ok;
    b=card::HPoint{a.ms,75,0};
    ok=ExpectBool("breaks non-increasing timestamps",card::Connected(a,b),false)&&ok;

    card::HDevice d;
    AddEtaPoint(d,now-3LL*3600000,99); AddEtaPoint(d,now-2LL*3600000,90);
    AddEtaPoint(d,now-3600000,80); AddEtaPoint(d,now,74);
    AddEtaPoint(d,now+60000,73); AddEtaPoint(d,now+60001,72);
    ok=ExpectDelta("window uses first and last included samples",&d,now,2LL*3600000,-17)&&ok;
    card::HDevice one; AddEtaPoint(one,now,70);
    int unused=0;
    ok=ExpectBool("single sample has no window delta",card::ChangeInWindow(&one,now,3600000,unused),false)&&ok;
    ok=ExpectBool("missing device has no window delta",card::ChangeInWindow(nullptr,now,3600000,unused),false)&&ok;
    return ok;
}
bool VerifyEta() {
    long long now=card::NowWallMs();
    bool ok=true;
    card::HDevice empty;
    ok=ExpectEta("no history",empty,now,L"暂无记录")&&ok;
    card::HDevice stale; AddEtaPoint(stale,now-3LL*3600000-1,70);
    ok=ExpectEta("stale reading",stale,now,L"读数过旧")&&ok;
    card::HDevice future; AddEtaPoint(future,now+300001,70);
    ok=ExpectEta("future timestamp",future,now,L"时间异常")&&ok;
    card::HDevice charging; AddEtaPoint(charging,now,70,1);
    ok=ExpectEta("charging",charging,now,L"正在充电")&&ok;
    card::HDevice shortHistory;
    AddEtaPoint(shortHistory,now-2LL*3600000,70); AddEtaPoint(shortHistory,now-3600000,70); AddEtaPoint(shortHistory,now,70);
    ok=ExpectEta("short history",shortHistory,now,L"记录较少")&&ok;
    card::HDevice lowDischarge;
    AddEtaPoint(lowDischarge,now-3LL*3600000,70); AddEtaPoint(lowDischarge,now-2LL*3600000,70);
    AddEtaPoint(lowDischarge,now-3600000,70); AddEtaPoint(lowDischarge,now,70);
    ok=ExpectEta("low discharge",lowDischarge,now,L"耗电太慢")&&ok;
    card::HDevice highDischarge;
    AddEtaPoint(highDischarge,now-3LL*3600000,100); AddEtaPoint(highDischarge,now-2LL*3600000,90);
    AddEtaPoint(highDischarge,now-3600000,75); AddEtaPoint(highDischarge,now,50);
    ok=ExpectEta("high discharge",highDischarge,now,L"耗电过快")&&ok;
    card::HDevice longEstimate;
    for(int i=0;i<=40;i++) AddEtaPoint(longEstimate,now-(long long)(40-i)*3*3600000,100-i*5/40);
    ok=ExpectEta("estimate over 90 days",longEstimate,now,L"耗电太慢")&&ok;
    card::HDevice ready;
    AddEtaPoint(ready,now-3LL*3600000,50); AddEtaPoint(ready,now-2LL*3600000,48);
    AddEtaPoint(ready,now-3600000,46); AddEtaPoint(ready,now,44);
    ok=ExpectEta("valid estimate",ready,now,L"约 22 小时")&&ok;
    return ok;
}

struct Scene {
    std::wstring file; bool light=true; bool trend=false; int tab=2; bool hover=false;
    int percent=77; bool stale=false; int charging=0; int transport=2; bool gaming=true;
    int devices=2; bool emptyHistory=false; bool longNames=false; int flat=0;
};

bool Render(Scene const& sc,wchar_t const* dir,long long now) {
    CLSID png{};
    if(!PngClsid(&png)) {
        fwprintf(stderr,L"no png encoder for %ls\n",sc.file.c_str());
        return false;
    }
    int dpi=144; double s=dpi/96.0;
    int W=(int)std::lround(240*s), H=(int)std::lround(244*s);
    HDC screen=GetDC(nullptr);
    BITMAPINFO bi{}; bi.bmiHeader.biSize=sizeof(BITMAPINFOHEADER); bi.bmiHeader.biWidth=W; bi.bmiHeader.biHeight=-H;
    bi.bmiHeader.biPlanes=1; bi.bmiHeader.biBitCount=32; bi.bmiHeader.biCompression=BI_RGB;
    void* bits=nullptr; HBITMAP bmp=CreateDIBSection(screen,&bi,DIB_RGB_COLORS,&bits,nullptr,0);
    HDC dc=CreateCompatibleDC(screen); HGDIOBJ old=SelectObject(dc,bmp);
    HBRUSH bg=CreateSolidBrush(sc.light?RGB(226,229,236):RGB(18,18,26));
    RECT rc{0,0,W,H}; FillRect(dc,&rc,bg); DeleteObject(bg);

    card::g.dpi=dpi; card::g.snapLight=sc.light; card::g.trendOpen=sc.trend; card::g.tab=sc.tab;
    card::g.w=W; card::g.h=H; card::g.hover=false; card::g.hoverT=0; card::g.hoverEntry=false;
    card::g.hoverBack=false; card::g.hoverChip=-1; card::g.hoverRange=-1;
    card::g.snap.state=sc.stale?2:1; card::g.snap.percent=sc.percent; card::g.snap.charging=sc.charging;
    card::g.snap.transport=sc.transport; card::g.snap.reserved=sc.gaming?1:0;
    std::wstring tip=sc.longNames ? L"Signature Plus M750 L 无线充电特别版" : (sc.gaming ? L"PRO X 2 DEX" : L"Signature Plus M750 L");
    if(sc.devices>1) {
        std::wstring companion=sc.gaming
            ? (sc.longNames ? L"Signature Plus M750 L 无线充电特别版" : L"Signature Plus M750 L · 85% · 蓝牙")
            : (sc.longNames ? L"PRO X 2 DEX 旗舰版 2.4G 接收器套装" : L"PRO X 2 DEX · 77% · 2.4G");
        tip+=L"\n"+companion;
    }
    wcsncpy(card::g.snap.tooltip,tip.c_str(),215); card::g.snap.tooltip[215]=0;

    card::g.devices.clear();
    if(!sc.emptyHistory) {
        if(sc.gaming) {
            AddSeries(card::g.devices,L"unit-prox",sc.longNames?L"PRO X 2 DEX 旗舰版 2.4G 接收器套装":L"PRO X 2 DEX",0,now,sc.flat);
            if(sc.devices>1) AddSeries(card::g.devices,L"unit-m750",sc.longNames?L"Signature Plus M750 L 无线充电特别版":L"Signature Plus M750 L",1,now,sc.flat);
        } else {
            AddSeries(card::g.devices,L"unit-m750",sc.longNames?L"Signature Plus M750 L 无线充电特别版":L"Signature Plus M750 L",1,now,sc.flat);
            if(sc.devices>1) AddSeries(card::g.devices,L"unit-prox",sc.longNames?L"PRO X 2 DEX 旗舰版 2.4G 接收器套装":L"PRO X 2 DEX",0,now,sc.flat);
        }
    }
    card::g.selName=card::DisplayName();

    long long span=sc.tab==1?card::DayMs:(sc.tab==2?7*card::DayMs:30*card::DayMs);
    card::g.rangeEnd=now; card::g.rangeStart=now-span;
    card::g.visible.clear();
    int si=card::SelectedIndex();
    if(si>=0) for(auto& pt:card::g.devices[si].points) if(pt.ms>=card::g.rangeStart && pt.ms<=card::g.rangeEnd+60000) card::g.visible.push_back(pt);
    card::g.mini.clear();
    card::HDevice const* dd=card::DeviceByName(card::DisplayName());
    if(dd) for(auto& pt:dd->points) if(pt.ms>=now-card::DayMs && pt.ms<=now+60000) card::g.mini.push_back(pt);

    // Mirror the real sequence: entering the plot triggers a full repaint with
    // hover already set, then the caption/guide are drawn on top of the cache.
    if(sc.trend && sc.hover) { card::g.hover=true; card::g.hoverT=now-36LL*3600*1000; }
    card::g.drawCaption=false;
    card::Paint(dc,W,H);
    card::g.drawCaption=true;
    if(sc.trend && sc.hover) {
        RECT full{0,0,W,H};
        card::DrawCaption(dc,full); card::DrawGuide(dc,full);
        card::g.hover=false;
    }
    std::wstring path=std::wstring(dir)+L"\\"+sc.file;
    Gdiplus::Status st=Gdiplus::GenericError;
    {
        Gdiplus::Bitmap out(W,H,W*4,PixelFormat32bppARGB,(BYTE*)bits);
        st=out.Save(path.c_str(),&png,nullptr);
        if(st!=Gdiplus::Ok) fwprintf(stderr,L"save failed %ls status=%d last=%d\n",sc.file.c_str(),(int)st,(int)out.GetLastStatus());
        else wprintf(L"rendered %ls\n",sc.file.c_str());
    }
    SelectObject(dc,old); DeleteObject(bmp); DeleteDC(dc); ReleaseDC(nullptr,screen);
    return st==Gdiplus::Ok;
}

} // namespace

int wmain(int argc,wchar_t** argv) {
    std::wstring dir=argc>1 ? argv[1] : L".";
    Gdiplus::GdiplusStartupInput input; ULONG_PTR token=0;
    if(Gdiplus::GdiplusStartup(&token,&input,nullptr)!=Gdiplus::Ok) { fwprintf(stderr,L"GDI+ startup failed\n"); return 1; }
    if(!VerifyCardMath() || !VerifyEta() || !VerifyHistory() || !VerifySegments()) { Gdiplus::GdiplusShutdown(token); return 2; }
    long long now=card::NowWallMs();
    std::vector<Scene> scenes;
    { Scene s; s.file=L"01-now-light.png"; scenes.push_back(s); }
    { Scene s; s.file=L"02-now-dark.png"; s.light=false; scenes.push_back(s); }
    { Scene s; s.file=L"03-now-real-single.png"; s.gaming=false; s.percent=70; s.transport=2; s.devices=1; s.flat=14; scenes.push_back(s); }
    { Scene s; s.file=L"04-now-empty.png"; s.emptyHistory=true; scenes.push_back(s); }
    { Scene s; s.file=L"05-now-100-stale.png"; s.percent=100; s.stale=true; scenes.push_back(s); }
    { Scene s; s.file=L"06-now-longnames.png"; s.longNames=true; scenes.push_back(s); }
    { Scene s; s.file=L"07-trend7-light.png"; s.trend=true; scenes.push_back(s); }
    { Scene s; s.file=L"08-trend7-dark.png"; s.trend=true; s.light=false; scenes.push_back(s); }
    { Scene s; s.file=L"09-trend7-hover.png"; s.trend=true; s.hover=true; scenes.push_back(s); }
    { Scene s; s.file=L"10-trend24-light.png"; s.trend=true; s.tab=1; scenes.push_back(s); }
    { Scene s; s.file=L"11-trend30-light.png"; s.trend=true; s.tab=3; scenes.push_back(s); }
    { Scene s; s.file=L"12-trend-empty.png"; s.trend=true; s.emptyHistory=true; scenes.push_back(s); }
    { Scene s; s.file=L"13-trend-longnames.png"; s.trend=true; s.longNames=true; scenes.push_back(s); }
    { Scene s; s.file=L"14-trend-real-single.png"; s.trend=true; s.gaming=false; s.percent=70; s.devices=1; s.flat=14; scenes.push_back(s); }
    { Scene s; s.file=L"15-trend24-flat-dark.png"; s.trend=true; s.light=false; s.tab=1; s.gaming=false; s.percent=70; s.devices=2; s.flat=12; scenes.push_back(s); }
    bool ok=true;
    for(auto const& sc:scenes) if(!Render(sc,dir.c_str(),now)) ok=false;
    Gdiplus::GdiplusShutdown(token);
    return ok?0:1;
}
