#!/usr/bin/env python3
"""Génère les sons d'ambiance et les couches musicales par l'API sound-generation d'ElevenLabs.

Usage : ELEVENLABS_API_KEY=... python3 Tools/generate-sounds.py [nom ...] [--force]
Chaque son est écrit dans Assets/Gabian/Resources/Audio/<nom>.ogg, normalisé (loudnorm) ; un fichier existant
n'est pas régénéré sans --force.
"""
import json, os, subprocess, sys, tempfile, urllib.request

AUDIO = os.path.join(os.path.dirname(__file__), "..", "Assets", "Gabian", "Resources", "Audio")
KEY = "in D major, warm, mediterranean, slow, gentle, no drums"

# nom : (prompt, durée en s, boucle, LUFS)
SOUNDS = {
    # Ambiances en boucle
    "Amb_drisses": ("Sailboat marina in the wind: metal halyards clinking and tapping against aluminium masts, rigging creaking, soft water, no voices", 30, True, -24),
    "Amb_terrasse": ("Busy French cafe terrace by the harbour: cups and saucers, cutlery, quiet chatter in French, chairs scraping, espresso machine in the distance", 30, True, -24),
    "Amb_marche": ("Morning fish market on a Mediterranean harbour quay: fishmongers calling out in French, ice shovelled, crates dropped, seagulls, lively crowd", 30, True, -24),
    "Amb_rochers": ("Waves crashing and breaking on rocky coastline cliffs, spray, water draining through pebbles and rocks, strong sea", 30, True, -24),
    "Amb_soiree": ("Warm summer night in a Mediterranean old harbour: distant laughter and voices from bars, faint music from far away, soft water lapping", 30, True, -24),
    "Amb_martinets": ("Flock of common swifts screaming and swooping over rooftops on a summer evening in southern France", 22, True, -26),
    "Amb_altitude": ("High altitude wind, deep airy hollow whoosh above the clouds, smooth steady, no birds", 25, True, -26),
    # Sons ponctuels
    "Sfx_petanque": ("Petanque game: metal boule hitting another boule with a sharp clack, then rolling on gravel, short cheer of old men", 6, False, -20),
    "Sfx_klaxon": ("Two short impatient car horn honks in a narrow city street", 3, False, -22),
    "Sfx_sirene": ("Distant French police siren two-tone passing far away in a city", 8, False, -24),
    "Sfx_chien": ("Small dog barking a few times in the distance from a balcony", 4, False, -22),
    "Sfx_enfants": ("Children laughing and playing in a schoolyard far away", 7, False, -24),
    "Sfx_cloche_bateau": ("Ship's brass bell ringing two double strikes on a boat in a harbour", 5, False, -22),
    "Sfx_avion": ("Distant jet airliner passing high overhead, slow rumble fading in and out", 10, False, -24),
    "Sfx_drisse": ("Single sailboat halyard slapping several times against a metal mast in a gust of wind", 4, False, -22),
    # Musique : nappes en boucle (une par humeur) et phrases jouées par-dessus
    "Nappe_jour": (f"Ambient sustained string pad and soft accordion drone {KEY}, airy, sunny, seamless, no melody", 30, True, -22),
    "Nappe_soir": (f"Ambient warm sustained pad, soft cello and accordion drone in D, golden hour, melancholic, seamless, no melody, no drums", 30, True, -22),
    "Nappe_vol": (f"Ambient airy synth and choir pad {KEY}, wide, uplifting, floating, seamless, no melody", 30, True, -22),
    "Nappe_nuit": ("Ambient dark soft pad in D minor, low strings, calm night, seamless, no melody, no drums", 30, True, -22),
    "Phrase_guitare1": (f"Solo nylon string classical guitar short melodic phrase {KEY}, fingerpicked, ends softly", 8, False, -21),
    "Phrase_guitare2": (f"Solo flamenco-tinged nylon guitar arpeggio phrase {KEY}, gentle, rubato, ends softly", 8, False, -21),
    "Phrase_mandoline": (f"Solo mandolin tremolo melodic phrase {KEY}, provencal, ends softly", 7, False, -22),
    "Phrase_accordeon": (f"Solo French musette accordion short melodic phrase {KEY}, nostalgic, ends softly", 8, False, -22),
    "Phrase_harpe": (f"Solo harp glissando and arpeggio phrase {KEY}, shimmering, ends softly", 7, False, -22),
    "Phrase_flute": (f"Solo wooden flute short melodic phrase {KEY}, airy, ends softly", 7, False, -22),
    "Phrase_piano": ("Solo soft felt piano short melodic phrase in D minor, slow, night, ends softly", 8, False, -22),
    "Phrase_celesta": ("Solo celesta and music box short twinkling phrase in D minor, night, ends softly", 6, False, -23),
}


def generate(name, prompt, duration, loop, lufs):
    body = json.dumps({"text": prompt, "duration_seconds": duration, "loop": loop, "prompt_influence": 0.5,
                       "model_id": "eleven_text_to_sound_v2"}).encode()
    request = urllib.request.Request("https://api.elevenlabs.io/v1/sound-generation?output_format=mp3_44100_192", body,
                                     {"xi-api-key": os.environ["ELEVENLABS_API_KEY"], "Content-Type": "application/json"})
    with urllib.request.urlopen(request, timeout=180) as response, tempfile.NamedTemporaryFile(suffix=".mp3") as raw:
        raw.write(response.read())
        raw.flush()
        # Gain constant (mesure puis volume) : un loudnorm dynamique casserait le raccord des boucles.
        stats = subprocess.run(["ffmpeg", "-hide_banner", "-i", raw.name, "-af", "loudnorm=print_format=json", "-f", "null", "-"],
                               capture_output=True, text=True).stderr
        measured = float(json.loads(stats[stats.rindex("{"):stats.rindex("}") + 1])["input_i"])
        filters = f"volume={lufs - measured:.2f}dB,alimiter=limit=0.9:level=0:latency=1"
        if not loop:
            filters += f",afade=t=out:st={max(0, duration - .6):.2f}:d=0.6"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", raw.name, "-af", filters, "-ar", "44100", "-c:a", "libvorbis",
                        "-q:a", "6", os.path.join(AUDIO, name + ".ogg")], check=True)


def main():
    force = "--force" in sys.argv
    names = [a for a in sys.argv[1:] if not a.startswith("--")] or list(SOUNDS)
    for name in names:
        path = os.path.join(AUDIO, name + ".ogg")
        if os.path.exists(path) and not force:
            continue
        try:
            generate(name, *SOUNDS[name])
            print("ok", name)
        except urllib.error.HTTPError as error:
            print("échec", name, error.code, error.read()[:300].decode(errors="replace"))
            if error.code in (401, 402, 429):
                break


if __name__ == "__main__":
    main()
