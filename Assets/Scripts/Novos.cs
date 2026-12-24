using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// Botão, alavanca ou assento de um dos doze itens do bairro novo. "mine" acontece só na tela de quem usou.
public class Peca : Interactable {
    public U u; public int i; public bool mine;
    public override bool Ready => Game.I.PecaReady(this);
    public override string Prompt => Game.I.PecaPrompt(this);
    public override float Hold => u == U.Horta ? .5f : u == U.Paredao || u == U.Choque ? .4f : .15f;
    public override void Use() => Game.I.PecaUse(this);
}

/// Os doze itens da aba "Bairro novo": quem decide é o dono da sala; os outros recebem um resumo por segundo.
public partial class Game {
    // ---------- cargas: cabos que não estão na mão de ninguém ----------
    public const int GKombi = 200, GDrone = 201, GTiro = 202, Tiros = 8, GEstag = 210; readonly Dictionary<int, Mate> cargas = new Dictionary<int, Mate>();
    public Mate Carga(int id) {
        if (cargas.TryGetValue(id, out var m) && m) return m;
        if (id == GEstag) { m = Mate.Make(id, "Estagiário", EstQuadro, new Look { hair = global::Look.Hair.Cacheado, hairColor = new Color(.12f, .07f, .04f), shirt = new Color(.08f, .42f, .3f), trousers = new Color(.13f, .15f, .22f), hat = global::Look.Hat.Bone, hatColor = new Color(.9f, .55f, .05f), smile = true, glasses = global::Look.Glasses.Redondo }); m.name = "Estagiário"; } else { var g = new GameObject("Carga " + id); g.SetActive(false); m = g.AddComponent<Mate>(); m.eye = g.transform; m.id = id; m.nick = ""; }
        cargas[id] = m; return m;
    }
    int NaCarga(int id) => cargas.TryGetValue(id, out var m) && m ? m.held.Count : 0;
    void LimpaCargas() { foreach (var m in cargas.Values) if (m) { foreach (var p in m.held) p.held = false; m.held.Clear(); if (m.id == GEstag) Destroy(m.gameObject); } cargas.Remove(GEstag); foreach (var t in tiros) if (t.go) Destroy(t.go); tiros.Clear(); }
    static void Passa(List<Plug> de, Plug p, List<Plug> para, Mate dono) { de.Remove(p); para.Add(p); p.held = true; p.by = dono; p.taut = 0; }
    void PegaPara(Mate c, Plug p) { bool first = !p.cable.loose; p.cable.Release(); p.parked = false; p.held = true; p.taut = 0; p.by = c; c.held.Add(p); if (first) Settle(); }
    void Derrama(int id) { if (NaCarga(id) > 0) As(cargas[id], Spill); }
    /// Prende as pontas das cargas, em todos os computadores, depois que tudo andou.
    public void PrendeCargas() {
        foreach (var m in cargas.Values) if (m && m.id != GEstag) for (int i = 0; i < m.held.Count; i++) { var p = m.held[i]; Vector3 at;
            if (m.id == GKombi) at = Kombi.I.transform.TransformPoint(new Vector3(-.6f + i % 5 * .3f, 1.02f + i / 5 % 2 * .1f, -2 + i / 5 * .6f)); else if (m.id == GDrone) at = droneVe + new Vector3((i - (m.held.Count - 1) * .5f) * .12f, -.32f, 0); else at = tiroPos[m.id - GTiro] + new Vector3(i % 3 * .06f, i / 3 * .06f, 0);
            p.cable.Pin(p.end, at); }
    }

    // ---------- quem é quem ----------
    Mate Amigo(int id) => mates.Find(x => x.id == id);
    bool Tem(int id) => id == MyId || Amigo(id);
    Vector3 Onde(int id) { if (id == MyId) return player.transform.position; var m = Amigo(id); return m ? m.goal : player.transform.position; }
    string NomeDe(int id) { if (id == MyId) return MyName; var m = Amigo(id); return m ? m.nick : "Alguém"; }
    int ModoDe(int id) { if (id == MyId) return player.Carona; var m = Amigo(id); return m ? m.modo : 0; }
    IEnumerable<int> Todos() { yield return MyId; foreach (var m in mates.ToArray()) yield return m.id; }
    /// Faz uma ação com as mãos de um jogador; vale para o dono da sala também.
    void Para(int id, Action a) { bool c = crowd; crowd = false; try { if (id == MyId) a(); else { var m = Amigo(id); if (m) As(m, a); } } finally { crowd = c; } }
    void TrimTodos() { foreach (int id in Todos()) Para(id, TrimHeld); }
    int Motorista => player.ride && player.ride.kind == U.Frete ? MyId : mates.Find(m => m.ride && m.ride.kind == U.Frete)?.id ?? 0;

    // ---------- golpes: tudo o que acerta alguém faz o mesmo que o encontrão ----------
    readonly Queue<(int alvo, Vector3 v, int autor)> golpes = new Queue<(int, Vector3, int)>(); readonly Dictionary<int, float> imune = new Dictionary<int, float>(); public const float Imune = 3;
    void Bate(int alvo, Vector3 dir, int autor) { dir.y = 0; golpes.Enqueue((alvo, (dir.sqrMagnitude > .001f ? dir.normalized : Vector3.forward) * BlowPush, autor)); }
    bool Batidas() { bool any = false; while (golpes.Count > 0) { var (a, v, b) = golpes.Dequeue(); any |= Acerta(a, v, b); } return any; }
    /// Quem acabou de levar um golpe fica três segundos sem poder levar outro. Dentro da cabine da kombi ninguém alcança.
    bool Acerta(int alvo, Vector3 v, int autor) {
        if (imune.TryGetValue(alvo, out float t) && Time.time < t || Motorista == alvo || !Tem(alvo)) return false; imune[alvo] = Time.time + Imune; bool full = false; string by = NomeDe(autor), nome = NomeDe(alvo); var m = Amigo(alvo);
        Para(alvo, () => { full = held.Count > 0; Spill(); }); if (m) m.link?.Send(Pack('V', w => { W3(w, v); w.Write(by); w.Write(full); })); else { bool c = crowd; crowd = false; Bumped(v, by, full); crowd = c; }
        if (droneDono == alvo) SoltaDrone("O empurrão derrubou o controle: o Olho voador voltou para a base."); if (Tem(autor)) Para(autor, () => Told(null, nome, full)); return true;
    }

    // ---------- estado ----------
    static readonly string[] Lanches = { "pastel", "caldo de cana", "coxinha", "pão de queijo", "bolo de fubá" }, LancheFaz = { "mais força: +2 lugares e metade do peso", "pressa: todo mundo anda 15% mais", "nós se soltam ao pegar a ponta", "mãos rápidas: tudo pela metade do tempo", "a rede rende 15% mais" };
    public int lanche = -1; float lancheT, lancheCd, graveCd, choqueCd, estilT; public float graveShow; const int CartaSono = 480;
    static readonly (string nome, string regra, double vale, float dura, bool ousada)[] Cartas = {
        ("Sem ventilador", "Os ventiladores param por 10 minutos. Tudo rende o dobro.", 2, 600, false), ("Pé de chumbo", "Ninguém corre por 6 minutos. Tudo rende 50% mais.", 1.5, 360, false), ("Rede quente", "Racks 8 graus mais quentes por 8 minutos. Rende 60% mais.", 1.6, 480, false),
        ("Robôs de folga", "Os robôs param por 8 minutos. Tudo rende 40% mais.", 1.4, 480, false), ("Meia-luz", "Metade das lâmpadas por 6 minutos. Tudo rende 30% mais.", 1.3, 360, false), ("Calmaria", "Só coisa boa: 20% mais por 4 minutos.", 1.2, 240, false),
        ("Tudo ou nada", "O triplo por 5 minutos. Se um rack ou uma sala cair, acabou.", 3, 300, true), ("Corrida de cabos", "Liguem 15 cabos em 4 minutos e ganhem 10 minutos de renda.", 1, 240, true), ("Mãos de manteiga", "Metade dos cabos na mão por 6 minutos. Rende o dobro.", 2, 360, true) };
    int cartaOn = -1, cartaBase; float cartaT, cartaCd, votoT; int[] cartaOp = { -1, -1, -1 }; readonly int[] votoN = new int[3]; readonly Dictionary<int, int> votos = new Dictionary<int, int>(); bool trocou; int meuVoto = -1;
    bool Carta1(int k) => cartaOn == k;
    public bool SemCorrer => Carta1(1); public bool Folga => Carta1(3); public bool Fraca => Carta1(4); public static bool SemVento => I.Carta1(0);
    /// Quanto o calor de um rack muda: a carta esquenta, a hortelã refresca.
    public float Clima(int r) => (Carta1(2) ? 8 : 0) - (fria[r] > 0 ? 12 : 0);
    double NovosRende(int s) => (lanche == 4 ? 1.15 : 1) * (cartaOn >= 0 ? Cartas[cartaOn].vale : 1);
    int Lugares(int n) { if (lanche == 0) n += 2; return Carta1(8) ? Mathf.Max(1, n / 2) : n; }
    float Pressa => lanche == 1 ? 1.15f : 1; float Agil => lanche == 3 ? 2 : 1; bool Coxinha => lanche == 2;

