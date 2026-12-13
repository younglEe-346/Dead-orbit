using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadOrbit.EditorTools
{
    /// <summary>
    /// The rigged, animated creature (Hyper3D Rodin, Unity-named generic skeleton re-exported by Tools/Blender/fix_rodin_fbx.py, ~4.3k tris, one 2048 texture shrunk to 1024 on Android).
    /// Used by DeadOrbitGameplay.BuildStalker (the stalker) and DeadOrbitGuideBuilder.BuildScare (the jump-scare body).
    /// Clips: Idle (hunched twitchy idle), Creep (monster-like walk), Lunge (leap attack), Hit (flinch), IdleStand.
    /// </summary>
    public static class DeadOrbitStalkerRig
    {
        public const string Dir = "Assets/DeadOrbit/Models/Stalker_Rigged/";
        public const string FbxPath = Dir + "DO_StalkerRig.fbx";
        const string ControllerPath = Dir + "DO_StalkerRig.controller";
        const string DiffusePath = Dir + "DO_StalkerRig_Diffuse.png";
        const string EmissivePath = Dir + "DO_StalkerRig_Emissive.png";
        public const float Height = 2.1f;          // target height of the creature
        const float SourceHeight = 1.617f;         // height of the Rodin export at scale 1

        // the Lunge clip leaps ~3.5 m high (t 0.2-0.4), lands in a crouch ~1.9 m ahead (t 0.45), then rises
        // with its arms spread and its face pushed forward (t 0.70-0.77): the scares play only that rise, slowed down
        public const float ScareHeadHeight = 1.55f;  // its eye height during that part
        public const float ScareLungeTime = 0.70f;   // normalized start time in the Lunge clip
        public const float ScareLungeSpeed = 0.35f;  // playback speed for that part (0.7 s -> t 0.77)
        public const float ScareLungeEnd = 0.77f;    // it holds this frame and never plays the rest
        public const float ScareReach = 1.1f;        // how far its face is in front of its feet in that part

        public static bool Available { get { return AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) != null; } }

        // ------------------------------------------------------------------ import
        /// <summary>Humanoid rig, scaled to 2.1 m, named looping clips, feet on the ground, Quest-sized textures. Idempotent.</summary>
        public static void EnsureImport()
        {
            var mi = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (!mi) return;
            bool dirty = false;
            float scale = Height / SourceHeight;
            // Generic: the Rodin clips are already made for this exact skeleton (Humanoid retargeting mis-scales it)
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }
            if (!string.IsNullOrEmpty(mi.motionNodeName)) { mi.motionNodeName = ""; dirty = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (Mathf.Abs(mi.globalScale - scale) > 0.001f) { mi.globalScale = scale; dirty = true; }
            if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; dirty = true; }
            var clips = mi.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                var list = new System.Collections.Generic.List<ModelImporterClipAnimation>();
                foreach (var c in mi.defaultClipAnimations)
                {
                    string n = null; bool loop = false, bakeXZ = true;
                    if (c.takeName.EndsWith("071")) { n = "Idle"; loop = true; }
                    else if (c.takeName.EndsWith("053")) { n = "Creep"; loop = true; }
                    else if (c.takeName.EndsWith("038")) { n = "Lunge"; bakeXZ = false; }   // travel clip: root motion off, so it stays put
                    else if (c.takeName.EndsWith("026")) { n = "Hit"; }
                    else if (c.takeName.EndsWith("093")) { n = "IdleStand"; loop = true; }
                    if (n == null) continue;
                    c.name = n;
                    c.loopTime = loop; c.loopPose = loop;
                    c.lockRootRotation = true; c.keepOriginalOrientation = true;
                    c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;   // feet at y = 0
                    c.lockRootPositionXZ = bakeXZ; c.keepOriginalPositionXZ = true;
                    list.Add(c);
                }
                mi.clipAnimations = list.ToArray();
                dirty = true;
            }
            if (dirty) mi.SaveAndReimport();

            foreach (var p in new[] { DiffusePath, EmissivePath })
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (!ti) continue;
                var a = ti.GetPlatformTextureSettings("Android");
                if (a.overridden && a.maxTextureSize == 1024) continue;
                a.overridden = true;
                a.maxTextureSize = 1024;
                a.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(a);
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ animator
        public static RuntimeAnimatorController Controller()
        {
            // same asset every time (the stalker and the scare body share it), states rebuilt so none go stale
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!ctrl) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var cs in sm.states) sm.RemoveState(cs.state);
            AnimatorState first = null;
            foreach (var name in new[] { "Idle", "Creep", "Lunge", "Hit", "IdleStand" })
            {
                var clip = Clip(name);
                if (!clip) continue;
                var st = sm.AddState(name);
                st.motion = clip;
                st.writeDefaultValues = true;
                if (first == null) first = st;
            }
            if (first != null) sm.defaultState = first;
            // no transitions: Stalker.cs / JumpScare.cs drive the states with Play / CrossFade
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static AnimationClip Clip(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
            {
                var c = o as AnimationClip;
                if (c && c.name == name) return c;
            }
            return null;
        }

        // ------------------------------------------------------------------ materials
        /// <summary>Stalker skin: URP Lit, the Rodin texture darkened to grey-black, its veins and eyes emissive (no light needed).</summary>
        public static Material LitSkin()
        {
            string path = "Assets/DeadOrbit/Materials/DO_StalkerRigSkin.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(DiffusePath));
            m.SetColor("_BaseColor", new Color(0.3f, 0.3f, 0.32f));
            m.SetFloat("_Smoothness", 0.55f);
            m.SetFloat("_Metallic", 0f);
            var em = AssetDatabase.LoadAssetAtPath<Texture2D>(EmissivePath);
            if (em)
            {
                m.SetTexture("_EmissionMap", em);
                m.SetColor("_EmissionColor", new Color(0.35f, 0.9f, 1f) * 1.2f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Jump-scare skin: URP Unlit (it must show during the blackout), the same texture tinted dark.</summary>
        public static Material UnlitSkin()
        {
            return InfoPanelBuilder.Unlit("DO_ScareSkinRig", new Color(0.42f, 0.42f, 0.45f), false, AssetDatabase.LoadAssetAtPath<Texture2D>(DiffusePath));
        }

        // ------------------------------------------------------------------ instance
        /// <summary>Puts the rigged model under parent (feet at the parent's origin, facing +Z) and returns its Animator.</summary>
        public static Animator Instantiate(Transform parent, Material skin, Material eye, RuntimeAnimatorController ctrl)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            inst.name = "Model";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = skin;
                if (mats.Length == 0) mats = new[] { skin };
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                var smr = r as SkinnedMeshRenderer;
                if (smr)
                {
                    smr.updateWhenOffscreen = false;
                    smr.quality = SkinQuality.Bone2;
                    // fixed culling box around the root bone (hips): the Animator culls completely, so the box must
                    // not depend on the last pose, or a pose that left the view would never be animated again
                    smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.8f);
                }
            }
            var anim = inst.GetComponent<Animator>();
            if (!anim) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullCompletely;

            // glowing eyes on the eye bones (unlit, no light)
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "LeftEye" && t.name != "RightEye") continue;
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = "Glow";
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(t, false);
                float s = t.lossyScale.x > 1e-4f ? t.lossyScale.x : 1f;
                g.transform.localScale = Vector3.one * (0.036f / s);
                g.transform.localPosition = Vector3.zero;
                var r = g.GetComponent<Renderer>();
                r.sharedMaterial = eye;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return anim;
        }
    }
}
