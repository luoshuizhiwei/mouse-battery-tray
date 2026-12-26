#include <windows.h>
#include <cstdint>
#include <cstdarg>
#include <cstdio>
#include <string>
#include <mutex>
#include <tlhelp32.h>

namespace {
constexpr wchar_t HealthName[]=L"Local\\MouseBatteryTaskbar.NativeHealth.v3";
struct Health {
    uint32_t magic; volatile LONG sequence; uint32_t state,owner;
    uint64_t tick;
    wchar_t init[256],layout[1024];
};
static_assert(sizeof(Health)==2584);
HMODULE g_instance=nullptr;
HANDLE g_healthMap=nullptr;
Health* g_health=nullptr;
std::mutex g_lifecycle;
HANDLE g_ownerProcess=nullptr;
bool g_started=false;
void NativeLog(wchar_t const* format,...) {
    wchar_t message[1024]; va_list args; va_start(args,format);
    _vsnwprintf_s(message,1024,_TRUNCATE,format,args); va_end(args);
    OutputDebugStringW(message);
}
bool OpenHealth() {
    if(g_health) return true;
    g_healthMap=CreateFileMappingW(INVALID_HANDLE_VALUE,nullptr,PAGE_READWRITE,0,4096,HealthName);
    if(!g_healthMap) return false;
    g_health=(Health*)MapViewOfFile(g_healthMap,FILE_MAP_ALL_ACCESS,0,0,4096);
    if(!g_health) {CloseHandle(g_healthMap);g_healthMap=nullptr;return false;}
    return true;
}
void CloseHealth() {
    if(g_health) {UnmapViewOfFile(g_health);g_health=nullptr;}
    if(g_healthMap) {CloseHandle(g_healthMap);g_healthMap=nullptr;}
}
void SetHealth(wchar_t const* key,wchar_t const* value) {
    if(!OpenHealth()) {NativeLog(L"Native health mapping failed: %lu",GetLastError());return;}
    InterlockedIncrement(&g_health->sequence); MemoryBarrier();
    g_health->magic=0x3348424D; g_health->tick=GetTickCount64();
    if(wcscmp(key,L"InitState")==0) {
        wcsncpy_s(g_health->init,value,_TRUNCATE);
        g_health->state=wcscmp(value,L"initialized")==0 ? 2 : wcscmp(value,L"stopped")==0 ? 3 : wcscmp(value,L"starting")==0 ? 1 : 4;
    } else wcsncpy_s(g_health->layout,value,_TRUNCATE);
    MemoryBarrier(); InterlockedIncrement(&g_health->sequence);
}
}

#include "TaskbarView.h"

namespace {
constexpr wchar_t kWorkerLog[]=L"C:\\ProgramData\\MouseBattery\\native-worker.txt";
constexpr wchar_t kWorkerLogPrevious[]=L"C:\\ProgramData\\MouseBattery\\native-worker.txt.1";
constexpr LONGLONG kWorkerLogCap=1024*1024;
}
void WorkerDiag(wchar_t const* step) {
    // Append mode, shared with the other threads that diagnose (card, menu):
    // each append is atomic, so nobody's line is dropped for a busy file.
    HANDLE f=CreateFileW(kWorkerLog,FILE_APPEND_DATA|FILE_READ_ATTRIBUTES,FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,nullptr,OPEN_ALWAYS,FILE_ATTRIBUTE_NORMAL,nullptr);
    if(f==INVALID_HANDLE_VALUE) return;
    // Bounded like events.log: past 1 MB the live file becomes .1 and a fresh
    // one starts. Writing less (root-ok only on a state change) stopped the
    // 42 MB flood, but nothing ever bounded the file itself. A reader without
    // FILE_SHARE_DELETE can make the rename fail; the line then goes to the
    // old file and the next call tries again.
    LARGE_INTEGER size{};
    if(GetFileSizeEx(f,&size) && size.QuadPart>kWorkerLogCap) {
        CloseHandle(f);
        MoveFileExW(kWorkerLog,kWorkerLogPrevious,MOVEFILE_REPLACE_EXISTING);
        f=CreateFileW(kWorkerLog,FILE_APPEND_DATA|FILE_READ_ATTRIBUTES,FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,nullptr,OPEN_ALWAYS,FILE_ATTRIBUTE_NORMAL,nullptr);
        if(f==INVALID_HANDLE_VALUE) return;
    }
    wchar_t line[256];
    int n=_snwprintf_s(line,256,_TRUNCATE,L"[%llu] %s\r\n",(unsigned long long)GetTickCount64(),step);
    // A step longer than the buffer formats to -1, which as a length is a
    // 4 GB write that fails and drops the line; skip it instead.
    DWORD w=0; if(n>0) WriteFile(f,line,(DWORD)(n*2),&w,nullptr);
    CloseHandle(f);
}