    readonly float[] fria = new float[World.Rooms * World.PerRoom]; readonly Dictionary<int, GameObject> macos = new Dictionary<int, GameObject>();
    int gaDe = 8, gaPara = 9; public readonly float[] gk = new float[World.Rooms]; float gkT;
    public int droneDono; public Vector3 dronePos, droneVe; public float droneYaw, droneBat; float droneCd, droneSom; Vector3 droneAntes; List<Vector3> droneVolta; public static Vector3 DroneBase => World.PW(17.8f, 20.5f, 5.72f);
    static Vector3 EstQuadro => World.PW(33.6f, 38.5f, .05f);
    class Tiro { public int slot, tipo, autor; public Vector3 pos, vel; public float t; public GameObject go; public bool fim; } readonly List<Tiro> tiros = new List<Tiro>(); readonly Vector3[] tiroPos = new Vector3[Tiros];

    void ResetNovos() {
        ResetChefe(); ResetMonstros(); LimpaCargas(); lanche = -1; lancheT = lancheCd = graveCd = choqueCd = graveShow = 0; cartaOn = -1; cartaT = cartaCd = votoT = 0; votos.Clear(); trocou = false; meuVoto = -1; Array.Clear(fria, 0, fria.Length); foreach (var g in macos.Values) if (g) Destroy(g); macos.Clear(); Array.Clear(gk, 0, gk.Length); gaDe = 8; gaPara = 9;
        droneDono = 0; dronePos = droneVe = droneAntes = DroneBase; droneVolta = null; droneBat = 0; golpes.Clear(); imune.Clear(); estDono = estTar = 0; estOrd.Clear(); estAto = 0; estPausa = 0; estPos = Vector3.zero; paletFeito = "";
        if (data.canteiro == null || data.canteiro.Length != 4) data.canteiro = new int[4]; if (data.canteiroT == null || data.canteiroT.Length != 4) data.canteiroT = new float[4]; data.palete ??= new List<int>(); data.gambi ??= new List<int>();
        data.palete.RemoveAll(c => c / 10 < 1 || c / 10 > 2 || c % 10 > 3); data.gambi.RemoveAll(c => c < 0 || c / 100 >= World.Rooms || c % 100 >= World.Rooms || c / 100 == c % 100);
    }

    // ---------- botões ----------
    int Baldes => 1 + Lv(U.Horta);
    public bool PecaReady(Peca p) {
        if (!Has(p.u) || carry > 0 || (who ? (bool)who.ride || who.modo != 0 : player.ride || player.modo != 0)) return false; int lv = Lv(p.u); switch (p.u) {
            case U.Cardapio: return p.i < Up.Pratos[lv]; case U.Horta: return p.i < Baldes; case U.Tirolesa: return p.i < Up.Descidas[lv];
            case U.Frete: return p.i == 1 ? Assento() >= 0 : held.Count > 0 || NaCarga(GKombi) > 0; default: return true;
        }
    }
    string Seg(float t) => Mathf.CeilToInt(t) + " s";
    public string PecaPrompt(Peca p) { int lv = Lv(p.u); switch (p.u) {
        case U.Cardapio: return lancheCd > 0 ? "A chapa esfria: " + Seg(lancheCd) : Maiusc(Lanches[p.i]) + " para a turma: " + LancheFaz[p.i];
        case U.Paredao: return graveCd > 0 ? "As caixas descansam: " + Seg(graveCd) : "Soltar o grave";
        case U.Choque: return choqueCd > 0 ? "Carregando: " + Seg(choqueCd) : "Dar choque no rack que mais precisa";
        case U.Estagiario: return (estDono == MyId && (estTar & 1 << p.i) != 0 ? "Esquecer: " : "Ensinar: ") + Tarefas[p.i];
        case U.Carta: return cartaOn >= 0 ? "Valendo: " + Cartas[cartaOn].nome : votoT > 0 ? "Escolha com J, K ou L" : cartaCd > 0 ? "O robô embaralha: " + Seg(cartaCd) : "Pedir três cartas ao robô";
        case U.Drone: return droneDono != 0 ? NomeDe(droneDono) + " está pilotando" : (dronePos - DroneBase).sqrMagnitude > .1f ? "Olho voador voltando" : droneBat < 5 ? "Bateria carregando" : "Pilotar o Olho voador";
        case U.Gambiarra: return p.i == 0 ? "Quem ajuda: " + World.Room[gaDe] + " (trocar)" : p.i == 1 ? "Quem recebe: " + World.Room[gaPara] + " (trocar)" : data.gambi.Contains(gaDe * 100 + gaPara) ? "Desligar esta gambiarra" : "Ligar as duas salas (" + data.gambi.Count + " de " + Up.Fios[lv] + ")";
        case U.Horta: { int e = data.canteiro[p.i]; return e == 0 ? "Plantar hortelã" : e == 1 ? "Regar" : e == 2 ? "Crescendo: " + Seg(data.canteiroT[p.i]) : "Colher hortelã"; }
        case U.Estilingue: return "Usar o estilingue"; case U.Tirolesa: return "Descer até a " + World.Room[8 + p.i];
        case U.Frete: return p.i == 1 ? "Subir na caçamba" : held.Count > 0 ? "Pôr os cabos na caçamba (" + NaCarga(GKombi) + " de " + Up.Cacamba[lv] + ")" : "Pegar cabos da caçamba (" + NaCarga(GKombi) + ")";
    } return ""; }
    static string Maiusc(string s) => char.ToUpper(s[0]) + s.Substring(1);
    public void PecaUse(Peca p) { int lv = Lv(p.u); switch (p.u) {
        case U.Cardapio: if (lancheCd > 0) { Buzz("A Fominha ainda está limpando a chapa: " + Seg(lancheCd) + "."); break; } lanche = p.i; lancheT = Up.Lanche[lv]; lancheCd = lancheT + 60; Everyone(() => { Sound(520, .1f); Sound(780, .25f); Say(Maiusc(Lanches[lanche]) + " na mesa por " + Seg(lancheT) + ": " + LancheFaz[lanche] + "."); }); Recount(); break;
        case U.Paredao: Grave(lv); break;
        case U.Choque: { if (choqueCd > 0) { Buzz("O aparelho recarrega em " + Seg(choqueCd) + "."); break; } Rack r = null; foreach (var q in racks) if ((q.broken || q.off) && sectors[q.sector].open && (!r || q.broken && !r.broken)) r = q; if (!r) Buzz("Nenhum rack parado. Guarde o choque."); else Choca(r); break; }
        case U.Estagiario: Ensina(p.i); break;
        case U.Carta: AbreCartas(); break;
        case U.Drone: if (droneDono != 0 || (dronePos - DroneBase).sqrMagnitude > .1f || droneBat < 5) Buzz(PecaPrompt(p) + "."); else if (held.Count > 0) Buzz("Solte os cabos antes: o controle pede as duas mãos."); else Pede(2); break;
        case U.Gambiarra: Gambiarra(p.i); break;
        case U.Horta: Canteiro(p.i); break;
        case U.Estilingue: player.Entra(2, p.i); break;
        case U.Tirolesa: player.Entra(1, p.i); break;
        case U.Frete: if (p.i == 1) player.Entra(4, Assento()); else Cacamba(); break;
    } }

