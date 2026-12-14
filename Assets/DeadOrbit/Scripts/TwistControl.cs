using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// A wheel or crank you grab and turn (valve wheel, antenna crank). Either way works:
    /// move the hand round the axis like a steering wheel, or twist the wrist. Any direction counts.
    /// A ring around it fills up as you turn; ratchet clicks and small rumbles every 30 degrees.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class TwistControl : MonoBehaviour
    {
        public Transform spinner;                 // the part that turns
        public Vector3 localAxis = Vector3.forward;
        public float turnsNeeded = 2f;
        public Renderer progressRing;             // Icons ring quad: its _Fill shows the progress
        public bool requiresPower;
        public float clickPitch = 1f;

        public event Action Completed;
        public bool Done { get; private set; }
        public float Progress { get { return Mathf.Clamp01(_turned / (360f * turnsNeeded)); } }
        public bool Held { get { return _hand != null; } }

        Transform _hand;
        Vector3 _prevV;
        Quaternion _prevR;
        bool _hasPrev;
        float _turned, _nextClick = 30f, _lastDeny;
        MaterialPropertyBlock _mpb;

        void Start()
        {
            var si = GetComponent<XRSimpleInteractable>();
            si.selectEntered.AddListener(OnGrab);
            si.selectExited.AddListener(OnRelease);
            Paint();
        }

        void OnGrab(SelectEnterEventArgs a)
        {
            if (Done) return;
            if (requiresPower && !(GameState.I && GameState.I.PowerOn))
            {
                if (Time.time - _lastDeny > 1f) { _lastDeny = Time.time; StationAudio.At(Sfx.Beep, transform.position, 0.8f, 0.55f); }
                return;
            }
            _hand = a.interactorObject.transform;
            _hasPrev = false;
        }

        void OnRelease(SelectExitEventArgs a)
        {
            if (_hand == a.interactorObject.transform) _hand = null;
        }

        void Update()
        {
            // the ring draws on top of everything, the black screen included: hide it while the screen is faded
            if (progressRing) progressRing.forceRenderingOff = GameState.I && GameState.I.Teleporting;
            if (Done || !_hand || !spinner) return;
            Vector3 axis = spinner.TransformDirection(localAxis).normalized;
            Vector3 v = Vector3.ProjectOnPlane(_hand.position - spinner.position, axis);
            Quaternion r = _hand.rotation;
            if (_hasPrev)
            {
                // hand going round the axis
                float byPos = v.magnitude > 0.03f && _prevV.magnitude > 0.03f ? Vector3.SignedAngle(_prevV, v, axis) : 0f;
                // wrist twist around the axis
                float ang; Vector3 ax;
                (r * Quaternion.Inverse(_prevR)).ToAngleAxis(out ang, out ax);
                if (ang > 180f) ang -= 360f;
                float byRot = float.IsNaN(ax.x) ? 0f : ang * Vector3.Dot(ax.normalized, axis);
                float d = Mathf.Abs(byPos) > Mathf.Abs(byRot) ? byPos : byRot;
                d = Mathf.Clamp(d, -25f, 25f);   // ignore tracking jumps
                Turn(d);
            }
            _prevV = v;
            _prevR = r;
            _hasPrev = true;
        }

        void Turn(float d)
        {
            spinner.Rotate(localAxis, d, Space.Self);
            _turned += Mathf.Abs(d);
            if (_turned >= _nextClick)
            {
                _nextClick += 30f;
                StationAudio.At(Sfx.Click, spinner.position, 0.5f, clickPitch * UnityEngine.Random.Range(0.9f, 1.1f));
                Rumble(0.15f, 0.04f);
            }
            Paint();
            if (_turned >= 360f * turnsNeeded) Finish();
        }

        void Paint()
        {
            if (!progressRing) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            progressRing.GetPropertyBlock(_mpb);
            _mpb.SetFloat("_Fill", Progress);
            _mpb.SetColor("_Color", Done ? new Color(0.3f, 1f, 0.5f) : Color.Lerp(new Color(1f, 0.55f, 0.15f), new Color(0.3f, 1f, 0.5f), Progress));
            progressRing.SetPropertyBlock(_mpb);
        }

        void Finish()
        {
            if (Done) return;
            Done = true;
            _hand = null;
            Paint();
            StationAudio.At(Sfx.Clank, spinner.position, 0.9f, 0.9f);
            Rumble(0.5f, 0.25f);
            if (Completed != null) Completed();
        }

        /// <summary>Presenter / autopilot skip: spins it to the end over a couple of seconds.</summary>
        public void ForceComplete() { if (!Done) StartCoroutine(Spin()); }

        System.Collections.IEnumerator Spin()
        {
            while (!Done)
            {
                Turn(360f * turnsNeeded * Time.deltaTime / 2.5f);
                yield return null;
            }
        }

        static void Rumble(float amp, float sec)
        {
            foreach (var node in new[] { UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.XRNode.RightHand })
            {
                var dev = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
                if (dev.isValid) dev.SendHapticImpulse(0u, amp, sec);
            }
        }
    }
}
