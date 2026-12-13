using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Look of the station's lights. The walls carry BAKED red emergency lighting (see Dead Orbit menu);
    /// at run time this script animates the emissive ceiling panels and screens, the ambient colour for
    /// grabbable props, and the few realtime "restored" lights that switch on when power comes back.
    /// Only the restored lights within ~12 m of the player are enabled (Quest budget).
    /// </summary>
    public class StationLights : MonoBehaviour
    {
        public static StationLights I { get; private set; }
        /// <summary>Comfort mode: flicker slowly and shallowly (fast strobing can trouble light-sensitive players).</summary>
        public static bool Calm { get; set; }
        /// <summary>Total blackout: no panels, screens, ambient or restored lights.</summary>
        public static bool Dark { get; set; }

        public Color emergencyColor = new Color(1f, 0.10f, 0.07f);
        public Color poweredColor = new Color(1f, 0.90f, 0.76f);
        public float emergencyEmission = 1.2f;
        public float poweredEmission = 2.5f;
        public float activeRadius = 12f;

        Material _panel, _screen;
        Color _screenBase = new Color(0.10f, 0.45f, 0.85f);
        readonly List<Light> _restored = new List<Light>();
        readonly List<float> _restoredBase = new List<float>();
        Transform _player;
        float _flicker = 1f, _checkTimer, _blend;
        bool _flickering;

        void Awake() { I = this; }

        void Start()
        {
            var station = GameObject.Find("Station");
            if (station)
            {
                foreach (var r in station.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (!m) continue;
                        if (m.name.StartsWith("DO_LightPanel"))
                        {
                            if (!_panel) _panel = new Material(m);
                            mats[i] = _panel; changed = true;
                        }
                        else if (m.name.StartsWith("DO_Screen"))
                        {
                            if (!_screen) { _screen = new Material(m); _screenBase = m.GetColor("_BaseColor"); }
                            mats[i] = _screen; changed = true;
                        }
                    }
                    if (changed) r.sharedMaterials = mats;
                }
                foreach (var l in station.GetComponentsInChildren<Light>(true))
                {
                    if (l.name != "RestoredLight") continue;
                    _restored.Add(l);
                    _restoredBase.Add(l.intensity);
                    l.enabled = false;
                }
            }
            if (Camera.main) _player = Camera.main.transform;
            Apply(true);
        }

        void Update()
        {
            if (!_player && Camera.main) _player = Camera.main.transform;
            var gs = GameState.I;
            bool on = gs != null && gs.PowerOn;
            _blend = Mathf.MoveTowards(_blend, on ? 1f : 0f, Time.deltaTime * 0.8f);
            Apply(false);

            _checkTimer -= Time.deltaTime;
            if (_checkTimer <= 0f)
            {
                _checkTimer = 0.4f;
                for (int i = 0; i < _restored.Count; i++)
                {
                    bool near = _player && (_restored[i].transform.position - _player.position).sqrMagnitude < activeRadius * activeRadius;
                    _restored[i].enabled = _blend > 0.01f && near;
                }
            }
            for (int i = 0; i < _restored.Count; i++)
                _restored[i].intensity = Dark ? 0f : _restoredBase[i] * _blend * _flicker;
        }

        void Apply(bool immediate)
        {
            if (immediate) _blend = 0f;
            float pulse = Mathf.Lerp(0.55f + 0.45f * Mathf.Sin(Time.time * 2.1f), 1f, _blend);
            Color baseC = Color.Lerp(emergencyColor, poweredColor, _blend);
            float em = Mathf.Lerp(emergencyEmission, poweredEmission, _blend) * pulse * _flicker;
            if (_panel)
            {
                _panel.SetColor("_BaseColor", baseC);
                _panel.SetColor("_EmissionColor", baseC * em);
            }
            if (_screen)
                _screen.SetColor("_EmissionColor", _screenBase * (Mathf.Lerp(0.15f, 1.4f, _blend) * _flicker));

            // ambient only lights dynamic props (the station walls use their baked lightmaps)
            RenderSettings.ambientLight = Color.Lerp(new Color(0.16f, 0.06f, 0.05f), new Color(0.30f, 0.27f, 0.25f), _blend);
            if (Dark)
            {
                if (_panel) { _panel.SetColor("_BaseColor", Color.black); _panel.SetColor("_EmissionColor", Color.black); }
                if (_screen) _screen.SetColor("_EmissionColor", Color.black);
                RenderSettings.ambientLight = new Color(0.012f, 0.012f, 0.018f);
            }
        }

        public void Flicker(float duration = 1.2f)
        {
            if (!_flickering) StartCoroutine(FlickerRoutine(duration));
        }

        IEnumerator FlickerRoutine(float duration)
        {
            _flickering = true;
            float t = 0f;
            if (_player) StationAudio.At(Sfx.Spark, _player.position + _player.forward * 2.5f + Vector3.up * 1f, 0.7f);
            while (t < duration)
            {
                _flicker = Calm ? Random.Range(0.55f, 1f) : (Random.value < 0.5f ? Random.Range(0f, 0.25f) : Random.Range(0.7f, 1f));
                float w = Calm ? Random.Range(0.25f, 0.4f) : Random.Range(0.04f, 0.14f);
                t += w;
                yield return new WaitForSeconds(w);
            }
            _flicker = 1f;
            _flickering = false;
        }

        /// <summary>Full blackout for a moment (used by scares).</summary>
        public void Blackout(float seconds)
        {
            StartCoroutine(BlackoutRoutine(seconds));
        }

        IEnumerator BlackoutRoutine(float seconds)
        {
            _flickering = true;
            _flicker = 0f;
            yield return new WaitForSeconds(seconds);
            _flicker = 1f;
            _flickering = false;
        }
    }
}
