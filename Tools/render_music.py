# Ashvale music with real instruments (2026-10-27). The tunes stay exactly as composed in
# MJ3D/Assets/_Game/Scripts/Audio/SynthClips.cs (Music(): every Pad(...) track — chords, bass pulse, lead melody);
# this script reads them from the source, gives each track its own instruments (General MIDI programs), writes a MIDI
# file, renders it with FluidSynth and the FluidR3Mono soundfont (MIT), and encodes a seamless loop to
#   MJ3D/Assets/_Game/Resources/Audio/Music/<MusicKind>/<clip name>.ogg
# which the game plays instead of the synth (Audio/RecordedClips). The generative tracks (caves, temple, canyon, the
# ghost ship's dirge) aren't Pad(...) tunes; Tools/render_dark_music.py writes and renders those.
#
#   python Tools/render_music.py <fluidsynth.exe> <soundfont.sf3> [only Kind ...]
# Needs ffmpeg on the PATH. Loops: the piece is rendered three times over and the middle pass kept, so reverb and
# release tails at the start of the loop are the real ones from the end of it.
import os, re, struct, subprocess, sys, tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "MJ3D", "Assets", "_Game", "Scripts", "Audio", "SynthClips.cs")
OUT = os.path.join(ROOT, "MJ3D", "Assets", "_Game", "Resources", "Audio", "Music")

# General MIDI programs (0-based)
STRINGS, SLOW_STR, PIZZ, HARP, TIMPANI = 48, 49, 45, 46, 47
NYLON, AC_BASS, ACCORDION, VIOLIN, CLARINET, OBOE, BASSOON = 24, 32, 21, 40, 71, 68, 70
FLUTE, RECORDER, PANFLUTE, SHAKUHACHI, WHISTLE = 73, 74, 75, 77, 78
TRUMPET, TROMBONE, BRASS, HARPSICHORD, TUBULAR, ORGAN = 56, 57, 61, 6, 14, 19
SITAR, SHANAI, TAIKO, WARM_PAD, CHOIR = 104, 111, 116, 89, 52
MARIMBA, MELODIC_TOM = 12, 117
PIANO, CELLO, HORN = 0, 42, 60

