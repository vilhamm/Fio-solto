using System.Collections.Generic;
using UnityEngine;

/// Emotes: danças, memes e gestos. Cada um é uma função do tempo em batidas que diz onde ficam mãos, pés, quadril, tronco e cabeça;
/// o esqueleto resolve cotovelos e joelhos para o corpo de cada boneco (normal, largo, forte, baixinho ou o de peças lisas).
public class Emote {
    public string name; public float bpm; public Tune tune; public System.Action<float, Gesto> pose; public bool far; /* far: a fala no alto fica mais tempo */
    Emote(string n, float b, System.Action<float, Gesto> p, Tune t = null) { name = n; bpm = b; pose = p; tune = t; if (t != null) t.bpm = b; }
    public const int PerPage = 8; public static readonly string[] Pages = { "Danças", "Memes", "Gestos" };
    static float S(float x) => Mathf.Sin(x * Mathf.PI * 2); static float C(float x) => Mathf.Cos(x * Mathf.PI * 2); static float Up(float x) => Mathf.Max(0, S(x)); static float E(float x) => Mathf.SmoothStep(0, 1, x);
    /// Um valor por batida, com a troca rápida no começo dela.
    static float Q(float b, float snap, params float[] v) { int n = v.Length, i = Mathf.FloorToInt(b); float k = E((b - i) / snap); i = (i % n + n) % n; return Mathf.Lerp(v[(i + n - 1) % n], v[i], k); }
    const int A = Gesto.Braco, H = Gesto.Rosto, B = Gesto.Quadril, T = Gesto.Peito;

