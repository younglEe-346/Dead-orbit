using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeadOrbit
{
    /// <summary>
    /// Safety net for a live demo. Hidden so a player does not trigger it by accident:
    ///  - hold BOTH thumbsticks pressed in for 1.5 s : back to the last checkpoint (stuck in a wall, lost, fell)
    ///  - hold the LEFT menu button (three lines) for 3 s : skip the current step of the story
    /// In the editor: R = reset, N = skip.
    /// A short buzz in both controllers confirms each one.
    /// </summary>
    public class PresenterControls : MonoBehaviour
    {
        public float resetHold = 1.5f;
        public float skipHold = 3f;

        float _resetT, _skipT;
        bool _resetFired, _skipFired, _menuWas;
        readonly List<InputDevice> _devs = new List<InputDevice>();

        void Update()
        {
            bool l3 = Button(XRNode.LeftHand, CommonUsages.primary2DAxisClick);
            bool r3 = Button(XRNode.RightHand, CommonUsages.primary2DAxisClick);
            bool menu = Button(XRNode.LeftHand, CommonUsages.menuButton);

            bool keyReset = false, keySkip = false, keyMenu = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                keyReset = kb.rKey.wasPressedThisFrame;
                keySkip = kb.nKey.wasPressedThisFrame;
                keyMenu = kb.escapeKey.wasPressedThisFrame;
            }
#endif
            bool paused = PauseMenu.I && PauseMenu.I.IsOpen;
            if (!paused && (Hold(l3 && r3, ref _resetT, ref _resetFired, resetHold) || keyReset)) Reset();

            // left menu button: a short tap opens the pause menu, holding it 3 s skips a step
            float heldFor = _skipT;
            bool wasFired = _skipFired;
            if (!paused && (Hold(menu, ref _skipT, ref _skipFired, skipHold) || keySkip)) Skip();
            else if (paused) Hold(menu, ref _skipT, ref _skipFired, 999f);
            bool released = _menuWas && !menu;
            _menuWas = menu;
            if ((released && !wasFired && heldFor < 0.5f) || keyMenu)
                if (PauseMenu.I) PauseMenu.I.Toggle();
        }

        static bool Hold(bool down, ref float t, ref bool fired, float need)
        {
            if (!down) { t = 0f; fired = false; return false; }
            t += Time.unscaledDeltaTime;
            if (fired || t < need) return false;
            fired = true;
            return true;
        }

        bool Button(XRNode node, InputFeatureUsage<bool> usage)
        {
            InputDevices.GetDevicesAtXRNode(node, _devs);
            foreach (var d in _devs)
                if (d.isValid && d.TryGetFeatureValue(usage, out bool v) && v) return true;
            return false;
        }

        void Buzz(float amp, float sec)
        {
            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                InputDevices.GetDevicesAtXRNode(node, _devs);
                foreach (var d in _devs) if (d.isValid) d.SendHapticImpulse(0u, amp, sec);
            }
        }

        void Reset()
        {
            if (!GameState.I) return;
            Buzz(0.4f, 0.15f);
            GameState.I.Respawn();
            Debug.Log("[DeadOrbit] Presenter: reset to checkpoint");
        }

        /// <summary>Completes the first step of the story that is not done yet, in story order.</summary>
        public void Skip()
        {
            var gs = GameState.I;
            if (!gs) return;
            string what = Next(gs);
            if (what == null) return;
            Buzz(0.8f, 0.3f);
            StationAudio.UI(Sfx.Beep, 0.4f);
            Debug.Log("[DeadOrbit] Presenter skip: " + what);
        }

        static string Next(GameState gs)
        {
            HatchDoor airlock = null, robotics = null;
            foreach (var h in FindObjectsByType<HatchDoor>(FindObjectsSortMode.None))
                if (h.requiresPower) robotics = h; else airlock = h;

            if (!gs.Started) { gs.FlashlightPicked(); return "flashlight"; }
            if (airlock && !airlock.IsOpen) { airlock.ForceOpen(); return "airlock hatch"; }
            if (!gs.PowerOn)
            {
                var p = FindFirstObjectByType<PowerCellPuzzle>();
                if (p) { p.ForceComplete(); return "power"; }
                gs.SetPower(true); return "power (no puzzle found)";
            }
            if (!gs.LeakFixed)
            {
                var v = FindFirstObjectByType<ValveLeak>();
                if (v && v.wheel) { v.ForceBurst(); v.wheel.ForceComplete(); return "medical bay valve"; }
                gs.FixLeak();
            }
            if (!gs.Healed)
            {
                var m = FindFirstObjectByType<Medkit>();
                if (m) m.Use(); else gs.Heal();
                return "medkit";
            }
            if (!gs.LifeSupportOn)
            {
                var s = FindFirstObjectByType<ScrubberPuzzle>();
                if (s) { s.ForceComplete(); return "scrubber"; }
                gs.SetLifeSupport(true); return "life support (no puzzle found)";
            }
            if (!gs.WeaponUnlocked)
            {
                var wl = FindFirstObjectByType<WeaponLocker>();
                if (wl) { wl.ForceOpen(); return "weapon locker"; }
                gs.UnlockWeapon();
            }
            if (!gs.FusesDone)
            {
                var fb = FindFirstObjectByType<FuseBox>();
                if (fb) { fb.ForceComplete(); return "fuse box"; }
                gs.SetFusesDone();
            }
            if (robotics && !robotics.IsOpen) { robotics.ForceOpen(); return "robotics hatch"; }
            if (!gs.ShuttersOpen)
            {
                var sh = FindFirstObjectByType<ShutterControl>();
                if (sh) { sh.ForceOpen(); return "shutters"; }
                gs.MilestoneShutters(); return "shutters (no control found)";
            }
            if (!gs.ClampsReleased)
            {
                var a = FindFirstObjectByType<ArmConsole>();
                if (a) { a.ForceComplete(); return "clamps"; }
                gs.MilestoneClamps(); return "clamps (no console found)";
            }
            if (!gs.CommsDone)
            {
                var ac = FindFirstObjectByType<AntennaCrank>();
                if (ac && !ac.Done) { ac.ForceComplete(); return "comms antenna"; }
                if (!ac) { gs.SetCommsDone(); return "comms (no crank found)"; }
                return "comms (waiting for Mission Control)";
            }
            if (!gs.Finished)
            {
                var q = FindFirstObjectByType<QuizConsole>();
                if (q) { q.ForceFinish(); return "launch"; }
                gs.Finish(); return "finish (no quiz found)";
            }
            return null;
        }
    }
}