namespace {
// Exact local taskbar.dll profiles (SSOT). The managed side gates on the
// NativeProbeTaskbar result, not on a hash: a known build takes the static
// row below, an unknown build falls through to the pattern-based
// auto-adaptation (LocateProfileDynamic) and only degrades if no candidate
// passes the runtime chain validation. Profile rows keyed by PE TimeDateStamp.
//  - 1989904251: 26100.9711 (pre-KB5127936)
//  - 1635664427: 26100.9818 (post-KB5127936/KB5132402, 2026-11-04)
//  - 3222852627: 26100.9818-respawn (post-KB5132061/KB5132688, 2026-11-11) and
//    26100.9974/10011.16384 (2026-11-14 adaptation); the two builds shared the
//    same triplet and RVAs
//  - 1047610018 (0x3E7142A2): 26100.10068 (Windows update installed 2026-11-19, adapted
//    2026-11-20). Taskbar.pdb not on msdl yet, so RVAs were re-located by
//    pattern scan + function-body similarity against the WinSxS 9974 copy;
//    the thunk-vtable run gained one entry, moving the site table
//    0x1CFA30 -> 0x1D2C28 while GetHost stays ITaskListWndSite slot 4.
//   FrameHeight = TaskbarHost::FrameHeight @ 0xAC1B4 (element offset 0x10,
//                 was 0xB10A4 on 9818/9974)
//   Decref      = std::_Ref_count_base::_Decref    @ 0x38170 (was 0x290B0)
//   GetHost     = CTaskBand::GetTaskbarHost         @ 0x6A520 (was 0x3A830 on
//                 9974, 0x1237B0 on 9818; body byte-identical modulo call
//                 displacements and still reading site+0x1E8, so that data
//                 offset is compiler-confirmed unchanged)
//   siteVtable  = CTaskBand ITaskListWndSite table @ 0x1D2C28
//  - 2266549620 (0x8718CD74): 26100.10248 (KB5135565/KB5135566/KB5137299
//    installed 2026-12-09; Explorer only picked the new image up when it
//    restarted 2026-12-11 09:14, which is when the pill disappeared).
//    Taskbar.pdb WAS on msdl this time (GUID 786A3A16…), so every RVA below is
//    symbol-derived and then byte-verified:
//   FrameHeight = TaskbarHost::FrameHeight @ 0xAC1A4 (was 0xAC1B4; body
//                 identical, element offset still 0x10)
//   Decref      = std::_Ref_count_base::_Decref @ 0x38170 (unchanged)
//   GetHost     = 0x6A520 (unchanged; slot 4 of the site table, body
//                 byte-identical modulo the one call displacement, still reads
//                 site+0x1E8). CTaskBand::GetTaskbarHost at 0x1222A0 is a
//                 different signature (returns a pointer) and is NOT the entry
//                 the dispatch needs.
//   siteVtable  = CTaskBand ITaskListWndSite table @ 0x1D3C28 (was 0x1D2C28;
//                 the 34 slots match the 10068 table one-for-one)
// History: the initial 3222852627 profile pointed GetHost at 0xF9C40, an
// unrelated r11-dependent routine, and crashed AV at +0x23 on first dispatch.
bool InitializeProfile(); // defined below with the profile table
DWORD WINAPI NativeWorker(void* parameter) {
    HMODULE self=(HMODULE)parameter;
    HANDLE waits[]={g_stop,g_ownerProcess};
    WorkerDiag(L"worker-loop-start");
    while(WaitForMultipleObjects(2,waits,FALSE,500)==WAIT_TIMEOUT) {
        Work work; work.snapshot=Read();
        if(!Dispatch(work)) work.health=L"taskbar UI dispatch failed";
        SetHealth(L"LastLayout",work.health.c_str());
    }
    WorkerDiag(L"worker-loop-exit");
    Work cleanup; cleanup.remove=true;
    if(!Dispatch(cleanup) && g_view) {
        // The old taskbar tree is already gone; do not release XAML on a worker.
        NativeLog(L"Taskbar unavailable while stopping the native view");g_view.release();
    }
    {
        std::lock_guard lock(g_lifecycle);
        CloseHandle(g_stop);g_stop=nullptr;
        CloseHandle(g_ownerProcess);g_ownerProcess=nullptr;
        SetHealth(L"LastLayout",L"hidden");SetHealth(L"InitState",L"stopped");
        CloseHealth();g_started=false;
    }
    FreeLibraryAndExitThread(self,0);
}

void StartInsideExplorer(DWORD owner) {
    std::lock_guard lock(g_lifecycle);
    if(g_started) return;
    if(!OpenHealth()) {WorkerDiag(L"openhealth-failed");return;}
    WorkerDiag(L"health-opened");
    g_health->owner=owner;SetHealth(L"InitState",L"starting");
    if(!InitializeProfile()) {WorkerDiag(L"profile-failed");return;}
    WorkerDiag(L"profile-ok");
    g_ownerProcess=OpenProcess(SYNCHRONIZE|PROCESS_QUERY_LIMITED_INFORMATION,FALSE,owner);
    if(!g_ownerProcess) {SetHealth(L"InitState",L"cannot open owner process");return;}
    wchar_t path[32768];DWORD length=ARRAYSIZE(path);
    if(!QueryFullProcessImageNameW(g_ownerProcess,0,path,&length)) {
        CloseHandle(g_ownerProcess);g_ownerProcess=nullptr;SetHealth(L"InitState",L"cannot resolve application path");return;
    }
    g_reader.assign(path,length);
    g_message=RegisterWindowMessageW(L"MouseBatteryTaskbar.UI.v3");
    std::wstring stopName=L"Local\\MouseBatteryTaskbar.Stop.v3."+std::to_wstring(owner);
    g_stop=CreateEventW(nullptr,TRUE,FALSE,stopName.c_str());
    if(!g_stop) {CloseHandle(g_ownerProcess);g_ownerProcess=nullptr;SetHealth(L"InitState",L"cannot create stop event");return;}
    HMODULE self;
    if(!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS,(PCWSTR)&NativeWorker,&self)) {
        CloseHandle(g_stop);g_stop=nullptr;CloseHandle(g_ownerProcess);g_ownerProcess=nullptr;SetHealth(L"InitState",L"cannot retain native component");return;
    }
    g_started=true;
    WorkerDiag(L"g_started-true");
    SetHealth(L"InitState",L"initialized");
    HANDLE thread=CreateThread(nullptr,0,NativeWorker,self,0,nullptr);
    if(!thread) {
        g_started=false;CloseHandle(g_stop);g_stop=nullptr;CloseHandle(g_ownerProcess);g_ownerProcess=nullptr;
        SetHealth(L"InitState",L"cannot create view worker");FreeLibrary(self);return;
    }
    CloseHandle(thread);
}




