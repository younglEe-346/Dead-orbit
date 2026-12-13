using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace DeadOrbit
{
    /// <summary>
    /// Pneumatic rivet gun from the maintenance locker. Grab it, pull the trigger: a glowing rivet
    /// flies along the barrel. Three hits drive the stalker away. Locked in the locker until the code is entered.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class RivetGun : MonoBehaviour
    {
        public Transform muzzle;
        public LineRenderer tracer;
        public Renderer chargeLamp;
        public float cooldown = 0.4f;
        public float range = 30f;

        XRGrabInteractable _grab;
        float _last = -9f, _lastPoll;
        bool _triggerWas;
        MaterialPropertyBlock _mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _mpb = new MaterialPropertyBlock();
            if (tracer) tracer.enabled = false;
        }

        void OnEnable() { _grab.activated.AddListener(OnActivated); }
        void OnDisable() { _grab.activated.RemoveListener(OnActivated); }
        void OnActivated(ActivateEventArgs a) { Fire(); }

        /// <summary>The locker calls this when it opens.</summary>
        public void SetLocked(bool locked)
        {
            if (!_grab) _grab = GetComponent<XRGrabInteractable>();
            _grab.enabled = !locked;
        }

        void Update()
        {
            PollTrigger();
            float since = Time.time - _last;
            if (tracer && tracer.enabled && since > 0.06f) tracer.enabled = false;
            if (chargeLamp)
            {
                // the lamp dims after a shot and comes back when the gun is ready again
                float k = Mathf.Clamp01(since / cooldown);
                chargeLamp.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColor, Color.Lerp(new Color(0.4f, 0.05f, 0.02f), new Color(1f, 0.55f, 0.1f), k));
                chargeLamp.SetPropertyBlock(_mpb);
            }
        }

        public void Fire()
        {
            if (Time.time - _last < cooldown) return;
            _last = Time.time;
            Transform m = muzzle ? muzzle : transform;
            Vector3 from = m.position, dir = m.forward;
            Vector3 end = from + dir * range;
            RaycastHit hit;
            if (Physics.Raycast(from + dir * 0.02f, dir, out hit, range, ~0, QueryTriggerInteraction.Collide))
            {
                end = hit.point;
                var st = hit.collider.GetComponentInParent<Stalker>();
                if (st) st.Hit(hit.point);
                else if (!hit.collider.isTrigger) StationAudio.At(Sfx.Click, hit.point, 0.7f, 1.6f);   // rivet on metal
            }
            if (tracer)
            {
                tracer.enabled = true;
                tracer.SetPosition(0, from);
                tracer.SetPosition(1, end);
            }
            StationAudio.At(Sfx.Rivet, from, 1f, Random.Range(0.95f, 1.05f));
            Haptic(0.9f, 0.12f);
        }

        void PollTrigger()
        {
            if (!_grab.isSelected) { _triggerWas = false; return; }
            var dev = HoldingDevice();
            bool pressed;
            if (dev.isValid && dev.TryGetFeatureValue(CommonUsages.triggerButton, out pressed))
            {
                if (pressed && !_triggerWas) Fire();
                _triggerWas = pressed;
            }
        }

        InputDevice HoldingDevice()
        {
            var interactor = _grab.firstInteractorSelecting as Component;
            if (!interactor) return default(InputDevice);
            bool left = false;
            for (var t = interactor.transform; t; t = t.parent) if (t.name.Contains("Left")) { left = true; break; }
            return InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
        }

        void Haptic(float amp, float sec)
        {
            var dev = HoldingDevice();
            if (dev.isValid) dev.SendHapticImpulse(0u, amp, sec);
        }
    }
}
