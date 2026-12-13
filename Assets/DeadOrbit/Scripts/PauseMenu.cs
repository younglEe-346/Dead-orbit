using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DeadOrbit
{
    /// <summary>
    /// Holographic pause menu, opened with a short press of the left menu button (or Escape in the editor).
    /// It floats in front of the player and freezes the game: RESUME, BACK TO CHECKPOINT, RESTART GAME.
    /// The buttons are 3D buttons (poke or grab), like the rest of the station.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu I { get; private set; }

        public GameObject panel;
        public XRSimpleInteractable resumeButton, checkpointButton, restartButton;
        public TextMeshPro objectiveText;
        public float distance = 0.55f;

        public bool IsOpen { get; private set; }
        float _openedAt;

        void Awake()
        {
            I = this;
            if (panel) panel.SetActive(false);
        }

        void Start()
        {
            if (resumeButton) resumeButton.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Click(Resume); });
            if (checkpointButton) checkpointButton.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Click(Checkpoint); });
            if (restartButton) restartButton.selectEntered.AddListener(delegate (SelectEnterEventArgs a) { Click(Restart); });
        }

        void Click(System.Action action)
        {
            if (Time.unscaledTime - _openedAt < 0.4f) return;   // ignore the press that opened the menu
            StationAudio.UI(Sfx.Click, 0.6f);
            action();
        }

        public void Toggle() { if (IsOpen) Resume(); else Open(); }

        public void Open()
        {
            if (IsOpen || !panel) return;
            if (GameState.I && (GameState.I.Teleporting)) return;
            var cam = Camera.main;
            if (!cam) return;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = cam.transform.up;
            fwd.Normalize();
            panel.transform.position = cam.transform.position + fwd * distance - Vector3.up * 0.12f;
            panel.transform.rotation = Quaternion.LookRotation(fwd);   // text faces -Z, so it reads towards the player
            if (objectiveText && GameState.I) objectiveText.text = GameState.I.Objective;
            panel.SetActive(true);
            IsOpen = true;
            _openedAt = Time.unscaledTime;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        public void Resume()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            IsOpen = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void Checkpoint()
        {
            Resume();
            if (GameState.I) GameState.I.Respawn();
        }

        void Restart()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnDestroy()
        {
            if (I == this) { Time.timeScale = 1f; AudioListener.pause = false; }
        }
    }
}