// --- pattern-based auto-adaptation -------------------------------------------
// When the hardcoded profile above does not match the running taskbar.dll,
// relocate the injection targets with the same byte signatures that verify
// them: the FrameHeight and GetHost prologues, the _Decref body, and the
// data-section vtable slot that points at GetHost (the site table sits a
// small fixed number of slots earlier, so a site candidate is slotAddress -
// k*8). Every candidate combination must then pass a runtime chain probe -
// the site vtable pointer must really appear in the band object and the
// site+siteHost / host+0x278 / container shape must hold - before any global
// is committed. On any failure the globals stay untouched and the caller
// degrades exactly as with an unknown profile. All reads are either inside
// the mapped image or ReadableAddr-guarded; no allocations, no WinRT calls.
struct AutoCombo { DWORD siteVtable,host,frame,decref; BYTE elem; DWORD siteHost; };
struct AutoScan {
    bool tried=false;
    DWORD stamp=0,image=0,check=0;
    AutoCombo combos[32]; int comboCount=0;
};
AutoScan g_auto;

static int ScanPattern(const BYTE* hay,size_t bytes,const BYTE* pat,const bool* wild,size_t len,DWORD baseRva,DWORD* outRva,int cap) {
    int count=0;
    if(!hay || bytes<len) return 0;
    size_t i=0;
    while(count<cap) {
        if(bytes-i<len) break;
        const BYTE* hit=(const BYTE*)memchr(hay+i,pat[0],bytes-i-len+1);
        if(!hit) break;
        i=(size_t)(hit-hay);
        bool ok=true;
        for(size_t j=1;j<len;j++) if(!wild[j] && hit[j]!=pat[j]) {ok=false;break;}
        if(ok) outRva[count++]=baseRva+(DWORD)i;
        i++;
    }
    return count;
}

