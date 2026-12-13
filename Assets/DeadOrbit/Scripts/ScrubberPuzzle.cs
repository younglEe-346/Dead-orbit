using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit
{
    /// <summary>
    /// The CO2 scrubber console in Life Support. Needs station power and a fresh filter cartridge.
    /// When both are there, life support starts and the CO2 level falls.
    /// </summary>
    public class ScrubberPuzzle : MonoBehaviour
    {
        public XRSocketInteractor socket;
        public TextMeshPro label;
        bool _done;

        void Start()
        {
            if (socket) socket.selectEntered.AddListener(OnInserted);
            if (GameState.I) GameState.I.PowerChanged += OnPower;
            Refresh();
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.PowerChanged -= OnPower;
        }

        void OnPower(bool on) { Refresh(); }

        void OnInserted(SelectEnterEventArgs args)
        {
            bool ok = args.interactableObject.transform.GetComponent<FilterCartridge>() != null
                      && GameState.I && GameState.I.PowerOn;
            if (!ok)
            {
                args.manager.SelectExit(args.interactorObject, args.interactableObject);
                StationAudio.At(Sfx.Beep, transform.position, 0.8f, 0.55f);
                return;
            }
            Activate();
        }

        /// <summary>Presenter skip: starts life support without the cartridge.</summary>
        public void ForceComplete() { Activate(); }

        void Activate()
        {
            if (_done || !GameState.I) return;
            _done = true;
            StationAudio.At(Sfx.Clank, transform.position, 1f, 1.1f);
            StationAudio.UI(Sfx.Success, 0.9f);
            GameState.I.SetLifeSupport(true);
            GameState.I.SetObjective("Scrubber online, CO2 is falling. Open the Robotics hatch.");
            if (StationLights.I) StationLights.I.Flicker(0.8f);
            if (ScareDirector.I) ScareDirector.I.HullKnocks(2);
            Refresh();
        }

        void Refresh()
        {
            if (!label) return;
            if (_done) { label.text = "<size=130%>ON</size>"; label.color = new Color(0.4f, 1f, 0.6f); return; }
            bool power = GameState.I && GameState.I.PowerOn;
            label.text = power ? "FILTER" : "NO POWER";
            label.color = power ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.25f);
        }
    }
}
