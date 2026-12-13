using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit.EditorTools
{
    /// <summary>Dead Orbit / Setup Hatches And Scrubber: two sliding hatches, the CO2 scrubber console and its filter cartridge.</summary>
    public static class DeadOrbitSetup2
    {
        const string MatDir = "Assets/DeadOrbit/Materials/";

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
            }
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

        static TextMeshPro Label(Transform parent, Vector3 lp, string text, float size, Vector2 box)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = box;
            return t;
        }

        static void Remove(string name)
        {
            GameObject g;
            while ((g = GameObject.Find(name)) != null) Object.DestroyImmediate(g);
        }

        static void MakeHatch(string name, float x, bool needsPower, Material door, Material handle, Material strip)
        {
            Remove(name);
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, -90f, 0f));

            var grp = new GameObject("DoorGroup");
            grp.transform.SetParent(root.transform, false);
            var body = Prim(PrimitiveType.Cube, "Door", grp.transform, new Vector3(0f, 1.07f, 0f), new Vector3(1.04f, 2.14f, 0.1f), door, true);
            // lights and handle on both faces (children of the unit-scale group so nothing is sheared)
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cube, "Strip" + s, grp.transform, new Vector3(0f, 0.45f, s * 0.055f), new Vector3(0.8f, 0.04f, 0.01f), strip, false);
                var h = Prim(PrimitiveType.Cylinder, "Handle" + s, grp.transform, new Vector3(0f, 1.1f, s * 0.14f), new Vector3(0.05f, 0.22f, 0.05f), handle, true);
                h.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            var d = grp;

            var si = root.AddComponent<XRSimpleInteractable>();
            var hatch = root.AddComponent<HatchDoor>();
            hatch.door = d.transform;
            hatch.blocker = body.GetComponent<Collider>();
            hatch.requiresPower = needsPower;
            hatch.checkpointPos = new Vector3(x - 0.9f, 0f, 0f);
            hatch.checkpointYaw = 270f;
            // label on the side the player approaches from (+x), readable: text faces local -Z, which is world +x
            hatch.label = Label(root.transform, new Vector3(0f, 1.75f, -0.08f), "", 0.9f, new Vector2(1f, 0.4f));
        }

        [MenuItem("Dead Orbit/Setup Hatches And Scrubber")]
        public static void Setup()
        {
            var door = Mat("DO_Door", new Color(0.30f, 0.32f, 0.35f), 0.45f, 0.4f, 0f);
            var handle = Mat("DO_DoorHandle", new Color(0.85f, 0.65f, 0.15f), 0.6f, 0.2f, 0f);
            var strip = Mat("DO_DoorStrip", new Color(1f, 0.15f, 0.08f), 0.4f, 0f, 1.5f);

            MakeHatch("Hatch_Airlock", -5.0f, false, door, handle, strip);
            MakeHatch("Hatch_Robotics", -24.28f, true, door, handle, strip);

            // scrubber console in the Life Support module
            Remove("ScrubberConsole");
            Remove("FilterCartridge");
            var consoleMat = Mat("DO_Console", new Color(0.10f, 0.11f, 0.13f), 0.5f, 0.3f, 0f);
            var con = new GameObject("ScrubberConsole");
            con.transform.position = new Vector3(-17.64f, 0f, 0.85f);
            Prim(PrimitiveType.Cube, "Base", con.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 0.6f), consoleMat, true);
            Prim(PrimitiveType.Cube, "Strip", con.transform, new Vector3(0f, 0.92f, -0.27f), new Vector3(1.1f, 0.02f, 0.04f), strip, false);
            var sk = new GameObject("FilterSocket");
            sk.transform.SetParent(con.transform, false);
            sk.transform.localPosition = new Vector3(0f, 1.02f, 0f);
            var sc = sk.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.18f;
            var sock = sk.AddComponent<XRSocketInteractor>();
            sock.showInteractableHoverMeshes = false;
            var label = Label(con.transform, new Vector3(0f, 1.55f, 0f), "", 1.0f, new Vector2(1.6f, 0.6f));
            var sp = con.AddComponent<ScrubberPuzzle>();
            sp.socket = sock;
            sp.label = label;

            // the filter cartridge in the Crew quarters
            var cart = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cart.name = "FilterCartridge";
            cart.transform.position = new Vector3(-22.46f, 1.15f, -4.8f);
            cart.transform.localScale = new Vector3(0.12f, 0.14f, 0.12f);
            cart.GetComponent<Renderer>().sharedMaterial = Mat("DO_Filter", new Color(0.2f, 0.7f, 0.9f), 0.5f, 0.1f, 0.8f);
            var rb = cart.AddComponent<Rigidbody>();
            rb.mass = 0.6f;
            cart.AddComponent<XRGrabInteractable>();
            cart.AddComponent<FilterCartridge>();
            cart.AddComponent<FloatingProp>();

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(con.scene);
            Debug.Log("[DeadOrbit] Hatches, scrubber console and filter cartridge set up.");
        }
    }
}
