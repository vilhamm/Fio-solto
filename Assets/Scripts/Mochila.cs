using System.Collections.Generic;
using UnityEngine;

/// Inventário: toda máquina recolhida fica guardada aqui até alguém escolher um lugar. Na sala online, é da turma toda.
public partial class Game {
    public int carryLv, ownCarry; public int HandLv => moving ? moving.lv : carryLv;
    static readonly string[] BagName = { "", "Gerador", "Ventilador", "Teleférico" }, BagTip = { "", "Aumenta a energia de uma sala. Fica no chão, perto do quadro de luz.", "Esfria os racks. Fica no chão ou em cima de um rack.", "Leva cabos até a sala certa. Fica no chão, longe dos racks, porque esquenta." };
    bool LiftOut => machines.Exists(m => m.kind == 3) || carry == 3 || who && ownCarry == 3 || mates.Exists(m => m != who && m.carry == 3);
    /// Quantas máquinas deste tipo estão guardadas. O teleférico é um só: ou está montado, ou na mão, ou aqui.
    public int InBag(int kind) { if (kind == 3) return Has(U.Teleferico) && !LiftOut ? 1 : 0; int n = 0; foreach (int c in data.bag) if (c / 10 == kind) n++; return n; }
    public int BagTotal => data.bag.Count + InBag(3);
    public void Collect(int kind) {
        int n = kind == 1 ? data.unitStock : data.acStock; if (n <= 0) return; if (kind == 1) data.unitStock = 0; else data.acStock = 0; for (int i = 0; i < n; i++) data.bag.Add(kind * 10);
        Sound(300, .1f); Sound(660, .2f); Say(n + " " + (n == 1 ? BagName[kind].ToLower() : BagName[kind].ToLower() + "es") + " no inventário. Tecla [I] para montar."); Changed();
    }
    public void TakeOut(int kind) {
        if (carry != 0 || kind < 1 || kind > 3) return; if (InBag(kind) == 0) { Buzz(kind == 3 && !Has(U.Teleferico) ? "O teleférico está na vendinha." : "Não tem " + BagName[kind].ToLower() + " no inventário."); return; }
        if (Guest) { Ask('v', w => w.Write((byte)kind)); return; }
        int lv = 0; if (kind < 3) { int best = -1; for (int i = 0; i < data.bag.Count; i++) if (data.bag[i] / 10 == kind && (best < 0 || data.bag[i] > data.bag[best])) best = i; lv = data.bag[best] % 10; data.bag.RemoveAt(best); }
        carry = kind; carryLv = lv; moving = null; turn = 0; Sound(300, .1f); Say(kind == 1 ? "Ponha perto do quadro de luz de uma sala. [Q] devolve." : kind == 2 ? "Ponha soprando para os racks, no chão ou em cima deles. [Q] devolve." : "Escolha o lugar: os trilhos se ajustam sozinhos até cada sala. [Q] devolve.");
    }
    /// Guarda no inventário o que está na mão, mesmo uma máquina que já estava montada.
    public void StoreHand() {
        if (carry == 0) return; if (Guest) { Ask('w'); return; } if (!moving) { CancelCarry(); return; }
        int k = moving.kind, lv = moving.lv; var m = moving; machines.Remove(m); if (m.wire) Destroy(m.wire); m.gameObject.SetActive(false); Destroy(m.gameObject); moving = null; carry = carryLv = 0; if (k < 3) data.bag.Add(k * 10 + lv); HideGhost(); Physics.SyncTransforms(); Blowing(); Sound(240, .2f); Say(BagName[k] + " guardado no inventário."); Changed();
    }
    void PickBag(int kind) { if (carry > 0) { Buzz("Você já está com uma máquina na mão."); return; } if (InBag(kind) == 0) { TakeOut(kind); return; } Open(Screen2.None); TakeOut(kind); if (player) player.Calm(); }

