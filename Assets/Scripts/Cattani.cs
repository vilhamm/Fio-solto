using System.Collections.Generic;
using UnityEngine;

/// Cattani: um pouco mais largo que o molde comum, cabelo curto espetado, barba fechada rente e moletom oliva de capuz.
public partial class Boneco {
    static readonly float[] CatW = { 38, 0, 50, 112, 100, 218, 180, 292, 300, 334, 450, 348, 600, 350, 750, 348, 880, 342, 980, 326, 1060, 298, 1130, 250, 1190, 180, 1225, 105, 1238, 35 };
    static readonly float[] CatF = { 38, 0, 90, 45, 170, 73, 270, 89, 380, 95, 492, 97, 584, 91, 660, 93, 748, 95, 792, 95, 825, 97, 862, 101, 905, 98, 962, 99, 1045, 101, 1125, 107, 1185, 99, 1222, 74, 1238, 32 };
    /// Curto dos lados; em cima, tufos em ponta puxados para a frente e para um lado.
    static Mesh Espetado() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 9, 18, 27, 36, 46, 57, 68, 79, 90, 104, 122, 140, 160, 180 }, lo = { 226, 220, 224, 232, 250, 300, 430, 610, 690, 590, 570, 760, 830, 850, 858 }, k = { 0, .55f, 1, 1.05f, 1, .96f, .9f, .85f }; int A = az.Length * 2 - 1, N = k.Length;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) {
            int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], edge = lo[q] + (c > 0 && q < 6 ? 5 * q : 0), y = Mathf.Lerp(edge, 46, Mathf.Pow(n / (N - 1f), .82f)), top = Mathf.InverseLerp(400, 120, y), front = Mathf.InverseLerp(100, 15, az[q]), tuft = n > 0 && (i + n) % 2 == 0 ? 1 : 0; // pontas alternadas
            var p = Skull(y, a, n == 0 ? .001f : k[n] * (Mathf.Lerp(.004f, .017f, top) + .011f * front * top) + tuft * (.003f + .021f * top)); if (tuft > 0) p += new Vector3(-.005f, .003f, .006f) * top; v.Add(p); u.Add(new Vector2(a / 60f, (900 - y) / 300f));
        }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p, p + 1, p + A, p + A + 1); }
        int e = v.Count; v.Add(new Vector3(-.004f, Py(38) + .024f, .004f)); u.Add(new Vector2(0, 2.9f)); for (int i = 0; i + 1 < A; i++) t.AddRange(new[] { (N - 1) * A + i, e, (N - 1) * A + i + 1 }); return Done("Espetado", v, u, t, true);
    }
    /// Barba rente no maxilar: quase colada na pele, sem passar do queixo.
    static Mesh BarbaRente() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 12, 26, 42, 58, 74, 90, 98 }, hi = { 1130, 1132, 1130, 1092, 1020, 935, 840, 800 }, lo = { 1236, 1236, 1232, 1222, 1196, 1130, 1010, 920 }, fat = { 0, .8f, 1, .7f }; int A = az.Length * 2 - 1, N = fat.Length;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) { int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], y = Mathf.Lerp(hi[q], lo[q], n / (N - 1f)); var p = Skull(y, a, fat[n] * .0028f + .0005f); if (n == N - 1) p.y -= Mathf.InverseLerp(75, 0, az[q]) * .006f; v.Add(p); u.Add(new Vector2(a / 60f, (900 - y) / 300f)); }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p + A, p + A + 1, p, p + 1); } return Done("BarbaRente", v, u, t, true);
    }

    void Cattani() {
        Transform J(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; } const string C = "cat_corpo"; body = J("Corpo", root); chest = J("Tronco", body); head = J("Cabeca", root); Rect rib = new Rect(96, 64, 32, 32), side = new Rect(0, 0, 40, 58);
        Put(body, "CtQuadril", () => Loft("Quadril", Calca, 11, 1.02f, 0, 0, .192f, .138f, .95f, 0, -.004f, .212f, .148f, .87f, 0, -.008f, .214f, .146f, .80f, 0, 0, .135f, .095f), C);
        Put(chest, "CtMoletom", () => Loft("Moletom", Camisa, 14, .530f, 0, -.016f, .098f, .080f, .508f, 0, -.016f, .152f, .098f, .468f, 0, -.012f, .218f, .118f, .40f, 0, -.004f, .242f, .140f, .30f, 0, .004f, .244f, .156f, .18f, 0, .012f, .240f, .162f, .06f, 0, .012f, .240f, .168f, -.03f, 0, .008f, .246f, .176f, -.075f, 0, .004f, .236f, .170f, -.105f, 0, .002f, .224f, .160f), C);
        Put(chest, "CtPescoco", () => Loft("Pescoco", Pele, 9, .60f, 0, -.012f, .076f, .068f, .545f, 0, -.012f, .082f, .072f, .49f, 0, -.012f, .098f, .078f), C);
        Put(chest, "CtGola", () => Loft("Gola", side, 12, .578f, 0, -.030f, .100f, .092f, .572f, 0, -.030f, .122f, .112f, .540f, 0, -.026f, .146f, .126f, .500f, 0, -.018f, .156f, .122f), C);
        Put(chest, "CtCapuz", () => Loft("Capuz", side, 10, .590f, 0, -.110f, .070f, .030f, .575f, 0, -.128f, .118f, .058f, .520f, 0, -.150f, .142f, .074f, .440f, 0, -.156f, .122f, .064f, .375f, 0, -.140f, .070f, .040f), C);
        try { Wide = CatW; Front = CatF; Put(head, "CtRosto", Skin, "cat_rosto"); Put(head, "CtCabelo", Espetado, "cat_cabelo", true); Put(head, "CtBarba", BarbaRente, "cat_barba", true); Put(head, "CtOrelhaE", () => Ear(-1), C, true); Put(head, "CtOrelhaD", () => Ear(1), C, true); } finally { Wide = Victor; Front = VictorF; }
        for (int i = 0; i < 2; i++) {
            thigh[i] = J("Coxa", root); shin[i] = J("Canela", root); boot[i] = J("Bota", root); arm[i] = J("Braco", root); fore[i] = J("Antebraco", root);
            Put(thigh[i], "CtCoxa", () => Loft("Coxa", Calca, 9, .05f, 0, 0, .080f, .088f, -.04f, 0, -.006f, .114f, .126f, -.20f, 0, 0, .106f, .116f, -La, 0, .004f, .077f, .083f, -La - .04f, 0, 0, .054f, .054f), C);
            Put(shin[i], "CtCanela", () => Loft("Canela", Calca, 8, .03f, 0, .004f, .056f, .060f, -.03f, 0, 0, .077f, .082f, -.16f, 0, -.010f, .076f, .082f, -Lb + .02f, 0, .004f, .072f, .088f, -Lb - .012f, 0, .010f, .074f, .098f), C);
            Put(boot[i], "CtTenis", () => Loft("Tenis", Couro, 8, .08f, 0, 0, .050f, .054f, .02f, 0, .004f, .052f, .062f, -.02f, 0, .045f, .058f, .122f, -.055f, 0, .050f, .062f, .140f, -.08f, 0, .050f, .062f, .140f), C);
            Put(arm[i], "CtManga", () => Loft("Manga", side, 9, .050f, 0, 0, .036f, .046f, .026f, 0, 0, .068f, .078f, -.05f, 0, 0, .084f, .090f, -.18f, 0, 0, .080f, .084f, -Ua, 0, 0, .072f, .074f, -Ua - .04f, 0, 0, .045f, .045f), C);
            Put(fore[i], "CtMangaB", () => Loft("MangaB", side, 9, .035f, 0, 0, .046f, .048f, -.03f, 0, 0, .073f, .075f, -.13f, 0, 0, .067f, .068f, -Ub + .035f, 0, 0, .059f, .061f, -Ub + .025f, 0, 0, .048f, .050f), C); Put(fore[i], "CtPunho", () => Loft("Punho", rib, 9, -Ub + .040f, 0, 0, .049f, .052f, -Ub - .012f, 0, 0, .044f, .048f), C);
            Put(fore[i], "CtMao", () => Loft("Mao", Mao, 7, -Ub + .02f, 0, 0, .026f, .034f, -Ub - .04f, 0, .002f, .024f, .048f, -Ub - .10f, 0, .006f, .021f, .046f, -Ub - .155f, 0, .014f, .014f, .037f), C); Put(fore[i], "CtDedao", () => Loft("Dedao", Mao, 5, -Ub - .01f, 0, .027f, .013f, .015f, -Ub - .06f, 0, .057f, .013f, .014f, -Ub - .095f, 0, .065f, .009f, .010f), C);
        } Pose(Modo.Parado, 0, 0);
    }
}
