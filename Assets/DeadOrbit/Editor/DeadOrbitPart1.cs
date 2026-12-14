using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// "Less text, more station" pass (classmates' and teacher's feedback), called from DeadOrbitGameplay.Build:
    ///  - signs: one or two words plus an icon; info panels unfold their paragraph only when you walk up to them
    ///  - maps: a wall map in Hub 1 and Life Support, a hologram map above the left wrist
    ///  - windows: Hyper3D portholes with an iris shutter that opens when the power returns, showing a baked space view
    ///  - space suit: white gloves and a Hyper3D gauntlet on each forearm (the wrist screen sits on the left one)
    /// </summary>
    public static class DeadOrbitPart1
    {
        const string PortholeDir = "Assets/DeadOrbit/Models/Porthole/";
        const string CuffDir = "Assets/DeadOrbit/Models/SuitCuff/";
        const string SpaceCube = "Assets/DeadOrbit/Textures/DO_SpaceCube.png";
        const float WindowDiameter = 0.8f;
        const float WindowHeight = 1.5f;

        [MenuItem("Dead Orbit/Part 1 - Signs, Maps, Windows, Suit")]
        public static void Menu()
        {
            var root = GameObject.Find("Gameplay");
            if (!root) { Debug.LogError("[DeadOrbit] Run 'Setup Monster Weapon Menu Ending' first."); return; }
            Build(root.transform);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }

        public static void Build(Transform root)
        {
            var old = root.Find("Part1");
            if (old) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Part1").transform;
            g.SetParent(root, false);

            Signs();
            Maps(g);
            Windows(g);
            Suit();
            DeadOrbitConsoles.Build();
            Debug.Log("[DeadOrbit] Part 1 set up: icon signs, maps, windows with shutters, space suit.");
        }

        // ------------------------------------------------------------------ signs and panels
        static void Signs()
        {
            Icon("PowerConsole/Label", Icons.Power);
            Icon("ScrubberConsole/Label", Icons.Air);
            Icon("ArmConsole/Label", Icons.Arm);
            Icon("ShutterPost/Label", Icons.Window);
            foreach (var h in Object.FindObjectsByType<HatchDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                h.lockedText = "NO POWER";
                h.closedText = "PULL";
                EditorUtility.SetDirty(h);
                if (h.label) AddIcon(h.label.gameObject, Icons.Hatch);
            }

            var code = GameObject.Find("LockerCode");
            if (code)
            {
                var t = code.GetComponentInChildren<TMP_Text>(true);
                if (t) { t.text = "<b>9  0  3</b>"; EditorUtility.SetDirty(t); AddIcon(t.gameObject, Icons.Lock); }
            }
            var locker = GameObject.Find("WeaponLocker");
            if (locker)
            {
                var clue = locker.transform.Find("DoorHinge/Clue");
                var t = clue ? clue.GetComponent<TMP_Text>() : null;
                if (t) { t.text = "<size=180%><b>? ? ?</b></size>"; EditorUtility.SetDirty(t); AddIcon(t.gameObject, Icons.Gun); }
            }

            var panels = GameObject.Find("InfoPanels");
            if (panels)
                foreach (Transform p in panels.transform)
                {
                    if (p.name == "Panel_HowTo") continue;      // the controls stay readable from the start
                    if (!p.GetComponent<PanelReveal>()) p.gameObject.AddComponent<PanelReveal>();
                }
        }

        static void Icon(string path, int icon)
        {
            var go = GameObject.Find(path);
            if (go) AddIcon(go, icon);
            else Debug.LogWarning("[DeadOrbit] Sign not found: " + path);
        }

        static void AddIcon(GameObject label, int icon)
        {
            var li = label.GetComponent<LabelIcon>();
            if (!li) li = label.AddComponent<LabelIcon>();
            li.icon = icon;
            EditorUtility.SetDirty(li);
        }

        // ------------------------------------------------------------------ maps
        static void Maps(Transform root)
        {
            var rooms = new List<Vector4>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Mod_") || (t.parent && t.parent.name.StartsWith("Mod_"))) continue;
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                rooms.Add(new Vector4(b.center.x, b.center.z, b.size.x - 0.25f, b.size.z - 0.25f));
            }
            var hatches = Object.FindObjectsByType<HatchDoor>(FindObjectsSortMode.None);

            // Hub 1 now has doors on all four sides: the map hangs above the doorway to Power, facing the airlock
            Vector3 mapPos = new Vector3(-8.5f, 2.33f, 0f);
            RaycastHit mh;
            if (Physics.Raycast(new Vector3(-6.82f, 2.33f, 0f), Vector3.left, out mh, 3f, ~0, QueryTriggerInteraction.Ignore))
                mapPos = mh.point + Vector3.right * 0.03f;
            var hubMap = WallMap(root, "Map_Hub1", mapPos, rooms, hatches);
            hubMap.transform.rotation = Quaternion.Euler(0f, -90f, 0f);   // read from +X
            hubMap.GetComponent<StationMap>().scale = 0.033f;
            hubMap.GetComponent<StationMap>().dotSize = 0.055f;
            WallMap(root, "Map_LifeSupport", new Vector3(-19.75f, 1.45f, 1.33f), rooms, hatches);

            var hand = GameObject.Find("RightHand (Teleport Locomotion)");   // the wrist screen is on the left
            var w = new GameObject("WristMap");
            w.transform.SetParent(root, false);
            var m = w.AddComponent<StationMap>();
            m.rooms = rooms.ToArray();
            m.hatches = hatches;
            m.wrist = true;
            m.anchor = hand ? hand.transform : null;
            m.anchorOffset = new Vector3(0.104f, -0.02f, -0.19f);
            m.scale = 0.011f;
            m.dotSize = 0.018f;
            m.lift = 0.16f;
        }

        static GameObject WallMap(Transform root, string name, Vector3 pos, List<Vector4> rooms, HatchDoor[] hatches)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;          // on a +Z wall, read from the room (-Z side)
            var m = go.AddComponent<StationMap>();
            m.rooms = rooms.ToArray();
            m.hatches = hatches;
            m.scale = 0.045f;
            m.dotSize = 0.07f;
            return go;
        }

        // ------------------------------------------------------------------ windows
        struct Spot { public float x; public int side; public Spot(float x, int side) { this.x = x; this.side = side; } }

        static void Windows(Transform root)
        {
            var cube = BakeSpace();
            var glassMat = GlassMaterial(cube);
            var frameMat = PbrMaterial(PortholeDir, "DO_Porthole", new Color(0.85f, 0.87f, 0.9f), 0.45f);
            var frameFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PortholeDir + "DO_Porthole.fbx");
            var disc = DiscMesh();

            var spots = new[]
            {
                new Spot(-3.75f, 1), new Spot(-9.6f, 1), new Spot(-13.6f, 1), new Spot(-12.7f, -1),
                new Spot(-15.5f, 1), new Spot(-17.6f, -1), new Spot(-27.4f, 1), new Spot(-27.2f, -1)
            };
            var parent = new GameObject("Windows").transform;
            parent.SetParent(root, false);
            int made = 0;
            foreach (var s in spots)
            {
                RaycastHit hit;
                Vector3 from = new Vector3(s.x, WindowHeight, 0f);
                if (!Physics.Raycast(from, new Vector3(0f, 0f, s.side), out hit, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!hit.collider.name.StartsWith("Mod_")) { Debug.Log("[DeadOrbit] Window skipped at x " + s.x + ": " + hit.collider.name + " in the way"); continue; }
                // the wall has raised panels: sit in front of the nearest surface under the whole window
                float wallZ = hit.point.z;
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8f;
                    for (float rr = 0.15f; rr <= WindowDiameter * 0.5f; rr += 0.12f)
                    {
                        RaycastHit h2;
                        Vector3 o = new Vector3(s.x + Mathf.Cos(ang) * rr, WindowHeight + Mathf.Sin(ang) * rr, 0f);
                        if (Physics.Raycast(o, new Vector3(0f, 0f, s.side), out h2, 3f, ~0, QueryTriggerInteraction.Ignore) && h2.collider.name.StartsWith("Mod_"))
                            wallZ = s.side > 0 ? Mathf.Min(wallZ, h2.point.z) : Mathf.Max(wallZ, h2.point.z);
                    }
                }
                if (Mathf.Abs(wallZ - hit.point.z) > 0.1f) { Debug.Log("[DeadOrbit] Window skipped at x " + s.x + ": wall not flat"); continue; }
                wallZ -= 0.006f * s.side;
                var w = new GameObject("Window_" + made);
                w.transform.SetParent(parent, false);
                w.transform.position = new Vector3(s.x, WindowHeight, wallZ);
                w.transform.rotation = s.side > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);   // -Z faces the room

                float holeR = 0f;
                if (frameFbx)
                {
                    var f = (GameObject)PrefabUtility.InstantiatePrefab(frameFbx);
                    f.name = "Frame";
                    Bounds fb = Bounds(f);
                    float k = WindowDiameter / Mathf.Max(fb.size.x, fb.size.y);
                    holeR = HoleRadius(f) * k;
                    var holder = new GameObject("FrameHolder").transform;
                    holder.SetParent(w.transform, false);
                    f.transform.SetParent(holder, false);
                    f.transform.localPosition = Vector3.zero;
                    holder.localScale = new Vector3(k, k, k * 0.45f);
                    // flat back on the wall, the bolted face towards the room
                    holder.localPosition = new Vector3(0f, 0f, -fb.size.z * k * 0.45f * 0.5f + 0.005f);
                    foreach (var r in f.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = frameMat;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.lightProbeUsage = LightProbeUsage.Off;      // the emergency probes tint it purple; flat ambient reads as metal
                    }
                    GameObjectUtility.SetStaticEditorFlags(f, StaticEditorFlags.BatchingStatic);
                }
                if (holeR <= 0f) holeR = WindowDiameter * 0.32f;

                var glass = new GameObject("Glass");
                glass.transform.SetParent(w.transform, false);
                glass.transform.localPosition = new Vector3(0f, 0f, -0.012f);
                glass.transform.localScale = Vector3.one * (holeR + 0.025f) * 2f;
                glass.AddComponent<MeshFilter>().sharedMesh = disc;
                var gr = glass.AddComponent<MeshRenderer>();
                gr.sharedMaterial = glassMat;
                gr.shadowCastingMode = ShadowCastingMode.Off;
                gr.lightProbeUsage = LightProbeUsage.Off;
                gr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                var sh = w.AddComponent<WindowShutter>();
                sh.glass = gr;
                sh.delay = 0.6f + Mathf.Abs(s.x - (-11.64f)) * 0.12f;
                made++;
            }
            Debug.Log("[DeadOrbit] Windows placed: " + made);
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Radius of the hole in the frame, in the frame's world units (before our scale).</summary>
        static float HoleRadius(GameObject f)
        {
            var mf = f.GetComponentInChildren<MeshFilter>();
            if (!mf || !mf.sharedMesh) return 0f;
            Bounds b = Bounds(f);
            float min = float.MaxValue;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 w = mf.transform.TransformPoint(v) - b.center;
                min = Mathf.Min(min, new Vector2(w.x, w.y).magnitude);
            }
            return min;
        }

        static Mesh DiscMesh()
        {
            string path = PortholeDir + "DO_WindowDisc.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m) return m;
            const int n = 48;
            var v = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var tri = new int[n * 3];
            v[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                v[i + 1] = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0f);
                uv[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                // clockwise seen from -Z, so the front faces the room
                tri[i * 3] = 0; tri[i * 3 + 1] = (i + 1) % n + 1; tri[i * 3 + 2] = i + 1;
            }
            m = new Mesh { name = "DO_WindowDisc", vertices = v, uv = uv, triangles = tri };
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material GlassMaterial(Texture cube)
        {
            string path = PortholeDir + "DO_WindowGlass.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("DeadOrbit/SpaceWindow")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("DeadOrbit/SpaceWindow");
            m.SetTexture("_Cube", cube);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material PbrMaterial(string dir, string name, Color tint, float smooth)
        {
            string path = dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + name + "_Albedo.png"));
            m.SetColor("_BaseColor", tint);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + name + "_Normal.png");
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0.2f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Renders the stars and the Earth (and nothing of the station) from the station centre into a 6-face strip,
        /// imported as a cubemap. Faces: +X -X +Y -Y +Z -Z, each seen from inside.
        /// </summary>
        static Texture BakeSpace()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Cubemap>(SpaceCube);
            if (existing && !SessionState.GetBool("DeadOrbit.RebakeSpace", false)) return existing;

            var space = GameObject.Find("Space");
            if (!space) { Debug.LogWarning("[DeadOrbit] No Space root: windows will be black."); return existing; }
            const int Layer = 29;
            var layers = new Dictionary<Transform, int>();
            foreach (var t in space.GetComponentsInChildren<Transform>(true)) { layers[t] = t.gameObject.layer; t.gameObject.layer = Layer; }

            const int S = 1024;
            var camGo = new GameObject("SpaceBakeCam");
            var cam = camGo.AddComponent<Camera>();
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = 90f;
            cam.aspect = 1f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 3000f;
            cam.transform.position = new Vector3(-13.5f, 1.4f, 0f);
            var rt = new RenderTexture(S, S, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;

            var strip = new Texture2D(S * 6, S, TextureFormat.RGB24, false);
            var face = new Texture2D(S, S, TextureFormat.RGB24, false);
            // look direction and up for each face, as Unity lays out a horizontal strip
            Vector3[] fwd = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] up = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
            var prev = RenderTexture.active;
            for (int i = 0; i < 6; i++)
            {
                cam.transform.rotation = Quaternion.LookRotation(fwd[i], up[i]);
                cam.Render();
                RenderTexture.active = rt;
                face.ReadPixels(new Rect(0, 0, S, S), 0, 0);
                face.Apply();
                strip.SetPixels(i * S, 0, S, S, face.GetPixels());
            }
            RenderTexture.active = prev;
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            rt.Release();
            foreach (var kv in layers) if (kv.Key) kv.Key.gameObject.layer = kv.Value;

            Directory.CreateDirectory(Path.GetDirectoryName(SpaceCube));
            File.WriteAllBytes(SpaceCube, strip.EncodeToPNG());
            AssetDatabase.ImportAsset(SpaceCube);
            var ti = (TextureImporter)AssetImporter.GetAtPath(SpaceCube);
            ti.textureShape = TextureImporterShape.TextureCube;
            ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
            SessionState.SetBool("DeadOrbit.RebakeSpace", false);
            return AssetDatabase.LoadAssetAtPath<Cubemap>(SpaceCube);
        }

        [MenuItem("Dead Orbit/Rebake Space View For Windows")]
        static void Rebake()
        {
            SessionState.SetBool("DeadOrbit.RebakeSpace", true);
            Menu();
        }

        // ------------------------------------------------------------------ space suit
        static void Suit()
        {
            var glove = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_SuitGlove.mat");
            if (!glove)
            {
                Directory.CreateDirectory("Assets/DeadOrbit/Materials");
                glove = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(glove, "Assets/DeadOrbit/Materials/DO_SuitGlove.mat");
            }
            glove.SetColor("_BaseColor", new Color(0.86f, 0.87f, 0.89f));
            glove.SetFloat("_Smoothness", 0.28f);
            glove.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(glove);
            var cuffMat = PbrMaterial(CuffDir, "DO_SuitCuff", Color.white, 0.5f);
            var cuffFbx = AssetDatabase.LoadAssetAtPath<GameObject>(CuffDir + "DO_SuitCuff.fbx");

            Hand("LeftHand (Smooth locomotion)", -1f, glove, cuffFbx, cuffMat);
            Hand("RightHand (Teleport Locomotion)", 1f, glove, cuffFbx, cuffMat);
        }

        static void Hand(string name, float side, Material glove, GameObject cuffFbx, Material cuffMat)
        {
            var hand = GameObject.Find(name);
            if (!hand) { Debug.LogWarning("[DeadOrbit] Hand not found: " + name); return; }
            foreach (var smr in hand.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Undo.RecordObject(smr, "suit glove");
                smr.sharedMaterial = glove;
            }
            var old = hand.transform.Find("SuitCuff");
            if (old) Object.DestroyImmediate(old.gameObject);
            if (!cuffFbx) return;

            var holder = new GameObject("SuitCuff").transform;
            holder.SetParent(hand.transform, false);
            // the wrist bone sits at (Â±0.05, -0.017, -0.107); the forearm runs back along -Z
            holder.localPosition = new Vector3(0.05f * side, -0.018f, -0.215f);
            holder.localRotation = Quaternion.Euler(90f, 0f, 0f);                 // model's long axis (Y) along the forearm
            var c = (GameObject)PrefabUtility.InstantiatePrefab(cuffFbx);
            Bounds b = Bounds(c);                                                  // measured upright, before it moves
            c.transform.SetParent(holder, false);
            c.transform.localPosition = -b.center;
            float k = 0.1f / Mathf.Max(b.size.x, b.size.z);
            holder.localScale = Vector3.one * k;
            foreach (var r in c.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = cuffMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
