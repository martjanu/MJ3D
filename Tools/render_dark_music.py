# Ashvale's dark music with real instruments (2026-10-27): the caves, the deep floors, the Temple of the Sun, the
# canyon and the ghost galleon. In SynthClips.cs these five are generative (a drone, random bell tones, drips, a
# heartbeat), not Pad(...) tunes, so Tools/render_music.py can't read them. Here each is written out again as music in
# the same spirit — same keys and scales, same lengths of loop — from a fixed seed, so a re-run gives the same notes:
#   Cave       D, dark minor: low strings drone, sparse celesta and harp bells with echoes, a far horn
#   CaveDeep   A, the semitone-rub scale: contrabass drone with a cello rubbing a semitone above, a timpani heartbeat,
#              low tubular bells
#   Temple     D hijaz: a choir drone, tubular bells, a shakuhachi (ney) wandering the scale, harp
#   Canyon     A aeolian: low strings, distant taiko, a pan flute over the wind
#   GhostShip  D: a soft string drone (no rub since 2026-10-31), tremolo-string chords (the synth's eight), the out-of-tune music box tune and
#              two far-off wailing voices
# Rendered like render_music.py (FluidSynth + FluidR3Mono, three passes, keep the middle one) to
#   MJ3D/Assets/_Game/Resources/Audio/Music/<MusicKind>/<clip name>.ogg
#
#   python Tools/render_dark_music.py <fluidsynth.exe> <soundfont.sf3> [only Kind ...]
# Set ASHVALE_MUSIC_OUT to render somewhere else first (to listen before the game picks them up).
import array, json, os, random, subprocess, sys, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from render_music import track_chunk, OUT, ROOT
import struct

CELESTA, MUSICBOX, TUBULAR, HARP, TIMPANI, TAIKO = 8, 10, 14, 46, 47, 116
CELLO, CONTRABASS, TREMOLO, SLOW_STR, CHOIR, OOHS = 42, 43, 44, 49, 52, 53
HORN, SHAKUHACHI, PANFLUTE, WARM_PAD = 60, 77, 75, 89

class Piece:
    """One pass of a loop: notes per channel, plus raw events (pitch bends)."""
    def __init__(self, length):
        self.length = length; self.ch = {}; self.lufs = -19.0; self.gain_of = None
    def channel(self, ch, program, volume, pan=64, reverb=80, bend_range=2):
        self.ch[ch] = dict(program=program, volume=volume, pan=pan, reverb=reverb, bend_range=bend_range, notes=[], raw=[])
    def note(self, ch, t, dur, key, vel):
        self.ch[ch]["notes"].append((t, dur, key, max(1, min(127, int(vel)))))
    def bend(self, ch, t, semis):
        v = max(0, min(16383, int(round(8192 + semis / self.ch[ch]["bend_range"] * 8192))))
        self.ch[ch]["raw"].append((t, bytes([0xE0 | ch, v & 0x7F, v >> 7])))
    def drone(self, ch_a, ch_b, keys, vel, seg):
        """a held drone that never re-attacks audibly: segments alternate between two channels and overlap"""
        n = int(round(self.length / seg))
        for i in range(n):
            for k in keys: self.note(ch_a if i % 2 == 0 else ch_b, i * seg, seg + seg * 0.5, k, vel)

    def tracks(self, loops=3):
        out = []
        for ch, c in sorted(self.ch.items()):
            ev = [(0.0, bytes([0xC0 | ch, c["program"]])), (0.0, bytes([0xB0 | ch, 7, c["volume"]])),
                  (0.0, bytes([0xB0 | ch, 10, c["pan"]])), (0.0, bytes([0xB0 | ch, 91, c["reverb"]])),
                  (0.0, bytes([0xB0 | ch, 93, 0])),            # no chorus: its sweep would not line up at the loop point
                  (0.0, bytes([0xB0 | ch, 101, 0])), (0.0, bytes([0xB0 | ch, 100, 0])),
                  (0.0, bytes([0xB0 | ch, 6, c["bend_range"]])), (0.0, bytes([0xB0 | ch, 38, 0]))]
            for k in range(loops):
                base = k * self.length
                for (t, dur, key, vel) in c["notes"]:
                    ev.append((base + t, bytes([0x90 | ch, key, vel]))); ev.append((base + t + dur, bytes([0x80 | ch, key, 0])))
                for (t, raw) in c["raw"]: ev.append((base + t, raw))
            out.append(ev)
        return out

