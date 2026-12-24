using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

/// Aparência de uma pessoa. O nome escolhe: quem está em People tem rosto próprio, os outros ganham um sorteado pelo nome (sempre o mesmo).
public class Look {
    public enum Hair { Careca, Curto, Raspado, Topete, Cacheado, Comprido, Rabo, Black, Coque, Chanel, Calvo }
    public enum Beard { Nada, PorFazer, Cheia, Cavanhaque, Bigode, Queixo }
    public enum Glasses { Nada, Redondo, Quadrado, Escuro }
    public enum Hat { Nada, Bone, Touca }
    public Color skin = Hex(0xc68a62), hairColor = Hex(0x24160e), eyes = Hex(0x3a2212); public Color? beardColor, shirt, trousers, hatColor;
    public Hair hair = Hair.Curto; public Beard beard; public Glasses glasses; public Hat hat; public bool earrings, smile, lowpoly, fringe, mole, psx, big, bald, strong, small; public string molde = ""; // molde: cattani, biel, gordao, chefe; small: metade da altura; strong: o molde musculoso; big: o molde largo do boneco PS1
    /// 1 é o normal: largura do rosto, comprimento do rosto, queixo, nariz, sobrancelha, largura do corpo. tall em metros, de -0,08 a 0,08. rear: tamanho do bumbum, 0 é o normal e 1 é gigante.
    public float face = 1, length = 1, jaw = 1, nose = 1, brow = 1, wide = 1, tall, rear;

    /// Pessoas de verdade, feitas a partir das fotos. Um nome ou vários separados por |, sem se preocupar com acento ou maiúscula.
    static readonly Dictionary<string, Look> People = Table(new Dictionary<string, Look> {
        ["Victor"] = new Look { psx = true }, // boneco PS1 com a textura da foto, em Boneco.cs
        ["Nikinho"] = new Look { psx = true, big = true, wide = 1.46f }, // o mesmo, no molde largo e de chapéu, em Nikinho.cs
        ["Biassi"] = new Look { psx = true, bald = true }, // o molde comum, careca, em Biassi.cs
        ["Willian"] = new Look { psx = true, strong = true, wide = 1.36f }, // o molde musculoso, de cabelo alto e barba, em Willian.cs
        ["Trevisol"] = new Look { psx = true, small = true }, // metade da altura e a mesma largura, em Trevisol.cs
        ["Cattani"] = new Look { psx = true, molde = "cattani", wide = 1.2f }, // cabelo espetado, barba rente e moletom, em Cattani.cs
        ["Biel"] = new Look { psx = true, molde = "biel", wide = .74f }, // bem magro, cabelo comprido, óculos e gravata, em Biel.cs
        ["Gordao|Gordão"] = new Look { psx = true, molde = "gordao", wide = 1.56f }, // roupa branca de frigorífico, em Gordao.cs
        // ["Fulano|Fulaninho"] = new Look { hair = Hair.Topete, beard = Beard.Cheia, glasses = Glasses.Quadrado, skin = Hex(0xd9a07a), tall = .04f },
    });

