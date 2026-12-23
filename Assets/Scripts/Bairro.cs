using System.Collections.Generic;
using UnityEngine;

/// O portão entre o galpão velho e o bairro novo. Sobe sozinho quando a primeira sala de lá abre e não desce mais.
public class Portao : MonoBehaviour {
    public const float Meia = 2.3f, Vao = 3.9f; public static bool Aberto; static Portao I; GameObject trava; Transform cortina; float k = 1, born;
    public static void Make(Transform R) { Aberto = false; I = new GameObject("Portao").AddComponent<Portao>(); I.transform.SetParent(R, false); I.transform.localPosition = new Vector3(World.HX + .15f, 0, World.Street); I.born = Time.time; I.trava = World.Gate(I.transform, out I.cortina); }
    /// Acompanha a sala 9: quem entra com o jogo adiantado já encontra o portão em cima.
    public static void Sync(bool open) { if (!I || open == Aberto) return; Aberto = open; I.trava.SetActive(!open); World.Harden(); bool now = Time.time - I.born < 3; if (now) I.k = open ? .02f : 1; else if (open) Game.I.Sound(70, 1.6f, .5f); }
    void Update() { float to = Aberto ? .02f : 1; if (k != to) k = Mathf.MoveTowards(k, to, Time.deltaTime * .3f); if (cortina.localScale.y != k) cortina.localScale = new Vector3(1, k, 1); }
}

/// O que só existe no segundo galpão: portão, praça do pastel, morro e manchas.
public static partial class World {
    static readonly Vector2[] Spots2 = { new Vector2(-2.8f, -17.2f), new Vector2(12.5f, -12.4f), new Vector2(-10.6f, -7.6f), new Vector2(10.4f, -7.4f), new Vector2(2.2f, -7.6f), new Vector2(-.4f, 1.4f), new Vector2(-9.6f, 7.2f), new Vector2(9.4f, 6.4f), new Vector2(24, 8), new Vector2(-24.5f, 6.6f), new Vector2(-23.4f, -7.4f), new Vector2(23.6f, -7.5f), new Vector2(-10.4f, 13.6f), new Vector2(10.6f, 13.4f), new Vector2(-23.4f, 13.8f), new Vector2(23.5f, 13.6f), new Vector2(-2.3f, 14.4f), new Vector2(-22.6f, -17.4f), new Vector2(21.5f, -17.2f), new Vector2(1.2f, -21) };
    /// Casas acesas para tantas ligações: as primeiras 480 acendem o morro velho, as outras o morro novo.
    public static int Lit(int n) { const int old = 480, hill = 200; int all = Game.I.cables.Count; return n <= old || all <= old ? Mathf.Min(n, old) * hill / old : hill + (n - old) * (houses.Count - hill) / (all - old); }

    // meio do vão entre os galpões, e onde os trilhos fazem a curva de cada lado
    static bool East(Vector3 p) => p.x > HX + .15f; static float Bend(bool east) => east ? 36.8f : 23.5f;
    /// Próximo ponto de quem anda pelo teto: em linha reta no mesmo galpão, pela rua do meio e pelo portão quando troca.
    public static Vector3 Via(Vector3 a, Vector3 b) { bool e = East(a); if (e == East(b)) return b; bool on = Mathf.Abs(a.z - Street) < .05f && Mathf.Abs(a.x - HX - .15f) < 6.8f; return new Vector3(Bend(on ? !e : e), a.y, Street); }
    /// Caminho do gancho: sobe do funil, corre pelos trilhos e desce em frente ao rack.
    public static List<Vector3> Rail(Vector3 m, Vector3 to, float y) {
        var l = new List<Vector3> { m, new Vector3(m.x, y, m.z) }; if (East(m) != East(to)) { float a = Bend(East(m)); l.Add(new Vector3(a, y, m.z)); l.Add(new Vector3(a, y, Street)); l.Add(new Vector3(to.x, y, Street)); } else l.Add(new Vector3(to.x, y, m.z));
        l.Add(new Vector3(to.x, y, to.z)); l.Add(to); return l;
    }