// The band object lives in this process only; cross-process probes can
// validate signatures but not the chain, so the definitive accept/reject
// happens on the Explorer side (InitializeProfile).
bool ValidateRootChain() {
    HWND window=FindWindowW(L"Shell_TrayWnd",nullptr);
    if(!window) return false;
    DWORD pid=0; GetWindowThreadProcessId(window,&pid);
    if(pid!=GetCurrentProcessId()) return false;
    HWND bandWindow=(HWND)GetPropW(window,L"TaskbandHWND");
    if(!bandWindow) return false;
    auto band=(void**)GetWindowLongPtrW(bandWindow,0);
    if(!band) return false;
    void** site=nullptr;
    for(int i=0;i<=20;i++) if(band[i]==g_siteVtable) {site=band+i;break;}
    if(!site) return false;
    void* taskbarHost=*(void**)((BYTE*)site+g_siteHostOffset);
    if(!taskbarHost || !ReadableAddr(taskbarHost,8)) return false;
    void* container=*(void**)((BYTE*)taskbarHost+0x278);
    if(ContainerLooksValid(container)) return true;
    for(int off=0x200;off<0x380;off+=8) {
        if(!ReadableAddr((BYTE*)taskbarHost+off,8)) continue;
        if(ContainerLooksValid(*(void**)((BYTE*)taskbarHost+off))) return true;
    }
    return false;
}

void ScanAutoProfile(BYTE* base,DWORD stamp,DWORD image,DWORD check) {
    g_auto.stamp=stamp; g_auto.image=image; g_auto.check=check; g_auto.comboCount=0;
    auto dos=(IMAGE_DOS_HEADER*)base;
    auto nt=(IMAGE_NT_HEADERS64*)(base+dos->e_lfanew);
    auto sec=IMAGE_FIRST_SECTION(nt);
    DWORD textRva=0,textSize=0;
    DWORD dataRva[8],dataSize[8]; int dataCount=0;
    for(unsigned i=0;i<nt->FileHeader.NumberOfSections;i++,sec++) {
        if(sec->SizeOfRawData==0) continue;
        char name[9]; memcpy(name,sec->Name,8); name[8]=0;
        if(memcmp(name,".text",6)==0) {textRva=sec->VirtualAddress;textSize=sec->Misc.VirtualSize;continue;}
        if(memcmp(name,".reloc",7)==0||memcmp(name,".pdata",7)==0||memcmp(name,".rsrc",6)==0||memcmp(name,".idata",7)==0||memcmp(name,".edata",7)==0) continue;
        if(dataCount<8 && sec->Misc.VirtualSize>=48) {dataRva[dataCount]=sec->VirtualAddress;dataSize[dataCount]=sec->Misc.VirtualSize;dataCount++;}
    }
    if(!textRva || !dataCount) return;
    if(textRva>image || textRva+textSize>image) textSize=image-textRva;
    for(int d=0;d<dataCount;d++) if(dataRva[d]+dataSize[d]>image) dataSize[d]=image-dataRva[d];
    const BYTE* text=base+textRva;
    auto inText=[&](uint64_t p)->bool {
        if(p<(uintptr_t)base) return false;
        DWORD rva=(DWORD)(p-(uintptr_t)base);
        return rva>=textRva && rva<textRva+textSize;
    };

    // FrameHeight: sub rsp,N; add rcx,M; cmp [rcx],0; je - element offset at code[7]
    static const BYTE kFramePat[]={0x48,0x83,0xEC,0x00,0x48,0x83,0xC1,0x00,0x48,0x83,0x39,0x00,0x74};
    static const bool kFrameWild[]={false,false,false,true,false,false,false,true,false,false,false,false,false};
    DWORD frameHits[16]; int frameCount=ScanPattern(text,textSize,kFramePat,kFrameWild,sizeof(kFramePat),textRva,frameHits,16);
    // _Decref: push rbx; sub rsp,20; mov rbx,rcx; or eax,-1; lock xadd [rcx+8],eax; cmp eax,1
    static const BYTE kDecrefPat[]={0x40,0x53,0x48,0x83,0xEC,0x20,0x48,0x8B,0xD9,0x83,0xC8,0xFF,0xF0,0x0F,0xC1,0x41,0x08,0x83,0xF8,0x01};
    static const bool kNoWild[20]={false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false};
    DWORD decrefHits[16]; int decrefCount=ScanPattern(text,textSize,kDecrefPat,kNoWild,sizeof(kDecrefPat),textRva,decrefHits,16);
    // GetHost: push rbx; sub rsp,20; mov rcx,[rcx+disp32] - the disp32 is the
    // site→TaskbarHost field offset, baked in by the compiler
    static const BYTE kHostPat[]={0x40,0x53,0x48,0x83,0xEC,0x20,0x48,0x8B,0x89,0x00,0x00,0x00,0x00};
    static const bool kHostWild[]={false,false,false,false,false,false,false,false,false,true,true,true,true};
    DWORD hostHits[16]; int hostCount=ScanPattern(text,textSize,kHostPat,kHostWild,sizeof(kHostPat),textRva,hostHits,16);
    struct { DWORD rva,siteHost; } hosts[16]; int validHosts=0;
    for(int h=0;h<hostCount;h++) {
        DWORD disp=(DWORD)*(const int32_t*)(text+(hostHits[h]-textRva)+9);
        if(disp>=0x08 && disp<=0x800) hosts[validHosts++]={hostHits[h],disp};
    }
    if(!frameCount || !decrefCount || !validHosts) return;

    for(int f=0;f<frameCount && g_auto.comboCount<32;f++) {
        BYTE elem=*(const BYTE*)(text+(frameHits[f]-textRva)+7);
        if(elem>0x7F) continue;
        for(int h=0;h<validHosts && g_auto.comboCount<32;h++) {
            uint64_t target=(uint64_t)(base+hosts[h].rva);
            for(int d=0;d<dataCount && g_auto.comboCount<32;d++) {
                const uint64_t* p=(const uint64_t*)(base+dataRva[d]);
                size_t n=dataSize[d]/8;
                for(size_t q=1;q+1<n && g_auto.comboCount<32;q++) {
                    if(p[q]!=target) continue;
                    DWORD slotRva=dataRva[d]+(DWORD)(q*8);
                    static const int kTry[5]={4,3,5,2,6};
                    for(int ki=0;ki<5 && g_auto.comboCount<32;ki++) {
                        DWORD k=(DWORD)kTry[ki];
                        if(slotRva<k*8) continue;
                        DWORD siteRva=slotRva-8*k;
                        // a plausible interface table: slot0 and the entries
                        // adjacent to GetHost are all .text function pointers
                        if(!inText(*(const uint64_t*)(base+siteRva))) continue;
                        if(!inText(*(const uint64_t*)(base+slotRva-8))) continue;
                        if(!inText(*(const uint64_t*)(base+slotRva+8))) continue;
                        g_auto.combos[g_auto.comboCount++]={siteRva,hosts[h].rva,frameHits[f],decrefHits[0],elem,hosts[h].siteHost};
                    }
                }
            }
        }
    }
}

