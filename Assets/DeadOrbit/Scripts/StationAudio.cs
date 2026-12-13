using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Plays all station sound: the ambience loops (hum while powered, dead air while not),
    /// the heartbeat that follows the player's fear, and a pool of 3D one-shot sources.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class StationAudio : MonoBehaviour
    {
        public static StationAudio I { get; private set; }

        [Range(0f, 1f)] public float master = 1f;
        public float maxDistance = 22f;

        AudioSource _hum, _dead, _heart, _breath, _dread, _ui;
        readonly List<AudioSource> _pool = new List<AudioSource>();
        int _next;
        float _humV, _deadV;

        void Awake()
        {
            I = this;
            _hum = Loop2D("Hum", Sfx.Hum);
            _dead = Loop2D("DeadAir", Sfx.DeadAir);
            _heart = Loop2D("Heartbeat", Sfx.Heartbeat);
            _breath = Loop2D("Breath", Sfx.Breath);
            _dread = Loop2D("Dread", Sfx.Dread);
            _ui = Child("UI2D");
            _ui.spatialBlend = 0f;
            for (int i = 0; i < 10; i++)
            {
                var s = Child("Sfx" + i);
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 1.2f;
                s.spread = 40f;
                s.maxDistance = maxDistance;
                s.dopplerLevel = 0f;
                _pool.Add(s);
            }
        }

        IEnumerator Start()
        {
            // generate every clip once, one per frame, so there is no hitch during play
            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
            {
                DeadOrbitAudio.Get(id);
                yield return null;
            }
        }

        AudioSource Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        AudioSource Loop2D(string name, Sfx id)
        {
            var s = Child(name);
            s.clip = DeadOrbitAudio.Get(id);
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.Play();
            return s;
        }

        void Update()
        {
            var gs = GameState.I;
            bool on = gs != null && gs.PowerOn;
            float fear = gs != null ? gs.Fear : 0f;

            _humV = Mathf.MoveTowards(_humV, on ? 0.32f : 0f, Time.deltaTime * 0.25f);
            _deadV = Mathf.MoveTowards(_deadV, on ? 0.05f : 0.5f, Time.deltaTime * 0.25f);
            _hum.volume = _humV * master;
            _dead.volume = _deadV * master;

            // music: a quiet bed once the game has started, loud when the creature is close
            float threat = Stalker.Threat;
            float dv = gs != null && gs.Started && !gs.Finished ? 0.16f + 0.5f * threat + 0.15f * fear : 0f;
            _dread.volume = Mathf.MoveTowards(_dread.volume, dv * master, Time.deltaTime * 0.3f);

            float hv = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, fear)), threat) * 0.9f;
            _heart.volume = hv * master;
            _heart.pitch = 0.9f + 0.45f * Mathf.Max(fear, threat);

            // laboured breathing once the CO2 is high
            float bv = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, fear)) * 0.55f;
            _breath.volume = bv * master;
            _breath.pitch = 0.95f + 0.25f * fear;
        }

        public AudioSource PlayAt(Sfx id, Vector3 pos, float volume = 1f, float pitch = 1f)
        {
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            s.Stop();
            s.transform.position = pos;
            s.clip = DeadOrbitAudio.Get(id);
            s.volume = volume * master;
            s.pitch = pitch;
            s.Play();
            return s;
        }

        public void Play2D(Sfx id, float volume = 1f)
        {
            _ui.PlayOneShot(DeadOrbitAudio.Get(id), volume * master);
        }

        /// <summary>Convenience that does nothing when no StationAudio exists (e.g. in an empty test scene).</summary>
        public static void At(Sfx id, Vector3 pos, float volume = 1f, float pitch = 1f)
        {
            if (I) I.PlayAt(id, pos, volume, pitch);
        }

        public static void UI(Sfx id, float volume = 1f)
        {
            if (I) I.Play2D(id, volume);
        }
    }
}
