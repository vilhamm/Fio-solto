using System;
using System.Collections.Generic;
using System.Text;

/// Voz do jogo: lê português do Brasil em voz alta. Tudo feito aqui, sem programa de fora: as letras viram sons, os sons viram
/// posições de boca, e um tubo sonoro calculado (uma garganta e uns dez ecos) vira a onda. Não usa nada da Unity, para rodar fora do quadro.
public static partial class Voz {
    public const int Rate = 22050;
    /// Jeito de falar de uma pessoa: altura, tamanho da garganta (menor que 1 é gente grande), pressa e melodia.
    public struct Tom { public float f0, size, speed, range, breath; }
    public static Tom TomDe(string name, bool big = false, bool strong = false, bool small = false) {
        uint h = 2166136261; foreach (char c in Plain((name ?? "").Trim().ToLowerInvariant())) h = (h ^ c) * 16777619; float A(int k) => ((h >> k) & 255) / 255f;
        var t = new Tom { speed = .88f + .11f * A(3), range = .85f + .4f * A(9), breath = .6f + .7f * A(15) }; if (small) { t.f0 = 215 + 30 * A(0); t.size = 1.2f; t.speed *= 1.08f; } else if (big) { t.f0 = 84 + 10 * A(0); t.size = .9f; t.speed *= .94f; } else if (strong) { t.f0 = 92 + 10 * A(0); t.size = .94f; } else { float k = A(0); t.f0 = 104 + 36 * k; t.size = .97f + .07f * k; }
        return t;
    }
    /// Um som da fala: qual é, se leva a força da palavra e se fecha a palavra ou a frase.
    public class Som { public char p; public int force; /* 0 fraca, 1 normal, 2 a mais forte */ public bool last, ends; public float dur = 1, pause; public char mark; public bool wh; }

