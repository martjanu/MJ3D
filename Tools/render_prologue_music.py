# The world prologue's music (2026-11-02; Docs/Ashvale/ashvale-prologue-plan.md "Music and sound"). Not a loop like the
# Pad(...) tracks: one ~87 s piece laid out on the prologue's shots, so Cinematics/PrologueScene plays it once from its
# first frame. Same MIDI writer, instruments and FluidSynth + FluidR3Mono render as Tools/render_music.py.
#   0    - 3     the cold open: no music (the scene's own sounds)
#   3    - 25    the world: the title's chords, warm and wide (slow strings, a warm pad, a harp rolling, the flute
#                singing the theme the credits use)
#   25   - 43    the councillors and the empty throne: the same tune an octave down on a lone oboe over thin strings
#   43   - 61    the experiments: a low drone in E, celesta pings like crystal, and a hint of Morwen's theme on the cello
#   61   - 73    the coup: low strings and the drone, drums closing in, her theme higher on the violin
#   73   - 79.5  the new ruler: the drone alone, then cut off at the violet gleam
#   79.5 - 81    silence
#   81   - 87    one low, heavy chord under ASHVALE
#   python Tools/render_prologue_music.py <fluidsynth.exe> <FluidR3Mono_GM.sf3> [out.ogg]
# Default out: MJ3D/Assets/_Game/Resources/Audio/Music/Prologue/music_prologue.ogg
import os, random, subprocess, sys, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from render_music import write_midi, part, ROOT, OUT, SLOW_STR, WARM_PAD, HARP, FLUTE, OBOE, CELLO, VIOLIN, STRINGS, BRASS, TIMPANI, TAIKO

CELESTA, CONTRABASS = 8, 43
GLEAM, CHORD, END = 79.5, 81.0, 87.0
T = dict(world=3.0, council=25.0, experiments=43.0, coup=61.0, ruler=73.0)

def seq(start, beat, melody):
    """'key:beats,...' from start, a beat this many seconds long -> [(t, dur, key)]"""
    out, t = [], start
    for tok in melody.split(","):
        k, b = tok.split(":"); k, b = int(k), float(b)
        if k > 0: out.append((t, b * beat * 0.96, k))
        t += b * beat
    return out

