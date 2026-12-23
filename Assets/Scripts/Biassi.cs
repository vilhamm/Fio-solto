using System.Collections.Generic;
using UnityEngine;

/// Biassi: o molde comum do boneco PS1 com o rosto da foto, careca no alto e só uma coroa de cabelo curto dos lados e atrás.
public partial class Boneco {
    static readonly float[] BiaW = { 38, 0, 50, 112, 100, 218, 180, 292, 300, 332, 450, 344, 600, 340, 750, 336, 880, 322, 980, 298, 1060, 266, 1130, 215, 1190, 150, 1225, 85, 1238, 25 };
    static readonly float[] BiaF = { 38, 0, 90, 46, 170, 75, 270, 90, 380, 95, 492, 97, 584, 91, 660, 93, 748, 95, 792, 94, 825, 95, 862, 99, 905, 97, 962, 97, 1045, 93, 1125, 97, 1185, 87, 1222, 64, 1238, 26 };
    /// Faixa de cabelo de uma têmpora à outra, passando por trás; o alto da cabeça fica de fora.
    static Mesh Coroa() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 66, 74, 86, 98, 110, 122, 137, 152, 166, 180 }, hi = { 520, 445, 410, 405, 412, 424, 445, 470, 492, 502 }, lo = { 640, 690, 612, 606, 690, 800, 838, 846, 862, 868 }, fat = { 0, 0, .3f, .8f, 1, 1, 1, .8f, .4f, 0 }; int A = az.Length * 2 - 1, N = fat.Length;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) {
            int k = i - az.Length + 1, q = az.Length - 1 - Mathf.Abs(k); float a = az[q], y = Mathf.Lerp(lo[q] + (i % 2 * 2 - 1) * 8, hi[q] + (i % 2 * 2 - 1) * 6, n / (N - 1f)), end = i == 0 || i == A - 1 ? .15f : 1; if (k > 0) a = -a;
            v.Add(Skull(y, a, Mathf.Lerp(.0015f, .0095f, fat[n] * end))); u.Add(new Vector2(a / 90f, (900 - y) / 330f));
        }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p, p + 1, p + A, p + A + 1); } return Done("Coroa", v, u, t, true);
    }
    void Shorts(int i) {
        const string C = "bia_corpo"; Put(thigh[i], "BiShorts", () => Loft("Shorts", Calca, 10, .05f, 0, 0, .074f, .082f, -.04f, 0, -.006f, .110f, .120f, -.20f, 0, -.002f, .108f, .115f, -.33f, 0, .002f, .110f, .116f), C); Put(thigh[i], "BiJoelho", () => Loft("Joelho", Pele, 8, -.27f, 0, 0, .082f, .087f, -La, 0, .004f, .066f, .070f, -La - .04f, 0, 0, .05f, .05f), C);
        Put(shin[i], "BiCanela", () => Loft("Canela", Pele, 8, .03f, 0, .004f, .050f, .054f, -.03f, 0, 0, .065f, .069f, -.15f, 0, -.012f, .070f, .076f, -.27f, 0, -.004f, .050f, .054f, -.31f, 0, 0, .043f, .046f, -Lb + .01f, 0, 0, .040f, .043f), C);
    }
    void Bald() {
        const string C = "bia_corpo"; Put(chest, "BiCamiseta", () => Loft("Camiseta", Camisa, 12, .510f, 0, -.012f, .090f, .070f, .490f, 0, -.012f, .142f, .088f, .455f, 0, -.012f, .202f, .106f, .37f, 0, -.004f, .220f, .132f, .24f, 0, .006f, .214f, .148f, .11f, 0, .012f, .216f, .160f, .0f, 0, .008f, .222f, .166f, -.085f, 0, .002f, .224f, .164f), C);
        try { Wide = BiaW; Front = BiaF; Put(head, "BiRosto", Skin, "bia_rosto"); Put(head, "BiCoroa", Coroa, "bia_cabelo", true); Put(head, "BiOrelhaE", () => Ear(-1), C, true); Put(head, "BiOrelhaD", () => Ear(1), C, true); } finally { Wide = Victor; Front = VictorF; }
    }
}
