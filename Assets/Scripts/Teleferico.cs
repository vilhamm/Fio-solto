using System.Collections.Generic;
using UnityEngine;

/// Teleférico: uma máquina só, que o jogador põe onde quiser. Os trilhos se refazem a partir dela até cada sala aberta.
public partial class Game {
    public const float LiftMax = 20, LiftReach = 13; public float liftHot; float liftT; string meshKey = ""; GameObject mesh; bool liftAim;
    public Machine Cableway => machines.Find(m => m.kind == 3 && !m.away);
    public int LiftRoom => 6 * (Lv(U.Teleferico) + Lv(U.Cesto));
    /// Quantas pontas estão no trilho agora.
    public int OnLift { get { if (!Guest) return Rider.all.Count; int n = 0; foreach (var h in hooks.Values) if (h.t) n++; return n; } }
    int OpenCount { get { int n = 0; foreach (var s in sectors) if (s.open) n++; return n; } }
    public string LiftPrompt { get { string now = OnLift + " de " + LiftRoom + " pontas"; return held.Count > 0 ? "Pôr " + Pontas(held.Count) + " no teleférico  ·  " + now : "Mudar o teleférico de lugar  ·  " + now; } }
    static string Pontas(int n) => n + (n == 1 ? " ponta" : " pontas");

    // ---------- calor do motor ----------
    /// O motor esquenta com a carga; perto dele o rack sofre mais, a 13 metros já não sente.
    public static float LiftHeat(Vector3 at, Rack r, float hot) { var c = r.transform.position; if (Mathf.Abs(c.y - at.y) > 2) return 0; float d = new Vector2(c.x - at.x, c.z - at.z).magnitude; return hot * .9f * Mathf.Clamp01(1 - d / LiftReach); }
    void TickLift(float dt) {
        var m = Cableway; int n = OnLift; string key = m ? m.uid + "|" + m.transform.position + "|" + OpenRooms() : ""; if (key != meshKey || m && !mesh) { meshKey = key; if (mesh) Destroy(mesh); mesh = m ? World.Mesh(Segments(m.transform.position), Mouth(m.transform.position), sectors) : null; }
        if (!Guest) { float want = m ? Mathf.Min(LiftMax, .55f * n) : 0; liftHot = Mathf.MoveTowards(liftHot, want, dt * (want > liftHot ? 1.2f : .45f)); }
        if ((liftT -= dt) <= 0 && (liftHot > 0 || liftT > -1)) { liftT = .5f; Blowing(); if (liftHot <= 0) liftT = -2; } if (liftHot > 0 && liftT < -1) liftT = 0;
        if (!m) { liftAim = false; return; }
        string s = n + "/" + LiftRoom; if (m.readout.text != s) m.readout.text = s; m.band.sharedMaterial = World.Mat(Color.black, .5f, HeatC(20 + Mathf.Round(liftHot * 2) / 2 * 1.5f) * 1.7f);
        var eye = player.cam.transform; var ray = new Ray(eye.position, eye.forward); liftAim = carry == 0 && m.box.Raycast(ray, out var h, 14) && !(Physics.Raycast(ray, out var w, 14, Player.Mask, QueryTriggerInteraction.Ignore) && w.distance < h.distance - .15f);
    }

