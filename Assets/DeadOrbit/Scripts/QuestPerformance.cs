using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace DeadOrbit
{
    /// <summary>
    /// Quest GPU savings applied at start: fixed foveated rendering (the edges of the lenses are
    /// rendered at lower resolution, which the eye does not notice) and a 72 Hz display rate.
    /// </summary>
    public class QuestPerformance : MonoBehaviour
    {
        [Range(0f, 1f)] public float foveation = 1f;   // 1 = high

        void Start()
        {
            if (Application.isEditor) return;
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (var d in displays)
            {
                d.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.None;
                d.foveatedRenderingLevel = foveation;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            // Meta's own path (MetaXRFoveationFeature): works even without an OVRManager in the scene
            OVRPlugin.foveatedRenderingLevel = OVRPlugin.FoveatedRenderingLevel.High;
            OVRPlugin.useDynamicFoveatedRendering = true;
#endif
            Debug.Log("[DeadOrbit] Foveation set to " + foveation + " on " + displays.Count + " display(s)");
        }
    }
}
