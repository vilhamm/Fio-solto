using System.Collections.Generic;
using UnityEngine;

/// Monta o galpão inteiro por código, sem arquivos de arte de terceiros.
public static partial class World {
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static Font font; static Material textMat; static readonly List<GameObject> stat = new List<GameObject>(); static bool fix;
    public static readonly List<Renderer> houses = new List<Renderer>(); public static readonly List<Bounds> solids = new List<Bounds>(); public static readonly List<Light> lamps = new List<Light>();
    public static Transform Root; public static ReflectionProbe probe, probe2;
    public const float RailY = 5.6f, TrayY = 3.25f, Bay = 11.6f, HX = 30, HZ = 24, HY = 12f, YardZ = -8, OX = 60.3f; public const int Halls = 2; static Vector3 Off(int h) => new Vector3(h * OX, 0, 0); // o segundo galpão fica colado a leste do primeiro
    public static readonly Color LampGlow = new Color(6.2f, 5.3f, 4.2f), TubeGlow = new Color(4.4f, 4.1f, 3.6f);
    public static readonly List<ReflectionProbe> roomProbes = new List<ReflectionProbe>(); public static readonly List<Material> fans = new List<Material>();
    // porta: 0 vazia, 1 uma ponta, 2 cabo ligado, 3 errada, 4 é aqui, 5 ligada sem energia
    static readonly Color[] ledGlow = { Color.black, new Color(3.2f, 1.45f, .12f), new Color(.08f, 2.3f, .55f), new Color(4.5f, .2f, .1f), new Color(1.6f, 2.8f, 3.6f), new Color(.02f, .16f, .06f) };
    public static readonly Color[] LedLight = { Color.black, new Color(1, .6f, .14f), new Color(.2f, 1, .45f), new Color(1, .12f, .06f), new Color(.55f, .85f, 1), Color.black };
    public static Material Led(int s) => Mat(new Color(.05f, .055f, .06f), .8f, ledGlow[s], 0, s == 2 ? 7 : 0);
    static readonly Color Steel = new Color(.36f, .39f, .43f), Dark = new Color(.045f, .05f, .06f), Navy = new Color(.06f, .13f, .2f), Yel = new Color(.9f, .55f, .05f), Wood = new Color(.34f, .19f, .09f);
    public static readonly Color[] SecCol = { new Color(1f, .33f, .06f), new Color(.05f, .55f, .95f), new Color(.98f, .72f, .06f), new Color(.72f, .18f, .85f), new Color(.15f, .75f, .32f), new Color(1f, .22f, .5f), new Color(.08f, .8f, .74f), new Color(.62f, .72f, .86f),
        new Color(.6f, .95f, .1f), new Color(.95f, .1f, .12f), new Color(.28f, .3f, 1f), new Color(1f, .82f, .35f), new Color(.05f, .7f, .5f), new Color(.45f, .82f, 1f), new Color(.9f, .2f, .75f), new Color(.85f, .45f, .2f) };

    // tipos: 0 liso, 1 concreto, 2 parede, 3 piso perfurado, 4 metal escovado, 5 telha, 6 faixa de perigo
    public static Material Mat(Color c, float gloss = .3f, Color? glow = null, float metal = 0, int kind = 0) => Get("FioLit", c, gloss, glow, metal, kind);
    public static Material Plain(Color c, float gloss = .3f, Color? glow = null, float metal = 0) => Get("FioPlain", c, gloss, glow, metal, 0);
    static Material Get(string sh, Color c, float gloss, Color? glow, float metal, int kind) {
        string k = sh + c + "|" + gloss + "|" + glow + "|" + metal + "|" + kind; if (mats.TryGetValue(k, out var m) && m) return m;
        m = new Material(Resources.Load<Shader>(sh)) { enableInstancing = true }; m.SetColor("_Color", c); m.SetFloat("_Gloss", gloss); m.SetFloat("_Metal", metal); m.SetColor("_Glow", glow ?? Color.black); if (sh == "FioLit") m.SetFloat("_Kind", kind); return mats[k] = Psx.Dress(m, sh);
    }
    public static Material Guide(Color c, bool holo = false, int late = 0) { string k = "h" + c + holo + late; if (mats.TryGetValue(k, out var m) && m) return m; m = new Material(Resources.Load<Shader>("FioGuide")); m.SetColor("_Color", c); m.SetFloat("_Holo", holo ? 1 : 0); m.SetFloat("_ZT", holo ? 4 : 8); m.renderQueue = 3020 + late; return mats[k] = m; }
    public static Material Glow(Color c, int mode = 0) { string k = "g" + c + mode; if (mats.TryGetValue(k, out var m) && m) return m; m = new Material(Resources.Load<Shader>("FioGlow")); m.SetColor("_Color", c); m.SetFloat("_Mode", mode); return mats[k] = m; }

