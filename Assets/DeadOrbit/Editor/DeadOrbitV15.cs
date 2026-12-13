using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>"Dead Orbit/V15 - Fixes and Comfort". Safe to run again: it replaces what it made before.</summary>
    public static class DeadOrbitV15
    {
        const string Res = "Assets/DeadOrbit/Textures/";
        const string Mats = "Assets/DeadOrbit/Materials/";

        [MenuItem("Dead Orbit/V15 - Fixes and Comfort")]
        public static void Run()
        {
            var gameplay = GameObject.Find("Gameplay");
            var end = Object.FindFirstObjectByType<EndingSequence>(FindObjectsInactive.Include);
            if (!gameplay || !end) { Debug.LogError("[DeadOrbit] V15: Gameplay or Ending missing"); return; }

            // cargo bags: a strapped fabric instead of a blank box
            Textured("DO_CargoBag", Tex("DO_CargoStraps.png", true), new Color(0.78f, 0.74f, 0.64f));
            // dust: a soft round dot instead of a hard square
            var dust = AssetDatabase.LoadAssetAtPath<Material>(Mats + "DO_Dust.mat");
            if (dust) { dust.SetTexture("_BaseMap", Tex("DO_SoftDot.png", false)); EditorUtility.SetDirty(dust); }

            var old = gameplay.transform.Find("V15");
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("V15");
            root.transform.SetParent(gameplay.transform, false);
            var c = root.AddComponent<Comfort>();
            var overlay = AssetDatabase.LoadAssetAtPath<Material>(Mats + "DO_Overlay.mat");
            if (!overlay) { overlay = new Material(Shader.Find("DeadOrbit/Overlay")); AssetDatabase.CreateAsset(overlay, Mats + "DO_Overlay.mat"); }
            c.overlayMaterial = overlay;
            c.comfortPicture = Picture("DO_PicComfort", Tex("DO_PicComfort.png", false));
            c.immersivePicture = Picture("DO_PicImmersive", Tex("DO_PicImmersive.png", false));

            end.stationExterior = Exterior(end);
            EditorUtility.SetDirty(end);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(gameplay.scene);
            EditorSceneManager.SaveScene(gameplay.scene);
            Debug.Log("[DeadOrbit] V15 built");
        }

        static Texture2D Tex(string file, bool repeat)
        {
            var ti = AssetImporter.GetAtPath(Res + file) as TextureImporter;
            if (ti && (ti.maxTextureSize != 512 || ti.wrapMode != (repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp) || !ti.alphaIsTransparency))
            {
                ti.maxTextureSize = 512;
                ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Res + file);
        }

        static void Textured(string mat, Texture2D tex, Color tint)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + mat + ".mat");
            if (!m) { Debug.LogWarning("[DeadOrbit] no material " + mat); return; }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(m);
        }

        static Material Picture(string name, Texture2D tex)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, Mats + name + ".mat"); }
            m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ the station seen from outside
        static Material Hull(string name, Color c, Color glow)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, Mats + name + ".mat"); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.35f);
            m.SetFloat("_Metallic", 0.3f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", glow);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = rot;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        static GameObject Exterior(EndingSequence end)
        {
            var old = end.transform.Find("StationExterior");
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("StationExterior").transform;
            root.SetParent(end.transform, false);
            var hull = Hull("DO_ExtHull", new Color(0.62f, 0.64f, 0.68f), new Color(0.10f, 0.11f, 0.13f));
            var ring = Hull("DO_ExtRing", new Color(0.25f, 0.26f, 0.30f), new Color(0.04f, 0.045f, 0.06f));
            var solar = Hull("DO_ExtSolar", new Color(0.06f, 0.10f, 0.30f), new Color(0.02f, 0.05f, 0.16f));
            var lamp = Hull("DO_ExtLamp", new Color(1f, 0.8f, 0.45f), new Color(1.6f, 1.1f, 0.5f));

            var station = GameObject.Find("Station").transform;
            var done = new List<string>();
            foreach (Transform mod in station)
            {
                if (mod.name.Contains("Capsule") || mod.name.Contains("Cupola") || !mod.name.StartsWith("Mod_")) continue;
                var rs = mod.GetComponentsInChildren<MeshRenderer>(true);
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                bool alongX = b.size.x >= b.size.z;
                float len = alongX ? b.size.x : b.size.z;
                float wide = alongX ? b.size.z : b.size.x;
                float radius = Mathf.Sqrt(wide * wide + b.size.y * b.size.y) / 2f + 0.05f;   // encloses the rooms
                var rot = alongX ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(90f, 0f, 0f);
                Vector3 axis = alongX ? Vector3.right : Vector3.forward;
                Part(root, PrimitiveType.Cylinder, b.center, new Vector3(radius * 2f, len / 2f, radius * 2f), rot, hull);
                for (int s = -1; s <= 1; s += 2)
                    Part(root, PrimitiveType.Cylinder, b.center + axis * (s * (len / 2f - 0.12f)), new Vector3(radius * 2.12f, 0.09f, radius * 2.12f), rot, ring);
                // a row of lit windows along both flanks
                Vector3 flank = alongX ? Vector3.forward : Vector3.right;
                for (int s = -1; s <= 1; s += 2)
                    for (float d = -len / 2f + 0.7f; d < len / 2f - 0.5f; d += 1.3f)
                        Part(root, PrimitiveType.Cube, b.center + axis * d + flank * (s * radius), alongX ? new Vector3(0.45f, 0.22f, 0.05f) : new Vector3(0.05f, 0.22f, 0.45f), Quaternion.identity, lamp);
                done.Add(mod.name);
            }
            // two pairs of solar wings on masts
            foreach (float x in new[] { -9f, -20f })
            {
                Part(root, PrimitiveType.Cylinder, new Vector3(x, 4.2f, 0f), new Vector3(0.25f, 2.0f, 0.25f), Quaternion.identity, ring);
                for (int s = -1; s <= 1; s += 2)
                {
                    Part(root, PrimitiveType.Cylinder, new Vector3(x, 6.0f, s * 1.6f), new Vector3(0.12f, 1.6f, 0.12f), Quaternion.Euler(90f, 0f, 0f), ring);
                    for (int k = 0; k < 3; k++)
                        Part(root, PrimitiveType.Cube, new Vector3(x, 6.0f, s * (3.9f + k * 2.3f)), new Vector3(3.6f, 0.05f, 2.1f), Quaternion.Euler(0f, 0f, 18f), solar);
                }
            }
            Debug.Log("[DeadOrbit] Exterior around: " + string.Join(", ", done));
            root.gameObject.SetActive(false);
            return root.gameObject;
        }
    }
}
