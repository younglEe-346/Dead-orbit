using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// One-click scene setup for Dead Orbit. Safe to run again: it deletes and rebuilds only its own objects.
    ///   Dead Orbit / Setup Gameplay            systems, flashlight, power console and cells
    ///   Dead Orbit / Setup Emergency Lighting  baked red lights, fog, dark space, lighting settings
    ///   Dead Orbit / Bake Lighting             starts the lightmap bake
    /// </summary>
    public static class DeadOrbitSetup
    {
        const string MatDir = "Assets/DeadOrbit/Materials/";

        // ------------------------------------------------------------------ helpers
        static Material Mat(string name, Color c, float smooth, float metal, float emit)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emit > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * emit);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Remove(string name)
        {
            GameObject g;
            while ((g = GameObject.Find(name)) != null) Object.DestroyImmediate(g);
        }

        static TextMeshPro Label(string name, Transform parent, Vector3 localPos, string text, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.rectTransform.sizeDelta = new Vector2(1.6f, 0.6f);
            return t;
        }

        // ------------------------------------------------------------------ gameplay
        [MenuItem("Dead Orbit/Setup Gameplay")]
        public static void SetupGameplay()
        {
            foreach (var n in new[] { "DeadOrbit_Systems", "Flashlight", "PowerConsole", "PowerCell_A", "PowerCell_B", "PowerCell_C" })
                Remove(n);

            // systems
            var sys = new GameObject("DeadOrbit_Systems");
            sys.AddComponent<GameState>();
            sys.AddComponent<StationAudio>();
            sys.AddComponent<StationLights>();
            sys.AddComponent<ScareDirector>();
            sys.AddComponent<WristHud>();

            var darkMetal = Mat("DO_PropMetal", new Color(0.16f, 0.17f, 0.19f), 0.6f, 0.8f, 0f);
            var lens = Mat("DO_PropLens", new Color(1f, 0.95f, 0.8f), 0.9f, 0f, 1.5f);
            var amber = Mat("DO_PropAmber", new Color(1f, 0.55f, 0.1f), 0.5f, 0f, 2.0f);
            var consoleMat = Mat("DO_Console", new Color(0.10f, 0.11f, 0.13f), 0.5f, 0.3f, 0f);
            var redGlow = Mat("DO_PropRed", new Color(1f, 0.1f, 0.07f), 0.5f, 0f, 1.5f);
            var cellMat = Mat("DO_CellBody", new Color(0.55f, 0.58f, 0.62f), 0.7f, 0.9f, 0f);

            // flashlight (floats in the airlock)
            var fl = new GameObject("Flashlight");
            fl.transform.position = new Vector3(-1.3f, 1.15f, -0.5f);
            fl.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            Prim(PrimitiveType.Cylinder, "Body", fl.transform, new Vector3(0f, 0f, -0.02f), new Vector3(0.045f, 0.07f, 0.045f), darkMetal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Cylinder, "Head", fl.transform, new Vector3(0f, 0f, 0.075f), new Vector3(0.07f, 0.02f, 0.07f), darkMetal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Cylinder, "Lens", fl.transform, new Vector3(0f, 0f, 0.096f), new Vector3(0.058f, 0.002f, 0.058f), lens).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Cube, "Switch", fl.transform, new Vector3(0f, 0.025f, -0.01f), new Vector3(0.015f, 0.012f, 0.03f), redGlow);
            var box = fl.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, 0.02f);
            box.size = new Vector3(0.075f, 0.075f, 0.2f);
            var rb = fl.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            var attach = new GameObject("Attach");
            attach.transform.SetParent(fl.transform, false);
            attach.transform.localPosition = new Vector3(0f, -0.01f, -0.04f);
            var grab = fl.AddComponent<XRGrabInteractable>();
            grab.attachTransform = attach.transform;
            grab.throwOnDetach = true;
            var beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(fl.transform, false);
            beamGo.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.spotAngle = 58f;
            beam.innerSpotAngle = 32f;
            beam.range = 14f;
            beam.intensity = 6f;
            beam.color = new Color(1f, 0.95f, 0.85f);
            beam.shadows = LightShadows.None;
            beam.lightmapBakeType = LightmapBakeType.Realtime;
            beam.enabled = false;
            var flash = fl.AddComponent<Flashlight>();
            flash.beam = beam;
            fl.AddComponent<FloatingProp>();

            // power console in the middle of the Power module (module centre = world x -11.64)
            var con = new GameObject("PowerConsole");
            con.transform.position = new Vector3(-11.64f, 0f, 0.85f);
            Prim(PrimitiveType.Cube, "Base", con.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.9f, 0.6f), consoleMat, true);
            Prim(PrimitiveType.Cube, "Strip", con.transform, new Vector3(0f, 0.92f, -0.27f), new Vector3(1.4f, 0.02f, 0.04f), redGlow);
            var sockets = new List<XRSocketInteractor>();
            float[] xs = { -0.45f, 0f, 0.45f };
            for (int i = 0; i < 3; i++)
            {
                var s = new GameObject("CellSocket_" + i);
                s.transform.SetParent(con.transform, false);
                s.transform.localPosition = new Vector3(xs[i], 1.02f, 0f);
                var sc = s.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 0.16f;
                var sock = s.AddComponent<XRSocketInteractor>();
                sock.showInteractableHoverMeshes = false;
                sockets.Add(sock);
                Prim(PrimitiveType.Cylinder, "Ring", con.transform, new Vector3(xs[i], 0.905f, 0f), new Vector3(0.22f, 0.005f, 0.22f), redGlow);
            }
            var label = Label("Label", con.transform, new Vector3(0f, 1.62f, 0f), "POWER CELLS\n<size=160%>0 / 3</size>", 1.1f, new Color(1f, 0.55f, 0.4f));
            var puzzle = con.AddComponent<PowerCellPuzzle>();
            puzzle.sockets = sockets.ToArray();
            puzzle.label = label;

            // three power cells, one near the start, one in the hub, one beyond the console
            MakeCell("PowerCell_A", new Vector3(-3.3f, 1.20f, -0.9f), cellMat, amber);
            MakeCell("PowerCell_B", new Vector3(-6.6f, 1.25f, 0.4f), cellMat, amber);
            MakeCell("PowerCell_C", new Vector3(-16.2f, 1.20f, -0.4f), cellMat, amber);

            // the extinguisher floats too (zero gravity)
            var ext = GameObject.Find("Model_fire_ext");
            if (ext && !ext.GetComponent<FloatingProp>()) ext.AddComponent<FloatingProp>();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sys.scene);
            Debug.Log("[DeadOrbit] Gameplay set up: systems, flashlight, power console, 3 power cells.");
        }

        static void MakeCell(string name, Vector3 pos, Material body, Material glow)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            c.name = name;
            c.transform.position = pos;
            c.transform.localScale = new Vector3(0.09f, 0.10f, 0.09f);
            c.GetComponent<Renderer>().sharedMaterial = body;
            var band = Prim(PrimitiveType.Cylinder, "Band", c.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.08f, 0.12f, 1.08f), glow);
            band.transform.localScale = new Vector3(1.08f, 0.12f, 1.08f);
            var rb = c.AddComponent<Rigidbody>();
            rb.mass = 0.5f;
            c.AddComponent<XRGrabInteractable>();
            c.AddComponent<PowerCell>();
            c.AddComponent<FloatingProp>();
        }

        // ------------------------------------------------------------------ lighting
        [MenuItem("Dead Orbit/Setup Emergency Lighting")]
        public static void SetupLighting()
        {
            // the sun would shine through the walls: the interior is sealed, so switch it off
            var sun = GameObject.Find("Directional Light");
            if (sun) { var l = sun.GetComponent<Light>(); if (l) l.enabled = false; }

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.06f, 0.05f);
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.04f, 0.01f, 0.01f);
            var cam = Camera.main;
            if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }

            // panels and screens: red, so the baked light is red (the runtime script recolours them)
            Mat("DO_LightPanel", new Color(1f, 0.12f, 0.08f), 0.5f, 0f, 1.5f);
            Mat("DO_Screen", new Color(0.10f, 0.45f, 0.85f), 0.7f, 0f, 0.4f);

            var station = GameObject.Find("Station");
            if (!station) { Debug.LogError("[DeadOrbit] 'Station' not found. Run Dead Orbit/Build Station first."); return; }

            int baked = 0;
            foreach (Transform m in station.transform)
            {
                if (!m.name.StartsWith("Mod_") || m.name == "Mod_Cupola") continue;
                foreach (var old in new[] { "BakedEmergency", "RestoredLight" })
                {
                    var t = m.Find(old);
                    if (t) Object.DestroyImmediate(t.gameObject);
                }
                bool hub = m.name.Contains("Hub"), capsule = m.name.Contains("Capsule"), neck = m.name.Contains("Neck");
                float y = capsule ? 1.8f : 2.3f;
                float range = hub ? 5.0f : (capsule ? 4.0f : (neck ? 3.0f : 6.5f));

                var b = new GameObject("BakedEmergency");
                b.transform.SetParent(m, false);
                b.transform.localPosition = new Vector3(0f, y, 0f);
                var bl = b.AddComponent<Light>();
                bl.type = LightType.Point;
                bl.color = new Color(1f, 0.10f, 0.07f);
                bl.intensity = 3f;
                bl.range = range;
                bl.shadows = LightShadows.Soft;
                bl.lightmapBakeType = LightmapBakeType.Baked;
                baked++;

                var r = new GameObject("RestoredLight");
                r.transform.SetParent(m, false);
                r.transform.localPosition = new Vector3(0f, y, 0f);
                var rl = r.AddComponent<Light>();
                rl.type = LightType.Point;
                rl.color = new Color(1f, 0.85f, 0.65f);
                rl.intensity = 1.6f;
                rl.range = range;
                rl.shadows = LightShadows.None;
                rl.lightmapBakeType = LightmapBakeType.Realtime;
                rl.enabled = false;
            }

            const string lsPath = "Assets/DeadOrbit/DeadOrbitLighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (!ls) { ls = new LightingSettings(); AssetDatabase.CreateAsset(ls, lsPath); }
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            ls.lightmapResolution = 8f;
            ls.lightmapMaxSize = 1024;
            ls.lightmapPadding = 2;
            ls.directSampleCount = 32;
            ls.indirectSampleCount = 128;
            ls.environmentSampleCount = 64;
            ls.maxBounces = 3;
            ls.ao = true;
            ls.aoMaxDistance = 1.2f;
            ls.aoExponentIndirect = 1f;
            ls.aoExponentDirect = 0.5f;
            ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(station.scene);
            Debug.Log("[DeadOrbit] Emergency lighting set up: " + baked + " baked red lights + restored lights, fog, dark space.");
        }

        [MenuItem("Dead Orbit/Bake Lighting")]
        public static void Bake()
        {
            Lightmapping.Clear();
            bool ok = Lightmapping.BakeAsync();
            Debug.Log("[DeadOrbit] Lightmap bake started: " + ok);
        }
    }
}
