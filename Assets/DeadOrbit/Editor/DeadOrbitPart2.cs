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
    /// Part 2 of the feedback plan: Medical bay (leak valve + medkit), breaker box with three fuses next to the
    /// Robotics hatch, Comms room (antenna crank + Mission Control) and the capsule launch panel (3 switches + lever).
    /// All props are Hyper3D models (Assets/DeadOrbit/Models/Part2). Called from DeadOrbitGameplay.Build.
    /// </summary>
    public static class DeadOrbitPart2
    {
        const string Dir = "Assets/DeadOrbit/Models/Part2/";
        const string MatDir = "Assets/DeadOrbit/Materials/";

        /// <summary>Extra turn (degrees) of each model so its front faces +Z of its holder; found by eye.</summary>
        static readonly Dictionary<string, float> Front = new Dictionary<string, float>
        {
            { "MedCabinet", 0f }, { "MedBed", 0f }, { "CommsDesk", 0f }, { "BreakerPanel", 0f },
            { "Valve", 0f }, { "MedkitCase", 0f }, { "FuseCartridge", 0f }, { "Crank", 0f },
        };

        [MenuItem("Dead Orbit/Part 2 - Props, Quests, Launch panel")]
        public static void BuildMenu()
        {
            var root = GameObject.Find("Gameplay");
            if (!root) { Debug.LogError("[DeadOrbit] Run Dead Orbit/Setup Monster Weapon Menu Ending first."); return; }
            Build(root.transform);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }

        public static void Build(Transform gameplay)
        {
            var old = gameplay.Find("Part2");
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Part2").transform;
            root.SetParent(gameplay, false);

            Medbay(root);
            FuseSystem(root);
            Comms(root);
            LaunchPanel();
            TutorialPanel(root);
            CapsulePortholes(root);
            Debug.Log("[DeadOrbit] Part 2 built: medical bay, fuse box, comms, launch panel.");
        }

        // ------------------------------------------------------------------ medical bay
        static void Medbay(Transform root)
        {
            var bay = new GameObject("MedicalBay").transform;
            bay.SetParent(root, false);
            float west = Wall(new Vector3(-6.82f, 1.3f, -4.3f), Vector3.left).x;
            float east = Wall(new Vector3(-6.82f, 1.3f, -4.3f), Vector3.right).x;
            float endZ = Wall(new Vector3(-6.82f, 1.3f, -4.3f), Vector3.back).z;

            // supply cabinet on the end wall, facing the door
            var cab = Model(bay, "MedCabinet", new Vector3(-6.82f, 0.45f, endZ + 0.22f), 0f, 1.6f, false, false);
            Collide(cab, false);

            // bed along the east wall with the medkit on it
            var bed = Model(bay, "MedBed", new Vector3(east - 0.62f, 0f, -5.0f), 0f, 1.35f, false, true);
            Collide(bed, true);
            Bounds bb = Bounds(bed);
            var kit = Model(bay, "MedkitCase", new Vector3(bb.center.x, bb.max.y + 0.02f, bb.center.z), 90f, 0.2f, false, false);
            kit.name = "Medkit";
            var bx = kit.gameObject.AddComponent<BoxCollider>();
            Bounds kb = Bounds(kit);
            bx.center = kit.transform.InverseTransformPoint(kb.center);
            bx.size = kit.transform.InverseTransformVector(kb.size).Abs();
            var rb = kit.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            kit.gameObject.AddComponent<XRGrabInteractable>();
            kit.gameObject.AddComponent<Medkit>();

            // valve on the west wall: the wheel faces the room
            var valve = Model(bay, "Valve", new Vector3(west + 0.2f, 1.15f, -3.3f), 90f, 0.55f, true, false);
            valve.name = "ValveWheel";
            var sc = valve.gameObject.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            Bounds vb = Bounds(valve);
            sc.center = valve.transform.InverseTransformPoint(vb.center);
            sc.radius = 0.3f / valve.transform.lossyScale.x;
            valve.gameObject.AddComponent<XRSimpleInteractable>();
            var twist = valve.gameObject.AddComponent<TwistControl>();
            twist.spinner = valve.transform;
            twist.localAxis = ThinAxis(valve);
            twist.turnsNeeded = 2f;
            twist.requiresPower = false;
            twist.progressRing = Icons.Make("Progress", valve.transform, valve.transform.InverseTransformPoint(vb.center) + Vector3.zero, 0.5f, 0, new Color(1f, 0.55f, 0.15f), new Color(1f, 1f, 1f, 0.1f), null, 0, 0.5f);
            // the ring must not spin with the wheel and must face the player: parent it to the bay, at the wheel
            twist.progressRing.transform.SetParent(bay, true);
            twist.progressRing.transform.position = vb.center + Vector3.right * 0.12f;
            twist.progressRing.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            twist.progressRing.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            twist.progressRing.sharedMaterial.SetFloat("_Thickness", 0.08f);

            var leak = bay.gameObject.AddComponent<ValveLeak>();
            leak.wheel = twist;
            leak.spray = new[] { Spray(bay, vb.center + new Vector3(0.15f, -0.1f, 0f), Vector3.right) };
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            lamp.name = "LeakLight";
            lamp.transform.SetParent(bay, false);
            lamp.transform.position = new Vector3(west + 0.1f, 2.1f, -3.3f);
            lamp.transform.localScale = Vector3.one * 0.12f;
            lamp.GetComponent<Renderer>().sharedMaterial = LampMat();
            leak.warningLight = lamp.GetComponent<Renderer>();
            leak.label = Label(bay, "ValveSign", new Vector3(west + 0.16f, 1.75f, -3.3f), -90f, "NO POWER", Icons.Valve);
        }

        // ------------------------------------------------------------------ fuses
        static void FuseSystem(Transform root)
        {
            var sys = new GameObject("Fuses").transform;
            sys.SetParent(root, false);
            var robotics = GameObject.Find("Hatch_Robotics");
            if (!robotics) { Debug.LogWarning("[DeadOrbit] Hatch_Robotics not found."); return; }

            // breaker box on the corridor wall just past the hatch
            Vector3 from = new Vector3(-25.3f, 1.3f, 0f);
            Vector3 wall = Wall(from, Vector3.forward);
            var box = Model(sys, "BreakerPanel", new Vector3(from.x, 0.95f, wall.z - 0.13f), 180f, 1.0f, false, false);
            box.name = "FuseBoxModel";
            Bounds b = Bounds(box);
            var fb = sys.gameObject.AddComponent<FuseBox>();
            var sockets = new List<XRSocketInteractor>();
            var lights = new List<Renderer>();
            for (int i = 0; i < 3; i++)
            {
                var s = new GameObject("FuseSocket_" + i);
                s.transform.SetParent(sys, false);
                s.transform.position = new Vector3(b.center.x + (1 - i) * b.size.x * 0.27f, b.min.y + b.size.y * 0.62f, b.min.z - 0.03f);
                var col = s.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.08f;
                var si = s.AddComponent<XRSocketInteractor>();
                si.showInteractableHoverMeshes = false;
                sockets.Add(si);
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(lamp.GetComponent<Collider>());
                lamp.name = "SlotLight_" + i;
                lamp.transform.SetParent(sys, false);
                lamp.transform.position = s.transform.position + new Vector3(0f, 0.17f, -0.02f);
                lamp.transform.localScale = Vector3.one * 0.05f;
                lamp.GetComponent<Renderer>().sharedMaterial = LampMat();
                lights.Add(lamp.GetComponent<Renderer>());
            }
            fb.sockets = sockets.ToArray();
            fb.slotLights = lights.ToArray();
            fb.label = Label(sys, "FuseSign", new Vector3(b.center.x, b.max.y + 0.3f, b.min.z - 0.04f), 180f, "0 / 3", Icons.Fuse);
            var hatch = robotics.GetComponent<HatchDoor>();
            fb.hatch = hatch;
            if (hatch) { hatch.fuseBox = fb; EditorUtility.SetDirty(hatch); }

            // three fuses lying around: Power, Life Support, Crew Quarters
            var spots = new[] { new Vector3(-8.9f, 1.2f, -0.9f), new Vector3(-19.4f, 1.2f, 0.9f), new Vector3(-22.46f, 1.2f, -2.6f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var f = new GameObject("Fuse_" + i);
                f.transform.SetParent(sys, false);
                f.transform.position = spots[i];
                var m = Model(f.transform, "FuseCartridge", spots[i], 0f, 0.16f, true, false);
                var sc = f.AddComponent<SphereCollider>();
                sc.radius = 0.1f;
                var rb = f.AddComponent<Rigidbody>();
                rb.mass = 0.2f;
                f.AddComponent<XRGrabInteractable>();
                f.AddComponent<Fuse>();
                f.AddComponent<FloatingProp>();
            }
        }

        // ------------------------------------------------------------------ comms
        static void Comms(Transform root)
        {
            var room = new GameObject("CommsRoom").transform;
            room.SetParent(root, false);
            Vector3 c = new Vector3(-6.82f, 1.3f, 4.3f);
            float west = Wall(c, Vector3.left).x;
            float endZ = Wall(c, Vector3.forward).z;

            var desk = Model(room, "CommsDesk", new Vector3(-6.82f, 0f, endZ - 0.4f), 180f, 1.15f, false, false, true);
            Collide(desk, true);
            Bounds db = Bounds(desk);

            // signal bars above the desk
            var bars = new List<Renderer>();
            var mat = LampMat();
            for (int i = 0; i < 4; i++)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(bar.GetComponent<Collider>());
                bar.name = "SignalBar_" + i;
                bar.transform.SetParent(room, false);
                float h = 0.08f + 0.05f * i;
                bar.transform.position = new Vector3(-6.82f + (i - 1.5f) * 0.11f, 1.75f + h / 2f, endZ - 0.04f);
                bar.transform.localScale = new Vector3(0.07f, h, 0.02f);
                bar.GetComponent<Renderer>().sharedMaterial = mat;
                bars.Add(bar.GetComponent<Renderer>());
            }

            // crank on the west wall
            var crank = Model(room, "Crank", new Vector3(west + 0.2f, 1.2f, 4.6f), 90f, 0.5f, true, false);
            crank.name = "CrankHandle";
            Bounds cb = Bounds(crank);
            var sc = crank.gameObject.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.center = crank.transform.InverseTransformPoint(cb.center);
            sc.radius = 0.3f / crank.transform.lossyScale.x;
            crank.gameObject.AddComponent<XRSimpleInteractable>();
            var twist = crank.gameObject.AddComponent<TwistControl>();
            twist.spinner = crank.transform;
            twist.localAxis = ThinAxis(crank);
            twist.turnsNeeded = 3f;
            twist.clickPitch = 1.4f;
            var ring = Icons.Make("Progress", room, Vector3.zero, 0.5f, 0, new Color(1f, 0.55f, 0.15f), new Color(1f, 1f, 1f, 0.1f), null, 0, 0.5f);
            ring.transform.position = cb.center + Vector3.right * 0.12f;
            ring.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            ring.sharedMaterial.SetFloat("_Thickness", 0.08f);
            twist.progressRing = ring;

            var ac = room.gameObject.AddComponent<AntennaCrank>();
            ac.crank = twist;
            ac.signalBars = bars.ToArray();
            ac.missionControl = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/DeadOrbit/Audio/Voice/DO_Voice_mc.wav");
            ac.label = Label(room, "CommsSign", new Vector3(west + 0.16f, 1.85f, 4.6f), -90f, "NO SIGNAL", Icons.Antenna);
        }

        // ------------------------------------------------------------------ capsule portholes
        /// <summary>Space-window glass (stars + Earth) in the two bolted portholes of the capsule, open from the start.</summary>
        static void CapsulePortholes(Transform root)
        {
            var cap = GameObject.Find("Mod_Capsule");
            var disc = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/DeadOrbit/Models/Porthole/DO_WindowDisc.asset");
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Models/Porthole/DO_WindowGlass.mat");
            if (!cap || !disc || !mat) { Debug.LogWarning("[DeadOrbit] Capsule portholes skipped (module, disc or glass material missing)."); return; }
            var holder = new GameObject("CapsuleWindows").transform;
            holder.SetParent(root, false);
            const float R = 1.3f, zc = 1.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 n = new Vector3(0f, Mathf.Sin(22f * Mathf.Deg2Rad), side * Mathf.Cos(22f * Mathf.Deg2Rad));   // Unity axes: up is Y, the hull sides are +-Z
                Vector3 nw = cap.transform.TransformDirection(n);   // outward, in world space (the module may be turned)
                Vector3 c = cap.transform.TransformPoint(new Vector3(-0.2f, zc, 0f) + n * R) - nw * 0.158f;
                var g = new GameObject(side < 0 ? "Porthole_R" : "Porthole_L");
                g.transform.SetParent(holder, false);
                g.transform.position = c;
                g.transform.rotation = Quaternion.LookRotation(nw, Vector3.up);   // the glass shader is seen from its -Z side, so +Z points out of the hull
                g.transform.localScale = Vector3.one * 0.55f;
                g.AddComponent<MeshFilter>().sharedMesh = disc;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                var mpb = new MaterialPropertyBlock();
                mpb.SetFloat("_Open", 1f);
                mpb.SetFloat("_Edge", 0.25f);
                // the Earth sits low towards +Z: tip the view down (and turn the far porthole round) so both windows look at it
                mpb.SetVector("_Bias", new Vector4(0f, -0.95f, 1.86f, 0f));
                r.SetPropertyBlock(mpb);
            }
        }

        // ------------------------------------------------------------------ tutorial
        /// <summary>Controller tutorial hologram in front of the player's start position (replaces the text briefing panel).</summary>
        static void TutorialPanel(Transform root)
        {
            var howTo = GameObject.Find("Panel_HowTo");
            if (howTo) howTo.SetActive(false);
            var t = new GameObject("Tutorial").transform;
            t.SetParent(root, false);
            t.position = new Vector3(-0.25f, 1.5f, 0f);
            t.rotation = Quaternion.Euler(0f, -90f, 0f);            // reads from the player's side (+X)
            var tut = t.gameObject.AddComponent<Tutorial>();
            tut.atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/DeadOrbit/Resources/DO_Tutorial.png");
        }

        // ------------------------------------------------------------------ launch panel
        static void LaunchPanel()
        {
            var q = GameObject.Find("QuizConsole");
            if (!q) return;
            var quiz = q.GetComponent<QuizConsole>();
            var lampMat = LampMat();
            var metal = Lit("DO_P2Metal", new Color(0.35f, 0.36f, 0.4f), 0.5f);
            var red = Lit("DO_P2Red", new Color(0.8f, 0.08f, 0.05f), 0.4f);

            var lights = new List<Renderer>();
            for (int i = 0; i < quiz.answerButtons.Length; i++)
            {
                var b = quiz.answerButtons[i];
                if (!b) continue;
                var l = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(l.GetComponent<Collider>());
                l.name = "SwitchLight_" + i;
                l.transform.SetParent(q.transform, false);
                l.transform.localPosition = b.transform.localPosition + new Vector3(0f, 0.13f, 0f);
                l.transform.localScale = Vector3.one * 0.06f;
                l.GetComponent<Renderer>().sharedMaterial = lampMat;
                lights.Add(l.GetComponent<Renderer>());
            }
            foreach (var t in quiz.answerLabels) if (t) t.text = "";
            quiz.switchLights = lights.ToArray();

            // the big red lever to the right of the screen
            var pivot = new GameObject("LeverPivot").transform;
            pivot.SetParent(q.transform, false);
            pivot.localPosition = new Vector3(1.05f, 0.85f, -0.08f);
            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(rod.GetComponent<Collider>());
            rod.name = "Rod";
            rod.transform.SetParent(pivot, false);
            rod.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            rod.transform.localScale = new Vector3(0.03f, 0.15f, 0.03f);
            rod.GetComponent<Renderer>().sharedMaterial = metal;
            var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob.name = "Knob";
            var kc = knob.GetComponent<SphereCollider>();
            kc.isTrigger = true;
            kc.radius = 1.4f;
            knob.transform.SetParent(pivot, false);
            knob.transform.localPosition = new Vector3(0f, 0.33f, 0f);
            knob.transform.localScale = Vector3.one * 0.09f;
            knob.GetComponent<Renderer>().sharedMaterial = red;
            var xr = knob.AddComponent<XRSimpleInteractable>();
            var baseBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(baseBox.GetComponent<Collider>());
            baseBox.name = "LeverBase";
            baseBox.transform.SetParent(q.transform, false);
            baseBox.transform.localPosition = pivot.localPosition + new Vector3(0f, -0.04f, 0f);
            baseBox.transform.localScale = new Vector3(0.14f, 0.08f, 0.1f);
            baseBox.GetComponent<Renderer>().sharedMaterial = metal;
            var ll = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ll.GetComponent<Collider>());
            ll.name = "LeverLight";
            ll.transform.SetParent(q.transform, false);
            ll.transform.localPosition = pivot.localPosition + new Vector3(0f, -0.1f, -0.02f);
            ll.transform.localScale = Vector3.one * 0.05f;
            ll.GetComponent<Renderer>().sharedMaterial = lampMat;
            quiz.lever = xr;
            quiz.leverPivot = pivot;
            quiz.leverLight = ll.GetComponent<Renderer>();
            EditorUtility.SetDirty(quiz);
        }

        // ------------------------------------------------------------------ helpers
        static Vector3 Wall(Vector3 from, Vector3 dir)
        {
            RaycastHit h;
            if (Physics.Raycast(from, dir, out h, 6f, ~0, QueryTriggerInteraction.Ignore)) return h.point;
            Debug.LogWarning("[DeadOrbit] Part 2: no wall found from " + from + " towards " + dir);
            return from + dir * 1.4f;
        }

        static Vector3 Abs(this Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        /// <summary>The thinnest bounds axis of the model, in the model's own local space (the wheel's axle).</summary>
        static Vector3 ThinAxis(Transform t)
        {
            Bounds b = Bounds(t);
            Vector3 s = t.InverseTransformVector(b.size).Abs();
            if (s.x <= s.y && s.x <= s.z) return Vector3.right;
            if (s.y <= s.z) return Vector3.up;
            return Vector3.forward;
        }

        static void Collide(Transform t, bool solid)
        {
            Bounds b = Bounds(t);
            var bc = t.gameObject.AddComponent<BoxCollider>();
            bc.center = t.InverseTransformPoint(b.center);
            bc.size = t.InverseTransformVector(b.size).Abs();
            bc.enabled = solid;
        }

        /// <summary>
        /// Adds a Hyper3D model: its bounds centre sits over pos (horizontally), the bottom on pos.y (or the centre when
        /// centred). yaw turns it about Y. Scaled so its height (or its longest side when byLongest) is size.
        /// longAxisZ / longAxisX turn it so the long side runs along Z / X.
        /// </summary>
        internal static Transform Model(Transform parent, string name, Vector3 pos, float yaw, float size, bool centred, bool longAxisZ, bool longAxisX = false)
        {
            string dir = Dir + name + "/";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "DO_" + name + ".fbx");
            if (!fbx) { Debug.LogWarning("[DeadOrbit] Missing model " + name); return new GameObject(name).transform; }
            Prepare(dir, name);

            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            Bounds b = Bounds(m);                                  // upright, at the origin
            m.transform.SetParent(holder, false);
            m.transform.localPosition = new Vector3(-b.center.x, centred ? -b.center.y : -b.min.y, -b.center.z);
            float k = (centred ? Mathf.Max(b.size.x, b.size.y, b.size.z) : b.size.y) / 1f;
            holder.localScale = Vector3.one * (size / k);
            float turn = Front.ContainsKey(name) ? Front[name] : 0f;
            if (longAxisZ && b.size.x > b.size.z) turn += 90f;
            if (longAxisX && b.size.z > b.size.x) turn += 90f;
            holder.rotation = Quaternion.Euler(0f, yaw + turn, 0f);
            holder.position = pos;

            var mat = Material(dir, name);
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return holder;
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

        static Bounds Bounds(Component c)
        {
            var rs = c.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Bounds Bounds(GameObject go) { return Bounds(go.transform); }

        static Material Lit(string name, Color c, float smooth)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A lamp material: the scripts tint it per object (emissive, no real light).</summary>
        static Material LampMat()
        {
            var m = Lit("DO_P2Lamp", new Color(0.2f, 0.2f, 0.2f), 0.2f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }

        static TextMeshPro Label(Transform parent, string name, Vector3 pos, float yaw, string text, int icon)
        {
            var t = InfoPanelBuilder.Text(parent, name, Vector3.zero, new Vector2(0.9f, 0.22f), text, 0.9f, FontStyles.Bold, new Color(1f, 0.8f, 0.3f), TextAlignmentOptions.Center, 2f);
            t.transform.position = pos;
            t.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var li = t.gameObject.AddComponent<LabelIcon>();
            li.icon = icon;
            return t;
        }

        static ParticleSystem Spray(Transform parent, Vector3 pos, Vector3 dir)
        {
            var go = new GameObject("LeakSpray");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.3f;
            main.startSpeed = 1.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startColor = new Color(0.85f, 0.92f, 1f, 0.45f);
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 26f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 16f; sh.radius = 0.03f;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.6f)));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            var hatch = Object.FindFirstObjectByType<HatchDoor>();
            if (hatch && hatch.steam != null && hatch.steam.Length > 0 && hatch.steam[0])
                pr.sharedMaterial = hatch.steam[0].GetComponent<ParticleSystemRenderer>().sharedMaterial;
            ps.Play();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }
    }
}
