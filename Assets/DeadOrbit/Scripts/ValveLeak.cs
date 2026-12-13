using System.Collections;
using TMPro;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Medical bay: the power surge bursts a pipe. Gas sprays and hisses and the air goes bad faster
    /// (GameState.Leaking) until the player turns the red valve wheel (TwistControl) shut.
    /// </summary>
    public class ValveLeak : MonoBehaviour
    {
        public TwistControl wheel;
        public ParticleSystem[] spray;
        public Renderer warningLight;          // blinks red while leaking, green when fixed
        public TextMeshPro label;
        public float burstDelay = 2.5f;

        bool _leaking, _fixed;
        float _nextHiss;
        MaterialPropertyBlock _mpb;

        void Start()
        {
            if (wheel) wheel.Completed += OnClosed;
            if (GameState.I) GameState.I.PowerChanged += OnPower;
            foreach (var p in spray) if (p) p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetLabel("NO POWER", new Color(1f, 0.35f, 0.25f));
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.PowerChanged -= OnPower;
        }

        void OnPower(bool on) { if (on && !_leaking && !_fixed) StartCoroutine(Burst()); }

        /// <summary>Starts the leak now (presenter skip, or a scene loaded with power already on).</summary>
        public void ForceBurst() { if (!_leaking && !_fixed) StartCoroutine(Burst()); }

        IEnumerator Burst()
        {
            _leaking = true;
            yield return new WaitForSeconds(burstDelay);
            StationAudio.At(Sfx.Clank, transform.position + Vector3.up, 1f, 0.5f);
            StationAudio.At(Sfx.HatchHiss, transform.position + Vector3.up, 1f, 0.7f);
            foreach (var p in spray) if (p) p.Play();
            if (GameState.I) GameState.I.StartLeak();
            SetLabel("TURN", new Color(1f, 0.8f, 0.3f));
        }

        void Update()
        {
            if (!_leaking || _fixed) { Blink(false); return; }
            if (Time.time > _nextHiss)
            {
                _nextHiss = Time.time + 1.4f;
                StationAudio.At(Sfx.HatchHiss, transform.position + Vector3.up * 1.1f, 0.55f, Random.Range(1.25f, 1.45f));
            }
            Blink(true);
        }

        void OnClosed()
        {
            _fixed = true;
            _leaking = false;
            foreach (var p in spray) if (p) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (GameState.I) GameState.I.FixLeak();
            StationAudio.UI(Sfx.Success, 0.8f);
            SetLabel("OK", new Color(0.4f, 1f, 0.6f));
        }

        void Blink(bool leaking)
        {
            if (!warningLight) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Color c = _fixed ? new Color(0.2f, 1f, 0.4f) : (leaking && Mathf.Repeat(Time.time, 0.6f) < 0.3f ? new Color(1f, 0.1f, 0.05f) : new Color(0.15f, 0.02f, 0.02f));
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_EmissionColor", c * 2.5f);
            warningLight.SetPropertyBlock(_mpb);
        }

        void SetLabel(string t, Color c)
        {
            if (!label) return;
            label.text = t;
            label.color = c;
        }
    }
}
