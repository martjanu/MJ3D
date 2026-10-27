# Ashvale's dark music with real instruments (2026-10-27): the caves, the deep floors, the Temple of the Sun, the
# canyon and the ghost galleon. In SynthClips.cs these five are generative (a drone, random bell tones, drips, a
# heartbeat), not Pad(...) tunes, so Tools/render_music.py can't read them. Here each is written out again as music in
# the same spirit — same keys and scales, same lengths of loop — from a fixed seed, so a re-run gives the same notes:
#   Cave       D, dark minor: low strings drone, sparse celesta and harp bells with echoes, a far horn
#   CaveDeep   A, the semitone-rub scale: contrabass drone with a cello rubbing a semitone above, a timpani heartbeat,
#              low tubular bells
#   Temple     D hijaz: a choir drone, tubular bells, a shakuhachi (ney) wandering the scale, harp
#   Canyon     A aeolian: low strings, distant taiko, a pan flute over the wind
#   GhostShip  D: drone with a sour rub, tremolo-string chords (the synth's eight), the out-of-tune music box tune and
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
        self.length = length; self.ch = {}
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
    p.channel(0, CONTRABASS, 80, 56); p.channel(1, CONTRABASS, 80, 72)
    p.channel(2, CELLO, 40, 80); p.channel(8, CELLO, 40, 48)
    p.channel(3, TREMOLO, 60, 50, 100); p.channel(10, TREMOLO, 60, 78, 100)
    p.channel(4, MUSICBOX, 96, 76, 110); p.channel(5, MUSICBOX, 96, 76, 110)
    p.channel(6, OOHS, 70, 30, 127, bend_range=12); p.channel(7, OOHS, 70, 100, 127, bend_range=12)
    p.drone(0, 1, [26, 38], 66, 16.0)
    p.drone(2, 8, [39], 36, 16.0)                                              # the minor second rubbing above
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

PIECES = [cave, cave_deep, temple, canyon, ghost]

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
        gain = min(-19.0 - lufs, -1.5 - peak)
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error"] + src + ["-af", f"volume={gain:.2f}dB",
                        "-c:a", "libvorbis", "-q:a", "5", out], check=True)
        print(kind, f"{p.length:.1f}s", f"{gain:+.1f} dB", out)

if __name__ == "__main__":
    main()
