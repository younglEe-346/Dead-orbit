using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit
{
    /// <summary>
    /// Medical kit: grab it and hold it against your chest. It hisses, the bad air leaves the lungs
    /// (CO2 back to normal on the wrist screen) and the kit is used up.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Medkit : MonoBehaviour
    {
        public float useDistance = 0.4f;
        public bool Used { get; private set; }

        XRGrabInteractable _grab;
        float _near;

        void Awake() { _grab = GetComponent<XRGrabInteractable>(); }

        void Update()
        {
            if (Used || !_grab.isSelected) { _near = 0f; return; }
            bool byHand = false;
            foreach (var it in _grab.interactorsSelecting) if (!(it is XRSocketInteractor)) byHand = true;
            var cam = Camera.main;
            if (!byHand || !cam) return;
            // chest: a little below the head
            Vector3 chest = cam.transform.position + Vector3.down * 0.3f;
            if ((transform.position - chest).magnitude < useDistance) _near += Time.deltaTime; else _near = 0f;
            if (_near > 0.4f) Use();
        }

        /// <summary>Uses the kit wherever it is (also the autopilot).</summary>
        public void Use()
        {
            if (Used) return;
            Used = true;
            StationAudio.At(Sfx.HatchHiss, transform.position, 0.6f, 1.8f);
            StationAudio.UI(Sfx.Success, 0.8f);
            foreach (var node in new[] { UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.XRNode.RightHand })
            {
                var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
                if (d.isValid) d.SendHapticImpulse(0u, 0.6f, 0.4f);
            }
            if (GameState.I) GameState.I.Heal();
            if (_grab.isSelected && _grab.interactionManager)
                _grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)_grab);
            gameObject.SetActive(false);
        }
    }
}
