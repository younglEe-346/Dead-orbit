using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// A sliding bulkhead hatch. Grab or poke the handle to open it (it stays open).
    /// With requiresPower it refuses until the station power is back.
    /// Opening it also moves the soft-fail checkpoint to the far side.
    /// </summary>
    public class HatchDoor : MonoBehaviour
    {
        public Transform door;
        public Collider blocker;
        public TextMeshPro label;
        public bool requiresPower;
        [Tooltip("Optional: the hatch also stays locked until this fuse box is full.")]
        public FuseBox fuseBox;
        public float slideDistance = 2.2f;
        public Vector3 checkpointPos;
        public float checkpointYaw = 270f;
        public string lockedText = "NO POWER";
        public string closedText = "PULL";
        public string openText = "OPEN";
        public string objectiveOnOpen = "";
        [Header("Effects")]
        public ParticleSystem[] steam;      // bursts of vented air on both sides when the seal breaks
        public Renderer[] strips;           // red door lights, turn green once open

        bool _open, _moving;
        float _lastDeny;

        public bool IsOpen { get { return _open || _moving; } }
        bool Locked { get { return (requiresPower && !(GameState.I && GameState.I.PowerOn)) || (fuseBox && !fuseBox.Done); } }
        /// <summary>The fuse box calls this when it is full, so the sign changes.</summary>
        public void Refresh() { RefreshLabel(); }

        /// <summary>Presenter skip: opens the hatch even without power.</summary>
        public void ForceOpen() { if (!_open && !_moving) StartCoroutine(Open()); }

        void Start()
        {
            var si = GetComponent<XRSimpleInteractable>();
            if (si) si.selectEntered.AddListener(OnSelect);
            if (GameState.I) GameState.I.PowerChanged += OnPower;
            RefreshLabel();
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.PowerChanged -= OnPower;
        }

        void OnPower(bool on) { RefreshLabel(); }

        void RefreshLabel()
        {
            if (!label) return;
            bool locked = Locked;
            label.text = _open ? openText : (locked ? lockedText : closedText);
            label.color = _open ? new Color(0.4f, 1f, 0.6f) : (locked ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.8f, 0.3f));
        }

        void OnSelect(SelectEnterEventArgs args)
        {
            if (_open || _moving) return;
            if (Locked)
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
            StationAudio.At(Sfx.Alarm, transform.position + Vector3.up * 2f, 0.35f, 1.4f);
            Rumble(0.4f, 0.2f);
            yield return new WaitForSeconds(0.35f);
            // the seal breaks: a loud hiss and a burst of vented air
            StationAudio.At(Sfx.HatchHiss, transform.position, 1f, 0.85f);
            StationAudio.At(Sfx.HatchHiss, transform.position + Vector3.up * 1.8f, 0.8f, 1.15f);
            if (steam != null) foreach (var p in steam) if (p) p.Play();
            Rumble(0.6f, 0.35f);
            Vector3 a = door.localPosition;
            Vector3 b = a + Vector3.up * slideDistance;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1.6f;
                door.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            if (blocker) blocker.enabled = false;
            StationAudio.At(Sfx.Clank, transform.position + Vector3.up * 2.2f, 0.9f, 0.6f);
            if (strips != null)
                foreach (var r in strips)
                {
                    if (!r) continue;
                    var mpb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(mpb);
                    var g = new Color(0.15f, 1f, 0.35f);
                    mpb.SetColor("_BaseColor", g);
                    mpb.SetColor("_EmissionColor", g * 2f);
                    r.SetPropertyBlock(mpb);
                }
            _open = true;
            _moving = false;
            RefreshLabel();
            if (GameState.I)
            {
                GameState.I.SetCheckpoint(checkpointPos, checkpointYaw);
                if (!string.IsNullOrEmpty(objectiveOnOpen)) GameState.I.SetObjective(objectiveOnOpen);
            }
            if (ScareDirector.I) ScareDirector.I.HullKnocks(1);
        }

        static void Rumble(float amp, float sec)
        {
            foreach (var node in new[] { UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.XRNode.RightHand })
            {
                var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
                if (d.isValid) d.SendHapticImpulse(0u, amp, sec);
            }
        }
    }
}
