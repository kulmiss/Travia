"""Makes the background music of Travia: an own tune in a five-note scale, plucked strings, soft drums. Needs numpy.
Usage: python tools/audio/music.py Assets/Travia/Resources/Audio/music.wav"""
import sys, wave
import numpy as np

RATE, BPM = 22050, 92
BEAT = 60 / BPM
BARS = 16
LOOP = int(BARS * 4 * BEAT * RATE)
rng = np.random.default_rng(7)
out = np.zeros((LOOP, 2))
SCALE = [0, 2, 4, 7, 9]                       # C D E G A
note = lambda step, base=60: base + 12 * (step // 5) + SCALE[step % 5]
hz = lambda midi: 440 * 2 ** ((midi - 69) / 12)

def pluck(freq, seconds, soft):
    """A plucked string: noise going round in a short delay line, a little darker every time."""
    n, size = int(seconds * RATE), max(2, int(RATE / freq))
    line = np.convolve(rng.uniform(-1, 1, size + soft), np.ones(soft) / soft, "same")[:size]
    s = np.zeros(n)
    for start in range(0, n, size):
        part = min(size, n - start); s[start:start + part] = line[:part]
        line = .996 * (.5 * line + .5 * np.roll(line, 1))
    s /= np.abs(s).max() + 1e-9
    return s * np.minimum(1, np.linspace(n / 200, 0, n))      # no click at the end

def drum(low):
    n = int(.28 * RATE); t = np.arange(n) / RATE
    if low: return np.sin(2 * np.pi * (72 * t + 5 * (1 - np.exp(-t * 28)))) * np.exp(-t * 13)
    x = rng.uniform(-1, 1, n) * np.exp(-t * 55); return .5 * np.convolve(x, [.3, .4, .3], "same") + .5 * np.sin(2 * np.pi * 240 * t) * np.exp(-t * 34)

def put(sound, beat, gain, side=0.0):
    """Adds a sound; what rings past the end goes to the start, so the loop has no gap."""
    i = (int(beat * BEAT * RATE) + np.arange(len(sound))) % LOOP
    np.add.at(out[:, 0], i, sound * gain * (1 - max(0, side))); np.add.at(out[:, 1], i, sound * gain * (1 + min(0, side)))

# (beat in the phrase, step in the scale); four phrases of four bars: A B A C
A = [(0, 5), (1, 7), (1.5, 6), (2, 5), (3, 4), (4, 3), (5, 4), (5.5, 5), (6, 4), (8, 5), (9, 7), (9.5, 8), (10, 7), (11, 6), (12, 5), (13, 6), (13.5, 5), (14, 4)]
B = [(0, 8), (1, 7), (1.5, 8), (2, 9), (3, 8), (4, 7), (5, 6), (5.5, 7), (6, 5), (8, 6), (9, 7), (9.5, 6), (10, 5), (11, 4), (12, 3), (13, 4), (13.5, 3), (14, 2)]
C = [(0, 3), (.5, 4), (1, 5), (2, 7), (3, 6), (4, 5), (5, 4), (6, 5), (8, 8), (9, 7), (10, 6), (11, 5), (12, 4), (13, 3), (14, 5)]
BASS = [[0, 0, 4, 3], [4, 3, 0, 3], [0, 0, 4, 3], [3, 4, 3, 0]]
for p, tune in enumerate([A, B, A, C]):
    for beat, step in tune: put(pluck(hz(note(step)), 1.7, 5), p * 16 + beat, .30, .18)
    for bar, step in enumerate(BASS[p]):
        b = p * 16 + bar * 4; low = pluck(hz(note(step, 36)), 2.4, 12)
        put(low, b, .34); put(low, b + 2.5, .20)
        for k, up in enumerate([0, 2, 4, 2]): put(pluck(hz(note(step % 5 + up, 48)), 1.2, 9), b + k + .5, .10, -.35)
        for k in (0, 2.5): put(drum(True), b + k, .30)
        for k in (1, 1.75, 3, 3.5): put(drum(False), b + k, .10 if k % 1 == 0 else .055, .25)
# a small room: a few quiet echoes
for delay, gain in ((.083, .16), (.131, .12), (.197, .08)): out += gain * np.roll(out, int(delay * RATE), 0)[:, ::-1]
out *= .62 / np.abs(out).max()
with wave.open(sys.argv[1], "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((out * 32767).astype("<i2").tobytes())
print(f"{LOOP / RATE:.1f} s, loudness {20 * np.log10(np.sqrt((out ** 2).mean())):.1f} dB, step at the loop point {abs(out[0] - out[-1]).max():.4f}")