    // ---------- posições da boca ----------
    class Ph { public float f1, f2, f3, b1, b2, b3, len, nas, loud = 1; public int kind; /* 0 vogal, 1 deslizante, 2 nasal, 3 líquida, 4 chiado, 5 estalo, 6 sopro */ public bool voz; public float locus, pull; public float[] hiss; /* frequência, largura, força */ public float puff, gain; }
    static readonly Dictionary<char, Ph> Sons = new Dictionary<char, Ph> {
        ['a'] = V(740, 1330, 2500, 118), ['A'] = V(590, 1390, 2480, 74), ['E'] = V(555, 1830, 2580, 112), ['e'] = V(395, 2030, 2620, 100), ['i'] = V(285, 2260, 2980, 96), ['I'] = V(320, 2120, 2800, 66), ['O'] = V(570, 950, 2470, 114), ['o'] = V(405, 830, 2430, 102), ['u'] = V(310, 760, 2350, 98), ['U'] = V(345, 860, 2350, 66),
        ['ã'] = V(530, 1330, 2500, 112, 1), ['ẽ'] = V(410, 2060, 2650, 104, 1), ['ĩ'] = V(300, 2250, 2950, 104, 1), ['õ'] = V(430, 840, 2450, 108, 1), ['ũ'] = V(320, 770, 2350, 104, 1),
        ['y'] = G(290, 2230, 2920, 58), ['w'] = G(330, 760, 2350, 58), ['ỹ'] = G(310, 2200, 2850, 58, 1), ['ŵ'] = G(350, 780, 2350, 58, 1),
        ['m'] = N(260, 1050, 2150, 68, 950, .75f), ['n'] = N(270, 1500, 2500, 60, 1750, .55f), ['J'] = N(280, 2050, 2750, 74, 2250, .3f), ['N'] = N(280, 1600, 2500, 34, 1900, .8f),
        ['l'] = new Ph { kind = 3, voz = true, f1 = 330, f2 = 1250, f3 = 2700, b1 = 70, b2 = 140, b3 = 200, len = 58, locus = 1300, pull = .45f, loud = .55f }, ['L'] = new Ph { kind = 3, voz = true, f1 = 290, f2 = 2000, f3 = 2750, b1 = 70, b2 = 160, b3 = 220, len = 72, locus = 2150, pull = .3f, loud = .5f }, ['r'] = new Ph { kind = 3, voz = true, f1 = 320, f2 = 1450, f3 = 2300, b1 = 90, b2 = 170, b3 = 240, len = 26, locus = 1550, pull = .55f, loud = .22f },
        ['s'] = C(95, false, 1650, .35f, 330, .30f, 4700, 900, .35f, 6500, 1500, 1, 8600, 2200, .7f), ['z'] = C(74, true, 1650, .35f, 270, .18f, 4700, 900, .35f, 6500, 1500, 1, 8600, 2200, .7f),
        ['S'] = C(98, false, 1950, .3f, 320, .34f, 2650, 420, .8f, 3900, 900, 1, 6200, 1800, .4f), ['Z'] = C(76, true, 1950, .3f, 270, .2f, 2650, 420, .8f, 3900, 900, 1, 6200, 1800, .4f),
        ['f'] = C(92, false, 1000, .6f, 330, .085f, 1400, 1400, .5f, 4600, 3500, .9f, 8000, 4000, 1), ['v'] = C(62, true, 1000, .6f, 270, .045f, 1400, 1400, .5f, 4600, 3500, .9f, 8000, 4000, 1),
        ['R'] = new Ph { kind = 6, f1 = 520, f2 = 1300, f3 = 2450, b1 = 220, b2 = 160, b3 = 200, len = 74, locus = 1300, pull = 1, gain = .5f },
        ['p'] = P(76, false, 900, .55f, .10f, 14, 900, 1100, 1, 2400, 2500, .4f, 5000, 4000, .2f), ['b'] = P(62, true, 900, .55f, .07f, 0, 900, 1100, 1, 2400, 2500, .4f, 5000, 4000, .2f),
        ['t'] = P(72, false, 1750, .4f, .26f, 14, 3700, 1200, .7f, 5200, 1800, 1, 7600, 2500, .7f), ['d'] = P(56, true, 1750, .4f, .13f, 0, 3500, 1200, .7f, 5000, 1800, 1, 7600, 2500, .6f),
        ['k'] = P(74, false, 0, .85f, .26f, 24, 0, 300, 1, 0, 800, .35f, 6000, 3000, .1f), ['g'] = P(56, true, 0, .85f, .15f, 0, 0, 300, 1, 0, 800, .35f, 6000, 3000, .1f),
        ['T'] = P(60, false, 2050, .3f, .36f, 66, 2700, 420, .85f, 3900, 900, 1, 6200, 1800, .5f), ['D'] = P(46, true, 2050, .3f, .22f, 48, 2700, 420, .85f, 3900, 900, 1, 6200, 1800, .4f),
    };
    static Ph V(float a, float b, float c, float len, float nas = 0) => new Ph { kind = 0, voz = true, f1 = a, f2 = b, f3 = c, b1 = nas > 0 ? 110 : 75, b2 = nas > 0 ? 140 : 95, b3 = 150, len = len, nas = nas, loud = nas > 0 ? .9f : 1 };
    static Ph G(float a, float b, float c, float len, float nas = 0) { var p = V(a, b, c, len, nas); p.kind = 1; p.loud = .8f; return p; }
    static Ph N(float a, float b, float c, float len, float locus, float pull) => new Ph { kind = 2, voz = true, f1 = a, f2 = b, f3 = c, b1 = 60, b2 = 260, b3 = 280, len = len, nas = 1, locus = locus, pull = pull, loud = .42f };
    static Ph C(float len, bool v, float locus, float pull, float f1, float gain, params float[] h) => new Ph { kind = 4, voz = v, f1 = f1, f2 = locus, f3 = 2550, b1 = v ? 90 : 220, b2 = 130, b3 = 200, len = len, locus = locus, pull = pull, gain = gain, hiss = h, loud = v ? .28f : 0 };
    static Ph P(float len, bool v, float locus, float pull, float gain, float puff, params float[] h) => new Ph { kind = 5, voz = v, f1 = v ? 200 : 300, f2 = locus, f3 = 2600, b1 = v ? 80 : 200, b2 = 130, b3 = 200, len = len, locus = locus, pull = pull, gain = gain, hiss = h, puff = puff, loud = v ? .16f : 0 };

