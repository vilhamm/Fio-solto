using System.Collections.Generic;
using UnityEngine;

/// A planta aprovada do bairro novo (salas 9 a 16), em metros: x de 0 a 60 (oeste-leste), y de 0 a 48 (sul-norte).
/// Ângulos da planta: 0 = leste, 90 = norte. As mesmas medidas estão em unity-tools/bairro/geo.py.
public class Casa {
    public Vector2[] forma; public float piso; public Vector4[] portas; /* x, y, largura, lado de fora */ public Vector3[] racks; /* x, y, para onde a frente olha */
    public Vector3 painel, tela, cartaz; /* x, y, lado da parede */ public Vector3[] tubos, arandelas, lampadas; public Vector2[] calha; public Vector2 carretel, gancho; public Vector3[] ventos; public Vector2[] esconde; public float teto = 12;
}

public static partial class World {
    public const float Alto = 4.5f; public static bool Novo(int s) => s >= 8; static readonly Vector2 Praca = new Vector2(30, 25);
    static Vector2 V(float x, float y) => new Vector2(x, y); static Vector3 V(float x, float y, float a) => new Vector3(x, y, a);
    static Vector2[] Reto(float a, float b, float c, float d) => new[] { V(a, b), V(c, b), V(c, d), V(a, d) };
    static Vector2 Pol(float cx, float cy, float r, float deg) => new Vector2(cx + r * Mathf.Cos(deg * Mathf.Deg2Rad), cy + r * Mathf.Sin(deg * Mathf.Deg2Rad));
    static Vector2[] Octo(float cx, float cy, float ap) { var l = new Vector2[8]; for (int i = 0; i < 8; i++) l[i] = Pol(cx, cy, ap / Mathf.Cos(22.5f * Mathf.Deg2Rad), 22.5f + 45 * i); return l; }
    static Vector3[] Roda(float cx, float cy, float r, params float[] a) { var l = new Vector3[a.Length]; for (int i = 0; i < l.Length; i++) { var p = Pol(cx, cy, r, a[i]); l[i] = V(p.x, p.y, a[i] + 180); } return l; }
    static Vector2[] Arco(float cx, float cy, float r, params float[] a) { var l = new Vector2[a.Length]; for (int i = 0; i < l.Length; i++) l[i] = Pol(cx, cy, r, a[i]); return l; }

