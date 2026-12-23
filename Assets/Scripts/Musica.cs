using System.Collections.Generic;
using UnityEngine;

/// Música própria dos emotes, tocada por instrumentos feitos na conta: batida em desenhos de 16 passos, baixo, acordes e melodia. Nenhuma música de verdade é copiada.
public class Tune {
    public float bpm = 120, beats = 16, shout; public string kick, snare, hat, clap, perc, tom, rim, bass, chord, lead, bell; public int root = 48, wave, bassWave, count; public bool slow, laugh, snore; AudioClip clip; System.Threading.Tasks.Task<float[]> job;
    public const int Rate = 22050; public float Seconds => beats * 60 / bpm; float[] d; System.Random rnd; float step;
    /// A conta é feita fora do quadro; até ficar pronta (menos de um segundo), devolve nada.
    public AudioClip Clip { get { if (clip) return clip; if (job == null) { job = System.Threading.Tasks.Task.Run(Make); return null; } if (!job.IsCompleted) return null; if (job.IsFaulted) { Debug.LogException(job.Exception); job = System.Threading.Tasks.Task.FromResult(new float[Mathf.RoundToInt(Seconds * Rate)]); } var a = job.Result; clip = AudioClip.Create("emote", a.Length, 1, Rate, false); clip.SetData(a, 0); return clip; } }
    float N() => (float)rnd.NextDouble() * 2 - 1;
    /// Soma um som começando no segundo t; o que passa do fim volta para o começo, para a volta não ter emenda.
    void Add(float t, float sec, float vol, System.Func<float, float> f) { int n = (int)(sec * Rate), a = Mathf.RoundToInt(t * Rate), L = d.Length; for (int i = 0; i < n; i++) { float e = Mathf.Min(1, i / 40f) * Mathf.Min(1, (n - i) / 220f); d[(a + i) % L] += f(i / (float)Rate) * vol * e; } }
    static float Sin(float x) => Mathf.Sin(6.2831853f * x); static float Hz(float midi) => 440 * Mathf.Pow(2, (midi - 69) / 12); static float Saw(float x) => 2 * (x - Mathf.Floor(x)) - 1; static float Sq(float x, float w = .5f) => x - Mathf.Floor(x) < w ? 1 : -1;
    void Beat(string p, System.Action<float, char> hit) { if (p == null) return; int all = Mathf.RoundToInt(beats * 4); for (int i = 0; i < all; i++) { char c = p[i % p.Length]; if (c != '.') hit(i * step, c); } }
    void Notes(string p, System.Action<float, float, string> play) { if (string.IsNullOrEmpty(p)) return; var w = p.Split(' '); int all = Mathf.RoundToInt(beats * 4); for (int i = 0; i < all; i++) { var s = w[i % w.Length]; if (s == "." || s == "-") continue; int n = 1; while (n < w.Length && w[(i + n) % w.Length] == ".") n++; play(i * step, Mathf.Min(n, slow ? 16 : 8) * step, s); } }
    void Kick(float t, float v = 1) => Add(t, .28f, .9f * v, x => Sin(48 * x + 5.5f * (1 - Mathf.Exp(-x * 28))) * Mathf.Exp(-x * 11));
    void Clap(float t, float v = 1) { float y = 0, q = 0; Add(t, .2f, 1.1f * v, x => { float n = N(); y += (n - y) * .55f; q += (y - q) * .12f; float e = x < .03f ? Mathf.Exp(-(x % .01f) * 260) : Mathf.Exp(-(x - .03f) * 26); return (y - q) * e; }); }
    void Voice(float t, float len, float hz, int w, float vol) {
        float y = 0, k = w == 2 ? .30f : w == 0 ? .42f : .8f, seed = (float)rnd.NextDouble(); switch (w) {
            case 1: Add(t, len + .05f, vol * 1.5f, x => { float f = hz * x; return (Sin(f) + .22f * Sin(3 * f) + .1f * Sin(5 * f)) * (Mathf.Exp(-x * 3.2f) * .8f + .2f) * Mathf.Clamp01((len + .05f - x) * 18); }); break; // flauta de brinquedo
            case 3: Add(t, len + .5f, vol * 1.3f, x => (Sin(hz * x + .55f * Mathf.Exp(-x * 7) * Sin(hz * 3.5f * x)) + .25f * Sin(hz * 4 * x) * Mathf.Exp(-x * 14)) * Mathf.Exp(-x * 4.2f)); break; // sininho
            case 4: Add(t, len + .25f, vol, x => { float s = Saw(hz * x) + Saw(hz * 1.007f * x + seed) + Saw(hz * .994f * x + .3f); y += (s * .33f - y) * .10f; return y * 2 * Mathf.Min(1, x * 9) * Mathf.Clamp01((len + .25f - x) * 5); }); break; // órgão de filme antigo
            case 5: Add(t, len + .06f, vol * 1.1f, x => { float f = hz * x + .012f * hz / 6 * Sin(5.6f * x) * Mathf.Min(1, x * 3); y += (Saw(f) - y) * .22f; return y * Mathf.Min(1, x * 14) * (.55f + .45f * Mathf.Exp(-x * 2)) * Mathf.Clamp01((len + .06f - x) * 14); }); break; // trombone triste
            default: Add(t, len, vol, x => { float s = w == 2 ? (Saw(hz * x) + Saw(hz * 1.01f * x)) * .6f : Sq(hz * x, .3f); y += (s - y) * k; return y * (Mathf.Exp(-x * 5) * .75f + .25f); }); break;
        }
    }
    public float[] Make() {
        d = new float[Mathf.Max(1, Mathf.RoundToInt(Seconds * Rate))]; rnd = new System.Random(root * 31 + (int)bpm); step = 60 / bpm / 4;
        Beat(kick, (t, c) => Kick(t)); Beat(clap, (t, c) => Clap(t, .8f)); Beat(snare, (t, c) => { float y = 0; Add(t, .2f, .6f, x => { float n = N(); y += (n - y) * .3f; return (n - y) * .8f * Mathf.Exp(-x * 20) + .6f * Sin(185 * x) * Mathf.Exp(-x * 28); }); });
        Beat(hat, (t, c) => { float o = 0; Add(t, .06f, .16f, x => { float n = N(), v = n - o; o = n; return v * Mathf.Exp(-x * 75); }); }); Beat(rim, (t, c) => Add(t, .05f, .3f, x => Sin(1750 * x) * Mathf.Exp(-x * 90) + .4f * Sin(820 * x) * Mathf.Exp(-x * 60)));
        Beat(perc, (t, c) => { float f = rnd.Next(3) == 0 ? 330 : 250; Add(t, .14f, .34f, x => Sin(f * x + 1.2f * (1 - Mathf.Exp(-x * 40))) * Mathf.Exp(-x * 24)); }); Beat(tom, (t, c) => { float f = c == 'y' ? 58 : 78; Add(t, .42f, .85f, x => Sin(f * x + .8f * (1 - Mathf.Exp(-x * 30))) * Mathf.Exp(-x * 7)); });
        Notes(bass, (t, len, s) => { float hz = Hz(root - 12 + int.Parse(s)); while (hz < 41) hz *= 2; float y = 0; if (bassWave == 1) Add(t, len + .1f, .62f, x => { float v = Sin(hz * x + 1.1f * (1 - Mathf.Exp(-x * 45))) * 1.5f; return (float)System.Math.Tanh(v) * Mathf.Exp(-x * 1.6f) * Mathf.Clamp01((len + .1f - x) * 12); }); else Add(t, Mathf.Min(len, step * 3), .42f, x => { y += ((bassWave == 2 ? Saw(hz * x) : Sq(hz * x)) - y) * (.10f + .22f * Mathf.Exp(-x * 14)); return y * 1.5f * (Mathf.Exp(-x * 6) * .7f + .3f); }); });
        Notes(chord, (t, len, s) => { bool minor = s[s.Length - 1] == 'm'; int k = int.Parse(s.Substring(0, s.Length - 1)); foreach (int q in new[] { 0, minor ? 3 : 4, 7 }) Voice(t, slow ? len : Mathf.Min(len, step * 2), Hz(root + k + q), slow ? 4 : 2, slow ? .20f : .10f); });
        Notes(lead, (t, len, s) => Voice(t, Mathf.Min(len, slow ? 9 : step * 5), Hz(root + int.Parse(s)), wave, .24f)); Notes(bell, (t, len, s) => { float hz = Hz(root + 12 + int.Parse(s)); Add(t, .3f, .26f, x => (Sq(hz * x) * .5f + Sq(hz * 1.483f * x) * .5f) * (Mathf.Exp(-x * 26) * .7f + Mathf.Exp(-x * 9) * .3f)); });
        if (shout > 0) { float ph = 0, y = 0, z = 0; Add(shout - .1f, 1.35f, .8f, x => { float hz = x < .22f ? 250 + 500 * x : 360 - 95 * (x - .22f); ph += hz / Rate; float hiss = x < .17f ? N() * .30f * Mathf.Sin(x / .17f * Mathf.PI) : 0, open = Mathf.Clamp01((x - .12f) * 12); float f = x < .55f ? .34f : .34f - .22f * Mathf.Clamp01((x - .55f) * 3); float v = Saw(ph) * open; y += (v - y) * f; z += (y - z) * .05f; return hiss + (y - z) * 1.1f * Mathf.Exp(-Mathf.Max(0, x - .7f) * 3.5f); }); Kick(shout, 1); for (int i = 0; i < 46; i++) Clap(shout + .35f + (float)rnd.NextDouble() * 1.6f, .10f + .08f * (float)rnd.NextDouble()); }
        if (laugh) for (int i = 0; i < 24; i++) { float t = i * .222f + (i > 11 ? .35f : 0); if (i % 12 > 9) continue; float hz = (i < 12 ? 235 : 290) * (1 - (i % 12) * .028f), y = 0, z = 0, w = 0; Add(t, .15f, .75f, x => { float v = x < .03f ? N() * .35f : Saw(hz * (x - .5f * x * x)); y += (v - y) * .26f; z += (y - z) * .07f; w += (y - z - w) * .6f; return w * Mathf.Exp(-x * 12); }); }
        if (snore) for (int k = 0; k < 4; k++) { float y = 0; Add(k * 4 + .2f, 1.5f, .24f, x => { y += (N() * (.4f + .6f * Mathf.Max(0, Sq(27 * x, .4f))) - y) * .10f; return y * 1.6f * Mathf.Sin(x / 1.5f * Mathf.PI); }); }
        for (int i = 0; i < count; i++) { float t = (i + .5f) * Seconds / count, y = 0; Add(t, .42f, .3f, x => { y += (N() - y) * .22f; return y * Mathf.Sin(x / .42f * Mathf.PI); }); Voice((i + 1) * Seconds / count - .04f, .12f, i == count - 1 ? 1320 : 880, 3, .2f); }
        float top = .01f; for (int i = 0; i < d.Length; i++) { d[i] = (float)System.Math.Tanh(d[i] * 1.1f); top = Mathf.Max(top, Mathf.Abs(d[i])); } float g = .85f / top; if (top < .85f) for (int i = 0; i < d.Length; i++) d[i] *= Mathf.Min(g, 2.2f); return d;
    }
}
