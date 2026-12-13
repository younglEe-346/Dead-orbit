using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Shared state of the run: power, CO2 (the player's "fear"), the current objective and the
    /// soft-fail (blackout) that wakes the player at the last checkpoint.
    /// CO2 is stored 0..1 and shown as 0.3 % .. 4.0 %.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameState : MonoBehaviour
    {
        public static GameState I { get; private set; }

        public bool PowerOn { get; private set; }
        public bool LifeSupportOn { get; private set; }
        public bool Started { get; private set; }
        public float Co2 { get; private set; } = 0.12f;
        public float Fear { get; private set; }
        public string Objective { get; private set; } = "Find a flashlight";
        public float RunTime { get; private set; }
        public bool ClampsReleased { get; private set; }
        public bool ShuttersOpen { get; private set; }
        public bool Finished { get; private set; }
        public bool WeaponUnlocked { get; private set; }
        public int TimesCaught { get; private set; }
        // Part 2 milestones
        public bool Leaking { get; private set; }
        public bool LeakFixed { get; private set; }
        public bool Healed { get; private set; }
        public bool FusesDone { get; private set; }
        public bool CommsDone { get; private set; }
        /// <summary>True while the screen is fading for a blackout, a catch or a reset.</summary>
        public bool Teleporting { get { return _blackingOut; } }

        [Tooltip("CO2 climb per second while life support is broken (0.0006 = about 25 minutes to blackout).")]
        public float co2RisePerSecond = 0.0006f;
        public float co2FallPerSecond = 0.03f;

        public event Action<bool> PowerChanged;
        public event Action BlackedOut;

        Vector3 _checkpoint;
        float _checkpointYaw;
        bool _blackingOut;

        void Awake() { I = this; }

        void Start()
        {
            var rig = FindFirstObjectByType<XROrigin>();
            if (rig)
            {
                _checkpoint = rig.transform.position;
                _checkpointYaw = rig.transform.eulerAngles.y;
            }
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            yield return new WaitForSeconds(4f);
            StationAudio.UI(Sfx.Static, 0.5f);
        }

        XROrigin _rig;

        void Update()
        {
            // fall guard: anyone who slips through a gap in the hull is put back at the checkpoint
            if (!_rig) _rig = FindFirstObjectByType<XROrigin>();
            if (_rig && !Finished && _rig.transform.position.y < -2f && !_blackingOut) StartCoroutine(FadeTeleport(false));

            if (!Started) return;
            RunTime += Time.deltaTime;

            if (!LifeSupportOn || Leaking) Co2 = Mathf.Min(1f, Co2 + co2RisePerSecond * (Leaking ? 2.5f : 1f) * Time.deltaTime);
            else Co2 = Mathf.Max(0.05f, Co2 - co2FallPerSecond * Time.deltaTime);

            float target = Mathf.Clamp01((Co2 - 0.15f) / 0.85f + (PowerOn ? 0f : 0.1f));
            Fear = Mathf.MoveTowards(Fear, target, 0.1f * Time.deltaTime);

            if (Co2 >= 1f && !_blackingOut) StartCoroutine(Blackout());
        }

        public float Co2Percent { get { return Mathf.Lerp(0.3f, 4.0f, Co2); } }

        public void FlashlightPicked()
        {
            if (Started) return;
            Started = true;
            SetObjective("Find 3 power cells and restore power (0/3)");
        }

        public void SetObjective(string text) { Objective = text; }

        public void SetPower(bool on)
        {
            if (PowerOn == on) return;
            PowerOn = on;
            if (PowerChanged != null) PowerChanged(on);
        }

        public void SetLifeSupport(bool on) { LifeSupportOn = on; }

        /// <summary>Milestones before the undock quiz: robotic arm released the capsule, Cupola shutters opened.</summary>
        public void MilestoneClamps()
        {
            ClampsReleased = true;
            AfterMilestone("Clamps released. Open the Cupola shutters.");
        }

        public void MilestoneShutters()
        {
            ShuttersOpen = true;
            AfterMilestone("Shutters open. Release the capsule clamps at the Robotics arm console.");
        }

        public void UnlockWeapon() { WeaponUnlocked = true; }

        public void StartLeak() { if (!LeakFixed) Leaking = true; }
        public void FixLeak() { Leaking = false; LeakFixed = true; }
        /// <summary>Medkit: clears the bad air from the lungs (CO2 back to normal) and calms the player.</summary>
        public void Heal() { Healed = true; Co2 = Mathf.Min(Co2, 0.08f); Fear = 0f; }
        public void SetFusesDone() { FusesDone = true; }
        public void SetCommsDone() { CommsDone = true; }

        /// <summary>The stalker reached the player: blackout, wake at the checkpoint with CO2 raised a little.</summary>
        public void Caught()
        {
            if (_blackingOut || Finished) return;
            TimesCaught++;
            _blackingOut = true;
            if (BlackedOut != null) BlackedOut();
            StartCoroutine(FadeTeleport(true));
        }

        public void Finish()
        {
            Finished = true;
            SetObjective("Undocked. You are going home.");
        }

        void AfterMilestone(string waiting)
        {
            SetObjective(ClampsReleased && ShuttersOpen
                ? "Call Mission Control from the Comms room."
                : waiting);
        }

        public void SetCheckpoint(Vector3 pos, float yaw)
        {
            _checkpoint = pos;
            _checkpointYaw = yaw;
        }

        /// <summary>Presenter reset: fade, put the player back at the last checkpoint, fade in. No CO2 penalty.</summary>
        public void Respawn() { if (!_blackingOut) StartCoroutine(FadeTeleport(false)); }

        IEnumerator FadeTeleport(bool penalty)
        {
            _blackingOut = true;
            var fader = FindFirstObjectByType<FadeScreen>(FindObjectsInactive.Include);
            if (fader)
            {
                fader.fadeDuration = penalty ? 1.5f : 0.4f;
                yield return fader.FadeRoutine(0f, 1f);
            }
            yield return new WaitForSeconds(penalty ? 0.6f : 0.15f);
            var rig = FindFirstObjectByType<XROrigin>();
            if (rig)
            {
                // a CharacterController keeps its own position: switch it off while moving the rig
                var cc = rig.GetComponent<CharacterController>();
                bool ccOn = cc && cc.enabled;
                if (ccOn) cc.enabled = false;
                rig.MatchOriginUpCameraForward(Vector3.up, Quaternion.Euler(0f, _checkpointYaw, 0f) * Vector3.forward);
                // put the head (not the rig centre) over the checkpoint, keep the floor height of the checkpoint
                Vector3 head = rig.Camera ? rig.Camera.transform.position : rig.transform.position;
                Vector3 off = head - rig.transform.position;
                rig.transform.position = new Vector3(_checkpoint.x - off.x, _checkpoint.y, _checkpoint.z - off.z);
                if (ccOn) cc.enabled = true;
            }
            // after a blackout the player wakes with clearer air (otherwise a full-CO2 blackout would repeat forever)
            if (penalty) { Co2 = Mathf.Clamp(Mathf.Max(Co2, LifeSupportOn ? 0.2f : 0.45f), 0f, 0.6f); Fear = 0.5f; }
            if (fader) yield return fader.FadeRoutine(1f, 0f);
            _blackingOut = false;
        }

        IEnumerator Blackout()
        {
            _blackingOut = true;
            if (BlackedOut != null) BlackedOut();
            yield return FadeTeleport(true);
        }
    }
}
