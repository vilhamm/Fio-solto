using System.Collections.Generic;
using UnityEngine;

/// Ajustes do estilo PlayStation 1. São fixos: ninguém muda dentro do jogo.
[System.Serializable]
public class PsxAjustes {
    [Range(0, 2)] public float tremor = 1;        // vértices presos na grade de pixels
    [Range(0, 1)] public float distorcao = 1;     // textura que entorta
    [Range(0, 1)] public float luzVertice = 1;    // 1 luz calculada nos vértices, 0 em cada pixel
    [Range(120, 480)] public int linhas = 240;    // 240 linhas: 320x240 em 4:3, 427x240 em tela larga
    [Range(1, 4)] public int gente = 3;           // quantas vezes mais linhas têm as pessoas, para o rosto ser lido
    [Range(3, 8)] public int bits = 5;            // bits por canal: 5 são os 15 bits do PS1
    [Range(0, 1)] public float pontilhado = 1;    // dithering
    [Range(0, 20)] public float neblinaPerto = 1; [Range(4, 60)] public float neblinaLonge = 9; [Range(0, 1)] public float neblina = 1;
    [Range(.2f, 3)] public float brilho = .74f; [Range(0, 1)] public float luzMinima = .13f;
    [Range(0, 1)] public float vhs = 0;           // fita VHS, desligada por padrão
    [Range(8, 30)] public int quadros = 12;       // quadros por segundo dos bonecos
}

/// Liga e desliga o estilo, troca os materiais e junta as luzes que os vértices usam.
public static class Psx {
    public const int Texto = 10, Gente = 11, Neon = 12, Max = 24; public static bool On = true; public static PsxAjustes A = new PsxAjustes();
    static readonly List<(Material m, Shader normal, Shader psx)> mats = new List<(Material, Shader, Shader)>(); static readonly Texture2D[] tex = new Texture2D[8]; static readonly float[] esc = { 1, .5f, .625f, 1 / .6f, 1, 1 / .64f, 2, 1 };
    public static readonly Color Fog = new Color(.010f, .012f, .016f);

    /// O visual é travado: sempre PS1, com a mesma névoa e o mesmo brilho para todo mundo. O que estava salvo de versões antigas é ignorado.
    public static void Load() { A = new PsxAjustes(); On = true; Extra = Aperto = 0; }
    /// Extra: metros que a lamparina empurra a névoa. Aperto: 0 a 1, a névoa fechando em cima de quem levou o susto.
    public static float Extra, Aperto;
    public static float Perto => Mathf.Lerp(A.neblinaPerto + Extra * .45f, .3f, Aperto); public static float Longe => Mathf.Max(Perto + .5f, Mathf.Lerp(A.neblinaLonge + Extra, 3.4f, Aperto));
    public static void Clear() { mats.Clear(); lamps.Clear(); lampT = -1; }

    /// Todo material do cenário passa por aqui: guarda a versão normal e a de PS1.
    public static Material Dress(Material m, string normal) {
        string p = normal == "FioFan" ? "FioPsxFan" : normal == "FioDust" ? "FioPsxDust" : "FioPsx"; var e = (m, Resources.Load<Shader>(normal), Resources.Load<Shader>(p)); mats.Add(e); Wear(e, normal == "FioPlain"); return m;
    }
    static void Wear((Material m, Shader normal, Shader psx) e, bool plain) {
        if (!e.m) return; e.m.shader = On ? e.psx : e.normal; if (!On || e.psx.name != "Fio/Psx") return;
        int k = plain || e.normal.name == "Fio/Plain" ? 7 : Mathf.Clamp(Mathf.RoundToInt(e.m.GetFloat("_Kind")), 0, 7); e.m.SetTexture("_PsxTex", Tex(k)); e.m.SetFloat("_Esc", esc[k]); e.m.SetFloat("_Forca", k == 7 ? 0 : 1);
    }
    public static void Set(bool on) { On = on; mats.RemoveAll(e => !e.m); foreach (var e in mats) Wear(e, false); foreach (var k in skins.Values) if (k) k.shader = Cloth; foreach (var c in Object.FindObjectsByType<PsxCam>(FindObjectsSortMode.None)) c.Apply(); if (!on && Game.I) Game.I.Mirrors(); }