// Cached per-triplet. With apply=false the scan only reports signature-level
// candidates (the managed probe uses this to decide whether injection is
// worth attempting); with apply=true each combination must pass
// ValidateRootChain inside Explorer before its globals are kept.
bool LocateProfileDynamic(BYTE* base,DWORD stamp,DWORD image,DWORD check,bool apply) {
    if(!g_auto.tried || g_auto.stamp!=stamp || g_auto.image!=image || g_auto.check!=check) {
        g_auto.tried=true;
        ScanAutoProfile(base,stamp,image,check);
    }
    if(g_auto.comboCount==0) {
        if(apply) WorkerDiag(L"auto-adapt-fail no-combos");
        return false;
    }
    if(!apply) return true;
    for(int i=0;i<g_auto.comboCount;i++) {
        const AutoCombo& c=g_auto.combos[i];
        g_siteVtable=base+c.siteVtable;
        g_getHost=(GetHostFn)(base+c.host);
        g_frameHeight=(FrameHeightFn)(base+c.frame);
        g_decref=(DecrefFn)(base+c.decref);
        g_elementOffset=c.elem;
        g_siteHostOffset=c.siteHost;
        if(ValidateRootChain()) {
            wchar_t line[192];
            _snwprintf_s(line,192,_TRUNCATE,L"auto-adapt-ok sv=%X gh=%X fh=%X dc=%X elem=%X sh=%X",c.siteVtable,c.host,c.frame,c.decref,c.elem,c.siteHost);
            WorkerDiag(line);
            return true;
        }
        g_siteVtable=nullptr;g_getHost=nullptr;g_frameHeight=nullptr;g_decref=nullptr;g_elementOffset=0;g_siteHostOffset=0x1E8;
    }
    WorkerDiag(L"auto-adapt-fail chain-rejected");
    return false;
}

