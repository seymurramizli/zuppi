"""Prepare the board's spoken lines for the game: python3 make_voice.py <folder of recordings> [output folder]

Takes one recording per line, named as in RECORDING.md, in any format FFmpeg reads. Trims the quiet at
each end, removes rumble and gives every line the same loudness.
"""
import pathlib
import subprocess
import sys
import wave

import numpy as np

RATE = 44100
HERE = pathlib.Path(__file__).resolve().parent
LINES = ["choose-plan", "count", "other-bundles", "same-number", "one-bundle-two-bundles", "one-bundle-three-bundles",
         "add-two-bundles", "add-three-bundles", "answer-two-bundles", "answer-three-bundles",
         "tap-number", "tap-hint", "tap-show-me", "tap-check", "tap-build",
         "clue-round-door", "clue-river-turtle", "clue-tall-mushrooms", "clue-river-frog", "clue-square-door",
         "clue-old-stump", "clue-night-light", "clue-shady-turtle", "clue-bees-love",
         "clue-read", "clue-found", "clue-missed", "clue-hinted", "clue-shown"]


def prepare(source, target):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", source, "-af", "highpass=f=80", "-ac", "1", "-ar", str(RATE),
                          "-f", "f32le", "-"], check=True, capture_output=True).stdout
    sound = np.frombuffer(raw, "<f4").astype(float)
    block = RATE // 100
    size = np.sqrt((sound[:len(sound) // block * block].reshape(-1, block) ** 2).mean(1))
    speech = np.flatnonzero(size > size.max() * 0.02)
    # Keep a breath before the first word and let the last one ring out.
    sound = sound[max(0, (speech[0] - 8) * block):(speech[-1] + 20) * block]
    sound = sound * 10 ** (-19 / 20) / np.sqrt((size[size > size.max() * 0.1] ** 2).mean())
    sound = sound * min(1, 0.8 / np.abs(sound).max())
    ease = np.linspace(0, 1, RATE // 50)
    sound[:len(ease)] *= ease
    sound[-len(ease):] *= ease[::-1]
    with wave.open(str(target), "wb") as file:
        file.setparams((1, 2, RATE, 0, "NONE", ""))
        file.writeframes((sound * 32767).round().astype("<i2").tobytes())
    return len(sound) / RATE


source = pathlib.Path(sys.argv[1])
output = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else HERE.parents[2] / "game/Assets/Zuppi/Voice"
found = {path.stem: path for path in sorted(source.iterdir()) if path.stem in LINES}
output.mkdir(parents=True, exist_ok=True)
for line, path in found.items():
    print(f"{line:26}{prepare(path, output / (line + '.wav')):5.1f} s")
if len(found) < len(LINES):
    sys.exit("Still to record: " + ", ".join(line for line in LINES if line not in found))
