using System.Collections.Generic;
using UnityEngine;

/// O molde largo do boneco PS1: Nikinho, com o rosto da foto, barba, chapéu de palha de aba larga, camiseta comprida e bermuda florida.
public partial class Boneco {
    bool big; public float HipX => Gordo ? .156f : molde == "cattani" ? .098f : molde == "biel" ? .058f : big ? .138f : strong ? .108f : .092f;
    static readonly float[] NikW = { 38, 0, 50, 110, 100, 215, 180, 290, 300, 322, 450, 334, 600, 336, 750, 336, 880, 328, 980, 306, 1060, 276, 1130, 232, 1190, 165, 1225, 95, 1238, 30 };
    static readonly float[] NikF = { 38, 0, 90, 44, 170, 72, 270, 88, 380, 93, 492, 96, 584, 91, 660, 94, 748, 96, 792, 95, 825, 97, 862, 101, 905, 99, 962, 99, 1045, 99, 1125, 103, 1185, 93, 1222, 70, 1238, 30 };
    const float Brim = .197f; static readonly float[] CrownX = { .19f, .086f, .23f, .081f, .256f, .070f, .270f, .050f, .278f, .022f }, CrownZ = { .19f, .106f, .23f, .099f, .256f, .085f, .270f, .060f, .278f, .026f };

