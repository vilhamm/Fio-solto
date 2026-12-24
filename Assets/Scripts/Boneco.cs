using System.Collections.Generic;
using UnityEngine;

/// Personagem no estilo PS1: peças rígidas, texturas de até 128x128 e poses trocadas aos trancos (12 por segundo), sem meio-termo entre elas.
public partial class Boneco {
    public enum Modo { Parado, Andar, Atacar }
    public const float Hip = .93f, La = .44f, Lb = .41f, Ua = .29f, Ub = .25f, Golpe = 1.25f; const float Waist = .97f, NeckY = 1.5f;
    /// Molde com nome: cattani, biel, gordao ou chefe (o Gordão que aparece na fase). Vazio usa os moldes antigos.
    public readonly string molde = ""; public bool Gordo => molde == "gordao" || molde == "chefe";
    public Transform root, body, chest, head; public readonly Transform[] thigh = new Transform[2], shin = new Transform[2], boot = new Transform[2], arm = new Transform[2], fore = new Transform[2];
    public static string Rosto = "psx_rosto";
    static readonly Dictionary<string, Mesh> kept = new Dictionary<string, Mesh>();
    static Mesh Keep(string k, System.Func<Mesh> f) => kept.TryGetValue(k, out var m) && m ? m : kept[k] = f();

