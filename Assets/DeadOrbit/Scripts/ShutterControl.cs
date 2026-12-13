using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>Button that opens the 7 Cupola shutters (needs power) and reveals Earth.</summary>
    public class ShutterControl : MonoBehaviour
    {
        public Transform[] shutters;
        public GameObject earth;
        public FigureScare figure;
        public TextMeshPro label;
        public float travel = 1.4f;
        bool _open, _moving;
        float _lastDeny;

        /// <summary>Presenter skip: opens the shutters.</summary>
        public void ForceOpen() { if (!_open && !_moving) StartCoroutine(Open()); }

        void Start()
        {
            var si = GetComponent<XRSimpleInteractable>();
            if (si) si.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Press(); });
            if (GameState.I) GameState.I.PowerChanged += OnPower;
            if (earth) earth.SetActive(false);
            Refresh();
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.PowerChanged -= OnPower;
        }

        void OnPower(bool on) { Refresh(); }

        void Press()
        {
            if (_open || _moving) return;
            if (!(GameState.I && GameState.I.PowerOn))
            {
                if (Time.time - _lastDeny > 1f)
                {
                    _lastDeny = Time.time;
                    StationAudio.At(Sfx.Beep, transform.position, 0.8f, 0.55f);
                }
                return;
            }
            StartCoroutine(Open());
        }

        IEnumerator Open()
        {
            _moving = true;
            StationAudio.At(Sfx.Clank, transform.position, 1f, 0.8f);
            yield return new WaitForSeconds(0.4f);
            StationAudio.At(Sfx.HatchHiss, transform.position, 1f, 0.8f);

            Vector3 centre = Vector3.zero;
            foreach (var s in shutters) centre += s.position;
            centre /= Mathf.Max(1, shutters.Length);

            var start = new Vector3[shutters.Length];
            var dir = new Vector3[shutters.Length];
            var scale0 = new Vector3[shutters.Length];
            for (int i = 0; i < shutters.Length; i++)
            {
                start[i] = shutters[i].position;
                scale0[i] = shutters[i].localScale;
                Vector3 d = shutters[i].position - centre;
                dir[i] = d.sqrMagnitude < 0.01f ? Vector3.up : d.normalized;
            }
            if (earth) earth.SetActive(true);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 3.5f;
                float e = Mathf.SmoothStep(0f, 1f, t);
                for (int i = 0; i < shutters.Length; i++)
                {
                    shutters[i].position = start[i] + dir[i] * travel * e;
                    bool middle = (start[i] - centre).sqrMagnitude < 0.01f;       // the centre blade folds away first
                    shutters[i].localScale = scale0[i] * Mathf.Lerp(1f, middle ? 0f : 0.05f, middle ? e * 2.5f : e);
                }
                yield return null;
            }
            foreach (var s in shutters) s.gameObject.SetActive(false);
            _open = true;
            _moving = false;
            StationAudio.UI(Sfx.Chime, 0.8f);
            if (GameState.I) GameState.I.MilestoneShutters();
            if (ScareDirector.I) ScareDirector.I.Creak();
            if (figure && figure.TryClaim()) StartCoroutine(figure.Play());
            Refresh();
        }

        void Refresh()
        {
            if (!label) return;
            bool power = GameState.I && GameState.I.PowerOn;
            if (_open) { label.text = "<size=130%>OPEN</size>"; label.color = new Color(0.4f, 1f, 0.6f); }
            else if (!power) { label.text = "NO POWER"; label.color = new Color(1f, 0.35f, 0.25f); }
            else { label.text = "PRESS"; label.color = new Color(1f, 0.8f, 0.3f); }
        }
    }
}
