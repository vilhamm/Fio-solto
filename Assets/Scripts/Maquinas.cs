using System;
using System.Collections.Generic;
using UnityEngine;

/// Geradores e ventiladores que ficam onde o jogador quiser, e as caixas da área de entrega.
[Serializable] public class MachineSave { public int kind, lv; public float x, y, z, yaw; }

/// kind 1 gerador, 2 ventilador no gelo, 3 teleférico (só existe um).
public class Machine : Interactable {
    public int kind, lv, room = -1; public float yaw, eff, dist; public bool top; public float[] share = new float[World.Rooms * World.PerRoom]; public Renderer band; public GameObject wire; public Block body; public int uid; /// Na mão de alguém: não venta, não gera e não ocupa lugar.
    public bool away;
    public float Kw => kind == 1 && room >= 0 ? Sector.UnitKw[lv] * eff : 0;
    public bool CanBoost => kind == 1 && Game.I.Has(U.Maleta) && lv < Game.I.Lv(U.Reforco);
    bool Boost => CanBoost && Game.I.tool == 1; public int Mode => kind == 3 && Game.I.held.Count > 0 ? 2 : Boost ? 1 : 0; public TextMesh readout; public BoxCollider box;
    public int Cools { get { int n = 0; foreach (float s in share) if (s > 0) n++; return n; } }
    public override bool Ready => Game.I.carry == 0;
    public override string Prompt => kind == 3 ? Game.I.LiftPrompt : Boost ? "Reforçar o gerador para " + Sector.UnitKw[lv + 1] + " kW" : kind == 1 ? "Mudar o gerador de lugar  ·  " + Game.N1(Kw) + " kW, " + Game.Pct(eff) + (CanBoost ? "  ·  a maleta reforça" : "") : "Mudar o ventilador de lugar  ·  " + Game.Pct(eff) + ", " + Cools + (Cools == 1 ? " rack" : " racks");
    public override float Hold => Mode == 2 ? .3f : Boost ? .9f : .45f;
    public override void Use() { if (Mode == 2) { Game.I.LoadLift(this); return; } if (!Boost) { Game.I.Lift(this); return; } lv++; Show(); Game.I.Sound(330, .3f); Game.I.Say("Gerador reforçado: " + Game.N1(Kw) + " kW para a sala."); Game.I.Changed(); }
    public void Show() { if (kind == 1 && band) band.sharedMaterial = World.Mat(Color.black, .5f, Color.HSVToRGB(.5f - lv * .11f, .85f, 1) * 1.6f); }
}

/// O que aconteceria com a máquina neste lugar.
public class Spot {
    public bool ok, top; public string why = "", tip = ""; public Vector3 at; public float yaw, eff, dist, limA, limB, hot; public int kind, room = -1; public float[] share = new float[World.Rooms * World.PerRoom]; public List<Vector3> way; public List<(Rack r, float a, float b)> racks = new List<(Rack, float, float)>();
}

/// Caixa de papelão com uma compra, esperando ser aberta.
public class Parcel : Interactable {
    public U id; public int uid; public Vector3 home; public float wait; float t; bool landed;
    public override string Prompt => "Abrir: " + Up.All[id].name; public override float Hold => .45f; public override bool Chain => true; public override bool Ready => landed && Game.I.carry == 0;
    void Start() { Fall(); }
    void Update() { if (landed || Game.I.Frozen) return; if ((wait -= Time.deltaTime) > 0) return; t += Time.deltaTime; Fall(); }
    void Fall() { float h = 3 - 7 * t * t; if (h <= 0) { float u = t - .655f; h = Mathf.Max(0, 1.1f * u - 5 * u * u); if (u > .22f) { landed = true; h = 0; } else if (u < .03f && t > 0) Game.I.Sound(95, .12f, .25f); } transform.position = home + Vector3.up * h; }
    public void Land() { landed = true; transform.position = home; }
    public override void Use() => Game.I.Unpack(this);
}

