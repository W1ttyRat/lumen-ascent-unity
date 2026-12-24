# Makes the sounds of the executions out of noise and sine waves, into Assets/Resources/Audio. Run: python Tools/sounds.py
import wave, numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100; rng = np.random.default_rng(7)
def t(s): return np.arange(int(s * SR)) / SR
def noise(s): return rng.standard_normal(int(s * SR))
def band(x, lo, hi): return sosfilt(butter(2, [lo, hi], 'band', fs=SR, output='sos'), x)
def low(x, f): return sosfilt(butter(2, f, 'low', fs=SR, output='sos'), x)
def sweep(s, f0, f1, k=1.0): f = f1 + (f0 - f1) * np.exp(-t(s) * k); return np.sin(2 * np.pi * np.cumsum(f) / SR)
def room(x, s=2.2, wet=.3, bright=5000):
    ir = low(noise(s), bright) * np.exp(-t(s) * 5 / s); ir /= np.sqrt((ir ** 2).sum()); x = np.concatenate([x, np.zeros(int(s * SR * .8))]); return x + wet * fftconvolve(x, ir)[:len(x)]
def add(x, y, at=0): i = int(at * SR); n = min(len(y), len(x) - i); x[i:i + n] += y[:n]; return x
def bell(f, s, parts=((1, 1, 1), (2.0, .6, 1.4), (2.76, .5, 1.9), (5.4, .25, 3), (8.9, .12, 5))): return sum(a * np.sin(2 * np.pi * f * r * t(s) + r) * np.exp(-t(s) * d * 3 / s) for r, a, d in parts)
def save(name, x, peak=.92, drive=1.0):
    x = np.tanh(x / np.abs(x).max() * drive) ; x = x / np.abs(x).max() * peak; n = int(.03 * SR); x[-n:] *= np.linspace(1, 0, n); x[:40] *= np.linspace(0, 1, 40)
    with wave.open(f'Assets/Resources/Audio/{name}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
# the pull before the blow: 4.5 seconds that end in silence
T = t(4.5); k = T / 4.5; x = np.zeros_like(T)
for f in (55, 82.5, 110.4, 165): x += np.sin(2 * np.pi * np.cumsum(f * 2 ** (k ** 2 * 1.6)) / SR + f) * k ** 1.6 * (.8 + .2 * np.sin(2 * np.pi * np.cumsum(3 + 14 * k ** 2) / SR))
n = noise(4.5); air = band(n, 300, 1200) * (1 - k) + band(n, 1500, 7000) * k; x += air * k ** 2.4 * 1.5; x[-int(.06 * SR):] *= np.linspace(1, 0, int(.06 * SR)); save('exec_rise_0', x, .8, 1.3)
# the blow: a drop below hearing, a crack on top, rubble and a long room
for i in range(2):
    s = 3.2; x = 1.5 * sweep(s, 150 - i * 25, 31 + i * 3, 9) * np.exp(-t(s) * 1.9); x += .9 * low(noise(s), 420) * np.exp(-t(s) * 3.2); x += 1.1 * band(noise(s), 900, 7000) * np.exp(-t(s) * 26); x += .5 * band(noise(s), 200, 2200) * np.exp(-t(s) * 5)
    for _ in range(26): a = rng.uniform(.15, 1.9); g = band(noise(.09), 300, 2600) * np.exp(-t(.09) * 45); add(x, g * rng.uniform(.1, .6) * (2.1 - a), a)
    save(f'exec_boom_{i}', room(x, 2.4, .35, 2600), .97, 2.4)
# a great blade that rings
for i, f in enumerate((1180, 1420, 1010)):
    s = 1.5; x = sum(a * np.sin(2 * np.pi * f * r * t(s) * (1 + .0015 * np.sin(2 * np.pi * 5 * t(s)))) * np.exp(-t(s) * d) for r, a, d in ((1, .5, 5), (1.51, .45, 6), (2.33, .4, 7), (3.19, .3, 9), (4.47, .25, 12), (6.1, .15, 16))); e = np.minimum(1, t(s) / .05) * np.exp(-t(s) * 11); x += 1.5 * band(noise(s), 2600, 11000) * e; save(f'exec_shing_{i}', room(x, 1.2, .25, 9000), .8)
# stone that tears out of the ground
for i in range(3):
    s = 1.3; x = 1.2 * sweep(s, 105 + i * 12, 38, 7) * np.exp(-t(s) * 4)
    for _ in range(38): a = rng.uniform(0, .75) ** 1.4; l = rng.uniform(.02, .08); add(x, band(noise(l), 180, rng.uniform(900, 3600)) * np.exp(-t(l) * 60) * rng.uniform(.4, 1.6) * (1 - a), a)
    x += .5 * band(noise(s), 90, 700) * np.exp(-t(s) * 5) * (1 + .6 * np.sin(2 * np.pi * 23 * t(s))); save(f'exec_stone_{i}', room(x, 1.1, .2, 2200), .92, 1.6)
# a star on its way down, with glass in it
for i in range(2):
    s = 1.8; k = t(s) / s; x = sweep(s, 2300 - i * 500, 190, 2.4) * np.sin(np.pi * k) ** .7 * .5 + .8 * band(noise(s), 700, 4200) * k ** 1.5 * (1 - k) ** .4
    for j in range(16): a = rng.uniform(0, 1.3); add(x, bell(rng.choice([1568, 1865, 2093, 2349, 2794, 3136]), .45) * rng.uniform(.05, .16), a)
    save(f'exec_star_{i}', room(x, 2, .4, 8000), .8)
save('exec_bell_0', room(bell(196, 3.4) + .5 * bell(293.7, 3.4), 2.6, .35), .85)
save('exec_bell_1', room(bell(220, 3.2), 2.6, .35), .85)
# voices: many slightly different saws through the shapes of a mouth
s = 4.2; T = t(s); x = np.zeros_like(T)
for f in (146.8, 220, 293.7, 370, 440, 587.3):
    for _ in range(5):
        d = f * (1 + rng.uniform(-.006, .006)); ph = 2 * np.pi * np.cumsum(d * (1 + .004 * np.sin(2 * np.pi * rng.uniform(4.5, 6) * T + rng.uniform(0, 6)))) / SR + rng.uniform(0, 6); x += sum(np.sin(ph * h) / h for h in range(1, 14)) * (1 if f < 500 else .5)
v = band(x, 560, 900) * 1.6 + band(x, 980, 1350) + .3 * band(x, 2500, 3100) + .35 * low(x, 320); v += band(noise(s), 1800, 5200) * np.abs(v).max() * .012; v *= np.minimum(1, T / .35) * np.exp(-np.maximum(0, T - 1.3) * 1.35); save('exec_choir_0', room(v, 3, .5, 6000), .85)
