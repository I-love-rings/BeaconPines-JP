// 日本語の文字。同梱の Zen Maru Gothic から、訳文に出る文字をまとめて作る。ゲームのフォント資産は変えない。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace BeaconPinesJP
{
    static class Fonts
    {
        const int Point = 60, Pad = 6, Atlas = 4096;
        internal static TMP_FontAsset Medium, Bold;
        internal static readonly HashSet<TMP_FontAsset> Mine = new HashSet<TMP_FontAsset>();
        static readonly Dictionary<string, Material> variants = new Dictionary<string, Material>();
        static readonly Dictionary<string, string> tagged = new Dictionary<string, string>();
        static readonly Dictionary<char, float> wm = new Dictionary<char, float>(), wb = new Dictionary<char, float>();
        internal static TMP_FontAsset Ink;

        internal static void Make()
        {
            DateTime t0 = DateTime.Now;
            BindingFlags any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            object sh = typeof(ShaderUtilities).GetProperty("ShaderRef_MobileSDF", any).GetValue(null, null);
            if ((UnityEngine.Object)sh == null)                             // 念のため。無ければゲームの字と同じシェーダーを使う
                typeof(ShaderUtilities).GetField("k_ShaderRef_MobileSDF", any).SetValue(null, TMP_Settings.defaultFontAsset.material.shader);
            string chars = Characters();
            Medium = Load("ZenMaruGothic-Medium.ttf", "BPJP_Medium", chars, wm);
            Bold = Load("ZenMaruGothic-Bold.ttf", "BPJP_Bold", chars, wb);
            Entry.Log("fonts: " + (int)(DateTime.Now - t0).TotalMilliseconds + " ms");
        }

        static string Characters()
        {
            HashSet<char> u = new HashSet<char>();
            for (char c = ' '; c < 127; c++) u.Add(c);
            for (char c = '\u3041'; c <= '\u3096'; c++) u.Add(c);
            for (char c = '\u30A1'; c <= '\u30FC'; c++) u.Add(c);
            foreach (char c in "…―—“”‘’・、。「」『』（）！？：～〜\u3000" + Table.Chars) u.Add(c);
            StringBuilder b = new StringBuilder();
            foreach (char c in u) if (c >= ' ') b.Append(c);
            return b.ToString();
        }

        static TMP_FontAsset Load(string file, string name, string chars, Dictionary<char, float> widths)
        {
            string path = Path.Combine(Entry.Dir, file);
            if (!File.Exists(path)) throw new Exception(file + " not found");
            var f = Font.FromFile(path);
            TMP_FontAsset a = TMP_FontAsset.CreateFontAsset(f, Point, Pad, GlyphRenderMode.SDFAA, Atlas, Atlas, AtlasPopulationMode.Dynamic, true);
            f.hideFlags = HideFlags.HideAndDontSave;
            if (a == null || a.faceInfo.pointSize != Point) throw new Exception(file + ": font could not be opened");
            string miss = "";
            for (int i = 0; i < chars.Length; i += 256)
            {
                string m;
                if (!a.TryAddCharacters(chars.Substring(i, Math.Min(256, chars.Length - i)), out m)) miss += m;
            }
            FaceInfo fi = a.faceInfo;
            fi.ascentLine = Point * 0.92f; fi.descentLine = Point * -0.20f; fi.lineHeight = Point * 1.2f; fi.baseline = 0; fi.scale = 1;
            Face(a, fi);
            a.boldSpacing = 0; a.italicStyle = 15;
            Name(a, name);
            Keep(a);
            foreach (KeyValuePair<uint, TMP_Character> p in a.characterLookupTable)
                if (p.Key < 0x10000 && p.Value.glyph != null) widths[(char)p.Key] = p.Value.glyph.metrics.horizontalAdvance / Point;
            Entry.Log(name + ": " + a.characterTable.Count + " / " + chars.Length + " characters, " + a.atlasTextures.Length + " texture(s)" + (string.IsNullOrEmpty(miss) ? "" : ", missing " + miss));
            if (a.characterTable.Count < 200) throw new Exception(file + ": glyphs could not be made");
            return a;
        }

        internal static float Width(char c, bool bold)
        {
            float w;
            return (bold ? wb : wm).TryGetValue(c, out w) ? w : c < 0x250 ? 0.6f : 1;
        }

        static void Face(TMP_FontAsset a, FaceInfo fi)
        {
            typeof(TMP_FontAsset).GetField("m_FaceInfo", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(a, fi);
        }

        static void Name(TMP_FontAsset a, string name)
        {
            a.name = name;
            a.hashCode = TMP_TextUtilities.GetSimpleHashCode(name);
            if (a.material != null)
            {
                a.material.name = name + " Material";
                a.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(a.material.name);
            }
        }

        static void Keep(TMP_FontAsset a)
        {
            Mine.Add(a);
            a.hideFlags = HideFlags.HideAndDontSave;
            if (a.material != null) a.material.hideFlags = HideFlags.HideAndDontSave;
            foreach (Texture2D t in a.atlasTextures) if (t != null) t.hideFlags = HideFlags.HideAndDontSave;
        }

        // 元のマテリアルの色・縁取り・影をそのまま使い、文字の絵だけ日本語のものにする
        internal static Material Variant(Material m, TMP_FontAsset a)
        {
            if (m == null) return a.material;
            string key = m.GetInstanceID() + "/" + a.name;
            Material v;
            if (variants.TryGetValue(key, out v) && v != null) return v;
            v = new Material(m);
            v.name = m.name + " / " + a.name;
            v.hideFlags = HideFlags.HideAndDontSave;
            v.SetTexture(ShaderUtilities.ID_MainTex, a.atlasTexture);
            v.SetFloat(ShaderUtilities.ID_GradientScale, Pad + 1);
            v.SetFloat(ShaderUtilities.ID_TextureWidth, Atlas);
            v.SetFloat(ShaderUtilities.ID_TextureHeight, Atlas);
            v.SetFloat(ShaderUtilities.ID_WeightNormal, 0);
            v.SetFloat(ShaderUtilities.ID_WeightBold, 0.6f);
            // 画数の多い字がつぶれないように、太らせ方と縁取りを控えめにする
            if (v.HasProperty("_FaceDilate")) v.SetFloat("_FaceDilate", Mathf.Min(m.GetFloat("_FaceDilate"), 0.08f));
            if (v.HasProperty("_OutlineWidth")) v.SetFloat("_OutlineWidth", Mathf.Min(m.GetFloat("_OutlineWidth"), 0.2f));
            variants[key] = v;
            return v;
        }

        // 文中の <font="…"> を、同じ色のまま日本語の字にしたフォントの名前に置き換える
        internal static string Tags(string s)
        {
            int p = 0;
            while ((p = s.IndexOf("<font=", p)) >= 0)
            {
                int q = s.IndexOf('>', p);
                if (q < 0) break;
                string name = s.Substring(p + 6, q - p - 6).Trim('"'), to = Tag(name);
                s = s.Substring(0, p) + "<font=\"" + to + "\">" + s.Substring(q + 1);
                p += 6;
            }
            return s;
        }

        static string Tag(string name)
        {
            string to;
            if (tagged.TryGetValue(name, out to)) return to;
            to = name;
            if (name != "squares" && !name.StartsWith("BPJP"))
            {
                TMP_FontAsset o = Resources.Load<TMP_FontAsset>(TMP_Settings.defaultFontAssetPath + name);
                if (o == null) Entry.Log("font " + name + " not found");
                else
                {
                    TMP_FontAsset a = UnityEngine.Object.Instantiate(Bold);
                    a.material = Variant(o.material, Bold);
                    Name(a, "BPJP_" + name);
                    a.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    a.fallbackFontAssetTable.Add(Bold);
                    a.ReadFontAssetDefinition();
                    a.boldSpacing = 0;
                    Keep(a);
                    MaterialReferenceManager.AddFontAsset(a);
                    if (name == "ink_font") Ink = a;
                    to = a.name;
                }
            }
            tagged[name] = to;
            return to;
        }
    }
}
