using System.Collections.Generic;
using UnityEngine;

/// Trevisol: metade da altura dos outros e a mesma largura. Só pernas, tronco e braços encurtam; o rosto da foto não é esticado nem achatado.
public partial class Boneco {
    /// Alturas do esqueleto. Cada molde pode trocar as suas antes de montar as peças.
    public float hipY = Hip, waist = Waist, neckY = NeckY, la = La, lb = Lb, ua = Ua, ub = Ub; bool small;
    static readonly float[] TreW = { 38, 0, 50, 110, 100, 215, 180, 290, 300, 332, 450, 345, 600, 346, 750, 344, 890, 330, 990, 292, 1095, 232, 1175, 165, 1225, 85, 1238, 30 };
    static readonly float[] TreF = { 38, 0, 90, 44, 170, 72, 270, 88, 380, 94, 492, 97, 584, 91, 660, 93, 748, 95, 792, 95, 825, 97, 862, 100, 905, 97, 962, 97, 1045, 95, 1125, 100, 1185, 91, 1222, 66, 1238, 26 };
    /// Cabelo curto dos lados e cheio em cima, jogado para um lado.
    static Mesh Jogado() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 11, 22, 33, 45, 57, 68, 79, 90, 104, 122, 140, 160, 180 }, lo = { 222, 216, 214, 226, 270, 400, 600, 690, 590, 570, 760, 830, 850, 858 }, k = { 0, .5f, 1, 1.06f, 1, .95f, .9f }; int A = az.Length * 2 - 1, N = k.Length;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) {
            int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], edge = lo[q] + (c < 0 && q < 5 ? 14 * q : 0), y = Mathf.Lerp(edge, 46, Mathf.Pow(n / (N - 1f), .8f)), top = Mathf.InverseLerp(400, 110, y), front = Mathf.InverseLerp(110, 20, az[q]), lift = 1 + .28f * Mathf.Sin(a * Mathf.Deg2Rad), wave = ((i * 5 + n * 3) % 4 - 1.5f) * .0022f * top;
            v.Add(Skull(y, a, n == 0 ? .001f : k[n] * (Mathf.Lerp(.005f, .026f, top) + .013f * front * top) * lift + wave)); u.Add(new Vector2(a / 60f, (900 - y) / 300f));
        }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p, p + 1, p + A, p + A + 1); }
        int e = v.Count; v.Add(new Vector3(-.006f, Py(38) + .028f, .002f)); u.Add(new Vector2(0, 2.9f)); for (int i = 0; i + 1 < A; i++) t.AddRange(new[] { (N - 1) * A + i, e, (N - 1) * A + i + 1 }); return Done("Cabelo", v, u, t, true);
    }

    void Small() {
        small = true; hipY = .30f; waist = .33f; neckY = .60f; la = .115f; lb = .105f; ua = .14f; ub = .12f;
        Transform J(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; } const string C = "tre_corpo"; body = J("Corpo", root); chest = J("Tronco", body); head = J("Cabeca", root); Rect chain = new Rect(96, 64, 32, 32);
        Put(body, "TrQuadril", () => Loft("Quadril", Calca, 10, .37f, 0, 0, .186f, .130f, .30f, 0, -.004f, .204f, .140f, .24f, 0, -.004f, .196f, .134f, .20f, 0, 0, .13f, .09f), C);
        Put(chest, "TrCamiseta", () => Loft("Camiseta", Camisa, 14, .252f, 0, -.012f, .090f, .072f, .234f, 0, -.012f, .142f, .090f, .200f, 0, -.012f, .204f, .108f, .145f, 0, -.004f, .222f, .130f, .06f, 0, .004f, .222f, .146f, -.03f, 0, .006f, .230f, .156f, -.105f, 0, .004f, .242f, .168f, -.128f, 0, .004f, .243f, .170f), C);
        Put(chest, "TrPescoco", () => Loft("Pescoco", Pele, 9, .345f, 0, -.012f, .070f, .062f, .275f, 0, -.014f, .076f, .067f, .228f, 0, -.012f, .092f, .074f), C); Put(chest, "TrCorrente", () => Loft("Corrente", chain, 10, .262f, 0, -.013f, .083f, .073f, .257f, 0, -.012f, .087f, .077f), C);
        try { Wide = TreW; Front = TreF; Put(head, "TrRosto", Skin, "tre_rosto"); Put(head, "TrCabelo", Jogado, "tre_cabelo", true); Put(head, "TrOrelhaE", () => Ear(-1), C, true); Put(head, "TrOrelhaD", () => Ear(1), C, true); } finally { Wide = Victor; Front = VictorF; }
        float a1 = la, b1 = lb, a2 = ua, b2 = ub;
        for (int i = 0; i < 2; i++) {
            thigh[i] = J("Coxa", root); shin[i] = J("Canela", root); boot[i] = J("Bota", root); arm[i] = J("Braco", root); fore[i] = J("Antebraco", root);
            Put(thigh[i], "TrShorts", () => Loft("Shorts", Calca, 10, .03f, 0, 0, .074f, .082f, -.03f, 0, -.004f, .106f, .114f, -.098f, 0, 0, .104f, .110f), C); Put(thigh[i], "TrJoelho", () => Loft("Joelho", Pele, 8, -.07f, 0, 0, .080f, .084f, -a1, 0, .002f, .070f, .074f, -a1 - .03f, 0, 0, .05f, .05f), C);
            Put(shin[i], "TrCanela", () => Loft("Canela", Pele, 8, .02f, 0, .002f, .052f, .056f, -.02f, 0, -.004f, .070f, .076f, -.06f, 0, -.004f, .060f, .064f, -b1 + .01f, 0, 0, .046f, .050f), C);
            Put(boot[i], "TrTenis", () => Loft("Tenis", Couro, 8, .05f, 0, 0, .050f, .054f, .02f, 0, .008f, .054f, .074f, -.02f, 0, .045f, .056f, .120f, -.055f, 0, .050f, .060f, .138f, -.08f, 0, .050f, .060f, .138f), C);
            Put(arm[i], "TrManga", () => Loft("Manga", Camisa, 9, .036f, 0, 0, .036f, .046f, .016f, 0, 0, .062f, .070f, -.04f, 0, 0, .076f, .080f, -.112f, 0, 0, .084f, .086f), C); Put(arm[i], "TrCotovelo", () => Loft("Cotovelo", Braco, 8, -.085f, 0, 0, .058f, .058f, -a2, 0, 0, .051f, .052f, -a2 - .03f, 0, 0, .03f, .03f), C);
            Put(fore[i], "TrAntebraco", () => Loft("Antebraco", Braco, 8, .03f, 0, 0, .036f, .038f, -.02f, 0, 0, .054f, .055f, -.07f, 0, 0, .047f, .048f, -b2, 0, 0, .033f, .036f), C);
            Put(fore[i], "TrMao", () => Loft("Mao", Mao, 7, -b2 + .02f, 0, 0, .024f, .031f, -b2 - .03f, 0, .002f, .023f, .044f, -b2 - .075f, 0, .006f, .021f, .042f, -b2 - .115f, 0, .012f, .014f, .033f), C); Put(fore[i], "TrDedao", () => Loft("Dedao", Mao, 5, -b2 - .005f, 0, .025f, .013f, .014f, -b2 - .045f, 0, .050f, .013f, .013f, -b2 - .072f, 0, .057f, .009f, .009f), C);
        } Pose(Modo.Parado, 0, 0);
    }
}
