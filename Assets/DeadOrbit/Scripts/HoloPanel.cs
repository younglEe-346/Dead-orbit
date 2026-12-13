using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Makes an info panel feel like a hologram: it bobs a few millimetres, its scanlines crawl,
    /// and while the station has no power it flickers and dims now and then.
    /// </summary>
    public class HoloPanel : MonoBehaviour
    {
        public Renderer scanlines;
        public List<TextMeshPro> texts = new List<TextMeshPro>();
        public List<Renderer> glows = new List<Renderer>();

        Vector3 _base;
        float _seed, _nextGlitch, _glitchUntil;
        MaterialPropertyBlock _mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
        readonly List<Color> _glowColors = new List<Color>();

        public void Collect()
        {
            texts.Clear();
            glows.Clear();
            texts.AddRange(GetComponentsInChildren<TextMeshPro>(true));
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "Scanlines") scanlines = r;
                else if (r.name != "Glass" && r.name != "Projector" && r.GetComponent<TextMeshPro>() == null) glows.Add(r);
            }
        }

        void Start()
        {
            _base = transform.position;
            _seed = Random.value * 10f;
            _mpb = new MaterialPropertyBlock();
            foreach (var g in glows) _glowColors.Add(g && g.sharedMaterial ? g.sharedMaterial.GetColor(BaseColor) : Color.white);
            _nextGlitch = Time.time + Random.Range(3f, 9f);
        }

        void Update()
        {
            float t = Time.time + _seed;
            transform.position = _base + Vector3.up * Mathf.Sin(t * 0.8f) * 0.006f;

            if (scanlines)
            {
                scanlines.GetPropertyBlock(_mpb);
                _mpb.SetVector(BaseMapST, new Vector4(1f, 60f, 0f, -t * 0.35f));
                scanlines.SetPropertyBlock(_mpb);
            }

            bool power = GameState.I && GameState.I.PowerOn;
            if (Time.time > _nextGlitch)
            {
                _glitchUntil = Time.time + Random.Range(0.08f, power ? 0.12f : 0.35f);
                _nextGlitch = Time.time + (power ? Random.Range(12f, 25f) : Random.Range(3f, 8f));
            }
            bool glitch = Time.time < _glitchUntil;
            float level = glitch ? (Random.value < 0.5f ? 0.15f : 0.6f) : (power ? 1f : 0.8f + 0.2f * Mathf.PerlinNoise(t * 2f, 0f));

            for (int i = 0; i < glows.Count; i++)
            {
                var g = glows[i];
                if (!g) continue;
                g.GetPropertyBlock(_mpb);
                Color c = _glowColors[i];
                _mpb.SetColor(BaseColor, new Color(c.r * level, c.g * level, c.b * level, c.a));
                g.SetPropertyBlock(_mpb);
            }
            foreach (var tx in texts)
                if (tx) tx.alpha = glitch ? level : 1f;
        }
    }
}