    public const int Siu = 11, SeisSete = 10, Conta = 13, Aura = 15, Riso = 20, Choro = 21, Sono = 24, TPose = 12, Palmas = 19;
    /// O número do emote é a posição aqui, contando do 1.
    public static readonly Emote[] All = {
        // ---------- danças ----------
        new Emote("Macarena", 103, (b, p) => {
            float m = Mathf.Repeat(b, 16); for (int i = 0; i < 2; i++) { float d = (i == 1 ? 0 : 1); p.To(i, m - d + 16, .45f, A,.02f,.02f,.98f, A,.02f,.02f,.98f, A,.12f,.2f,.93f, A,.12f,.2f,.93f, T,-.17f,.40f,.20f, T,-.17f,.40f,.20f, H,.10f,.12f,-.13f, H,.10f,.12f,-.13f, B,-.13f,.04f,.19f, B,-.13f,.04f,.19f, B,.17f,-.03f,-.17f, B,.17f,-.03f,-.17f, B,.17f,-.03f,-.17f, B,.17f,-.03f,-.17f, B,.17f,-.03f,-.17f, B,.17f,-.03f,-.17f); if (Mathf.Repeat(m - d, 16) is >= 6 and < 8) p.elbow[i] = new Vector3(1, .5f, .1f); p.twist[i] = Mathf.Repeat(m - d, 16) is >= 2 and < 4 ? 90 : 0; }
            float w = m >= 12 ? 1 : .35f; p.sx = .06f * w * S(b / 2); p.hips.z = -9 * w * S(b / 2); p.chest.z = 7 * w * S(b / 2); p.hips.y = 12 * w * S(b / 2); p.down = .02f + .02f * Mathf.Abs(S(b / 2)); float j = Mathf.Clamp01(m - 15); p.turn = 90 * (Mathf.Floor(b / 16) + E(j)); p.jump = .13f * Mathf.Sin(j * Mathf.PI); p.head.x = 3;
        }, new Tune { root = 57, kick = "x...x...x...x...", clap = "....x.......x...", hat = "..x...x...x...x.", perc = "c..c..c...c.c...", bass = "0 . . 0 . . 7 . 5 . . 5 . . 3 .", chord = "0m . . . . . 0m . 5M . . . . . 3M .", lead = "12 . 12 10 . 12 . . 8 . 8 7 . 8 . . 10 . 10 8 . 7 . 5 7 . . . . . . .", wave = 1 }),
        new Emote("Passinho", 130, (b, p) => {
            float l = Mathf.Repeat(b, 16), side = Q(b / 4, .1f, 1, -1, 1, -1); bool cross = l >= 8;
            for (int i = 0; i < 2; i++) { float q = b + i * .5f; p.foot[i] = cross ? new Vector3(-.04f + .16f * C(q), .02f + .10f * Up(q), .10f * S(q + .1f)) : new Vector3(.02f + .10f * Up(b / 2 + i * .5f), .13f * Up(q), .17f * C(q)); p.toe[i] = 26 * Mathf.Max(0, C(q + .25f)) - 14 * Mathf.Max(0, C(q)); p.outw[i] = 14 + 26 * S(b + i * .5f); p.Hand(i, A, .22f + .12f * S(q), -.30f + .26f * S(q + .15f), .50f + .10f * C(q)); }
            p.down = .10f + .035f * C(b * 2); p.hips.y = 20 * S(b); p.chest.y = -26 * S(b); p.chest.x = 9; p.hips.z = 5 * S(b / 2); p.x = .16f * S(b / 8); p.head = new Vector3(4 + 4 * C(b * 2), 12 * side, 6 * S(b / 2));
        }, new Tune { root = 45, kick = "x..x..x...x.x...", snare = "...x..x....x..x.", perc = "c.cc..c.c.ccc.c.", clap = "................................x...............x...............", bass = "0 . . 0 . . 0 . . . 3 . 0 . . .", lead = "12 . . 12 . . 15 . . . 12 . 10 . . . 12 . . 12 . . 15 . . 17 . 15 12 . . .", wave = 0 }),
        new Emote("Robô", 108, (b, p) => {
            const float s = .16f; float[] up = { .46f, -.46f, -.46f, .46f, .46f, .46f, -.46f, -.46f };
            for (int i = 0; i < 2; i++) { float y = Q(b + i * 3, s, up), z = Q(b + i * 2, s, 0, 0, .5f, .5f, 0, .5f, 0, 0); p.Hand(i, A, .53f - z * .45f, y * (1 - z * .4f) + S(b * 4) * .012f, z); p.elbow[i] = y > 0 ? new Vector3(1, -.9f, -.2f) : new Vector3(1, .9f, -.2f); p.foot[i] = new Vector3(.05f, .07f * Up(Mathf.Clamp01(Mathf.Repeat(b / 2 + i * .5f, 1) * 2) * .5f), 0); }
            p.chest.y = Q(b, s, 0, 26, 26, 0, -26, -26, 0, 0); p.chest.x = Q(b, s, 0, 0, 14, 0, 0, 14, 28, 0); p.chest.z = Q(b, s, 0, 0, 0, 12, 0, 0, 0, -12); p.head = new Vector3(Q(b, s, 0, -8, 0, 8, 0, -8, 12, 0), Q(b + .5f, s, 0, 30, -30, 0, 0, -30, 30, 0), 0); p.turn = Q(b / 4, .06f, 0, 24, 0, -24); p.down = Q(b, s, .01f, .04f, .01f, .05f, .01f, .04f, .09f, .02f);
        }, new Tune { root = 48, kick = "x.....x.x.......", snare = "....x.......x...", hat = "x.x.x.x.x.x.x.xx", bass = "0 . 0 12 . 0 . 12 3 . 3 15 . 3 5 .", lead = "24 . . 24 27 . 24 . . . 31 . 29 27 . . 24 . . 24 22 . 24 . . . . . 12 . 12 .", wave = 0, bassWave = 2 }),
        new Emote("Passo da lua", 116, (b, p) => {
            float l = Mathf.Repeat(b, 16), h = Mathf.Repeat(l, 8), g = Mathf.Clamp01(h / 6.5f), spin = E((h - 6.6f) / 1.3f); int k = l < 8 ? 0 : 1; p.turn = 90 + 180 * k + 180 * spin; p.x = k == 0 ? .5f - g : -.5f + g; bool slide = h < 6.6f;
            float q = Mathf.Repeat(h, 2), u = E(Mathf.Repeat(h, 1)); for (int i = 0; i < 2; i++) { bool flat = q < 1 == (i == 0); p.foot[i] = slide ? new Vector3(0, 0, flat ? .17f - .34f * u : -.17f + .34f * u) : new Vector3(-.01f, 0, 0); p.toe[i] = slide ? flat ? 0 : 46 * (1 - .35f * u) : spin < 1 ? 34 : 0; p.outw[i] = 4; }
            p.Hand(1, H, .05f, .235f, .17f); p.elbow[1] = new Vector3(1, .1f, .5f); p.Hand(0, A, .16f, -.9f, .12f + .18f * S(h / 2)); p.chest.x = slide ? 9 : 0; p.head.x = 12; p.down = .035f; p.chest.y = -8 * S(h / 2);
            if (!slide) { p.Hand(0, T, -.05f, .28f, .2f); }
        }, new Tune { root = 54, kick = "x.......x.x.....", snare = "....x.......x...", hat = "x.x.x.x.x.x.x.x.", bass = "0 . . 0 . 3 . 5 . 0 . . 10 . 7 .", chord = "0m . . . . . . 0m . . . . 10M . . .", lead = "24 . . . 22 . 19 . . . . . 15 . 17 . 19 . . . . . . . 17 . 15 . 12 . . .", wave = 3 }),
        new Emote("Fio dental", 128, (b, p) => {
            float w = C(b / 2), z = S(b / 2); for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; p.Hand(i, A, s * w * .72f + .10f, -.72f - .12f * Mathf.Abs(z), s * z * .50f); p.elbow[i] = new Vector3(.4f, 0, -1); p.foot[i] = new Vector3(.07f, 0, 0); p.toe[i] = 0; }
            p.sx = -.10f * w; p.hips.z = 11 * w; p.chest.z = -13 * w; p.down = .05f + .02f * Mathf.Abs(z); p.head = new Vector3(2, 0, 3 * w); p.hips.y = 10 * z;
        }, new Tune { root = 50, kick = "x..x....x.x.....", snare = "....x.......x...", hat = "x.xxx.x.x.x.xxx.", bass = "0 . . . . . 0 . 8 . . . 10 . . .", lead = "24 . 27 . 24 . 31 . . 29 . 27 24 . . . 24 . 27 . 24 . 22 . . 19 . 22 24 . . .", wave = 1, bassWave = 1 }),
        new Emote("Cavalinho", 130, (b, p) => {
            float l = Mathf.Repeat(b, 16); bool lasso = l >= 8; float bo = Mathf.Abs(S(b / 2 + .25f));
            for (int i = 0; i < 2; i++) { float q = b / 2 + i * .5f; p.foot[i] = new Vector3(.13f, .16f * Up(q), .05f + .07f * Up(q)); p.toe[i] = 22 * Up(q); p.outw[i] = 22; p.knee[i] = new Vector3(.55f, 0, 1); }
            p.down = .15f - .05f * bo; p.jump = 0; p.chest.x = 10; p.hips.x = -4; float rein = .035f * C(b);
            for (int i = 0; i < 2; i++) p.Hand(i, T, -.045f, .17f + rein + i * .05f, .36f + i * .03f); if (lasso) { p.Hand(1, A, .02f + .26f * C(b), .82f, .10f + .26f * S(b)); p.elbow[1] = new Vector3(1, -.2f, .2f); p.chest.z = -4 * S(b); p.Hand(0, T, .02f, .16f + rein, .36f); }
            p.head = new Vector3(-2 + 4 * C(b), lasso ? 8 : 0, 0); p.x = .10f * S(b / 8); p.hips.z = 4 * S(b / 2);
        }, new Tune { root = 47, kick = "x...x...x...x...", clap = "....x.......x...", hat = "..x...x...x...x.", bass = ". . 0 0 . . 0 0 . . 0 0 . . 3 5", lead = "12 . . 12 . 12 . . 15 . 12 . 10 . . . 12 . . 12 . 12 . . 17 . 15 . 12 . . .", wave = 2, bassWave = 2 }),
        new Emote("Samba no pé", 104, (b, p) => {
            float q = b * 2; for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; float k = q / 2 + i * .5f; p.foot[i] = new Vector3(.0f, .055f * Up(k), .10f * C(k)); p.toe[i] = 26 * Mathf.Max(0, C(k + .3f)); p.outw[i] = 16; p.Hand(i, A, .78f, .12f + .20f * S(b / 2 + i * .5f), .30f + .10f * C(b / 2)); p.elbow[i] = new Vector3(.2f, -1, -.4f); }
            p.hips = new Vector3(0, 17 * S(q / 2), 9 * S(q / 2 + .12f)); p.chest = new Vector3(-3, -20 * S(q / 2), -7 * S(q / 2 + .12f)); p.down = .035f + .018f * C(q); p.sx = .03f * S(q / 2); p.turn = 28 * S(b / 16); p.head = new Vector3(-3, 10 * S(b / 8), 5 * S(b / 2));
        }, new Tune { root = 55, tom = "....x...y...x...", hat = "xxxxxxxxxxxxxxxx", perc = "c.c.cc.c.c.cc.c.", rim = "x.x..x.x.xx.x.x.", bass = "0 . . 0 . . 0 . 7 . . 7 . . 5 .", chord = ". . 0M . 0M . . 0M . 7M . 7M . . 7M .", lead = "12 . . 16 . 19 . . 21 . 19 . . 16 . . 17 . . 14 . 11 . . 14 . 12 . . . . .", wave = 3 }),
        new Emote("Zumbi", 118, (b, p) => {
            float l = Mathf.Repeat(b, 8), d = Q(b / 4, .12f, 1, -1), j = .06f * Mathf.Abs(S(b / 2)); for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; p.Hand(i, A, .16f + s * d * .42f, .36f + .30f * Mathf.Abs(S(b / 2 + i * .25f)), .50f); p.elbow[i] = new Vector3(1, -.6f, .1f); p.foot[i] = new Vector3(.06f + .05f * Up(b / 2 + i * .5f), .10f * Up(b / 2 + i * .5f), .06f * C(b / 2 + i * .5f)); p.outw[i] = -6; }
            p.chest = new Vector3(14, 24 * d, -7 * d + 5 * S(b)); p.hips.y = -8 * d; p.head = new Vector3(-6, 16 * d, 20 * Q(b, .25f, 1, -1, 1, -1)); p.down = .09f + j; p.sx = .07f * d; p.x = .12f * S(b / 8);
        }, new Tune { root = 49, kick = "x...x...x...x...", snare = "....x.......x...", hat = "..x...x...x...xx", bass = "0 . 0 . 3 . 0 . 5 . 0 . 3 . -2 .", chord = "0m . . . . . . . . . . . . . . . 8M . . . . . . . 10M . . . . . . .", lead = ". . . . . . . . 24 . 23 . 24 . 27 . . . . . . . . . 24 . 20 . 19 . . .", wave = 4 }),
        // ---------- memes ----------
        new Emote("Dab", 84, (b, p) => {
            float k = E(Mathf.Clamp01(Mathf.Repeat(b, 2) / .22f)), dir = Mathf.Floor(b / 2) % 2 == 0 ? 1 : -1; int bent = dir > 0 ? 1 : 0, open = 1 - bent; if (Mathf.Repeat(b, 2) > 1.75f) k = 1 - E((Mathf.Repeat(b, 2) - 1.75f) / .25f) * .6f;
            p.Mix(bent, A, .14f, -.9f, .1f, H, -.20f, .20f, .17f, k); p.elbow[bent] = new Vector3(1, .25f, .55f); p.Mix(open, A, .14f, -.9f, .1f, A, .84f, .50f, .10f, k); p.elbow[open] = new Vector3(.2f, -1, -.4f);
            p.chest = new Vector3(10 * k, 14 * dir * k, -12 * dir * k); p.head = new Vector3(26 * k, 26 * dir * k, -10 * dir * k); p.down = .02f + .05f * k; p.foot[open] = new Vector3(.12f, 0, 0); p.foot[bent] = new Vector3(.03f, 0, .02f); p.sx = -.05f * dir * k;
        }, new Tune { root = 45, kick = "x.....x...x.....", snare = "........x.......", hat = "x.x.x.xxx.x.xxxx", bass = "0 . . . . . 0 . . . 3 . . . . . -2 . . . . . -2 . . . 0 . . . . .", lead = "24 . . . . . . . 27 . . . . . . . 22 . . . . . . . 19 . . . . . . .", wave = 3, bassWave = 1 }),
        new Emote("Seis-sete", 100, (b, p) => {
            float w = S(b / 2); for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; p.Hand(i, A, .12f, -.22f + .24f * w * s, .66f); p.elbow[i] = new Vector3(.4f, -1, -.5f); p.twist[i] = 80; p.foot[i].x = .06f; } p.chest.z = 6 * w; p.hips.z = -3 * w; p.head = new Vector3(-4 + 3 * Mathf.Abs(w), 4 * w, 9 * w); p.down = .015f + .015f * Mathf.Abs(w); p.sx = .02f * w;
        }, new Tune { root = 43, kick = "x......x..x.....", snare = "......x.......x.", hat = "x..x..x.x..x..x.", bass = "0 . . . . . . 0 . . 3 . . . . . -4 . . . . . . -4 . . -2 . . . . .", lead = "24 . . 24 . . 27 . . . . . . . . . 20 . . 20 . . 22 . . . . . . . . .", wave = 3, bassWave = 1 }),
        new Emote("Siiiu!", 60, (b, p) => {
            float l = Mathf.Repeat(b, 4.2f); if (l < .45f) { float k = E(l / .45f); p.down = .22f * k; p.chest.x = 22 * k; for (int i = 0; i < 2; i++) p.Hand(i, A, .25f, -.85f + .1f * k, -.45f * k); }
            else if (l < 1.15f) { float k = (l - .45f) / .7f; p.jump = .55f * 4 * k * (1 - k); p.turn = 360 * E(k); for (int i = 0; i < 2; i++) { p.Hand(i, A, .30f - .2f * k, .82f * Mathf.Sin(Mathf.Min(1, k * 1.6f) * Mathf.PI / 2), .25f); p.elbow[i] = new Vector3(1, -.4f, .1f); p.foot[i] = new Vector3(.04f + .16f * k, 0, -.10f * Mathf.Sin(k * Mathf.PI)); p.toe[i] = 30 * (1 - k); } p.chest.x = -6; }
            else { float k = E((l - 1.15f) / .14f), o = l > 3.8f ? 1 - E((l - 3.8f) / .4f) : 1, t = l < 2.6f ? S(l * 6) * .012f : 0; for (int i = 0; i < 2; i++) { p.Mix(i, A, .1f, .8f, .25f, A, .52f + t, -.78f, -.22f, k); if (o < 1) p.Mix(i, A, .14f, -.97f, .06f, A, .52f, -.78f, -.22f, o); p.elbow[i] = new Vector3(.6f, 0, -1); p.foot[i] = new Vector3(.03f + .19f * o, 0, 0); p.outw[i] = 8 + 14 * o; } p.down = .10f * Mathf.Exp(-(l - 1.15f) * 5); p.chest.x = -9 * o; p.head.x = -14 * o; }
        }, new Tune { beats = 4.2f, shout = 1.15f }),
        new Emote("Pose T", 60, (b, p) => {
            for (int i = 0; i < 2; i++) { p.Hand(i, A, 1, 0, 0); p.elbow[i] = new Vector3(0, -.2f, -1); p.foot[i] = Vector3.zero; p.outw[i] = 0; } p.jump = .10f + .05f * S(b / 6); p.toe[0] = p.toe[1] = 0; p.turn = Q(b / 2, .06f, 0, 45, 0, -45); p.hipsLock = true; p.hang = true;
        }, new Tune { root = 45, beats = 16, chord = "0M . . . . . . . . . . . . . . . 5M . . . . . . . . . . . . . . . 9m . . . . . . . . . . . . . . . 7M . . . . . . . . . . . . . . .", lead = "", wave = 4, slow = true }),
        new Emote("Conta confusa", 72, (b, p) => {
            p.Hand(1, H, -.03f, .015f, .15f); p.elbow[1] = new Vector3(.5f, -1, .1f); p.Hand(0, T, -.13f, .20f, .20f); p.elbow[0] = new Vector3(1, -.6f, .1f); p.head = new Vector3(Q(b / 2, .3f, -8, 4, -10, 2), Q(b / 2, .3f, 0, 22, -20, 8), Q(b / 2, .3f, 6, -10, 12, -6)); p.chest = new Vector3(3, 4 * S(b / 8), 2 * S(b / 4)); p.hips.z = 3; p.sx = .03f; p.foot[0] = new Vector3(.09f, 0, .06f); p.toe[0] = -14 * Up(b); p.outw[0] = 22;
        }, new Tune { root = 60, kick = "x...............", rim = "....x.......x...", hat = "..x...x...x...x.", bass = "-12 . . . . . -5 . -10 . . . . . -3 .", chord = ". . . . 0M . . . . . . . 2m . . .", lead = "16 . . 17 19 . . . 17 . . 16 14 . . . 11 . . 12 14 . . . 16 . . . . . . .", wave = 1 }),
        new Emote("Griddy", 140, (b, p) => {
            float l = Mathf.Repeat(b, 12); bool eyes = l >= 8; for (int i = 0; i < 2; i++) {
                float q = b / 2 + i * .5f, u = Mathf.Repeat(q, 1); if (!eyes) { bool tap = u < .5f; float z = Mathf.Sin(Mathf.Clamp01(u * 2) * Mathf.PI); p.foot[i] = tap ? new Vector3(.03f, .02f, .22f * z) : new Vector3(.03f, .09f * Mathf.Sin((u - .5f) * 2 * Mathf.PI), -.08f * Mathf.Sin((u - .5f) * 2 * Mathf.PI)); p.toe[i] = tap ? -30 * z : 16; p.Hand(i, A, .20f, -.80f + .12f * Mathf.Abs(C(q)), -.62f * C(q) * 1f); p.elbow[i] = new Vector3(.3f, 0, -1); }
                else { p.Hand(i, H, .065f, .125f, .155f); p.elbow[i] = new Vector3(1, .15f, .3f); p.foot[i] = new Vector3(.08f, 0, i == 0 ? .1f : -.05f); } }
            p.down = eyes ? .07f + .03f * C(b) : .07f + .03f * C(b); p.chest = eyes ? new Vector3(12, 16 * S(b / 4), 10 * S(b / 4)) : new Vector3(13, 10 * S(b / 2), 0); p.head = new Vector3(eyes ? -6 : 0, 0, eyes ? 8 * S(b / 2) : 5 * S(b / 2)); p.sx = eyes ? .05f * S(b / 4) : 0;
        }, new Tune { beats = 24, root = 46, kick = "x.....x.........x..x......x.....", snare = "........x...............x.......", hat = "x.x.x.x.x.xxx.x.", bass = "0 . . . . . 0 . . . . . . . . . 5 . . 5 . . . . . . 3 . . . . .", lead = "24 . . 27 . . 31 . 29 . . 27 . . 24 . 22 . . 24 . . 27 . 24 . . . . . . .", wave = 3, bassWave = 1 }),
        new Emote("Aura", 126, (b, p) => {
            float l = Mathf.Repeat(b, 16); if (l < 4 || l >= 8 && l < 12) { int a = l < 4 ? 1 : 0; float s = a == 0 ? -1 : 1; p.Hand(a, A, .72f, .10f + .10f * S(b / 2), .55f); p.elbow[a] = new Vector3(0, -1, -.4f); p.twist[a] = -90; p.Hand(1 - a, T, -.02f, .24f + .10f * S(b / 2 + .5f), .28f + .03f * C(b / 2)); p.chest.y = s * 18; p.head = new Vector3(-5, s * 14, 0); p.sx = .05f * s; }
            else if (l < 8) { for (int i = 0; i < 2; i++) { float q = b + i * .5f; p.Hand(i, T, .01f, .27f + .10f * S(q), .30f + .10f * C(q)); p.elbow[i] = new Vector3(1, -.25f, 0); } p.chest.z = 6 * S(b / 2); p.head = new Vector3(-4, 0, 7 * S(b / 2)); }
            else { float k = Mathf.Repeat(l, 2); int a = l < 14 ? 1 : 0; p.Mix(a, H, -.03f, .06f, .17f, A, .45f, .25f, .85f, E((k - .6f) / .4f)); p.elbow[a] = new Vector3(.8f, -.8f, 0); p.Hand(1 - a, B, .20f, .04f, .02f); p.elbow[1 - a] = new Vector3(1, .1f, -.4f); p.head = new Vector3(-3, a == 1 ? 16 : -16, 0); }
            p.down = .03f + .02f * C(b); for (int i = 0; i < 2; i++) p.foot[i] = new Vector3(.07f, 0, 0); p.hips.z = 5 * S(b / 2);
        }, new Tune { root = 42, kick = "x..x..x.x..x..x.", snare = "....x.......x...", hat = "x.x.x.x.x.x.x.x.", perc = "................", bell = "12 . . 12 . . 15 . 12 . . 10 . . 7 . 12 . . 12 . . 17 . 15 . . 12 . . 10 .", bass = "0 . . 0 . . 0 . 0 . . 0 . . 3 . -4 . . -4 . . -4 . -2 . . -2 . . -2 .", bassWave = 1 }),
        new Emote("Mão na cara", 60, (b, p) => {
            float k = E(Mathf.Clamp01(b / .5f)); p.Mix(1, A, .14f, -.97f, .06f, H, -.035f, .15f, .155f, k); p.elbow[1] = new Vector3(.7f, -1, .2f); p.head = new Vector3(24 * k, 10 * S(b * .8f) * E((b - .8f) / .5f), -4); p.chest.x = 9 * k; p.Hand(0, B, .20f, .04f, .02f); p.elbow[0] = new Vector3(1, .1f, -.4f); p.hips.z = -3; p.sx = -.02f; p.chest.x += 2 * S(b / 4);
        }, new Tune { beats = 8, root = 58, lead = "0 . . . -1 . . . -2 . . . -3 . . . - . . . . . . . . . . . . . . .", wave = 5, slow = true }),
        // ---------- gestos ----------
        new Emote("Tchau", 120, (b, p) => { p.Hand(1, A, .38f + .20f * S(b / 1.6f), .72f, .18f); p.elbow[1] = new Vector3(1, -1, 0); p.head = new Vector3(-2, 0, -7 + 3 * S(b / 3.2f)); p.chest.z = -3; p.hips.z = 2; p.jump = 0; p.foot[0].x = .06f; }),
        new Emote("Joinha", 60, (b, p) => { float k = E(b / .3f), n = b < 1.6f ? Mathf.Abs(S(b * 1.25f)) * 7 : 5 * Up(b / 2); p.Mix(1, A, .14f, -.97f, .06f, A, .04f, -.06f, .80f, k); p.elbow[1] = new Vector3(.35f, -1, -.2f); p.head = new Vector3(n, 0, -8); p.Hand(0, B, .20f, .04f, .02f); p.elbow[0] = new Vector3(1, .1f, -.4f); p.chest.x = -2; p.hips.z = 3; p.sx = .025f; }),
        new Emote("Palmas", 150, (b, p) => { float o = Mathf.Abs(C(b / 2)); for (int i = 0; i < 2; i++) { p.Hand(i, T, .012f + .17f * o, .30f, .33f); p.elbow[i] = new Vector3(1, -.9f, -.1f); } p.down = .01f + .012f * (1 - o); p.chest.x = 3 + 2 * S(b / 8); p.head = new Vector3(2 * C(b), 8 * S(b / 16), 4 * S(b / 8)); }, new Tune { clap = "x...", beats = 16 }),
        new Emote("Gargalhada", 60, (b, p) => { float l = Mathf.Repeat(b, 6), back = E((l - 3) / .4f) * (1 - E((l - 5.6f) / .4f)), sh = S(b * 4.5f); p.chest.x = Mathf.Lerp(46, -16, back) + 3 * sh; p.head = new Vector3(Mathf.Lerp(-12, -24, back) + 4 * sh, 0, 5 * S(b * .7f)); p.hips.x = Mathf.Lerp(14, -4, back); p.sz = Mathf.Lerp(-.08f, .02f, back); p.Hand(0, T, -.03f, .08f, .22f); p.elbow[0] = new Vector3(1, 0, -.2f); float tap = Mathf.Abs(S(b * 1.5f)); p.Mix(1, A, .02f, -.62f + .14f * tap, .60f, T, .02f, .12f, .22f, back); p.down = .07f + .012f * sh; for (int i = 0; i < 2; i++) p.foot[i] = new Vector3(.07f, 0, 0); }, new Tune { beats = 6, laugh = true }),
        new Emote("Choro", 60, (b, p) => { float sh = S(b * 2.6f), sob = Up(b / 3); for (int i = 0; i < 2; i++) { p.Hand(i, H, .055f + .008f * S(b * 1.4f + i * .5f), .125f, .15f); p.elbow[i] = new Vector3(.7f, -1, .1f); p.foot[i].x = -.01f; p.outw[i] = -8; } p.chest = new Vector3(18 + 3 * sh * (1 - sob) - 8 * sob, 0, 3 * S(b / 4)); p.head = new Vector3(20 + 2 * sh - 14 * sob, 6 * S(b * .9f), 0); p.down = .05f + .01f * sh; }, new Tune { beats = 12, root = 57, lead = "12 . . . 11 . . . 12 . . . 7 . . . 8 . . . 7 . . . 5 . . . 3 . . . 2 . . . 3 . . . -1 . . . 0 . . .", chord = "0m . . . . . . . . . . . . . . . 5m . . . . . . . . . . . . . . . 7M . . . . . . . . . . . . . . .", wave = 5, slow = true }),
        new Emote("Flexão", 60, (b, p) => { p.plank = .5f + .5f * C(b * .7f); p.head.x = -48; }, new Tune { beats = 1 / .7f * 4, count = 4 }),
        new Emote("Sentar", 60, (b, p) => { p.down = 9; p.chest.x = 9 + 1.5f * S(b / 4); p.hips.x = -6; for (int i = 0; i < 2; i++) { p.foot[i] = new Vector3(-.17f, i * .05f, .34f + i * .09f); p.outw[i] = 50; p.toe[i] = 0; p.knee[i] = new Vector3(1, .55f, .3f); p.Hand(i, A, .10f, -.62f, .62f); } p.head = new Vector3(2, 14 * S(b / 9), 5 * S(b / 7)); }),
        new Emote("Dormir", 60, (b, p) => { float r = S(b / 4); p.down = 9; p.sz = -.12f; p.lie = true; p.hips = new Vector3(-88, 0, 0); p.chest.x = -2 + 2 * r; for (int i = 0; i < 2; i++) { p.foot[i] = new Vector3(.05f, 0, i == 0 ? .62f : .78f); p.toe[i] = i == 0 ? -20 : -68; p.outw[i] = 18; p.knee[i] = new Vector3(.25f, 1, .1f); p.Hand(i, T, i == 0 ? -.02f : .02f, .12f, .21f + .01f * r); p.elbow[i] = new Vector3(1, 0, -.35f); } p.head = new Vector3(4, 12, 6); }, new Tune { beats = 16, root = 60, lead = "16 . . . 14 . . . 12 . . . 14 . . . 16 . . . 19 . . . 16 . . . . . . . 14 . . . 12 . . . 11 . . . 12 . . . 14 . . . 11 . . . 12 . . . . . . .", bass = "0 . . . . . . . 7 . . . . . . . 0 . . . . . . . 7 . . . . . . . 5 . . . . . . . 7 . . . . . . . 7 . . . . . . . 0 . . . . . . .", wave = 3, bassWave = 1, slow = true, snore = true }),
    };
    public static int Count => All.Length; public static Emote Of(int id) => id >= 1 && id <= All.Length ? All[id - 1] : null;
    static readonly Gesto g = new Gesto();
    /// Pose do emote no segundo t, já resolvida para o corpo d.
    public Gesto At(float t, in Corpo d) { g.Clear(); pose(Mathf.Max(0, t) * bpm / 60, g); g.Solve(d); return g; }
}