# per track: pads (list), pulse (bass on the beats), lead (melody)
ARR = {
    "Title":          dict(pads=[SLOW_STR, WARM_PAD]),
    "TownDay":        dict(pads=[SLOW_STR], pulse=NYLON, lead=FLUTE),
    "TownDay2":       dict(pads=[SLOW_STR], pulse=NYLON, lead=OBOE),
    "TownNight":      dict(pads=[WARM_PAD, SLOW_STR]),
    "Boss":           dict(pads=[STRINGS, BRASS], pulse=TIMPANI),
    "TitleDesert":    dict(pads=[SLOW_STR], lead=SHAKUHACHI),
    "DesertDay":      dict(pads=[SLOW_STR], pulse=AC_BASS, lead=SITAR),
    "DesertNight":    dict(pads=[WARM_PAD], lead=SHAKUHACHI),
    "DesertBoss":     dict(pads=[STRINGS, BRASS], pulse=TAIKO, lead=SHANAI),
    "Siege":          dict(pads=[STRINGS], pulse=TAIKO, lead=SHANAI),
    "Crossing":       dict(pads=[SLOW_STR], lead=SHAKUHACHI),
    "CoastDay":       dict(pads=[SLOW_STR], lead=WHISTLE),
    "CoastNight":     dict(pads=[WARM_PAD], lead=FLUTE),
    "TitleCoast":     dict(pads=[SLOW_STR], lead=HARP),
    "Voyage":         dict(pads=[ACCORDION], pulse=AC_BASS, lead=VIOLIN),
    "VoyageNight":    dict(pads=[SLOW_STR], lead=FLUTE),
    "VoyageBattle":   dict(pads=[STRINGS, BRASS], pulse=TIMPANI, lead=VIOLIN),
    "Kraken":         dict(pads=[STRINGS, BRASS], pulse=TIMPANI, lead=TROMBONE),
    "VellmarkDay":    dict(pads=[STRINGS], pulse=PIZZ, lead=OBOE),
    "VellmarkNight":  dict(pads=[WARM_PAD], lead=FLUTE),
    "TitleVellmark":  dict(pads=[STRINGS, ORGAN], lead=TUBULAR),
    "VmHarbour":      dict(pads=[ACCORDION], pulse=AC_BASS, lead=VIOLIN),
    "VmGuild":        dict(pads=[BRASS], pulse=TIMPANI, lead=TRUMPET),
    "VmCrownHill":    dict(pads=[STRINGS], lead=HARPSICHORD),
    "VmGardens":      dict(pads=[SLOW_STR], lead=FLUTE),
    "VmLowtown":      dict(pads=[SLOW_STR], pulse=NYLON, lead=CLARINET),
    "VmRookery":      dict(pads=[SLOW_STR], pulse=PIZZ, lead=PIZZ),
    "HomesteadDay":   dict(pads=[SLOW_STR], pulse=None, lead=FLUTE),
    "HomesteadNight": dict(pads=[WARM_PAD], lead=FLUTE),
    "HomeBase":       dict(pads=[WARM_PAD, SLOW_STR], lead=CELLO),
    "HomeBaseNight":  dict(pads=[WARM_PAD], lead=PIANO),
    "TitleHomestead": dict(pads=[SLOW_STR], lead=HARP),
    # Chapter IX (2026-10-30): Ashvale's tune in a minor key for the ruined town; the assault's drums
    "AshvaleRuined":  dict(pads=[SLOW_STR, WARM_PAD], lead=OBOE),
    "Assault":        dict(pads=[STRINGS, BRASS], pulse=TAIKO, lead=TRUMPET),
    # Chapter X (2026-10-30; the user: warm and hopeful): the camp by day (hand drums, flute, strings), the campfire at
    # night (nylon guitar, recorder, a warm pad), the low branches, the fire
    "Canopy":         dict(pads=[SLOW_STR], pulse=MELODIC_TOM, lead=FLUTE),
    "CanopyNight":    dict(pads=[WARM_PAD], pulse=NYLON, lead=RECORDER),
    "LowBranches":    dict(pads=[STRINGS], pulse=TAIKO, lead=BASSOON),
    "TreeFall":       dict(pads=[STRINGS, BRASS], pulse=TAIKO, lead=TRUMPET),
    # Chapter XI (2026-10-30; the user: the jungle has no music; four intense mission pieces): the night camp's quiet
    # guitar; Nyx shadowy (clarinet over plucked strings), Ezra fighting (drums, brass), Vaelor puzzle-like (harp over
    # plucked strings), the hero the sewer's dungeon sound (low strings, timpani, a tubular bell); the wardens, heroic
    "JungleCamp":     dict(pads=[WARM_PAD], pulse=NYLON, lead=NYLON),
    "MissionNyx":     dict(pads=[SLOW_STR], pulse=PIZZ, lead=CLARINET),
    "MissionEzra":    dict(pads=[STRINGS, BRASS], pulse=TAIKO, lead=TROMBONE),
    "MissionVaelor":  dict(pads=[STRINGS], pulse=PIZZ, lead=HARP),
    "MissionHero":    dict(pads=[SLOW_STR, WARM_PAD], pulse=TIMPANI, lead=TUBULAR),
    "Wardens":        dict(pads=[STRINGS, BRASS], pulse=TIMPANI, lead=TRUMPET),
    # Chapter XII (2026-10-31; the user): the Keep's floors grand and tense, rising floor by floor (organ, low choir,
    # timpani); the final fight in two parts (a dark choir and drums; her own theme, broken and fast); her past, slow and
    # low; Ezra's death (strings, a solo flute); the news (rising strings, the Canopy's tune); the cemetery (piano and
    # strings); the cliff and the credits (the title's chords, warm, at last with a melody)
    "Keep":           dict(pads=[ORGAN, CHOIR], pulse=TIMPANI, lead=TROMBONE),
    "KeepRising":     dict(pads=[ORGAN, CHOIR, STRINGS], pulse=TIMPANI, lead=HORN),
    "KeepSummit":     dict(pads=[ORGAN, CHOIR, BRASS], pulse=TAIKO, lead=TRUMPET),
    "ShadowHost":     dict(pads=[CHOIR, SLOW_STR], pulse=TAIKO, lead=TROMBONE),
    "Morwen":         dict(pads=[STRINGS], pulse=TIMPANI, lead=VIOLIN),
    "MorwenPast":     dict(pads=[WARM_PAD, SLOW_STR], lead=CELLO),
    "EzraFarewell":   dict(pads=[SLOW_STR], lead=FLUTE),
    "Montage":        dict(pads=[STRINGS], pulse=MELODIC_TOM, lead=FLUTE),
    "Cemetery":       dict(pads=[SLOW_STR], lead=PIANO),
    "FinalTheme":     dict(pads=[SLOW_STR, WARM_PAD], lead=HORN),
    # Vellmark's rooms (2026-11-01; the user: each kind of building its own music): the inns (fiddle, accordion), the
    # Grand Hotel (piano, strings), the flophouse (a lone clarinet), the cathedral (organ, choir), the hall and the court
    # (horn), the smithy and the warehouses (marimba beat, bassoon), the Guild's hall (nylon guitar, harpsichord)
    "VmInn":          dict(pads=[ACCORDION], pulse=AC_BASS, lead=VIOLIN),
    "VmHotel":        dict(pads=[SLOW_STR], pulse=HARP, lead=PIANO),
    "VmFlophouse":    dict(pads=[WARM_PAD], lead=CLARINET),
    "VmCathedral":    dict(pads=[ORGAN, CHOIR], lead=ORGAN),
    "VmHall":         dict(pads=[STRINGS], pulse=TIMPANI, lead=HORN),
    "VmWorks":        dict(pads=[SLOW_STR], pulse=MARIMBA, lead=BASSOON),
    "VmGuildHall":    dict(pads=[NYLON], pulse=AC_BASS, lead=HARPSICHORD),
}

