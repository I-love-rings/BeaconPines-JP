# text/ja.txt の和文から、改行してよい文節の切れ目を調べて text/kugiri.txt を作る： python tools/kugiri.py
# 区切りは Windows 内蔵の ICU で調べる。行は「照合値、和文の確かめ用の値、位置の列」。b の付いた位置は二番手の切れ目
import os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bunsetsu import tagged
S,P,M=14695981039346656037,1099511628211,(1<<64)-1
def H(s,h=S):
    b=s.encode('utf-16-le')
    for i in range(0,len(b),2):
        c=b[i]|b[i+1]<<8
        if c!=13: h=(h^c)*P&M
    return h
def make():
    T=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','text'); n=0
    with open(T+'/kugiri.txt','w',encoding='utf8',newline='\r\n') as f:
        f.write('# 改行してよい文節の切れ目。ja.txt の和文を書き換えた行は、ここの値を使わず自動で決まる。\n')
        for l in open(T+'/ja.txt',encoding='utf8').read().split('\n'):
            p=l.split('\t',1)
            if l[:1]=='#' or len(p)<2: continue
            s=p[1].replace('\\n','\n'); m=tagged(s)
            if m: n+=1; f.write('%s\t%08x\t%s\n'%(p[0],H(s)&0xffffffff,','.join('%d%s'%(k,'b' if m[k]=='b' else '') for k in sorted(m))))
    return n
if __name__=='__main__': print(make(),'行')
