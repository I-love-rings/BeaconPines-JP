// Beacon Pines 日本語化パッチ（C# 側）
//  ゲームの中を流れる文章（会話の台本・本のページ・セーブ）は英語のままにしておき、画面に出す部品（TMP_Text）に
//  文を渡すところで日本語にする。部品に「今の文は？」と聞かれたら、元の英語を答える。
//  こうすると、語り手の音声の選択やセーブの中身は英語版とまったく同じになる。
// ゲームのファイルは書き換えない。変えるのはメモリ上だけ。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HidingSpot.Story;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly: AssemblyVersion("1.0.0.0")]
[assembly: RuntimeCompatibility]                 // ゲームの mscorlib は使わない部分が削られているので、自分で書いておく

namespace BeaconPinesJP
{
    public static partial class Entry
    {
        internal static string Dir;             // exe の隣の BeaconPinesJP フォルダ
        static int logs;

        public static void Init(string dir)
        {
            Dir = dir;
            try { File.Delete(Path.Combine(dir, "log.txt")); } catch { }
            try
            {
                Table.Load(Path.Combine(dir, "ja.txt"));
                int breaks = Table.LoadBreaks(Path.Combine(dir, "kugiri.txt"));
                Log("texts: " + Table.Count + ", breaks: " + breaks);
                if (Table.Count == 0) throw new Exception("no texts");
                Fonts.Make();
                Text.Install();
                SceneManager.sceneLoaded += delegate { Text.Scan(); };
                Log("ready");
            }
            catch (Exception e) { Log("Init: " + e); }
        }

        internal static void Log(string s)
        {
            if (++logs > 200) return;
            try { File.AppendAllText(Path.Combine(Dir, "log.txt"), s + "\r\n"); } catch { }
        }
    }

    static class Text
    {
        enum Kind { Plain, Dialog, Bubble, Page, Popup, List }

        class State
        {
            public Kind Kind;
            public bool On;                     // 今は日本語を出している
            public string En, Ja;               // 渡された英文（そのまま）と、実際に部品へ入れた和文
            public TMP_FontAsset Font; public Material Material;
            public float Size, Used, LineSpacing, CharSpacing; public bool Wrap;
            public float Slow = 1;              // 文字送りを遅くする割合
        }

        static readonly Dictionary<int, State> states = new Dictionary<int, State>();
        static readonly Dictionary<string, string> back = new Dictionary<string, string>();        // 和文 → 英文（複製された部品のため）
        static readonly HashSet<int> words = new HashSet<int>();       // 単語ごとに出していた文字送り
        static string speaker;
        static bool simple;
        const float Slot = 2.6f;               // 空欄の幅（em）。上にカードの絵が出る

        static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static FieldInfo wordStart, choiceMesh, punctuation;

        // ---- 差し替え ----
        internal static object[][] Targets()
        {
            return new object[][] {
                new object[] { typeof(TMP_Text), "get_text", "Get" },
                new object[] { typeof(TMP_Text), "set_text", "Set" },
                new object[] { typeof(TextMeshProUGUI), "Awake", "AwakeUi" },
                new object[] { typeof(TextMeshPro), "Awake", "AwakeWorld" },
                new object[] { typeof(TextAnimator), "Awake", "AwakeAnimator" },
                new object[] { typeof(TextAnimator), "AddNext", "AddNext" },
                new object[] { typeof(TextAnimatorSimple), "SetText", "SetSimple" },
                new object[] { typeof(ConversationSpeaker), "Speak", "Speak" },
                new object[] { typeof(StatementNode), "BubbleSpeak", "BubbleSpeak" },
                new object[] { typeof(Actor), "SetTextBubbleState", "BubbleState" },
                new object[] { typeof(BookChoiceNode), "Start", "ChoiceStart" },
                new object[] { typeof(BookChoiceNode), "AnimateWord", "AnimateWord" },
            };
        }

