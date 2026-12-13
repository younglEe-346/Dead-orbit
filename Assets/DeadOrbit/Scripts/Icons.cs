using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// The pictograms used instead of words (Assets/DeadOrbit/Textures/DO_Icons.png, drawn by Tools/Icons/make_icons.py)
    /// and small helpers that build unlit quads with the DeadOrbit/Gauge shader at run time.
    /// </summary>
    public static class Icons
    {
        public const int Flashlight = 0, Hatch = 1, Power = 2, Air = 3, Eye = 4, Lock = 5, Gun = 6, Arm = 7,
                         Window = 8, Capsule = 9, Lungs = 10, Battery = 11, Check = 12, Pin = 13, Warning = 14, Hand = 15,
                         Valve = 16, Medkit = 17, Fuse = 18, Antenna = 19, Lever = 20;

        static Mesh _quad;
        static Material _base;

        public static Mesh Quad
        {
            get
            {
                if (_quad) return _quad;
                _quad = new Mesh { name = "DO_HudQuad" };
                _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
                _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                _quad.RecalculateBounds();
                return _quad;
            }
        }

        /// <summary>Atlas cell of an icon as (u, v, size) for the shader's _Cell.</summary>
        public static Vector4 Cell(int icon)
        {
            // 4 columns x 8 rows: a cell is 0.25 wide and 0.125 high
            int col = icon % 4, row = icon / 4;
            return new Vector4(col * 0.25f, 1f - (row + 1) * 0.125f, 0.25f, 0.125f);
        }

        /// <summary>Makes an unlit quad. mode: 0 ring, 1 bar, 2 icon, 3 panel, 4 disc. The quad faces its local -Z (seen from -Z).</summary>
        public static Renderer Make(string name, Transform parent, Vector3 localPos, float size, int mode, Color color, Color back,
                                    Texture atlas = null, int icon = 0, float width = 0f)
        {
            // a material in Resources keeps the shader in the Quest build (Shader.Find alone would be stripped)
            if (!_base) _base = Resources.Load<Material>("DO_GaugeMat");
            var go = new GameObject(name);
            go.layer = parent ? parent.gameObject.layer : 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(width > 0f ? width : size, size, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            var m = new Material(_base);
            m.SetFloat("_Mode", mode);
            m.SetColor("_Color", color);
            m.SetColor("_BackColor", back);
            if (atlas) { m.SetTexture("_MainTex", atlas); m.SetVector("_Cell", Cell(icon)); }
            r.sharedMaterial = m;
            return r;
        }

        public static void SetIcon(Renderer r, int icon)
        {
            if (r) r.sharedMaterial.SetVector("_Cell", Cell(icon));
        }
    }
}
