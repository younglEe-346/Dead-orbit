using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Replaces the plain box consoles where the player puts the power cells and the CO2 filter with detailed
    /// Hyper3D models (white armour panels, screens, fans, hoses). The puzzle scripts, sockets and colliders stay:
    /// only the old box and strip are hidden, the sockets move onto the model's own holes and the box collider
    /// is fitted to the new shape. Called from DeadOrbitPart1.Build (and its menu).
    /// </summary>
    public static class DeadOrbitConsoles
    {
        const string Dir = "Assets/DeadOrbit/Models/";
        const float Height = 1.05f;

        /// <summary>Turn of each model so its screens / fans face the room (-Z of the console), found by eye.</summary>
        public static float PowerYaw = 180f, ScrubberYaw = 180f;

        public static void Build()
        {
            Power();
            Scrubber();
        }

        static void Power()
        {
            var root = GameObject.Find("PowerConsole");
            if (!root) return;
            var model = Place(root.transform, "PowerConsole", PowerYaw);
            if (!model) return;

            // the three chrome collars are the highest parts of the top: find them and put a socket in each
            var holes = TopClusters(model, 3, 0.06f);
            holes.Sort((a, b) => a.x.CompareTo(b.x));
            int ring = 0;
            for (int i = 0; i < 3 && i < holes.Count; i++)
            {
                var s = root.transform.Find("CellSocket_" + i);
                if (!s) continue;
                s.position = holes[i] + Vector3.up * 0.07f;
                EditorUtility.SetDirty(s);
            }
            foreach (Transform t in root.transform)
            {
                if (t.name != "Ring") continue;
                if (ring < holes.Count)
                {
                    t.position = holes[ring] + Vector3.up * 0.004f;
                    t.localScale = new Vector3(0.13f, 0.004f, 0.13f);
                }
                ring++;
            }
            var label = root.transform.Find("Label");
            if (label) label.localPosition = new Vector3(0f, Height + 0.55f, 0f);
        }

        static void Scrubber()
        {
            var root = GameObject.Find("ScrubberConsole");
            if (!root) return;
            var model = Place(root.transform, "Scrubber", ScrubberYaw);
            if (!model) return;
            var top = TopClusters(model, 1, 0.04f);
            var s = root.transform.Find("FilterSocket");
            if (s && top.Count > 0) { s.position = top[0] + Vector3.up * 0.1f; EditorUtility.SetDirty(s); }
            var label = root.transform.Find("Label");
            if (label) label.localPosition = new Vector3(0f, Height + 0.5f, 0f);
        }

        /// <summary>Adds the model as "Model" under the console, scaled to the console height, sitting on the floor.</summary>
        static GameObject Place(Transform root, string name, float yaw)
        {
            string dir = Dir + name + "/";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "DO_" + name + ".fbx");
            if (!fbx) { Debug.LogWarning("[DeadOrbit] Missing model " + name); return null; }
            Prepare(dir, name);

            var old = root.Find("Model");
            if (old) Object.DestroyImmediate(old.gameObject);

            var holder = new GameObject("Model").transform;
            holder.SetParent(root, false);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            Bounds b = Bounds(m);                                   // upright, at the origin
            m.transform.SetParent(holder, false);
            m.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            float k = Height / b.size.y;
            holder.localScale = Vector3.one * k;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            holder.localPosition = Vector3.zero;

            var mat = Material(dir, name);
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            GameObjectUtility.SetStaticEditorFlags(m, StaticEditorFlags.BatchingStatic);

            // hide the old box and strip; fit the old box collider to the new body so cells and the player still collide
            Bounds nb = Bounds(m);
            foreach (string part in new[] { "Base", "Strip" })
            {
                var p = root.Find(part);
                if (!p) continue;
                var pr = p.GetComponent<Renderer>();
                if (pr) pr.enabled = false;
                var bc = p.GetComponent<BoxCollider>();
                if (bc)
                {
                    // BoxCollider in the old box's local space: convert the new world bounds into it
                    Vector3 c = p.InverseTransformPoint(nb.center);
                    Vector3 sz = p.InverseTransformVector(new Vector3(nb.size.x, nb.size.y - 0.04f, nb.size.z));
                    bc.center = c;
                    bc.size = new Vector3(Mathf.Abs(sz.x), Mathf.Abs(sz.y), Mathf.Abs(sz.z));
                }
                EditorUtility.SetDirty(p.gameObject);
            }
            return m;
        }

        static void Prepare(string dir, string name)
        {
            foreach (var suf in new[] { "_Albedo", "_Normal", "_Emission" })
            {
                var ti = AssetImporter.GetAtPath(dir + "DO_" + name + suf + ".png") as TextureImporter;
                if (!ti) continue;
                bool dirty = ti.maxTextureSize != 1024 || (suf == "_Normal" && ti.textureType != TextureImporterType.NormalMap);
                if (!dirty) continue;
                ti.maxTextureSize = 1024;
                if (suf == "_Normal") ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
            var mi = AssetImporter.GetAtPath(dir + "DO_" + name + ".fbx") as ModelImporter;
            if (mi && (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation))
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.SaveAndReimport();
            }
        }

        static Material Material(string dir, string name)
        {
            string path = dir + "DO_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "DO_" + name + "_Albedo.png"));
            m.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.92f));
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "DO_" + name + "_Normal.png");
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            var e = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "DO_" + name + "_Emission.png");
            if (e)
            {
                // the little screens and lights glow on their own: no real light needed
                m.SetTexture("_EmissionMap", e);
                m.SetColor("_EmissionColor", Color.white * 1.4f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            m.SetFloat("_Smoothness", 0.4f);
            m.SetFloat("_Metallic", 0.15f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>World positions of the k clusters formed by the vertices in the top band of the model.</summary>
        static List<Vector3> TopClusters(GameObject model, int k, float band)
        {
            var mf = model.GetComponentInChildren<MeshFilter>();
            var pts = new List<Vector3>();
            Bounds b = Bounds(model);
            float top = b.max.y;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 w = mf.transform.TransformPoint(v);
                if (w.y > top - band) pts.Add(w);
            }
            var res = new List<Vector3>();
            if (pts.Count == 0) return res;
            // k-means in x/z, seeded along the longest horizontal axis
            bool alongX = b.size.x >= b.size.z;
            var cs = new Vector3[k];
            for (int i = 0; i < k; i++)
            {
                float f = k == 1 ? 0.5f : (i + 0.5f) / k;
                cs[i] = alongX ? new Vector3(Mathf.Lerp(b.min.x, b.max.x, f), top, b.center.z) : new Vector3(b.center.x, top, Mathf.Lerp(b.min.z, b.max.z, f));
            }
            for (int it = 0; it < 20; it++)
            {
                var sum = new Vector3[k];
                var n = new int[k];
                foreach (var p in pts)
                {
                    int best = 0; float bd = float.MaxValue;
                    for (int i = 0; i < k; i++)
                    {
                        float d = new Vector2(p.x - cs[i].x, p.z - cs[i].z).sqrMagnitude;
                        if (d < bd) { bd = d; best = i; }
                    }
                    sum[best] += p; n[best]++;
                }
                for (int i = 0; i < k; i++) if (n[i] > 0) cs[i] = sum[i] / n[i];
            }
            // the collar top, not the average height inside it
            for (int i = 0; i < k; i++) res.Add(new Vector3(cs[i].x, top - band * 0.5f, cs[i].z));
            return res;
        }
    }
}
