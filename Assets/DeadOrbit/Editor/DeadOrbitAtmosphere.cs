using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Dead Orbit / Apply Atmosphere. Safe to run again (it rebuilds only its own "Atmosphere" root).
    ///  - slimmer player collider so doorways do not snag
    ///  - one baked box-projected reflection probe per module (metal reads as metal)
    ///  - a cold cyan baked glow at each module's screens, against the red emergency light
    ///  - slow dust motes in every module
    ///  - an echo (reverb zone) per module
    /// Bake the lighting afterwards (Dead Orbit / Bake Lighting).
    /// </summary>
    public static class DeadOrbitAtmosphere
    {
        [MenuItem("Dead Orbit/Apply Atmosphere")]
        public static void Apply()
        {
            FixPlayerCollider();

            var old = GameObject.Find("Atmosphere");
            if (old) Object.DestroyImmediate(old);
            var root = new GameObject("Atmosphere");
            var station = GameObject.Find("Station");
            if (!station) { Debug.LogError("[DeadOrbit] No 'Station' root."); return; }

            var dustMat = DustMaterial();
            int probes = 0, glows = 0, fills = 0;
            foreach (Transform mod in station.transform)
            {
                var rends = mod.GetComponentsInChildren<MeshRenderer>();
                if (rends.Length == 0) continue;
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                bool cupola = mod.name.Contains("Cupola") && !mod.name.Contains("Neck");

                // reflection probe
                var pg = new GameObject("Probe_" + mod.name);
                pg.transform.SetParent(root.transform, false);
                pg.transform.position = new Vector3(b.center.x, 1.3f, b.center.z);
                var p = pg.AddComponent<ReflectionProbe>();
                p.mode = ReflectionProbeMode.Baked;
                p.boxProjection = true;
                p.size = new Vector3(b.size.x, 2.8f, b.size.z);
                p.center = Vector3.zero;
                p.resolution = 64;
                p.hdr = false;
                p.importance = 1;
                p.blendDistance = 0.3f;
                probes++;

                // cyan screen glow (baked)
                int glowsBefore = glows;
                foreach (var r in rends)
                {
                    bool screen = false;
                    foreach (var m in r.sharedMaterials) if (m && m.name.StartsWith("DO_Screen")) screen = true;
                    if (!screen) continue;
                    var lg = new GameObject("ScreenGlow_" + mod.name);
                    lg.transform.SetParent(root.transform, false);
                    // pull the light 0.3 m from the screen towards the module centre
                    Vector3 c = r.bounds.center;
                    Vector3 toMid = new Vector3(b.center.x - c.x, 0f, b.center.z - c.z);
                    lg.transform.position = c + (toMid.sqrMagnitude > 0.01f ? toMid.normalized * 0.3f : Vector3.zero);
                    var l = lg.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(0.25f, 0.75f, 1f);
                    l.range = 2.4f;
                    l.intensity = 1.6f;
                    l.shadows = LightShadows.None;
                    l.lightmapBakeType = LightmapBakeType.Baked;
                    glows++;
                    break;   // one per module keeps the bake light and the scene calm
                }

                // modules without a screen would be pure red: a dim cold fill from the ceiling gives contrast
                if (glows == glowsBefore && !cupola)
                {
                    var fg = new GameObject("ColdFill_" + mod.name);
                    fg.transform.SetParent(root.transform, false);
                    fg.transform.position = new Vector3(b.center.x, 1.7f, b.center.z);
                    var fl = fg.AddComponent<Light>();
                    fl.type = LightType.Point;
                    fl.color = new Color(0.25f, 0.55f, 1f);
                    fl.range = Mathf.Max(b.size.x, b.size.z) * 1.2f;
                    fl.intensity = 2.2f;
                    fl.shadows = LightShadows.None;
                    fl.lightmapBakeType = LightmapBakeType.Baked;
                    fills++;
                }

                // dust motes
                if (!cupola)
                {
                    var dg = new GameObject("Dust_" + mod.name);
                    dg.transform.SetParent(root.transform, false);
                    dg.transform.position = new Vector3(b.center.x, 1.3f, b.center.z);
                    var ps = dg.AddComponent<ParticleSystem>();
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = ps.main;
                    main.loop = true;
                    main.prewarm = true;
                    main.startLifetime = 14f;
                    main.startSpeed = 0.01f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
                    main.startColor = new Color(1f, 0.92f, 0.85f, 0.35f);
                    main.maxParticles = 50;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    var em = ps.emission; em.rateOverTime = 3.5f;
                    var sh = ps.shape;
                    sh.shapeType = ParticleSystemShapeType.Box;
                    sh.scale = new Vector3(Mathf.Max(0.5f, b.size.x - 0.6f), 2.0f, Mathf.Max(0.5f, b.size.z - 0.6f));
                    var noise = ps.noise;
                    noise.enabled = true; noise.strength = 0.04f; noise.frequency = 0.25f;
                    var col = ps.colorOverLifetime;
                    col.enabled = true;
                    var g = new Gradient();
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                              new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;
                    var pr = dg.GetComponent<ParticleSystemRenderer>();
                    pr.sharedMaterial = dustMat;
                    pr.shadowCastingMode = ShadowCastingMode.Off;
                    pr.receiveShadows = false;
                }

                // echo
                var rg = new GameObject("Echo_" + mod.name);
                rg.transform.SetParent(root.transform, false);
                rg.transform.position = new Vector3(b.center.x, 1.3f, b.center.z);
                var rz = rg.AddComponent<AudioReverbZone>();
                rz.reverbPreset = AudioReverbPreset.User;
                float size = Mathf.Max(b.size.x, b.size.z);
                rz.minDistance = size * 0.5f;
                rz.maxDistance = size * 0.5f + 1.5f;
                rz.room = -600;
                rz.roomHF = -900;
                rz.decayTime = cupola ? 1.2f : 2.4f;
                rz.decayHFRatio = 0.5f;
                rz.reflections = -700;
                rz.reverb = 100;
                rz.reverbDelay = 0.03f;
                rz.diffusion = 80f;
                rz.density = 90f;
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("[DeadOrbit] Atmosphere: " + probes + " reflection probes, " + glows + " screen glows, " + fills + " cold fills, dust and echo per module.");
        }

        static void FixPlayerCollider()
        {
            var xro = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (!xro) return;
            var cc = xro.GetComponent<CharacterController>();
            if (!cc) return;
            Undo.RecordObject(cc, "player collider");
            cc.radius = 0.18f;
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.02f;
            cc.slopeLimit = 60f;
            cc.minMoveDistance = 0f;
            EditorUtility.SetDirty(cc);
        }

        static Material DustMaterial()
        {
            const string path = "Assets/DeadOrbit/Materials/DO_Dust.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);   // additive
            m.SetColor("_BaseColor", new Color(1f, 0.9f, 0.8f, 0.5f));
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
