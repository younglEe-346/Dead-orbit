using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Builds the 7 holographic info panels (one per station). Run: Dead Orbit / Build Info Panels.
    /// Each panel floats above a small projector: dark glass, a glowing frame and scanlines in the
    /// station's colour, a big headline number, a title and a short text. HoloPanel animates it.
    /// </summary>
    public static class InfoPanelBuilder
    {
        struct P
        {
            public string id, tag, title, stat, statLabel, body;
            public Color color;
            public Vector3 pos;
            public float yaw;
        }

        static readonly P[] Panels =
        {
            // first thing seen through the capsule hatch, angled towards the player, off the walking line
            new P { id = "HowTo", pos = new Vector3(-1.1f, 1.5f, 0.85f), yaw = -45f, color = new Color(0.9f, 0.95f, 1f),
                tag = "CREW BRIEFING", title = "HOW TO PLAY", stat = "CO2 0.3 %", statLabel = "AT 4 % YOU BLACK OUT",
                body = "<b>LEFT STICK</b>  walk          <b>RIGHT STICK</b>  turn\n<b>GRIP</b>  grab               <b>TRIGGER</b>  flashlight\nTake the flashlight, find 3 power cells.\nLost? Hold both sticks pressed in." },
            new P { id = "Airlock", pos = new Vector3(-4.2f, 1.5f, -0.75f), yaw = -90f, color = new Color(1f, 0.62f, 0.15f),
                tag = "STATION LOG 01", title = "AIRLOCK", stat = "1 atm", statLabel = "PRESSURE INSIDE",
                body = "A docking ring seals the spacecraft to the station. The hatch only opens once the pressure on both sides is equal, or the air would rush out." },
            new P { id = "Hub", pos = new Vector3(-7.85f, 1.5f, -1.05f), yaw = -135f, color = new Color(0.25f, 0.8f, 1f),
                tag = "STATION LOG 02", title = "THE STATION", stat = "400 km", statLabel = "ABOVE THE EARTH",
                body = "Orbiting at 28,000 km/h, one lap takes about 90 minutes: 16 sunrises a day. Built by NASA, Roscosmos, ESA, JAXA and CSA." },
            new P { id = "Power", pos = new Vector3(-10.2f, 1.5f, -0.75f), yaw = -90f, color = new Color(1f, 0.85f, 0.2f),
                tag = "STATION LOG 03", title = "POWER", stat = "35 min", statLabel = "IN EARTH'S SHADOW EACH ORBIT",
                body = "Solar arrays feed the station by day, batteries carry it through the night. Without power: no fans, no light, no air recycling." },
            new P { id = "LifeSupport", pos = new Vector3(-19.2f, 1.5f, -0.75f), yaw = -90f, color = new Color(0.3f, 1f, 0.55f),
                tag = "STATION LOG 04", title = "LIFE SUPPORT", stat = "93 %", statLabel = "OF WATER RECYCLED",
                body = "Oxygen is split from water. Scrubbers pull out the CO2 the crew breathes out. Too much CO2 brings headaches, confusion... and hallucinations." },
            new P { id = "Crew", pos = new Vector3(-21.9f, 1.5f, -4.6f), yaw = 180f, color = new Color(0.75f, 0.5f, 1f),
                tag = "STATION LOG 05", title = "CREW QUARTERS", stat = "2 h", statLabel = "OF EXERCISE EVERY DAY",
                body = "No up, no down: astronauts sleep in bags strapped to the wall. In weightlessness bones and muscles weaken fast." },
            new P { id = "Robotics", pos = new Vector3(-26.0f, 1.5f, -0.75f), yaw = -90f, color = new Color(1f, 0.45f, 0.2f),
                tag = "STATION LOG 06", title = "ROBOTIC ARM", stat = "17.6 m", statLabel = "CANADARM2 REACH",
                body = "The arm catches cargo ships, moves modules into place and carries astronauts on spacewalks. It is flown from inside." },
            new P { id = "Cupola", pos = new Vector3(-21.9f, 1.5f, 2.3f), yaw = 0f, color = new Color(0.45f, 0.65f, 1f),
                tag = "STATION LOG 07", title = "CUPOLA", stat = "7", statLabel = "WINDOWS ON THE EARTH",
                body = "The best view on the station: crews watch the arm work and photograph the planet from here. Open the shutters." },
        };

        [MenuItem("Dead Orbit/Build Info Panels")]
        public static void Build()
        {
            var old = GameObject.Find("InfoPanels");
            if (old) Object.DestroyImmediate(old);
            var root = new GameObject("InfoPanels");

            var glass = Unlit("DO_HoloGlass", new Color(0.01f, 0.02f, 0.035f, 0.9f), true, null);
            var scan = Unlit("DO_HoloScan", new Color(0.6f, 0.85f, 1f, 0.035f), true, ScanlineTexture());
            var puck = AssetDatabase.LoadAssetAtPath<Material>("Assets/DeadOrbit/Materials/DO_Console.mat");
            // glass and scanlines draw before the text (TextMeshPro uses queue 3000), so the text stays bright
            glass.renderQueue = 2980;
            scan.renderQueue = 2985;

            foreach (var p in Panels)
            {
                var g = new GameObject("Panel_" + p.id);
                g.transform.SetParent(root.transform, false);
                g.transform.position = p.pos;
                g.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);

                var accent = Unlit("DO_Holo_" + p.id, new Color(p.color.r, p.color.g, p.color.b, 1f), false, null);
                var beam = Unlit("DO_HoloBeam_" + p.id, new Color(p.color.r, p.color.g, p.color.b, 0.035f), true, null, true);

                // glass, scanlines (text faces -Z, so the glass sits just behind it)
                Quad(g.transform, "Glass", new Vector3(0f, 0.11f, 0.01f), new Vector2(1.2f, 0.62f), glass);
                var sl = Quad(g.transform, "Scanlines", new Vector3(0f, 0.11f, 0.005f), new Vector2(1.2f, 0.62f), scan);
                sl.GetComponent<Renderer>().sharedMaterial.mainTextureScale = new Vector2(1f, 60f);

                // frame: thin lines plus bright corner brackets
                Bar(g.transform, "Top", new Vector3(0f, 0.42f, 0f), new Vector2(1.2f, 0.006f), accent);
                Bar(g.transform, "Bottom", new Vector3(0f, -0.2f, 0f), new Vector2(1.2f, 0.006f), accent);
                Bar(g.transform, "Left", new Vector3(-0.6f, 0.11f, 0f), new Vector2(0.006f, 0.62f), accent);
                Bar(g.transform, "Right", new Vector3(0.6f, 0.11f, 0f), new Vector2(0.006f, 0.62f), accent);
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sy in new[] { -1f, 1f })
                    {
                        Bar(g.transform, "CornerH", new Vector3(sx * 0.55f, sy > 0 ? 0.42f : -0.2f, -0.001f), new Vector2(0.1f, 0.018f), accent);
                        Bar(g.transform, "CornerV", new Vector3(sx * 0.6f, sy > 0 ? 0.37f : -0.15f, -0.001f), new Vector2(0.018f, 0.1f), accent);
                    }
                // header band and a divider
                Bar(g.transform, "HeaderBand", new Vector3(-0.42f, 0.355f, -0.001f), new Vector2(0.3f, 0.045f), accent);
                Bar(g.transform, "Divider", new Vector3(0f, 0.065f, -0.001f), new Vector2(1.08f, 0.003f), accent);

                Text(g.transform, "Tag", new Vector3(-0.42f, 0.355f, -0.003f), new Vector2(0.3f, 0.045f), p.tag, 0.2f, FontStyles.Bold, new Color(0.02f, 0.03f, 0.05f), TextAlignmentOptions.Center, 4f);
                Text(g.transform, "Title", new Vector3(0.04f, 0.27f, -0.003f), new Vector2(1.08f, 0.12f), p.title, 0.62f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left, 6f);
                Text(g.transform, "Stat", new Vector3(0.04f, 0.17f, -0.003f), new Vector2(1.08f, 0.12f), p.stat, 0.8f, FontStyles.Bold, p.color, TextAlignmentOptions.Left, 0f);
                Text(g.transform, "StatLabel", new Vector3(0.04f, 0.105f, -0.003f), new Vector2(1.08f, 0.05f), p.statLabel, 0.22f, FontStyles.Bold, new Color(p.color.r, p.color.g, p.color.b, 0.85f), TextAlignmentOptions.Left, 3f);
                Text(g.transform, "Body", new Vector3(0.04f, -0.165f, -0.003f), new Vector2(1.08f, 0.42f), p.body, 0.38f, FontStyles.Normal, new Color(0.85f, 0.9f, 0.95f), TextAlignmentOptions.TopLeft, 0f);

                // projector puck on the floor and its light beam
                var pk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pk.name = "Projector";
                Object.DestroyImmediate(pk.GetComponent<Collider>());
                pk.transform.SetParent(g.transform, false);
                pk.transform.localPosition = new Vector3(0f, -p.pos.y + 0.03f, 0.05f);
                pk.transform.localScale = new Vector3(0.22f, 0.03f, 0.22f);
                if (puck) pk.GetComponent<Renderer>().sharedMaterial = puck;
                var lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lens.name = "Lens";
                Object.DestroyImmediate(lens.GetComponent<Collider>());
                lens.transform.SetParent(pk.transform, false);
                lens.transform.localPosition = new Vector3(0f, 1f, 0f);
                lens.transform.localScale = new Vector3(0.45f, 0.2f, 0.45f);
                lens.GetComponent<Renderer>().sharedMaterial = accent;
                var bm = new GameObject("Beam");
                bm.transform.SetParent(g.transform, false);
                bm.transform.localPosition = new Vector3(0f, -p.pos.y + 0.06f, 0.05f);
                bm.AddComponent<MeshFilter>().sharedMesh = BeamMesh(0.04f, 0.45f, p.pos.y - 0.26f);
                var br = bm.AddComponent<MeshRenderer>();
                br.sharedMaterial = beam;
                br.shadowCastingMode = ShadowCastingMode.Off;

                foreach (var r in g.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                var hp = g.AddComponent<HoloPanel>();
                hp.Collect();
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("[DeadOrbit] Built " + Panels.Length + " holographic info panels.");
        }

        // ------------------------------------------------------------------ helpers
        internal static Material Unlit(string name, Color c, bool transparent, Texture tex, bool additive = false)
        {
            string path = "Assets/DeadOrbit/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            if (tex) m.SetTexture("_BaseMap", tex);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", additive ? 2f : 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Texture2D ScanlineTexture()
        {
            const string path = "Assets/DeadOrbit/Textures/DO_Scanlines.png";
            if (!AssetDatabase.IsValidFolder("Assets/DeadOrbit/Textures")) AssetDatabase.CreateFolder("Assets/DeadOrbit", "Textures");
            var t = new Texture2D(4, 8, TextureFormat.RGBA32, false);
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 4; x++)
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, y < 3 ? 1f : 0f));
            t.Apply();
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = true;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static GameObject Quad(Transform parent, string name, Vector3 lp, Vector2 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            go.transform.localRotation = Quaternion.identity;   // a Unity quad faces -Z, like the text
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        internal static void Bar(Transform parent, string name, Vector3 lp, Vector2 size, Material m)
        {
            Quad(parent, name, lp + new Vector3(0f, 0f, -0.002f), size, m);
        }

        internal static TextMeshPro Text(Transform parent, string name, Vector3 lp, Vector2 size, string text, float fontSize, FontStyles style, Color c, TextAlignmentOptions align, float spacing)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = c;
            t.alignment = align;
            t.characterSpacing = spacing;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = size;
            return t;
        }

        /// <summary>An open cone (frustum) from radius r0 at the bottom to r1 at height h, no caps.</summary>
        internal static Mesh BeamMesh(float r0, float r1, float h)
        {
            const int seg = 24;
            var v = new Vector3[(seg + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                v[i * 2] = new Vector3(c * r0, 0f, s * r0 * 0.25f);
                v[i * 2 + 1] = new Vector3(c * r1, h, s * r1 * 0.12f);
                uv[i * 2] = new Vector2(i / (float)seg, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)seg, 1f);
            }
            for (int i = 0; i < seg; i++)
            {
                int k = i * 6, b = i * 2;
                tri[k] = b; tri[k + 1] = b + 1; tri[k + 2] = b + 2;
                tri[k + 3] = b + 2; tri[k + 4] = b + 1; tri[k + 5] = b + 3;
            }
            var m = new Mesh { name = "DO_HoloBeam" };
            m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
