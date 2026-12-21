#!/usr/bin/env python3
"""Synthétise les couches de la musique adaptative : une nappe en boucle par humeur (Nappe_<humeur>) et des phrases
courtes (Phrase_<humeur>_<n>) jouées par-dessus au hasard. Tout est en ré (pentatonique majeure le jour, mineure la
nuit), si bien que n'importe quelle phrase s'accorde avec n'importe quelle nappe.

Usage : python3 Tools/synth-music.py   (stdlib + ffmpeg)
"""
import array, math, os, random, subprocess, tempfile, wave

AUDIO = os.path.join(os.path.dirname(__file__), "..", "Assets", "Gabian", "Resources", "Audio")
RATE = 32000
D3 = 146.83


def note(semitones):
    return D3 * 2 ** (semitones / 12)


MAJOR = [0, 2, 4, 7, 9]   # ré mi fa# la si
MINOR = [0, 3, 5, 7, 10]  # ré fa sol la do


def table(harmonics):
    size = 4096
    t = [sum(a * math.sin(2 * math.pi * (k + 1) * i / size) for k, a in enumerate(harmonics)) for i in range(size)]
    peak = max(abs(v) for v in t)
    return [v / peak for v in t], size


def pad(chords, seconds, harmonics, brightness, seed):
    """Accords tenus (voix désaccordées, attaque lente) enchaînés, puis raccord en fondu enchaîné pour boucler."""
    rnd = random.Random(seed)
    wave_table, size = table(harmonics)
    fade = 3.0
    n, nf = int(seconds * RATE), int(fade * RATE)
    out = [0.0] * (n + nf)
    span = (seconds + fade) / len(chords)
    for c, chord in enumerate(chords):
        start, end = c * span - 1.5, (c + 1) * span + 1.5
        for semis in chord:
            for detune in (-0.07, 0.0, 0.06):
                f = note(semis) * 2 ** (detune / 12)
                step, phase = f * size / RATE, rnd.random() * size
                lfo, lfo_phase = rnd.uniform(.05, .15), rnd.random() * 6.28
                i0, i1 = max(0, int(start * RATE)), min(len(out), int(end * RATE))
                for i in range(i0, i1):
                    t = i / RATE
                    env = min(1, (t - start) / 2.2, (end - t) / 2.2)
                    out[i] += wave_table[int(phase) & 4095] * env * (.75 + .25 * math.sin(lfo * 6.283 * t + lfo_phase))
                    phase += step
    lowpass(out, brightness)
    loop = [out[i] * math.sqrt(i / nf) + out[n + i] * math.sqrt(1 - i / nf) if i < nf else out[i] for i in range(n)]
    return loop


def lowpass(s, k):
    y = 0.0
    for i, v in enumerate(s):
        y += (v - y) * k
        s[i] = y


def pluck(f, seconds, brightness, rnd):
    """Corde pincée (Karplus-Strong)."""
    period = max(2, int(RATE / f))
    buf = [rnd.uniform(-1, 1) for _ in range(period)]
    lowpass(buf, brightness)
    out, idx, decay = [], 0, .996
    for _ in range(int(seconds * RATE)):
        a, b = buf[idx], buf[(idx + 1) % period]
        out.append(a)
        buf[idx] = (a + b) * .5 * decay
        idx = (idx + 1) % period
    return out


def bell(f, seconds, partials, rnd):
    out = []
    for i in range(int(seconds * RATE)):
        t = i / RATE
        out.append(sum(a * math.sin(2 * math.pi * f * r * t) * math.exp(-t * d) for r, a, d in partials) * min(1, t * 300))
    return out


