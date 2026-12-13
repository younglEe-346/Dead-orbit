using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Info panels are completely hidden until the player asks for them. From afar only a small pulsing "read" icon (the
    /// beacon) shows. The panel unfolds when the player walks up to it, or when they press the beacon (that pins it open
    /// until they walk off). It folds away again when they leave. No text is ever visible unprompted.
    /// </summary>
    public class PanelReveal : MonoBehaviour
    {
        public float revealDistance = 1.5f;
        public float hideDistance = 2.3f;

        Transform[] _kids;
        Vector3[] _scales;
        Transform _beacon;
        Renderer _beaconIcon;
        float _open, _timer;
        bool _near, _pinned;

        void Start()
        {
            var list = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in transform) list.Add(t);
            _kids = list.ToArray();
            _scales = new Vector3[_kids.Length];
            for (int i = 0; i < _kids.Length; i++) _scales[i] = _kids[i].localScale;
            BuildBeacon();
            Apply();
        }

        void BuildBeacon()
        {
            Vector3 centre = Vector3.zero;
            var glass = transform.Find("Glass");
            if (glass) centre = glass.localPosition;
            var go = new GameObject("Beacon");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(centre.x, centre.y, -0.01f);
            _beacon = go.transform;
            _beaconIcon = Icons.Make("Icon", go.transform, Vector3.zero, 0.26f, 2, new Color(0.35f, 0.85f, 1f), Color.clear,
                                     Resources.Load<Texture2D>("DO_Icons"), Icons.Eye);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(0.32f, 0.32f, 0.25f);
            var si = go.AddComponent<XRSimpleInteractable>();
            si.selectEntered.AddListener(delegate (SelectEnterEventArgs a)
            {
                _pinned = !_pinned;
                StationAudio.At(Sfx.Click, transform.position, 0.6f, _pinned ? 1.4f : 1f);
            });
        }

        void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer <= 0f)
            {
                _timer = 0.15f;
                var cam = Camera.main;
                if (cam)
                {
                    Vector3 d = cam.transform.position - transform.position; d.y = 0f;
                    float m = d.magnitude;
                    if (m > hideDistance) _pinned = false;   // walking away closes a pinned panel
                    // only from the front half of the panel: a panel on the other side of a wall stays shut
                    bool front = Vector3.Dot(-transform.forward, d.normalized) > 0.1f;
                    if (_near) _near = m < hideDistance && front; else _near = m < revealDistance && front;
                }
            }
            float target = (_near || _pinned) ? 1f : 0f;
            if (_beaconIcon)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 3f);
                _beacon.localScale = Vector3.one * pulse * (1f - _open);
            }
            if (Mathf.Approximately(_open, target)) return;
            _open = Mathf.MoveTowards(_open, target, Time.unscaledDeltaTime * 3f);
            Apply();
        }

        void Apply()
        {
            float k = Mathf.SmoothStep(0f, 1f, _open);
            for (int i = 0; i < _kids.Length; i++)
            {
                var t = _kids[i];
                if (!t || t == _beacon) continue;
                t.gameObject.SetActive(k > 0.01f);
                t.localScale = new Vector3(_scales[i].x, _scales[i].y * k, _scales[i].z);
            }
        }
    }
}