    /// Texturas do cenário: 64x64, cinza (a cor vem do material), vizinho mais próximo e sem mipmaps.
    static Texture2D Tex(int k) {
        if (tex[k]) return tex[k]; const int S = 64; var t = Point(new Texture2D(S, S, TextureFormat.RGBA32, false)); var px = new Color[S * S]; var rnd = new System.Random(40 + k);
        float V(int x, int y, int per, int seed) { unchecked { uint h = (uint)((x % per + per) % per * 374761393 + (y % per + per) % per * 668265263 + seed * 144665); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        float N(float u, float w, int per, int seed) { u *= per; w *= per; int a = Mathf.FloorToInt(u), b = Mathf.FloorToInt(w); float x = u - a, y = w - b; x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y); return Mathf.Lerp(Mathf.Lerp(V(a, b, per, seed), V(a + 1, b, per, seed), x), Mathf.Lerp(V(a, b + 1, per, seed), V(a + 1, b + 1, per, seed), x), y); }
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) {
            float u = x / 64f, w = y / 64f, big = N(u, w, 4, k) * .6f + N(u, w, 9, k + 9) * .4f, fine = V(x, y, 64, k + 3), g = .48f + .22f * big + .12f * fine;
            if (k == 1) { g = .34f + .36f * big + .14f * fine; if (x == 0 || y == 0) g *= .45f; float cr = Mathf.Abs(N(u, w, 6, 77) - .5f); if (cr < .02f) g *= .55f; if (N(u, w, 7, 31) > .72f) g *= .7f; }
            else if (k == 2) { int row = y / 8, bx = (x + row % 2 * 8) % 16; float one = V((x + row % 2 * 8) / 16, row, 8, 5); g = .42f + .16f * one + .14f * fine + .12f * big; if (y % 8 == 0 || bx == 0) g = .22f + .08f * fine; else if (y % 8 == 7 || bx == 1) g *= 1.18f; if (N(u, w, 5, 60) > .7f) g *= .72f; }
            else if (k == 3) { g = .5f + .1f * big + .06f * fine; if (x < 1 || y < 1) g = .16f; else if (x == 1 || y == 63) g *= 1.25f; else if (x > 6 && x < 58 && y > 6 && y < 58 && x % 6 < 2 && y % 6 < 2) g = .24f; }
            else if (k == 4) g = .45f + .22f * V(y, 3, 64, 8) + .08f * fine;
            else if (k == 5) g = (.4f + .2f * Mathf.Sin(u * Mathf.PI * 4) + .06f * fine) * (.8f + .35f * big);
            else if (k == 6) g = (x + y) % 32 < 16 ? .5f + .14f * big - .1f * fine : .035f;
            else if (k == 7) g = .625f;
            px[y * S + x] = new Color(g, g, g, 1);
        }
        t.SetPixels(px); t.Apply(false); return tex[k] = t;
    }
    public static Texture2D Point(Texture2D t) { t.filterMode = FilterMode.Point; t.anisoLevel = 0; t.wrapMode = TextureWrapMode.Repeat; return t; }
    /// Textura do personagem, de Resources.
    public static Texture2D Pic(string n) { var b = Resources.Load<TextAsset>(n); var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(b.bytes); return Point(t); }
    /// Quantas pessoas existem agora: sem ninguém, a segunda imagem nem é feita.
    public static int People; /// O próprio boneco (terceira pessoa) não entra na conta de People: quem joga sozinho também precisa ser desenhado.
    public static bool Seen { get { var g = Game.I; return People > 0 || Escuro || g && g.player && g.player.me && g.player.me.gameObject.activeInHierarchy; } }
    /// As malhas de uma pessoa vão para a imagem de mais linhas. Textos, ferramentas e cargas ficam como estão.
    public static void Mark(Transform t) { if (t.name == "Olhar") return; if (t.gameObject.layer == 0 && t.TryGetComponent<MeshRenderer>(out _)) t.gameObject.layer = Gente; foreach (Transform c in t) Mark(c); }
    static readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();
    static Shader Cloth => Resources.Load<Shader>(On ? "FioPsx" : "FioPsxNormal");
    /// No corredor do susto o boneco some mesmo no escuro; no galpão ele ganha um pouco de luz própria.
    public static bool Escuro;
    public static Material Skin(string pic, bool twoSides = false) { string k = pic + twoSides; if (skins.TryGetValue(k, out var m) && m) { m.shader = Cloth; return m; } m = new Material(Cloth); m.SetTexture("_PsxTex", Pic(pic)); m.SetFloat("_Malha", 1); m.SetFloat("_Lado", twoSides ? 0 : 2); if (pic.StartsWith("psx_")) m.SetColor("_Color", Color.white * 1.18f); /* a foto do Victor é mais escura que as outras */ return skins[k] = m; }

