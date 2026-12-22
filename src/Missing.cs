extern alias text;
// ゲームに付いてくる .NET と Unity の DLL は、使わない部分が削られている。足りないものだけ、ここで補う。
using System;

namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor, Inherited = false)]
    sealed class MethodImplAttribute : Attribute { public MethodImplAttribute(MethodImplOptions o) { } }
}

namespace UnityEngine
{
    // UnityPlayer.dll の中には残っている「ファイルからフォントを作る」関数。名前（UnityEngine.Font::Internal_CreateFontFromPath）で結び付く
    static class Font
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.InternalCall)]
        static extern void Internal_CreateFontFromPath(text::UnityEngine.Font self, string path);

        internal static text::UnityEngine.Font FromFile(string path)
        {
            text::UnityEngine.Font f = (text::UnityEngine.Font)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(text::UnityEngine.Font));
            Internal_CreateFontFromPath(f, path);
            return f;
        }
    }
}