    // ---------- malha ----------
    static Vector3 Mouth(Vector3 at) => at + Vector3.up * 1.2f;
    /// Onde a ponta cai: o piso livre na entrada da sala.
    public static Vector3 DropAt(int s) => World.GanchoAt(s);
    static List<Vector3> Track(Vector3 at, int room) { var d = DropAt(room); d.y = World.TrackY(d); return World.Rail(Mouth(at), d); }
    /// Trechos de trilho, sem repetir os que várias salas dividem.
    List<(Vector3 a, Vector3 b)> Segments(Vector3 at) {
        var map = new Dictionary<string, (Vector3 a, Vector3 b)>(); foreach (var s in sectors) { if (!s.open) continue; var l = Track(at, s.index); for (int i = 1; i < l.Count - 1; i++) { Vector3 a = l[i], b = l[i + 1]; if ((a - b).sqrMagnitude < .01f) continue; bool x = Mathf.Abs(a.x - b.x) > Mathf.Abs(a.z - b.z); if (x ? a.x > b.x : a.z > b.z) (a, b) = (b, a); string k = Mathf.Abs(a.y - b.y) > .1f ? "rampa" : (x ? "x" + a.z.ToString("0.0") : "z" + a.x.ToString("0.0")) + "|" + a.y.ToString("0"); if (map.TryGetValue(k, out var o)) map[k] = (Vector3.Min(o.a, a), Vector3.Max(o.b, b)); else map[k] = (a, b); } }
        return new List<(Vector3, Vector3)>(map.Values);
    }
    float MeshLength(Vector3 at) { float n = 0; foreach (var (a, b) in Segments(at)) n += Vector3.Distance(a, b); return n; }
    /// Prévia dos trilhos enquanto escolhe o lugar.
    void MeshGuide(Spot s) {
        var c = s.ok ? new Color(.4f, 1.6f, .7f) : new Color(1.6f, .2f, .12f); var up = Mouth(s.at); Stripe(up, new Vector3(up.x, World.TrackY(up), up.z), c); foreach (var (a, b) in Segments(s.at)) Stripe(a, b, c); foreach (var q in sectors) if (q.open) { var d = DropAt(q.index); Stripe(d + Vector3.up * .05f, new Vector3(d.x, World.TrackY(d), d.z), c * .5f); }
        foreach (var (r, a, b) in s.racks) Mark(Geo.Box(new Vector3(1.5f, .05f, .03f), .008f), r.transform.position + r.Out * .06f + Vector3.up * 2.2f, r.transform.rotation, new Vector3(Mathf.Clamp((b - a) / 14, .1f, 1), 1, 1), World.Guide(new Color(1.7f, .45f, .08f), false, 1));
    }
    void Stripe(Vector3 a, Vector3 b, Color c) { var d = b - a; if (used >= 200 || d.sqrMagnitude < .001f) return; Mark(Geo.Box(new Vector3(.07f, .07f, 1), .01f), (a + b) / 2, Quaternion.LookRotation(d), new Vector3(1, 1, d.magnitude), World.Guide(c * .7f, false, 1)); }

    // ---------- viagem ----------
    public void LoadLift(Machine m) {
        int room = LiftRoom - Rider.all.Count, n = 0; if (room <= 0) { Buzz("O teleférico está cheio: " + LiftRoom + " de " + LiftRoom + ". Espere descer."); return; }
        while (held.Count > 0 && n < room) {
            var p = held[held.Count - 1]; held.Remove(p); p.held = false; p.riding = true; int s = p.cable.sector; var g = MakeHook(p.target.rack).gameObject; var rd = g.AddComponent<Rider>(); rd.plug = p; rd.wait = n * .4f; rd.path = Track(m.transform.position, s);
            var d = DropAt(s) + new Vector3(Random.Range(-1.2f, 1.2f), .9f, Random.Range(-.9f, .9f)); rd.path[rd.path.Count - 1] = DropAt(s) + Vector3.up * 2.6f; rd.path.Add(d); g.transform.position = rd.path[0]; n++;
        }
        Sound(240, .3f); Say(Pontas(n) + " subindo." + (Has(U.Zeca) ? " O Zeca liga cada uma." : " Elas caem no chão da sala certa.") + (held.Count > 0 ? " Não coube mais." : ""));
    }
    /// Chegou: solta a ponta no chão da sala. Só o Zeca sabe que ela já pode ser ligada.
    public void Arrive(Plug p) { p.riding = false; p.parked = true; p.cable.Wake(); }