        internal static void Install()
        {
            wordStart = typeof(BookChoiceNode).GetField("wordStartIndex", Any);
            choiceMesh = typeof(BookChoiceNode).GetField("textMesh", Any);
            punctuation = typeof(TextAnimator).GetField("punctuationSet", Any);
            if (wordStart == null || choiceMesh == null || punctuation == null) throw new Exception("fields not found");
            object[][] h = Targets();
            foreach (object[] x in h) Hook.Check(Hook.Find((Type)x[0], (string)x[1]));
            foreach (object[] x in h)
                Hook.Install(Hook.Find((Type)x[0], (string)x[1]), Hook.Find(typeof(Text), (string)x[2]), Hook.Find(typeof(Text), "Old" + x[2]));
        }

        [MethodImpl(MethodImplOptions.NoInlining)] static string OldGet(TMP_Text t) { throw new Exception("1"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldSet(TMP_Text t, string s) { throw new Exception("2"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldAwakeUi(TextMeshProUGUI t) { throw new Exception("3"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldAwakeWorld(TextMeshPro t) { throw new Exception("4"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldAwakeAnimator(TextAnimator t) { throw new Exception("5"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static float OldAddNext(TextAnimator t) { throw new Exception("6"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldSetSimple(TextAnimatorSimple t, string s) { throw new Exception("7"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldSpeak(ConversationSpeaker t, string s, string e, bool a) { throw new Exception("8"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldBubbleSpeak(StatementNode t, string a, string s) { throw new Exception("9"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldBubbleState(Actor t, Luka.ActorState.Types.BubbleState s, bool q) { throw new Exception("10"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldChoiceStart(BookChoiceNode t) { throw new Exception("11"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldAnimateWord(BookChoiceNode t, int s, int n, Action a) { throw new Exception("12"); }

        // ---- 文を渡す・聞く ----
        static string Get(TMP_Text t)
        {
            string s = OldGet(t), en;
            if (string.IsNullOrEmpty(s)) return s;
            State st;
            if (states.TryGetValue(t.GetInstanceID(), out st) && st.On && st.Ja == s) return st.En;
            return s[0] < 128 && s.Length < 4 || !back.TryGetValue(s, out en) ? s : en;
        }

        static void Set(TMP_Text t, string s)
        {
            try { s = Turn(t, s); }
            catch (Exception e) { Entry.Log("Set: " + e); }
            OldSet(t, s);
        }

        // 英文を受け取って部品を日本語用に整え、実際に入れる文を返す。訳が無ければ部品を元に戻して英文を返す
        static string Turn(TMP_Text t, string s)
        {
            State st; int id = t.GetInstanceID();
            states.TryGetValue(id, out st);
            if (st != null && st.On)
            {
                if (s == st.Ja) return s;
                if (string.IsNullOrEmpty(s)) { st.En = st.Ja = ""; return ""; }     // 次の文までの空白。字の設定はそのまま
            }
            string en, ja = null;
            if (!string.IsNullOrEmpty(s))
            {
                if (back.TryGetValue(s, out en)) s = en;
                if (st == null && (Table.Find(s, speaker) != null || simple)) st = Create(t, id);
                if (st == null && IsPage(t)) st = Create(t, id);
                if (st != null)
                {
                    ja = Table.Find(s, speaker);
                    if (ja == null && st.Kind == Kind.Page) ja = Table.Page(s);
                }
                if (ja == null && string.CompareOrdinal(s, 0, "Saved:  ", 0, 8) == 0) { if (st == null) st = Create(t, id); ja = "前回のセーブ：" + s.Substring(8); }
            }
            if (ja == null) { Missed(s); if (st != null && st.On) Restore(t, st); return s; }
            st.En = s;
            st.Ja = Apply(t, st, ja);
            st.Slow = Mathf.Clamp((float)s.Length / Mathf.Max(1, Table.Plain(ja).Length), 1, 2.2f);
            if (st.Ja != s) { if (back.Count > 4000) back.Clear(); back[st.Ja] = s; }
            return st.Ja;
        }

        // 訳の無い英文を log.txt に残す（漏れを見つけるため。同じ文は 1 度、120 件まで）
        static readonly HashSet<string> missed = new HashSet<string>();
        static void Missed(string s)
        {
            if (string.IsNullOrEmpty(s) || missed.Count >= 120 || s.IndexOf(' ') < 0) return;
            int n = 0;
            foreach (char c in s) { if (c >= '\u3040') return; if (c >= 'a' && c <= 'z') n++; }
            if (n > 3 && missed.Add(s)) Entry.Log("no translation: " + s.Replace("\r", "").Replace("\n", "\\n"));
        }

        static T Up<T>(Component c) where T : Component
        {
            for (Transform p = c.transform; p != null; p = p.parent)
            {
                T r = p.GetComponent<T>();
                if (r != null) return r;
            }
            return null;
        }

        static bool IsPage(TMP_Text t)
        {
            Book b = Up<Book>(t);
            return b != null && b.textAnimator != null && b.textAnimator.textMesh == t;
        }

        static State Create(TMP_Text t, int id)
        {
            State st = new State();
            st.Kind = Up<DialogBubble>(t) != null ? Kind.Dialog : Up<TextAnimatorSimple>(t) != null ? Kind.Bubble : IsPage(t) ? Kind.Page
                : Up<ToDoPopup>(t) != null ? Kind.Popup : Up<ToDoList>(t) != null ? Kind.List : Kind.Plain;
            if (states.Count > 3000) Sweep();
            states[id] = st;
            return st;
        }

        static void Sweep()
        {
            HashSet<int> live = new HashSet<int>();
            foreach (TMP_Text t in Resources.FindObjectsOfTypeAll<TMP_Text>()) live.Add(t.GetInstanceID());
            foreach (int id in new List<int>(states.Keys)) if (!live.Contains(id)) states.Remove(id);
        }

        static bool Heavy(TMP_FontAsset f)
        {
            string n = f == null ? "" : f.name;
            return n.StartsWith("Paytone") || n == "menus" || n.StartsWith("PlayfairDisplay") || n.StartsWith("Limelight") || n.StartsWith("Caveat SDF outlined");
        }

        static string Apply(TMP_Text t, State st, string ja)
        {
            if (!st.On)
            {
                st.Font = t.font; st.Material = t.fontSharedMaterial;
                st.Size = t.fontSize; st.LineSpacing = t.lineSpacing; st.CharSpacing = t.characterSpacing; st.Wrap = t.enableWordWrapping;
                if (Fonts.Mine.Contains(st.Font)) st.Font = null;           // 日本語のまま複製された部品
                st.On = true;
            }
            else
            {
                if (t.enableWordWrapping) st.Wrap = true;                   // 日本語を出したあとで、ゲームが設定を変えた
                if (t.fontSize != st.Used) st.Size = t.fontSize;
            }
            if (st.Font != null)
            {
                TMP_FontAsset f = Heavy(st.Font) ? Fonts.Bold : Fonts.Medium;
                Material m = Fonts.Variant(st.Material, f);
                if (t.font != f) t.font = f;
                if (t.fontSharedMaterial != m) t.fontSharedMaterial = m;
            }
            t.characterSpacing = 0;
            ja = Fonts.Tags(ja);

            Rect r = t.rectTransform.rect; Vector4 g = t.margin;
            float w = r.width - g.x - g.z, h = r.height - g.y - g.w, size = st.Size, used = size, pitch;
            bool heavy = st.Font != null && Heavy(st.Font);
            Advance adv = heavy ? (Advance)((c, b) => Fonts.Width(c, true)) : Fonts.Width;
            string o; bool own = false;                                     // own：TextMeshPro 自身に折り返させる
            switch (st.Kind)
            {
                case Kind.Dialog:
                    pitch = 1.25f;
                    o = Layout.Fit(ja, w > size * 3 ? w : 482, h > size ? h : 190, size * 0.93f, pitch, 0.6f, adv, true, out used);
                    break;
                case Kind.Bubble:
                    pitch = 1.22f; used = size * 0.9f;
                    int n; float x;
                    o = Layout.Wrap(ja, used * (Table.Plain(ja).Length > 40 ? 17 : 14), used, adv, true, out n, out x);
                    break;
                case Kind.Page:
                    pitch = 1.5f;
                    int k = ja.IndexOf("___");
                    if (k >= 0) ja = ja.Substring(0, k) + new string('_', Mathf.CeilToInt(Slot / Mathf.Max(0.2f, Fonts.Width('_', false)))) + ja.Substring(k + 3);
                    o = Layout.Fit(ja, w > size * 3 ? w : 834, h > size * 3 ? h : 884, size * 0.95f, pitch, 0.7f, adv, false, out used);
                    break;
                case Kind.Popup:                                            // やることの紙。3 行までで紙に収める
                    pitch = 1.1f;
                    o = Layout.Fit(ja, w > size * 3 ? w : 535, 92, size * 0.93f, pitch, 0.5f, adv, true, out used);
                    break;
                case Kind.List:                                             // やることの一覧。開いた直後は幅がまだ決まっていない
                    pitch = 1.2f;
                    o = Layout.Fit(ja, w > 200 && w < 905 ? w : 870, 0, size * 0.93f, pitch, 0.6f, adv, true, out used);
                    break;
                default:
                    pitch = Mathf.Clamp(1.25f + st.LineSpacing / 100, 1.15f, 1.6f);
                    if (st.Wrap && w > size * 3) o = Layout.Fit(ja, w, h > size * 2.4f ? h : 0, size * 0.93f, pitch, 0.6f, adv, true, out used);
                    else if (heavy && w > size * 3) { int m1; float x1; used = size * 0.93f; o = ja; Layout.Wrap(ja, 1e9f, used, adv, false, out m1, out x1); if (x1 > w * 1.1f) used *= w * 1.1f / x1; }
                    else { used = size * 0.93f; o = ja; own = st.Wrap; }
                    if (!st.Wrap && st.Font != null && ja.IndexOf('\n') >= 0)     // 隣に英語の列が並ぶ（スタッフロール）ので、行送りを元の書体とぴったり合わせる
                    {
                        UnityEngine.TextCore.FaceInfo f0 = st.Font.faceInfo;
                        pitch = (f0.lineHeight / f0.pointSize * f0.scale + st.LineSpacing / 100) * size / used;
                    }
                    break;
            }
            t.enableWordWrapping = own;                                   // 改行は自分で入れたものだけにする
            t.lineSpacing = (pitch - 1.2f) * 100;
            t.fontSize = st.Used = used;
            return Table.Plain(o);
        }

        static void Restore(TMP_Text t, State st)
        {
            st.On = false; st.Ja = null;
            if (st.Font != null) { t.font = st.Font; if (st.Material != null) t.fontSharedMaterial = st.Material; }
            t.fontSize = st.Size; t.lineSpacing = st.LineSpacing; t.characterSpacing = st.CharSpacing; t.enableWordWrapping = st.Wrap;
        }

        // ---- 最初から部品に書かれている文 ----
        static void AwakeUi(TextMeshProUGUI t) { OldAwakeUi(t); Static(t); }
        static void AwakeWorld(TextMeshPro t) { OldAwakeWorld(t); Static(t); }

        static void Static(TMP_Text t)
        {
            try
            {
                string s = OldGet(t);
                if (string.IsNullOrEmpty(s) || s.Length > 2000 || Table.Find(s, null) == null) return;
                OldSet(t, Turn(t, s));
            }
            catch (Exception e) { Entry.Log("Static: " + e); }
        }

        internal static void Scan()
        {
            foreach (TMP_Text t in Resources.FindObjectsOfTypeAll<TMP_Text>())
                if (t != null && t.gameObject.scene.handle != 0) Static(t);
        }

        // ---- 文字送り ----
        static void AwakeAnimator(TextAnimator a)
        {
            OldAwakeAnimator(a);
            try
            {
                HashSet<char> p = (HashSet<char>)punctuation.GetValue(a);
                foreach (char c in "、。，．！？：；…") p.Add(c);
                if (a.animateFullWords)                                     // 日本語には単語の区切りが無いので、1 文字ずつ出す
                {
                    a.animateFullWords = false; words.Add(a.GetInstanceID());
                    if (a.textMesh != null) a.textMesh.maxVisibleWords = 99999;
                }
            }
            catch (Exception e) { Entry.Log("AwakeAnimator: " + e); }
        }

        static float AddNext(TextAnimator a)
        {
            float r = OldAddNext(a);
            if (r <= 0 || a.textMesh == null) return r;
            State st;
            bool on = states.TryGetValue(a.textMesh.GetInstanceID(), out st) && st.On;
            if (words.Contains(a.GetInstanceID()))
            {
                TMP_TextInfo f = a.textMesh.textInfo; int i = a.textMesh.maxVisibleCharacters - 1;
                bool stop = f != null && i >= 0 && i < f.characterCount && ",.?!:;、。！？：…".IndexOf(f.characterInfo[i].character) >= 0;
                if (stop) return f.characterInfo[i].character == '…' ? r * 0.5f : r;
                return r / (on ? 2.6f : 5);                                 // 元の速さは「1 秒に何語」
            }
            return on ? r * st.Slow : r;
        }

        // 頭上の吹き出し。文の長さで文字送りをするので、和文を渡す
        static void SetSimple(TextAnimatorSimple a, string s)
        {
            simple = true;
            try { if (a.textMesh != null && !string.IsNullOrEmpty(s)) s = Turn(a.textMesh, s); }
            catch (Exception e) { Entry.Log("SetSimple: " + e); }
            try { OldSetSimple(a, s); }
            finally { simple = false; }
        }

        // ---- だれの台詞か ----
        static void Speak(ConversationSpeaker c, string text, string expression, bool animate)
        {
            speaker = c.speaker != null ? c.speaker.name : null;
            try { OldSpeak(c, text, expression, animate); } finally { speaker = null; }
        }

        static void BubbleSpeak(StatementNode n, string actor, string text)
        {
            speaker = actor;
            try { OldBubbleSpeak(n, actor, text); } finally { speaker = null; }
        }

        static void BubbleState(Actor a, Luka.ActorState.Types.BubbleState s, bool silent)
        {
            speaker = a.name;
            try { OldBubbleState(a, s, silent); } finally { speaker = null; }
        }

        // ---- 言葉を空欄にはめる場面 ----
        static void ChoiceStart(BookChoiceNode n)
        {
            OldChoiceStart(n);
            try
            {
                TMP_Text t = (TMP_Text)choiceMesh.GetValue(n); State st;
                if (t == null || !states.TryGetValue(t.GetInstanceID(), out st) || !st.On) return;
                TMP_TextInfo f = t.textInfo;
                for (int i = 0; i + 2 < f.characterCount; i++)
                    if (f.characterInfo[i].character == '_' && f.characterInfo[i + 1].character == '_' && f.characterInfo[i + 2].character == '_')
                    {
                        wordStart.SetValue(n, i);
                        return;
                    }
                Entry.Log("slot not found: " + st.Ja);
            }
            catch (Exception e) { Entry.Log("ChoiceStart: " + e); }
        }

        static void AnimateWord(BookChoiceNode n, int start, int length, Action done)
        {
            try
            {
                TMP_Text t = (TMP_Text)choiceMesh.GetValue(n); State st;
                if (t != null && Fonts.Ink != null && states.TryGetValue(t.GetInstanceID(), out st) && st.On)
                {
                    t.ForceMeshUpdate(false, false);
                    TMP_TextInfo f = t.textInfo; int a = -1, b = -1;
                    for (int i = f.characterCount - 1; i >= 0; i--)          // いちばん後ろにある、はめた言葉
                        if (f.characterInfo[i].fontAsset == Fonts.Ink && f.characterInfo[i].isVisible) { a = i; if (b < 0) b = i; }
                        else if (b >= 0) break;
                    if (a >= 0) { start = a; length = b - a + 1; }
                    else Entry.Log("word not found: " + st.Ja);
                }
            }
            catch (Exception e) { Entry.Log("AnimateWord: " + e); }
            OldAnimateWord(n, start, length, done);
        }
    }
}
