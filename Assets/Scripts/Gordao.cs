using System.Collections.Generic;
using UnityEngine;

/// Gordão: o molde mais largo de todos, de roupa branca de frigorífico, avental e botas de borracha, cachos pretos e queixo duplo. O chefe usa as mesmas peças com a papada enorme.
public partial class Boneco {
    static readonly float[] GorW = { 38, 0, 50, 112, 100, 218, 180, 292, 300, 338, 450, 358, 600, 374, 750, 392, 880, 400, 980, 394, 1060, 366, 1130, 310, 1190, 222, 1225, 120, 1238, 44 };
    static readonly float[] GorF = { 38, 0, 90, 44, 170, 72, 270, 88, 380, 94, 492, 97, 584, 92, 660, 95, 748, 99, 792, 99, 825, 101, 862, 106, 905, 103, 962, 100, 1045, 101, 1125, 104, 1185, 95, 1222, 72, 1238, 30 };
    /// Cachos: a mesma casca, com calombos arredondados e um monte caindo na testa.
    static Mesh Cachos() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 104, 120, 138, 158, 180 }, lo = { 262, 236, 258, 228, 262, 300, 420, 560, 660, 590, 570, 740, 800, 820, 826 }, topete = { 262, 292, 336, 376, 408, 440 }, k = { .15f, .8f, 1, 1.06f, 1.04f, 1, .96f, .9f }; int A = az.Length * 2 - 1, N = k.Length;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) {
            int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], y = Mathf.Lerp(c < 0 && q < 6 ? topete[q] : lo[q] - (q < 5 ? 8 : 0), 46, Mathf.Pow(n / (N - 1f), .85f)), top = Mathf.InverseLerp(430, 110, y), front = Mathf.InverseLerp(110, 10, az[q]), cai = c <= 0 && q < 7 ? Mathf.Sin(Mathf.InverseLerp(-1, 7, q) * Mathf.PI) * Mathf.InverseLerp(60, 200, y) : 0, lump = (Mathf.Sin(i * 2.1f + n * 1.7f) + Mathf.Sin(i * 1.3f - n * 2.3f)) * .5f;
            v.Add(Skull(y, a, k[n] * (Mathf.Lerp(.010f, .040f, top) + .016f * front * top) + cai * (n == 0 ? .016f : .024f) + lump * (.003f + .007f * top))); u.Add(new Vector2(a / 50f, (900 - y) / 240f));
        }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p, p + 1, p + A, p + A + 1); }
        int e = v.Count; v.Add(new Vector3(0, Py(38) + .040f, .004f)); u.Add(new Vector2(0, 3.6f)); for (int i = 0; i + 1 < A; i++) t.AddRange(new[] { (N - 1) * A + i, e, (N - 1) * A + i + 1 }); return Done("Cachos", v, u, t, true);
    }
    /// A papada: rolos de pele do maxilar até o peito. k: 1 no jogador, 2 no chefe.
    static Mesh Papada(float k) => k < 1.5f
        ? Loft("Papada", Pele, 14, .022f, 0, .012f, .072f, .066f, .004f, 0, .024f, .088f, .084f, -.018f, 0, .030f, .096f, .094f, -.038f, 0, .024f, .092f, .088f, -.050f, 0, .012f, .084f, .078f, -.064f, 0, -.004f, .070f, .064f, -.080f, 0, -.012f, .050f, .044f)
        : Loft("Papada", Pele, 16, .024f, 0, .014f, .076f, .070f, .006f, 0, .034f, .100f, .098f, -.020f, 0, .050f, .118f, .122f, -.048f, 0, .050f, .122f, .126f, -.070f, 0, .036f, .110f, .108f, -.088f, 0, .052f, .132f, .134f, -.124f, 0, .066f, .144f, .150f, -.160f, 0, .062f, .136f, .142f, -.186f, 0, .040f, .110f, .110f, -.200f, 0, .020f, .080f, .080f);
    /// Avental de plástico: acompanha a barriga e desce até a coxa.
    static Mesh Avental() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] p = { .40f, .006f, .312f, .204f, .38f, .37f, .012f, .326f, .222f, .42f, .25f, .042f, .352f, .272f, .46f, .13f, .076f, .376f, .318f, .52f, .10f, .082f, .382f, .326f, .86f, .0f, .098f, .392f, .350f, .95f, -.10f, .086f, .390f, .342f, 1, -.20f, .070f, .380f, .330f, 1, -.34f, .064f, .372f, .322f, 1 }; int n = p.Length / 5; const int S = 12;
        for (int i = 0; i < n; i++) for (int s = 0; s <= S; s++) { float a = (s / (float)S * 2 - 1) * 74 * Mathf.Deg2Rad * p[i * 5 + 4]; v.Add(new Vector3(-Mathf.Sin(a) * p[i * 5 + 2], p[i * 5], p[i * 5 + 1] + Mathf.Cos(a) * p[i * 5 + 3])); u.Add(new Vector2((97.5f + s / (float)S * 29) / 128f, 1 - (65.5f + Mathf.InverseLerp(.40f, -.34f, p[i * 5]) * 13) / 128f)); }
        for (int i = 0; i + 1 < n; i++) for (int s = 0; s < S; s++) { int q = i * (S + 1) + s; Quad(t, q + S + 1, q + S + 2, q, q + 1); } return Done("Avental", v, u, t, true);
    }

    void Gordao(bool chefe) {
        Transform J(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; } const string C = "gor_corpo"; body = J("Corpo", root); chest = J("Tronco", body); head = J("Cabeca", root); head.localScale = new Vector3(1.15f, 1.08f, 1.12f); Rect rib = new Rect(96, 80, 32, 16), side = new Rect(0, 0, 33, 58);
        Put(body, "GoQuadril", () => Loft("Quadril", Calca, 12, 1.02f, 0, .02f, .300f, .240f, .92f, 0, .020f, .312f, .226f, .84f, 0, .008f, .290f, .206f, .75f, 0, 0, .18f, .14f), C);
        Put(chest, "GoJaleco", () => Loft("Jaleco", Camisa, 16, .530f, 0, -.012f, .120f, .096f, .505f, 0, -.012f, .196f, .120f, .462f, 0, -.010f, .272f, .150f, .37f, 0, .006f, .316f, .208f, .25f, 0, .038f, .342f, .260f, .12f, 0, .076f, .368f, .310f, .0f, 0, .096f, .382f, .338f, -.10f, 0, .082f, .380f, .330f, -.20f, 0, .044f, .360f, .294f, -.30f, 0, .026f, .352f, .280f), C); Put(chest, "GoAvental", Avental, C, true);
        Put(chest, "GoPescoco", () => Loft("Pescoco", Pele, 10, .60f, 0, -.012f, .092f, .082f, .545f, 0, -.004f, .112f, .100f, .485f, 0, -.012f, .134f, .104f), C); Put(chest, "GoGola", () => Loft("Gola", side, 12, .556f, 0, -.010f, .118f, .100f, .546f, 0, -.010f, .134f, .114f, .496f, 0, -.004f, .172f, .134f), C);
        foreach (int s0 in new[] { -1, 1 }) { int s = s0; Put(chest, "GoAlca" + s, () => Loft("Alca", new Rect(96, 64, 32, 16), 5, .530f, s * .150f, .020f, .015f, .012f, .50f, s * .152f, .082f, .015f, .014f, .44f, s * .134f, .164f, .015f, .014f, .385f, s * .114f, .212f, .015f, .010f), C); }
        try { Wide = GorW; Front = GorF; Put(head, "GoRosto", Skin, "gor_rosto"); Put(head, "GoCabelo", Cachos, "gor_cabelo", true); if (chefe) Put(head, "GoPapadao", () => Papada(2), C); else Put(head, "GoPapada", () => Papada(1), C); Put(head, "GoOrelhaE", () => Ear(-1), C, true); Put(head, "GoOrelhaD", () => Ear(1), C, true); } finally { Wide = Victor; Front = VictorF; }
        for (int i = 0; i < 2; i++) {
            thigh[i] = J("Coxa", root); shin[i] = J("Canela", root); boot[i] = J("Bota", root); arm[i] = J("Braco", root); fore[i] = J("Antebraco", root);
            Put(thigh[i], "GoCoxa", () => Loft("Coxa", Calca, 10, .06f, 0, 0, .110f, .130f, -.04f, 0, 0, .158f, .174f, -.20f, 0, 0, .154f, .164f, -La, 0, .004f, .116f, .122f, -La - .05f, 0, 0, .08f, .08f), C);
            Put(shin[i], "GoCanela", () => Loft("Canela", Calca, 9, .035f, 0, .004f, .084f, .088f, -.03f, 0, 0, .116f, .120f, -.14f, 0, -.008f, .114f, .118f, -.20f, 0, -.004f, .104f, .108f), C);
            Put(boot[i], "GoBota", () => Loft("Bota", Couro, 10, .26f, 0, -.004f, .108f, .112f, .245f, 0, -.004f, .114f, .118f, .10f, 0, 0, .092f, .096f, .03f, 0, .010f, .086f, .104f, -.015f, 0, .040f, .086f, .140f, -.05f, 0, .050f, .090f, .160f, -.08f, 0, .050f, .090f, .160f), C);
            Put(arm[i], "GoManga", () => Loft("Manga", side, 10, .040f, 0, 0, .048f, .064f, .016f, 0, 0, .088f, .100f, -.06f, 0, 0, .116f, .122f, -.18f, 0, 0, .114f, .116f, -Ua, 0, 0, .096f, .098f, -Ua - .05f, 0, 0, .06f, .06f), C);
            Put(fore[i], "GoMangaB", () => Loft("MangaB", side, 10, .045f, 0, 0, .062f, .064f, -.03f, 0, 0, .098f, .100f, -.13f, 0, 0, .088f, .090f, -Ub + .045f, 0, 0, .074f, .076f, -Ub + .03f, 0, 0, .060f, .062f), C); Put(fore[i], "GoPunho", () => Loft("Punho", rib, 9, -Ub + .046f, 0, 0, .062f, .064f, -Ub - .008f, 0, 0, .055f, .058f), C);
            Put(fore[i], "GoMao", () => Loft("Mao", Mao, 7, -Ub + .02f, 0, 0, .036f, .044f, -Ub - .04f, 0, .002f, .036f, .060f, -Ub - .10f, 0, .006f, .033f, .057f, -Ub - .155f, 0, .014f, .021f, .043f), C); Put(fore[i], "GoDedao", () => Loft("Dedao", Mao, 5, -Ub - .01f, 0, .034f, .019f, .021f, -Ub - .06f, 0, .070f, .019f, .020f, -Ub - .095f, 0, .078f, .013f, .014f), C);
        } Pose(Modo.Parado, 0, 0);
    }
}