    void BagUI() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .45f)); var big = new Rect(W / 2 - 640, 150, 1280, 730); Sheet(big, "papel", 1, .7f); Tape(big.x + 90, big.y + 4, -5, 140); Tape(big.xMax - 90, big.y + 4, 5, 140);
        T(new Rect(big.x, 178, big.width, 56), "INVENTÁRIO", 44, Verm, TextAnchor.MiddleCenter, 2); T(new Rect(big.x, 232, big.width, 34), "Máquinas recolhidas esperando um lugar." + (mates.Count > 0 ? " É da turma toda." : "") + " Clique ou aperte o número.", 24, Apag, TextAnchor.MiddleCenter, 3);
        for (int k = 1; k < 4; k++) {
            int n = InBag(k), put = 0; foreach (var m in machines) if (m.kind == k && !m.away) put++; var r = new Rect(big.x + 50 + (k - 1) * 400, 290, 380, 440); bool over = n > 0 && Over(r); Shade(r, .35f); Fill(r, over ? Color.white : Creme, 12); Edge(r, n > 0 ? Verde : A(Tinta, .3f), n > 0 ? 4 : 2, 12);
            Ico(new Rect(r.center.x - 78, r.y + 14, 156, 156), k == 1 ? 29 : k == 2 ? 26 : (int)U.Teleferico, new Color(1, 1, 1, n > 0 ? 1 : .4f)); Cap(new Rect(r.x + 14, r.y + 14, 36, 34), k.ToString(), 23); T(new Rect(r.xMax - 130, r.y + 10, 116, 56), "×" + n, 46, n > 0 ? Verde : Apag, TextAnchor.MiddleRight, 2);
            T(new Rect(r.x, r.y + 172, r.width, 44), BagName[k], 34, Tinta, TextAnchor.MiddleCenter, 2); T(new Rect(r.x + 24, r.y + 218, r.width - 48, 92), BagTip[k], 22, Tinta, TextAnchor.UpperCenter, 0);
            string where = k == 3 ? !Has(U.Teleferico) ? "ainda na vendinha" : put > 0 ? "montado no galpão" : n > 0 ? "guardado" : "na mão de alguém" : put + (put == 1 ? " montado" : " montados"); int best = 0; foreach (int c in data.bag) if (c / 10 == k) best = Mathf.Max(best, c % 10); if (k == 1 && best > 0) where += ", melhor guardado: " + Sector.UnitKw[best] + " kW"; T(new Rect(r.x + 10, r.y + 318, r.width - 20, 32), where, 21, Azul, TextAnchor.MiddleCenter, 3);
            var b = new Rect(r.x + 60, r.yMax - 76, r.width - 120, 56); if (n > 0) { if (Plank(b, "MONTAR")) PickBag(k); else if (Hit(r)) PickBag(k); } else T(b, "vazio", 26, Apag, TextAnchor.MiddleCenter, 3);
        }
        if (InYard > 0) T(new Rect(big.x, 744, big.width, 34), InYard + (InYard == 1 ? " item espera" : " itens esperam") + " na área de entrega, no pátio.", 24, Verm, TextAnchor.MiddleCenter, 3); if (Plank(new Rect(W / 2 - 130, 796, 260, 60), "VOLTAR  (I)")) Open(Screen2.None);
    }

    // ---------- ímã: escolher a sala ----------
    int Waiting(int room) { int n = 0; foreach (var c in cables) if (!c.done && !c.loose && c.sector == room) n++; return n; }
    void SetMagnet(int s) { if (!sectors[s].open) { Buzz("A " + World.Room[s] + " ainda não abriu."); return; } magnet = s; Sound(600 + s * 20, .06f); }
    void MagnetKeys() {
        if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) { Open(Screen2.None); player.Calm(); return; }
        int d = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) ? 1 : Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0; if (d == 0) return; int s = magnet; do s = (s + d + World.Rooms) % World.Rooms; while (!sectors[s].open); SetMagnet(s);
    }
    void MagnetUI() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .45f)); var big = new Rect(W / 2 - 640, 150, 1280, 760); Sheet(big, "papel", 1, .7f); Tape(big.x + 90, big.y + 4, -5, 140); Tape(big.xMax - 90, big.y + 4, 5, 140); Ico(new Rect(big.x + 40, 166, 104, 104), (int)U.Ima);
        T(new Rect(big.x, 178, big.width, 56), "O ÍMÃ PUXA CABOS DE QUAL SALA?", 40, Verm, TextAnchor.MiddleCenter, 2); T(new Rect(big.x, 232, big.width, 34), "Clique na sala, ou use A e D. O número é quantos cabos dela ainda estão nos montes.", 24, Apag, TextAnchor.MiddleCenter, 3);
        for (int s = 0; s < World.Rooms; s++) {
            var r = new Rect(big.x + 40 + s % 4 * 304, 290 + s / 4 * 124, 288, 108); bool open = sectors[s].open, on = magnet == s; Shade(r, .3f, 4); Fill(r, on ? Hx(0xffe39a) : open && Over(r) ? Color.white : open ? Creme : Hx(0xcdbfa4), 10); Fill(new Rect(r.x + 10, r.y + 10, 22, r.height - 20), open ? World.SecCol[s] : A(Tinta, .25f), 6); Edge(r, on ? Verm : A(Tinta, .3f), on ? 5 : 2, 10);
            T(new Rect(r.x + 44, r.y + 10, 236, 38), World.Room[s], 27, open ? Tinta : Apag, TextAnchor.MiddleLeft, 2); if (open) { int n = Waiting(s); T(new Rect(r.x + 44, r.y + 52, 236, 40), n == 0 ? "nada nos montes" : n + (n == 1 ? " cabo" : " cabos"), 26, n == 0 ? Apag : Azul, TextAnchor.MiddleLeft, 1); if (on) T(new Rect(r.x + 150, r.y + 52, 126, 40), "escolhida", 24, Verm, TextAnchor.MiddleRight, 3); } else { T(new Rect(r.x + 44, r.y + 52, 200, 40), "fechada", 23, Apag, TextAnchor.MiddleLeft, 3); }
            if (Hit(r)) { bool same = magnet == s; SetMagnet(s); if (same) Open(Screen2.None); }
        }
        if (Plank(new Rect(W / 2 - 130, 822, 260, 60), "PRONTO  (R)")) Open(Screen2.None);
    }
    /// Plaquinha em cima do cinto: qual sala o ímã puxa e como trocar.
    void MagnetTag() {
        if (tool != 4 || carry > 0 || !sectors[magnet]) return; string s = "Ímã: " + World.Room[magnet] + ", " + Waiting(magnet) + " nos montes"; float w = Wide(s, 25, 1) + 250; var r = new Rect(W / 2 - w / 2, H - 206, w, 46); Shade(r, .35f, 4); Fill(r, Creme, 8); Fill(new Rect(r.x + 8, r.y + 8, 30, 30), World.SecCol[magnet], 6); T(new Rect(r.x + 48, r.y, w - 200, 46), s, 25, Tinta, TextAnchor.MiddleLeft, 1); Cap(new Rect(r.xMax - 188, r.y + 7, 32, 30), "R", 21); T(new Rect(r.xMax - 148, r.y, 144, 46), "trocar sala", 23, Azul, TextAnchor.MiddleLeft, 3);
    }
}