def body():
    pads, warm, harp, lead, oboe, cello, violin, low, cel, drums = ([] for _ in range(10))
    # the world: Am F G Em, 5.5 s a chord
    title = [(57, 60, 64), (53, 57, 60), (55, 59, 62), (52, 55, 59)]
    for c, ch in enumerate(title):
        t = T["world"] + c * 5.5
        for n in ch: pads.append((t, 5.6, n, 58)); warm.append((t, 5.6, n, 40))
        pads.append((t, 5.6, ch[0] - 12, 50))
        for k in range(11):                                                                  # the harp rolling up and down
            n = (ch + (ch[0] + 12,))[[0, 1, 2, 3, 2, 1][k % 6]]
            harp.append((t + k * 0.5, 0.9, n + 12, 46 if k % 6 else 56))
    for t, d, k in seq(T["world"], 1.375, "76:2,72:1,74:1,77:2,72:2,74:2,71:1,74:1,76:4"): lead.append((t, d, k, 82))
    # the councillors: the same chords, 4.5 s each, thin; the tune an octave down on the oboe
    for c, ch in enumerate(title):
        t = T["council"] + c * 4.5
        for n in ch[:2]: pads.append((t, 4.6, n - 12, 44))
    for t, d, k in seq(T["council"] + 0.5, 1.1, "64:2,60:1,62:1,65:2,60:2,62:2,59:1,62:1,64:4"): oboe.append((t, d, k, 72))
    # the experiments: a drone, crystal pings, her theme on the cello
    for t in (T["experiments"], T["experiments"] + 9):
        warm.append((t, 9.2, 40, 60)); warm.append((t, 9.2, 47, 48)); low.append((t, 9.2, 28, 70))
    for t, d, k in seq(T["experiments"] + 3.0, 1.125, "64:3,63:1,64:2,67:2,64:4"): cello.append((t, d, k, 84))
    rnd = random.Random(11)
    t = T["experiments"] + 1.0
    while t < T["coup"] + 6:
        cel.append((t, 1.2, rnd.choice((76, 79, 83, 88, 91)), 52 + rnd.randint(0, 18))); t += 1.2 + rnd.random() * 1.6
    # the coup: low strings Em C B, the drums closing in, her theme on the violin
    for c, ch in enumerate(((40, 47, 52, 55), (36, 43, 48, 52), (35, 42, 47, 51))):
        t = T["coup"] + c * 4.0
        for n in ch: low.append((t, 4.1, n, 76)); pads.append((t, 4.1, n + 12, 60))
    hits = [0, 2, 4, 5.5, 7, 8, 9, 9.75, 10.5, 11, 11.5, 11.85]
    for h in hits: drums.append((T["coup"] + h, 0.6, 41, int(70 + h * 4)))
    for t, d, k in seq(T["coup"] + 5.0, 0.75, "76:2,75:1,76:1,79:2,76:4"): violin.append((t, d, k, 96))
    # the ruler: the drone alone up to the gleam
    warm.append((T["ruler"], GLEAM - T["ruler"], 40, 56)); low.append((T["ruler"], GLEAM - T["ruler"], 28, 64)); cello.append((T["ruler"], GLEAM - T["ruler"], 47, 60))
    return [part(0, SLOW_STR, 92, pads, 52), part(1, WARM_PAD, 70, warm, 76), part(2, HARP, 80, harp, 40), part(3, FLUTE, 108, lead, 70),
            part(4, OBOE, 104, oboe, 64), part(5, CELLO, 108, cello, 58), part(6, VIOLIN, 104, violin, 70), part(7, CONTRABASS, 96, low, 64),
            part(8, CELESTA, 84, cel, 84), part(10, TIMPANI, 110, drums, 64)]   # (MIDI channel 10 is the drum kit, so 9 stays free)

def chord():
    notes = [(0.0, 5.6, n, 100) for n in (33, 45, 52, 57, 60)]
    return [part(0, BRASS, 110, notes, 64), part(1, STRINGS, 104, [(0.0, 5.6, n, 92) for n in (33, 45, 52, 57)], 64),
            part(2, TIMPANI, 120, [(0.0, 1.6, 33, 120)], 64)]

def render(fluid, sf, parts, wav, tmp, name):
    mid = os.path.join(tmp, name + ".mid"); write_midi(mid, parts)
    subprocess.run([fluid, "-ni", "-q", "-g", "0.55", "-r", "44100", "-F", wav, sf, mid], check=True)

def main():
    fluid, sf = sys.argv[1], sys.argv[2]
    out = sys.argv[3] if len(sys.argv) > 3 else os.path.join(OUT, "Prologue", "music_prologue.ogg")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    tmp = tempfile.mkdtemp(prefix="ashvale_prologue_")
    a, b = os.path.join(tmp, "body.wav"), os.path.join(tmp, "chord.wav")
    render(fluid, sf, body(), a, tmp, "body"); render(fluid, sf, chord(), b, tmp, "chord")
    # the body cut at the gleam (a short fade so it doesn't click), silence, the chord at CHORD, all ending at END
    f = ("[0:a]atrim=0:{g},afade=t=out:st={g0}:d=0.12,apad=whole_dur={e}[x];"
         "[1:a]atrim=0:{cl},afade=t=out:st={cf}:d=1.4,adelay={cd}|{cd},apad=whole_dur={e}[y];"
         "[x][y]amix=inputs=2:normalize=0,atrim=0:{e},loudnorm=I=-17:TP=-1.5:LRA=14[o]").format(
        g=GLEAM, g0=GLEAM - 0.12, e=END, cl=END - CHORD, cf=END - CHORD - 1.4, cd=int(CHORD * 1000))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", a, "-i", b, "-filter_complex", f, "-map", "[o]",
                    "-ar", "44100", "-c:a", "libvorbis", "-q:a", "5", out], check=True)
    print("prologue music", out)

if __name__ == "__main__":
    main()
