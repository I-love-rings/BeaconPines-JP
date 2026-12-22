/* tools/gen_proxy.py が生成。本物の version.dll へ全部転送する */
#include <windows.h>
static const char *const names[17]={"GetFileVersionInfoA","GetFileVersionInfoByHandle","GetFileVersionInfoExA","GetFileVersionInfoExW","GetFileVersionInfoSizeA","GetFileVersionInfoSizeExA","GetFileVersionInfoSizeExW","GetFileVersionInfoSizeW","GetFileVersionInfoW","VerFindFileA","VerFindFileW","VerInstallFileA","VerInstallFileW","VerLanguageNameA","VerLanguageNameW","VerQueryValueA","VerQueryValueW"};
void *fwd[17];
void proxy_init(void){ WCHAR p[MAX_PATH+16]; UINT n=GetSystemDirectoryW(p,MAX_PATH); HMODULE h; int i;
  lstrcpyW(p+n,L"\\version.dll"); h=LoadLibraryW(p); if(!h) return;
  for(i=0;i<17;i++) fwd[i]=(void*)GetProcAddress(h,names[i]); }
__attribute__((naked)) void fw_0(void){ __asm__ volatile("jmp *%0"::"m"(fwd[0])); }
__attribute__((naked)) void fw_1(void){ __asm__ volatile("jmp *%0"::"m"(fwd[1])); }
__attribute__((naked)) void fw_2(void){ __asm__ volatile("jmp *%0"::"m"(fwd[2])); }
__attribute__((naked)) void fw_3(void){ __asm__ volatile("jmp *%0"::"m"(fwd[3])); }
__attribute__((naked)) void fw_4(void){ __asm__ volatile("jmp *%0"::"m"(fwd[4])); }
__attribute__((naked)) void fw_5(void){ __asm__ volatile("jmp *%0"::"m"(fwd[5])); }
__attribute__((naked)) void fw_6(void){ __asm__ volatile("jmp *%0"::"m"(fwd[6])); }
__attribute__((naked)) void fw_7(void){ __asm__ volatile("jmp *%0"::"m"(fwd[7])); }
__attribute__((naked)) void fw_8(void){ __asm__ volatile("jmp *%0"::"m"(fwd[8])); }
__attribute__((naked)) void fw_9(void){ __asm__ volatile("jmp *%0"::"m"(fwd[9])); }
__attribute__((naked)) void fw_10(void){ __asm__ volatile("jmp *%0"::"m"(fwd[10])); }
__attribute__((naked)) void fw_11(void){ __asm__ volatile("jmp *%0"::"m"(fwd[11])); }
__attribute__((naked)) void fw_12(void){ __asm__ volatile("jmp *%0"::"m"(fwd[12])); }
__attribute__((naked)) void fw_13(void){ __asm__ volatile("jmp *%0"::"m"(fwd[13])); }
__attribute__((naked)) void fw_14(void){ __asm__ volatile("jmp *%0"::"m"(fwd[14])); }
__attribute__((naked)) void fw_15(void){ __asm__ volatile("jmp *%0"::"m"(fwd[15])); }
__attribute__((naked)) void fw_16(void){ __asm__ volatile("jmp *%0"::"m"(fwd[16])); }
