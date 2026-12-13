using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// "Dead Orbit/Record Demo Video": enters Play mode, lets DemoAutopilot play the whole game,
    /// records the Game view with sound to Recordings/DeadOrbit_demo.mp4, then leaves Play mode.
    /// </summary>
    [InitializeOnLoad]
    public static class DemoVideoRecorder
    {
        const string Flag = "DeadOrbit.RecordDemo";
        static RecorderController _rc;
        static DemoAutopilot _pilot;

        static DemoVideoRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Dead Orbit/Record Demo Video")]
        public static void Record()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        const string TestFlag = "DeadOrbit.TestRun";

        [MenuItem("Dead Orbit/Test Playthrough (autopilot, 2x, no video)")]
        public static void TestRun()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool(TestFlag, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(TestFlag, false))
            {
                SessionState.SetBool(TestFlag, false);
                _pilot = new GameObject("DemoAutopilot").AddComponent<DemoAutopilot>();
                Time.timeScale = 2f;
                Debug.Log("[DeadOrbit] Test playthrough started");
                EditorApplication.update += Watch;
                return;
            }
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false))
            {
                SessionState.SetBool(Flag, false);
                _pilot = new GameObject("DemoAutopilot").AddComponent<DemoAutopilot>();
                StartRecorder();
                EditorApplication.update += Watch;
            }
            else if (s == PlayModeStateChange.ExitingPlayMode) StopRecorder();
        }

        static void Watch()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Watch; return; }
            if (_pilot && _pilot.Done)
            {
                EditorApplication.update -= Watch;
                StopRecorder();
                Debug.Log("[DeadOrbit] Playthrough finished");
                EditorApplication.ExitPlaymode();
            }
        }

        static void StartRecorder()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Recordings"));
            Directory.CreateDirectory(dir);
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "DeadOrbit demo";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
                Codec = CoreEncoderSettings.OutputCodec.MP4
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.AudioInputSettings.PreserveAudio = true;
            movie.OutputFile = Path.Combine(dir, "DeadOrbit_demo").Replace('\\', '/');
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = 30f;
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.CapFrameRate = true;
            _rc = new RecorderController(settings);
            _rc.PrepareRecording();
            _rc.StartRecording();
            Debug.Log("[DeadOrbit] Demo recording started: " + movie.OutputFile + ".mp4");
        }

        static void StopRecorder()
        {
            if (_rc == null) return;
            if (_rc.IsRecording()) _rc.StopRecording();
            _rc = null;
            Debug.Log("[DeadOrbit] Demo recording saved");
        }
    }
}