def bells(p, rng, chs, root, scale, start, end, gap, jitter, vel=(62, 80), high=0.3, echoes=2, echo_gap=0.55):
    t = start; i = 0
    while t < end:
        key = root + 12 + rng.choice(scale) + (12 if rng.random() < high else 0)
        v = rng.randint(*vel); ch = chs[i % len(chs)]; i += 1
        for e in range(echoes + 1):
            p.note(ch, t + e * echo_gap, 3.0, key, v * (0.45 ** e))
        t += gap + rng.random() * jitter

def phrase(p, rng, ch, root, scale, t, notes, beat, vel=78):
    """a short stepwise line through the scale: the way the synth's bells would sing if they were one voice"""
    degs = sorted(set(s + o for s in scale for o in (0, 12)))
    i = rng.randrange(2, len(degs) - 3)
    for n in range(notes):
        ln = beat * rng.choice((1, 1, 1.5, 2)) if n < notes - 1 else beat * 3
        p.note(ch, t, ln * 0.97, root + 12 + degs[i], vel - (8 if n % 2 else 0))
        t += ln
        i = max(0, min(len(degs) - 1, i + rng.choice((-1, -1, 1, 1, -2, 2))))
    return t

def cave():
    rng = random.Random(3101); L = 48.0; root = 50; scale = [0, 1, 3, 5, 7, 8, 10]
    p = Piece(L)
    p.channel(0, CONTRABASS, 78, 50); p.channel(1, CONTRABASS, 78, 78)
    p.channel(2, WARM_PAD, 58, 56); p.channel(6, WARM_PAD, 58, 72)
    p.channel(3, CELESTA, 82, 40, 100); p.channel(4, HARP, 86, 90, 100)
    p.channel(5, HORN, 52, 70, 110)
    p.drone(0, 1, [root - 24, root - 12], 62, 12.0)
    p.drone(2, 6, [root - 12 + 7, root], 38, 12.0)
    bells(p, rng, [3, 4], root, scale, 1.5, L - 2.5, 2.8, 2.6)
    for t in (10.0, 34.0):
        p.note(5, t, 5.0, root - 5, 46); p.note(5, t + 5.2, 6.0, root - 4, 40)   # a far horn: A, then a dark Bb
    return "Cave", "music_cave2", p

def cave_deep():
    rng = random.Random(3102); beat = 1.7; L = beat * 28; root = 45; scale = [0, 1, 3, 6, 7, 8, 11]
    p = Piece(L)
    p.channel(0, CONTRABASS, 84, 56); p.channel(1, CONTRABASS, 84, 72)
    p.channel(2, CELLO, 46, 80); p.channel(6, CELLO, 46, 48)
    p.channel(3, TIMPANI, 92, 60, 60)
    p.channel(4, TUBULAR, 70, 44, 110); p.channel(5, CELESTA, 70, 88, 110)
    p.drone(0, 1, [root - 24, root - 12], 66, L / 4)
    p.drone(2, 6, [root - 12 + 1], 40, L / 4)                                # the semitone rub above the drone
    t = 0.5
    while t < L - 0.1:                                                       # the heartbeat
        p.note(3, t, 0.4, root - 12, 74); p.note(3, t + 0.28, 0.4, root - 12, 50)
        t += beat
    bells(p, rng, [4, 5, 5], root - 12, scale, 2.0, L - 3.0, 3.6, 2.6, vel=(52, 70), high=0.4)
    return "CaveDeep", "music_cave_deep2", p