    // ---------- pedidos: iguais para o dono da sala e para os convidados ----------
    public void Pede(int op, int a = 0, Vector3 p = default, Vector3 v = default) { if (Guest) Ask('B', w => { w.Write((byte)op); w.Write((short)a); W3(w, p); W3(w, v); }); else Faz(op, a, p, v); }
    void Faz(int op, int a, Vector3 p, Vector3 v) { int eu = who ? who.id : MyId; switch (op) {
        case 1: Atira(a, p, v); break;
        case 2: if (Has(U.Drone) && droneDono == 0 && (dronePos - DroneBase).sqrMagnitude < .1f && droneBat >= 5) { droneDono = eu; droneYaw = 0; droneAntes = dronePos; Sound(900, .2f); Say("WASD voa, Espaço sobe, Ctrl desce, E pega a ponta, Q solta, F volta."); } break;
        case 3: if (droneDono == eu) SoltaDrone(null); break;
        case 4: if (droneDono == eu) DronePega(); break;
        case 5: if (droneDono == eu) Derrama(GDrone); break;
        case 6: if (Riding(U.Empilhadeira) && carry == 0 && data.palete.Count > 0) { int n = data.palete.Count - 1, c = data.palete[n]; data.palete.RemoveAt(n); carry = c / 10; carryLv = c % 10; moving = null; turn = 0; Sound(300, .1f); Say("Escolha o lugar e ponha com E."); } break;
        case 7: if (Has(U.Horta) && data.hortela > 0 && a >= 0 && a < racks.Count) Pendura(racks[a]); break;
        case 8: if (Has(U.Choque) && a >= 0 && a < racks.Count && (racks[a].broken || racks[a].off)) { if (choqueCd > 0) Buzz("O choque recarrega em " + Seg(choqueCd) + "."); else Choca(racks[a]); } break;
        case 9: if (votoT > 0 && a >= 0 && a < 3) { votos[eu] = a; Conta(); } break;
        case 10: if (votoT > 0 && Lv(U.Carta) > 2 && !trocou) { trocou = true; votos.Clear(); Sorteia(); Everyone(() => { Say(NomeDe(eu) + " pediu outras três cartas."); Sound(620, .15f); }); } break;
        case 11: if (Has(U.Tirolesa)) foreach (int id in Todos()) if (id != eu) { var d = Onde(id) - p; if (Mathf.Abs(d.y) > 1.3f) continue; d.y = 0; if (d.magnitude < 1.3f) Bate(id, d + v * .6f, eu); } break;
        case 12: if (Riding(U.Frete)) Everyone(() => { Sound(392, .4f); Sound(494, .4f); }); break;
    } }
    /// Recado só de imagem e som, para todos verem na hora.
    void Mostra(Action<BinaryWriter> f) { if (Hosting && mates.Count > 0) All(Pack('B', f)); }
    void FromMostra(BinaryReader r) { switch (r.ReadByte()) {
        case 1: { int s = r.ReadByte() % Tiros, tipo = r.ReadByte(); NasceTiro(s, tipo, r.ReadByte(), R3(r), R3(r)); break; }
        case 2: { int s = r.ReadByte() % Tiros; tiroPos[s] = R3(r); foreach (var t in tiros.ToArray()) if (t.slot == s) { tiros.Remove(t); if (t.go) Destroy(t.go); } Sound(160, .1f, .2f); break; }
        case 3: graveShow = 1.8f; break;
        case 5: { int k = r.ReadByte(); if (k < racks.Count) Faisca(racks[k]); break; }
    } }
    void Faisca(Rack r) { foreach (var q in r.ports) if (q.id % 5 == 0) Spark(q); }

    // ---------- paredão, choque, horta, gambiarra ----------
    public static Vector3 PistaAt => World.PW(9, 41); public static Vector3 CaixasAt => World.PW(5.73f, 36.33f);
    void Grave(int lv) {
        if (graveCd > 0) { Buzz("As caixas descansam por mais " + Seg(graveCd) + "."); return; } graveCd = 60; graveShow = 1.8f; Mostra(w => w.Write((byte)3)); int eu = who ? who.id : MyId, nos = 0, tremeu = 0; float raio = Up.Grave[lv]; var at = CaixasAt;
        foreach (var c in cables) { if (c.done || c.tied) continue; var q = c.loose ? c.plugs[0].port ? c.End(1) : c.End(0) : World.piles[c.heap].at; if (Mathf.Abs(q.y - at.y) > 2.5f || Flat(q, at) > raio) continue; if (c.knots > 0) { int left = lv > 2 ? 0 : Mathf.Max(0, c.knots - lv); nos += c.knots - left; if (left == 0) c.Untangle(); else c.knots = left; } if (c.loose && tremeu < 14 && !c.plugs[0].held && !c.plugs[1].held) { tremeu++; var v = (Vector3.up * 2.2f + new Vector3(UnityEngine.Random.Range(-1f, 1), 0, UnityEngine.Random.Range(-1f, 1))); c.Fling(v); Flung(c, v); } }
        if (nos > 0) Earn(rate * Math.Min(nos, 12), nos == 1 ? "1 nó solto no grave" : nos + " nós soltos no grave"); Everyone(() => { Sound(42, 1.1f, .6f); Sound(58, .8f, .5f); Say(NomeDe(eu) + " soltou o grave" + (nos > 0 ? ": " + nos + (nos == 1 ? " nó se desfez." : " nós se desfizeram.") : ". Até os montes tremeram.")); });
        foreach (int id in Todos()) if (id != eu) { var d = Onde(id) - PistaAt; if (Mathf.Abs(d.y) < 1.5f && Mathf.Abs(d.x) < 2.6f && Mathf.Abs(d.z) < 2.6f) Bate(id, Onde(id) - at, eu); } Changed();
    }
    void Choca(Rack r) {
        int lv = Lv(U.Choque), n = 0; choqueCd = Up.Recarga[lv]; foreach (var q in racks) if (q == r || lv > 1 && q.sector == r.sector && (lv > 2 || (q.transform.position - r.transform.position).magnitude < 4.6f)) { if (!q.broken && !q.off && q != r) continue; q.broken = q.off = false; q.temp = 20; n++; int k = q.index; Mostra(w => { w.Write((byte)5); w.Write((byte)k); }); Faisca(q); }
        Everyone(() => { Sound(1400, .08f); Sound(90, .35f, .5f); Say(n == 1 ? "Afastem-se! O rack " + r.Letter + " da " + World.Room[r.sector] + " voltou." : "Afastem-se! " + n + " racks da " + World.Room[r.sector] + " voltaram."); }); Changed();
    }
    void Canteiro(int i) {
        int e = data.canteiro[i]; if (e == 0) { data.canteiro[i] = 1; Say("Hortelã plantada. Agora regue."); Sound(260, .12f); } else if (e == 1) { data.canteiro[i] = 2; data.canteiroT[i] = Up.Cresce[Lv(U.Horta)]; Say("Regada: fica pronta em " + Seg(data.canteiroT[i]) + "."); Sound(700, .2f, .15f); }
        else if (e == 3) { if (data.hortela >= 12) { Buzz("A cesta está cheia. Pendure hortelã num rack com a tecla H."); return; } data.canteiro[i] = 0; data.hortela = Mathf.Min(12, data.hortela + 2); Say("Dois maços de hortelã na cesta. Perto de um rack, H pendura um."); Sound(880, .2f); } else Buzz("Ainda cresce por " + Seg(data.canteiroT[i]) + ".");
    }
    void Pendura(Rack r) { data.hortela--; int n = 0; foreach (var q in racks) { var d = q.transform.position - r.transform.position; if (Mathf.Abs(d.y) > 2) continue; d.y = 0; if (d.magnitude <= 4) { fria[q.index] = q == r ? 180.5f : Mathf.Max(fria[q.index], 180); n++; } } macosDe.Add(r.index); Sound(990, .2f); Say(n == 1 ? "Hortelã no rack " + r.Letter + ": 12 graus a menos por 3 minutos." : "Hortelã no rack " + r.Letter + ": " + n + " racks 12 graus mais frescos por 3 minutos."); }
    readonly HashSet<int> macosDe = new HashSet<int>();
    int Gira(int s, int fora) { for (int k = 1; k <= World.Rooms; k++) { int q = (s + k) % World.Rooms; if (q != fora && sectors[q].open) return q; } return s; }
    float Sobra(int s) => sectors[s].On ? Mathf.Max(0, sectors[s].Limit - gk[s] - sectors[s].Load) : 0;
    void Gambiarra(int i) {
        if (i == 0) { gaDe = Gira(gaDe, gaPara); Say(World.Room[gaDe] + " ajuda. Sobram " + N1(Sobra(gaDe)) + " kW lá."); Sound(500, .06f); return; } if (i == 1) { gaPara = Gira(gaPara, gaDe); var s = sectors[gaPara]; Say(World.Room[gaPara] + " recebe. Gasta " + N1(s.Load) + " de " + N1(s.Limit) + " kW."); Sound(560, .06f); return; }
        int k = gaDe * 100 + gaPara; if (data.gambi.Remove(k)) { Say("Gambiarra desfeita."); Sound(200, .2f); } else if (data.gambi.Count >= Up.Fios[Lv(U.Gambiarra)]) { Buzz("Não tem mais fio. Desligue outra gambiarra ou melhore na vendinha."); return; } else if (!sectors[gaDe].open || !sectors[gaPara].open) { Buzz("As duas salas precisam estar abertas."); return; } else { data.gambi.Add(k); Everyone(() => { Sound(1200, .06f); Sound(110, .3f); Say("Gambiarra: " + World.Room[gaDe] + " manda até " + N1(Up.KwFio[Lv(U.Gambiarra)]) + " kW para " + World.Room[gaPara] + "."); }); } Puxa(); Changed();
    }
    /// Reparte a energia que sobra. A sala que ajuda nunca fica sem o que ela mesma gasta.
    void Puxa() {
        var novo = new float[World.Rooms]; if (Has(U.Gambiarra)) for (int i = 0; i < data.gambi.Count && i < Up.Fios[Lv(U.Gambiarra)]; i++) { int a = data.gambi[i] / 100, b = data.gambi[i] % 100; var s = sectors[a]; if (!s.On) continue; float sobra = Mathf.Max(0, s.Limit - gk[a] - s.Load * 1.04f + Mathf.Min(0, novo[a])), v = Mathf.Min(Up.KwFio[Lv(U.Gambiarra)], sobra); novo[a] -= v; novo[b] += v; }
        Array.Copy(novo, gk, gk.Length);
    }

