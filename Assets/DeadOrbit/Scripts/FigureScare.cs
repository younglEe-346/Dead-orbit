using System.Collections;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// A dark human silhouette floating outside the Cupola window after the shutters open.
    /// It vanishes when the player stares at it (with a loud knock on the glass) or after a while.
    /// </summary>
    public class FigureScare : MonoBehaviour
    {
        public Vector3 worldPosition;
        public float delay = 14f;
        public float lookTime = 0.9f;
        bool _played;

        void Awake() { gameObject.SetActive(false); }

        /// <summary>Call from a script on an active object: host.StartCoroutine(figure.Play()).</summary>
        public bool TryClaim()
        {
            if (_played) return false;
            _played = true;
            return true;
        }

        public IEnumerator Play()
        {
            yield return new WaitForSeconds(delay);
            var cam = Camera.main;
            if (!cam) yield break;
            transform.position = worldPosition;
            gameObject.SetActive(true);
            if (StationAudio.I) StationAudio.At(Sfx.Whisper, worldPosition, 0.8f, 0.8f);

            float stare = 0f, life = 0f;
            while (life < 12f)
            {
                life += Time.deltaTime;
                Vector3 to = (transform.position - cam.transform.position).normalized;
                transform.rotation = Quaternion.LookRotation(new Vector3(-to.x, 0f, -to.z));
                transform.position = worldPosition + Vector3.up * Mathf.Sin(life * 0.7f) * 0.05f;
                if (Vector3.Angle(cam.transform.forward, to) < 14f) stare += Time.deltaTime; else stare = Mathf.Max(0f, stare - Time.deltaTime);
                if (stare >= lookTime) break;
                yield return null;
            }
            StationAudio.UI(Sfx.Stinger, 0.9f);
            StationAudio.At(Sfx.TripleKnock, worldPosition, 1f, 1.1f);
            if (StationLights.I) StationLights.I.Flicker(0.7f);
            if (ScareDirector.I) ScareDirector.I.Creak();
            gameObject.SetActive(false);
        }
    }
}