    public static GameObject Gate(Transform P, out Transform curtain) {
        Material dk = Mat(Dark, .5f), haz = Mat(Yel, .4f, null, 0, 6), bar = Mat(new Color(.20f, .24f, .28f), .5f, null, .6f), slat = Mat(new Color(.36f, .40f, .44f), .45f, null, .5f, 5); float w = Portao.Meia * 2; fix = true;
        Box(P, new Vector3(0, -.1f, 0), new Vector3(.32f, .2f, w), Mat(new Color(.30f, .295f, .285f), .55f, null, 0, 1), true, .001f); Box(P, new Vector3(0, .004f, 0), new Vector3(.5f, .014f, w), haz, false, .002f, false);
        Box(P, new Vector3(0, 4.4f, 0), new Vector3(.42f, 1, w + .3f), dk, true, .03f); foreach (int s in new[] { -1, 1 }) Box(P, new Vector3(0, 1.95f, s * (Portao.Meia - .05f)), new Vector3(.36f, 3.9f, .12f), haz, false);
        for (int k = -7; k <= 7; k++) if (k < -1 || k > 1) Cyl(P, new Vector3(0, 4.9f, k * .31f), new Vector3(0, 6.1f, k * .31f), .018f, bar);
        for (int e = 0; e < 2; e++) { var q = Quaternion.Euler(0, e == 0 ? 90 : -90, 0); float x = e == 0 ? -.225f : .225f; Text(e == 0 ? "BAIRRO NOVO" : "GALPÃO VELHO", P, new Vector3(x, 4.56f, 0), q, .46f, new Color(1, .75f, .25f)); Text(e == 0 ? "salas 9 a 16" : "salas 1 a 8", P, new Vector3(x, 4.14f, 0), q, .2f, Color.white); }
        fix = false; curtain = new GameObject("Cortina").transform; curtain.SetParent(P, false); curtain.localPosition = Vector3.up * Portao.Vao; Part(curtain, Geo.Box(new Vector3(.08f, Portao.Vao, w - .1f), .01f), Vector3.down * Portao.Vao / 2, slat); Part(curtain, Geo.Box(new Vector3(.12f, .3f, w - .1f), .01f), Vector3.down * (Portao.Vao - .15f), haz);
        Text("FECHADO POR ENQUANTO", curtain, new Vector3(-.055f, -1.55f, 0), Quaternion.Euler(0, 90, 0), .3f, Color.white); Text("abre com " + Sector.Need[8] + " ligações", curtain, new Vector3(-.055f, -2.0f, 0), Quaternion.Euler(0, 90, 0), .24f, new Color(1, .75f, .25f));
        var t = new GameObject("Trava"); t.transform.SetParent(P, false); t.transform.localPosition = Vector3.up * 3.05f; t.AddComponent<BoxCollider>().size = new Vector3(.3f, 6.1f, w); fix = true; return t;
    }