PAD_RE = re.compile(r'case MusicKind\.(\w+):\s*return Pad\("([^"]+)",\s*new\[\]\s*\{([^}]*)\},\s*([\d.]+)f,\s*([\d.]+)f,\s*([\d.]+)f,\s*(\d)'
                    r'(?:,\s*"([^"]*)",\s*(\d))?\);', re.S)

def tracks():
    src = open(SRC, encoding="utf-8").read()
    for m in PAD_RE.finditer(src):
        kind, name, chords, spc, amp, pulse, shape, melody, lead = m.groups()
        chords = [[int(n) for n in c.strip().strip('"').split(",")] for c in re.findall(r'"([^"]+)"', chords)]
        yield dict(kind=kind, name=name, chords=chords, spc=float(spc), amp=float(amp), pulse=float(pulse),
                   melody=[(int(a), float(b)) for a, b in (p.split(":") for p in melody.split(","))] if melody else None)

# ---------------- MIDI ----------------
TPB = 480                      # ticks per beat; tempo 60 bpm, so one tick = 1/480 s and times can stay in seconds

def vlq(n):
    b = [n & 0x7F]; n >>= 7
    while n: b.insert(0, (n & 0x7F) | 0x80); n >>= 7
    return bytes(b)

def track_chunk(events):
    """events: (seconds, bytes) — sorted, delta-encoded, end-of-track added"""
    data = b""; last = 0
    for t, ev in sorted(events, key=lambda e: (e[0], e[1][0] & 0xF0 == 0x90)):   # note-offs before note-ons at the same time
        tick = int(round(t * TPB)); data += vlq(max(0, tick - last)) + ev; last = max(last, tick)
    data += vlq(0) + b"\xFF\x2F\x00"
    return b"MTrk" + struct.pack(">I", len(data)) + data

