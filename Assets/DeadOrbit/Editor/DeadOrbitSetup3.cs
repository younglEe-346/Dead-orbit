using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Dead Orbit / Setup Endgame: robotic arm console, Cupola shutter button, Earth + stars outside,
    /// and the undock checklist console in the capsule.
    /// </summary>
    public static class DeadOrbitSetup3
    {
        const string MatDir = "Assets/DeadOrbit/Materials/";
        const string TexDir = "Assets/DeadOrbit/Textures/";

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
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * emit);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material SpaceMat(string name, Texture2D tex, int queue)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                // Sprites/Default is unlit and ignores fog, so the black fog never swallows the sky
                m = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.mainTexture = tex;
            m.renderQueue = queue;
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 lp, Vector3 ls, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            go.transform.localScale = ls;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static TextMeshPro Label(Transform parent, string name, Vector3 lp, string text, float size, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = box;
            return t;
        }

        static void Remove(string name)
        {
            GameObject g;
            while ((g = GameObject.Find(name)) != null) Object.DestroyImmediate(g);
        }

        // ---------------------------------------------------------------- textures
        static Texture2D MakeTexture(string file, int w, int h, System.Func<int, int, Color> pixel)
        {
            if (!Directory.Exists("Assets/DeadOrbit/Textures")) AssetDatabase.CreateFolder("Assets/DeadOrbit", "Textures");
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = pixel(x, y);
            t.SetPixels(px);
            t.Apply();
            File.WriteAllBytes(TexDir + file, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(TexDir + file);
            var imp = (TextureImporter)AssetImporter.GetAtPath(TexDir + file);
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + file);
        }

        static float Fbm(float x, float y, float ox)
        {
            float v = 0f, a = 0.5f, f = 1f;
            for (int i = 0; i < 5; i++)
            {
                v += a * Mathf.PerlinNoise(ox + x * f, ox * 0.7f + y * f);
                f *= 2f; a *= 0.5f;
            }
            return v;
        }

        static Texture2D EarthTexture()
        {
            return MakeTexture("DO_Earth.png", 512, 256, delegate (int x, int y)
            {
                float u = x / 512f, v = y / 256f;
                // noise wraps horizontally by sampling on a circle
                float cx = Mathf.Cos(u * Mathf.PI * 2f) * 1.6f, cz = Mathf.Sin(u * Mathf.PI * 2f) * 1.6f;
                float land = Fbm(cx + 5f, cz + v * 3f, 3.3f);
                float cloud = Fbm(cx * 1.5f + 9f, cz * 1.5f + v * 4f, 8.1f);
                float lat = Mathf.Abs(v - 0.5f) * 2f;
                Color c;
                if (land > 0.52f) c = Color.Lerp(new Color(0.18f, 0.40f, 0.16f), new Color(0.55f, 0.46f, 0.28f), Mathf.Clamp01((land - 0.52f) * 5f));
                else c = Color.Lerp(new Color(0.02f, 0.10f, 0.32f), new Color(0.05f, 0.25f, 0.55f), land * 1.6f);
                if (lat > 0.88f) c = Color.Lerp(c, Color.white, Mathf.Clamp01((lat - 0.88f) * 12f));
                c = Color.Lerp(c, Color.white, Mathf.Clamp01((cloud - 0.5f) * 3.2f) * 0.85f);
                // day side centred on u = 0.5, night side dark with orange city lights on land
                float sun = Mathf.Clamp01(Mathf.Cos((u - 0.5f) * Mathf.PI * 2f) * 1.6f + 0.35f);
                float night = 1f - sun;
                Color lit = c * (0.12f + 0.88f * sun);
                if (land > 0.55f && Mathf.PerlinNoise(x * 0.9f, y * 0.9f) > 0.72f)
                    lit += new Color(1f, 0.65f, 0.25f) * night * 0.9f;
                lit.a = 1f;
                return lit;
            });
        }

        static Texture2D StarTexture()
        {
            var rnd = new System.Random(7);
            var map = new float[1024, 512];
            for (int i = 0; i < 2600; i++)
            {
                int sx = rnd.Next(1024), sy = rnd.Next(512);
                float b = 0.25f + (float)rnd.NextDouble() * 0.75f;
                map[sx, sy] = Mathf.Max(map[sx, sy], b);
                if (rnd.NextDouble() < 0.06)
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int px = (sx + dx + 1024) % 1024, py = Mathf.Clamp(sy + dy, 0, 511);
                            map[px, py] = Mathf.Max(map[px, py], b * 0.55f);
                        }
            }
            return MakeTexture("DO_Stars.png", 1024, 512, delegate (int x, int y)
            {
                float b = map[x, y];
                // a faint milky band
                float band = Mathf.Exp(-Mathf.Pow((y / 512f - 0.5f - 0.18f * Mathf.Sin(x / 1024f * Mathf.PI * 2f)) * 5f, 2f)) * 0.06f;
                float g = Mathf.Clamp01(b + band);
                return new Color(g, g, Mathf.Min(1f, g * 1.08f), 1f);
            });
        }

        // ---------------------------------------------------------------- setup
        [MenuItem("Dead Orbit/Setup Endgame")]
        public static void Setup()
        {
            var consoleMat = Mat("DO_Console", new Color(0.10f, 0.11f, 0.13f), 0.5f, 0.3f, 0f);
            var btnMat = Mat("DO_ArmButton", new Color(0.5f, 0.06f, 0.04f), 0.5f, 0f, 1.2f);
            var padMat = Mat("DO_QuizPad", new Color(0.12f, 0.45f, 0.75f), 0.4f, 0f, 2.2f);

            // ---- robotic arm console (Robotics module)
            Remove("ArmConsole");
            var arm = new GameObject("ArmConsole");
            arm.transform.SetPositionAndRotation(new Vector3(-28.2f, 0f, 0.55f), Quaternion.Euler(0f, -90f, 0f));
            Prim(PrimitiveType.Cube, "Base", arm.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 0.6f), consoleMat, true);
            var armLabel = Label(arm.transform, "Label", new Vector3(0f, 1.5f, 0f), "", 1.0f, new Vector2(1.6f, 0.6f));
            var armBtns = new List<XRSimpleInteractable>();
            var lamps = new List<Renderer>();
            float[] bx = { -0.4f, 0f, 0.4f };
            for (int i = 0; i < 3; i++)
            {
                var b = Prim(PrimitiveType.Cylinder, "Button_" + (i + 1), arm.transform, new Vector3(bx[i], 0.93f, 0f), new Vector3(0.2f, 0.03f, 0.2f), btnMat, true);
                b.GetComponent<Renderer>().sharedMaterial = btnMat;
                armBtns.Add(b.AddComponent<XRSimpleInteractable>());
                lamps.Add(b.GetComponent<Renderer>());
                Label(b.transform, "Num", new Vector3(0f, 0f, 0f), "", 1f, Vector2.one);
                var num = Label(arm.transform, "Num" + (i + 1), new Vector3(bx[i], 1.12f, 0f), (i + 1).ToString(), 1.2f, new Vector2(0.3f, 0.3f));
                num.color = Color.white;
                Object.DestroyImmediate(b.transform.Find("Num").gameObject);
            }
            var ac = arm.AddComponent<ArmConsole>();
            ac.buttons = armBtns.ToArray();
            ac.lamps = lamps.ToArray();
            ac.label = armLabel;

            // ---- Robotics hatch tells the player what to do next
            var rh = GameObject.Find("Hatch_Robotics");
            if (rh) rh.GetComponent<HatchDoor>().objectiveOnOpen = "Release the capsule clamps at the Robotics arm console.";

            // ---- Cupola shutter button + Earth and stars
            Remove("ShutterPost");
            Remove("Space");
            var shutters = new List<Transform>();
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mf.name.Contains("Shutter")) shutters.Add(mf.transform);
            Vector3 centre = Vector3.zero;
            foreach (var s in shutters) centre += s.position;
            if (shutters.Count > 0) centre /= shutters.Count; else centre = new Vector3(-22.46f, 1.3f, 4.2f);

            var space = new GameObject("Space");
            var stars = Prim(PrimitiveType.Sphere, "Stars", space.transform, Vector3.zero, Vector3.one * 1800f, SpaceMat("DO_StarsMat", StarTexture(), 1000), false);
            stars.transform.position = centre;
            var earth = Prim(PrimitiveType.Sphere, "Earth", space.transform, Vector3.zero, Vector3.one * 440f, SpaceMat("DO_EarthMat", EarthTexture(), 1001), false);
            earth.transform.position = centre + new Vector3(0f, -170f, 420f);
            earth.transform.rotation = Quaternion.Euler(8f, 0f, 14f);
            foreach (var r in space.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var post = new GameObject("ShutterPost");
            post.transform.position = new Vector3(-23.3f, 0f, 2.5f);
            Prim(PrimitiveType.Cube, "Base", post.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 1.0f, 0.3f), consoleMat, true);
            var sb = Prim(PrimitiveType.Cylinder, "Button", post.transform, new Vector3(0f, 1.03f, 0f), new Vector3(0.18f, 0.03f, 0.18f), btnMat, true);
            sb.AddComponent<XRSimpleInteractable>();
            var sc = sb.AddComponent<ShutterControl>();
            sc.shutters = shutters.ToArray();
            sc.earth = earth;
            sc.label = Label(post.transform, "Label", new Vector3(0f, 1.45f, 0f), "", 0.9f, new Vector2(1.2f, 0.5f));
            earth.AddComponent<EarthSpin>();

            // silhouette that appears outside the Cupola
            Remove("Figure");
            var fig = new GameObject("Figure");
            var dark = new Material(Shader.Find("Sprites/Default"));
            dark.color = new Color(0.01f, 0.01f, 0.012f, 1f);
            dark.name = "DO_FigureMat";
            AssetDatabase.CreateAsset(dark, MatDir + "DO_FigureMat.mat");
            Prim(PrimitiveType.Capsule, "Torso", fig.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.42f, 0.38f, 0.26f), dark, false);
            Prim(PrimitiveType.Sphere, "Head", fig.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.22f, 0.24f, 0.22f), dark, false);
            var armL = Prim(PrimitiveType.Capsule, "ArmL", fig.transform, new Vector3(-0.33f, 0.28f, 0f), new Vector3(0.12f, 0.34f, 0.12f), dark, false);
            armL.transform.localRotation = Quaternion.Euler(0f, 0f, -15f);
            var armR = Prim(PrimitiveType.Capsule, "ArmR", fig.transform, new Vector3(0.33f, 0.28f, 0f), new Vector3(0.12f, 0.34f, 0.12f), dark, false);
            armR.transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
            Prim(PrimitiveType.Capsule, "LegL", fig.transform, new Vector3(-0.12f, -0.5f, 0f), new Vector3(0.15f, 0.4f, 0.15f), dark, false);
            Prim(PrimitiveType.Capsule, "LegR", fig.transform, new Vector3(0.12f, -0.5f, 0f), new Vector3(0.15f, 0.4f, 0.15f), dark, false);
            foreach (var r in fig.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            var fs = fig.AddComponent<FigureScare>();
            fs.worldPosition = centre + new Vector3(0f, -0.9f, 3.4f);
            fig.transform.position = fs.worldPosition;
            sc.figure = fs;

            // far plane must reach the stars
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (cam.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() != null) cam.farClipPlane = 2000f;

            // ---- undock checklist in the capsule (module centre world x = 1.52)
            Remove("QuizConsole");
            var qz = new GameObject("QuizConsole");
            qz.transform.SetPositionAndRotation(new Vector3(2.62f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            var plate = Prim(PrimitiveType.Cube, "Plate", qz.transform, new Vector3(0f, 1.3f, 0.02f), new Vector3(1.6f, 1.0f, 0.04f), consoleMat, false);
            var question = Label(qz.transform, "Question", new Vector3(0f, 1.55f, -0.02f), "", 0.7f, new Vector2(1.5f, 0.55f), TextAlignmentOptions.Top);
            question.color = new Color(0.55f, 0.9f, 1f);
            var status = Label(qz.transform, "Status", new Vector3(0f, 0.98f, -0.02f), "", 0.6f, new Vector2(1.5f, 0.2f));
            var pads = new List<XRSimpleInteractable>();
            var texts = new List<TextMeshPro>();
            float[] px = { -0.55f, 0f, 0.55f };
            for (int i = 0; i < 3; i++)
            {
                var pad = Prim(PrimitiveType.Cube, "Answer_" + (i + 1), qz.transform, new Vector3(px[i], 0.78f, -0.05f), new Vector3(0.5f, 0.2f, 0.06f), padMat, true);
                pads.Add(pad.AddComponent<XRSimpleInteractable>());
                var t = Label(pad.transform, "Text", new Vector3(0f, 0f, -0.6f), "", 1.0f, new Vector2(0.9f, 0.9f));
                t.fontSize = 1.1f;
                t.rectTransform.sizeDelta = new Vector2(0.95f, 0.95f);
                t.color = Color.white;
                texts.Add(t);
            }
            var quiz = qz.AddComponent<QuizConsole>();
            quiz.answerButtons = pads.ToArray();
            quiz.answerLabels = texts.ToArray();
            quiz.question = question;
            quiz.status = status;

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(qz.scene);
            Debug.Log("[DeadOrbit] Endgame set up: arm console, shutter button (" + shutters.Count + " shutters), Earth + stars, quiz console.");
        }
    }
}
