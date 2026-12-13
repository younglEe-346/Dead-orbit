using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Part of "Dead Orbit/Setup Monster Weapon Menu Ending" (called from DeadOrbitGameplay.Build):
    /// the dead crew and their story clues. Each body (Hyper3D, ~3.5k tris, converted by Tools/Blender/glb_to_prop.py)
    /// sits against a wall, away from the autopilot / guide routes, with no collider. Next to it lies a cracked tablet
    /// (CrewLog) that wakes up and plays a radio voice log (Tools/Voice/crew_logs.txt) when the player looks at it.
    /// </summary>
    public static class DeadOrbitStoryProps
    {
        const string Dir = "Assets/DeadOrbit/Models/Story/";
        const string BodyFbx = Dir + "DO_CrewBody.fbx";
        const string BodyTex = Dir + "DO_CrewBody_Albedo.png";
        const string VoiceDir = "Assets/DeadOrbit/Audio/Voice/";
        const float BodyScale = 0.72f;       // the export is ~1.9 m across; seated it should be ~1.1 m high
        const float BodyYawOffset = 0f;     // turns the model so that its face looks along the root's +Z

        public static void Build(Transform root)
        {
            var g = new GameObject("StoryProps");
            g.transform.SetParent(root, false);
            EnsureImport();
            var suit = SuitMaterial();

            // Crew Quarters: against the far wall, legs towards the door, under the floating air filter
            var q = Body(g.transform, "DeadCrew_Quarters", new Vector3(-22.98f, 0f, -5.9f), 8f, suit);
            Tablet(g.transform, "CrewLog_Quarters", new Vector3(-22.05f, 0f, -4.95f), new Vector3(0.2f, 1f, 1f),
                "<b>CREW LOG  -  DAY 41</b>\nReyes came back from the\nspacewalk with something\nfrozen to her suit.\nIt was not ice.\n\n<color=#ff5a4a>DON'T TRUST THE DARK</color>",
                "log1", q);

            // Robotics: against the end wall, beside the arm console, legs towards the hatch
            var r = Body(g.transform, "DeadCrew_Robotics", new Vector3(-29.45f, 0f, -0.82f), 90f, suit);
            Tablet(g.transform, "CrewLog_Robotics", new Vector3(-28.7f, 0f, -1.15f), new Vector3(1f, 1.2f, 0.3f),
                "<b>LOG  -  DAY 44</b>\nRobotics hatch sealed.\nIt's in the walls now.\nIt only moves when\nnobody is looking.\n\n<color=#ff5a4a>KEEP WATCHING IT</color>",
                "log2", r);
        }

        // ------------------------------------------------------------------ import
        static void EnsureImport()
        {
            var mi = AssetImporter.GetAtPath(BodyFbx) as ModelImporter;
            if (mi && (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation || mi.animationType != ModelImporterAnimationType.None))
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.addCollider = false;
                mi.SaveAndReimport();
            }
            var ti = AssetImporter.GetAtPath(BodyTex) as TextureImporter;
            if (ti && ti.maxTextureSize != 1024)
            {
                ti.maxTextureSize = 1024;
                var a = ti.GetPlatformTextureSettings("Android");
                a.overridden = true; a.maxTextureSize = 1024; a.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(a);
                ti.SaveAndReimport();
            }
        }

        static Material SuitMaterial()
        {
            string path = "Assets/DeadOrbit/Materials/DO_CrewSuit.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BodyTex));
            m.SetColor("_BaseColor", new Color(0.8f, 0.78f, 0.76f));
            m.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ pieces
        /// <summary>A seated body, its back to a wall, facing yaw (0 = +Z). Feet on the floor found below, no collider.</summary>
        static Transform Body(Transform parent, string name, Vector3 pos, float yaw, Material suit)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BodyFbx);
            if (!model) return null;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = Floor(pos);
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            inst.transform.localRotation = Quaternion.Euler(0f, BodyYawOffset, 0f);
            inst.transform.localScale = Vector3.one * BodyScale;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rs)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = suit;
                if (mats.Length == 0) mats = new[] { suit };
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            // rest it on the floor and centre it on the root (the model's pivot is its bounding-box centre)
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                inst.transform.position += new Vector3(root.position.x - b.center.x, root.position.y - b.min.y - 0.01f, root.position.z - b.center.z);
            }
            GameObjectUtility.SetStaticEditorFlags(inst, StaticEditorFlags.BatchingStatic);
            var focus = new GameObject("Focus").transform;   // its chest, for CrewLog.alsoLookAt
            focus.SetParent(root, false);
            focus.localPosition = new Vector3(0f, 0.75f, -0.2f);
            return focus;
        }

        /// <summary>A cracked tablet on the floor, its screen facing 'facing'; a CrewLog wakes it up and plays the voice log.</summary>
        static void Tablet(Transform parent, string name, Vector3 pos, Vector3 facing, string text, string voiceKey, Transform focus)
        {
            var body = Lit("DO_TabletCase", new Color(0.12f, 0.12f, 0.13f), 0.5f);
            var dark = InfoPanelBuilder.Unlit("DO_TabletScreenOff", new Color(0.02f, 0.025f, 0.03f), false, null);
            var lit = InfoPanelBuilder.Unlit("DO_TabletScreenOn", new Color(0.05f, 0.16f, 0.2f), false, null);
            var crack = InfoPanelBuilder.Unlit("DO_TabletCrack", new Color(0.55f, 0.6f, 0.62f), false, null);

            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            Vector3 p = Floor(pos);
            Vector3 n = facing.normalized;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, n);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(Vector3.forward, n);
            t.rotation = Quaternion.LookRotation(-n, up.normalized);   // the screen (-Z) faces n
            t.position = p + Vector3.up * 0.06f;

            var caseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            caseGo.name = "Case";
            Object.DestroyImmediate(caseGo.GetComponent<Collider>());
            caseGo.transform.SetParent(t, false);
            caseGo.transform.localScale = new Vector3(0.24f, 0.16f, 0.012f);
            caseGo.GetComponent<Renderer>().sharedMaterial = body;
            caseGo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var off = InfoPanelBuilder.Quad(t, "ScreenOff", new Vector3(0f, 0f, -0.0065f), new Vector2(0.215f, 0.135f), dark);
            var on = new GameObject("ScreenOn");
            on.transform.SetParent(t, false);
            InfoPanelBuilder.Quad(on.transform, "Glow", new Vector3(0f, 0f, -0.0065f), new Vector2(0.215f, 0.135f), lit);
            var tmp = InfoPanelBuilder.Text(on.transform, "Text", new Vector3(0f, 0f, -0.0075f), new Vector2(0.2f, 0.125f), text,
                0.13f, FontStyles.Normal, new Color(0.75f, 0.95f, 1f), TextAlignmentOptions.TopLeft, 0f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            // a few crack lines across the glass, on both states
            float[] ang = { 25f, -40f, 70f, -10f };
            for (int i = 0; i < ang.Length; i++)
            {
                var c = InfoPanelBuilder.Quad(t, "Crack" + i, new Vector3(0.04f - 0.015f * i, 0.01f * i - 0.01f, -0.0085f), new Vector2(0.11f - 0.015f * i, 0.0015f), crack);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, ang[i]);
            }
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }

            var log = t.gameObject.AddComponent<CrewLog>();
            log.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceDir + "DO_Voice_" + voiceKey + ".wav");
            log.screenOn = on;
            log.screenOff = off;
            log.alsoLookAt = focus;
        }

        static Vector3 Floor(Vector3 p)
        {
            RaycastHit hit;
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out hit, 2.5f, 1, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            return p;
        }

        static Material Lit(string name, Color c, float smooth)
        {
            string path = "Assets/DeadOrbit/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