/// Medidas de um corpo, em metros.
public struct Corpo {
    public float hip, waist, neck, la, lb, ua, ub, hipX, armX, armY, ankle, wide, fat, seat;
    public static readonly Corpo Comum = new Corpo { hip = .93f, waist = .04f, neck = .565f, la = .44f, lb = .41f, ua = .29f, ub = .25f, hipX = .092f, armX = .226f, armY = .425f, ankle = .08f, wide = 1, seat = .15f };
}

/// O que um emote pede ao corpo num instante, e as juntas que saem disso. Lado 0 é o esquerdo. x para fora do corpo, y para cima, z para a frente.
public class Gesto {
    public const int Braco = 0, Rosto = 1, Quadril = 2, Peito = 3; // de onde se mede a mão: ombro (em comprimentos de braço), cabeça, quadril ou cintura (em metros)
    public float turn, x, jump, down, sx, sz, plank; public bool hang, lie, hipsLock; public Vector3 hips, chest, head; public readonly Vector3[] elbow = new Vector3[2], foot = new Vector3[2], knee = new Vector3[2]; public readonly float[] toe = new float[2], outw = new float[2], twist = new float[2];
    readonly Vector3[] ha = new Vector3[2], hb = new Vector3[2]; readonly int[] ma = new int[2], mb = new int[2]; readonly float[] mix = new float[2];
    public void Clear() { turn = x = jump = down = sx = sz = 0; plank = -1; hang = lie = hipsLock = false; hips = chest = head = Vector3.zero; for (int i = 0; i < 2; i++) { elbow[i] = new Vector3(.5f, -1, -.6f); foot[i] = new Vector3(.025f, 0, 0); knee[i] = new Vector3(.15f, 0, 1); toe[i] = twist[i] = 0; outw[i] = 8; Hand(i, Braco, .14f, -.97f, .06f); } }
    public void Hand(int i, int m, float x, float y, float z) { ma[i] = mb[i] = m; ha[i] = hb[i] = new Vector3(x, y, z); mix[i] = 1; }
    public void Mix(int i, int m, float x, float y, float z, int n, float u, float v, float w, float k) { ma[i] = m; ha[i] = new Vector3(x, y, z); mb[i] = n; hb[i] = new Vector3(u, v, w); mix[i] = Mathf.Clamp01(k); }
    /// Uma posição por batida (medida, x, y, z), trocando depressa no começo dela.
    public void To(int i, float b, float snap, params float[] v) { int n = v.Length / 4, k = Mathf.FloorToInt(b); float f = Mathf.SmoothStep(0, 1, (b - k) / snap); k = (k % n + n) % n; int q = (k + n - 1) % n * 4; k *= 4; Mix(i, (int)v[q], v[q + 1], v[q + 2], v[q + 3], (int)v[k], v[k + 1], v[k + 2], v[k + 3], f); }

