using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// A porthole whose iris shutter is shut while the station is dark and spirals open, with a motor sound,
    /// once the power comes back. Windows open one after another along the station so the player hears it travel.
    /// </summary>
    public class WindowShutter : MonoBehaviour
    {
        public Renderer glass;
        [Tooltip("Seconds after the power returns before this window starts to open.")]
        public float delay = 0.5f;
        public float openSeconds = 2.2f;

        MaterialPropertyBlock _mpb;
        float _open, _startAt = -1f;
        static readonly int OpenId = Shader.PropertyToID("_Open");
        static readonly int LitId = Shader.PropertyToID("_Lit");

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            Apply();
        }

        void Start()
        {
            if (GameState.I)
            {
                GameState.I.PowerChanged += OnPower;
                if (GameState.I.PowerOn) { _open = 1f; Apply(); }
            }
        }

        void OnDestroy() { if (GameState.I) GameState.I.PowerChanged -= OnPower; }

        void OnPower(bool on)
        {
            if (on && _open < 1f && _startAt < 0f) _startAt = Time.time + delay;
        }

        /// <summary>For tests: open at once.</summary>
        public void ForceOpen() { _open = 1f; Apply(); }

        void Update()
        {
            if (_startAt < 0f || Time.time < _startAt) return;
            if (_open <= 0f) StationAudio.At(Sfx.Servo, transform.position, 0.7f, Random.Range(0.92f, 1.08f));
            _open = Mathf.MoveTowards(_open, 1f, Time.deltaTime / openSeconds);
            Apply();
            if (_open >= 1f) _startAt = -1f;
        }

        void Apply()
        {
            if (!glass) return;
            glass.GetPropertyBlock(_mpb);
            float k = Mathf.SmoothStep(0f, 1f, _open);
            _mpb.SetFloat(OpenId, k);
            bool power = GameState.I && GameState.I.PowerOn;
            _mpb.SetFloat(LitId, power ? 1f : 0.45f);
            glass.SetPropertyBlock(_mpb);
        }
    }
}
