# 文節の切れ目を調べる。語の区切りは Windows に入っている ICU の辞書を使う
#   marks(s) → {文字の位置: 'a'（よい切れ目）か 'b'（まあよい切れ目）}
import ctypes,re
I=ctypes.WinDLL('icu.dll'); I.ubrk_open.restype=ctypes.c_void_p
def words(s):
    e=ctypes.c_int(0); u=s.encode('utf-16-le'); b=ctypes.create_string_buffer(u+b'\0\0')
    p=I.ubrk_open(1,b'ja',b,len(u)//2,ctypes.byref(e)); assert e.value<=0
    r=[0]
    while True:
        k=I.ubrk_next(ctypes.c_void_p(p))
        if k<0: break
        r.append(k)
    I.ubrk_close(ctypes.c_void_p(p)); return r
K=re.compile('[\u4e00-\u9fff々0-9０-９]');H=re.compile('[ぁ-ゖ]');T=re.compile('[ァ-ヺー]')
# 前の語にくっつく語（ここの前では切らない）
FUNC=set('''は が を に へ と も の で や か ね よ な だ た て ん し ぞ ぜ わ さ ば り る れ ら ろ から まで より ほど だけ しか でも とも とか など なら ので のに けど けれど けれども には では とは への での との
です でし でした ます まし ました ません ない なく なかっ なかった なき そう よう ような ように らしい らしく みたい たち さん ちゃん くん さま さまざま君 って っていう だって だろ だろう でしょ でしょう だっ だった じゃ じゃない じゃあ
たい たく たら たり たかっ てる てた ている てい てく ちゃう ちゃっ ちまう ながら つつ くらい ぐらい ばかり ばっかり ばっか きり ごと ずつ すら さえ こそ のは のが のを のも もん もんな もの者 かな かしら かも かい だい ぜい っけ っぽい っぽく
られ られる られた せる させ させる れる れた えば ければ けりゃ なきゃ なくちゃ ちゃ にゃ りゃ なあ ねえ ねぇ どおり とおり なんて なんか なんぞ だけど だから だが だし だよ だね だぞ だぜ なんだ なのに なので やすい やすく やすかっ にくい にくく すぎ すぎる すぎて がる げ さ み め どころ ども ら 的 性 化 者 たって にて ずに ず ぬ べき べく べし まい わけ はず'''.split())-{'わけ','はず','じゃあ'}
# 助詞のあとに来る、ひらがなの動詞など（辞書では細切れになる）
VERB=re.compile('なっ|なり|なる|なれ|なんで|なんて|する|すれ|しよ|して|した|します|しまし|しない|しなく|いる|いた|いて|いない|いなく|います|いまし|ある|あっ|あり|やっ|やり|やる|やら|やれ|でき|くれ|くださ|もら|しま[うっいわ]|おい[てたで]|おく|おき|おけ|いけ|いっ[てた]|いく|いき|いう|いえ|いい|よく|よか|みる|みた|みて|みせ|みろ|みよ|わか|かか|かけ|つけ|つく|つい|とっ|とる|きた|きて|くる|こい|あげ|ほしい|ほしく|まで来|のぞ|うか|はじ|たま|あわ|はま|くっつ|ぶっ|ひど|うま|すご|こわ|かわい|おかし|たくさん|ほんと|まった|どう|こう|そう[だすい]|ああ|ここ|そこ|どこ|これ|それ|どれ|あれ|こっち|そっち|あっち|どっち|こと|もの|とき|ところ|ほか|ほう|うち|ため|まま|もう|まだ|また|すぐ|なに|なん[だかの]|だれ|いつ|いく[つら]|わけ|はず|つもり|せい|おかげ')
PART=set('は が を に へ と も の で や か て く から まで より には では とは って ので のに けど でも だけ ほど など なら ない た だ な る う い そう よう ように ような たら ば ん し れ こと もの'.split())
OK2=set('この その あの どの もう まだ また ただ いや ほら ちょっと とても すぐ いつ なぜ でも だが きっと やっと ずっと もっと そんな こんな あんな どんな いい です ます ました でした だった んだ ある いる する なる ない たい'.split())
def marks(s):
    r=words(s); m={}
    for n in range(1,len(r)-1):
        i=r[n]; p=s[r[n-1]:i]; t=s[i:r[n+1]]; a=s[i-1]; b=s[i]
        if not(re.match('[\u3041-\u30ff\u4e00-\u9fff々0-9０-９A-Za-z]',a) and re.match('[\u3041-\u30ff\u4e00-\u9fff々0-9０-９A-Za-z]',b)): continue
        if p in('お','ご','真','真ん','まっ','超','この頃'): continue
        if b in 'んっゃゅょぁぃぅぇぉーァィゥェォッャュョ' or a in 'っッ': continue
        ka,kb=bool(K.match(a)),bool(K.match(b))
        if H.match(b):
            if t in FUNC or a=='で' and re.match('した|しょ',s[i:]): continue
            if p in('て','で') or s[max(0,i-1):i] in('て','で') and len(p)<4: 
                if len(t)>=2 and (VERB.match(s,i) or len(t)>=3): m[i]='b' if re.match('い[るたてなま]|おい|おく|おき|くれ|くだ|もら|しま|やっ|やる|やり|ある|みる|みた|みて|ほし|いっ|いく|いき|きた|きて|くる',s[i:]) else 'a'
                continue
            v=VERB.match(s,i)
            if re.match('[にをがはでともの][\u4e00-\u9fff]',t): continue
            if len(t)>=3 and (p in PART or len(p)>=3 or not H.match(a) or K.match(p[0]) or p in OK2): m[i]='a' if not ka else 'b' if len(t)>=4 else None
            elif v and (p in PART or len(p)>=3 or T.match(a)): m[i]='a' if p in('を','は','が','も','へ','から','ので','けど','って') else 'b'
            elif len(t)==2 and p in('を','は','が','も','の','へ','に','と') and t not in('かり','さき'): m[i]='b'
            elif p=='を': m[i]='a'
        elif kb:
            if H.match(a): m[i]='a' if len(p)>1 or p in PART or not H.match(p) else 'b'
            elif T.match(a): m[i]=None
        elif T.match(b):
            if H.match(a): m[i]='a'
            elif T.match(a) and len(p)>2 and len(t)>2: m[i]='b'
        elif H.match(a): m[i]='a'
    for x in JOIN.finditer(s):
        for i in range(x.start()+1,x.end()): m.pop(i,None)
        if x.start()>0 and s[x.start()-1] in 'はがをにへともてで' and re.match('[ぁ-ゖ]',x.group()) and x.group()[0] not in 'でけれだて': m[x.start()]='a'
    return {k:v for k,v in m.items() if v}
# 辞書が切りまちがえる語。途中では切らず、助詞のあとなら語の頭で切ってよい
JOIN=re.compile('芝居がかっ|引っかかっ|かかっ[てた]|はだかっ|うれしそう|わからせられ|しまいこ[んむみ]|くすぐり殺|のめりこ[んむみ]|けれ?ばい|れれば|だろうと|うなりを|かついで|てもよか|ではなか|ことばかり|ことなんだ|ナンクリード|シャーパー|ハイラム|ツリーハウス|クリップボード|コルクボード|ハートフォード|モンテスキュー|チーズバーガー|コーヒーカップ|ホッセンフェッファー')
def tagged(s):
    # タグを除いた文で調べて、元の位置に戻す
    q=[];d=0
    for i,c in enumerate(s):
        if c=='<' and '>' in s[i:]: d=1
        if not d: q.append(i)
        if c=='>': d=0
    return {q[k]:v for k,v in marks(''.join(s[i] for i in q)).items()}
if __name__=='__main__':
    import sys; sys.stdout.reconfigure(encoding='utf8')
    for s in sys.argv[1:]:
        m=tagged(s); print(''.join({'a':'／','b':'・'}.get(m.get(i),'')+c for i,c in enumerate(s)))
