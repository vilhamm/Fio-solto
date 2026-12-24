using System.Collections.Generic;
using UnityEngine;

/// Material das telas: papel, madeira, etiqueta, giz, fios e letras.
public partial class Game {
    static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>(); static Font[] fonts; Matrix4x4 baseM; readonly Dictionary<string, GUIStyle> nines = new Dictionary<string, GUIStyle>();
    static Color Hx(int h, float a = 1) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f, a);
    static Color A(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    static readonly Color Tinta = Hx(0x2e1c14), Creme = Hx(0xfff1d4), Verm = Hx(0xc4301c), Verde = Hx(0x2c7a38), Azul = Hx(0x1c4a88), Ama = Hx(0xffc92e), Apag = Hx(0x7d6b58), Giz = Hx(0xeef3ea), GizA = Hx(0xffe08a), GizV = Hx(0xa8e6a0), GizR = Hx(0xff9d8c), GizC = Hx(0x9fdcec), GizF = Hx(0x9db5a8);
    static Texture2D Tex(string n) { if (texs.TryGetValue(n, out var t) && t) return t; t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(Resources.Load<TextAsset>("ui_" + n).bytes); t.wrapMode = TextureWrapMode.Repeat; if (n == "tabua" || n == "tabuaverde" || n == "tabuavermelha" || n == "letreiro" || n == "icones" || n == "pincel" || n == "fita" || n.StartsWith("e")) t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4; return texs[n] = t; }

    // letras: 0 texto, 1 texto forte, 2 letreiro, 3 caderno
    GUIStyle St(int size, TextAnchor a, int f) { int k = size * 100 + (int)a * 5 + f; if (!styles.TryGetValue(k, out var s)) { if (fonts == null) { string[] n = { "Texto", "Forte", "Letreiro", "Caderno" }; fonts = new Font[4]; for (int i = 0; i < 4; i++) fonts[i] = Resources.Load<Font>(n[i]); } s = new GUIStyle { fontSize = size, alignment = a, wordWrap = true, font = fonts[f] }; styles[k] = s; } return s; }
    float Wide(string t, int size, int f) => St(size, TextAnchor.MiddleLeft, f).CalcSize(new GUIContent(t)).x;
    void T(Rect r, string t, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, int f = 0) { if (Event.current.type != EventType.Repaint) return; var s = St(size, a, f); if (r.height < size * 2.1f && t.IndexOf('\n') < 0) { float w = s.CalcSize(new GUIContent(t)).x; if (w > r.width) { size = Mathf.Max(11, Mathf.FloorToInt(size * r.width / w) - 1); s = St(size, a, f); } } s.normal.textColor = Tc(c); GUI.Label(r, t, s); }
    /// Letra com sombra, para ler em cima do jogo ou da madeira.
    void Ts(Rect r, string t, int size, Color c, TextAnchor a, int f, Color sh, float d = 2) { T(new Rect(r.x + d * .5f, r.y + d, r.width, r.height), t, size, sh, a, f); T(r, t, size, c, a, f); }
    static Color Tc(Color c) => c.gamma; static Color Fc(Color c) => c;

    void Fill(Rect r, Color c, float rad = 0) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Fc(c), 0, rad);
    void Edge(Rect r, Color c, float w = 2, float rad = 10) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Fc(c), w, rad);
    void Img(Rect r, string n, Color? c = null) => GUI.DrawTexture(r, Tex(n), ScaleMode.StretchToFill, true, 0, Fc(c ?? Color.white), 0, 0);
    /// Textura no tamanho natural, repetindo se faltar.
    void Lay(Rect r, string n, float scale = 1, Color? c = null, float ox = 0, float oy = 0) { if (Event.current.type != EventType.Repaint) return; var t = Tex(n); float w = t.width * scale, h = t.height * scale; var old = GUI.color; GUI.color = Fc(c ?? Color.white) * old; GUI.DrawTextureWithTexCoords(r, t, new Rect(ox / w, 1 - (oy + r.height) / h, r.width / w, r.height / h)); GUI.color = old; }
    void Ico(Rect r, int i, Color? c = null) { if (Event.current.type != EventType.Repaint) return; var old = GUI.color; GUI.color = Fc(c ?? Color.white) * old; GUI.DrawTextureWithTexCoords(r, Tex("icones"), new Rect(i % 8 / 8f, 1 - (i / 8 + 1) / 10f, 1 / 8f, 1 / 10f)); GUI.color = old; }
    void Nine(Rect r, string n, int b, Color? c = null) { if (Event.current.type != EventType.Repaint) return; if (!nines.TryGetValue(n, out var s)) { s = new GUIStyle { border = new RectOffset(b, b, b, b) }; s.normal.background = Tex(n); nines[n] = s; } var old = GUI.color; GUI.color = Fc(c ?? Color.white) * old; s.Draw(r, false, false, false, false); GUI.color = old; }
    void Shade(Rect r, float a = .5f, float d = 6) => Nine(new Rect(r.x - 15, r.y - 15 + d, r.width + 30, r.height + 30), "sombra", 34, new Color(.05f, .02f, 0, a));
    void Turn(float deg, Vector2 p) => GUI.matrix = baseM * Matrix4x4.Translate(p) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, deg)) * Matrix4x4.Translate(-p);
    void Flat() => GUI.matrix = baseM;
    void Sheet(Rect r, string n = "papel", float a = 1, float shade = .5f) { Shade(r, shade * a); var tx = Tex(n); float z = Mathf.Max(1, r.width / tx.width, r.height / tx.height); Lay(r, n, z, new Color(1, 1, 1, a), Mathf.Repeat(r.x * .7f, Mathf.Max(.01f, tx.width * z - r.width)), Mathf.Repeat(r.y * .7f, Mathf.Max(.01f, tx.height * z - r.height))); Fill(new Rect(r.x, r.y, r.width, 1.5f), new Color(1, 1, 1, .35f * a)); Fill(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), new Color(.2f, .1f, 0, .25f * a)); }
    void Tape(float x, float y, float deg, float w = 110) { var m = GUI.matrix; Matrix4x4 b = m * Matrix4x4.Translate(new Vector3(x, y)) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, deg)); GUI.matrix = b; Img(new Rect(-w / 2, -15, w, 30), "fita"); GUI.matrix = m; }
    void Ruled(Rect r, float y0, float step) { for (float y = y0; y < r.yMax - 4; y += step) Fill(new Rect(r.x, y, r.width, 2), Hx(0x6f9ac4, .5f)); Fill(new Rect(r.x + 40, r.y, 1.5f, r.height), Hx(0xd8604c, .6f)); }
    void Cap(Rect r, string k, int size = 20) { Fill(new Rect(r.x, r.y + 3, r.width, r.height), Hx(0x3a2418), 7); Fill(r, Creme, 7); Edge(r, Hx(0x8f7048), 1.5f, 7); T(r, k, size, Tinta, TextAnchor.MiddleCenter, 1); }
    void Bar(Rect r, float v, Color c, Color? back = null) { Fill(r, back ?? new Color(0, 0, 0, .35f), r.height / 2); if (v > .01f) { var q = new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(v)), r.height); Fill(q, c, r.height / 2); Fill(new Rect(q.x + r.height * .3f, q.y + r.height * .18f, Mathf.Max(0, q.width - r.height * .6f), r.height * .22f), new Color(1, 1, 1, .35f), r.height * .11f); } }
    bool Hit(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none); bool Over(Rect r) => r.Contains(Event.current.mousePosition);
    /// Botão de tábua pintada.
    bool Plank(Rect r, string t, string tex = "tabua", int size = 30, bool on = true, float tilt = 0) {
        var m = GUI.matrix; if (tilt != 0) Turn(tilt, r.center); bool h = on && Over(r); var q = h ? new Rect(r.x - 4, r.y - 3, r.width + 8, r.height + 6) : r; Shade(new Rect(q.x + 8, q.y + 8, q.width - 16, q.height - 18), h ? .7f : .5f, 8); Img(q, tex, on ? h ? Color.white : Hx(0xe8e2da) : Hx(0x8f8a84)); Ts(new Rect(q.x + 34, q.y - 2, q.width - 68, q.height - 4), t, size, on ? h ? Hx(0xffe89a) : Creme : Hx(0xb9ae9f), TextAnchor.MiddleCenter, 2, Hx(0x24100a, .9f), 3); bool c = Hit(r) && on; GUI.matrix = m; return c;
    }
    /// Escrito a giz, com um risco embaixo quando ligado.
    bool Chalk(Rect r, string t, bool cur, int size = 28) { bool h = Over(r); T(r, t, size, cur ? GizA : h ? Color.white : Giz, TextAnchor.MiddleCenter, 3); if (cur || h) Img(new Rect(r.x + 14, r.yMax - 10, r.width - 28, 9), "pincel", A(cur ? GizA : Giz, cur ? .9f : .45f)); return Hit(r); }
    void ChalkBar(Rect r, float v, Color c) { Edge(r, A(Giz, .55f), 1.5f, 3); if (v > .01f) Img(new Rect(r.x + 2, r.y + 1, (r.width - 4) * Mathf.Clamp01(v), r.height - 2), "pincel", A(c, .92f)); }
    void ChalkBox(Rect r, float a = .35f) => Edge(r, A(Giz, a), 2, 6);
    /// Fio com capa: sombra, borda escura, cor e um risco de luz.
    void Wired(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float w, Color col, float shade = .35f) {
        if (Event.current.type != EventType.Repaint) return; var m = GUI.matrix; int n = Mathf.Clamp((int)(((b - a).magnitude + (c - b).magnitude + (d - c).magnitude) / 16), 6, 44); var p = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n, u = 1 - t; p[i] = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }
        for (int pass = 0; pass < 4; pass++) { float k = pass == 0 ? w + 5 : pass == 1 ? w + 3 : pass == 2 ? w : w * .24f; var co = pass == 0 ? new Color(0, 0, 0, shade) : pass == 1 ? Color.Lerp(col, Hx(0x1a0c06), .8f) : pass == 2 ? col : new Color(1, 1, 1, .4f); var off = pass == 0 ? new Vector2(2, 6) : pass == 3 ? new Vector2(0, -w * .2f) : Vector2.zero; if (pass == 0 && shade <= 0) continue;
            for (int i = 0; i < n; i++) { var e = p[i + 1] - p[i]; float l = e.magnitude; if (l < .01f) continue; GUI.matrix = m * Matrix4x4.TRS(p[i] + off, Quaternion.Euler(0, 0, Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg), Vector3.one); Fill(pass == 0 ? new Rect(0, -k / 2, l, k) : new Rect(-k * .3f, -k / 2, l + k * .6f, k), co, pass == 0 ? 0 : k / 2); } }
        GUI.matrix = m;
    }
    void Plug2(Vector2 p, float deg, Color c, float s = 1) { var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), Vector3.one * s); Fill(new Rect(-13, -13, 26, 30), Hx(0x1a0c06), 6); Fill(new Rect(-10.5f, -10.5f, 21, 25), c, 5); Fill(new Rect(-7, -26, 14, 15), Hx(0x1a0c06), 2); Fill(new Rect(-5, -24, 10, 12), Creme, 1); for (int i = 0; i < 3; i++) Fill(new Rect(-4 + i * 3.2f, -23, 1.6f, 7), Hx(0xc58a20)); Fill(new Rect(-7, -7, 4, 17), new Color(1, 1, 1, .35f), 2); GUI.matrix = m; }
    void Chars(Rect r, string s, Color last) { // visor de relógio de luz
        int n = s.Length; float w = Mathf.Min(34, r.width / Mathf.Max(1, n)), x = r.xMax - n * w; for (int i = 0; i < n; i++) { char c = s[i]; bool unit = char.IsLetter(c); if (c == ' ') { x += w * .35f; continue; } bool thin = c == ',' || c == '.'; float cw = thin ? w * .5f : w; var q = new Rect(x, r.y, cw - 2, r.height); if (!thin) { Fill(q, unit ? last : Hx(0x14100e), 4); Fill(new Rect(q.x, q.y + r.height * .5f - 1, q.width, 2), new Color(0, 0, 0, .35f)); Fill(new Rect(q.x + 2, q.y + 2, q.width - 4, r.height * .3f), new Color(1, 1, 1, .1f), 3); } T(q, c.ToString(), (int)(r.height * .74f), Creme, TextAnchor.MiddleCenter, 1); x += cw; }
    }
}
