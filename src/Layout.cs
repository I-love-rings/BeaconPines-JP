// 日本語の行の組み立て。幅に合わせて、文節らしい切れ目と禁則を見て改行を入れる（Unity に依存しない）。
using System;
using System.Collections.Generic;
using System.Text;

namespace BeaconPinesJP
{
    public delegate float Advance(char c, bool bold);     // 1 em を 1 とした文字の幅

    public static class Layout
    {
        const string Close = ")]}｝〕〉》」』】〙〗〟’”｠»］）、。，．・：；？！?!,.:;…‥—―ー゛゜ヽヾゝゞ々〻ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶ〜～‐゠–％%‰℃♪";
        const string Open = "([｛〔〈《「『【〘〖〝‘“｟«［（{＄$￥#＃";
        const float Never = 1000;

        class Item { public string Tags = ""; public char C, Hint; public float W; public bool Tie; public float Cost; }

        static float worst;      // 直前の Wrap で、いちばん悪い切れ目の悪さ

        // text に改行を入れて返す。width と size は同じ単位。balance は行の長さをそろえる組み方（吹き出し用）
        public static string Wrap(string text, float width, float size, Advance adv, bool balance, out int lines, out float widest)
        {
            StringBuilder o = new StringBuilder();
            lines = 0; widest = 0; worst = 0; char hint = '\0'; bool hints = text.IndexOf(Table.Good) >= 0 || text.IndexOf(Table.Fair) >= 0;
            List<float> sizes = new List<float>(); sizes.Add(size);
            bool ink = false, first = false; int bold = 0;
            int p = 0;
            while (true)
            {
                List<Item> l = new List<Item>();
                StringBuilder tags = new StringBuilder();
                bool end = true;
                while (p < text.Length)
                {
                    char c = text[p];
                    if (c == '\n') { p++; end = false; break; }
                    if (c == Table.Good || c == Table.Fair) { hint = c; p++; continue; }
                    int q;
                    if (c == '<' && (q = text.IndexOf('>', p)) > p)
                    {
                        string t = text.Substring(p, q - p + 1); p = q + 1; tags.Append(t);
                        if (t == "<b>") bold++;
                        else if (t == "</b>") bold = Math.Max(0, bold - 1);
                        else if (t == "</size>") { if (sizes.Count > 1) sizes.RemoveAt(sizes.Count - 1); }
                        else if (t.StartsWith("<size=")) sizes.Add(Size(t.Substring(6, t.Length - 7).Trim('"'), size, sizes[sizes.Count - 1]));
                        else if (t.StartsWith("<font=") && t.IndexOf("ink") > 0) { ink = true; first = true; }
                        else if (t == "</font>") ink = false;
                        continue;
                    }
                    Item it = new Item();
                    it.Tags = tags.ToString(); tags.Length = 0;
                    it.C = c; it.Hint = hint; hint = '\0'; it.Tie = ink && !first; first = false;           // チャームの語の途中では折らない
                    it.W = adv(c, bold > 0) * sizes[sizes.Count - 1];
                    l.Add(it); p++;
                }
                for (int i = 1; i < l.Count; i++) l[i].Cost = l[i].Tie ? Never : Cost(l, i, hints);
                List<int> cut = l.Count == 0 ? new List<int>() : balance ? Balance(l, width, size) : Greedy(l, width, size);
                foreach (int k in cut) worst = Math.Max(worst, l[k].Cost);
                int from = 0;
                for (int k = 0; k <= cut.Count; k++)
                {
                    int to = k < cut.Count ? cut[k] : l.Count;
                    int last = to; if (k < cut.Count) while (last > from && Space(l[last - 1].C)) last--;     // 行の終わりの空白は落とす
                    float w = 0;
                    for (int i = from; i < to; i++)
                    {
                        o.Append(l[i].Tags);
                        if (i < last) { o.Append(l[i].C); w += l[i].W; }
                    }
                    if (w > widest) widest = w;
                    lines++;
                    if (k < cut.Count) o.Append('\n');
                    from = to;
                }
                o.Append(tags);
                if (end) return o.ToString();
                o.Append('\n');
            }
        }