    // ---------- da frase ao som ----------
    class Seg { public float f1, f2, f3, b1, b2, b3, nas, av, ah, af, dur; public float[] hiss; public int kind; public bool voz; public Som som; public float edge = 45; }
    public static float[] Falar(string text, Tom t) => Onda(Ler(text), t);
    public static float[] Onda(List<Som> l, Tom t) {
        if (l.Count == 0) return new float[0]; var segs = new List<Seg>(); float sp = 1 / Math.Max(.5f, t.speed), sz = t.size;
        // de cada som, um ou mais pedaços; a boca de uma consoante já se prepara para a vogal do lado
        float Near(int i) { for (int d = 1; d < 3; d++) { if (i + d < l.Count && Sons.TryGetValue(l[i + d].p, out var a) && a.kind < 2) return a.f2; if (i - d >= 0 && Sons.TryGetValue(l[i - d].p, out var b) && b.kind < 2) return b.f2; } return 1400; }
        for (int i = 0; i < l.Count; i++) {
            var s = l[i]; if (s.p == '_') { segs.Add(new Seg { f1 = 450, f2 = 1400, f3 = 2500, b1 = 200, b2 = 200, b3 = 200, dur = s.pause * sp, kind = 9, som = s }); continue; } if (!Sons.TryGetValue(s.p, out var p)) continue;
            float f2 = p.f2, len = p.len * sp * s.dur, nf = Near(i); if (p.kind < 2) { if (p.kind == 0) len *= s.force == 2 ? 1.2f : s.force == 1 ? 1.05f : .82f; if (s.ends) len *= 1.32f; } else if (s.ends) len *= 1.15f; float vel = nf > 1700 ? 2250 : nf > 1150 ? 1750 : 1050; if (p.kind > 1) f2 = p.locus <= 0 ? vel * .5f + nf * .5f : p.locus + (nf - p.locus) * p.pull;
            Seg Make(float dur, float av, float ah, float af) => new Seg { f1 = p.f1, f2 = f2, f3 = p.f3, b1 = p.b1, b2 = p.b2, b3 = p.b3, nas = p.nas, av = av, ah = ah, af = af, dur = dur, kind = p.kind, voz = p.voz, som = s, hiss = p.hiss, edge = p.kind == 3 ? s.p == 'r' ? 18 : 30 : p.kind == 1 ? 60 : 45 };
            if (p.kind == 5) {
                var h = p.hiss; if (p.locus <= 0) h = new[] { Math.Max(900, f2), 260, 1, Math.Max(2600, f2 * 1.9f), 900, .35f, 6000, 3000, .08f }; bool joined = i > 0 && (l[i - 1].p == 'N' || l[i - 1].p == 'm' || l[i - 1].p == 'n'); bool africa = s.p == 'T' || s.p == 'D';
                segs.Add(Make(len * (joined ? .62f : 1) * (africa ? .9f : 1), p.loud, 0, 0)); var bu = Make(africa ? p.puff * sp : 11, p.voz ? p.loud : 0, 0, p.gain); bu.hiss = h; segs.Add(bu); if (!africa && p.puff > 0) { bool next = i + 1 < l.Count && l[i + 1].p != '_'; var as_ = Make(p.puff * (next ? 1 : 1.6f), 0, .34f, p.gain * .12f); as_.hiss = h; segs.Add(as_); }
            } else if (p.kind == 6) { var h = Make(len, .0f, p.gain, 0); bool weak = i + 1 >= l.Count || !Vowel(l[i + 1].p); if (weak) { h.ah *= .6f; h.dur *= .8f; } int q = i + 1 < l.Count && Sons.TryGetValue(l[i + 1].p, out var nx) && nx.kind < 2 ? i + 1 : i - 1; if (q >= 0 && q < l.Count && Sons.TryGetValue(l[q].p, out var w) && w.kind < 2) { h.f1 = w.f1 * .6f + 220; h.f2 = w.f2; h.f3 = w.f3; } segs.Add(h); }
            else segs.Add(Make(len, p.loud, 0, p.kind == 4 ? p.gain : 0));
        }
        return Tubo(segs, Melodia(segs, t), t);
    }
    public static bool Vowel(char c) => Sons.TryGetValue(c, out var p) && p.kind == 0;

