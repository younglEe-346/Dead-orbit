using UnityEngine;

/// <summary>Plays the generated hall ambience in a loop.</summary>
public class MuseumAmbience : MonoBehaviour
{
    [Range(0f, 1f)] public float volume = 0.35f;

    void Start()
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.clip = ProceduralAudio.Ambience();
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = volume;
        src.Play();
    }
}
