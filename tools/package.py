# build/version.dll と text/、fonts/ から配布用フォルダと zip を作る： python tools/package.py [版]
import os,shutil,sys,zipfile
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); sys.stdout.reconfigure(encoding='utf8')
v=sys.argv[1] if len(sys.argv)>1 else '1.0.0'; n='BeaconPines_JP_v'+v; D='dist/'+n; J=D+'/BeaconPinesJP'
d=open('build/version.dll','rb').read()
assert b'HostTest' not in d and 'ProductVersion'.encode('utf-16-le') in d and v.encode('utf-16-le') in d
os.makedirs(J,exist_ok=True)
shutil.copyfile('build/version.dll',D+'/version.dll'); shutil.copyfile('text/ja.txt',J+'/ja.txt'); shutil.copyfile('text/kugiri.txt',J+'/kugiri.txt')
for f in('ZenMaruGothic-Medium.ttf','ZenMaruGothic-Bold.ttf','OFL.txt'): shutil.copyfile('fonts/'+f,J+'/'+f)
open(D+'/README.txt','w',encoding='utf-8-sig',newline='\r\n').write(open('docs/README.txt',encoding='utf8').read())
want={'version.dll','README.txt','BeaconPinesJP/ja.txt','BeaconPinesJP/kugiri.txt','BeaconPinesJP/OFL.txt','BeaconPinesJP/ZenMaruGothic-Medium.ttf','BeaconPinesJP/ZenMaruGothic-Bold.ttf'}
got={os.path.relpath(os.path.join(r,f),D).replace(os.sep,'/') for r,_,fs in os.walk(D) for f in fs}; assert got==want,got^want
with zipfile.ZipFile('dist/'+n+'.zip','w',zipfile.ZIP_DEFLATED) as z:
    for f in sorted(want): z.write(D+'/'+f,f)
for f in sorted(want): print(os.path.getsize(D+'/'+f),f)
print(os.path.getsize('dist/'+n+'.zip'),n+'.zip')
