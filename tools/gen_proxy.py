# 本物の version.dll の公開関数を全部転送するスタブを作る： python tools/gen_proxy.py → src/proxy.c, src/version.def
import os,pefile
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
pe=pefile.PE(os.path.join(os.environ['SystemRoot'],'SysWOW64','version.dll'))
S=[(e.ordinal,e.name.decode()) for e in pe.DIRECTORY_ENTRY_EXPORT.symbols]
c=['/* tools/gen_proxy.py が生成。本物の version.dll へ全部転送する */','#include <windows.h>',
 'static const char *const names[%d]={%s};'%(len(S),','.join('"%s"'%n for _,n in S)),
 'void *fwd[%d];'%len(S),
 'void proxy_init(void){ WCHAR p[MAX_PATH+16]; UINT n=GetSystemDirectoryW(p,MAX_PATH); HMODULE h; int i;',
 '  lstrcpyW(p+n,L"\\\\version.dll"); h=LoadLibraryW(p); if(!h) return;',
 '  for(i=0;i<%d;i++) fwd[i]=(void*)GetProcAddress(h,names[i]); }'%len(S)]
d=['LIBRARY version','EXPORTS']
for i,(o,n) in enumerate(S):
    c.append('__attribute__((naked)) void fw_%d(void){ __asm__ volatile("jmp *%%0"::"m"(fwd[%d])); }'%(i,i)); d.append('  %s=fw_%d @%d'%(n,i,o))
open(R+'/src/proxy.c','w',newline='\n').write('\n'.join(c)+'\n'); open(R+'/src/version.def','w',newline='\n').write('\n'.join(d)+'\n'); print(len(S))