    /// Pátio do bairro novo: kombi do pastel, orelhão, bancos, árvore e o poste cheio de gato.
    static void Yard2(Game g, Transform R0) {
        var R = Patio(R0); void Sol(Vector3 c, Vector3 z) => solids.Add(new Bounds(R.position + c, z)); Desk(R);
        Material rub = Mat(new Color(.02f, .02f, .022f), .2f), chrome = Mat(new Color(.75f, .77f, .8f), .85f, null, .95f), glass = Mat(new Color(.012f, .018f, .025f), .95f), cream = Mat(new Color(.78f, .72f, .58f), .7f), tom = Mat(new Color(.62f, .1f, .05f), .72f), wood = Mat(Wood, .35f, null, 0, 4), iron = Mat(Dark, .5f, null, .5f), conc = Mat(new Color(.33f, .31f, .29f), .3f, null, 0, 1), leaf = Mat(new Color(.06f, .2f, .07f), .15f);
        // kombi do pastel, com a janela de balcão virada para a alameda
        var K = new GameObject("Kombi").transform; K.SetParent(R, false); K.localPosition = new Vector3(-13.2f, 0, -12.6f); Sol(new Vector3(-13.2f, 1.1f, -12.6f), new Vector3(4.7f, 2.2f, 2));
        Box(K, new Vector3(0, .8f, 0), new Vector3(4.6f, .9f, 1.9f), tom, true, .16f); Box(K, new Vector3(0, 1.62f, 0), new Vector3(4.45f, .95f, 1.8f), cream, true, .2f); Box(K, new Vector3(0, 1.22f, 0), new Vector3(4.64f, .06f, 1.94f), chrome, false, .02f); foreach (int s in new[] { -1, 1 }) Box(K, new Vector3(s * 2.32f, .48f, 0), new Vector3(.12f, .16f, 1.8f), chrome, false, .04f);
        foreach (float x in new[] { -1.45f, 1.45f }) foreach (int s in new[] { -1, 1 }) { Part(K, Geo.Lathe(24, 0, -.1f, .2f, -.1f, .34f, -.08f, .36f, 0, .34f, .08f, .2f, .1f, 0, .1f), new Vector3(x, .36f, s * .88f), rub).localRotation = Quaternion.Euler(90, 0, 0); Part(K, Geo.Lathe(18, 0, -.05f, .17f, -.02f, .17f, .02f, 0, .05f), new Vector3(x, .36f, s * .98f), chrome).localRotation = Quaternion.Euler(90, 0, 0); }
        Box(K, new Vector3(2.2f, 1.7f, 0), new Vector3(.08f, .55f, 1.5f), glass, false, .03f); foreach (int s in new[] { -1, 1 }) Part(K, Geo.Cyl(.13f, .06f, .02f), new Vector3(2.32f, .85f, s * .62f), Mat(new Color(.9f, .9f, .85f), .9f, new Color(1.6f, 1.3f, .8f))).localRotation = Quaternion.Euler(0, 0, 90);
        Box(K, new Vector3(-.35f, 1.66f, .9f), new Vector3(2.6f, .72f, .04f), Mat(new Color(.5f, .38f, .2f), .3f, new Color(1.1f, .75f, .35f)), false, .02f); Box(K, new Vector3(-.35f, 1.28f, 1.08f), new Vector3(2.7f, .05f, .42f), wood, false); var aw = Box(K, new Vector3(-.35f, 2.22f, 1.3f), new Vector3(2.8f, .04f, .95f), tom, false).transform; aw.localRotation = Quaternion.Euler(14, 0, 0); foreach (int s in new[] { -1, 1 }) Cyl(K, new Vector3(-.35f + s * 1.3f, 1.3f, 1.25f), new Vector3(-.35f + s * 1.3f, 2.12f, 1.7f), .012f, chrome);
        for (int k = 0; k < 5; k++) Box(K, new Vector3(-1.35f + k * .28f, 1.35f, 1.1f), new Vector3(.2f, .07f, .13f), Mat(new Color(.75f, .45f, .12f), .35f), false, .025f, false); foreach (float x in new[] { .45f, .6f }) Cyl(K, new Vector3(x, 1.3f, 1.12f), new Vector3(x, 1.5f, 1.12f), .035f, Mat(x < .5f ? new Color(.7f, .05f, .03f) : new Color(.85f, .6f, .05f), .5f));
        Text("PASTEL DO GATO", K, new Vector3(-.35f, .92f, .96f), Quaternion.Euler(0, 180, 0), .3f, new Color(1, .85f, .5f)); Text("fiado só com sinal", K, new Vector3(-.35f, .62f, .96f), Quaternion.Euler(0, 180, 0), .16f, Color.white);
        // orelhão
        var o = new Vector3(-21.5f, 0, -14.6f); Sol(o + Vector3.up, new Vector3(.9f, 2.2f, .9f)); Cyl(R, o, o + Vector3.up * 1.5f, .05f, iron); var ear = Mat(new Color(.95f, .42f, .04f), .6f); Part(R, Geo.Lathe(26, 0, .62f, .2f, .59f, .38f, .48f, .5f, .28f, .54f, 0, .5f, 0, .46f, .26f, .34f, .44f, .18f, .54f, 0, .57f), o + new Vector3(0, 1.62f, .1f), ear); Box(R, o + new Vector3(0, 1.5f, -.05f), new Vector3(.3f, .42f, .16f), Mat(new Color(.08f, .2f, .5f), .5f), true, .03f); Cyl(R, o + new Vector3(-.2f, 1.42f, .06f), o + new Vector3(-.2f, 1.62f, .06f), .03f, rub);
        // bancos e árvore no canteiro
        foreach (float x in new[] { -26.6f, -24f }) { Sol(new Vector3(x, .3f, -14.9f), new Vector3(1.8f, .6f, .6f)); for (int k = 0; k < 4; k++) Box(R, new Vector3(x, .46f, -15.1f + k * .13f), new Vector3(1.8f, .04f, .1f), wood, k == 1, .01f); foreach (int s in new[] { -1, 1 }) Box(R, new Vector3(x + s * .7f, .22f, -14.9f), new Vector3(.12f, .44f, .5f), conc, false); }
        var tr = new Vector3(-25.3f, 0, -12); Sol(tr + Vector3.up * .3f, new Vector3(2, .6f, 2)); Box(R, tr + Vector3.up * .2f, new Vector3(2, .4f, 2), conc, true, .04f); Cyl(R, tr + Vector3.up * .3f, tr + new Vector3(.2f, 2.6f, 0), .14f, Mat(Wood * .7f, .1f)); var rnd = new System.Random(77); for (int k = 0; k < 7; k++) { float a = k * .9f, q = k == 0 ? 0 : .8f, u = .75f + (float)rnd.NextDouble() * .35f; Part(R, Geo.Lathe(10, 0, -u, u * .7f, -u * .7f, u, 0, u * .7f, u * .7f, 0, u), tr + new Vector3(.2f + Mathf.Cos(a) * q, 3.1f + (k == 0 ? .6f : (float)rnd.NextDouble() * .5f), Mathf.Sin(a) * q), leaf); }
        // poste com o ninho de fios
        var po = new Vector3(24.5f, 0, -13.4f); Sol(po + Vector3.up * 3, new Vector3(.5f, 6, .5f)); var pole = Cyl(R, po, po + Vector3.up * 7.4f, .15f, conc); var pc = pole.gameObject.AddComponent<CapsuleCollider>(); pc.radius = .17f; pc.height = 7.4f; foreach (float y in new[] { 5.9f, 6.7f }) { Box(R, po + Vector3.up * y, new Vector3(2.2f, .12f, .12f), wood, false); for (int k = -2; k < 3; k++) if (k != 0) Part(R, Geo.Cyl(.05f, .14f, .02f), po + new Vector3(k * .48f, y + .13f, 0), Mat(new Color(.5f, .55f, .5f), .8f)); }
        Part(R, Geo.Cyl(.32f, .9f, .04f), po + new Vector3(.1f, 4.9f, -.45f), Mat(Steel, .5f, null, .6f)); Text("NÃO MEXE,\nTÁ FUNCIONANDO", R, po + new Vector3(0, 1.75f, -.2f), Quaternion.identity, .13f, Yel); Box(R, po + new Vector3(0, 1.75f, -.17f), new Vector3(1.3f, .42f, .02f), iron, false, .004f);
        for (int n = 0; n < 9; n++) { var l = new List<Vector3>(); float ph = n * 1.7f; Vector3 a = po + new Vector3((n % 5 - 2) * .45f, n % 2 == 0 ? 6 : 6.8f, 0), b = n < 4 ? a : new Vector3(29.9f, 6.2f + n * .3f, -10 - n * .6f); for (int k = 0; k < 40; k++) { float t = k / 39f; l.Add(n < 4 ? po + new Vector3(Mathf.Cos(ph + t * 25) * (.35f + .2f * Mathf.Sin(t * 9)), 5.6f + .4f * Mathf.Sin(t * 14 + ph), Mathf.Sin(ph + t * 25) * .35f) : Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * (.4f + n * .08f)); } var tb = new Geo.Tube(.022f, 5); tb.Set(l, l.Count); Part(R, tb.mesh, Vector3.zero, Mat(n % 3 == 0 ? new Color(.3f, .05f, .03f) : new Color(.03f, .035f, .045f), .4f), false); }
        // caixas e tambores, para o canto não ficar vazio
        for (int k = 0; k < 4; k++) { var p = new Vector3(28.6f - k % 2 * .75f, 0, -5.4f + k / 2 * .8f); Part(R, Geo.Lathe(20, 0, 0, .3f, 0, .32f, .02f, .3f, .05f, .3f, .3f, .32f, .32f, .3f, .34f, .3f, .9f, .31f, .93f, 0, .9f), p, Mat(k == 2 ? new Color(.7f, .45f, .05f) : new Color(.1f, .32f, .2f), .5f, null, .4f)).gameObject.AddComponent<CapsuleCollider>().radius = .32f; Sol(p + Vector3.up * .47f, new Vector3(.64f, .94f, .64f)); }
    }