def write_midi(path, parts):
    head = b"MThd" + struct.pack(">IHHH", 6, 1, len(parts) + 1, TPB)
    tempo = [(0.0, b"\xFF\x51\x03" + (1000000).to_bytes(3, "big"))]
    with open(path, "wb") as f:
        f.write(head + track_chunk(tempo) + b"".join(track_chunk(p) for p in parts))

def part(ch, program, volume, notes, pan=64):
    ev = [(0.0, bytes([0xC0 | ch, program])), (0.0, bytes([0xB0 | ch, 7, volume])), (0.0, bytes([0xB0 | ch, 10, pan])),
          (0.0, bytes([0xB0 | ch, 91, 70])), (0.0, bytes([0xB0 | ch, 93, 20]))]          # reverb, a little chorus
    for (t, dur, key, vel) in notes:
        if 0 < key < 128:
            ev.append((t, bytes([0x90 | ch, key, vel]))); ev.append((t + dur, bytes([0x80 | ch, key, 0])))
    return ev

def arrange(tr, loops=3):
    a = ARR[tr["kind"]]; spc = tr["spc"]; total = len(tr["chords"]) * spc; beat = spc / 4
    pads = [[] for _ in a["pads"]]; pulse = []; lead = []
    for k in range(loops):
        base = k * total
        for c, chord in enumerate(tr["chords"]):
            t = base + c * spc
            for i, p in enumerate(a["pads"]):
                for n in chord: pads[i].append((t, spc * 1.02, n, 58 if i == 0 else 44))
                if i == 0: pads[i].append((t, spc * 1.02, chord[0] - 12, 50))        # the low voice the synth doubles
            if a.get("pulse") is not None and tr["pulse"] > 0:
                for b in range(4):
                    pulse.append((t + b * beat, beat * 0.85, chord[0] - 12, int(min(110, 55 + tr["pulse"] * 120)) if b == 0 else int(min(95, 40 + tr["pulse"] * 90))))
        if tr["melody"] and a.get("lead") is not None:
            t, i = 0.0, 0
            while t < total - 0.05:
                key, beats = tr["melody"][i % len(tr["melody"])]; i += 1
                ln = beats * beat
                if key > 0: lead.append((base + t, ln * 0.95, key, 84))
                t += ln
    parts = [part(i, p, 92 if i == 0 else 70, pads[i], 52 if i == 0 else 76) for i, p in enumerate(a["pads"])]
    if pulse: parts.append(part(4, a["pulse"], 84, pulse, 64))
    if lead: parts.append(part(5, a["lead"], 112, lead, 70))
    return parts, total

def render(fluid, sf, tr, tmp):
    parts, total = arrange(tr)
    mid = os.path.join(tmp, tr["name"] + ".mid"); wav = os.path.join(tmp, tr["name"] + ".wav")
    write_midi(mid, parts)
    subprocess.run([fluid, "-ni", "-q", "-g", "0.55", "-r", "44100", "-F", wav, sf, mid], check=True)
    folder = os.path.join(OUT, tr["kind"]); os.makedirs(folder, exist_ok=True)
    out = os.path.join(folder, tr["name"] + ".ogg")
    # keep the middle pass (a seamless loop), even out the loudness, Vorbis ~160 kbps
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-ss", f"{total:.4f}", "-t", f"{total:.4f}",
                    "-af", "loudnorm=I=-17:TP=-1.5:LRA=11", "-ar", "44100", "-c:a", "libvorbis", "-q:a", "5", out], check=True)
    return out, total

def main():
    fluid, sf = sys.argv[1], sys.argv[2]; only = set(sys.argv[3:])
    tmp = tempfile.mkdtemp(prefix="ashvale_music_")
    done = []
    for tr in tracks():
        if tr["kind"] not in ARR or (only and tr["kind"] not in only): continue
        out, total = render(fluid, sf, tr, tmp)
        done.append((tr["kind"], round(total, 1)))
        print(tr["kind"], f"{total:.1f}s", os.path.relpath(out, ROOT))
    missing = [k for k in ARR if k not in {d[0] for d in done}] if not only else []
    if missing: print("not found in SynthClips.cs:", missing)

if __name__ == "__main__":
    main()