    // ---------- luzes ----------
    static readonly List<Light> lamps = new List<Light>(); static float lampT = -1; static readonly Vector4[] lp = new Vector4[Max], lc = new Vector4[Max], ld = new Vector4[Max]; static readonly List<(float s, Light l)> best = new List<(float, Light)>();
    public static void Lights(Vector3 eye, float far, bool all) {
        if (all || Time.unscaledTime > lampT || lampT < 0) { lampT = Time.unscaledTime + .4f; lamps.Clear(); lamps.AddRange(Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)); }
        best.Clear(); foreach (var l in lamps) { if (!l || !l.isActiveAndEnabled || l.type == LightType.Directional || l.intensity < .01f) continue; float d = Vector3.Distance(l.transform.position, eye); if (d > l.range + far) continue; best.Add((Mathf.Max(0, d - l.range * .4f) / (.4f + l.intensity), l)); }
        best.Sort((a, b) => a.s.CompareTo(b.s)); int n = Mathf.Min(Max, best.Count);
        for (int i = 0; i < n; i++) {
            var l = best[i].l; var p = l.transform.position; var c = l.color.linear * l.intensity; bool spot = l.type == LightType.Spot; float co = spot ? Mathf.Cos(l.spotAngle * .5f * Mathf.Deg2Rad) : -2, ci = spot ? Mathf.Lerp(co, 1, .45f) : -1; var f = spot ? l.transform.forward : Vector3.zero;
            lp[i] = new Vector4(p.x, p.y, p.z, 1 / (l.range * l.range)); lc[i] = new Vector4(c.r, c.g, c.b, co); ld[i] = new Vector4(f.x, f.y, f.z, 1 / (ci - co));
        }
        Shader.SetGlobalVectorArray("_PLPos", lp); Shader.SetGlobalVectorArray("_PLCol", lc); Shader.SetGlobalVectorArray("_PLDir", ld); Shader.SetGlobalFloat("_PLN", n);
    }
    /// Valores que todos os shaders leem.
    public static void Push(float w, float h, bool fog) {
        Shader.SetGlobalVector("_PsxA", new Vector4(A.tremor, A.distorcao, A.luzVertice, A.brilho)); Shader.SetGlobalVector("_PsxRes", new Vector4(w, h, 1 / w, 1 / h)); Shader.SetGlobalVector("_PsxFog", new Vector4(Perto, Longe, A.neblina, fog ? 1 : 0));
        Shader.SetGlobalColor("_PsxFogCor", Fog); Shader.SetGlobalFloat("_PsxPiso", Escuro ? 0 : .42f); float k = A.luzMinima; Shader.SetGlobalVector("_PsxAmb", new Vector4(.30f, .32f, .38f, 0) * k); Shader.SetGlobalVector("_PsxCor", new Vector4((1 << A.bits) - 1, A.pontilhado, A.vhs, A.brilho * 1.25f));
    }
    /// Câmeras de fora do jogo (retratos, testes): luzes próximas e grade fina.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Hook() { Camera.onPreRender -= Other; Camera.onPreRender += Other; }
    static void Other(Camera c) { if (c.TryGetComponent<PsxCam>(out _) || c.name == "Letras" || c.name == "Gente") return; Lights(c.transform.position, 6, true); Push(Mathf.Max(1, c.pixelWidth), Mathf.Max(1, c.pixelHeight), false); Shader.SetGlobalVector("_PsxAmb", new Vector4(.3f, .3f, .32f, 0)); }
}

