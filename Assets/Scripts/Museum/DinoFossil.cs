using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Plays a roar when this object is grabbed/selected in VR.
/// Works on XRGrabInteractable and XRSimpleInteractable.
/// </summary>
[RequireComponent(typeof(XRBaseInteractable))]
public class DinoFossil : MonoBehaviour
{
    public float pitch = 1f;
    public float volume = 1f;
    public float cooldown = 2.5f;

    AudioSource _src;
    XRBaseInteractable _interactable;
    float _last = -99f;

    void Awake()
    {
        _interactable = GetComponent<XRBaseInteractable>();
        _src = gameObject.AddComponent<AudioSource>();
        _src.playOnAwake = false;
        _src.spatialBlend = 1f;
        _src.rolloffMode = AudioRolloffMode.Linear;
        _src.maxDistance = 20f;
        _src.clip = ProceduralAudio.Roar(pitch);
    }

    void OnEnable() { _interactable.selectEntered.AddListener(OnSelect); }
    void OnDisable() { _interactable.selectEntered.RemoveListener(OnSelect); }

    void OnSelect(SelectEnterEventArgs args)
    {
        if (Time.time - _last < cooldown) return;
        _last = Time.time;
        _src.volume = volume;
        _src.Play();
    }
}