public partial class Game {
    public const float Wind = 7.5f, BestAir = 3.25f; const float Cord = 16;
    public readonly List<Machine> machines = new List<Machine>(); public readonly float[] air = new float[World.Rooms * World.PerRoom], heat = new float[World.Rooms * World.PerRoom];
    public Machine moving; public Spot spot; int turn; GameObject ghost; int ghostKey; readonly List<Parcel> boxes = new List<Parcel>(); readonly int[] pend = new int[Up.Most];
    public static string N1(float v) => v.ToString(v >= 99.5f || Mathf.Abs(v - Mathf.Round(v)) < .05f ? "0" : "0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','); public static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";
    public static Vector3 SizeOf(int kind, bool top) => kind == 3 ? new Vector3(1.24f, 1.3f, .84f) : kind == 1 ? new Vector3(1.04f, .86f, .64f) : top ? new Vector3(.7f, .7f, .36f) : new Vector3(.7f, 1.14f, .56f);
    static Vector3 PanelAt(int s) => World.PanelAt(s);

    // ---------- vento e cabo de força ----------
    readonly float[] pull = new float[World.Rooms * World.PerRoom], ang = new float[World.Rooms * World.PerRoom];
    static float Cone(float a) => Mathf.Clamp01((70 - Mathf.Abs(a)) / 40);
    /// Quanto do vento chega em cada rack sem contar a direção: cai com a distância e quase some atrás de parede.
    void Reach(Vector3 at, bool top) {
        var eye = at + Vector3.up * (top ? .36f : .8f); for (int i = 0; i < racks.Count; i++) {
            pull[i] = 0; var r = racks[i]; var to = r.transform.position + r.Out * .75f; to.y = eye.y; var d = to - eye; float len = d.magnitude; if (len > 14 || Mathf.Abs(r.transform.position.y - at.y) > 3) continue; ang[i] = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float w = Mathf.Exp(-len / 5) * (top ? .8f : 1); if (len > .05f && World.Tapa(eye, to, d / len, len)) w *= .13f; pull[i] = w;
        }
    }
    float Blow(float yaw, float[] into) { float sum = 0; for (int i = 0; i < pull.Length; i++) { float s = pull[i] > 0 ? pull[i] * Cone(Mathf.DeltaAngle(yaw, ang[i])) : 0; if (s < .05f) s = 0; sum += s; if (into != null) into[i] = s; } return sum; }
    public int Gens(int s, Machine but = null) { int n = 0; foreach (var m in machines) if (m.kind == 1 && m.room == s && m != but && !m.away) n++; return n; }
    static float HeatOf(Vector3 at, Rack r) { if (Mathf.Abs(r.transform.position.y - at.y) > 2) return 0; var c = r.transform.position - r.Out * .45f; float d = new Vector2(c.x - at.x, c.z - at.z).magnitude; return 8 * Mathf.Clamp01((2.6f - d) / 1.8f); }

    /// Mede um lugar: vale ou não vale, eficiência, racks e dica do que melhora.
    public Spot Try(int kind, int lv, Vector3 at, float yaw, bool top) {
        var s = new Spot { kind = kind, at = at, yaw = yaw, top = top }; s.ok = Free(s);
        if (kind == 2) {
            Reach(at, top); float sum = Blow(yaw, s.share); s.eff = Mathf.Min(1, sum / BestAir); float best = sum; int step = 0; for (int k = 1; k <= 12; k++) foreach (int q in new[] { k, -k }) { float v = Blow(yaw + q * 15, null); if (v > best * 1.06f + .02f) { best = v; step = q; } }
            s.tip = s.eff > .9f ? "Lugar excelente." : step != 0 ? "Gire " + Mathf.Abs(step) + (Mathf.Abs(step) == 1 ? " toque" : " toques") + " da roda para " + (step > 0 ? "baixo" : "cima") + ": " + Pct(Mathf.Min(1, best / BestAir)) + "." : s.eff > .6f ? "Melhor direção deste ponto." : s.eff > .05f ? "Rende mais na boca do corredor, virado para dentro." : "O vento não chega em nenhum rack daqui.";
            for (int i = 0; i < racks.Count; i++) if (s.share[i] > 0) s.racks.Add((racks[i], racks[i].TargetWith(air[i], heat[i]), racks[i].TargetWith(air[i] + s.share[i], heat[i])));
            s.racks.Sort((a, b) => s.share[b.r.index].CompareTo(s.share[a.r.index]));
        } else if (kind == 3) {
            s.eff = 1; s.dist = MeshLength(at); s.hot = LiftMax; for (int i = 0; i < racks.Count; i++) { float h = LiftHeat(at, racks[i], LiftMax); if (h > 1 && sectors[racks[i].sector].open) s.racks.Add((racks[i], racks[i].TargetWith(air[i], heat[i]), racks[i].TargetWith(air[i], heat[i] + h))); } s.racks.Sort((a, b) => (b.b - b.a).CompareTo(a.b - a.a));
            s.tip = s.racks.Count == 0 ? "Longe dos racks: não esquenta ninguém, mas a viagem é maior." : "Cheio, o motor esquenta " + (s.racks.Count == 1 ? "1 rack" : s.racks.Count + " racks") + " por perto.";
        } else {
            float bd = Cord; for (int r = 0; r < World.Rooms; r++) if (Gens(r, moving) < 4) { float d = World.Walk(at, PanelAt(r)); if (d < bd) { bd = d; s.room = r; } }
            if (s.room < 0) { if (s.ok) s.why = "Nenhum quadro com tomada livre a " + Cord + " m daqui."; s.ok = false; s.tip = "Leve para perto do quadro de luz de uma sala."; }
            else {
                s.dist = bd; s.eff = Mathf.Clamp(1 - .04f * (bd - 4), .4f, 1); s.limA = sectors[s.room].Limit; s.limB = s.limA + Sector.UnitKw[lv] * s.eff; s.way = World.Path(at, PanelAt(s.room));
                for (int i = 0; i < racks.Count; i++) { float h = HeatOf(at, racks[i]); if (h > .4f) { s.racks.Add((racks[i], racks[i].TargetWith(air[i], heat[i]), racks[i].TargetWith(air[i], heat[i] + h))); s.hot = Mathf.Max(s.hot, h); } }
                s.tip = s.hot > 1 ? "O motor esquenta os racks ao lado. Afaste um pouco." : s.eff > .95f ? "Lugar excelente: cabo curto e longe dos racks." : "Mais perto do quadro, menos perda no cabo.";
            }
        }
        return s;
    }
    bool Free(Spot s) {
        var size = SizeOf(s.kind, s.top); var rot = Quaternion.Euler(0, s.yaw, 0); float piso = World.Chao(s.at + Vector3.up * .2f); if (World.Novo8(s.at)) { if (World.Lift(s.at) >= 0) { s.why = "No elevador não dá."; return false; } if (piso > .02f && piso < World.Alto - .02f) { s.why = "Na escada não dá."; return false; } if (s.kind == 3 && World.TemLaje(s.at)) { s.why = "O teleférico precisa de céu livre até o trilho."; return false; } }
        if (s.kind != 2 && s.at.y > piso + .1f || s.kind == 3 && piso > 1) { s.why = s.kind == 3 ? "O teleférico só fica no chão." : "Gerador só fica no chão."; return false; } if (s.at.y > piso + 2.7f) { s.why = "Alto demais."; return false; }
        foreach (var h in World.piles) if (!h.single && h.k > .08f && Mathf.Abs(h.at.y - s.at.y) < 2 && new Vector2(s.at.x - h.at.x, s.at.z - h.at.z).magnitude < h.R + .3f) { s.why = "Em cima do monte de cabos não dá."; return false; }
        if (World.InDelivery(s.at, .3f)) { s.why = "Aqui é a área de entrega. Leve para uma sala."; return false; }
        if (!s.top) foreach (var r in racks) { if ((r.transform.position - s.at).sqrMagnitude > 9) continue; var l = r.transform.InverseTransformPoint(s.at); if (Mathf.Abs(l.x) < 1.05f && l.z < .1f && l.z > -.85f) { s.why = "Assim tapa as portas do rack " + r.Letter + "."; return false; } }
        if (Physics.CheckBox(s.at + Vector3.up * (size.y / 2 + .05f), new Vector3(size.x / 2 - .02f, size.y / 2 - .03f, size.z / 2 - .02f), rot, Player.Mask, QueryTriggerInteraction.Ignore)) { s.why = "Não cabe aqui: tem coisa no caminho."; return false; } return true;
    }
    /// Soma o vento e o calor de todas as máquinas em cada rack.
    void Blowing() { Array.Clear(air, 0, air.Length); Array.Clear(heat, 0, heat.Length); foreach (var m in machines) { if (m.away) continue; for (int i = 0; i < air.Length; i++) { if (m.kind == 2) air[i] += m.share[i]; else if (m.kind == 3) heat[i] += LiftHeat(m.transform.position, racks[i], liftHot); else heat[i] += HeatOf(m.transform.position, racks[i]); } } }

    // ---------- carregar, mirar e pôr ----------
    public void Lift(Machine m) { if (m.away) return; if (m.kind == 3 && OnLift > 0) { Buzz("Tem cabo viajando no teleférico. Espere descer para mudar de lugar."); return; } moving = m; m.away = true; carry = m.kind; turn = 0; m.gameObject.SetActive(false); Stir(m.transform.position); if (m.wire) m.wire.SetActive(false); Physics.SyncTransforms(); Blowing(); Sound(300, .1f); Say("[E] põe no lugar. [Q] volta para onde estava. [X] guarda no inventário."); Changed(); }
    public void CancelCarry() {
        if (carry == 0) return; if (moving) { moving.away = false; moving.gameObject.SetActive(true); Stir(moving.transform.position); if (moving.wire) moving.wire.SetActive(true); moving = null; carry = 0; Physics.SyncTransforms(); Blowing(); Say("Voltou para onde estava."); Changed(); }
        else { if (carry < 3) data.bag.Add(carry * 10 + carryLv); carry = carryLv = 0; Say("De volta ao inventário. Tecla [I] abre."); } HideGhost();
    }
    public void Spin(int steps) { turn += steps; Sound(620, .03f, .12f); }
    void HideGhost() { spot = null; if (ghost) ghost.SetActive(false); }
    Rack RackOver(Vector3 p) { foreach (var r in racks) { if ((r.transform.position - p).sqrMagnitude > 12) continue; var l = r.transform.InverseTransformPoint(p); if (Mathf.Abs(l.x) < .85f && l.z > -.12f && l.z < .95f) return r; } return null; }
    /// O holograma segue a mira: chão, móveis ou o alto de um rack.
    public void Aim(Transform cam) {
        if (carry == 0) { if (spot != null) HideGhost(); return; }
        float len = 6.5f; bool top = false; Vector3 at; var body = player.transform.position; if (Physics.Raycast(cam.position, cam.forward, out var h, len, Player.Mask, QueryTriggerInteraction.Ignore)) {
            var over = RackOver(h.point - h.normal * .06f); if (over && h.point.y > over.transform.position.y + 1.7f && carry == 2) { top = true; var l = over.transform.InverseTransformPoint(h.point); at = over.transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, -.42f, .42f), 2.5f, .3f)); }
            else { at = h.normal.y > .7f ? h.point : h.point + new Vector3(h.normal.x, 0, h.normal.z) * .52f; if (h.normal.y <= .7f) at = Under(at); }
        } else at = Under(cam.position + cam.forward * len);
        if (!top) { var d = at - body; d.y = 0; if (d.magnitude < 1.1f) { var f = player.transform.forward; at = Under(body + f * 1.1f + Vector3.up); } }
        float yaw = Mathf.Round(player.transform.eulerAngles.y / 15) * 15 + turn * 15; spot = Try(carry, HandLv, at, yaw, top);
        int key = carry * 4 + (top ? 1 : 0); if (!ghost || key != ghostKey) { if (ghost) Destroy(ghost); ghost = new GameObject("Holograma"); ghost.transform.SetParent(World.Root, false); World.Model(ghost.transform, carry, top); foreach (var t in ghost.GetComponentsInChildren<TextMesh>()) Destroy(t.gameObject); foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ghostKey = key; }
        ghost.SetActive(true); ghost.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var mat = World.Guide(spot.ok ? spot.eff > .6f ? new Color(.06f, .75f, .3f) : new Color(1f, .5f, .04f) : new Color(1f, .07f, .04f), true); foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
    }
    static Vector3 Under(Vector3 p) => Physics.Raycast(p + Vector3.up * .05f, Vector3.down, out var h, 14, Player.Mask, QueryTriggerInteraction.Ignore) ? h.point : new Vector3(p.x, 0, p.z);
    public bool Place() {
        var s = spot; if (carry == 0 || s == null) return false; if (!s.ok) { Buzz(s.why); return false; }
        if (Guest) { Ask('m', w => { W3(w, s.at); w.Write(s.yaw); w.Write(s.top); }); return true; }
        int lv = HandLv; if (moving) { machines.Remove(moving); if (moving.wire) Destroy(moving.wire); Destroy(moving.gameObject); moving = null; } carry = carryLv = 0; HideGhost(); var m = Install(s, lv); Sound(260, .18f); Sound(520, .2f);
        Say(m.kind == 3 ? "Teleférico montado: os trilhos chegam em " + OpenCount + (OpenCount == 1 ? " sala." : " salas.") : m.kind == 1 ? "Gerador ligado na " + World.Room[m.room] + ": " + N1(m.Kw) + " kW, " + Pct(m.eff) + "." : m.Cools == 0 ? "Ventilador ligado, mas não refresca nenhum rack daqui." : "Ventilador a " + Pct(m.eff) + ": refresca " + m.Cools + (m.Cools == 1 ? " rack." : " racks.")); Changed(); return true;
    }
    /// Acorda os cabos perto de uma máquina que chegou ou saiu.
    void Stir(Vector3 at) { foreach (var c in cables) if (c.loose && !c.tied && c.Over(at)) c.Wake(); }
    Machine Install(Spot s, int lv) {
        var g = new GameObject(s.kind == 1 ? "Gerador" : s.kind == 2 ? "Ventilador" : "Teleferico"); g.transform.SetParent(World.Root, false); g.transform.SetPositionAndRotation(s.at, Quaternion.Euler(0, s.yaw, 0)); var size = SizeOf(s.kind, s.top);
        var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.center = Vector3.up * size.y / 2; b.size = size + Vector3.one * .1f; var c = new GameObject("Corpo") { layer = 10 }; c.transform.SetParent(g.transform, false); var bc = c.AddComponent<BoxCollider>(); bc.center = Vector3.up * size.y / 2; bc.size = size;
        var m = g.AddComponent<Machine>(); m.uid = ++uids; m.box = b; m.kind = s.kind; m.lv = lv; m.top = s.top; m.yaw = s.yaw; m.eff = s.eff; m.room = s.room; m.dist = s.dist; m.share = s.share; m.band = World.Model(g.transform, s.kind, s.top); m.Show(); if (s.kind == 1 && s.room >= 0) m.wire = World.Cord(s.way, s.at, PanelAt(s.room)); if (s.kind == 3) m.readout = g.transform.Find("Mostrador").GetComponent<TextMesh>(); machines.Add(m); Physics.SyncTransforms(); m.body = new Block(bc); Stir(s.at); Blowing(); return m;
    }
    /// Escolhe sozinho um lugar bom na sala. Serve para progressos antigos.
    public Machine AutoPlace(int kind, int room, int lv = 0) {
        var a = World.RoomAt(room); a.y = World.Novo(room) ? World.Piso(room) : 0; Spot best = null; void Test(float x, float z, float yaw, bool top) => Test2(a + new Vector3(x, top ? 2.5f : 0, z), yaw, top); void Test2(Vector3 p, float yaw, bool top) { var s = Try(kind, lv, p, yaw, top); if (!s.ok || kind == 1 && s.room != room) return; float busy = 0; if (kind == 2) for (int i = 0; i < air.Length; i++) busy += Mathf.Min(s.share[i], air[i]) * .35f; if (kind == 2 && World.Novo(room)) { busy = -s.eff * .3f * BestAir; for (int i = 0; i < air.Length; i++) busy -= Mathf.Min(s.share[i], Mathf.Max(0, .5f - air[i])); } float v = kind == 1 ? s.eff - s.hot * .1f : kind == 2 && World.Novo(room) ? -busy : s.eff - busy / BestAir; if (best == null || v > (kind == 1 ? best.eff - best.hot * .1f : best.limA)) { best = s; if (kind == 2) best.limA = v; } }
        if (World.Novo(room)) { if (kind == 1) { var q = PanelAt(room); for (int i = 0; i < 48; i++) { var p = q + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * (.8f + i / 12 * .8f); if (World.Inside(room, p)) Test2(p, 90, false); } } else { foreach (var (x, z, yaw) in World.FanSpots(room)) Test(x, z, yaw, false); if (best == null || room != 12) for (int i = 0; i < World.PerRoom; i++) { var r = racks[room * World.PerRoom + i].transform; Test2(r.TransformPoint(0, 2.5f, .3f), r.eulerAngles.y + 180, true); } } }
        else if (kind == 1) foreach (var q in new[] { new Vector2(5.95f, .95f), new Vector2(5.95f, 4.35f), new Vector2(5.95f, 5.6f), new Vector2(4.6f, .75f), new Vector2(3.4f, .75f) }) Test(q.x, q.y, 90, false);
        else { foreach (var (x, z, yaw) in World.FanSpots(room)) Test(x, z, yaw, false); for (int i = 0; i < World.PerRoom; i++) { var at = World.RackAt(room, i, out float yw); Test(at.x + (yw < 0 ? -.3f : .3f), at.z, yw + 180, true); } }
        return best == null ? null : Install(best, lv);
    }
    /// Progresso de antes: aparelhos presos no rack e no quadro viram máquinas soltas em bons lugares.
    void Migrate() {
        int fans = 2 * Lv(U.Ar); foreach (var s in sectors) { int n = 0; for (int i = 0; i < World.PerRoom && s.index * World.PerRoom + i < data.racks.Count; i++) if (data.racks[s.index * World.PerRoom + i].ac) n++; for (int k = 0; k < (n + 2) / 3 && fans > 0; k++) if (AutoPlace(2, s.index)) fans--; if (s.index < data.sectors.Count) for (int k = 1; k < data.sectors[s.index].units.Count; k++) if (!AutoPlace(1, s.index, data.sectors[s.index].units[k])) data.bag.Add(10 + data.sectors[s.index].units[k]); } data.acStock = fans;
    }
    void LoadMachines() {
        if (data.fmt < 2) data.won = false; // jogo zerado no galpão velho continua no bairro novo
        int moved = 0, kept = 0, leste = 0; if (data.fmt == 0) Migrate(); else foreach (var q in data.machines) { if (data.fmt < 4 && q.x > World.HX + .3f) { if (q.kind < 3) data.bag.Add(q.kind * 10 + q.lv); leste++; continue; } float alto = q.y > 4 ? q.y - World.Alto : q.y; var s = Try(q.kind, q.lv, new Vector3(q.x, q.y, q.z), q.yaw, q.kind == 2 && alto > 2.4f && alto < 2.6f); int rm = data.fmt < 3 && q.kind < 3 ? RoomIn(s.at) : -1; if (rm >= 0 && World.ShapeOf(rm) != 0 && (!s.ok || q.kind == 2 && s.eff < .3f)) { if (AutoPlace(q.kind, rm, q.lv)) moved++; else { data.bag.Add(q.kind * 10 + q.lv); kept++; } } else if (q.kind == 1 && s.room < 0) data.bag.Add(10 + q.lv); else if (q.kind != 3 || Has(U.Teleferico) && !Cableway) Install(s, q.lv); }
        if (data.fmt < 3) { if (moved + kept > 0) Note("Salas reformadas: " + (moved > 0 ? moved + (moved == 1 ? " máquina mudou" : " máquinas mudaram") + " de lugar" : "") + (moved > 0 && kept > 0 ? " e " : "") + (kept > 0 ? kept + (kept == 1 ? " foi" : " foram") + " para o inventário, tecla [I]" : "") + "."); if (Has(U.Teleferico)) Note("O teleférico agora é um só. Está no inventário, tecla [I]."); } if (leste > 0) Note("O bairro novo foi reconstruído: " + leste + (leste == 1 ? " máquina de lá voltou" : " máquinas de lá voltaram") + " para o inventário, tecla [I]."); data.fmt = 4;
    }
    static int RoomIn(Vector3 p) { for (int s = 0; s < World.Rooms; s++) if (Inside(s, p)) return s; return -1; }

    // ---------- entrega ----------
    static readonly HashSet<U> Now = new HashSet<U> { U.Par, U.Olho, U.Croche, U.Bracada, U.Sinal, U.Embalo, U.Capricho, U.Mutirao, U.Novela, U.Fiado, U.Torre, U.Zap, U.Festa, U.Radio, U.Frete, U.Tirolesa, U.Estilingue, U.Drone, U.Paredao, U.Carta, U.Choque, U.Estagiario, U.Empilhadeira, U.Cardapio, U.Horta, U.Gambiarra, U.Lamparina };
    /// Conhecimento e combinado valem na hora. Objeto vem de entrega.
    public static bool Boxed(U id) => !Now.Contains(id) && id != U.Caixa && id != U.Ar;
    public int Bought(U u) => data.up[(int)u]; public int Waiting(U u) => pend[(int)u];
    void Pending() { Array.Clear(pend, 0, pend.Length); foreach (int p in data.parcels) pend[p]++; }
    public int InYard => data.parcels.Count + data.unitStock + data.acStock;
    void Stack(bool drop) {
        for (int i = boxes.Count; i < data.parcels.Count; i++) { var p = World.MakeParcel((U)data.parcels[i], FreeSlot()); p.uid = ++uids; boxes.Add(p); if (!drop) p.Land(); else { int air0 = 0; foreach (var b in boxes) if (b != p && !b.Ready) air0++; p.wait = .15f + Mathf.Min(air0, 6) * .25f; } }
    }
    int FreeSlot() { for (int s = 0; ; s++) { var h = World.ParcelAt(s); if (!boxes.Exists(b => (b.home - h).sqrMagnitude < .01f)) return s; } }
    public void Unpack(Parcel p) {
        int i = boxes.IndexOf(p); if (i < 0) return; boxes.RemoveAt(i); data.parcels.RemoveAt(i); Pending(); Destroy(p.gameObject); p.gameObject.SetActive(false); foreach (var b in boxes) if (Mathf.Abs(b.home.x - p.home.x) < .1f && Mathf.Abs(b.home.z - p.home.z) < .1f && b.home.y > p.home.y) { b.home += Vector3.down * World.BoxH; b.Land(); }
        var u = Up.All[p.id]; if (p.id == U.Grafite || p.id == U.Velcro) Refill(); Score(4, 4); Sound(210, .12f); Sound(880, .25f); Say(p.id == U.Teleferico && InBag(3) > 0 ? "Teleférico no inventário: tecla [I] para montar onde quiser." : u.name + ": " + u.fx(Lv(p.id)) + "."); Changed();
    }
    void Horn() { Sound(415, .28f, .28f); Sound(523, .28f, .28f); }

    // ---------- desenho no mundo ----------
    void MachineGuides() {
        var aim = player.target as Machine; if (spot != null) { if (spot.kind == 2) Breeze(spot.at, spot.yaw, spot.top, spot.share, spot.ok); else if (spot.kind == 3) MeshGuide(spot); else if (spot.way != null) Lead(spot); } else if (aim && aim.kind == 2) Breeze(aim.transform.position, aim.yaw, aim.top, aim.share, true);
    }
    void Breeze(Vector3 at, float yaw, bool top, float[] share, bool ok) {
        var c = ok ? new Color(.75f, 1.35f, 1.5f) : new Color(1.2f, .2f, .12f); var eye = at + Vector3.up * (top ? .36f : .8f); var f = Quaternion.Euler(0, yaw, 0); float off = Time.time * 1.6f % .8f;
        foreach (int a in new[] { -30, 0, 30 }) for (float d = .6f + off; d < 4.2f; d += .8f) { var q = Quaternion.Euler(0, yaw + a, 0); if (used < 200) { var p = eye + q * Vector3.forward * d + Vector3.down * (top ? d * .22f : 0); var z = new Vector3(.34f, 1, .52f) * (1 - d * .1f); var face = player.cam.transform.position - p; var dir = q * Vector3.forward; if (Vector3.Cross(face, dir).sqrMagnitude > .01f) q = Quaternion.LookRotation(dir, face); Mark(Arrow, p, q, z * 1.4f, World.Guide(new Color(.01f, .05f, .09f, .75f))); Mark(Arrow, p, q, z, World.Guide(c, false, 1)); } }
        for (int i = 0; i < share.Length; i++) if (share[i] > 0) { var r = racks[i]; var p = r.transform.position + r.Out * .06f; float w = share[i] / .75f; Mark(Geo.Box(new Vector3(1.5f, .05f, .03f), .008f), p + Vector3.up * 2.2f, r.transform.rotation, new Vector3(Mathf.Clamp(w, .12f, 1), 1, 1), World.Guide(c, false, 1)); }
    }
    void Lead(Spot s) { var c = s.ok ? s.eff > .6f ? new Color(.4f, 1.6f, .7f) : new Color(1.6f, .9f, .15f) : new Color(1.6f, .2f, .12f); float off = Time.time * 1.2f % .45f; for (int k = 0; k < s.way.Count - 1; k++) { var d = s.way[k + 1] - s.way[k]; float L = d.magnitude; if (L < .05f) continue; var rot = Quaternion.LookRotation(d / L); for (float q = off; q < L; q += .45f) if (used < 200) Mark(Geo.Box(new Vector3(.05f, .02f, .24f), .004f), s.way[k] + d / L * q + Vector3.up * .02f, rot, new Vector3(1.6f, 1, 1), World.Guide(c * .8f, false, 1)); } }
}