    // ---------- cabeça: a foto de frente é projetada nesta grade; alturas e larguras medidas na própria foto ----------
    const float S = .00021f, Sx = .000232f, Low = -.015f; static float Py(float y) => (1225 - y) * S + Low;
    static readonly float[] Rows = { 1238, 1222, 1185, 1125, 1045, 962, 905, 862, 825, 792, 748, 660, 584, 492, 380, 270, 170, 90, 38 };
    static readonly float[] Victor = { 35, 0, 50, 110, 100, 215, 180, 290, 300, 335, 450, 345, 600, 343, 750, 338, 880, 325, 980, 295, 1060, 255, 1130, 195, 1190, 130, 1225, 70, 1238, 20 };
    static readonly float[] VictorF = { 38, 0, 90, 44, 170, 72, 270, 88, 380, 94, 492, 97, 584, 91, 660, 93, 748, 95, 792, 94, 825, 95, 862, 98, 905, 95, 962, 95, 1045, 88, 1125, 92, 1185, 82, 1222, 60, 1238, 24 };
    static float[] Wide = Victor, Front = VictorF; // o molde em uso enquanto se monta uma cabeça
    static readonly float[] Ridge = { 38, 0, 440, 0, 492, 0, 584, 2, 660, 9, 748, 17, 792, 11, 800, 0, 1238, 0 };
    static readonly float[] Rear = { 38, 0, 90, 58, 180, 84, 300, 100, 450, 106, 600, 104, 750, 98, 880, 84, 960, 68, 1040, 50, 1120, 32, 1185, 18, 1238, 4 };
    static readonly float[] Cols = { -180, -152, -122, -90, -67, -44, -25, -9.2f, 0, 9.2f, 25, 44, 67, 90, 122, 152, 180 };
    static float T(float[] t, float y) { if (y <= t[0]) return t[1]; for (int i = 2; i < t.Length; i += 2) if (y <= t[i]) return Mathf.Lerp(t[i - 1], t[i + 1], (y - t[i - 2]) / (t[i] - t[i - 2])); return t[t.Length - 1]; }
    /// Ponto da cabeça na altura y da foto; a é o ângulo a partir do nariz, em graus (positivo é o lado direito da foto).
    static Vector3 Skull(float y, float a, float off = 0) {
        float s = Mathf.Sin(a * Mathf.Deg2Rad), c = Mathf.Cos(a * Mathf.Deg2Rad), w = T(Wide, y) * Sx, q = Mathf.Abs(s), z = c >= 0 ? T(Front, y) * .001f * Mathf.Pow(1 - Mathf.Pow(q, 2.4f), .6f) : -T(Rear, y) * .001f * Mathf.Pow(-c, .8f);
        if (Mathf.Abs(a) < 5) z += T(Ridge, y) * .001f; else if (Mathf.Abs(a) < 12) z += T(Ridge, y) * .00035f; if (Mathf.Abs(a) > 20 && Mathf.Abs(a) < 30) z -= .007f * Mathf.Clamp01(1 - Mathf.Abs(y - 584) / 80);
        var p = new Vector3(-w * s, Py(y), z); if (off != 0) p += (p - new Vector3(0, Py(520), -.01f)).normalized * off; return p;
    }
    static float U(float y, float a) { float q = Mathf.Abs(a), w = T(Wide, y); if (q <= 67.5f) return .5f + w * Mathf.Sin(a * Mathf.Deg2Rad) / 933f; float s = Mathf.Sign(a), e = .5f + s * w * .92f / 933f; return Mathf.Lerp(e, .5f + s * .5f, (q - 67) / 113f); }
    static float V(float y) => Mathf.Clamp01(1 - (y - 30) / 1200f);
    static Mesh Skin() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); int C = Cols.Length; foreach (float y in Rows) foreach (float a in Cols) { v.Add(Skull(y, a)); u.Add(new Vector2(U(y, a), V(y))); }
        for (int r = 0; r + 1 < Rows.Length; r++) for (int c = 0; c + 1 < C; c++) { int p = r * C + c; Quad(t, p, p + 1, p + C, p + C + 1); } return Done("Rosto", v, u, t, true);
    }
    /// Casca simples por cima da cabeça, com a beirada em mechas.
    static Mesh Hair() {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float[] az = { 0, 11, 22, 33, 45, 57, 68, 79, 90, 104, 122, 140, 160, 180 }, lo = { 232, 170, 212, 158, 226, 196, 300, 440, 610, 560, 800, 850, 815, 880 }; int A = az.Length * 2 - 1, N = 6;
        for (int n = 0; n < N; n++) for (int i = 0; i < A; i++) {
            int k = i - az.Length + 1, q = Mathf.Abs(k); float a = Mathf.Sign(k) * az[q], edge = lo[q] + (k < 0 && q < 7 ? (q % 2 * 2 - 1) * 14 : 0), f = n < 2 ? 0 : (n - 1f) / (N - 2f), y = Mathf.Lerp(edge, 44, Mathf.Pow(f, .8f)), top = Mathf.InverseLerp(320, 60, y), off = n == 0 ? .001f : n == 1 ? .008f : Mathf.Lerp(.009f, .013f, top) + (q * 7 + n * 5) % 3 * .002f;
            v.Add(Skull(y, a, off)); u.Add(new Vector2(a / 90f, (900 - y) / 330f));
        }
        for (int n = 0; n + 1 < N; n++) for (int i = 0; i + 1 < A; i++) { int p = n * A + i; Quad(t, p, p + 1, p + A, p + A + 1); }
        int c = v.Count; v.Add(new Vector3(0, Py(38) + .013f, -.004f)); u.Add(new Vector2(0, 2.7f)); for (int i = 0; i + 1 < A; i++) t.AddRange(new[] { (N - 1) * A + i, c, (N - 1) * A + i + 1 }); return Done("Cabelo", v, u, t, true);
    }
    static Mesh Ear(int s) { // s: lado na foto
        float r = T(Wide, 700) * Sx; var u0 = s < 0 ? 64 : 80; float yT = s < 0 ? 615 : 578, yB = s < 0 ? 862 : 835, x = -s * r; Vector3 P(float o, float y, float z) => new Vector3(x - s * o, Py(y), z); Vector2 T2(float o, float w) => new Vector2((u0 + (s < 0 ? 15.5f - o * 15 : .5f + o * 15)) / 128f, (63.5f - w * 31) / 128f);
        var v = new List<Vector3> { P(-.006f, yT + 26, .010f), P(-.006f, yB, .012f), P(.014f, yT - 14, -.005f), P(.020f, yT + 70, -.012f), P(.012f, yB - 85, -.004f), P(-.004f, yT + 40, -.026f), P(-.004f, yB - 60, -.020f) }; var u = new List<Vector2> { T2(0, .1f), T2(0, 1), T2(.6f, 0), T2(1, .3f), T2(.8f, .7f), T2(.75f, .25f), T2(.7f, .7f) };
        int[] q = { 0, 2, 3, 0, 3, 4, 0, 4, 1, 2, 5, 3, 3, 5, 6, 3, 6, 4, 4, 6, 1 }; var t = new List<int>(q); if (s < 0) for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); return Done("Orelha", v, u, t, true);
    }
    static void Quad(List<int> t, int a, int b, int c, int d) { t.AddRange(new[] { a, c, b, b, c, d }); }
    static Mesh Done(string n, List<Vector3> v, List<Vector2> u, List<int> t, bool weld) {
        var m = new Mesh { name = n }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals();
        if (weld) { var nn = m.normals; var by = new Dictionary<Vector3Int, Vector3>(); Vector3Int K(Vector3 p) => Vector3Int.RoundToInt(p * 5000); for (int i = 0; i < nn.Length; i++) { by.TryGetValue(K(v[i]), out var a); by[K(v[i])] = a + nn[i]; } for (int i = 0; i < nn.Length; i++) nn[i] = by[K(v[i])].normalized; m.normals = nn; }
        m.RecalculateBounds(); return m;
    }

    // ---------- corpo ----------
    /// Tubo de seções ovais: y, x, z, raio em x, raio em z, por seção (de cima para baixo). r: pedaço da textura em pixels (x, y de cima, largura, altura).
    static Mesh Loft(string name, Rect r, int sides, params float[] p) {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); int n = p.Length / 5; float y0 = p[0], y1 = p[(n - 1) * 5];
        for (int i = 0; i < n; i++) for (int s = 0; s <= sides; s++) { float a = (s / (float)sides - .5f) * Mathf.PI * 2, f = s / (float)sides * 2; f = f > 1 ? 2 - f : f; v.Add(new Vector3(p[i * 5 + 1] - Mathf.Sin(a) * p[i * 5 + 3], p[i * 5], p[i * 5 + 2] + Mathf.Cos(a) * p[i * 5 + 4])); u.Add(new Vector2((r.x + 1.5f + f * (r.width - 3)) / 128f, 1 - (r.y + 1.5f + Mathf.InverseLerp(y0, y1, p[i * 5]) * (r.height - 3)) / 128f)); }
        int R = sides + 1; for (int i = 0; i + 1 < n; i++) for (int s = 0; s < sides; s++) { int q = i * R + s; Quad(t, q + R, q + R + 1, q, q + 1); }
        foreach (int e in new[] { 0, n - 1 }) { int c = v.Count; v.Add(new Vector3(p[e * 5 + 1], p[e * 5], p[e * 5 + 2])); u.Add(new Vector2((r.x + r.width / 2) / 128f, 1 - (r.y + (e == 0 ? 2.5f : r.height - 2.5f)) / 128f)); for (int s = 0; s < sides; s++) t.AddRange(e == 0 ? new[] { c, e * R + s + 1, e * R + s } : new[] { c, e * R + s, e * R + s + 1 }); }
        var m = Done(name, v, u, t, true); var nn = m.normals; for (int i = 0; i < nn.Length; i++) { nn[i].y *= .3f; if (nn[i].sqrMagnitude > .01f) nn[i].Normalize(); else nn[i] = Vector3.forward; } m.normals = nn; return m;
    }
    static readonly Rect Camisa = new Rect(0, 0, 64, 64), Calca = new Rect(64, 0, 64, 64), Braco = new Rect(0, 64, 32, 64), Mao = new Rect(33, 66, 30, 28), Pele = new Rect(32, 96, 32, 32), Couro = new Rect(64, 96, 64, 32);
    static Transform Put(Transform t, string key, System.Func<Mesh> f, string pic, bool two = false) { var g = new GameObject(key); g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = Keep(key, f); g.AddComponent<MeshRenderer>().sharedMaterial = Psx.Skin(pic, two); return g.transform; }

    public Boneco(Transform parent, bool big = false, bool bald = false, bool strong = false, bool small = false, string molde = "") {
        root = parent; this.molde = molde; if (molde == "cattani") { Cattani(); return; } if (molde == "biel") { Biel(); return; } if (Gordo) { Gordao(molde == "chefe"); return; } if (big) { Big(); return; } if (strong) { Strong(); return; } if (small) { Small(); return; } Transform J(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; } string C = bald ? "bia_corpo" : "psx_corpo"; body = J("Corpo", root); chest = J("Tronco", body); head = J("Cabeca", root);
        Put(body, "Quadril", () => Loft("Quadril", Calca, 10, 1.02f, 0, 0, .186f, .132f, .95f, 0, -.004f, .206f, .142f, .87f, 0, -.006f, .206f, .138f, .80f, 0, 0, .13f, .09f), C);
        if (!bald) foreach (int s in new[] { -1, 1 }) { float x = s * .092f; Put(body, "Gluteo" + s, () => Loft("Gluteo", Calca, 10, .965f, x, -.060f, .070f, .070f, .915f, x, -.080f, .098f, .104f, .865f, x, -.110f, .120f, .148f, .805f, x, -.120f, .124f, .160f, .745f, x, -.098f, .112f, .130f, .695f, x, -.055f, .078f, .078f), C); }
        if (bald) Bald(); else Put(chest, "Camiseta", () => Loft("Camiseta", Camisa, 10, .510f, 0, -.012f, .090f, .070f, .490f, 0, -.012f, .140f, .086f, .455f, 0, -.012f, .198f, .102f, .37f, 0, -.004f, .214f, .126f, .24f, 0, .008f, .210f, .144f, .11f, 0, .020f, .216f, .164f, .0f, 0, -.008f, .220f, .186f, -.085f, 0, -.036f, .226f, .206f), C);
        Put(chest, "Pescoco", () => Loft("Pescoco", Pele, 8, .60f, 0, -.012f, .070f, .062f, .53f, 0, -.014f, .074f, .066f, .485f, 0, -.012f, .092f, .074f), C);
        if (!bald) { Put(head, "Rosto", Skin, Rosto); Put(head, "Cabelo", Hair, "psx_cabelo", true); Put(head, "OrelhaE", () => Ear(-1), C, true); Put(head, "OrelhaD", () => Ear(1), C, true); }
        for (int i = 0; i < 2; i++) {
            thigh[i] = J("Coxa", root); shin[i] = J("Canela", root); boot[i] = J("Bota", root); arm[i] = J("Braco", root); fore[i] = J("Antebraco", root);
            if (bald) Shorts(i); else Put(thigh[i], "Coxa", () => Loft("Coxa", Calca, 8, .05f, 0, 0, .074f, .082f, -.04f, 0, -.008f, .108f, .118f, -.22f, 0, -.004f, .096f, .104f, -La, 0, .004f, .071f, .076f, -La - .04f, 0, 0, .05f, .05f), C);
            if (!bald) Put(shin[i], "Canela", () => Loft("Canela", Calca, 8, .03f, 0, .004f, .052f, .056f, -.03f, 0, 0, .071f, .076f, -.16f, 0, -.010f, .069f, .074f, -Lb + .01f, 0, 0, .068f, .074f), C);
            Put(boot[i], "Bota", () => Loft("Bota", Couro, 8, .10f, 0, 0, .052f, .056f, .02f, 0, .008f, .052f, .072f, -.02f, 0, .045f, .054f, .120f, -.055f, 0, .050f, .058f, .138f, -.08f, 0, .050f, .058f, .138f), C);
            Put(arm[i], "Manga", () => Loft("Manga", Camisa, 8, .040f, 0, 0, .034f, .044f, .018f, 0, 0, .060f, .068f, -.06f, 0, 0, .070f, .074f, -.19f, 0, 0, .073f, .074f), C); Put(arm[i], "Cotovelo", () => Loft("Cotovelo", Braco, 7, -.15f, 0, 0, .058f, .058f, -Ua, 0, 0, .050f, .051f, -Ua - .03f, 0, 0, .03f, .03f), C);
            Put(fore[i], "Antebraco", () => Loft("Antebraco", Braco, 7, .03f, 0, 0, .036f, .038f, -.04f, 0, 0, .055f, .056f, -.13f, 0, 0, .048f, .048f, -Ub, 0, 0, .031f, .035f), C); int s = i == 0 ? -1 : 1;
            Put(fore[i], "Mao", () => Loft("Mao", Mao, 6, -Ub + .02f, 0, 0, .022f, .030f, -Ub - .04f, 0, .002f, .020f, .044f, -Ub - .10f, 0, .006f, .018f, .042f, -Ub - .155f, 0, .014f, .012f, .034f), C); Put(fore[i], "Dedao", () => Loft("Dedao", Mao, 5, -Ub - .01f, 0, .025f, .012f, .014f, -Ub - .06f, 0, .052f, .012f, .013f, -Ub - .095f, 0, .060f, .008f, .009f), C);
        } Pose(Modo.Parado, 0, 0);
    }

    // ---------- animação ----------
    /// O relógio que anda aos trancos.
    public static float Tick(float t) { float f = Mathf.Max(1, Psx.A.quadros); return Mathf.Floor(t * f + 1e-3f) / f; }
    static float Ruido(int k) { unchecked { uint h = (uint)k * 2654435761; h ^= h >> 15; h *= 2246822519; h ^= h >> 13; return (h & 0xffff) / 32767.5f - 1; } }
    /// Junta uma curva de poses-chave: tempo de 0 a 1 e valor.
    static float Key(float t, params float[] k) { if (t <= k[0]) return k[1]; for (int i = 2; i < k.Length; i += 2) if (t <= k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], (t - k[i - 2]) / (k[i] - k[i - 2])); return k[k.Length - 1]; }
    /// t: segundos (parado) ou o tempo do golpe; passo: fase da passada em radianos. Chamar com valores que já passaram por Tick.
    public void Pose(Modo m, float t, float passo, float look = 0) {
        int fr = Mathf.RoundToInt(t * 12); float down = 0, fwd = 0, lean = 3, roll = 0, twist = 0, nod = look, side = 0, turn = 0, hipRoll = 0; float[] th = { 0, 0 }, kn = { 3, 3 }, sh = { 4, 9 }, sp = { 7, 5 }, el = { 14, 22 };
        if (m == Modo.Parado) {
            lean += 1.6f * Mathf.Sin(t * 1.9f); roll = 1.2f * Mathf.Sin(t * .8f); int beat = fr / 5; float jerk = Ruido(beat); if (Mathf.Abs(jerk) > .62f) { side = jerk * 11; turn = Ruido(beat + 77) * 16; } else { side = 4; turn = -3; } nod += 5 + (fr % 29 < 2 ? 9 : 0); for (int i = 0; i < 2; i++) { sh[i] += 1.5f * Mathf.Sin(t * 1.9f + i); el[i] += fr % 23 == i * 7 ? 14 : 0; } kn[1] = 9; th[1] = 5; down = .004f;
        } else if (m == Modo.Andar) {
            float s = Mathf.Sin(passo); lean = 8; roll = -5 * s; twist = 6 * s; hipRoll = 3 * s; nod += 7; side = 6 * Mathf.Sin(passo - .8f); turn = -5 * s;
            for (int i = 0; i < 2; i++) { float g = passo + i * Mathf.PI, q = Mathf.Sin(g), up = Mathf.Max(0, Mathf.Cos(g)); th[i] = 25 * q + 7 * up; kn[i] = 4 + 40 * up * up; sh[i] = 6 - 11 * q; el[i] = i == 0 ? 20 : 34; sp[i] = 8; }
        } else {
            float k = Mathf.Clamp01(t / Golpe); lean = Key(k, 0, 5, .3f, -13, .42f, 30, .62f, 26, 1, 4); fwd = Key(k, 0, 0, .3f, -.05f, .42f, .24f, .62f, .22f, 1, 0); twist = Key(k, 0, 0, .3f, 16, .42f, -12, .62f, -8, 1, 0); nod += Key(k, 0, 0, .3f, 12, .42f, -26, .62f, -22, 1, 5); side = Key(k, 0, 0, .3f, 14, .42f, -9, .62f, 10, 1, 4) + (k > .42f && k < .66f ? (fr % 2 * 2 - 1) * 5 : 0); down = Key(k, 0, 0, .3f, .02f, .42f, .07f, .62f, .06f, 1, 0);
            for (int i = 0; i < 2; i++) { float o = i * .05f; sh[i] = Key(k, 0, 5, .3f - o, 128 - i * 30, .42f, 84 + i * 8, .62f, 70, 1, 6); el[i] = Key(k, 0, 15, .3f, 84, .42f, 12, .62f, 40, 1, 18); sp[i] = Key(k, 0, 6, .3f, 26, .42f, 3, .62f, -5, 1, 6); }
            th[0] = Key(k, 0, 0, .3f, -6, .42f, 40, .62f, 38, 1, 0); kn[0] = Key(k, 0, 3, .3f, 10, .42f, 42, .62f, 40, 1, 3); th[1] = Key(k, 0, 0, .3f, 10, .42f, -24, .62f, -22, 1, 0); kn[1] = Key(k, 0, 3, .3f, 16, .42f, 12, .62f, 12, 1, 3);
        }
        // a perna mais baixa encosta no chão
        float Reach(int i) => la * Mathf.Cos(th[i] * Mathf.Deg2Rad) + lb * Mathf.Cos((th[i] - kn[i]) * Mathf.Deg2Rad); float hip = Mathf.Max(Reach(0), Reach(1)) + .08f - down * .15f, y = hip - hipY;
        body.localPosition = new Vector3(0, y, fwd); body.localRotation = Quaternion.identity; body.localScale = Vector3.one; var R = Quaternion.Euler(lean, twist, roll); chest.localPosition = new Vector3(0, waist, 0); chest.localRotation = R; var w = new Vector3(0, waist + y, fwd);
        head.localPosition = w + R * new Vector3(0, neckY + .035f - waist, .008f); head.localRotation = Quaternion.Euler(lean * .35f + nod, twist * .3f + turn, side);
        for (int i = 0; i < 2; i++) {
            int s = i == 0 ? -1 : 1; thigh[i].localPosition = new Vector3(s * HipX, hip + s * hipRoll * .002f, fwd); thigh[i].localRotation = Quaternion.Euler(-th[i], 0, s * LegOut); shin[i].localPosition = thigh[i].localPosition + thigh[i].localRotation * new Vector3(0, -la, 0); shin[i].localRotation = Quaternion.Euler(kn[i] - th[i], 0, s * .6f);
            boot[i].localPosition = shin[i].localPosition + shin[i].localRotation * new Vector3(0, -lb, 0); boot[i].localRotation = Quaternion.Euler(m == Modo.Andar ? (kn[i] - th[i]) * .55f : 0, s * 7, 0);
            arm[i].localPosition = w + R * new Vector3(s * ArmX, ArmY, -.008f); arm[i].localRotation = R * Quaternion.Euler(-sh[i], 0, s * (sp[i] + Splay)); fore[i].localPosition = arm[i].localPosition + arm[i].localRotation * new Vector3(0, -ua, 0); fore[i].localRotation = arm[i].localRotation * Quaternion.Euler(-el[i], 0, 0);
        }
    }
    /// Volta o tronco ao lugar quando outra rotina vai mexer nos braços e pernas.
    public void Free() { chest.localPosition = new Vector3(0, waist, 0); chest.localRotation = Quaternion.identity; }
}
