using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Synthesizes the interrogation room's sound effects procedurally and writes them as WAV files
/// to Assets/Audio/Generated. No external tools or samples needed. Deterministic (seeded), so
/// regenerating gives the same sounds. Menu: Tools > Interrogation Room > Generate Audio.
/// </summary>
public static class NoirAudioGenerator
{
    private const int SR = 44100;
    public const string Folder = "Assets/Audio/Generated";

    [MenuItem("Tools/Interrogation Room/Generate Audio")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(Folder);

        Write("Amb_RoomTone", Loop(RoomTone, 30f, 1.5f));
        Write("Amb_LampHum", Loop(LampHum, 8f, 0.5f));
        Write("Amb_RainOnWindow", Loop(Rain, 24f, 1.5f));
        Write("Amb_Thunder_01", Thunder(11, 10f));
        Write("Amb_Thunder_02", Thunder(23, 12f));
        Write("Amb_Thunder_03", Thunder(37, 9f));
        Write("Amb_DistantSiren_01", Siren(5, 13f));
        Write("Amb_DistantSiren_02", Siren(9, 11f));
        for (int i = 0; i < 6; i++) Write($"Foley_Footstep_Concrete_{i + 1:00}", Footstep(100 + i * 7));
        Write("Foley_CoatRustle", Loop(Rustle, 6f, 0.5f));
        Write("Foley_Chair_Sit", ChairSit(3));
        Write("Foley_Chair_Stand", ChairStand(4));
        Write("Amb_RainStreet", Loop(RainStreet, 30f, 2f));
        for (int i = 0; i < 3; i++) Write($"Sfx_LampSpark_{i + 1:00}", LampSpark(200 + i * 13));
        Write("Ui_Click", UiClick(7));

        AssetDatabase.Refresh();
        ConfigureImports();
        Debug.Log("[NoirAudioGenerator] Generated interrogation room audio in " + Folder);
    }

    // ------------------------------------------------------------------ sounds