public static partial class World {
    public const float BoxH = .52f; public static readonly Rect Drop = new Rect(8.6f, -21.1f, 6.6f, 3.2f), Drop2 = new Rect(-7.4f, -22, 4.6f, 3.2f);
    public static bool InDelivery(Vector3 p, float m) { var d = Drop; if (p.x > World.HX) { p.x -= World.OX; d = Drop2; } return (p.y < 1 || d == Drop) && p.x > d.x - m && p.x < d.xMax + m && p.z > d.y - m && p.z < d.yMax + m; }
    public static Vector3 ParcelAt(int s) => new Vector3(9.15f + s % 9 % 3 * .98f, s / 9 * BoxH, -18.5f - s % 9 / 3 * .95f);
    /// Distância andando, em metros.
    public static float Walk(Vector3 a, Vector3 b) { int c = Free(At(a)), goal = Free(At(b)); int v = Field(goal)[c]; return v == ushort.MaxValue ? 999 : v * .05f; }
    static Material blades;
    /// Modelos: gerador de quadro amarelo e ventilador de tambor em cima do isopor de gelo.
    public static Renderer Model(Transform t, int kind, bool top) {
        fix = false; Material dk = Plain(Dark, .5f), ye = Plain(Yel, .55f), me = Plain(new Color(.6f, .62f, .65f), .7f, null, .85f), red = Plain(new Color(.62f, .06f, .04f), .65f);
        if (kind == 1) {
            foreach (int x in new[] { -1, 1 }) { foreach (int z in new[] { -1, 1 }) { Cyl(t, new Vector3(x * .48f, .08f, z * .27f), new Vector3(x * .48f, .76f, z * .27f), .022f, ye); Part(t, Geo.Cyl(.045f, .06f, .01f), new Vector3(x * .4f, .03f, z * .24f), dk); } foreach (float y in new[] { .1f, .78f }) { Cyl(t, new Vector3(x * .48f, y, -.27f), new Vector3(x * .48f, y, .27f), .022f, ye); Cyl(t, new Vector3(-.48f, y, x * .27f), new Vector3(.48f, y, x * .27f), .022f, ye); } }
            Part(t, Geo.Box(new Vector3(.42f, .36f, .42f), .05f), new Vector3(-.2f, .31f, 0), dk); for (int k = 0; k < 6; k++) Part(t, Geo.Box(new Vector3(.44f, .014f, .44f), .004f), new Vector3(-.2f, .2f + k * .045f, 0), me); var al = Part(t, Geo.Cyl(.17f, .4f, .03f), new Vector3(.22f, .3f, 0), me); al.localRotation = Quaternion.Euler(0, 0, 90); Part(t, Geo.Lathe(20, 0, 0, .13f, 0, .15f, .03f, .15f, .05f, .05f, .06f, 0, .06f), new Vector3(-.43f, .3f, 0), red).localRotation = Quaternion.Euler(0, 0, 90);
            var tk = Part(t, Geo.Box(new Vector3(.84f, .2f, .44f), .08f), new Vector3(0, .65f, 0), red); Part(t, Geo.Cyl(.045f, .04f, .01f), new Vector3(-.2f, .765f, 0), dk); Cyl(t, new Vector3(-.3f, .42f, .24f), new Vector3(.05f, .47f, .25f), .05f, me);
            Part(t, Geo.Box(new Vector3(.4f, .24f, .05f), .015f), new Vector3(.2f, .32f, -.24f), dk); foreach (int k in new[] { -1, 1 }) Part(t, Geo.Cyl(.035f, .03f, .006f), new Vector3(.2f + k * .09f, .27f, -.27f), me).localRotation = Quaternion.Euler(90, 0, 0); var b = Part(t, Geo.Box(new Vector3(.3f, .035f, .02f), .006f), new Vector3(.2f, .39f, -.268f), dk).GetComponent<Renderer>(); Text("ROMÃO 3000", t, new Vector3(0, .66f, -.226f), Quaternion.identity, .085f, new Color(1, .85f, .4f)); return b;
        }
        if (kind == 3) return Winch(t, dk, ye, me, red);
        float y0 = .02f; if (!top) { var iso = Plain(new Color(.86f, .87f, .86f), .2f); Part(t, Geo.Box(new Vector3(.68f, .34f, .54f), .04f), new Vector3(0, .17f, 0), iso); Part(t, Geo.Box(new Vector3(.7f, .1f, .56f), .03f), new Vector3(0, .39f, 0), iso); Part(t, Geo.Box(new Vector3(.69f, .06f, .55f), .01f), new Vector3(0, .27f, 0), Plain(new Color(.05f, .35f, .6f), .4f)); Text("GELO", t, new Vector3(0, .14f, -.275f), Quaternion.identity, .12f, new Color(.1f, .4f, .7f)); y0 = .46f; }
        var hub = new Vector3(0, y0 + .35f, 0); var drum = Part(t, Geo.Lathe(32, .29f, -.13f, .325f, -.15f, .335f, -.12f, .335f, .12f, .325f, .15f, .29f, .13f, .29f, -.13f), hub, Plain(new Color(.07f, .34f, .42f), .6f)); drum.localRotation = Quaternion.Euler(90, 0, 0); foreach (int x in new[] { -1, 1 }) { Cyl(t, new Vector3(x * .22f, y0, -.14f), new Vector3(x * .22f, y0, .14f), .018f, dk); Cyl(t, new Vector3(x * .22f, y0, 0), hub + new Vector3(x * .25f, -.2f, 0), .018f, dk); }
        foreach (int z in new[] { -1, 1 }) { foreach (float r in new[] { .1f, .19f, .275f }) Part(t, Geo.Lathe(28, r - .005f, -.004f, r + .005f, -.004f, r + .005f, .004f, r - .005f, .004f, r - .005f, -.004f), hub + Vector3.forward * (z * .135f), me, false).localRotation = Quaternion.Euler(90, 0, 0); for (int k = 0; k < 4; k++) { float a = k * .7854f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * .29f; Cyl(t, hub + Vector3.forward * (z * .135f) - d, hub + Vector3.forward * (z * .135f) + d, .004f, me); } }
        if (!blades) { blades = new Material(Resources.Load<Shader>("FioFan")); blades.SetColor("_Color", new Color(.75f, .8f, .82f)); blades.SetFloat("_Spin", 16); Psx.Dress(blades, "FioFan"); } foreach (int z in new[] { 0, 1 }) Part(t, Geo.Fan(.57f), hub + Vector3.forward * (z == 0 ? -.02f : .02f), blades, false).localRotation = Quaternion.Euler(0, z * 180, 0); Part(t, Geo.Cyl(.06f, .16f, .02f), hub, red).localRotation = Quaternion.Euler(90, 0, 0); return null;
    }
    /// Cabo preto do gerador até o quadro da sala.
    public static GameObject Cord(List<Vector3> way, Vector3 from, Vector3 panel) {
        var l = new List<Vector3> { from + Vector3.up * .25f }; for (int i = 1; i < way.Count - 1; i++) l.Add(new Vector3(way[i].x, way[i].y - .025f, way[i].z)); if (way.Count < 3) l.Add(Vector3.Lerp(from, panel, .5f) + Vector3.up * .035f); var w = PanelIn(panel); l.Add(panel + w * .35f + Vector3.up * .035f); l.Add(panel + w * .56f + Vector3.up * .22f); l.Add(panel + w * .62f + Vector3.up * .8f);
        var fine = new List<Vector3>(); for (int i = 0; i < l.Count - 1; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(l[i], l[i + 1]) / .3f)); for (int k = 0; k < n; k++) { var p = Vector3.Lerp(l[i], l[i + 1], k / (float)n); if (i > 0 && i < l.Count - 3) { float a = (i * 7 + k) * .9f; p += new Vector3(Mathf.Sin(a) * .03f, 0, Mathf.Cos(a * 1.3f) * .03f); } fine.Add(p); } } fine.Add(l[l.Count - 1]); for (int r = 0; r < 2; r++) for (int i = 1; i < fine.Count - 1; i++) fine[i] = (fine[i - 1] + fine[i] * 2 + fine[i + 1]) / 4;
        var tube = new Geo.Tube(.022f, 7); tube.Set(fine, fine.Count); fix = false; return Part(Root, tube.mesh, Vector3.zero, Plain(new Color(.03f, .03f, .034f), .45f)).gameObject;
    }
    public static Parcel MakeParcel(U id, int slot) {
        fix = false; var u = Up.All[id]; var rnd = new System.Random((int)id * 31 + slot); var p = Trigger<Parcel>(Root, ParcelAt(slot), new Vector3(.8f, BoxH, .74f)); p.GetComponent<BoxCollider>().center = Vector3.up * BoxH / 2; p.id = id; p.home = ParcelAt(slot); var t = new GameObject("Modelo").transform; t.SetParent(p.transform, false); t.localRotation = Quaternion.Euler(0, 180 + rnd.Next(-7, 8), 0);
        var paper = Plain(new Color(.45f, .30f, .165f) * (.9f + rnd.Next(20) * .01f), .12f); Part(t, Geo.Box(new Vector3(.72f, BoxH - .01f, .64f), .018f), Vector3.up * BoxH / 2, paper); Part(t, Geo.Box(new Vector3(.1f, BoxH, .65f), .003f), Vector3.up * BoxH / 2, Plain(new Color(.62f, .47f, .27f), .55f));
        Part(t, Geo.Box(new Vector3(.62f, .27f, .006f), .002f), new Vector3(0, .27f, -.326f), Plain(new Color(.88f, .85f, .76f), .15f)); Text(Wrap(u.name), t, new Vector3(0, .29f, -.331f), Quaternion.identity, .072f, new Color(.08f, .07f, .06f)); Text("DONA CIDA  ·  ENTREGA", t, new Vector3(0, .165f, -.331f), Quaternion.identity, .032f, new Color(.6f, .12f, .05f)); Text(Wrap(u.name), t, new Vector3(0, BoxH + .003f, 0), Quaternion.Euler(90, 0, 0), .075f, new Color(.1f, .06f, .03f)); return p;
    }
    static string Wrap(string s) { int m = s.Length / 2, best = -1; if (s.Length > 12) for (int i = 0; i < s.Length; i++) if (s[i] == ' ' && (best < 0 || Mathf.Abs(i - m) < Mathf.Abs(best - m))) best = i; return (best < 0 ? s : s.Substring(0, best) + "\n" + s.Substring(best + 1)).ToUpper(); }
}
