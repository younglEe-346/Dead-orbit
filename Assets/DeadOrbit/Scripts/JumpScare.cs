using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit
{
    /// <summary>
    /// Scripted jump scares with the creature's face. Each fires once:
    ///  - the airlock hatch opens: the lights die... and it is standing in the doorway
    ///  - the power comes back: it is right behind you when you turn around
    ///  - you pick up the air filter: same, behind you
    ///  - the robotics hatch opens: it is in the doorway again
    ///  - it catches you: its face fills your view before the blackout
    /// Loud shriek + bang + full controller rumble. The camera is never moved (VR comfort).
    /// </summary>
    public class JumpScare : MonoBehaviour
    {
        public static JumpScare I { get; private set; }

        public GameObject face;              // the scare body, hidden by default
        public float headHeight = 1.7f;      // height of its eyes above its feet
        public Animator faceAnimator;        // rigged creature (optional): plays Lunge / Idle
        public float lungeTime = 0.70f;      // normalized start time in the Lunge clip (rising at you, arms spread)
        public float lungeSpeed = 0.35f;     // Lunge playback speed during a scare (it must not reach the leap)
        public float reach = 0f;             // how far its face sits in front of its feet
        public float lungeEnd = 0.77f;       // Lunge holds at this normalized time
        public LayerMask walls = 1;

        bool _busy, _airlockDone, _powerDone, _filterDone, _roboticsDone;
        HatchDoor _airlock, _robotics;

        void Awake()
        {
            I = this;
            if (face) face.SetActive(false);
        }

        void Start()
        {
            foreach (var h in FindObjectsByType<HatchDoor>(FindObjectsSortMode.None))
                if (h.requiresPower) _robotics = h; else _airlock = h;
            if (GameState.I) GameState.I.PowerChanged += OnPower;
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.PowerChanged -= OnPower;
        }

        void OnPower(bool on)
        {
            if (on && !_powerDone) { _powerDone = true; StartCoroutine(Behind(6f, 1.3f, 10f)); }
        }

        void Update()
        {
            HoldLunge();
            var gs = GameState.I;
            if (!gs || gs.Finished) return;
            if (!_airlockDone && _airlock && _airlock.IsOpen)
            {
                _airlockDone = true;
                StartCoroutine(InDoorway(_airlock));
            }
            if (!_roboticsDone && _robotics && _robotics.IsOpen)
            {
                _roboticsDone = true;
                StartCoroutine(InDoorway(_robotics));
            }
            if (!_filterDone && gs.PowerOn && !gs.LifeSupportOn)
            {
                var f = FindFirstObjectByType<FilterCartridge>();
                var g = f ? f.GetComponent<XRGrabInteractable>() : null;
                if (g && g.isSelected)
                {
                    bool hand = false;
                    foreach (var it in g.interactorsSelecting) if (!(it is XRSocketInteractor)) hand = true;
                    if (hand) { _filterDone = true; StartCoroutine(Behind(1.5f, 1.2f, 12f)); }
                }
            }
        }

        // ------------------------------------------------------------------ scares
        /// <summary>The hatch finishes opening, lights die, and the creature stands just beyond the doorway.</summary>
        IEnumerator InDoorway(HatchDoor hatch)
        {
            while (_busy) yield return null;
            _busy = true;
            yield return new WaitForSeconds(1.9f);   // the door slides up first
            var cam = Camera.main;
            if (!cam || !face) { _busy = false; yield break; }
            // the far side of the door is towards -X (the station runs along -X from the capsule)
            Vector3 feet = new Vector3(hatch.transform.position.x - 0.9f, 0f, hatch.transform.position.z);
            if (StationLights.I) StationLights.I.Blackout(1.6f);
            StationAudio.UI(Sfx.Static, 0.35f);
            yield return new WaitForSeconds(1.1f);
            yield return Reveal(feet, 0.7f);
            _busy = false;
        }

        /// <summary>Waits, puts the creature behind the player, and screams when they turn and see it.</summary>
        IEnumerator Behind(float delay, float dist, float timeout)
        {
            yield return new WaitForSeconds(delay);
            while (_busy) yield return null;
            var gs = GameState.I;
            var cam = Camera.main;
            if (!cam || !face || (gs && (gs.Teleporting || gs.Finished))) yield break;
            _busy = true;
            Vector3 eye = cam.transform.position;
            Vector3 back = -Flat(cam.transform.forward);
            Vector3 feet = Vector3.zero;
            bool found = false;
            // behind, or a little to either side if a wall is there
            foreach (float a in new[] { 0f, 35f, -35f, 70f, -70f })
            {
                Vector3 d = Quaternion.Euler(0f, a, 0f) * back;
                Vector3 p = eye + d * dist;
                if (!Physics.Linecast(eye, p + d * 0.3f, walls, QueryTriggerInteraction.Ignore))
                {
                    feet = new Vector3(p.x, 0f, p.z);
                    found = true;
                    break;
                }
            }
            if (!found) { _busy = false; yield break; }
            PlaceFacing(feet, eye);
            ShowFace("Idle", Random.value);
            StationAudio.At(Sfx.Breath, feet + Vector3.up * headHeight, 0.6f, 0.8f);
            float t = 0f;
            bool seen = false;
            while (t < timeout)
            {
                t += Time.deltaTime;
                eye = cam.transform.position;
                PlaceFacing(face.transform.position, eye);
                Vector3 to = face.transform.position + Vector3.up * headHeight - eye;
                if (Vector3.Angle(cam.transform.forward, to) < 42f) { seen = true; break; }
                yield return null;
            }
            if (seen)
            {
                // step back so its lunging face stops in front of the player, not inside their head
                if (faceAnimator)
                {
                    Vector3 np = Backed(face.transform.position, eye);
                    if (np != face.transform.position || reach <= IdleReach) { face.transform.position = np; PlayFace("Lunge", lungeTime); }
                }
                Scream(1f);
                yield return new WaitForSeconds(0.65f);
            }
            else StationAudio.At(Sfx.Whisper, face.transform.position + Vector3.up * headHeight, 0.9f, 0.85f);
            face.SetActive(false);
            if (StationLights.I) StationLights.I.Flicker(0.6f);
            _busy = false;
        }

        /// <summary>Called by the stalker when it reaches the player: its face, then the blackout.</summary>
        public IEnumerator CaughtFace()
        {
            var cam = Camera.main;
            if (!cam || !face) yield break;
            Vector3 eye = cam.transform.position;
            Vector3 f = Flat(cam.transform.forward);
            Vector3 feet = eye + f * (0.55f + reach);
            feet.y = 0f;
            PlaceFacing(feet, eye);
            ShowFace("Lunge", lungeTime);
            Scream(1f);
            yield return new WaitForSeconds(0.7f);
            face.SetActive(false);
        }

        IEnumerator Reveal(Vector3 feet, float hold)
        {
            var cam = Camera.main;
            if (faceAnimator) feet = Backed(feet, cam.transform.position);
            PlaceFacing(feet, cam.transform.position);
            ShowFace("Lunge", lungeTime);
            if (StationLights.I) StationLights.I.Flicker(hold + 0.3f);
            Scream(1f);
            yield return new WaitForSeconds(hold);
            face.SetActive(false);
            StationAudio.UI(Sfx.Bang, 0.6f);
        }

        const float IdleReach = 0.4f;   // its face is this far in front of its feet when it just stands (Idle)

        /// <summary>Feet pushed away from the player so the Lunge face lands where the Idle face was; unchanged if a wall is there.</summary>
        Vector3 Backed(Vector3 feet, Vector3 eye)
        {
            float back = reach - IdleReach;
            if (back <= 0f) return feet;
            Vector3 away = Flat(feet - eye);
            Vector3 np = feet + away * back;
            Vector3 head = new Vector3(np.x, eye.y, np.z);
            if (Physics.Linecast(new Vector3(feet.x, eye.y, feet.z), head + away * 0.3f, walls, QueryTriggerInteraction.Ignore)) return feet;
            return np;
        }

        void HoldLunge()
        {
            if (!faceAnimator || !faceAnimator.isActiveAndEnabled || faceAnimator.speed <= 0f) return;
            var s = faceAnimator.GetCurrentAnimatorStateInfo(0);
            if (s.IsName("Lunge") && s.normalizedTime >= lungeEnd) faceAnimator.speed = 0f;
        }

        void ShowFace(string state, float t)
        {
            face.SetActive(true);
            PlayFace(state, t);
        }

        void PlayFace(string state, float t)
        {
            if (!faceAnimator || !faceAnimator.isActiveAndEnabled) return;
            faceAnimator.speed = state == "Lunge" ? lungeSpeed : 1f;
            faceAnimator.Play(state, 0, t);
            faceAnimator.Update(0f);   // pose it this frame (it culls completely while unseen)
        }

        void PlaceFacing(Vector3 feet, Vector3 eye)
        {
            face.transform.position = feet;
            Vector3 to = Flat(eye - feet);
            face.transform.rotation = Quaternion.LookRotation(to);
        }

        static void Scream(float amp)
        {
            StationAudio.UI(Sfx.Shriek, 1f);
            StationAudio.UI(Sfx.Bang, 1f);
            StationAudio.UI(Sfx.Stinger, 1f);
            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                var d = InputDevices.GetDeviceAtXRNode(node);
                if (d.isValid) d.SendHapticImpulse(0u, amp, 0.6f);
            }
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }
    }
}