    // ---------- cartas do robô ----------
    int Falhas() { int n = 0; foreach (var r in racks) if (r.broken || r.off) n++; foreach (var s in sectors) if (s.tripped) n++; return n; }
    void AbreCartas() {
        if (cartaOn >= 0) { Buzz("Uma carta por vez: " + Cartas[cartaOn].nome + " vale por mais " + Seg(cartaT) + "."); return; } if (votoT > 0) { Say("Escolha com J, K ou L."); return; } if (cartaCd > 0) { Buzz("O robô ainda embaralha: " + Seg(cartaCd) + "."); return; }
        votos.Clear(); trocou = false; votoT = 15; Sorteia(); int eu = who ? who.id : MyId; Everyone(() => { Sound(700, .1f); Sound(930, .25f); Say(NomeDe(eu) + " pediu cartas. Votem com J, K ou L."); });
    }
    void Sorteia() {
        var l = new List<int>(); int soltos = 0; foreach (var c in cables) if (!c.done && sectors[c.sector].open) soltos++; for (int k = 0; k < Cartas.Length; k++) if ((!Cartas[k].ousada || Lv(U.Carta) > 1) && (k != 7 || soltos >= 15) && Array.IndexOf(cartaOp, k) < 0) l.Add(k);
        for (int i = 0; i < 3; i++) { var q = i == 2 ? l.FindAll(k => Cartas[k].ousada) : l; if (q.Count == 0) q = l; cartaOp[i] = q[Dice(q.Count)]; l.Remove(cartaOp[i]); } Conta();
    }
    void Conta() { Array.Clear(votoN, 0, 3); foreach (int v in votos.Values) votoN[v]++; }
    void TickCarta(float dt) {
        if (votoT > 0) {
            votoT -= dt; if (votoT > 0 && votos.Count < 1 + mates.Count) return; votoT = 0; if (votos.Count == 0) { cartaCd = 20; Say("Ninguém escolheu. O robô guardou as cartas."); return; }
            int top = Mathf.Max(votoN[0], votoN[1], votoN[2]); var e = new List<int>(); for (int i = 0; i < 3; i++) if (votoN[i] == top) e.Add(cartaOp[i]); Comeca(e[Dice(e.Count)]); return;
        }
        if (cartaOn < 0) { cartaCd = Mathf.Max(0, cartaCd - dt); return; } cartaT -= dt; if (cartaOn == 6) { int f = Falhas(); if (f > cartaBase) { Acaba("Caiu! A carta Tudo ou nada acabou antes da hora."); return; } cartaBase = f; }
        if (cartaOn == 7 && Linked - cartaBase >= 15) { Earn(rate * 600, "Corrida de cabos"); Acaba("Quinze cabos a tempo! O robô pagou 10 minutos de renda."); return; } if (cartaT <= 0) Acaba(cartaOn == 7 ? "O tempo da corrida acabou: " + Mathf.Max(0, Linked - cartaBase) + " de 15 cabos." : "A carta " + Cartas[cartaOn].nome + " acabou.");
    }
    void Comeca(int k) { cartaOn = k; cartaT = Cartas[k].dura; cartaBase = k == 7 ? Linked : Falhas(); Say("Carta da turma: " + Cartas[k].nome + ". " + Cartas[k].regra); Sound(1100, .3f); if (k == 8) TrimTodos(); if (k == 0) Blowing(); Recount(); }
    void Acaba(string s) { cartaOn = -1; cartaT = 0; cartaCd = CartaSono; Say(s); Sound(440, .3f); Recount(); }

    // ---------- kombi e empilhadeira ----------
    Vector3 kombiAntes; float kombiV, kombiDesde; int kombiM; Vector3 kombiDir;
    int Assento() { for (int i = 0; i < 6; i++) { bool livre = true; foreach (int id in Todos()) if (ModoDe(id) == 249 + i) livre = false; if (livre) return i; } return -1; }
    void Cacamba() {
        var c = Carga(GKombi); int cabe = Up.Cacamba[Lv(U.Frete)], n = 0; if (held.Count > 0) { foreach (var p in held.ToArray()) if (c.held.Count < cabe) { Passa(held, p, c.held, c); n++; } if (n == 0) Buzz("A caçamba está cheia."); else { Sound(200, .15f); Say(n == 1 ? "Uma ponta na caçamba." : n + " pontas na caçamba."); } return; }
        var at = Onde(who ? who.id : MyId); c.held.Sort((a, b) => (a.target.transform.position - at).sqrMagnitude.CompareTo((b.target.transform.position - at).sqrMagnitude)); foreach (var p in c.held.ToArray()) if (Fits(p) && !(held.Contains(p.Other) && !Has(U.Par))) { Passa(c.held, p, held, who); n++; } held.Reverse(); if (n == 0) Buzz("Sem lugar nas mãos."); else { Sound(420, .1f); Say(n == 1 ? "Você pegou uma ponta." : "Você pegou " + n + " pontas."); }
    }
    void TickKombi(float dt) {
        if (!Kombi.I || dt <= 0) return; var t = Kombi.I.transform; var d = t.position - kombiAntes; kombiAntes = t.position; d.y = 0; float v = d.magnitude / dt; if (v > 30) v = 0; kombiV = Mathf.Lerp(kombiV, v, .35f); if (d.sqrMagnitude > 1e-6f) { kombiDir = d.normalized; float g = Vector3.Dot(d, t.forward) / .36f * Mathf.Rad2Deg; if (v < 30) foreach (var r in Kombi.I.rodas) foreach (Transform w in r) w.localRotation = Quaternion.AngleAxis(g, Vector3.right) * w.localRotation; } int m = Motorista; if (m != kombiM) { kombiM = m; kombiDesde = Time.time; } if (Guest || m == 0 || kombiV < 1.5f || Time.time - kombiDesde < .4f) return;
        foreach (int id in Todos()) { if (id == m || ModoDe(id) >= 249 && ModoDe(id) < 255) continue; var p = t.InverseTransformPoint(Onde(id)); if (Mathf.Abs(p.x) < 1.27f && Mathf.Abs(p.z) < 2.65f && p.y > -1 && p.y < .7f) Bate(id, t.right * (p.x < 0 ? -1 : 1) + kombiDir * .5f, m); }
    }
    /// Com o garfo, a máquina que foi para a mão desce direto para o palete.
    void Garfo(Interactable t, int antes) {
        if (Has(U.Empilhadeira) && Riding(U.Empilhadeira) && t is Crate cx && data.bag.Count > antes) { GarfoCaixa(cx.kind, data.bag.Count - antes); return; } if (!Riding(U.Empilhadeira) || carry < 1 || carry > 2) return; if (data.palete.Count >= Up.Garfo[Lv(U.Empilhadeira)]) { Buzz("O palete está cheio. R tira a de cima."); return; }
        int n = data.bag.Count; StoreHand(); if (data.bag.Count <= n) return; int c = data.bag[data.bag.Count - 1]; data.bag.RemoveAt(data.bag.Count - 1); data.palete.Add(c); Sound(180, .2f); Say(BagName[c / 10] + " no palete: " + data.palete.Count + " de " + Up.Garfo[Lv(U.Empilhadeira)] + ". R tira a de cima.");
    }
    /// Caixa de compras com a empilhadeira: enche o palete com o que acabou de entrar no inventário.
    void GarfoCaixa(int kind, int n) { int c0 = data.palete.Count; while (n-- > 0 && data.palete.Count < Up.Garfo[Lv(U.Empilhadeira)]) { int i = data.bag.LastIndexOf(kind * 10); if (i < 0) break; data.bag.RemoveAt(i); data.palete.Add(kind * 10); } if (data.palete.Count > c0) Say(data.palete.Count + " no palete. R tira a de cima, E põe no lugar."); }

