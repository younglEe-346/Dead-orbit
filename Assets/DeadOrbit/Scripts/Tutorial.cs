using System.Collections;
using UnityEngine;
using UnityEngine.XR;

namespace DeadOrbit
{
    /// <summary>
    /// Hands-on controller tutorial in the capsule, before anything else: WALK (left stick), TURN (right stick),
    /// GRAB (grip), LIGHT (trigger). One picture at a time, no sentences: the player must do each action to move on
    /// (it also moves on by itself after a while, so nobody gets stuck). Same layout on Quest 2 and Quest 3.
    /// It disappears for good once the flashlight is picked up.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        public Texture2D atlas;
        public float stepTimeout = 40f;
        const float CardSize = 0.9f;

        Renderer _picture;
        Renderer[] _dots;
        int _step = -1;
        float _stepSince, _progress;
        float _lastYaw;
        bool _finished;
        MaterialPropertyBlock _mpb;
        Transform _cam;

        void Start()
        {
            var tex = atlas ? atlas : Resources.Load<Texture2D>("DO_Tutorial");
            _picture = Icons.Make("Picture", transform, new Vector3(0f, 0.08f, 0f), CardSize, 5, Color.white, Color.clear, tex, 0);
            // a soft glow behind the card, so it sits in its own pool of space instead of floating on the wall
            var halo = Icons.Make("Halo", transform, new Vector3(0f, 0.08f, 0.03f), CardSize * 1.9f, 5, Color.white, Color.clear, Resources.Load<Texture2D>("DO_TutorialHalo"), 0);
            halo.sharedMaterial.SetVector("_Cell", new Vector4(0f, 0f, 1f, 1f));   // the whole texture, not an icon cell
            _dots = new Renderer[4];
            for (int i = 0; i < 4; i++)
                _dots[i] = Icons.Make("Dot" + i, transform, new Vector3((i - 1.5f) * 0.1f, -0.43f, -0.005f), 0.05f, 4, new Color(0.35f, 0.4f, 0.5f), Color.clear, null, 0);
            SetStep(0);
        }

        void Update()
        {
            if (_finished) return;
            if (!_cam && Camera.main) { _cam = Camera.main.transform; _lastYaw = _cam.eulerAngles.y; }
            if (GameState.I && GameState.I.Started) { StartCoroutine(Finish()); return; }
            bool done = false;
            switch (_step)
            {
                case 0: // walk: left stick pushed for a moment
                    _progress += Time.unscaledDeltaTime * (Stick(XRNode.LeftHand).magnitude > 0.5f ? 1f : 0f);
                    done = _progress > 1.0f;
                    break;
                case 1: // turn: right stick sideways, or the head turned a lot
                    _progress += Time.unscaledDeltaTime * (Mathf.Abs(Stick(XRNode.RightHand).x) > 0.5f ? 1f : 0f);
                    if (_cam && Mathf.Abs(Mathf.DeltaAngle(_lastYaw, _cam.eulerAngles.y)) > 70f) done = true;
                    done |= _progress > 0.8f;
                    break;
                case 2: // grab: grip on either controller
                    done = Pressed(XRNode.LeftHand, CommonUsages.gripButton) || Pressed(XRNode.RightHand, CommonUsages.gripButton);
                    break;
                case 3: // light: trigger
                    done = Pressed(XRNode.LeftHand, CommonUsages.triggerButton) || Pressed(XRNode.RightHand, CommonUsages.triggerButton);
                    break;
            }
            if (Time.time - _stepSince > stepTimeout) done = true;
            if (done) Next();

            // pulse the picture a little so it reads as "do this"
            float p = 1f + 0.012f * Mathf.Sin(Time.time * 3f);
            _picture.transform.localScale = new Vector3(CardSize * p, CardSize * p, 1f);
        }

        void Next()
        {
            StationAudio.UI(Sfx.Chime, 0.5f);
            Paint(_step, new Color(0.3f, 1f, 0.5f));
            if (_step >= 3) { StartCoroutine(Finish()); return; }
            SetStep(_step + 1);
        }

        void SetStep(int s)
        {
            _step = s;
            _stepSince = Time.time;
            _progress = 0f;
            if (_cam) _lastYaw = _cam.eulerAngles.y;
            int col = s % 2, row = s / 2;
            _picture.sharedMaterial.SetVector("_Cell", new Vector4(col * 0.5f, 1f - (row + 1) * 0.5f, 0.5f, 0.5f));
            Paint(s, new Color(1f, 0.75f, 0.2f));
        }

        void Paint(int i, Color c)
        {
            if (_dots == null || i < 0 || i >= _dots.Length) return;
            _dots[i].sharedMaterial.SetColor("_Color", c);
        }

        IEnumerator Finish()
        {
            if (_finished) yield break;
            _finished = true;
            Vector3 s = transform.localScale;
            yield return new WaitForSeconds(GameState.I && GameState.I.Started ? 0f : 1.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                transform.localScale = s * (1f - t);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        static Vector2 Stick(XRNode node)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            Vector2 v;
            return d.isValid && d.TryGetFeatureValue(CommonUsages.primary2DAxis, out v) ? v : Vector2.zero;
        }

        static bool Pressed(XRNode node, InputFeatureUsage<bool> usage)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            bool b;
            return d.isValid && d.TryGetFeatureValue(usage, out b) && b;
        }
    }
}
