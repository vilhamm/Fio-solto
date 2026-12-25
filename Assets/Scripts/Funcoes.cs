using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// O que cada pessoa fez hoje e qual é a função dela.
public class Worker { public int role, pts; public int[] n = new int[5]; public float free; public string name = ""; public void NewDay() { pts = 0; Array.Clear(n, 0, 5); } }
/// Uma emergência em andamento. "at" guarda manchas, salas ou racks, conforme o tipo.
public class Fuss { public int kind, room, holder; public float t; public Vector3 pos; public List<int> at = new List<int>(); public HashSet<int> help = new HashSet<int>(); }

/// A caixa da encomenda urgente. Existe sempre, escondida, para ter o mesmo número em todos os computadores.
public class Urgente : Interactable {
    public override string Prompt => "Pegar a encomenda urgente"; public override float Hold => .5f; public override bool Ready => Game.I.BoxFree;
    public override void Use() => Game.I.PickUrgent();
}
public static partial class World {
    public static Urgente urgent;
    /// O letreiro do lado que encosta nas costas de quem leva: some enquanto a caixa é carregada, senão aparece através do corpo.
    public static GameObject urgentInner;
    /// Lugar livre mais perto deste ponto, no chão.
    public static Vector3 Clearing(Vector3 p) { var q = Mid(Free(At(p))); q.y -= .06f; return q; }
    static void MakeUrgent() {
        urgent = Trigger<Urgente>(Root, Vector3.zero, new Vector3(.8f, .7f, .7f)); urgent.name = "Encomenda urgente"; urgent.GetComponent<BoxCollider>().center = Vector3.up * .26f; var t = urgent.transform; Part(t, Geo.Box(new Vector3(.62f, .46f, .46f), .02f), Vector3.up * .24f, Plain(new Color(.72f, .1f, .06f), .35f)); foreach (int k in new[] { -1, 1 }) Part(t, Geo.Box(new Vector3(.07f, .475f, .475f), .006f), new Vector3(k * .17f, .24f, 0), Plain(new Color(.95f, .9f, .8f), .3f));
        foreach (int k in new[] { 0, 180 }) { var q = Quaternion.Euler(0, k, 0); var w = Text("URGENTE", t, q * new Vector3(0, .26f, -.243f), q, .1f, Color.white); if (k == 0) urgentInner = w.gameObject; } urgent.gameObject.SetActive(false);
    }
}

/// Funções de cada um, emergências para resolver em turma e o placar do dia.
public partial class Game {
    // 1 Ligador, 2 Eletricista, 3 Faxineiro, 4 Entregador
    static readonly string[] RoleName = { "Sem função", "Ligador", "Eletricista", "Faxineiro", "Entregador" };
    static readonly string[] RoleFx = { "", "Cabo novo paga 25% a mais, 2 lugares a mais na mão e mais tempo para o bônus de primeira.", "Conserto paga 50% a mais e tem um fio a menos. Religa em metade do tempo e leva máquina sem cansar.", "Limpa em metade do tempo, ganha 50% a mais e não escorrega nas manchas.", "Anda 12% mais rápido, o peso atrapalha metade e abre as caixas em metade do tempo." };
    static readonly int[] RoleIco = { 41, (int)U.Pregador, (int)U.Maleta, (int)U.Vassoura, (int)U.Feira }; static readonly int[] RoleCor = { 0x7d6b58, 0x1c4a88, 0xb06a00, 0x2c7a38, 0xc4301c };
    static readonly string[] FussName = { "", "Cano furado", "Surto de energia", "Pane nos racks", "Encomenda urgente" };
    static readonly string[] Trophy = { "Troféu Cabo", "Troféu De Primeira", "Troféu Vassoura", "Troféu Alicate", "Troféu Entrega" };
    public const float DayLen = 900; const int FussFrom = 24; const float RoleWait = 30;
    Worker[] crew = Fresh(); readonly Dictionary<string, Worker> left0 = new Dictionary<string, Worker>(); readonly List<string> dayLines = new List<string>(); Fuss ev; float evIn = 240, dayT = DayLen, cardT, wayT; int lastFuss; bool funcInTest; List<Vector3> fussWay;
    static Worker[] Fresh() { var l = new Worker[Most + 1]; for (int i = 0; i < l.Length; i++) l[i] = new Worker(); return l; }
    string Role9(int id) => crew[id].role > 0 ? RoleName[crew[id].role].ToLower() : "";
    int Me => who ? who.id < 200 ? who.id : 0 : myId; public int Role => crew[Me].role;
    void ResetFuncoes() { crew = Fresh(); left0.Clear(); dayLines.Clear(); ev = null; evIn = 240; dayT = DayLen; cardT = 0; lastFuss = 0; fussWay = null; if (!test && !Guest) crew[myId].role = Mathf.Clamp(PlayerPrefs.GetInt("funcao", 0), 0, 4); }

