using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Dead Orbit / Apply Surface Look: puts the Poly Haven (CC0) textures on the station materials,
    /// with normal maps, Quest-friendly import settings (ASTC, mipmaps, max 1024) and world-scale tiling.
    /// The station meshes carry box-projected UVs (1 UV unit = 1 m) from build_station.py.
    /// </summary>
    public static class DeadOrbitLook
    {
        const string Tex = "Assets/DeadOrbit/Textures/PolyHaven/";
        const string Mat = "Assets/DeadOrbit/Materials/";

        struct Look
        {
            public string tex;          // Poly Haven asset name
            public float metres;        // how many metres one texture repeat covers
            public Color tint;
            public float smooth, metal, bump;
        }

        static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            { "DO_Panel",      new Look { tex = "anti_skid_tiles",     metres = 2.4f, tint = new Color(1.00f, 1.00f, 1.00f), smooth = 0.35f, metal = 0f,   bump = 0.8f } },
            { "DO_Floor",      new Look { tex = "metal_plate",         metres = 1.2f, tint = new Color(0.70f, 0.72f, 0.75f), smooth = 0.45f, metal = 0.5f, bump = 1.0f } },
            { "DO_Rack",       new Look { tex = "metal_plate_02",      metres = 1.5f, tint = new Color(1.25f, 1.25f, 1.28f), smooth = 0.40f, metal = 0.3f, bump = 0.9f } },
            { "DO_Dark",       new Look { tex = "rubber_tiles",        metres = 1.0f, tint = new Color(0.80f, 0.80f, 0.85f), smooth = 0.30f, metal = 0f,   bump = 0.7f } },
            { "DO_Metal",      new Look { tex = "metal_plate_02",      metres = 0.8f, tint = new Color(1.30f, 1.30f, 1.32f), smooth = 0.55f, metal = 0.6f, bump = 0.6f } },
            { "DO_Rail",       new Look { tex = "rusty_painted_metal", metres = 0.6f, tint = new Color(1.40f, 1.10f, 0.40f), smooth = 0.45f, metal = 0.2f, bump = 0.5f } },
            { "DO_AccentRed",  new Look { tex = "rusty_painted_metal", metres = 1.0f, tint = new Color(1.00f, 0.55f, 0.50f), smooth = 0.40f, metal = 0.1f, bump = 0.6f } },
            { "DO_AccentBlue", new Look { tex = "metal_plate_02",      metres = 1.0f, tint = new Color(0.45f, 0.65f, 1.30f), smooth = 0.45f, metal = 0.2f, bump = 0.6f } },
            { "DO_Door",       new Look { tex = "metal_plate_02",      metres = 1.0f, tint = new Color(1.10f, 1.10f, 1.15f), smooth = 0.45f, metal = 0.4f, bump = 0.8f } },
            { "DO_Console",    new Look { tex = "rubber_tiles",        metres = 0.8f, tint = new Color(0.90f, 0.90f, 0.95f), smooth = 0.35f, metal = 0.2f, bump = 0.5f } },
        };

        [MenuItem("Dead Orbit/Apply Surface Look")]
        public static void Apply()
        {
            foreach (var kv in Looks)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(Mat + kv.Key + ".mat");
                if (!m) { Debug.LogWarning("[DeadOrbit] material missing: " + kv.Key); continue; }
                var l = kv.Value;
                var diff = Import(Tex + l.tex + "_diff_1k.jpg", false);
                var nrm = Import(Tex + l.tex + "_nor_gl_1k.jpg", true);
                m.SetTexture("_BaseMap", diff);
                m.SetTexture("_MainTex", diff);
                m.SetColor("_BaseColor", l.tint);
                m.SetFloat("_Smoothness", l.smooth);
                m.SetFloat("_Metallic", l.metal);
                if (nrm)
                {
                    m.SetTexture("_BumpMap", nrm);
                    m.SetFloat("_BumpScale", l.bump);
                    m.EnableKeyword("_NORMALMAP");
                }
                var scale = new Vector2(1f / l.metres, 1f / l.metres);
                m.SetTextureScale("_BaseMap", scale);
                m.SetTextureScale("_MainTex", scale);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[DeadOrbit] Surface look applied to " + Looks.Count + " materials.");
        }

        static Texture2D Import(string path, bool normal)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!imp) { Debug.LogWarning("[DeadOrbit] texture missing: " + path); return null; }
            bool dirty = false;
            var want = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != want) { imp.textureType = want; dirty = true; }
            if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
            if (imp.anisoLevel != 2) { imp.anisoLevel = 2; dirty = true; }
            if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            var android = imp.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.format != TextureImporterFormat.ASTC_6x6 || android.maxTextureSize != 1024)
            {
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format = TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformTextureSettings(android);
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