    /// Altura da voz ao longo da frase: desce devagar, sobe nas sílabas fortes e, na pergunta, sobe na última.
    static float[] Melodia(List<Seg> segs, Tom t) {
        float total = 0; foreach (var s in segs) total += s.dur; int n = (int)(total / Step) + 2; var f = new float[n]; var keys = new List<(float at, float f)>(); float now = 0; int i = 0;
        while (i < segs.Count) {
            int j = i; float len = 0; while (j < segs.Count && segs[j].kind != 9) len += segs[j++].dur; char mark = j < segs.Count ? segs[j].som.mark : '.'; int lastF = -1; bool wh = false; for (int k = i; k < j; k++) { if (segs[k].kind == 0 && segs[k].som.force == 2) lastF = k; wh |= segs[k].som.wh; } float at = now, r = t.range * (mark == '!' ? 1.7f : 1), top = mark == '!' ? 1.08f : 1; bool ask = mark == '?' && !wh, high = true; if (j > i) keys.Add((now, t.f0 * top * (1 + .05f * r)));
            for (int k = i; k < j; k++) { var s = segs[k]; if (s.kind == 0) { float w = len > 0 ? (at - now) / len : 0, b = t.f0 * top * (1.06f - .16f * w), mid = at + s.dur * .45f; if (k == lastF) { if (ask) { keys.Add((at, b * .97f)); keys.Add((at + s.dur * .8f, b * (1 + .52f * r))); } else if (mark == ',') { keys.Add((mid, b * (1 + .07f * r))); keys.Add((at + s.dur, b * (1 + .16f * r))); } else { keys.Add((at + s.dur * .2f, b * (1 + .1f * r))); keys.Add((at + s.dur, b * .9f)); } } else if (s.som.force == 2) { keys.Add((mid, b * (1 + (wh && high ? .34f : .17f) * r))); high = false; } else if (s.som.force == 0) keys.Add((mid, b * (1 - .03f * r))); } at += s.dur; }
            if (j > i) keys.Add((at, t.f0 * (ask ? 1.02f : mark == ',' ? 1.05f : mark == '?' ? .92f : .78f))); now = at; while (j < segs.Count && segs[j].kind == 9) now += segs[j++].dur; i = j;
        }
        if (keys.Count == 0) keys.Add((0, t.f0)); int q = 0; var rnd = new Random(7); float slow = 0, y = keys[0].f; for (int k = 0; k < n; k++) { float at = k * Step; while (q + 1 < keys.Count && keys[q + 1].at < at) q++; float v = keys[q].f; if (q + 1 < keys.Count && at > keys[q].at) { float u = (at - keys[q].at) / Math.Max(1, keys[q + 1].at - keys[q].at); u = u * u * (3 - 2 * u); v += (keys[q + 1].f - v) * Math.Min(1, u); } y += (v - y) * .16f; slow += ((float)rnd.NextDouble() - .5f) * .006f - slow * .05f; f[k] = y * (1 + slow); } return f;
    }

