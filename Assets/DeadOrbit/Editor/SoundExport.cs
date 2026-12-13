using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeadOrbit.EditorTools
{
    /// <summary>Dead Orbit / Export Sounds To WAV: writes every generated sound to Builds/Sounds so it can be heard without the headset.</summary>
    public static class SoundExport
    {
        [MenuItem("Dead Orbit/Export Sounds To WAV")]
        public static void Export()
        {
            const string dir = "Builds/Sounds";
            Directory.CreateDirectory(dir);
            var report = new System.Text.StringBuilder();
            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
            {
                var clip = DeadOrbitAudio.Get(id);
                var data = new float[clip.samples * clip.channels];
                clip.GetData(data, 0);
                double sum = 0; float peak = 0f;
                foreach (var v in data) { sum += v * v; peak = Mathf.Max(peak, Mathf.Abs(v)); }
                float rms = Mathf.Sqrt((float)(sum / Mathf.Max(1, data.Length)));
                Write(Path.Combine(dir, "DO_" + id + ".wav"), data, clip.frequency, clip.channels);
                report.AppendLine(id + ": " + clip.length.ToString("0.00") + " s, peak " + peak.ToString("0.00") + ", rms " + rms.ToString("0.000"));
            }
            Debug.Log("[DeadOrbit] Sounds exported to " + Path.GetFullPath(dir) + "\n" + report);
        }

        static void Write(string path, float[] data, int rate, int channels)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = data.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((short)1); w.Write((short)channels); w.Write(rate);
                w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var v in data) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
            }
        }
    }
}