def phrase(scale, low, high, tempo, voice, seed):
    """Petite mélodie : marche aléatoire sur la gamme, rythme libre en croches, finit longue sur la tonique ou la quinte."""
    rnd = random.Random(seed)
    degrees = [o * 12 + s for o in range(-1, 4) for s in scale if low <= o * 12 + s <= high]
    beat = 60 / tempo / 2
    count, pos = rnd.randint(6, 11), rnd.randrange(len(degrees) // 3, 2 * len(degrees) // 3)
    events, t = [], 0.0
    for k in range(count):
        last = k == count - 1
        if last:
            pos = min(range(len(degrees)), key=lambda j: abs(j - pos) + (0 if degrees[j] % 12 in (0, 7) else 99))
        events.append((t, degrees[pos], 4 if last else 2.5))
        if voice == "mandoline":  # trémolo : la note est répétée vite
            for r in range(1, 5 if not last else 9):
                events.append((t + r * beat / 3, degrees[pos], 1.2))
        t += beat * rnd.choice([1, 1, 2, 2, 3] if not last else [4])
        pos = max(0, min(len(degrees) - 1, pos + rnd.choice([-2, -1, -1, 1, 1, 2, 0])))
        if voice == "harpe" and rnd.random() < .5:  # arpège montant
            for r in range(1, 3):
                events.append((t - beat + r * beat / 3, degrees[min(len(degrees) - 1, pos + r)], 2.5))
    length = t + 4.5
    out = [0.0] * int(length * RATE)
    for start, semis, dur in events:
        f = note(semis)
        if voice in ("guitare", "mandoline", "harpe"):
            s = pluck(f, dur, {"guitare": .45, "mandoline": .7, "harpe": .3}[voice], rnd)
            gain = .45 if voice == "mandoline" else .7
        elif voice == "piano":
            s = bell(f, dur, [(1, 1, 2.2), (2, .4, 3.5), (3, .15, 5), (4, .06, 7)], rnd)
            gain = .5
        else:  # célesta
            s = bell(f * 2, dur, [(1, 1, 3), (2.76, .25, 6), (5.4, .08, 9)], rnd)
            gain = .35
        g = gain * rnd.uniform(.75, 1)
        i0 = int(start * RATE)
        for i, v in enumerate(s):
            if i0 + i < len(out):
                out[i0 + i] += v * g
    return out


def write(name, samples, lufs, effects):
    with tempfile.NamedTemporaryFile(suffix=".wav") as raw:
        peak = max(1e-6, max(abs(v) for v in samples))
        pcm = array.array("h", (int(v / peak * 30000) for v in samples))
        with wave.open(raw.name, "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(RATE)
            w.writeframes(pcm.tobytes())
        chain = (effects + "," if effects else "") + "aformat=channel_layouts=stereo"
        stats = subprocess.run(["ffmpeg", "-hide_banner", "-i", raw.name, "-af", chain + ",loudnorm=print_format=json", "-f", "null", "-"],
                               capture_output=True, text=True).stderr
        import json
        measured = float(json.loads(stats[stats.rindex("{"):stats.rindex("}") + 1])["input_i"])
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", raw.name, "-af", f"{chain},volume={lufs - measured:.2f}dB,alimiter=limit=0.9:latency=1",
                        "-ar", "44100", "-c:a", "libvorbis", "-q:a", "6", os.path.join(AUDIO, name + ".ogg")], check=True)
    print("ok", name)


# Réverbération de salle douce et léger élargissement stéréo pour les phrases.
ROOM = "aecho=0.8:0.7:57|113|181|263:0.32|0.24|0.17|0.11,extrastereo=m=1.6"
MOODS = {
    # humeur : (accords en demi-tons depuis ré3, harmoniques, filtre, gamme, voix, tempo)
    "jour": ([[0, 7, 16, 21], [-3, 9, 14, 19], [-5, 7, 14, 23], [-3, 4, 12, 21]], [1, .5, .3, .2, .12, .08], .05, MAJOR,
             ["guitare", "mandoline", "harpe", "guitare"], 84),
    "soir": ([[0, 7, 14, 21], [-5, 2, 11, 19], [-3, 4, 12, 19], [-1, 7, 14, 18]], [1, .4, .2, .1, .05], .03, MAJOR,
             ["guitare", "harpe", "guitare", "piano"], 70),
    "vol": ([[0, 7, 14, 19, 26], [-5, 2, 9, 14, 23], [-3, 4, 11, 16, 24], [-5, 2, 7, 14, 21]], [1, .25, .3, .08, .1], .07, MAJOR,
            ["harpe", "celesta", "harpe", "mandoline"], 76),
    "nuit": ([[0, 7, 15, 22], [-4, 3, 12, 19], [-2, 5, 14, 22], [-5, 3, 10, 17]], [1, .3, .12, .05], .025, MINOR,
             ["piano", "celesta", "guitare", "piano"], 62),
}


def main():
    for mood, (chords, harmonics, brightness, scale, voices, tempo) in MOODS.items():
        write("Nappe_" + mood, pad(chords, 32, harmonics, brightness, hash(mood) & 255), -26, "")
        for k in range(8):
            voice = voices[k % len(voices)]
            write(f"Phrase_{mood}_{k + 1}", phrase(scale, 7, 31, tempo, voice, 1000 * k + len(mood)), -24, ROOM)


if __name__ == "__main__":
    main()