def temple():
    rng = random.Random(3103); L = 48.0; root = 50; scale = [0, 1, 4, 5, 7, 8, 10]
    p = Piece(L)
    p.channel(0, CHOIR, 66, 52); p.channel(1, CHOIR, 66, 76)
    p.channel(2, CONTRABASS, 60, 56); p.channel(6, CONTRABASS, 60, 72)
    p.channel(3, TUBULAR, 64, 42, 110); p.channel(4, HARP, 76, 88, 100)
    p.channel(5, SHAKUHACHI, 92, 66, 95)
    p.drone(0, 1, [root - 12, root - 5], 52, 12.0)
    p.drone(2, 6, [root - 24], 54, 12.0)
    for t in (0.5, 12.5, 24.5, 36.5): p.note(3, t, 6.0, root + 12, 66)       # the temple bell on every return of the drone
    bells(p, rng, [4], root, scale, 3.0, L - 3.0, 3.4, 2.2, vel=(48, 64), high=0.15, echoes=1)
    t = 4.0
    while t < L - 8.0:
        t = phrase(p, rng, 5, root, scale, t, rng.randint(4, 7), 0.75, 74) + 3.5 + rng.random() * 3.0
    return "Temple", "music_temple", p

def canyon():
    rng = random.Random(3104); L = 48.0; root = 45; scale = [0, 2, 3, 5, 7, 8, 10]
    p = Piece(L)
    p.channel(0, SLOW_STR, 66, 50); p.channel(1, SLOW_STR, 66, 78)
    p.channel(2, CONTRABASS, 70, 64)
    p.channel(3, TAIKO, 70, 60, 120)
    p.channel(4, HARP, 72, 84, 100)
    p.channel(5, PANFLUTE, 90, 56, 105)
    chords = [[33, 45, 52, 57], [29, 41, 48, 53], [31, 43, 50, 55], [28, 40, 47, 52]]   # Am, F, G, Em: wide and empty
    for i, c in enumerate(chords):
        p.note(0 if i % 2 == 0 else 1, i * 12.0, 18.0, c[1], 48)
        p.note(0 if i % 2 == 0 else 1, i * 12.0, 18.0, c[2], 42)
        p.note(2, i * 12.0, 12.0, c[0], 60)
    t = 0.0
    while t < L - 0.1:                                                       # the distant drums, slow and uneven
        p.note(3, t, 0.6, 38, 70); p.note(3, t + 0.45, 0.5, 38, 44)
        t += 3.0
    bells(p, rng, [4], root, scale, 2.0, L - 4.0, 4.6, 2.0, vel=(44, 58), high=0.2, echoes=1)
    t = 5.0
    while t < L - 9.0:
        t = phrase(p, rng, 5, root, scale, t, rng.randint(3, 6), 1.0, 72) + 4.0 + rng.random() * 3.0
    return "Canyon", "music_canyon", p

