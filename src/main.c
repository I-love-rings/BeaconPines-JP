/* Beacon Pines 日本語化パッチ
 * version.dll として読み込まれ、呼び出しは全部、本物の version.dll へ渡す。
 * ゲームのスクリプトが最初に動く直前に、埋め込んだ C# の DLL を 1 度だけ読み込む。
 * ゲームが 32bit なので、これも 32bit で作る。 */
#include <windows.h>
#include <string.h>

#define NAME "BeaconPinesJP"
void proxy_init(void);
extern const unsigned char managed_dll[];
extern const unsigned int managed_dll_size;

typedef void *(*invoke_t)(void *, void *, void **, void **);
static invoke_t invoke_;
static FARPROC (WINAPI *gpa_)(HMODULE, LPCSTR);
static HMODULE self_;
static DWORD thread_;
static LONG done_;

static struct {
    const char *(*mono_method_get_name)(void *);
    void *(*mono_method_get_class)(void *);
    void *(*mono_class_get_image)(void *);
    const char *(*mono_image_get_name)(void *);
    void *(*mono_image_open_from_data)(const char *, unsigned, int, int *);
    void *(*mono_assembly_load_from)(void *, const char *, int *);
    void *(*mono_class_from_name)(void *, const char *, const char *);
    void *(*mono_class_get_method_from_name)(void *, const char *, int);
    void *(*mono_domain_get)(void);
    void *(*mono_string_new_utf16)(void *, const WCHAR *, int);
} m;
static const char *const names_[] = {
    "mono_method_get_name", "mono_method_get_class", "mono_class_get_image", "mono_image_get_name", "mono_image_open_from_data",
    "mono_assembly_load_from", "mono_class_from_name", "mono_class_get_method_from_name", "mono_domain_get", "mono_string_new_utf16" };

static void folder(WCHAR *p)
{
    DWORD n = GetModuleFileNameW(self_, p, MAX_PATH);
    while (n && p[n - 1] != L'\\') n--;
    lstrcpyW(p + n, L"" NAME);
}

static void note(const char *s)
{
    WCHAR p[MAX_PATH + 64]; DWORD w; HANDLE f;
    folder(p); lstrcatW(p, L"\\log.txt");
    f = CreateFileW(p, FILE_APPEND_DATA, FILE_SHARE_READ, NULL, OPEN_ALWAYS, 0, NULL);
    if (f == INVALID_HANDLE_VALUE) return;
    WriteFile(f, s, (DWORD)strlen(s), &w, NULL); WriteFile(f, "\r\n", 2, &w, NULL);
    CloseHandle(f);
}

static void start(void)
{
    int st = 0; void *img, *cls, *init, *exc = NULL, *arg[1]; WCHAR p[MAX_PATH + 64];
    img = m.mono_image_open_from_data((const char *)managed_dll, managed_dll_size, 1, &st);
    if (!img || st) { note("image load failed"); return; }
    if (!m.mono_assembly_load_from(img, NAME, &st) || st) { note("assembly load failed"); return; }
    cls = m.mono_class_from_name(img, NAME, "Entry");
    init = cls ? m.mono_class_get_method_from_name(cls, "Init", 1) : NULL;
    if (!init) { note("entry not found"); return; }
    folder(p);
    arg[0] = m.mono_string_new_utf16(m.mono_domain_get(), p, lstrlenW(p));
    invoke_(init, NULL, arg, &exc);
    if (exc) note("Init threw an exception");
}

/* ゲーム本体（Assembly-CSharp）のスクリプトが最初に呼ばれる直前に動かす */
static void *my_invoke(void *method, void *obj, void **params, void **exc)
{
    if (!done_ && method && GetCurrentThreadId() == thread_) {
        const char *i = m.mono_image_get_name(m.mono_class_get_image(m.mono_method_get_class(method)));
        const char *n = m.mono_method_get_name(method);
        if (i && n && !strcmp(i, "Assembly-CSharp") && (!strcmp(n, "Awake") || !strcmp(n, "OnEnable") || !strcmp(n, "Start")) && !InterlockedExchange(&done_, 1)) start();
    }
    return invoke_(method, obj, params, exc);
}

static FARPROC WINAPI my_gpa(HMODULE h, LPCSTR name)
{
    FARPROC p = gpa_(h, name);
    if (p && !invoke_ && (ULONG_PTR)name > 0xFFFF && !strcmp(name, "mono_runtime_invoke")) {
        FARPROC *t = (FARPROC *)&m; unsigned i;
        for (i = 0; i < sizeof names_ / sizeof *names_; i++)
            if (!(t[i] = gpa_(h, names_[i]))) { note(names_[i]); return p; }
        invoke_ = (invoke_t)p;
    }
    if (p && invoke_ && p == (FARPROC)invoke_) return (FARPROC)my_invoke;
    return p;
}

/* UnityPlayer.dll が関数を探す GetProcAddress だけを差し替える */
static void hook(BYTE *b)
{
    IMAGE_NT_HEADERS32 *nt = (IMAGE_NT_HEADERS32 *)(b + ((IMAGE_DOS_HEADER *)b)->e_lfanew);
    DWORD va = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress;
    IMAGE_IMPORT_DESCRIPTOR *d = (IMAGE_IMPORT_DESCRIPTOR *)(b + va);
    if (!va) return;
    for (; d->Name; d++) {
        DWORD *o = (DWORD *)(b + d->OriginalFirstThunk), *t = (DWORD *)(b + d->FirstThunk);
        if (!d->OriginalFirstThunk || lstrcmpiA((char *)b + d->Name, "kernel32.dll")) continue;
        for (; *o; o++, t++) {
            DWORD old;
            if ((*o & IMAGE_ORDINAL_FLAG32) || strcmp((char *)b + *o + 2, "GetProcAddress")) continue;
            if (!VirtualProtect(t, 4, PAGE_READWRITE, &old)) return;
            gpa_ = (void *)*t; *t = (DWORD)my_gpa;
            VirtualProtect(t, 4, old, &old);
            return;
        }
    }
}

BOOL WINAPI DllMain(HINSTANCE h, DWORD why, LPVOID r)
{
    (void)r;
    if (why == DLL_PROCESS_ATTACH) {
        WCHAR p[MAX_PATH]; DWORD n = GetModuleFileNameW(NULL, p, MAX_PATH); HMODULE u;
        self_ = h; thread_ = GetCurrentThreadId();
        DisableThreadLibraryCalls(h);
        proxy_init();
        while (n && p[n - 1] != L'\\') n--;
        if (!lstrcmpiW(p + n, L"Beacon Pines.exe") && (u = GetModuleHandleW(L"UnityPlayer.dll"))) hook((BYTE *)u);
    }
    return TRUE;
}
