using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// A no-words map of the station: every module is a glowing outline, the player is a white dot with a heading line,
    /// the current goal is a blinking amber pin, locked hatches are red bars.
    /// Wall mode: a flat panel on a wall (forward = up). Wrist mode: a small world-aligned hologram that pops up
    /// above the right wrist when the player looks at it, so the pin points the real way to go.
    /// </summary>
    public class StationMap : MonoBehaviour
    {
        [Tooltip("Rooms seen from above: x, z of the centre, then width along x, depth along z (metres).")]
        public Vector4[] rooms;
        public HatchDoor[] hatches;
        [Tooltip("Map metres per station metre.")]
        public float scale = 0.033f;
        public float dotSize = 0.05f;
        [Header("Wrist mode")]
        public bool wrist;
        public Transform anchor;
        public Vector3 anchorOffset = new Vector3(-0.104f, -0.02f, -0.19f);
        public float lift = 0.11f;

        static readonly Color RoomEdge = new Color(0.35f, 0.85f, 1f, 0.9f);
        static readonly Color RoomFill = new Color(0.1f, 0.45f, 0.7f, 0.28f);
        static readonly Color Amber = new Color(1f, 0.72f, 0.2f, 1f);
        static readonly Color Red = new Color(1f, 0.28f, 0.22f, 1f);

        Transform _content;
        Renderer _you, _heading, _goal, _goalRing;
        Renderer[] _hatchBars;
        Vector2 _centre;
        float _shown;

        void Start()
        {
            if (rooms == null || rooms.Length == 0) { enabled = false; return; }
            var atlas = Resources.Load<Texture2D>("DO_Icons");
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            foreach (var r in rooms)
            {
                min = Vector2.Min(min, new Vector2(r.x - r.z * 0.5f, r.y - r.w * 0.5f));
                max = Vector2.Max(max, new Vector2(r.x + r.z * 0.5f, r.y + r.w * 0.5f));
            }
            _centre = (min + max) * 0.5f;

            var c = new GameObject("MapContent");
            c.layer = gameObject.layer;
            _content = c.transform;
            _content.SetParent(transform, false);

            {
                // dark backing board a little larger than the station
                Vector2 size = (max - min) * scale + Vector2.one * dotSize * 3f;
                Icons.Make("Board", _content, new Vector3(0f, 0f, 0.002f), size.y, 3, new Color(0.3f, 0.85f, 1f, 0.5f), new Color(0.01f, 0.03f, 0.06f, 0.88f), null, 0, size.x);
            }
            for (int i = 0; i < rooms.Length; i++)
            {
                var r = rooms[i];
                Icons.Make("Room" + i, _content, Map(new Vector3(r.x, 0f, r.y), 0f), r.w * scale, 3, RoomEdge, RoomFill, null, 0, r.z * scale);
            }
            _hatchBars = new Renderer[hatches != null ? hatches.Length : 0];
            for (int i = 0; i < _hatchBars.Length; i++)
            {
                if (!hatches[i]) continue;
                _hatchBars[i] = Icons.Make("Hatch" + i, _content, Map(hatches[i].transform.position, 0.001f), 1.6f * scale, 3, Red, Red, null, 0, dotSize * 0.45f);
            }
            _goalRing = Icons.Make("GoalRing", _content, Vector3.zero, dotSize * 1.6f, 0, Amber, new Color(1f, 0.7f, 0.2f, 0f), null, 0);
            _goalRing.sharedMaterial.SetFloat("_Thickness", 0.18f);
            _goal = Icons.Make("Goal", _content, Vector3.zero, dotSize * 1.2f, 2, Amber, Color.clear, atlas, Icons.Pin);
            _heading = Icons.Make("Heading", _content, Vector3.zero, dotSize * 0.22f, 1, Color.white, Color.white, null, 0, dotSize * 1.3f);
            _you = Icons.Make("You", _content, Vector3.zero, dotSize, 4, Color.white, Color.white);
            if (wrist) transform.localScale = Vector3.zero;
        }

        Vector3 Map(Vector3 world, float lift)
        {
            return new Vector3((world.x - _centre.x) * scale, (world.z - _centre.y) * scale, -lift);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam || !_content) return;
            if (wrist && !Wrist(cam)) return;

            // player
            Vector3 p = cam.transform.position;
            _you.transform.localPosition = Map(p, 0.004f);
            float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 4f);
            _you.transform.localScale = Vector3.one * dotSize * pulse;
            Vector3 f = cam.transform.forward; f.y = 0f;
            float yaw = Mathf.Atan2(f.z, f.x) * Mathf.Rad2Deg;                    // angle in the map plane (x right, z up)
            _heading.transform.localRotation = Quaternion.Euler(0f, 0f, yaw);
            _heading.transform.localPosition = _you.transform.localPosition + Quaternion.Euler(0f, 0f, yaw) * new Vector3(dotSize * 0.65f, 0f, 0.0005f);

            // goal
            var g = Guide.I;
            bool hasGoal = g && g.HasTarget;
            _goal.enabled = _goalRing.enabled = hasGoal;
            if (hasGoal)
            {
                Vector3 gp = Map(g.Target, 0.003f);
                _goal.transform.localPosition = gp + new Vector3(0f, dotSize * 0.45f, 0f);
                float blink = Mathf.Repeat(Time.time, 1.2f) / 1.2f;
                _goalRing.transform.localPosition = gp;
                _goalRing.transform.localScale = Vector3.one * dotSize * (0.8f + 1.6f * blink);
                var rc = Amber; rc.a = 1f - blink;
                _goalRing.sharedMaterial.SetColor("_Color", rc);
            }

            // hatches: red while they block the way
            for (int i = 0; i < _hatchBars.Length; i++)
                if (_hatchBars[i]) _hatchBars[i].enabled = hatches[i] && !hatches[i].IsOpen;
        }

        /// <summary>Wrist mode: follow the left wrist, stay level and world-aligned, and show only while looked at.</summary>
        bool Wrist(Camera cam)
        {
            if (!anchor) return false;
            Vector3 wristPos = anchor.TransformPoint(anchorOffset);
            Vector3 to = wristPos - cam.transform.position;
            bool look = to.magnitude < 0.75f && Vector3.Angle(cam.transform.forward, to) < 30f;
            _shown = Mathf.MoveTowards(_shown, look ? 1f : 0f, Time.unscaledDeltaTime * (look ? 4f : 6f));
            float k = Mathf.SmoothStep(0f, 1f, _shown);
            transform.localScale = Vector3.one * k;
            if (k <= 0.001f) return false;
            transform.position = wristPos + Vector3.up * lift * k;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);                   // lies flat, faces up, world-aligned
            return true;
        }
    }
}