    // ---------- ficha de quem olha para ele ----------
    void LiftCard() {
        var m = Cableway; if (!liftAim || !m || Paused) return; int n = OnLift, max = LiftRoom; var hot = new List<(float h, int s)>(); foreach (var s in sectors) if (s.open) { float h = 0; for (int i = 0; i < World.PerRoom; i++) h = Mathf.Max(h, LiftHeat(m.transform.position, racks[s.index * World.PerRoom + i], liftHot)); if (h >= .5f) hot.Add((h, s.index)); } hot.Sort((a, b) => b.h.CompareTo(a.h));
        int rows = Mathf.Min(3, hot.Count); var r = new Rect(W / 2 + 150, H / 2 - 210, 400, 236 + rows * 32); Sheet(r, "cartolina", 1, .6f); Ico(new Rect(r.x + 10, r.y + 6, 76, 76), (int)U.Teleferico); T(new Rect(r.x + 92, r.y + 10, 296, 38), "Teleférico", 31, Tinta, TextAnchor.MiddleLeft, 2); T(new Rect(r.x + 92, r.y + 46, 296, 30), n == 0 ? "vazio, pronto para carregar" : n >= max ? "cheio, espere descer" : "cabem mais " + (max - n), 23, n >= max ? Verm : Verde, TextAnchor.MiddleLeft, 3);
        T(new Rect(r.x + 24, r.y + 84, 220, 34), "Pontas no fio", 24, Tinta, TextAnchor.MiddleLeft, 1); T(new Rect(r.x + 190, r.y + 80, 186, 42), n + " de " + max, 36, n >= max ? Verm : Tinta, TextAnchor.MiddleRight, 2); Bar(new Rect(r.x + 24, r.y + 124, r.width - 48, 16), n / (float)Mathf.Max(1, max), n >= max ? Verm : Azul, Hx(0x7a5a18, .45f));
        float t = 28 + liftHot * 2.2f; T(new Rect(r.x + 24, r.y + 146, 220, 34), "Motor", 24, Tinta, TextAnchor.MiddleLeft, 1); T(new Rect(r.x + 190, r.y + 144, 186, 38), Mathf.RoundToInt(t) + "°", 32, Color.Lerp(HeatC(20 + liftHot * 1.5f), Tinta, .25f), TextAnchor.MiddleRight, 2); Bar(new Rect(r.x + 24, r.y + 184, r.width - 48, 12), liftHot / LiftMax, HeatC(20 + liftHot * 1.5f), Hx(0x7a5a18, .45f));
        if (rows == 0) T(new Rect(r.x + 24, r.y + 200, r.width - 48, 30), "Não está esquentando nenhuma sala.", 21, Apag, TextAnchor.MiddleLeft, 3); for (int i = 0; i < rows; i++) { T(new Rect(r.x + 24, r.y + 202 + i * 32, 250, 30), "Esquenta " + World.Room[hot[i].s], 22, Tinta, TextAnchor.MiddleLeft, 0); T(new Rect(r.x + 240, r.y + 202 + i * 32, 136, 30), "até +" + N1(hot[i].h) + "°", 22, Verm, TextAnchor.MiddleRight, 1); }
    }
}