    /// O Gordão que aparece na fase: não é um nome que alguém possa escolher.
    public static readonly Look Chefe = new Look { psx = true, molde = "chefe", wide = 1.56f };
    public static Color Hex(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
    static Dictionary<string, Look> Table(Dictionary<string, Look> d) { var o = new Dictionary<string, Look>(); foreach (var p in d) foreach (var n in p.Key.Split('|')) o[Key(n)] = p.Value; return o; }
    public static void Add(string names, Look l) { foreach (var n in names.Split('|')) People[Key(n)] = l; }
    /// "João 2" e "joao" são a mesma pessoa (o número entra quando há nome repetido na sala).
    public static string Key(string s) {
        var b = new StringBuilder(); foreach (char c in (s ?? "").Normalize(NormalizationForm.FormD)) { if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue; char k = char.ToLowerInvariant(c); if (char.IsWhiteSpace(k)) { if (b.Length > 0 && b[b.Length - 1] != ' ') b.Append(' '); } else b.Append(k); }
        var t = b.ToString().Trim(); int n = t.Length; return n > 2 && t[n - 2] == ' ' && t[n - 1] >= '2' && t[n - 1] <= '9' ? t.Substring(0, n - 2) : t;
    }
    public static bool Known(string name) => People.ContainsKey(Key(name));
    public static Look Of(string name) {
        var k = Key(name); if (People.TryGetValue(k, out var l)) return l; uint h = 2166136261; foreach (char c in k) h = (h ^ c) * 16777619; int Pick(int n) { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (int)(h % (uint)n); } for (int i = 0; i < 4; i++) Pick(2); float F(float a, float b) => a + (b - a) * Pick(100) / 99f;
        return new Look {
            skin = Hex(new[] { 0xf0c4a2, 0xdca680, 0xc68a62, 0xa66b45, 0x7d4c2e, 0x55311d }[Pick(6)]), hairColor = Hex(new[] { 0x120c09, 0x24160e, 0x452a18, 0x7a4a24, 0xb98a4a, 0x8f3b1c }[Pick(6)]), eyes = Hex(new[] { 0x3a2212, 0x24140a, 0x5c4a22, 0x35607a }[Pick(4)]),
            hair = (Hair)(1 + Pick(9)), glasses = Pick(4) == 0 ? (Glasses)(1 + Pick(2)) : Glasses.Nada, hat = Pick(4) == 0 ? (Hat)(1 + Pick(2)) : Hat.Nada, face = F(.95f, 1.06f), length = F(.97f, 1.04f), jaw = F(.9f, 1.12f), nose = F(.85f, 1.2f), brow = F(.8f, 1.3f), wide = F(.94f, 1.12f), tall = F(-.05f, .05f)
        };
    }

    // ---------- cabeça ----------
    static readonly float[] Prof = { 0, -.035f, .05f, -.03f, .078f, .01f, .092f, .07f, .097f, .125f, .09f, .18f, .06f, .222f, 0, .235f }; const float Top = .235f, SX = .94f, SZ = 1.08f;
    float[] Skull() { var p = new List<float>(); for (int i = 0; i <= (Low ? 8 : 22); i++) { float y = Mathf.Lerp(-.035f, Top, .5f - .5f * Mathf.Cos(i / (Low ? 8f : 22f) * Mathf.PI)); p.Add(R(y)); p.Add(y); } return p.ToArray(); }
    /// Raio da cabeça na altura y, curva lisa que passa pelo perfil.
    float R(float y) {
        y = Mathf.Clamp(y, -.035f, Top); float r = y < .1f ? .097f * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow((.1f - y) / .135f, 2.6f)), .55f) : .097f * Mathf.Sqrt(Mathf.Max(0, 1 - (y - .1f) * (y - .1f) / (.135f * .135f)));
        return r * Mathf.Lerp(jaw, 1, Mathf.SmoothStep(0, 1, (y + .035f) / .11f));
    }
    /// Ponto na pele, na frente do rosto.
    Vector3 Skin(float x, float y, float off = 0) { float r = R(y); return new Vector3(x, y, SZ * Mathf.Sqrt(Mathf.Max(0, r * r - x * x / (SX * SX))) + off); }
    static float Curve(float a, params float[] p) { if (a <= p[0]) return p[1]; for (int i = 2; i < p.Length; i += 2) if (a <= p[i]) return Mathf.Lerp(p[i - 1], p[i + 1], Mathf.SmoothStep(0, 1, (a - p[i - 2]) / (p[i] - p[i - 2]))); return p[p.Length - 1]; }
    delegate float Edge(float a); delegate float Thick(float a, float y);
    /// Casca sobre a cabeça (cabelo, barba) entre duas alturas; a é o ângulo a partir do nariz, em graus.
    Mesh Shell(float span, Edge lo, Edge hi, Thick thick) {
        int A = Low ? 20 : 72, N = Low ? 6 : 26; bool full = span >= 180; int cols = full ? A : A + 1; var v = new List<Vector3>(); var t = new List<int>();
        for (int n = 0; n <= N; n++) for (int i = 0; i < cols; i++) {
            float az = full ? i * 360f / A - 180 : Mathf.Lerp(-span, span, i / (float)A), a = Mathf.Abs(az), l = lo(a), h = hi(a), k = Mathf.Max(0, n - 1) / (N - 1f), y = Mathf.Lerp(l, h, Mathf.Sin(k * Mathf.PI / 2)), r = R(y); bool pole = h >= Top - .001f;
            float dr = (R(y + .002f) - R(y - .002f)) / .004f; var nn = new Vector2(1, -dr).normalized; if (y > Top - .003f) nn = Vector2.up; if (y < .07f && l < -.04f) { r = Mathf.Max(r, .093f); nn = Vector2.right; }
            float e = Mathf.Clamp01(k * 7); if (!pole) e *= Mathf.Clamp01((1 - k) * 7); if (!full) e *= Mathf.Clamp01((span - a) / 9); e = Mathf.Sqrt(e * (2 - e)); float th = h - l < .002f ? -.004f : Mathf.Lerp(-.002f, thick(a, y), e); if (n == 0) { th = l < -.04f ? -.02f : -.006f; }
            float s = Mathf.Sin(az * Mathf.Deg2Rad), c = Mathf.Cos(az * Mathf.Deg2Rad), q = r + nn.x * th; v.Add(new Vector3(s * q * SX, y + nn.y * th, c * q * SZ));
        }
        for (int n = 0; n < N; n++) for (int i = 0; i < (full ? A : A); i++) { int p = n * cols + i, q = n * cols + (i + 1) % cols; t.AddRange(new[] { p, q, p + cols, q, q + cols, p + cols }); }
        return Done(v, t);
    }
    /// Peça torneada com a superfície lisa.
    public static Mesh Round(int seg, params float[] p) { var v = new List<Vector3>(); var t = new List<int>(); int n = p.Length / 2; for (int i = 0; i < n; i++) for (int s = 0; s < seg; s++) { float a = s * Mathf.PI * 2 / seg; v.Add(new Vector3(Mathf.Cos(a) * p[i * 2], p[i * 2 + 1], Mathf.Sin(a) * p[i * 2])); } for (int i = 0; i + 1 < n; i++) for (int s = 0; s < seg; s++) { int a = i * seg + s, b = i * seg + (s + 1) % seg; t.AddRange(new[] { a, a + seg, b, b, a + seg, b + seg }); } return Done(v, t); }
    /// Ligado enquanto se monta um boneco lowpoly: menos lados e faces retas.
    public static bool Low; static readonly Dictionary<string, Mesh> lows = new Dictionary<string, Mesh>();
    public static Mesh Turn(int seg, params float[] p) { if (!Low) return Geo.Lathe(seg, p); string k = string.Join(",", p); return lows.TryGetValue(k, out var m) && m ? m : lows[k] = Round(seg > 20 ? 10 : 7, p); }
    static Mesh Done(List<Vector3> v, List<int> t) { if (Low) { var f = new List<Vector3>(); foreach (int i in t) f.Add(v[i]); v = f; t = new List<int>(); for (int i = 0; i < f.Count; i++) t.Add(i); } var m = new Mesh { name = "Rosto" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m; }
    /// Fio com grossura variável: armação dos óculos, boca, bigode, rabo de cavalo.
    static Mesh Tube(bool loop, float flat, System.Func<float, float> r, params Vector3[] p) {
        int S = Low ? 5 : 10; var run = p[p.Length - 1] - p[0]; var side = loop || Mathf.Abs(run.x) > .02f && Mathf.Abs(run.z) < .05f ? Vector3.forward : Vector3.right; var v = new List<Vector3>(); var t = new List<int>(); int n = p.Length;
        for (int i = 0; i < n; i++) { var d = (loop ? p[(i + 1) % n] - p[(i + n - 1) % n] : p[Mathf.Min(n - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized; var u = Vector3.Cross(d, side).normalized; var w = Vector3.Cross(d, u); float q = r(loop ? 0 : i / (n - 1f)); for (int s = 0; s < S; s++) { float a = s * Mathf.PI * 2 / S; v.Add(p[i] + u * (Mathf.Cos(a) * q) + w * (Mathf.Sin(a) * q * flat)); } }
        for (int i = 0; i < (loop ? n : n - 1); i++) for (int s = 0; s < S; s++) { int a = i * S + s, b = i * S + (s + 1) % S, c = (i + 1) % n * S + s, e = (i + 1) % n * S + (s + 1) % S; t.AddRange(new[] { a, b, c, b, e, c }); } return Done(v, t);
    }
    static Vector3[] Line(int n, System.Func<float, Vector3> f) { var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = f(i / (n - 1f)); return p; }
    static Mesh ball; static Mesh Ball { get { if (Low) return Turn(7, 0, -1, .75f, -.66f, 1, 0, .75f, .66f, 0, 1); if (ball) return ball; var p = new List<float>(); for (int i = 0; i <= 14; i++) { float a = i * Mathf.PI / 14; p.Add(Mathf.Sin(a)); p.Add(-Mathf.Cos(a)); } return ball = Geo.Lathe(18, p.ToArray()); } }
    static Transform Dot(Transform t, Vector3 at, Vector3 size, Material m, bool shadow = false) { var q = World.Part(t, Ball, at, m, shadow); q.localScale = size; return q; }

    /// Bumbum: duas bolas de jeans com bolso, presas atrás do quadril.
    public Transform Rear(Transform body, Material jeans) {
        if (rear <= 0) return null; var t = new GameObject("Bumbum").transform; t.SetParent(body, false); t.localPosition = new Vector3(0, .84f, 0); float q = .1f + .12f * rear; var pocket = World.Plain((trousers ?? new Color(.07f, .1f, .18f)) * .6f, .15f);
        var egg = Low ? Turn(12, 0, -1, .5f, -.88f, .87f, -.52f, 1, -.05f, .88f, .42f, .56f, .8f, 0, 1.02f) : Ball;
        foreach (int s in new[] { -1, 1 }) {
            var at = new Vector3(s * q * .56f, 0, -q * .72f); var size = new Vector3(q * .86f, q * .98f, q); var e = World.Part(t, egg, at, jeans); e.localScale = size; e.localRotation = Quaternion.Euler(12, 0, 0);
            var d = new Vector3(s * .22f, .34f, -.91f).normalized; var b = World.Part(t, Geo.Box(new Vector3(q * .56f, q * .56f, .02f), .005f), at + Vector3.Scale(d, size) * .955f, pocket, false); b.localRotation = Quaternion.LookRotation(-new Vector3(d.x / size.x, d.y / size.y, d.z / size.z), Vector3.up);
        } return t;
    }
    /// Monta a cabeça inteira. Devolve as malhas feitas só para ela, para apagar junto.
    public List<Mesh> Build(Transform head, Color team) {
        var made = new List<Mesh>(); Mesh Own(Mesh m) { made.Add(m); return m; } var t = new GameObject("Rosto").transform; t.SetParent(head, false); t.localScale = new Vector3(face, length, 1);
        Material sk = World.Plain(skin, .35f), dark = World.Plain(Hex(0x0c0a0a), .75f), hr = World.Plain(hairColor, .38f), bc = World.Plain(beardColor ?? hairColor, .25f), lip = World.Plain(Color.Lerp(skin, Hex(0x7a2424), .5f) * .8f, .4f);
        World.Part(t, Own(Round(Low ? 12 : 32, Skull())), Vector3.zero, sk).localScale = new Vector3(SX, 1, SZ);
        foreach (int s in new[] { -1, 1 }) {
            var e = Skin(s * .036f, .092f, -.006f); Dot(t, e, new Vector3(.0165f, .0115f, .0105f), World.Plain(Hex(0xf2efe8), .7f)); Dot(t, e + new Vector3(s * -.0008f, 0, .0068f), new Vector3(.0078f, .0084f, .0045f), World.Plain(eyes, .85f)); Dot(t, e + new Vector3(s * -.0008f, 0, .0095f), new Vector3(.004f, .0043f, .0024f), dark);
            World.Part(t, Own(Tube(false, 1, k => .0034f, Line(9, k => { float x = Mathf.Lerp(.018f, .054f, k); return Skin(s * x, .0925f + .0115f * Mathf.Sin(k * Mathf.PI), .0025f); }))), Vector3.zero, sk, false);
            World.Part(t, Own(Tube(false, .7f, k => .0052f * brow * (1.1f - .75f * k), Line(9, k => Skin(s * Mathf.Lerp(.016f, .06f, k), .1195f + .0045f * Mathf.Sin(k * Mathf.PI * .9f) - .004f * k * k, .001f)))), Vector3.zero, hr, false);
            Dot(t, new Vector3(s * .093f, .082f, -.004f), new Vector3(.013f, .027f, .018f), sk); if (earrings) Dot(t, new Vector3(s * .1f, .05f, 0), Vector3.one * .007f, World.Plain(Hex(0xe8b23a), .9f, null, 1));
        }
        var b = Skin(0, .062f); World.Part(t, Own(Tube(false, 1, k => (.0065f + .0085f * k * k) * nose, Line(8, k => new Vector3(0, Mathf.Lerp(.1f, .062f, k), Skin(0, .09f).z + Mathf.Lerp(-.006f, .009f * nose, k))))), Vector3.zero, sk, false);
        Dot(t, new Vector3(0, .061f, b.z + .01f * nose), new Vector3(.0145f, .0125f, .0145f) * nose, sk); foreach (int s in new[] { -1, 1 }) Dot(t, new Vector3(s * .012f * nose, .059f, b.z + .003f), new Vector3(.0095f, .0085f, .01f) * nose, sk);
        if (fringe) foreach (var f in new[] { (-.05f, .012f, .15f), (-.028f, .008f, .157f), (-.006f, -.012f, .163f), (.016f, -.01f, .152f), (.04f, -.012f, .158f), (.058f, -.004f, .146f) }) World.Part(t, Own(Tube(false, .8f, k => .0085f * (1.02f - k), Line(5, k => Skin(f.Item1 + f.Item2 * k * k, Mathf.Lerp(.193f, f.Item3, k), .003f)))), Vector3.zero, World.Plain(hairColor, .45f), false);
        if (mole) World.Part(t, Own(Tube(false, .8f, k => .0022f, Line(3, k => Skin(.012f + .0025f * k, .137f, .0005f)))), Vector3.zero, World.Plain(hairColor * 1.6f, .2f), false);
        if (smile) {
            Vector3 Up(float x) => Skin(x, .031f + 6 * x * x, .001f); Vector3 Dn(float x) => Skin(x, .031f + 6 * x * x - .016f * (1 - x * x / .001156f), .001f); var v = new List<Vector3>(); var q = new List<int>(); for (int n = 0; n < 9; n++) { float x = Mathf.Lerp(.034f, -.034f, n / 8f); v.Add(Up(x)); v.Add(Dn(x)); if (n > 0) { int a = n * 2 - 2; q.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, a, a + 1, a + 2, a + 1, a + 3, a + 2 }); } }
            World.Part(t, Own(Done(v, q)), Vector3.zero, World.Plain(Hex(0xf4f0e6), .6f, Hex(0x3a3834)), false); World.Part(t, Own(Tube(false, .8f, k => .0024f, Line(9, k => Up(Mathf.Lerp(-.035f, .035f, k))))), Vector3.zero, lip, false); World.Part(t, Own(Tube(false, .8f, k => .0024f + .0016f * Mathf.Sin(k * Mathf.PI), Line(9, k => Dn(Mathf.Lerp(-.035f, .035f, k))))), Vector3.zero, lip, false);
        } else
        World.Part(t, Own(Tube(false, .8f, k => .0042f * Mathf.Sqrt(Mathf.Max(.02f, 1 - (2 * k - 1) * (2 * k - 1))), Line(11, k => { float x = Mathf.Lerp(-.027f, .027f, k); return Skin(x, .0245f + 8.5f * x * x, .0005f); }))), Vector3.zero, lip, false);
        Hairs(t, hr, Own); Beards(t, bc, Own); Specs(t, dark, Own); Hats(t, team); return made;
    }
    void Hairs(Transform t, Material m, System.Func<Mesh, Mesh> own) {
        if (hair == Hair.Careca) return; bool lid = hat != Hat.Nada; float back = .005f; float[] line = { 0, .183f, 32, .176f, 52, .15f, 63, .1f, 74, .072f, 84, .1f, 100, .098f, 116, .045f, 180, back }; float th = .012f, wave = 0;
        switch (hair) {
            case Hair.Raspado: th = .0035f; break; case Hair.Cacheado: th = .024f; wave = .009f; break; case Hair.Black: th = .066f; wave = .005f; line = new[] { 0, .18f, 34, .172f, 55, .13f, 68, .075f, 82, .06f, 100, .05f, 120, .02f, 180, -.005f }; break; case Hair.Rabo: case Hair.Coque: th = .008f; break;
            case Hair.Comprido: th = .015f; line = new[] { 0, .188f, 22, .182f, 48, .14f, 62, .06f, 74, -.13f, 110, -.17f, 180, -.19f }; break; case Hair.Chanel: th = .017f; line = new[] { 0, .137f, 40, .133f, 56, .118f, 66, .02f, 74, -.005f, 180, -.012f }; break;
        }
        float Fat(float a, float y) {
            float q = th, u = Mathf.InverseLerp(.12f, .23f, y); if (hair == Hair.Curto) q += .008f * u; if (hair == Hair.Topete) q += u * (.012f + .03f * Mathf.Lerp(Mathf.Pow(Mathf.Clamp01(1 - a / 130), 1.2f), .45f, Mathf.InverseLerp(.19f, Top, y))); if (hair == Hair.Black) q *= Mathf.Lerp(.75f, 1, Mathf.InverseLerp(0, .12f, y));
            if (hair == Hair.Comprido && y < .07f) q += .004f * Mathf.Sin(a * .35f); if (wave > 0) q += Mathf.InverseLerp(Top, .215f, y) * wave * Mathf.Sin(a * .21f + y * 40) * Mathf.Cos(y * 150 + a * .05f); else if (hair != Hair.Raspado) q += .0011f * Mathf.Sin(a * .55f + y * 12);
            return lid ? Mathf.Lerp(Mathf.Min(q, .03f), .001f, Mathf.InverseLerp(.1f, .13f, y)) : q;
        }
        bool bald = hair == Hair.Calvo; if (bald) th = .008f; World.Part(t, own(Shell(180, a => Curve(a, line), a => bald ? Mathf.Max(Curve(a, line), Curve(a, 0, .1f, 62, .12f, 90, .165f, 180, .175f)) : Top, Fat)), Vector3.zero, m);
        if (hair == Hair.Rabo) { World.Part(t, own(Tube(false, 1, k => .009f + .021f * Mathf.Sin(Mathf.Pow(k, .6f) * 2.9f), Line(14, k => new Vector3(0, .152f + .05f * k - .3f * k * k, -.1f - .085f * Mathf.Sin(k * 2.2f))))), Vector3.zero, m); Dot(t, new Vector3(0, .152f, -.108f), new Vector3(.018f, .018f, .012f), World.Plain(Hex(0xc02a2a), .3f)); }
        if (hair == Hair.Coque) Dot(t, lid ? new Vector3(0, .07f, -.125f) : new Vector3(0, .232f, -.055f), new Vector3(.043f, .038f, .043f), m, true);
    }
    void Beards(Transform t, Material m, System.Func<Mesh, Mesh> own) {
        if (beard == Beard.Queixo) { World.Part(t, own(Shell(30, a => -.0335f, a => Curve(a, 0, .006f, 12, .004f, 30, -.012f), (a, y) => .004f)), Vector3.zero, World.Plain(Color.Lerp(skin, beardColor ?? hairColor, .7f), .2f)); return; }
        if (beard == Beard.Nada) return; bool soft = beard == Beard.PorFazer; if (soft) m = World.Plain(Color.Lerp(skin, beardColor ?? hairColor, .45f), .2f);
        if (beard == Beard.Cheia || soft) World.Part(t, own(Shell(84, a => -.0335f, a => Curve(a, 0, .015f, 14, .016f, 26, .034f, 45, .042f, 66, .06f, 84, .1f), (a, y) => soft ? .0016f : .011f + .008f * Mathf.InverseLerp(.02f, -.03f, y) + .0009f * Mathf.Sin(a * .8f + y * 90))), Vector3.zero, m);
        if (beard == Beard.Cavanhaque) World.Part(t, own(Shell(34, a => -.0335f, a => Curve(a, 0, .015f, 14, .016f, 24, .032f, 34, .03f), (a, y) => .012f)), Vector3.zero, m);
        foreach (int s in new[] { -1, 1 }) World.Part(t, own(Tube(false, soft ? .35f : .8f, k => (soft ? .0055f : .0075f) * Mathf.Lerp(1, .35f, k * k), Line(9, k => Skin(s * Mathf.Lerp(0, .034f, k), .0425f - .013f * k * k, soft ? -.0008f : .001f)))), Vector3.zero, m, false);
    }
    void Specs(Transform t, Material dark, System.Func<Mesh, Mesh> own) {
        if (glasses == Glasses.Nada) return; bool sq = glasses != Glasses.Redondo, sun = glasses == Glasses.Escuro; float w = sq ? .0275f : .025f, h = sq ? .0195f : .024f, z = Skin(.036f, .092f).z + .0125f; var frame = World.Plain(Hex(sq ? 0x141416 : 0x3a2a1a), .7f);
        foreach (int s in new[] { -1, 1 }) {
            Vector3 P(float a) { float c = Mathf.Cos(a), q = Mathf.Sin(a), p = sq ? .45f : 1; c = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), p); q = Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), p); return new Vector3(s * (.036f + c * w), .091f + q * h, z - c * .006f); }
            var ring = new Vector3[28]; for (int i = 0; i < 28; i++) ring[i] = P(i * Mathf.PI * 2 / 28); World.Part(t, own(Tube(true, 1, k => .0026f, ring)), Vector3.zero, frame, false); World.Part(t, own(Tube(false, 1, k => .0024f, new Vector3(s * (.036f + w), .097f, z - .006f), new Vector3(s * .088f, .097f, .05f), new Vector3(s * .099f, .094f, 0), new Vector3(s * .099f, .08f, -.014f))), Vector3.zero, frame, false);
            if (sun) { var v = new List<Vector3> { new Vector3(s * .036f, .091f, z + .001f) }; v.AddRange(ring); var q = new List<int>(); for (int i = 0; i < 28; i++) { int a = 1 + i, c = 1 + (i + 1) % 28; q.AddRange(new[] { 0, a, c, 0, c, a }); } var m = new Mesh { name = "Lente" }; m.SetVertices(v); m.SetTriangles(q, 0); var nn = new Vector3[v.Count]; for (int i = 0; i < nn.Length; i++) nn[i] = Vector3.forward; m.normals = nn; m.RecalculateTangents(); World.Part(t, own(m), Vector3.zero, dark, false); }
        }
        World.Part(t, own(Tube(false, 1, k => .0024f, Line(5, k => new Vector3(Mathf.Lerp(-1, 1, k) * (.037f - w), .096f + .003f * Mathf.Sin(k * Mathf.PI), z + .004f)))), Vector3.zero, frame, false);
    }
    void Hats(Transform t, Color team) {
        if (hat == Hat.Nada) return; var m = World.Plain(hatColor ?? team * .8f, .2f);
        if (hat == Hat.Bone) { World.Part(t, Turn(32, .099f, .13f, .106f, .132f, .106f, .16f, .1f, .19f, .086f, .218f, .062f, .239f, .032f, .25f, 0, .253f), Vector3.zero, m).localScale = new Vector3(.97f, 1, 1.1f); var brim = World.Part(t, Turn(26, 0, 0, .085f, 0, .088f, .006f, .083f, .012f, 0, .014f), new Vector3(0, .135f, .1f), m); brim.localScale = new Vector3(1, 1, .95f); brim.localRotation = Quaternion.Euler(8, 0, 0); }
        else World.Part(t, Turn(32, .097f, .128f, .109f, .13f, .112f, .14f, .111f, .162f, .106f, .167f, .105f, .19f, .096f, .222f, .076f, .247f, .045f, .263f, .015f, .269f, 0, .27f), Vector3.zero, m).localScale = new Vector3(.97f, 1, 1.09f);
    }
}

