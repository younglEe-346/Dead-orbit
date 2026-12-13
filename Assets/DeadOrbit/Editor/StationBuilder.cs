using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Builds the station in the open scene from the FBX modules exported by
    /// Tools/Blender/build_station.py. Safe to run again: it replaces the "Station" root only.
    /// </summary>
    public static class StationBuilder
    {
        const string ModelDir = "Assets/DeadOrbit/Models/";
        const string MatDir = "Assets/DeadOrbit/Materials/";

        // Blender name -> colour, smoothness, metallic, emission intensity (0 = none)
        static readonly Dictionary<string, (Color c, float smooth, float metal, float emit)> Mats = new Dictionary<string, (Color, float, float, float)>
        {
            { "DO_Panel",      (new Color(0.80f, 0.80f, 0.76f), 0.45f, 0f, 0f) },
            { "DO_Rack",       (new Color(0.56f, 0.58f, 0.60f), 0.50f, 0f, 0f) },
            { "DO_Dark",       (new Color(0.09f, 0.09f, 0.10f), 0.55f, 0f, 0f) },
            { "DO_Floor",      (new Color(0.21f, 0.22f, 0.24f), 0.25f, 0f, 0f) },
            { "DO_Rail",       (new Color(0.82f, 0.62f, 0.18f), 0.60f, 0f, 0f) },
            { "DO_AccentBlue", (new Color(0.10f, 0.24f, 0.55f), 0.50f, 0f, 0f) },
            { "DO_AccentRed",  (new Color(0.62f, 0.07f, 0.05f), 0.50f, 0f, 0f) },
            { "DO_CargoBag",   (new Color(0.86f, 0.84f, 0.74f), 0.10f, 0f, 0f) },
            { "DO_Metal",      (new Color(0.72f, 0.72f, 0.74f), 0.50f, 0.35f, 0f) },
            { "DO_LightPanel", (new Color(1.00f, 0.12f, 0.08f), 0.50f, 0f, 1.5f) },
            { "DO_Screen",     (new Color(0.10f, 0.45f, 0.85f), 0.70f, 0f, 0.4f) },
            { "DO_Glass",      (new Color(0.55f, 0.75f, 0.95f, 0.18f), 0.95f, 0f, 0f) },
        };

        // Module: Blender layout (x, y, rotZ) -> Unity position (-x, 0, -y), rotY = -rotZ
        struct Module { public string file; public float bx, by, rz, inLen, inWid; }
        static readonly Module[] Layout =
        {
            new Module { file = "Capsule",     bx = -1.52f, by = 0f,     rz = 180, inLen = 2.5f,  inWid = 2.0f },
            new Module { file = "Airlock",     bx = 2.5f,   by = 0f,     rz = 0,   inLen = 4.76f, inWid = 2.8f },
            new Module { file = "Hub1",        bx = 6.82f,  by = 0f,     rz = 0,   inLen = 3.4f,  inWid = 3.4f },
            new Module { file = "Power",       bx = 11.64f, by = 0f,     rz = 0,   inLen = 5.76f, inWid = 2.8f },
            new Module { file = "LifeSupport", bx = 17.64f, by = 0f,     rz = 0,   inLen = 5.76f, inWid = 2.8f },
            new Module { file = "Hub2",        bx = 22.46f, by = 0f,     rz = 0,   inLen = 3.4f,  inWid = 3.4f },
            new Module { file = "Robotics",    bx = 27.28f, by = 0f,     rz = 0,   inLen = 5.76f, inWid = 2.8f },
            new Module { file = "Crew",        bx = 22.46f, by = 4.32f,  rz = 90,  inLen = 4.76f, inWid = 2.8f },
            new Module { file = "Medbay",      bx = 6.82f,  by = 4.32f,  rz = 90,  inLen = 4.76f, inWid = 2.8f },
            new Module { file = "Comms",       bx = 6.82f,  by = -4.32f, rz = -90, inLen = 4.76f, inWid = 2.8f },
            new Module { file = "CupolaNeck",  bx = 22.46f, by = -2.62f, rz = -90, inLen = 1.36f, inWid = 2.8f },
            new Module { file = "Cupola",      bx = 22.46f, by = -3.42f, rz = -90, inLen = 0f,    inWid = 0f },
        };

        public static readonly Vector3 PlayerStart = new Vector3(0.9f, 0f, 0f);
        public static readonly float PlayerStartYaw = -90f;

        [MenuItem("Dead Orbit/Build Station")]
        public static void Build()
        {
            var mats = EnsureMaterials();
            ConfigureImporters(mats);

            var old = GameObject.Find("Station");
            if (old) Object.DestroyImmediate(old);
            var root = new GameObject("Station");

            var teleTemplate = GameObject.Find("Teleport Ground");
            if (!teleTemplate) Debug.LogWarning("[DeadOrbit] 'Teleport Ground' not found: modules get no teleport floors.");

            foreach (var m in Layout)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "DO_" + m.file + ".fbx");
                if (!prefab) { Debug.LogError("[DeadOrbit] Missing model DO_" + m.file); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                go.name = "Mod_" + m.file;
                go.transform.SetPositionAndRotation(new Vector3(-m.bx, 0f, -m.by), Quaternion.Euler(0f, -m.rz, 0f));

                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    bool moving = mf.name.Contains("Shutter");
                    GameObjectUtility.SetStaticEditorFlags(mf.gameObject, moving ? 0 :
                        StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                        StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                        StaticEditorFlags.ReflectionProbeStatic);
                    if (!moving && !mf.GetComponent<Collider>())
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }

                if (teleTemplate && m.inLen > 0f)
                {
                    var tp = Object.Instantiate(teleTemplate, go.transform);
                    tp.name = "TeleportFloor";
                    tp.transform.localPosition = Vector3.zero;
                    tp.transform.localRotation = Quaternion.identity;
                    tp.transform.localScale = Vector3.one;
                    var box = tp.GetComponent<BoxCollider>();
                    box.center = new Vector3(0f, 0.01f, 0f);
                    box.size = new Vector3(m.inLen, 0.02f, m.inWid);
                }
            }

            // keep the player start inside the capsule, facing the hatch
            var rig = GameObject.Find("Complete XR Origin Set Up With Hand Presence");
            if (rig)
            {
                // the XR Origin child ignores the root yaw at runtime, so rotate the origin itself
                rig.transform.SetPositionAndRotation(PlayerStart, Quaternion.identity);
                var xro = rig.GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>();
                if (xro) xro.transform.rotation = Quaternion.Euler(0f, PlayerStartYaw, 0f);
            }

            DeadOrbitLook.Apply();   // EnsureMaterials resets colours: put the textures back
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("[DeadOrbit] Station built: " + root.transform.childCount + " modules.");
        }

        static Dictionary<string, Material> EnsureMaterials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/DeadOrbit/Materials"))
                AssetDatabase.CreateFolder("Assets/DeadOrbit", "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var result = new Dictionary<string, Material>();
            foreach (var kv in Mats)
            {
                string path = MatDir + kv.Key + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }
                var (c, smooth, metal, emit) = kv.Value;
                mat.SetColor("_BaseColor", c);
                mat.SetFloat("_Smoothness", smooth);
                mat.SetFloat("_Metallic", metal);
                if (emit > 0f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * emit);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
                if (c.a < 1f) MakeTransparent(mat);
                EditorUtility.SetDirty(mat);
                result[kv.Key] = mat;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
        }

        static void ConfigureImporters(Dictionary<string, Material> mats)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/DeadOrbit/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (!imp) continue;
                imp.globalScale = 1f;
                imp.useFileScale = true;
                imp.importNormals = ModelImporterNormals.Import;
                imp.generateSecondaryUV = true;
                imp.importAnimation = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.animationType = ModelImporterAnimationType.None;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                foreach (var kv in mats)
                    imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                imp.SaveAndReimport();
            }
        }
    }
}
