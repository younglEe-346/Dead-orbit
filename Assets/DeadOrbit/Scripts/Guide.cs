using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DeadOrbit
{
    /// <summary>
    /// Holds the player's hand through the game, for people who have never played a video game:
    ///  - the station computer SPEAKS every step (radio voice clips), and repeats it if the player is stuck
    ///  - a big OBJECTIVE text appears in front of the player when the step changes
    ///  - a yellow ARROW floats in front of the chest and points the way (through doorways, not through walls)
    ///  - a MARKER spins above the thing to use, visible through walls, with the distance
    /// The step is worked out from the game state, so presenter skips and resets keep it right.
    /// </summary>
    public class Guide : MonoBehaviour
    {
        public static Guide I { get; private set; }

        [System.Serializable]
        public struct Line { public string key; public AudioClip clip; }

        public Line[] lines;
        public Transform arrow;
        public TextMeshPro arrowLabel;
        public Transform marker;
        public TextMeshPro banner;
        public Renderer[] markerRenderers;
        public Transform[] nodes;
        public Transform codeNote;
        public LayerMask walls = 1;
        public float repeatAfter = 75f;

        enum Step { Flashlight, Hatch, Power, Valve, Medkit, Filter, ReadCode, Locker, TakeGun, Fuses, Robotics, Clamps, Shutters, Antenna, Launch, Done }

        static readonly string[] StepText =
        {
            "Grab the FLASHLIGHT\n<size=70%>side button of the controller</size>",
            "Open the HATCH\n<size=70%>reach out and grab the handle</size>",
            "Find 3 POWER CELLS\n<size=70%>put them in the power console</size>",
            "Close the LEAK\n<size=70%>turn the red valve wheel in the Medical bay</size>",
            "Use the MEDKIT\n<size=70%>hold it against your chest</size>",
            "Find the blue AIR FILTER\n<size=70%>put it on the scrubber machine</size>",
            "Read the LOCKER CODE\n<size=70%>it is written on the wall of this room</size>",
            "Open the WEAPON LOCKER\n<size=70%>type 9 0 3 then OK</size>",
            "Take the RIVET GUN\n<size=70%>trigger = shoot</size>",
            "Put 3 FUSES in the FUSE BOX\n<size=70%>the box is on the wall before the Robotics hatch</size>",
            "Open the ROBOTICS HATCH\n<size=70%>end of the station</size>",
            "Release the CLAMPS\n<size=70%>press the buttons in the order shown</size>",
            "Open the WINDOW SHUTTERS\n<size=70%>big button near the round window</size>",
            "Call MISSION CONTROL\n<size=70%>turn the crank in the Comms room</size>",
            "Back to the CAPSULE\n<size=70%>flip the 3 switches, pull the red lever</size>",
            "",
        };
        static readonly string[] StepShort =
            { "FLASHLIGHT", "HATCH", "POWER CELL", "VALVE", "MEDKIT", "AIR FILTER", "CODE", "LOCKER", "RIVET GUN", "FUSES", "HATCH", "ARM CONSOLE", "SHUTTER BUTTON", "CRANK", "CAPSULE", "" };
        static readonly string[] StepVoice =
            { "intro", "hatch", "power", "valve", "medkit", "airfilter", "code", "codesaid", "gun", "fuses", "robotics", "clamps", "shutters", "antenna", "launch", null };

        static readonly int[] StepIcon =
            { Icons.Flashlight, Icons.Hatch, Icons.Power, Icons.Valve, Icons.Medkit, Icons.Air, Icons.Eye, Icons.Lock, Icons.Gun, Icons.Fuse, Icons.Hatch, Icons.Arm, Icons.Window, Icons.Antenna, Icons.Lever, -1 };

        [Tooltip("Floating objective text. Off: the voice, the arrow and the icons carry the goal (players did not read the text).")]
        public bool showBanners = false;

        /// <summary>Icon of the current goal (see Icons), or -1 when there is none.</summary>
        public int CurrentIcon { get { return (int)_step >= 0 && (int)_step < StepIcon.Length ? StepIcon[(int)_step] : -1; } }
        /// <summary>Where the current goal is, for the map.</summary>
        public bool HasTarget { get { return _hasTarget && _step != Step.Done; } }
        public Vector3 Target { get { return _target; } }

        Renderer _arrowIcon;
        int _arrowIconShown = -2;

        Step _step = (Step)(-1);
        float _stepSince, _enteredAt, _poll, _bannerUntil;
        /// <summary>How long the player has been on the current step.</summary>
        public float StepAge { get { return Time.time - _enteredAt; } }
        public Vector3 WayPoint { get { return _waypoint; } }
        bool _codeRead, _gunTaken, _saidCell, _saidFilter, _saidMonster, _saidFuse;
        AudioSource _voice;
        string _queued;
        Vector3 _waypoint, _target;
        bool _hasTarget;
        Vector3 _arrowPos;
        float _arrowYaw;
        List<int>[] _links;

        HatchDoor _airlock, _robotics;
        PowerCellPuzzle _power;
        ScrubberPuzzle _scrubber;
        WeaponLocker _locker;
        RivetGun _gun;
        ArmConsole _arm;
        ShutterControl _shutters;
        QuizConsole _quiz;
        ValveLeak _valve;
        Medkit _medkit;
        FuseBox _fuseBox;
        AntennaCrank _antenna;
        Stalker _stalker;

        void Awake()
        {
            I = this;
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.spatialBlend = 0f;
            _voice.playOnAwake = false;
            _voice.volume = 1f;
            _voice.priority = 0;
            if (banner) banner.gameObject.SetActive(false);
        }

        void Start()
        {
            foreach (var h in FindObjectsByType<HatchDoor>(FindObjectsSortMode.None))
                if (h.requiresPower) _robotics = h; else _airlock = h;
            _power = FindFirstObjectByType<PowerCellPuzzle>();
            _scrubber = FindFirstObjectByType<ScrubberPuzzle>();
            _locker = FindFirstObjectByType<WeaponLocker>();
            _gun = FindFirstObjectByType<RivetGun>();
            _arm = FindFirstObjectByType<ArmConsole>();
            _shutters = FindFirstObjectByType<ShutterControl>();
            _quiz = FindFirstObjectByType<QuizConsole>();
            _valve = FindFirstObjectByType<ValveLeak>();
            _medkit = FindFirstObjectByType<Medkit>();
            _fuseBox = FindFirstObjectByType<FuseBox>();
            _antenna = FindFirstObjectByType<AntennaCrank>();
            _stalker = FindFirstObjectByType<Stalker>();
            BuildLinks();
            if (GameState.I) GameState.I.BlackedOut += OnBlackout;
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.BlackedOut -= OnBlackout;
        }

        void OnBlackout() { Say("caught", true); }

        // ------------------------------------------------------------------ voice
        AudioClip Clip(string key)
        {
            if (lines == null) return null;
            foreach (var l in lines) if (l.key == key) return l.clip;
            return null;
        }

        /// <summary>Speak a line now (urgent) or after the current one.</summary>
        public void Say(string key, bool urgent = false)
        {
            var c = Clip(key);
            if (!c) return;
            if (_voice.isPlaying && !urgent) { _queued = key; return; }
            _voice.Stop();
            _voice.clip = c;
            _voice.Play();
        }

        public bool Speaking { get { return _voice && _voice.isPlaying; } }

        // ------------------------------------------------------------------ main loop
        void Update()
        {
            var gs = GameState.I;
            var cam = Camera.main;
            if (!gs || !cam) return;

            if (!_voice.isPlaying && _queued != null && Time.timeScale > 0f) { string q = _queued; _queued = null; Say(q); }

            _poll -= Time.unscaledDeltaTime;
            if (_poll <= 0f)
            {
                _poll = 0.25f;
                var s = Current(gs, cam);
                if (s != _step) Enter(s, gs);
                else if (s != Step.Done && Time.time - _stepSince > repeatAfter && !_voice.isPlaying)
                {
                    _stepSince = Time.time;           // stuck: say it again
                    Say(StepVoice[(int)s]);
                    ShowBanner(StepText[(int)s]);
                }
                Extras(gs);
                _hasTarget = FindTarget(out _target);
                if (_hasTarget) _waypoint = Waypoint(cam.transform.position, _target);
            }
            Visuals(cam, gs);
        }

        Step Current(GameState gs, Camera cam)
        {
            if (gs.Finished) return Step.Done;
            if (!gs.Started) return Step.Flashlight;
            if (_airlock && !_airlock.IsOpen) return Step.Hatch;
            if (!gs.PowerOn) return Step.Power;
            if (_valve && !gs.LeakFixed) return Step.Valve;
            if (_medkit && !gs.Healed) return Step.Medkit;
            if (!gs.LifeSupportOn) return Step.Filter;
            bool roboticsOpen = _robotics && _robotics.IsOpen;
            if (!gs.WeaponUnlocked && !roboticsOpen)
            {
                if (!_codeRead && codeNote)
                {
                    Vector3 to = codeNote.position - cam.transform.position;
                    if (to.magnitude < 2.6f && Vector3.Angle(cam.transform.forward, to) < 40f) _codeRead = true;
                }
                return _codeRead || !codeNote ? Step.Locker : Step.ReadCode;
            }
            if (_gun && Held(_gun.GetComponent<XRGrabInteractable>())) _gunTaken = true;
            if (!_gunTaken && !roboticsOpen && _gun) return Step.TakeGun;
            if (_fuseBox && !_fuseBox.Done && !roboticsOpen) return Step.Fuses;
            if (_robotics && !roboticsOpen) return Step.Robotics;
            if (!gs.ClampsReleased) return Step.Clamps;
            if (!gs.ShuttersOpen) return Step.Shutters;
            if (_antenna && !gs.CommsDone) return Step.Antenna;
            return Step.Launch;
        }

        void Enter(Step s, GameState gs)
        {
            _step = s;
            _stepSince = Time.time;
            _enteredAt = Time.time;
            if (s == Step.Done)
            {
                _queued = null;
                SetVisible(false);
                if (banner) banner.gameObject.SetActive(false);
                return;
            }
            // the first line waits a moment so the player can look around
            if (s == Step.Flashlight) Invoke(nameof(SayIntro), 3f);
            else Say(StepVoice[(int)s], true);
            ShowBanner(StepText[(int)s]);
            string plain = StepText[(int)s].Split('\n')[0];
            if (s == Step.Power)
                gs.SetObjective("Find 3 power cells and restore power (" + (_power ? _power.Inserted : 0) + "/3)");
            else gs.SetObjective(plain + " (" + StepText[(int)s].Split('\n')[1].Replace("<size=70%>", "").Replace("</size>", "") + ")");
        }

        void SayIntro() { if (_step == Step.Flashlight) Say("intro", true); }

        void Extras(GameState gs)
        {
            if (_step == Step.Power && !_saidCell && HeldCell() != null) { _saidCell = true; Say("cell"); }
            if (_step == Step.Filter && !_saidFilter && HeldFilter()) { _saidFilter = true; Say("filter"); }
            if (_step == Step.Fuses && !_saidFuse && HeldFuse() != null) { _saidFuse = true; Say("fuse"); }
            if (!_saidMonster && _stalker && _stalker.Active)
            {
                var cam = Camera.main;
                Vector3 to = _stalker.transform.position + Vector3.up * 1.2f - cam.transform.position;
                if (Vector3.Angle(cam.transform.forward, to) < 45f && to.magnitude < 12f) { _saidMonster = true; Say("monster", true); }
            }
        }

        // ------------------------------------------------------------------ targets
        static bool Held(XRGrabInteractable g)
        {
            if (!g || !g.isSelected) return false;
            foreach (var it in g.interactorsSelecting) if (!(it is XRSocketInteractor)) return true;
            return false;
        }

        static bool InSocket(XRGrabInteractable g)
        {
            if (!g || !g.isSelected) return false;
            foreach (var it in g.interactorsSelecting) if (it is XRSocketInteractor) return true;
            return false;
        }

        PowerCell HeldCell()
        {
            foreach (var c in FindObjectsByType<PowerCell>(FindObjectsSortMode.None))
                if (Held(c.GetComponent<XRGrabInteractable>())) return c;
            return null;
        }

        Fuse HeldFuse()
        {
            foreach (var f in FindObjectsByType<Fuse>(FindObjectsSortMode.None))
                if (Held(f.GetComponent<XRGrabInteractable>())) return f;
            return null;
        }

        bool HeldFilter()
        {
            var f = FindFirstObjectByType<FilterCartridge>();
            return f && Held(f.GetComponent<XRGrabInteractable>());
        }

        bool FindTarget(out Vector3 p)
        {
            p = Vector3.zero;
            var cam = Camera.main;
            Transform t = null;
            float up = 0.35f;
            switch (_step)
            {
                case Step.Flashlight: if (Flashlight.Instance) t = Flashlight.Instance.transform; break;
                case Step.Hatch: if (_airlock) { p = _airlock.transform.position + Vector3.up * 1.6f; return true; } break;
                case Step.Power:
                    if (HeldCell() != null) { if (_power) t = _power.transform; up = 1.3f; break; }
                    float best = float.MaxValue;
                    foreach (var c in FindObjectsByType<PowerCell>(FindObjectsSortMode.None))
                    {
                        if (InSocket(c.GetComponent<XRGrabInteractable>())) continue;
                        float d = (c.transform.position - cam.transform.position).sqrMagnitude;
                        if (d < best) { best = d; t = c.transform; }
                    }
                    break;
                case Step.Filter:
                    if (HeldFilter()) { if (_scrubber) t = _scrubber.transform; up = 1.3f; }
                    else { var f = FindFirstObjectByType<FilterCartridge>(); if (f) t = f.transform; }
                    break;
                case Step.ReadCode: t = codeNote; break;
                case Step.Locker: if (_locker) { p = _locker.transform.position + new Vector3(0.48f, 1.75f, -0.1f); return true; } break;
                case Step.TakeGun: if (_gun) t = _gun.transform; break;
                case Step.Robotics: if (_robotics) { p = _robotics.transform.position + Vector3.up * 1.6f; return true; } break;
                case Step.Clamps: if (_arm) t = _arm.transform; up = 1.5f; break;
                case Step.Shutters: if (_shutters) t = _shutters.transform; up = 1.5f; break;
                case Step.Valve: if (_valve && _valve.wheel) { t = _valve.wheel.transform; up = 0.3f; } break;
                case Step.Medkit: if (_medkit && _medkit.gameObject.activeInHierarchy && !Held(_medkit.GetComponent<XRGrabInteractable>())) t = _medkit.transform; break;
                case Step.Fuses:
                    if (HeldFuse() != null) { if (_fuseBox) t = _fuseBox.sockets[1].transform; up = 0.45f; break; }
                    float bf = float.MaxValue;
                    foreach (var fz in FindObjectsByType<Fuse>(FindObjectsSortMode.None))
                    {
                        if (InSocket(fz.GetComponent<XRGrabInteractable>())) continue;
                        float d = (fz.transform.position - cam.transform.position).sqrMagnitude;
                        if (d < bf) { bf = d; t = fz.transform; }
                    }
                    break;
                case Step.Antenna: if (_antenna && _antenna.crank) { t = _antenna.crank.transform; up = 0.35f; } break;
                case Step.Launch: if (_quiz) t = _quiz.transform; up = 1.9f; break;
            }
            if (!t) return false;
            p = t.position + Vector3.up * up;
            return true;
        }

        // ------------------------------------------------------------------ path through the station (doorways, not walls)
        void BuildLinks()
        {
            if (nodes == null || nodes.Length == 0) return;
            // closed hatches and the locker door would cut the graph: ignore them while linking
            var off = new List<Collider>();
            foreach (var h in FindObjectsByType<HatchDoor>(FindObjectsSortMode.None))
                if (h.blocker && h.blocker.enabled) { h.blocker.enabled = false; off.Add(h.blocker); }
            _links = new List<int>[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                _links[i] = new List<int>();
                for (int j = 0; j < nodes.Length; j++)
                {
                    if (i == j || !nodes[i] || !nodes[j]) continue;
                    Vector3 a = N(i), b = N(j);
                    if ((a - b).magnitude <= 6.5f && !Physics.Linecast(a, b, walls, QueryTriggerInteraction.Ignore)) _links[i].Add(j);
                }
            }
            foreach (var c in off) c.enabled = true;
        }

        Vector3 N(int i) { return nodes[i].position + Vector3.up * 1.2f; }

        bool Clear(Vector3 a, Vector3 b)
        {
            RaycastHit hit;
            if (!Physics.Linecast(a, b, out hit, walls, QueryTriggerInteraction.Ignore)) return true;
            return (hit.point - b).magnitude < 0.6f;   // only the target itself is in the way
        }

        int Nearest(Vector3 p, bool needClear)
        {
            int best = -1;
            float bd = float.MaxValue;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!nodes[i]) continue;
                float d = (N(i) - p).sqrMagnitude;
                if (d < bd && (!needClear || ClearIgnoringDoors(p, N(i)))) { bd = d; best = i; }
            }
            if (best < 0 && needClear) return Nearest(p, false);
            return best;
        }

        bool ClearIgnoringDoors(Vector3 a, Vector3 b)
        {
            RaycastHit hit;
            if (!Physics.Linecast(a, b, out hit, walls, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.GetComponentInParent<HatchDoor>() != null || (hit.point - b).magnitude < 0.6f;
        }

        Vector3 Waypoint(Vector3 eye, Vector3 target)
        {
            if (Clear(eye, target) || _links == null) return target;
            int s = Nearest(eye, true), g = Nearest(target, true);
            if (s < 0 || g < 0) return target;
            // breadth-first search over the node graph
            var prev = new int[nodes.Length];
            for (int i = 0; i < prev.Length; i++) prev[i] = -2;
            var q = new Queue<int>();
            q.Enqueue(s);
            prev[s] = -1;
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                if (c == g) break;
                foreach (int n in _links[c]) if (prev[n] == -2) { prev[n] = c; q.Enqueue(n); }
            }
            if (prev[g] == -2) return target;
            var path = new List<int>();
            for (int c = g; c != -1; c = prev[c]) path.Add(c);
            path.Reverse();
            // aim at the furthest node on the path that can be seen from here
            Vector3 wp = N(path[0]);
            for (int k = path.Count - 1; k >= 0; k--)
                if (ClearIgnoringDoors(eye, N(path[k]))) { wp = N(path[k]); break; }
            if ((wp - eye).magnitude < 1.2f && path.Count > 1)
            {
                int idx = path.IndexOf(Nearest(wp, false));
                if (idx >= 0 && idx + 1 < path.Count) wp = N(path[idx + 1]);
            }
            return wp;
        }

        // ------------------------------------------------------------------ visuals
        void SetVisible(bool on)
        {
            if (arrow) arrow.gameObject.SetActive(on);
            if (_arrowIcon) _arrowIcon.enabled = on;
            if (marker) marker.gameObject.SetActive(on);
        }

        void ShowBanner(string text)
        {
            if (!showBanners || !banner || string.IsNullOrEmpty(text)) return;
            banner.text = "<size=55%><color=#88CCFF>OBJECTIVE</color></size>\n" + text;
            banner.gameObject.SetActive(true);
            _bannerUntil = Time.unscaledTime + 8f;
            var cam = Camera.main.transform;
            Vector3 f = Flat(cam.forward);
            banner.transform.position = cam.position + f * 1.6f + Vector3.up * 0.15f;
            banner.transform.rotation = Quaternion.LookRotation(f);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }

        void Visuals(Camera cam, GameState gs)
        {
            bool show = _step != Step.Done && _hasTarget && !gs.Teleporting && Time.timeScale > 0f;
            SetVisible(show);
            Transform head = cam.transform;

            if (banner && banner.gameObject.activeSelf)
            {
                // follow the head lazily so it stays readable, then fade away
                Vector3 f = Flat(head.forward);
                Vector3 want = head.position + f * 1.6f + Vector3.up * 0.15f;
                banner.transform.position = Vector3.Lerp(banner.transform.position, want, Time.unscaledDeltaTime * 1.5f);
                banner.transform.rotation = Quaternion.Slerp(banner.transform.rotation, Quaternion.LookRotation(banner.transform.position - head.position), Time.unscaledDeltaTime * 3f);
                float left = _bannerUntil - Time.unscaledTime;
                banner.alpha = Mathf.Clamp01(left / 1.2f);
                if (left <= 0f) banner.gameObject.SetActive(false);
            }
            if (!show) return;

            // arrow: floats in front of the chest, turns to the next waypoint
            Vector3 fwd = Flat(head.forward);
            Vector3 want2 = head.position + fwd * 0.7f - Vector3.up * 0.42f;
            _arrowPos = _arrowPos == Vector3.zero ? want2 : Vector3.Lerp(_arrowPos, want2, Time.deltaTime * 6f);
            arrow.position = _arrowPos;
            Vector3 to = _waypoint - _arrowPos;
            float dist = Vector3.Distance(new Vector3(head.position.x, 0f, head.position.z), new Vector3(_target.x, 0f, _target.z));
            Vector3 dir = Flat(to);
            if (dist < 1.4f) dir = (_target - _arrowPos).normalized;   // right here: point at it, even downwards
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            _arrowYaw = Mathf.LerpAngle(_arrowYaw, yaw, Time.deltaTime * 8f);
            float pitch = dist < 1.4f ? -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg : 0f;
            arrow.rotation = Quaternion.Euler(pitch, _arrowYaw, 0f);
            float bob = Mathf.Sin(Time.time * 3f) * 0.012f;
            arrow.position += Vector3.up * bob;
            if (arrowLabel) arrowLabel.gameObject.SetActive(false);   // words replaced by the goal icon
            if (!_arrowIcon)
            {
                _arrowIcon = Icons.Make("GoalIcon", transform, Vector3.zero, 0.09f, 2, new Color(1f, 0.78f, 0.25f, 1f), Color.clear,
                                        Resources.Load<Texture2D>("DO_Icons"), Icons.Flashlight);
                _arrowIcon.sharedMaterial.renderQueue = 4000;   // over the walls, like the arrow
                _arrowIcon.sharedMaterial.SetFloat("_ZTest", 8f);   // Always
            }
            int ic = CurrentIcon;
            if (ic != _arrowIconShown) { _arrowIconShown = ic; if (ic >= 0) Icons.SetIcon(_arrowIcon, ic); }
            _arrowIcon.enabled = ic >= 0;
            Vector3 ip = _arrowPos + Vector3.up * 0.11f;
            _arrowIcon.transform.position = ip;
            _arrowIcon.transform.rotation = Quaternion.LookRotation(ip - head.position);

            // marker above the target, spins and pulses
            marker.position = _target + Vector3.up * (0.1f + Mathf.Sin(Time.time * 2.5f) * 0.05f);
            marker.rotation = Quaternion.Euler(0f, Time.time * 120f, 0f);
            float s = 0.12f * Mathf.Clamp(dist / 4f, 0.8f, 2.2f);
            marker.localScale = Vector3.one * s;
        }
    }
}
