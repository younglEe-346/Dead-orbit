using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Everything that makes the game easier on a first-time player:
    ///  - two picture cards at the start, COMFORT or IMMERSIVE (comfort is chosen if the player just carries on)
    ///  - comfort: darkened edges while walking, step turning, slow gentle flicker
    ///  - two extra pause menu buttons: reset height (seated or short players) and bring my things
    ///  - anything dropped on the floor floats back up to waist height, so nobody has to bend down
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class Comfort : MonoBehaviour
    {
        public Material overlayMaterial;           // DeadOrbit/Overlay
        public Material comfortPicture, immersivePicture;
        public float eyeHeight = 1.6f;

        public static int Choice { get; private set; } = -1;     // -1 not chosen, 0 comfort, 1 immersive
        public static bool IsComfort { get { return Choice != 1; } }
        public float Frost { get; set; }                          // 0..1, set by the atmosphere

        static float _height;                                     // kept across a restart

        XROrigin _rig;
        StickLocomotion _move;
        Renderer _overlay;
        MaterialPropertyBlock _mpb;
        float _vignette, _shown;
        bool _menuWasOpen;
        readonly List<GameObject> _cards = new List<GameObject>();
        TextMeshPro _modeLabel;

        class Item { public XRGrabInteractable grab; public Rigidbody body; public Vector3 home; public float onFloor; }
        readonly List<Item> _items = new List<Item>();

        void Start()
        {
            _rig = FindFirstObjectByType<XROrigin>();
            _move = FindFirstObjectByType<StickLocomotion>();
            _mpb = new MaterialPropertyBlock();
            Apply();
            foreach (var g in FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var rb = g.GetComponent<Rigidbody>();
                if (!rb) continue;
                var it = new Item { grab = g, body = rb, home = g.transform.position };
                _items.Add(it);
                g.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { it.onFloor = 0f; it.body.useGravity = true; });
            }
            MenuButtons();
        }

        // ------------------------------------------------------------------ choice
        public void Choose(int choice)
        {
            Choice = choice;
            Apply();
            foreach (var c in _cards) if (c) Destroy(c);
            _cards.Clear();
            StationAudio.UI(Sfx.Chime, 0.6f);
        }

        void Apply()
        {
            if (_move) _move.smoothTurn = !IsComfort;
            StationLights.Calm = IsComfort;
            if (_modeLabel) _modeLabel.text = IsComfort ? "MODE: COMFORT" : "MODE: IMMERSIVE";
        }

        GameObject CloneButton(string name, string label, Transform parent, System.Action action)
        {
            var src = PauseMenu.I ? PauseMenu.I.restartButton : null;
            if (!src) return null;
            var go = Instantiate(src.gameObject, parent, false);
            go.name = name;
            var t = go.GetComponentInChildren<TextMeshPro>(true);
            if (t) t.text = label;
            go.GetComponent<XRSimpleInteractable>().selectEntered.AddListener(delegate (SelectEnterEventArgs a) { action(); });
            go.SetActive(true);
            return go;
        }

        void MenuButtons()
        {
            if (!PauseMenu.I || !PauseMenu.I.restartButton) return;
            var p = PauseMenu.I.restartButton.transform.parent;
            var at = PauseMenu.I.restartButton.transform.localPosition;
            var a = CloneButton("ResetHeight", "RESET HEIGHT", p, ResetHeight);
            var b = CloneButton("BringItems", "BRING MY THINGS", p, BringItems);
            var c = CloneButton("Mode", "", p, delegate { Choose(IsComfort ? 1 : 0); });
            // a second column beside the first, level with Resume / Checkpoint / Restart
            float top = PauseMenu.I.resumeButton.transform.localPosition.y;
            a.transform.localPosition = new Vector3(at.x + 0.44f, top, at.z);
            b.transform.localPosition = new Vector3(at.x + 0.44f, top - 0.1f, at.z);
            c.transform.localPosition = new Vector3(at.x + 0.44f, top - 0.2f, at.z);
            _modeLabel = c.GetComponentInChildren<TextMeshPro>(true);
            Apply();
        }

        void ShowCards()
        {
            var cam = Camera.main;
            if (!cam || !PauseMenu.I) return;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var rot = Quaternion.LookRotation(fwd);
            Vector3 centre = cam.transform.position + fwd * 0.75f + Vector3.down * 0.32f;
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                var go = CloneButton(i == 0 ? "CardComfort" : "CardImmersive", i == 0 ? "COMFORT" : "IMMERSIVE", transform, delegate { Choose(k); });
                if (!go) return;
                go.transform.SetPositionAndRotation(centre + rot * new Vector3((i == 0 ? -0.22f : 0.22f), 0f, 0f), rot);
                go.transform.localScale = Vector3.one * 0.95f;
                var pic = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(pic.GetComponent<Collider>());
                pic.transform.SetParent(go.transform, false);
                pic.transform.localPosition = new Vector3(0f, 0.17f, 0f);
                pic.transform.localScale = new Vector3(0.26f, 0.26f, 1f);
                var r = pic.GetComponent<Renderer>();
                r.sharedMaterial = i == 0 ? comfortPicture : immersivePicture;
                r.shadowCastingMode = ShadowCastingMode.Off;
                var col = go.GetComponent<BoxCollider>();                  // the picture can be touched too
                col.center = new Vector3(0f, 0.1f, 0.01f);
                col.size = new Vector3(0.4f, 0.34f, 0.05f);
                _cards.Add(go);
            }
        }

        // ------------------------------------------------------------------ helpers for the body
        public void ResetHeight()
        {
            var cam = Camera.main;
            if (cam) _height = eyeHeight - cam.transform.localPosition.y;
            StationAudio.UI(Sfx.Chime, 0.6f);
        }

        public void BringItems()
        {
            var cam = Camera.main;
            if (!cam) return;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            float side = -0.2f;
            foreach (var it in _items)
            {
                if (!it.grab || !it.grab.enabled || it.grab.isSelected || !it.grab.gameObject.activeInHierarchy) continue;
                if (!it.grab.GetComponent<Flashlight>() && !it.grab.GetComponent<RivetGun>()) continue;
                if (it.grab.GetComponent<RivetGun>() && !(GameState.I && GameState.I.WeaponUnlocked)) continue;
                Float(it, cam.transform.position + fwd * 0.55f + right * side + Vector3.down * 0.4f);
                side += 0.4f;
            }
            if (PauseMenu.I) PauseMenu.I.Resume();
        }

        static void Float(Item it, Vector3 at)
        {
            it.body.useGravity = false;
            if (!it.body.isKinematic) { it.body.linearVelocity = Vector3.zero; it.body.angularVelocity = Vector3.zero; }
            it.body.position = at;
            it.grab.transform.position = at;
            it.onFloor = 0f;
        }

        void Recall()
        {
            foreach (var it in _items)
            {
                var g = it.grab;
                if (!g || !g.enabled || g.isSelected || !g.gameObject.activeInHierarchy || it.body.isKinematic) { it.onFloor = 0f; continue; }
                Vector3 p = g.transform.position;
                if (p.y < -1f) { Float(it, it.home); continue; }
                it.onFloor = p.y < 0.3f ? it.onFloor + Time.deltaTime : 0f;
                if (it.onFloor > 3f) Float(it, new Vector3(p.x, 1.0f, p.z));
            }
        }

        /// <summary>The guide arrow, goal marker and tutorial card would draw over the pause menu.</summary>
        void ClearTheMenu()
        {
            bool open = PauseMenu.I && PauseMenu.I.IsOpen;
            if (open == _menuWasOpen) return;
            _menuWasOpen = open;
            var roots = new List<Transform>();
            if (Guide.I) { roots.Add(Guide.I.arrow); roots.Add(Guide.I.marker); }
            var tutorial = FindFirstObjectByType<Tutorial>();
            if (tutorial) roots.Add(tutorial.transform);
            foreach (var root in roots)
                if (root) foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = open;
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            _shown += Time.deltaTime;
            if (Choice < 0)
            {
                if (_cards.Count == 0 && _shown > 1.5f && _shown < 3f) ShowCards();
                if ((GameState.I && GameState.I.Started) || _shown > 30f) Choose(0);
            }
            Recall();
            ClearTheMenu();
        }

        void LateUpdate()
        {
            if (_height != 0f && _rig && _rig.CameraFloorOffsetObject)
            {
                var t = _rig.CameraFloorOffsetObject.transform;
                var lp = t.localPosition; lp.y = _height; t.localPosition = lp;
            }

            var cam = Camera.main;
            if (!cam || !overlayMaterial) return;
            if (!_overlay)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "ComfortOverlay";
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(cam.transform, false);
                q.transform.localPosition = new Vector3(0f, 0f, 0.3f);
                q.transform.localScale = new Vector3(1.6f, 1.6f, 1f);     // 1.6 / 0.3 = the shader's _Size
                _overlay = q.GetComponent<Renderer>();
                _overlay.sharedMaterial = overlayMaterial;
                _overlay.shadowCastingMode = ShadowCastingMode.Off;
            }
            // driven by the stick, not by rig movement: the ending and teleports must not darken the view
            bool walking = IsComfort && _move && _move.Walking;
            _vignette = Mathf.MoveTowards(_vignette, walking ? 0.92f : 0f, Time.deltaTime * 4f);
            bool on = _vignette > 0.01f || Frost > 0.01f;
            _overlay.enabled = on;
            if (!on) return;
            _mpb.SetFloat("_Vignette", _vignette);
            _mpb.SetFloat("_Frost", Frost);
            _overlay.SetPropertyBlock(_mpb);
        }
    }
}
