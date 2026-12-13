using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Maintenance locker in the airlock, with a keypad. The clue on its door asks for two facts
    /// the player meets on the way (minutes per orbit, number of power cells), so the code is 9 0 3.
    /// When it opens, the rivet gun inside can be taken.
    /// </summary>
    public class WeaponLocker : MonoBehaviour
    {
        public string code = "903";
        public XRSimpleInteractable[] digitKeys = new XRSimpleInteractable[10];   // index = digit
        public XRSimpleInteractable clearKey, enterKey;
        public TextMeshPro display;
        public Transform door;          // hinged on its local Y axis
        public float openAngle = -105f;
        public RivetGun gun;

        string _typed = "";
        bool _open, _busy;
        float _lastPress;

        public bool IsOpen { get { return _open; } }

        void Start()
        {
            for (int i = 0; i < digitKeys.Length; i++)
            {
                int d = i;
                if (digitKeys[i]) digitKeys[i].selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Press(d.ToString()); });
            }
            if (clearKey) clearKey.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Press("C"); });
            if (enterKey) enterKey.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Press("E"); });
            if (gun) gun.SetLocked(true);
            Refresh();
        }

        void Press(string k)
        {
            if (_open || _busy) return;
            if (Time.time - _lastPress < 0.15f) return;   // poke and grab can both fire
            _lastPress = Time.time;
            StationAudio.At(Sfx.Key, transform.position, 0.7f, k == "E" ? 0.8f : 1f + 0.03f * (k[0] % 10));
            if (k == "C") _typed = "";
            else if (k == "E") { StartCoroutine(Check()); return; }
            else if (_typed.Length < 4) _typed += k;
            Refresh();
        }

        IEnumerator Check()
        {
            _busy = true;
            if (_typed == code)
            {
                StationAudio.At(Sfx.Success, transform.position, 0.9f);
                SetDisplay("<color=#5CFF8A>ACCEPTED</color>");
                yield return new WaitForSeconds(0.4f);
                yield return Open();
            }
            else
            {
                StationAudio.At(Sfx.Fail, transform.position, 0.8f);
                SetDisplay("<color=#FF5040>DENIED</color>");
                yield return new WaitForSeconds(1.2f);
                _typed = "";
                Refresh();
            }
            _busy = false;
        }

        /// <summary>Presenter skip: opens without the code.</summary>
        public void ForceOpen() { if (!_open && !_busy) StartCoroutine(Open()); }

        IEnumerator Open()
        {
            _open = true;
            StationAudio.At(Sfx.Clank, transform.position, 0.9f, 1.2f);
            StationAudio.At(Sfx.HatchHiss, transform.position, 0.5f, 1.6f);
            if (gun) gun.SetLocked(false);
            if (GameState.I) GameState.I.UnlockWeapon();
            SetDisplay("<color=#5CFF8A>OPEN</color>");
            if (door)
            {
                Quaternion a = door.localRotation, b = a * Quaternion.Euler(0f, openAngle, 0f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
                {
                    door.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t));
                    yield return null;
                }
                door.localRotation = b;
                foreach (var c in door.GetComponentsInChildren<Collider>()) c.enabled = false;
            }
        }

        void Refresh()
        {
            string shown = _typed.PadRight(code.Length, '_');
            SetDisplay(string.Join(" ", shown.ToCharArray()));
        }

        void SetDisplay(string s) { if (display) display.text = s; }
    }
}