// Pure profile check: NO health writes, NO global side effects. Safe to call
// from the EXE-side probe and from the Explorer-side initializer alike.
bool CheckProfile(bool apply,DWORD* stampOut,DWORD* imageOut,DWORD* checkOut) {
    auto base=(BYTE*)LoadLibraryExW(L"taskbar.dll",nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
    if(!base) return false;
    auto dos=(IMAGE_DOS_HEADER*)base;
    auto nt=(IMAGE_NT_HEADERS64*)(base+dos->e_lfanew);
    DWORD stamp=nt->FileHeader.TimeDateStamp,image=nt->OptionalHeader.SizeOfImage,check=nt->OptionalHeader.CheckSum;
    // Rows are {stamp,image,check,site,host,frame,decref}; RVAs are relative to
    // the loaded image. The two prologue guards run for every row, so a
    // mis-keyed triplet degrades instead of dispatching into the wrong code.
    struct Row {DWORD stamp,image,check,site,host,frame,decref;};
    static const Row rows[]={
        {1047610018,3276800,3363986,1911848,435488,704948,229744}, // 26100.10068
        {2266549620,3280896,3350145,1915944,435488,704932,229744}, // 26100.10248
    };
    bool match=false;
    for(auto const& row:rows) {
        if(stamp!=row.stamp || image!=row.image || check!=row.check) continue;
        match=true;
        if(!apply) break;
        g_siteVtable=base+row.site;
        g_getHost=(GetHostFn)(base+row.host);
        g_frameHeight=(FrameHeightFn)(base+row.frame);
        g_decref=(DecrefFn)(base+row.decref);
        g_siteHostOffset=0x1E8;
        auto code=(BYTE const*)g_frameHeight;
        if(code[0]!=0x48 || code[1]!=0x83 || code[2]!=0xEC || code[4]!=0x48 || code[5]!=0x83 || code[6]!=0xC1 || code[7]>0x7F) {match=false;break;}
        g_elementOffset=code[7];
        // GetTaskbarHost bytecode guard: push rbx; sub rsp,0x20; mov rcx,[rcx+disp32].
        // The first 3222852627 profile pointed here at an unrelated r11-dependent
        // routine and this guard would have caught it before the first dispatch.
        auto hostCode=(BYTE const*)g_getHost;
        if(hostCode[0]!=0x40 || hostCode[1]!=0x53 || hostCode[2]!=0x48 || hostCode[3]!=0x83 || hostCode[4]!=0xEC || hostCode[5]!=0x20 || hostCode[6]!=0x48 || hostCode[7]!=0x8B || hostCode[8]!=0x89) {match=false;break;}
        break;
    }
    if(!match) match=LocateProfileDynamic(base,stamp,image,check,apply);
    FreeLibrary((HMODULE)base);
    if(stampOut)*stampOut=stamp;
    if(imageOut)*imageOut=image;
    if(checkOut)*checkOut=check;
    return match;
}
bool InitializeProfile() {
    DWORD stamp=0,image=0,check=0;
    bool ok=CheckProfile(true,&stamp,&image,&check);
    if(!ok) {
        wchar_t message[192];
        _snwprintf_s(message,192,_TRUNCATE,L"unsupported taskbar.dll profile %08X-%08X-%08X",stamp,image,check);
        SetHealth(L"InitState",message);
    }
    return ok;
}

extern "C" __declspec(dllexport) DWORD WINAPI NativeProbeTaskbar(wchar_t* fingerprintBuffer,DWORD bufferChars) {
    DWORD stamp=0,image=0,check=0;
    // SSOT: single call into the profile table. No duplicated constants here.
    bool ok=CheckProfile(false,&stamp,&image,&check);
    if(ok) return ERROR_SUCCESS;
    if(fingerprintBuffer && bufferChars>=8) {
        _snwprintf_s(fingerprintBuffer,bufferChars,_TRUNCATE,L"%08X-%08X-%08X",stamp,image,check);
    }
    return ERROR_NOT_SUPPORTED;
}

// Diagnostic export: runs the dynamic scan outside Explorer (the chain probe
// is unavailable there) and dumps every signature-level candidate so an
// offline harness can assert the known-correct set is rediscovered. Never
// called in production.
extern "C" __declspec(dllexport) DWORD WINAPI NativeAutoAdaptTest(wchar_t* buffer,DWORD bufferChars) {
    auto base=(BYTE*)LoadLibraryExW(L"taskbar.dll",nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
    if(!base) return GetLastError();
    auto dos=(IMAGE_DOS_HEADER*)base;
    auto nt=(IMAGE_NT_HEADERS64*)(base+dos->e_lfanew);
    DWORD stamp=nt->FileHeader.TimeDateStamp,image=nt->OptionalHeader.SizeOfImage,check=nt->OptionalHeader.CheckSum;
    bool ok=LocateProfileDynamic(base,stamp,image,check,false);
    FreeLibrary((HMODULE)base);
    if(!ok) return ERROR_NOT_SUPPORTED;
    if(buffer && bufferChars>=256) {
        size_t pos=0;
        for(int i=0;i<g_auto.comboCount;i++) {
            const AutoCombo& c=g_auto.combos[i];
            wchar_t piece[128];
            int n=_snwprintf_s(piece,128,_TRUNCATE,L"sv=%X gh=%X fh=%X dc=%X elem=%X sh=%X; ",c.siteVtable,c.host,c.frame,c.decref,c.elem,c.siteHost);
            if(n<=0 || pos+(size_t)n>=bufferChars) break;
            memcpy(buffer+pos,piece,(size_t)n*sizeof(wchar_t));
            pos+=(size_t)n;
        }
        buffer[pos]=0;
    }
    return ERROR_SUCCESS;
}
extern "C" __declspec(dllexport) DWORD WINAPI NativeStart(void* parameter) {
    DWORD owner=(DWORD)(uintptr_t)parameter;
    HMODULE self;
    if(!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS,(PCWSTR)&NativeStart,&self)) return GetLastError();
    DWORD result=ERROR_SUCCESS;
    auto begin=GetTickCount64();
    for(;;) {
        bool stopped,same;
        {std::lock_guard lock(g_lifecycle);stopped=!g_started;same=g_started && g_health && g_health->owner==owner;if(!stopped && !same && g_stop) SetEvent(g_stop);}
        if(stopped || same) break;
        if(GetTickCount64()-begin>6000) {result=ERROR_TIMEOUT;break;}
        Sleep(10);
    }
    if(result==ERROR_SUCCESS) {
        StartInsideExplorer(owner);
        if(!g_started) result=ERROR_DLL_INIT_FAILED;
    }
    // DO NOT FreeLibrary(g_instance) here: the injected LoadLibraryW reference
    // is the one keeping this module mapped while NativeWorker runs. Dropping
    // it races the worker and can unload the DLL out from under it (module
    // vanishes from Explorer, heap corruption on next dispatch). The worker's
    // own GetModuleHandleEx reference is released by FreeLibraryAndExitThread.
    FreeLibraryAndExitThread(self,result);
}
HMODULE RemoteModule(DWORD pid,std::wstring const& value,bool fullPath) {
    winrt::handle snapshot{CreateToolhelp32Snapshot(TH32CS_SNAPMODULE|TH32CS_SNAPMODULE32,pid)};
    if(snapshot.get()==INVALID_HANDLE_VALUE) return nullptr;
    MODULEENTRY32W module{sizeof(module)};
    if(!Module32FirstW(snapshot.get(),&module)) return nullptr;
    do {if(_wcsicmp(fullPath ? module.szExePath : module.szModule,value.c_str())==0) return module.hModule;}
    while(Module32NextW(snapshot.get(),&module));
    return nullptr;
}
}
extern "C" __declspec(dllexport) DWORD WINAPI NativeAttach(DWORD owner) {
    
    HWND taskbar=FindWindowW(L"Shell_TrayWnd",nullptr);DWORD pid=0;
    if(!taskbar) {return ERROR_NOT_FOUND;}GetWindowThreadProcessId(taskbar,&pid);
    
    wchar_t path[32768];if(!GetModuleFileNameW(g_instance,path,ARRAYSIZE(path))) {DWORD e=GetLastError();return e;}
    
    winrt::handle process{OpenProcess(PROCESS_CREATE_THREAD|PROCESS_QUERY_INFORMATION|PROCESS_VM_OPERATION|PROCESS_VM_READ|PROCESS_VM_WRITE,FALSE,pid)};
    if(!process) {DWORD e=GetLastError();return e;}
    
    HMODULE kernel=GetModuleHandleW(L"kernel32.dll"), loaderOwner=nullptr;
    auto loader=GetProcAddress(kernel,"LoadLibraryW");
    if(!loader || !GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,(PCWSTR)loader,&loaderOwner)) return GetLastError();
    wchar_t ownerPath[MAX_PATH];if(!GetModuleFileNameW(loaderOwner,ownerPath,ARRAYSIZE(ownerPath))) return GetLastError();
    std::wstring ownerName(ownerPath);ownerName=ownerName.substr(ownerName.find_last_of(L'\\')+1);
    HMODULE remoteLoaderOwner=RemoteModule(pid,ownerName,false);
    if(!remoteLoaderOwner) {return ERROR_MOD_NOT_FOUND;}
    
    auto remoteLoader=(LPTHREAD_START_ROUTINE)((BYTE*)remoteLoaderOwner+((BYTE*)loader-(BYTE*)loaderOwner));
    SIZE_T bytes=(wcslen(path)+1)*sizeof(wchar_t);
    void* argument=VirtualAllocEx(process.get(),nullptr,bytes,MEM_COMMIT|MEM_RESERVE,PAGE_READWRITE);
    if(!argument) {DWORD e=GetLastError();return e;}
    
    SIZE_T written=0;
    if(!WriteProcessMemory(process.get(),argument,path,bytes,&written) || written!=bytes) {
        DWORD e=GetLastError();VirtualFreeEx(process.get(),argument,0,MEM_RELEASE);return e ? e : ERROR_WRITE_FAULT;
    }
    
    winrt::handle loadThread{CreateRemoteThread(process.get(),nullptr,0,remoteLoader,argument,0,nullptr)};
    if(!loadThread) {DWORD e=GetLastError();VirtualFreeEx(process.get(),argument,0,MEM_RELEASE);return e;}
    
    DWORD wait=WaitForSingleObject(loadThread.get(),10000);
    if(wait!=WAIT_OBJECT_0) {
        // Never free a path buffer that a pending loader may still be using.
        
        SetHealth(L"LastLayout",L"native loader pending; argument buffer retained");
        return wait==WAIT_TIMEOUT ? ERROR_TIMEOUT : GetLastError();
    }
    VirtualFreeEx(process.get(),argument,0,MEM_RELEASE);
    DWORD loaded=0;if(!GetExitCodeThread(loadThread.get(),&loaded)) {DWORD e=GetLastError();return e;}
    
    if(!loaded) {SetHealth(L"LastLayout",(L"LoadLibraryW returned zero; path="+std::wstring(path)+L" loader="+ownerName).c_str());return ERROR_DLL_INIT_FAILED;}
    HMODULE remote=RemoteModule(pid,path,true);
    if(!remote) {return ERROR_MOD_NOT_FOUND;}
    
    auto localStart=GetProcAddress(g_instance,"NativeStart");
    if(!localStart) return GetLastError();
    auto remoteStart=(LPTHREAD_START_ROUTINE)((BYTE*)remote+((BYTE*)localStart-(BYTE*)g_instance));
    winrt::handle startThread{CreateRemoteThread(process.get(),nullptr,0,remoteStart,(void*)(uintptr_t)owner,0,nullptr)};
    if(!startThread) {DWORD e=GetLastError();return e;}
    wait=WaitForSingleObject(startThread.get(),10000);
    if(wait!=WAIT_OBJECT_0) {DWORD e=wait==WAIT_TIMEOUT?ERROR_TIMEOUT:GetLastError();return e;}
    DWORD result=0;if(!GetExitCodeThread(startThread.get(),&result)) {DWORD e=GetLastError();return e;}
    
    return result;
}
extern "C" __declspec(dllexport) DWORD WINAPI NativeDetach() {
    auto name=L"Local\\MouseBatteryTaskbar.Stop.v3."+std::to_wstring(GetCurrentProcessId());
    HANDLE stop=OpenEventW(EVENT_MODIFY_STATE,FALSE,name.c_str());
    if(!stop) {CloseHealth();return ERROR_SUCCESS;}
    if(!OpenHealth()) {DWORD error=GetLastError();CloseHandle(stop);return error;}
    SetEvent(stop);CloseHandle(stop);
    auto start=GetTickCount64();
    while(g_health && g_health->state==2 && GetTickCount64()-start<6000) Sleep(10);
    DWORD result=g_health && g_health->state==2 ? ERROR_TIMEOUT : ERROR_SUCCESS;
    CloseHealth();return result;
}
BOOL WINAPI DllMain(HINSTANCE instance,DWORD reason,void*) {
    if(reason==DLL_PROCESS_ATTACH) g_instance=instance;
    return TRUE;
}
