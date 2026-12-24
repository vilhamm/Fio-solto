using System.Collections.Generic;
using UnityEngine;

/// Biel: a mesma altura dos outros e quase metade da largura. Cabelo liso comprido repartido ao meio, óculos, camisa branca e gravata vermelha.
public partial class Boneco {
    static readonly float[] BieW = { 38, 0, 50, 104, 100, 196, 180, 256, 300, 290, 450, 304, 600, 306, 750, 300, 880, 282, 980, 250, 1060, 214, 1130, 172, 1190, 120, 1225, 70, 1238, 24 };
    static readonly float[] BieF = { 38, 0, 90, 44, 170, 71, 270, 86, 380, 92, 492, 95, 584, 88, 660, 91, 748, 92, 792, 91, 825, 93, 862, 96, 905, 93, 962, 93, 1045, 90, 1125, 95, 1185, 86, 1222, 62, 1238, 24 };
    /// Casca repartida ao meio que depois cai reta, dos dois lados e atrás, passando dos ombros.
    static Mesh Liso() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 8, 17, 28, 40, 52, 64, 76, 90, 106, 124, 142, 160, 180 }, lo = { 200, 212, 236, 290, 390, 560, 700, 700, 700, 700, 700, 700, 700, 700 }, fall = { 0, 0, 0, 0, 0, 0, .125f, .165f, .185f, .195f, .20f, .205f, .205f, .20f }; int A = az.Length * 2 - 1; const int N = 7, M = 4;
        for (int n = N - 1; n >= 0; n--) for (int i = 0; i < A; i++) { int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], y = Mathf.Lerp(lo[q], 46, Mathf.Pow(n / (N - 1f), .85f)), side = Mathf.InverseLerp(0, 14, az[q]), low = Mathf.InverseLerp(150, 700, y); v.Add(Skull(y, a, (n == 0 && q < 6 ? .004f : .013f + .005f * low) * Mathf.Lerp(.45f, 1, side))); u.Add(new Vector2(i / 5f, (900 - y) / 420f)); }
        // a cortina: só de onde passa a orelha para trás
        for (int m = 1; m <= M; m++) for (int i = 0; i < A; i++) { int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], f = m / (float)M; var p = Skull(lo[q], a, q < 6 ? .002f : .013f); if (q >= 6) { float drop = (fall[q] + (i % 2) * .012f) * 1.0f, back = Mathf.InverseLerp(64, 150, az[q]); p.y -= f * (drop + .095f); p.x *= 1 + .20f * f - .18f * f * back; p.z += (.020f - .046f * back) * Mathf.Sin(f * 1.57f); } v.Add(p); u.Add(new Vector2(i / 5f, .48f - f * .9f)); }
        for (int n = 0; n + 1 < N + M; n++) for (int i = 0; i + 1 < A; i++) { int c0 = Mathf.Abs(i - az.Length + 1), c1 = Mathf.Abs(i + 1 - az.Length + 1); if (n >= N - 1 && Mathf.Min(c0, c1) < 6) continue; int p = n * A + i; Quad(t, p + A, p + A + 1, p, p + 1); }
        int e = v.Count; v.Add(new Vector3(0, Py(38) + .005f, -.004f)); u.Add(new Vector2(0, 2.1f)); for (int i = 0; i + 1 < A; i++) t.AddRange(new[] { i, e, i + 1 }); return Done("Liso", v, u, t, true);
    }
    /// Armação retangular: dois aros, a ponte e as hastes até a orelha.
    static Mesh Oculos() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var ink = new Vector2(72 / 128f, 1 - 80 / 128f); float cy = Py(640); float Z(float x) => .107f - 3.1f * x * x;
        void Bar(Vector3 a, Vector3 b, Vector3 s1, Vector3 s2) { int o = v.Count; foreach (var c in new[] { a, b }) foreach (var (i, j) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { v.Add(c + s1 * i + s2 * j); u.Add(ink); } for (int k = 0; k < 4; k++) { int l = (k + 1) % 4; t.AddRange(new[] { o + k, o + l, o + 4 + k, o + l, o + 4 + l, o + 4 + k }); } t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2, o + 4, o + 5, o + 6, o + 4, o + 6, o + 7 }); }
        var fz = Vector3.forward * .0022f; foreach (int s in new[] { -1, 1 }) {
            (float x, float y)[] r = { (.0085f, .017f), (.013f, .0215f), (.062f, .0215f), (.067f, .017f), (.064f, -.015f), (.058f, -.0205f), (.020f, -.0205f), (.0145f, -.016f) };
            for (int k = 0; k < r.Length; k++) { var a = r[k]; var b = r[(k + 1) % r.Length]; var p = new Vector3(s * a.x, cy + a.y, Z(a.x)); var q = new Vector3(s * b.x, cy + b.y, Z(b.x)); var side = Vector3.Cross(q - p, Vector3.forward).normalized * (k == 1 || k == 2 ? .0022f : .0013f); Bar(p, q, side, fz); }
            Bar(new Vector3(s * .066f, cy + .015f, Z(.066f)), new Vector3(s * .077f, cy + .012f, .058f), Vector3.up * .003f, Vector3.right * .002f); Bar(new Vector3(s * .077f, cy + .012f, .058f), new Vector3(s * .079f, cy + .006f, -.004f), Vector3.up * .003f, Vector3.right * .002f);
        }
        Bar(new Vector3(-.010f, cy + .0165f, Z(.008f)), new Vector3(.010f, cy + .0165f, Z(.008f)), Vector3.up * .0022f, fz); return Done("Oculos", v, u, t, false);
    }
    /// Nó, faixa que alarga e a ponta da gravata, colada na frente da camisa.
    static Mesh Gravata() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] p = { .502f, .013f, .064f, .488f, .017f, .069f, .468f, .010f, .068f, .40f, .015f, .081f, .28f, .021f, .0935f, .14f, .026f, .0925f, .06f, .028f, .0955f, .025f, .001f, .0985f }; int n = p.Length / 3;
        for (int i = 0; i < n; i++) for (int k = -1; k <= 1; k++) { v.Add(new Vector3(k * p[i * 3 + 1], p[i * 3], p[i * 3 + 2] + (k == 0 ? .006f : 0))); u.Add(new Vector2((112 + k * 12) / 128f, 1 - (82 + i * 1.6f) / 128f)); }
        for (int i = 0; i + 1 < n; i++) for (int k = 0; k < 2; k++) { int q = i * 3 + k; Quad(t, q, q + 1, q + 3, q + 4); } return Done("Gravata", v, u, t, true);
    }

    void Biel() {
        Transform J(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; } const string C = "bie_corpo"; body = J("Corpo", root); chest = J("Tronco", body); head = J("Cabeca", root); Rect cuff = new Rect(96, 64, 16, 16), ink = new Rect(112, 64, 16, 16), side = new Rect(2, 0, 30, 64);
        Put(body, "BeQuadril", () => Loft("Quadril", Calca, 10, 1.02f, 0, 0, .104f, .080f, .95f, 0, -.004f, .114f, .084f, .87f, 0, -.004f, .108f, .080f, .80f, 0, 0, .07f, .055f), C); Put(body, "BeCinto", () => Loft("Cinto", ink, 10, 1.030f, 0, 0, .114f, .090f, .996f, 0, 0, .117f, .091f), C);
        Put(chest, "BeCamisa", () => Loft("Camisa", Camisa, 12, .515f, 0, -.012f, .060f, .052f, .498f, 0, -.012f, .092f, .062f, .465f, 0, -.012f, .130f, .070f, .40f, 0, -.004f, .134f, .080f, .30f, 0, .004f, .126f, .086f, .18f, 0, .006f, .112f, .084f, .09f, 0, .006f, .112f, .086f, .035f, 0, .002f, .108f, .082f), C);
        Put(chest, "BePescoco", () => Loft("Pescoco", Pele, 8, .60f, 0, -.012f, .046f, .044f, .53f, 0, -.014f, .046f, .044f, .485f, 0, -.012f, .060f, .052f), C); Put(chest, "BeGola", () => Loft("Gola", cuff, 10, .536f, 0, -.012f, .050f, .049f, .529f, 0, -.012f, .058f, .057f, .497f, 0, -.010f, .076f, .068f), C); Put(chest, "BeGravata", Gravata, C, true);
        try { Wide = BieW; Front = BieF; Put(head, "BeRosto", Skin, "bie_rosto"); Put(head, "BeCabelo", Liso, "bie_cabelo", true); Put(head, "BeOculos", Oculos, C, true); } finally { Wide = Victor; Front = VictorF; }
        for (int i = 0; i < 2; i++) {
            thigh[i] = J("Coxa", root); shin[i] = J("Canela", root); boot[i] = J("Bota", root); arm[i] = J("Braco", root); fore[i] = J("Antebraco", root);
            Put(thigh[i], "BeCoxa", () => Loft("Coxa", Calca, 8, .05f, 0, 0, .040f, .050f, -.04f, 0, -.002f, .055f, .066f, -.22f, 0, 0, .049f, .057f, -La, 0, .002f, .041f, .045f, -La - .03f, 0, 0, .03f, .03f), C);
            Put(shin[i], "BeCanela", () => Loft("Canela", Calca, 8, .025f, 0, .002f, .032f, .034f, -.03f, 0, 0, .041f, .046f, -.16f, 0, -.006f, .042f, .048f, -Lb + .01f, 0, 0, .047f, .056f), C);
            Put(boot[i], "BeSapato", () => Loft("Sapato", Couro, 8, .06f, 0, 0, .036f, .040f, .01f, 0, .010f, .038f, .062f, -.025f, 0, .045f, .040f, .112f, -.058f, 0, .055f, .044f, .136f, -.08f, 0, .055f, .044f, .136f), C);
            Put(arm[i], "BeManga", () => Loft("Manga", side, 8, .034f, 0, 0, .022f, .028f, .014f, 0, 0, .038f, .044f, -.05f, 0, 0, .042f, .046f, -.18f, 0, 0, .038f, .040f, -Ua, 0, 0, .035f, .037f, -Ua - .025f, 0, 0, .024f, .024f), C);
            Put(fore[i], "BeMangaB", () => Loft("MangaB", side, 8, .025f, 0, 0, .025f, .026f, -.02f, 0, 0, .037f, .038f, -.12f, 0, 0, .035f, .036f, -Ub + .02f, 0, 0, .030f, .032f), C); Put(fore[i], "BePunho", () => Loft("Punho", cuff, 8, -Ub + .030f, 0, 0, .033f, .036f, -Ub - .006f, 0, 0, .034f, .037f), C); if (i == 0) Put(fore[i], "BePulseira", () => Loft("Pulseira", ink, 8, -Ub - .008f, 0, 0, .027f, .032f, -Ub - .024f, 0, 0, .026f, .032f), C);
            Put(fore[i], "BeMao", () => Loft("Mao", Mao, 6, -Ub + .02f, 0, 0, .017f, .024f, -Ub - .04f, 0, .002f, .016f, .036f, -Ub - .10f, 0, .006f, .014f, .034f, -Ub - .165f, 0, .012f, .009f, .026f), C); Put(fore[i], "BeDedao", () => Loft("Dedao", Mao, 5, -Ub - .015f, 0, .020f, .009f, .011f, -Ub - .06f, 0, .043f, .009f, .010f, -Ub - .10f, 0, .050f, .006f, .007f), C);
        } Pose(Modo.Parado, 0, 0);
    }
}
