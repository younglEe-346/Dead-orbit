using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>"Dead Orbit/V16 - Atmosphere". Run again after every lighting bake.</summary>
    public static class DeadOrbitV16
    {
        const string Res = "Assets/DeadOrbit/Textures/";
        const string Mats = "Assets/DeadOrbit/Materials/";

        [MenuItem("Dead Orbit/V16 - Atmosphere")]
        public static void Run()
        {
            var gameplay = GameObject.Find("Gameplay");
            var shutters = Object.FindFirstObjectByType<ShutterControl>(FindObjectsInactive.Include);
            if (!gameplay || !shutters) { Debug.LogError("[DeadOrbit] V16: Gameplay or shutters missing"); return; }

            var old = gameplay.transform.Find("V16");
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("V16");
            root.transform.SetParent(gameplay.transform, false);
            var mood = root.AddComponent<Mood>();
            mood.neutralLightmap = Neutral();
            mood.earthLight = EarthLight(root.transform, shutters);
            mood.droneMaterial = Glow("DO_DroneCore", new Color(1f, 0.82f, 0.25f));
            mood.droneRingMaterial = Glow("DO_DroneRing", new Color(0.3f, 0.9f, 1f));
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(gameplay.scene);
            EditorSceneManager.SaveScene(gameplay.scene);
            Debug.Log("[DeadOrbit] V16 built");
        }

        static Material Glow(string name, Color c)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, Mats + name + ".mat"); }
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A copy of the baked lightmap, in the same encoding, with the red turned to near white.</summary>
        static Texture2D Neutral()
        {
            var maps = LightmapSettings.lightmaps;
            if (maps.Length == 0 || !maps[0].lightmapColor) { Debug.LogWarning("[DeadOrbit] no lightmap"); return null; }
            string path = AssetDatabase.GetAssetPath(maps[0].lightmapColor);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            var was = new TextureImporterPlatformSettings[] { ti.GetPlatformTextureSettings("Android") };
            bool readable = ti.isReadable;
            var compression = ti.textureCompression;
            bool overridden = was[0].overridden;
            ti.isReadable = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = false;
            ti.SetPlatformTextureSettings(android);
            ti.SaveAndReimport();

            var src = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var px = src.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                float peak = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                float v = Mathf.Lerp(c.r * 0.3f + c.g * 0.6f + c.b * 0.1f, peak, 0.62f);
                px[i] = new Color(v, v * 0.96f, v * 0.92f, c.a);
            }
            var t = new Texture2D(src.width, src.height, src.format == TextureFormat.RGBAHalf ? TextureFormat.RGBAHalf : TextureFormat.RGBA32, true, !GraphicsFormatUtility.IsSRGBFormat(src.graphicsFormat));
            t.SetPixels(px);
            t.Apply(true);
            t.wrapMode = TextureWrapMode.Clamp;
            Debug.Log("[DeadOrbit] neutral lightmap from " + src.format + " " + src.graphicsFormat);
            if (t.format == TextureFormat.RGBA32) EditorUtility.CompressTexture(t, TextureFormat.ASTC_4x4, TextureCompressionQuality.Normal);
            string to = Res + "DO_LightmapNeutral.asset";
            AssetDatabase.DeleteAsset(to);
            AssetDatabase.CreateAsset(t, to);

            ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.isReadable = readable;
            ti.textureCompression = compression;
            android = ti.GetPlatformTextureSettings("Android");
            android.overridden = overridden;
            ti.SetPlatformTextureSettings(android);
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        }

        static GameObject EarthLight(Transform parent, ShutterControl shutters)
        {
            Vector3 w = Vector3.zero;
            foreach (var s in shutters.shutters) w += s.position;
            w /= shutters.shutters.Length;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(Mats + "DO_EarthShaft.mat");
            if (!mat)
            {
                mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(Mats + "DO_Dust.mat"));
                AssetDatabase.CreateAsset(mat, Mats + "DO_EarthShaft.mat");
            }
            var ti = (TextureImporter)AssetImporter.GetAtPath(Res + "DO_Shaft.png");
            if (ti && ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Res + "DO_Shaft.png"));
            mat.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(mat);

            var root = new GameObject("EarthLight");
            root.transform.SetParent(parent, false);
            // inward is -z: the window is at the far end of the Cupola neck
            for (int i = -1; i <= 1; i++)
            {
                Vector3 top = w + new Vector3(i * 0.42f, 0.28f - Mathf.Abs(i) * 0.12f, -0.12f);
                Vector3 foot = new Vector3(w.x + i * 0.75f, 0.03f, w.z - 2.1f + Mathf.Abs(i) * 0.3f);
                Quad(root.transform, "Shaft" + (i + 2), mat, top + Vector3.left * 0.18f, top + Vector3.right * 0.18f,
                     foot + Vector3.right * 0.42f, foot + Vector3.left * 0.42f);
            }
            Vector3 c = new Vector3(w.x, 0.025f, w.z - 2f);
            Quad(root.transform, "Pool", mat, c + new Vector3(-1.1f, 0f, 0.9f), c + new Vector3(1.1f, 0f, 0.9f),
                 c + new Vector3(1.1f, 0f, -0.9f), c + new Vector3(-1.1f, 0f, -0.9f));
            root.SetActive(false);
            return root;
        }

        static void Quad(Transform parent, string name, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var mesh = new Mesh { name = "DO_" + name };
            mesh.vertices = new[] { a, b, c, d };
            mesh.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent, false);
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
