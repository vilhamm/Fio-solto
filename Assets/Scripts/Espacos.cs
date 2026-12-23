using System;
using UnityEngine;

/// Três espaços de progresso, um em uso por vez, e a troca de nome.
public partial class Game {
    // ---------- saves ----------
    public const int Slots3 = 3; int slot, roomPick, swapTo = -1, swapAt, wipeAsk = -1; Action swapped; float wipeT; readonly SaveData[] peek = new SaveData[Slots3]; readonly bool[] peeked = new bool[Slots3];
    /// O primeiro espaço usa o nome antigo: o progresso de quem já jogava vira o Save 1.
    static string KeyOf(int k) => "fiosolto.galpao5" + (k == 0 ? "" : "." + (k + 1)); string Key => KeyOf(slot);
    static int Done(SaveData d) { int n = 0; foreach (var c in d.cables) if (c.a && c.b) n++; return n; }
    /// O que há no espaço: o que está em uso vem do jogo, os outros do que foi gravado. Nulo quando está vazio.
    SaveData Look3(int k) {
        if (k == slot && !Guest) return data.time > 5 ? data : null; if (peeked[k]) return peek[k]; peeked[k] = true; peek[k] = null;
        if (PlayerPrefs.HasKey(KeyOf(k))) try { var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KeyOf(k))); if (d != null && d.time > 5) peek[k] = d; } catch (Exception e) { Debug.LogWarning("Save " + (k + 1) + ": " + e.Message); }
        return peek[k];
    }
    int LinksOf(int k) { var d = Look3(k); return d == null ? 0 : d == data ? Linked : Done(d); }
    string Brief(int k) { var d = Look3(k); return d == null ? "vazio" : LinksOf(k) + " cabos"; }
    static string Clock(float s) { int m = (int)(s / 60); return m < 60 ? m + " min" : m / 60 + " h " + m % 60 + " min"; }
    /// Guarda o save em uso e abre outro. Com a sala aberta não troca.
    bool Use(int k) {
        if (Online || joining != null || k < 0 || k >= Slots3) return false; if (k == slot) return true;
        Save(); slot = k; Array.Clear(peeked, 0, Slots3); if (!test) { PlayerPrefs.SetInt("espaco", k); PlayerPrefs.Save(); } saveT = 0; toastT = popT = 0; Wipe(); Setup(!test); return true;
    }
    /// Troca de save com aviso na tela: montar o outro galpão leva alguns segundos e a tela para.
    void Swap(int k, Action then) { if (swapTo >= 0) return; if (k == slot) { then(); return; } if (Online || joining != null || k < 0 || k >= Slots3) return; swapTo = k; swapped = then; swapAt = Time.frameCount; }
    void TickSwap() { if (swapTo < 0 || Time.frameCount < swapAt + 3) return; int k = swapTo; var a = swapped; swapTo = -1; swapped = null; if (Use(k)) a(); }
    void SwapUI() { if (swapTo < 0) return; Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .6f)); var r = new Rect(W / 2 - 330, H / 2 - 80, 660, 160); Turn(-.8f, r.center); Sheet(r, "papel", 1, .7f); Tape(r.center.x, r.y + 2, -3, 130); T(r, "Abrindo o Save " + (swapTo + 1) + "...", 46, Verm, TextAnchor.MiddleCenter, 3); Flat(); }
    /// Apaga só este espaço.
    void Erase(int k) { if (Online || joining != null) return; PlayerPrefs.DeleteKey(KeyOf(k)); PlayerPrefs.Save(); Array.Clear(peeked, 0, Slots3); if (k == slot) { saveT = 0; Wipe(); Setup(false); } }
    void OpenSaves() { wipeAsk = -1; Array.Clear(peeked, 0, Slots3); Open(Screen2.Saves); }
    static Rect SaveCard(Rect r, int k) => new Rect(r.x + 60, r.y + 142 + k * 176, r.width - 120, 162);
    Rect SaveSheet => new Rect(W / 2 - 600, 96, 1200, 830); static Rect PlayBtn(Rect c) => new Rect(c.xMax - 300, c.y + 12, 280, 66); static Rect HostBtn(Rect c) => new Rect(c.xMax - 300, c.y + 84, 280, 66);
    void SavesUI() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .34f)); var r = SaveSheet; Turn(-.4f, r.center); Sheet(r, "cartolina", 1, .7f); Tape(r.x + 26, r.y + 14, -42, 130); Tape(r.xMax - 26, r.y + 14, 42, 130); bool free = !Online && joining == null;
        Ts(new Rect(r.x, r.y + 26, r.width, 64), "OS SEUS SAVES", 50, Verm, TextAnchor.MiddleCenter, 2, Hx(0xffc92e), 3); T(new Rect(r.x + 60, r.y + 92, r.width - 120, 36), free ? "Três galpões separados. Qualquer um serve para jogar sozinho ou com os amigos." : Hosting ? "A sala está aberta com o Save " + (slot + 1) + ". Feche a sala para trocar." : "Saia da sala para trocar de save.", 27, free ? Tinta : Verm, TextAnchor.MiddleCenter, 3);
        if (wipeAsk >= 0 && Time.realtimeSinceStartup - wipeT > 5) wipeAsk = -1;
        for (int k = 0; k < Slots3; k++) {
            var c = SaveCard(r, k); var d = Look3(k); int n = LinksOf(k); bool cur = k == slot; Sheet(c, cur ? "papel" : "pardo", 1, .4f); if (cur) Edge(c, Verm, 4, 6);
            var b = new Rect(c.x + 20, c.y + 21, 120, 120); Fill(b, d == null ? A(Apag, .35f) : cur ? Verm : Azul, 12); Edge(b, Tinta, 3, 12); Ts(b, (k + 1).ToString(), 84, Creme, TextAnchor.MiddleCenter, 2, new Color(0, 0, 0, .5f), 3);
            float x = b.xMax + 24, w = c.xMax - 324 - x; T(new Rect(x, c.y + 10, w, 44), "Save " + (k + 1) + (cur ? "  (em uso)" : ""), 35, cur ? Verm : Tinta, TextAnchor.MiddleLeft, 3);
            if (d == null) T(new Rect(x, c.y + 54, w, 60), "Vazio. Aqui começa um serviço do zero.", 27, Tinta, TextAnchor.UpperLeft, 3);
            else {
                T(new Rect(x, c.y + 50, w, 34), n + " de " + cables.Count + " cabos ligados  ·  " + Fmt(d.bytes), 27, Tinta, TextAnchor.MiddleLeft, 3); Bar(new Rect(x, c.y + 88, w - 20, 14), n / (float)cables.Count, Verde);
                T(new Rect(x, c.y + 110, w - 180, 38), Clock(d.time) + (d.when == "" || d.when == null ? "" : "  ·  " + d.when), 24, Tinta, TextAnchor.MiddleLeft, 3); if (free && Tag2(new Rect(x + w - 180, c.y + 112, 160, 36), wipeAsk == k ? "apagar mesmo?" : "apagar", Verm)) { if (wipeAsk == k) { wipeAsk = -1; Erase(k); return; } wipeAsk = k; wipeT = Time.realtimeSinceStartup; }
            }
            if (Plank(PlayBtn(c), Online && cur ? "VOLTAR AO JOGO" : d == null ? "COMEÇAR" : "JOGAR", "tabuavermelha", 28, free || cur, .3f)) { Swap(k, () => Open(Screen2.None)); return; }
            if (Plank(HostBtn(c), Hosting && cur ? "VER A SALA" : "ABRIR ONLINE", "tabuaverde", 25, free || Hosting && cur, -.3f)) { if (Hosting) { Open(Screen2.Room); return; } Swap(k, () => { Open(Screen2.Room); if (Named) hostSoon = true; else roomMsg = "Escreva o seu nome e clique em ABRIR SALA."; }); return; }
        }
        if (Plank(new Rect(r.center.x - 170, r.y + 722, 340, 84), "VOLTAR", "tabua", 30, true, .4f)) Open(Screen2.Menu); Flat();
    }

    // ---------- nome ----------
    /// given: o nome que vale na sala aberta, que pode ganhar um número se já houver outro igual.
    string given = "", typed = ""; Screen2 nameFrom = Screen2.Menu;
    void OpenName() { nameFrom = screen == Screen2.Room ? Screen2.Room : Screen2.Menu; typed = Named || Online ? MyName : ""; Open(Screen2.Nome); }
    Rect NameSheet => new Rect(W / 2 - 450, 230, 900, 560); static Rect NameField(Rect r) => new Rect(r.x + 350, r.y + 176, 490, 66); static Rect NameOk(Rect r) => new Rect(r.center.x - 390, r.yMax - 128, 440, 90);
    void NameUI() {
        var r = NameSheet; var ev = Event.current; bool enter = ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter); if (enter) ev.Use();
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .34f)); Sheet(r, "cartolina", 1, .7f); Tape(r.x + 26, r.y + 14, -42, 130); Tape(r.xMax - 26, r.y + 14, 42, 130); Ts(new Rect(r.x, r.y + 28, r.width, 64), "O SEU NOME", 50, Verm, TextAnchor.MiddleCenter, 2, Hx(0xffc92e), 3);
        string n = CleanName(typed); var f = new Rect(r.x + 60, r.y + 124, 256, 256); if (n != "") Face(f, n, myId, 14); else { Fill(f, new Color(1, 1, 1, .45f), 14); Edge(f, Tinta, 2, 14); T(f, "?", 130, Apag, TextAnchor.MiddleCenter, 3); }
        T(new Rect(r.x + 350, r.y + 126, 490, 44), "Como os amigos veem você", 30, Tinta, TextAnchor.MiddleLeft, 3); var t = Field(NameField(r), typed, 14, "Escreva aqui"); if (t != typed) typed = CleanName(t) == t.Trim() ? t : CleanName(t);
        T(new Rect(r.x + 350, r.y + 254, 490, 120), n == "" ? "Escreva pelo menos uma letra." : "O nome escolhe o seu personagem e a sua voz. O retrato ao lado já é o novo." + (Online ? " Vale na hora, sem sair da sala." : ""), 26, n == "" ? Verm : Tinta, TextAnchor.UpperLeft, 3);
        if (Plank(NameOk(r), "USAR ESTE NOME", "tabuavermelha", 32, n != "", -.4f) || enter && n != "") { SetName(n); Open(nameFrom); return; } if (Plank(new Rect(r.center.x + 80, r.yMax - 128, 310, 90), "VOLTAR", "tabua", 29, true, .4f)) Open(nameFrom);
    }
    /// Troca o meu nome. Na sala dos outros, quem decide o nome final é o dono.
    void SetName(string s) { s = CleanName(s); if (s == "") return; string old = MyName; nick = s; if (!test) { PlayerPrefs.SetString("nick", s); PlayerPrefs.Save(); } if (Guest) Ask('i', w => w.Write(s)); else if (Hosting) Rename(null, s, old); }
    /// Dois iguais na mesma sala: o segundo ganha um número.
    string Unique(string n, int id) { string n0 = n; for (int k = 2; id != 1 && n == MyName || mates.Exists(m => m.id != id && m.nick == n); k++) n = (n0.Length > 12 ? n0.Substring(0, 12) : n0) + " " + k; return n; }
    /// No dono da sala: vale para todos na mesma hora.
    void Rename(Mate m, string s, string old = null) {
        int id = m ? m.id : 1; old ??= m.nick; s = Unique(s, id); if (s == old) { if (!m) given = s; return; } Called(id, s); All(Pack('A', w => { w.Write((byte)id); w.Write(s); })); Card(); Everyone(() => Say(old + " agora é " + s + "."));
    }
    /// Alguém da sala passou a se chamar assim.
    void Called(int id, string s) { if (id == myId) given = s; else { var m = mates.Find(x => x.id == id); if (!m) return; if (hushed.Remove(m.nick)) hushed.Add(s); m.Rename(s); } if (id > 0 && id < crew.Length) crew[id].name = s; }
}
