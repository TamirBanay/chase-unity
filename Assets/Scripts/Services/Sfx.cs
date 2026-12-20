using UnityEngine;

namespace Chase
{
    public enum Sound { Coin, Crash, Hurt, PowerUp, NearMiss, Click, Mission, Nitro, Alert, BarFull, Record, Shadow, Steal, Deposit }

    /// <summary>
    /// All sound in the game, synthesised in code when the game starts (no audio files):
    /// one-shot effects, an engine and a siren that follow the action, a helicopter, and a music loop.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 22050;
        static Sfx I;

        AudioSource oneShot, tick, engine, siren, heli, music;
        AudioClip[] clips;
        AudioClip tickClip;

        public static void Create(GameObject host, bool muted)
        {
            if (FindAnyObjectByType<AudioListener>() == null) host.AddComponent<AudioListener>();
            I = host.AddComponent<Sfx>();
            I.Build();
            SetMuted(muted);
        }

        public static void SetMuted(bool muted) => AudioListener.volume = muted ? 0f : 1f;


        public static void Play(Sound s, float volume = 1f)
        {
            if (I) I.oneShot.PlayOneShot(I.clips[(int)s], volume);
        }

        /// <summary>
        /// One tick of the coin counter counting up after a deposit. 'rise' (0 to 1, how far through the count)
        /// lifts the pitch, so the ticks climb like a slot machine paying out.
        /// </summary>
        public static void CoinTick(float rise)
        {
            if (!I) return;
            I.tick.pitch = .9f + .7f * Mathf.Clamp01(rise);
            I.tick.PlayOneShot(I.tickClip, .35f);
        }

        /// <summary>Called every frame: engine pitch from speed, siren from the nearest cop, helicopter on or off.</summary>
        public static void Drive(bool playing, float speed01, float nearestCop, bool helicopter, bool nitro)
        {
            if (!I) return;
            float k = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            I.engine.volume = Mathf.Lerp(I.engine.volume, playing ? .16f + .1f * speed01 : 0f, k);
            I.engine.pitch = Mathf.Lerp(I.engine.pitch, .75f + .75f * speed01 + (nitro ? .35f : 0f), k);
            // soft and only when a cop is really close, so it hints at danger without nagging
            float sirenVol = playing ? Mathf.Clamp01(1f - (nearestCop - 5f) / 15f) * .05f : 0f;
            I.siren.volume = Mathf.Lerp(I.siren.volume, sirenVol, k);
            I.heli.volume = Mathf.Lerp(I.heli.volume, playing && helicopter ? .3f : 0f, k);
            I.music.volume = Mathf.Lerp(I.music.volume, playing ? .32f : .2f, k);
        }

        void Build()
        {
            oneShot = NewSource(false);
            clips = new AudioClip[System.Enum.GetValues(typeof(Sound)).Length];
            clips[(int)Sound.Coin] = Clip("coin", .16f, (t, i) => Tone(t < .06f ? 988f : 1319f, t) * Env(t, .16f, 18f) * .5f);
            clips[(int)Sound.Crash] = Clip("crash", .7f, Crash);
            clips[(int)Sound.Hurt] = Clip("hurt", .35f, (t, i) => (Square(110f - 60f * t, t) * .4f + Noise() * .35f) * Env(t, .35f, 9f));
            clips[(int)Sound.PowerUp] = Clip("power", .42f, (t, i) => Tri(Arp(t, .09f, 523f, 659f, 784f, 1047f), t) * Env(t, .42f, 4f) * .55f);
            clips[(int)Sound.NearMiss] = Clip("whoosh", .4f, Whoosh);
            clips[(int)Sound.Click] = Clip("click", .05f, (t, i) => Tone(1800f, t) * Env(t, .05f, 60f) * .4f);
            clips[(int)Sound.Mission] = Clip("mission", .7f, (t, i) => (Tri(Arp(t, .12f, 523f, 659f, 784f, 1047f, 1319f), t) * .5f
                                                                  + Tone(Arp(t, .12f, 262f, 330f, 392f, 523f, 659f), t) * .2f) * Env(t, .7f, 3f));
            clips[(int)Sound.Nitro] = Clip("nitro", .6f, Nitro);
            clips[(int)Sound.Alert] = Clip("alert", .5f, (t, i) => Square(t % .25f < .12f ? 880f : 660f, t) * .22f * Env(t, .5f, 3f));
            // the power bar is full: a bright rising sparkle over a held chord
            clips[(int)Sound.BarFull] = Clip("barfull", .9f, (t, i) => (Tri(Arp(t, .07f, 784f, 988f, 1175f, 1568f, 1976f, 2349f), t) * .35f
                                                                  + (Tone(392f, t) + Tone(587f, t) + Tone(784f, t)) * .12f) * Env(t, .9f, 2.2f));
            // NEW RECORD: a short fanfare, three quick notes and a long top note
            clips[(int)Sound.Record] = Clip("record", 1.2f, Record);
            // shadow: a soft dark whoosh that falls away
            clips[(int)Sound.Shadow] = Clip("shadow", .7f, Shadow);
            // stealing: a cash-register "ka-ching" with a bag of coins landing under it
            clips[(int)Sound.Steal] = Clip("steal", .75f, Steal);
            // depositing: a cascade of coins rising into a big bright chord and a bell; bigger than the steal on purpose
            clips[(int)Sound.Deposit] = Clip("deposit", 1.3f, Deposit);
            tick = NewSource(false);
            tickClip = Clip("tick", .045f, (t, i) => (Tone(2349f, t) * .6f + Tone(3136f, t) * .3f) * Env(t, .045f, 70f) * .6f);

            engine = NewSource(true, Clip("engine", .5f, Engine));
            siren = NewSource(true, Clip("siren", 2f, Siren));
            heli = NewSource(true, Clip("heli", 1f, Heli));
            music = NewSource(true, Music());
            music.volume = .2f;
        }

