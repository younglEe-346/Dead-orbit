using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// Part 2 (feedback plan): two new rooms off Hub 1, the Medical bay (-Z) and Comms (+Z).
    /// Adds the modules to the existing "Station" root without rebuilding it: each one copies the
    /// floor, the baked emergency light and the light probes of Crew Quarters (same corridor shape).
    /// No RestoredLight: no new realtime lights on Quest. Run "Dead Orbit/Bake Lighting" afterwards.
    /// </summary>
    public static class DeadOrbitPart2Rooms
    {
        const string ModelDir = "Assets/DeadOrbit/Models/";
        const string MatDir = "Assets/DeadOrbit/Materials/";
        static readonly string[] MatNames =
            { "DO_Panel", "DO_Rack", "DO_Dark", "DO_Floor", "DO_Rail", "DO_AccentBlue", "DO_AccentRed", "DO_CargoBag", "DO_Metal", "DO_LightPanel", "DO_Screen", "DO_Glass" };

        public static readonly Vector3 MedbayPos = new Vector3(-6.82f, 0f, -4.32f);
        public static readonly Vector3 CommsPos = new Vector3(-6.82f, 0f, 4.32f);

        [MenuItem("Dead Orbit/Part 2 - Add Medbay and Comms rooms")]
        public static void AddRooms()
        {
            foreach (var f in new[] { "DO_Hub1", "DO_Medbay", "DO_Comms" }) ConfigureImporter(ModelDir + f + ".fbx");

            var station = GameObject.Find("Station");
            var crew = station ? station.transform.Find("Mod_Crew") : null;
            if (!crew) { Debug.LogError("[DeadOrbit] Station/Mod_Crew not found."); return; }

            Place(station.transform, crew, "Medbay", MedbayPos, -90f);
            Place(station.transform, crew, "Comms", CommsPos, 90f);

            // the Hub 1 module was re-exported with two new side doors: refresh its colliders
            var hub = station.transform.Find("Mod_Hub1");
            if (hub) foreach (var mf in hub.GetComponentsInChildren<MeshFilter>())
                {
                    var mc = mf.GetComponent<MeshCollider>();
                    if (mc) { mc.sharedMesh = null; mc.sharedMesh = mf.sharedMesh; }
                }

            // the hub info panel stood in front of the new Medical bay door
            var panel = GameObject.Find("Panel_Hub");
            if (panel) panel.transform.SetPositionAndRotation(new Vector3(-7.85f, 1.5f, -1.05f), Quaternion.Euler(0f, -135f, 0f));

            DeadOrbitLook.Apply();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(station.scene);
            Debug.Log("[DeadOrbit] Medical bay and Comms added. Now run Dead Orbit/Apply Atmosphere and Dead Orbit/Bake Lighting.");
        }

        static void Place(Transform station, Transform crew, string file, Vector3 pos, float yaw)
        {
            var old = station.Find("Mod_" + file);
            if (old) Object.DestroyImmediate(old.gameObject);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "DO_" + file + ".fbx");
            if (!prefab) { Debug.LogError("[DeadOrbit] Missing model DO_" + file); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station);
            go.name = "Mod_" + file;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                GameObjectUtility.SetStaticEditorFlags(mf.gameObject,
                    StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                    StaticEditorFlags.ReflectionProbeStatic);
                if (!mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            foreach (var child in new[] { "TeleportFloor", "BakedEmergency", "Probes" })
            {
                var src = crew.Find(child);
                if (!src) continue;
                var c = Object.Instantiate(src.gameObject, go.transform);
                c.name = child;
                c.transform.localPosition = src.localPosition;
                c.transform.localRotation = src.localRotation;
                c.transform.localScale = src.localScale;
            }
        }

        static void ConfigureImporter(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!imp) { Debug.LogError("[DeadOrbit] No importer for " + path); return; }
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.importNormals = ModelImporterNormals.Import;
            imp.generateSecondaryUV = true;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var n in MatNames)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat");
                if (m) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m);
            }
            imp.SaveAndReimport();
        }
    }
}
