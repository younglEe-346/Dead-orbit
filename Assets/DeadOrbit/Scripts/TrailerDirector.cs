#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEditor;

namespace DeadOrbit
{
    /// <summary>
    /// "Dead Orbit/Film Trailer Shots": enters Play mode and films staged vertical (1080x1920) camera
    /// moves as JPG sequences in Recordings/trailer/. Editor only; never part of the build.
    /// </summary>
    public class TrailerDirector : MonoBehaviour
    {
        const string Flag = "DeadOrbit.Trailer";

        [MenuItem("Dead Orbit/Film Trailer Shots")]
        static void Film()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            new GameObject("TrailerDirector").AddComponent<TrailerDirector>();
        }

        Camera _cam;
        RenderTexture _rt;
        Texture2D _tex;
        string _root;

        IEnumerator Start()
        {
            Time.captureFramerate = 30;
            _root = Path.GetFullPath(Path.Combine(Application.dataPath, "../Recordings/trailer"));
            Directory.CreateDirectory(_root);
            yield return new WaitForSeconds(1.5f);

            var main = Camera.main;
            var go = new GameObject("TrailerCam");
            _cam = go.AddComponent<Camera>();
            _cam.CopyFrom(main);
            _cam.stereoTargetEye = StereoTargetEyeMask.None;
            _cam.nearClipPlane = 0.04f;
            _cam.farClipPlane = 4000f;
            var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            _rt = new RenderTexture(1080, 1920, 24);
            _cam.targetTexture = _rt;
            _cam.enabled = false;
            _tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            HideInterface();

            var gs = GameState.I;
            var st = FindFirstObjectByType<Stalker>(FindObjectsInactive.Include);
            if (st) { st.enabled = false; Show(st.transform, false); }
            HatchDoor airlock = null, robotics = null;
            foreach (var h in FindObjectsByType<HatchDoor>(FindObjectsSortMode.None))
                if (h.requiresPower) robotics = h; else airlock = h;
            var power = FindFirstObjectByType<PowerCellPuzzle>();
            var valve = FindFirstObjectByType<ValveLeak>(FindObjectsInactive.Include);
            var comms = FindFirstObjectByType<AntennaCrank>(FindObjectsInactive.Include);
            var shutters = FindFirstObjectByType<ShutterControl>();
            var end = FindFirstObjectByType<EndingSequence>(FindObjectsInactive.Include);

            // ---- A. the dead station: slow push down the red corridor
            yield return Shot("01_corridor", 4.8f, V(-0.2f, 1.55f, 0.2f), V(-2.2f, 1.45f, 0f), V(-9f, 1.3f, 0f), V(-9f, 1.35f, 0f), 72f, 66f);
            // ---- B. the flashlight
            var torch = FindFirstObjectByType<Flashlight>();
            Vector3 fl = torch.transform.position;
            yield return Shot("02_hatch", 2.4f, fl + V(1.0f, 0.55f, 0.75f), fl + V(0.4f, 0.3f, 0.35f), fl, fl, 60f, 48f);
            // ---- C. the power cells
            Vector3 p = power.transform.position;
            yield return Shot("03_cells", 2.4f, Front(p, 1.7f, 1.7f, 0.8f), Front(p, 0.9f, 1.5f, 0.2f), p + V(0f, 1.0f, 0f), p + V(0f, 1.0f, 0f), 60f, 52f);

            // ---- D. lights on
            foreach (var cell in FindObjectsByType<PowerCell>(FindObjectsSortMode.None)) cell.gameObject.SetActive(false);
            airlock.ForceOpen(); robotics.ForceOpen();
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb && (mb is FigureScare || mb is JumpScare || mb is ScareDirector)) mb.gameObject.SetActive(false);
            if (st) Show(st.transform, false);
            yield return new WaitForSeconds(3f);
            yield return Shot("04_power", 3.0f, V(-2.6f, 1.3f, 0f), V(-4.4f, 1.6f, 0f), V(-12f, 1.4f, 0f), V(-12f, 1.5f, 0f), 74f, 70f,
                t => { if (t > 0.7f && !gs.PowerOn) { gs.SetPower(true); } });
            yield return new WaitForSeconds(2f);

            // ---- E. something is awake: the creature down the corridor
            if (st)
            {
                Show(st.transform, true);
                Vector3 far = V(-12.5f, 0f, 0f);
                st.transform.SetPositionAndRotation(far, Quaternion.LookRotation(Vector3.right));
                if (st.animator) st.animator.speed = 0.7f;
                yield return Shot("05_far", 3.6f, V(-5.5f, 1.5f, 0.3f), V(-6.3f, 1.45f, 0.1f), V(-12.5f, 1.2f, 0f), V(-12.5f, 1.25f, 0f), 58f, 48f,
                    t => { if (t > 1.6f && t < 1.65f && StationLights.I) StationLights.I.Flicker(1.4f); });
                // ---- F. it rushes the camera
                yield return Shot("06_rush", 1.8f, V(-7.5f, 1.45f, 0f), V(-7.5f, 1.45f, 0f), V(-10f, 1.35f, 0f), V(-8.6f, 1.45f, 0f), 62f, 55f,
                    t => st.transform.position = Vector3.Lerp(V(-11f, 0f, 0f), V(-8.25f, 0f, 0f), Mathf.Pow(t / 1.8f, 2f)));
                Show(st.transform, false);
            }