    // ---------- funções ----------
    /// Cada função diferente na turma, além da primeira, rende 5% de sinal.
    double Team { get { int k = 1 << crew[myId].role, n = 0; foreach (var m in mates) k |= 1 << crew[m.id].role; for (int i = 1; i < 5; i++) if ((k & 1 << i) != 0) n++; return .05 * Mathf.Max(0, n - 1); } }
    bool Bearing => ev != null && ev.kind == 4 && ev.holder == Me;
    /// Passo de quem joga aqui, já com o peso que leva.
    public float Stride { get { float f = CarryFactor; if (Role == 4) f = Mathf.Lerp(f, 1, .5f) * 1.12f; else if (Role == 2 && carry > 0) f = 1; f *= Pressa; return Bearing && Role != 4 ? f * .85f : f; } }
    public float Handy(Interactable t) => Agil * Jeito(t); float Jeito(Interactable t) => Role == 3 && t is Dust || Role == 2 && (t is Breaker || t is Lamp || t is Crate || t is Machine) || Role == 4 && (t is Parcel || t is Urgente) ? 2 : Role == 1 && (t is Plug || t is Port) ? 1.3f : 1;
    void PickRole(int k) {
        if (k < 1 || k > 4 || k == Role) return; if (Guest) { Ask('d', w => w.Write((byte)k)); return; } var me = crew[Me]; float now = Time.realtimeSinceStartup;
        if (me.role > 0 && now < me.free) { Buzz("Você acabou de trocar de função. Espere " + Mathf.CeilToInt(me.free - now) + " s."); return; }
        me.role = k; me.free = now + RoleWait; if (!who && !test) PlayerPrefs.SetInt("funcao", k); TrimHeld(); Sound(700, .1f); Sound(1050, .2f); string n = who ? who.nick : MyName; int id = Me; double t = Team; if (Online) Everyone(() => Say(n + " agora é " + RoleName[k] + "." + (t > 0 ? " A turma rende " + Pct((float)t) + " a mais." : ""))); else Say("Sua função agora é " + RoleName[k] + "."); Recount();
    }
    void LeaveTeam(Mate m) { PutDown(m.id); crew[m.id].name = m.nick; left0[m.nick] = crew[m.id]; crew[m.id] = new Worker(); }
    void JoinTeam(int id, string n) { crew[id] = left0.TryGetValue(n, out var w) ? w : new Worker(); left0.Remove(n); }