    public static Transform Part(Transform parent, Mesh mesh, Vector3 pos, Material mat, bool shadow = true) {
        var g = new GameObject("Peca"); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (fix) stat.Add(g); return g.transform;
    }
    static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material mat, bool col = true, float bevel = .015f, bool shadow = true) { var t = Part(parent, Geo.Box(size, bevel), pos, mat, shadow); if (col) t.gameObject.AddComponent<BoxCollider>().size = size; return t.gameObject; }
    static Transform Cyl(Transform parent, Vector3 a, Vector3 b, float r, Material mat) { var t = Part(parent, Geo.Cyl(r, Mathf.Round(Vector3.Distance(a, b) * 100) / 100, Mathf.Min(.01f, r * .3f)), (a + b) / 2, mat); t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); return t; }
    static void Solid(GameObject g) => solids.Add(g.GetComponent<BoxCollider>().bounds);
    static T Trigger<T>(Transform parent, Vector3 pos, Vector3 size) where T : Component { var g = new GameObject(typeof(T).Name); g.transform.SetParent(parent, false); g.transform.localPosition = pos; var b = g.AddComponent<BoxCollider>(); b.size = size; b.isTrigger = true; return g.AddComponent<T>(); }

    public static TextMesh Text(string s, Transform parent, Vector3 pos, Quaternion rot, float height, Color c) {
        if (!font) { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); textMat = new Material(Resources.Load<Shader>("FioText")); }
        var g = new GameObject("Texto") { layer = Psx.Texto }; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot;
        var t = g.AddComponent<TextMesh>(); t.font = font; t.fontSize = 72; t.fontStyle = FontStyle.Bold; t.characterSize = height * 10f / 72f; t.text = s; t.color = c; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
        textMat.mainTexture = font.material.mainTexture; g.GetComponent<MeshRenderer>().sharedMaterial = textMat; return t;
    }

    /// Mantém o cabo dentro do galpão e por cima dos móveis.
    public static Vector3 Clamp(Vector3 v, float r, List<Bounds> list, List<Pile> hills = null) {
        v.x = Side(v, r); v.z = Mathf.Clamp(v.z, -HZ + r, HZ - r); if (v.y < r) v.y = r;
        foreach (var h in hills ?? piles) { if (h.single) continue; float mx = v.x - h.at.x, mz = v.z - h.at.z, q = mx * mx + mz * mz; if (q < h.R * h.R) { float top = h.Y(Mathf.Sqrt(q)) * h.k + r; if (v.y < top) v.y = top; } }
        foreach (var b in list) {
            Vector3 lo = b.min, hi = b.max; if (v.x < lo.x - r || v.x > hi.x + r || v.z < lo.z - r || v.z > hi.z + r || v.y > hi.y + r || v.y < lo.y - r) continue;
            float up = hi.y + r - v.y, fr = v.z - lo.z + r, bk = hi.z + r - v.z, le = v.x - lo.x + r, ri = hi.x + r - v.x, m = Mathf.Min(up, Mathf.Min(Mathf.Min(fr, bk), Mathf.Min(le, ri)));
            if (m == up) v.y += up; else if (m == fr) v.z -= fr; else if (m == bk) v.z += bk; else if (m == le) v.x -= le; else v.x += ri;
        }
        return v;
    }

    /// Limites de leste a oeste, com a parede do meio e a passagem do portão entre os dois galpões.
    static float Side(Vector3 v, float r) {
        float x = Mathf.Clamp(v.x, -HX + r, HX + OX - r); if (x <= HX - r || x >= HX + (Portao.Aberto ? .3f + r : 2)) return x;
        if (Portao.Aberto && Mathf.Abs(v.z - Street) < Portao.Meia - r * .5f && v.y < Portao.Vao) return x; return !Portao.Aberto || x < HX + .15f ? HX - r : HX + .3f + r;
    }

    public static float[] Far(float tiny, float small) { var f = new float[32]; f[8] = tiny; f[9] = small; return f; }
    public static void Build(Game g) {
        houses.Clear(); solids.Clear(); mats.Clear(); Psx.Clear(); stat.Clear(); g.aisles.Clear(); lamps.Clear(); roomProbes.Clear(); fans.Clear(); foreach (var b in blocks) Object.Destroy(b); blocks.Clear(); font = null; fix = true; Geo.Textures(); Root = new GameObject("Galpao").transform; var R = Root;
        // um galpão inteiro de cada vez, para os números de tudo o que já existia não mudarem
        for (int h = 0; h < Halls; h++) { if (h > 0) { R = new GameObject("Bairro novo").transform; R.SetParent(Root, false); R.localPosition = Off(h); } Hall(R, h); if (h == 0) Hill(R); else Hill2(R); Walls(R, h); for (int s = h * 8; s < h * 8 + 8; s++) MakeSector(g, s); Streets(R, h); if (h == 0) Yard0(g, R); else Yard2(g, R); Piles(Root, h); Stains(g, R, h); Lights(R, h); }
        R = Root; Portao.Make(R); Grid(); Harden(); for (int h = 0; h < Halls; h++) MakeCables(g, h);
        fix = false; MakeUrgent(); Physics.SyncTransforms(); foreach (var o in stat) if (o.TryGetComponent<MeshRenderer>(out var mr) && !o.GetComponent<Collider>()) { float big = mr.bounds.size.magnitude; if (big < .9f) o.layer = big < .35f ? 8 : 9; } // miudezas somem de longe
        Merge(R); foreach (var l in lamps) l.layerShadowCullDistances = Far(9, 16);
    }

    /// Funde as peças fixas de mesmo material em blocos, para a placa de vídeo desenhar tudo em poucas chamadas.
    static void Merge(Transform R) {
        var groups = new Dictionary<(Material, int, UnityEngine.Rendering.ShadowCastingMode, int, int), List<CombineInstance>>();
        foreach (var o in stat) {
            if (!o || !o.TryGetComponent<MeshRenderer>(out var mr) || !o.TryGetComponent<MeshFilter>(out var mf)) continue; float c = o.layer == 8 ? 3.25f : 6.5f; var p = mr.bounds.center; bool big = mr.bounds.size.magnitude > 14;
            var key = (mr.sharedMaterial, o.layer, mr.shadowCastingMode, big ? p.x < HX + .15f ? 999 : 1999 : Mathf.FloorToInt(p.x / c), big ? 999 : Mathf.FloorToInt(p.z / c)); if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = mf.sharedMesh, transform = R.worldToLocalMatrix * o.transform.localToWorldMatrix }); Object.DestroyImmediate(mr); Object.DestroyImmediate(mf);
        }
        foreach (var g in groups) { var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(g.Value.ToArray()); Geo.Fine(m, 2); m.RecalculateBounds(); m.UploadMeshData(true); var o = new GameObject("Bloco"); o.layer = g.Key.Item2; o.transform.SetParent(R, false); o.AddComponent<MeshFilter>().sharedMesh = m; var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = g.Key.Item1; mr.shadowCastingMode = g.Key.Item3; blocks.Add(m); }
        stat.Clear();
    }
    static readonly List<Mesh> blocks = new List<Mesh>();

    static void Hall(Transform R, int hall) {
        bool nv = hall > 0; Material conc = Mat(nv ? new Color(.34f, .285f, .245f) : new Color(.30f, .295f, .285f), .55f, null, 0, 1), wall = Mat(nv ? new Color(.50f, .33f, .25f) : new Color(.46f, .45f, .43f), .12f, null, 0, 2), low = Mat(nv ? new Color(.17f, .075f, .06f) : new Color(.10f, .15f, .17f), .4f, null, 0, 2), beam = Mat(new Color(.17f, .18f, .19f), .45f, null, .5f, 0), roof = Mat(nv ? new Color(.31f, .26f, .22f) : new Color(.24f, .27f, .31f), .3f, null, .3f, 5), pipe = Mat(new Color(.5f, .54f, .6f), .6f, null, .8f, 4), red = Mat(new Color(.6f, .07f, .04f), .5f), haz = Mat(Yel, .4f, null, 0, 6);
        Box(R, new Vector3(0, -.1f, 0), new Vector3(2 * HX, .2f, 2 * HZ), conc, true, 0.001f); Box(R, new Vector3(nv ? .35f : 0, HY + .1f, 0), new Vector3(2 * HX + (nv ? .3f : 1), .2f, 2 * HZ + 1), roof);
        int mid = nv ? -1 : 1; // lado da parede que os dois galpões dividem: o primeiro faz a parede, cada um pinta o seu lado
        float dA = Street - Portao.Meia, dB = Street + Portao.Meia; void Cut(float x, float y, float w, float h, float ends, Material m, bool col) { foreach (var (a, b) in new[] { (-HZ - ends, dA), (dB, HZ + ends) }) { var o = Box(R, new Vector3(x, y, (a + b) / 2), new Vector3(w, h, b - a), m, col); if (col) solids.Add(new Bounds(new Vector3(x, y, (a + b) / 2), new Vector3(.08f, h, b - a))); } }
        Cut(mid * (HX - .01f), .7f, .04f, 1.4f, 0, low, false); Cut(mid * (HX - .02f), 1.42f, .06f, .05f, 0, Mat(Yel, .4f), false);
        if (!nv) { Cut(HX + .15f, HY / 2, .3f, HY, .3f, wall, true); Box(R, new Vector3(HX + .15f, 9.05f, Street), new Vector3(.3f, HY - 6.1f, dB - dA), wall); }
        foreach (int s in new[] { -mid }) { Box(R, new Vector3(s * (HX + .15f), HY / 2, 0), new Vector3(.3f, HY, 2 * HZ + .6f), wall); Box(R, new Vector3(s * (HX - .01f), .7f, 0), new Vector3(.04f, 1.4f, 2 * HZ), low, false); Box(R, new Vector3(s * (HX - .02f), 1.42f, 0), new Vector3(.06f, .05f, 2 * HZ), Mat(Yel, .4f), false); }
        // fundo com cinco janelões altos
        Box(R, new Vector3(0, 1.75f, HZ + .15f), new Vector3(2 * HX, 3.5f, .3f), wall); Box(R, new Vector3(0, 10.75f, HZ + .15f), new Vector3(2 * HX, 2.5f, .3f), wall); Box(R, new Vector3(0, .7f, HZ - .01f), new Vector3(2 * HX, 1.4f, .04f), low, false);
        for (int i = 0; i <= 5; i++) { bool e = i == 0 || i == 5; float x = (i - 2.5f) * Bay; Box(R, new Vector3(e ? Mathf.Sign(x) * 29f : x, 6.5f, HZ + .15f), new Vector3(e ? 2.4f : 2f, 6f, .3f), wall); }
        for (int s = 0; s < 5; s++) { float x = (s - 2) * Bay; for (int k = -3; k <= 3; k++) Box(R, new Vector3(x + k * 1.6f, 6.5f, HZ + .1f), new Vector3(k % 3 == 0 ? .1f : .05f, 6f, .08f), beam, false, .008f); foreach (float y in new[] { 3.53f, 5f, 6.5f, 8f, 9.47f }) Box(R, new Vector3(x, y, HZ + .08f), new Vector3(9.7f, y < 4 ? .12f : .06f, y < 4 ? .3f : .08f), beam, false, .008f); }
        // frente com o portão
        foreach (int s in new[] { -1, 1 }) { Box(R, new Vector3(s * 18f, HY / 2, -HZ - .15f), new Vector3(24, HY, .3f), wall); Box(R, new Vector3(s * 6.1f, 2.9f, -HZ + .1f), new Vector3(.3f, 5.8f, .3f), haz); }
        Box(R, new Vector3(0, 8.8f, -HZ - .15f), new Vector3(12.2f, 6.4f, .3f), wall); Box(R, new Vector3(0, 2.8f, -HZ - .1f), new Vector3(12, 5.6f, .12f), Mat(new Color(.42f, .46f, .5f), .45f, null, .5f, 5)); Box(R, new Vector3(0, .25f, -HZ + .02f), new Vector3(12, .5f, .06f), haz, false);
        Text(nv ? "BAIRRO NOVO" : "FIO SOLTO", R, new Vector3(0, 8.6f, -HZ + .06f), Quaternion.Euler(0, 180, 0), 1.7f, new Color(.85f, .93f, 1f)); Text(nv ? "PUXADINHO OFICIAL DA CENTRAL" : "CENTRAL DE LIGAÇÕES DO BAIRRO", R, new Vector3(0, 7.2f, -HZ + .06f), Quaternion.Euler(0, 180, 0), .42f, new Color(.6f, .72f, .8f));
        // colunas e treliças altas, sem coluna no meio do monte
        for (int i = 0; i <= 5; i++) {
            float x = (i - 2.5f) * Bay; foreach (float z in new[] { -HZ + .3f, FrontS, FrontS + RoomD, FrontN, HZ - .3f }) { Box(R, new Vector3(x, HY / 2, z), new Vector3(.12f, HY, .4f), beam); foreach (int s in new[] { -1, 1 }) Box(R, new Vector3(x, HY / 2, z + s * .2f), new Vector3(.42f, HY, .04f), beam, false); if (Mathf.Abs(z) < 20) { solids.Add(new Bounds(R.position + new Vector3(x, HY / 2, z), new Vector3(.42f, HY, .46f))); Box(R, new Vector3(x, .6f, z), new Vector3(.5f, 1.2f, .54f), haz, false); } }
            Box(R, new Vector3(x, 10.3f, 0), new Vector3(.18f, .18f, 2 * HZ), beam, false); Box(R, new Vector3(x, 11.8f, 0), new Vector3(.22f, .22f, 2 * HZ), beam, false);
            for (int k = 0; k < 16; k++) { float z = -HZ + k * 3; Cyl(R, new Vector3(x, k % 2 == 0 ? 10.35f : 11.7f, z), new Vector3(x, k % 2 == 0 ? 11.7f : 10.35f, z + 3), .04f, beam); }
        }
        for (int k = 0; k < 11; k++) Box(R, new Vector3(0, 11.85f, -20 + k * 4), new Vector3(2 * HX, .16f, .12f), beam, false);
        // dutos de ar frio e canos
        foreach (float z in new[] { -13.5f, 4.6f }) { Cyl(R, new Vector3(-29, 9.2f, z), new Vector3(29, 9.2f, z), .5f, pipe); for (int k = 0; k < 15; k++) Cyl(R, new Vector3(-26.7f + k * 3.8f, 9.2f, z), new Vector3(-26.62f + k * 3.8f, 9.2f, z), .55f, pipe); for (int k = 0; k < 6; k++) Box(R, new Vector3(-20.8f + k * 8.3f, 8.66f, z), new Vector3(.8f, .18f, .55f), pipe, false); }
        float wx = HX - .2f; void Along(float x, float y, float rad, Material m, float gap, float over) { // na parede do meio o cano sobe e passa por cima do portão
            if (x * mid < 0) { Cyl(R, new Vector3(x, y, -HZ + .5f), new Vector3(x, y, HZ - .5f), rad, m); return; }
            foreach (int e in new[] { -1, 1 }) { float z = Street + e * (Portao.Meia + gap); Cyl(R, new Vector3(x, y, e * (HZ - .5f)), new Vector3(x, y, z), rad, m); Cyl(R, new Vector3(x, y - rad, z), new Vector3(x, over + rad, z), rad, m); } Cyl(R, new Vector3(x, over, dA - gap), new Vector3(x, over, dB + gap), rad, m);
        }
        Along(-wx, 3, .07f, red, .5f, 6.55f); Along(-wx, 3.25f, .05f, pipe, .3f, 6.35f); Along(wx, 3.4f, .09f, pipe, .4f, 6.4f);
        for (int k = 0; k < 10; k++) if (!nv || k != 6) Cyl(R, new Vector3(-wx, 0, -20 + k * 4.5f), new Vector3(-wx, 3.2f, -20 + k * 4.5f), .035f, pipe);
        // faixas de luz nas paredes laterais
        foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 7; k++) if (s != mid || k != 4) { var p = new Vector3(s * (HX - .08f), 5.4f, -19 + k * 6.2f); Box(R, p, new Vector3(.1f, .16f, 2.4f), Mat(Dark, .3f), false); Box(R, p + new Vector3(-s * .06f, 0, 0), new Vector3(.02f, .07f, 2.3f), Mat(Color.black, .3f, new Color(2.5f, 2f, 1.4f)), false, .004f); }
    }

    static void Hill(Transform R) {
        var ground = Mat(new Color(.035f, .05f, .06f), .05f); var rnd = new System.Random(5); float F() => (float)rnd.NextDouble();
        for (int r = 0; r < 6; r++) Box(R, new Vector3(0, -4 + r * 2.7f, 39 + r * 7), new Vector3(170, 8, 9), ground, false, .02f, false);
        var spots = new List<Vector3>();
        for (int r = 0; r < 6; r++) for (int c = 0; c < 17; c++) {
            float x = (c - 8) * (5.6f + r * .8f) + F() * 1.5f, z = 35.5f + r * 7 + F(), y = -.0f + r * 2.7f, w = 3.4f + F() * 1.4f, h = 2.8f + F() * 2.2f; Color hc = Color.HSVToRGB(F() < .6f ? .05f + F() * .06f : F(), .45f, .28f + F() * .2f);
            Box(R, new Vector3(x, y + h / 2, z), new Vector3(w, h, 3), Mat(hc, .1f, hc * .035f, 0, 2), false, .02f, false); Box(R, new Vector3(x, y + h + .08f, z), new Vector3(w + .3f, .16f, 3.3f), Mat(new Color(.13f, .1f, .1f), .1f), false, .02f, false);
            if (F() < .4f) { Cyl(R, new Vector3(x + 1, y + h, z), new Vector3(x + 1, y + h + 1.1f, z), .45f, Mat(new Color(.08f, .2f, .4f), .3f)); }
            for (int k = 0; k < 2; k++) spots.Add(new Vector3(x + (k * 2 - 1) * w * .24f, y + h - 1.05f, z - 1.53f));
        }
        for (int i = spots.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); var t = spots[i]; spots[i] = spots[j]; spots[j] = t; }
        spots.Sort((a, b) => (Mathf.Abs(a.x) + a.z * .3f).CompareTo(Mathf.Abs(b.x) + b.z * .3f)); fix = false;
        for (int i = 0; i < 200; i++) houses.Add(Box(R, spots[i], new Vector3(.95f, .85f, .06f), Mat(new Color(.03f, .04f, .06f), .7f), false, .01f, false).GetComponent<Renderer>()); fix = true;
        for (int i = 0; i < 14; i++) { var p = new Vector3(-42 + i * 6.5f, 2.6f + (i % 5) * 2.7f, 34.3f + (i % 5) * 7); Box(R, p, Vector3.one * .22f, Mat(Color.black, .2f, new Color(4, 2f, .7f)), false, .05f, false); }
        Part(R, Geo.Lathe(24, 0, -1.6f, 1.1f, -1.1f, 1.6f, 0, 1.1f, 1.1f, 0, 1.6f), new Vector3(-20, 47, 118), Mat(Color.black, 0, new Color(1.5f, 1.6f, 1.7f)), false);
    }

    static Transform LampAt(Transform R, Vector3 p, Color c, float power, float angle, out Light l, out Renderer bulb, bool shaft = true) {
        Cyl(R, p + Vector3.up * .3f, new Vector3(p.x, HY, p.z), .015f, Mat(Dark, .3f)); Part(R, Geo.Lathe(24, .08f, .32f, .12f, .3f, .14f, .2f, .5f, -.08f, .52f, -.12f, .48f, -.1f, .12f, .16f), p, Mat(new Color(.07f, .075f, .08f), .6f, null, .6f));
        fix = false; var b = Part(R, Geo.Lathe(16, 0, -.12f, .1f, -.08f, .14f, 0, .08f, .12f, 0, .14f), p + Vector3.down * .02f, Mat(new Color(.3f, .3f, .3f), .4f, LampGlow), false); fix = true; bulb = b.GetComponent<Renderer>();
        l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(R, false); l.transform.localPosition = p + Vector3.down * .1f; l.transform.rotation = Quaternion.Euler(90, 0, 0); l.type = LightType.Spot; l.spotAngle = angle; l.range = p.y * 2.3f; l.intensity = power; l.color = c; l.shadowStrength = .9f; l.shadowBias = .04f; l.shadowNormalBias = .3f; lamps.Add(l);
        if (shaft) { float sh = Mathf.Min(p.y * .8f, 6); fix = false; var sf = Part(l.transform, Geo.Lathe(28, .3f, 0, 1f, -1), Vector3.zero, Glow(c * new Color(.016f, .016f, .016f), 1), false); sf.rotation = Quaternion.identity; sf.localPosition = Vector3.zero; float wd = Mathf.Tan(angle * .32f * Mathf.Deg2Rad) * sh; sf.localScale = new Vector3(wd, sh, wd); fix = true; }
        return b;
    }

    static void Lights(Transform R, int h) {
        if (h == 0) { RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.36f, .37f, .39f); RenderSettings.ambientEquatorColor = new Color(.30f, .30f, .30f); RenderSettings.ambientGroundColor = new Color(.225f, .215f, .20f); }
        var cool = new Color(1f, .92f, .8f); LampAt(R, new Vector3(5.5f, 4.6f, -11 + YardZ), new Color(1, .82f, .62f), 3.4f, 95, out _, out _); foreach (float x in new[] { -19f, -7f, 6f, 18f }) LampAt(R, new Vector3(x, 6.6f, -13.6f), cool, 4.2f, 110, out _, out _);
        // luz rebatida do pátio e das ruas, sem sombra
        foreach (var p in new[] { new Vector3(-16, 4.2f, -18), new Vector3(-4, 4.2f, -18.5f), new Vector3(10, 4.2f, -18), new Vector3(22, 4.2f, -17), new Vector3(0, 3.6f, -3), new Vector3(-17, 3.8f, 7), new Vector3(0, 3.8f, 7), new Vector3(17, 3.8f, 7), new Vector3(0, 3.6f, 18) }) { var f = new GameObject("Luz rebatida").AddComponent<Light>(); f.transform.SetParent(R, false); f.transform.localPosition = p; f.type = LightType.Point; f.range = 12; f.intensity = .75f; f.color = new Color(1, .84f, .66f); f.shadows = LightShadows.None; }
        if (h == 0) { var moon = new GameObject("Lua").AddComponent<Light>(); moon.transform.SetParent(R, false); moon.type = LightType.Directional; moon.intensity = .6f; moon.color = new Color(.55f, .68f, 1f); moon.transform.rotation = Quaternion.Euler(24, 168, 0); moon.shadows = LightShadows.Soft; }
        var probe = new GameObject("Reflexo").AddComponent<ReflectionProbe>(); if (h == 0) World.probe = probe; else probe2 = probe; probe.transform.SetParent(R, false); probe.transform.localPosition = new Vector3(0, 5.2f, -12); probe.size = new Vector3(2 * HX, 24, 2 * HZ); probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting; probe.resolution = 256; probe.hdr = true; probe.boxProjection = true; probe.nearClipPlane = .3f; probe.farClipPlane = 110; probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor; probe.backgroundColor = new Color(.035f, .06f, .13f);
    }

    static void MakeRack(Game g, Sector sec, Transform root, Vector3 at, float yaw, int id) {
        var T = new GameObject("Rack").transform; T.SetParent(root, false); T.localPosition = at; T.localRotation = Quaternion.Euler(0, yaw, 0); var r = T.gameObject.AddComponent<Rack>(); r.index = id; r.sector = sec.index; g.racks.Add(r); Color sc = SecCol[sec.index];
        Material body = Mat(new Color(.06f, .063f, .068f), .55f, null, .5f), face = Mat(new Color(.27f, .28f, .295f), .58f, null, .8f, 4), blk = Mat(new Color(.02f, .021f, .023f), .4f), shell = Mat(new Color(.55f, .56f, .57f), .72f, null, .95f, 4), gold = Mat(new Color(.95f, .66f, .25f), .8f, null, 1);
        var core = Box(T, new Vector3(0, 1.25f, .47f), new Vector3(1.6f, 2.5f, .86f), body, true, .07f); solids.Add(new Bounds(core.transform.position - T.forward * .05f, Mathf.Abs(yaw) > 45 ? new Vector3(.96f, 2.5f, 1.6f) : new Vector3(1.6f, 2.5f, .96f))); /* inclui a frente dos servidores, para o fio não entrar nela */ fix = false; var labels = r.labels = new GameObject("Etiquetas"); labels.transform.SetParent(T, false); fix = true;
        // laterais e fundo com painel, respiros e trinco
        foreach (int k in new[] { -1, 1 }) { Box(T, new Vector3(k * .8f, 1.22f, .47f), new Vector3(.018f, 2.16f, .66f), body, false, .008f); foreach (float h in new[] { .42f, 1.92f }) for (int j = 0; j < 7; j++) Box(T, new Vector3(k * .81f, h + j * .042f, .47f), new Vector3(.012f, .014f, .46f), blk, false, .004f, false); Box(T, new Vector3(k * .812f, 1.25f, .2f), new Vector3(.018f, .13f, .035f), shell, false, .008f, false); }
        foreach (int k in new[] { -1, 1 }) Box(T, new Vector3(k * .755f, 1.22f, .0f), new Vector3(.1f, 2.44f, .15f), body, false, .04f);
        Box(T, new Vector3(0, 2.36f, .0f), new Vector3(1.6f, .28f, .13f), body, false, .05f); fix = false; foreach (int k in new[] { -1, 1 }) sec.strips.Add(Part(T, Geo.Box(new Vector3(.014f, 2.02f, .014f), .006f), new Vector3(k * .755f, 1.13f, -.076f), blk, false).GetComponent<Renderer>()); fix = true; Text(r.Letter, T, new Vector3(-.52f, 2.36f, -.068f), Quaternion.identity, .25f, Color.white);
        Box(T, new Vector3(.12f, 2.36f, -.055f), new Vector3(.74f, .16f, .02f), blk, false, .006f);
        fix = false; r.status = Part(T, Geo.Box(new Vector3(.68f, .035f, .02f), .008f), new Vector3(.12f, 2.36f, -.066f), Mat(Color.black), false).GetComponent<Renderer>(); fix = true;
        Box(T, new Vector3(0, .1f, 0), new Vector3(1.5f, .12f, .06f), blk, false, .01f); var rnd = new System.Random(id);
        for (int u = 0; u < 5; u++) {
            float y = 1.95f - u * .42f; Box(T, new Vector3(0, y, .0f), new Vector3(1.4f, .39f, .07f), face, false, .022f); Box(T, new Vector3(-.445f, y - .02f, -.034f), new Vector3(.4f, .235f, .014f), blk, false, .006f);
            for (int k = 0; k < 2; k++) { var fp = new Vector3(-.543f + k * .196f, y - .02f, -.043f); Part(T, Geo.Fan(.19f), fp + Vector3.back * .001f, fans[sec.index], false); Part(T, Geo.Ring(.192f, .192f, .096f, .0055f), fp, face, false); }
            for (int k = 0; k < 4; k++) Part(T, Geo.Lathe(8, .009f, 0, .007f, .004f, 0, .004f), new Vector3((k % 2 * 2 - 1) * .675f, y + (k / 2 * 2 - 1) * .165f, -.035f), shell, false).localRotation = Quaternion.Euler(-90, 0, 0);
            Box(T, new Vector3(.245f, y + .172f, -.037f), new Vector3(.78f, .012f, .006f), blk, false, .002f, false);
            foreach (int k in new[] { -1, 1 }) Cyl(T, new Vector3(k * .67f, y - .12f, -.05f), new Vector3(k * .67f, y + .12f, -.05f), .012f, face);
            for (int k = 0; k < 3; k++) Part(T, Geo.Lathe(10, .011f, 0, .010f, .005f, .006f, .009f, 0, .010f), new Vector3(-.2f, y + .06f - k * .055f, -.035f), Mat(Color.black, .8f, rnd.Next(3) > 0 ? new Color(.1f, 1.3f, .5f) : new Color(1.4f, .65f, .1f), 0, 7), false).localRotation = Quaternion.Euler(-90, 0, 0);
            for (int k = 0; k < 4; k++) {
                int n = u * 4 + k; var pos = new Vector3(-.055f + k * .2f, y - .045f, -.04f); Part(T, Geo.Box(new Vector3(.142f, .122f, .034f), .015f), pos, shell, false); Box(T, pos + Vector3.back * .0125f, new Vector3(.1f, .08f, .012f), Mat(new Color(.004f, .004f, .005f), .1f), false, .005f, false); Part(T, Geo.Pins, pos + new Vector3(0, .023f, -.0185f), gold, false);
                var p = Trigger<Port>(T, pos + Vector3.back * .02f, new Vector3(.18f, .26f, .14f)); p.name = "Porta"; p.rack = r; p.id = id * 20 + n; r.ports[n] = p; g.ports.Add(p);
                Text(p.Label, labels.transform, pos + new Vector3(0, .125f, .0f), Quaternion.identity, .05f, Color.white);
                fix = false; p.led = Part(T, Geo.Ring(.164f, .144f, .03f, .0075f), pos + Vector3.back * .008f, Led(0), false).GetComponent<Renderer>(); p.led.gameObject.layer = 9; fix = true;
            }
        }
        var door = Trigger<RackDoor>(T, new Vector3(-.45f, 1.2f, -.05f), new Vector3(.56f, 2.1f, .12f)); door.rack = r;
        r.dust = MakeDust(g, T, new Vector3(-.45f, 1.2f, -.066f), Quaternion.identity, new Vector2(.6f, 2.1f), new Color(.42f, .34f, .24f, .9f), 0); r.dust.rack = r; r.dust.amount = .15f + (id * 37 % 10) * .085f;
        fix = false; r.smoke = new GameObject("Defeito"); r.smoke.transform.SetParent(T, false); var li = r.smoke.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(1, .15f, .05f); li.range = 3; li.intensity = 2.2f; li.transform.localPosition = new Vector3(0, 2.4f, -.7f); r.smoke.SetActive(false); fix = true;
    }

    static Dust MakeDust(Game g, Transform parent, Vector3 pos, Quaternion rot, Vector2 size, Color c, float gloss) {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "Sujeira"; Object.DestroyImmediate(q.GetComponent<Collider>()); q.transform.SetParent(parent, false); q.transform.localPosition = pos; q.transform.localRotation = rot; q.transform.localScale = new Vector3(size.x, size.y, 1);
        var m = new Material(Resources.Load<Shader>("FioDust")); m.SetColor("_Color", c); m.SetFloat("_Gloss", gloss); Psx.Dress(m, "FioDust"); var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var b = q.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(.72f, .72f, .05f); var d = q.AddComponent<Dust>(); d.index = g.dust.Count; d.Init(m); g.dust.Add(d); return d;
    }
    static void Stains(Game g, Transform R, int hall) {
        var rnd = new System.Random(9 + hall); Vector2[] at = { new Vector2(3.2f, -12), new Vector2(-12.5f, -12.6f), new Vector2(10.6f, -7.6f), new Vector2(-10.4f, -7.4f), new Vector2(2, -5.6f), new Vector2(.4f, 1.2f), new Vector2(9.6f, 6.8f), new Vector2(-9.4f, 6.6f), new Vector2(-24, 8.4f), new Vector2(24.5f, 6.6f), new Vector2(23.4f, -7.4f), new Vector2(-23.6f, -7.5f), new Vector2(10.4f, 13.6f), new Vector2(-10.6f, 13.6f), new Vector2(23.4f, 13.8f), new Vector2(-23.5f, 13.7f), new Vector2(2.4f, 14.6f), new Vector2(20.6f, -19), new Vector2(-21.5f, -12.4f), new Vector2(1.8f, -18.4f) }; if (hall > 0) for (int i = 0; i < at.Length; i++) at[i] = Spots2[i];
        for (int i = 0; i < at.Length; i++) { bool oil = i % 3 != 2; MakeDust(g, R, new Vector3(at[i].x, .018f, at[i].y), Quaternion.Euler(90, rnd.Next(360), 0), new Vector2(2.4f + i % 4 * .45f, 2 + i % 3 * .5f), oil ? new Color(.012f, .011f, .014f, .95f) : new Color(.35f, .27f, .18f, .85f), oil ? .35f : .05f); }
    }

    static Transform Patio(Transform R0) { var R = new GameObject("Patio").transform; R.SetParent(R0, false); R.localPosition = new Vector3(0, 0, YardZ); return R; }
    /// O que os dois pátios têm igual: mesa da loja e da central, quadro e área de entrega.
    static void Desk(Transform R) {
        void Sol(Vector3 c, Vector3 z) => solids.Add(new Bounds(R.position + c, z)); Material dk = Mat(Dark, .5f), wood = Mat(Wood, .35f, null, 0, 4), beige = Mat(new Color(.62f, .57f, .45f), .35f), metal = Mat(Steel, .5f, null, .7f, 4);
        // mesa com a loja e a central
        var D = new GameObject("Mesa").transform; D.SetParent(R, false); D.localPosition = new Vector3(5.5f, 0, -11.2f); Sol(new Vector3(5.5f, .45f, -11.2f), new Vector3(2.8f, .9f, .95f));
        Box(D, new Vector3(0, .86f, 0), new Vector3(2.8f, .07f, .95f), wood, true, .015f); foreach (int k in new[] { -1, 1 }) Box(D, new Vector3(k * 1.1f, .42f, .05f), new Vector3(.5f, .82f, .8f), metal, true); for (int k = 0; k < 3; k++) foreach (int s in new[] { -1, 1 }) Box(D, new Vector3(s * 1.1f, .2f + k * .25f, -.36f), new Vector3(.42f, .2f, .03f), Mat(Navy, .5f), false, .01f);
        for (int k = 0; k < 2; k++) {
            float x = -.68f + k * 1.36f; Box(D, new Vector3(x, 1.25f, .12f), new Vector3(.78f, .62f, .3f), beige, false, .04f); Box(D, new Vector3(x, 1.25f, .33f), new Vector3(.55f, .45f, .25f), beige, false, .05f); Box(D, new Vector3(x, .92f, .12f), new Vector3(.4f, .06f, .35f), beige, false); Box(D, new Vector3(x, 1.27f, -.035f), new Vector3(.62f, .46f, .02f), Mat(new Color(.01f, .03f, .035f), .85f, k == 0 ? new Color(.02f, .5f, .55f) : new Color(.5f, .25f, .03f)), false, .02f);
            Text(k == 0 ? "LOJA" : "CENTRAL", D, new Vector3(x, 1.32f, -.052f), Quaternion.identity, k == 0 ? .16f : .115f, Color.white); Text(k == 0 ? "[Tab]" : "[C]", D, new Vector3(x, 1.17f, -.052f), Quaternion.identity, .07f, new Color(.8f, .9f, .9f)); Box(D, new Vector3(x, .91f, -.27f), new Vector3(.52f, .03f, .17f), beige, false, .008f); for (int j = 0; j < 3; j++) Box(D, new Vector3(x, .93f, -.32f + j * .05f), new Vector3(.47f, .012f, .035f), dk, false, .003f);
            var pc = Trigger<Computer>(D, new Vector3(x, 1.2f, -.05f), new Vector3(1.1f, .8f, .5f)); pc.console = k == 1;
        }
        Cyl(D, new Vector3(0, .9f, -.15f), new Vector3(0, 1.0f, -.15f), .045f, Mat(new Color(.7f, .1f, .05f), .7f));
        // quadro atrás da mesa
        Box(R, new Vector3(5.5f, 1.6f, -9.9f), new Vector3(3.4f, 1.5f, .08f), Mat(new Color(.25f, .16f, .09f), .2f), true); Sol(new Vector3(5.5f, 1, -9.9f), new Vector3(3.4f, 2, .12f)); foreach (int k in new[] { -1, 1 }) Box(R, new Vector3(5.5f + k * 1.6f, 1.15f, -9.9f), new Vector3(.08f, 2.3f, .12f), metal, false);
        for (int k = 0; k < 9; k++) Box(R, new Vector3(4.3f + k % 5 * .6f, 1.9f - k / 5 * .6f, -9.95f), new Vector3(.36f, .42f, .012f), Mat(k % 3 == 0 ? new Color(.85f, .75f, .3f) : k % 3 == 1 ? new Color(.8f, .8f, .76f) : new Color(.35f, .6f, .7f), .15f), false, .003f, false);
        // área de entrega: moldura listrada, caixas à esquerda e máquinas em paletes à direita
        var haz = Mat(Yel, .3f, null, 0, 6); float dx = Drop.center.x, dz = Drop.center.y - YardZ; Box(R, new Vector3(dx, .003f, dz), new Vector3(Drop.width, .008f, Drop.height), Mat(new Color(.13f, .13f, .13f), .3f, null, 0, 1), false, .002f, false);
        foreach (int s in new[] { -1, 1 }) { Box(R, new Vector3(dx, .006f, dz + s * (Drop.height / 2 - .09f)), new Vector3(Drop.width, .012f, .18f), haz, false, .002f, false); Box(R, new Vector3(dx + s * (Drop.width / 2 - .09f), .006f, dz), new Vector3(.18f, .012f, Drop.height), haz, false, .002f, false); } Text("ENTREGA", R, new Vector3(dx - 1.2f, .016f, dz - Drop.height / 2 - .34f), Quaternion.Euler(90, 180, 0), .46f, Yel);
        for (int k = 0; k < 2; k++) { var c = Trigger<Crate>(R, new Vector3(12.75f + k * 1.5f, .6f, dz), new Vector3(1.25f, 1.2f, 1.1f)); c.kind = k + 1; fix = false; var m = new GameObject("Modelo"); m.transform.SetParent(c.transform, false); m.transform.localPosition = Vector3.down * .6f; c.model = m; var pal = Plain(Wood, .2f); foreach (int z in new[] { -1, 0, 1 }) { Part(m.transform, Geo.Box(new Vector3(1.2f, .025f, .24f), .006f), new Vector3(0, .12f, z * .36f), pal); Part(m.transform, Geo.Box(new Vector3(.1f, .1f, 1), .008f), new Vector3(z * .5f, .055f, 0), pal); } var ma = new GameObject("Maquina").transform; ma.SetParent(m.transform, false); ma.localPosition = new Vector3(0, .13f, 0); var bd = Model(ma, k + 1, false); if (bd) bd.sharedMaterial = Plain(Color.black, .5f, new Color(.2f, 1.6f, 1.5f)); c.count = Text("", m.transform, new Vector3(0, k == 0 ? 1.2f : 1.45f, 0), Quaternion.identity, .24f, new Color(1, .8f, .25f)); fix = true; }
    }
    static void Yard0(Game g, Transform R0) {
        var R = Patio(R0); void Sol(Vector3 c, Vector3 z) => solids.Add(new Bounds(R.position + c, z)); var metal = Mat(Steel, .5f, null, .7f, 4); Desk(R); Bus(R, new Vector3(-13.2f, 0, -12.6f));
        // prateleiras, pneus, tambores e caixas
        for (int s = 0; s < 3; s++) { var S = new GameObject("Estante").transform; S.SetParent(R, false); S.localPosition = new Vector3(29.3f, 0, -13.6f + s * 2.9f); foreach (float y in new[] { .15f, 1f, 1.85f, 2.7f }) Box(S, new Vector3(0, y, 0), new Vector3(.9f, .05f, 2.6f), metal, false); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Box(S, new Vector3(a * .42f, 1.4f, b * 1.27f), new Vector3(.06f, 2.8f, .06f), Mat(new Color(.7f, .3f, .05f), .4f), false); var bc = S.gameObject.AddComponent<BoxCollider>(); bc.center = Vector3.up * 1.4f; bc.size = new Vector3(.9f, 2.8f, 2.6f); solids.Add(new Bounds(S.position + Vector3.up * 1.4f, bc.size));
            for (int k = 0; k < 9; k++) { float h = .3f + (k * 7 + s) % 4 * .09f; Color c = (k + s) % 4 == 0 ? new Color(.1f, .3f, .36f) : (k + s) % 4 == 2 ? new Color(.45f, .09f, .05f) : new Color(.42f, .29f, .16f); Box(S, new Vector3(0, .18f + k / 3 * .85f + h / 2, -.85f + k % 3 * .82f), new Vector3(.62f, h, .6f), Mat(c, .2f), false, .02f); } }
        for (int k = 0; k < 5; k++) { var t = Part(R, Geo.Lathe(28, .26f, -.12f, .44f, -.13f, .5f, -.08f, .5f, .08f, .44f, .13f, .26f, .12f, .26f, -.12f), new Vector3(-28.6f + k / 3 * 1.15f, .13f + k % 3 * .26f, -7.6f), Mat(new Color(.025f, .025f, .028f), .25f)); }
        Sol(new Vector3(-28, .4f, -7.6f), new Vector3(2.2f, .8f, 1.1f));
        for (int k = 0; k < 4; k++) { var p = new Vector3(28.8f - k % 2 * .75f, 0, -4.2f + k / 2 * .8f); var m = Mat(k == 1 ? new Color(.6f, .1f, .05f) : new Color(.06f, .25f, .4f), .5f, null, .4f); var c = Part(R, Geo.Lathe(24, 0, 0, .3f, 0, .32f, .02f, .3f, .05f, .3f, .3f, .32f, .32f, .3f, .34f, .3f, .6f, .32f, .62f, .3f, .64f, .3f, .9f, .31f, .93f, .28f, .93f, .28f, .9f, 0, .9f), p, m); c.gameObject.AddComponent<CapsuleCollider>().radius = .32f; Sol(p + Vector3.up * .47f, new Vector3(.64f, .94f, .64f)); }
        for (int k = 0; k < 3; k++) { var p = new Vector3(-7 + k * .0f, .4f + (k == 2 ? .75f : 0), -14.6f + (k == 1 ? 1 : 0)); var b = Box(R, p, new Vector3(.95f, .72f, .9f), Mat(new Color(.4f, .27f, .15f), .15f), true, .02f); if (k < 2) Sol(p, new Vector3(.95f, .8f, .9f)); Box(R, p + new Vector3(0, .0f, 0), new Vector3(.14f, .73f, .91f), Mat(new Color(.6f, .48f, .3f), .4f), false, .005f); }
        // veículos e máquinas compradas
        Vehicle V(U k, Vector3 pos, Vector3 size, float yaw) { var v = Trigger<Vehicle>(R, pos, size); v.GetComponent<BoxCollider>().center = Vector3.up * size.y / 2; v.kind = k; v.transform.rotation = Quaternion.Euler(0, yaw, 0); v.model = new GameObject("Modelo"); v.model.transform.SetParent(v.transform, false); return v; }
        fix = false; Material pk = Plain(Dark, .5f), py = Plain(Yel, .55f), pm = Plain(new Color(.6f, .62f, .65f), .7f, null, .8f);
        // bicicleta de entrega: duas rodas com raios, quadro, guidão, selim e cestinha
        var pt = V(U.Bike, new Vector3(-3.4f, 0, -12.6f), new Vector3(.7f, 1.2f, 1.7f), 0).model.transform; var pb = Plain(new Color(.05f, .32f, .5f), .6f); foreach (float z in new[] { -.52f, .52f }) { var hub = new Vector3(0, .33f, z); for (int k = 0; k < 20; k++) { float a = k * .31416f, b = a + .31416f; Vector3 q(float t, float rr) => hub + new Vector3(0, Mathf.Sin(t) * rr, Mathf.Cos(t) * rr); Cyl(pt, q(a, .32f), q(b, .32f), .02f, pk); if (k % 2 == 0) Cyl(pt, hub, q(a, .31f), .003f, pm); } Cyl(pt, hub - Vector3.right * .06f, hub + Vector3.right * .06f, .025f, pm); }
        Vector3 ba = new Vector3(0, .33f, -.52f), bb = new Vector3(0, .3f, -.05f), bs = new Vector3(0, .78f, -.2f), bh = new Vector3(0, .82f, .34f); Cyl(pt, ba, bb, .015f, pb); Cyl(pt, ba, bs, .013f, pb); Cyl(pt, bb, bs, .02f, pb); Cyl(pt, bb, bh, .022f, pb); Cyl(pt, bs, bh, .02f, pb); foreach (int s in new[] { -1, 1 }) { Cyl(pt, new Vector3(s * .05f, .33f, .52f), new Vector3(s * .04f, .8f, .36f), .013f, pm); Cyl(pt, new Vector3(0, 1.02f, .3f), new Vector3(s * .28f, 1.04f, .2f), .014f, pk); Part(pt, Geo.Box(new Vector3(.1f, .02f, .07f), .006f), new Vector3(s * .12f, .3f + s * .14f, -.05f), pk); } Cyl(pt, bh, new Vector3(0, 1.02f, .3f), .016f, pm); Cyl(pt, bs, bs + Vector3.up * .1f, .014f, pm); Part(pt, Geo.Box(new Vector3(.15f, .05f, .27f), .02f), bs + new Vector3(0, .12f, -.02f), pk);
        foreach (float y in new[] { .72f, .84f, .96f }) { float e = .13f + (y - .72f) * .15f; foreach (int s in new[] { -1, 1 }) { Cyl(pt, new Vector3(s * (e + .04f), y, .58f - e), new Vector3(s * (e + .04f), y, .58f + e), .007f, pm); Cyl(pt, new Vector3(-e - .04f, y, .58f + s * e), new Vector3(e + .04f, y, .58f + s * e), .007f, pm); } } for (int k = 0; k < 5; k++) foreach (int s in new[] { -1, 1 }) Cyl(pt, new Vector3(-.16f + k * .08f, .72f, .58f + s * .13f), new Vector3(-.19f + k * .095f, .96f, .58f + s * .166f), .005f, pm); Part(pt, Geo.Box(new Vector3(.34f, .015f, .27f), .004f), new Vector3(0, .72f, .58f), pm); Part(pt, Geo.Box(new Vector3(.07f, .06f, .04f), .015f), new Vector3(0, .62f, .5f), Plain(Color.black, .5f, new Color(3, 2.8f, 2)));
        var cr = V(U.Feira, new Vector3(-1.4f, 0, -13), new Vector3(.9f, 1.1f, 1.3f), 0).model.transform; foreach (float y in new[] { .28f, .72f }) Part(cr, Geo.Box(new Vector3(.7f, .04f, 1), .015f), new Vector3(0, y, 0), pm); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Cyl(cr, new Vector3(a * .32f, .1f, b * .47f), new Vector3(a * .32f, .95f, b * .47f), .018f, py); Part(cr, Geo.Cyl(.07f, .04f, .01f), new Vector3(a * .32f, .07f, b * .47f), pk).localRotation = Quaternion.Euler(0, 0, 90); } Cyl(cr, new Vector3(-.32f, .95f, -.47f), new Vector3(.32f, .95f, -.47f), .018f, py);
        var ts = V(U.Andaime, new Vector3(1.5f, 0, -13.2f), new Vector3(1.2f, 1.4f, 1.9f), 0); var tm = ts.model.transform; Part(tm, Geo.Box(new Vector3(1, .16f, 1.7f), .03f), new Vector3(0, .17f, 0), py); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Part(tm, Geo.Cyl(.12f, .1f, .02f), new Vector3(a * .46f, .12f, b * .6f), pk).localRotation = Quaternion.Euler(0, 0, 90); ts.lift = new GameObject("Cesto").transform; ts.lift.SetParent(tm, false); Part(ts.lift, Geo.Box(new Vector3(1, .06f, 1.7f), .015f), new Vector3(0, .32f, 0), pm); foreach (float y in new[] { .75f, 1.25f }) { foreach (int a in new[] { -1, 1 }) { Cyl(ts.lift, new Vector3(a * .48f, y, -.83f), new Vector3(a * .48f, y, .83f), .018f, py); Cyl(ts.lift, new Vector3(-.48f, y, a * .83f), new Vector3(.48f, y, a * .83f), .018f, py); } } foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Cyl(ts.lift, new Vector3(a * .48f, .3f, b * .83f), new Vector3(a * .48f, 1.25f, b * .83f), .018f, py); for (int k = 0; k < 4; k++) Part(tm, Geo.Box(new Vector3(.05f, .05f, 1), .01f), Vector3.zero, py).name = "Braco" + k; Scissor(ts);
        var sh = Trigger<Shredder>(R, new Vector3(13.6f, .6f, -13.6f), new Vector3(1, 1.3f, 1)); sh.model = new GameObject("Modelo"); sh.model.transform.SetParent(sh.transform, false); Part(sh.model.transform, Geo.Box(new Vector3(.9f, .9f, .8f), .04f), new Vector3(0, -.15f, 0), Plain(new Color(.1f, .3f, .16f), .5f)); Part(sh.model.transform, Geo.Lathe(4, .3f, 0, .6f, .4f, .56f, .4f, .27f, 0), new Vector3(0, .3f, 0), py).localRotation = Quaternion.Euler(0, 45, 0); World.Text("FERRO-VELHO", sh.model.transform, new Vector3(0, 0, -.41f), Quaternion.identity, .1f, Color.white);
        R = R0;
        // teleférico: funis no pátio e na rua, trilhos que entram em todas as salas
        g.lift = new GameObject("Elevador"); g.lift.transform.SetParent(R, false); var L = g.lift.transform;
        Rails(L, 0); if (Halls > 1) { var L2 = new GameObject("Trilhos do bairro novo").transform; L2.SetParent(L, false); L2.localPosition = Off(1); Rails(L2, 1); }
        // robôs: braço de encaixe no trilho e disco de limpeza
        g.arm = new GameObject("Braco").AddComponent<Arm>(); g.arm.transform.SetParent(R, false); g.arm.Build(pm, py, pk); g.sweep = new GameObject("Faxineiro").AddComponent<Sweeper>(); g.sweep.transform.SetParent(R, false); g.sweep.Build(pm, py, pk);
        // cortina de açougue nas duas bocas de cada corredor
        for (int s = 0; s < Rooms; s++) { var d = new GameObject("Corredor"); d.transform.SetParent(R, false); d.transform.localPosition = RoomAt(s); g.aisles.Add(d); foreach (float z in new[] { 5.45f, 11f }) { Part(d.transform, Geo.Box(new Vector3(3.2f, .05f, .07f), .01f), new Vector3(0, 3.12f, z), pm); for (int k = 0; k < 9; k++) Part(d.transform, Geo.Box(new Vector3(.27f, .95f, .012f), .004f), new Vector3(-1.32f + k * .33f, 2.6f, z + (k % 2) * .03f), Plain(new Color(.35f, .55f, .62f), .9f)); } }
        fix = true;
    }
    /// Trilhos e funis do teleférico de um galpão. O da rua atravessa o portão.
    static void Rails(Transform L, int hall) {
        Material pk = Plain(Dark, .5f), py = Plain(Yel, .55f), pm = Plain(new Color(.6f, .62f, .65f), .7f, null, .8f);
        foreach (var p in new[] { new Vector3(-4.8f, 0, -11.6f), new Vector3(4.8f, 0, -11.6f), new Vector3(20.2f, 0, -11.6f), new Vector3(-20.2f, 0, -11.6f), new Vector3(0, 0, Street), new Vector3(-21.8f, 0, Street), new Vector3(21.8f, 0, Street) }) { Part(L, Geo.Lathe(4, .42f, 0, .42f, .55f, .75f, 1f, .7f, 1f, .38f, .58f), p, py).localRotation = Quaternion.Euler(0, 45, 0); foreach (int a in new[] { -1, 1 }) Cyl(L, p + new Vector3(a * .28f, .4f, .3f), new Vector3(p.x + a * .28f, RailY, p.z + .3f), .035f, pm); var ho = Trigger<Hopper>(L, p + Vector3.up * .7f, new Vector3(1.4f, 1.4f, 1.4f)); ho.mouth = Off(hall) + p + Vector3.up * 1.05f; Text("TELEFÉRICO", L, p + new Vector3(0, .8f, -.56f), Quaternion.identity, .14f, Color.white); }
        foreach (float z in new[] { -11.6f, Street }) { Cyl(L, new Vector3(hall > 0 && z == Street ? 28 - OX : -28, RailY, z), new Vector3(28, RailY, z), .05f, pm); for (int k = 0; k < 9; k++) Cyl(L, new Vector3(-28 + k * 7, RailY, z), new Vector3(-28 + k * 7, HY, z), .015f, pm); }
        for (int s = 0; s < 4; s++) { float x = RoomAt(s).x; Cyl(L, new Vector3(x, RailY, -11.6f), new Vector3(x, RailY, 22), .045f, pm); for (int k = 0; k < 6; k++) Cyl(L, new Vector3(x + .3f, RailY, -9 + k * 6), new Vector3(x + .3f, HY, -9 + k * 6), .012f, pm); }
    }
    public static void Scissor(Vehicle v) { float h = v.height + .1f; for (int k = 0; k < 4; k++) { var t = v.model.transform.Find("Braco" + k); if (!t) return; float a = Mathf.Atan2(h, 1.3f) * Mathf.Rad2Deg * (k % 2 == 0 ? 1 : -1); t.localPosition = new Vector3(k < 2 ? -.35f : .35f, .25f + h / 2, 0); t.localRotation = Quaternion.Euler(a, 0, 0); t.localScale = new Vector3(1, 1, Mathf.Sqrt(h * h + 1.69f)); } }

    static void Bus(Transform R, Vector3 at) {
        var B = new GameObject("Onibus").transform; B.SetParent(R, false); B.localPosition = at; Material cream = Mat(new Color(.72f, .66f, .5f), .72f), teal = Mat(new Color(.03f, .3f, .32f), .75f), glass = Mat(new Color(.012f, .018f, .025f), .95f), rub = Mat(new Color(.02f, .02f, .022f), .2f), chrome = Mat(new Color(.75f, .77f, .8f), .85f, null, .95f);
        Box(B, new Vector3(0, 1.0f, 0), new Vector3(9.6f, 1.1f, 2.5f), teal, true, .12f); Box(B, new Vector3(0, 2.15f, 0), new Vector3(9.5f, 1.4f, 2.44f), cream, true, .16f); Box(B, new Vector3(0, 2.95f, 0), new Vector3(9.1f, .3f, 2.2f), cream, false, .13f); Box(B, new Vector3(0, 1.53f, 0), new Vector3(9.64f, .07f, 2.54f), chrome, false, .02f); solids.Add(new Bounds(at + Vector3.forward * YardZ + Vector3.up * 1.5f, new Vector3(9.6f, 3, 2.5f)));
        foreach (int s in new[] { -1, 1 }) { for (int k = 0; k < 7; k++) { if (s == 1 && k == 6) { Box(B, new Vector3(3.95f, 1.6f, 1.22f), new Vector3(1.0f, 2f, .08f), chrome, false, .02f); Box(B, new Vector3(3.95f, 1.65f, 1.25f), new Vector3(.85f, 1.8f, .06f), glass, false, .02f); continue; } Box(B, new Vector3(-3.9f + k * 1.29f, 2.15f, s * 1.215f), new Vector3(1.14f, .82f, .06f), chrome, false, .025f); Box(B, new Vector3(-3.9f + k * 1.29f, 2.15f, s * 1.235f), new Vector3(1.05f, .73f, .05f), glass, false, .02f); }
            foreach (float x in new[] { -2.9f, 2.6f }) { var w = Part(B, Geo.Lathe(28, 0, -.16f, .24f, -.16f, .28f, -.1f, .46f, -.16f, .52f, -.1f, .52f, .1f, .46f, .16f, .28f, .1f, .24f, .16f, 0, .16f), new Vector3(x, .5f, s * 1.14f), rub); w.localRotation = Quaternion.Euler(90, 0, 0); var hc = Part(B, Geo.Lathe(20, 0, -.05f, .2f, -.03f, .24f, 0, .2f, .03f, 0, .05f), new Vector3(x, .5f, s * 1.27f), chrome); hc.localRotation = Quaternion.Euler(90, 0, 0); }
            Part(B, Geo.Cyl(.16f, .06f, .02f), new Vector3(4.82f, 1.05f, s * .85f), Mat(new Color(.9f, .9f, .85f), .9f, new Color(1.6f, 1.3f, .8f))).localRotation = Quaternion.Euler(0, 0, 90); }
        Box(B, new Vector3(4.74f, 2.1f, 0), new Vector3(.08f, .95f, 2.05f), glass, false, .02f); Box(B, new Vector3(4.72f, 2.75f, 0), new Vector3(.1f, .24f, 1.4f), Mat(Dark, .5f, new Color(.25f, .1f, .01f)), false, .02f); Text("RECOLHE", B, new Vector3(4.78f, 2.75f, 0), Quaternion.Euler(0, -90, 0), .17f, new Color(1, .7f, .2f)); Box(B, new Vector3(4.83f, .55f, 0), new Vector3(.12f, .2f, 2.5f), chrome, false, .04f);
        Text("VIAÇÃO FIO SOLTO", B, new Vector3(-.4f, 1.08f, 1.262f), Quaternion.Euler(0, 180, 0), .34f, new Color(.95f, .85f, .55f)); Text("BAIRRO  ·  CENTRO", B, new Vector3(-.2f, 1.08f, -1.262f), Quaternion.identity, .3f, new Color(.95f, .85f, .55f));
    }

    public static void MakeTools(Transform hand, GameObject[] t, out GameObject jet) {
        fix = false; Material m = Plain(new Color(.6f, .62f, .66f), .75f, null, .9f), d = Plain(Dark, .4f), y = Plain(Yel, .5f), r = Plain(new Color(.7f, .07f, .04f), .55f); GameObject N(int i, Vector3 e) { var g = new GameObject("Ferramenta"); g.transform.SetParent(hand, false); g.transform.localRotation = Quaternion.Euler(e); return t[i] = g; }
        var a = N(1, new Vector3(-30, -20, 15)).transform; Part(a, Geo.Box(new Vector3(.03f, .3f, .015f), .006f), Vector3.zero, m); foreach (int s in new[] { -1, 1 }) Part(a, Geo.Box(new Vector3(.022f, .06f, .018f), .006f), new Vector3(s * .024f, .185f, 0), m); Part(a, Geo.Box(new Vector3(.07f, .03f, .018f), .006f), new Vector3(0, .15f, 0), m); Part(a, Geo.Cyl(.018f, .14f), new Vector3(0, -.09f, 0), r);
        a = N(2, new Vector3(0, -4, 0)).transform; Cyl(a, new Vector3(0, .02f, 0), new Vector3(0, .02f, .5f), .016f, m); Part(a, Geo.Box(new Vector3(.06f, .09f, .24f), .02f), new Vector3(0, .01f, -.06f), y); Part(a, Geo.Box(new Vector3(.045f, .15f, .06f), .015f), new Vector3(0, -.09f, -.12f), d).localRotation = Quaternion.Euler(20, 0, 0); Part(a, Geo.Cyl(.026f, .06f), new Vector3(0, .02f, .5f), d).localRotation = Quaternion.Euler(90, 0, 0);
        jet = new GameObject("Jato"); jet.transform.SetParent(a, false); jet.transform.localPosition = new Vector3(0, .02f, .52f); for (int k = 0; k < 3; k++) { var j = Part(jet.transform, Geo.Lathe(8, .012f, 0, .10f + k * .04f, 1), Vector3.zero, Glow(new Color(.06f, .09f, .11f)), false); j.localRotation = Quaternion.Euler(90, 0, 0); j.localScale = new Vector3(1, 1, .35f); } jet.SetActive(false);
        a = N(3, new Vector3(20, -8, 0)).transform; Cyl(a, new Vector3(0, -.1f, -.3f), new Vector3(0, .05f, .75f), .014f, Plain(Wood, .3f)); Part(a, Geo.Box(new Vector3(.34f, .02f, .03f), .006f), new Vector3(0, .05f, .75f), r); for (int k = 0; k < 7; k++) Part(a, Geo.Box(new Vector3(.01f, .09f, .01f), .003f), new Vector3(-.15f + k * .05f, .01f, .77f), m);
        a = N(4, new Vector3(0, -6, 0)).transform; Part(a, Geo.Box(new Vector3(.17f, .05f, .06f), .02f), Vector3.zero, r); foreach (int s in new[] { -1, 1 }) { Part(a, Geo.Box(new Vector3(.05f, .05f, .18f), .015f), new Vector3(s * .06f, 0, .09f), r); Part(a, Geo.Box(new Vector3(.052f, .052f, .06f), .01f), new Vector3(s * .06f, 0, .2f), m); } Part(a, Geo.Cyl(.02f, .2f), new Vector3(0, -.09f, -.03f), d);
        a = N(5, new Vector3(0, -10, 0)).transform; Part(a, Geo.Lathe(20, 0, -.13f, .036f, -.13f, .04f, -.12f, .04f, .06f, .025f, .09f, .015f, .1f, .015f, .13f, 0, .13f), Vector3.zero, Plain(new Color(.05f, .25f, .7f), .6f)); Part(a, Geo.Cyl(.041f, .05f, .002f), new Vector3(0, -.02f, 0), y); Text("GRAFITE", a, new Vector3(0, -.02f, -.043f), Quaternion.identity, .014f, Color.black);
        a = N(6, new Vector3(0, -8, 0)).transform; Part(a, Geo.Box(new Vector3(.045f, .06f, .24f), .015f), Vector3.zero, y); Part(a, Geo.Box(new Vector3(.04f, .15f, .05f), .012f), new Vector3(0, -.09f, -.07f), d); Part(a, Geo.Box(new Vector3(.012f, .004f, .2f), .001f), new Vector3(0, .01f, .2f), Plain(new Color(.9f, .9f, .9f), .4f));
    }
}