    static Mesh Crown() { var p = new List<float>(); for (int i = CrownX.Length - 2; i >= 0; i -= 2) p.AddRange(new[] { CrownX[i], 0, -.004f, CrownX[i + 1], CrownZ[i + 1] }); return Loft("Copa", new Rect(0, 0, 64, 64), 12, p.ToArray()); }
    /// Aba larga, caída dos lados: palha em cima, tecido florido embaixo e o fio preto na beirada.
    static Mesh BrimMesh() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); const int N = 18;
        Vector3 P(int s, float k, float lift) { float a = s * Mathf.PI * 2 / N, x = Mathf.Sin(a), z = Mathf.Cos(a), drop = Mathf.Lerp(z > 0 ? .006f : .022f, .056f, Mathf.Pow(Mathf.Abs(x), 1.6f)); return new Vector3(x * Mathf.Lerp(.080f, .196f, k), Brim - drop * Mathf.Pow(k, 1.35f) + lift, z * Mathf.Lerp(.098f, .212f, k) - .004f); }
        void Ring(float k0, float k1, float l0, float l1, Rect r, bool under) { int b = v.Count; for (int s = 0; s <= N; s++) for (int e = 0; e < 2; e++) { v.Add(P(s, e == 0 ? k0 : k1, e == 0 ? l0 : l1)); float f = s % 6 / 6f; if (s / 6 % 2 == 1) f = 1 - f; u.Add(new Vector2((r.x + 1.5f + f * (r.width - 3)) / 128f, 1 - (r.y + 1.5f + (e == 0 ? k0 : k1) * (r.height - 3)) / 128f)); } for (int s = 0; s < N; s++) { int p = b + s * 2; t.AddRange(under ? new[] { p, p + 2, p + 1, p + 1, p + 2, p + 3 } : new[] { p, p + 1, p + 2, p + 2, p + 1, p + 3 }); } }
        Rect straw = new Rect(0, 0, 64, 64), leaf = new Rect(64, 0, 64, 64), black = new Rect(64, 64, 64, 64); Ring(0, .5f, .003f, .003f, straw, false); Ring(.5f, .96f, .003f, .003f, straw, false); Ring(0, .5f, -.003f, -.003f, leaf, true); Ring(.5f, .96f, -.003f, -.003f, leaf, true); Ring(.96f, 1, .004f, 0, black, false); Ring(.96f, 1, -.004f, 0, black, true);
        return Done("Aba", v, u, t, false);
    }
    static Mesh Patch() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); const int N = 12; void Add(float c, float s) { float x = .031f * c, y = .231f + .025f * s, q = x / T(CrownX, y); v.Add(new Vector3(x, y, T(CrownZ, y) * Mathf.Sqrt(1 - q * q) + .002f)); u.Add(new Vector2((32 - c * 31) / 128f, (32 + s * 31) / 128f)); }
        Add(0, 0); for (int i = 0; i < N; i++) Add(Mathf.Cos(i * Mathf.PI * 2 / N), Mathf.Sin(i * Mathf.PI * 2 / N)); for (int i = 0; i < N; i++) t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % N }); return Done("Emblema", v, u, t, false);
    }

    void Big() {
        big = true; Transform J(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; } const string C = "nik_corpo", H = "nik_chapeu"; body = J("Corpo", root); chest = J("Tronco", body); head = J("Cabeca", root); head.localScale = new Vector3(1.17f, 1.1f, 1.12f); Rect strap = new Rect(96, 64, 32, 16), beads = new Rect(96, 80, 32, 16);
        Put(body, "NkQuadril", () => Loft("Quadril", Calca, 12, 1.02f, 0, .02f, .270f, .215f, .92f, 0, .025f, .280f, .195f, .84f, 0, .012f, .262f, .180f, .76f, 0, 0, .16f, .12f), C);
        Put(chest, "NkCamiseta", () => Loft("Camiseta", Camisa, 14, .520f, 0, -.012f, .110f, .088f, .496f, 0, -.012f, .178f, .108f, .455f, 0, -.010f, .250f, .134f, .37f, 0, .004f, .288f, .178f, .25f, 0, .038f, .314f, .234f, .12f, 0, .072f, .340f, .284f, .0f, 0, .090f, .354f, .312f, -.10f, 0, .074f, .350f, .302f, -.19f, 0, .040f, .328f, .264f), C);
        Put(chest, "NkPescoco", () => Loft("Pescoco", Pele, 9, .60f, 0, -.012f, .074f, .068f, .545f, 0, -.004f, .092f, .086f, .485f, 0, -.012f, .118f, .092f), C);
        try { Wide = NikW; Front = NikF; Put(head, "NkRosto", Skin, "nik_rosto"); Put(head, "NkOrelhaE", () => Ear(-1), C, true); Put(head, "NkOrelhaD", () => Ear(1), C, true); } finally { Wide = Victor; Front = VictorF; }
        Put(head, "NkCopa", Crown, H); Put(head, "NkAba", BrimMesh, H); Put(head, "NkEmblema", Patch, H, true);
        for (int i = 0; i < 2; i++) {
            thigh[i] = J("Coxa", root); shin[i] = J("Canela", root); boot[i] = J("Bota", root); arm[i] = J("Braco", root); fore[i] = J("Antebraco", root);
            Put(thigh[i], "NkBermuda", () => Loft("Bermuda", Calca, 10, .06f, 0, 0, .100f, .120f, -.04f, 0, 0, .142f, .160f, -.20f, 0, 0, .143f, .154f, -.36f, 0, .004f, .140f, .148f), C); Put(thigh[i], "NkJoelho", () => Loft("Joelho", Pele, 8, -.30f, 0, 0, .104f, .108f, -La, 0, .004f, .086f, .090f, -La - .05f, 0, 0, .06f, .06f), C);
            Put(shin[i], "NkCanela", () => Loft("Canela", Pele, 8, .03f, 0, .004f, .064f, .068f, -.03f, 0, 0, .084f, .088f, -.15f, 0, -.014f, .090f, .096f, -.29f, 0, -.004f, .068f, .072f, -Lb + .01f, 0, 0, .058f, .062f), C);
            Put(boot[i], "NkTenis", () => Loft("Tenis", Couro, 8, .07f, 0, 0, .062f, .066f, .02f, 0, .008f, .064f, .082f, -.02f, 0, .045f, .066f, .126f, -.055f, 0, .050f, .070f, .144f, -.08f, 0, .050f, .070f, .144f), C);
            Put(arm[i], "NkManga", () => Loft("Manga", Camisa, 9, .030f, 0, 0, .040f, .056f, .010f, 0, 0, .074f, .086f, -.06f, 0, 0, .098f, .104f, -.23f, 0, 0, .106f, .108f), C); Put(arm[i], "NkCotovelo", () => Loft("Cotovelo", Braco, 8, -.17f, 0, 0, .084f, .084f, -Ua, 0, 0, .070f, .071f, -Ua - .04f, 0, 0, .04f, .04f), C);
            Put(fore[i], "NkAntebraco", () => Loft("Antebraco", Braco, 8, .035f, 0, 0, .046f, .048f, -.04f, 0, 0, .075f, .076f, -.13f, 0, 0, .064f, .064f, -Ub, 0, 0, .043f, .046f), C); bool left = i == 0;
            if (left) { Put(fore[i], "NkRelogio", () => Loft("Relogio", strap, 8, -Ub + .055f, 0, 0, .053f, .055f, -Ub + .025f, 0, 0, .049f, .052f), C); Put(fore[i], "NkVisor", () => Loft("Visor", strap, 4, -Ub + .066f, -.050f, 0, .016f, .030f, -Ub + .014f, -.050f, 0, .016f, .030f), C); } else Put(fore[i], "NkPulseira", () => Loft("Pulseira", beads, 8, -Ub + .042f, 0, 0, .052f, .054f, -Ub + .028f, 0, 0, .050f, .052f), C);
            Put(fore[i], "NkMao", () => Loft("Mao", Mao, 7, -Ub + .02f, 0, 0, .032f, .040f, -Ub - .04f, 0, .002f, .030f, .055f, -Ub - .10f, 0, .006f, .027f, .052f, -Ub - .155f, 0, .014f, .018f, .040f), C); Put(fore[i], "NkDedao", () => Loft("Dedao", Mao, 5, -Ub - .01f, 0, .030f, .016f, .018f, -Ub - .06f, 0, .064f, .016f, .017f, -Ub - .095f, 0, .072f, .011f, .012f), C);
        } Pose(Modo.Parado, 0, 0);
    }
}
