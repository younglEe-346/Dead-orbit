using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Dead Orbit / Setup Monster Weapon Menu Ending. Safe to run again: it rebuilds its own "Gameplay" root and the QuizConsole.
    ///  - Cupola seal (the floor window had no collider)
    ///  - holographic undock checklist (centred, same look as the info panels)
    ///  - the stalker and its waypoints
    ///  - weapon locker (keypad 9 0 3) with the rivet gun, replacing the fire extinguisher
    ///  - pause menu
    ///  - capsule hatch door + going-home ending set (cockpit, end card)
    /// Visual meshes come from Assets/DeadOrbit/Models when present (Blender), else simple placeholders.
    /// </summary>
    public static class DeadOrbitGameplay
    {
        const string ModelDir = "Assets/DeadOrbit/Models/";
        static readonly Color Cyan = new Color(0.3f, 0.85f, 1f);
        static readonly Color Amber = new Color(1f, 0.6f, 0.15f);

        [MenuItem("Dead Orbit/Setup Monster Weapon Menu Ending")]
        public static void Build()
        {
            var old = GameObject.Find("Gameplay");
            if (old) Object.DestroyImmediate(old);
            var root = new GameObject("Gameplay");

            CupolaSeal(root.transform);
            QuizHolo();
            BuildStalker(root.transform);
            BuildLocker(root.transform);
            BuildMenu(root.transform);
            BuildEnding(root.transform);
            DressProps();
            SpaceUpgrade();
            DeadOrbitGuideBuilder.Build(root.transform);
            DeadOrbitStoryProps.Build(root.transform);
            DeadOrbitPart1.Build(root.transform);
            DeadOrbitPart2.Build(root.transform);

            var ext = GameObject.Find("Model_fire_ext");
            if (ext) { Undo.RecordObject(ext, "hide extinguisher"); ext.SetActive(false); }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("[DeadOrbit] Gameplay set up: Cupola seal, checklist, stalker, locker + rivet gun, pause menu, ending.");
        }

        // ------------------------------------------------------------------ Cupola
        static void CupolaSeal(Transform root)
        {
            // invisible wall where the neck meets the dome: stand at the glass, look out, do not step into the window
            var g = new GameObject("CupolaSeal");
            g.transform.SetParent(root, false);
            g.transform.position = new Vector3(-22.46f, 1.3f, 3.62f);
            var b = g.AddComponent<BoxCollider>();
            b.size = new Vector3(3.2f, 3f, 0.4f);
        }

        // ------------------------------------------------------------------ checklist
        static void QuizHolo()
        {
            var oldQ = GameObject.Find("QuizConsole");
            Vector3 pos = oldQ ? oldQ.transform.position : new Vector3(2.62f, 0f, 0f);
            Quaternion rot = oldQ ? oldQ.transform.rotation : Quaternion.Euler(0f, 90f, 0f);
            if (oldQ) Object.DestroyImmediate(oldQ);

            var q = new GameObject("QuizConsole");
            q.transform.SetPositionAndRotation(pos, rot);
            var p = HoloFrame(q.transform, "Screen", new Vector3(0f, 1.45f, 0f), new Vector2(1.5f, 0.86f), Cyan, "UNDOCK CHECKLIST", "DO_Holo_Quiz");

            var question = InfoPanelBuilder.Text(p, "Question", new Vector3(0f, 0.08f, -0.003f), new Vector2(1.36f, 0.42f), "", 0.5f, FontStyles.Bold, new Color(0.85f, 0.95f, 1f), TextAlignmentOptions.Center, 0f);
            var status = InfoPanelBuilder.Text(p, "Status", new Vector3(0f, -0.24f, -0.003f), new Vector2(1.36f, 0.12f), "", 0.36f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 0f);

            var btnMat = InfoPanelBuilder.Unlit("DO_HoloButton", new Color(0.05f, 0.22f, 0.32f, 1f), false, null);
            var accent = InfoPanelBuilder.Unlit("DO_Holo_Quiz", Cyan, false, null);
            var buttons = new List<XRSimpleInteractable>();
            var labels = new List<TextMeshPro>();
            for (int i = 0; i < 3; i++)
            {
                var (b, l) = Button(q.transform, "Answer_" + (i + 1), new Vector3((i - 1) * 0.5f, 0.88f, -0.05f), new Vector2(0.46f, 0.14f), "-", btnMat, accent);
                buttons.Add(b);
                labels.Add(l);
            }
            var quiz = q.AddComponent<QuizConsole>();
            quiz.answerButtons = buttons.ToArray();
            quiz.answerLabels = labels.ToArray();
            quiz.question = question;
            quiz.status = status;
        }

        // ------------------------------------------------------------------ stalker
        static readonly Vector3[] NodePositions =
        {
            new Vector3(-3.6f, 0f, 0f), new Vector3(-5.0f, 0f, 0f),                                   // airlock, its hatch
            new Vector3(-6.8f, 0f, 0f), new Vector3(-6.0f, 0f, -0.9f), new Vector3(-7.6f, 0f, 0.9f), // hub 1
            new Vector3(-8.7f, 0f, 0f), new Vector3(-10.4f, 0f, 0f), new Vector3(-12.9f, 0f, 0f),    // power
            new Vector3(-14.6f, 0f, 0f), new Vector3(-16.4f, 0f, 0f), new Vector3(-18.9f, 0f, 0f),   // life support
            new Vector3(-20.6f, 0f, 0f), new Vector3(-22.46f, 0f, 0f), new Vector3(-21.6f, 0f, -0.9f), new Vector3(-23.3f, 0f, 0.9f), // hub 2
            new Vector3(-22.46f, 0f, -1.9f), new Vector3(-22.46f, 0f, -3.6f), new Vector3(-22.46f, 0f, -5.6f), // crew
            new Vector3(-22.46f, 0f, 1.9f), new Vector3(-22.46f, 0f, 2.9f),                           // cupola neck
            new Vector3(-24.3f, 0f, 0f), new Vector3(-26.2f, 0f, 0f), new Vector3(-28.6f, 0f, 0f),   // robotics
            new Vector3(-6.82f, 0f, -1.9f), new Vector3(-6.82f, 0f, -3.8f), new Vector3(-6.82f, 0f, -5.7f), // medical bay
            new Vector3(-6.82f, 0f, 1.9f), new Vector3(-6.82f, 0f, 3.8f), new Vector3(-6.82f, 0f, 5.7f),    // comms
        };

        static void BuildStalker(Transform root)
        {
            var nodesRoot = new GameObject("StalkerNodes").transform;
            nodesRoot.SetParent(root, false);
            var nodes = new List<Transform>();
            for (int i = 0; i < NodePositions.Length; i++)
            {
                var n = new GameObject("Node_" + i).transform;
                n.SetParent(nodesRoot, false);
                Vector3 p = NodePositions[i];
                RaycastHit hit;
                if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out hit, 2f, 1, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                n.position = p;
                nodes.Add(n);
            }

            var s = new GameObject("Stalker");
            s.transform.SetParent(root, false);
            s.transform.position = new Vector3(-28.6f, 0f, 0f);
            var col = s.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.05f, 0f);
            col.height = 2.1f;
            col.radius = 0.3f;

            var body = Lit("DO_StalkerSkin", new Color(0.035f, 0.03f, 0.03f), 0.65f);
            var eye = InfoPanelBuilder.Unlit("DO_StalkerEye", new Color(0.9f, 0.95f, 0.85f), false, null);
            var poses = new List<GameObject>();
            Animator anim = null;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "DO_Stalker.fbx");
            if (DeadOrbitStalkerRig.Available)
            {
                // rigged, animated creature (Hyper3D): Idle / Creep / Lunge / Hit, driven by Stalker.cs
                DeadOrbitStalkerRig.EnsureImport();
                anim = DeadOrbitStalkerRig.Instantiate(s.transform, DeadOrbitStalkerRig.LitSkin(), eye, DeadOrbitStalkerRig.Controller());
            }
            else if (model)
            {
                // the FBX holds Pose_0..Pose_n as separate meshes, all at the origin
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, s.transform);
                inst.name = "Model";
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr.name.StartsWith("Pose")) poses.Add(mr.gameObject);
                    var mats = mr.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = mats[i] && mats[i].name.Contains("Eye") ? eye : body;
                    mr.sharedMaterials = mats;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            else
            {
                for (int k = 0; k < 3; k++) poses.Add(PlaceholderPose(s.transform, k, body, eye));
            }
            var st = s.AddComponent<Stalker>();
            st.nodes = nodes.ToArray();
            st.poses = poses.ToArray();
            st.animator = anim;   // null: falls back to the pose swap
        }

        static GameObject PlaceholderPose(Transform parent, int k, Material body, Material eye)
        {
            var g = new GameObject("Pose_" + k);
            g.transform.SetParent(parent, false);
            float lean = new[] { 8f, 22f, -6f }[k], arm = new[] { 10f, 35f, -25f }[k], tilt = new[] { 25f, -30f, 60f }[k];
            Part(g.transform, PrimitiveType.Capsule, new Vector3(-0.1f, 0.5f, 0f), new Vector3(0.1f, 0.5f, 0.1f), Vector3.zero, body);
            Part(g.transform, PrimitiveType.Capsule, new Vector3(0.1f, 0.5f, 0f), new Vector3(0.1f, 0.5f, 0.1f), Vector3.zero, body);
            var torso = Part(g.transform, PrimitiveType.Capsule, new Vector3(0f, 1.35f, 0.05f), new Vector3(0.28f, 0.45f, 0.18f), new Vector3(lean, 0f, 0f), body);
            Part(g.transform, PrimitiveType.Capsule, new Vector3(-0.26f, 1.2f, 0.12f), new Vector3(0.07f, 0.6f, 0.07f), new Vector3(arm, 0f, -8f), body);
            Part(g.transform, PrimitiveType.Capsule, new Vector3(0.26f, 1.25f, 0.1f), new Vector3(0.07f, 0.6f, 0.07f), new Vector3(-arm * 0.6f, 0f, 8f), body);
            var head = Part(g.transform, PrimitiveType.Sphere, new Vector3(0f, 1.92f, 0.16f), new Vector3(0.2f, 0.26f, 0.22f), new Vector3(0f, 0f, tilt), body);
            foreach (var sx in new[] { -0.045f, 0.045f })
                Part(head.transform, PrimitiveType.Sphere, new Vector3(sx / 0.2f, 0.05f, 0.42f), new Vector3(0.12f, 0.09f, 0.09f), Vector3.zero, eye);
            return g;
        }

        // ------------------------------------------------------------------ locker + rivet gun
        static void BuildLocker(Transform root)
        {
            // on the right wall of the airlock, front face towards -Z (the corridor)
            var lk = new GameObject("WeaponLocker");
            lk.transform.SetParent(root, false);
            lk.transform.position = new Vector3(-2.45f, 0f, 1.2f);
            lk.transform.rotation = Quaternion.identity;
            var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_AccentRed.mat");
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Dark.mat");
            var rack = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Metal.mat");
            var amberMat = InfoPanelBuilder.Unlit("DO_Holo_Locker", Amber, false, null);

            // cabinet: back, sides, top, bottom (open front), 0.56 wide, 1.0 tall, 0.2 deep
            const float w = 0.56f, h = 1.0f, d = 0.2f, y0 = 0.8f;
            Box(lk.transform, "Back", new Vector3(0f, y0 + h / 2, d / 2 - 0.01f), new Vector3(w, h, 0.02f), dark, true);
            Box(lk.transform, "SideL", new Vector3(-w / 2, y0 + h / 2, 0f), new Vector3(0.02f, h, d), metal, true);
            Box(lk.transform, "SideR", new Vector3(w / 2, y0 + h / 2, 0f), new Vector3(0.02f, h, d), metal, true);
            Box(lk.transform, "Top", new Vector3(0f, y0 + h, 0f), new Vector3(w, 0.02f, d), metal, true);
            Box(lk.transform, "Bottom", new Vector3(0f, y0, 0f), new Vector3(w, 0.02f, d), metal, true);
            Box(lk.transform, "Shelf", new Vector3(0f, y0 + 0.42f, 0.02f), new Vector3(w - 0.04f, 0.015f, d - 0.04f), rack, false);

            // door hinged on the left edge
            var hinge = new GameObject("DoorHinge").transform;
            hinge.SetParent(lk.transform, false);
            hinge.localPosition = new Vector3(-w / 2, y0 + h / 2, -d / 2 - 0.01f);
            var door = Box(hinge, "Door", new Vector3(w / 2, 0f, 0f), new Vector3(w, h, 0.02f), metal, true);
            Box(hinge, "Window", new Vector3(w / 2, 0.12f, -0.012f), new Vector3(w * 0.6f, 0.3f, 0.005f), dark, false);
            Box(hinge, "StripeA", new Vector3(w / 2, -0.38f, -0.012f), new Vector3(w * 0.9f, 0.04f, 0.005f), amberMat, false);
            var clue = InfoPanelBuilder.Text(hinge, "Clue", new Vector3(w / 2, -0.17f, -0.016f), new Vector2(w * 0.9f, 0.3f),
                "<b>WEAPON LOCKER</b>\n<size=75%>RIVET GUN INSIDE</size>\n\n<size=70%>The code is written on the wall\nin LIFE SUPPORT</size>",
                0.26f, FontStyles.Normal, new Color(1f, 0.85f, 0.6f), TextAlignmentOptions.Center, 0f);
            clue.rectTransform.sizeDelta = new Vector2(w * 0.9f, 0.32f);

            // keypad on the wall to the right of the cabinet
            var pad = new GameObject("Keypad").transform;
            pad.SetParent(lk.transform, false);
            pad.localPosition = new Vector3(w / 2 + 0.2f, 1.25f, -0.06f);
            Box(pad, "Plate", new Vector3(0f, 0f, 0.03f), new Vector3(0.26f, 0.42f, 0.03f), dark, false);
            var screen = InfoPanelBuilder.Text(pad, "Display", new Vector3(0f, 0.15f, -0.004f), new Vector2(0.22f, 0.07f), "_ _ _", 0.5f, FontStyles.Bold, new Color(0.4f, 1f, 0.6f), TextAlignmentOptions.Center, 0f);
            var keyMat = InfoPanelBuilder.Unlit("DO_KeypadKey", new Color(0.12f, 0.14f, 0.16f), false, null);
            string[] layout = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            var locker = lk.AddComponent<WeaponLocker>();
            for (int i = 0; i < layout.Length; i++)
            {
                int r = i / 3, c = i % 3;
                var (b, l) = Button(pad, "Key_" + layout[i], new Vector3((c - 1) * 0.075f, 0.07f - r * 0.07f, -0.01f), new Vector2(0.065f, 0.06f), layout[i], keyMat, amberMat, 0.4f);
                if (layout[i] == "C") locker.clearKey = b;
                else if (layout[i] == "OK") locker.enterKey = b;
                else locker.digitKeys[int.Parse(layout[i])] = b;
            }
            locker.display = screen;
            locker.door = hinge;
            locker.openAngle = 105f;   // swings out into the corridor

            // the rivet gun on the shelf, pointing along the cabinet
            var gun = BuildGun(lk.transform);
            gun.transform.localPosition = new Vector3(0f, y0 + 0.64f, -0.01f);
            gun.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            locker.gun = gun;
        }

        static RivetGun BuildGun(Transform parent)
        {
            var g = new GameObject("RivetGun");
            g.transform.SetParent(parent, false);
            var body = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Rail.mat");
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Dark.mat");
            var glow = InfoPanelBuilder.Unlit("DO_GunLamp", new Color(1f, 0.55f, 0.1f), false, null);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "DO_RivetGun.fbx");
            Renderer lamp = null;
            if (model)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, g.transform);
                inst.name = "Model";
                Remap(inst, body, ("Glow", glow), ("GunDark", dark), ("GunBody", body));
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr.name.Contains("Lamp")) lamp = mr;
            }
            else
            {
                Box(g.transform, "Body", new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.1f, 0.24f), body, false);
                Part(g.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0.17f), new Vector3(0.035f, 0.06f, 0.035f), new Vector3(90f, 0f, 0f), dark);
                Box(g.transform, "Grip", new Vector3(0f, -0.1f, -0.06f), new Vector3(0.045f, 0.14f, 0.06f), dark, false).transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
                Box(g.transform, "Tank", new Vector3(0f, 0.075f, -0.04f), new Vector3(0.05f, 0.05f, 0.13f), dark, false);
                lamp = Box(g.transform, "Lamp", new Vector3(0f, 0.052f, 0.06f), new Vector3(0.03f, 0.012f, 0.05f), glow, false).GetComponent<Renderer>();
            }
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(g.transform, false);
            muzzle.localPosition = new Vector3(0f, 0.015f, 0.235f);
            var attach = new GameObject("Attach").transform;
            attach.SetParent(g.transform, false);
            attach.localPosition = new Vector3(0f, -0.09f, -0.06f);
            attach.localRotation = Quaternion.Euler(-15f, 0f, 0f);

            var bc = g.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, -0.02f, 0.02f);
            bc.size = new Vector3(0.08f, 0.24f, 0.32f);
            var rb = g.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            var grab = g.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            grab.attachTransform = attach;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;

            var tr = new GameObject("Tracer").AddComponent<LineRenderer>();
            tr.transform.SetParent(g.transform, false);
            tr.useWorldSpace = true;
            tr.positionCount = 2;
            tr.startWidth = 0.012f;
            tr.endWidth = 0.004f;
            tr.sharedMaterial = InfoPanelBuilder.Unlit("DO_RivetTracer", new Color(1f, 0.7f, 0.3f, 0.9f), true, null, true);
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.enabled = false;

            var gun = g.AddComponent<RivetGun>();
            gun.muzzle = muzzle;
            gun.tracer = tr;
            gun.chargeLamp = lamp;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return gun;
        }

        // ------------------------------------------------------------------ pause menu
        static void BuildMenu(Transform root)
        {
            var host = new GameObject("PauseMenu");
            host.transform.SetParent(root, false);
            var panelRoot = new GameObject("Panel");
            panelRoot.transform.SetParent(host.transform, false);
            var p = HoloFrame(panelRoot.transform, "Frame", Vector3.zero, new Vector2(0.62f, 0.5f), Cyan, "PAUSED", "DO_Holo_Menu");
            var obj = InfoPanelBuilder.Text(p, "Objective", new Vector3(0f, 0.12f, -0.003f), new Vector2(0.56f, 0.1f), "", 0.2f, FontStyles.Normal, new Color(0.85f, 0.95f, 1f), TextAlignmentOptions.Center, 0f);
            var btnMat = InfoPanelBuilder.Unlit("DO_HoloButton", new Color(0.05f, 0.22f, 0.32f, 1f), false, null);
            var accent = InfoPanelBuilder.Unlit("DO_Holo_Menu", Cyan, false, null);
            var (resume, _) = Button(panelRoot.transform, "Resume", new Vector3(0f, 0.01f, -0.03f), new Vector2(0.4f, 0.08f), "RESUME", btnMat, accent, 0.3f);
            var (cp, _) = Button(panelRoot.transform, "Checkpoint", new Vector3(0f, -0.09f, -0.03f), new Vector2(0.4f, 0.08f), "BACK TO CHECKPOINT", btnMat, accent, 0.3f);
            var (rs, _) = Button(panelRoot.transform, "Restart", new Vector3(0f, -0.19f, -0.03f), new Vector2(0.4f, 0.08f), "RESTART GAME", btnMat, accent, 0.3f);
            var pm = host.AddComponent<PauseMenu>();
            pm.panel = panelRoot;
            pm.resumeButton = resume;
            pm.checkpointButton = cp;
            pm.restartButton = rs;
            pm.objectiveText = obj;
        }

        // ------------------------------------------------------------------ ending
        static void BuildEnding(Transform root)
        {
            var e = new GameObject("Ending");
            e.transform.SetParent(root, false);
            var seq = e.AddComponent<EndingSequence>();

            // hatch door that seals the capsule (hidden above the doorway until the end)
            var doorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Door.mat");
            var door = Box(e.transform, "CapsuleDoor", new Vector3(0.12f, 1.15f + 2.3f, 0f), new Vector3(0.06f, 2.3f, 1.45f), doorMat, true);
            seq.capsuleDoor = door.transform;
            seq.dockedCapsule = GameObject.Find("Mod_Capsule");
            seq.doorDrop = 2.3f;

            // cockpit set (moved around by the sequence); built in its own local space, window towards +Z
            var cockpit = new GameObject("Cockpit").transform;
            cockpit.SetParent(e.transform, false);
            var seat = new GameObject("SeatAnchor").transform;
            seat.SetParent(cockpit, false);
            seat.localPosition = new Vector3(0f, 0f, -0.3f);
            BuildCockpitVisuals(cockpit, seq);

            // poses: looking back at the station from beyond the capsule end, then high above the Earth
            var depart = new GameObject("DepartPose").transform;
            depart.SetParent(e.transform, false);
            depart.position = new Vector3(9f, 2.5f, 7f);
            depart.rotation = Quaternion.LookRotation(new Vector3(-12f, 0.5f, 0f) - depart.position);
            depart.rotation = Quaternion.Euler(0f, depart.eulerAngles.y, 0f);   // keep the cockpit level
            var reentry = new GameObject("ReentryPose").transform;
            reentry.SetParent(e.transform, false);
            var earth = GameObject.Find("Earth");
            Vector3 c = earth ? earth.transform.position : new Vector3(-22f, -168.6f, 423.9f);
            float radius = earth ? earth.transform.lossyScale.x * 0.5f : 220f;
            // over the sunlit mid-latitudes on the station's side (the top of the sphere is the polar ice cap)
            Vector3 dir = new Vector3(0f, 0.55f, -1f).normalized;
            reentry.position = c + dir * (radius + 32f);
            Vector3 heading = Vector3.ProjectOnPlane(Vector3.up, dir).normalized;
            // nose down: at this height the horizon is ~29 degrees below level, this puts it in the window
            reentry.rotation = Quaternion.LookRotation(heading, dir) * Quaternion.Euler(32f, 0f, 0f);
            seq.cockpit = cockpit;
            seq.seatAnchor = seat;
            seq.departPose = depart;
            seq.reentryPose = reentry;
            var orbit = new GameObject("OrbitPose").transform;
            orbit.SetParent(e.transform, false);
            orbit.position = c + dir * (radius + 85f);
            orbit.rotation = Quaternion.LookRotation(heading, dir) * Quaternion.Euler(42f, 0f, 0f);
            seq.orbitPose = orbit;
            seq.orbitVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/DeadOrbit/Audio/Voice/DO_Voice_orbit.wav");
            seq.splashVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/DeadOrbit/Audio/Voice/DO_Voice_splash.wav");

            // end card in a dark void, far outside the star sphere
            var card = new GameObject("EndCard");
            card.transform.SetParent(e.transform, false);
            card.transform.position = new Vector3(0f, 0f, -1500f);
            // a black room around it so the star sphere far away does not show
            var voidSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            voidSphere.name = "Void";
            Object.DestroyImmediate(voidSphere.GetComponent<Collider>());
            voidSphere.transform.SetParent(card.transform, false);
            voidSphere.transform.localScale = Vector3.one * 40f;
            var voidMat = InfoPanelBuilder.Unlit("DO_Void", new Color(0.005f, 0.006f, 0.01f), false, null);
            voidMat.SetFloat("_Cull", 1f);   // draw the inside
            voidSphere.GetComponent<Renderer>().sharedMaterial = voidMat;
            voidSphere.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var anchor = new GameObject("EndCardAnchor").transform;
            anchor.SetParent(card.transform, false);
            anchor.localPosition = Vector3.zero;
            var txt = new GameObject("Texts").transform;
            txt.SetParent(card.transform, false);
            txt.localPosition = new Vector3(0f, 1.6f, 3f);
            InfoPanelBuilder.Text(txt, "Title", new Vector3(0f, 0.55f, 0f), new Vector2(4f, 0.6f), "WELCOME HOME", 3.2f, FontStyles.Bold, new Color(0.9f, 0.95f, 1f), TextAlignmentOptions.Center, 18f);
            InfoPanelBuilder.Text(txt, "Sub", new Vector3(0f, 0.1f, 0f), new Vector2(4f, 0.3f), "The capsule landed safely. The station is empty again.", 0.9f, FontStyles.Italic, new Color(0.7f, 0.8f, 0.9f), TextAlignmentOptions.Center, 0f);
            InfoPanelBuilder.Text(txt, "Credits", new Vector3(0f, -0.5f, 0f), new Vector2(4f, 0.8f), "DEAD ORBIT\n<size=70%>A VR class project\nModels: Blender and Hyper3D  |  Textures: Poly Haven (CC0), NASA (public domain)  |  Sounds: synthesised in code</size>", 0.7f, FontStyles.Normal, new Color(0.6f, 0.7f, 0.8f), TextAlignmentOptions.Center, 2f);
            var twist = InfoPanelBuilder.Text(txt, "Twist", new Vector3(0f, -1.25f, 0f), new Vector2(4f, 0.4f), "The knocking came from inside.", 1.3f, FontStyles.Bold, new Color(1f, 0.25f, 0.18f), TextAlignmentOptions.Center, 4f);
            var btnMat = InfoPanelBuilder.Unlit("DO_HoloButton", new Color(0.05f, 0.22f, 0.32f, 1f), false, null);
            var accent = InfoPanelBuilder.Unlit("DO_Holo_Menu", Cyan, false, null);
            var again = new GameObject("PlayAgainRoot").transform;
            again.SetParent(card.transform, false);
            again.localPosition = new Vector3(0f, 1.05f, 0.6f);
            var (pa, _) = Button(again, "PlayAgain", Vector3.zero, new Vector2(0.4f, 0.1f), "PLAY AGAIN", btnMat, accent, 0.36f);
            seq.endCardAnchor = anchor;
            seq.endCard = card;
            seq.twistText = twist;
            seq.playAgain = pa.gameObject;
        }

        static void BuildCockpitVisuals(Transform cockpit, EndingSequence seq)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "DO_Cockpit.fbx");
            var panel = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Panel.mat");
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Dark.mat");
            var stripMat = InfoPanelBuilder.Unlit("DO_CabinStrip", new Color(0.55f, 0.75f, 1f), false, null);
            var strips = new List<Renderer>();
            if (model)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, cockpit);
                inst.name = "Model";
                Remap(inst, panel, ("Strip", stripMat), ("CockpitScreen", Mat("DO_Screen")),
                    ("Glass", InfoPanelBuilder.Unlit("DO_CockpitGlass", new Color(0.6f, 0.8f, 1f, 0.06f), true, null)));
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    if (System.Array.Exists(mr.sharedMaterials, m => m == stripMat)) strips.Add(mr);
            }
            else
            {
                // placeholder: floor, side walls, ceiling, a frame around a big front window
                Box(cockpit, "Floor", new Vector3(0f, -0.05f, 0f), new Vector3(2.2f, 0.1f, 2.4f), dark, false);
                Box(cockpit, "WallL", new Vector3(-1.1f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 2.4f), panel, false);
                Box(cockpit, "WallR", new Vector3(1.1f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 2.4f), panel, false);
                Box(cockpit, "Ceiling", new Vector3(0f, 2.2f, 0f), new Vector3(2.2f, 0.1f, 2.4f), panel, false);
                Box(cockpit, "Back", new Vector3(0f, 1.1f, -1.2f), new Vector3(2.2f, 2.2f, 0.1f), panel, false);
                Box(cockpit, "FrameBottom", new Vector3(0f, 0.45f, 1.2f), new Vector3(2.2f, 0.9f, 0.1f), panel, false);
                Box(cockpit, "FrameTop", new Vector3(0f, 2.05f, 1.2f), new Vector3(2.2f, 0.3f, 0.1f), panel, false);
                Box(cockpit, "Console", new Vector3(0f, 0.85f, 0.9f), new Vector3(1.4f, 0.12f, 0.45f), dark, false).transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
                strips.Add(Box(cockpit, "StripL", new Vector3(-1.04f, 2.1f, 0f), new Vector3(0.02f, 0.03f, 2.2f), stripMat, false).GetComponent<Renderer>());
                strips.Add(Box(cockpit, "StripR", new Vector3(1.04f, 2.1f, 0f), new Vector3(0.02f, 0.03f, 2.2f), stripMat, false).GetComponent<Renderer>());
            }
            // detailed instrument console under the viewport and two pilot seats beside the player
            var con = DeadOrbitPart2.Model(cockpit, "CockpitConsole", Vector3.zero, 180f, 0.86f, false, false, true);
            con.localPosition = new Vector3(0f, 0f, 0.95f);
            var cs = con.GetComponentsInChildren<Renderer>();
            if (cs.Length > 0)
            {
                Bounds cb = cs[0].bounds; foreach (var r in cs) cb.Encapsulate(r.bounds);
                if (cb.size.x > 1.75f) con.localScale *= 1.75f / cb.size.x;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var seatModel = DeadOrbitPart2.Model(cockpit, "PilotSeat", Vector3.zero, 0f, 1.15f, false, false);
                seatModel.localPosition = new Vector3(side * 0.66f, 0f, -0.55f);
            }
            // plasma glow just outside the window
            var plasma = InfoPanelBuilder.Quad(cockpit, "Plasma", new Vector3(0f, 1.42f, 1.33f), new Vector2(1.9f, 1.1f),
                InfoPanelBuilder.Unlit("DO_Plasma", new Color(1f, 0.45f, 0.15f, 0f), true, null, true));
            plasma.GetComponent<Renderer>().enabled = false;
            var ct = InfoPanelBuilder.Text(cockpit, "ConsoleText", new Vector3(0f, 0.98f, 0.82f), new Vector2(0.9f, 0.25f), "", 0.45f, FontStyles.Bold, new Color(0.4f, 1f, 0.7f), TextAlignmentOptions.Center, 2f);
            ct.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);   // lying on the sloped console, readable from the seat
            seq.plasma = plasma.GetComponent<Renderer>();
            seq.cabinLights = strips.ToArray();
            seq.consoleText = ct;
            foreach (var r in cockpit.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        }

        // ------------------------------------------------------------------ real Earth + stars
        /// <summary>NASA Blue Marble Earth (lit shader, clouds, atmosphere halo) and the NASA deep star map.</summary>
        static void SpaceUpgrade()
        {
            const string tex = "Assets/DeadOrbit/Textures/";
            Texture2D T(string file, int max, bool clampV)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(tex + file);
                if (!imp) return null;
                bool dirty = imp.maxTextureSize != max || !imp.mipmapEnabled;
                imp.maxTextureSize = max;
                imp.mipmapEnabled = true;
                imp.wrapModeU = TextureWrapMode.Repeat;
                imp.wrapModeV = clampV ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.anisoLevel = 4;
                var android = imp.GetPlatformTextureSettings("Android");
                if (!android.overridden || android.maxTextureSize != max)
                {
                    android.overridden = true;
                    android.maxTextureSize = max;
                    android.format = TextureImporterFormat.ASTC_6x6;
                    imp.SetPlatformTextureSettings(android);
                    dirty = true;
                }
                if (dirty) imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(tex + file);
            }
            var day = T("DO_EarthDay.jpg", 4096, true);
            var clouds = T("DO_EarthClouds.png", 2048, true);
            var stars = T("DO_StarMap.png", 4096, true);
            Vector4 sun = new Vector4(-0.85f, 0.35f, -0.4f, 0f);

            var earthMat = Mat("DO_EarthMat");
            var earthShader = Shader.Find("DeadOrbit/Earth");
            if (earthMat && earthShader && day)
            {
                earthMat.shader = earthShader;
                earthMat.renderQueue = -1;
                earthMat.SetTexture("_MainTex", day);
                earthMat.SetTexture("_Clouds", clouds);
                earthMat.SetVector("_SunDir", sun);
                EditorUtility.SetDirty(earthMat);
            }
            var starMat = Mat("DO_StarsMat");
            if (starMat && stars)
            {
                starMat.mainTexture = stars;
                starMat.color = new Color(0.75f, 0.75f, 0.8f, 1f);
                EditorUtility.SetDirty(starMat);
            }

            var sc = Object.FindFirstObjectByType<ShutterControl>(FindObjectsInactive.Include);
            var earth = sc ? sc.earth : null;
            if (!earth) return;
            var old = earth.transform.Find("Atmosphere");
            if (old) Object.DestroyImmediate(old.gameObject);
            var atmoShader = Shader.Find("DeadOrbit/Atmosphere");
            if (!atmoShader) return;
            string ap = "Assets/DeadOrbit/Materials/DO_AtmosphereMat.mat";
            var atmo = AssetDatabase.LoadAssetAtPath<Material>(ap);
            if (!atmo) { atmo = new Material(atmoShader); AssetDatabase.CreateAsset(atmo, ap); }
            atmo.shader = atmoShader;
            atmo.SetVector("_SunDir", sun);
            atmo.SetFloat("_Shell", 1.025f);
            EditorUtility.SetDirty(atmo);
            var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(shell.GetComponent<Collider>());
            shell.name = "Atmosphere";
            shell.transform.SetParent(earth.transform, false);
            shell.transform.localScale = Vector3.one * 1.025f;
            var r = shell.GetComponent<Renderer>();
            r.sharedMaterial = atmo;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ detailed props (Blender models)
        /// <summary>Swap the primitive look of the power cells and the CO2 filter for the Blender models.
        /// The root keeps its collider, rigidbody, grab and scale; only a "Visual" child is added.</summary>
        static void DressProps()
        {
            var cell = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "DO_PowerCell.fbx");
            var filt = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "DO_Filter.fbx");
            foreach (var n in new[] { "PowerCell_A", "PowerCell_B", "PowerCell_C" })
                Dress(GameObject.Find(n), cell, Mat("DO_CellBody"),
                    ("CellGlow", Mat("DO_PropAmber")), ("CellDark", Mat("DO_Dark")), ("CellMetal", Mat("DO_Metal")));
            Dress(GameObject.Find("FilterCartridge"), filt, Mat("DO_Metal"),
                ("FilterMedia", Mat("DO_Filter")), ("FilterDark", Mat("DO_Dark")), ("FilterStripe", Mat("DO_Rail")), ("FilterBody", Mat("DO_Metal")));
        }

        static void Dress(GameObject target, GameObject model, Material fallback, params (string key, Material mat)[] map)
        {
            if (!target || !model) return;
            var old = target.transform.Find("Visual");
            if (old) Object.DestroyImmediate(old.gameObject);
            var mr = target.GetComponent<MeshRenderer>();
            if (mr) mr.enabled = false;
            var band = target.transform.Find("Band");
            if (band) band.gameObject.SetActive(false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, target.transform);
            inst.name = "Visual";
            Vector3 s = target.transform.lossyScale;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            Remap(inst, fallback, map);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/" + name + ".mat");

        /// <summary>Replace the FBX's imported materials: a key contained in the name wins, then a project material
        /// with the same name, then the fallback.</summary>
        static void Remap(GameObject inst, Material fallback, params (string key, Material mat)[] map)
        {
            foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] ? mats[i].name : "";
                    Material pick = null;
                    foreach (var (key, m) in map) if (m && n.Contains(key)) { pick = m; break; }
                    if (!pick && n.Length > 0) pick = Mat(n);
                    mats[i] = pick ? pick : fallback;
                }
                mr.sharedMaterials = mats;
            }
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Holographic panel (glass, scanlines, frame, header tag) like the info panels. Returns the panel transform.</summary>
        static Transform HoloFrame(Transform parent, string name, Vector3 lp, Vector2 size, Color color, string tag, string accentName)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = lp;
            var glass = InfoPanelBuilder.Unlit("DO_HoloGlass", new Color(0.01f, 0.02f, 0.035f, 0.9f), true, null);
            var scan = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_HoloScan.mat");
            glass.renderQueue = 2980;
            var accent = InfoPanelBuilder.Unlit(accentName, new Color(color.r, color.g, color.b, 1f), false, null);
            InfoPanelBuilder.Quad(g, "Glass", new Vector3(0f, 0f, 0.01f), size, glass);
            if (scan) InfoPanelBuilder.Quad(g, "Scanlines", new Vector3(0f, 0f, 0.005f), size, scan);
            float hx = size.x / 2, hy = size.y / 2;
            InfoPanelBuilder.Bar(g, "Top", new Vector3(0f, hy, 0f), new Vector2(size.x, 0.006f), accent);
            InfoPanelBuilder.Bar(g, "Bottom", new Vector3(0f, -hy, 0f), new Vector2(size.x, 0.006f), accent);
            InfoPanelBuilder.Bar(g, "Left", new Vector3(-hx, 0f, 0f), new Vector2(0.006f, size.y), accent);
            InfoPanelBuilder.Bar(g, "Right", new Vector3(hx, 0f, 0f), new Vector2(0.006f, size.y), accent);
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sy in new[] { -1f, 1f })
                {
                    InfoPanelBuilder.Bar(g, "CornerH", new Vector3(sx * (hx - 0.05f), sy * hy, -0.001f), new Vector2(0.1f, 0.018f), accent);
                    InfoPanelBuilder.Bar(g, "CornerV", new Vector3(sx * hx, sy * (hy - 0.05f), -0.001f), new Vector2(0.018f, 0.1f), accent);
                }
            float tagW = Mathf.Min(size.x * 0.5f, 0.12f + tag.Length * 0.022f);
            InfoPanelBuilder.Bar(g, "HeaderBand", new Vector3(0f, hy - 0.055f, -0.001f), new Vector2(tagW, 0.05f), accent);
            InfoPanelBuilder.Text(g, "Tag", new Vector3(0f, hy - 0.055f, -0.003f), new Vector2(tagW, 0.05f), tag, 0.24f, FontStyles.Bold, new Color(0.02f, 0.03f, 0.05f), TextAlignmentOptions.Center, 4f);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            return g;
        }

        /// <summary>A pressable 3D button: an unscaled root with a box collider, a face quad, an outline and an unscaled label.</summary>
        static (XRSimpleInteractable, TextMeshPro) Button(Transform parent, string name, Vector3 lp, Vector2 size, string label, Material face, Material accent, float fontSize = 0.42f)
        {
            var b = new GameObject(name);
            b.transform.SetParent(parent, false);
            b.transform.localPosition = lp;
            var col = b.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 0.05f);
            col.center = new Vector3(0f, 0f, 0.01f);
            var si = b.AddComponent<XRSimpleInteractable>();
            InfoPanelBuilder.Quad(b.transform, "Face", new Vector3(0f, 0f, 0.002f), size, face);
            InfoPanelBuilder.Bar(b.transform, "EdgeTop", new Vector3(0f, size.y / 2, 0f), new Vector2(size.x, 0.004f), accent);
            InfoPanelBuilder.Bar(b.transform, "EdgeBottom", new Vector3(0f, -size.y / 2, 0f), new Vector2(size.x, 0.004f), accent);
            var t = InfoPanelBuilder.Text(b.transform, "Label", new Vector3(0f, 0f, -0.004f), size, label, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, 1f);
            foreach (var r in b.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            return (si, t);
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

        static GameObject Box(Transform parent, string name, Vector3 lp, Vector3 size, Material m, bool collider)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localScale = size;
            if (m) g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static GameObject Part(Transform parent, PrimitiveType type, Vector3 lp, Vector3 scale, Vector3 euler, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }
    }
}