            // ---- G. the leak
            gs.StartLeak();
            yield return new WaitForSeconds(1.5f);
            yield return Shot("07_leak", 2.4f, V(-6.5f, 1.5f, -2.5f), V(-7.15f, 1.28f, -2.9f), V(-7.96f, 1.12f, -3.32f), V(-7.96f, 1.13f, -3.3f), 58f, 46f);
            gs.FixLeak();
            // ---- H. calling Earth
            yield return Shot("08_comms", 2.4f, V(-6.6f, 1.65f, 2.6f), V(-7.0f, 1.45f, 3.6f), V(-7.25f, 1.1f, 5.5f), V(-7.25f, 1.05f, 5.5f), 64f, 54f);

            // ---- I. the shutters open on the Earth
            if (shutters && shutters.earth)
            {
                Vector3 w = Vector3.zero; int n = 0;
                foreach (var s in shutters.shutters) if (s) { w += s.position; n++; }
                if (n > 0) w /= n;
                if (shutters.figure) shutters.figure.gameObject.SetActive(false);
                shutters.ForceOpen();
                yield return Shot("09_shutters", 4.2f, Front(w, 3.0f, 1.55f, 0.3f), Front(w, 1.3f, 1.55f, 0f), w, w, 66f, 58f);
            }

            // ---- J. run: into the capsule
            yield return Shot("10_run", 2.4f, V(-5.5f, 1.55f, 0f), V(-0.6f, 1.45f, 0f), V(1.5f, 1.3f, 0f), V(3f, 1.3f, 0f), 76f, 82f);

            // ---- K. inside the capsule, undock, orbit, fire, sea
            var ck = end.cockpit;
            ck.gameObject.SetActive(true);
            if (end.dockedCapsule) end.dockedCapsule.SetActive(false);
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
            sh.AddAmbientLight(new Color(0.55f, 0.6f, 0.7f));
            var block = new MaterialPropertyBlock();
            block.CopySHCoefficientArraysFrom(new[] { sh });
            foreach (var r in ck.GetComponentsInChildren<Renderer>(true))
            {
                if (r == end.plasma || System.Array.IndexOf(end.cabinLights, r) >= 0) continue;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.CustomProvided;
                r.SetPropertyBlock(block);
            }
            if (end.consoleText) end.consoleText.text = "";
            if (end.plasma) end.plasma.enabled = false;

            var quiz = FindFirstObjectByType<QuizConsole>();
            ck.gameObject.SetActive(false);
            if (end.dockedCapsule) end.dockedCapsule.SetActive(true);
            gs.MilestoneClamps(); gs.MilestoneShutters(); gs.SetCommsDone();
            yield return new WaitForSeconds(1f);
            var flip = typeof(QuizConsole).GetMethod("Flip", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            int flipped = 0;
            Quaternion lever0 = quiz.leverPivot.localRotation;
            yield return Shot("11_undock", 4.8f, V(0.4f, 1.6f, 0.35f), V(1.35f, 1.42f, -0.05f), V(2.56f, 1.25f, -0.15f), V(2.56f, 1.15f, -0.25f), 70f, 60f,
                t =>
                {
                    if (flipped < 3 && t > 0.6f + flipped * 0.6f) { flip.Invoke(quiz, new object[] { flipped }); flipped++; }
                    float k = Mathf.SmoothStep(0f, 1f, (t - 3.0f) / 0.5f);
                    quiz.leverPivot.localRotation = lever0 * Quaternion.Euler(70f * k, 0f, 0f);
                });
            if (end.dockedCapsule) end.dockedCapsule.SetActive(false);
            ck.gameObject.SetActive(true);

            ck.SetPositionAndRotation(end.orbitPose.position, end.orbitPose.rotation);
            yield return Cockpit(ck, "12_orbit", 6.0f, V(0f, 1.55f, -0.2f), V(0f, 1.47f, 0.7f), V(0f, 1.38f, 1.4f), 70f, 62f,
                (t, dt) => ck.position += ck.forward * 1.5f * dt);

            ck.SetPositionAndRotation(end.reentryPose.position, end.reentryPose.rotation);
            var mpb = new MaterialPropertyBlock();
            yield return Cockpit(ck, "13_fire", 4.8f, V(0.05f, 1.55f, -0.45f), V(-0.05f, 1.5f, 0.1f), V(0f, 1.38f, 1.3f), 70f, 64f,
                (t, dt) =>
                {
                    ck.position += ck.forward * 2.5f * dt;
                    float a = Mathf.Clamp01(t / 3.5f) * 0.75f * (0.85f + 0.15f * Mathf.PerlinNoise(t * 9f, 0f));
                    if (end.plasma)
                    {
                        end.plasma.enabled = true;
                        end.plasma.GetPropertyBlock(mpb);
                        mpb.SetColor("_BaseColor", new Color(1f, 0.38f, 0.1f, Mathf.Min(0.95f, a * 1.25f)));
                        end.plasma.SetPropertyBlock(mpb);
                    }
                }, 0.02f);

            yield return Cockpit(ck, "14_sea", 3.6f, V(0f, 1.55f, -0.3f), V(0f, 1.55f, -0.5f), V(0f, 1.4f, 1.3f), 70f, 72f,
                (t, dt) =>
                {
                    ck.position += (ck.right * Mathf.Sin(t * 1.7f) * 0.02f - ck.up * 0.5f) * dt;
                    if (end.plasma)
                    {
                        end.plasma.enabled = true;
                        end.plasma.GetPropertyBlock(mpb);
                        mpb.SetColor("_BaseColor", new Color(0.35f, 0.6f, 0.85f, 0.9f));
                        end.plasma.SetPropertyBlock(mpb);
                    }
                });

            File.WriteAllText(Path.Combine(_root, "done.txt"), "ok");
            Debug.Log("[DeadOrbit] Trailer filmed");
            Time.captureFramerate = 0;
            EditorApplication.ExitPlaymode();
        }

        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        /// <summary>A viewpoint in front of a thing that stands by a wall: out towards the middle of the station.</summary>
        static Vector3 Front(Vector3 target, float dist, float height, float along)
        {
            Vector3 n = Mathf.Abs(target.z) > 0.4f ? new Vector3(0f, 0f, -Mathf.Sign(target.z)) : Vector3.right;
            Vector3 side = Vector3.Cross(Vector3.up, n);
            Vector3 p = target + n * dist + side * along;
            p.y = height;
            return p;
        }

