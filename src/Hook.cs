// ゲームのメソッドの先頭を書き換えて、こちらのメソッドへ飛ばす（32bit 用。メモリの中だけで、ファイルは変えない）。
using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace BeaconPinesJP
{
    public static unsafe class Hook
    {
        [DllImport("kernel32")] static extern bool VirtualProtect(IntPtr p, UIntPtr n, uint prot, out uint old);
        [DllImport("kernel32")] static extern IntPtr VirtualAlloc(IntPtr p, UIntPtr n, uint type, uint prot);
        [DllImport("kernel32")] static extern bool FlushInstructionCache(IntPtr proc, IntPtr p, UIntPtr n);

        [DllImport("mono-2.0-bdwgc", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr mono_compile_method(IntPtr method);

        static IntPtr Code(MethodInfo m)
        {
            IntPtr p = mono_compile_method(m.MethodHandle.Value);
            if (p == IntPtr.Zero) throw new Exception(m.Name + ": not compiled");
            return p;
        }

        const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static MethodInfo Find(Type t, string name)
        {
            MethodInfo m = t.GetMethod(name, All);
            if (m == null) throw new Exception(t.Name + "." + name + " not found");
            return m;
        }

        // 下調べだけ。書き換えられる形でなければ例外にして、何も変えないうちにやめる。
        public static int Check(MethodInfo from) { return Prolog((byte*)Code(from), 5); }

        // from を to へ。original には「元の処理」を呼ぶための空のメソッドを渡す（中身は元の処理へのジャンプに変わる）。
        public static void Install(MethodInfo from, MethodInfo to, MethodInfo original)
        {
            byte* s = (byte*)Code(from);
            byte* d = (byte*)Code(to);
            byte* o = (byte*)Code(original);
            int n = Prolog(s, 5);
            byte* t = (byte*)VirtualAlloc(IntPtr.Zero, (UIntPtr)64, 0x3000, 0x40);
            if (t == null) throw new Exception("VirtualAlloc");
            for (int i = 0; i < n; i++) t[i] = s[i];
            t[n] = 0xE9; *(int*)(t + n + 1) = (int)(s + n - (t + n + 5));
            Jump(o, t);
            Jump(s, d);
        }

        static void Jump(byte* s, byte* d)
        {
            uint old;
            if (!VirtualProtect((IntPtr)s, (UIntPtr)5, 0x40, out old)) throw new Exception("VirtualProtect");
            s[0] = 0xE9; *(int*)(s + 1) = (int)(d - (s + 5));
            FlushInstructionCache((IntPtr)(-1), (IntPtr)s, (UIntPtr)5);
        }

        // mono が作るコードの先頭にある命令だけを数える。知らない命令なら例外。
        static int Prolog(byte* s, int need)
        {
            int n = 0;
            while (n < need)
            {
                byte* p = s + n; byte o = p[0]; int k = 1;
                if (o >= 0x50 && o <= 0x5F || o == 0x90) { }                                    // push / pop / nop
                else if (o == 0x89 || o == 0x8B || o == 0x8D || o == 0x33 || o == 0x31) k += ModRm(p + 1);
                else if (o == 0x83) k += ModRm(p + 1) + 1;
                else if (o == 0x81 || o == 0xC7) k += ModRm(p + 1) + 4;
                else if (o >= 0xB8 && o <= 0xBF || o == 0x68) k += 4;
                else if (o == 0x6A) k += 1;
                else
                {
                    string h = "";
                    for (int i = 0; i < 24; i++) h += s[i].ToString("X2") + " ";
                    throw new Exception("unknown code: " + h);
                }
                n += k;
            }
            return n;
        }

        static int ModRm(byte* p)
        {
            int mod = p[0] >> 6, rm = p[0] & 7, k = 1;
            if (mod == 3) return 1;
            if (rm == 4) { if (mod == 0 && (p[1] & 7) == 5) return 6; k++; }
            else if (mod == 0 && rm == 5) return 5;
            return k + (mod == 1 ? 1 : mod == 2 ? 4 : 0);
        }
    }
}
