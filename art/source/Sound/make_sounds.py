"""Prepares the forest's sounds from public-domain recordings and plays the harp tune on recorded harp notes.

Usage: python3 make_sounds.py <download folder> [output folder]
Needs FFmpeg, oggenc (vorbis-tools), bsdtar, NumPy and SciPy. Missing recordings are downloaded from sources.tsv and checked against it.
"""
import csv
import hashlib
import subprocess
import sys
import urllib.request
import wave
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from scipy.signal import butter, fftconvolve, resample_poly, sosfiltfilt

HERE = Path(__file__).resolve().parent
RATE = 44100
# Long sounds hold nothing useful above 16 kHz, so a lower rate keeps the repository small.
LONG = 32000


def fetch(row):
    path = CACHE / row["file"]
    if not path.exists():
        request = urllib.request.Request(row["url"], headers={"User-Agent": "Mozilla/5.0"})
        path.write_bytes(urllib.request.urlopen(request, timeout=120).read())
    if hashlib.sha256(path.read_bytes()).hexdigest() != row["sha256"]:
        raise SystemExit(f"{path} differs from the recorded source.")


def read(name, start=0.0, length=None, channels=1, rate=RATE):
    command = ["ffmpeg", "-v", "error", "-ss", str(start)] + (["-t", str(length)] if length else [])
    command += ["-i", str(CACHE / name), "-ac", str(channels), "-ar", str(rate), "-f", "f32le", "-"]
    data = np.frombuffer(subprocess.run(command, check=True, capture_output=True).stdout, "<f4").astype(float)
    return data.reshape(-1, channels) if channels > 1 else data


def write(name, sound, rate=RATE):
    if np.max(np.abs(sound)) > 1:
        raise SystemExit(f"{name} is too loud.")
    data = np.round(sound * 32767).astype("<i2")
    path = OUT / f"{name}.wav"
    with wave.open(str(path), "wb") as file:
        file.setnchannels(1 if data.ndim == 1 else data.shape[1])
        file.setsampwidth(2)
        file.setframerate(rate)
        file.writeframes(data.tobytes())
    if rate == LONG:
        # A fixed serial number gives the same file each time.
        subprocess.run(["oggenc", "-Q", "-q", "8", "-s", "1", "-o", str(path.with_suffix(".ogg")), str(path)], check=True)
        path.unlink()


def cut(sound, kind, pitch, rate=RATE, order=2):
    return sosfiltfilt(butter(order, pitch, kind, fs=rate, output="sos"), sound, axis=0)


def fade(sound, start, end, rate=RATE):
    a, b = int(start * rate), int(end * rate)
    shape = np.ones(len(sound))
    shape[:a] = np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    shape[-b:] = np.cos(np.linspace(0, np.pi / 2, b)) ** 2
    return sound * (shape if sound.ndim == 1 else shape[:, None])


def loud(sound, rms_db, peak_db=-1.5):
    """Set the average loudness, without letting the loudest moment pass the peak."""
    gain = 10 ** (rms_db / 20) / np.sqrt(np.mean(sound ** 2))
    return sound * min(gain, 10 ** (peak_db / 20) / np.max(np.abs(sound)))


def loop(sound, seconds, rate):
    """Blend the end into the start, so the repeat cannot be heard."""
    n = int(seconds * rate)
    x = np.linspace(0, np.pi / 2, n)[:, None]
    body = sound[n:].copy()
    body[-n:] = body[-n:] * np.cos(x) + sound[:n] * np.sin(x)
    return body


def soften(sound, amount=0.5):
    """Turn a hard click into a softer touch by evening out its first moments."""
    window = np.hanning(int(0.012 * RATE))
    size = np.sqrt(fftconvolve(sound ** 2, window / window.sum(), "same").clip(0))
    return sound / (size + 0.02 * size.max()) ** amount


def clear(sound, extra):
    """Lift what a phone speaker can play. Deep notes barely reach a child holding a phone."""
    return sound + extra * cut(sound, "high", 320)


def places():
    stream = read("Stream.mp3", 20, 34, 2, LONG)
    # A little less hiss than standing right beside it.
    stream = cut(stream, "high", 90, LONG)
    stream = 0.55 * stream + 0.45 * cut(stream, "low", 3500, LONG)
    write("River", loud(loop(stream, 4, LONG), -20), LONG)
    forest = cut(read("Forest.mp3", 584, 66, 2, LONG), "high", 450, LONG)
    write("ForestAir", loud(loop(forest, 6, LONG), -28), LONG)