    // ---------- estilingue ----------
    readonly Dictionary<int, float> tiroCd = new Dictionary<int, float>(); public const float Puxo = 9.8f;
    void Atira(int tipo, Vector3 p, Vector3 v) {
        if (!Has(U.Estilingue)) return; int eu = who ? who.id : MyId; if (tiroCd.TryGetValue(eu, out float cd) && Time.time < cd) return; int lv = Lv(U.Estilingue), s = 0; while (s < Tiros && (tiros.Exists(t => t.slot == s) || NaCarga(GTiro + s) > 0)) s++; if (s == Tiros) return; if ((p - Onde(eu)).magnitude > 4) return;
        v = Vector3.ClampMagnitude(v, Mathf.Sqrt(Up.Longe[lv] * Puxo) * 1.02f); int n = 0; if (tipo == 0) { if (held.Count == 0) { Buzz("Sem cabos na mão para mandar. R troca para a bola de estopa."); return; } var c = Carga(GTiro + s); tiroPos[s] = p; for (int i = held.Count - 1; i >= 0 && n < Up.Maco[lv]; i--) { Passa(held, held[i], c.held, c); n++; } }
        tiroCd[eu] = Time.time + 1.1f; NasceTiro(s, tipo, eu, p, v); Mostra(w => { w.Write((byte)1); w.Write((byte)s); w.Write((byte)tipo); w.Write((byte)eu); W3(w, p); W3(w, v); }); Everyone(() => Sound(260, .12f));
    }
    void NasceTiro(int s, int tipo, int autor, Vector3 p, Vector3 v) { var g = World.Bola(tipo); g.transform.position = p; tiroPos[s] = p; tiros.Add(new Tiro { slot = s, tipo = tipo, autor = autor, pos = p, vel = v, go = g }); }
    void TickTiros(float dt) {
        foreach (var t in tiros.ToArray()) {
            if (!t.fim) for (int k = 0; k < 3 && !t.fim; k++) { float h = dt / 3; t.t += h; t.vel += Vector3.down * Puxo * h; var d = t.vel * h; if (Physics.SphereCast(t.pos, .1f, d.normalized, out var w, d.magnitude, Player.Mask, QueryTriggerInteraction.Ignore) && !w.collider.GetComponent<Plug>()) { t.pos += d.normalized * w.distance; t.fim = true; } else t.pos += d; tiroPos[t.slot] = t.pos; if (!Guest && Pegou(t)) t.fim = true; if (t.t > 7 || t.pos.y < -3) t.fim = true; }
            else t.t += dt; if (t.go) { t.go.transform.position = t.pos; t.go.transform.Rotate(400 * dt, 200 * dt, 0); }
            if (t.fim && !Guest) { Derrama(GTiro + t.slot); tiros.Remove(t); Destroy(t.go); int s = t.slot; var at = t.pos; Mostra(w => { w.Write((byte)2); w.Write((byte)s); W3(w, at); }); Sound(160, .1f, .2f); } else if (Guest && t.t > 9) { tiros.Remove(t); Destroy(t.go); }
        }
    }
    bool Pegou(Tiro t) {
        if (t.tipo == 1 && ChefeDePe && PertoDoChefe(t.pos, 1.1f)) { FereChefe(t.autor, t.vel); return true; }
        if (t.tipo == 1 && Has(U.Drone) && (dronePos - DroneBase).sqrMagnitude > .1f && (dronePos - t.pos).magnitude < .75f) { if (droneDono > 0) SoltaDrone("Bolada certeira! O Olho voador voltou para a base."); Derrama(GDrone); Para(t.autor, () => Say("Na mosca: você derrubou o Olho voador.")); return true; }
        foreach (int id in Todos()) { if (id == t.autor) continue; float d = (Onde(id) + Vector3.up * 1.1f - t.pos).magnitude; if (t.tipo == 1) { if (d < .8f) { Bate(id, t.vel, t.autor); return true; } continue; } if (d > 1.25f) continue;
            var c = Carga(GTiro + t.slot); int n = 0; Para(id, () => { if (carry > 0) return; foreach (var p in c.held.ToArray()) if (Fits(p) && !(held.Contains(p.Other) && !Has(U.Par))) { Passa(c.held, p, held, who); n++; } if (n > 0) { Sound(660, .15f); Say("Você pegou no ar " + (n == 1 ? "uma ponta" : n + " pontas") + " de " + NomeDe(t.autor) + "."); } }); if (n > 0) { string nome = NomeDe(id); Para(t.autor, () => Say(nome + " pegou " + (n == 1 ? "a ponta" : n + " pontas") + " no ar.")); return true; } }
        return false;
    }

    // ---------- Olho voador ----------
    void SoltaDrone(string s) { if (droneDono == 0) return; int d = droneDono; droneDono = 0; droneVolta = null; if (s != null && Tem(d)) Para(d, () => { Buzz(s); }); }
    void DronePega() {
        var c = Carga(GDrone); if (c.held.Count >= Up.Garra[Lv(U.Drone)]) { Buzz("As garras estão cheias. Q solta."); return; } Plug best = null; float bd = 2; foreach (var k in cables) { if (k.done || !sectors[k.sector].open) continue; foreach (var p in k.plugs) { if (!p.Ready || p.parked || p.held || p.port) continue; float d = (p.transform.position - dronePos).magnitude; if (d < 2 && k.knots > 0) d = 1.99f; if (d < bd) { bd = d; best = p; } } }
        if (!best) { Buzz("Nenhuma ponta por perto. Chegue mais."); return; } if (best.cable.knots > 0) { Buzz("Essa ponta tem nó: precisa de mãos."); return; } PegaPara(c, best); Sound(760, .1f); Say("Ponta " + best.target.Label + " da " + World.Room[best.cable.sector] + " nas garras.");
    }
    void TickDrone(float dt) {
        if (!Has(U.Drone)) return; float max = Up.Bateria[Lv(U.Drone)]; droneCd -= dt;
        if (droneDono > 0) {
            if (!Tem(droneDono)) { SoltaDrone(null); return; } droneBat -= dt; if (droneBat <= 0) { SoltaDrone("Bateria no fim: o Olho voador voltou sozinho."); return; }
            var d = dronePos - droneAntes; droneAntes = dronePos; if (d.magnitude / Mathf.Max(dt, .001f) > 2.5f) droneSom = .35f; droneSom -= dt; if (droneSom > 0 && droneCd <= 0 && ChefeDePe && PertoDoChefe(dronePos, 1.4f)) { FereChefe(droneDono, d); droneCd = 2; } if (droneSom > 0 && droneCd <= 0) foreach (int id in Todos()) if (id != droneDono && (Onde(id) + Vector3.up * 1.2f - dronePos).magnitude < 1) { int antes = golpes.Count; if (imune.TryGetValue(id, out float im) && Time.time < im) continue; Bate(id, d, droneDono); droneCd = 4; break; } return;
        }
        if ((dronePos - DroneBase).sqrMagnitude < .02f) { dronePos = droneAntes = DroneBase; droneBat = Mathf.Min(max, droneBat + dt * max / 15); return; }
        if (droneVolta == null) { var chao = dronePos; chao.y = chao.y > 4.3f ? 4.5f : 0; droneVolta = World.Path(chao, World.PW(17.8f, 21.6f, 4.5f)) ?? new List<Vector3>(); for (int i = 0; i < droneVolta.Count; i++) droneVolta[i] += Vector3.up * 1.9f; if (droneVolta.Count > 0) droneVolta.RemoveAt(0); droneVolta.Add(DroneBase); }
        float go = 11 * dt; while (go > 0 && droneVolta.Count > 0) { float l = (droneVolta[0] - dronePos).magnitude; if (l <= go) { dronePos = droneVolta[0]; droneVolta.RemoveAt(0); go -= l; if (droneVolta.Count == 1) Derrama(GDrone); } else { var d = droneVolta[0] - dronePos; droneYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; dronePos += d / l * go; go = 0; } } droneAntes = dronePos;
    }