    /// Morro do bairro novo: continua o velho para leste, com janelas próprias que acendem depois das 480.
    static void Hill2(Transform R) {
        var ground = Mat(new Color(.035f, .05f, .06f), .05f); var rnd = new System.Random(15); float F() => (float)rnd.NextDouble(); var spots = new List<Vector3>();
        for (int r = 0; r < 6; r++) { // o chão velho acaba em x = 85 do mundo
            Box(R, new Vector3(120 - OX, -4 + r * 2.7f, 39 + r * 7), new Vector3(70, 8, 9), ground, false, .02f, false); float p = 5.6f + r * .8f;
            for (float x = 8 * p + p + .8f - OX; x < 38 + r * 7; x += p) { float px = x + F() * 1.5f, z = 35.5f + r * 7 + F(), y = r * 2.7f, w = 3.6f + F() * 1.4f, h = 4.2f + F() * 1.4f; Color hc = Color.HSVToRGB(F() < .6f ? .02f + F() * .1f : F(), .5f, .28f + F() * .2f);
                Box(R, new Vector3(px, y + h / 2, z), new Vector3(w, h, 3), Mat(hc, .1f, hc * .035f, 0, 2), false, .02f, false); Box(R, new Vector3(px, y + h + .08f, z), new Vector3(w + .3f, .16f, 3.3f), Mat(new Color(.13f, .1f, .1f), .1f), false, .02f, false); if (F() < .5f) Cyl(R, new Vector3(px + 1, y + h, z), new Vector3(px + 1, y + h + 1.1f, z), .45f, Mat(new Color(.08f, .2f, .4f), .3f));
                for (int k = 0; k < 4; k++) spots.Add(new Vector3(px + (k % 2 * 2 - 1) * w * .24f, y + h - 1.05f - k / 2 * 1.45f, z - 1.53f)); } }
        for (int i = spots.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
        spots.Sort((a, b) => (Mathf.Abs(a.x) + a.z * .3f).CompareTo(Mathf.Abs(b.x) + b.z * .3f)); fix = false; for (int i = 0; i < Mathf.Min(200, spots.Count); i++) houses.Add(Box(R, spots[i], new Vector3(.95f, .85f, .06f), Mat(new Color(.03f, .04f, .06f), .7f), false, .01f, false).GetComponent<Renderer>()); fix = true;
        for (int i = 0; i < 12; i++) Box(R, new Vector3(-20 + i * 6.5f, 2.6f + i % 5 * 2.7f, 34.3f + i % 5 * 7), Vector3.one * .22f, Mat(Color.black, .2f, new Color(4, 2f, .7f)), false, .05f, false);
    }
}