def ghost():
    L = 64.0
    p = Piece(L)
    # (2026-10-31, the user: "a very annoying buzzing") the drone was a contrabass on D1 (37 Hz, mostly rasp) with a
    # cello a semitone above D2 beating against it; now slow strings on D2 and D3 under a warm pad, no rub
    p.channel(0, SLOW_STR, 70, 56); p.channel(1, SLOW_STR, 70, 72)
    p.channel(2, WARM_PAD, 46, 80); p.channel(8, WARM_PAD, 46, 48)
    p.channel(3, TREMOLO, 60, 50, 100); p.channel(10, TREMOLO, 60, 78, 100)
    p.channel(4, MUSICBOX, 96, 76, 110); p.channel(5, MUSICBOX, 96, 76, 110)
    p.channel(6, OOHS, 70, 30, 127, bend_range=12); p.channel(7, OOHS, 70, 100, 127, bend_range=12)
    p.drone(0, 1, [38, 50], 52, 16.0)
    p.drone(2, 8, [50, 57], 40, 16.0)                                          # an open fifth above, soft
    chords = ["50,53,57,63", "49,52,55,58", "46,50,53,57", "45,52,57,58", "50,53,56,60", "48,51,54,57", "46,49,53,58", "45,51,57,61"]
    for c, ch in enumerate(chords):
        for k in ch.split(","): p.note(3 if c % 2 == 0 else 10, c * 8.0, 8.6, int(k), 42)   # alternate, so shared notes overlap
    p.bend(5, 0.0, -0.3)                                                       # channel 5: the keys gone flat in the old box
    tune = "74:2,77:1,76:1,74:2,0:3,73:2,74:1,70:4,0:6,69:2,70:1,73:1,74:3,0:5,81:1,80:1,77:2,76:1,74:3,0:8,70:1,69:1,66:2,0:2,67:3,0:9"
    notes = [(int(a), float(b)) for a, b in (n.split(":") for n in tune.split(","))]
    beat, t, idx = 0.62, 2.0, 0
    while t < L - 2.0:
        key, ln = notes[idx % len(notes)]; idx += 1
        if key > 0:
            ch = 5 if idx % 5 == 3 else 4
            p.note(ch, t, 2.4, key, 78); p.note(ch, t + 0.48, 1.8, key, 30)
        t += ln * beat
    for w, ch in ((13.0, 6), (41.0, 7)):                                      # far-off wails, sliding down and away
        p.bend(ch, w - 0.1, 0.0)
        p.note(ch, w, 5.4, 81, 56)
        for s in range(1, 21): p.bend(ch, w + 1.0 + s * 0.2, -5.0 * s / 20)
        p.bend(ch, w + 6.0, 0.0)
    return "GhostShip", "music_ghost_ship", p

# ---------------- Chapter VI, the Pit (2026-10-28): slow and low and dripping; near silence at the Bottom; the escape

BASSOON, CLARINET_LOW, TRUMPET, BRASS, STRINGS, PIZZ = 70, 71, 56, 61, 48, 45

def pit():
    """The shaft: a prison cellar. C minor strings very low and slow, a bassoon walking down, water dripping off the
    walls (high harp and celesta, each with its echo), an iron toll far above now and then."""
    rng = random.Random(3106); L = 64.0; root = 48
    p = Piece(L)
    p.channel(0, CONTRABASS, 80, 56); p.channel(1, CONTRABASS, 80, 72)
    p.channel(2, SLOW_STR, 58, 44, 110); p.channel(6, SLOW_STR, 58, 84, 110)
    p.channel(3, BASSOON, 86, 60, 100)
    p.channel(4, HARP, 66, 36, 120); p.channel(5, CELESTA, 60, 92, 120)
    p.channel(7, TUBULAR, 46, 70, 127)
    p.drone(0, 1, [24, 36], 64, 16.0)
    chords = [[48, 51, 55], [44, 48, 51], [41, 44, 48], [43, 47, 50], [48, 51, 55], [46, 51, 55], [44, 48, 51], [43, 46, 50]]   # Cm Ab Fm G Cm Eb/Bb Ab Gm
    for i, c in enumerate(chords):
        for k in c: p.note(2 if i % 2 == 0 else 6, i * 8.0, 9.0, k - 12, 40)
    # the bassoon: a phrase walking down every 16 s, with long silences between
    phrases = [[(55, 2), (56, 1), (55, 1), (53, 2), (51, 4)], [(51, 2), (50, 1), (48, 1), (47, 2), (48, 4)],
               [(55, 1.5), (58, 0.5), (56, 2), (55, 2), (53, 4)], [(51, 2), (53, 1), (51, 1), (50, 2), (48, 5)]]
    for k, ph in enumerate(phrases):
        t = 2.0 + k * 16.0
        for key, beats in ph:
            p.note(3, t, beats * 0.9 * 0.97, key - 12, 70); t += beats * 0.9
    # drips: high single notes off the walls, each with an echo
    bells(p, rng, [4, 5], root + 12, [0, 2, 3, 7, 8], 0.8, L - 1.5, 1.4, 2.6, vel=(30, 46), high=0.35, echoes=2, echo_gap=0.42)
    for t in (12.0, 44.0): p.note(7, t, 6.0, 36, 52)   # iron, far up the shaft
    return "Pit", "music_pit", p

