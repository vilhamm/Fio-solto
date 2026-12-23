using System.Collections.Generic;
using UnityEngine;

/// Formas básicas com cantos chanfrados, tubos e texturas, tudo gerado por código.
public static class Geo {
    static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
    static Vector4 Tan(Vector3 n) { n = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)); return n.x > n.y && n.x > n.z ? new Vector4(0, 0, 1, 1) : new Vector4(1, 0, 0, 1); }

    /// Caixa com quinas redondas de verdade, para as peças grandes não parecerem blocos.
    static Mesh Soft(string k, Vector3 h, float b) {
        int g = b >= .06f ? 4 : 2, w = 2 * g + 2; var v = new List<Vector3>(); var n = new List<Vector3>(); var tg = new List<Vector4>(); var t = new List<int>();
        for (int a = 0; a < 3; a++) for (int s = -1; s < 2; s += 2) {
            int x = (a + 1) % 3, y = (a + 2) % 3, o = v.Count; var face = Vector3.zero; face[a] = s; float T(int i) => i <= g ? -Mathf.Tan((g - i) * .785398f / g) : Mathf.Tan((i - g - 1) * .785398f / g);
            for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) { var c = Vector3.zero; c[a] = s * (h[a] - b); c[x] = (i <= g ? -1 : 1) * (h[x] - b); c[y] = (j <= g ? -1 : 1) * (h[y] - b); var d = Vector3.zero; d[a] = s; d[x] = T(i); d[y] = T(j); d.Normalize(); v.Add(c + d * b); n.Add(d); tg.Add(Tan(face)); }
            for (int j = 0; j < w - 1; j++) for (int i = 0; i < w - 1; i++) { int p = o + j * w + i; if (s > 0) t.AddRange(new[] { p, p + 1, p + w + 1, p, p + w + 1, p + w }); else t.AddRange(new[] { p, p + w + 1, p + 1, p, p + w, p + w + 1 }); }
        }
        var m = new Mesh { name = k }; m.SetVertices(v); m.SetNormals(n); m.SetTangents(tg); m.SetTriangles(t, 0); m.RecalculateBounds(); return cache[k] = m;
    }
    /// Aro em volta da porta: um tubo fino num retângulo de cantos redondos.
    public static Mesh Ring(float w, float h, float c, float r) {
        string k = "r" + w + h + c + r; if (cache.TryGetValue(k, out var m) && m) return m; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); const int P = 20, Q = 6;
        for (int i = 0; i < P; i++) { int q = i / 5; float a = (q + i % 5 / 4f) * 1.570796f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var o = new Vector3((q == 0 || q == 3 ? 1 : -1) * (w / 2 - c), (q < 2 ? 1 : -1) * (h / 2 - c), 0) + d * c; for (int j = 0; j < Q; j++) { float b = j * 6.28318f / Q; var e = d * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b); v.Add(o + e * r); n.Add(e); } }
        for (int i = 0; i < P; i++) for (int j = 0; j < Q; j++) { int a = i * Q + j, b = i * Q + (j + 1) % Q, c2 = (i + 1) % P * Q + j, e = (i + 1) % P * Q + (j + 1) % Q; t.AddRange(new[] { a, c2, b, b, c2, e }); }
        m = new Mesh { name = k }; m.SetVertices(v); m.SetNormals(n); var tg = new List<Vector4>(); foreach (var x in n) tg.Add(Tan(x)); m.SetTangents(tg); m.SetTriangles(t, 0); m.RecalculateBounds(); return cache[k] = m;
    }
    /// Disco da ventoinha, virado para a frente do rack.
    public static Mesh Fan(float d) { string k = "f" + d; if (cache.TryGetValue(k, out var m) && m) return m; float h = d / 2; m = new Mesh { name = k, vertices = new[] { new Vector3(-h, -h, 0), new Vector3(-h, h, 0), new Vector3(h, h, 0), new Vector3(h, -h, 0) }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateBounds(); return cache[k] = m; }
    static Mesh pins; public static Mesh Pins { get { if (pins) return pins; var l = new (Mesh, Vector3, Quaternion)[8]; for (int i = 0; i < 8; i++) l[i] = (Box(new Vector3(.005f, .026f, .004f), .001f), new Vector3(-.0315f + i * .009f, 0, 0), Quaternion.identity); return pins = Join(l); } }

    public static Mesh Box(Vector3 size, float bevel) {
        string k = "b" + size.ToString("F3") + bevel; if (cache.TryGetValue(k, out var m) && m) return m;
        Vector3 h = size / 2; bevel = Mathf.Min(bevel, .45f * Mathf.Min(size.x, Mathf.Min(size.y, size.z)));
        if (bevel >= .0195f) return Soft(k, h, bevel);
        var v = new Vector3[24]; var n = new Vector3[24]; var tg = new Vector4[24]; var t = new List<int>();
        for (int c = 0; c < 8; c++) { var s = new Vector3((c & 1) * 2 - 1, (c >> 1 & 1) * 2 - 1, (c >> 2 & 1) * 2 - 1);
            for (int a = 0; a < 3; a++) { var p = Vector3.Scale(s, h - Vector3.one * bevel); p[a] = s[a] * h[a]; var nn = Vector3.zero; nn[a] = s[a]; v[c * 3 + a] = p; n[c * 3 + a] = nn; tg[c * 3 + a] = Tan(nn); } }
        void Tri(int a, int b, int c) { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), v[a] + v[b] + v[c]) < 0) { int x = b; b = c; c = x; } t.Add(a); t.Add(b); t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
        for (int a = 0; a < 3; a++) { int b = (a + 1) % 3, c = (a + 2) % 3, B = 1 << b, C = 1 << c, A = 1 << a;
            for (int s = 0; s < 2; s++) { int o = s * A; Quad(o * 3 + a, (o + B) * 3 + a, (o + B + C) * 3 + a, (o + C) * 3 + a); }
            for (int e = 0; e < 4; e++) { int o = (e & 1) * B + (e >> 1) * C; Quad(o * 3 + b, (o + A) * 3 + b, (o + A) * 3 + c, o * 3 + c); } }
        for (int c = 0; c < 8; c++) Tri(c * 3, c * 3 + 1, c * 3 + 2);
        m = new Mesh { name = k, vertices = v, normals = n, tangents = tg }; m.SetTriangles(t, 0); m.RecalculateBounds(); return cache[k] = m;
    }

    /// Peça torneada: o perfil (raio, altura) gira em torno do eixo Y.
    public static Mesh Lathe(int seg, params float[] prof) {
        string k = "l" + seg + ":" + string.Join(",", prof); if (cache.TryGetValue(k, out var m) && m) return m;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var tg = new List<Vector4>(); var t = new List<int>();
        for (int i = 0; i + 3 < prof.Length; i += 2) {
            float r0 = prof[i], y0 = prof[i + 1], r1 = prof[i + 2], y1 = prof[i + 3]; var d = new Vector2(y1 - y0, r0 - r1).normalized; int b = v.Count;
            for (int s = 0; s <= seg; s++) { float a = s * 6.28318f / seg, c = Mathf.Cos(a), q = Mathf.Sin(a); var nn = new Vector3(c * d.x, d.y, q * d.x); v.Add(new Vector3(c * r0, y0, q * r0)); v.Add(new Vector3(c * r1, y1, q * r1)); n.Add(nn); n.Add(nn); tg.Add(Tan(nn)); tg.Add(Tan(nn)); }
            for (int s = 0; s < seg; s++) { int o = b + s * 2; t.AddRange(new[] { o, o + 1, o + 2, o + 2, o + 1, o + 3 }); }
        }
        m = new Mesh { name = k }; m.SetVertices(v); m.SetNormals(n); m.SetTangents(tg); m.SetTriangles(t, 0); m.RecalculateBounds(); return cache[k] = m;
    }
    public static Mesh Cyl(float r, float h, float bevel = .01f) => Lathe(20, 0, -h / 2, r - bevel, -h / 2, r, -h / 2 + bevel, r, h / 2 - bevel, r - bevel, h / 2, 0, h / 2);

    static Mesh Join(params (Mesh m, Vector3 at, Quaternion q)[] l) { var c = new CombineInstance[l.Length]; for (int i = 0; i < c.Length; i++) c[i] = new CombineInstance { mesh = l[i].m, transform = Matrix4x4.TRS(l[i].at, l[i].q, Vector3.one) }; var m = new Mesh(); m.CombineMeshes(c); return m; }
    static Mesh plugBody, plugFace;
    public static Mesh PlugBody => plugBody ? plugBody : plugBody = Join((Box(new Vector3(.076f, .062f, .12f), .02f), Vector3.zero, Quaternion.identity), (Lathe(16, 0, -.048f, .026f, -.048f, .028f, -.036f, .024f, -.034f, .025f, -.026f, .031f, -.024f, .032f, -.014f, .026f, -.012f, .027f, -.003f, .034f, 0, .035f, .01f, .028f, .012f, .029f, .045f), new Vector3(0, 0, -.095f), Quaternion.Euler(90, 0, 0)));
    public static Mesh PlugFace => plugFace ? plugFace : plugFace = Join((Box(new Vector3(.055f, .045f, .06f), .006f), new Vector3(0, 0, .08f), Quaternion.identity), (Box(new Vector3(.02f, .006f, .07f), .002f), new Vector3(0, .029f, .07f), Quaternion.Euler(8, 0, 0)));

    public class Tube {
        public readonly Mesh mesh = new Mesh(); readonly int sides; readonly float r; Vector3[] v, n; int count = -1; readonly float[] co, si;
        public Tube(float r, int sides) { this.r = r; this.sides = sides; co = new float[sides]; si = new float[sides]; for (int k = 0; k < sides; k++) { co[k] = Mathf.Cos(k * 6.28318f / sides); si[k] = Mathf.Sin(k * 6.28318f / sides); } mesh.MarkDynamic(); mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; }
        public void Set(IList<Vector3> p, int len) {
            bool fresh = len != count;
            if (fresh) { count = len; v = new Vector3[len * sides]; n = new Vector3[len * sides]; }
            Vector3 up = Vector3.up, d = Vector3.forward;
            for (int i = 0; i < len; i++) {
                Vector3 q = p[Mathf.Min(i + 1, len - 1)] - p[Mathf.Max(i - 1, 0)]; if (q.sqrMagnitude > 1e-9f) d = q.normalized;
                up -= Vector3.Dot(up, d) * d; if (up.sqrMagnitude < 1e-4f) up = Vector3.Cross(d, Mathf.Abs(d.x) > .8f ? Vector3.forward : Vector3.right); up.Normalize(); Vector3 s = Vector3.Cross(d, up);
                Vector3 at = p[i]; for (int k = 0, j = i * sides; k < sides; k++, j++) { float c = co[k], e = si[k]; Vector3 o; o.x = up.x * c + s.x * e; o.y = up.y * c + s.y * e; o.z = up.z * c + s.z * e; n[j] = o; o.x = at.x + o.x * r; o.y = at.y + o.y * r; o.z = at.z + o.z * r; v[j] = o; }
            }
            if (fresh) { mesh.Clear(); mesh.vertices = v; mesh.normals = n; var t = new int[(len - 1) * sides * 6]; int j = 0;
                for (int i = 0; i < len - 1; i++) for (int k = 0; k < sides; k++) { int a = i * sides + k, b = i * sides + (k + 1) % sides, c = a + sides, e = b + sides; t[j++] = a; t[j++] = b; t[j++] = c; t[j++] = b; t[j++] = e; t[j++] = c; }
                mesh.triangles = t; }
            else { mesh.vertices = v; mesh.normals = n; }
            mesh.RecalculateBounds();
        }
    }

    /// Arredonda as quinas de um caminho.
    public static List<Vector3> Round(List<Vector3> p, int times = 3) {
        for (int k = 0; k < times; k++) { var q = new List<Vector3> { p[0] }; for (int i = 0; i < p.Count - 1; i++) { float l = Vector3.Distance(p[i], p[i + 1]), c = Mathf.Min(.25f, .22f / Mathf.Max(l, .01f)); q.Add(Vector3.Lerp(p[i], p[i + 1], c)); q.Add(Vector3.Lerp(p[i], p[i + 1], 1 - c)); } q.Add(p[p.Count - 1]); p = q; }
        return p;
    }

    /// Reparte os triângulos compridos perto do galpão: a luz por vértice e a textura torta do PS1 precisam de vértices por perto.
    public static void Fine(Mesh m, float max) {
        var v = new List<Vector3>(); m.GetVertices(v); bool far = true; foreach (var p in v) if (p.x > -31 && p.x < World.OX + 31 && Mathf.Abs(p.z) < 25 && p.y < 9) { far = false; break; } if (far) return;
        var n = new List<Vector3>(); m.GetNormals(n); var u = new List<Vector2>(); m.GetUVs(0, u); bool uv = u.Count == v.Count; var w = new List<Vector4>(); m.GetTangents(w); bool tg = w.Count == v.Count; var t = new List<int>(m.triangles); float q = max * max; int first = v.Count;
        for (int pass = 0; pass < 14; pass++) {
            var mid = new Dictionary<long, int>(); var o = new List<int>(t.Count * 2); bool cut = false;
            int Half(int a, int b) { long k = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; if (mid.TryGetValue(k, out int i)) return i; i = v.Count; v.Add((v[a] + v[b]) / 2); n.Add((n[a] + n[b]).normalized); if (uv) u.Add((u[a] + u[b]) / 2); if (tg) { Vector3 x = ((Vector3)w[a] + (Vector3)w[b]).normalized; w.Add(new Vector4(x.x, x.y, x.z, w[a].w)); } return mid[k] = i; }
            for (int i = 0; i < t.Count; i += 3) {
                int a = t[i], b = t[i + 1], c = t[i + 2]; float ab = (v[a] - v[b]).sqrMagnitude, bc = (v[b] - v[c]).sqrMagnitude, ca = (v[c] - v[a]).sqrMagnitude, g = Mathf.Max(ab, Mathf.Max(bc, ca)); if (g <= q * 2.01f) { o.Add(a); o.Add(b); o.Add(c); continue; }
                cut = true; if (g == bc) { int s = a; a = b; b = c; c = s; } else if (g == ca) { int s = c; c = b; b = a; a = s; } int h = Half(a, b); o.Add(a); o.Add(h); o.Add(c); o.Add(h); o.Add(b); o.Add(c);
            }
            t = o; if (!cut) break;
        }
        if (v.Count == first) return; m.Clear(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); if (uv) m.SetUVs(0, u); if (tg) m.SetTangents(w); m.SetTriangles(t, 0); // sem a tangente o relevo do piso ficava preto no estilo normal
    }

    public static void Textures() {
        const int S = 512; var px = new Color[S * S]; var hh = new float[S * S];
        float V(int x, int y, int per, int seed) { unchecked { uint h = (uint)(((x % per + per) % per) * 374761393 + ((y % per + per) % per) * 668265263 + seed * 144665); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        float N(float x, float y, int per, int seed) { int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y); float u = x - a, w = y - b; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w); return Mathf.Lerp(Mathf.Lerp(V(a, b, per, seed), V(a + 1, b, per, seed), u), Mathf.Lerp(V(a, b + 1, per, seed), V(a + 1, b + 1, per, seed), u), w); }
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) {
            float f = 0, amp = .5f, u = x / (float)S, w = y / (float)S; for (int o = 0, per = 4; o < 6; o++, per *= 2, amp *= .5f) f += amp * N(u * per, w * per, per, o);
            float g = .5f * N(u * 16, w * 16, 16, 21) + .3f * N(u * 64, w * 64, 64, 22) + .2f * N(u * 256, w * 256, 256, 23), s = N(u * 8, w * 256, 256, 31) * .6f + N(u * 64, w * 256, 256, 33) * .4f;
            px[y * S + x] = new Color(f, g, s, 1); hh[y * S + x] = f * .6f + g * .5f;
        }
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; t.SetPixels(px); t.Apply();
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = (hh[y * S + (x + 1) % S] - hh[y * S + x]) * 9, dy = (hh[(y + 1) % S * S + x] - hh[y * S + x]) * 9; var n = new Vector3(-dx, -dy, 1).normalized; px[y * S + x] = new Color(1, n.y * .5f + .5f, 1, n.x * .5f + .5f); }
        var b2 = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; b2.SetPixels(px); b2.Apply();
        Shader.SetGlobalTexture("_FioN", t); Shader.SetGlobalTexture("_FioB", b2);
    }
}