    // ---------- placar ----------
    // contas: 0 cabos, 1 de primeira, 2 limpezas, 3 consertos, 4 entregas
    void Score(int k, int pts) { if (Guest) return; var w = crew[Me]; w.n[k]++; w.pts += pts; if (ev != null && (ev.kind == 1 && k == 2 || (ev.kind == 2 || ev.kind == 3) && k == 3)) ev.help.Add(Me); }
    public void Flipped(Sector s) { Score(3, 15); if (Role == 2) Earn(Math.Max(20e3, rate * 5), "Disjuntor religado"); }
    void CloseDay() {
        dayT = DayLen; crew[myId].name = Online ? MyName : "Você"; foreach (var m in mates) crew[m.id].name = m.nick; var l = new List<Worker> { crew[myId] }; foreach (var m in mates) l.Add(crew[m.id]); l.AddRange(left0.Values); int sum = 0; foreach (var w in l) sum += w.pts; if (sum == 0) return;
        data.days++; bool rec = data.dayBest > 0 && sum > data.dayBest; data.dayBest = Mathf.Max(data.dayBest, sum); double v = Math.Max(30e3, rate * 40) * (rec ? 1.5 : 1); l.Sort((a, b) => b.pts.CompareTo(a.pts)); dayLines.Clear(); dayLines.Add("Destaque: " + l[0].name + ", " + l[0].pts + " pontos");
        for (int k = 0; k < 5; k++) { Worker b = null; foreach (var w in l) if (w.n[k] > 0 && (b == null || w.n[k] > b.n[k])) b = w; if (b != null) dayLines.Add(Trophy[k] + ": " + b.name + " (" + b.n[k] + ")"); } dayLines.Add((rec ? "Recorde novo! " : "Total: ") + sum + " pontos, prêmio de " + Fmt(v));
        foreach (var w in l) w.NewDay(); left0.Clear(); cardT = 14; Everyone(() => { Earn(v, rec ? "Recorde do dia" : "Fim do dia"); Sound(523, .2f); Sound(659, .3f); Sound(784, .5f); }); Save();
    }

