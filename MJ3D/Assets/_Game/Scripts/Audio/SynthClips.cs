using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Audio
{
    public enum SfxKind
    {
        HitPhysical, HitCrit, HitMagic, HurtHero, EnemyDie, HeroDie, Pickup, Coin, LevelUp, QuestDone,
        UiTick, UiConfirm, UiOpen, UiClose, DoorOpen, Lever, TrapSpikes, TrapGas, Stairs, BossRoar, Victory, Gather, Eat
    }

    public enum MusicKind { None, Title, TownDay, TownDay2, TownNight, Cave, CaveDeep, Boss }
    public enum AmbienceKind { None, Village, Night, Cave }

    /// <summary>
    /// All sounds are synthesized at runtime (no licensed audio in the project): short SFX, generative
    /// chord-pad music loops and ambience beds. Clips are cached after the first request.
    /// </summary>
    public static class SynthClips
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        static AudioClip Make(string name, float seconds, Func<float[], int, System.Random, float[]> fill)
        {
            if (cache.TryGetValue(name, out var c) && c != null) return c;
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            fill(data, Rate, new System.Random(name.GetHashCode()));
            float peak = 0f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            if (peak > 1f) for (int i = 0; i < n; i++) data[i] /= peak;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            cache[name] = clip;
            return clip;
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
                case SfxKind.HitPhysical: return Make("sfx_hit", 0.18f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.12f, 0.9f, 0.003f, 0.03f, 0.35f); Tone(d, r, 0f, 0.1f, 160f, 0.5f, 0.002f, 0.04f, 0, -4f); return d; });
                case SfxKind.HitCrit: return Make("sfx_crit", 0.3f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.2f, 1f, 0.002f, 0.05f, 0.5f); Tone(d, r, 0f, 0.2f, 220f, 0.6f, 0.002f, 0.06f, 2, -5f); Tone(d, r, 0.02f, 0.15f, 1200f, 0.2f, 0.002f, 0.03f); return d; });
                case SfxKind.HitMagic: return Make("sfx_magic", 0.35f, (d, r, rng) => { Tone(d, r, 0f, 0.3f, 500f, 0.5f, 0.01f, 0.09f, 3, 2f); NoiseBurst(d, r, rng, 0f, 0.25f, 0.3f, 0.01f, 0.08f, 0.15f); return d; });
                case SfxKind.HurtHero: return Make("sfx_hurt", 0.25f, (d, r, rng) => { Tone(d, r, 0f, 0.2f, 300f, 0.6f, 0.005f, 0.07f, 1, -3f); NoiseBurst(d, r, rng, 0f, 0.1f, 0.5f, 0.003f, 0.03f, 0.3f); return d; });
                case SfxKind.EnemyDie: return Make("sfx_enemydie", 0.5f, (d, r, rng) => { Tone(d, r, 0f, 0.45f, 240f, 0.6f, 0.01f, 0.15f, 2, -3f); NoiseBurst(d, r, rng, 0.05f, 0.3f, 0.5f, 0.01f, 0.1f, 0.2f); return d; });
                case SfxKind.HeroDie: return Make("sfx_herodie", 1.4f, (d, r, rng) => { Tone(d, r, 0f, 1.3f, 220f, 0.6f, 0.02f, 0.5f, 1, -1.5f); Tone(d, r, 0.1f, 1.2f, 110f, 0.4f, 0.05f, 0.5f, 0, -1f); NoiseBurst(d, r, rng, 0f, 0.6f, 0.3f, 0.02f, 0.25f, 0.1f); return d; });
                case SfxKind.Pickup: return Make("sfx_pickup", 0.25f, (d, r, rng) => { Tone(d, r, 0f, 0.1f, NoteHz(76), 0.5f, 0.005f, 0.05f, 3); Tone(d, r, 0.08f, 0.15f, NoteHz(83), 0.5f, 0.005f, 0.07f, 3); return d; });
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
                case SfxKind.Gather: return Make("sfx_gather", 0.3f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.25f, 0.5f, 0.01f, 0.07f, 0.3f); Tone(d, r, 0.05f, 0.15f, 900f, 0.2f, 0.005f, 0.04f, 1); return d; });
                default: return Make("sfx_eat", 0.35f, (d, r, rng) => { NoiseBurst(d, r, rng, 0f, 0.1f, 0.4f, 0.01f, 0.03f, 0.3f); NoiseBurst(d, r, rng, 0.15f, 0.12f, 0.35f, 0.01f, 0.03f, 0.3f); return d; });
            }
        }

        // ---------------- music ----------------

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
                case MusicKind.TownNight: return Pad("music_night", new[] { "57,60,64", "52,55,59", "53,57,60", "55,59,62" }, 6f, 0.22f, 0f, 0);
                case MusicKind.Cave: return Pad("music_cave", new[] { "50,53,57", "46,50,53", "48,51,55", "45,48,52" }, 6.5f, 0.26f, 0.08f, 1,
                    "62:3,65:1,62:2,60:2.5,0:1.5,58:3,60:1,58:2,57:2.5,0:1.5", 0);
                case MusicKind.CaveDeep: return Pad("music_cave_deep", new[] { "45,48,52", "44,47,51", "45,48,52", "43,46,50", "41,44,48", "44,47,50" }, 5.2f, 0.27f, 0.14f, 2,
                    "57:2,56:2,57:1,55:3,0:2,53:2,56:1,57:3,0:2,50:2,51:2,53:1,50:3,0:2", 0);
                case MusicKind.Boss: return Pad("music_boss", new[] { "50,53,56", "49,52,56", "50,53,56", "51,54,57" }, 2.2f, 0.34f, 0.3f, 2);
                default: return null;
            }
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
