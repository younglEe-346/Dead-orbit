using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// A dead crew member's cracked tablet. Walk up to it and look at it: its screen wakes up and it plays a short
    /// radio-style voice log, once, from the tablet itself. It waits for the station computer (Guide) to finish talking.
    /// </summary>
    public class CrewLog : MonoBehaviour
    {
        public AudioClip clip;
        public GameObject screenOn;      // lit screen text, hidden until it is read
        public GameObject screenOff;     // dark cracked screen
        public Transform alsoLookAt;     // the body next to it: looking at it starts the log too
        public float range = 2.4f;
        public float lookAngle = 35f;

        AudioSource _src;
        bool _played, _pending;
        float _poll;

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0.7f;     // it comes from the tablet, but stays easy to hear
            _src.minDistance = 1.5f;
            _src.maxDistance = 12f;
            _src.rolloffMode = AudioRolloffMode.Linear;
            _src.volume = 1f;
            _src.priority = 10;
            Screen(false);
        }

        void Update()
        {
            if (_played) return;
            _poll -= Time.deltaTime;
            if (_poll > 0f) return;
            _poll = 0.2f;
            var cam = Camera.main;
            if (!cam) return;
            if (!_pending && (Looked(cam, transform.position) || (alsoLookAt && Looked(cam, alsoLookAt.position))))
            {
                _pending = true;
                Screen(true);
            }
            if (_pending && !(Guide.I && Guide.I.Speaking))
            {
                _played = true;
                if (clip) { _src.clip = clip; _src.Play(); }
                Debug.Log("[DeadOrbit] Crew log played: " + name);
            }
        }

        bool Looked(Camera cam, Vector3 p)
        {
            Vector3 to = p - cam.transform.position;
            return to.magnitude < range && Vector3.Angle(cam.transform.forward, to) < lookAngle;
        }

        void Screen(bool on)
        {
            if (screenOn) screenOn.SetActive(on);
            if (screenOff) screenOff.SetActive(!on);
        }
    }
}