    // ---------- o tubo ----------
    const float Step = 2.5f; // milissegundos entre uma posição e outra
    struct Eco { float a, b, c, y1, y2; public void Set(float f, float bw) { double r = Math.Exp(-Math.PI * bw / Rate), w = 2 * Math.PI * f / Rate; c = (float)(-r * r); b = (float)(2 * r * Math.Cos(w)); a = 1 - b - c; } public float Go(float x) { float y = a * x + b * y1 + c * y2; y2 = y1; y1 = y; return y; } }
    struct Vale { float a, b, c, x1, x2; public void Set(float f, float bw) { double r = Math.Exp(-Math.PI * bw / Rate), w = 2 * Math.PI * f / Rate; float c0 = (float)(-r * r), b0 = (float)(2 * r * Math.Cos(w)), a0 = 1 - b0 - c0; a = 1 / a0; b = -b0 / a0; c = -c0 / a0; } public float Go(float x) { float y = a * x + b * x1 + c * x2; x2 = x1; x1 = x; return y; } }
    /// Eco só de uma faixa, com a mesma força em qualquer altura.
    struct Faixa { float g, b, c, y1, y2, x1, x2; public void Set(float f, float bw) { f = Math.Min(f, Rate * .47f); double r = Math.Exp(-Math.PI * Math.Min(bw, 5000) / Rate), w = 2 * Math.PI * f / Rate; c = (float)(-r * r); b = (float)(2 * r * Math.Cos(w)); g = (float)((1 - r * r) / 2); } public float Go(float x) { float y = g * (x - x2) + b * y1 + c * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; } }
    static float[] Tubo(List<Seg> segs, float[] pitch, Tom t) {
        int m = segs.Count; var st = new float[m + 1]; for (int i = 0; i < m; i++) st[i + 1] = st[i] + segs[i].dur; int frames = (int)(st[m] / Step) + 12, per = (int)(Rate * Step / 1000), n = frames * per; var o = new float[n];
        // o valor de cada medida num instante: parado no meio do som e deslizando perto das bordas
        float Cur(int i, float at, Func<Seg, float> g) {
            var s = segs[i]; float v = g(s), d0 = at - st[i], d1 = st[i + 1] - at; bool soft = s.kind < 2; float Edge(Seg o2, float d) { bool so = o2.kind < 2; float w = soft && so ? Math.Min(s.dur * .5f, 70) : soft ? Math.Min(s.dur * .48f, o2.edge) : Math.Min(s.dur * .5f, 14); float b = soft && so ? (v + g(o2)) / 2 : soft ? g(o2) * .8f + v * .2f : so ? v * .88f + g(o2) * .12f : (v + g(o2)) / 2; if (d >= w) return v; float u = d / w; u = u * u * (3 - 2 * u); return b + (v - b) * u; }
            float x = i > 0 && segs[i - 1].kind != 9 && s.kind != 9 ? Edge(segs[i - 1], d0) : v, z = i + 1 < m && segs[i + 1].kind != 9 && s.kind != 9 ? Edge(segs[i + 1], d1) : v; if (s.kind == 9) { if (d0 < 60 && i > 0) return g(segs[i - 1]); if (i + 1 < m) return g(segs[i + 1]); } return x + z - v;
        }
        var e = new Eco[10]; var np = new Eco(); var nz = new Vale(); var band = new Faixa[3]; var rnd = new Random(11); float phase = 0, av = 0, ah = 0, af = 0, tilt = 0, last = 0, tz = 0, low = 0; int si = 0; np.Set(270, 90); float[] hiss = null, hg = new float[3]; float nzf = 270, jit = 1; double peak = 0;
        for (int fr = 0; fr < frames; fr++) {
            float at = Math.Min(fr * Step, st[m] - .01f); while (si < m - 1 && at >= st[si + 1]) si++; var s = segs[si]; bool over = fr * Step >= st[m]; float f1 = Cur(si, at, x => x.f1) * (.35f + .65f * t.size), f2 = Cur(si, at, x => x.f2) * t.size, f3 = Cur(si, at, x => x.f3) * t.size, nas = Cur(si, at, x => x.nas);
            e[0].Set(f1, Cur(si, at, x => x.b1)); e[1].Set(Math.Max(f2, f1 + 150), Cur(si, at, x => x.b2)); f3 = Math.Max(f3, f2 + 250); e[2].Set(f3, Cur(si, at, x => x.b3)); float f4 = Math.Max(3500 * t.size, f3 + 350); for (int k = 3; k < 10; k++) { float f = f4 + (k - 3) * 1000 * t.size; e[k].Set(Math.Min(f, 10700), f < 10700 ? 180 + (k - 3) * 90 : 4000); } nzf += (270 + 330 * nas - nzf) * .5f; nz.Set(nzf, 90 + 30 * nas);
            if (s.hiss != null && s.hiss != hiss) { hiss = s.hiss; for (int k = 0; k < 3; k++) { band[k].Set(hiss[k * 3], hiss[k * 3 + 1]); hg[k] = hiss[k * 3 + 2] * (float)Math.Sqrt(Rate / 2f / Math.Min(5000, hiss[k * 3 + 1])) * .5f; } }
            float gv = over ? 0 : s.av, gh = over ? 0 : s.ah, gf = over ? 0 : s.af; float force = s.som.force == 2 ? 1.12f : s.som.force == 1 ? 1 : .86f; if (s.kind < 2) { gv *= force; if (s.som.ends) { float u = (at - st[si]) / s.dur; gv *= 1 - .45f * u * u; } } float f0 = pitch[Math.Min(fr, pitch.Length - 1)];
            float kv = gv < av ? .012f : .010f, kf = gf > af ? (s.kind == 5 ? .06f : .010f) : .014f;
            for (int q = 0; q < per; q++) {
                av += (gv - av) * kv; ah += (gh - ah) * .012f; af += (gf - af) * kf; float g = 0; for (int k = 0; k < 4; k++) { phase += f0 * jit / (Rate * 4f); if (phase >= 1) { phase -= 1; jit = 1 + ((float)rnd.NextDouble() - .5f) * .012f; } const float Open = .58f; if (phase < Open) { float u = phase / Open; g += 2 * u - 3 * u * u; } } g *= .25f; float noise = (float)(rnd.NextDouble() * 2 - 1), half = phase < .58f ? 1 : .45f; tilt += (g - tilt) * .62f;
                float src = tilt * av + noise * (ah * .34f + av * .016f * t.breath * half); float y = np.Go(src); y = nz.Go(y); for (int k = 0; k < 10; k++) y = e[k].Go(y); float fn = noise * af * (s.voz ? half : 1), z = 0; if (hiss != null) for (int k = 0; k < 3; k++) z += band[k].Go(fn) * hg[k]; y = y * .55f + z * 1.5f; low += (y - low) * .012f; y -= low; int at2 = fr * per + q; o[at2] = y; if (Math.Abs(y) > peak) peak = Math.Abs(y); last = y; tz = z;
            }
        }
        // iguala o volume: a frase inteira na mesma força, com os picos arredondados
        double sum = 0; int cnt = 0; foreach (var x in o) if (Math.Abs(x) > peak * .03) { sum += x * x; cnt++; } float gain = cnt > 0 ? (float)(.17 / Math.Sqrt(sum / cnt)) : 0; for (int i = 0; i < n; i++) { float x = o[i] * gain; o[i] = (float)Math.Tanh(x * 1.1) * .9f; } int fade = Math.Min(200, n / 2); for (int i = 0; i < fade; i++) { o[i] *= i / (float)fade; o[n - 1 - i] *= i / (float)fade; } return o;
    }
}
