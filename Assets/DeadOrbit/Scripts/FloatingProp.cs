using UnityEngine;

namespace DeadOrbit
{
    /// <summary>Zero-gravity prop: drifts slowly, tumbles gently and makes a soft bump when it hits a wall.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FloatingProp : MonoBehaviour
    {
        public float drift = 0.06f;
        public float spin = 0.35f;
        Rigidbody _rb;
        float _lastBump;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.linearDamping = 0.15f;
            _rb.angularDamping = 0.3f;
        }

        void Start()
        {
            if (_rb.isKinematic) return;
            _rb.linearVelocity = Random.insideUnitSphere * drift;
            _rb.angularVelocity = Random.insideUnitSphere * spin;
        }

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v < 0.25f || Time.time - _lastBump < 0.2f) return;
            _lastBump = Time.time;
            StationAudio.At(Sfx.Bump, transform.position, Mathf.Clamp01(v * 0.6f), Random.Range(0.85f, 1.15f));
        }
    }
}