        static float Size(string v, float size, float now)
        {
            float f;
            bool pc = v.EndsWith("%"), rel = v.StartsWith("+") || v.StartsWith("-");
            if (!float.TryParse(v.TrimEnd('%'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) return now;
            return pc ? size * f / 100 : rel ? size + f : f;
        }

        static bool Space(char c) { return c == ' ' || c == '\u3000'; }
        static bool Kana(char c) { return c >= '\u3041' && c <= '\u309F'; }
        static bool Kata(char c) { return c >= '\u30A1' && c <= '\u30FE' && c != '・'; }
        static bool Kanji(char c) { return c >= '\u4E00' && c <= '\u9FFF' || c == '々' || c == '〆'; }
        static bool Latin(char c) { return c < 0x250 && c > ' ' && (char.IsLetterOrDigit(c) || c == '\'' || c == '.' || c == '-' || c == '_' || c == '&'); }

        // i 番目の文字の前で改行するときの悪さ
        static float Cost(List<Item> l, int i, bool hints)
        {
            char h = l[i].Hint, a = l[i - 1].C, b = l[i].C;
            if (h != '\0' && Close.IndexOf(b) < 0 && Open.IndexOf(a) < 0) return h == Table.Good ? 1 : 5;
            float c = Cost(l, i);
            if (hints && c < Never && Letter(a) && Letter(b)) c += 15;      // 文節がわかっているので、それ以外の所では切らない
            return c;
        }

        static bool Letter(char c) { return Kana(c) || Kata(c) || Kanji(c); }

        static float Cost(List<Item> l, int i)
        {
            char a = l[i - 1].C, b = l[i].C;
            if (Space(b)) return Never;                         // 空白は前の行に残す
            if (Close.IndexOf(b) >= 0 || Open.IndexOf(a) >= 0) return Never;
            if (Space(a)) return i > 1 && Latin(l[i - 2].C) && Latin(b) ? 2 : 0;
            if (Latin(a) && Latin(b)) return Never;
            if (a == '」' || a == '』' || a == '”' || a == '）') return Kana(b) ? 6 : 0.5f;
            if ("。！？!?".IndexOf(a) >= 0) return 0;
            if (a == '、') return 0.3f;
            if (a == '…' || a == '―') return Kana(b) ? 2 : 0.5f;
            if (Open.IndexOf(b) >= 0) return 0.5f;
            if (a == '・') return 4;
            if (a == 'っ' || a == 'ッ' || a == 'ん' && i > 1 && l[i - 2].C == '真') return 20;
            if (Kana(a))
            {
                if (!Kana(b)) return a == 'お' || a == 'ご' ? 11 : 1;
                if (a == 'を') return 1;
                if ("んらりるれろえずぎ".IndexOf(b) >= 0 || a == 'な' && (b == 'い' || b == 'く')) return 20;
                if ("はがをにのもよねなかわけげくてた".IndexOf(b) >= 0) return 13;
                return "はがにへとでものて".IndexOf(a) >= 0 ? 5 : 10;
            }
            if (Kanji(a)) return Kana(b) ? 14 : Kanji(b) ? 10 : 4;
            if (Kata(a)) return Kata(b) ? 20 : Kana(b) ? 11 : 4;
            return Kana(b) ? 11 : 5;
        }

        static float Width(float[] sum, List<Item> l, int i, int j)
        {
            int e = j; while (e > i && Space(l[e - 1].C)) e--;
            return sum[e] - sum[i];
        }

        static float[] Sum(List<Item> l)
        {
            float[] s = new float[l.Count + 1];
            for (int i = 0; i < l.Count; i++) s[i + 1] = s[i] + l[i].W;
            return s;
        }

        // 本のページ：上から順に詰める。後ろに文が足されても、前の行はできるだけ動かない
        static List<int> Greedy(List<Item> l, float width, float size)
        {
            float[] s = Sum(l); List<int> cut = new List<int>(); int from = 0;
            while (Width(s, l, from, l.Count) > width + 0.01f)
            {
                int best = -1; float bc = float.MaxValue; int max = from + 1;
                for (int j = from + 1; j < l.Count && Width(s, l, from, j) <= width + 0.01f; j++)
                {
                    max = j;
                    if (l[j].Cost >= Never) continue;
                    float c = l[j].Cost + (width - Width(s, l, from, j)) / size * 1.4f;
                    if (c <= bc) { bc = c; best = j; }
                }
                if (best < 0) best = max;
                cut.Add(best); from = best;
            }
            return cut;
        }

        // 吹き出し：行数が少なく、切れ目がよく、長さのそろった組み方を選ぶ。切れ目がよくなるなら 1 行ふやす
        static List<int> Balance(List<Item> l, float width, float size)
        {
            float[] s = Sum(l); int n = l.Count, max = Greedy(l, width, size).Count + 3;
            if (Width(s, l, 0, n) <= width + 0.01f) return new List<int>();
            float[,] best = new float[max + 1, n + 1]; int[,] prev = new int[max + 1, n + 1];
            for (int k = 0; k <= max; k++) for (int j = 0; j <= n; j++) best[k, j] = float.MaxValue;
            best[0, 0] = 0;
            float total = float.MaxValue; int lines = 0;
            for (int k = 1; k <= max; k++)
            {
                for (int j = 1; j <= n; j++)
                {
                    float bc = j < n ? l[j].Cost : 0;
                    if (bc >= Never) continue;
                    for (int i = j - 1; i >= 0; i--)
                    {
                        float w = Width(s, l, i, j);
                        if (w > width + 0.01f) break;
                        if (best[k - 1, i] == float.MaxValue) continue;
                        float e = (width - w) / size, c = best[k - 1, i] + bc + e * e * 0.12f;
                        if (c < best[k, j]) { best[k, j] = c; prev[k, j] = i; }
                    }
                }
                if (best[k, n] < float.MaxValue && best[k, n] + k * 5 < total) { total = best[k, n] + k * 5; lines = k; }
            }
            if (lines == 0) return Greedy(l, width, size);
            List<int> cut = new List<int>();
            for (int k = lines, j = n; k > 1; k--) { j = prev[k, j]; cut.Insert(0, j); }
            return cut;
        }

        // 枠に入る大きさを探す。height が 0 以下なら高さは見ない。語の途中で切れるくらいなら、少しだけ字を小さくする
        public static string Fit(string text, float width, float height, float size, float pitch, float min, Advance adv, bool balance, out float used)
        {
            string keep = null; float ku = 0, kw = float.MaxValue;
            for (used = size; ; used -= size * 0.04f)
            {
                int n; float w;
                string r = Wrap(text, width, used, adv, balance, out n, out w);
                bool ok = w <= width + 0.01f && (height <= 0 || n * pitch * used <= height + (pitch - 1) * used), last = used - size * 0.04f < size * min;
                if (ok && worst < 9 && (keep == null || worst < kw)) return r;
                if (ok && worst < kw) { keep = r; ku = used; kw = worst; }
                if (keep != null && (!balance || used < ku - size * 0.11f || last)) { used = ku; return keep; }
                if (last) return r;
            }
        }
    }
}
