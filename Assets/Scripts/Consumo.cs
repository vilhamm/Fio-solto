using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// Pacotes da vendinha: tantas unidades por tanto, quantas vezes quiser, depois de desbloquear o item.
public partial class Game {
    /// n unidades por pacote. O preço é "sec" segundos do sinal de agora, e nunca menos que "min". Comprar mais não encarece.
    class Pacote { public int n; public string what, said; public double min, sec; public bool full; }
    const string Yard = " chegaram na área de entrega.";
    static readonly Dictionary<U, Pacote> Packs = new Dictionary<U, Pacote> {
        { U.Velcro, new Pacote { n = 100, what = "tiras", said = "Mais 100 tiras de velcro.", min = 50e3, sec = 15 } },
        { U.Grafite, new Pacote { n = 10, what = "sopros", said = "Mais 10 sopros de grafite.", min = 10e6, sec = 30 } },
        { U.Cafe, new Pacote { n = 3, what = "goles", said = "Mais 3 goles de café: [G] toma sem esperar.", min = 300e3, sec = 30 } },
        // máquinas: os níveis vêm primeiro; depois do último, o preço dele vale para sempre
        { U.Caixa, new Pacote { n = 3, what = "geradores", said = "Mais três geradores" + Yard, full = true } },
        { U.Ar, new Pacote { n = 2, what = "ventiladores", said = "Mais dois ventiladores" + Yard, full = true } } };
    /// O pacote aparece quando o item já está em uso (fora da caixa). Nas máquinas, quando os níveis acabam.
    public bool PackOn(U id) => Packs.TryGetValue(id, out var p) && (p.full ? Bought(id) >= Up.All[id].Max : Lv(id) > 0);
    public double PackPrice(U id) { var p = Packs[id]; if (p.full) return Up.All[id].price[Up.All[id].Max - 1]; double v = Math.Max(p.min, rate * p.sec), m = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); return Math.Round(v / m) * m; }
    public bool CanPack(U id) => PackOn(id) && data.bytes + Credit >= PackPrice(id);
    string PackText(U id) => "+" + Packs[id].n + " " + Packs[id].what;
    int StockOf(U id) => id == U.Velcro ? data.ties : id == U.Grafite ? data.sprays : id == U.Cafe ? data.sips : id == U.Caixa ? data.unitStock : data.acStock;
    public bool BuyPack(U id) {
        if (!CanPack(id)) { Sound(130, .15f); return false; } if (Guest) { Ask('n', w => w.Write((byte)id)); return true; }
        var p = Packs[id]; data.bytes -= PackPrice(id); if (id == U.Velcro) data.ties += p.n; else if (id == U.Grafite) data.sprays += p.n; else if (id == U.Cafe) data.sips += p.n; else { if (id == U.Caixa) data.unitStock += p.n; else data.acStock += p.n; Horn(); } Sound(1100, .2f); Say(p.said); Save(); return true;
    }

    // ---------- teste ----------
    IEnumerator PackTest() {
        foreach (var u in Packs.Keys) { data.up[(int)u] = 0; } data.parcels.Clear(); Pending(); data.bytes = 1e18; data.ties = data.sprays = data.sips = data.unitStock = data.acStock = 0; foreach (var u in Packs.Keys) Check(!PackOn(u) && !BuyPack(u) && StockOf(u) == 0, "pacote fechado antes de desbloquear: " + u);
        Check(Buy(U.Velcro) && !PackOn(U.Velcro), "na caixa ainda não vende pacote"); while (boxes.Count > 0) Unpack(boxes[0]);
        foreach (var u in new[] { U.Velcro, U.Grafite, U.Cafe }) { data.up[(int)u] = 1; double pr = PackPrice(u); int n = StockOf(u); data.bytes = pr * 50.5; int k = 0; while (BuyPack(u)) k++; Check(k == 50 && StockOf(u) == n + 50 * Packs[u].n && PackPrice(u) == pr && Math.Abs(data.bytes - pr * .5) < pr * .01, u + ": 50 pacotes, sempre " + Fmt(pr) + ", tem " + StockOf(u)); }
        foreach (var u in new[] { U.Caixa, U.Ar }) { data.up[(int)u] = Up.All[u].Max - 1; Check(!PackOn(u), u + ": antes do último nível, sem pacote"); data.bytes = 1e18; Check(Buy(u) && !CanBuy(Up.All[u]) && PackOn(u), u + ": níveis completos abrem o pacote"); double pr = PackPrice(u); int n = StockOf(u); for (int i = 0; i < 60; i++) BuyPack(u); Check(StockOf(u) == n + 60 * Packs[u].n && PackPrice(u) == pr && Bought(u) == Up.All[u].Max, u + ": 60 pacotes a " + Fmt(pr) + ", na entrega " + StockOf(u)); }
        double r0 = rate; rate = 1e12; Check(PackPrice(U.Velcro) == 15e12 && PackPrice(U.Grafite) == 30e12, "o preço acompanha o sinal"); rate = r0;
        data.bytes = 0; data.up[(int)U.Fiado] = 0; Check(!BuyPack(U.Cafe), "sem dinheiro não leva"); int t0 = data.ties, s0 = data.sprays; Refill(); Check(data.ties == t0 && data.sprays == s0, "encher de graça não joga fora o que foi comprado");
        coffeeT = coffeeCd = 0; int g = data.sips; Sip(); Check(Coffee && data.sips == g, "o café da garrafa vem primeiro"); Sip(); Check(data.sips == g, "no pique não gasta gole"); coffeeT = 0; float cd = coffeeCd; Sip(); Check(Coffee && data.sips == g - 1 && coffeeCd == cd, "gole comprado não espera"); coffeeT = 0; data.sips = 0; Sip(); Check(!Coffee, "sem gole espera a garrafa"); coffeeCd = 0;
        // muitos ventiladores no mapa
        int was = machines.Count; var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 200; i++) { var a = i % 16 > 7 ? World.Centro(i % 16) : World.RoomAt(i % 16); Install(Try(2, 0, a + new Vector3(-4 + i / 16 * .6f, 0, 2 + i / 16 % 4), 15 * i, false), 0); } double ms = sw.Elapsed.TotalMilliseconds / 200; yield return null; yield return null; float f0 = Time.realtimeSinceStartup; int c0 = Time.frameCount; while (Time.frameCount < c0 + 40) yield return null; float fr = (Time.realtimeSinceStartup - f0) * 1000 / 40; Debug.Log("TESTE INFO 200 ventiladores a mais: pôr " + ms.ToString("0.0") + " ms cada, quadro " + fr.ToString("0.0") + " ms"); Check(ms < 40 && fr < 60, "200 ventiladores a mais não travam");
        for (int i = machines.Count - 1; i >= was; i--) { var m = machines[i]; machines.RemoveAt(i); if (m.wire) Destroy(m.wire); Destroy(m.gameObject); } Blowing(); yield return null;
        data.sips = 7; string js = JsonUtility.ToJson(data); Check(JsonUtility.FromJson<SaveData>(js).sips == 7 && JsonUtility.FromJson<SaveData>(js.Replace("\"sips\":7,", "")).sips == 0, "goles ficam no progresso, e progresso velho abre"); data.sips = 0; foreach (var u in Packs.Keys) data.up[(int)u] = 0; data.ties = data.sprays = data.unitStock = data.acStock = 0; Pending(); Changed();
    }
    /// Fotos da vendinha com pacotes: nível e pacote juntos, e nível completo.
    IEnumerator PackShots() {
        yield return null; yield return null; Open(Screen2.None); data.bytes = 40e9; foreach (var c in cables.GetRange(0, 60)) Link(c); foreach (var u in new[] { U.Velcro, U.Croche, U.Grafite, U.Cafe }) Give(u, 2); Give(U.Croche, 2); data.up[(int)U.Caixa] = 16; data.up[(int)U.Ar] = 22; data.sprays = 14; data.ties = 135; data.sips = 3; Recount(); toastT = popT = 0;
        area = 1; pick = U.Velcro; Open(Screen2.Shop); yield return Shot("c1-velcro"); area = 0; pick = U.Cafe; yield return Shot("c2-cafe"); data.bytes = 40e12; area = 2; pick = U.Caixa; yield return Shot("c3-gerador"); Open(Screen2.None); coffeeT = 0; coffeeCd = 60; tool = 6; toastT = popT = 0; yield return Shot("c4-hud"); Application.Quit();
    }
}
