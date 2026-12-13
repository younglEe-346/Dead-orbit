using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Part of "Dead Orbit/Setup Monster Weapon Menu Ending" (called from DeadOrbitGameplay.Build):
    ///  - Guide: voice lines, floating arrow + label, target marker, big objective banner
    ///  - the locker code written on the wall of Life Support
    ///  - JumpScare: the creature body used for the scripted scares
    ///  - hatches: door fills the doorway (no gaps), frame around it, steam vents, strip lights
    /// </summary>
    public static class DeadOrbitGuideBuilder
    {
        const string MatDir = "Assets/DeadOrbit/Materials/";
        const string VoiceDir = "Assets/DeadOrbit/Audio/Voice/";
        static readonly string[] Keys =
            { "intro", "hatch", "power", "cell", "powered", "monster", "filter", "code", "codesaid", "gun", "robotics", "clamps", "shutters", "checklist", "caught",
              "valve", "medkit", "airfilter", "fuses", "fuse", "antenna", "launch", "mc" };

        public static void Build(Transform root)
        {
            var nodesRoot = root.Find("StalkerNodes");
            var note = CodeNote(root);
            BuildGuide(root, nodesRoot, note);
            BuildScare(root);
            FixHatches();
        }

        // ------------------------------------------------------------------ guide
        static void BuildGuide(Transform root, Transform nodesRoot, Transform note)
        {
            var g = new GameObject("Guide");
            g.transform.SetParent(root, false);
            var guide = g.AddComponent<Guide>();

            var lines = new List<Guide.Line>();
            foreach (var k in Keys)
            {
                string p = VoiceDir + "DO_Voice_" + k + ".wav";
                var imp = AssetImporter.GetAtPath(p) as AudioImporter;
                if (imp && !imp.forceToMono) { imp.forceToMono = true; imp.SaveAndReimport(); }
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (clip) lines.Add(new Guide.Line { key = k, clip = clip });
                else Debug.LogWarning("[DeadOrbit] Missing voice line " + p);
            }
            guide.lines = lines.ToArray();

            // nodes: the stalker's graph plus two in the capsule (the guide must lead back there)
            var nodes = new List<Transform>();
            if (nodesRoot) foreach (Transform n in nodesRoot) nodes.Add(n);
            var extra = new GameObject("GuideNodes").transform;
            extra.SetParent(g.transform, false);
            foreach (var p in new[] { new Vector3(-1.4f, 0f, 0f), new Vector3(0.4f, 0f, 0f), new Vector3(1.8f, 0f, 0f) })
            {
                var n = new GameObject("GuideNode").transform;
                n.SetParent(extra, false);
                n.position = p;
                nodes.Add(n);
            }
            guide.nodes = nodes.ToArray();
            guide.codeNote = note;

            var amber = MarkerMat("DO_Marker", new Color(1f, 0.78f, 0.15f, 0.95f));
            // arrow
            var arrow = new GameObject("Arrow");
            arrow.transform.SetParent(g.transform, false);
            arrow.AddComponent<MeshFilter>().sharedMesh = SaveMesh(ArrowMesh(), "DO_ArrowMesh");
            var ar = arrow.AddComponent<MeshRenderer>();
            ar.sharedMaterial = amber;
            ar.shadowCastingMode = ShadowCastingMode.Off;
            ar.receiveShadows = false;
            guide.arrow = arrow.transform;
            var overlay = OverlayTextMat();
            var label = InfoPanelBuilder.Text(g.transform, "ArrowLabel", Vector3.zero, new Vector2(0.5f, 0.06f), "", 0.32f, FontStyles.Bold, new Color(1f, 0.8f, 0.2f), TextAlignmentOptions.Center, 1f);
            if (overlay) label.fontSharedMaterial = overlay;
            guide.arrowLabel = label;
            // marker over the target
            var marker = new GameObject("Marker");
            marker.transform.SetParent(g.transform, false);
            marker.AddComponent<MeshFilter>().sharedMesh = SaveMesh(DiamondMesh(), "DO_DiamondMesh");
            var mr = marker.AddComponent<MeshRenderer>();
            mr.sharedMaterial = amber;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            guide.marker = marker.transform;
            // big objective banner
            var banner = InfoPanelBuilder.Text(g.transform, "Banner", Vector3.zero, new Vector2(1.4f, 0.5f), "", 0.9f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, 1f);
            if (overlay) banner.fontSharedMaterial = overlay;
            banner.outlineWidth = 0.15f;
            guide.banner = banner;
        }

        static Transform CodeNote(Transform root)
        {
            // scrawled on the wall of Life Support, opposite the scrubber machine
            var n = new GameObject("LockerCode").transform;
            n.SetParent(root, false);
            n.position = new Vector3(-15.9f, 1.45f, -1.3f);
            n.rotation = Quaternion.Euler(0f, 180f, 0f);   // text reads from -Z: turned to face +Z, into the corridor
            var back = InfoPanelBuilder.Quad(n, "Paper", new Vector3(0f, 0f, 0.01f), new Vector2(0.9f, 0.55f),
                InfoPanelBuilder.Unlit("DO_CodePaper", new Color(0.85f, 0.82f, 0.7f), false, null));
            back.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            InfoPanelBuilder.Text(n, "Code", new Vector3(0f, 0f, 0f), new Vector2(0.85f, 0.5f),
                "<size=45%>WEAPON LOCKER CODE</size>\n<b>9  0  3</b>\n<size=35%>(locker is in the airlock, near the capsule)</size>",
                1.2f, FontStyles.Normal, new Color(0.6f, 0.05f, 0.03f), TextAlignmentOptions.Center, 0f);
            return n;
        }

        // ------------------------------------------------------------------ jump scare body
        static void BuildScare(Transform root)
        {
            var g = new GameObject("JumpScare");
            g.transform.SetParent(root, false);
            var js = g.AddComponent<JumpScare>();
            var body = new GameObject("ScareBody");
            body.transform.SetParent(g.transform, false);
            var skin = InfoPanelBuilder.Unlit("DO_ScareSkin", new Color(0.13f, 0.11f, 0.11f), false, null);
            var eye = InfoPanelBuilder.Unlit("DO_StalkerEye", new Color(0.9f, 0.95f, 0.85f), false, null);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DeadOrbit/Models/DO_Stalker.fbx");
            if (DeadOrbitStalkerRig.Available)
            {
                // the rigged creature, unlit so it shows in the blackout; JumpScare plays its Lunge
                DeadOrbitStalkerRig.EnsureImport();
                js.faceAnimator = DeadOrbitStalkerRig.Instantiate(body.transform, DeadOrbitStalkerRig.UnlitSkin(), eye, DeadOrbitStalkerRig.Controller());
                js.headHeight = DeadOrbitStalkerRig.ScareHeadHeight;
                js.lungeTime = DeadOrbitStalkerRig.ScareLungeTime;
                js.lungeSpeed = DeadOrbitStalkerRig.ScareLungeSpeed;
                js.lungeEnd = DeadOrbitStalkerRig.ScareLungeEnd;
                js.reach = DeadOrbitStalkerRig.ScareReach;
            }
            else if (model)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, body.transform);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.gameObject.SetActive(r.name == "Pose_1");
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = mats[i] && mats[i].name.Contains("Eye") ? eye : skin;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            js.face = body;
            body.SetActive(false);
        }

        // ------------------------------------------------------------------ hatches
        static void FixHatches()
        {
            var frameMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "DO_Dark.mat");
            var trimMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "DO_Rail.mat");
            var steamMat = SteamMat();
            foreach (var h in Object.FindObjectsByType<HatchDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (var n in new[] { "DoorFrame", "Steam" })
                {
                    Transform old;
                    while ((old = h.transform.Find(n)) != null) Object.DestroyImmediate(old.gameObject);
                }
                // the door slab fills the 1.2 x 2.05 doorway and tucks into the wall on every side
                var slab = h.door.Find("Door");
                if (slab)
                {
                    slab.localScale = new Vector3(1.38f, 2.22f, 0.1f);
                    slab.localPosition = new Vector3(0f, 1.1f, 0f);
                }
                // frame on both faces: two posts and a lintel, with a yellow edge
                var frame = new GameObject("DoorFrame").transform;
                frame.SetParent(h.transform, false);
                foreach (float z in new[] { -0.085f, 0.085f })
                {
                    foreach (float x in new[] { -0.67f, 0.67f })
                    {
                        Box(frame, "Post", new Vector3(x, 1.1f, z), new Vector3(0.16f, 2.24f, 0.05f), frameMat);
                        Box(frame, "Edge", new Vector3(x - Mathf.Sign(x) * 0.075f, 1.05f, z * 1.25f), new Vector3(0.02f, 2.05f, 0.012f), trimMat);
                    }
                    Box(frame, "Lintel", new Vector3(0f, 2.16f, z), new Vector3(1.5f, 0.2f, 0.05f), frameMat);
                    Box(frame, "LintelEdge", new Vector3(0f, 2.06f, z * 1.25f), new Vector3(1.2f, 0.02f, 0.012f), trimMat);
                }
                // steam vents above the door on both sides
                var steam = new List<ParticleSystem>();
                var sroot = new GameObject("Steam").transform;
                sroot.SetParent(h.transform, false);
                foreach (float z in new[] { -0.2f, 0.2f })
                    foreach (float x in new[] { -0.55f, 0.55f })
                        steam.Add(Steam(sroot, new Vector3(x, 2.05f, z), z < 0 ? -1f : 1f, steamMat));
                h.steam = steam.ToArray();
                var strips = new List<Renderer>();
                foreach (var r in h.door.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Strip")) strips.Add(r);
                h.strips = strips.ToArray();
                EditorUtility.SetDirty(h);
            }
        }

        static ParticleSystem Steam(Transform parent, Vector3 lp, float side, Material mat)
        {
            var go = new GameObject("Vent");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            // cone points out of the wall and a little down
            go.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.35f, side));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1.0f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.85f, 0.88f, 0.9f, 0.45f);
            main.gravityModifier = -0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            var em = ps.emission;
            em.rateOverTime = 18f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 22f;
            sh.radius = 0.04f;
            var vel = ps.limitVelocityOverLifetime;
            vel.enabled = true;
            vel.limit = 0.5f;
            vel.dampen = 0.15f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 10f;
            return ps;
        }

        // ------------------------------------------------------------------ assets
        static Material MarkerMat(string name, Color c)
        {
            string p = MatDir + name + ".mat";
            var sh = Shader.Find("DeadOrbit/Marker");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh;
            m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material OverlayTextMat()
        {
            string p = MatDir + "DO_TextOverlay.mat";
            var sh = Shader.Find("TextMeshPro/Distance Field Overlay");
            var font = TMP_Settings.defaultFontAsset;
            if (!sh || !font) return null;
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(font.material); AssetDatabase.CreateAsset(m, p); }
            m.CopyPropertiesFromMaterial(font.material);
            m.shader = sh;
            m.renderQueue = 4000;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material SteamMat()
        {
            string tp = "Assets/DeadOrbit/Textures/DO_Puff.png";
            if (!File.Exists(tp))
            {
                const int S = 64;
                var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                var rng = new System.Random(5);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.5f + 0.5f;
                        float a = Mathf.Clamp01(1f - d) * n;
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                t.Apply();
                File.WriteAllBytes(tp, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(tp);
                var imp = (TextureImporter)AssetImporter.GetAtPath(tp);
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            string p = MatDir + "DO_Steam.mat";
            var sh = Shader.Find("DeadOrbit/Steam");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh;
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh SaveMesh(Mesh m, string name)
        {
            string p = "Assets/DeadOrbit/Models/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (old) { old.Clear(); EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); return old; }
            m.name = name;
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        /// <summary>Flat arrow pointing to +Z: a shaft and a wide head, 2.5 cm thick.</summary>
        static Mesh ArrowMesh()
        {
            var parts = new List<CombineInstance>();
            parts.Add(new CombineInstance { mesh = Prism(new[] { new Vector2(-0.028f, -0.12f), new Vector2(0.028f, -0.12f), new Vector2(0.028f, 0.02f), new Vector2(-0.028f, 0.02f) }, 0.025f), transform = Matrix4x4.identity });
            parts.Add(new CombineInstance { mesh = Prism(new[] { new Vector2(-0.08f, 0.02f), new Vector2(0.08f, 0.02f), new Vector2(0f, 0.13f) }, 0.025f), transform = Matrix4x4.identity });
            var m = new Mesh();
            m.CombineMeshes(parts.ToArray(), true, true);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Convex polygon (x, z) extruded along Y, flat shaded.</summary>
        static Mesh Prism(Vector2[] pts, float h)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            int k = pts.Length;
            // top and bottom fans
            foreach (float y in new[] { h / 2, -h / 2 })
            {
                int b = v.Count;
                for (int i = 0; i < k; i++) { v.Add(new Vector3(pts[i].x, y, pts[i].y)); n.Add(y > 0 ? Vector3.up : Vector3.down); }
                for (int i = 1; i < k - 1; i++)
                {
                    if (y > 0) { t.Add(b); t.Add(b + i + 1); t.Add(b + i); }
                    else { t.Add(b); t.Add(b + i); t.Add(b + i + 1); }
                }
            }
            for (int i = 0; i < k; i++)
            {
                Vector3 a = new Vector3(pts[i].x, 0, pts[i].y), c = new Vector3(pts[(i + 1) % k].x, 0, pts[(i + 1) % k].y);
                Vector3 nn = Vector3.Cross(Vector3.up, c - a).normalized * -1f;
                int b = v.Count;
                v.Add(a + Vector3.up * h / 2); v.Add(c + Vector3.up * h / 2); v.Add(c - Vector3.up * h / 2); v.Add(a - Vector3.up * h / 2);
                for (int j = 0; j < 4; j++) n.Add(nn);
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            return m;
        }

        static Mesh DiamondMesh()
        {
            Vector3[] p = { Vector3.up * 1.4f, Vector3.down * 1.4f, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            int[,] f = { { 0, 4, 2 }, { 0, 2, 5 }, { 0, 5, 3 }, { 0, 3, 4 }, { 1, 2, 4 }, { 1, 5, 2 }, { 1, 3, 5 }, { 1, 4, 3 } };
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 3; j++) { t.Add(v.Count); v.Add(p[f[i, j]]); }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            return m;
        }

        static void Box(Transform parent, string name, Vector3 lp, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            g.isStatic = false;
        }
    }
}