    static readonly Casa[] casas = {
        new Casa { forma = Reto(0, 20, 20, 28), teto = 4.2f, portas = new[] { new Vector4(10, 28, 2.6f, 90), new Vector4(14, 20, 2.6f, 270) }, racks = new[] { V(3, 24, 270), V(5.5f, 24, 270), V(8, 24, 270), V(12.5f, 24, 270), V(15, 24, 270), V(17.5f, 24, 270) },
            painel = V(4.4f, 27.5f, 90), tela = V(5.5f, 20.12f, 270), cartaz = V(19.9f, 25.6f, 0), tubos = new[] { V(5.5f, 22.95f, 0), V(14.6f, 22.7f, 0), V(10, 26, 0) }, arandelas = new[] { V(.05f, 24, 180), V(19.9f, 22.2f, 0) }, lampadas = new[] { V(10.2f, 25.6f, 3.5f), V(14.4f, 22, 3.4f) }, calha = new[] { V(2.2f, 24), V(18.4f, 24) }, carretel = V(1, 21.1f), gancho = V(14, 18.6f),
            ventos = new[] { V(1.2f, 23, 0), V(19.2f, 23, 180), V(10.2f, 23, 180), V(10.2f, 23, 0) }, esconde = new[] { V(1, 25), V(19.2f, 24.4f), V(10.2f, 21), V(18.9f, 20.8f) } },
        new Casa { forma = Reto(0, 0, 20, 14), portas = new[] { new Vector4(20, 7, 5, 0), new Vector4(8, 14, 2.6f, 90) }, racks = new[] { V(2.6f, 3.2f, 60), V(5.8f, 3.2f, 60), V(9, 3.2f, 60), V(3, 10.8f, 240), V(12.6f, 10.8f, 240), V(15.8f, 10.8f, 240) },
            painel = V(19.5f, 12.9f, 0), tela = V(.1f, 7, 180), cartaz = V(.1f, 2.2f, 180), tubos = new[] { V(5.6f, 7.4f, 0), V(13.5f, 7.4f, 0) }, arandelas = new[] { V(.05f, 11.6f, 180), V(12, 13.9f, 90) }, lampadas = new[] { V(9.5f, 7, 4.7f), V(15, 7, 5.2f) }, calha = new[] { V(9.2f, 3.2f), V(1.7f, 3.2f), V(1.7f, 10.8f), V(16, 10.8f) }, carretel = V(1.1f, 13), gancho = V(17.5f, 6.4f),
            ventos = new[] { V(10.6f, 6, 180), V(11, 9, 0), V(1.2f, 5, 0), V(5.6f, 9.6f, 180) }, esconde = new[] { V(.9f, .9f), V(12.2f, 5), V(6, 12.8f), V(18.9f, 1.2f) } },
        new Casa { forma = Octo(9, 41, 6.6f), portas = new[] { new Vector4(9, 34.4f, 2.8f, 270) }, racks = Roda(9, 41, 5, -22, 24, 66, 114, 156, 202),
            painel = V(13.31f, 36.69f, -45), tela = V(9, 47.45f, 90), cartaz = V(15.5f, 41, 0), tubos = new[] { V(7.4f, 41, 90), V(10.6f, 41, 90) }, arandelas = new[] { V(2.45f, 41, 180), V(13.62f, 45.62f, 45) }, lampadas = new[] { V(9, 39.4f, 4.7f), V(9, 43.2f, 5.4f) }, calha = Arco(9, 41, 5, -26, 1, 24, 45, 66, 90, 114, 135, 156, 179, 206), carretel = V(-9, 0), gancho = V(9, 37.2f),
            ventos = new[] { V(9, 44.6f, 270), V(5.6f, 41, 0), V(12.4f, 42, 180), V(9, 36, 90) }, esconde = new[] { V(9, 46.4f), V(3.4f, 41), V(5, 36.6f), V(11.6f, 35.8f) } },
        new Casa { forma = Reto(20, 37, 37, 48), teto = 4.2f, portas = new[] { new Vector4(28.5f, 37, 2.8f, 270) }, racks = Roda(28.5f, 45.6f, 5.6f, 190, 214, 238, 302, 326, 350),
            painel = V(21.8f, 37.5f, 270), tela = V(28.5f, 47.85f, 90), cartaz = V(33.6f, 37.1f, 270), tubos = new[] { V(26.4f, 43.4f, 90), V(30.6f, 43.4f, 90) }, arandelas = new[] { V(20.1f, 41.6f, 180), V(36.9f, 41.4f, 0) }, lampadas = new[] { V(28.5f, 41.2f, 3.6f), V(25.8f, 44, 3.5f) }, calha = Arco(28.5f, 45.6f, 5.6f, 186, 190, 214, 238, 270, 302, 326, 350, 354), carretel = V(21.1f, 47), gancho = V(25.4f, 35.6f),
            ventos = new[] { V(28.5f, 40.2f, 90), V(25.4f, 46.6f, 0), V(31.6f, 46.6f, 180), V(28.5f, 44, 270) }, esconde = new[] { V(24.2f, 47.2f), V(36.2f, 47.2f), V(26.4f, 38), V(36.2f, 37.9f) } },
        new Casa { forma = Reto(41, 30, 60, 48), portas = new[] { new Vector4(41, 33.5f, 3, 180), new Vector4(50, 30, 3, 270) }, racks = new[] { V(45.9f, 36, 180), V(45.9f, 40, 180), V(48.1f, 38, 0), V(51.9f, 44, 180), V(54.1f, 39, 0), V(54.1f, 43, 0) },
            painel = V(45, 30.5f, 270), tela = V(59.85f, 40, 0), cartaz = V(55.8f, 30.1f, 270), tubos = new[] { V(43.6f, 38, 90), V(50.2f, 39, 90), V(56.6f, 41.6f, 90) }, arandelas = new[] { V(59.95f, 34.6f, 0), V(41.1f, 43, 180) }, lampadas = new[] { V(44.4f, 33.5f, 4.7f), V(50.2f, 42, 5.5f) }, calha = new[] { V(47, 35), V(47, 45), V(53, 45), V(53, 38) }, carretel = V(-9, 0), gancho = V(43.2f, 35.6f),
            ventos = new[] { V(43, 40, 320), V(51.5f, 34.5f, 80), V(53.5f, 47.5f, 260) }, esconde = new[] { V(59.2f, 47.2f), V(47, 47.3f), V(59.2f, 31), V(53, 46.9f) } },
        new Casa { forma = new[] { V(42, 0), V(60, 0), V(60, 20), V(51, 20), V(51, 8), V(42, 8) }, portas = new[] { new Vector4(51, 14, 2.8f, 180), new Vector4(42, 4, 2.8f, 180) }, racks = new[] { V(46, 1.1f, 90), V(49.5f, 1.1f, 90), V(53, 1.1f, 90), V(58.9f, 10.5f, 180), V(58.9f, 13.8f, 180), V(58.9f, 17.1f, 180) },
            painel = V(55.8f, 19.5f, 90), tela = V(48.3f, 7.88f, 90), cartaz = V(59.95f, 4.6f, 0), tubos = new[] { V(49.6f, 3.6f, 0), V(55.6f, 13.6f, 90) }, arandelas = new[] { V(42.1f, 6.7f, 180), V(51.1f, 17.4f, 180) }, lampadas = new[] { V(52.5f, 4.6f, 4.7f), V(55.4f, 14.6f, 5) }, calha = new[] { V(45, 1.1f), V(58.9f, 1.1f), V(58.9f, 18.1f) }, carretel = V(43.1f, 7.1f), gancho = V(54, 12.6f),
            ventos = new[] { V(57.4f, 17.8f, 270), V(45.4f, 2.6f, 330), V(48.6f, 2.6f, 30) }, esconde = new[] { V(42.8f, .8f), V(59.3f, 8.2f), V(51.8f, 9), V(51.9f, 19.2f) } },
        new Casa { forma = Reto(0, 20, 20, 28), piso = Alto, portas = new[] { new Vector4(20, 24, 2.4f, 0) }, racks = new[] { V(7.5f, 21.4f, 90), V(11, 21.4f, 90), V(14.5f, 21.4f, 90), V(7.5f, 26.6f, 270), V(11, 26.6f, 270), V(14.5f, 26.6f, 270) },
            painel = V(17.6f, 27.5f, 90), tela = V(.1f, 24, 180), cartaz = V(3.6f, 20.1f, 270), tubos = new[] { V(8.4f, 24, 0), V(13.6f, 24, 0) }, arandelas = new[] { V(1.2f, 20.1f, 270), V(19.9f, 27, 0) }, lampadas = new[] { V(12, 24, 3.7f), V(5.6f, 24, 3.9f) }, calha = new[] { V(15.4f, 21.4f), V(6, 21.4f), V(6, 26.6f), V(15.4f, 26.6f) }, carretel = V(1.1f, 27), gancho = V(17, 23.8f),
            ventos = new[] { V(5.4f, 23, 0), V(5.4f, 25, 0), V(16.4f, 23, 180), V(16.4f, 25, 180) }, esconde = new[] { V(.9f, 20.9f), V(5.7f, 27.4f), V(9.2f, 20.7f), V(12.7f, 27.4f) } },
        new Casa { forma = Reto(20, 37, 37, 48), piso = Alto, portas = new[] { new Vector4(28.5f, 37, 2.4f, 270) }, racks = new[] { V(22.3f, 40, 20), V(23.4f, 42.9f, 20), V(24.5f, 45.8f, 20), V(34.7f, 40, 160), V(33.6f, 42.9f, 160), V(32.5f, 45.8f, 160) },
            painel = V(33, 37.5f, 270), tela = V(28.5f, 47.85f, 90), cartaz = V(22.9f, 37.1f, 270), tubos = new[] { V(26.8f, 42, 90), V(30.2f, 42, 90) }, arandelas = new[] { V(20.1f, 38.4f, 180), V(36.9f, 38.4f, 0) }, lampadas = new[] { V(28.5f, 40.8f, 3.8f), V(30.6f, 43.6f, 4) }, calha = new[] { V(24.8f, 46.6f), V(22.3f, 40), V(34.7f, 40), V(32.2f, 46.6f) }, carretel = V(21.1f, 47), gancho = V(28.5f, 39.4f),
            ventos = new[] { V(28.5f, 41, 90), V(26.6f, 47, 200), V(30.4f, 47, 340), V(28.5f, 38.6f, 90) }, esconde = new[] { V(20.9f, 44), V(36.1f, 44), V(36.1f, 47.3f), V(21, 38) } } };
    public static Casa Lar(int s) => casas[s - 8]; public static float Piso(int s) => s >= 14 ? Alto : 0;
    /// Ponto da planta no galpão novo (sem a raiz) e no mundo; e a volta.
    static Vector3 PL(float x, float y, float h = 0) => new Vector3(x - HX, h, y - HZ); public static Vector3 PW(float x, float y, float h = 0) => new Vector3(x - HX + OX, h, y - HZ); static Vector2 Pl(Vector3 p) => new Vector2(p.x + HX - OX, p.z + HZ);
    /// Ponto da planta visto da raiz da sala.
    static Vector3 PR(int s, float x, float y, float h = 0) => PW(x, y, h + Piso(s)) - RoomAt(s); static Quaternion Vira(float deg) => Quaternion.Euler(0, 90 - deg, 0); static Vector3 Rumo(float deg) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0, Mathf.Sin(deg * Mathf.Deg2Rad));
    static Vector3 Entrada(int s) { var d = Lar(s).portas[0]; return PW(d.x, d.y, Piso(s)); }

    /// Lugar em frente ao painel de energia da sala.
    public static Vector3 PanelAt(int s) { if (!Novo(s)) return RoomAt(s) + new Vector3(5.3f, 0, 2.7f); var p = Lar(s).painel; return PW(p.x, p.y, Piso(s)) - Rumo(p.z) * .6f; }
    /// Onde a ponta do teleférico cai.
    public static Vector3 GanchoAt(int s) { if (!Novo(s)) return RoomAt(s) + new Vector3(1.1f, 0, 2.9f); var p = Lar(s).gancho; return PW(p.x, p.y, Piso(s)); }
    /// Direção da parede do quadro, vista de quem está no PanelAt.
    static Vector3 PanelIn(Vector3 at) { for (int s = 8; s < 16; s++) if ((PanelAt(s) - at).sqrMagnitude < .05f) return Rumo(Lar(s).painel.z); return Vector3.right; }
    /// Porta principal, ou alguns passos para dentro dela.
    public static Vector3 Limiar(int s, float dentro) => Novo(s) ? Entrada(s) - Rumo(Lar(s).portas[0].w) * dentro : RoomAt(s) + Vector3.forward * dentro;
    public static Vector3 Esconde(int s, int k) { var p = Lar(s).esconde[k]; return Clearing(PW(p.x, p.y, Piso(s))); }
    /// Um ponto qualquer da sala, para a ronda do faxineiro.
    public static Vector3 Volta(int s) { if (!Novo(s)) return RoomAt(s) + new Vector3(Random.Range(-.8f, 2.6f), 0, Random.Range(1.2f, 4.2f)); var b = Cerca(s); for (int i = 0; i < 20; i++) { var p = PW(Random.Range(b.xMin + 1, b.xMax - 1), Random.Range(b.yMin + 1, b.yMax - 1), Piso(s)); if (Inside(s, p) && !Blocked(p)) return p; } return Limiar(s, 1.6f); }
    public static bool Novo8(Vector3 p) => p.x > HX + .3f; public static bool TemLaje(Vector3 p) => Novo8(p) && p.y < 3 && Cima(Pl(p)) >= 0;
    /// Sala com laje em cima (9 ou 12) onde este ponto está; −1 se o céu é livre.
    public static int SobLaje(Vector3 p) => p.x < HX || p.y > 4 ? -1 : Dentro(Lar(8).forma, Pl(p)) ? 8 : Dentro(Lar(11).forma, Pl(p)) ? 11 : -1;
    /// Altura em que a garra viaja neste ponto: baixa no galpão velho e no portão, alta no bairro novo.
    public static float ArmTop(Vector3 p) => p.x < HX + .15f ? RailY - .5f : Mathf.Abs(p.z - Street) < .6f ? Mathf.Lerp(RailY - .5f, 8.2f, Mathf.InverseLerp(36.8f, 39.2f, p.x)) : 8.2f;
    /// Tem parede, rack ou móvel fixo entre os dois pontos?
    public static bool Tapa(Vector3 a, Vector3 b, Vector3 dir, float len) { var ray = new Ray(a, dir); foreach (var s in solids) if (s.IntersectRay(ray, out float hit) && hit < len - .02f) return true; if (a.x > HX) foreach (var k in tortos) if (k.Cut(a, b - dir * .02f, 0, out _, out _)) return true; return false; }
    public static Vector3 LiftAt => PW(37.62f, 17.38f);
    /// Meio da sala, para medir distância e soltar coisas.
    public static Vector3 Centro(int s) { if (!Novo(s)) return RoomAt(s) + Vector3.forward * 6.5f; if (s == 13) return PW(54.5f, 6, 0); var b = Cerca(s); return PW(b.center.x, b.center.y, Piso(s)); }
    static Rect Cerca(int s) { Vector2 lo = Vector2.one * 999, hi = -lo; foreach (var p in Lar(s).forma) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); } return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y); }
    static bool Dentro(Vector2[] f, Vector2 p) { bool d = false; for (int i = 0, j = f.Length - 1; i < f.Length; j = i++) if (f[i].y > p.y != f[j].y > p.y && p.x < (f[j].x - f[i].x) * (p.y - f[i].y) / (f[j].y - f[i].y) + f[i].x) d = !d; return d; }
    /// O ponto está dentro da sala, no andar dela?
    public static bool Inside(int s, Vector3 p) { if (!Novo(s)) { var q = p - RoomAt(s); return Mathf.Abs(q.x) < 6.4f && q.z > -.2f && q.z < 13; } float y = p.y - Piso(s); return y > -.7f && y < (s == 8 || s == 11 ? 3.6f : 6) && Dentro(Lar(s).forma, Pl(p)); }

    static float Ap(Vector2 p, Vector2 c) { p -= c; float m = 0; for (int i = 0; i < 8; i++) m = Mathf.Max(m, p.x * Mathf.Cos(i * .785398f) + p.y * Mathf.Sin(i * .785398f)); return m; }
    static bool Em(Vector2 p, float a, float b, float c, float d) => p.x >= a && p.x <= c && p.y >= b && p.y <= d;
    /// Altura do andar de cima neste ponto da planta (passarela, escadas, pontes, salas 15 e 16); −1 onde não há nada em cima.
    static float Cima(Vector2 p) {
        if (Em(p, 0, 20, 20, 28) || Em(p, 20, 37, 37, 48) || Em(p, 20, 22.8f, 21, 25.2f) || Em(p, 27.3f, 34, 29.7f, 37)) return Alto; float a = Ap(p, Praca); if (a >= 7 && a <= 9.5f) return Alto;
        if (Em(p, 28.8f, 6.5f, 31.2f, 15.6f)) return Mathf.Clamp((p.y - 6.5f) / 2, 0, Alto); if (Em(p, 39.4f, 23.8f, 48.5f, 26.2f)) return Mathf.Clamp((48.5f - p.x) / 2, 0, Alto); return -1;
    }
    /// Altura do piso embaixo deste ponto do mundo: chão, escada, elevador ou andar de cima.
    public static float Chao(Vector3 p) { if (p.x < HX + .3f || p.y < .12f) return 0; var q = Pl(p); float h = Cima(q); if (h >= 0 && p.y > h - .9f) return h; float e = Elevador.Altura(q); return e >= 0 && p.y > e - .9f ? e : 0; }

    // ---------- obra ----------
    static readonly List<Block> tortos = new List<Block>(), degraus = new List<Block>(); // paredes e racks girados; degraus só seguram cabo
    static void Corpo(GameObject g) { var b = g.GetComponent<BoxCollider>(); float a = g.transform.eulerAngles.y % 90; if (a < .5f || a > 89.5f) solids.Add(b.bounds); else tortos.Add(new Block(b)); }
    static Transform No(Transform R, string n, Vector3 p, Quaternion q) { var t = new GameObject(n).transform; t.SetParent(R, false); t.localPosition = p; t.localRotation = q; return t; }
    static Material Barra => Mat(new Color(.20f, .24f, .28f), .5f, null, .6f);

    /// Um trecho de parede de "a" até "b" (planta, sala à esquerda). Vitrine tem grade para ver por dentro.
    static void Muro(Transform R, Vector2 a, Vector2 b, float y0, float h, bool vitrine, int s) {
        var d = b - a; float L = d.magnitude; if (L < .05f) return; var m = (a + b) / 2; var W = No(R, "Parede", PL(m.x, m.y, y0), Quaternion.Euler(0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0)); Color sc = SecCol[s];
        Material wall = Mat(Color.Lerp(new Color(.47f, .37f, .29f), sc, .12f), .2f, null, 0, 2), low = Mat(Color.Lerp(new Color(.16f, .08f, .065f), sc, .22f), .4f, null, 0, 2), band = Mat(sc * .6f, .35f);
        if (!vitrine) { Corpo(Box(W, new Vector3(0, h / 2, 0), new Vector3(L, h, .16f), wall)); Box(W, new Vector3(0, .5f, 0), new Vector3(L, 1, .19f), low, false); Box(W, new Vector3(0, h + .03f, 0), new Vector3(L + .1f, .07f, .24f), band, false); foreach (int k in new[] { -1, 1 }) Box(W, new Vector3(0, 1.5f, k * .09f), new Vector3(L, .16f, .02f), band, false, .006f); return; }
        var g = new GameObject("Grade"); g.transform.SetParent(W, false); g.transform.localPosition = Vector3.up * h / 2; g.AddComponent<BoxCollider>().size = new Vector3(L, h, .16f); Corpo(g);
        Box(W, new Vector3(0, .5f, 0), new Vector3(L, 1, .16f), low, false); Box(W, new Vector3(0, 1.03f, 0), new Vector3(L, .06f, .22f), band, false); Box(W, new Vector3(0, 2.1f, 0), new Vector3(L, .05f, .06f), Barra, false, .008f); Box(W, new Vector3(0, h - .1f, 0), new Vector3(L, .2f, .18f), Barra, false); Box(W, new Vector3(0, h + .03f, 0), new Vector3(L + .1f, .07f, .24f), band, false); int n = Mathf.Max(1, Mathf.RoundToInt(L / .3f)); for (int i = 0; i <= n; i++) Box(W, new Vector3(-L / 2 + L * i / n, (h + .85f) / 2, 0), new Vector3(.03f, h - 1.15f, .03f), Barra, false, .005f, false);
    }

    /// Paredes de uma sala nova: vão nas portas, vitrine ao lado delas, parede cheia no resto. O lado do galpão já tem parede.
    static void Paredes(Transform R, int s) {
        var c = Lar(s); float h = s >= 14 ? 3 : WallH, vao = s >= 14 ? 2.5f : 3; var f = c.forma; var post = Mat(Color.Lerp(SecCol[s] * .7f, new Color(.2f, .2f, .2f), .2f), .5f);
        for (int i = 0; i < f.Length; i++) {
            Vector2 a = f[i], b = f[(i + 1) % f.Length], u = (b - a).normalized; float L = Vector2.Distance(a, b); if (a.x == 0 && b.x == 0 || a.x == 60 && b.x == 60 || a.y == 0 && b.y == 0 || a.y == 48 && b.y == 48) continue;
            var cut = new List<(float a, float b)>(); foreach (var p in c.portas) { var q = V(p.x, p.y) - a; float t = Vector2.Dot(q, u), off = Mathf.Abs(q.x * u.y - q.y * u.x); if (off < .1f && t > 0 && t < L) cut.Add((t - p.z / 2, t + p.z / 2)); } cut.Sort();
            float at = 0; bool porta = false; for (int k = 0; k <= cut.Count; k++) {
                float end = k < cut.Count ? cut[k].a : L, x0 = at, x1 = end; if (porta) { float v = Mathf.Min(x1, x0 + 2.4f); Muro(R, a + u * x0, a + u * v, c.piso, h, true, s); x0 = v; } if (k < cut.Count) { float v = Mathf.Max(x0, x1 - 2.4f); Muro(R, a + u * v, a + u * x1, c.piso, h, true, s); x1 = v; } Muro(R, a + u * x0, a + u * x1, c.piso, h, false, s);
                if (k < cut.Count) { var m = a + u * (cut[k].a + cut[k].b) / 2; float w = cut[k].b - cut[k].a; var D = No(R, "Batente", PL(m.x, m.y, c.piso), Quaternion.Euler(0, -Mathf.Atan2(u.y, u.x) * Mathf.Rad2Deg, 0)); Box(D, new Vector3(0, (h + vao) / 2, 0), new Vector3(w, h - vao, .2f), Barra); Box(D, new Vector3(0, .012f, 0), new Vector3(w, .014f, .5f), Mat(SecCol[s] * .55f, .35f), false, .003f, false); foreach (int e in new[] { -1, 1 }) Box(D, new Vector3(e * (w / 2 + .02f), vao / 2, 0), new Vector3(.16f, vao, .3f), post, false, .04f); at = cut[k].b; porta = true; }
            }
        }
    }

    /// Grade de proteção entre dois pontos da planta com altura (serve para escada).
    static void Corrimao(Transform R, Vector2 a, Vector2 b, float ha, float hb) {
        var ye = Mat(Yel, .5f); float L = Vector2.Distance(a, b); if (L < .1f) return; int n = Mathf.Max(1, Mathf.CeilToInt(L / 1.1f)); Vector3 P(float t, float up) { var q = Vector2.Lerp(a, b, t); return PL(q.x, q.y, Mathf.Lerp(ha, hb, t) + up); }
        foreach (float y in new[] { .55f, 1.05f }) Cyl(R, P(0, y), P(1, y), y > 1 ? .032f : .02f, ye); for (int i = 0; i <= n; i++) Cyl(R, P(i / (float)n, 0), P(i / (float)n, 1.05f), .025f, ye);
        var d = b - a; for (int i = 0; i < (ha == hb ? 1 : n); i++) { int m = ha == hb ? 1 : n; var g = new GameObject("Grade"); g.transform.SetParent(R, false); g.transform.localPosition = P((i + .5f) / m, .55f); g.transform.localRotation = Quaternion.Euler(0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0); g.AddComponent<BoxCollider>().size = new Vector3(L / m + .02f, 1.1f, .07f); Corpo(g); }
    }

    static void Escada(Transform R, Vector2 pe, Vector2 topo, float w) {
        var d = topo - pe; float run = d.magnitude; var u = d / run; var side = new Vector2(-u.y, u.x); var q = Quaternion.LookRotation(new Vector3(u.x, 0, u.y)); Material tread = Mat(new Color(.34f, .19f, .1f), .4f, null, .2f, 4), beam = Mat(new Color(.2f, .11f, .07f), .45f, null, .5f), haz = Mat(Yel, .4f, null, 0, 6); const int N = 18; float st = run / N, up = Alto / N;
        for (int i = 0; i < N; i++) { var m = pe + u * (i + .5f) * st; float y = up * (i + .8f); var t = Box(R, PL(m.x, m.y, y - .03f), new Vector3(w, .06f, st + .04f), tread, false, .01f).transform; t.localRotation = q; var e = pe + u * (i * st + .03f); Box(R, PL(e.x, e.y, y - .028f), new Vector3(w, .062f, .05f), haz, false, .004f, false).transform.localRotation = q; degraus.Add(new Block(PW(m.x, m.y, y - up / 2 - .05f), new Vector3(w, up + .1f, st + .02f), q.eulerAngles.y)); }
        foreach (int k in new[] { -1, 1 }) { var a = pe + side * k * (w / 2); var b = topo + side * k * (w / 2); Vector3 A = PL(a.x, a.y, -.02f), B = PL(b.x, b.y, Alto - .16f); var s = Box(R, (A + B) / 2, new Vector3(.08f, .3f, Vector3.Distance(A, B)), beam, false, .01f).transform; s.localRotation = Quaternion.LookRotation(B - A); var a2 = Vector2.Lerp(a, b, .1f); Corrimao(R, a2, b, Alto * .1f, Alto); }
        var mid = (pe + topo) / 2; float ang = Mathf.Atan2(Alto, run) * Mathf.Rad2Deg; var ramp = No(R, "Rampa", PL(mid.x, mid.y, Alto / 2), q * Quaternion.Euler(-ang, 0, 0)); var bc = ramp.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(w, .2f, Mathf.Sqrt(run * run + Alto * Alto)); bc.center = Vector3.down * .1f;
    }

    /// Tudo o que é da rua: lajes, passarela, escadas, praça, jardim, placas e luz.
    static void Obra(Transform R) {
        Material slab = Mat(new Color(.40f, .33f, .27f), .4f, null, 0, 1), deck = Mat(new Color(.36f, .2f, .11f), .5f, null, .25f, 3), beam = Mat(new Color(.2f, .11f, .07f), .45f, null, .5f), conc = Mat(new Color(.36f, .33f, .30f), .35f, null, 0, 1), haz = Mat(Yel, .4f, null, 0, 6), ye = Mat(Yel, .5f), green = Mat(new Color(.07f, .2f, .06f), .1f), dirt = Mat(new Color(.11f, .06f, .035f), .1f), paint = Mat(Yel * .8f, .35f), stone = Mat(new Color(.45f, .36f, .28f), .3f, null, 0, 1);
        for (int s = 8; s < 16; s++) Paredes(R, s);
        // lajes das salas de cima, com vigas aparentes e pés em cima da parede de baixo
        foreach (int s in new[] { 14, 15 }) { var b = Cerca(s); Box(R, PL(b.center.x, b.center.y, Alto - .15f), new Vector3(b.width, .3f, b.height), slab, true, .02f); int nx = Mathf.RoundToInt(b.width / 4); for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(b.xMin + .12f, b.xMax - .12f, i / (float)nx); Box(R, PL(x, b.center.y, Alto - .36f), new Vector3(.14f, .14f, b.height - .1f), beam, false); foreach (float y in new[] { b.yMin, b.yMax }) if (y < 47.9f) Box(R, PL(x, y, (WallH + Alto - .3f) / 2), new Vector3(.16f, Alto - .3f - WallH, .16f), beam, false); } }
        // passarela em octógono: oito tábuas com colisão, pilares e grade
        var ring = Part(R, Geo.Lathe(8, 7 / Mathf.Cos(.3927f), -.3f, 7 / Mathf.Cos(.3927f), 0, 9.5f / Mathf.Cos(.3927f), 0, 9.5f / Mathf.Cos(.3927f), -.3f, 7 / Mathf.Cos(.3927f), -.3f), PL(Praca.x, Praca.y, Alto), deck); ring.localRotation = Quaternion.Euler(0, 22.5f, 0);
        for (int i = 0; i < 8; i++) {
            float a = i * 45; var c = Pol(Praca.x, Praca.y, 8.25f, a); var g = No(R, "Passarela", PL(c.x, c.y, Alto - .15f), Vira(a)); g.gameObject.AddComponent<BoxCollider>().size = new Vector3(7.87f, .3f, 2.5f); foreach (float ap in new[] { 7.04f, 9.46f }) { var q = Pol(Praca.x, Praca.y, ap, a); var t = Box(R, PL(q.x, q.y, Alto - .2f), new Vector3(2 * ap * .4142f, .42f, .09f), beam, false, .01f).transform; t.localRotation = Vira(a); }
            var p = Pol(Praca.x, Praca.y, 9.5f / Mathf.Cos(.3927f) * .87f, a + 22.5f); Cyl(R, PL(p.x, p.y), PL(p.x, p.y, Alto - .3f), .17f, beam); Box(R, PL(p.x, p.y, .5f), new Vector3(.46f, 1, .46f), haz, false, .03f); var pc = No(R, "Pilar", PL(p.x, p.y, 2.1f), Quaternion.identity).gameObject; pc.AddComponent<BoxCollider>().size = new Vector3(.4f, 4.2f, .4f); Solid(pc);
            Vector2 n = Pol(0, 0, 1, a), tan = new Vector2(-n.y, n.x); Vector2 Q(float ap, float u) => Praca + n * ap + tan * u; Corrimao(R, Q(7.05f, -2.92f), Q(7.05f, 2.92f), Alto, Alto);
            float o0 = i == 6 || i == 0 || i == 7 ? -1.2f : i == 4 ? -.2f : i == 2 ? .3f : 9, o1 = i == 6 || i == 0 || i == 7 ? 1.2f : i == 4 ? 2.2f : 2.7f; if (o0 > 8) Corrimao(R, Q(9.45f, -3.91f), Q(9.45f, 3.91f), Alto, Alto); else { Corrimao(R, Q(9.45f, -3.91f), Q(9.45f, o0), Alto, Alto); Corrimao(R, Q(9.45f, o1), Q(9.45f, 3.91f), Alto, Alto); }
        }
        // pontes até as portas de cima
        Box(R, PL(20.25f, 24, Alto - .15f), new Vector3(.52f, .3f, 2.4f), deck); Box(R, PL(28.5f, 35.75f, Alto - .15f), new Vector3(2.4f, .3f, 2.52f), deck); foreach (float x in new[] { 27.34f, 29.66f }) Corrimao(R, V(x, 34.5f), V(x, 36.9f), Alto, Alto); foreach (float y in new[] { 22.76f, 25.24f }) Corrimao(R, V(20.05f, y), V(20.55f, y), Alto, Alto);
        Escada(R, V(30, 6.5f), V(30, 15.5f), 2.4f); Escada(R, V(48.5f, 25), V(39.5f, 25), 2.4f); Elevador.Make(R);
        // piso da praça e faixas das ruas
        var pr = Part(R, Geo.Lathe(8, 0, .012f, 6.9f / Mathf.Cos(.3927f), .012f, 6.9f / Mathf.Cos(.3927f), 0), PL(30, 25), stone, false); pr.localRotation = Quaternion.Euler(0, 22.5f, 0); for (int i = 0; i < 8; i++) foreach (float ap in new[] { 6.6f, 3.4f }) { var q = Pol(30, 25, ap, i * 45); Box(R, PL(q.x, q.y, .016f), new Vector3(2 * ap * .4142f + .05f, .01f, .12f), paint, false, .001f, false).transform.localRotation = Vira(i * 45); }
        void Faixa(float x0, float y0, float x1, float y1) { bool h = Mathf.Abs(x1 - x0) > Mathf.Abs(y1 - y0); float L = h ? x1 - x0 : y1 - y0; int n = Mathf.RoundToInt(L / 2.4f); for (int i = 0; i < n; i++) { float t = (i + .5f) / n; Box(R, PL(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), .002f), h ? new Vector3(1.2f, .008f, .13f) : new Vector3(.13f, .008f, 1.2f), Mat(new Color(.7f, .74f, .78f), .3f), false, .001f, false); } }
        Faixa(1, 31, 20, 31); Faixa(1, 17, 20, 17); Faixa(24, 7, 24, 15); Faixa(39, 5, 39, 15); Faixa(39, 31, 39, 47); Faixa(42, 22, 59, 22);
        // jardim da sala 14: canteiros, árvore e caminho até a porta
        Box(R, PL(46.5f, 14, .004f), new Vector3(9, .01f, 12), Mat(new Color(.13f, .17f, .08f), .15f), false, .002f, false); for (int i = 0; i < 8; i++) Box(R, PL(43 + i, 14, .012f), new Vector3(.72f, .014f, 1.7f), stone, false, .004f, false);
        foreach (var b in Canteiros) { Box(R, PL(b.x, b.y, .17f), new Vector3(2.5f, .34f, 1.1f), stone, true, .03f); solids.Add(new Bounds(PW(b.x, b.y, .17f), new Vector3(2.5f, .34f, 1.1f))); Box(R, PL(b.x, b.y, .345f), new Vector3(2.34f, .03f, .94f), dirt, false, .01f); }
        var tr = PL(49.4f, 9.3f); solids.Add(new Bounds(tr + Off(1) + Vector3.up * .3f, new Vector3(1.5f, .6f, 1.5f))); Box(R, tr + Vector3.up * .2f, new Vector3(1.5f, .4f, 1.5f), conc, true, .04f); Cyl(R, tr + Vector3.up * .3f, tr + new Vector3(.2f, 2.6f, 0), .14f, Mat(Wood * .7f, .1f)); var rnd = new System.Random(77); for (int k = 0; k < 7; k++) { float a = k * .9f, q = k == 0 ? 0 : .8f, u = .75f + (float)rnd.NextDouble() * .35f; Part(R, Geo.Lathe(10, 0, -u, u * .7f, -u * .7f, u, 0, u * .7f, u * .7f, 0, u), tr + new Vector3(.2f + Mathf.Cos(a) * q, 3.1f + (k == 0 ? .6f : (float)rnd.NextDouble() * .5f), Mathf.Sin(a) * q), green); }
        // placas penduradas nas ruas
        void Placa(float x, float y, float h, float olha, string top, string sub, float w) { var t = No(R, "Placa", PL(x, y, h), Vira(olha)); Box(t, Vector3.zero, new Vector3(w, .95f, .08f), Mat(Dark, .5f), false, .02f); foreach (int k in new[] { -1, 1 }) { Text(top, t, new Vector3(0, .17f, k * .05f), Quaternion.Euler(0, k < 0 ? 0 : 180, 0), .32f, new Color(1, .75f, .25f)); Text(sub, t, new Vector3(0, -.24f, k * .05f), Quaternion.Euler(0, k < 0 ? 0 : 180, 0), .19f, Color.white); Cyl(t, new Vector3(k * w * .42f, .45f, 0), new Vector3(k * w * .42f, HY - h, 0), .012f, Barra); } }
        Placa(17.8f, 31, 4.9f, 0, "RUA DO PUXADINHO", "9 Fominha   ·   11 Toca Fita", 4.6f); Placa(18.5f, 17, 4.9f, 180, "BECO DA GAMBIARRA", "9 Fominha   ·   10 Carona Torta", 4.8f); Placa(24.6f, 9, 4.9f, 270, "LARGO DA ENTREGA", "loja, central e caixas", 4.2f); Placa(39, 29.2f, 4.9f, 90, "BECO SEM SAÍDA", "12 Aulinha   ·   13 Comprei Sem Ver", 4); Placa(50.5f, 21.6f, 4.9f, 0, "RUA DE TRÁS", "13 Comprei Sem Ver   ·   14 Postinho", 5); Placa(39.2f, 12, 4.9f, 270, "JARDIM DO POSTINHO", "não pise na hortelã", 4.2f);
        Placa(30, 14.6f, 7.4f, 90, "SALAS DE CIMA", "<  15 Olho Mágico      16 Robô Palpiteiro  ^", 5.6f);
    }
    public static readonly Vector2[] Canteiros = { V(44, 10.4f), V(47, 11.2f), V(44, 17.6f), V(47.4f, 17.6f) };
}