    // ---------- emergências ----------
    Vector3 Depot(int room) => World.Clearing(room < 8 ? new Vector3(7.6f, 0, -16.4f) : World.PW(21.2f, 3.6f)); Vector3 Goal4(int room) => World.Clearing(World.Limiar(room, 0));
    bool FussOk(int i) => ev.kind == 1 ? dust[ev.at[i]].amount <= .15f : ev.kind == 2 ? !sectors[ev.at[i]].tripped : ev.kind != 3 || !racks[ev.at[i]].broken;
    Vector3 FussAt(int i) => ev.kind == 1 ? dust[ev.at[i]].transform.position : ev.kind == 2 ? PanelAt(ev.at[i]) : racks[ev.at[i]].transform.position + racks[ev.at[i]].Out * .6f;
    int FussGot { get { int n = 0; for (int i = 0; i < ev.at.Count; i++) if (FussOk(i)) n++; return n; } }
    static void Mix<T>(List<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }
    float Far4(int room) => World.Walk(new Vector3(0, 0, -17), Goal4(room)) / 2.5f;
    Fuss MakeFuss(int kind) {
        var f = new Fuss { kind = kind }; var on = sectors.FindAll(s => s.open); if (on.Count == 0) return null; Mix(on); f.room = on[0].index;
        if (kind == 1) {
            foreach (var s in on) { f.at.Clear(); var c = World.RoomAt(s.index); for (int i = 0; i < dust.Count; i++) if (!dust[i].rack && (s.index < 8 ? Mathf.Abs(dust[i].transform.position.x - c.x) < 6.3f && Mathf.Abs(dust[i].transform.position.z - c.z) < 6.3f : World.Inside(s.index, dust[i].transform.position))) f.at.Add(i); if (f.at.Count > 0) { f.room = s.index; break; } } if (f.at.Count == 0) return null;
            var l = racks.FindAll(r => r.sector == f.room); Mix(l); for (int i = 0; i < 3 && i < l.Count; i++) f.at.Add(dust.IndexOf(l[i].dust)); f.t = 30 + 12 * f.at.Count + Far4(f.room);
        } else if (kind == 2) {
            var l = on.FindAll(s => !s.tripped && s.Load > 0 && s.Load <= s.Limit); if (l.Count < 2) return null; f.room = l[0].index; l.RemoveAll(s => s.index / 8 != f.room / 8); if (l.Count < 2) return null; for (int i = 0; i < 3 && i < l.Count; i++) f.at.Add(l[i].index); f.t = 20 + 20 * f.at.Count + Far4(f.room);
        } else if (kind == 3) {
            if (!Has(U.Maleta)) return null; var l = racks.FindAll(r => !r.broken && r.Used > 3 && sectors[r.sector].open); if (l.Count < 2) return null; Mix(l); f.room = l[0].sector; l.RemoveAll(r => r.sector / 8 != f.room / 8); if (l.Count < 2) return null; int n = Mathf.Min(l.Count, 2 + mates.Count / 3); for (int i = 0; i < n; i++) f.at.Add(l[i].index); f.t = 30 + 40 * n / Mathf.Max(1, Mathf.Min(n, mates.Count + 1)) + 15 * n + Far4(f.room);
        } else { f.pos = Depot(f.room); f.t = 25 + World.Walk(new Vector3(0, 0, -17), f.pos) / 2.5f + World.Walk(f.pos, Goal4(f.room)) / 2.2f; }
        return f;
    }
    void StartFuss(int only = 0) {
        Fuss f = null; if (only > 0) f = MakeFuss(only); else { var l = new List<int> { 1, 2, 3, 4 }; Mix(l); l.Remove(lastFuss); if (lastFuss > 0) l.Add(lastFuss); foreach (int k in l) if ((f = MakeFuss(k)) != null) break; } if (f == null) { evIn = 60; return; }
        ev = f; lastFuss = f.kind; wayT = 0;
        if (f.kind == 1) foreach (int i in f.at) dust[i].amount = 1; else if (f.kind == 2) foreach (int i in f.at) { sectors[i].tripped = true; sectors[i].over = 0; sectors[i].back = -40; /* o disjuntor que se religa demora mais num surto */ } else if (f.kind == 3) foreach (int i in f.at) { racks[i].broken = true; racks[i].damage = UnityEngine.Random.Range(1, Lv(U.Maleta) + 1); }
        Alert("Emergência! " + FussName[f.kind] + ": " + char.ToLower(FussText()[0]) + FussText().Substring(1) + "."); Everyone(() => { Sound(620, .25f); Sound(470, .5f); }); Changed();
    }
    string FussText() => ev.kind == 1 ? "Limpe a lama na sala " + World.Room[ev.room] : ev.kind == 2 ? "Religue os disjuntores de " + ev.at.Count + " salas" : ev.kind == 3 ? "Conserte " + ev.at.Count + " racks com a maleta" : ev.holder == 0 ? "Pegue a caixa vermelha no pátio" : "Leve a caixa até a sala " + World.Room[ev.room];
    double FussPay(int kind) => Math.Max(50e3, rate * (kind == 3 ? 55 : kind == 4 ? 45 : 40));
    Vector3 Where(int id) { if (id == myId) return player.transform.position; var m = mates.Find(x => x.id == id); return m ? m.goal : Vector3.one * 999; }
    public bool BoxFree => ev != null && ev.kind == 4 && ev.holder == 0 && carry == 0;
    public void PickUrgent() { if (!BoxFree) return; ev.holder = Me; wayT = 0; Sound(300, .1f); Say("Encomenda nas costas, mãos livres. Leve até a sala " + World.Room[ev.room] + "."); }
    void PutDown(int id) { if (ev == null || ev.kind != 4 || ev.holder != id) return; ev.pos = World.Clearing(Where(id)); ev.holder = 0; wayT = 0; Sound(180, .06f); }
    void FussDone() {
        var f = ev; ev = null; evIn = UnityEngine.Random.Range(330f, 520f); double v = FussPay(f.kind); if (f.kind == 4) { crew[f.holder].n[4]++; f.help.Add(f.holder); } string n = ""; foreach (int id in f.help) { crew[id].pts += f.kind == 4 ? 60 : 30; string q = id == myId ? MyName : mates.Find(x => x.id == id)?.nick; if (q != null) n += (n == "" ? "" : ", ") + q; }
        Everyone(() => { Earn(v, FussName[f.kind] + (f.kind == 4 ? " entregue" : f.kind == 3 ? " resolvida" : " resolvido") + " a tempo"); Say(Online && n != "" ? (f.kind == 4 ? "Encomenda entregue por " : "Emergência resolvida por ") + n + "!" : "Emergência resolvida a tempo!"); Sound(784, .15f); Sound(988, .2f); Sound(1175, .4f); });
    }
    void FussLate() { int k = ev.kind; ev = null; evIn = UnityEngine.Random.Range(330f, 520f); Everyone(() => { Say(k == 4 ? "O prazo da encomenda acabou. Fica para a próxima." : "O prazo acabou, sem prêmio. O serviço continua lá para quem quiser fazer."); Sound(200, .4f); }); }
    void TickFuncoes(float dt) {
        if (Guest) { dayT = Mathf.Max(0, dayT - dt); if (ev != null) ev.t = Mathf.Max(0, ev.t - dt); return; } if (test && !funcInTest || Calmo) return;
        if ((dayT -= dt) <= 0) CloseDay(); if (ev == null) { if ((evIn -= dt) <= 0) { if (Linked < FussFrom) evIn = 15; else StartFuss(); } return; }
        float t0 = ev.t; ev.t -= dt; if (ev.t < 10 && Mathf.CeilToInt(t0) != Mathf.CeilToInt(ev.t)) Everyone(() => Sound(880, .07f, .2f));
        if (ev.kind == 4) { if (ev.holder > 0) { var d = Where(ev.holder) - Goal4(ev.room); if (Mathf.Abs(d.y) < 1.5f) d.y = 0; if (d.sqrMagnitude < 5) { FussDone(); return; } } } else if (FussGot == ev.at.Count) { FussDone(); return; } if (ev.t <= 0) FussLate();
    }
    /// Caixa nas costas de quem leva, colunas de luz no que falta e setas até a mais perto.
    void FussGuides() {
        cardT -= Time.deltaTime;
        var u = World.urgent; bool on = ev != null && ev.kind == 4; if (u.gameObject.activeSelf != on) u.gameObject.SetActive(on); if (on && World.urgentInner.activeSelf != (ev.holder == 0)) World.urgentInner.SetActive(ev.holder == 0); if (ev == null) return; var me = player.transform.position; bool mine = false;
        if (on) { var m = ev.holder == 0 || ev.holder == myId ? null : mates.Find(x => x.id == ev.holder); mine = ev.holder == myId; u.GetComponent<BoxCollider>().enabled = ev.holder == 0; u.transform.localScale = Vector3.one * (ev.holder == 0 ? 1 : .72f); if (ev.holder == 0) u.transform.SetPositionAndRotation(ev.pos, Quaternion.identity); else { var b = m ? m.transform : player.transform; float h = m && m.look.small || !m && player.me && player.me.look.small ? .4f : 1; u.transform.SetPositionAndRotation(b.position - b.forward * .36f + Vector3.up * h, b.rotation * Quaternion.Euler(0, 180, 0)); } }
        var red = World.Glow(new Color(2.6f, .5f, .15f)); var beam = World.Glow(new Color(.32f, .06f, .015f)); Vector3 best = me; float bd = 1e9f; void Pin(Vector3 p) { float d = (p - me).sqrMagnitude; if (d < bd) { bd = d; best = p; } p.y = World.Chao(p); Mark(Geo.Lathe(16, .3f, 0, .3f, 1), p, Quaternion.identity, new Vector3(.8f, 8, .8f), beam); var to = p - me; to.y = 0; if (to.sqrMagnitude > .01f) Mark(Arrow, p + Vector3.up * (ev.kind == 3 ? 3.2f : ev.kind == 1 ? 1.3f : 2.3f) + Vector3.up * (.1f * Mathf.Sin(Time.time * 5)), Quaternion.LookRotation(to) * Quaternion.Euler(90, 0, 0), Vector3.one * .8f, red); }
        if (on) { if (ev.holder == 0) Pin(ev.pos); else if (mine) Pin(Goal4(ev.room)); } else for (int i = 0; i < ev.at.Count; i++) if (!FussOk(i)) Pin(FussAt(i)); if (bd > 1e8f || bd < 4 || held.Count > 0 && !mine) { fussWay = null; return; }
        if (fussWay == null || Time.time > wayT) { wayT = Time.time + .3f; fussWay = World.Path(me, best); } float off = Time.time * 1.4f % 1.1f; for (int k = 0; k < fussWay.Count - 1; k++) { var d = fussWay[k + 1] - fussWay[k]; float L = d.magnitude; if (L < .4f) continue; var rot = Quaternion.LookRotation(d / L); for (float q = off + .6f; q < L; q += 1.1f) if (used < 120) Mark(Arrow, fussWay[k] + d / L * q, rot, Vector3.one * .42f, red); }
    }