    // ---------- estagiário ----------
    static readonly string[] Tarefas = { "carregar e ligar cabos", "limpar", "prender com velcro" }; int estDono, estTar, estAto, estI; readonly List<int> estOrd = new List<int>(); Vector3 estPos, estAlvo; float estYaw, estPausa, estPensa, estRota, estT; List<Vector3> estPath; Plug estPlug; Dust estDust; Cable estCabo;
    void Ensina(int k) {
        int eu = who ? who.id : MyId, lv = Lv(U.Estagiario); if (estDono != eu) { estDono = eu; estOrd.Clear(); } if (estOrd.Remove(k)) Say(estOrd.Count == 0 ? "O estagiário voltou para o banco dele." : "Ele esqueceu: " + Tarefas[k] + "."); else { estOrd.Add(k); string x = ""; if (estOrd.Count > lv) { x = " E esqueceu de " + Tarefas[estOrd[0]] + "."; estOrd.RemoveAt(0); } Say("O estagiário aprendeu a " + Tarefas[k] + " e vai atrás de você." + x); } Sound(640, .15f); estTar = 0; foreach (int t in estOrd) estTar |= 1 << t; estAto = 0; estPensa = 0;
    }
    bool Vai(Vector3 to, float perto, float dt) {
        var d = to - estPos; d.y = 0; if (d.magnitude <= perto) { if (d.sqrMagnitude > .01f) estYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; estPath = null; return true; }
        estRota -= dt; if (estPath == null || estRota <= 0 || (estAlvo - to).sqrMagnitude > .6f) { estPath = World.Path(estPos, to); estRota = 1.2f; estAlvo = to; estI = 1; } float go = 4.4f * dt; if (estPath == null) return false; while (go > 0 && estI < estPath.Count) { var q = estPath[estI]; q.y = estPos.y; float l = (q - estPos).magnitude; if (l <= go) { estPos = q; go -= l; estI++; } else { var e = q - estPos; estYaw = Mathf.Atan2(e.x, e.z) * Mathf.Rad2Deg; estPos += e / l * go; go = 0; } }
        if (Physics.Raycast(estPos + Vector3.up * .9f, Vector3.down, out var h, 2.5f, Player.Mask, QueryTriggerInteraction.Ignore)) estPos.y = h.point.y + .02f; return false;
    }
    bool Tropeca() { if (UnityEngine.Random.value * 100 >= Up.Erro[Lv(U.Estagiario)]) return false; Derrama(GEstag); estPausa = 1.6f; estAto = 0; Para(estDono, () => { Say("O estagiário tropeçou. \"Foi mal, chefe!\""); Sound(110, .2f); }); return true; }
    void TickEstagiario(float dt) {
        if (!Has(U.Estagiario)) return; var m = Carga(GEstag); if (estPos == Vector3.zero) estPos = EstQuadro; if (estDono > 0 && !Tem(estDono)) { estDono = estTar = 0; estOrd.Clear(); estAto = 0; Derrama(GEstag); }
        bool folga = estDono == 0 || estTar == 0; var o = folga ? EstQuadro : Onde(estDono); if (estPausa > 0) { estPausa -= dt; m.Pose(estPos, estYaw, 0); return; }
        if (folga && m.held.Count > 0) Derrama(GEstag); if (Mathf.Abs(o.y - estPos.y) > 2.2f || Flat(o, estPos) > 25) { int dm = folga ? 0 : ModoDe(estDono); if (dm != 245 && (folga || Mathf.Abs(o.y - Andar(o)) < .4f)) { Derrama(GEstag); estPos = o; estAto = 0; estPath = null; } }
        if (folga) { Vai(o, .3f, dt); m.Pose(estPos, estYaw, 0); return; } estT += dt; if (estAto != 0 && estT > 14) { estAto = 0; estPensa = 1; } if (estAto == 0 && (estPensa -= dt) <= 0) { estPensa = .5f; Escolhe(o, m); estT = 0; }
        switch (estAto) {
            case 0: Vai(o, 1.7f, dt); break;
            case 1: if (!estPlug || !estPlug.Ready || estPlug.held || estPlug.port || estPlug.cable.knots > 0) { estAto = 0; break; } if (Vai(estPlug.transform.position, 1.2f, dt)) { estAto = 0; estPensa = .25f; PegaPara(m, estPlug); if (!Tropeca()) Para(estDono, () => Sound(420, .07f, .15f)); } break;
            case 2: { var p = estPlug; if (!p || !m.held.Contains(p) || p.target.plug || p.target.rack.broken) { if (p && m.held.Contains(p)) { m.held.Remove(p); p.held = false; } estAto = 0; break; } if (Vai(p.target.rack.transform.position + p.target.rack.Out * 1, .5f, dt)) { estAto = 0; estPensa = .3f; if (Tropeca()) break; m.held.Remove(p); Snap(p, true); } break; }
            case 3: if (!estDust || estDust.amount <= .15f) { estAto = 0; break; } if (Vai(estDust.transform.position, 1.1f, dt)) Clean(estDust, dt * (.25f + .15f * Lv(U.Estagiario)), true); break;
            case 4: if (!estCabo || !estCabo.done || estCabo.tied || data.ties <= 0) { estAto = 0; break; } { var r = Perto(estCabo, estPos).port.rack; if (Vai(r.transform.position + r.Out * 1, .5f, dt)) { estAto = 0; estPensa = .6f; if (Tropeca()) break; data.ties--; estCabo.TieUp(); OrderTied(estCabo); Changed(); } } break;
        }
        m.Pose(estPos, estYaw, estAto >= 3 ? 25 : 0);
    }
    static float Andar(Vector3 p) => p.y > 4.2f ? 4.5f : 0;
    static Plug Perto(Cable c, Vector3 p) => (c.End(0) - p).sqrMagnitude < (c.End(1) - p).sqrMagnitude ? c.plugs[0] : c.plugs[1];
    void Escolhe(Vector3 o, Mate m) {
        const float raio = 10; bool Cabe(Vector3 p) => Mathf.Abs(p.y - o.y) < 2.8f && Flat(p, o) < raio; float best = float.MaxValue; int lv = Lv(U.Estagiario);
        if ((estTar & 1) != 0) {
            if (m.held.Count > 0 && m.held.Count < 1 + lv || m.held.Count == 0) { estPlug = null; foreach (var c in cables) { if (c.done || c.knots > 0 || !sectors[c.sector].open) continue; foreach (var p in c.plugs) { if (!p.Ready || p.parked || p.held || p.port || p.target.plug || p.target.rack.broken || c.plugs[1 - p.end].held) continue; var q = p.transform.position; if (!Cabe(q) || !Cabe(p.target.rack.transform.position)) continue; float d = (q - estPos).magnitude; if (m.held.Count > 0 && (d > 3 || c.sector != m.held[0].cable.sector)) continue; if (d < best) { best = d; estPlug = p; } } } if (estPlug) { estAto = 1; return; } }
            best = float.MaxValue; estPlug = null; foreach (var p in m.held) { var q = p.target.rack.transform.position; if (!Cabe(q)) continue; float d = (q - estPos).magnitude; if (d < best) { best = d; estPlug = p; } } if (estPlug) { estAto = 2; return; }
        }
        best = float.MaxValue; if ((estTar & 2) != 0) { estDust = null; foreach (var d in dust) if (d.amount > .3f && d.gameObject.activeInHierarchy && Cabe(d.transform.position)) { float q = (d.transform.position - estPos).magnitude; if (q < best) { best = q; estDust = d; } } if (estDust) { estAto = 3; return; } }
        best = float.MaxValue; if ((estTar & 4) != 0 && data.ties > 0) { estCabo = null; foreach (var c in cables) if (c.done && !c.tied) { var q = Perto(c, o).port.rack.transform.position; if (!Cabe(q)) continue; float d = (q - estPos).magnitude; if (d < best) { best = d; estCabo = c; } } if (estCabo) estAto = 4; }
    }