    // juntas prontas, no espaço dos pés de quem dança
    public Vector3 H, W, crown; public Quaternion P, R, F; public readonly Vector3[] shoulder = new Vector3[2], bend = new Vector3[2], wrist = new Vector3[2], hipJ = new Vector3[2], kneeJ = new Vector3[2], ankle = new Vector3[2]; public readonly Quaternion[] upper = new Quaternion[2], lower = new Quaternion[2], thigh = new Quaternion[2], shin = new Quaternion[2], boot = new Quaternion[2];
    static Vector3 V(int s, Vector3 v) => new Vector3(s * v.x, v.y, v.z);
    /// Duas peças que se dobram: devolve a ponta. back: a dobra é para trás (cotovelo), senão para a frente (joelho).
    static Vector3 Bend(Vector3 a, Vector3 t, float l1, float l2, Vector3 pole, bool back, out Vector3 mid, out Quaternion q1, out Quaternion q2) {
        var d = t - a; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .03f, l1 + l2 - .001f); d = d.sqrMagnitude < 1e-8f ? Vector3.down : d.normalized; float c = Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2 * l1 * L), -1, 1); var o = Vector3.ProjectOnPlane(pole, d); if (o.sqrMagnitude < 1e-5f) o = Vector3.ProjectOnPlane(back ? Vector3.back : Vector3.forward, d); if (o.sqrMagnitude < 1e-5f) o = Vector3.ProjectOnPlane(Vector3.up, d); o.Normalize();
        mid = a + d * (l1 * c) + o * (l1 * Mathf.Sqrt(1 - c * c)); t = a + d * L; var right = back ? Vector3.Cross(d, o) : Vector3.Cross(o, d); Vector3 u = (a - mid).normalized, v = (mid - t).normalized; q1 = Quaternion.LookRotation(Vector3.Cross(right, u), u); q2 = Quaternion.LookRotation(Vector3.Cross(right, v), v); return t;
    }
    public void Solve(Corpo d) {
        float leg = d.la + d.lb, arm = d.ua + d.ub, k = Mathf.Lerp(d.hip / .93f, 1, d.hip < .5f ? .25f : 0), seat = d.seat; Vector3 o0, o1;
        if (plank >= 0) { // flexão: braços e pés no chão, corpo reto
            float high = Mathf.Lerp(d.seat + .07f, arm + .06f, plank), torso = d.waist + d.armY, an = d.ankle + .05f, a = Mathf.Asin(Mathf.Clamp((high - an) / (leg + torso), -1, 1)); var dir = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)); var f0 = new Vector3(0, an, -(leg + torso) * .55f); H = f0 + dir * (leg * .998f); P = Quaternion.LookRotation(Vector3.Cross(Vector3.right, dir), dir); hips = chest = Vector3.zero;
            for (int i = 0; i < 2; i++) { foot[i] = new Vector3(0, 0, f0.z); toe[i] = 72; knee[i] = Vector3.down; elbow[i] = new Vector3(1, .2f, -.8f); }
        } else {
            P = Quaternion.Euler(hips); o0 = P * new Vector3(-d.hipX, 0, 0); o1 = P * new Vector3(d.hipX, 0, 0); float y = Mathf.Max(d.hip - down * k, lie ? seat * .93f : seat); H = new Vector3(sx * k, y, sz * (lie ? 1 : k)); if (lie) H.z = -.08f * k;
        }
        for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; var f = foot[i]; ankle[i] = plank >= 0 ? new Vector3(s * d.hipX, d.ankle + .05f, f.z) : new Vector3(s * (d.hipX + f.x * k), d.ankle + Mathf.Max(0, f.y) * k + (toe[i] > 0 ? .13f * Mathf.Sin(toe[i] * Mathf.Deg2Rad) : .05f * Mathf.Sin(-Mathf.Max(toe[i], -30) * Mathf.Deg2Rad)), f.z * k); }
        if (plank < 0 && !lie) for (int i = 0; i < 2; i++) { // o quadril desce até os pés alcançarem o chão
            var j = P * new Vector3((i == 0 ? -1 : 1) * d.hipX, 0, 0); if (foot[i].y > .05f) continue; float u = ankle[i].x - H.x - j.x, w = ankle[i].z - H.z - j.z, r = leg * .995f, m = r * r - u * u - w * w; float top = ankle[i].y + Mathf.Sqrt(Mathf.Max(0, m)) - j.y; if (top < H.y) H.y = Mathf.Max(top, seat); }
        R = P * Quaternion.Euler(chest); W = H + P * new Vector3(0, d.waist, 0); crown = W + R * new Vector3(0, d.neck, .008f); F = P * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(chest), .35f) * Quaternion.Euler(head);
        for (int i = 0; i < 2; i++) {
            int s = i == 0 ? -1 : 1; shoulder[i] = W + R * new Vector3(s * d.armX, d.armY, -.008f); hipJ[i] = H + P * new Vector3(s * d.hipX, 0, 0);
            Vector3 At(int m, Vector3 v) { if (m == Braco) { v.x += d.fat * Mathf.Clamp01(-v.y * 1.3f - .2f); return shoulder[i] + R * (V(s, v) * arm); } if (m == Rosto) return crown + F * V(s, v); var g = new Vector3(v.x * (v.x > .1f ? d.wide : 1), v.y, v.z * d.wide); return m == Quadril ? H + P * V(s, g) : W + R * V(s, new Vector3(g.x, g.y * d.armY / .425f, g.z)); }
            Vector3 t; if (plank >= 0) t = new Vector3(s * (d.armX + .10f), .07f, shoulder[i].z + .03f); else { t = Vector3.Lerp(At(ma[i], ha[i]), At(mb[i], hb[i]), mix[i]); if (mix[i] < 1) t += R * new Vector3(s * .12f * Mathf.Sin(mix[i] * Mathf.PI) * Mathf.Clamp01((At(ma[i], ha[i]) - At(mb[i], hb[i])).magnitude * 2), 0, 0); }
            wrist[i] = Bend(shoulder[i], t, d.ua, d.ub, (plank >= 0 ? Quaternion.identity : R) * V(s, elbow[i]), true, out bend[i], out upper[i], out lower[i]); if (twist[i] != 0) lower[i] = lower[i] * Quaternion.Euler(0, -s * twist[i], 0);
            ankle[i] = Bend(hipJ[i], ankle[i], d.la, d.lb, V(s, knee[i]), false, out kneeJ[i], out thigh[i], out shin[i]); boot[i] = hang ? Quaternion.Euler(18, 0, 0) : Quaternion.Euler(toe[i], s * outw[i], 0);
        }
        if (turn == 0 && x == 0 && jump == 0) return; var q = Quaternion.Euler(0, turn, 0); var p = new Vector3(x * k, jump * Mathf.Lerp(k, 1, .5f), 0); Vector3 M(Vector3 v) => p + q * v;
        H = M(H); W = M(W); crown = M(crown); P = q * P; R = q * R; F = q * F; for (int i = 0; i < 2; i++) { shoulder[i] = M(shoulder[i]); bend[i] = M(bend[i]); wrist[i] = M(wrist[i]); hipJ[i] = M(hipJ[i]); kneeJ[i] = M(kneeJ[i]); ankle[i] = M(ankle[i]); upper[i] = q * upper[i]; lower[i] = q * lower[i]; thigh[i] = q * thigh[i]; shin[i] = q * shin[i]; boot[i] = q * boot[i]; }
    }
}
