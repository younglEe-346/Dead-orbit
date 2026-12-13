using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// The station's atmosphere on top of the game logic:
    ///  - power back: the red emergency light gives way to a colour per room, so you know where you are
    ///  - bad air: frost creeps in at the edges of the view
    ///  - shutters open: blue Earth light falls into the Cupola
    ///  - the creature is heard in the vents, then glimpsed, before it ever hunts
    ///  - stuck for 45 s: a little drone flies ahead to show the way
    ///  - once, after life support: everything dies and only the wrist screen is left
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class Mood : MonoBehaviour
    {
        public Texture2D neutralLightmap;           // the baked red lightmap with the red taken out
        public GameObject earthLight;               // shafts of light under the Cupola window
        public Material droneMaterial, droneRingMaterial;
        public float hintAfter = 45f;

        class Tint { public Renderer r; public int index; public Color from, to; public bool earth; }
        readonly List<Tint> _tints = new List<Tint>();
        readonly List<Renderer> _shafts = new List<Renderer>();
        LightmapData[] _red, _neutral, _black;
        UnityEngine.Rendering.SphericalHarmonicsL2[] _probeRed, _probeNeutral, _probeBlack;     // what lights the props
        MaterialPropertyBlock _mpb;
        Comfort _comfort;
        Stalker _stalker;
        Transform _drone;
        int _lightState = -1;
        float _room, _earth, _appliedRoom = -1f, _appliedEarth = -1f;
        float _nextScratch = -1f, _powerAt = -1f, _lifeAt = -1f, _nextGlimpse, _nextHint;
        int _glimpses;
        bool _blackoutDone, _dark;

        static Color RoomColour(string module, out bool special)
        {
            special = true;
            if (module.Contains("Medbay")) return new Color(0.62f, 0.82f, 1.18f);       // cold blue
            if (module.Contains("LifeSupport")) return new Color(0.66f, 1.10f, 0.72f);  // green
            if (module.Contains("Power")) return new Color(1.15f, 0.88f, 0.55f);        // amber
            if (module.Contains("Robotics")) return new Color(0.86f, 0.76f, 1.14f);     // violet
            if (module.Contains("Crew")) return new Color(1.12f, 0.92f, 0.80f);         // warm
            if (module.Contains("Comms")) return new Color(0.72f, 1.02f, 1.08f);        // teal
            special = false;
            return Color.white;
        }

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _comfort = FindFirstObjectByType<Comfort>();
            _stalker = FindFirstObjectByType<Stalker>();
            var station = GameObject.Find("Station");
            if (station)
                foreach (Transform mod in station.transform)
                {
                    bool special;
                    Color room = RoomColour(mod.name, out special);
                    bool earth = mod.name.Contains("Cupola");
                    if (!special && !earth) continue;
                    foreach (var r in mod.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            var m = mats[i];
                            if (!m || !m.HasProperty("_BaseColor") || m.shader.name != "Universal Render Pipeline/Lit") continue;
                            if (m.name.StartsWith("DO_LightPanel") || m.name.StartsWith("DO_Screen") || m.name.StartsWith("DO_Glass")) continue;
                            Color c = m.GetColor("_BaseColor");
                            Color to = earth ? c * new Color(0.60f, 0.82f, 1.30f) : c * room;
                            to.a = c.a;
                            _tints.Add(new Tint { r = r, index = i, from = c, to = to, earth = earth });
                        }
                    }
                    foreach (var l in mod.GetComponentsInChildren<Light>(true))
                        if (special && l.name == "RestoredLight") l.color = Color.Lerp(Color.white, room, 0.9f);
                }

            _red = LightmapSettings.lightmaps;
            _neutral = Swap(neutralLightmap);
            _black = Swap(Texture2D.blackTexture);
            var probes = LightmapSettings.lightProbes;
            if (probes && probes.count > 0)
            {
                _probeRed = probes.bakedProbes;
                _probeNeutral = probes.bakedProbes;
                _probeBlack = new UnityEngine.Rendering.SphericalHarmonicsL2[_probeRed.Length];
                for (int p = 0; p < _probeNeutral.Length; p++)
                    for (int k = 0; k < 9; k++)
                    {
                        float r = _probeRed[p][0, k], g = _probeRed[p][1, k], b = _probeRed[p][2, k];
                        float v = k == 0 ? Mathf.Lerp(r * 0.3f + g * 0.6f + b * 0.1f, Mathf.Max(r, Mathf.Max(g, b)), 0.62f) : r * 0.6f + g * 0.3f + b * 0.1f;
                        _probeNeutral[p][0, k] = v; _probeNeutral[p][1, k] = v * 0.96f; _probeNeutral[p][2, k] = v * 0.92f;
                    }
            }
            if (earthLight) { _shafts.AddRange(earthLight.GetComponentsInChildren<Renderer>(true)); earthLight.SetActive(false); }
        }

        LightmapData[] Swap(Texture2D colour)
        {
            var to = new LightmapData[_red.Length];
            for (int i = 0; i < _red.Length; i++)
                to[i] = new LightmapData { lightmapColor = colour ? colour : _red[i].lightmapColor, lightmapDir = _red[i].lightmapDir, shadowMask = _red[i].shadowMask };
            return to;
        }

        void OnDestroy()
        {
            if (_red != null) LightmapSettings.lightmaps = _red;
            if (_probeRed != null && LightmapSettings.lightProbes) LightmapSettings.lightProbes.bakedProbes = _probeRed;
            StationLights.Dark = false;
        }

        void Update()
        {
            var gs = GameState.I;
            var cam = Camera.main;
            if (!gs || !cam) return;
            Vector3 eye = cam.transform.position;

            // ---- light: red emergency, room colours with power, black during the blackout
            int want = _dark ? 2 : (gs.PowerOn ? 1 : 0);
            if (want != _lightState && _red != null && _red.Length > 0)
            {
                _lightState = want;
                LightmapSettings.lightmaps = want == 2 ? _black : (want == 1 ? _neutral : _red);
                if (_probeRed != null && LightmapSettings.lightProbes)
                    LightmapSettings.lightProbes.bakedProbes = want == 2 ? _probeBlack : (want == 1 ? _probeNeutral : _probeRed);
            }
            _room = Mathf.MoveTowards(_room, gs.PowerOn ? 1f : 0f, Time.deltaTime * 0.8f);
            _earth = Mathf.MoveTowards(_earth, gs.ShuttersOpen ? 1f : 0f, Time.deltaTime * 0.3f);
            if (_room != _appliedRoom || _earth != _appliedEarth)
            {
                _appliedRoom = _room; _appliedEarth = _earth;
                foreach (var t in _tints)
                {
                    if (!t.r) continue;
                    _mpb.Clear();
                    _mpb.SetColor("_BaseColor", Color.Lerp(t.from, t.to, t.earth ? _earth : _room));
                    t.r.SetPropertyBlock(_mpb, t.index);
                }
            }

            // ---- Earth light
            if (earthLight && _earth > 0f)
            {
                if (!earthLight.activeSelf) earthLight.SetActive(true);
                float a = _earth * (0.85f + 0.15f * Mathf.Sin(Time.time * 0.6f)) * (_dark ? 0.35f : 1f);
                _mpb.Clear();
                _mpb.SetColor("_BaseColor", new Color(0.20f, 0.45f, 1f, 0.55f * a));
                foreach (var r in _shafts) r.SetPropertyBlock(_mpb);
            }

            // ---- bad air
            if (_comfort)
            {
                float f = gs.Started && !gs.Finished ? Mathf.InverseLerp(0.28f, 0.85f, gs.Co2) : 0f;
                _comfort.Frost = Mathf.MoveTowards(_comfort.Frost, f, Time.deltaTime * 0.35f);
            }

            if (!gs.Started || gs.Finished || gs.Teleporting) return;
            if (gs.PowerOn && _powerAt < 0f) { _powerAt = Time.time; _nextGlimpse = Time.time + 14f; }
            if (gs.LifeSupportOn && _lifeAt < 0f) _lifeAt = Time.time;

            // ---- something in the vents
            if (_nextScratch < 0f) _nextScratch = Time.time + 40f;
            if (Time.time >= _nextScratch)
            {
                _nextScratch = Time.time + Random.Range(18f, 34f);
                if (!_stalker || !_stalker.Active) StartCoroutine(Scratch(eye));
            }

            // ---- a glimpse, before it hunts
            if (gs.PowerOn && !_dark && _glimpses < 2 && _powerAt >= 0f && Time.time >= _nextGlimpse && (!_stalker || !_stalker.Active))
            {
                Vector3 at;
                if (Sighting(cam, out at)) { _glimpses++; _nextGlimpse = Time.time + 45f; StartCoroutine(Glimpse(at, eye)); }
                else _nextGlimpse = Time.time + 1f;
            }

            // ---- the blackout
            if (!_blackoutDone && _lifeAt >= 0f && Time.time - _lifeAt > 9f) { _blackoutDone = true; StartCoroutine(Darkness()); }

            // ---- show the way
            var g = Guide.I;
            if (g && g.HasTarget && g.StepAge > hintAfter && !_dark && Time.time >= _nextHint)
            {
                _nextHint = Time.time + 9f;
                StartCoroutine(Lead(eye + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 0.8f + Vector3.down * 0.25f, g.WayPoint));
            }
        }

        IEnumerator Scratch(Vector3 eye)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            Vector3 from = new Vector3(eye.x + Mathf.Cos(a) * 6f, 2.7f, eye.z + Mathf.Sin(a) * 2.5f);
            Vector3 to = new Vector3(eye.x - Mathf.Cos(a) * 1.5f, 2.7f, eye.z);
            for (int i = 0; i < 6; i++)
            {
                StationAudio.At(i == 3 ? Sfx.Creak : Sfx.Skitter, Vector3.Lerp(from, to, i / 5f), 0.85f, Random.Range(0.75f, 1.15f));
                yield return new WaitForSeconds(Random.Range(0.22f, 0.5f));
            }
        }

        bool Sighting(Camera cam, out Vector3 at)
        {
            at = Vector3.zero;
            if (!_stalker || _stalker.nodes == null) return false;
            Vector3 eye = cam.transform.position;
            foreach (var n in _stalker.nodes)
            {
                if (!n) continue;
                Vector3 chest = n.position + Vector3.up * 1.45f;
                float d = Vector3.Distance(chest, eye);
                if (d < 5f || d > 13f || Vector3.Angle(cam.transform.forward, chest - eye) > 30f) continue;
                if (Physics.Linecast(eye, chest, _stalker.walls, QueryTriggerInteraction.Ignore)) continue;
                at = n.position;
                return true;
            }
            return false;
        }

        /// <summary>It crosses the far end of the corridor and is gone.</summary>
        IEnumerator Glimpse(Vector3 at, Vector3 eye)
        {
            var scare = JumpScare.I;
            if (!scare || !scare.face) yield break;
            Vector3 toEye = Vector3.ProjectOnPlane(eye - at, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, toEye);
            var body = Instantiate(scare.face, at - side * 0.7f, Quaternion.LookRotation(side));
            foreach (var c in body.GetComponentsInChildren<Collider>(true)) Destroy(c);
            body.SetActive(true);
            StationAudio.At(Sfx.Whisper, at + Vector3.up * 1.5f, 1f, 0.7f);
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                body.transform.position = at + side * Mathf.Lerp(-0.7f, 0.9f, t / 1.1f);
                yield return null;
            }
            if (StationLights.I) StationLights.I.Flicker(0.5f);
            StationAudio.At(Sfx.Skitter, at + Vector3.up * 2.4f, 1f, 0.9f);
            Destroy(body);
        }

        IEnumerator Darkness()
        {
            float length = Comfort.IsComfort ? 8f : 14f;
            var torch = Flashlight.Instance;
            if (_stalker) _stalker.Hold(length + 15f);
            StationAudio.UI(Sfx.Bang, 0.9f);
            _dark = true;
            StationLights.Dark = true;
            if (torch) torch.Kill(true);
            yield return new WaitForSeconds(2.5f);
            yield return Scratch(Camera.main.transform.position);
            yield return new WaitForSeconds(Mathf.Max(0.5f, length - 6f));
            if (ScareDirector.I) ScareDirector.I.Whisper();
            yield return new WaitForSeconds(1.5f);
            _dark = false;
            StationLights.Dark = false;
            if (torch) torch.Kill(false);
            if (StationLights.I) StationLights.I.Flicker(1.2f);
        }

        /// <summary>A small glowing drone flies from just ahead of the player to where they should go next.</summary>
        IEnumerator Lead(Vector3 from, Vector3 to)
        {
            if (!_drone)
            {
                _drone = new GameObject("HintDrone").transform;
                _drone.SetParent(transform, false);
                Ball(droneMaterial, Vector3.one * 0.06f);
                Ball(droneRingMaterial, new Vector3(0.14f, 0.012f, 0.14f));
            }
            to.y = 1.3f;
            _drone.gameObject.SetActive(true);
            StationAudio.At(Sfx.Chime, from, 0.6f, 1.4f);
            float length = Mathf.Max(1.5f, Vector3.Distance(from, to) / 1.8f);
            for (float t = 0f; t < length + 1.5f; t += Time.deltaTime)
            {
                _drone.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / length)) + Vector3.up * Mathf.Sin(t * 7f) * 0.04f;
                _drone.Rotate(0f, 220f * Time.deltaTime, 0f);
                yield return null;
            }
            _drone.gameObject.SetActive(false);
        }

        void Ball(Material m, Vector3 scale)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(_drone, false);
            b.transform.localScale = scale;
            var r = b.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
