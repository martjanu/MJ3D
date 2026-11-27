using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Audio
{
    public enum SfxKind
    {
        HitPhysical, HitCrit, HitMagic, HurtHero, EnemyDie, HeroDie, Pickup, Coin, LevelUp, QuestDone,
        UiTick, UiConfirm, UiOpen, UiClose, DoorOpen, Lever, TrapSpikes, TrapGas, Stairs, BossRoar, Victory, Gather, Eat,
        VoiceA, VoiceE, VoiceI, VoiceO, VoiceU,
        // Chapter IV (append only)
        Sting, Wail, Creak, Thud, Splash, Musket, Whisper,
        // 2026-10-27 (append only): a weapon's swing, the hero's footsteps by surface
        Swing, StepGrass, StepStone, StepWood, StepSand, StepDirt,
        // a fire's crackling loop (FireSound)
        Fire,
        // 2026-10-28 (append only): the ground heaving (a worm under the sand, a quake), a building coming down, tools at
        // work, a plank or gangway slamming onto a hull, a chain snapping, something set down on boards
        Rumble, Collapse, Repair, Plank, ChainSnap, Place,
        // 2026-10-28 (append only): a hand bell rung (the Ruler's Day herald)
        Bell,
        // 2026-10-28 (append only), Chapter VI, the Pit: the platform's chains running, wings beating, a rat's squeak, a
        // centipede's chitter, a prisoner's cough, a nail or stone scratching the wall
        ChainRattle, WingFlap, Squeak, Chitter, Cough, Scratch,
        // 2026-10-29 (append only), Chapter VII, the Wildwood: a dog barking, a howl, a twig snapping underfoot, an owl,
        // the hunters' horn, a stream's flowing water (a loop)
        Bark, Howl, TwigSnap, Owl, Horn, WaterFlow,
        // 2026-10-29 (append only), the fen fire: its roar (a loop), a burning tree's crackle (a loop), a trunk creaking, a
        // tree crashing down, wood snapping in the heat
        FireRoar, FireCrackle, TreeCreak, TreeFall, WoodSnap,
        // 2026-10-29 (append only), the Greyspine: a boot crunching into snow
        StepSnow,
        // 2026-10-30 (append only), Chapter XI's jungle: a big cat's growl, a mosquito's whine, a frog's croak, a monkey's
        // whooping call, a jungle bird's call
        Growl, Buzz, Croak, MonkeyCall, Birdcall,
        // 2026-11-01 (append only), the shop and service windows (the user): what you bought or did — food in paper, a
        // glass set down, steel, leather and mail, a corked bottle, a book's pages, a refusal; sleep, a hot meal, feeding
        // someone, salt scraped, a whetstone, water poured
        ShopFood, ShopDrink, ShopSteel, ShopArmour, ShopPotion, ShopBook, Refuse, Sleep, HotFood, Feed, Salts, Whetstone, Pour,
        // people (2026-11-01, append only): the "hm?" of someone you click, a laugh nearby
        Greet, Laugh,
        // 2026-11-13 (append only), Chapter VII: a hunter's pea whistle (he has the hero in his torch's light)
        Whistle,
        // 2026-11-16 (append only), Chapter VII: a star more on him (two low drum strokes, the second harder)
        StarUp,
        // 2026-11-16 (append only), Chapter VIII: an axe biting into wood (felling a tree, splitting a log)
        WoodChop,
        // 2026-11-19 (append only), Chapter VIII: meat frying over a fire (a hiss, fat spitting and popping)
        Sizzle
    }

    /// <summary>Only append: Chapter II kinds come after the Chapter I ones.</summary>
    public enum MusicKind { None, Title, TownDay, TownDay2, TownNight, Cave, CaveDeep, Boss, TitleDesert, DesertDay, DesertNight, Temple, Canyon, DesertBoss, Siege, Crossing, CoastDay, CoastNight, TitleCoast, Voyage, VoyageNight, VoyageBattle, Kraken, GhostShip, VellmarkDay, VellmarkNight, TitleVellmark, VmHarbour, VmGuild, VmCrownHill, VmGardens, VmLowtown, VmRookery,
        HomesteadDay, HomesteadNight, TitleHomestead,
        // Chapter VI, the Pit (2026-10-28, append only): the shaft, the Bottom, the escape
        Pit, PitBottom, PitEscape,
        // Chapter VII, the Wildwood (2026-10-29, append only): one piece in three layers rising with the search stars
        Wildwood, WildwoodTense, WildwoodHunt,
        // Chapter VIII, the Greyspine (2026-10-29, append only): calm, open mountain music by day and by night
        Greyspine, GreyspineNight,
        // Chapter IX, Ashvale Again (2026-10-30, append only): the town's own tune in a minor key, slow, for the ruined town
        // and its title; a driving piece with drums for the assault and the chapter's boss fights
        AshvaleRuined, Assault,
        // Chapter X, the camp in the canopy (2026-10-30, append only): the camp by day and by night, the low branches, the fall
        Canopy, CanopyNight, LowBranches, TreeFall,
        // Chapter XI, the assault (2026-10-30, append only): the night camp's quiet guitar; one tense piece for each of the
        // four missions (Nyx shadowy, Ezra fighting, Vaelor puzzle-like, the hero a sewer's dungeon sound); the wardens' fight
        JungleCamp, MissionNyx, MissionEzra, MissionVaelor, MissionHero, Wardens,
        // Chapter XII, the throne (2026-10-31, append only): the Keep's floors, grand and tense (organ, low choir, timpani) in
        // three layers rising floor by floor; the final fight in two parts (the shadow host: a dark choir and drums; her
        // own theme, broken and fast) and silence at the last move; her past, slow and low; the ending: Ezra's death (the
        // Three's theme, slow: strings, a solo flute), the news (hopeful, the Canopy tune returning), the cemetery (piano
        // and strings), the cliff and the credits (the full title theme, warm)
        Keep, KeepRising, KeepSummit, ShadowHost, Morwen, MorwenPast, EzraFarewell, Montage, Cemetery, FinalTheme,
        // Vellmark's rooms (2026-11-01, append only; the user: each kind of building its own music): the inns, the Grand
        // Hotel, the flophouse, the cathedral, the city hall and the magistracy, the smithy and the warehouses, the Guild
        VmInn, VmHotel, VmFlophouse, VmCathedral, VmHall, VmWorks, VmGuildHall,
        // the Pit's floors by zone (backlog, 2026-11-25; append only): floor 0 (the guards), the Ledge, the Drip, the Rot,
        // the Hungry, and below the last floor, darker the deeper (CC0 recordings in Resources/Audio/Music)
        PitFloor0, PitLedge, PitDrip, PitRot, PitHungry, PitBelow,
        // Chapter IX, home as the base (2026-11-27, append only; the user: the farm's tune went "ti ti ti" and wore on him):
        // a slow, quiet piece of its own by day and by night
        HomeBase, HomeBaseNight }
    public enum AmbienceKind { None, Village, Night, Cave, Sea, Rain, SeaNight, SeaVoyage, DesertWind,
        // Chapter VI (append only): the Pit's shaft — a cold draught and water dripping down the stone
        Pit,
        // Chapter VII (append only): the Wildwood by day (wind in the leaves, birds, a stream) and by night (owls, crickets)
        Forest, ForestNight,
        // Chapter XI (append only): the jungle by day (insects' drone, many birds, wind in big leaves) and by night (frogs,
        // crickets, a whole wall of insects)
        Jungle, JungleNight,
        // the towns (2026-11-01, append only): a crowd's murmur in Vellmark's streets by day; voices in the inns
        Crowd, Tavern }

    /// <summary>
    /// All sounds are synthesized at runtime (no licensed audio in the project): short SFX, generative
    /// chord-pad music loops and ambience beds. Clips are cached after the first request.
    /// The sample maths is pure C# (seeded System.Random, Mathf): <see cref="BakeAll"/> runs it on a worker thread
    /// first, and the main thread then only wraps the finished samples in AudioClips (Unity's part). A clip asked for
    /// before its samples are baked is still made at once, as before.
    /// </summary>
    public static class SynthClips
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        /// <summary>Samples baked off the main thread, waiting to become clips (guarded by <see cref="gate"/>).</summary>
        static readonly Dictionary<string, float[]> baked = new Dictionary<string, float[]>();
        static readonly object gate = new object();
        /// <summary>Bumped when play stops: a bake still running from the last session writes nothing.</summary>
        static volatile int generation;
        [ThreadStatic] static bool bakeOnly;
        [ThreadStatic] static int bakeGeneration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); lock (gate) baked.Clear(); generation++; }

        static AudioClip Make(string name, float seconds, Func<float[], int, System.Random, float[]> fill)
        {
            if (bakeOnly)
            {
                // worker thread: samples only — the clip cache and every Unity call stay on the main thread
                lock (gate) if (baked.ContainsKey(name)) return null;
                var samples = Synthesize(name, seconds, fill);
                lock (gate) if (bakeGeneration == generation) baked[name] = samples;
                return null;
            }
            float[] data;
            lock (gate) { if (baked.TryGetValue(name, out data)) baked.Remove(name); }
            if (cache.TryGetValue(name, out var c) && c != null) return c;
            if (data == null) data = Synthesize(name, seconds, fill);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            cache[name] = clip;
            return clip;
        }

        static float[] Synthesize(string name, float seconds, Func<float[], int, System.Random, float[]> fill)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            fill(data, Rate, new System.Random(name.GetHashCode()));
            float peak = 0f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            if (peak > 1f) for (int i = 0; i < n; i++) data[i] /= peak;
            return data;
        }

        /// <summary>Worker thread: synthesize the samples of every music track, ambience bed and sound effect (no Unity
        /// API is touched). The main thread then makes the clips quickly with <see cref="Music"/> / <see cref="Ambience"/> /
        /// <see cref="Sfx"/> as usual.</summary>
        public static void BakeAll() => Bake(true);

        /// <summary><see cref="BakeAll"/>; without the music tracks (the slow part) when <paramref name="music"/> is false (tests).</summary>
        public static void Bake(bool music)
        {
            bakeOnly = true; bakeGeneration = generation;
            try
            {
                if (music) foreach (MusicKind k in Enum.GetValues(typeof(MusicKind))) { if (bakeGeneration != generation) return; Music(k); }
                foreach (AmbienceKind k in Enum.GetValues(typeof(AmbienceKind))) Ambience(k);
                foreach (SfxKind k in Enum.GetValues(typeof(SfxKind))) Sfx(k);
            }
            finally { bakeOnly = false; }
        }

        /// <summary>Samples baked and not yet made into a clip (tests).</summary>
        public static int BakedWaiting { get { lock (gate) return baked.Count; } }

        /// <summary>Tests: forget every clip and baked sample (the clips themselves are destroyed).</summary>
        public static void ResetForTests()
        {
            foreach (var c in cache.Values) if (c != null) UnityEngine.Object.DestroyImmediate(c);
            ResetStatics();
        }

        // ---------------- helpers ----------------

        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);
        static float NoteHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static void Tone(float[] d, int rate, float start, float dur, float hz, float amp, float attack, float decay, int shape = 0, float slide = 0f)
        {
            int s0 = Mathf.Clamp(Mathf.RoundToInt(start * rate), 0, d.Length);
            int s1 = Mathf.Clamp(Mathf.RoundToInt((start + dur) * rate), 0, d.Length);
            float phase = 0f;
            for (int i = s0; i < s1; i++)
            {
                float t = (i - s0) / (float)rate;
                float f = hz * Mathf.Pow(2f, slide * t);
                phase += f / rate;
                float v;
                switch (shape)
                {
                    case 1: v = 2f * Mathf.Abs(2f * (phase - Mathf.Floor(phase + 0.5f))) - 1f; break;          // triangle
                    case 2: v = (phase - Mathf.Floor(phase)) * 2f - 1f; break;                                    // saw
                    case 3: v = Mathf.Sin(phase * 6.2831853f) * 0.7f + Mathf.Sin(phase * 12.566371f) * 0.3f; break; // sine + octave
                    default: v = Mathf.Sin(phase * 6.2831853f); break;
                }
                d[i] += v * amp * Env(t, attack, decay);
            }
        }

        static void NoiseBurst(float[] d, int rate, System.Random r, float start, float dur, float amp, float attack, float decay, float lowpass)
        {
            int s0 = Mathf.Clamp(Mathf.RoundToInt(start * rate), 0, d.Length);
            int s1 = Mathf.Clamp(Mathf.RoundToInt((start + dur) * rate), 0, d.Length);
            float y = 0f;
            for (int i = s0; i < s1; i++)
            {
                float t = (i - s0) / (float)rate;
                y += (Noise(r) - y) * lowpass;
                d[i] += y * amp * Env(t, attack, decay);
            }
        }

        // ---------------- SFX ----------------

        public static AudioClip Sfx(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.VoiceA: return Syllable("sfx_voice_a", 750f, 1150f, 2500f);
                case SfxKind.VoiceE: return Syllable("sfx_voice_e", 450f, 1800f, 2550f);
                case SfxKind.VoiceI: return Syllable("sfx_voice_i", 300f, 2250f, 2950f);
                case SfxKind.VoiceO: return Syllable("sfx_voice_o", 480f, 850f, 2450f);
                case SfxKind.VoiceU: return Syllable("sfx_voice_u", 330f, 750f, 2350f);
                case SfxKind.HitPhysical: return Make("sfx_hit", 0.18f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.12f, 0.9f, 0.003f, 0.03f, 0.35f); Tone(d, r, 0f, 0.1f, 160f, 0.5f, 0.002f, 0.04f, 0, -4f); return d; });
                case SfxKind.HitCrit: return Make("sfx_crit", 0.3f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.2f, 1f, 0.002f, 0.05f, 0.5f); Tone(d, r, 0f, 0.2f, 220f, 0.6f, 0.002f, 0.06f, 2, -5f); Tone(d, r, 0.02f, 0.15f, 1200f, 0.2f, 0.002f, 0.03f); return d; });
                case SfxKind.HitMagic: return Make("sfx_magic", 0.35f, (d, r, rng) => { Tone(d, r, 0f, 0.3f, 500f, 0.5f, 0.01f, 0.09f, 3, 2f); NoiseBurst(d, r, rng, 0f, 0.25f, 0.3f, 0.01f, 0.08f, 0.15f); return d; });
                case SfxKind.HurtHero: return Make("sfx_hurt", 0.25f, (d, r, rng) => { Tone(d, r, 0f, 0.2f, 300f, 0.6f, 0.005f, 0.07f, 1, -3f); NoiseBurst(d, r, rng, 0f, 0.1f, 0.5f, 0.003f, 0.03f, 0.3f); return d; });
                case SfxKind.EnemyDie: return Make("sfx_enemydie", 0.5f, (d, r, rng) => { Tone(d, r, 0f, 0.45f, 240f, 0.6f, 0.01f, 0.15f, 2, -3f); NoiseBurst(d, r, rng, 0.05f, 0.3f, 0.5f, 0.01f, 0.1f, 0.2f); return d; });
                case SfxKind.HeroDie: return Make("sfx_herodie", 1.4f, (d, r, rng) => { Tone(d, r, 0f, 1.3f, 220f, 0.6f, 0.02f, 0.5f, 1, -1.5f); Tone(d, r, 0.1f, 1.2f, 110f, 0.4f, 0.05f, 0.5f, 0, -1f); NoiseBurst(d, r, rng, 0f, 0.6f, 0.3f, 0.02f, 0.25f, 0.1f); return d; });
                case SfxKind.Pickup: return Make("sfx_pickup", 0.25f, (d, r, rng) => { Tone(d, r, 0f, 0.1f, NoteHz(76), 0.5f, 0.005f, 0.05f, 3); Tone(d, r, 0.08f, 0.15f, NoteHz(83), 0.5f, 0.005f, 0.07f, 3); return d; });
                case SfxKind.ShopFood: return Make("sfx_shop_food", 0.5f, (d, r, rng) => { for (int i = 0; i < 3; i++) NoiseBurst(d, r, rng, i * 0.09f, 0.08f, 0.45f, 0.004f, 0.03f, 0.55f); Tone(d, r, 0.3f, 0.15f, 150f, 0.45f, 0.002f, 0.05f, 0, -1.5f); return d; });
                case SfxKind.ShopDrink: return Make("sfx_shop_drink", 0.6f, (d, r, rng) => { Tone(d, r, 0f, 0.4f, 2950f, 0.3f, 0.001f, 0.12f); Tone(d, r, 0f, 0.35f, 4120f, 0.2f, 0.001f, 0.09f); Tone(d, r, 0.16f, 0.3f, 3100f, 0.16f, 0.001f, 0.1f); Tone(d, r, 0f, 0.12f, 180f, 0.3f, 0.002f, 0.03f); return d; });
                case SfxKind.ShopSteel: return Make("sfx_shop_steel", 0.9f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.22f, 0.35f, 0.02f, 0.08f, 0.85f); Tone(d, r, 0.18f, 0.7f, 1240f, 0.3f, 0.002f, 0.3f); Tone(d, r, 0.18f, 0.6f, 1870f, 0.22f, 0.002f, 0.22f); Tone(d, r, 0.18f, 0.5f, 2610f, 0.14f, 0.002f, 0.15f); return d; });
                case SfxKind.ShopArmour: return Make("sfx_shop_armour", 0.7f, (d, r, rng) => { Tone(d, r, 0f, 0.25f, 190f, 0.35f, 0.02f, 0.1f, 1, 0.6f); NoiseBurst(d, r, rng, 0f, 0.2f, 0.3f, 0.02f, 0.08f, 0.3f); for (int i = 0; i < 6; i++) Tone(d, r, 0.18f + i * 0.05f, 0.12f, 3200f + (float)rng.NextDouble() * 1800f, 0.12f, 0.001f, 0.04f); return d; });
                case SfxKind.ShopPotion: return Make("sfx_shop_potion", 0.55f, (d, r, rng) => { Tone(d, r, 0f, 0.06f, 420f, 0.6f, 0.001f, 0.02f, 0, 6f); NoiseBurst(d, r, rng, 0f, 0.04f, 0.5f, 0.001f, 0.012f, 0.6f); Tone(d, r, 0.14f, 0.35f, 2400f, 0.2f, 0.001f, 0.1f); Tone(d, r, 0.14f, 0.3f, 3550f, 0.12f, 0.001f, 0.08f); return d; });
                case SfxKind.ShopBook: return Make("sfx_shop_book", 0.65f, (d, r, rng) => { for (int i = 0; i < 3; i++) NoiseBurst(d, r, rng, i * 0.16f, 0.13f, 0.4f, 0.03f, 0.06f, 0.7f); Tone(d, r, 0.5f, 0.12f, 130f, 0.35f, 0.002f, 0.04f); return d; });
                case SfxKind.Refuse: return Make("sfx_refuse", 0.4f, (d, r, rng) => { Tone(d, r, 0f, 0.14f, 330f, 0.35f, 0.005f, 0.05f, 1); Tone(d, r, 0.16f, 0.2f, 220f, 0.35f, 0.005f, 0.08f, 1); return d; });
                case SfxKind.Sleep: return Make("sfx_sleep", 1.8f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 1.1f, 0.22f, 0.45f, 0.5f, 0.12f); Tone(d, r, 0.2f, 1.4f, 220f, 0.18f, 0.3f, 0.7f, 0, -0.6f); Tone(d, r, 0.6f, 1.1f, NoteHz(64), 0.12f, 0.2f, 0.6f, 3); Tone(d, r, 0.9f, 0.9f, NoteHz(60), 0.1f, 0.2f, 0.6f, 3); return d; });
                case SfxKind.HotFood: return Make("sfx_hot_food", 1.2f, (d, r, rng) => { for (int i = 0; i < 9; i++) NoiseBurst(d, r, rng, i * 0.11f, 0.16f, 0.3f + (float)rng.NextDouble() * 0.15f, 0.01f, 0.07f, 0.92f); Tone(d, r, 0.9f, 0.18f, 160f, 0.35f, 0.002f, 0.05f, 0, -1.5f); return d; });
                case SfxKind.Feed: return Make("sfx_feed", 0.7f, (d, r, rng) => { for (int i = 0; i < 3; i++) { NoiseBurst(d, r, rng, i * 0.19f, 0.09f, 0.5f, 0.004f, 0.035f, 0.22f); Tone(d, r, i * 0.19f, 0.07f, 140f, 0.3f, 0.002f, 0.025f); } return d; });
                case SfxKind.Salts: return Make("sfx_salts", 0.9f, (d, r, rng) => { for (int i = 0; i < 5; i++) NoiseBurst(d, r, rng, i * 0.13f, 0.12f, 0.4f, 0.004f, 0.05f, 0.75f); for (int i = 0; i < 7; i++) Tone(d, r, (float)rng.NextDouble() * 0.7f, 0.1f, 4200f + (float)rng.NextDouble() * 2400f, 0.08f, 0.001f, 0.03f); return d; });
                case SfxKind.Whetstone: return Make("sfx_whetstone", 0.9f, (d, r, rng) => { for (int i = 0; i < 2; i++) { NoiseBurst(d, r, rng, i * 0.42f, 0.36f, 0.4f, 0.06f, 0.12f, 0.88f); Tone(d, r, i * 0.42f, 0.36f, 3000f, 0.06f, 0.06f, 0.12f, 0, 0.4f); } return d; });
                case SfxKind.Greet: return Make("sfx_greet", 0.4f, (d, r, rng) => { Tone(d, r, 0f, 0.32f, 170f, 0.3f, 0.02f, 0.12f, 2, 0.35f); return d; });
                case SfxKind.Laugh: return Make("sfx_laugh", 1.2f, (d, r, rng) => { for (int i = 0; i < 5; i++) { Tone(d, r, i * 0.2f, 0.12f, 230f - i * 8f, 0.25f, 0.01f, 0.06f, 2, -0.2f); NoiseBurst(d, r, rng, i * 0.2f, 0.08f, 0.15f, 0.005f, 0.04f, 0.3f); } return d; });
                case SfxKind.Pour: return Make("sfx_pour", 1.1f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.95f, 0.35f, 0.08f, 0.25f, 0.35f); for (int i = 0; i < 6; i++) Tone(d, r, 0.1f + i * 0.14f, 0.1f, 380f + (float)rng.NextDouble() * 260f, 0.12f, 0.01f, 0.05f, 0, 2f); return d; });
                case SfxKind.Coin: return Make("sfx_coin", 0.3f, (d, r, rng) => { Tone(d, r, 0f, 0.25f, 2200f, 0.4f, 0.002f, 0.08f); Tone(d, r, 0f, 0.25f, 3300f, 0.25f, 0.002f, 0.06f); return d; });
                case SfxKind.LevelUp: return Make("sfx_levelup", 1.1f, (d, r, rng) => { int[] seq = { 60, 64, 67, 72 }; for (int i = 0; i < 4; i++) Tone(d, r, i * 0.14f, 0.6f, NoteHz(seq[i]), 0.45f, 0.01f, 0.2f, 3); Tone(d, r, 0.56f, 0.5f, NoteHz(76), 0.35f, 0.02f, 0.25f, 3); return d; });
                case SfxKind.QuestDone: return Make("sfx_quest", 0.9f, (d, r, rng) => { Tone(d, r, 0f, 0.5f, NoteHz(67), 0.4f, 0.01f, 0.2f, 3); Tone(d, r, 0.18f, 0.6f, NoteHz(71), 0.4f, 0.01f, 0.25f, 3); Tone(d, r, 0.36f, 0.5f, NoteHz(74), 0.4f, 0.01f, 0.25f, 3); return d; });
                case SfxKind.UiTick: return Make("sfx_tick", 0.06f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.04f, 0.35f, 0.002f, 0.008f, 0.6f); Tone(d, r, 0f, 0.04f, 1500f, 0.2f, 0.002f, 0.01f); return d; });
                case SfxKind.UiConfirm: return Make("sfx_confirm", 0.2f, (d, r, rng) => { Tone(d, r, 0f, 0.15f, NoteHz(72), 0.4f, 0.004f, 0.05f, 3); Tone(d, r, 0.05f, 0.15f, NoteHz(79), 0.3f, 0.004f, 0.06f, 3); return d; });
                case SfxKind.UiOpen: return Make("sfx_open", 0.2f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.15f, 0.3f, 0.01f, 0.05f, 0.2f); Tone(d, r, 0f, 0.15f, 600f, 0.2f, 0.01f, 0.05f, 1, 1f); return d; });
                case SfxKind.UiClose: return Make("sfx_close", 0.2f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.15f, 0.3f, 0.01f, 0.05f, 0.2f); Tone(d, r, 0f, 0.15f, 700f, 0.2f, 0.01f, 0.05f, 1, -1f); return d; });
                case SfxKind.DoorOpen: return Make("sfx_door", 0.7f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.5f, 0.6f, 0.02f, 0.15f, 0.08f); Tone(d, r, 0f, 0.3f, 90f, 0.5f, 0.01f, 0.1f, 2, -1f); Tone(d, r, 0.3f, 0.3f, 1800f, 0.15f, 0.005f, 0.05f); return d; });
                case SfxKind.Lever: return Make("sfx_lever", 0.4f, (d, r, rng) => { Tone(d, r, 0f, 0.1f, 400f, 0.4f, 0.003f, 0.03f, 2); NoiseBurst(d, r, rng, 0.12f, 0.25f, 0.5f, 0.005f, 0.08f, 0.12f); Tone(d, r, 0.12f, 0.2f, 120f, 0.5f, 0.005f, 0.07f, 0, -2f); return d; });
                case SfxKind.TrapSpikes: return Make("sfx_spikes", 0.35f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.1f, 0.8f, 0.001f, 0.02f, 0.8f); Tone(d, r, 0f, 0.3f, 2600f, 0.35f, 0.002f, 0.09f, 0, -1f); Tone(d, r, 0f, 0.2f, 3900f, 0.2f, 0.002f, 0.05f); return d; });
                case SfxKind.TrapGas: return Make("sfx_gas", 1.2f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 1.1f, 0.5f, 0.1f, 0.4f, 0.25f); return d; });
                case SfxKind.Stairs: return Make("sfx_stairs", 0.9f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.8f, 0.5f, 0.2f, 0.25f, 0.05f); Tone(d, r, 0f, 0.8f, 140f, 0.3f, 0.2f, 0.3f, 1, -1f); return d; });
                case SfxKind.BossRoar: return Make("sfx_roar", 1.3f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 1.2f, 0.7f, 0.05f, 0.4f, 0.06f); Tone(d, r, 0f, 1.1f, 70f, 0.6f, 0.05f, 0.4f, 2, 0.4f); Tone(d, r, 0.1f, 1f, 105f, 0.4f, 0.05f, 0.35f, 2, -0.3f); return d; });
                case SfxKind.Victory: return Make("sfx_victory", 2f, (d, r, rng) => { int[] seq = { 60, 64, 67, 72, 76 }; for (int i = 0; i < 5; i++) Tone(d, r, i * 0.16f, 1f, NoteHz(seq[i]), 0.4f, 0.01f, 0.35f, 3); Tone(d, r, 0.8f, 1.1f, NoteHz(79), 0.4f, 0.02f, 0.45f, 3); Tone(d, r, 0.8f, 1.1f, NoteHz(72), 0.3f, 0.02f, 0.45f, 3); return d; });
                // a horror stinger: a dissonant cluster that hits at once and a screech of high noise over it
                case SfxKind.Sting: return Make("sfx_sting", 1.6f, (d, r, rng) => { Tone(d, r, 0f, 1.5f, NoteHz(50), 0.45f, 0.004f, 0.6f, 2, -0.2f); Tone(d, r, 0f, 1.5f, NoteHz(51), 0.4f, 0.004f, 0.6f, 2, -0.15f); Tone(d, r, 0f, 1.4f, NoteHz(57), 0.3f, 0.004f, 0.5f, 2); Tone(d, r, 0f, 1.2f, NoteHz(86), 0.22f, 0.004f, 0.35f, 2, 0.3f); Tone(d, r, 0f, 1.2f, NoteHz(87), 0.2f, 0.004f, 0.35f, 2, 0.25f); NoiseBurst(d, r, rng, 0f, 0.6f, 0.6f, 0.002f, 0.18f, 0.6f); NoiseBurst(d, r, rng, 0f, 0.3f, 0.9f, 0.001f, 0.05f, 0.08f); return d; });
                // a ghost's wail: a wavering falling howl with breath in it
                case SfxKind.Wail: return Make("sfx_wail", 2.2f, (d, r, rng) => { int n = d.Length; float ph = 0f, ph2 = 0f; for (int i = 0; i < n; i++) { float t = i / (float)r; float f = 620f * Mathf.Pow(2f, -t * 0.55f) * (1f + 0.035f * Mathf.Sin(t * 33f)); ph += f / r; ph2 += f * 1.5f / r; float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((2.2f - t) / 0.7f); d[i] += (Mathf.Sin(ph * 6.2831853f) * 0.5f + Mathf.Sin(ph2 * 6.2831853f) * 0.18f) * env * 0.7f; } NoiseBurst(d, r, rng, 0f, 2.1f, 0.25f, 0.2f, 1.2f, 0.12f); return d; });
                // old timber under strain: a slow rising groan with grain clicks in it
                case SfxKind.Creak: return Make("sfx_creak", 1.4f, (d, r, rng) => { int n = d.Length; float ph = 0f; for (int i = 0; i < n; i++) { float t = i / (float)r; float f = 95f + 60f * t + 18f * Mathf.Sin(t * 9f); ph += f / r; float saw = (ph - Mathf.Floor(ph)) * 2f - 1f; float grain = (rng.NextDouble() < 0.0025 ? 1f : 0f) * 0.8f; float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((1.4f - t) / 0.4f); d[i] += (saw * 0.35f + grain) * env; } NoiseBurst(d, r, rng, 0f, 1.3f, 0.2f, 0.1f, 0.6f, 0.05f); return d; });
                // something heavy hitting planks
                case SfxKind.Thud: return Make("sfx_thud", 0.9f, (d, r, rng) => { Tone(d, r, 0f, 0.8f, 58f, 0.9f, 0.002f, 0.22f, 0, -1.2f); Tone(d, r, 0f, 0.4f, 120f, 0.5f, 0.002f, 0.08f, 1, -2f); NoiseBurst(d, r, rng, 0f, 0.5f, 0.7f, 0.001f, 0.12f, 0.1f); NoiseBurst(d, r, rng, 0.05f, 0.6f, 0.25f, 0.02f, 0.3f, 0.3f); return d; });
                // something bursting up out of water
                case SfxKind.Splash: return Make("sfx_splash", 1.1f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 1f, 0.9f, 0.005f, 0.3f, 0.35f); NoiseBurst(d, r, rng, 0.08f, 0.9f, 0.5f, 0.02f, 0.35f, 0.12f); Tone(d, r, 0f, 0.25f, 300f, 0.3f, 0.003f, 0.06f, 0, 2f); return d; });
                // a flintlock: the crack and a smoky boom
                case SfxKind.Musket: return Make("sfx_musket", 0.9f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.08f, 1f, 0.0005f, 0.02f, 0.9f); NoiseBurst(d, r, rng, 0f, 0.8f, 0.8f, 0.002f, 0.2f, 0.07f); Tone(d, r, 0f, 0.5f, 70f, 0.6f, 0.002f, 0.12f, 0, -1.5f); return d; });
                // whispering at the edge of hearing: breathy, filtered, pulsing like words
                case SfxKind.Whisper: return Make("sfx_whisper", 2.4f, (d, r, rng) => { int n = d.Length; float y = 0f, y2 = 0f; for (int i = 0; i < n; i++) { float t = i / (float)r; float x = Noise(rng); y += (x - y) * 0.35f; y2 += (y - y2) * 0.5f; float hp = y - y2; float syll = Mathf.Max(0f, Mathf.Sin(t * 13f + Mathf.Sin(t * 3.1f) * 2f)); float env = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((2.4f - t) / 0.5f); d[i] += hp * syll * env * 1.4f; } return d; });
                // a blade cutting the air: noise swelling to a peak at 0.12 s (when the chop lands) with its brightness following
                case SfxKind.Swing: return Make("sfx_swing", 0.32f, (d, r, rng) => { float y = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; float k = Mathf.Exp(-(t - 0.12f) * (t - 0.12f) / 0.0025f); y += (Noise(rng) - y) * (0.04f + 0.3f * k); d[i] += y * k * 1.6f; } return d; });
                // footsteps: a soft low tap, then a short texture on top (grass swish, stone tick, hollow wood, sand crunch)
                case SfxKind.StepGrass: return Make("sfx_step_grass", 0.16f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.14f, 0.35f, 0.01f, 0.05f, 0.25f); NoiseBurst(d, r, rng, 0f, 0.06f, 0.4f, 0.003f, 0.02f, 0.06f); return d; });
                case SfxKind.StepStone: return Make("sfx_step_stone", 0.14f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.05f, 0.45f, 0.001f, 0.012f, 0.5f); NoiseBurst(d, r, rng, 0f, 0.08f, 0.45f, 0.002f, 0.025f, 0.08f); return d; });
                case SfxKind.StepWood: return Make("sfx_step_wood", 0.18f, (d, r, rng) => { Tone(d, r, 0f, 0.14f, 140f, 0.45f, 0.002f, 0.04f, 0, -2f); NoiseBurst(d, r, rng, 0f, 0.06f, 0.35f, 0.001f, 0.015f, 0.25f); return d; });
                case SfxKind.StepSand: return Make("sfx_step_sand", 0.2f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.18f, 0.3f, 0.02f, 0.06f, 0.4f); NoiseBurst(d, r, rng, 0f, 0.07f, 0.35f, 0.004f, 0.025f, 0.05f); return d; });
                // snow: a soft thump with a quick run of tiny crunches as it packs down under the boot
                case SfxKind.StepSnow: return Make("sfx_step_snow", 0.22f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.16f, 0.18f, 0.01f, 0.05f, 0.12f);
                    for (int k = 0; k < 6; k++) NoiseBurst(d, r, rng, 0.01f + k * 0.022f + (float)rng.NextDouble() * 0.008f, 0.03f, 0.32f - k * 0.035f, 0.001f, 0.009f, 0.6f); return d; });
                case SfxKind.StepDirt: return Make("sfx_step_dirt", 0.15f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.1f, 0.3f, 0.004f, 0.03f, 0.2f); NoiseBurst(d, r, rng, 0f, 0.07f, 0.45f, 0.002f, 0.025f, 0.06f); return d; });
                // a fire: a low roar of filtered noise, pops and crackles scattered over it (loops: 6 s)
                // a deep heave: sub-bass and dark noise swelling and dying, with grit trickling through it
                case SfxKind.Rumble: return Make("sfx_rumble", 2.8f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 2.8f, 1.6f, 0.5f, 1.1f, 0.018f); Tone(d, r, 0f, 2.7f, 36f, 0.55f, 0.45f, 1.1f, 0, -0.2f); Tone(d, r, 0.1f, 2.5f, 52f, 0.3f, 0.5f, 0.9f, 1); for (int k = 0; k < 26; k++) NoiseBurst(d, r, rng, 0.3f + (float)rng.NextDouble() * 2.1f, 0.06f, 0.08f + (float)rng.NextDouble() * 0.12f, 0.002f, 0.02f, 0.3f); return d; });
                // a building going down: the boom, a long crumbling roar, timbers cracking and stones landing
                case SfxKind.Collapse: return Make("sfx_collapse", 3.4f, (d, r, rng) => { Tone(d, r, 0f, 1.2f, 48f, 1f, 0.003f, 0.45f, 0, -1f); NoiseBurst(d, r, rng, 0f, 3.3f, 1.1f, 0.01f, 1.1f, 0.05f); NoiseBurst(d, r, rng, 0f, 0.4f, 0.7f, 0.002f, 0.12f, 0.3f); for (int k = 0; k < 40; k++) { float t = 0.1f + (float)rng.NextDouble() * 2.8f; NoiseBurst(d, r, rng, t, 0.08f, 0.15f + (float)rng.NextDouble() * 0.35f, 0.002f, 0.03f, 0.25f); } for (int k = 0; k < 6; k++) { float t = (float)rng.NextDouble() * 1.8f; Tone(d, r, t, 0.12f, 700f + (float)rng.NextDouble() * 500f, 0.25f, 0.001f, 0.025f, 2, -3f); Tone(d, r, t, 0.25f, 90f, 0.4f, 0.002f, 0.08f, 0, -1f); } return d; });
                // a hammer or wrench on metal: a tap with a short ring
                case SfxKind.Repair: return Make("sfx_repair", 0.5f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.04f, 0.7f, 0.0005f, 0.01f, 0.8f); Tone(d, r, 0f, 0.45f, 1850f, 0.3f, 0.001f, 0.12f); Tone(d, r, 0f, 0.35f, 2730f, 0.2f, 0.001f, 0.08f); Tone(d, r, 0f, 0.1f, 260f, 0.4f, 0.001f, 0.03f); return d; });
                // a heavy plank landing on a hull: a hollow wooden knock and a rattle
                case SfxKind.Plank: return Make("sfx_plank", 0.7f, (d, r, rng) => { Tone(d, r, 0f, 0.5f, 105f, 0.9f, 0.002f, 0.13f, 0, -1.5f); Tone(d, r, 0f, 0.25f, 310f, 0.4f, 0.001f, 0.05f, 1); NoiseBurst(d, r, rng, 0f, 0.2f, 0.7f, 0.001f, 0.05f, 0.2f); NoiseBurst(d, r, rng, 0.12f, 0.1f, 0.25f, 0.002f, 0.03f, 0.3f); NoiseBurst(d, r, rng, 0.22f, 0.08f, 0.15f, 0.002f, 0.02f, 0.3f); return d; });
                // an iron link giving way: a sharp crack, a ringing clang and the loose end rattling down
                case SfxKind.ChainSnap: return Make("sfx_chainsnap", 1.1f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.05f, 1f, 0.0003f, 0.008f, 0.95f); Tone(d, r, 0f, 1f, 1480f, 0.35f, 0.001f, 0.3f); Tone(d, r, 0f, 0.8f, 2210f, 0.25f, 0.001f, 0.2f); Tone(d, r, 0f, 0.3f, 420f, 0.5f, 0.001f, 0.06f, 1); for (int k = 0; k < 7; k++) { float t = 0.18f + k * 0.07f + (float)rng.NextDouble() * 0.03f; Tone(d, r, t, 0.08f, 2600f + (float)rng.NextDouble() * 900f, 0.18f * (1f - k / 8f), 0.001f, 0.02f); NoiseBurst(d, r, rng, t, 0.03f, 0.2f * (1f - k / 8f), 0.001f, 0.008f, 0.7f); } return d; });
                // something set down on boards: a soft wooden knock
                case SfxKind.Place: return Make("sfx_place", 0.25f, (d, r, rng) => { Tone(d, r, 0f, 0.18f, 170f, 0.6f, 0.002f, 0.04f, 0, -1.5f); NoiseBurst(d, r, rng, 0f, 0.08f, 0.45f, 0.001f, 0.018f, 0.25f); return d; });
                // a hand bell: a bright struck tone with its inharmonic partials, ringing out
                // iron links running over a sheave: a quick run of small metallic clinks over a low grind
                case SfxKind.ChainRattle: return Make("sfx_chain_rattle", 0.9f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.9f, 0.35f, 0.05f, 0.5f, 0.06f); for (int k = 0; k < 16; k++) { float t = k * 0.05f + (float)rng.NextDouble() * 0.03f; float hz = 1700f + (float)rng.NextDouble() * 1600f; Tone(d, r, t, 0.08f, hz, 0.16f, 0.001f, 0.02f); Tone(d, r, t, 0.06f, hz * 1.5f, 0.07f, 0.001f, 0.015f); NoiseBurst(d, r, rng, t, 0.02f, 0.18f, 0.0005f, 0.006f, 0.8f); } return d; });
                // one beat of leathery wings: a soft whump of air
                case SfxKind.WingFlap: return Make("sfx_wing_flap", 0.35f, (d, r, rng) => { float y = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; float k = Mathf.Exp(-(t - 0.08f) * (t - 0.08f) / 0.0018f); y += (Noise(rng) - y) * (0.05f + 0.15f * k); d[i] += y * k * 1.8f; } return d; });
                // a rat: a sharp rising squeak
                case SfxKind.Squeak: return Make("sfx_squeak", 0.22f, (d, r, rng) => { Tone(d, r, 0f, 0.18f, 2600f, 0.35f, 0.005f, 0.06f, 1, 1.2f); Tone(d, r, 0.02f, 0.14f, 3900f, 0.12f, 0.005f, 0.04f, 0, 1f); return d; });
                // a centipede: a dry rapid ticking
                case SfxKind.Chitter: return Make("sfx_chitter", 0.4f, (d, r, rng) => { for (int k = 0; k < 14; k++) { float t = k * 0.026f + (float)rng.NextDouble() * 0.008f; NoiseBurst(d, r, rng, t, 0.012f, 0.5f, 0.0004f, 0.004f, 0.9f); Tone(d, r, t, 0.01f, 4200f, 0.12f, 0.0005f, 0.004f); } return d; });
                // a dry cough: two hoarse bursts
                case SfxKind.StarUp: return Make("sfx_star_up", 0.7f, (d, r, rng) => { Tone(d, r, 0f, 0.24f, 104f, 0.75f, 0.004f, 0.2f, 0, -1.5f); NoiseBurst(d, r, rng, 0f, 0.05f, 0.35f, 0.002f, 0.04f, 0.2f); Tone(d, r, 0.2f, 0.46f, 138f, 0.95f, 0.004f, 0.36f, 0, -1.2f); Tone(d, r, 0.2f, 0.3f, 207f, 0.3f, 0.004f, 0.24f, 0, -0.8f); NoiseBurst(d, r, rng, 0.2f, 0.06f, 0.45f, 0.002f, 0.05f, 0.2f); return d; });
                case SfxKind.Whistle: return Make("sfx_whistle", 0.75f, (d, r, rng) => { double ph = 0.0; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; float f = 2550f + 220f * Mathf.Sin(t * 2f * Mathf.PI * 30f) + 150f * Mathf.Clamp01(t / 0.08f); ph += 2.0 * System.Math.PI * f / r; float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.75f - t) / 0.06f); d[i] += (float)System.Math.Sin(ph) * 0.42f * env + Noise(rng) * 0.03f * env; } return d; });
                case SfxKind.Cough: return Make("sfx_cough", 0.6f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.18f, 0.7f, 0.004f, 0.05f, 0.18f); Tone(d, r, 0f, 0.14f, 150f, 0.25f, 0.004f, 0.05f, 2, -1f); NoiseBurst(d, r, rng, 0.24f, 0.16f, 0.5f, 0.004f, 0.045f, 0.2f); Tone(d, r, 0.24f, 0.12f, 140f, 0.18f, 0.004f, 0.045f, 2, -1f); return d; });
                // something hard dragged over stone: a gritty stroke
                case SfxKind.Scratch: return Make("sfx_scratch", 0.45f, (d, r, rng) => { float y = 0f, y2 = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; float env = Mathf.Clamp01(t / 0.04f) * Mathf.Clamp01((0.45f - t) / 0.12f); float x = Noise(rng) * (rng.NextDouble() < 0.02 ? 3f : 1f); y += (x - y) * 0.45f; y2 += (y - y2) * 0.6f; d[i] += (y - y2) * env * 0.9f; } return d; });
                case SfxKind.Bell: return Make("sfx_bell", 1.6f, (d, r, rng) => { Tone(d, r, 0f, 1.6f, 880f, 0.45f, 0.002f, 0.6f); Tone(d, r, 0f, 1.4f, 880f * 2.76f, 0.2f, 0.002f, 0.35f); Tone(d, r, 0f, 1.0f, 880f * 5.4f, 0.1f, 0.002f, 0.2f); Tone(d, r, 0f, 1.6f, 440f, 0.12f, 0.004f, 0.8f); return d; });
                // meat on a fire: a bright hiss that swells and settles, fat spitting in quick high pops (the user, 2026-11-19:
                // "a nice frying sound on the fire")
                case SfxKind.Sizzle: return Make("sfx_sizzle", 3.2f, (d, r, rng) => { float y = 0f, prev = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; float n = Noise(rng); y += (n - y) * 0.55f; float hp = y - prev; prev = y; float env = Mathf.Clamp01(t / 0.25f) * (1f - Mathf.Clamp01((t - 2.6f) / 0.6f)); d[i] += hp * 0.55f * env * (0.8f + 0.2f * Mathf.Sin(t * 7.3f)); } for (int k = 0; k < 90; k++) { float t = 0.1f + (float)rng.NextDouble() * 2.9f; NoiseBurst(d, r, rng, t, 0.012f, 0.2f + (float)rng.NextDouble() * 0.45f, 0.0003f, 0.004f, 0.95f); } return d; });
                case SfxKind.Fire: return Make("sfx_fire", 6f, (d, r, rng) => { float y = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; y += (Noise(rng) - y) * 0.03f; d[i] += y * (0.5f + 0.15f * Mathf.Sin(t * 2.3f)); } for (int k = 0; k < 70; k++) { float t = (float)rng.NextDouble() * 5.9f; NoiseBurst(d, r, rng, t, 0.03f, 0.25f + (float)rng.NextDouble() * 0.5f, 0.0005f, 0.006f, 0.7f); } return d; });
                // Chapter VII: the owl is synthesised (a tawny owl's soft hoo... hoo-hoo-hooo); the rest are recordings, these the fallbacks
                case SfxKind.Owl: return Make("sfx_owl", 2.4f, (d, r, rng) => { Tone(d, r, 0f, 0.55f, 410f, 0.4f, 0.08f, 0.3f, 0, -0.05f); Tone(d, r, 0.95f, 0.18f, 400f, 0.25f, 0.03f, 0.1f); Tone(d, r, 1.2f, 1.1f, 405f, 0.38f, 0.05f, 0.7f, 0, -0.08f); Tone(d, r, 1.2f, 1.1f, 810f, 0.05f, 0.05f, 0.7f); return d; });
                case SfxKind.Bark: return Make("sfx_bark", 0.3f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.16f, 0.6f, 0.004f, 0.08f, 0.25f); Tone(d, r, 0f, 0.16f, 420f, 0.5f, 0.004f, 0.08f, 2, -0.4f); return d; });
                case SfxKind.Howl: return Make("sfx_howl", 2.2f, (d, r, rng) => { Tone(d, r, 0f, 2.2f, 520f, 0.35f, 0.3f, 0.8f, 0, 0.3f); Tone(d, r, 0f, 2.2f, 1040f, 0.06f, 0.3f, 0.8f, 0, 0.3f); return d; });
                case SfxKind.TwigSnap: return Make("sfx_twig", 0.12f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.02f, 0.9f, 0.0003f, 0.006f, 0.9f); NoiseBurst(d, r, rng, 0.03f, 0.03f, 0.5f, 0.0003f, 0.01f, 0.8f); return d; });
                case SfxKind.Horn: return Make("sfx_horn", 3f, (d, r, rng) => { Tone(d, r, 0f, 0.9f, 196f, 0.35f, 0.08f, 0.15f, 2); Tone(d, r, 0.9f, 2.1f, 294f, 0.35f, 0.06f, 0.8f, 2); return d; });
                case SfxKind.WaterFlow: return Make("sfx_water_flow", 4f, (d, r, rng) => { float y = 0f, y2 = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; y += (Noise(rng) - y) * 0.25f; y2 += (y - y2) * 0.5f; d[i] += (y - y2) * (0.5f + 0.2f * Mathf.Sin(t * 5.1f) * Mathf.Sin(t * 1.7f)); } return d; });
                // the fen fire: recordings (and the built roar); these are the fallbacks
                case SfxKind.FireRoar: return Make("sfx_fire_roar", 6f, (d, r, rng) => { float y = 0f, y2 = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; y += (Noise(rng) - y) * 0.02f; y2 += (Noise(rng) - y2) * 0.15f; d[i] += y * 1.4f * (0.8f + 0.2f * Mathf.Sin(t * 1.3f)) + y2 * 0.25f; } for (int k = 0; k < 40; k++) NoiseBurst(d, r, rng, (float)rng.NextDouble() * 5.9f, 0.03f, 0.3f, 0.0005f, 0.008f, 0.7f); return d; });
                case SfxKind.FireCrackle: return Sfx(SfxKind.Fire);
                case SfxKind.TreeCreak: return Sfx(SfxKind.Creak);
                case SfxKind.TreeFall: return Make("sfx_tree_fall", 1.6f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.6f, 0.4f, 0.05f, 0.4f, 0.3f); NoiseBurst(d, r, rng, 0.7f, 0.8f, 1f, 0.004f, 0.5f, 0.15f); Tone(d, r, 0.7f, 0.6f, 70f, 0.7f, 0.004f, 0.4f, 0, -0.6f); return d; });
                case SfxKind.WoodSnap: return Sfx(SfxKind.TwigSnap);
                // an axe into wood: the hard knock of the bit, the trunk's hollow answer under it, a spit of chips
                case SfxKind.WoodChop: return Make("sfx_wood_chop", 0.34f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.03f, 0.9f, 0.0004f, 0.007f, 0.7f);
                    Tone(d, r, 0f, 0.2f, 210f, 0.55f, 0.001f, 0.05f, 0, -1.2f); Tone(d, r, 0.004f, 0.26f, 96f, 0.6f, 0.002f, 0.09f, 0, -0.5f);
                    NoiseBurst(d, r, rng, 0.01f, 0.12f, 0.3f, 0.002f, 0.04f, 0.18f);
                    for (int k = 0; k < 4; k++) NoiseBurst(d, r, rng, 0.03f + k * 0.03f + (float)rng.NextDouble() * 0.02f, 0.02f, 0.14f, 0.0005f, 0.006f, 0.8f); return d; });
                // Chapter XI's jungle
                case SfxKind.Growl: return Make("sfx_growl", 1.4f, (d, r, rng) => { float y = 0f; for (int i = 0; i < d.Length; i++) { float t = i / (float)r; y += (Noise(rng) - y) * 0.05f; float env = Mathf.Clamp01(t * 3f) * Mathf.Clamp01((1.4f - t) * 2f); d[i] += y * 0.9f * env * (0.6f + 0.4f * Mathf.Sin(t * 6.2831853f * 22f)); } Tone(d, r, 0f, 1.3f, 62f, 0.45f, 0.2f, 0.5f, 2, -0.2f); return d; });
                case SfxKind.Buzz: return Make("sfx_buzz", 1.2f, (d, r, rng) => { Tone(d, r, 0f, 1.2f, 620f, 0.16f, 0.15f, 0.3f, 2, 0.06f); Tone(d, r, 0f, 1.2f, 1240f, 0.05f, 0.15f, 0.3f, 2, 0.06f); return d; });
                case SfxKind.Croak: return Make("sfx_croak", 0.5f, (d, r, rng) => { for (int k = 0; k < 3; k++) Tone(d, r, k * 0.12f, 0.1f, 180f, 0.4f, 0.005f, 0.06f, 2, -0.8f); return d; });
                case SfxKind.MonkeyCall: return Make("sfx_monkey", 2f, (d, r, rng) => { for (int k = 0; k < 5; k++) { float t0 = k * 0.32f; Tone(d, r, t0, 0.28f, 520f + k * 60f, 0.35f, 0.03f, 0.12f, 3, 1.6f); Tone(d, r, t0 + 0.12f, 0.16f, 900f + k * 80f, 0.15f, 0.02f, 0.08f, 0, -1.2f); } return d; });
                case SfxKind.Birdcall: return Make("sfx_birdcall", 1.1f, (d, r, rng) => { float hz = 1800f + (float)rng.NextDouble() * 1400f; Tone(d, r, 0f, 0.22f, hz, 0.3f, 0.01f, 0.08f, 0, 1.4f); Tone(d, r, 0.28f, 0.22f, hz * 1.2f, 0.3f, 0.01f, 0.08f, 0, -1.4f); Tone(d, r, 0.6f, 0.4f, hz * 0.9f, 0.25f, 0.01f, 0.2f, 0, 0.5f); return d; });
                case SfxKind.Gather: return Make("sfx_gather", 0.3f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.25f, 0.5f, 0.01f, 0.07f, 0.3f); Tone(d, r, 0.05f, 0.15f, 900f, 0.2f, 0.005f, 0.04f, 1); return d; });
                default: return Make("sfx_eat", 0.35f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.1f, 0.4f, 0.01f, 0.03f, 0.3f); NoiseBurst(d, r, rng, 0.15f, 0.12f, 0.35f, 0.01f, 0.03f, 0.3f); return d; });
            }
        }

        // ---------------- music ----------------

        /// <summary>
        /// One " babble" syllable for NPC speech: a 140 Hz glottal pulse (harmonic series) shaped by three vowel
        /// formants, with a small pitch fall. Played pitched per character while dialogue text appears.
        /// </summary>
        static AudioClip Syllable(string name, float f1, float f2, float f3)
        {
            return Make(name, 0.13f, (d, r, rng) =>
            {
                const float f0 = 140f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)r;
                    float hz = f0 * (1f - 0.12f * t / 0.13f);
                    float v = 0f;
                    for (int k = 1; k <= 26; k++)
                    {
                        float fk = k * hz;
                        float a = Formant(fk, f1, 90f) + 0.6f * Formant(fk, f2, 120f) + 0.25f * Formant(fk, f3, 160f);
                        v += Mathf.Sin(6.2831853f * fk * t) * a / Mathf.Sqrt(k);
                    }
                    float env = t < 0.012f ? t / 0.012f : Mathf.Exp(-(t - 0.012f) / 0.045f);
                    d[i] = v * env * 0.35f;
                }
                return d;
            });
        }

        static float Formant(float f, float centre, float width) { float x = (f - centre) / width; return Mathf.Exp(-x * x * 0.5f); }

        static readonly float[][] VowelFormants = { new[] { 750f, 1150f, 2500f }, new[] { 450f, 1800f, 2550f }, new[] { 300f, 2250f, 2950f }, new[] { 480f, 850f, 2450f }, new[] { 330f, 750f, 2350f } };

        /// <summary>A babble syllable in one chapter's accent (see <see cref="VoiceAccent"/>): pitch, length, fall, vowel brightness, breath and a consonant click differ per accent.</summary>
        public static AudioClip Voice(int accent, int vowel)
        {
            var a = VoiceAccent.Of(accent); vowel = Mathf.Clamp(vowel, 0, 4);
            float f1 = VowelFormants[vowel][0] * a.formantScale, f2 = VowelFormants[vowel][1] * a.formantScale, f3 = VowelFormants[vowel][2] * a.formantScale;
            return Make("sfx_voice_" + accent + "_" + vowel, a.seconds, (d, r, rng) =>
            {
                float f0 = a.f0, dur = a.seconds;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)r;
                    float hz = f0 * (1f - a.fall * t / dur) * (1f + a.vibrato * Mathf.Sin(6.2831853f * 6f * t));
                    float v = 0f;
                    for (int k = 1; k <= 26; k++)
                    {
                        float fk = k * hz;
                        float amp = Formant(fk, f1, 90f) + 0.6f * Formant(fk, f2, 120f) + 0.25f * Formant(fk, f3, 160f);
                        v += Mathf.Sin(6.2831853f * fk * t) * amp / Mathf.Sqrt(k);
                    }
                    float env = t < 0.012f ? t / 0.012f : Mathf.Exp(-(t - 0.012f) / (dur * 0.35f));
                    float breath = a.breath * Noise(rng) * env;
                    float click = t < 0.008f ? a.click * Noise(rng) * (1f - t / 0.008f) : 0f;
                    d[i] = (v * 0.35f + breath + click) * env;
                }
                // every accent and vowel to the same peak: the babble sits about 6 dB higher than it did (2026-10-28)
                float peak = 0f;
                for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                if (peak > 0f) for (int i = 0; i < d.Length; i++) d[i] *= 0.9f / peak;
                return d;
            });
        }

        /// <summary>
        /// Underground score, deliberately unlike the village pads: a beating low drone, sparse bell tones from a
        /// dark scale with echoes, falling water drips and (deeper floors) a slow heartbeat thump.
        /// </summary>
        static AudioClip Cave(string name, int root, int[] scale, float total, bool deep)
        {
            return Make(name, total, (d, r, rng) =>
            {
                float droneHz = NoteHz(root - 12);
                Tone(d, r, 0f, total, droneHz, 0.16f, 3f, 9999f, 0);
                Tone(d, r, 0f, total, droneHz * 1.0035f, 0.14f, 3f, 9999f, 0);
                Tone(d, r, 0f, total, droneHz * 1.5f, 0.06f, 5f, 9999f, 1);
                if (deep) Tone(d, r, 0f, total, droneHz * 1.059f, 0.05f, 8f, 9999f, 0);   // a semitone rub
                float t = 1.5f;
                while (t < total - 3f)
                {
                    int deg = scale[rng.Next(scale.Length)];
                    int midi = root + 12 + deg + (rng.NextDouble() < 0.3 ? 12 : 0);
                    float hz = NoteHz(midi), amp = 0.2f + (float)rng.NextDouble() * 0.08f;
                    for (int echo = 0; echo < 3; echo++)
                    {
                        float k = Mathf.Pow(0.42f, echo), te = t + echo * 0.55f;
                        Tone(d, r, te, 3.5f, hz, amp * k, 0.006f, 2.2f, 0);
                        Tone(d, r, te, 1.2f, hz * 2.76f, amp * 0.3f * k, 0.004f, 0.7f, 0);
                        Tone(d, r, te, 0.6f, hz * 5.4f, amp * 0.12f * k, 0.003f, 0.35f, 0);
                    }
                    t += (deep ? 3.6f : 2.8f) + (float)rng.NextDouble() * 2.6f;
                }
                for (int i = 0; i < 9; i++)
                {
                    float td = (float)rng.NextDouble() * (total - 1f);
                    float hz = 1400f + (float)rng.NextDouble() * 900f;
                    Tone(d, r, td, 0.12f, hz, 0.08f, 0.002f, 0.04f, 0, -3f);
                    Tone(d, r, td + 0.3f, 0.1f, hz * 0.9f, 0.025f, 0.002f, 0.04f, 0, -3f);
                }
                if (deep)
                    for (float h = 0.5f; h < total - 1f; h += 1.7f)
                    {
                        Tone(d, r, h, 0.35f, 52f, 0.32f, 0.01f, 0.12f, 0, -1.5f);
                        Tone(d, r, h + 0.28f, 0.3f, 48f, 0.22f, 0.01f, 0.1f, 0, -1.5f);
                    }
                int fade = Mathf.RoundToInt(1.5f * r);
                for (int i = 0; i < fade && i < d.Length; i++)
                {
                    float k = i / (float)fade; int tail = d.Length - fade + i;
                    d[tail] = d[tail] * (1f - k) + d[i] * k;
                }
                return d;
            });
        }

        /// <summary>Generative pad loop: a chord progression played by soft detuned voices with a slow pulse.</summary>
        public static AudioClip Music(MusicKind kind)
        {
            switch (kind)
            {
                case MusicKind.Title: return Pad("music_title", new[] { "57,60,64", "53,57,60", "55,59,62", "52,55,59" }, 5.5f, 0.28f, 0f, 1);
                case MusicKind.TownDay: return Pad("music_town", new[] { "60,64,67", "57,60,64", "53,57,60", "55,59,62" }, 4.2f, 0.3f, 0.12f, 1,
                    "72:1,76:1,79:2,76:1,72:1,69:2,65:1,69:1,72:2,74:1,72:1,71:2,67:1,71:1,74:2,72:1,71:1,67:2", 3);
                case MusicKind.TownDay2: return Pad("music_town2", new[] { "62,65,69", "58,62,65", "55,58,62", "57,60,64", "62,65,69", "60,64,67", "57,60,64", "57,61,64" }, 3.6f, 0.28f, 0.1f, 1,
                    "69:1.5,74:0.5,72:1,69:1,65:2,67:1,69:1,70:2,69:1,67:1,65:2,62:1,65:1,67:2,69:1,67:1,65:2,64:1,65:1,69:2,72:1,69:1,67:2,65:1,64:1,62:2,64:1,65:1,64:2,61:1,64:1", 0);
                // Chapter IX: Ashvale's day tune again, in C minor, half the pace: the same town, broken and empty
                case MusicKind.AshvaleRuined: return Pad("music_ashvale_ruined", new[] { "60,63,67", "56,60,63", "53,56,60", "55,59,62" }, 6.5f, 0.24f, 0f, 0,
                    "72:2,75:2,79:4,75:2,72:2,68:4,65:2,68:2,72:4,74:2,72:2,71:4,67:2,71:2,74:4,72:2,71:2,67:4", 3);
                // Chapter IX: the army in Ashvale's streets, the Traveller, her chains: drums under a hard minor line
                case MusicKind.Assault: return Pad("music_assault", new[] { "36,48,51,55", "32,44,48,51", "34,46,50,53", "31,43,47,50", "36,48,51,55", "39,51,55,58", "38,50,53,57", "31,43,47,50" }, 1.4f, 0.36f, 0.5f, 2,
                    "72:0.5,72:0.5,75:1,74:0.5,72:0.5,70:1,72:2,67:0.5,68:0.5,70:1,72:1,75:2,74:0.5,72:0.5,70:0.5,68:0.5,67:2,72:0.5,72:0.5,75:1,79:1,78:0.5,75:0.5,74:2,72:1,70:1,67:2", 3);
                // Chapter X: the camp a kilometre up, bright and quick; the camp at night, sparse; the low branches, dark
                // and close; the fire night and the fall, hard and fast
                case MusicKind.Canopy: return Pad("music_canopy", new[] { "62,66,69", "59,62,66", "55,59,62", "57,61,64", "62,66,69", "64,67,71", "55,59,62", "57,61,64" }, 3f, 0.24f, 0.25f, 1,
                    "74:1,76:1,78:2,76:1,74:1,71:2,69:1,71:1,74:2,76:2,78:1,81:1,78:2,76:1,74:1,73:2,74:4", 1);
                case MusicKind.CanopyNight: return Pad("music_canopy_night", new[] { "50,57,62,65", "46,53,58,62", "48,55,60,64", "45,52,57,61" }, 6f, 0.2f, 0.15f, 1,
                    "69:2,72:2,74:4,72:2,69:2,67:4,69:2,72:2,74:2,77:2,76:4,74:4,72:2,69:2,67:2,69:2,62:4,0:4", 3);
                case MusicKind.LowBranches: return Pad("music_low_branches", new[] { "40,47,52,55", "41,48,53,56", "40,47,52,55", "38,45,50,53", "36,43,48,52", "41,48,53,56", "40,47,52,55", "35,42,47,50" }, 4f, 0.26f, 0.35f, 2,
                    "64:2,65:2,64:4,0:2,67:1,65:1,64:4,62:2,64:2,0:4", 3);
                case MusicKind.TreeFall: return Pad("music_tree_fall", new[] { "38,50,53,57", "34,46,50,53", "36,48,52,55", "33,45,49,52", "38,50,53,57", "41,53,57,60", "40,52,55,59", "33,45,49,52", "34,46,50,53", "36,48,52,55", "38,50,53,57", "33,45,49,52", "31,43,46,50", "33,45,49,52", "34,46,50,53", "33,45,49,52" }, 1.2f, 0.38f, 0.55f, 2,
                    "74:0.5,74:0.5,77:1,76:0.5,74:0.5,72:1,74:2,69:0.5,70:0.5,72:1,74:1,77:2,76:0.5,74:0.5,73:0.5,70:0.5,69:2", 3);
                // Chapter XI (fallbacks under the recorded tracks): the night camp's quiet guitar; the missions, tense with a
                // ticking pulse, each its own (Nyx shadowy, Ezra fighting, Vaelor puzzle-like, the hero the sewer's dungeon
                // sound); the wardens' fight, full and heroic
                case MusicKind.JungleCamp: return Pad("music_jungle_camp", new[] { "52,59,64,67", "48,55,60,64", "50,57,62,65", "47,54,59,62" }, 5f, 0.18f, 0.12f, 1,
                    "71:2,72:1,71:1,67:4,69:2,71:2,72:4,71:2,69:2,67:4,0:4", 1);
                case MusicKind.MissionNyx: return Pad("music_mission_nyx", new[] { "45,52,57,60", "44,51,56,59", "45,52,57,60", "41,48,53,57", "43,50,55,59", "44,51,56,59", "41,48,53,57", "40,47,52,56" }, 2.4f, 0.22f, 0.45f, 1,
                    "69:1,0:1,72:0.5,71:0.5,69:2,0:2,68:1,0:1,69:0.5,71:0.5,72:2,0:2", 3);
                case MusicKind.MissionEzra: return Pad("music_mission_ezra", new[] { "38,50,53,57", "36,48,52,55", "34,46,50,53", "33,45,49,52", "38,50,53,57", "41,53,57,60", "40,52,55,59", "33,45,49,52", "34,46,50,53", "36,48,52,55", "38,50,53,57", "33,45,49,52", "31,43,46,50", "33,45,49,52", "34,46,50,53", "33,45,49,52" }, 1.2f, 0.36f, 0.6f, 2,
                    "74:0.5,74:0.5,74:1,77:1,76:0.5,74:0.5,72:1,74:2,69:1,72:1,74:2", 3);
                case MusicKind.MissionVaelor: return Pad("music_mission_vaelor", new[] { "50,57,62,66", "52,59,64,67", "47,54,59,62", "49,56,61,64", "50,57,62,66", "55,62,67,71", "54,61,66,69", "49,56,61,64" }, 2f, 0.22f, 0.4f, 1,
                    "74:0.5,78:0.5,81:0.5,78:0.5,76:0.5,79:0.5,83:0.5,79:0.5,74:0.5,78:0.5,81:1,0:1", 1);
                case MusicKind.MissionHero: return Pad("music_mission_hero", new[] { "40,47,52,55", "41,48,53,56", "38,45,50,53", "40,47,52,55", "36,43,48,52", "38,45,50,53", "41,48,53,56", "35,42,47,50" }, 2.6f, 0.26f, 0.45f, 2,
                    "64:1,0:1,65:1,64:1,0:2,62:1,0:1,64:2,0:2,67:1,65:1,64:2,0:2", 3);
                case MusicKind.Wardens: return Pad("music_wardens", new[] { "38,50,57,62", "41,53,57,60", "43,55,59,62", "45,57,61,64", "38,50,57,62", "46,58,62,65", "45,57,61,64", "45,57,61,64", "41,53,57,60", "43,55,59,62", "38,50,57,62", "45,57,61,64", "46,58,62,65", "43,55,59,62", "45,57,61,64", "38,50,57,62" }, 1.6f, 0.38f, 0.5f, 2,
                    "74:1,76:0.5,77:0.5,79:2,77:1,76:1,74:2,72:1,74:1,76:2,81:2,79:1,77:1,76:4", 3);
                // Chapter XII (synth fallbacks; the rendered tracks in Resources/Music replace them)
                case MusicKind.Keep: return Pad("music_keep", new[] { "38,45,50,57", "36,43,48,55", "34,41,46,53", "33,40,45,52", "38,45,50,57", "41,48,53,60", "40,47,52,59", "33,40,45,52" }, 2.8f, 0.3f, 0.35f, 2,
                    "62:2,64:1,65:1,64:2,62:2,60:2,62:4,0:2", 3);
                case MusicKind.KeepRising: return Pad("music_keep_rising", new[] { "38,45,50,57,62", "36,43,48,55,60", "34,41,46,53,58", "33,40,45,52,57", "38,45,50,57,62", "41,48,53,60,65", "43,50,55,62,67", "45,52,57,64,69" }, 2.2f, 0.34f, 0.45f, 2,
                    "69:1,67:1,65:1,64:1,65:2,67:2,69:2,72:2,70:2,69:4", 3);
                case MusicKind.KeepSummit: return Pad("music_keep_summit", new[] { "38,50,57,62", "41,53,60,65", "43,55,62,67", "45,57,64,69", "46,58,65,70", "45,57,64,69", "43,55,62,67", "45,57,61,64" }, 1.6f, 0.4f, 0.55f, 2,
                    "74:1,74:0.5,76:0.5,77:2,76:1,74:1,72:2,74:2,77:2,81:2,79:4", 3);
                case MusicKind.ShadowHost: return Pad("music_shadow_host", new[] { "38,45,50,53", "37,44,49,52", "38,45,50,53", "34,41,46,49", "36,43,48,51", "37,44,49,52", "34,41,46,49", "33,40,45,48" }, 1.4f, 0.4f, 0.65f, 2,
                    "62:1,0:1,61:1,62:1,0:2,65:1,64:1,62:2,0:2,58:2,57:2", 3);
                case MusicKind.Morwen: return Pad("music_morwen", new[] { "40,47,52,55", "41,48,53,56", "39,46,51,54", "40,47,52,55", "36,43,48,51", "38,45,50,53", "35,42,47,50", "36,43,48,51" }, 1.0f, 0.42f, 0.7f, 2,
                    "76:0.5,75:0.5,76:0.5,79:0.5,76:1,72:0.5,71:0.5,72:1,75:1,76:0.5,79:0.5,83:1,79:1", 3);
                case MusicKind.MorwenPast: return Pad("music_morwen_past", new[] { "52,55,59,64", "48,52,55,60", "50,53,57,62", "47,50,54,59" }, 5f, 0.18f, 0.1f, 1,
                    "76:3,75:1,76:2,79:2,76:4,0:4", 1);
                case MusicKind.EzraFarewell: return Pad("music_ezra_farewell", new[] { "45,52,57,60", "41,48,53,57", "43,50,55,59", "40,47,52,55" }, 5.5f, 0.2f, 0.1f, 1,
                    "69:3,67:1,65:2,64:2,62:4,64:2,65:2,64:4,0:4", 1);
                case MusicKind.Montage: return Pad("music_montage", new[] { "62,66,69", "59,62,66", "55,59,62", "57,61,64", "62,66,69", "64,67,71", "55,59,62", "57,61,64" }, 3.4f, 0.3f, 0.2f, 1,
                    "74:1,76:1,78:2,76:1,74:1,71:2,69:1,71:1,74:2,76:2,78:1,81:1,78:2,76:1,74:1,73:2,74:4", 1);
                case MusicKind.Cemetery: return Pad("music_cemetery", new[] { "50,57,62,65", "46,53,58,62", "48,55,60,64", "45,52,57,60" }, 5f, 0.18f, 0.05f, 0,
                    "74:2,72:2,70:2,69:2,67:4,69:2,70:2,69:4,0:4", 1);
                case MusicKind.FinalTheme: return Pad("music_final_theme", new[] { "57,60,64", "53,57,60", "55,59,62", "52,55,59", "57,60,64", "53,57,60", "55,59,62", "52,55,59" }, 5.5f, 0.3f, 0.1f, 1,
                    "76:2,72:1,74:1,77:2,72:2,74:2,71:1,74:1,76:4,81:2,79:1,76:1,77:2,76:1,72:1,74:3,71:1,72:4", 1);
                case MusicKind.TownNight: return Pad("music_night", new[] { "57,60,64", "52,55,59", "53,57,60", "55,59,62" }, 6f, 0.22f, 0f, 0);
                case MusicKind.Cave: return Cave("music_cave2", 50, new[] { 0, 1, 3, 5, 7, 8, 10 }, 36f, false);
                case MusicKind.CaveDeep: return Cave("music_cave_deep2", 45, new[] { 0, 1, 3, 6, 7, 8, 11 }, 40f, true);
                case MusicKind.Boss: return Pad("music_boss", new[] { "50,53,56", "49,52,56", "50,53,56", "51,54,57" }, 2.2f, 0.34f, 0.3f, 2);
                // Chapter II, the Sunscar: the "hijaz" scale (D Eb F# G A Bb C) instead of Ashvale's plain major and minor
                case MusicKind.TitleDesert: return Pad("music_title_desert", new[] { "50,54,57", "51,55,58", "48,51,55", "50,54,57", "55,58,62", "51,55,58" }, 5.5f, 0.26f, 0f, 1,
                    "74:2,75:2,78:4,0:4,79:2,78:2,75:4,74:4,0:4,81:2,79:2,78:2,75:2,74:8,0:8", 0);
                case MusicKind.DesertDay: return Pad("music_desert_day", new[] { "50,54,57", "51,55,58", "48,51,55", "50,54,57", "55,58,62", "51,55,58", "48,51,55", "50,54,57" }, 3.8f, 0.27f, 0.14f, 1,
                    "74:1,75:1,78:2,79:1,78:1,75:2,74:1,72:1,70:2,72:1,74:1,75:2,74:4,78:1,79:1,81:2,82:1,81:1,79:2,78:1,75:1,74:2,72:1,74:1,75:4,0:4,81:1,82:1,84:2,82:1,81:1,79:2,78:1,79:1,81:2,79:1,78:1,75:4,74:4", 3);
                case MusicKind.DesertNight: return Pad("music_desert_night", new[] { "50,54,57", "51,55,58", "50,54,57", "46,50,53" }, 6.5f, 0.2f, 0f, 0,
                    "74:4,0:4,75:2,74:2,0:8,78:3,75:1,74:4,0:8", 0);
                case MusicKind.Temple: return Cave("music_temple", 50, new[] { 0, 1, 4, 5, 7, 8, 10 }, 38f, false);
                case MusicKind.Canyon: return Cave("music_canyon", 45, new[] { 0, 2, 3, 5, 7, 8, 10 }, 42f, true);
                case MusicKind.DesertBoss: return Pad("music_desert_boss", new[] { "50,54,57", "51,55,58", "50,54,57", "48,51,55" }, 2f, 0.34f, 0.32f, 2,
                    "74:1,75:1,78:1,75:1,74:2,72:2,74:1,75:1,78:1,79:1,78:2,75:2", 3);
                // the fall of Sunwell: driving, breathless, low drone under a racing hijaz line
                case MusicKind.Siege: return Pad("music_siege", new[] { "38,50,54,57", "39,51,55,58", "38,50,54,57", "36,48,51,55", "38,50,54,57", "43,55,58,62", "39,51,55,58", "38,50,54,57" }, 1.6f, 0.36f, 0.4f, 2,
                    "74:0.5,75:0.5,78:0.5,79:0.5,78:1,75:1,74:0.5,75:0.5,74:0.5,72:0.5,70:2,74:0.5,75:0.5,78:0.5,81:0.5,82:1,81:1,79:0.5,78:0.5,75:0.5,74:0.5,75:2,82:0.5,81:0.5,79:0.5,78:0.5,79:1,78:1,75:0.5,74:0.5,72:0.5,70:0.5,74:2", 3);
                // the long walk to the coast: wide, tired, hopeful
                case MusicKind.Crossing: return Pad("music_crossing", new[] { "50,57,62", "48,55,60", "46,53,58", "45,52,57", "50,57,62", "55,58,62", "53,57,60", "57,61,64" }, 4.5f, 0.24f, 0.05f, 1,
                    "74:3,72:1,70:2,69:2,67:4,0:2,69:1,70:1,72:3,74:1,75:2,74:2,72:4,0:4,77:2,76:2,74:4,72:2,70:2,69:6,0:2", 0);
                // Chapter III, Saltreach: an empty harbour. Slow A minor / dorian pads, a lonely line with long silences
                case MusicKind.CoastDay: return Pad("music_coast_day", new[] { "45,52,57,60", "41,53,57,60", "48,52,55,60", "43,55,59,62", "45,52,57,60", "41,53,57,62", "40,52,55,59", "45,52,57,64" }, 5.2f, 0.22f, 0f, 0,
                    "76:3,74:1,72:4,0:4,69:2,71:2,72:2,74:2,72:6,0:6,79:2,77:2,76:4,74:2,72:2,71:4,0:4,69:8,0:8", 1);
                case MusicKind.CoastNight: return Pad("music_coast_night", new[] { "45,52,57", "46,53,58", "45,52,57", "41,48,53", "45,52,57", "40,47,52" }, 7f, 0.19f, 0f, 0,
                    "69:4,0:6,70:2,69:2,0:10,72:3,70:1,69:4,0:8,64:6,0:10", 0);
                case MusicKind.TitleCoast: return Pad("music_title_coast", new[] { "45,52,57,60", "41,53,57,60", "48,52,55,60", "40,52,55,59" }, 6f, 0.24f, 0f, 1,
                    "76:4,74:2,72:2,69:8,0:8,72:2,74:2,76:4,79:4,77:2,76:2,74:8,0:8", 1);
                // Chapter III, the crossing: a lilting D-major shanty under sail; a hush at night; and the fight with the drowned and the deep
                case MusicKind.Voyage: return Pad("music_voyage", new[] { "50,54,57", "55,59,62", "57,61,64", "50,54,57", "47,50,54", "55,59,62", "57,61,64", "50,54,57" }, 3.0f, 0.24f, 0.1f, 1,
                    "74:1,76:1,78:2,76:1,74:1,71:2,74:1,76:1,78:1,81:1,79:2,78:2,76:1,74:1,73:1,74:1,76:2,74:2,0:2,78:1,79:1,81:2,79:1,78:1,76:2,74:1,76:1,78:1,76:1,74:2,73:2,74:4,0:4", 3);
                case MusicKind.VoyageNight: return Pad("music_voyage_night", new[] { "50,57,62", "46,53,58", "48,55,60", "45,52,57" }, 6.5f, 0.18f, 0f, 0,
                    "69:4,0:4,70:2,69:2,0:8,74:3,72:1,70:4,0:8", 0);
                case MusicKind.VoyageBattle: return Pad("music_voyage_battle", new[] { "38,50,53,57", "34,46,50,53", "36,48,52,55", "33,45,49,52", "38,50,53,57", "34,46,50,53", "31,43,46,50", "33,45,49,52" }, 1.5f, 0.34f, 0.4f, 2,
                    "74:0.5,73:0.5,74:0.5,76:0.5,77:1,76:1,74:0.5,72:0.5,70:0.5,69:0.5,70:2,74:0.5,76:0.5,77:0.5,79:0.5,81:1,79:1,77:0.5,76:0.5,74:0.5,73:0.5,74:2,81:0.5,79:0.5,77:0.5,76:0.5,77:1,76:1,74:0.5,73:0.5,70:0.5,69:0.5,73:2", 3);
                case MusicKind.Kraken: return Pad("music_kraken", new[] { "26,38,50,53,56", "25,37,49,52,56", "26,38,50,53,57", "28,40,52,55,58" }, 1.3f, 0.38f, 0.48f, 2,
                    "74:0.5,75:0.5,74:0.5,71:0.5,68:1,71:1,74:0.5,75:0.5,77:0.5,80:0.5,79:2,77:0.5,75:0.5,74:0.5,71:0.5,74:0.5,75:0.5,68:2", 2);
                // Chapter IV, the ghost galleon: a cold drone, dissonant pads, an out-of-tune music box and a far-off wail
                case MusicKind.GhostShip: return Ghost("music_ghost_ship");
                // Chapter V, Vellmark: a big city in G major — a brisk market tune by day, a hushed lamp-lit walk at night,
                // and for the title a stately processional with a bell-like lead
                case MusicKind.VellmarkDay: return Pad("music_vellmark_day", new[] { "43,50,55,59", "48,52,55,60", "50,54,57,62", "43,50,55,59", "40,47,52,55", "48,52,55,60", "50,54,57,62", "43,50,55,59" }, 2.8f, 0.24f, 0.12f, 1,
                    "79:1,78:1,79:1,81:1,83:2,81:1,79:1,78:1,76:1,78:2,79:2,74:1,76:1,78:1,79:1,81:2,79:1,78:1,76:1,74:1,76:2,74:2,0:2,83:1,81:1,79:1,78:1,79:2,81:1,83:1,86:1,84:1,83:1,81:1,79:2,78:2,79:4,0:4", 3);
                case MusicKind.VellmarkNight: return Pad("music_vellmark_night", new[] { "43,50,55,59", "40,47,52,55", "45,52,57,60", "38,45,50,54", "43,50,55,59", "41,48,53,57" }, 7f, 0.18f, 0f, 0,
                    "71:4,0:6,74:2,71:2,0:10,79:3,78:1,76:4,0:8,74:4,71:2,0:10,67:6,0:10", 0);
                // Vellmark's districts, each its own air (the city crossfades between them as you walk):
                // the Harbour a rolling 6/8 shanty in D; the Guild Quarter a bold A-major march; Crown Hill a slow,
                // courtly minuet in F; the Lantern Gardens an unhurried pastoral in C with a flute; Lowtown a plain
                // A-minor folk song; the Rookery sparse, plucked and wary in E minor
                case MusicKind.VmHarbour: return Pad("music_vm_harbour", new[] { "50,54,57", "55,59,62", "50,54,57", "45,49,52", "50,54,57", "55,59,62", "45,49,52", "50,54,57" }, 2.6f, 0.24f, 0.15f, 1,
                    "74:1.5,73:0.5,74:1,76:1.5,78:0.5,76:1,74:3,71:1.5,73:0.5,74:1,76:3,78:1.5,79:0.5,81:1,79:1.5,78:0.5,76:1,74:1.5,73:0.5,71:1,69:3,0:3", 3);
                case MusicKind.VmGuild: return Pad("music_vm_guild", new[] { "45,52,57,61", "50,57,62,66", "52,59,64,68", "45,52,57,61", "42,49,54,57", "50,57,62,66", "52,59,64,68", "45,52,57,61" }, 2.2f, 0.28f, 0.35f, 2,
                    "69:1,73:1,76:2,76:0.5,78:0.5,76:1,73:2,74:1,78:1,81:2,80:1,78:1,76:4,0:1,76:1,78:1,80:1,81:2,83:1,81:1,80:1,78:1,76:2,73:2,69:4,0:2", 3);
                case MusicKind.VmCrownHill: return Pad("music_vm_crownhill", new[] { "41,48,53,57", "46,53,58,62", "48,55,60,64", "41,48,53,57", "38,45,50,57", "46,53,58,62", "48,52,55,60", "41,48,53,57" }, 3.6f, 0.2f, 0.05f, 1,
                    "77:2,76:1,74:1,72:2,74:1,76:1,77:2,79:2,81:4,0:2,79:1,77:1,76:2,74:1,72:1,70:2,72:2,69:4,0:4", 1);
                // Chapter 0, the homestead: a slow folk air in G over open chords (the quiet life), a hushed night, and the
                // title's version of it when the save is still at home
                case MusicKind.HomesteadDay: return Pad("music_homestead_day", new[] { "43,50,55,59", "40,47,52,55", "36,43,48,52", "38,45,50,54" }, 5f, 0.17f, 0.05f, 0,
                    "67:2,71:1,74:1,72:2,71:2,69:4,0:2,67:2,69:1,71:1,72:2,74:2,71:4,0:6", 0);
                // Chapter IX, the base at home: eight slow chords in D, a sparse melody with long rests (no repeated plucks)
                case MusicKind.HomeBase: return Pad("music_home_base", new[] { "50,57,62,66", "47,54,59,62", "43,50,55,59", "45,52,57,61", "50,57,62,66", "42,49,54,57", "43,50,55,59", "45,52,57,61" }, 7f, 0.15f, 0f, 0,
                    "74:4,0:2,73:1,71:1,69:4,0:4,66:3,67:1,69:4,0:2,71:2,69:4", 0);
                case MusicKind.HomeBaseNight: return Pad("music_home_base_night", new[] { "43,50,55,59", "45,52,57,61", "47,54,59,62", "43,50,55,59", "40,47,52,55", "45,52,57,61", "43,50,55,59", "50,57,62,66" }, 8f, 0.12f, 0f, 0,
                    "69:8,0:8,66:6,0:2,62:8", 0);
                case MusicKind.HomesteadNight: return Pad("music_homestead_night", new[] { "40,47,52,55", "36,43,48,52", "43,50,55,59", "38,45,50,54" }, 6.5f, 0.14f, 0f, 0,
                    "64:3,0:3,67:2,66:2,64:6,0:8", 0);
                // Chapter VI, the Pit: recorded with real instruments (Tools/render_dark_music.py); these are the fallbacks —
                // the cave score in C, deeper and sparser at the Bottom, and a driving C-minor pulse for the escape
                case MusicKind.Pit: return Cave("music_pit", 48, new[] { 0, 2, 3, 5, 7, 8, 10 }, 40f, false);
                case MusicKind.PitBottom: return Cave("music_pit_bottom", 43, new[] { 0, 1, 3, 7, 8 }, 44f, true);
                // the zones' own tracks are recorded; with no file, the shaft's (and the Bottom's) fallback
                case MusicKind.PitFloor0: case MusicKind.PitLedge: case MusicKind.PitDrip: case MusicKind.PitRot: case MusicKind.PitHungry: return Music(MusicKind.Pit);
                case MusicKind.PitBelow: return Music(MusicKind.PitBottom);
                case MusicKind.PitEscape: return Pad("music_pit_escape", new[] { "36,48,51,55", "32,44,48,51", "34,46,50,53", "31,43,47,50" }, 1.8f, 0.36f, 0.45f, 2,
                    "72:1,75:0.5,79:0.5,80:1,79:1,77:0.5,75:0.5,74:1,72:2,79:0.5,80:0.5,82:1,84:1,82:0.5,80:0.5,79:1,77:1,79:2", 3);
                // Chapter VII, the Wildwood: recorded (Tools/render_dark_music.py, forest()); these are the fallbacks
                case MusicKind.Wildwood: return Cave("music_wildwood", 52, new[] { 0, 2, 3, 5, 7, 8, 10 }, 50.5f, false);
                // Chapter VIII, the Greyspine: recorded (Tools/render_dark_music.py, mountains()); these are the fallbacks
                case MusicKind.Greyspine: return Pad("music_greyspine", new[] { "38,50,57,62,66", "40,52,59,64,68", "43,55,62,66,69", "45,50,57,64,69" }, 8.5f, 0.15f, 0f, 0,
                    "74:3,76:1,78:2,81:2,79:4,0:4,78:2,76:2,74:3,73:1,74:6,0:6", 0);
                case MusicKind.GreyspineNight: return Pad("music_greyspine_night", new[] { "38,50,57,62,66", "47,54,59,62,66", "43,55,62,67,71", "45,52,57,61,64" }, 9f, 0.12f, 0f, 0);
                case MusicKind.WildwoodTense: return Pad("music_wildwood_tense", new[] { "40,52,55,59", "36,52,55,60", "45,52,57,60", "47,51,54,59" }, 3.2f, 0.3f, 0.3f, 2,
                    "64:2,67:1,66:1,64:2,62:2,59:4,0:4,60:2,59:1,57:1,59:3,55:1,54:4,0:4", 2);
                case MusicKind.WildwoodHunt: return Pad("music_wildwood_hunt", new[] { "40,52,55,59", "36,52,55,60", "45,52,57,60", "47,51,54,59" }, 1.6f, 0.36f, 0.45f, 2,
                    "64:1,67:0.5,66:0.5,64:1,62:1,59:2,60:1,59:0.5,57:0.5,59:1.5,55:0.5,54:2", 3);
                case MusicKind.TitleHomestead: return Pad("music_title_homestead", new[] { "43,50,55,59", "40,47,52,55", "36,43,48,52", "38,45,50,54" }, 6f, 0.2f, 0f, 1,
                    "74:3,72:1,71:2,67:2,69:4,0:4,71:2,72:2,74:4,0:8", 0);
                case MusicKind.VmGardens: return Pad("music_vm_gardens", new[] { "48,55,60,64", "45,52,57,60", "41,48,53,57", "43,50,55,59" }, 5.5f, 0.18f, 0f, 0,
                    "79:3,76:1,77:2,79:2,0:2,81:2,79:2,76:4,0:6,72:2,74:2,76:3,74:1,72:4,0:8", 0);
                case MusicKind.VmLowtown: return Pad("music_vm_lowtown", new[] { "45,52,57,60", "41,48,53,57", "43,50,55,59", "40,47,52,56", "45,52,57,60", "38,45,50,53", "40,47,52,56", "45,52,57,60" }, 3.4f, 0.21f, 0.08f, 1,
                    "69:2,72:1,74:1,76:2,74:1,72:1,71:2,69:2,0:2,76:2,77:1,76:1,74:2,72:1,71:1,69:4,0:4", 0);
                case MusicKind.VmRookery: return Pad("music_vm_rookery", new[] { "40,47,52,55", "40,46,52,55", "36,43,48,52", "35,42,47,51" }, 4.5f, 0.17f, 0.3f, 2,
                    "64:0.5,0:1.5,67:0.5,0:1.5,66:0.5,0:0.5,64:0.5,0:2.5,71:0.5,0:1.5,70:0.5,0:0.5,67:1,0:4,64:0.5,63:0.5,64:1,0:6", 2);
                // Vellmark's rooms, each kind of building its own air: the inns a warm jig in G (fiddle, accordion); the
                // Grand Hotel a genteel F-major waltz (piano over strings); the flophouse a tired, sparse A minor; the
                // cathedral slow D-minor chant (organ, choir); the city hall and the magistracy a stately B-flat (horn);
                // the smithy and the warehouses a working E-minor beat; the Guild's hall a busy, friendly A major
                case MusicKind.VmInn: return Pad("music_vm_inn", new[] { "43,50,55,59", "48,52,55,60", "50,54,57,62", "43,50,55,59", "40,47,52,55", "48,52,55,60", "50,54,57,62", "43,50,55,59" }, 2.4f, 0.22f, 0.2f, 1,
                    "67:1,71:1,74:1,72:1,71:1,69:1,67:2,69:1,71:1,72:1,74:1,76:2,74:2,72:1,71:1,69:1,67:1,66:1,67:1,69:2,71:1,69:1,67:1,66:1,67:4", 3);
                case MusicKind.VmHotel: return Pad("music_vm_hotel", new[] { "41,48,53,57", "38,45,50,53", "46,53,58,62", "48,55,60,64", "41,48,53,57", "45,52,57,60", "46,53,58,62", "48,52,55,60" }, 3f, 0.18f, 0.1f, 0,
                    "72:2,76:1,77:1,79:2,77:2,76:3,74:1,72:4,0:2,74:2,76:2,77:2,79:2,81:4,79:2,77:2,76:4,0:4", 1);
                case MusicKind.VmFlophouse: return Pad("music_vm_flophouse", new[] { "45,52,57,60", "38,45,50,53", "40,47,52,56", "45,52,57,60" }, 5f, 0.14f, 0f, 0,
                    "69:2,0:2,72:1,71:1,69:2,68:2,0:4,64:2,65:1,64:1,62:2,64:6,0:6", 0);
                case MusicKind.VmCathedral: return Pad("music_vm_cathedral", new[] { "38,50,57,62", "43,50,55,59", "41,48,53,57", "45,52,57,61" }, 7f, 0.2f, 0f, 0,
                    "74:4,72:2,74:2,76:4,74:4,0:4,69:4,71:2,72:2,74:8,0:8", 0);
                case MusicKind.VmHall: return Pad("music_vm_hall", new[] { "46,53,58,62", "51,58,63,67", "53,60,65,69", "46,53,58,62", "43,50,55,58", "51,58,63,67", "53,57,60,65", "46,53,58,62" }, 3.6f, 0.2f, 0.1f, 1,
                    "70:2,74:1,77:1,75:2,74:2,72:3,70:1,69:4,0:2,74:2,75:2,77:2,79:2,77:2,75:2,74:4,72:4,70:4,0:4", 1);
                case MusicKind.VmWorks: return Pad("music_vm_works", new[] { "40,47,52,55", "36,43,48,52", "38,45,50,54", "40,47,52,55", "45,52,57,60", "36,43,48,52", "35,42,47,51", "40,47,52,55" }, 2.2f, 0.22f, 0.4f, 2,
                    "64:1,0:1,64:1,67:1,66:2,64:2,62:1,0:1,62:1,66:1,64:4,0:4,69:1,0:1,69:1,72:1,71:2,69:2,67:1,66:1,64:1,63:1,64:4,0:4", 2);
                case MusicKind.VmGuildHall: return Pad("music_vm_guildhall", new[] { "45,52,57,61", "50,57,62,66", "52,59,64,68", "45,52,57,61", "42,49,54,57", "50,57,62,66", "52,59,64,68", "45,52,57,61" }, 3f, 0.2f, 0.15f, 1,
                    "69:1,71:1,73:2,76:2,74:1,73:1,71:2,69:2,0:2,73:1,74:1,76:2,78:2,76:1,74:1,73:2,71:2,69:4,0:4", 1);
                case MusicKind.TitleVellmark: return Pad("music_title_vellmark", new[] { "43,50,55,59,62", "48,52,55,60", "40,47,52,55,59", "50,54,57,62", "43,50,55,59,62", "45,52,57,60", "38,45,50,54,57", "43,50,55,59,62" }, 5f, 0.25f, 0f, 1,
                    "79:4,81:2,83:2,86:6,0:2,83:2,81:2,79:4,78:4,0:4,74:2,76:2,78:2,79:2,81:4,79:2,78:2,76:4,74:4,0:4,79:2,83:2,86:4,84:2,83:2,81:4,79:8", 1);
                default: return null;
            }
        }

        /// <summary>Spooky: a beating low drone under slow, sour chords; a music box a little out of tune picking out a
        /// D-minor tune with long silences; now and then something wails, far off, sliding down.</summary>
        static AudioClip Ghost(string name)
        {
            const float total = 64f;
            return Make(name, total, (d, r, rng) =>
            {
                // the drone: D, a hair out of tune with itself (slow beating), and a minor second rubbing above it
                Tone(d, r, 0f, total, NoteHz(38), 0.15f, 4f, 9999f, 0);
                Tone(d, r, 0f, total, NoteHz(38) * 1.006f, 0.13f, 4f, 9999f, 0);
                Tone(d, r, 0f, total, NoteHz(39), 0.035f, 10f, 9999f, 0);
                Tone(d, r, 0f, total, NoteHz(44) * 0.998f, 0.03f, 12f, 9999f, 1);   // the tritone, barely there
                // slow, sour chords (8 s each): D minor with a flat 9, a diminished slide, a dark Bb, an A with no third
                string[] chords = { "50,53,57,63", "49,52,55,58", "46,50,53,57", "45,52,57,58", "50,53,56,60", "48,51,54,57", "46,49,53,58", "45,51,57,61" };
                for (int c = 0; c < chords.Length; c++)
                {
                    float st = c * 8f;
                    foreach (var ns in chords[c].Split(','))
                    {
                        float hz = NoteHz(int.Parse(ns));
                        Tone(d, r, st, 10.5f, hz, 0.06f, 3.5f, 5f, 1);
                        Tone(d, r, st, 10.5f, hz * 1.0045f, 0.05f, 4f, 5f, 0);
                    }
                }
                // the music box: high bell notes, sparse, a few of them flat
                string tune = "74:2,77:1,76:1,74:2,0:3,73:2,74:1,70:4,0:6,69:2,70:1,73:1,74:3,0:5,81:1,80:1,77:2,76:1,74:3,0:8,70:1,69:1,66:2,0:2,67:3,0:9";
                float beat = 0.62f, t = 2f;
                var notes = tune.Split(',');
                int idx = 0;
                while (t < total - 2f)
                {
                    var part = notes[idx % notes.Length].Split(':'); idx++;
                    int midi = int.Parse(part[0]); float len = float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture) * beat;
                    if (midi > 0)
                    {
                        float hz = NoteHz(midi) * (idx % 5 == 3 ? 0.985f : 1f);   // the old box is going out of tune
                        Tone(d, r, t, 2.8f, hz, 0.16f, 0.004f, 1.6f, 0);
                        Tone(d, r, t, 1.2f, hz * 2.0f, 0.05f, 0.003f, 0.6f, 0);
                        Tone(d, r, t, 0.5f, hz * 4.1f, 0.025f, 0.002f, 0.25f, 0);
                        Tone(d, r, t + 0.48f, 2.2f, hz, 0.045f, 0.004f, 1.2f, 0);   // the echo off the fog
                    }
                    t += len;
                }
                // far-off wails: a voice-like slide, down and away
                foreach (float w in new[] { 13f, 41f })
                {
                    Tone(d, r, w, 5.5f, NoteHz(81), 0.05f, 1.6f, 2.5f, 0, -0.22f);
                    Tone(d, r, w + 0.2f, 5.2f, NoteHz(81) * 1.01f, 0.03f, 1.8f, 2.5f, 1, -0.22f);
                }
                // a deep thump now and then, like something knocking on the hull from below
                foreach (float k in new[] { 22f, 23.1f, 54f })
                    Tone(d, r, k, 0.6f, 46f, 0.3f, 0.01f, 0.25f, 0, -1.2f);
                int fade = Mathf.RoundToInt(2f * r);
                for (int i = 0; i < fade && i < d.Length; i++)
                {
                    float kf = i / (float)fade; int tail = d.Length - fade + i;
                    d[tail] = d[tail] * (1f - kf) + d[i] * kf;
                }
                return d;
            });
        }

        static AudioClip Pad(string name, string[] chords, float secondsPerChord, float amp, float pulse, int shape, string melody = null, int leadShape = 0)
        {
            float total = chords.Length * secondsPerChord;
            return Make(name, total, (d, r, rng) =>
            {
                if (!string.IsNullOrEmpty(melody))
                {
                    // lead line: "midi:beats,..." (midi 0 = rest), one beat = a quarter of a chord; loops over the whole track
                    float beat = secondsPerChord / 4f, t = 0f;
                    var notes = melody.Split(',');
                    int idx = 0;
                    while (t < total - 0.05f)
                    {
                        var parts = notes[idx % notes.Length].Split(':'); idx++;
                        int midi = int.Parse(parts[0]); float len = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) * beat;
                        if (midi > 0)
                        {
                            float hz = NoteHz(midi);
                            Tone(d, r, t, len * 0.95f, hz, amp * 0.5f, 0.04f, len * 0.5f, leadShape);
                            Tone(d, r, t, len * 0.95f, hz * 1.004f, amp * 0.18f, 0.06f, len * 0.5f, leadShape);
                            // gentle echo
                            Tone(d, r, t + beat * 0.75f, len * 0.8f, hz, amp * 0.14f, 0.05f, len * 0.4f, leadShape);
                        }
                        t += len;
                    }
                }
                for (int c = 0; c < chords.Length; c++)
                {
                    var notes = chords[c].Split(',');
                    float start = c * secondsPerChord;
                    foreach (var ns in notes)
                    {
                        int midi = int.Parse(ns);
                        float hz = NoteHz(midi);
                        // three slightly detuned voices, slow attack, long sustain that overlaps the next chord
                        Tone(d, r, start, secondsPerChord * 1.3f, hz, amp * 0.35f, secondsPerChord * 0.35f, secondsPerChord * 0.6f, shape);
                        Tone(d, r, start, secondsPerChord * 1.3f, hz * 1.003f, amp * 0.3f, secondsPerChord * 0.4f, secondsPerChord * 0.6f, shape == 2 ? 1 : shape);
                        Tone(d, r, start, secondsPerChord * 1.3f, hz * 0.5f, amp * 0.25f, secondsPerChord * 0.3f, secondsPerChord * 0.7f, 0);
                    }
                    if (pulse > 0f)
                    {
                        int rootMidi = int.Parse(notes[0]) - 12;
                        float beat = secondsPerChord / 4f;
                        for (int b = 0; b < 4; b++)
                            Tone(d, r, start + b * beat, beat * 0.9f, NoteHz(rootMidi), amp * pulse * (b == 0 ? 1f : 0.6f), 0.01f, beat * 0.25f, 1);
                    }
                }
                // loop seam: fade the tail into the head
                int fade = Mathf.RoundToInt(0.8f * r);
                for (int i = 0; i < fade && i < d.Length; i++)
                {
                    float k = i / (float)fade;
                    int tail = d.Length - fade + i;
                    float mixed = d[tail] * (1f - k) + d[i] * k;
                    d[tail] = mixed;
                }
                return d;
            });
        }

        // ---------------- ambience ----------------

        public static AudioClip Ambience(AmbienceKind kind)
        {
            switch (kind)
            {
                // the Wildwood's own beds are recordings; the synth falls back to the village's birds and the night's crickets
                case AmbienceKind.Forest: return Ambience(AmbienceKind.Village);
                case AmbienceKind.ForestNight: return Ambience(AmbienceKind.Night);
                case AmbienceKind.Village:
                    return Make("amb_village", 16f, (d, r, rng) =>
                    {
                        // wind bed + bird chirps
                        float y = 0f, lfo = 0f;
                        for (int i = 0; i < d.Length; i++) { lfo += 0.00004f; y += (Noise(rng) - y) * 0.02f; d[i] = y * (0.32f + 0.16f * Mathf.Sin(lfo)); }
                        for (int k = 0; k < 14; k++)
                        {
                            float t = (float)rng.NextDouble() * 15f;
                            float hz = 2200f + (float)rng.NextDouble() * 1800f;
                            int n = 2 + rng.Next(3);
                            for (int j = 0; j < n; j++) Tone(d, r, t + j * 0.11f, 0.09f, hz * (1f + 0.08f * j), 0.12f, 0.01f, 0.03f, 0, 3f);
                        }
                        return d;
                    });
                case AmbienceKind.Night:
                    return Make("amb_night", 12f, (d, r, rng) =>
                    {
                        float y = 0f;
                        for (int i = 0; i < d.Length; i++) { y += (Noise(rng) - y) * 0.015f; d[i] = y * 0.28f; }
                        // crickets: fast chirp trains
                        for (int k = 0; k < 10; k++)
                        {
                            float t = (float)rng.NextDouble() * 11f;
                            for (int j = 0; j < 8; j++) Tone(d, r, t + j * 0.07f, 0.03f, 4200f, 0.06f, 0.005f, 0.01f);
                        }
                        return d;
                    });
                case AmbienceKind.Sea:
                case AmbienceKind.SeaNight:
                case AmbienceKind.SeaVoyage:
                    return Make(kind == AmbienceKind.Sea ? "amb_sea" : kind == AmbienceKind.SeaNight ? "amb_sea_night" : "amb_sea_voyage", 24f, (d, r, rng) =>
                    {
                        // the swell: low rushing noise rising and falling every six seconds, a brighter wash on each crest
                        float lo = 0f, hi = 0f;
                        bool voyage = kind == AmbienceKind.SeaVoyage;
                        for (int i = 0; i < d.Length; i++)
                        {
                            float t = i / (float)r;
                            float sw = Mathf.Sin(t * Mathf.PI * 2f / 6f); sw *= sw;
                            float n = Noise(rng);
                            lo += (n - lo) * 0.02f; hi += (n - hi) * 0.25f;
                            float wash = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f / 6f - 0.6f)), 6f);
                            d[i] = lo * (0.5f + 0.9f * sw) * (voyage ? 1.3f : 1f) + hi * 0.06f * wash + (voyage ? hi * 0.03f : 0f);
                        }
                        if (kind == AmbienceKind.SeaVoyage)   // gulls only out at sea, around the ship
                            for (int k = 0; k < (voyage ? 7 : 4); k++)
                            {
                                // gulls: a falling "kee-ow", sometimes twice
                                float t = 0.5f + (float)rng.NextDouble() * 22f, hz = 1500f + (float)rng.NextDouble() * 500f;
                                int n = 1 + rng.Next(2);
                                for (int j = 0; j < n; j++)
                                {
                                    Tone(d, r, t + j * 0.42f, 0.1f, hz * 1.15f, 0.05f, 0.01f, 0.05f, 3, -0.5f);
                                    Tone(d, r, t + j * 0.42f + 0.1f, 0.32f, hz, 0.07f, 0.02f, 0.18f, 3, -1.4f);
                                }
                            }
                        return d;
                    });
                case AmbienceKind.Pit: return Ambience(AmbienceKind.Cave);   // (the recording is the real bed: Resources/Audio/Ambience/Pit)
                case AmbienceKind.DesertWind:
                    return Make("amb_desert_wind", 20f, (d, r, rng) =>
                    {
                        // open-desert wind: a low rushing bed that swells in slow gusts, a thin hiss of blown sand on each
                        float lo = 0f, hi = 0f;
                        for (int i = 0; i < d.Length; i++)
                        {
                            float t = i / (float)r;
                            float gust = 0.55f + 0.45f * Mathf.Sin(t * 0.7f) * Mathf.Sin(t * 0.23f + 1f);
                            float n = Noise(rng);
                            lo += (n - lo) * (0.01f + 0.015f * gust); hi += (n - hi) * 0.3f;
                            d[i] = lo * 1.4f * gust + hi * 0.035f * gust * gust;
                        }
                        return d;
                    });
                // the towns' people are recordings; the synth falls back to a low murmur (brown noise, slowly swelling)
                case AmbienceKind.Crowd: case AmbienceKind.Tavern:
                    return Make("amb_murmur", 12f, (d, r, rng) =>
                    {
                        float y = 0f, lfo = 0f;
                        for (int i = 0; i < d.Length; i++) { lfo += 0.00011f; y += (Noise(rng) - y) * 0.035f; d[i] = y * (0.22f + 0.1f * Mathf.Sin(lfo) * Mathf.Sin(lfo * 2.3f)); }
                        return d;
                    });
                case AmbienceKind.Jungle:
                    return Make("amb_jungle", 20f, (d, r, rng) =>
                    {
                        // a warm wind bed, the cicadas' rising and falling drone, and many birds: trills, whistles, a far whoop
                        float y = 0f;
                        for (int i = 0; i < d.Length; i++)
                        {
                            float t = i / (float)r;
                            y += (Noise(rng) - y) * 0.018f;
                            float drone = Noise(rng) * 0.05f * (0.55f + 0.45f * Mathf.Sin(t * 0.8f)) * (0.6f + 0.4f * Mathf.Sin(t * 6.2831853f * 38f));
                            d[i] = y * 0.3f + drone;
                        }
                        for (int k = 0; k < 26; k++)
                        {
                            float t = (float)rng.NextDouble() * 19f, hz = 1600f + (float)rng.NextDouble() * 2600f;
                            int n = 2 + rng.Next(5);
                            for (int j = 0; j < n; j++) Tone(d, r, t + j * 0.09f, 0.07f, hz * (1f + 0.1f * ((j % 2) * 2 - 1)), 0.1f, 0.006f, 0.03f, 0, 2f);
                        }
                        for (int k = 0; k < 3; k++) { float t = (float)rng.NextDouble() * 17f; for (int j = 0; j < 4; j++) Tone(d, r, t + j * 0.35f, 0.3f, 480f + j * 50f, 0.08f, 0.04f, 0.15f, 3, 1.5f); }
                        return d;
                    });
                case AmbienceKind.JungleNight:
                    return Make("amb_jungle_night", 16f, (d, r, rng) =>
                    {
                        // a whole wall of insects, frogs croaking in the wet, a cricket's fast trains
                        float y = 0f;
                        for (int i = 0; i < d.Length; i++)
                        {
                            float t = i / (float)r;
                            y += (Noise(rng) - y) * 0.012f;
                            d[i] = y * 0.24f + Noise(rng) * 0.04f * (0.7f + 0.3f * Mathf.Sin(t * 6.2831853f * 52f));
                        }
                        for (int k = 0; k < 30; k++) { float t = (float)rng.NextDouble() * 15.5f; for (int j = 0; j < 3; j++) Tone(d, r, t + j * 0.11f, 0.09f, 170f + (k % 4) * 30f, 0.18f, 0.005f, 0.05f, 2, -0.8f); }
                        for (int k = 0; k < 14; k++) { float t = (float)rng.NextDouble() * 15f; for (int j = 0; j < 8; j++) Tone(d, r, t + j * 0.06f, 0.03f, 4600f, 0.05f, 0.004f, 0.01f); }
                        return d;
                    });
                case AmbienceKind.Rain:
                    return Make("amb_rain", 12f, (d, r, rng) =>
                    {
                        float lo = 0f;
                        for (int i = 0; i < d.Length; i++) { float n = Noise(rng); lo += (n - lo) * 0.35f; d[i] = lo * 0.22f + n * 0.05f; }
                        return d;
                    });
                case AmbienceKind.Cave:
                    return Make("amb_cave", 20f, (d, r, rng) =>
                    {
                        // low rumble + drips with a short echo
                        float y = 0f;
                        for (int i = 0; i < d.Length; i++) { y += (Noise(rng) - y) * 0.006f; d[i] = y * 1.8f; }
                        for (int k = 0; k < 9; k++)
                        {
                            float t = (float)rng.NextDouble() * 19f;
                            float hz = 1500f + (float)rng.NextDouble() * 2500f;
                            Tone(d, r, t, 0.08f, hz, 0.25f, 0.002f, 0.025f, 0, -6f);
                            Tone(d, r, t + 0.12f, 0.08f, hz, 0.1f, 0.002f, 0.03f, 0, -6f);
                            Tone(d, r, t + 0.26f, 0.08f, hz, 0.04f, 0.002f, 0.035f, 0, -6f);
                        }
                        return d;
                    });
                default: return null;
            }
        }
    }
}
