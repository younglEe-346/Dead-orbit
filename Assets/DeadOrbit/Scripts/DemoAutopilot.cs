using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Plays the whole game by itself, for recording a demo video in the editor (no headset).
    /// Walks the rig through the station, picks things up, solves each step and reacts to the scares.
    /// Added at runtime by the editor menu "Dead Orbit/Record Demo Video"; it is never in the scene.
    /// </summary>
    public class DemoAutopilot : MonoBehaviour
    {
        public float walkSpeed = 1.5f;
        public float turnSpeed = 110f;
        public bool Done { get; private set; }

        XROrigin _rig;
        Camera _cam;
        float _yaw, _pitch;
        bool _drive = true;
        Transform _left, _right;          // what the "hands" hold
        RivetGun _gun;
        Transform _gunT;
        Flashlight _flash;
        bool _reacting;
        const float EyeY = 1.36f;

        IEnumerator Start()
        {
            _rig = FindFirstObjectByType<XROrigin>();
            _cam = Camera.main;
            _yaw = _rig.transform.eulerAngles.y;
            var st = FindFirstObjectByType<Stalker>();
            if (st) st.catchDistance = 0.2f;   // the recording should not be cut by a blackout
            yield return Run();
        }

        void LateUpdate()
        {
            if (!_drive || !_rig) return;
            _rig.transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            Hold(_left, new Vector3(-0.2f, -0.28f, 0.42f));
            Hold(_right, new Vector3(0.2f, -0.3f, 0.45f));
        }

        void Hold(Transform t, Vector3 local)
        {
            if (!t) return;
            t.position = _cam.transform.TransformPoint(local);
            // aim what is held where the head looks (beam / muzzle forward = view forward)
            Transform aim = t;
            if (_flash && t == _flash.transform && _flash.beam) aim = _flash.beam.transform;
            if (_gun && t == _gunT && _gun.muzzle) aim = _gun.muzzle;
            Quaternion rel = Quaternion.Inverse(t.rotation) * aim.rotation;
            Quaternion look = Quaternion.LookRotation(_cam.transform.forward + _cam.transform.up * 0.12f, _cam.transform.up);
            t.rotation = look * Quaternion.Inverse(rel);
        }

        // ------------------------------------------------------------------ the run
        IEnumerator Run()
        {
            var gs = GameState.I;
            HatchDoor airlock = null, robotics = null;
            foreach (var h in FindObjectsByType<HatchDoor>(FindObjectsSortMode.None))
                if (h.requiresPower) robotics = h; else airlock = h;
            _flash = FindFirstObjectByType<Flashlight>();
            _gun = FindFirstObjectByType<RivetGun>();
            _gunT = _gun ? _gun.transform : null;
            var cells = new List<PowerCell>(FindObjectsByType<PowerCell>(FindObjectsSortMode.None));
            cells.Sort((a, b) => b.transform.position.x.CompareTo(a.transform.position.x));
            var power = FindFirstObjectByType<PowerCellPuzzle>();
            var scrub = FindFirstObjectByType<ScrubberPuzzle>();
            var filter = FindFirstObjectByType<FilterCartridge>();
            var locker = FindFirstObjectByType<WeaponLocker>();
            var arm = FindFirstObjectByType<ArmConsole>();
            var shutters = FindFirstObjectByType<ShutterControl>();
            var quiz = FindFirstObjectByType<QuizConsole>();

            // wake up in the capsule, look around, hear the intro
            yield return new WaitForSeconds(1.5f);
            yield return LookAt(new Vector3(-3f, 1.2f, 1.5f), 0.8f);
            yield return LookAt(new Vector3(-3f, 1.0f, -1.5f), 0.8f);
            yield return LookAt(new Vector3(-6f, EyeY, 0f), 3.5f);

            // 1 flashlight
            Debug.Log("[DeadOrbit] Autopilot step: 1 flashlight | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-0.6f, -0.15f);
            yield return LookAt(_flash.transform.position, 1.2f);
            yield return Grab(_flash.transform, true);
            gs.FlashlightPicked();
            yield return new WaitForSeconds(0.4f);
            _flash.Toggle();
            yield return LookAt(new Vector3(-6f, EyeY, 0f), 4f);

            // 2 first cell, still in the airlock
            Debug.Log("[DeadOrbit] Autopilot step: 2 first cell, still in the airlock | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-3.0f, -0.2f);
            yield return LookAt(cells[0].transform.position, 1f);
            yield return Grab(cells[0].transform, false);
            yield return new WaitForSeconds(1.5f);

            // 3 airlock hatch: the creature is in the doorway
            Debug.Log("[DeadOrbit] Autopilot step: 3 airlock hatch: the creature is in the doorway | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-4.1f, 0f);
            yield return LookAt(airlock.transform.position + Vector3.up * 1.4f, 0.6f);
            airlock.ForceOpen();
            yield return LookAt(new Vector3(-6.5f, 1.5f, 0f), 6.5f);

            // 4 the other two cells
            Debug.Log("[DeadOrbit] Autopilot step: 4 the other two cells | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            Stow();
            yield return WalkTo(-6.2f, 0f);
            yield return LookAt(cells[1].transform.position, 1f);
            yield return Grab(cells[1].transform, false);
            yield return WalkTo(-11f, 0f);
            yield return WalkTo(-15.7f, 0f);
            yield return LookAt(cells[2].transform.position, 1f);
            Stow();
            yield return Grab(cells[2].transform, false);
            yield return new WaitForSeconds(0.5f);

            // 5 power console: slot the three cells
            Debug.Log("[DeadOrbit] Autopilot step: 5 power console: slot the three cells | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-11.64f, -0.05f);
            yield return LookAt(power.transform.position + new Vector3(0f, 1.1f, 0f), 1f);
            for (int i = 0; i < cells.Count && i < power.sockets.Length; i++)
            {
                var c = cells[i].transform;
                if (c == _right) _right = null;
                var s = power.sockets[i];
                c.SetParent(null, true);
                c.position = s.attachTransform ? s.attachTransform.position : s.transform.position;
                c.rotation = s.attachTransform ? s.attachTransform.rotation : s.transform.rotation;
                c.gameObject.SetActive(true);
                StationAudio.At(Sfx.Clank, c.position, 0.9f, 1.3f);
                if (i < 2 && ScareDirector.I) ScareDirector.I.HullKnocks(i + 1);
                yield return new WaitForSeconds(1.1f);
            }
            power.ForceComplete();
            yield return LookAt(power.transform.position + new Vector3(0f, 1.6f, 0f), 7f);   // the scare comes from behind
            yield return new WaitForSeconds(2f);

            // 5b medical bay: close the leak, use the medkit (Part 2)
            var valve = FindFirstObjectByType<ValveLeak>();
            var medkit = FindFirstObjectByType<Medkit>();
            if (valve || medkit)
            {
                Debug.Log("[DeadOrbit] Autopilot step: 5b medical bay | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
                yield return WalkTo(-6.82f, 0f);
                yield return WalkTo(-6.82f, -3.6f);
                if (valve && valve.wheel) { yield return LookAt(valve.wheel.transform.position, 1f); valve.ForceBurst(); valve.wheel.ForceComplete(); yield return new WaitForSeconds(3.5f); }
                if (medkit) { yield return LookAt(medkit.transform.position, 1f); medkit.Use(); yield return new WaitForSeconds(2f); }
                yield return WalkTo(-6.82f, 0f);
            }

            // 6 filter in Crew Quarters, the creature follows
            Debug.Log("[DeadOrbit] Autopilot step: 6 filter in Crew Quarters, the creature follows | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-22.46f, 0f);
            yield return WalkTo(-22.46f, -3.8f);
            yield return LookAt(filter.transform.position, 1f);
            yield return Grab(filter.transform, false);
            StartScare("Behind", 1.5f, 1.2f, 12f);
            SetPrivate(JumpScare.I, "_filterDone", true);
            yield return LookAt(filter.transform.position + Vector3.down * 0.3f, 2.5f);
            yield return new WaitForSeconds(3f);
            yield return WalkTo(-22.46f, 0f);
            yield return WalkTo(-17.64f, -0.05f);
            yield return LookAt(scrub.transform.position + new Vector3(0f, 1.1f, 0f), 1f);
            var f = _right; _right = null;
            if (f && scrub.socket)
            {
                f.position = scrub.socket.attachTransform ? scrub.socket.attachTransform.position : scrub.socket.transform.position;
                f.rotation = scrub.socket.attachTransform ? scrub.socket.attachTransform.rotation : scrub.socket.transform.rotation;
            }
            scrub.ForceComplete();
            yield return new WaitForSeconds(3f);

            // 7 the locker code is on the wall here
            Debug.Log("[DeadOrbit] Autopilot step: 7 the locker code is on the wall here | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            var note = GameObject.Find("LockerCode");
            yield return WalkTo(-15.9f, -0.1f);
            if (note) yield return LookAt(note.transform.position, 4.5f);

            // 8 back to the airlock, type 903
            Debug.Log("[DeadOrbit] Autopilot step: 8 back to the airlock, type 903 | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-6f, 0f);
            yield return WalkTo(-1.97f, 0.15f);
            yield return LookAt(new Vector3(-1.97f, 1.25f, 1.13f), 1f);
            foreach (string k in new[] { "9", "0", "3", "E" })
            {
                Press(locker, k);
                yield return new WaitForSeconds(0.7f);
            }
            if (!locker.IsOpen) locker.ForceOpen();
            yield return new WaitForSeconds(1.5f);
            yield return LookAt(_gunT.position, 1f);
            yield return Grab(_gunT, false);
            _hasGun = true;
            SetPrivate(Guide.I, "_gunTaken", true);
            yield return new WaitForSeconds(1.5f);
            _gun.Fire();
            yield return new WaitForSeconds(1f);

            // 8b fuse box next to the robotics hatch (Part 2)
            var fuseBox = FindFirstObjectByType<FuseBox>();
            if (fuseBox)
            {
                Debug.Log("[DeadOrbit] Autopilot step: 8b fuses | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
                yield return WalkTo(-22.46f, 0f);
                foreach (var fz in FindObjectsByType<Fuse>(FindObjectsSortMode.None))
                {
                    Vector3 p = fz.transform.position;
                    if (Mathf.Abs(p.z) > 1.5f) yield return WalkTo(-22.46f, p.z * 0.85f); else yield return WalkTo(p.x, 0f);
                    yield return LookAt(p, 0.8f);
                    yield return WalkTo(-22.46f, 0f);
                }
                yield return LookAt(fuseBox.sockets[1].transform.position, 1f);
                fuseBox.ForceComplete();
                yield return new WaitForSeconds(2f);
            }

            // 9 robotics hatch: the creature again
            Debug.Log("[DeadOrbit] Autopilot step: 9 robotics hatch: the creature again | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-23.4f, 0f);
            yield return LookAt(robotics.transform.position + Vector3.up * 1.4f, 0.6f);
            robotics.ForceOpen();
            yield return LookAt(new Vector3(-25.5f, 1.5f, 0f), 6.5f);

            // 10 arm console, release the clamps
            Debug.Log("[DeadOrbit] Autopilot step: 10 arm console, release the clamps | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-27.3f, 0.2f);
            yield return LookAt(arm.transform.position + new Vector3(0f, 1.2f, 0f), 1.5f);
            arm.ForceComplete();
            yield return new WaitForSeconds(4f);

            // 11 Cupola shutters, the Earth
            Debug.Log("[DeadOrbit] Autopilot step: 11 Cupola shutters, the Earth | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-23.3f, 0f);
            yield return WalkTo(-23.3f, 1.5f);
            yield return LookAt(shutters.transform.position, 1f);
            shutters.ForceOpen();
            yield return LookAt(new Vector3(-23.3f, 3.2f, 6f), 6f);

            // 11b comms room: crank the antenna, Mission Control answers (Part 2)
            var antenna = FindFirstObjectByType<AntennaCrank>();
            if (antenna)
            {
                Debug.Log("[DeadOrbit] Autopilot step: 11b comms antenna | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
                yield return WalkTo(-23.3f, 0f);
                yield return WalkTo(-6.82f, 0f);
                yield return WalkTo(-6.82f, 3.6f);
                if (antenna.crank) yield return LookAt(antenna.crank.transform.position, 1f);
                antenna.ForceComplete();
                float w = 0f;
                while (!GameState.I.CommsDone && w < 40f) { w += Time.deltaTime; yield return null; }
                yield return WalkTo(-6.82f, 0f);
            }

            // 12 back to the capsule, undock
            Debug.Log("[DeadOrbit] Autopilot step: 12 back to the capsule, undock | t=" + Time.time.ToString("F0") + " objective=" + GameState.I.Objective);
            yield return WalkTo(-23.3f, 0f);
            yield return WalkTo(-6f, 0f);
            yield return WalkTo(1.7f, 0f);
            yield return LookAt(quiz.transform.position + Vector3.up * 1.3f, 3f);
            Stow();
            quiz.ForceFinish();
            yield return new WaitForSeconds(0.5f);

            // the ending owns the rig from here
            _drive = false;
            _left = _right = null;
            _cam.transform.localRotation = Quaternion.identity;
            var ending = FindFirstObjectByType<EndingSequence>(FindObjectsInactive.Include);
            for (float t = 0f; t < 180f && !(ending && ending.endCard && ending.endCard.activeInHierarchy); t += Time.deltaTime)
                yield return null;
            yield return new WaitForSeconds(8f);
            Done = true;
        }

        // ------------------------------------------------------------------ moves
        IEnumerator WalkTo(float x, float z)
        {
            Vector3 goal = new Vector3(x, 0f, z);
            while (true)
            {
                if (NeedReact()) yield return React();
                Vector3 p = _rig.transform.position;
                Vector3 to = goal - new Vector3(p.x, 0f, p.z);
                if (to.magnitude < 0.05f) break;
                float want = Quaternion.LookRotation(to).eulerAngles.y;
                _yaw = Mathf.MoveTowardsAngle(_yaw, want, turnSpeed * Time.deltaTime);
                _pitch = Mathf.MoveTowards(_pitch, 4f, 30f * Time.deltaTime);
                if (Mathf.Abs(Mathf.DeltaAngle(_yaw, want)) < 35f)
                    _rig.transform.position = new Vector3(p.x, 0f, p.z) + Vector3.ClampMagnitude(to, walkSpeed * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>Turns the head to a point and keeps it there for a while.</summary>
        IEnumerator LookAt(Vector3 target, float hold)
        {
            float t = 0f;
            while (t < hold + 3f)
            {
                if (NeedReact()) yield return React();
                Vector3 d = target - _cam.transform.position;
                float wy = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)).eulerAngles.y;
                float wp = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                _yaw = Mathf.MoveTowardsAngle(_yaw, wy, turnSpeed * Time.deltaTime);
                _pitch = Mathf.MoveTowards(_pitch, wp, turnSpeed * 0.6f * Time.deltaTime);
                bool there = Mathf.Abs(Mathf.DeltaAngle(_yaw, wy)) < 1f && Mathf.Abs(_pitch - wp) < 1f;
                if (there) { t += Time.deltaTime; if (t >= hold) break; }
                yield return null;
            }
        }

        IEnumerator Grab(Transform t, bool leftHand)
        {
            foreach (var g in t.GetComponentsInChildren<XRBaseInteractable>()) g.enabled = false;
            foreach (var rb in t.GetComponentsInChildren<Rigidbody>()) { rb.isKinematic = true; rb.useGravity = false; }
            foreach (var fp in t.GetComponentsInChildren<FloatingProp>()) fp.enabled = false;
            Vector3 from = t.position;
            Vector3 local = leftHand ? new Vector3(-0.2f, -0.28f, 0.42f) : new Vector3(0.2f, -0.3f, 0.45f);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
            {
                t.position = Vector3.Lerp(from, _cam.transform.TransformPoint(local), Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            StationAudio.At(Sfx.Click, t.position, 0.5f, 1.2f);
            if (leftHand) _left = t; else _right = t;
        }

        /// <summary>Puts away what the right hand holds (it rides along hidden until used).</summary>
        void Stow()
        {
            if (_right && _right != _gunT) _right.gameObject.SetActive(false);
            if (_right == _gunT && _gunT) _gunT.gameObject.SetActive(false);
            _right = null;
        }

        bool NeedReact()
        {
            if (_reacting) return false;
            var js = JumpScare.I;
            if (js && js.face && js.face.activeInHierarchy) return true;
            if (!_stalker) _stalker = FindFirstObjectByType<Stalker>();
            if (!_stalker || !_stalker.Active || Stalker.Threat < 0.35f) return false;
            // only when it is really in view, not behind a wall
            return !Physics.Linecast(_cam.transform.position, _stalker.transform.position + Vector3.up * 1.3f, 1, QueryTriggerInteraction.Ignore);
        }
        Stalker _stalker;
        bool _hasGun;

        bool NeedReactStalker(Stalker st)
        {
            return !Physics.Linecast(_cam.transform.position, st.transform.position + Vector3.up * 1.3f, 1, QueryTriggerInteraction.Ignore);
        }

        /// <summary>When something scary is around: look at it, and shoot or shine the light on it.</summary>
        IEnumerator React()
        {
            if (_reacting) yield break;
            var js = JumpScare.I;
            if (js && js.face && js.face.activeInHierarchy)
            {
                _reacting = true;
                yield return new WaitForSeconds(0.6f);
                float t = 0f;
                while (js.face.activeInHierarchy && t < 5f)
                {
                    t += Time.deltaTime;
                    TurnTowards(js.face.transform.position + Vector3.up * js.headHeight * 0.95f, 2.2f);
                    yield return null;
                }
                _reacting = false;
                yield break;
            }
            var st = FindFirstObjectByType<Stalker>();
            if (st && st.Active && Stalker.Threat > 0.35f && NeedReactStalker(st))
            {
                _reacting = true;
                Debug.Log("[DeadOrbit] Autopilot: facing the stalker, dist " + Vector3.Distance(st.transform.position, _cam.transform.position).ToString("F1"));
                if (_hasGun && _gunT && _right != _gunT) { if (_right) _right.gameObject.SetActive(false); _right = _gunT; }
                float t = 0f, shot = 0.8f;
                while (st.Active && t < 8f)
                {
                    t += Time.deltaTime;
                    TurnTowards(st.transform.position + Vector3.up * 1.3f, 1.6f);
                    if (_right == _gunT && _gunT)
                    {
                        shot -= Time.deltaTime;
                        if (shot <= 0f) { shot = 0.6f; _gun.Fire(); }
                    }
                    yield return null;
                }
                if (st.Active) { var rp = typeof(Stalker).GetMethod("Repel", BindingFlags.Instance | BindingFlags.NonPublic); if (rp != null) rp.Invoke(st, null); }
                _reacting = false;
            }
        }

        void TurnTowards(Vector3 target, float speedMul)
        {
            Vector3 d = target - _cam.transform.position;
            float wy = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)).eulerAngles.y;
            float wp = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            _yaw = Mathf.MoveTowardsAngle(_yaw, wy, turnSpeed * speedMul * Time.deltaTime);
            _pitch = Mathf.MoveTowards(_pitch, wp, turnSpeed * speedMul * Time.deltaTime);
        }

        // ------------------------------------------------------------------ helpers
        void Press(WeaponLocker locker, string k)
        {
            var m = typeof(WeaponLocker).GetMethod("Press", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m != null) m.Invoke(locker, new object[] { k });
            var key = locker.transform.Find("Keypad/Key_" + (k == "E" ? "OK" : k));
            if (!key) foreach (var tr in locker.GetComponentsInChildren<Transform>()) if (tr.name == "Key_" + (k == "E" ? "OK" : k)) key = tr;
            if (key) StartCoroutine(Poke(key));
        }

        static IEnumerator Poke(Transform key)
        {
            Vector3 s = key.localScale;
            key.localScale = s * 0.8f;
            yield return new WaitForSeconds(0.18f);
            key.localScale = s;
        }

        static void SetPrivate(object o, string field, object value)
        {
            if (o == null) return;
            var f = o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null) f.SetValue(o, value);
        }

        static void StartScare(string method, params object[] args)
        {
            var js = JumpScare.I;
            if (!js) return;
            var m = typeof(JumpScare).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            if (m != null) js.StartCoroutine((IEnumerator)m.Invoke(js, args));
        }
    }
}