/// Efeitos de câmera: sombra de contato, brilho, névoa e cor.
public class Fx : MonoBehaviour {
    public static int Quality = 2; Material m; Camera c;
    void OnEnable() { c = GetComponent<Camera>(); c.depthTextureMode = DepthTextureMode.Depth; m = new Material(Resources.Load<Shader>("FioPost")); }
    void OnRenderImage(RenderTexture src, RenderTexture dst) {
        float t = Mathf.Tan(c.fieldOfView * Mathf.Deg2Rad / 2); m.SetVector("_Proj", new Vector4(t * c.aspect, t, 0, 0)); m.SetFloat("_Amount", 1.5f);
        RenderTexture wet = null; if (Quality > 1 && c.actualRenderingPath == RenderingPath.DeferredShading) { m.SetMatrix("_View", c.worldToCameraMatrix); wet = RenderTexture.GetTemporary(src.width, src.height, 0, src.format); wet.filterMode = FilterMode.Bilinear; Graphics.Blit(src, wet, m, 7); src = wet; }
        int w = src.width, h = src.height; RenderTexture ao = null; m.SetFloat("_UseAO", Quality > 0 ? 1 : 0);
        if (Quality > 0) { int dv = Quality > 1 ? 1 : 2; ao = RenderTexture.GetTemporary(w / dv, h / dv, 0, RenderTextureFormat.R8); var a2 = RenderTexture.GetTemporary(w / dv, h / dv, 0, RenderTextureFormat.R8); Graphics.Blit(src, a2, m, 0); Graphics.Blit(a2, ao, m, 1); RenderTexture.ReleaseTemporary(a2); m.SetTexture("_AO", ao); }
        const int L = 6; var b = new RenderTexture[L]; RenderTexture last = src;
        for (int i = 0; i < L; i++) { w = Mathf.Max(2, w / 2); h = Mathf.Max(2, h / 2); b[i] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf); b[i].filterMode = FilterMode.Bilinear; Graphics.Blit(last, b[i], m, i == 0 ? 2 : 3); last = b[i]; }
        for (int i = L - 1; i > 0; i--) Graphics.Blit(b[i], b[i - 1], m, 4);
        m.SetTexture("_Bloom", b[0]); var ldr = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); ldr.filterMode = FilterMode.Bilinear;
        Graphics.Blit(src, ldr, m, 5); Graphics.Blit(ldr, dst, m, 6);
        RenderTexture.ReleaseTemporary(ldr); if (ao) RenderTexture.ReleaseTemporary(ao); if (wet) RenderTexture.ReleaseTemporary(wet); foreach (var x in b) RenderTexture.ReleaseTemporary(x);
    }
}
