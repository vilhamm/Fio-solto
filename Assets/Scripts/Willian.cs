using System.Collections.Generic;
using UnityEngine;

/// Willian: o molde musculoso do boneco PS1, com o rosto da foto, cabelo ondulado alto, barba cheia e polo preta justa.
public partial class Boneco {
    bool strong; float ArmX => Gordo ? .312f : molde == "cattani" ? .248f : molde == "biel" ? .148f : strong ? .270f : big ? .292f : .226f; float ArmY => Gordo ? .412f : molde == "cattani" ? .414f : molde == "biel" ? .440f : small ? .165f : strong ? .396f : big ? .410f : .425f; float Splay => Gordo ? 17 : molde == "cattani" ? 5 : strong ? 11 : big ? 13 : 0; float LegOut => Gordo ? 3.4f : molde == "cattani" ? 2.4f : molde == "biel" ? 1.2f : strong ? 3 : big ? 3.4f : 2.2f;
    static readonly float[] WilW = { 38, 0, 50, 112, 100, 220, 180, 296, 300, 336, 450, 350, 600, 350, 750, 348, 880, 346, 980, 338, 1060, 318, 1130, 272, 1190, 205, 1225, 125, 1238, 45 };
    static readonly float[] WilF = { 38, 0, 90, 46, 170, 74, 270, 90, 380, 95, 492, 97, 584, 91, 660, 93, 748, 95, 792, 95, 825, 97, 862, 101, 905, 99, 962, 100, 1045, 103, 1125, 110, 1185, 104, 1222, 80, 1238, 36 };
    /// Cabelo penteado para trás: fino na raiz da testa, alto no topete, ondulado e mais baixo dos lados.
    static Mesh Cabeleira() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 11, 22, 33, 45, 57, 68, 79, 90, 104, 122, 140, 160, 180 }, lo = { 214, 220, 226, 248, 300, 420, 640, 700, 600, 575, 780, 850, 868, 876 }, k = { 0, .45f, 1, 1.08f, 1, .96f, .9f }; int A = az.Length * 2 - 1, N = k.Length;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) {
            int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], y = Mathf.Lerp(lo[q], 46, Mathf.Pow(n / (N - 1f), .85f)), top = Mathf.InverseLerp(420, 90, y), front = Mathf.InverseLerp(100, 20, az[q]), wave = ((i * 5 + n * 3) % 4 - 1.5f) * .0035f;
            v.Add(Skull(y, a, n == 0 ? .001f : k[n] * (Mathf.Lerp(.013f, .034f, top) + .014f * front * top) + wave * Mathf.Min(1, n))); u.Add(new Vector2(a / 60f, (900 - y) / 300f));
        }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p, p + 1, p + A, p + A + 1); }
        int m = v.Count; v.Add(new Vector3(0, Py(38) + .040f, .004f)); u.Add(new Vector2(0, 2.95f)); for (int i = 0; i + 1 < A; i++) t.AddRange(new[] { (N - 1) * A + i, m, (N - 1) * A + i + 1 }); return Done("Cabeleira", v, u, t, true);
    }
    /// Volume da barba por cima do rosto: vai de uma orelha à outra e passa do queixo.
    static Mesh Barba() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 10, 22, 36, 52, 68, 84, 96 }, hi = { 1000, 1010, 1030, 985, 910, 830, 760, 740 }, lo = { 1236, 1236, 1232, 1222, 1196, 1130, 1010, 900 }, fat = { 0, .55f, 1, .95f }; int A = az.Length * 2 - 1, N = fat.Length;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) {
            int c = i - az.Length + 1, q = Mathf.Abs(c); float a = Mathf.Sign(c) * az[q], f = n / (N - 1f), y = Mathf.Lerp(hi[q], lo[q], f), chin = Mathf.InverseLerp(75, 0, az[q]); var p = Skull(y, a, fat[n] * Mathf.Lerp(.007f, .013f, chin)); if (n == N - 1) p.y -= chin * (.020f + (i % 2) * .010f); v.Add(p); u.Add(new Vector2(a / 60f, (900 - y) / 300f));
        }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p + A, p + A + 1, p, p + 1); }
        return Done("Barba", v, u, t, true);
    }

    void Strong() {
        strong = true; Transform J(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; } const string C = "wil_corpo"; body = J("Corpo", root); chest = J("Tronco", body); head = J("Cabeca", root); Rect plain = new Rect(0, 0, 48, 64), pec = new Rect(8, 10, 44, 24), collar = new Rect(96, 64, 32, 16);
        Put(body, "WiQuadril", () => Loft("Quadril", Calca, 12, 1.02f, 0, 0, .190f, .136f, .95f, 0, -.006f, .210f, .148f, .87f, 0, -.012f, .220f, .154f, .80f, 0, 0, .14f, .10f), C);
        Put(chest, "WiCamisa", () => Loft("Camisa", Camisa, 14, .545f, 0, -.022f, .094f, .076f, .522f, 0, -.022f, .152f, .096f, .488f, 0, -.018f, .226f, .118f, .445f, 0, -.012f, .264f, .136f, .40f, 0, -.006f, .276f, .148f, .33f, 0, .002f, .274f, .162f, .24f, 0, .006f, .250f, .154f, .13f, 0, .006f, .208f, .138f, .04f, 0, .004f, .204f, .142f, -.03f, 0, .002f, .226f, .164f, -.092f, 0, .002f, .247f, .186f), C);
        foreach (int s in new[] { -1, 1 }) Put(chest, "WiPeito" + s, () => Loft("Peito", pec, 10, .445f, s * .108f, .070f, .060f, .036f, .405f, s * .112f, .088f, .104f, .064f, .345f, s * .110f, .104f, .116f, .082f, .290f, s * .104f, .100f, .106f, .074f, .262f, s * .098f, .080f, .074f, .044f), C);
        Put(chest, "WiPescoco", () => Loft("Pescoco", Pele, 9, .60f, 0, -.012f, .080f, .072f, .555f, 0, -.012f, .088f, .078f, .50f, 0, -.014f, .104f, .084f), C); Put(chest, "WiGola", () => Loft("Gola", collar, 10, .572f, 0, -.018f, .092f, .080f, .560f, 0, -.018f, .102f, .090f, .522f, 0, -.012f, .124f, .104f), C);
        try { Wide = WilW; Front = WilF; Put(head, "WiRosto", Skin, "wil_rosto"); Put(head, "WiCabelo", Cabeleira, "wil_cabelo", true); Put(head, "WiBarba", Barba, "wil_barba", true); Put(head, "WiOrelhaE", () => Ear(-1), C, true); Put(head, "WiOrelhaD", () => Ear(1), C, true); } finally { Wide = Victor; Front = VictorF; }
        for (int i = 0; i < 2; i++) {
            thigh[i] = J("Coxa", root); shin[i] = J("Canela", root); boot[i] = J("Bota", root); arm[i] = J("Braco", root); fore[i] = J("Antebraco", root);
            Put(thigh[i], "WiCoxa", () => Loft("Coxa", Calca, 10, .05f, 0, 0, .084f, .092f, -.04f, 0, -.004f, .122f, .134f, -.15f, 0, .002f, .126f, .138f, -.30f, 0, .006f, .100f, .108f, -La, 0, .006f, .078f, .084f, -La - .04f, 0, 0, .055f, .055f), C);
            Put(shin[i], "WiCanela", () => Loft("Canela", Calca, 8, .03f, 0, .004f, .058f, .062f, -.03f, 0, 0, .079f, .084f, -.14f, 0, -.016f, .086f, .096f, -.28f, 0, -.006f, .070f, .076f, -Lb + .01f, 0, 0, .070f, .078f), C);
            Put(boot[i], "WiTenis", () => Loft("Tenis", Couro, 8, .08f, 0, 0, .058f, .062f, .02f, 0, .008f, .058f, .078f, -.02f, 0, .045f, .060f, .124f, -.055f, 0, .050f, .064f, .142f, -.08f, 0, .050f, .064f, .142f), C);
            Put(arm[i], "WiManga", () => Loft("Manga", plain, 10, .066f, 0, 0, .034f, .044f, .044f, 0, 0, .070f, .080f, -.005f, 0, 0, .098f, .106f, -.055f, 0, 0, .108f, .112f, -.09f, 0, 0, .106f, .110f, -.120f, 0, .002f, .100f, .104f), C);
            Put(arm[i], "WiBiceps", () => Loft("Biceps", Braco, 10, -.085f, 0, 0, .088f, .090f, -.14f, 0, .012f, .092f, .102f, -.19f, 0, .012f, .088f, .098f, -.245f, 0, .004f, .068f, .074f, -Ua, 0, 0, .062f, .064f, -Ua - .04f, 0, 0, .04f, .04f), C);
            Put(fore[i], "WiAntebraco", () => Loft("Antebraco", Braco, 9, .035f, 0, 0, .046f, .048f, -.02f, 0, 0, .070f, .072f, -.075f, 0, .002f, .080f, .078f, -.15f, 0, 0, .064f, .062f, -Ub, 0, 0, .042f, .046f), C);
            Put(fore[i], "WiMao", () => Loft("Mao", Mao, 7, -Ub + .02f, 0, 0, .030f, .038f, -Ub - .04f, 0, .002f, .028f, .053f, -Ub - .10f, 0, .006f, .025f, .050f, -Ub - .155f, 0, .014f, .017f, .040f), C); Put(fore[i], "WiDedao", () => Loft("Dedao", Mao, 5, -Ub - .01f, 0, .029f, .015f, .017f, -Ub - .06f, 0, .062f, .015f, .016f, -Ub - .095f, 0, .070f, .010f, .011f), C);
        } Pose(Modo.Parado, 0, 0);
    }
}