# Recording, then the start and end of one phrase in seconds.
BIRDS = [("HermitThrush", 5.85, 6.8), ("HermitThrush", 13.45, 14.7), ("HermitThrush", 21.3, 22.6),
         ("FoxSparrow", 4.25, 6.7), ("FoxSparrow", 20.0, 22.55), ("SongSparrow", 3.35, 6.45),
         ("SongSparrow", 21.25, 23.25)]


def birds():
    count = {}
    for name, start, end in BIRDS:
        count[name] = count.get(name, 0) + 1
        song = cut(read(name + ".mp3", start - 0.15, end - start + 0.75), "high", 1200, order=3)
        write(f"Bird{name}{count[name]}", loud(fade(song, 0.1, 0.5), -24, -5))


# Where each clean step on the wooden deck begins, in seconds.
DECK = (10.227, 43.971, 21.287, 52.798, 29.721, 38.618, 27.412, 35.177)


def size(sound, ms):
    window = int(ms * RATE / 1000)
    return np.sqrt(np.convolve(sound ** 2, np.ones(window) / window, "same"))


def footstep(sound, length, low):
    """Keep one whole step, from the first touch until it fades. Its own soft start is left alone."""
    sound = cut(sound, "high", low)
    near = size(sound, 8)
    begin = max(0, np.argmax(near > near.max() * 0.15) - int(0.004 * RATE))
    return fade(sound[begin:begin + int(length * RATE)], 0.006, 0.16)


def footsteps(name, found, target_db):
    """Even out the steps by what a phone speaker plays, but keep a little of their natural difference."""
    heard = [size(cut(step, "high", 250), 60).max() for step in found]
    usual = np.median(heard)
    for i, (step, level) in enumerate(zip(found, heard), 1):
        write(f"{name}{i}", step * 10 ** (target_db / 20) / level * (level / usual) ** 0.3)


def steps():
    sand = []
    for foot in ("L1", "L2", "L3", "R1", "R2", "R3"):
        path = CACHE / f"Sand{foot}.flac"
        inside = f"Fantozzi-footsteps/flac/Fantozzi-Sand{foot}.flac"
        path.write_bytes(subprocess.run(["bsdtar", "-xOf", str(CACHE / "SandSteps.7z"), inside], check=True, capture_output=True).stdout)
        sand.append(footstep(read(path.name), 0.32, 120))
    footsteps("StepTrail", sand, -22.5)
    deck = read("DeckSteps.mp3")
    footsteps("StepBoards", [footstep(deck[int(at * RATE):int((at + 0.5) * RATE)], 0.3, 90) for at in DECK], -25.6)


def touches():
    for i in range(1, 6):
        plank = clear(cut(soften(read(f"PlankHit{i}.ogg"), 0.35), "high", 90), 2)
        write(f"Plank{i}", loud(fade(plank, 0.002, 0.25), -24, -6))
    # The cloth slides off, then two planks shift underneath.
    sound = np.zeros(int(1.7 * RATE))
    for name, at, size in (("Cloth1.ogg", 0, 1), ("Cloth3.ogg", 0.32, 0.8), ("PlankHit2.ogg", 0.72, 0.4), ("PlankHit4.ogg", 0.95, 0.28)):
        part = read(name)
        part = fade(soften(part, 0.35), 0.003, 0.05)
        part = size * part / np.max(np.abs(part))
        a = int(at * RATE)
        part = part[:len(sound) - a]
        sound[a:a + len(part)] += part
    write("PlanksUncovered", loud(fade(cut(sound, "high", 100), 0.01, 0.2), -24, -6))


NOTES = {"C": 0, "Cs": 1, "D": 2, "Ds": 3, "E": 4, "F": 5, "Fs": 6, "G": 7, "Gs": 8, "A": 9, "As": 10, "B": 11}


def pitch(name):
    return NOTES[name[:-1]] + 12 * int(name[-1])


# An original tune in G, three beats to a bar. Each bar has its chord and its melody as note:beats.
FIRST = """
G  D5:2 B4:1        | D  A4:3             | Em G4:1 A4:1 B4:1   | C  E5:2 D5:1
G  B4:2 D5:1        | Em G5:2 E5:1        | Am E5:1 D5:1 C5:1   | D  A4:3
G  D5:2 B4:1        | Bm Fs5:2 D5:1       | C  E5:1 G5:1 E5:1   | G  D5:3
Am C5:1 B4:1 A4:1   | D  Fs4:2 A4:1       | G  G4:3             | G  -:3
"""
MIDDLE = """
Em B4:1 E5:1 G5:1   | C  G5:2 E5:1        | G  D5:2 B4:1        | D  A4:3
C  E5:1.5 D5:1.5    | G  D5:1 B4:1 G4:1   | Am A4:1 C5:1 E5:1   | D  D5:3
"""
LAST = """
G  D5:2 B4:1        | Bm Fs5:2 D5:1       | C  E5:1 G5:1 E5:1   | G  D5:3
Am C5:1 B4:1 A4:1   | D  Fs4:2 A4:1       | G  G4:3             | G  -:3
"""
OPENING = "G -:3 | C -:3 | G -:3 | D -:3"
CHORDS = {"G": ("G2", "D3", "G3", "B3"), "D": ("Fs2", "D3", "A3", "D4"), "Em": ("E2", "B2", "G3", "B3"),
          "C": ("C2", "G2", "E3", "G3"), "Am": ("A2", "E3", "A3", "C4"), "Bm": ("B2", "Fs3", "B3", "D4")}


