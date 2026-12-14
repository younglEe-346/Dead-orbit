using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using InputDevice = UnityEngine.XR.InputDevice;

namespace DeadOrbit
{
    /// <summary>
    /// The way home, played after the undock checklist:
    ///  1. the capsule hatch seals, countdown, clamps let go
    ///  2. (fade) you sit in the capsule cockpit and watch the dark station drift away, engine burn
    ///  3. (fade) re-entry: the Earth fills the window, plasma glows over the glass, everything shakes (haptics)
    ///  4. (fade to white) WELCOME HOME, credits... and a knock from inside the capsule.
    /// Comfort: the player is never turned; the cockpit moves slowly in a straight line, with its frame around them.
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        public static EndingSequence I { get; private set; }

        [Header("Station")]
        public Transform capsuleDoor;
        public float doorDrop = 2.3f;
        public GameObject dockedCapsule;    // the station's capsule module, hidden once we have left in it

        [Header("Cockpit set")]
        public Transform cockpit;
        public Transform seatAnchor;        // floor point where the player stands, forward = window
        public Transform departPose;        // cockpit pose looking back at the station
        public Transform reentryPose;       // cockpit pose high above the Earth, window towards the horizon
        public Transform orbitPose;         // higher and calmer: the coast in orbit before re-entry
        public AudioClip orbitVoice, splashVoice;   // Mission Control lines
        public GameObject stationExterior;  // the station seen from outside, only while drifting away
        public Renderer plasma;             // additive glow over the window
        public Renderer[] cabinLights;      // unlit strips tinted by the engine / re-entry
        public TextMeshPro consoleText;

        [Header("End card")]
        public Transform endCardAnchor;
        public GameObject endCard;
        public TextMeshPro twistText;
        public GameObject playAgain;

