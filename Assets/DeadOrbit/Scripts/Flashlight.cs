using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Grabbable flashlight. Trigger switches it on/off, the battery drains while it is on.
    /// The beam is a spot light WITHOUT shadows (the project allows no realtime shadows except the sun).
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Flashlight : MonoBehaviour
    {
        public static Flashlight Instance { get; private set; }

        public Light beam;
        [Range(0f, 1f)] public float battery = 1f;
        public float drainPerSecond = 1f / 300f;   // 5 minutes of light
        public float beamIntensity = 6f;

        public bool On { get; private set; }
        bool _dead;
        [Tooltip("Battery regained per second while the light is off.")]
        public float rechargePerSecond = 1f / 40f;
        bool _charged;

        XRGrabInteractable _grab;
        bool _triggerWas;
        float _lastToggle = -1f;

        void Awake()
        {
            Instance = this;
            _grab = GetComponent<XRGrabInteractable>();
            if (!beam) beam = GetComponentInChildren<Light>(true);
            SetOn(false, false);
        }

        void OnEnable()
        {
            _grab.selectEntered.AddListener(OnGrabbed);
            _grab.activated.AddListener(OnActivated);
        }

        void OnDisable()
        {
            _grab.selectEntered.RemoveListener(OnGrabbed);
            _grab.activated.RemoveListener(OnActivated);
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            if (GameState.I) GameState.I.FlashlightPicked();
        }

        void OnActivated(ActivateEventArgs args) { Toggle(); }

        public void Toggle()
        {
            if (_dead) return;
            if (Time.time - _lastToggle < 0.25f) return;   // the event and the polling below can both fire
            _lastToggle = Time.time;
            if (!On && battery <= 0f)
            {
                StationAudio.At(Sfx.Click, transform.position, 0.5f, 0.7f);
                return;
            }
            SetOn(!On, true);
        }

        void SetOn(bool on, bool sound)
        {
            On = on;
            if (beam) beam.enabled = on;
            if (sound) StationAudio.At(Sfx.Flashlight, transform.position, 0.8f);
        }

        void Update()
        {
            PollTrigger();
            bool power = GameState.I && GameState.I.PowerOn;
            if (power && !_charged)
            {
                // the station power is back: the light tops up once
                _charged = true;
                battery = 1f;
            }
            if (!On)
            {
                // switched off it slowly recovers, so a dead light is never the end of the run
                battery = Mathf.Min(1f, battery + rechargePerSecond * Time.deltaTime);
                return;
            }

            battery = Mathf.Max(0f, battery - drainPerSecond * (power ? 0.5f : 1f) * Time.deltaTime);
            if (battery <= 0f)
            {
                SetOn(false, true);
                return;
            }
            if (beam)
            {
                float k = battery < 0.15f ? (Random.value < 0.15f ? 0.2f : 0.7f) : 1f;
                beam.intensity = beamIntensity * k;
            }
        }

        /// <summary>The trigger of the hand that holds it also toggles the light (works even if the
        /// Activate action is not wired in the rig).</summary>
        void PollTrigger()
        {
            if (!_grab.isSelected) { _triggerWas = false; return; }
            var interactor = _grab.firstInteractorSelecting as Component;
            if (!interactor) return;
            bool left = interactor.transform.root.name.Length > 0 && InHierarchy(interactor.transform, "Left");
            var dev = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
            bool pressed;
            if (dev.isValid && dev.TryGetFeatureValue(CommonUsages.triggerButton, out pressed))
            {
                if (pressed && !_triggerWas) Toggle();
                _triggerWas = pressed;
            }
        }

        static bool InHierarchy(Transform t, string word)
        {
            while (t) { if (t.name.Contains(word)) return true; t = t.parent; }
            return false;
        }

        /// <summary>The blackout takes the torch too; afterwards it comes back on if it was on.</summary>
        bool _wasOn;
        public void Kill(bool dead)
        {
            if (dead) { _wasOn = On; SetOn(false, true); }
            else if (_wasOn) SetOn(true, true);
            _dead = dead;
        }

        public void Recharge(float amount) { battery = Mathf.Clamp01(battery + amount); }
    }
}