def pit_bottom():
    """The Bottom: almost nothing. A low hum (voices and a bass under them), a single note now and then in the dark."""
    rng = random.Random(3107); L = 64.0
    p = Piece(L); p.lufs = -25.0
    p.channel(0, OOHS, 60, 50, 127); p.channel(1, OOHS, 60, 78, 127)
    p.channel(2, CONTRABASS, 60, 64, 100); p.channel(6, CONTRABASS, 60, 64, 100)
    p.channel(3, CELESTA, 56, 40, 127); p.channel(4, HARP, 52, 88, 127)
    p.drone(0, 1, [48, 55], 34, 16.0)
    p.drone(2, 6, [24], 44, 16.0)
    bells(p, rng, [3, 4], 60, [0, 3, 7, 10], 4.0, L - 6.0, 9.0, 6.0, vel=(26, 38), high=0.2, echoes=2, echo_gap=0.7)
    return "PitBottom", "music_pit_bottom", p

def pit_escape():
    """The escape: up the shaft with Nyx. C minor at 132, pizzicato and low strings driving eighths, timpani and
    taiko, brass on the changes, horns and strings on a hard rising line."""
    beat = 60.0 / 132.0; bars = 16; L = bars * 4 * beat
    p = Piece(L); p.lufs = -16.5
    p.channel(0, STRINGS, 92, 50, 70); p.channel(1, PIZZ, 84, 80, 70)
    p.channel(2, TIMPANI, 100, 64, 60); p.channel(3, TAIKO, 92, 52, 70)
    p.channel(4, BRASS, 82, 70, 80); p.channel(5, HORN, 96, 58, 80); p.channel(6, STRINGS, 84, 76, 80)
    p.channel(9, 0, 92, 64, 50)                                          # the drum kit: low toms
    prog = [(36, [48, 51, 55]), (32, [44, 48, 51]), (34, [46, 50, 53]), (31, [43, 47, 50])]   # Cm Ab Bb G, two bars each
    ost = [0, 0, 12, 0, 7, 0, 10, 0]                                      # the eighth-note figure, from the root
    for bar in range(bars):
        rootk, chord = prog[(bar // 2) % 4]
        t0 = bar * 4 * beat
        for e in range(8):
            t = t0 + e * beat / 2
            p.note(0, t, beat * 0.42, rootk + ost[e], 88 if e % 2 == 0 else 70)
            p.note(1, t, beat * 0.3, rootk + 12 + ost[e], 64)
        p.note(2, t0, beat * 0.9, rootk, 104); p.note(2, t0 + 2 * beat, beat * 0.9, rootk + 7 - 12 if rootk + 7 - 12 > 28 else rootk, 92)
        for b in (1, 3): p.note(3, t0 + b * beat, beat * 0.5, 50, 80)
        for b in range(4): p.note(9, t0 + b * beat + beat / 2, beat * 0.3, 41 if b % 2 == 0 else 43, 62)
        if bar % 4 == 3:                                                  # a tom fill into every fourth bar
            for k in range(4): p.note(9, t0 + 3 * beat + k * beat / 4, beat * 0.2, 45 - k * 2, 80 + k * 6)
        if bar % 2 == 0:                                                  # brass on every change
            for k in chord: p.note(4, t0, beat * 1.6, k, 86)
    # the line: horns, strings an octave up from the ninth bar
    line = [(60, 2), (63, 1), (67, 1), (68, 2), (67, 2), (65, 1), (63, 1), (62, 2), (60, 4),
            (67, 1), (68, 1), (70, 2), (72, 2), (70, 1), (68, 1), (67, 2), (65, 2), (67, 4), (0, 4)]
    t = 0.0
    for key, beats in line:
        if key > 0:
            p.note(5, t, beats * beat * 0.95, key, 92)
            if t >= 8 * 4 * beat - 0.01: p.note(6, t, beats * beat * 0.95, key + 12, 78)
        t += beats * beat
    return "PitEscape", "music_pit_escape", p

# ---------------- Chapter VII, the Wildwood (2026-10-29): one piece in three layers that rise with the search stars

FLUTE, OBOE, ENGLISH_HORN = 73, 68, 69

def forest(level):
    """The dark forest, E minor at 76 bpm, 16 bars. Every level plays the same base note for note (low strings, a
    drone, a harp in the branches, an alto flute's line, a far horn), so the game can cross-fade between the three at
    the same moment of the loop and it sounds like players coming in:
      0 Wildwood        the base alone (0–1 stars; the title)
      1 WildwoodTense   + a cello pulse in eighths, a high string tremolo, a soft low drum on the beat (2–3 stars)
      2 WildwoodHunt    + taiko and timpani, toms with a fill every four bars, brass on the changes (4–5 stars)"""
    rng = random.Random(3201)
    beat = 60.0 / 76.0; bars = 16; L = bars * 4 * beat; root = 52
    p = Piece(L); p.lufs = -19.0
    p.channel(0, CONTRABASS, 76, 56); p.channel(1, CONTRABASS, 76, 72)
    p.channel(2, SLOW_STR, 62, 44, 100); p.channel(6, SLOW_STR, 62, 84, 100)
    p.channel(4, HARP, 70, 92, 110)
    p.channel(5, FLUTE, 84, 58, 105)
    p.channel(7, HORN, 50, 30, 127)
    p.drone(0, 1, [28, 40], 60, 8 * beat)
    prog = [(40, [52, 55, 59]), (36, [52, 55, 60]), (45, [52, 57, 60]), (47, [51, 54, 59]),
            (40, [52, 55, 59]), (38, [50, 55, 59]), (36, [52, 55, 60]), (47, [51, 54, 59])]   # Em C Am B Em G/D C B
    for i, (bass, chord) in enumerate(prog):
        for k in chord: p.note(2 if i % 2 == 0 else 6, i * 8 * beat, 8.6 * beat, k - 12, 44)
    # the harp: single notes up in the branches, now and then with an echo
    bells(p, rng, [4], root, [0, 2, 3, 7, 10], 1.0, L - 2.0, 2.2, 2.4, vel=(36, 52), high=0.3, echoes=1, echo_gap=0.5)
    # the alto flute's line, twice: low, close, a little uneasy
    line = [(64, 2), (67, 1), (66, 1), (64, 2), (62, 2), (59, 4), (0, 4),
            (60, 2), (59, 1), (57, 1), (59, 3), (55, 1), (54, 4), (0, 4)]
    for start in (2 * 4 * beat, 10 * 4 * beat):
        t = start
        for key, b in line:
            if key > 0: p.note(5, t, b * beat * 0.95, key, 66)
            t += b * beat
    for bar in (7, 15): p.note(7, bar * 4 * beat, 3.2 * beat, 47, 40)   # a horn far off, through the trees
    if level >= 1:
        p.lufs = -18.0
        p.channel(3, CELLO, 82, 64, 70)
        p.channel(8, TREMOLO, 44, 76, 110)
        p.channel(9, 0, 70, 64, 50)                                      # the kit: low toms only
        ost = [0, 0, 7, 0, 8, 0, 7, 3]
        for bar in range(bars):
            bass, chord = prog[bar // 2]
            t0 = bar * 4 * beat
            for e in range(8): p.note(3, t0 + e * beat / 2, beat * 0.4, bass + ost[e], (76 if e % 2 == 0 else 58) + 8 * (level - 1))
            for b in (0, 2): p.note(9, t0 + b * beat, beat * 0.4, 41, 54 + 14 * (level - 1))
            if bar % 2 == 0: p.note(8, t0, 8.4 * beat, 76, 34)
    if level >= 2:
        p.lufs = -16.5
        p.channel(10, TAIKO, 88, 52, 70); p.channel(11, TIMPANI, 92, 68, 60); p.channel(12, BRASS, 74, 70, 80)
        for bar in range(bars):
            bass, chord = prog[bar // 2]
            t0 = bar * 4 * beat
            for b, v in ((0, 96), (1.5, 70), (2, 88), (3.5, 64)): p.note(10, t0 + b * beat, beat * 0.4, 50, v)
            p.note(11, t0, beat * 0.9, bass if bass >= 36 else bass + 12, 92)
            for b in (1, 3): p.note(9, t0 + b * beat + beat / 2, beat * 0.25, 43, 60)
            if bar % 4 == 3:
                for k in range(4): p.note(9, t0 + 3 * beat + k * beat / 4, beat * 0.2, 47 - k * 2, 78 + k * 6)
            if bar % 2 == 0:
                for k in chord: p.note(12, t0, beat * 1.4, k, 80)
    if level > 0: p.gain_of = "Wildwood"   # the calm piece's gain: the base must not jump when a layer comes in
    return ["Wildwood", "WildwoodTense", "WildwoodHunt"][level], ["music_wildwood", "music_wildwood_tense", "music_wildwood_hunt"][level], p

def forest_calm(): return forest(0)
def forest_tense(): return forest(1)
def forest_hunt(): return forest(2)

def mountains(night):
    """Chapter VIII, the Greyspine (the user: calm, quiet nature music; a small man in a big wild land, alone and at
    peace). D lydian at 56 bpm, 16 bars of wide open chords: slow strings and a warm pad, a harp that rings now and
    then like ice, and a lone flute far away. By night the flute rests and a soft choir holds the chords."""
    rng = random.Random(4801 if not night else 4802)
    beat = 60.0 / 56.0; bars = 16; L = bars * 4 * beat; root = 62
    p = Piece(L); p.lufs = -20.5 if not night else -22.0
    p.channel(0, CONTRABASS, 64, 60); p.channel(1, CONTRABASS, 64, 68)
    p.channel(2, SLOW_STR, 58, 40, 115); p.channel(6, SLOW_STR, 58, 88, 115)
    p.channel(3, WARM_PAD, 46, 64, 120)
    p.channel(4, HARP, 62, 96, 120)
    p.drone(0, 1, [26, 38], 48, 8 * beat)
    prog = [(38, [50, 57, 62, 66]), (40, [52, 59, 64, 68]), (43, [55, 62, 66, 69]), (45, [50, 57, 64, 69]),
            (38, [50, 57, 62, 66]), (47, [54, 59, 62, 66]), (43, [55, 62, 67, 71]), (45, [52, 57, 61, 64])]   # D E/D Gmaj7 A sus D Bm Gadd9 A
    for i, (bass, chord) in enumerate(prog):
        for k in chord: p.note(2 if i % 2 == 0 else 6, i * 8 * beat, 8.8 * beat, k - 12, 40)
        for k in chord[1:]: p.note(3, i * 8 * beat + 0.2, 8.6 * beat, k, 30)
    bells(p, rng, [4], root + 12, [0, 2, 4, 6, 7, 9, 11], 2.0, L - 3.0, 3.2, 3.0, vel=(30, 46), high=0.4, echoes=2, echo_gap=0.7)
    if not night:
        p.channel(5, FLUTE, 72, 54, 125)
        line = [(74, 3), (76, 1), (78, 2), (81, 2), (79, 4), (0, 4), (78, 2), (76, 2), (74, 3), (73, 1), (74, 6), (0, 6)]
        for start in (4 * 4 * beat, 12 * 4 * beat):
            t = start
            for key, b in line:
                if key > 0: p.note(5, t, b * beat * 0.95, key, 52)
                t += b * beat
    else:
        p.channel(7, OOHS, 40, 64, 125)
        for i, (bass, chord) in enumerate(prog):
            for k in chord[1:3]: p.note(7, i * 8 * beat + 0.4, 8.2 * beat, k, 30)
    return ("GreyspineNight", "music_greyspine_night", p) if night else ("Greyspine", "music_greyspine", p)

def mountains_day(): return mountains(False)
def mountains_night(): return mountains(True)

PIECES = [cave, cave_deep, temple, canyon, ghost, pit, pit_bottom, pit_escape, forest_calm, forest_tense, forest_hunt, mountains_day, mountains_night]

def write_midi(path, tracks):
    head = b"MThd" + struct.pack(">IHHH", 6, 1, len(tracks) + 1, 480)
    tempo = [(0.0, b"\xFF\x51\x03" + (1000000).to_bytes(3, "big"))]
    with open(path, "wb") as f: f.write(head + track_chunk(tempo) + b"".join(track_chunk(t) for t in tracks))

RATE = 44100

def loop_cut(wav, raw, length, fade=0.08):
    """the middle pass, its last 80 ms blended into the audio just before it, so the wrap from end to start is the
    same as the render's own run into that start (FluidSynth's reverb and sample phases don't repeat exactly)"""
    pcm = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", wav, "-ac", "2", "-ar", str(RATE), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    a = array.array("f"); a.frombytes(pcm)
    n = int(round(length * RATE)); dn = int(fade * RATE)
    loop = a[2 * n:4 * n]; pre = a[2 * (n - dn):2 * n]
    for i in range(dn):
        k = (i + 1) / dn; j = 2 * (n - dn + i)
        loop[j] = loop[j] * (1 - k) + pre[2 * i] * k
        loop[j + 1] = loop[j + 1] * (1 - k) + pre[2 * i + 1] * k
    with open(raw, "wb") as f: loop.tofile(f)

def main():
    fluid, sf = sys.argv[1], sys.argv[2]; only = set(sys.argv[3:])
    tmp = tempfile.mkdtemp(prefix="ashvale_dark_")
    gains = {}
    for make in PIECES:
        kind, name, p = make()
        if only and kind not in only: continue
        mid = os.path.join(tmp, name + ".mid"); wav = os.path.join(tmp, name + ".wav")
        write_midi(mid, p.tracks())
        subprocess.run([fluid, "-ni", "-q", "-g", "0.55", "-r", "44100", "-F", wav, sf, mid], check=True)
        folder = os.path.join(os.environ.get("ASHVALE_MUSIC_OUT", OUT), kind); os.makedirs(folder, exist_ok=True)
        out = os.path.join(folder, name + ".ogg")
        raw = os.path.join(tmp, name + ".f32")
        loop_cut(wav, raw, p.length)
        # sparse, quiet pieces: a little under the melodic tracks' −17 LUFS so the dungeon stays hushed. One fixed gain
        # for the whole piece (loudnorm's own gain moves over time, and the loop's two ends would no longer meet)
        src = ["-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", raw]
        stats = subprocess.run(["ffmpeg", "-hide_banner"] + src + ["-af", "loudnorm=print_format=json", "-f", "null", "-"],
                               capture_output=True, text=True).stderr
        lufs = float(json.loads(stats[stats.rindex("{"):stats.rindex("}") + 1])["input_i"])
        peak = float(json.loads(stats[stats.rindex("{"):stats.rindex("}") + 1])["input_tp"])
        gain = min(gains[p.gain_of] if p.gain_of in gains else p.lufs - lufs, -1.5 - peak)
        gains[kind] = gain
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error"] + src + ["-af", f"volume={gain:.2f}dB",
                        "-c:a", "libvorbis", "-q:a", "5", out], check=True)
        print(kind, f"{p.length:.1f}s", f"{gain:+.1f} dB", out)

if __name__ == "__main__":
    main()
