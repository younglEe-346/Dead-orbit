using System.Collections.Generic;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// The thing on the station. It only moves while the player is NOT looking at it:
    ///  - it wakes up some time after the power comes back
    ///  - it appears at a waypoint out of sight, then hops from waypoint to waypoint towards the player
    ///  - once close and unseen, it glides straight at the player; touching the player is a blackout
    ///  - when the player looks at it, it freezes (a stinger plays the first time it is seen up close)
    ///  - holding the flashlight on it for a few seconds, or 3 rivet hits, drive it away for a while
    /// It never enters the capsule (no waypoints there) and stops for good when the game is finished.
    /// With an Animator (the rigged creature): Creep while it glides, Idle (random start) while frozen or after a hop, Hit when shot.
    /// Without one it falls back to swapping between a few still poses.
    /// </summary>
    public class Stalker : MonoBehaviour
    {
        public Transform[] nodes;
        public GameObject[] poses;
        public Animator animator;     // rigged creature; null = pose-swap fallback
        public float wakeDelay = 25f;
        public float cooldownAfterRepel = 45f;
        public float cooldownAfterCatch = 60f;
        public float glideSpeed = 1.2f;
        public float glideRange = 4.5f;
        public float catchDistance = 0.75f;
        public float seenAngle = 50f;
        public int hitsToRepel = 3;
        public float lightToRepel = 3f;
        public LayerMask walls = 1;   // Default

        enum State { Dormant, Hidden, Hunting }
        State _state = State.Dormant;
        float _timer, _hopTimer, _poseTimer, _lightTime, _stunUntil, _lastStinger = -99f, _lastSkitter, _graphTime = -99f;
        int _hits, _node = -1;
        bool _wasSeen;
        string _anim;
        List<int>[] _graph;

        public bool Active { get { return _state == State.Hunting; } }
        Vector3 Chest { get { return transform.position + Vector3.up * 1.45f; } }

        void Start()
        {
            Threat = 0f;
            Show(false);
            if (GameState.I)
            {
                GameState.I.PowerChanged += OnPower;
                if (GameState.I.PowerOn) OnPower(true);
            }
        }

        void OnDestroy()
        {
            if (GameState.I) GameState.I.PowerChanged -= OnPower;
        }

        void OnPower(bool on)
        {
            if (on && _state == State.Dormant) { _state = State.Hidden; _timer = wakeDelay; }
        }

        void Update()
        {
            var gs = GameState.I;
            if (!gs) return;
            if (gs.Finished)
            {
                Threat = 0f;
                if (_state != State.Dormant) { Show(false); _state = State.Dormant; }
                return;
            }
            if (_state == State.Dormant || gs.Teleporting) return;
            var cam = Camera.main;
            if (!cam) return;
            Vector3 eye = cam.transform.position;
            Vector3 feet = new Vector3(eye.x, transform.position.y, eye.z);

            if (_state == State.Hidden)
            {
                Threat = 0f;
                _timer -= Time.deltaTime;
                if (_timer <= 0f && !TryAppear(eye)) _timer = 3f;
                return;
            }

            float dist = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(eye.x, 0f, eye.z));
            Threat = Mathf.InverseLerp(14f, 2f, dist);
            bool seen = IsSeen(cam);

            // the flashlight held on it drives it away
            var fl = Flashlight.Instance;
            bool lit = fl && fl.On && fl.beam && dist < 10f &&
                       Vector3.Angle(fl.beam.transform.forward, Chest - fl.beam.transform.position) < 16f &&
                       !Physics.Linecast(fl.beam.transform.position, Chest, walls, QueryTriggerInteraction.Ignore);
            _lightTime = lit ? _lightTime + Time.deltaTime : Mathf.Max(0f, _lightTime - Time.deltaTime * 0.5f);
            if (_lightTime >= lightToRepel) { Repel(); return; }

            if (seen)
            {
                if (!_wasSeen && dist < 7f && Time.time - _lastStinger > 25f)
                {
                    _lastStinger = Time.time;
                    StationAudio.UI(Sfx.Stinger, 0.75f);
                    if (StationLights.I) StationLights.I.Flicker(0.4f);
                }
                _wasSeen = true;
                if (Time.time >= _stunUntil) Anim("Idle");
                return;   // frozen while watched
            }
            _wasSeen = false;
            if (Time.time < _stunUntil) return;

            // unseen: creep
            if (dist < catchDistance) { Catch(); return; }
            if (dist < glideRange && !Physics.Linecast(Chest, eye, walls, QueryTriggerInteraction.Ignore))
            {
                Vector3 to = feet - transform.position;
                to.y = 0f;
                transform.position += to.normalized * Mathf.Min(glideSpeed * Time.deltaTime, to.magnitude);
                Face(eye);
                Anim("Creep");
                _poseTimer -= Time.deltaTime;
                if (_poseTimer <= 0f) { _poseTimer = Random.Range(0.35f, 0.7f); RandomPose(); }
                if (Time.time - _lastSkitter > 2.2f) { _lastSkitter = Time.time; StationAudio.At(Sfx.Skitter, Chest, 0.8f, Random.Range(0.9f, 1.1f)); }
            }
            else
            {
                Anim("Idle");
                _hopTimer -= Time.deltaTime;
                if (_hopTimer <= 0f)
                {
                    _hopTimer = Random.Range(1.4f, 2.8f);
                    Hop(cam, eye);
                }
            }
        }

        // ------------------------------------------------------------------ public
        /// <summary>A rivet hit it.</summary>
        public void Hit(Vector3 point)
        {
            if (_state != State.Hunting) return;
            _hits++;
            Debug.Log("[DeadOrbit] Stalker hit " + _hits + "/" + hitsToRepel);
            StationAudio.At(Sfx.Impact, point, 1f, Random.Range(0.9f, 1.1f));
            _stunUntil = Time.time + 1.5f;
            RandomPose();
            Anim("Hit", 0f);
            if (_hits >= hitsToRepel) Repel();
        }

        /// <summary>Keeps it away for a while (the scripted blackout must not end in a catch).</summary>
        public void Hold(float seconds)
        {
            if (_state == State.Dormant) return;
            Vanish(seconds);
        }

        // ------------------------------------------------------------------ behaviour
        bool IsSeen(Camera cam)
        {
            Vector3 to = Chest - cam.transform.position;
            if (Vector3.Angle(cam.transform.forward, to) > seenAngle) return false;
            // seen if the chest or the head is in plain view
            return !Physics.Linecast(cam.transform.position, Chest, walls, QueryTriggerInteraction.Ignore) ||
                   !Physics.Linecast(cam.transform.position, transform.position + Vector3.up * 1.95f, walls, QueryTriggerInteraction.Ignore);
        }

        bool NodeVisible(Camera cam, Vector3 p)
        {
            Vector3 c = p + Vector3.up * 1.45f;
            if (Vector3.Angle(cam.transform.forward, c - cam.transform.position) > seenAngle + 10f) return false;
            return !Physics.Linecast(cam.transform.position, c, walls, QueryTriggerInteraction.Ignore);
        }

        bool TryAppear(Vector3 eye)
        {
            BuildGraph();
            var cam = Camera.main;
            int start = Nearest(eye);
            if (start < 0) return false;
            var hops = Bfs(start);
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!nodes[i] || hops[i] < 0) continue;            // unreachable (behind a closed hatch)
                float d = Vector3.Distance(nodes[i].position, eye);
                if (d < 7f || NodeVisible(cam, nodes[i].position)) continue;
                float score = Mathf.Abs(d - 11f) + Random.value * 3f;  // around 11 m away, a bit random
                if (score < bestScore) { bestScore = score; best = i; }
            }
            if (best < 0) return false;
            _node = best;
            transform.position = nodes[best].position;
            Face(eye);
            RandomPose();
            Show(true);
            _state = State.Hunting;
            _hits = 0;
            _lightTime = 0f;
            _hopTimer = Random.Range(2f, 4f);
            StationAudio.At(Sfx.Whisper, Chest, 0.9f, 0.75f);
            return true;
        }

        void Hop(Camera cam, Vector3 eye)
        {
            if (Time.time - _graphTime > 8f) BuildGraph();
            int target = Nearest(eye);
            if (_node < 0 || target < 0) { _node = Nearest(transform.position); return; }
            if (target == _node) return;   // same room: the glide takes over once in range
            var hops = Bfs(target);
            int next = -1, bestHop = hops[_node] < 0 ? int.MaxValue : hops[_node];
            foreach (int n in _graph[_node])
            {
                if (hops[n] < 0 || hops[n] >= bestHop) continue;
                if (NodeVisible(cam, nodes[n].position)) continue;   // never pop up in plain view
                bestHop = hops[n];
                next = n;
            }
            if (next < 0) return;
            _node = next;
            transform.position = nodes[next].position + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
            Face(eye);
            RandomPose();
            Anim("Idle", Random.value);
            if (Vector3.Distance(transform.position, eye) < 9f && Random.value < 0.5f)
                StationAudio.At(Random.value < 0.5f ? Sfx.Skitter : Sfx.Creak, Chest, 0.7f, Random.Range(0.85f, 1.1f));
        }

        void Catch()
        {
            Vanish(cooldownAfterCatch);
            StartCoroutine(CatchRoutine());
        }

        System.Collections.IEnumerator CatchRoutine()
        {
            if (JumpScare.I) yield return JumpScare.I.CaughtFace();   // its face fills the view first
            else { StationAudio.UI(Sfx.Shriek, 1f); StationAudio.UI(Sfx.Stinger, 0.8f); }
            if (StationLights.I) StationLights.I.Flicker(1f);
            if (GameState.I) GameState.I.Caught();
        }

        /// <summary>0 when it is away, 1 when it is right next to the player (drives the music and heartbeat).</summary>
        public static float Threat { get; private set; }

        void Repel()
        {
            Debug.Log("[DeadOrbit] Stalker repelled");
            StationAudio.At(Sfx.Shriek, Chest, 1f, Random.Range(0.95f, 1.1f));
            if (StationLights.I) StationLights.I.Flicker(0.6f);
            Vanish(cooldownAfterRepel);
        }

        void Vanish(float cooldown)
        {
            Show(false);
            _state = State.Hidden;
            _timer = cooldown;
            _node = -1;
            _lightTime = 0f;
        }

        // ------------------------------------------------------------------ helpers
        void Show(bool on)
        {
            foreach (Transform c in transform) c.gameObject.SetActive(on);
            var col = GetComponent<Collider>();
            if (col) col.enabled = on;   // the rivet gun can only hit it while it is there
            if (on)
            {
                RandomPose();
                _anim = null;
                Anim("Idle", Random.value);
                if (animator && animator.isActiveAndEnabled) animator.Update(0f);   // no bind-pose frame (it culls while unseen)
            }
        }

        /// <summary>Cross-fades to an Animator state once (not every frame); start >= 0 jumps there at that normalized time.</summary>
        void Anim(string state, float start = -1f)
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            if (start < 0f && state == _anim) return;
            _anim = state;
            if (start >= 0f) animator.Play(state, 0, start);
            else animator.CrossFadeInFixedTime(state, 0.2f);
        }

        void RandomPose()
        {
            if (animator || poses == null || poses.Length == 0) return;
            int k = Random.Range(0, poses.Length);
            for (int i = 0; i < poses.Length; i++) if (poses[i]) poses[i].SetActive(i == k);
        }

        void Face(Vector3 eye)
        {
            Vector3 to = eye - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(to);
        }

        int Nearest(Vector3 p)
        {
            int best = -1;
            float bd = float.MaxValue;
            Vector3 from = new Vector3(p.x, 1.2f, p.z);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!nodes[i]) continue;
                Vector3 n = nodes[i].position + Vector3.up * 1.2f;
                float d = (n - from).sqrMagnitude;
                if (d < bd && !Physics.Linecast(from, n, walls, QueryTriggerInteraction.Ignore)) { bd = d; best = i; }
            }
            return best;
        }

        void BuildGraph()
        {
            _graphTime = Time.time;
            _graph = new List<int>[nodes.Length];
            for (int i = 0; i < nodes.Length; i++) _graph[i] = new List<int>();
            for (int i = 0; i < nodes.Length; i++)
                for (int j = i + 1; j < nodes.Length; j++)
                {
                    if (!nodes[i] || !nodes[j]) continue;
                    Vector3 a = nodes[i].position + Vector3.up * 1.2f, b = nodes[j].position + Vector3.up * 1.2f;
                    if ((a - b).sqrMagnitude > 6.5f * 6.5f) continue;
                    if (Physics.Linecast(a, b, walls, QueryTriggerInteraction.Ignore)) continue;   // a wall or a closed hatch
                    _graph[i].Add(j);
                    _graph[j].Add(i);
                }
        }

        int[] Bfs(int from)
        {
            if (_graph == null) BuildGraph();
            var d = new int[nodes.Length];
            for (int i = 0; i < d.Length; i++) d[i] = -1;
            var q = new Queue<int>();
            d[from] = 0;
            q.Enqueue(from);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                foreach (int n in _graph[c]) if (d[n] < 0) { d[n] = d[c] + 1; q.Enqueue(n); }
            }
            return d;
        }
    }
}