        static void Show(Transform t, bool on)
        {
            foreach (Transform c in t) c.gameObject.SetActive(on);
        }

        static void HideInterface()
        {
            var rig = FindFirstObjectByType<XROrigin>();
            if (rig) foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            if (rig) foreach (var c in rig.GetComponentsInChildren<Canvas>(true)) c.enabled = false;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!mb) continue;
                string n = mb.GetType().Name;
                if (n == "Guide" || n == "LabelIcon" || n == "PanelReveal" || n == "Tutorial" || n == "WristHud" || n == "PauseMenu" || n == "StationMap" || n == "Comfort")
                    mb.gameObject.SetActive(false);
            }
            foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ps.name.StartsWith("Dust_")) ps.gameObject.SetActive(false);
        }

        IEnumerator Shot(string name, float seconds, Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float fov0, float fov1,
            System.Action<float> during = null)
        {
            string dir = Path.Combine(_root, name);
            Directory.CreateDirectory(dir);
            int frames = Mathf.RoundToInt(seconds * 30f);
            for (int i = 0; i < frames; i++)
            {
                float t = i / 30f, k = Mathf.SmoothStep(0f, 1f, i / (float)(frames - 1));
                k = Mathf.Lerp(i / (float)(frames - 1), k, 0.6f);
                if (during != null) during(t);
                yield return new WaitForEndOfFrame();
                Vector3 shake = new Vector3(Mathf.PerlinNoise(t * 0.9f, 1f) - 0.5f, Mathf.PerlinNoise(2f, t * 0.9f) - 0.5f, 0f) * 0.025f;   // hand-held
                _cam.transform.position = Vector3.Lerp(from, to, k) + shake;
                _cam.transform.LookAt(Vector3.Lerp(lookFrom, lookTo, k));
                _cam.fieldOfView = Mathf.Lerp(fov0, fov1, k);
                Grab(Path.Combine(dir, i.ToString("0000") + ".jpg"));
                yield return null;
            }
        }

        IEnumerator Cockpit(Transform ck, string name, float seconds, Vector3 from, Vector3 to, Vector3 look, float fov0, float fov1,
            System.Action<float, float> move, float jitter = 0.004f)
        {
            string dir = Path.Combine(_root, name);
            Directory.CreateDirectory(dir);
            int frames = Mathf.RoundToInt(seconds * 30f);
            for (int i = 0; i < frames; i++)
            {
                float t = i / 30f, k = Mathf.SmoothStep(0f, 1f, i / (float)(frames - 1));
                move(t, 1f / 30f);
                yield return new WaitForEndOfFrame();
                Vector3 local = Vector3.Lerp(from, to, k) + Random.insideUnitSphere * jitter;
                _cam.transform.position = ck.TransformPoint(local);
                _cam.transform.rotation = Quaternion.LookRotation(ck.TransformPoint(look) - _cam.transform.position, ck.up);
                _cam.fieldOfView = Mathf.Lerp(fov0, fov1, k);
                Grab(Path.Combine(dir, i.ToString("0000") + ".jpg"));
                yield return null;
            }
        }

        void Grab(string path)
        {
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            _tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, _tex.EncodeToJPG(92));
        }
    }
}
#endif
