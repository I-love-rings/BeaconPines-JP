#!/bin/bash
# 使い方: ./build.sh        → build/version.dll（C# の DLL を埋め込んだ 32bit の代理 DLL）
#         ./build.sh test   → build/test/version.dll（確認用のコード入り。配布しない）
set -e
cd "$(dirname "$0")"; export PYTHONUTF8=1 PYTHONDONTWRITEBYTECODE=1
O=build; D=""; X=""; if [ "$1" = test ]; then O=build/test; D="/define:TEST"; X='src\Test.cs'; fi; mkdir -p $O
G="${GAME:-D:/Epic Games/BeaconPinesFlvcp}"; M="$G/Beacon Pines_Data/Managed"
{ echo "/nologo /utf8output /nostdlib /unsafe /optimize+ /warn:3 /nowarn:436 /target:library /platform:x86 $D /codepage:65001 /out:$O/BeaconPinesJP.dll"
  for f in mscorlib utils System System.Core Assembly-CSharp Google.Protobuf Unity.TextMeshPro Unity.Addressables Unity.ResourceManager UnityEngine UnityEngine.CoreModule UnityEngine.TextCoreModule UnityEngine.TextCoreFontEngineModule UnityEngine.UI UnityEngine.UIModule UnityEngine.ScreenCaptureModule UnityEngine.ImageConversionModule; do
    [ -f "$M/$f.dll" ] && echo "/r:\"$M/$f.dll\""; done
  echo "/r:text=\"$M/UnityEngine.TextRenderingModule.dll\""; echo "/r:\"$M/UnityEngine.TextRenderingModule.dll\""
  echo "src\\Layout.cs src\\Table.cs src\\Hook.cs src\\Fonts.cs src\\Patch.cs src\\Missing.cs $X"; } > $O/cs.rsp
MSYS2_ARG_CONV_EXCL='*' /c/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe /noconfig @$O/cs.rsp
python tools/gen_proxy.py
python -c "
import sys;o=sys.argv[1]
b=open(o+'/BeaconPinesJP.dll','rb').read()
open(o+'/managed.c','w').write('const unsigned char managed_dll[]={'+','.join(map(str,b))+'};const unsigned int managed_dll_size=%d;'%len(b))" $O
python -m ziglang rc /c65001 /fo $O/version.res src/version.rc 2>/dev/null || python -m ziglang rc -- src/version.rc $O/version.res
python -m ziglang cc -target x86-windows-gnu -O2 -s -shared -Wall -o $O/version.dll src/main.c src/proxy.c $O/managed.c src/version.def $O/version.res -lkernel32
rm -f $O/*.lib $O/*.pdb; ls -l $O/*.dll
