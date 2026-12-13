using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Robotic arm console. Three buttons must be pressed in the order shown on the screen
    /// to release the capsule clamps. A wrong press resets the sequence. Needs station power.
    /// </summary>
    public class ArmConsole : MonoBehaviour
    {
        public XRSimpleInteractable[] buttons;
        public Renderer[] lamps;
        public TextMeshPro label;
        public int[] sequence = { 1, 2, 0 };

        int _progress;
        bool _done;
        float _lastDeny;

        void Start()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int k = i;
                if (buttons[i]) buttons[i].selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Press(k); });
            }
            if (GameState.I) GameState.I.PowerChanged += OnPower;
            Refresh();
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.PowerChanged -= OnPower;
        }

        void OnPower(bool on) { Refresh(); }

        void Press(int i)
        {
            if (_done) return;
            Vector3 pos = buttons[i].transform.position;
            if (!(GameState.I && GameState.I.PowerOn))
            {
                if (Time.time - _lastDeny > 1f)
                {
                    _lastDeny = Time.time;
                    StationAudio.At(Sfx.Beep, pos, 0.8f, 0.55f);
                }
                return;
            }
            if (i == sequence[_progress])
            {
                _progress++;
                StationAudio.At(Sfx.Click, pos, 1f, 1f + 0.15f * _progress);
                if (_progress >= sequence.Length) { Complete(); return; }
            }
            else
            {
                _progress = 0;
                StationAudio.At(Sfx.Fail, pos, 0.7f, 1f);
            }
            Refresh();
        }

        /// <summary>Presenter skip: releases the clamps without the sequence.</summary>
        public void ForceComplete() { if (!_done) Complete(); }

        void Complete()
        {
            _done = true;
            StationAudio.UI(Sfx.Success, 0.9f);
            StationAudio.At(Sfx.Clank, transform.position, 1f, 0.7f);
            if (GameState.I) GameState.I.MilestoneClamps();
            if (ScareDirector.I) ScareDirector.I.HullKnocks(3);
            Refresh();
        }

        void Refresh()
        {
            bool power = GameState.I && GameState.I.PowerOn;
            if (label)
            {
                if (_done) { label.text = "<size=130%>DONE</size>"; label.color = new Color(0.4f, 1f, 0.6f); }
                else if (!power) { label.text = "NO POWER"; label.color = new Color(1f, 0.35f, 0.25f); }
                else
                {
                    label.text = "<size=130%>" + (sequence[0] + 1) + " > " + (sequence[1] + 1) + " > " + (sequence[2] + 1) + "</size>";
                    label.color = new Color(1f, 0.8f, 0.3f);
                }
            }
            for (int i = 0; i < lamps.Length; i++)
            {
                if (!lamps[i]) continue;
                bool lit = _done;
                for (int k = 0; k < _progress && !lit; k++) if (sequence[k] == i) lit = true;
                var c = lit ? new Color(0.2f, 1f, 0.35f) : new Color(0.5f, 0.06f, 0.04f);
                lamps[i].material.SetColor("_BaseColor", c);
                lamps[i].material.SetColor("_EmissionColor", c * (lit ? 1.6f : 0.5f));
            }
        }
    }
}
