using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Builds the Quest APK. Menu: Dead Orbit / Build Quest APK, or from the command line:
    /// Unity.exe -batchmode -quit -projectPath VR_01 -buildTarget Android -executeMethod DeadOrbit.EditorTools.DeadOrbitBuild.BuildApk
    /// </summary>
    public static class DeadOrbitBuild
    {
        // Raise BOTH for every new version: the name people see, and the number Android compares.
        const string Version = "0.19.0";
        const int VersionCode = 19;
        const string Scene = "Assets/Scenes/DeadOrbit.unity";

        /// <summary>Writes the version into Player Settings and puts Dead Orbit first in the build list,
        /// which the Build Profiles window also uses. Other scenes stay in the list.</summary>
        static void StampVersion()
        {
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == Scene);
            list.Insert(0, new EditorBuildSettingsScene(Scene, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[DeadOrbit] Version " + Version + " (" + VersionCode + ")");
        }

        [MenuItem("Dead Orbit/Build Quest APK")]
        public static void BuildApk()
        {
            StampVersion();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = "Builds/DeadOrbit.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[DeadOrbit] Build result: " + report.summary.result + ", size " + report.summary.totalSize + " bytes, errors " + report.summary.totalErrors);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
