using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Launch panel in the capsule (it replaced the undock quiz: players asked for something physical, not text).
    /// Unlocks once the clamps are released, the shutters are open and Mission Control has answered.
    /// Flip the three switches (each lights green), then pull the big red lever: countdown, undock, ending.
    /// The class keeps its old name so the ending, the guide and the autopilot still find it.
    /// </summary>
    public class QuizConsole : MonoBehaviour
    {
        [Header("Launch panel")]
        public XRSimpleInteractable[] answerButtons;   // the three switches
        public Transform[] switchArms;                 // the part of each switch that flips
        public Renderer[] switchLights;
        public XRSimpleInteractable lever;
        public Transform leverPivot;
        public Renderer leverLight;
        [Header("Screen")]
        public TextMeshPro question;                   // big screen text (the ending writes here too)
        public TextMeshPro status;
        public TextMeshPro[] answerLabels;             // unused, kept for old scenes

        bool[] _on;
        bool _locked = true, _ended, _pulling;
        MaterialPropertyBlock _mpb;

        public int SwitchesOn { get { int n = 0; if (_on != null) foreach (var b in _on) if (b) n++; return n; } }
        public bool Ready { get { return GameState.I && GameState.I.ClampsReleased && GameState.I.ShuttersOpen && (GameState.I.CommsDone || !FindFirstObjectByType<AntennaCrank>()); } }

        void Start()
        {
            _on = new bool[answerButtons != null ? answerButtons.Length : 0];
            for (int i = 0; i < _on.Length; i++)
            {
                int k = i;
                if (answerButtons[i]) answerButtons[i].selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Flip(k); });
            }
            if (lever) lever.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Pull(); });
            ShowScreen();
            Paint();
        }

        void Update()
        {
            if (_ended) return;
            if (_locked && Ready) { _locked = false; ShowScreen(); StationAudio.UI(Sfx.Chime, 0.8f); }
            Paint();
        }

        void ShowScreen()
        {
            if (!question) return;
            if (_locked) { question.text = "<size=140%>NO SIGNAL</size>"; question.color = new Color(1f, 0.35f, 0.25f); }
            else if (SwitchesOn < _on.Length) { question.text = "<size=140%>" + SwitchesOn + " / " + _on.Length + "</size>"; question.color = new Color(1f, 0.8f, 0.3f); }
            else { question.text = "<size=140%>PULL</size>"; question.color = new Color(1f, 0.3f, 0.2f); }
            if (status) status.text = "";
        }

        void Flip(int i)
        {
            if (_ended || i < 0 || i >= _on.Length) return;
            Vector3 p = answerButtons[i].transform.position;
            if (_locked) { StationAudio.At(Sfx.Beep, p, 0.8f, 0.55f); return; }
            if (_on[i]) return;
            _on[i] = true;
            if (switchArms != null && i < switchArms.Length && switchArms[i]) switchArms[i].localRotation = Quaternion.Euler(-40f, 0f, 0f);
            StationAudio.At(Sfx.Click, p, 0.9f, 0.8f);
            StationAudio.At(Sfx.Beep, p, 0.5f, 1.3f + 0.15f * SwitchesOn);
            ShowScreen();
            if (SwitchesOn == _on.Length) { StationAudio.UI(Sfx.Alarm, 0.35f); if (!lever) StartCoroutine(PullRoutine()); }
        }

        void Paint()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            if (switchLights != null)
                for (int i = 0; i < switchLights.Length; i++)
                {
                    if (!switchLights[i]) continue;
                    bool on = _on != null && i < _on.Length && _on[i];
                    Color c = on ? new Color(0.2f, 1f, 0.4f) : (_locked ? new Color(0.25f, 0.05f, 0.03f) : new Color(1f, 0.6f, 0.1f) * (0.6f + 0.4f * Mathf.Sin(Time.time * 5f)));
                    _mpb.SetColor("_BaseColor", c);
                    _mpb.SetColor("_EmissionColor", c * 2f);
                    switchLights[i].SetPropertyBlock(_mpb);
                }
            if (leverLight)
            {
                bool armed = !_locked && SwitchesOn == _on.Length;
                Color c = _ended ? new Color(0.2f, 1f, 0.4f) : (armed ? new Color(1f, 0.1f, 0.05f) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.time * 4f))) : new Color(0.2f, 0.03f, 0.02f));
                _mpb.SetColor("_BaseColor", c);
                _mpb.SetColor("_EmissionColor", c * 2.5f);
                leverLight.SetPropertyBlock(_mpb);
            }
        }

        void Pull()
        {
            if (_ended || _pulling) return;
            Vector3 p = lever.transform.position;
            if (_locked || SwitchesOn < _on.Length) { StationAudio.At(Sfx.Beep, p, 0.8f, 0.55f); return; }
            StartCoroutine(PullRoutine());
        }

        IEnumerator PullRoutine()
        {
            _pulling = true;
            StationAudio.At(Sfx.Clank, lever ? lever.transform.position : transform.position, 1f, 0.7f);
            if (leverPivot)
            {
                Quaternion a = leverPivot.localRotation, b = a * Quaternion.Euler(70f, 0f, 0f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { leverPivot.localRotation = Quaternion.Slerp(a, b, t); yield return null; }
                leverPivot.localRotation = b;
            }
            for (int n = 3; n >= 1; n--)
            {
                if (question) { question.text = "<size=200%>" + n + "</size>"; question.color = Color.white; }
                StationAudio.UI(Sfx.Beep, 0.9f);
                yield return new WaitForSeconds(1f);
            }
            StartCoroutine(Ending());
        }

        /// <summary>Autopilot: flips every switch (works only once unlocked).</summary>
        public void FlipAll() { for (int i = 0; i < _on.Length; i++) Flip(i); }
        /// <summary>Autopilot: pulls the lever.</summary>
        public void PullLever() { Pull(); }

        /// <summary>Presenter skip: runs the ending.</summary>
        public void ForceFinish() { if (!_ended && !_pulling) StartCoroutine(Ending()); }

        IEnumerator Ending()
        {
            _ended = true;
            if (question) { question.text = "UNDOCKING"; question.color = new Color(0.85f, 0.95f, 1f); }
            if (status) status.text = "";
            if (GameState.I) GameState.I.Finish();
            StationAudio.UI(Sfx.Alarm, 0.5f);
            if (EndingSequence.I) { yield return EndingSequence.I.Play(question); yield break; }

            // fallback when the ending set is missing: the old short ending
            Vector3 p = transform.position;
            yield return new WaitForSeconds(5f);
            StationAudio.At(Sfx.Clank, p, 1f, 0.6f);
            StationAudio.At(Sfx.HatchHiss, p, 1f, 1f);
            if (StationLights.I) StationLights.I.Flicker(2f);
            if (question) question.text = "UNDOCKED\n<size=70%>You made it home.</size>";
            yield return new WaitForSeconds(9f);
            if (StationLights.I) StationLights.I.Blackout(4f);
            yield return new WaitForSeconds(2f);
            StationAudio.At(Sfx.TripleKnock, p, 1f, 0.9f);
            yield return new WaitForSeconds(2.5f);
            if (question) { question.text = "The knocking came from inside."; question.color = new Color(1f, 0.3f, 0.2f); }
        }
    }
}
