// 訳文の表。英文は持たず、英文の照合値（FNV-1a 64bit）と和文だけを持つ。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BeaconPinesJP
{
    public static class Table
    {
        const ulong Seed = 14695981039346656037UL, Prime = 1099511628211UL;
        static readonly Dictionary<ulong, string> T = new Dictionary<ulong, string>();
        public const char Good = '\u200B', Fair = '\u200C';       // 文節の切れ目の目印。読み込むときに和文に差しこみ、行を組むときに取り除く
        public static string Chars = "";

        public static void Load(string file)
        {
            HashSet<char> u = new HashSet<char>();
            T.Clear();
            foreach (string row in File.ReadAllText(file).Split('\n'))
            {
                ulong h; string line = row.TrimEnd('\r');
                if (line.Length < 18 || line[16] != '\t' || !ulong.TryParse(line.Substring(0, 16), System.Globalization.NumberStyles.HexNumber, null, out h)) continue;
                string s = line.Substring(17).Replace("\\n", "\n");
                T[h] = s;
                foreach (char c in s) u.Add(c);
            }
            StringBuilder b = new StringBuilder();
            foreach (char c in u) if (c > ' ') b.Append(c);
            Chars = b.ToString();
        }

        // kugiri.txt：文節の切れ目。無くても動く
        public static int LoadBreaks(string file)
        {
            int n = 0;
            if (!File.Exists(file)) return n;
            foreach (string row in File.ReadAllText(file).Split('\n'))
            {
                string[] p = row.TrimEnd('\r').Split('\t');
                ulong h, k; string s;
                if (p.Length != 3 || !ulong.TryParse(p[0], System.Globalization.NumberStyles.HexNumber, null, out h) || !T.TryGetValue(h, out s)) continue;
                if (!ulong.TryParse(p[1], System.Globalization.NumberStyles.HexNumber, null, out k) || (Hash(s, Seed) & 0xffffffff) != k) continue;     // 書き換えられた和文
                StringBuilder b = new StringBuilder(); int from = 0; bool ok = true;
                foreach (string q in p[2].Split(','))
                {
                    int i; bool fair = q.EndsWith("b");
                    if (!int.TryParse(fair ? q.Substring(0, q.Length - 1) : q, out i) || i < from || i > s.Length) { ok = false; break; }
                    b.Append(s, from, i - from).Append(fair ? Fair : Good); from = i;
                }
                if (ok) { T[h] = b.Append(s, from, s.Length - from).ToString(); n++; }
            }
            return n;
        }

        public static string Plain(string s)
        {
            return s.IndexOf(Good) < 0 && s.IndexOf(Fair) < 0 ? s : s.Replace(Good.ToString(), "").Replace(Fair.ToString(), "");
        }

        public static int Count { get { return T.Count; } }

        public static ulong Hash(string s, ulong h)
        {
            foreach (char c in s) if (c != '\r') h = unchecked((h ^ c) * Prime);
            return h;
        }

        public static string Find(string en, string speaker)
        {
            string r;
            if (!string.IsNullOrEmpty(speaker) && T.TryGetValue(Hash(en, Hash(speaker + "\u0001", Seed)), out r)) return r;
            return T.TryGetValue(Hash(en, Seed), out r) ? r : null;
        }

        // 本のページは、いくつもの文を継ぎ足して 1 つの文字列になっている。先頭から、いちばん長く合う部品に区切って訳す
        public static string Page(string en)
        {
            StringBuilder o = new StringBuilder();
            int p = 0; bool any = false;
            while (p < en.Length)
            {
                ulong h = Seed; string hit = null; int to = p;
                for (int i = p; i < en.Length; i++)
                {
                    if (en[i] != '\r') h = unchecked((h ^ en[i]) * Prime);
                    string r;
                    if (T.TryGetValue(h, out r)) { hit = r; to = i + 1; }
                }
                if (hit != null) { o.Append(hit); p = to; any = true; continue; }
                if (en[p] != '\r') o.Append(en[p]);              // 訳の無い所は 1 文字ずつ原文のまま進む
                p++;
            }
            return any ? o.ToString() : null;
        }
    }
}
