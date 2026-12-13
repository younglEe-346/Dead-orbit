using System.Collections;
using TMPro;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Comms room: turn the crank (TwistControl) to raise the antenna. The signal bars on the desk fill
    /// with static, then Mission Control answers on the radio and clears the capsule to undock.
    /// Only works once the clamps are released and the shutters are open (the last step before going home).
    /// </summary>
    public class AntennaCrank : MonoBehaviour
    {
        public TwistControl crank;
        public Renderer[] signalBars;          // low to high
        public TextMeshPro label;
        public AudioClip missionControl;
        public Transform mast;                 // optional: slides up as the crank turns
        public float mastTravel = 0.35f;

        bool _done, _ready;
        float _nextStatic;
        Vector3 _mastStart;
        AudioSource _radio;
        MaterialPropertyBlock _mpb;

        public bool Done { get { return _done; } }
        public bool Ready { get { return GameState.I && GameState.I.ClampsReleased && GameState.I.ShuttersOpen; } }

        void Start()
        {
            if (crank) crank.Completed += OnRaised;
            if (mast) _mastStart = mast.localPosition;
            _radio = gameObject.AddComponent<AudioSource>();
            _radio.spatialBlend = 0.6f;
            _radio.minDistance = 2f;
            _radio.maxDistance = 25f;
            _radio.playOnAwake = false;
            _radio.priority = 1;
            Paint(0f);
        }

        void Update()
        {
            bool ready = Ready;
            if (crank) crank.enabled = ready || _done;
            if (ready != _ready || Time.frameCount % 30 == 0)
            {
                _ready = ready;
                if (label && !_done)
                {
                    label.text = ready ? "TURN" : "NO SIGNAL";
                    label.color = ready ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.25f);
                }
            }
            if (_done || !crank) return;
            float p = crank.Progress;
            Paint(p);
            if (mast) mast.localPosition = _mastStart + Vector3.up * mastTravel * p;
            if (crank.Held && Time.time > _nextStatic)
            {
                _nextStatic = Time.time + Random.Range(0.5f, 1.1f);
                StationAudio.At(Sfx.Static, transform.position + Vector3.up, 0.25f + 0.4f * p, 1f);
            }
        }

        void Paint(float p)
        {
            if (signalBars == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < signalBars.Length; i++)
            {
                if (!signalBars[i]) continue;
                bool lit = p >= (i + 1f) / (signalBars.Length + 0.5f) || _done;
                Color c = lit ? new Color(0.25f, 1f, 0.5f) : new Color(0.06f, 0.12f, 0.08f);
                _mpb.SetColor("_BaseColor", c);
                _mpb.SetColor("_EmissionColor", lit ? c * 2f : Color.black);
                signalBars[i].SetPropertyBlock(_mpb);
            }
        }

        void OnRaised() { if (!_done) StartCoroutine(Call()); }

        /// <summary>Presenter / autopilot skip.</summary>
        public void ForceComplete() { if (crank && !crank.Done) crank.ForceComplete(); else if (!_done) StartCoroutine(Call()); }

        IEnumerator Call()
        {
            _done = true;
            Paint(1f);
            if (mast) mast.localPosition = _mastStart + Vector3.up * mastTravel;
            if (label) { label.text = "SIGNAL"; label.color = new Color(0.4f, 1f, 0.6f); }
            StationAudio.UI(Sfx.Chime, 0.8f);
            // wait for the station computer to stop talking, then the radio answers
            float t = 0f;
            while (Guide.I && Guide.I.Speaking && t < 15f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1f);
            if (missionControl) { _radio.clip = missionControl; _radio.Play(); yield return new WaitForSeconds(missionControl.length); }
            if (GameState.I) GameState.I.SetCommsDone();
        }
    }
}
