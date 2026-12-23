"""Bütün sesleri ve müziği sentezler; dışarıdan örnek kullanılmaz."""
import wave
from pathlib import Path
import numpy as np
ROOT = Path(__file__).resolve().parent.parent / "Assets/Audio"; SR = 44100; rng = np.random.default_rng(7)
def T(d): return np.arange(int(SR * d)) / SR
def env(t, a=.004, d=.2): return np.minimum(1, t / a) * np.exp(-np.maximum(0, t - a) / d)
def sine(f, t, ph=0): return np.sin(2 * np.pi * f * t + ph)
def noise(n): return rng.uniform(-1, 1, n)
def band(x, lo, hi):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); m = 1 / (1 + (f / hi) ** 6) * (1 - 1 / (1 + (f / max(lo, 1)) ** 6)); return np.fft.irfft(X * m, len(x))
def mix(d, *parts):
    o = np.zeros(int(SR * d))
    for at, x in parts: i = int(at * SR); n = min(len(x), len(o) - i); o[i:i + n] += x[:n]
    return o
def save(name, x, peak=.85, folder="SFX", fade=True):
    x = x * (peak / max(1e-6, np.abs(x).max()))
    if fade: n = min(400, len(x) // 4); x[-n:] *= np.linspace(1, 0, n)
    (ROOT / folder).mkdir(parents=True, exist_ok=True)
    with wave.open(str(ROOT / folder / f"{name}.wav"), "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())
def click(f=2200, d=.03, body=300): t = T(d); return band(noise(len(t)), f * .5, f * 2) * env(t, .0005, d * .22) + .5 * sine(body, t) * env(t, .001, d * .3)
def knock(f, d=.18): t = T(d); return sine(f * (1 + .5 * np.exp(-t * 60)), t) * env(t, .001, d * .28) + .35 * band(noise(len(t)), 400, 3000) * env(t, .0005, .012)
def bell(f, d=1.2, amp=1): t = T(d); return amp * sum(a * sine(f * r, t) * np.exp(-t * k) for r, a, k in ((1, 1, 3.4), (2.0, .45, 5), (2.76, .3, 7), (5.4, .14, 12))) * np.minimum(1, t / .002)
save("tik", click(2600, .035, 900), .45); save("tus", mix(.06, (0, click(1800, .03, 240)), (.026, .5 * click(2400, .02, 400))), .45); save("pencere", mix(.16, (0, band(noise(int(SR * .15)), 500, 3500) * env(T(.15), .05, .05))), .28)
save("hata", mix(.32, (0, sine(233, T(.13)) * env(T(.13), .004, .07)), (.13, sine(185, T(.18)) * env(T(.18), .004, .08))), .5)
save("yerlestir", mix(.22, (0, knock(150)), (.012, .5 * knock(320, .08))), .7); save("birak", knock(120, .2), .6); save("cikar", mix(.14, (0, band(noise(int(SR * .1)), 900, 5000) * env(T(.1), .03, .03)), (.03, .6 * click(1500, .04, 500))), .5)
save("zil", mix(1.7, (0, bell(1318, 1.5)), (.17, bell(1046, 1.5, .8))), .6); save("kapi", mix(.55, (0, .5 * band(noise(int(SR * .45)), 250, 1400) * np.sin(np.pi * T(.45) / .45) ** 2), (.05, .35 * bell(2093, .4))), .35)
save("koli", mix(.5, (0, knock(85, .3)), (.05, .6 * band(noise(int(SR * .2)), 300, 2600) * env(T(.2), .01, .06)), (.24, .5 * knock(110, .2))), .75)
save("seviye", mix(1.5, *[(i * .1, bell(f, 1.0, .8)) for i, f in enumerate((523, 659, 784, 1046, 1318))]), .65); save("para", mix(.7, *[(i * .055, bell(f, .4, .6)) for i, f in enumerate((1568, 2093, 2637, 3136))]), .5)
save("kasa", mix(.85, (0, knock(180, .1)), (.05, .6 * click(3000, .05, 700)), (.12, bell(2349, .7)), (.125, .6 * bell(3136, .6)), (.2, .5 * band(noise(int(SR * .18)), 900, 6000) * env(T(.18), .01, .05))), .65); save("bip", sine(1480, T(.09)) * np.minimum(1, T(.09) / .003) * np.minimum(1, (.09 - T(.09)) / .01) + .15 * sine(2960, T(.09)), .35)
save("soru", mix(.35, (0, sine(660, T(.12)) * env(T(.12), .01, .07)), (.11, sine(880, T(.2)) * env(T(.2), .01, .09))), .45); save("temiz", mix(.8, *[(i * .07, bell(f, .6, .6)) for i, f in enumerate((1046, 1318, 1568))]), .45)
t = T(.42); save("vida", (band(noise(len(t)), 700, 4200) * (.35 + .65 * (np.sin(2 * np.pi * 17 * t) > .2)) * .7 + .4 * sine(210 + 60 * t, t) * (.5 + .5 * np.sin(2 * np.pi * 34 * t))) * np.sin(np.pi * t / .42) ** .4, .5)
save("fis", mix(.13, (0, click(1700, .04, 420)), (.05, 1.2 * click(2300, .05, 260))), .7); save("tak", mix(.24, (0, .5 * click(1300, .05, 300)), (.07, 1.2 * knock(210, .14)), (.075, click(2600, .04, 500))), .8)
t = T(.6); save("kapak_ac", mix(.7, (0, band(noise(len(t)), 500, 3200) * np.sin(np.pi * t / .6) ** 2 * .6), (.02, knock(260, .16)), (.5, .5 * bell(430, .2))), .6); save("kapak_kapat", mix(.55, (0, .5 * band(noise(int(SR * .25)), 500, 3000) * env(T(.25), .1, .08)), (.22, 1.2 * knock(130, .28)), (.225, .5 * bell(520, .25))), .75)
t = T(.3); save("firca", band(noise(len(t)), 1800, 7000) * (np.sin(2 * np.pi * 6.7 * t) ** 2) * np.sin(np.pi * t / .3) ** .5, .32); t = T(.45); save("hava", band(noise(len(t)), 1500, 9000) * np.sin(np.pi * t / .45) ** .35, .32); t = T(.3); save("macun", band(noise(len(t)), 250, 1100) * np.sin(np.pi * t / .3) + .3 * sine(170 - 90 * t, t) * np.sin(np.pi * t / .3), .3)
save("olcum", mix(.45, (0, sine(1200, T(.08)) * env(T(.08), .003, .05)), (.14, sine(1200, T(.08)) * env(T(.08), .003, .05)), (.28, sine(1600, T(.14)) * env(T(.14), .003, .07))), .4)
t = T(2.4); sw = np.cumsum(60 + 170 * (1 - np.exp(-t * 1.6))) / SR; save("pc_acilis", mix(2.6, (0, click(1600, .05, 300)), (.05, (.5 * band(noise(len(t)), 120, 1500) + .18 * np.sin(2 * np.pi * sw)) * np.minimum(1, t / 1.2) * np.minimum(1, (2.4 - t) / .7)), (.35, .5 * sine(1000, T(.14)) * np.minimum(1, T(.14) / .003))), .55)
def loop(x, f=1.0): n = int(SR * f); y = x[n:].copy(); r = np.linspace(0, 1, n); y[-n:] = y[-n:] * np.sqrt(1 - r) + x[:n] * np.sqrt(r); return y
t = T(5); save("fan_dongu", loop(band(noise(len(t)), 90, 1100) + .06 * sine(118, t) + .03 * sine(236, t)), .3, fade=False)
d = 21; t = T(d); amb = .5 * band(noise(len(t)), 60, 420); mur = sum(band(noise(len(t)), c * .8, c * 1.25) * (.5 + .5 * np.sin(2 * np.pi * (k + 1) / d * 4 * t + k)) ** 2 for k, c in enumerate((260, 390, 520, 700))) * .5
for k in range(26): i = rng.uniform(1, d - 2); amb[int(i * SR):int(i * SR) + int(.03 * SR)] += .25 * rng.uniform(.3, 1) * click(1500, .03, 260)[:int(.03 * SR)]
save("ambiyans", loop(amb + mur), .35, fade=False)
# Sakin lo-fi döngü: dört akor, elektrikli piyano, bas, yumuşak davul
BPM = 76; B = 60 / BPM; bars = 16; L = bars * 4 * B; out = np.zeros(int(SR * (L + 3))); m2f = lambda m: 440 * 2 ** ((m - 69) / 12)
def add(at, x, g): i = int(at * SR); out[i:i + len(x)] += g * x[:len(out) - i]
def ep(m, d): t = T(d); f = m2f(m); return (np.sin(2 * np.pi * f * t + 1.1 * np.exp(-t * 5) * np.sin(2 * np.pi * f * 2 * t)) * np.exp(-t * 1.5) + .1 * sine(f * 4, t) * np.exp(-t * 7)) * np.minimum(1, t / .006) * np.minimum(1, (d - t) / .08) * (1 + .1 * sine(4.6, t))
chords = [(50, (57, 60, 64, 65)), (43, (59, 62, 65, 69)), (48, (55, 59, 64, 67)), (45, (55, 60, 64, 67))]; scale = [72, 74, 76, 79, 81, 84]; mr = np.random.default_rng(21); swing = .07
for b in range(bars):
    root, ch = chords[b % 4]; s = b * 4 * B
    for k, (beat, ln) in enumerate(((0, 2.2), (2.5, 1.4))):
        for q, n in enumerate(ch): add(s + beat * B + q * .014, ep(n, ln * B), .15)
    for beat, n, ln in ((0, root, 1.4), (1.75, root + 7, .5), (2.5, root, 1.2)): t = T(ln * B); add(s + beat * B, (sine(m2f(n), t) + .25 * sine(2 * m2f(n), t)) * np.minimum(1, t / .01) * np.exp(-t * 1.6) * np.minimum(1, (ln * B - t) / .04), .3)
    if b >= 2:
        for beat in (0, 2.5): t = T(.25); add(s + beat * B, np.sin(2 * np.pi * np.cumsum(46 + 95 * np.exp(-t * 34)) / SR) * np.exp(-t * 13), .42)
        for beat in (1, 3): t = T(.18); add(s + beat * B, band(noise(len(t)), 900, 5200) * np.exp(-t * 24), .16)
        for e in range(8): t = T(.05); add(s + e * B / 2 + (swing if e % 2 else 0), band(noise(len(t)), 6000, 12000) * np.exp(-t * 75), .055 if e % 2 else .035)
    if b % 4 != 3 and b >= 4:
        pos = 0
        while pos < 4:
            if mr.random() < .5: add(s + pos * B, ep(int(mr.choice(scale)), 1.1 * B), .085)
            pos += mr.choice([.5, 1, 1, 1.5])
n = int(SR * L); tail = out[n:].copy(); out = out[:n]; out[:len(tail)] += tail; X = np.fft.rfft(out); f = np.fft.rfftfreq(len(out), 1 / SR); out = np.fft.irfft(X / (1 + (f / 6500) ** 4), n); out += .0025 * band(noise(n), 800, 6000); save("muzik", np.tanh(out * 1.3), .7, "Music", fade=False); print("tamam", round(L, 1), "sn müzik")