    // ---------- rede ----------
    void PackTurno(BinaryWriter w) {
        w.Write(data.days); w.Write(data.dayBest); w.Write((byte)dayLines.Count); foreach (var s in dayLines) w.Write(s); void One(int id) { var k = crew[id]; w.Write((byte)id); w.Write((byte)k.role); foreach (int n in k.n) w.Write((ushort)Mathf.Min(n, 65535)); w.Write(k.pts); } w.Write((byte)(mates.Count + 1)); One(1); foreach (var m in mates) One(m.id);
        w.Write((byte)(ev == null ? 0 : ev.kind)); if (ev == null) return; w.Write((byte)ev.room); w.Write((byte)ev.holder); W3(w, ev.pos); w.Write((byte)ev.at.Count); foreach (int i in ev.at) w.Write((ushort)i);
    }
    void ReadTurno(BinaryReader r) {
        int days = data.days; data.days = r.ReadInt32(); data.dayBest = r.ReadInt32(); int c = r.ReadByte(); dayLines.Clear(); for (int i = 0; i < c; i++) dayLines.Add(Line(r)); if (joined && data.days > days) cardT = 14; var l = Fresh(); c = r.ReadByte(); for (int i = 0; i < c; i++) { int id = r.ReadByte(); if (id < 1 || id > Most) throw new InvalidDataException(); var w = l[id]; w.role = Mathf.Min(4, (int)r.ReadByte()); for (int k = 0; k < 5; k++) w.n[k] = r.ReadUInt16(); w.pts = r.ReadInt32(); } crew = l; if (!test && Role > 0) PlayerPrefs.SetInt("funcao", Role);
        int kind = r.ReadByte(); if (kind == 0) { ev = null; return; } var f = new Fuss { kind = kind, room = r.ReadByte(), holder = r.ReadByte(), pos = R3(r), t = ev?.t ?? 0 }; c = r.ReadByte(); int top = kind == 1 ? dust.Count : kind == 2 ? sectors.Count : racks.Count; for (int i = 0; i < c; i++) { int k = r.ReadUInt16(); if (k >= top) throw new InvalidDataException(); f.at.Add(k); } if (kind > 4 || f.room >= World.Rooms || f.holder > Most) throw new InvalidDataException(); ev = f; wayT = 0;
    }
    string TurnoKey() { var s = "T" + data.days + "," + data.dayBest + "," + dayLines.Count + "," + (ev == null ? "-" : ev.kind + "/" + ev.room + "/" + ev.holder + "/" + string.Join(".", ev.at)); for (int i = 1; i <= Most; i++) s += "|" + crew[i].role + ":" + string.Join(".", crew[i].n) + ":" + crew[i].pts; return s; }