/// Câmera de PS1: desenha em 240 linhas, amplia sem suavizar e põe os textos do cenário por cima, nítidos.
public class PsxCam : MonoBehaviour {
    Camera c, letters, folk; RenderTexture low, high; Material post; RenderingPath path; float far; Color back; bool kept, busy;
    void OnEnable() { c = GetComponent<Camera>(); post = new Material(Resources.Load<Shader>("FioPsxPost")); }
    void OnDestroy() { if (low) low.Release(); if (high) high.Release(); Shader.SetGlobalFloat("_PsxGenteOn", 0); if (post) Destroy(post); }
    public void Apply() {
        if (!c) return; if (!kept) { kept = true; path = c.renderingPath; far = c.farClipPlane; back = c.backgroundColor; } var fx = GetComponent<Fx>(); if (fx) fx.enabled = !Psx.On;
        if (!letters) { letters = new GameObject("Letras").AddComponent<Camera>(); letters.transform.SetParent(transform, false); letters.cullingMask = 1 << Psx.Texto | 1 << Psx.Neon; letters.clearFlags = CameraClearFlags.Depth; letters.renderingPath = RenderingPath.Forward; letters.allowHDR = letters.allowMSAA = false; letters.depth = c.depth + 1; letters.nearClipPlane = c.nearClipPlane;
            folk = new GameObject("Gente").AddComponent<Camera>(); folk.transform.SetParent(transform, false); folk.cullingMask = 1 << Psx.Gente; folk.clearFlags = CameraClearFlags.SolidColor; folk.backgroundColor = Color.clear; folk.renderingPath = RenderingPath.VertexLit; folk.allowMSAA = false; folk.allowHDR = true; folk.nearClipPlane = c.nearClipPlane; folk.enabled = false; }
        letters.enabled = false; if (Psx.On) { c.renderingPath = RenderingPath.VertexLit; c.depthTextureMode = DepthTextureMode.None; Far(); c.cullingMask = ~(1 << Psx.Texto | 1 << Psx.Neon | 1 << Psx.Gente); c.backgroundColor = new Color(Psx.Fog.r, Psx.Fog.g, Psx.Fog.b, 0); }
        else { c.renderingPath = path; c.farClipPlane = far; c.cullingMask = ~0; c.backgroundColor = back; c.depthTextureMode = DepthTextureMode.Depth; Shader.SetGlobalVector("_PsxFog", Vector4.zero); }
    }
    /// O fim da vista acompanha a névoa, que muda com a lamparina.
    void Far() { c.farClipPlane = folk.farClipPlane = Psx.A.neblina > .97f ? Mathf.Min(far, Psx.Longe + 1) : far; letters.farClipPlane = Mathf.Max(c.farClipPlane, Neon.Alcance + 4); perto[Psx.Texto] = c.farClipPlane; letters.layerCullDistances = perto; } // só o neon passa da névoa
    readonly float[] perto = new float[32];
    void OnPreCull() { if (Psx.On && kept && folk) Far(); }
    void OnPreRender() {
        Psx.Lights(c.transform.position, Psx.On ? c.farClipPlane : 20, false); int h = Psx.A.linhas, w = Mathf.Max(1, Mathf.RoundToInt(h * Screen.width / (float)Mathf.Max(1, Screen.height))); Psx.Push(w, h, Psx.On); if (!Psx.On) return;
        if (!low || low.width != w || low.height != h) { if (low) low.Release(); low = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point, antiAliasing = 1, useMipMap = false }; low.Create(); }
        letters.fieldOfView = c.fieldOfView; c.targetTexture = low; busy = true;
    }
    void OnPostRender() { if (!busy) return; busy = false; c.targetTexture = null; Shader.SetGlobalTexture("_PsxTela", low); Shader.SetGlobalFloat("_PsxSo", 0); Graphics.Blit(low, (RenderTexture)null, post); Folk(); letters.Render(); }
    /// As pessoas por cima do cenário, com mais linhas, menos tremor e menos pontilhado: o estilo é o mesmo, mas dá para ver o rosto.
    void Folk() {
        bool any = Psx.Seen; Shader.SetGlobalFloat("_PsxGenteOn", any ? 1 : 0); if (!any) return; int k = Mathf.Clamp(Psx.A.gente, 1, 4), w = low.width * k, h = low.height * k;
        if (!high || high.width != w || high.height != h) { if (high) high.Release(); high = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point, antiAliasing = 1, useMipMap = false }; high.Create(); }
        var a = Psx.A; Shader.SetGlobalVector("_PsxRes", new Vector4(w, h, 1f / w, 1f / h)); Shader.SetGlobalVector("_PsxA", new Vector4(a.tremor, a.distorcao / k, a.luzVertice, a.brilho)); if (k > 1) Shader.SetGlobalVector("_PsxCor", new Vector4((1 << Mathf.Min(8, a.bits + 1)) - 1, a.pontilhado * .5f, a.vhs, a.brilho * 1.25f));
        folk.fieldOfView = c.fieldOfView; folk.targetTexture = high; Shader.EnableKeyword("PSX_GENTE"); folk.Render(); Shader.DisableKeyword("PSX_GENTE"); folk.targetTexture = null; Shader.SetGlobalTexture("_PsxGenteTela", high);
        Shader.SetGlobalFloat("_PsxSo", 1); Graphics.Blit(high, (RenderTexture)null, post); Shader.SetGlobalFloat("_PsxSo", 0);
    }
}