def tune():
    rng = np.random.default_rng(24)
    harp = {}
    for path in CACHE.glob("Harp_*_v*.wav"):
        _, name, touch = path.stem.split("_")
        note = read(path.name, channels=2)
        begin = max(0, np.argmax(np.abs(note).max(1) > np.abs(note).max() * 0.05) - 80)
        note = note[begin:]
        # The library's octaves are one lower than usual. Its takes also differ in loudness.
        harp[pitch(name) + 12, touch] = note / np.sqrt(np.mean(note[:RATE // 2] ** 2))

    beat = 60 / 80
    bars = [bar.split() for part in (OPENING, FIRST, MIDDLE, LAST) for line in part.strip().splitlines() for bar in line.split("|")]
    length = len(bars) * 3 * beat + 8
    dry = np.zeros((int(length * RATE), 2))

    def pluck(at, key, size, touch):
        near = min((k for k, t in harp if t == touch), key=lambda k: (abs(k - key), k))
        up = 2 ** ((key - near) / 12)
        note = harp[near, touch]
        if near != key:
            note = resample_poly(note, 1000, round(1000 * up), axis=0)
        note = fade(note[:int(5 * RATE)], 0.001, 0.4)
        a = int(max(0, at + rng.normal(0, 0.009)) * RATE)
        note = note[:len(dry) - a]
        dry[a:a + len(note)] += note * size * rng.uniform(0.88, 1.08)

    now = 0.3
    for index, (chord, *melody) in enumerate(bars):
        # The last bars slow down, as a player would.
        pace = beat * (1 + 0.10 * max(0, index - len(bars) + 4))
        low, *upper = (pitch(name) for name in CHORDS[chord])
        ending = index == len(bars) - 1
        pluck(now, low, 0.42, "v2")
        if ending:
            for i, key in enumerate(upper + [pitch("D4"), pitch("G4"), pitch("B4")]):
                pluck(now + 0.13 * (i + 1), key, 0.30, "v2")
        else:
            # A rolling figure, left open now and then so the tune can breathe.
            figure = (0, 1, 2, 1, 0) if index % 4 != 3 else (0, 1, 2)
            for i, step in enumerate(figure):
                pluck(now + pace * (i + 1) / 2, upper[step], 0.19, "v2")
        at = now
        for item in melody:
            name, beats = item.split(":")
            if name != "-":
                pluck(at, pitch(name), 0.62 if at == now else 0.5, "v3")
            at += pace * float(beats)
        now += 3 * pace
    dry = dry[:int((now + 4.5) * RATE)]
    # A small wooden room around the recorded notes.
    t = np.arange(int(1.6 * RATE)) / RATE
    room = cut(rng.standard_normal((len(t), 2)), "low", 3800) * (np.exp(-t / 0.32) * (1 - np.exp(-t / 0.01)))[:, None]
    room /= np.sqrt((room ** 2).sum(0))
    wet = np.stack([fftconvolve(dry[:, i], room[:, i])[:len(dry)] for i in (0, 1)], 1)
    sound = cut(dry + 0.22 * wet, "high", 50)
    sound = resample_poly(sound, 320, 441, axis=0)
    write("HarpTune", loud(fade(sound, 0.01, 3, LONG), -21, -2), LONG)


if __name__ == "__main__":
    CACHE = Path(sys.argv[1])
    OUT = Path(sys.argv[2]) if len(sys.argv) > 2 else HERE.parents[2] / "game/Assets/Zuppi/Sound"
    CACHE.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    with open(HERE / "sources.tsv", newline="") as file:
        rows = list(csv.DictReader(file, delimiter="\t"))
    with ThreadPoolExecutor(6) as workers:
        list(workers.map(fetch, rows))
        for job in [workers.submit(job) for job in (places, birds, steps, touches, tune)]:
            job.result()
    print("Wrote the sounds to", OUT)
