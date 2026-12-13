using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit
{
    /// <summary>
    /// Three sockets on the power console. When all three hold a power cell the station power comes back:
    /// the lights change from red emergency to warm white, the hum starts, and the objective advances.
    /// Each cell makes something knock on the hull.
    /// </summary>
    public class PowerCellPuzzle : MonoBehaviour
    {
        public XRSocketInteractor[] sockets;
        public TextMeshPro label;
        bool _done;
        /// <summary>How many cells are in the sockets right now.</summary>
        public int Inserted { get { return _done ? sockets.Length : Count(); } }

        /// <summary>Presenter skip: restores power without the cells.</summary>
        public void ForceComplete() { if (!_done) Restore(); }

        void Start()
        {
            foreach (var s in sockets)
            {
                if (!s) continue;
                s.selectEntered.AddListener(OnInserted);
                s.selectExited.AddListener(OnRemoved);
            }
            Refresh();
        }

        void OnInserted(SelectEnterEventArgs args)
        {
            if (!args.interactableObject.transform.GetComponent<PowerCell>())
            {
                // only power cells fit: push anything else back out
                args.manager.SelectExit(args.interactorObject, args.interactableObject);
                StationAudio.At(Sfx.Click, args.interactorObject.transform.position, 0.6f, 0.6f);
                return;
            }
            StationAudio.At(Sfx.Clank, args.interactorObject.transform.position, 0.9f, 1.3f);
            int n = Count();
            Refresh();
            if (n < sockets.Length)
            {
                if (ScareDirector.I) ScareDirector.I.HullKnocks(n);
            }
            else if (!_done) Restore();
        }

        void OnRemoved(SelectExitEventArgs args) { Refresh(); }

        int Count()
        {
            int n = 0;
            foreach (var s in sockets)
                if (s && s.hasSelection && s.firstInteractableSelected.transform.GetComponent<PowerCell>()) n++;
            return n;
        }

        void Refresh()
        {
            int n = _done ? sockets.Length : Count();
            if (label) label.text = "<size=160%>" + n + " / " + sockets.Length + "</size>";
            if (!_done && GameState.I && GameState.I.Started)
                GameState.I.SetObjective("Find 3 power cells and restore power (" + n + "/" + sockets.Length + ")");
        }

        void Restore()
        {
            _done = true;
            if (label) label.text = "<size=160%>ON</size>";
            StationAudio.UI(Sfx.PowerUp, 1f);
            if (GameState.I)
            {
                GameState.I.SetPower(true);
                GameState.I.SetObjective("Power restored. Find a CO2 filter cartridge (Crew quarters) for the scrubber");
            }
            if (StationLights.I) StationLights.I.Flicker(1.5f);
            if (ScareDirector.I) ScareDirector.I.HullKnocks(3);
        }
    }
}