    private static float[] RoomTone(int n)
    {
        var r = new System.Random(1);
        var buf = new float[n];
        var lp = Biquad.LowPass(160f, 0.7f);
        var air = Biquad.BandPass(420f, 0.6f);
        var drift = SmoothRandom(r, n, 0.15f);
        float brown = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float w = White(r);
            brown = (brown + 0.02f * w) / 1.02f;
            float rumble = lp.Process(brown * 6f);
            float hvac = air.Process(w) * 0.025f * (0.8f + 0.2f * drift[i]);
            float hum = 0.018f * Mathf.Sin(2f * Mathf.PI * 50f * t) + 0.009f * Mathf.Sin(2f * Mathf.PI * 100f * t) + 0.004f * Mathf.Sin(2f * Mathf.PI * 150f * t);
            buf[i] = rumble + hvac + hum * (0.85f + 0.15f * drift[i]);
        }
        return Normalize(buf, 0.4f);
    }

    private static float[] LampHum(int n)
    {
        var r = new System.Random(2);
        var buf = new float[n];
        var lp = Biquad.LowPass(2200f, 0.7f);
        var hiss = Biquad.BandPass(3200f, 1.2f);
        var flicker = SmoothRandom(r, n, 3f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float s = 0f;
            for (int h = 1; h <= 14; h++)
                s += Mathf.Sin(2f * Mathf.PI * 100f * h * t + h * 0.7f) / Mathf.Pow(h, 1.25f);
            float amp = 0.85f + 0.15f * flicker[i];
            buf[i] = lp.Process(s * amp * 0.5f) + hiss.Process(White(r)) * 0.04f * amp;
        }
        return Normalize(buf, 0.3f);
    }

    private static float[] Rain(int n)
    {
        var r = new System.Random(3);
        var buf = new float[n];
        var hp = Biquad.HighPass(450f, 0.7f);
        var lp = Biquad.LowPass(5200f, 0.7f);
        var lowLp = Biquad.LowPass(300f, 0.7f);
        var swell = SmoothRandom(r, n, 0.25f);
        float brown = 0f;
        for (int i = 0; i < n; i++)
        {
            float w = White(r);
            brown = (brown + 0.02f * w) / 1.02f;
            float hiss = lp.Process(hp.Process(w)) * 0.16f;
            float body = lowLp.Process(brown * 4f) * 0.5f;
            buf[i] = (hiss + body) * (0.85f + 0.15f * swell[i]);
        }
        // fine droplets
        float dur = n / (float)SR;
        int drops = (int)(dur * 38f);
        for (int d = 0; d < drops; d++)
            AddPing(buf, Range(r, 0f, dur), Range(r, 2200f, 6000f), Range(r, 0.003f, 0.009f), Range(r, 0.02f, 0.11f), r);
        // heavier taps on the glass
        int taps = (int)(dur * 5f);
        for (int d = 0; d < taps; d++)
            AddPing(buf, Range(r, 0f, dur), Range(r, 900f, 1900f), Range(r, 0.012f, 0.03f), Range(r, 0.06f, 0.18f), r);
        var soft = Biquad.LowPass(7000f, 0.7f);
        for (int i = 0; i < n; i++) buf[i] = soft.Process(buf[i]);
        return Normalize(buf, 0.45f);
    }

    private static float[] Thunder(int seed, float seconds)
    {
        var r = new System.Random(seed);
        int n = (int)(seconds * SR);
        var buf = new float[n];
        var lp1 = Biquad.LowPass(220f, 0.7f);
        var lp2 = Biquad.LowPass(180f, 0.7f);
        float brown = 0f;
        int bursts = r.Next(3, 6);
        var starts = new float[bursts]; var attacks = new float[bursts]; var decays = new float[bursts]; var amps = new float[bursts];
        for (int b = 0; b < bursts; b++)
        {
            starts[b] = b == 0 ? Range(r, 0.2f, 0.6f) : Range(r, 0.5f, seconds * 0.45f);
            attacks[b] = Range(r, 0.15f, 0.5f);
            decays[b] = Range(r, 0.8f, 2.2f);
            amps[b] = b == 0 ? 1f : Range(r, 0.35f, 0.9f);
        }
        var crackle = SmoothRandom(r, n, 9f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            brown = (brown + 0.03f * White(r)) / 1.03f;
            float env = 0f;
            for (int b = 0; b < bursts; b++)
            {
                float u = t - starts[b];
                if (u < 0f) continue;
                env += amps[b] * (u < attacks[b] ? u / attacks[b] : Mathf.Exp(-(u - attacks[b]) / decays[b]));
            }
            env *= 0.75f + 0.25f * crackle[i];
            buf[i] = lp2.Process(lp1.Process(brown * 8f)) * env;
        }
        FadeOut(buf, 1.5f);
        return Normalize(buf, 0.7f);
    }

    private static float[] Siren(int seed, float seconds)
    {
        var r = new System.Random(seed);
        int n = (int)(seconds * SR);
        var buf = new float[n];
        var lp = Biquad.LowPass(1300f, 0.7f);
        float phase = 0f;
        float wailRate = Range(r, 0.18f, 0.26f);
        float baseF = Range(r, 640f, 760f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float doppler = 1f + 0.015f * (0.5f - t / seconds);
            float f = (baseF + 280f * Mathf.Sin(2f * Mathf.PI * wailRate * t)) * doppler;
            phase += 2f * Mathf.PI * f / SR;
            float tone = Mathf.Sin(phase) + 0.35f * Mathf.Sin(2f * phase) + 0.12f * Mathf.Sin(3f * phase);
            float env = Smooth01(t / 4f) * Smooth01((seconds - t) / 4.5f);
            buf[i] = lp.Process(tone) * env;
        }
        // city reflections make it sound far away
        AddEcho(buf, 0.11f, 0.35f);
        AddEcho(buf, 0.27f, 0.22f);
        AddEcho(buf, 0.46f, 0.12f);
        return Normalize(buf, 0.5f);
    }

    private static float[] Footstep(int seed)
    {
        var r = new System.Random(seed);
        int n = (int)(0.32f * SR);
        var buf = new float[n];

        // heel: dull thud + gritty body + tiny click of a hard sole
        AddFilteredBurst(buf, 0.004f, Biquad.BandPass(Range(r, 650f, 1050f), 0.9f), Range(r, 0.010f, 0.016f), 1f, r);
        AddFilteredBurst(buf, 0.004f, Biquad.HighPass(3500f, 0.7f), 0.0025f, 0.35f, r);
        AddThump(buf, 0.004f, Range(r, 70f, 100f), 0.028f, 0.55f);
        // toe / roll-off a moment later, softer
        float toe = Range(r, 0.05f, 0.08f);
        AddFilteredBurst(buf, toe, Biquad.BandPass(Range(r, 1400f, 2300f), 1.1f), Range(r, 0.009f, 0.014f), Range(r, 0.3f, 0.5f), r);
        // faint grit scuff
        AddFilteredBurst(buf, toe - 0.01f, Biquad.HighPass(1300f, 0.7f), 0.035f, 0.06f, r);

        var lp = Biquad.LowPass(7500f, 0.7f);
        for (int i = 0; i < n; i++) buf[i] = lp.Process(buf[i]);
        return Normalize(buf, 0.85f);
    }

    private static float[] Rustle(int n)
    {
        var r = new System.Random(6);
        var buf = new float[n];
        var hi = Biquad.BandPass(2600f, 0.6f);
        var lo = Biquad.BandPass(700f, 0.7f);
        var envA = SmoothRandom(r, n, 6f);
        var envB = SmoothRandom(r, n, 1.7f);
        for (int i = 0; i < n; i++)
        {
            float w = White(r);
            float e = Mathf.Max(0f, envA[i]) * (0.6f + 0.4f * envB[i]);
            e *= e;
            buf[i] = (hi.Process(w) * 0.7f + lo.Process(w) * 0.5f) * e;
        }
        return Normalize(buf, 0.5f);
    }

    private static float[] ChairSit(int seed)
    {
        var r = new System.Random(seed);
        int n = (int)(1.5f * SR);
        var buf = new float[n];
        AddInto(buf, Scrape(r, 0.55f), 0f, 0.8f);
        AddInto(buf, Creak(r, 0.45f), 0.55f, 0.55f);
        AddThump(buf, 0.62f, 58f, 0.06f, 0.5f);
        AddFilteredBurst(buf, 0.62f, Biquad.LowPass(450f, 0.7f), 0.05f, 0.35f, r);
        FadeOut(buf, 0.2f);
        return Normalize(buf, 0.8f);
    }

    private static float[] ChairStand(int seed)
    {
        var r = new System.Random(seed);
        int n = (int)(1.2f * SR);
        var buf = new float[n];
        AddInto(buf, Creak(r, 0.4f), 0.05f, 0.5f);
        AddInto(buf, Scrape(r, 0.5f), 0.35f, 0.8f);
        FadeOut(buf, 0.2f);
        return Normalize(buf, 0.8f);
    }

    /// Open-air rain on a street: broadband downpour, pavement splashes, a nearby gutter trickle.
    private static float[] RainStreet(int n)
    {
        var r = new System.Random(8);
        var buf = new float[n];
        var hp = Biquad.HighPass(250f, 0.7f);
        var lp = Biquad.LowPass(8000f, 0.7f);
        var mid = Biquad.BandPass(1800f, 0.5f);
        var rumbleLp = Biquad.LowPass(220f, 0.7f);
        var gutter = Biquad.BandPass(2600f, 2.5f);
        var swell = SmoothRandom(r, n, 0.12f);
        var gutterMod = SmoothRandom(r, n, 11f);
        float brown = 0f;
        for (int i = 0; i < n; i++)
        {
            float w = White(r);
            brown = (brown + 0.02f * w) / 1.02f;
            float hiss = lp.Process(hp.Process(w)) * 0.22f + mid.Process(w) * 0.12f;
            float rumble = rumbleLp.Process(brown * 5f) * 0.45f;
            float trickle = gutter.Process(White(r)) * 0.05f * (0.5f + 0.5f * gutterMod[i]);
            buf[i] = (hiss + rumble) * (0.88f + 0.12f * swell[i]) + trickle;
        }
        float dur = n / (float)SR;
        int splashes = (int)(dur * 60f);
        for (int d = 0; d < splashes; d++)
            AddPing(buf, Range(r, 0f, dur), Range(r, 1200f, 4500f), Range(r, 0.002f, 0.006f), Range(r, 0.02f, 0.09f), r);
        int heavy = (int)(dur * 3f); // big drops from rooftops onto metal / puddles
        for (int d = 0; d < heavy; d++)
            AddPing(buf, Range(r, 0f, dur), Range(r, 500f, 1100f), Range(r, 0.02f, 0.05f), Range(r, 0.05f, 0.14f), r);
        return Normalize(buf, 0.5f);
    }

    /// Electrical tick of a failing lamp: a sharp crackle with a short mains buzz.
    private static float[] LampSpark(int seed)
    {
        var r = new System.Random(seed);
        float dur = Range(r, 0.12f, 0.22f);
        int n = (int)(dur * SR);
        var buf = new float[n];
        AddFilteredBurst(buf, 0.002f, Biquad.HighPass(2500f, 0.7f), 0.004f, 0.8f, r);
        AddFilteredBurst(buf, Range(r, 0.01f, 0.03f), Biquad.BandPass(4200f, 1.5f), 0.003f, 0.5f, r);
        var lp = Biquad.LowPass(3000f, 0.7f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float s = 0f;
            for (int h = 1; h <= 8; h++) s += Mathf.Sin(2f * Mathf.PI * 100f * h * t) / h;
            buf[i] += lp.Process(s) * 0.35f * Mathf.Exp(-t / (dur * 0.4f));
        }
        return Normalize(buf, 0.8f);
    }

    /// Soft, muted UI click (like a typewriter key heard through felt).
    private static float[] UiClick(int seed)
    {
        var r = new System.Random(seed);
        int n = (int)(0.09f * SR);
        var buf = new float[n];
        AddFilteredBurst(buf, 0.001f, Biquad.BandPass(1700f, 1.4f), 0.006f, 1f, r);
        AddThump(buf, 0.001f, 180f, 0.012f, 0.35f);
        var lp = Biquad.LowPass(4000f, 0.7f);
        for (int i = 0; i < n; i++) buf[i] = lp.Process(buf[i]);
        return Normalize(buf, 0.6f);
    }

    /// Metal chair leg dragged on concrete: stick-slip chatter through resonances.
    private static float[] Scrape(System.Random r, float seconds)
    {
        int n = (int)(seconds * SR);
        var src = new float[n];
        float t = 0f;
        while (t < seconds)
        {
            int i = (int)(t * SR);
            int len = (int)(0.002f * SR);
            float a = Range(r, 0.4f, 1f);
            for (int k = 0; k < len && i + k < n; k++) src[i + k] += White(r) * a * (1f - k / (float)len);
            t += 1f / Range(r, 85f, 150f);
        }
        var res1 = Biquad.BandPass(Range(r, 420f, 520f), 3f);
        var res2 = Biquad.BandPass(Range(r, 1600f, 2100f), 2.5f);
        var grit = Biquad.HighPass(2200f, 0.7f);
        var buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)SR;
            float env = Smooth01(u / 0.05f) * Smooth01((seconds - u) / 0.12f);
            buf[i] = (res1.Process(src[i]) * 1.2f + res2.Process(src[i]) * 0.6f + grit.Process(White(r)) * 0.05f) * env;
        }
        return Normalize(buf, 1f);
    }

    /// Wooden seat creak: a slowing-then-speeding pulse train exciting narrow resonances.
    private static float[] Creak(System.Random r, float seconds)
    {
        int n = (int)(seconds * SR);
        var src = new float[n];
        float t = 0f;
        float startRate = Range(r, 25f, 40f), peakRate = Range(r, 60f, 90f);
        while (t < seconds)
        {
            float u = t / seconds;
            float rate = Mathf.Lerp(startRate, peakRate, Mathf.Sin(u * Mathf.PI)) * Range(r, 0.85f, 1.15f);
            int i = (int)(t * SR);
            if (i < n) src[i] += Range(r, 0.5f, 1f);
            t += 1f / rate;
        }
        var a = Biquad.BandPass(Range(r, 480f, 560f), 14f);
        var b = Biquad.BandPass(Range(r, 1200f, 1400f), 12f);
        var c = Biquad.BandPass(Range(r, 240f, 290f), 8f);
        var buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)SR;
            float env = Smooth01(u / 0.06f) * Smooth01((seconds - u) / 0.1f);
            buf[i] = (a.Process(src[i]) + 0.6f * b.Process(src[i]) + 0.8f * c.Process(src[i])) * env;
        }
        return Normalize(buf, 1f);
    }

    // ------------------------------------------------------------------ building blocks

    private static float[] Loop(Func<int, float[]> gen, float seconds, float crossfade)
    {
        int n = (int)(seconds * SR);
        int xf = (int)(crossfade * SR);
        float[] raw = gen(n + xf);
        var outBuf = new float[n];
        Array.Copy(raw, outBuf, n);
        for (int i = 0; i < xf; i++)
        {
            float a = i / (float)xf;
            outBuf[i] = raw[i] * Mathf.Sqrt(a) + raw[n + i] * Mathf.Sqrt(1f - a);
        }
        return outBuf;
    }

    private static void AddPing(float[] buf, float at, float freq, float decay, float amp, System.Random r)
    {
        int start = (int)(at * SR);
        int len = (int)(decay * 6f * SR);
        float ph = Range(r, 0f, 6.28f);
        for (int k = 0; k < len; k++)
        {
            int i = start + k;
            if (i >= buf.Length) i -= buf.Length; // wrap so loops stay seamless
            float u = k / (float)SR;
            buf[i] += Mathf.Sin(ph + 2f * Mathf.PI * freq * u) * Mathf.Exp(-u / decay) * amp;
        }
    }

    private static void AddFilteredBurst(float[] buf, float at, Biquad filter, float decay, float amp, System.Random r)
    {
        int start = (int)(at * SR);
        int len = Mathf.Min((int)(decay * 8f * SR), buf.Length - start);
        for (int k = 0; k < len; k++)
        {
            float u = k / (float)SR;
            float attack = Mathf.Clamp01(u / 0.0008f);
            buf[start + k] += filter.Process(White(r)) * Mathf.Exp(-u / decay) * attack * amp * 3f;
        }
    }

    private static void AddThump(float[] buf, float at, float freq, float decay, float amp)
    {
        int start = (int)(at * SR);
        int len = Mathf.Min((int)(decay * 8f * SR), buf.Length - start);
        for (int k = 0; k < len; k++)
        {
            float u = k / (float)SR;
            float f = freq * (1f + 0.5f * Mathf.Exp(-u / 0.01f)); // slight downward pitch on impact
            buf[start + k] += Mathf.Sin(2f * Mathf.PI * f * u) * Mathf.Exp(-u / decay) * amp;
        }
    }

    private static void AddInto(float[] dst, float[] src, float at, float gain)
    {
        int start = (int)(at * SR);
        for (int k = 0; k < src.Length && start + k < dst.Length; k++) dst[start + k] += src[k] * gain;
    }

    private static void AddEcho(float[] buf, float delay, float gain)
    {
        int d = (int)(delay * SR);
        for (int i = buf.Length - 1; i >= d; i--) buf[i] += buf[i - d] * gain;
    }

    private static void FadeOut(float[] buf, float seconds)
    {
        int len = Mathf.Min((int)(seconds * SR), buf.Length);
        for (int k = 0; k < len; k++) buf[buf.Length - 1 - k] *= k / (float)len;
    }

    /// Smooth random curve in [-1, 1] changing at roughly `rate` Hz (cosine-interpolated value noise).
    private static float[] SmoothRandom(System.Random r, int n, float rate)
    {
        var outBuf = new float[n];
        int step = Mathf.Max(1, (int)(SR / rate));
        float a = Range(r, -1f, 1f), b = Range(r, -1f, 1f);
        for (int i = 0; i < n; i++)
        {
            int k = i % step;
            if (k == 0 && i > 0) { a = b; b = Range(r, -1f, 1f); }
            float u = (1f - Mathf.Cos(Mathf.PI * k / step)) * 0.5f;
            outBuf[i] = Mathf.Lerp(a, b, u);
        }
        return outBuf;
    }

    private static float[] Normalize(float[] buf, float peak)
    {
        float max = 1e-6f;
        foreach (float s in buf) max = Mathf.Max(max, Mathf.Abs(s));
        float g = peak / max;
        for (int i = 0; i < buf.Length; i++) buf[i] *= g;
        return buf;
    }

    private static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    private static float White(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);
    private static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    private class Biquad
    {
        private float b0, b1, b2, a1, a2, x1, x2, y1, y2;

        private static Biquad Make(float b0, float b1, float b2, float a0, float a1, float a2)
            => new Biquad { b0 = b0 / a0, b1 = b1 / a0, b2 = b2 / a0, a1 = a1 / a0, a2 = a2 / a0 };

        public static Biquad LowPass(float f, float q)
        {
            float w = 2f * Mathf.PI * f / SR, c = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q);
            return Make((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al);
        }

        public static Biquad HighPass(float f, float q)
        {
            float w = 2f * Mathf.PI * f / SR, c = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q);
            return Make((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al);
        }

        public static Biquad BandPass(float f, float q)
        {
            float w = 2f * Mathf.PI * f / SR, c = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q);
            return Make(al, 0, -al, 1 + al, -2 * c, 1 - al);
        }

        public float Process(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    // ------------------------------------------------------------------ file output

    private static void Write(string name, float[] samples)
    {
        string path = Path.Combine(Folder, name + ".wav");
        using (var fs = new FileStream(path, FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            int dataBytes = samples.Length * 2;
            bw.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
            bw.Write(36 + dataBytes);
            bw.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
            bw.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            bw.Write(16);
            bw.Write((short)1);      // PCM
            bw.Write((short)1);      // mono
            bw.Write(SR);
            bw.Write(SR * 2);        // byte rate
            bw.Write((short)2);      // block align
            bw.Write((short)16);     // bits per sample
            bw.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
            bw.Write(dataBytes);
            foreach (float s in samples) bw.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
        }
    }

    private static void ConfigureImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) continue;
            bool isLoop = Path.GetFileName(path).StartsWith("Amb_") && !path.Contains("Thunder") && !path.Contains("Siren")
                          || path.Contains("Rustle");
            var settings = importer.defaultSampleSettings;
            settings.loadType = isLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = isLoop;
            importer.SaveAndReimport();
        }
    }
}