    // ---------- telas ----------
    /// Aviso da emergência embaixo da meta, e o cartão do fim do dia.
    void FussCard() {
        float y = ShowFps && fps > 0 ? 160 : 118;
        if (ev != null) {
            var r = new Rect(W / 2 - 270, y, 540, 92); Shade(r, .5f); Fill(r, Hx(0x9c2412), 10); Edge(r, Hx(0xffc92e), 3, 10); T(new Rect(r.x + 20, r.y + 6, 380, 36), FussName[ev.kind] + "!", 28, Ama, TextAnchor.MiddleLeft, 2); int s = Mathf.CeilToInt(ev.t); T(new Rect(r.xMax - 120, r.y + 6, 100, 36), s / 60 + ":" + (s % 60).ToString("00"), 30, s < 20 && Mathf.Repeat(Time.time, .6f) < .3f ? Color.white : Ama, TextAnchor.MiddleRight, 1);
            string q = FussText() + (ev.kind < 4 ? ": " + FussGot + " de " + ev.at.Count : ev.holder > 0 && ev.holder != myId ? "  (" + (mates.Find(m => m.id == ev.holder)?.nick ?? "...") + ")" : ""); T(new Rect(r.x + 20, r.y + 42, r.width - 40, 30), q, 24, Color.white, TextAnchor.MiddleLeft, 1); T(new Rect(r.x + 20, r.y + 68, r.width - 40, 20), "A tempo: " + Fmt(FussPay(ev.kind)) + " para todos", 17, Hx(0xffe3b8), TextAnchor.MiddleLeft, 0);
        }
        if (cardT <= 0 || dayLines.Count == 0) return; { float a = Mathf.Clamp01(cardT * 2); var r = new Rect(30, 470, 500, 62 + dayLines.Count * 32); Sheet(r, "papel", a, .6f); T(new Rect(r.x, r.y + 8, r.width, 42), "Fim do dia " + data.days, 34, A(Verm, a), TextAnchor.MiddleCenter, 3); for (int i = 0; i < dayLines.Count; i++) T(new Rect(r.x + 24, r.y + 50 + i * 32, r.width - 48, 32), dayLines[i], 25, A(i == 0 ? Azul : Tinta, a), TextAnchor.MiddleCenter, 3); Tape(r.x + 50, r.y + 2, -5); Tape(r.xMax - 50, r.y + 2, 5); }
    }
    Rect RoleCard(int i) => new Rect(W / 2 - 690, 176 + (i - 1) * 178, 560, 164);
    /// Tecla N: a função de cada um e o placar do dia.
    void TurnoUI() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .45f)); var big = new Rect(W / 2 - 715, 60, 1430, 920); Sheet(big, "papel", 1, .7f); Tape(big.x + 90, big.y + 4, -5, 140); Tape(big.xMax - 90, big.y + 4, 5, 140); T(new Rect(W / 2 - 690, 84, 560, 54), "SUA FUNÇÃO", 42, Verm, TextAnchor.MiddleCenter, 2); T(new Rect(W / 2 - 690, 134, 560, 32), "Clique ou aperte 1 a 4. Dá para trocar quando quiser.", 24, Apag, TextAnchor.MiddleCenter, 3);
        for (int i = 1; i < 5; i++) {
            var k = RoleCard(i); bool on = Role == i, over = Over(k); Shade(k, .35f); Fill(k, on ? Hx(0xffe39a) : over ? Color.white : Creme, 10); Fill(new Rect(k.x, k.y, 12, k.height), Hx(RoleCor[i]), 5); Edge(k, on ? Hx(RoleCor[i]) : A(Tinta, .35f), on ? 4 : 2, 10); Ico(new Rect(k.x + 22, k.y + 34, 96, 96), RoleIco[i]); T(new Rect(k.x + 132, k.y + 10, 270, 42), RoleName[i], 34, Hx(RoleCor[i]), TextAnchor.MiddleLeft, 2); if (on) T(new Rect(k.xMax - 160, k.y + 10, 144, 42), "é você", 28, Verde, TextAnchor.MiddleRight, 3); else Cap(new Rect(k.xMax - 46, k.y + 16, 30, 28), i.ToString(), 20);
            T(new Rect(k.x + 132, k.y + 52, k.width - 150, 72), RoleFx[i], 21, Tinta, TextAnchor.UpperLeft, 0); string q = ""; foreach (var m in mates) if (crew[m.id].role == i) q += (q == "" ? "" : ", ") + m.nick; if (q != "") T(new Rect(k.x + 132, k.y + 126, k.width - 150, 30), "Também: " + q, 22, Azul, TextAnchor.MiddleLeft, 3); if (Hit(k)) PickRole(i);
        }
        float x = W / 2 - 100, w = 780; T(new Rect(x, 84, w, 54), "PLACAR DO DIA " + (data.days + 1), 42, Azul, TextAnchor.MiddleCenter, 2); int s = Mathf.CeilToInt(dayT); T(new Rect(x, 134, w, 32), "Fecha em " + s / 60 + ":" + (s % 60).ToString("00") + " e paga um prêmio para a turma", 24, Apag, TextAnchor.MiddleCenter, 3);
        string[] col = { "cabos", "de primeira", "limpezas", "consertos", "entregas", "pontos" }; for (int c = 0; c < 6; c++) T(new Rect(x + 276 + c * 84, 176, 80, 26), col[c], 17, c == 5 ? Verm : Apag, TextAnchor.MiddleCenter, 1);
        var l = new List<(int id, string name)> { (myId, MyName) }; foreach (var m in mates) l.Add((m.id, m.nick)); l.Sort((a, b) => { int d = crew[b.id].pts.CompareTo(crew[a.id].pts); return d != 0 ? d : a.id.CompareTo(b.id); }); int sum = 0;
        for (int i = 0; i < l.Count; i++) { var (id, name) = l[i]; var k = crew[id]; float y = 206 + i * 56; sum += k.pts; if (id == myId) Fill(new Rect(x, y, w, 52), A(Ama, .28f), 6); Face(new Rect(x + 4, y + 3, 46, 46), name, id, 7); T(new Rect(x + 60, y + 1, 212, 30), name, 25, Tinta, TextAnchor.MiddleLeft, 1); T(new Rect(x + 60, y + 27, 212, 24), RoleName[k.role], 19, Hx(RoleCor[k.role]), TextAnchor.MiddleLeft, 3); for (int c = 0; c < 6; c++) T(new Rect(x + 276 + c * 84, y, 80, 52), (c == 5 ? k.pts : k.n[c]).ToString(), c == 5 ? 30 : 26, c == 5 ? Verm : Tinta, TextAnchor.MiddleCenter, c == 5 ? 2 : 1); Fill(new Rect(x, y + 53, w, 1.5f), Hx(0x6f9ac4, .5f)); }
        float yb = 672; Fill(new Rect(x, yb, w, 2), A(Tinta, .4f)); double tm = Team; T(new Rect(x, yb + 8, w, 34), tm > 0 ? "Turma variada: sinal " + Pct((float)tm) + " maior" : "Cada função diferente a mais na turma rende 5% de sinal", 25, tm > 0 ? Verde : Apag, TextAnchor.MiddleLeft, 3); T(new Rect(x, yb + 42, w, 34), "Hoje: " + sum + " pontos" + (data.dayBest > 0 ? ".   Recorde: " + data.dayBest : ""), 25, Tinta, TextAnchor.MiddleLeft, 3);
        T(new Rect(x, yb + 80, w, 32), dayLines.Count == 0 ? "Emergências aparecem a cada tantos minutos. Resolver a tempo paga para todos." : "Dia " + data.days + ":", 24, Azul, TextAnchor.MiddleLeft, 3); for (int i = 0; i < dayLines.Count; i++) T(new Rect(x + i % 2 * w / 2, yb + 112 + i / 2 * 30, w / 2 - 10, 30), dayLines[i], 21, Tinta, TextAnchor.MiddleLeft, 3);
        if (Plank(new Rect(W / 2 - 130, 930, 260, 60), "VOLTAR  (N)")) Open(Screen2.None);
    }
}