    // ---------- a cada quadro ----------
    string paletFeito = ""; int novosT;
    void TickNovos(float dt) {
        foreach (var (u, g) in World.novos) { bool on = Has(u); if (g && g.activeSelf != on) g.SetActive(on); } if (graveShow > 0) graveShow -= dt;
        if (!Guest) {
            lancheCd = Mathf.Max(0, lancheCd - dt); graveCd = Mathf.Max(0, graveCd - dt); choqueCd = Mathf.Max(0, choqueCd - dt); if (lanche >= 0 && (lancheT -= dt) <= 0) { Say("O " + Lanches[lanche].Replace("coxinha", "efeito da coxinha") + " acabou."); lanche = -1; lancheT = 0; TrimTodos(); Recount(); }
            for (int i = 0; i < fria.Length; i++) if (fria[i] > 0 && (fria[i] -= dt) <= 0) { fria[i] = 0; macosDe.Remove(i); } for (int i = 0; i < 4; i++) if (data.canteiro[i] == 2 && (data.canteiroT[i] -= dt) <= 0) { data.canteiro[i] = 3; data.canteiroT[i] = 0; Say("A hortelã do postinho está no ponto."); Sound(880, .15f, .2f); }
            TickCarta(dt); TickEstagiario(dt); TickDrone(dt);
        } else if (Has(U.Estagiario)) { if (estPos != Vector3.zero) Carga(GEstag).Pose(estPos, estYaw, 0); }
        TickKombi(dt); TickChefe(dt); TickMonstros(dt); TickTiros(dt); if (!Guest) Batidas(); if (droneDono == MyId && player.modo == 0 && !player.ride && !player.SaiuAgora) player.Entra(3, 0); if ((gkT -= dt) <= 0) { gkT = .5f; Puxa(); Placas(); }
        if (World.drone) { bool eu = droneDono == MyId; droneVe = eu || !Guest && droneDono == 0 ? dronePos : (dronePos - droneVe).sqrMagnitude > 25 ? dronePos : Vector3.Lerp(droneVe, dronePos, 1 - Mathf.Exp(-dt * 14)); World.drone.SetPositionAndRotation(droneVe, Quaternion.Euler(0, droneYaw, 0)); bool gira = (dronePos - DroneBase).sqrMagnitude > .02f || droneDono > 0; foreach (var h in World.helices) if (gira) h.Rotate(0, 1700 * dt, 0); if (World.droneCorpo.activeSelf == (player.modo == 3)) World.droneCorpo.SetActive(player.modo != 3); }
        foreach (var c in World.caixas) { float k = graveShow > 0 ? 1 + .09f * Mathf.Abs(Mathf.Sin(graveShow * 26)) : 1; c.localScale = Vector3.one * k; }
        for (int i = 0; i < World.horta.Count; i++) { bool on = Has(U.Horta) && i < Baldes; var t = World.horta[i]; int e = data.canteiro[i]; float k = !on || e == 0 ? 0 : e == 1 ? .18f : e == 2 ? Mathf.Lerp(1, .25f, data.canteiroT[i] / Up.Cresce[Mathf.Max(1, Lv(U.Horta))]) : 1; if (t.gameObject.activeSelf != k > 0) t.gameObject.SetActive(k > 0); if (k > 0) t.localScale = new Vector3(1, k, 1); }
        for (int i = 0; i < World.descidas.Count; i++) { bool on = Has(U.Tirolesa) && i < Up.Descidas[Lv(U.Tirolesa)]; if (World.descidas[i].go.activeSelf != on) World.descidas[i].go.SetActive(on); }
        for (int i = 0; i < World.pratos.Count; i++) { bool on = i < Up.Pratos[Lv(U.Cardapio)]; if (World.pratos[i].activeSelf != on) World.pratos[i].SetActive(on); }
        foreach (int k in macosDe) if (!macos.ContainsKey(k)) macos[k] = World.Maco(racks[k].transform); foreach (var k in new List<int>(macos.Keys)) if (!macosDe.Contains(k)) { if (macos[k]) Destroy(macos[k]); macos.Remove(k); }
        string f = string.Join(",", data.palete); if (f != paletFeito && World.palete) { paletFeito = f; foreach (Transform t in World.palete) Destroy(t.gameObject); for (int i = 0; i < data.palete.Count; i++) { var g = new GameObject("No palete").transform; g.SetParent(World.palete, false); g.localPosition = new Vector3(i % 2 == 0 ? -.27f : .27f, i / 2 * .5f, 0); g.localScale = Vector3.one * .48f; World.Model(g, data.palete[i] / 10, false); } }
        foreach (var t in World.tripes) { int q = 0; float d = 1.6f; foreach (int id in Todos()) if (ModoDe(id) == 246 && (Onde(id) - t.position).magnitude < d) q = id; if (q > 0) { float y = q == MyId ? player.transform.eulerAngles.y : Amigo(q).yaw; t.rotation = Quaternion.Euler(0, y, 0); } }
    }
    void Placas() { if (!Has(U.Gambiarra) || !World.gambi) return; string s = ""; foreach (int k in data.gambi) s += World.Room[k / 100] + " > " + World.Room[k % 100] + "  " + N1(Mathf.Min(Up.KwFio[Lv(U.Gambiarra)], Mathf.Max(0, gk[k % 100]))) + " kW\n"; if (s == "") s = "nada ligado"; if (World.gambi.text != s) World.gambi.text = s; }

    // ---------- teclas a pé ----------
    Rack Alvo(Predicate<Rack> f, float max) { Rack b = null; float bd = max; var p = player.transform.position; foreach (var r in racks) { if (!f(r) || Mathf.Abs(r.transform.position.y - p.y) > 1.5f) continue; float d = Flat(r.transform.position, p); if (d < bd) { bd = d; b = r; } } return b; }
    Rack ParaHortela => Has(U.Horta) && data.hortela > 0 ? Alvo(r => fria[r.index] <= 0 && sectors[r.sector].open, 2.6f) : null; Rack ParaChoque => Has(U.Choque) ? Alvo(r => r.broken || r.off, 2.8f) : null;
    /// Verdadeiro quando quem joga está pilotando alguma coisa: as teclas comuns não valem.
    bool NovosTeclas() {
        if (votoT > 0) for (int i = 0; i < 3; i++) if (Input.GetKeyDown(new[] { KeyCode.J, KeyCode.K, KeyCode.L }[i])) { meuVoto = i; Pede(9, i); Sound(600 + i * 90, .08f); } if (votoT > 0 && Input.GetKeyDown(KeyCode.O)) { if (Lv(U.Carta) < 3) Buzz("Trocar as cartas vem no nível 3."); else if (trocou) Buzz("Só uma troca por vez."); else { meuVoto = -1; Pede(10); } } if (votoT <= 0) meuVoto = -1;
        if (player.modo != 0 || player.ride && player.ride.kind == U.Frete) return true; if (Input.GetKeyDown(KeyCode.H)) { var r = ParaHortela; if (r) Pede(7, r.index); else if (Has(U.Horta)) Buzz(data.hortela > 0 ? "Chegue perto de um rack sem hortelã." : "Sem hortelã na cesta. Colha no jardim do postinho."); }
        if (Input.GetKeyDown(KeyCode.U)) { var r = ParaChoque; if (r) Pede(8, r.index); else if (Has(U.Choque)) Buzz("O choque só serve em rack desligado ou quebrado."); } if (Input.GetKeyDown(KeyCode.R) && carry == 0 && Riding(U.Empilhadeira)) { if (data.palete.Count > 0) Pede(6); else Buzz("O palete está vazio. Chegue numa máquina e aperte E."); } return false;
    }

