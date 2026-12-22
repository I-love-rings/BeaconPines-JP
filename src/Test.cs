// 確認用（配布版には入らない）
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace BeaconPinesJP
{
    class Dummy
    {
        public int N = 5; public string S = "abc";
        public virtual string Name() { try { return S + N; } finally { N++; } }
        public void Put(string s, int k, bool b, Action a) { try { S = s + k + b; if (a != null) a(); } finally { N++; } }
        public float Next() { try { return N * 1.5f; } finally { N++; } }
    }
    static class DummyHook
    {
        internal static int calls;
        static string Name(Dummy d) { calls++; return "[" + OldName(d) + "]"; }
        static void Put(Dummy d, string s, int k, bool b, Action a) { calls++; OldPut(d, s + "!", k + 1, b, a); }
        static float Next(Dummy d) { calls++; return OldNext(d) * 2; }
        [MethodImpl(MethodImplOptions.NoInlining)] static string OldName(Dummy d) { throw new Exception("a"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void OldPut(Dummy d, string s, int k, bool b, Action a) { throw new Exception("b"); }
        [MethodImpl(MethodImplOptions.NoInlining)] static float OldNext(Dummy d) { throw new Exception("c"); }
    }

    public static class HostTest
    {
        public static string Run()
        {
            StringBuilder o = new StringBuilder();
            Dummy d = new Dummy(); Dummy early = new Dummy(); early.Name(); early.Put("x", 1, true, null); early.Next();
            foreach (string n in new string[] { "Name", "Put", "Next" })
                Hook.Install(Hook.Find(typeof(Dummy), n), Hook.Find(typeof(DummyHook), n), Hook.Find(typeof(DummyHook), "Old" + n));
            for (int i = 0; i < 20000; i++) { d.Name(); d.Next(); string g = new string((char)120, 3000); }
            d = new Dummy(); int hit = 0;
            o.AppendLine(d.Name() + " " + d.Next() + " calls=" + DummyHook.calls);
            d.Put("s", 3, true, delegate { hit++; }); o.AppendLine(d.S + " hit=" + hit + " (期待: [abc5] 18 / s!4True hit=1)");
            foreach (object[] x in Text.Targets())
                try { o.AppendLine(((Type)x[0]).Name + "." + x[1] + " " + Hook.Check(Hook.Find((Type)x[0], (string)x[1])) + " / " + Hook.Check(Hook.Find(typeof(Text), (string)x[2])) + " " + Same((Type)x[0], (string)x[1], (string)x[2])); }
                catch (Exception e) { o.AppendLine(((Type)x[0]).Name + "." + x[1] + " NG " + e.Message); }
            o.AppendLine(typeof(Text).GetMethod("OldGet", BindingFlags.Static | BindingFlags.NonPublic).GetMethodImplementationFlags().ToString());
            Table.Load("ja.txt"); o.AppendLine("table " + Table.Count + " breaks " + Table.LoadBreaks("kugiri.txt"));
            o.AppendLine("font icall " + (UnityEngine.Font.FromFile("x") is object ? "ok" : "NG"));
            return o.ToString();
        }

        // 引数の数と型が、差し替え先・元を呼ぶ口と合っているか
        static string Same(Type t, string from, string to)
        {
            MethodInfo m = Hook.Find(t, from); ParameterInfo[] p = m.GetParameters();
            foreach (string n in new string[] { to, "Old" + to })
            {
                MethodInfo q = Hook.Find(typeof(Text), n); ParameterInfo[] r = q.GetParameters();
                if (q.ReturnType != m.ReturnType || r.Length != p.Length + 1 || !r[0].ParameterType.IsAssignableFrom(t)) return "NG " + n;
                for (int i = 0; i < p.Length; i++) if (p[i].ParameterType != r[i + 1].ParameterType) return "NG " + n + " " + i;
            }
            return "ok";
        }
    }
}