        AudioSource NewSource(bool loop, AudioClip clip = null)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = loop;
            if (clip)
            {
                s.clip = clip;
                s.volume = 0f;
                s.Play();
            }
            return s;
        }

        // ---------- synthesis ----------

        static uint seed = 12345;
        static float Noise()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed & 0xFFFFFF) / (float)0x800000 - 1f;
        }

        static float Tone(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
        static float Square(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t) > 0f ? 1f : -1f;
        static float Tri(float f, float t) { float p = f * t % 1f; return 4f * Mathf.Abs(p - .5f) - 1f; }
        static float Saw(float f, float t) => 2f * (f * t % 1f) - 1f;
        static float Arp(float t, float step, params float[] notes) => notes[Mathf.Min(notes.Length - 1, (int)(t / step))];

        /// <summary>Quick attack, exponential decay, and a short fade at the end so it never clicks.</summary>
        static float Env(float t, float length, float decay) =>
            Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * decay) * Mathf.Clamp01((length - t) * 60f);

        delegate float Synth(float t, int i);

        static AudioClip Clip(string name, float seconds, Synth synth)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(synth(i / (float)Rate, i), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float lp, lp2;

        static float Crash(float t, int i)
        {
            if (i == 0) lp = 0f;
            lp += (Noise() - lp) * Mathf.Lerp(.6f, .08f, t / .7f); // noise that darkens as it fades
            float thump = Tone(90f - 50f * t, t) * Mathf.Exp(-t * 9f);
            return (lp * 1.2f + thump * .8f) * Env(t, .7f, 5f);
        }

        static float Whoosh(float t, int i)
        {
            if (i == 0) lp = 0f;
            lp += (Noise() - lp) * (.05f + .3f * Mathf.Sin(Mathf.PI * t / .4f));
            return lp * Mathf.Sin(Mathf.PI * t / .4f) * .9f;
        }

        static float Nitro(float t, int i)
        {
            if (i == 0) lp = 0f;
            lp += (Noise() - lp) * .25f;
            return (lp * .7f + Saw(80f + 220f * t, t) * .25f) * Mathf.Min(1f, t * 20f) * Mathf.Clamp01((.6f - t) * 4f);
        }

        static float Record(float t, int i)
        {
            // G, C, E, then a held high G with a little vibrato, over a C chord
            float f = t < .1f ? 784f : t < .2f ? 1047f : t < .3f ? 1319f : 1568f * (1f + .006f * Mathf.Sin(t * 38f));
            float lead = (Square(f, t) * .18f + Tri(f, t) * .3f) * (t < .3f ? Mathf.Exp(-(t % .1f) * 12f) : Mathf.Exp(-(t - .3f) * 1.8f));
            float pad = (Tone(523f, t) + Tone(659f, t) + Tone(784f, t)) * .08f * Mathf.Clamp01(t * 3f);
            return (lead + pad) * Env(t, 1.2f, .6f);
        }

        /// <summary>A bright bell: a few inharmonic partials that ring and fade, like a cash register or a coin.</summary>
        static float Bell(float f, float t, float decay) =>
            (Tone(f, t) * .55f + Tone(f * 2.76f, t) * .25f * Mathf.Exp(-t * 6f) + Tone(f * 5.4f, t) * .12f * Mathf.Exp(-t * 12f))
            * Mathf.Min(1f, t * 600f) * Mathf.Exp(-t * decay);

        static float Steal(float t, int i)
        {
            // "ka": a short metal clack; "ching": two bells, the second higher; under it a low thump of the bag
            float clack = t < .035f ? Noise() * .55f * (1f - t / .035f) : 0f;
            float ching = t >= .07f ? Bell(1568f, t - .07f, 7f) * .55f + Bell(2093f, t - .07f, 5f) * .45f : 0f;
            float jingle = t >= .12f && t < .5f ? Tone(t % .06f < .03f ? 3520f : 2960f, t) * .08f * Mathf.Exp(-(t - .12f) * 7f) : 0f;
            float thump = Tone(120f - 60f * t, t) * .45f * Mathf.Exp(-t * 14f);
            return (clack + ching + jingle + thump) * Env(t, .75f, .6f);
        }

        static float Deposit(float t, int i)
        {
            // coins pouring in: eight quick rising coin blips, then a held major chord with a bell on top
            const float Step = .05f;
            float c = 0f;
            if (t < 8 * Step)
            {
                float f = Arp(t, Step, 1047f, 1175f, 1319f, 1568f, 1760f, 2093f, 2349f, 2637f);
                c = (Tone(f, t) * .5f + Tone(f * 1.5f, t) * .15f) * Mathf.Exp(-(t % Step) * 40f);
            }
            float u = t - .4f, chord = 0f, bell = 0f;
            if (u >= 0f)
            {
                chord = (Tri(523f, u) + Tri(659f, u) + Tri(784f, u) + Tone(1047f, u)) * .11f * Mathf.Min(1f, u * 30f) * Mathf.Exp(-u * 1.6f);
                bell = Bell(2093f, u, 3f) * .4f + Bell(3136f, u, 4f) * .2f;
            }
            float thump = u >= 0f ? Tone(90f - 40f * u, u) * .5f * Mathf.Exp(-u * 10f) : 0f;
            return (c + chord + bell + thump) * Env(t, 1.3f, .2f);
        }

        static float Shadow(float t, int i)
        {
            if (i == 0) lp = 0f;
            lp += (Noise() - lp) * (.03f + .12f * (1f - t / .7f));
            return (lp * 1.4f + Tone(160f - 90f * t, t) * .2f) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / .7f));
        }

        static float Engine(float t, int i)
        {
            if (i == 0) { lp = 0f; lp2 = 0f; }
            // 60 Hz fits exactly 30 times in .5 s, so the loop is seamless
            float raw = Saw(60f, t) * .6f + Square(30f, t) * .3f + Noise() * .1f;
            lp += (raw - lp) * .18f;
            lp2 += (lp - lp2) * .3f;
            return lp2 * .9f + Tone(120f, t) * .15f;
        }

        static float sirenPhase;
        static float Siren(float t, int i)
        {
            if (i == 0) sirenPhase = 0f;
            // gentle two-tone: low, pure tones that glide into each other (no harsh harmonics)
            float mix = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(t * 2f, 1f));
            float f = Mathf.Lerp(440f, 523f, mix);
            sirenPhase += f / Rate;
            return Mathf.Sin(2f * Mathf.PI * sirenPhase) * .35f;
        }

        static float Heli(float t, int i)
        {
            if (i == 0) lp = 0f;
            lp += (Noise() - lp) * .12f;
            float blade = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * 11f * t)), 8f); // 11 thumps a second
            return lp * blade * 1.6f + Tone(44f, t) * .15f;
        }

        /// <summary>An 8-second loop at 120 bpm: kick, snare, hats, a bass line and an arpeggio over Am-F-C-G.</summary>
        static AudioClip Music()
        {
            const float Beat = .5f;
            int n = (int)(16 * Beat * Rate);
            var data = new float[n];
            float[] roots = { 55f, 43.65f, 65.41f, 49f };
            float[][] chords =
            {
                new[] { 440f, 523.3f, 659.3f }, new[] { 349.2f, 440f, 523.3f },
                new[] { 523.3f, 659.3f, 784f }, new[] { 392f, 493.9f, 587.3f },
            };
            int[] arp = { 0, 1, 2, 1, 0, 2, 1, 2 };
            float bassLp = 0f, hatPrev = 0f;

            for (int i = 0; i < n; i++)
            {
                float time = i / (float)Rate;
                int bar = (int)(time / (4 * Beat)) % 4;
                float inBeat = time % Beat, in8 = time % (Beat / 2f), in16 = time % (Beat / 4f);
                int beat = (int)(time / Beat) % 4, eighth = (int)(time / (Beat / 2f)) % 8, sixteenth = (int)(time / (Beat / 4f)) % 16;

                float kick = Mathf.Sin(2f * Mathf.PI * (45f * inBeat + 75f / 20f * (1f - Mathf.Exp(-20f * inBeat)))) * Mathf.Exp(-inBeat * 14f);
                float snare = (beat == 1 || beat == 3) ? (Noise() * .5f + Tone(190f, inBeat) * .4f) * Mathf.Exp(-inBeat * 18f) : 0f;
                float hn = Noise();
                float hat = (eighth % 2 == 1) ? (hn - hatPrev) * Mathf.Exp(-in8 * 70f) * .5f : 0f;
                hatPrev = hn;

                float bf = roots[bar] * (eighth % 4 == 2 ? 2f : 1f);
                bassLp += (Saw(bf, time) - bassLp) * .12f;
                float bass = bassLp * Mathf.Exp(-in8 * 5f) * Mathf.Min(1f, in8 * 300f);

                float lf = chords[bar][arp[sixteenth % 8]] * (sixteenth >= 8 ? 2f : 1f) * .5f;
                float lead = Tri(lf, time) * Mathf.Exp(-in16 * 16f) * Mathf.Min(1f, in16 * 300f);

                float mix = kick * .75f + snare * .32f + hat * .25f + bass * .55f + lead * .16f;
                data[i] = (float)System.Math.Tanh(mix * 1.1f);
            }
            var clip = AudioClip.Create("music", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