/// Tira o retrato do boneco para as telas da sala.
public class Studio : MonoBehaviour {
    class Card { public RenderTexture tex; public float used; } static readonly Dictionary<string, Card> cards = new Dictionary<string, Card>(); static readonly Dictionary<string, (string name, int id)> wish = new Dictionary<string, (string, int)>(); static Studio me;
    public static Texture Of(string name, int id) {
        if (!me) { me = new GameObject("Estudio").AddComponent<Studio>(); cards.Clear(); wish.Clear(); } string k = id + "|" + Look.Key(name); if (cards.TryGetValue(k, out var c) && c.tex && c.tex.IsCreated()) { c.used = Time.realtimeSinceStartup; return c.tex; } wish[k] = (name, id); return null;
    }
    void Update() {
        foreach (var w in wish) { if (cards.TryGetValue(w.Key, out var o) && o.tex) Drop(o.tex); cards[w.Key] = new Card { tex = Shoot(w.Value.name, w.Value.id), used = Time.realtimeSinceStartup }; wish.Remove(w.Key); break; }
        if (cards.Count > 10) { string old = null; foreach (var c in cards) if (old == null || c.Value.used < cards[old].used) old = c.Key; Drop(cards[old].tex); cards.Remove(old); }
    }
    static void Drop(RenderTexture t) { if (!t) return; t.Release(); Destroy(t); }
    void OnDestroy() { foreach (var c in cards.Values) Drop(c.tex); cards.Clear(); }
    public static RenderTexture Shoot(string name, int id, int size = 256, bool whole = false, float turn = 0, int dance = 0, float when = 0) {
        var at = new Vector3(0, -80, 0); var m = Mate.Make(id, name, at); m.transform.rotation = Quaternion.Euler(0, turn, 0); m.Freeze(); if (dance > 0) m.Act(dance, when); float y = m.look.tall - (m.look.small ? Mate.Short : 0);
        var c = new GameObject("Retrato").AddComponent<Camera>(); c.enabled = false; c.transform.position = at + (whole ? new Vector3(.75f, 1.35f, 3.3f) : new Vector3(.24f, 1.68f + y, .98f)); c.transform.LookAt(at + new Vector3(0, whole ? .93f : 1.61f + y, 0)); c.fieldOfView = whole ? 36 : 32; c.nearClipPlane = .05f; c.farClipPlane = 6; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.Lerp(m.Tint, Color.white, .55f); c.renderingPath = RenderingPath.Forward;
        void Lamp(Vector3 p, float power, Color k) { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(c.transform); l.transform.position = at + p; l.type = LightType.Point; l.range = 9; l.intensity = power; l.color = k; l.renderMode = LightRenderMode.ForcePixel; } Lamp(new Vector3(1.1f, 2.5f, 1.9f), 1.75f, new Color(1, .95f, .88f)); Lamp(new Vector3(-1.5f, 1.8f, 1.2f), .7f, new Color(.8f, .88f, 1));
        var t = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; t.Create(); c.targetTexture = t; c.Render(); c.targetTexture = null; c.gameObject.SetActive(false); m.gameObject.SetActive(false); Destroy(c.gameObject); Destroy(m.gameObject); return t;
    }
}
