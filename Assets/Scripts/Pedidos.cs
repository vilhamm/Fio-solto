using System.Collections.Generic;
using UnityEngine;

[System.Serializable] public class Order { public int kind, room, need, got, who, rack; public float t; }

/// Pedidos dos vizinhos: missões curtas com gorjeta. Ninguém perde nada por demorar, só o dobro.
public partial class Game {
    // tipos: 1 ligar numa sala, 2 limpar, 3 velcro, 4 ligar de primeira, 5 completar um rack
    static readonly string[] Who = { "Dona Cida", "Beto", "Lúcia", "Seu Jorge", "Nina", "Tânia", "Caio", "Dr. Ivo", "Marta", "Léo", "Síndica", "Padaria" };
    const int Box = 5; float orderIn = 40; bool ordersInTest; int lastKind; readonly HashSet<int> tiedOnce = new HashSet<int>();
    Order Ord => data.order; bool HasOrder => Ord != null && Ord.kind > 0;
    double Tip => (rate * 15 + CableRate(HasOrder ? Ord.room : 0) * 25) * (1 + .3 * Lv(U.Gorjeta));
    void ResetOrders() { orderIn = 40; lastKind = 0; tiedOnce.Clear(); }

    int CablesLeft(int s) { int n = 0; foreach (var c in cables) if (c.sector == s && !c.paid && !c.plugs[0].target.rack.broken && !c.plugs[1].target.rack.broken) n++; return n; }
    int RackLeft(Rack r) => r.ports.Length - r.Used;
    Order MakeOrder(int kind) {
        var o = new Order { kind = kind, who = Random.Range(0, Who.Length), rack = -1 }; var rooms = new List<int>(); int all = 0; foreach (var s in sectors) if (s.On) { int n = CablesLeft(s.index); all += n; if (n >= 3) rooms.Add(s.index); if (n > 0 && kind != 1) o.room = s.index; }
        if (kind == 1) { if (rooms.Count == 0) return null; o.room = rooms[Random.Range(0, rooms.Count)]; o.need = Mathf.Min(CablesLeft(o.room), Random.Range(3, 5) + Capacity / 4); o.t = 60 + 30 * o.need; }
        else if (kind == 2) { int n = 0; foreach (var d in dust) if (d.amount > .15f && (!d.rack || sectors[d.rack.sector].open)) n++; if (n < 3) return null; o.need = Mathf.Min(n, Random.Range(3, 6)); o.t = 40 + 20 * o.need; }
        else if (kind == 3) { if (!Has(U.Velcro)) return null; int n = 0; foreach (var c in cables) if (c.done && !c.tied && !tiedOnce.Contains(c.id)) n++; if (n < 4) return null; o.need = Mathf.Min(n, Random.Range(4, 9)); o.t = 40 + 10 * o.need; }
        else if (kind == 4) { if (all < 8 || Linked < 10) return null; o.need = Random.Range(1, 4); o.t = 60 + 60 * o.need; }
        else { Rack best = null; foreach (var r in racks) if (!r.broken && sectors[r.sector].On && !r.Full && RackLeft(r) <= 10 && (!best || RackLeft(r) < RackLeft(best))) best = r; if (!best) return null; o.rack = best.index; o.room = best.sector; o.need = RackLeft(best); o.t = 60 + 40 * o.need; }
        o.t *= 1 + .25f * Lv(U.Agenda); return o;
    }
    void NewOrder() {
        var l = new List<Order>(); for (int k = 1; k <= 5; k++) if (k != lastKind) { var o = MakeOrder(k); if (o != null) l.Add(o); } if (l.Count == 0) { var o = MakeOrder(lastKind); if (o == null) { orderIn = 30; return; } l.Add(o); }
        data.order = l[Random.Range(0, l.Count)]; lastKind = Ord.kind; Sound(1180, .12f, .2f); Sound(1480, .3f, .2f); Say(Who[Ord.who] + " mandou um pedido: " + char.ToLower(OrderText()[0]) + OrderText().Substring(1) + ".");
    }
    string OrderText() { var o = Ord; string n = o.need.ToString(); return o.kind == 1 ? "Ligar " + n + " cabos na sala " + World.Room[o.room] : o.kind == 2 ? "Limpar " + n + " sujeiras" : o.kind == 3 ? "Prender " + n + " cabos com velcro" : o.kind == 4 ? (o.need == 1 ? "Ligar 1 cabo de primeira" : "Ligar " + n + " cabos de primeira") : "Completar o rack " + racks[o.rack].Letter; }
    void TickOrders(float dt) {
        if (test && !ordersInTest || Calmo) return;
        if (!HasOrder) { if (Linked < 3 || Linked >= cables.Count) return; if ((orderIn -= dt) <= 0) NewOrder(); return; }
        Ord.t = Mathf.Max(0, Ord.t - dt); if (Ord.kind == 5) { Ord.got = Mathf.Clamp(Ord.need - RackLeft(racks[Ord.rack]), 0, Ord.need); if (racks[Ord.rack].Full) OrderDone(); }
        else if (Ord.kind == 1 && CablesLeftAny(Ord.room) == 0 || Ord.kind == 4 && Linked >= cables.Count) { data.order = null; orderIn = 10; }
    }
    int CablesLeftAny(int s) { int n = 0; foreach (var c in cables) if (c.sector == s && !c.paid) n++; return n; }
    void OrderHit(int kind, int room = -1, int n = 1) { if (!HasOrder || Ord.kind != kind || (kind == 1 && room != Ord.room)) return; Ord.got = Mathf.Min(Ord.need, Ord.got + n); if (Ord.got >= Ord.need) OrderDone(); }
    void OrderTied(Cable c) { if (tiedOnce.Add(c.id)) OrderHit(3); }
    void OrderDone() {
        bool fast = Ord.t > 0; double v = Tip * (fast ? 2 : 1); string who = Who[Ord.who]; data.order = null; data.orders++; orderIn = 45 - 8 * Lv(U.Agenda); bool box = data.orders % Box == 0; if (box) v += rate * 60;
        Everyone(() => { Earn(v, box ? "Caixinha do bairro" : fast ? "Gorjeta em dobro" : "Gorjeta"); Say(box ? who + " passou a caixinha: " + Box + " pedidos atendidos!" : who + (fast ? " adorou a rapidez: gorjeta em dobro!" : " agradeceu e deixou uma gorjeta.")); Sound(784, .15f); Sound(1175, .35f); });
    }
    void SwapOrder() { if (Guest && HasOrder) { Ask('o'); return; } if (!HasOrder) { Say("Nenhum pedido agora. Os vizinhos ligam daqui a pouco."); return; } data.order = null; orderIn = 15; Sound(300, .1f); Say("Pedido passado adiante. Já vem outro."); }