    // ---------- rede e desenho na tela ----------
    void PackNovos(BinaryWriter w) {
        ushort S(float t) => (ushort)Mathf.Clamp(Mathf.CeilToInt(t), 0, 60000); w.Write((sbyte)lanche); w.Write(S(lancheT)); w.Write(S(lancheCd)); w.Write(S(graveCd)); w.Write(S(choqueCd)); w.Write((sbyte)cartaOn); w.Write(S(cartaT)); w.Write(S(cartaCd)); w.Write(S(votoT)); for (int i = 0; i < 3; i++) { w.Write((sbyte)cartaOp[i]); w.Write((byte)votoN[i]); } w.Write(trocou); w.Write((ushort)Mathf.Max(0, cartaBase));
        w.Write((byte)estDono); w.Write((byte)estTar); w.Write((byte)data.palete.Count); foreach (int c in data.palete) w.Write((byte)c); for (int i = 0; i < 4; i++) { w.Write((byte)data.canteiro[i]); w.Write(S(data.canteiroT[i])); } w.Write((byte)data.hortela); w.Write((byte)gaDe); w.Write((byte)gaPara); w.Write((byte)data.gambi.Count); foreach (int k in data.gambi) w.Write((ushort)k); int n = 0; foreach (float f in fria) if (f > 0) n++; w.Write((byte)n); for (int i = 0; i < fria.Length; i++) if (fria[i] > 0) w.Write((byte)i); w.Write((byte)macosDe.Count); foreach (int k in macosDe) w.Write((byte)k);
    }
    void ReadNovos(BinaryReader r) {
        lanche = Mathf.Clamp(r.ReadSByte(), -1, 4); lancheT = r.ReadUInt16(); lancheCd = r.ReadUInt16(); graveCd = r.ReadUInt16(); choqueCd = r.ReadUInt16(); cartaOn = Mathf.Clamp(r.ReadSByte(), -1, Cartas.Length - 1); cartaT = r.ReadUInt16(); cartaCd = r.ReadUInt16(); votoT = r.ReadUInt16(); for (int i = 0; i < 3; i++) { cartaOp[i] = Mathf.Clamp(r.ReadSByte(), -1, Cartas.Length - 1); votoN[i] = r.ReadByte(); } trocou = r.ReadBoolean(); cartaBase = r.ReadUInt16();
        estDono = r.ReadByte(); estTar = r.ReadByte(); data.palete.Clear(); for (int i = r.ReadByte(); i > 0; i--) data.palete.Add(r.ReadByte()); for (int i = 0; i < 4; i++) { data.canteiro[i] = Mathf.Min(3, (int)r.ReadByte()); data.canteiroT[i] = r.ReadUInt16(); } data.hortela = r.ReadByte(); gaDe = r.ReadByte() % World.Rooms; gaPara = r.ReadByte() % World.Rooms; data.gambi.Clear(); for (int i = r.ReadByte(); i > 0; i--) data.gambi.Add(r.ReadUInt16() % (World.Rooms * 100)); Array.Clear(fria, 0, fria.Length); for (int i = r.ReadByte(); i > 0; i--) { int k = r.ReadByte(); if (k < fria.Length) fria[k] = 1; } macosDe.Clear(); for (int i = r.ReadByte(); i > 0; i--) { int k = r.ReadByte(); if (k < racks.Count) macosDe.Add(k); }
    }
    void PosNovos(BinaryWriter w) { w.Write((byte)droneDono); W3(w, dronePos); w.Write(droneYaw); w.Write((byte)Mathf.Clamp(droneBat, 0, 255)); W3(w, estPos); w.Write(estYaw); PackChefe(w); PackMonstros(w); }
    void ReadPosNovos(BinaryReader r) { droneDono = r.ReadByte(); var p = R3(r); float y = F1(r); droneBat = r.ReadByte(); if (droneDono != MyId || player.modo != 3) { dronePos = p; droneYaw = y; } estPos = R3(r); estYaw = F1(r); ReadChefe(r); ReadMonstros(r); }

    /// Pontilhado do tiro e marca da hortelã.
    void NovosGuias() { ChefeGuias(); if (player.modo == 2 && !Paused) { var m = World.Guide(player.municao == 0 ? new Color(1.8f, 1.2f, .3f) : new Color(1.8f, .4f, .3f), false, 1); var (p, v) = player.Mira(); for (int i = 0; i < 40 && used < 185; i++) { var a = p; for (int k = 0; k < 3; k++) { v += Vector3.down * Puxo * .025f; p += v * .025f; } Mark(Geo.Box(new Vector3(.06f, .06f, .06f), .01f), p, Quaternion.identity, Vector3.one * (1 + i * .05f), m); if (Physics.Linecast(a, p, Player.Mask, QueryTriggerInteraction.Ignore)) break; } } }
    void NovosHud() {
        if (screen != Screen2.None && screen != Screen2.Chat) return; float cx = W / 2; ChefeCard();
        void Faixa(string titulo, params string[] t) { float w = 40; for (int i = 0; i < t.Length; i += 2) w += Mathf.Max(26, Wide(t[i], 17, 1) + 14) + Wide(t[i + 1], 19, 0) + 26; w = Mathf.Max(w, Wide(titulo, 24, 2) + 60); var r = new Rect(cx - w / 2, H - 196, w, 82); Shade(r, .5f); Fill(r, new Color(.08f, .04f, .02f, .8f), 12); T(new Rect(r.x, r.y + 4, r.width, 36), titulo, 24, Ama, TextAnchor.MiddleCenter, 2); float x = r.x + 22; for (int i = 0; i < t.Length; i += 2) Row(ref x, r.y + 46, t[i], t[i + 1]); }
        if (player.ride && player.ride.kind == U.Frete) Faixa("Kombi do frete: " + NaCarga(GKombi) + " de " + Up.Cacamba[Lv(U.Frete)] + " pontas na caçamba", "WASD", "dirige", "Espaço", "buzina", "F", "desce");
        else if (player.ride && player.ride.kind == U.Empilhadeira && carry == 0) Faixa("Palete: " + data.palete.Count + " de " + Up.Garfo[Lv(U.Empilhadeira)], "E", "pega a máquina", "R", "tira a de cima", "F", "desce");
        else if (player.modo == 2) Faixa(player.municao == 0 ? held.Count == 0 ? "Maço de cabos (mãos vazias)" : "Maço de " + Mathf.Min(held.Count, Up.Maco[Lv(U.Estilingue)]) + (held.Count == 1 ? " ponta" : " pontas") : "Bola de estopa", "Clique", "atira", "R", "troca a munição", "F", "sai");
        else if (player.modo == 4) Faixa("Na caçamba da kombi", "Q", "solta cabo", "F", "desce");
        else if (player.modo == 3) { Faixa("Olho voador: " + NaCarga(GDrone) + " de " + Up.Garra[Lv(U.Drone)] + " pontas", "WASD", "voa", "Espaço/Ctrl", "sobe/desce", "E", "pega", "Q", "solta", "F", "volta"); Bar(new Rect(cx - 160, H - 214, 320, 12), droneBat / Up.Bateria[Mathf.Max(1, Lv(U.Drone))], droneBat < 10 ? Verm : Verde); Fill(new Rect(cx - 13, H / 2 - 1.5f, 26, 3), A(Creme, .8f), 1); Fill(new Rect(cx - 1.5f, H / 2 - 13, 3, 26), A(Creme, .8f), 1); }
        if (votoT > 0) {
            float w = 330, g = 18, x0 = cx - (3 * w + 2 * g) / 2, y = 226; T(new Rect(cx - 400, y - 44, 800, 40), "O robô mostrou três cartas: " + Seg(votoT), 28, Creme, TextAnchor.MiddleCenter, 2);
            for (int i = 0; i < 3; i++) { if (cartaOp[i] < 0) continue; var c = Cartas[cartaOp[i]]; var r = new Rect(x0 + i * (w + g), y, w, 190); Sheet(r, "papel", 1, .6f); Fill(new Rect(r.x, r.y, r.width, 10), c.ousada ? Verm : Azul); if (meuVoto == i) Edge(r, Ama, 5, 6); Cap(new Rect(r.x + 14, r.y + 22, 34, 32), "JKL"[i].ToString(), 23); T(new Rect(r.x + 58, r.y + 20, w - 70, 36), c.nome, 27, c.ousada ? Verm : Tinta, TextAnchor.MiddleLeft, 2); T(new Rect(r.x + 18, r.y + 62, w - 36, 90), c.regra, 21, Tinta, TextAnchor.UpperLeft, 0); T(new Rect(r.x + 18, r.y + 152, w - 36, 30), votoN[i] == 0 ? "" : votoN[i] == 1 ? "1 voto" : votoN[i] + " votos", 20, Apag, TextAnchor.MiddleRight, 1); }
            if (Lv(U.Carta) > 2 && !trocou) { float x = cx - 110; Row(ref x, y + 200, "O", "pedir outras três"); }
        }
        var l = new List<(U u, string s, Color c)>(); if (cartaOn >= 0) l.Add((U.Carta, Cartas[cartaOn].nome + (cartaOn == 7 ? " " + Mathf.Clamp(Linked - cartaBase, 0, 15) + "/15" : "") + "  " + Relogio(cartaT), Ama)); if (lanche >= 0) l.Add((U.Cardapio, Maiusc(Lanches[lanche]) + "  " + Relogio(lancheT), Ama)); var hr = ParaHortela; var cr = ParaChoque; if (player.modo == 0 && carry == 0 && !player.ride) { if (cr) l.Add((U.Choque, choqueCd > 0 ? "Choque em " + Seg(choqueCd) : "[U] Choque no rack " + cr.Letter, choqueCd > 0 ? Hx(0xd8c8ae) : Hx(0xc8f59a))); else if (hr) l.Add((U.Horta, "[H] Pendurar hortelã (" + data.hortela + ")", Hx(0xc8f59a))); }
        for (int i = 0; i < l.Count; i++) { float y = H - 206 - i * 46, w = Wide(l[i].s, 22, 1) + 70; var r = new Rect(22, y, w, 40); Fill(r, new Color(.08f, .04f, .02f, .72f), 12); Ico(new Rect(r.x + 4, r.y - 3, 46, 46), (int)l[i].u, Color.white); T(new Rect(r.x + 54, r.y, w - 60, 40), l[i].s, 22, l[i].c, TextAnchor.MiddleLeft, 1); }
    }
    static string Relogio(float t) { int s = Mathf.CeilToInt(t); return s / 60 + ":" + (s % 60).ToString("00"); }
}
