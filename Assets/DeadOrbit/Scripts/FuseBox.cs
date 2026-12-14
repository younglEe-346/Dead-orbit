using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit
{
    /// <summary>
    /// Breaker box next to the Robotics hatch: three fuse slots. Each slot lights green when a fuse is in;
    /// with all three the hatch gets power. Only fuses fit.
    /// </summary>
    public class FuseBox : MonoBehaviour
    {
        public XRSocketInteractor[] sockets;
        public Renderer[] slotLights;
        public TextMeshPro label;
        public HatchDoor hatch;
        public bool Done { get; private set; }
        public int Inserted { get { return Done ? sockets.Length : Count(); } }

        MaterialPropertyBlock _mpb;

        void Start()
        {
            foreach (var s in sockets)
            {
                if (!s) continue;
                s.selectEntered.AddListener(OnInserted);
                s.selectExited.AddListener(delegate { Refresh(); });
            }
            Refresh();
        }

        void OnInserted(SelectEnterEventArgs a)
        {
            if (!a.interactableObject.transform.GetComponent<Fuse>())
            {
                a.manager.SelectExit(a.interactorObject, a.interactableObject);
                StationAudio.At(Sfx.Click, a.interactorObject.transform.position, 0.6f, 0.6f);
                return;
            }
            StationAudio.At(Sfx.Clank, a.interactorObject.transform.position, 0.8f, 1.6f);
            StationAudio.At(Sfx.Spark, a.interactorObject.transform.position, 0.5f, 1.3f);
            Refresh();
            if (!Done && Count() >= sockets.Length) Complete();
        }

        int Count()
        {
            int n = 0;
            foreach (var s in sockets)
                if (s && s.hasSelection && s.firstInteractableSelected.transform.GetComponent<Fuse>()) n++;
            return n;
        }

        void Refresh()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < slotLights.Length && i < sockets.Length; i++)
            {
                if (!slotLights[i]) continue;
                bool on = Done || (sockets[i] && sockets[i].hasSelection);
                Color c = on ? new Color(0.2f, 1f, 0.4f) : new Color(1f, 0.15f, 0.08f);
                _mpb.SetColor("_BaseColor", c);
                _mpb.SetColor("_EmissionColor", c * 2.2f);
                slotLights[i].SetPropertyBlock(_mpb);
            }
            if (label) { label.text = Done ? "POWER ON" : "FUSES HERE  " + Inserted + " / " + sockets.Length; label.color = Done ? new Color(0.4f, 1f, 0.6f) : new Color(1f, 0.8f, 0.3f); }
        }

        void Complete()
        {
            Done = true;
            Refresh();
            StationAudio.UI(Sfx.PowerUp, 0.8f);
            if (StationLights.I) StationLights.I.Flicker(0.8f);
            if (GameState.I) GameState.I.SetFusesDone();
            if (hatch) hatch.Refresh();
        }

        /// <summary>Presenter / autopilot skip.</summary>
        public void ForceComplete() { if (!Done) Complete(); }
    }
}
