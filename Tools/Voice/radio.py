"""Station-computer radio filter for the voice lines. Run with Blender's Python (it has numpy):
blender -b --factory-startup -P radio.py"""
import numpy as np, wave, os, glob
SRC = os.environ.get("VOICE_SRC", "C:/Users/soula/VR_01/Tools/Voice/raw/")
DST = "C:/Users/soula/VR_01/Assets/DeadOrbit/Audio/Voice/"
os.makedirs(DST, exist_ok=True)
R = 22050
def onepole(x, a):
    y = np.empty_like(x); s = 0.0
    for i in range(len(x)):
        s += (x[i] - s) * a; y[i] = s
    return y
def beep(f, n):
    t = np.arange(n) / R
    return 0.25 * np.sin(2 * np.pi * f * t) * np.minimum(1, np.minimum(t, (n / R - t)) * 200)
rng = np.random.default_rng(4)
for p in sorted(glob.glob(SRC + "*.wav")):
    w = wave.open(p); x = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768; w.close()
    hp = x - onepole(x, 0.09)                # cut lows (~330 Hz)
    bp = onepole(hp, 0.55)                    # cut highs (~3.5 kHz)
    bp = np.tanh(bp * 3.0) / np.tanh(3.0)     # slight overdrive
    hiss = onepole(rng.standard_normal(len(bp)).astype(np.float32), 0.6) * 0.012
    crackle = (rng.random(len(bp)) < 0.0007) * rng.standard_normal(len(bp)) * 0.15
    y = bp + hiss + crackle
    y = np.concatenate([beep(1450, int(0.07 * R)), np.zeros(int(0.12 * R)), y, np.zeros(int(0.1 * R)), beep(1150, int(0.06 * R))])
    y = y / (np.abs(y).max() + 1e-6) * 0.9
    o = wave.open(DST + "DO_Voice_" + os.path.basename(p), "wb")
    o.setnchannels(1); o.setsampwidth(2); o.setframerate(R)
    o.writeframes((y * 32767).astype(np.int16).tobytes()); o.close()
    print("ok", os.path.basename(p), round(len(y) / R, 1), "s")