public static partial class World {
    /// O teleférico: motor e tambor de um lado, funil do outro, mastro com roldana atrás.
    static Renderer Winch(Transform t, Material dk, Material ye, Material me, Material red) {
        Part(t, Geo.Box(new Vector3(1.2f, .12f, .8f), .02f), new Vector3(0, .06f, 0), dk); Part(t, Geo.Box(new Vector3(.5f, .5f, .6f), .04f), new Vector3(-.33f, .37f, 0), ye); for (int k = 0; k < 6; k++) Part(t, Geo.Box(new Vector3(.52f, .016f, .5f), .004f), new Vector3(-.33f, .24f + k * .05f, 0), dk);
        var drum = Part(t, Geo.Lathe(20, 0, -.24f, .2f, -.24f, .2f, -.2f, .13f, -.18f, .13f, .18f, .2f, .2f, .2f, .24f, 0, .24f), new Vector3(-.33f, .83f, 0), red); drum.localRotation = Quaternion.Euler(90, 0, 0);
        Part(t, Geo.Lathe(4, .3f, 0, .3f, .3f, .5f, .62f, .47f, .62f, .27f, .32f), new Vector3(.27f, .5f, 0), ye).localRotation = Quaternion.Euler(0, 45, 0); Part(t, Geo.Box(new Vector3(.42f, .4f, .42f), .02f), new Vector3(.27f, .32f, 0), dk);
        foreach (int s in new[] { -1, 1 }) Cyl(t, new Vector3(s * .1f, .1f, .34f), new Vector3(s * .1f, 2.5f, .34f), .03f, me); Cyl(t, new Vector3(-.16f, 2.5f, .34f), new Vector3(.16f, 2.5f, .34f), .03f, me); var wheel = Part(t, Geo.Lathe(18, 0, -.03f, .17f, -.03f, .13f, 0, .17f, .03f, 0, .03f), new Vector3(0, 2.4f, .17f), red); wheel.localRotation = Quaternion.Euler(0, 0, 90); Cyl(t, new Vector3(-.33f, .95f, .1f), new Vector3(0, 2.4f, .17f), .01f, dk);
        Part(t, Geo.Box(new Vector3(.52f, .2f, .03f), .008f), new Vector3(-.33f, .46f, -.31f), dk); var n = Text("0/6", t, new Vector3(-.33f, .46f, -.33f), Quaternion.identity, .15f, new Color(1, .75f, .25f)); n.name = "Mostrador"; Text("TELEFÉRICO", t, new Vector3(.27f, .34f, -.215f), Quaternion.identity, .07f, Color.white);
        return Part(t, Geo.Box(new Vector3(.52f, .04f, .02f), .006f), new Vector3(-.33f, .6f, -.305f), dk).GetComponent<Renderer>();
    }
    /// Trilhos presos no teto, roldana e alvo no piso de cada sala. Tudo vira duas malhas só.
    public static GameObject Mesh(List<(Vector3 a, Vector3 b)> way, Vector3 mouth, List<Sector> rooms) {
        fix = false; var g = new GameObject("Malha do teleférico"); g.transform.SetParent(Root, false); var G = g.transform; Material pm = Plain(new Color(.6f, .62f, .65f), .7f, null, .8f), ye = Plain(Yel, .55f); float y = TrackY(mouth);
        Cyl(G, mouth, new Vector3(mouth.x, y, mouth.z), .02f, pm); void Hang(Vector3 p) => Cyl(G, p, new Vector3(p.x, HY, p.z), .014f, pm);
        foreach (var (a, b) in way) { var d = b - a; float L = d.magnitude; var side = Vector3.Cross(d / L, Vector3.up) * .07f; foreach (int s in new[] { -1, 1 }) { var t = Part(G, Geo.Box(new Vector3(.035f, .06f, 1), .004f), (a + b) / 2 + side * s, pm); t.localRotation = Quaternion.LookRotation(d); t.localScale = new Vector3(1, 1, L + .14f); } int n = Mathf.Max(1, Mathf.RoundToInt(L / 5)); for (int k = 0; k <= n; k++) { var p = Vector3.Lerp(a, b, k / (float)n); Hang(p); Part(G, Geo.Box(new Vector3(.2f, .03f, .2f), .004f), p + Vector3.up * .04f, ye); } }
        foreach (var s in rooms) if (s.open) { var d = Game.DropAt(s.index); y = TrackY(d); Cyl(G, new Vector3(d.x, y, d.z), new Vector3(d.x, d.y + 3.1f, d.z), .012f, pm); Part(G, Geo.Lathe(20, 0, -.05f, .2f, -.05f, .15f, 0, .2f, .05f, 0, .05f), new Vector3(d.x, y - .1f, d.z), ye); Part(G, Geo.Lathe(16, .1f, .3f, .34f, 0, .32f, 0, .08f, .29f), new Vector3(d.x, d.y + 2.85f, d.z), ye); Part(G, Geo.Lathe(28, 1.02f, 0, 1.02f, .012f, 1.14f, .012f, 1.14f, 0), new Vector3(d.x, d.y + .012f, d.z), ye, false); }
        foreach (var mat in new[] { pm, ye }) { var l = new List<CombineInstance>(); foreach (var f in g.GetComponentsInChildren<MeshFilter>()) if (f.transform.parent == G && f.GetComponent<Renderer>().sharedMaterial == mat) { l.Add(new CombineInstance { mesh = f.sharedMesh, transform = G.worldToLocalMatrix * f.transform.localToWorldMatrix }); Object.Destroy(f.gameObject); } var one = new UnityEngine.Mesh { name = "malha", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; one.CombineMeshes(l.ToArray()); var o = Part(new GameObject("Fundida").transform, one, Vector3.zero, mat); o.parent.SetParent(G, false); }
        return g;
    }
}
