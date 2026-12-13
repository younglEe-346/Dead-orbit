using System.Collections;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Decides when something happens in the dark. Knocks on the hull, creaks, whispers and light flickers
    /// come more often as the player's fear (CO2) rises. Nothing ever moves the player's camera and nothing
    /// jumps at them: every scare is sound or light, so it stays comfortable in VR.
    /// </summary>
    public class ScareDirector : MonoBehaviour
    {
        public static ScareDirector I { get; private set; }

        public float quietAfterStart = 25f;
        public bool paused;

        float _nextKnock, _nextCreak, _nextWhisper, _nextFlicker, _nextGroan, _nextBang;
        float _startedAt = -1f;

        void Awake() { I = this; }

        void Update()
        {
            var gs = GameState.I;
            if (paused || gs == null || !gs.Started) return;
            if (_startedAt < 0f)
            {
                _startedAt = Time.time;
                ScheduleAll(0f);
            }
            if (Time.time - _startedAt < quietAfterStart) return;

            float f = gs.Fear;
            if (Time.time >= _nextKnock) { RandomKnock(); _nextKnock = Time.time + Interval(40f, 12f, f); }
            if (Time.time >= _nextCreak) { Creak(); _nextCreak = Time.time + Interval(30f, 10f, f); }
            if (Time.time >= _nextGroan) { Groan(); _nextGroan = Time.time + Interval(55f, 20f, f); }
            if (Time.time >= _nextBang) { DistantBang(); _nextBang = Time.time + Interval(110f, 40f, f); }
            if (f > 0.35f && Time.time >= _nextWhisper) { Whisper(); _nextWhisper = Time.time + Interval(45f, 15f, f); }
            if (Time.time >= _nextFlicker)
            {
                if (StationLights.I) StationLights.I.Flicker(Random.Range(0.6f, 1.6f));
                _nextFlicker = Time.time + Interval(60f, 15f, f);
            }
        }

        void ScheduleAll(float f)
        {
            _nextKnock = Time.time + Interval(40f, 12f, f);
            _nextCreak = Time.time + Interval(30f, 10f, f);
            _nextWhisper = Time.time + Interval(45f, 15f, f);
            _nextFlicker = Time.time + Interval(60f, 15f, f);
            _nextGroan = Time.time + Interval(35f, 20f, f);
            _nextBang = Time.time + Interval(80f, 40f, f);
        }

        static float Interval(float calm, float panic, float fear)
        {
            return Mathf.Lerp(calm, panic, fear) * Random.Range(0.7f, 1.3f);
        }

        Vector3 Around(float minD, float maxD, float height)
        {
            var cam = Camera.main;
            Vector3 c = cam ? cam.transform.position : Vector3.zero;
            float a = Random.Range(0f, Mathf.PI * 2f);
            float d = Random.Range(minD, maxD);
            return new Vector3(c.x + Mathf.Cos(a) * d, height, c.z + Mathf.Sin(a) * d);
        }

        public void RandomKnock()
        {
            Sfx k = Random.value < 0.55f ? Sfx.Knock : (Random.value < 0.6f ? Sfx.DoubleKnock : Sfx.TripleKnock);
            StationAudio.At(k, Around(2.5f, 5f, 1.5f), 1f, Random.Range(0.9f, 1.1f));
        }

        public void Creak() { StationAudio.At(Sfx.Creak, Around(3f, 7f, 1.8f), 0.8f, Random.Range(0.85f, 1.15f)); }
        public void Groan() { StationAudio.At(Sfx.Groan, Around(4f, 8f, 1.2f), 0.9f, Random.Range(0.8f, 1.1f)); }

        public void DistantBang()
        {
            StationAudio.At(Sfx.Bang, Around(7f, 12f, 1f), 1f, Random.Range(0.85f, 1.05f));
            if (StationLights.I && Random.value < 0.5f) StationLights.I.Flicker(0.5f);
        }

        public void Whisper() { StationAudio.At(Sfx.Whisper, Around(1.2f, 2.2f, 1.5f), 0.9f, Random.Range(0.9f, 1.05f)); }

        /// <summary>Scripted: n knocks on the hull, spaced out (used when a power cell is inserted).</summary>
        public void HullKnocks(int n)
        {
            StartCoroutine(KnockRoutine(n));
        }

        IEnumerator KnockRoutine(int n)
        {
            yield return new WaitForSeconds(1.5f);
            Vector3 p = Around(2.5f, 4f, 1.5f);
            for (int i = 0; i < n; i++)
            {
                StationAudio.At(Sfx.Knock, p, 1f, 0.95f - 0.05f * i);
                yield return new WaitForSeconds(0.9f);
            }
        }
    }
}
