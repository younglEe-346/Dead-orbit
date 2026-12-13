using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Wrist screen on the left glove, with no words: a ring of air (green, then amber, then red as the CO2 rises)
    /// around a lungs icon, a battery bar for the flashlight, and the icon of the current goal.
    /// Built at run time, so it needs no prefab. Raise your left hand and look at it.
    /// </summary>
    public class WristHud : MonoBehaviour
    {
        public static WristHud I { get; private set; }
        /// <summary>The screen root, so the suit cuff can carry it.</summary>
        public Transform Root { get; private set; }

        [Tooltip("Where the screen sits on the left controller: the back of the wrist, on the suit cuff.")]
        public Vector3 screenPosition = new Vector3(-0.104f, -0.02f, -0.19f);
        [Tooltip("The quads are read from their -Z side: forward = into the wrist, so the face looks out of the back of the wrist.")]
        public Vector3 screenForward = new Vector3(1f, 0f, 0f);
        [Tooltip("Top of the screen (towards the little finger = away from you when you check the wrist).")]
        public Vector3 screenUp = new Vector3(0f, -1f, 0f);

        Renderer _ring, _lungs, _bar, _battery, _goal, _panel;
        float _timer;
        int _goalIcon = -2;

        static readonly Color Green = new Color(0.35f, 1f, 0.55f, 1f);
        static readonly Color Amber = new Color(1f, 0.72f, 0.2f, 1f);
        static readonly Color Red = new Color(1f, 0.25f, 0.2f, 1f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.12f);

        void Awake() { I = this; }

        void Start()
        {
            var hand = GameObject.Find("LeftHand (Smooth locomotion)");
            if (!hand) { Debug.LogWarning("[DeadOrbit] Left hand not found: wrist display disabled."); enabled = false; return; }
            var atlas = Resources.Load<Texture2D>("DO_Icons");

            var go = new GameObject("WristHud");
            Root = go.transform;
            Root.SetParent(hand.transform, false);
            Root.localPosition = screenPosition;
            Root.localRotation = Quaternion.LookRotation(screenForward, screenUp);

            // the quads are seen from their -Z side, like the text that used to be here
            _panel = Icons.Make("Panel", Root, Vector3.zero, 0.072f, 3, new Color(0.3f, 0.85f, 1f, 0.7f), new Color(0.02f, 0.05f, 0.09f, 0.82f), null, 0, 0.115f);
            _ring = Icons.Make("AirRing", Root, new Vector3(-0.03f, 0f, -0.001f), 0.054f, 0, Green, Dim);
            _ring.sharedMaterial.SetFloat("_Thickness", 0.2f);
            _lungs = Icons.Make("AirIcon", Root, new Vector3(-0.03f, 0f, -0.0015f), 0.026f, 2, Color.white, Color.clear, atlas, Icons.Lungs);
            _battery = Icons.Make("BatteryIcon", Root, new Vector3(0.008f, 0.017f, -0.001f), 0.02f, 2, Color.white, Color.clear, atlas, Icons.Battery);
            _bar = Icons.Make("BatteryBar", Root, new Vector3(0.036f, 0.017f, -0.001f), 0.011f, 1, Green, Dim, null, 0, 0.032f);
            _goal = Icons.Make("GoalIcon", Root, new Vector3(0.025f, -0.014f, -0.001f), 0.032f, 2, Amber, Color.clear, atlas, Icons.Flashlight);
        }

        void Update()
        {
            if (!_ring) return;
            var gs = GameState.I;
            float air = gs != null ? 1f - gs.Co2 : 1f;
            Color ac = air > 0.6f ? Green : (air > 0.3f ? Amber : Red);
            if (air <= 0.3f) ac.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 5f));   // low air: it blinks
            _ring.sharedMaterial.SetFloat("_Fill", air);
            _ring.sharedMaterial.SetColor("_Color", ac);
            _lungs.sharedMaterial.SetColor("_Color", air > 0.3f ? Color.white : ac);

            var fl = Flashlight.Instance;
            bool hasLight = fl && gs != null && gs.Started;
            _bar.enabled = _battery.enabled = hasLight;
            if (hasLight)
            {
                float b = fl.battery;
                Color bc = b > 0.4f ? Green : (b > 0.15f ? Amber : Red);
                _bar.sharedMaterial.SetFloat("_Fill", b);
                _bar.sharedMaterial.SetColor("_Color", bc);
            }

            if (_goal.enabled)
            {
                var c = Amber;
                c.a = 0.7f + 0.3f * Mathf.Sin(Time.time * 3f);
                _goal.sharedMaterial.SetColor("_Color", c);
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.25f;
            int icon = Guide.I ? Guide.I.CurrentIcon : -1;
            if (icon != _goalIcon)
            {
                _goalIcon = icon;
                _goal.enabled = icon >= 0;
                if (icon >= 0) Icons.SetIcon(_goal, icon);
            }
        }
    }
}