        bool _running;
        Color _cabinBase = new Color(0.55f, 0.75f, 1f);
        MaterialPropertyBlock _mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            I = this;
            _mpb = new MaterialPropertyBlock();
            if (cockpit) cockpit.gameObject.SetActive(false);
            if (endCard) endCard.SetActive(false);
            if (playAgain) playAgain.SetActive(false);
        }

        void Start()
        {
            var pa = playAgain ? playAgain.GetComponent<XRSimpleInteractable>() : null;
            if (pa) pa.selectEntered.AddListener(delegate (SelectEnterEventArgs a)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        public IEnumerator Play(TextMeshPro screen)
        {
            if (_running) yield break;
            _running = true;
            var rig = FindFirstObjectByType<XROrigin>();
            var fader = FindFirstObjectByType<FadeScreen>(FindObjectsInactive.Include);

            // ---- 1. seal the hatch and count down
            if (capsuleDoor)
            {
                StationAudio.At(Sfx.HatchHiss, capsuleDoor.position, 1f, 0.9f);
                Vector3 a = capsuleDoor.position, b = a - Vector3.up * doorDrop;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 1.8f)
                {
                    capsuleDoor.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
                    yield return null;
                }
                capsuleDoor.position = b;
                StationAudio.At(Sfx.Clank, capsuleDoor.position, 1f, 0.7f);
            }
            for (int s = 5; s > 0; s--)
            {
                if (screen) screen.text = "HATCH SEALED\n<size=60%>UNDOCKING IN</size>\n<size=200%>" + s + "</size>";
                StationAudio.UI(Sfx.Beep, 0.5f);
                yield return new WaitForSeconds(1f);
            }
            if (screen) screen.text = "UNDOCKING";
            StationAudio.UI(Sfx.Bang, 0.9f);
            StationAudio.UI(Sfx.Clank, 0.8f);
            if (StationLights.I) StationLights.I.Flicker(1.2f);
            Rumble(0.7f, 0.5f);
            yield return new WaitForSeconds(1.2f);

            // ---- 2. cockpit, drift away from the station
            yield return Fade(fader, Color.black, 0f, 1f, 1.2f);
            if (!cockpit || !rig) { yield return EndCard(rig, fader, Color.black); yield break; }
            FreezePlayer(rig);
            cockpit.gameObject.SetActive(true);
            if (dockedCapsule) dockedCapsule.SetActive(false);
            // the cockpit is not lit by the station's red emergency probes: cool cabin light instead
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
            sh.AddAmbientLight(new Color(0.55f, 0.6f, 0.7f));
            RenderSettings.ambientProbe = sh;
            // the station's light probes are red and far away: give the cockpit its own cool cabin light
            var shBlock = new MaterialPropertyBlock();
            shBlock.CopySHCoefficientArraysFrom(new[] { sh });
            foreach (var r in cockpit.GetComponentsInChildren<Renderer>(true))
            {
                if (r == plasma || System.Array.IndexOf(cabinLights, r) >= 0) continue;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.CustomProvided;
                r.SetPropertyBlock(shBlock);
            }
            if (stationExterior)
            {
                stationExterior.SetActive(true);
                foreach (var r in stationExterior.GetComponentsInChildren<Renderer>(true))
                {
                    r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.CustomProvided;
                    r.SetPropertyBlock(shBlock);
                }
            }
            Place(cockpit, departPose);
            Seat(rig);
            var engine = Loop(Sfx.Engine);
            var roar = Loop(Sfx.Reentry);
            SetCabin(_cabinBase);
            yield return Fade(fader, Color.black, 1f, 0f, 1.2f);

            float dist = 0f, speed = 0f;
            for (float t = 0f; t < 14f; t += Time.deltaTime)
            {
                speed = Comfort.IsComfort ? 1f : Mathf.Min(1.6f, speed + Time.deltaTime * 0.25f);   // no acceleration in comfort
                dist += speed * Time.deltaTime;
                cockpit.position -= cockpit.forward * speed * Time.deltaTime;   // backwards, away from the station
                engine.volume = Mathf.Lerp(engine.volume, t > 9f ? 0.9f : 0.3f, Time.deltaTime);
                if (t > 9f) { SetCabin(Color.Lerp(_cabinBase, new Color(1f, 0.55f, 0.2f), (t - 9f) / 2f)); Rumble(0.25f, 0.1f); }
                if (consoleText) consoleText.text = t < 9f
                    ? "UNDOCKED\n<size=70%>RANGE " + dist.ToString("0") + " m</size>"
                    : "DEORBIT BURN\n<size=70%>" + (14f - t).ToString("0") + " s</size>";
                yield return null;
            }

            // ---- 3. in orbit: the engine stops, the Earth turns under the window, Mission Control calls
            yield return Fade(fader, Color.black, 0f, 1f, 1f);
            engine.volume = 0f;
            if (stationExterior) stationExterior.SetActive(false);
            if (orbitPose)
            {
                Place(cockpit, orbitPose);
                SetCabin(_cabinBase);
                if (consoleText) consoleText.text = "STABLE ORBIT";
                yield return Fade(fader, Color.black, 1f, 0f, 1.5f);
                Voice(orbitVoice);
                Vector3 pivotUp = orbitPose.up;
                for (float t = 0f; t < 17f; t += Time.deltaTime)
                {
                    cockpit.position += cockpit.forward * 1.2f * Time.deltaTime;
                    if (consoleText) consoleText.text = "STABLE ORBIT\n<size=70%>ALT 400 km   7.7 km/s</size>";
                    SetCabin(Color.Lerp(_cabinBase, new Color(1f, 0.8f, 0.55f), Mathf.PingPong(t / 9f, 1f)));   // sunrise on the walls
                    yield return null;
                }
                yield return Fade(fader, Color.black, 0f, 1f, 1f);
            }

            // ---- 4. re-entry
            Place(cockpit, reentryPose);
            if (consoleText) consoleText.text = "ENTRY INTERFACE\n<size=70%>120 km</size>";
            yield return Fade(fader, Color.black, 1f, 0f, 1.5f);
            for (float t = 0f; t < 16f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 10f);
                float flick = 0.85f + 0.15f * Mathf.PerlinNoise(t * 9f, 0f);
                cockpit.position += cockpit.forward * 2.5f * Time.deltaTime;
                roar.volume = Mathf.SmoothStep(0f, 1f, k) * (t > 13f ? Mathf.Clamp01((16f - t) / 3f) : 1f);
                SetPlasma(k * k * 0.75f * flick * (t > 13f ? Mathf.Clamp01((16f - t) / 3f) : 1f));
                SetCabin(Color.Lerp(new Color(0.5f, 0.25f, 0.12f), new Color(1f, 0.45f, 0.15f), k) * flick);
                if (Random.value < 0.25f) Rumble(0.15f + 0.6f * k, 0.06f);
                if (consoleText) consoleText.text = t < 13f
                    ? "RE-ENTRY\n<size=70%>" + Mathf.Lerp(120f, 10f, t / 13f).ToString("0") + " km   " + Mathf.Lerp(7.8f, 0.3f, t / 13f).ToString("0.0") + " km/s</size>"
                    : "PARACHUTE\n<size=70%>DEPLOYED</size>";
                if (t > 13f && t - Time.deltaTime <= 13f) { StationAudio.UI(Sfx.Bang, 0.8f); Rumble(1f, 0.3f); }
                yield return null;
            }
            SetPlasma(0f);
            roar.volume = 0f;

            // ---- 5. under the parachute, then the sea
            SetCabin(_cabinBase);
            for (float t = 0f; t < 9f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 3f);
                SetSky(new Color(0.22f, 0.42f, 0.72f, 0.9f * k));
                float sway = Comfort.IsComfort ? 0f : Mathf.Sin(t * 1.7f) * 0.025f;   // the capsule swings under the chute
                cockpit.position += (cockpit.right * sway - cockpit.up * 0.6f) * Time.deltaTime;
                if (consoleText) consoleText.text = "PARACHUTE\n<size=70%>ALT " + Mathf.Lerp(3000f, 0f, t / 9f).ToString("0") + " m</size>";
                yield return null;
            }
            StationAudio.UI(Sfx.Bang, 1f);
            StationAudio.UI(Sfx.Clank, 0.7f);
            Rumble(1f, 0.5f);
            SetSky(new Color(0.55f, 0.75f, 0.85f, 1f));
            if (consoleText) consoleText.text = "SPLASHDOWN";
            Voice(splashVoice);
            yield return new WaitForSeconds(splashVoice ? splashVoice.length + 0.5f : 3f);
            SetPlasma(0f);

            // ---- 6. welcome home
            yield return EndCard(rig, fader, Color.white);
        }

        IEnumerator EndCard(XROrigin rig, FadeScreen fader, Color fadeColor)
        {
            yield return Fade(fader, fadeColor, 0f, 1f, 2f);
            if (rig) { rig.transform.SetParent(null, true); FreezePlayer(rig); }
            if (cockpit) cockpit.gameObject.SetActive(false);
            if (endCard && endCardAnchor && rig)
            {
                endCard.SetActive(true);
                if (twistText) twistText.gameObject.SetActive(false);
                PlaceRig(rig, endCardAnchor);
            }
            StationAudio.UI(Sfx.Chime, 0.8f);
            yield return Fade(fader, fadeColor, 1f, 0f, 2.5f);
            yield return new WaitForSeconds(9f);
            // the twist: the capsule is home... and something knocks from inside
            if (StationAudio.I) StationAudio.UI(Sfx.TripleKnock, 1f);
            yield return new WaitForSeconds(2.2f);
            if (twistText) twistText.gameObject.SetActive(true);
            StationAudio.UI(Sfx.Stinger, 0.6f);
            yield return new WaitForSeconds(3f);
            if (playAgain) playAgain.SetActive(true);
        }

        // ------------------------------------------------------------------ helpers
        static IEnumerator Fade(FadeScreen f, Color c, float from, float to, float seconds)
        {
            if (!f) { yield return new WaitForSeconds(seconds); yield break; }
            f.fadeColor = c;
            f.fadeDuration = seconds;
            yield return f.FadeRoutine(from, to);
        }

        static void Place(Transform t, Transform pose)
        {
            if (pose) t.SetPositionAndRotation(pose.position, pose.rotation);
        }

        void Seat(XROrigin rig)
        {
            rig.transform.SetParent(cockpit, true);
            PlaceRig(rig, seatAnchor ? seatAnchor : cockpit);
        }

        static void PlaceRig(XROrigin rig, Transform anchor)
        {
            rig.MatchOriginUpCameraForward(anchor.up, anchor.forward);
            Vector3 head = rig.Camera ? rig.Camera.transform.position : rig.transform.position;
            Vector3 off = head - rig.transform.position;
            off -= Vector3.Project(off, anchor.up);
            rig.transform.position = anchor.position - off;
        }

        static void FreezePlayer(XROrigin rig)
        {
            var loco = rig.GetComponent<StickLocomotion>();
            if (loco) loco.enabled = false;
            var cc = rig.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            foreach (var p in rig.GetComponentsInChildren<LocomotionProvider>(true)) p.enabled = false;
            foreach (var p in rig.GetComponents<LocomotionProvider>()) p.enabled = false;
            // XRI's body transformer / mediator / gravity keep the rig upright in world space and would pull it
            // out of the cockpit once the cockpit is tilted: the rig is a plain child of the cockpit from here on
            foreach (var b in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                string n = b.GetType().Name;
                if (n.Contains("BodyTransformer") || n.Contains("LocomotionMediator") || n.Contains("Gravity")) b.enabled = false;
            }
        }

        AudioSource Loop(Sfx id)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = DeadOrbitAudio.Get(id);
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.Play();
            return src;
        }

        void Voice(AudioClip clip)
        {
            if (!clip) return;
            var src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.clip = clip;
            src.Play();
        }

        void SetSky(Color c)
        {
            if (!plasma) return;
            plasma.enabled = c.a > 0.01f;
            plasma.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, c);
            plasma.SetPropertyBlock(_mpb);
        }

        void SetPlasma(float alpha)
        {
            if (!plasma) return;
            plasma.enabled = alpha > 0.01f;
            plasma.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, new Color(1f, 0.45f, 0.15f, alpha));
            plasma.SetPropertyBlock(_mpb);
        }

        void SetCabin(Color c)
        {
            if (cabinLights == null) return;
            foreach (var r in cabinLights)
            {
                if (!r) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColor, c);
                r.SetPropertyBlock(_mpb);
            }
        }

        static void Rumble(float amp, float sec)
        {
            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                var d = InputDevices.GetDeviceAtXRNode(node);
                if (d.isValid) d.SendHapticImpulse(0u, amp, sec);
            }
        }
    }
}