    /// Bilhete do pedido, embaixo do relógio de bytes.
    void OrderCard() {
        if (!HasOrder) return; var o = Ord; var r = new Rect(W - 372, 222, 350, 148); bool fast = o.t > 0; Turn(.7f, r.center); Sheet(r, "cartolina", 1, .5f);
        T(new Rect(r.x + 18, r.y + 9, 240, 30), "Pedido: " + Who[o.who], 24, Verm, TextAnchor.MiddleLeft, 3); string s = OrderText(); int f = 26; while (f > 17 && Wide(s, f, 1) > r.width - 36) f--; T(new Rect(r.x + 18, r.y + 39, r.width - 30, 32), s, f, Tinta, TextAnchor.MiddleLeft, 1);
        Bar(new Rect(r.x + 18, r.y + 77, r.width - 112, 13), o.got / (float)o.need, Hx(0x2f9e5a)); T(new Rect(r.xMax - 88, r.y + 68, 72, 30), o.got + " de " + o.need, 21, Tinta, TextAnchor.MiddleRight, 1);
        int sec = Mathf.CeilToInt(o.t); T(new Rect(r.x + 18, r.y + 93, r.width - 36, 28), fast ? "Dobro: " + Fmt(Tip * 2) + " por mais " + sec / 60 + ":" + (sec % 60).ToString("00") : "Gorjeta: " + Fmt(Tip) + ", sem pressa", 20, fast ? Hx(0x8a4600) : Apag, TextAnchor.MiddleLeft, 1);
        for (int i = 0; i < Box; i++) { var q = new Rect(r.x + 18 + i * 19, r.y + 124, 13, 13); if (i < data.orders % Box) Fill(q, Hx(0x2f9e5a), 6.5f); Edge(q, Tinta, 2, 6.5f); } T(new Rect(r.x + 116, r.y + 116, 90, 28), "caixinha", 19, Tinta, TextAnchor.MiddleLeft, 3); Cap(new Rect(r.xMax - 88, r.y + 119, 24, 22), "P", 16); T(new Rect(r.xMax - 58, r.y + 116, 50, 28), "troca", 19, Tinta, TextAnchor.MiddleLeft, 3); Tape(r.center.x + 60, r.y + 1, 3, 90); Flat();
    }

    // ---------- som ----------
    float volume = 1; void SetVolume(float v, bool save = true) { volume = Mathf.Clamp01(v); AudioListener.volume = volume * volume; if (save) PlayerPrefs.SetFloat("vol", volume); }
    /// Régua em forma de cabo: arraste o conector. Devolve o valor de 0 a 1.
    int sliding; float Slide(int id, Rect r, float y, string name, string val, float v) {
        T(new Rect(r.x + 28, r.y + y, 400, 40), name, 31, Tinta, TextAnchor.MiddleLeft, 3); T(new Rect(r.xMax - 148, r.y + y, 120, 40), val, 30, Verm, TextAnchor.MiddleRight, 2); var tr = new Rect(r.x + 40, r.y + y + 48, r.width - 80, 30); var e = Event.current;
        if (e.type == EventType.MouseDown && new Rect(tr.x - 20, tr.y - 10, tr.width + 40, 50).Contains(e.mousePosition)) sliding = id; if (e.rawType == EventType.MouseUp) sliding = 0; if (sliding == id && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown)) v = Mathf.Clamp01((e.mousePosition.x - tr.x) / tr.width);
        float my = tr.y + 14; Fill(new Rect(tr.x, my - 4, tr.width, 8), Hx(0x5a3a1c, .55f), 4); Fill(new Rect(tr.x, my - 6, tr.width * v, 12), Hx(0x14305c), 6); Fill(new Rect(tr.x + 1, my - 4.5f, tr.width * v, 9), Hx(0x3f86d0), 4.5f); Plug2(new Vector2(tr.x + tr.width * v, my), 90, Hx(0x3f86d0), 1.15f); return v;
    }
}
