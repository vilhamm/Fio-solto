using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Screen2 { None, Menu, Shop, Console, Win, Knot, Repair, Room, Chat, Turno, Emote, Saves, Nome, Bag, Ima, Filme, Aviso }

[Serializable] public class CableSave { public int id, cat, knots; public bool a, b, tied, loose, paid; }
[Serializable] public class RackSave { public bool broken, ac, full; public int damage; }
[Serializable] public class SectorSave { public List<int> units = new List<int>(); public bool tripped, lamp; }
[Serializable] public class SaveData {
    public double bytes, total; public float time; public int[] up = new int[Up.Most]; public int goal, help, ties, sprays, sips, unitStock, acStock, scrap, peak; public bool won; public string when = ""; public int fmt, orders, days, dayBest; public Order order; public List<MachineSave> machines = new List<MachineSave>(); public List<int> parcels = new List<int>();
    public List<int> bag = new List<int>(); public List<CableSave> cables = new List<CableSave>(); public List<RackSave> racks = new List<RackSave>(); public List<SectorSave> sectors = new List<SectorSave>(); public List<float> dust = new List<float>(); public List<int> palete = new List<int>(), gambi = new List<int>(); public int[] canteiro = new int[4]; public float[] canteiroT = new float[4]; public int hortela;
}

public partial class Game : MonoBehaviour {
    public static Game I;
    public List<Rack> racks = new List<Rack>(); public List<Sector> sectors = new List<Sector>(); public List<Port> ports = new List<Port>(); public List<Cable> cables = new List<Cable>(); public List<Dust> dust = new List<Dust>(); public List<Plug> held = new List<Plug>();
    public Player player; public Arm arm; public Sweeper sweep; public List<GameObject> aisles = new List<GameObject>(); public bool thermal; public float sensitivity = 2f; public SaveData data = new SaveData(); public int tool, carry, magnet;
    public Screen2 screen = Screen2.Menu; bool test; float payT, saveT, slowT, flowT, flowS, incident = 420, coffeeT, coffeeCd, primeIn = 200, primeT; int prime = -1; double rate; bool[] rackFull = new bool[World.Rooms * World.PerRoom];
    readonly List<string> log = new List<string>(); AudioSource audioSrc, hum, water; readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    public bool Paused => screen != Screen2.None; /// Com amigos na sala o mundo não para quando alguém abre um menu.
    public bool Frozen => Paused && !Online && screen != Screen2.Chat && screen != Screen2.Emote && screen != Screen2.Filme;
    /// Nível que já vale: o que está na área de entrega ainda não conta.
    public int Lv(U u) => data.up[(int)u] - pend[(int)u]; public bool Has(U u) => Lv(u) > 0;

    public static readonly (string name, int need)[] Goals = { ("Primeiro pacote", 1), ("Áudio da vizinha", 5), ("E-mail da escola", 15), ("Pix da padaria: abre a Vidrada", 36), ("Zapzum inteiro no ar", 60), ("Vídeo do gato: abre a Fofocaí", 84), ("Novela sem travar", 110), ("Posto de saúde: abre o Trocado Já", 135), ("Rádio do bairro", 160), ("Vaquinha da quadra: abre a Nuvem da Nair", 190), ("Álbum da família", 220), ("Backup do cartório: abre a Novelei", 245), ("Escola técnica", 270), ("Capítulo final: abre a Arena Lagada", 300), ("Campeonato do bar", 330), ("Morro todo aceso: abre a Fuça-Fuça", 360), ("Festa junina ao vivo", 400), ("Portão do bairro novo: abre a Fominha", 440), ("O bairro velho inteiro no ar", 480),
        ("Feira do outro lado: abre a Carona Torta", 500), ("Baile na laje", 530), ("Vitrola no volume máximo: abre a Toca Fita", 560), ("Orelhão ressuscitado", 590), ("Prova com consulta: abre a Aulinha", 620), ("Encomenda misteriosa: abre a Comprei Sem Ver", 680), ("Pastel por aplicativo", 710), ("Receita com letra legível: abre o Postinho", 740), ("Vizinha de plantão: abre o Olho Mágico", 800), ("Bingo pela internet", 830), ("O robô pediu desculpa: abre o Robô Palpiteiro", 860), ("Procissão ao vivo", 900), ("Falta um tiquinho", 940), ("Os dois bairros inteiros no ar", 960) };
    static readonly string[] Msgs = { "Dona Cida: voltou! Minha novela agradece.", "Beto: consegui mandar o trabalho da escola!", "Lúcia: a videochamada com a vó funcionou.", "Seu Jorge: 47 atualizações pendentes. Obrigado, eu acho.", "Padaria: já aceitamos pix de novo!", "Nina: meu gato voltou a ter fãs.", "Tânia: finalmente achei a receita do bolo.", "Caio: o jogo carregou! Perdi, mas carregou.", "Rádio do bairro: estamos no ar!", "Dr. Ivo: os exames chegaram.", "Marta: a câmera do portão voltou. Era só o cachorro.", "Oficina: o manual abriu. Agora falta a peça.", "Léo: minha live tem três pessoas. Recorde!", "Síndica: o grupo do prédio voltou. Pena." };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (Novidade.Instalando) return; if (Arg("-corredor") && !UnityEngine.Object.FindAnyObjectByType<Corredor>()) { Corredor.Go(); return; } if (!I && !UnityEngine.Object.FindAnyObjectByType<Corredor>()) new GameObject("Jogo").AddComponent<Game>(); }
    static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;

    void Awake() {
        I = this; bool photos = Arg("-fotos"); test = photos || Arg("-autotest") || Arg("-fios") || Arg("-teclado") || Arg("-rede") || Arg("-novos"); Psx.Load(); if (test && Arg("-normal")) Psx.On = false; Fx.Quality = photos ? 2 : test ? 0 : PlayerPrefs.GetInt("quality", 2); ApplyQuality(); Application.targetFrameRate = -1;
        if (test) { Application.runInBackground = true; QualitySettings.vSyncCount = 0; }
        sensitivity = PlayerPrefs.GetFloat("sens", 2f); SetVolume(PlayerPrefs.GetFloat("vol", 1), false); nick = CleanName(PlayerPrefs.GetString("nick", "")); voiceVol = PlayerPrefs.GetFloat("voz", .8f); slot = Mathf.Clamp(PlayerPrefs.GetInt("espaco", 0), 0, Slots3 - 1); audioSrc = gameObject.AddComponent<AudioSource>(); Ambience(); Setup(!test); Novidade.Procurar(test); if (test) StartCoroutine(photos ? Arg("-turma") ? PhotosRoom() : Photos() : Arg("-novos") ? NovosTest() : Arg("-rede") ? NetTest() : Arg("-teclado") ? Arg("-maquinas") ? KeyMachines() : Arg("-velcro") ? KeyVelcro() : Arg("-saves") ? KeySaves() : Arg("-pedidos") ? KeyOrders() : KeyTest() : Arg("-fios") ? WireTest() : AutoTest());
    }
    public void ApplyQuality() {
        int q = Fx.Quality; QualitySettings.vSyncCount = test ? 0 : 1; QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = q > 1 ? ShadowResolution.VeryHigh : q > 0 ? ShadowResolution.High : ShadowResolution.Low; QualitySettings.shadowDistance = q > 1 ? 55 : 35; QualitySettings.shadowCascades = q > 0 ? 4 : 1; QualitySettings.antiAliasing = 0; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.pixelLightCount = 8; QualitySettings.realtimeReflectionProbes = true;
    }

    void Setup(bool load) {
        machines.Clear(); boxes.Clear(); moving = null; spot = null; ghost = null; carry = turn = 0; Array.Clear(pend, 0, pend.Length); Array.Clear(air, 0, air.Length); Array.Clear(heat, 0, heat.Length); ResetFuncoes(); ResetTricks(); ResetNovos(); World.Build(this); Things(); player = new GameObject("Jogador").AddComponent<Player>(); player.Init(); player.Teleport(new Vector3(1, .05f, -18f)); if (!test && PlayerPrefs.GetInt("terceira", 0) == 1) player.SetThird(true); player.LookAt(new Vector3(0, 2.4f, -6));
        int[] bad = { 2, 7, 10, 16, 21, 27, 32, 38, 45, 50, 55, 58, 64, 69, 75, 81, 86, 93 }, dmg = { 1, 1, 1, 2, 2, 2, 3, 3, 3, 1, 2, 3, 2, 3, 3, 3, 3, 3 }; for (int i = 0; i < bad.Length; i++) { racks[bad[i]].broken = true; racks[bad[i]].damage = dmg[i]; }
        data = new SaveData { fmt = 4 }; if (load && PlayerPrefs.HasKey(Key)) { try { data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)) ?? new SaveData(); Restore(); } catch (Exception e) { Debug.LogWarning("Progresso salvo inválido: " + e.Message); PlayerPrefs.SetString(Key + ".ruim", PlayerPrefs.GetString(Key)); } }
        Pending(); Stack(false); Settle(); Changed(false); RefreshCursor(); if (!Psx.On) StartCoroutine(Reflect());
    }
    /// Elevador: a turma toda vê a mesma ordem.
    public void LiftGo(bool alto) { if (Guest) Ask('l', w => w.Write(alto)); else Elevador.alto = alto; }
    public void ShopBairro() { area = 4; foreach (var u in Up.All.Values) if (u.area == 4) { pick = u.id; break; } Open(Screen2.Shop); }
    public void Mirrors() => StartCoroutine(Reflect());
    IEnumerator Reflect(int only = -1) {
        if (Psx.On) yield break;
        yield return null; yield return null; if (only < 0 && World.probe) World.probe.RenderProbe(); if (only < 0 && World.probe2) { yield return null; World.probe2.RenderProbe(); }
        for (int s = 0; s < World.Rooms; s++) if (only < 0 || s == only) { yield return null; yield return null; if (s < World.roomProbes.Count && World.roomProbes[s]) World.roomProbes[s].RenderProbe(); }
    }
    void Restore() {
        if (data.up == null || data.up.Length < Up.Most) { var n = new int[Up.Most]; if (data.up != null) data.up.CopyTo(n, 0); data.up = n; }
        for (int i = 0; i < racks.Count && i < data.racks.Count; i++) { var r = racks[i]; r.broken = data.racks[i].broken; r.damage = data.racks[i].damage; rackFull[i] = data.racks[i].full; }
        for (int i = 0; i < sectors.Count && i < data.sectors.Count; i++) { sectors[i].tripped = data.sectors[i].tripped; sectors[i].lampFixed = data.sectors[i].lamp; }
        for (int i = 0; i < dust.Count && i < data.dust.Count; i++) dust[i].amount = data.dust[i];
        foreach (var s in data.cables) { if (s.id < 0 || s.id >= cables.Count) continue; var c = cables[s.id]; c.cat = s.cat; if (s.knots == 0) c.Untangle(); else c.knots = s.knots; if (s.loose) c.Release(); if (s.a) Attach(c.plugs[0], c.plugs[0].target); if (s.b) Attach(c.plugs[1], c.plugs[1].target); c.paid = s.paid; if (s.a && s.b) { c.done = c.paid = true; if (s.tied) c.TieUp(); else c.Stretch(); } }
        if (data.order != null && (data.order.need < 1 || data.order.room < 0 || data.order.room >= World.Rooms || data.order.who < 0 || data.order.who >= Who.Length || data.order.kind == 5 && (data.order.rack < 0 || data.order.rack >= racks.Count))) data.order = null; data.machines ??= new List<MachineSave>(); data.parcels ??= new List<int>(); data.parcels.RemoveAll(p => p < 0 || !Up.All.ContainsKey((U)p) || !Boxed((U)p) || data.up[p] < 1); Pending(); Physics.SyncTransforms(); LoadMachines(); foreach (var r in racks) r.temp = Mathf.Min(50, r.Target); Homes();
    }
    void Save() {
        if (test || Guest || Filmando) return; data.cables.Clear(); foreach (var c in cables) if (c.loose || c.knots == 0) data.cables.Add(new CableSave { id = c.id, cat = c.cat, knots = c.knots, a = c.plugs[0].port, b = c.plugs[1].port, tied = c.tied, loose = c.loose, paid = c.paid });
        data.racks.Clear(); foreach (var r in racks) data.racks.Add(new RackSave { broken = r.broken, damage = r.damage, full = rackFull[r.index] }); data.sectors.Clear(); foreach (var s in sectors) data.sectors.Add(new SectorSave { tripped = s.tripped, lamp = s.lampFixed }); data.dust.Clear(); foreach (var d in dust) data.dust.Add(d.amount);
        data.machines.Clear(); foreach (var m in machines) data.machines.Add(new MachineSave { kind = m.kind, lv = m.lv, x = m.transform.position.x, y = m.transform.position.y, z = m.transform.position.z, yaw = m.yaw });
        int had = data.bag.Count; if (!moving && (carry == 1 || carry == 2)) data.bag.Add(carry * 10 + carryLv); foreach (var m in mates) if (!m.moving && (m.carry == 1 || m.carry == 2)) data.bag.Add(m.carry * 10 + m.carryLv); data.when = DateTime.Now.ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture); PlayerPrefs.SetString(Key, JsonUtility.ToJson(data)); PlayerPrefs.Save(); data.bag.RemoveRange(had, data.bag.Count - had);
    }
    void OnApplicationQuit() { if (player) Save(); Hangup(); if (!test) Novidade.Trocar(false); }
    void NewGame() {
        if (Online) return; PlayerPrefs.DeleteKey(Key); Wipe(); Setup(false); Open(Screen2.None);
    }
    void Wipe() {
        DestroyImmediate(World.Root.gameObject); DestroyImmediate(player.gameObject); racks.Clear(); sectors.Clear(); ports.Clear(); cables.Clear(); dust.Clear(); held.Clear(); log.Clear(); rackFull = new bool[World.Rooms * World.PerRoom]; blink.Clear(); beads.Clear(); aimed = null; tool = carry = magnet = 0; flowT = flowS = coffeeT = coffeeCd = primeT = 0; prime = -1; primeIn = 200; ResetOrders(); thermal = false; incident = 420; litHouses = 0; data = new SaveData();
    }

    // ---------- contas ----------
    public int Linked { get { int n = 0; foreach (var c in cables) if (c.done) n++; return n; } }
    public double Rate => rate;
    public double CableRate(int s) => Sector.Rate[s] * (1 + .18 * Lv(U.Sinal));
    double SectorRate(Sector s) {
        if (!s.On) return 0; double sum = 0, b = .08 + .03 * Lv(U.Antena), room = .08 + .04 * Lv(U.Placa); int full = 0; var f = new double[World.PerRoom];
        for (int i = 0; i < World.PerRoom; i++) { var r = racks[s.index * World.PerRoom + i]; bool all = r.Full; if (all) full++; f[i] = r.Factor * (1 + (all ? b : 0) + (all && r.Tied > .99f ? .05 : 0) + (r.Ten ? .08 * Lv(U.Capricho) : 0)); }
        foreach (var c in cables) if (c.done && c.sector == s.index) sum += Cable.CatRate[c.cat] * (f[c.plugs[0].port.rack.index % World.PerRoom] + f[c.plugs[1].port.rack.index % World.PerRoom]) / 2;
        return sum * CableRate(s.index) * (full == World.PerRoom ? 1 + room : 1) * (s.lampFixed ? 1 + .04 * Lv(U.Andaime) : 1) * (s.index == prime ? 2 : 1) * TrickBoost(s.index) * NovosRende(s.index) * (1 + flowS) * (1 + .06 * Lv(U.Torre)) * (1 + Team) * (1 - Bill);
    }
    /// Festa na laje: metas e racks completos pagam mais.
    double Feast => 1 + .5 * Lv(U.Festa);
    /// Radinho: pé mais rápido enquanto o embalo dura.
    public float Beat => flowS > 0 ? 1 + .05f * Lv(U.Radinho) : 1;
    /// Parte do sinal que paga a conta de luz.
    public double Bill => .15 - .03 * Lv(U.Reforco);
    public void Recount() { if (Guest) return; double r = 0; foreach (var s in sectors) r += SectorRate(s); rate = r; }
    public int CablesOver(Cable c) { if (c.loose) return 0; int n = 0; foreach (var o in cables) if (!o.loose && o.heap == c.heap && o.order > c.order) n++; return Mathf.Min(6, (n + 2) / 3); }
    /// Cada monte baixa conforme os cabos dele saem.
    void Settle() { var n = new int[World.piles.Count]; foreach (var c in cables) if (!c.loose) n[c.heap]++; for (int i = 0; i < n.Length; i++) { var h = World.piles[i]; h.goal = n[i] == 0 ? 0 : .05f + .95f * n[i] / h.n; if (h.gone != (n[i] == 0)) { h.gone = !h.gone; World.Regrid(h); } } foreach (var c in cables) c.Settle(World.piles[c.heap].goal); }
    int Capacity => who && who.id >= 200 ? 999 : Lugares(BodyRoom + (Role == 1 ? 2 : 0) + 2 * Lv(U.Mochila) + (Riding(U.Feira) ? 5 * Lv(U.Feira) : Riding(U.Bike) ? 2 * Lv(U.Bike) : 0));
    bool Second(List<Plug> l, int i) { int j = l.IndexOf(l[i].Other); return Has(U.Par) && j >= 0 && j < i; }
    public const int MostEnds = 40;
    int BodyRoom => 1 + Lv(U.Pregador) + Lv(U.Cinto);
    /// Lugares ocupados: o par conta uma vez e cada maço do elástico ocupa um lugar.
    int Slots(List<Plug> l) {
        int t = 0, lv = Lv(U.Elastico); if (lv == 0) { for (int i = 0; i < l.Count; i++) if (!Second(l, i)) t++; return t; }
        var n = new Dictionary<int, int>(); for (int i = 0; i < l.Count; i++) if (!Second(l, i)) { int k = lv > 3 ? l[i].target.rack.sector : l[i].target.rack.index; n.TryGetValue(k, out int v); n[k] = v + 1; }
        foreach (int v in n.Values) t += (v + Up.Loop[lv] - 1) / Up.Loop[lv]; return t;
    }
    bool Fits(Plug p) { var l = new List<Plug>(held) { p }; return l.Count <= MostEnds && Slots(l) <= Capacity; }
    /// Passo com máquina no colo.
    float Lug => Mathf.Min(1, .8f + .07f * Lv(U.Cinta));
    /// Peso na mão: o maço pesa como uma ponta, e o que passa do corpo vai na mochila pela metade.
    public float CarryFactor { get {
        float w = 0; int n = 0; for (int i = 0; i < held.Count; i++) if (!Second(held, i)) { w += .09f + (held[i].Other.port ? .07f : .05f); n++; } if (n == 0) return carry > 0 ? Lug : 1;
        int s = Slots(held); float back = Mathf.Clamp(s - BodyRoom, 0, 2 * Lv(U.Mochila)); w = w / n * (s - back * .5f) * (1 - .12f * Lv(U.Luva)) * (1 - .08f * Lv(U.Cinta)) * (lanche == 0 ? .5f : 1); return Mathf.Clamp(1 - w, .4f, 1) * (carry > 0 ? Lug : 1); } }
    public bool OnStain(Vector3 p) { foreach (var d in dust) if (!d.rack && d.amount > .3f && Mathf.Abs(d.transform.position.x - p.x) < 1 && Mathf.Abs(d.transform.position.z - p.z) < 1) return true; return false; }
    public static string Fmt(double v) { if (v < 0) return "−" + Fmt(-v); string[] u = { "B", "KB", "MB", "GB", "TB", "PB" }; int i = 0; while (v >= 999.5 && i < 5) { v /= 1000; i++; } return v.ToString(v >= 100 || i == 0 ? "0" : v >= 10 ? "0.0" : "0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " " + u[i]; }

    // ---------- cabos ----------
    public bool Grab(Plug p) {
        if (p.held || p.port || p.riding) return false;
        if (held.Contains(p.Other) && !Has(U.Par)) { Buzz("As duas pontas do mesmo cabo só com o Par casado, da vendinha."); return false; }
        if (!Fits(p)) { Buzz(Capacity == 1 ? "Uma ponta por vez. O pregador de varal, da vendinha, leva mais." : "Sem lugar para mais uma ponta."); return false; }
        if (p.cable.knots > 0) { if (!Coxinha) { if (!who) OpenKnot(p); return false; } p.cable.Untangle(); Earn(CableRate(p.cable.sector) * 8, "Nó solto na coxinha"); }
        bool first = !p.cable.loose; p.cable.Release(); p.parked = false; p.held = true; p.taut = 0; p.by = who; held.Add(p); if (first) Settle(); Sound(420, .07f); if (tool > 1) tool = 0; return true;
    }
    /// Braçada: depois da ponta escolhida, leva junto as vizinhas livres e sem nó.
    public void Armful(Plug p) {
        int want = Up.Armful[Lv(U.Bracada)], got = 0; if (want == 0 || (who ? who.ctrl : Input.GetKey(KeyCode.LeftControl))) return; var at = p.transform.position; var l = new List<(float, Plug)>();
        foreach (var c in cables) { if (c.done || c.knots > 0 || c.sector != p.cable.sector) continue; foreach (var q in c.plugs) { if (!q.Ready || q.parked || held.Contains(q.Other) || q.target.rack.broken) continue; float d = Vector3.Distance(q.transform.position, at); if (d < 1.7f) l.Add((d + (q.target.rack == p.target.rack ? 0 : 5), q)); } }
        l.Sort((a, b) => a.Item1.CompareTo(b.Item1)); foreach (var (_, q) in l) { if (got >= want) break; if (!held.Contains(q.Other) && Fits(q) && Grab(q)) got++; }
        if (got > 0) { held.Remove(p); held.Add(p); Say("Braçada: " + (got + 1) + " pontas da " + World.Room[p.cable.sector] + " de uma vez."); }
    }
    public void DropAll() { if (Guest) { Ask('a'); return; } while (held.Count > 0) Drop(); }
    public void Drop() {
        if (Guest) { if (carry > 0 || held.Count > 0 || Bearing) Ask('q'); return; }
        if (carry > 0) { CancelCarry(); return; }
        if (held.Count == 0) { PutDown(Me); return; } var p = held[held.Count - 1]; held.Remove(p); p.held = false; Sound(180, .06f);
    }
    public void TrimHeld() { if (Guest) return; while (held.Count > 0 && Slots(held) > Capacity) Drop(); }
    public void TryConnect(Port port) {
        if (held.Count == 0) { Say("Procure nos montes a ponta com a etiqueta " + port.Label + "."); return; }
        if (port.rack.broken) { Buzz("O rack " + port.rack.Letter + " está com defeito. Conserte primeiro."); return; }
        var plug = held.Find(h => h.target == port); if (!plug) { port.bad = Time.time + .8f; blink.Add(port); port.Show(); Buzz("Aqui entra a ponta " + port.Label + ". Você está com " + held[held.Count - 1].target.Label + "."); return; }
        held.Remove(plug); Snap(plug, false);
    }
    /// Encaixa a ponta: embalo, bônus de primeira, prêmio de conexão e rack completo.
    void Snap(Plug plug, bool robot) {
        var port = plug.target; Attach(plug, port); Sound(660, .08f, robot ? .1f : .3f); var c = plug.cable; plug.at = robot || c.paid ? -99 : Time.time; bool fresh = !c.paid; Spark(port); if (!robot && !plug.used) { plug.used = true; flowS = Mathf.Min(.12f + .06f * Lv(U.Embalo), flowS + .02f); flowT = FlowLen; }
        if (!robot) TrickPlug(c);
        if (!plug.Other.port) { if (!robot) Say("Uma ponta ligada. A outra vai em " + plug.Other.target.Label + "."); return; }
        c.done = c.paid = true; plug.Other.port.Show(); port.Show(); Pulse(plug); int n = Linked; { int w1 = World.Lit(n); for (int w = World.Lit(n - 1); w < w1; w++) LightHouse(w); litHouses = w1; } var s = sectors[c.sector]; double pay = CableRate(c.sector) * (!robot && Role == 1 ? 31.25 : 25); bool clean = fresh && !robot && plug.at - plug.Other.at < 5 + 2 * Lv(U.Etiqueta) + (Role == 1 ? 4 : 0); if (fresh && !robot) { Score(0, 10); if (clean) Score(1, 5); } if (clean) pay += rate * (3 + 2 * Lv(U.Etiqueta)); if (fresh && !robot) pay *= TrickCablePay(c);
        if (fresh) Earn(pay, clean ? "De primeira" : "Cabo ligado"); Sound(990, .2f, robot ? .12f : .3f); if (!robot) Say(!fresh ? "Cabo religado. O sinal voltou." : s.open ? Msgs[(n * 5 + c.id) % Msgs.Length] : "Ligado. " + s.Title + " abre com " + Sector.Need[s.index] + " conexões no total."); if (Lv(U.Chicote) > 1 && data.ties > 0) { data.ties--; c.TieUp(); }
        foreach (var q in c.plugs) { var r = q.port.rack; if (r.Full && !rackFull[r.index]) { rackFull[r.index] = true; data.sprays += Lv(U.Grafite); Earn(CableRate(c.sector) * 60 * Feast, "Rack " + r.Letter + " completo"); Sound(1320, .3f); } }
        Changed(); if (fresh && !robot && Has(U.Mutirao) && ++data.help >= Up.Help[Lv(U.Mutirao)]) { data.help = 0; for (int k = 0; k <= Lv(U.Zap); k++) Neighbours(); }
        if (c.tied) OrderTied(c); if (fresh && !robot) TrickCable(c); if (fresh) { OrderHit(1, c.sector); if (clean) OrderHit(4); }
    }
    /// Mutirão: os vizinhos escolhem um cabo livre de um setor aceso e ligam as duas pontas.
    void Neighbours() {
        var c = cables.Find(x => !x.done && sectors[x.sector].open && Array.TrueForAll(x.plugs, p => !p.Pinned && !p.target.plug && !p.target.rack.broken)); if (!c) { data.help = Up.Help[Lv(U.Mutirao)] - 1; return; }
        c.Untangle(); c.Release(); Settle(); Snap(c.plugs[0], true); Snap(c.plugs[1], true); Say("Mutirão: os vizinhos ligaram um cabo inteiro na " + World.Room[c.sector] + "."); Sound(780, .3f);
    }
    float FlowLen => 12 + 4 * Lv(U.Embalo);
    public static int CoffeeLen(int l) => 15 + 10 * l; public static int CoffeeWait(int l) => 140 - 15 * l; public bool Coffee => coffeeT > 0;
    void Sip() { if (!Has(U.Cafe)) Buzz("A garrafa de café está na vendinha."); else if (coffeeCd > 0 && !Coffee && data.sips > 0) { data.sips--; if (Guest) Ask('s'); coffeeT = CoffeeLen(Lv(U.Cafe)); Sound(520, .25f); Say("Gole extra. " + (data.sips == 1 ? "Resta 1." : "Restam " + data.sips + ".")); } else if (coffeeCd > 0) Buzz("Passando outro café: " + Mathf.CeilToInt(coffeeCd) + " s."); else { coffeeT = CoffeeLen(Lv(U.Cafe)); coffeeCd = CoffeeWait(Lv(U.Cafe)); Sound(520, .25f); Say("Café coado. Agora vai."); } }
    /// Horário nobre: de tempos em tempos um setor aceso rende o dobro.
    void Prime(float dt) {
        if (Calmo) return;
        if (prime >= 0) { if ((primeT -= dt) <= 0 || !sectors[prime].On) { prime = -1; primeIn = 240 - 40 * Lv(U.Radio); Recount(); } return; }
        if (!Has(U.Novela) || (primeIn -= dt) > 0) return; var on = sectors.FindAll(s => s.On && s.Cables > 0); if (on.Count == 0) { primeIn = 10; return; }
        prime = on[UnityEngine.Random.Range(0, on.Count)].index; primeT = 30 + 15 * Lv(U.Novela); Alert("Horário nobre na " + World.Room[prime] + ": rende o dobro por " + Mathf.RoundToInt(primeT) + " s."); Sound(1050, .4f); Recount();
    }
    public void RobotConnect(Plug p) { if (!p.port && !p.target.plug && !p.target.rack.broken) Snap(p, true); else p.parked = true; }
    void Attach(Plug p, Port port) { p.held = p.parked = p.riding = false; p.port = port; port.plug = p; port.aim = false; p.cable.Release(); p.cable.Seat(p.end); port.Show(); p.cable.Plugged(p.end, port.transform); }
    /// Tira o cabo da porta e põe a ponta na mão. O prêmio da conexão não é pago de novo.
    public bool Detach(Port port) {
        var p = port.plug; if (!p) return false; if (Guest) { Ask('x', w => w.Write((ushort)code[port])); return true; } var c = p.cable;
        if (carry > 0) { Buzz("Mãos ocupadas. [Q] devolve o que você está carregando."); return false; }
        if (held.Contains(p.Other) && !Has(U.Par)) { Buzz("Solte a outra ponta deste cabo antes."); return false; }
        if (!Fits(p)) { Buzz("Solte uma ponta da mão antes de tirar este cabo."); return false; }
        int was = Linked; bool on = c.done; if (c.tied) { c.Untie(); data.ties++; } c.done = false; port.plug = null; p.port = null; p.at = -99; p.held = true; p.taut = 0; p.by = who; held.Add(p); if (tool > 1) tool = 0;
        if (on) for (int i = World.Lit(was - 1), e = World.Lit(was); i < e; i++) { DarkHouse(i); litHouses = Mathf.Min(litHouses, i); }
        c.Seat(p.end); port.Show(); if (p.Other.port) p.Other.port.Show(); Sound(240, .1f); Say("Ponta " + port.Label + " na mão. Ela volta para a mesma porta."); Changed(); return true;
    }
    void DarkHouse(int i) { if (i >= 0 && i < World.houses.Count) World.houses[i].sharedMaterial = World.Mat(new Color(.03f, .04f, .06f), .7f); }
    void LightHouse(int i) { if (i >= 0 && i < World.houses.Count) World.houses[i].sharedMaterial = World.Mat(new Color(.9f, .7f, .3f), .3f, i % 4 == 3 ? new Color(1.2f, 1.9f, 2.6f) : new Color(3.4f, 2f, .7f)); }
    public void TieAt(Port p) {
        if (data.ties <= 0) { Buzz("Acabou o velcro. O computador da vendinha enche de graça e vende mais tiras."); return; }
        var l = new List<Cable>(); if (Has(U.Chicote)) { foreach (var q in p.rack.ports) if (q.plug && q.plug.cable.done && !q.plug.cable.tied && !l.Contains(q.plug.cable)) l.Add(q.plug.cable); } else l.Add(p.plug.cable);
        int n = 0; foreach (var c in l) if (data.ties > 0) { data.ties--; c.TieUp(); n++; } Sound(740, .06f); Say(n > 1 ? n + " cabos presos. Todos continuam ligados." : "Preso nas duas pontas. O cabo continua ligado."); foreach (var c in l) if (c.tied) OrderTied(c); Changed();
    }
    public void Crimp(Cable c) { c.cat = Lv(U.Alicate); data.scrap += 2; Sound(860, .12f); Say("Conector novo: " + Cable.Cats[c.cat] + "."); Changed(); }
    public void Clean(Dust d, float amount, bool bot = false) {
        if (Guest) { scrub.TryGetValue(d, out float had); scrub[d] = had + amount; scrubAt[d] = Time.realtimeSinceStartup; d.amount = Mathf.Max(0, d.amount - amount); return; }
        float was = d.amount; d.amount = Mathf.Max(0, d.amount - amount); if (was > .15f && d.amount <= .15f) { d.amount = 0; Earn(Math.Max(d.rack ? 1e3 : 2e3, rate * (d.rack ? 1.5 : 3)) * (1 + .5 * Lv(U.Cera)) * (bot ? .6 : Role == 3 ? 1.5 : 1), "Limpeza"); if (!bot) Score(2, 6); Sound(300, .1f); OrderHit(2); Changed(); }
    }
    int RakeCount => Lv(U.Vassoura) + (tool == 3 ? Up.Rake[Lv(U.Rastelo)] : 2 * Lv(U.Ima)); float RakeLen => (tool == 3 ? 3.6f + .75f * Lv(U.Vara) : 4 + .5f * Lv(U.Ima)) + .6f * Lv(U.Vassoura);

    // ---------- ferramentas ----------
    public void UseTool(Transform cam, bool on, bool click) {
        if (carry > 0) return; var ray = new Ray(cam.position, cam.forward); if (Guest && click && tool > 2 && tool < 6) { Ask('t', w => { w.Write((byte)tool); w.Write((byte)magnet); W3(w, cam.position); W3(w, cam.eulerAngles); }); return; }
        if (tool == 2 && on) { float len = Up.JetLen[Lv(U.Jato)]; foreach (var h in Physics.SphereCastAll(ray, .22f, len, Player.Mask, QueryTriggerInteraction.Collide)) { var d = h.collider.GetComponent<Dust>(); if (d && d.amount > 0) Clean(d, Time.deltaTime * Up.JetForce[Lv(U.Jato)] * (Role == 3 ? 1.125f : .75f)); } }
        else if ((tool == 3 || tool == 4) && click) {
            float len = RakeLen; int heap = -1; for (float d = .5f; d < len && heap < 0; d += .15f) heap = World.PileAt(ray.GetPoint(d));
            if (heap < 0) { Buzz("Aponte para um monte de cabos, mais de perto."); return; }
            var l = cables.FindAll(c => !c.loose && c.heap == heap && (tool == 3 || c.sector == magnet)); l.Sort((a, b) => b.order.CompareTo(a.order)); int n = Mathf.Min(l.Count, RakeCount); if (n == 0) { Buzz(tool == 4 ? "Nenhum cabo da " + World.Room[magnet] + " neste monte." : "Este monte acabou."); return; }
            Vector3 dir = cam.position - World.piles[heap].at; dir.y = 0; dir.Normalize(); for (int i = 0; i < n; i++) l[i].Fling(Quaternion.Euler(0, (i - (n - 1) / 2f) * 22, 0) * dir * 5f); Settle(); Sound(tool == 3 ? 160 : 110, .25f); Say(n + (n == 1 ? " cabo puxado." : " cabos puxados."));
        } else if (tool == 5 && click) {
            if (data.sprays <= 0) { Buzz("Acabou o grafite. O computador da vendinha enche de graça e vende mais."); return; } Plug best = null; float bd = 9; foreach (var h in Physics.SphereCastAll(ray, .15f, 4, Player.Mask, QueryTriggerInteraction.Collide)) { var p = h.collider.GetComponent<Plug>(); if (p && p.cable.knots > 0 && h.distance < bd) { bd = h.distance; best = p; } }
            if (!best) { Buzz("Mire na ponta de um cabo com nó."); return; } data.sprays--; if (--best.cable.knots <= 0) best.cable.Untangle(); Sound(1500, .15f, .12f); Say(best.cable.knots > 0 ? "Falta mais um nó." : "Nó solto.");
        }
    }
    public bool Owned(int t) => t == 0 || Has(new[] { U.Bota, U.Maleta, U.Jato, U.Rastelo, U.Ima, U.Grafite, U.Velcro }[t]);

    // ---------- loja ----------
    /// Já está na prateleira? Produto do bairro novo espera a sala dele abrir.
    public bool Shown(Up u) => u.room < 0 || sectors.Count > u.room && sectors[u.room].open || Bought(u.id) > 0;
    public bool Unlocked(Up u) => Shown(u) && (u.reqLv == 0 || Bought(u.req) >= u.reqLv);
    public bool CanBuy(Up u) => Unlocked(u) && Bought(u.id) < u.Max && data.bytes + Credit >= u.price[Bought(u.id)];
    /// Fiado: quanto dá para ficar devendo, em minutos do sinal de agora.
    public double Credit => rate * 60 * Up.Credit[Lv(U.Fiado)];
    public bool Buy(U id) {
        var u = Up.All[id]; if (!CanBuy(u)) { Sound(130, .15f); return false; } if (Guest) { Ask('b', w => w.Write((byte)id)); return true; } data.bytes -= u.price[Bought(id)]; data.up[(int)id]++; Sound(1100, .2f);
        if (id == U.Caixa) { data.unitStock += 3; Horn(); Say("Três geradores chegaram na área de entrega."); } else if (id == U.Ar) { data.acStock += 2; Horn(); Say("Dois ventiladores chegaram na área de entrega."); } else if (Boxed(id)) { data.parcels.Add((int)id); Pending(); Stack(true); Horn(); Say(u.name + " chegou na área de entrega. Abra a caixa para usar."); } else if (id == U.Croche) foreach (var c in cables) if (!c.loose && c.knots > 0 && c.id * 37 % 100 < 15 * Lv(id)) c.Untangle();
        Changed(); return true;
    }
    public void Refill() { if (Guest) { Ask('r'); return; } data.ties = Mathf.Max(data.ties, Up.Ties[Lv(U.Velcro)]); data.sprays = Mathf.Max(data.sprays, 5 * Lv(U.Grafite)); }
    public void Earn(double v, string why) { data.bytes += v; data.total += v; Pop("+" + Fmt(v) + "   " + why); }

    public void Changed(bool save = true) {
        int n = Linked; data.peak = Mathf.Max(data.peak, n); foreach (var s in sectors) { bool was = s.open; s.open = data.peak >= Sector.Need[s.index]; /* tirar cabo não fecha sala */ if (s.open && !was && s.index > 0 && save) { Alert(s.Title + " abriu! Sala " + (s.index + 1) + " energizada."); Sound(180, .8f); ShowCard(s.index); StartCoroutine(Reflect(s.index)); } s.Refresh(); } Portao.Sync(sectors[8].open); foreach (var r in racks) { r.Refresh(); rackFull[r.index] |= r.Full; }
        foreach (var a in aisles) a.SetActive(Has(U.Cortina)); if (Guest) return; Recount(); while (data.goal < Goals.Length && n >= Goals[data.goal].need) { double prize = Math.Max(20e3, rate * 45) * Feast; string goal = "Meta: " + Goals[data.goal].name.Split(':')[0]; data.goal++; Everyone(() => { Earn(prize, goal); Sound(1200, .4f); }); }
        if (!data.won && n == cables.Count) { data.won = true; if (who) winSoon = true; else Open(Screen2.Win); } if (save) Save();
    }
    public void Alert(string s) { Note(TimeSpan.FromSeconds(data.time).ToString(@"hh\:mm\:ss") + "   " + s); Everyone(() => Say(s)); }
    void Note(string s) { log.Insert(0, s); if (log.Count > 12) log.RemoveAt(12); if (Hosting) All(Pack('L', w => w.Write(s))); }
    public void Open(Screen2 s) { if (who) return; if (player && player.target is Computer && (s == Screen2.Shop || s == Screen2.Console)) Refill(); screen = s; if (s == Screen2.Room) roomPick = slot; RefreshCursor(); }
    void RefreshCursor() { if (test) return; bool free = Paused && screen != Screen2.Chat && screen != Screen2.Filme; Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free; }
    public void Say(string s) { if (Told('T', w => w.Write(s))) return; toast = s; toastT = 4.5f; }
    public void Buzz(string s) { Sound(130, .14f); Say(s); }
    void Incident() {
        incident = (260 + UnityEngine.Random.value * 160) * (1 + .25f * Lv(U.Chave)); if (Linked < 24 || !Has(U.Maleta)) return; int bad = 0; foreach (var r in racks) if (r.broken && r.Used > 0) bad++; if (bad > 0) return;
        var l = racks.FindAll(r => !r.broken && r.Used > 3); if (l.Count == 0) return; var x = l[UnityEngine.Random.Range(0, l.Count)]; x.broken = true; x.damage = UnityEngine.Random.Range(1, Lv(U.Maleta) + 1); Alert("Rack " + x.Letter + " parou: conserte com a maleta."); Sound(100, .6f); Changed();
    }

    // ---------- som ----------
    public void Sound(float hz, float len, float vol = .3f) {
        if (Told('S', w => { w.Write(hz); w.Write(len); w.Write(vol); })) return;
        string k = hz + "/" + len; if (!clips.TryGetValue(k, out var c)) { int n = (int)(44100 * len); var d = new float[n]; for (int i = 0; i < n; i++) { float t = i / 44100f, e = Mathf.Min(1, i / 200f) * Mathf.Pow(1 - i / (float)n, 2); d[i] = e * (Mathf.Sin(6.2832f * hz * t) + .3f * Mathf.Sin(12.566f * hz * t)) * .6f; } c = AudioClip.Create(k, n, 1, 44100, false); c.SetData(d, 0); clips[k] = c; } Toca(c, vol);
    }
    AudioClip Noise(string name, float sec, float low, float hz) { int n = (int)(44100 * sec), f = 4000; var a = new float[n + f]; var r = new System.Random(3); float y = 0; for (int i = 0; i < n + f; i++) { y += ((float)r.NextDouble() * 2 - 1 - y) * low; a[i] = y; } var d = new float[n]; for (int i = 0; i < n; i++) { float k = Mathf.Min(1, i / (float)f); d[i] = Mathf.Lerp(a[n + (i < f ? i : 0)], a[i], k) + (hz > 0 ? .05f * Mathf.Sin(6.28318f * hz * i / 44100f) + .03f * Mathf.Sin(6.28318f * hz * 2 * i / 44100f) : 0); } var c = AudioClip.Create(name, n, 1, 44100, false); c.SetData(d, 0); return c; }
    void Ambience() { hum = gameObject.AddComponent<AudioSource>(); hum.clip = Noise("zumbido", 4, .02f, 60); hum.loop = true; hum.volume = .18f; hum.Play(); water = gameObject.AddComponent<AudioSource>(); water.clip = Noise("jato", 2, .7f, 0); water.loop = true; water.volume = .14f; clips["passo"] = StepClip(); }
    AudioClip StepClip() { int n = 5000; var d = new float[n]; var r = new System.Random(8); float y = 0; for (int i = 0; i < n; i++) { y += ((float)r.NextDouble() * 2 - 1 - y) * .12f; d[i] = y * Mathf.Exp(-i / 900f) * 1.6f; } var c = AudioClip.Create("passo", n, 1, 44100, false); c.SetData(d, 0); return c; }
    public void Step() => Toca(clips["passo"], .5f);
    /// Todo som curto passa por aqui; quando o filme é gravado, fica anotado.
    void Toca(AudioClip c, float v) { audioSrc.PlayOneShot(c, v); Anota(c, null, v); }

    void Update() {
        Net(); Discos(); if (!test) TickNews(); float dt = Time.deltaTime; TickLamparina(dt); toastT -= dt; popT -= dt; Keys(); TickFilme(dt); TickTutorial(dt); if (winSoon) { winSoon = false; Open(Screen2.Win); }
        bool wet = player.jet.activeSelf; if (wet != water.isPlaying) { if (wet) water.Play(); else water.Stop(); }
        if (screen == Screen2.Knot) TickKnot(); if (Online || screen != Screen2.Menu && screen != Screen2.Room && screen != Screen2.Win && screen != Screen2.Saves && screen != Screen2.Nome && screen != Screen2.Filme) { data.time += dt; data.bytes += rate * dt; data.total += rate * dt; }
        if (!Frozen) { coffeeT -= dt; coffeeCd -= dt; crowd = true; TickFuncoes(dt); TickLift(dt); TickTricks(dt); TickNovos(dt); if (Guest) { flowT -= dt; primeT -= dt; if (HasOrder) Ord.t = Mathf.Max(0, Ord.t - dt); } else { Prime(dt); TickOrders(dt); } if (!Guest && flowT > 0 && (flowT -= dt) <= 0) { flowS -= .02f; if (flowS < .005f) flowS = flowT = 0; else flowT = 1.5f; Recount(); } foreach (var h in World.piles) if (h.t && h.k != h.goal) { h.k = Mathf.MoveTowards(h.k, h.goal, dt * .25f); h.t.localScale = new Vector3(1, Mathf.Max(h.k, .01f), 1); bool see = h.k > .012f; if (h.t.gameObject.activeSelf != see) h.t.gameObject.SetActive(see); } if (!Guest) { foreach (var r in racks) r.Tick(dt); Overload(dt); if (!Calmo) incident -= dt; if (incident <= 0 && !test) Incident(); } crowd = false; }
        slowT += dt; if (slowT > .5f) { slowT = 0; foreach (var r in racks) r.Refresh(); foreach (var s in sectors) s.Refresh(); foreach (var r in racks) r.near = (r.transform.position - player.transform.position).sqrMagnitude < 260; foreach (var p in ports) p.Show(); Recount(); Shadows(); Knots(); var eye = player.cam.transform.position; foreach (var c in cables) c.Near(eye); foreach (var r in racks) r.labels.SetActive((r.transform.position - eye).sqrMagnitude < 170); } saveT += dt; if (saveT > 20) { saveT = 0; Save(); }
        if (!Guest) { Slip(); foreach (var m in mates) As(m, Slip); foreach (var m in cargas.Values) if (m && m.held.Count > 0) As(m, Slip); } Guides(); PortLights();
    }
    /// Esticado demais, o cabo escapa da mão: na hora se passou muito, ou depois de meio segundo se passou pouco (ele pode ainda estar sendo puxado).
    void Slip() {
        for (int i = held.Count - 1; i >= 0; i--) {
            var p = held[i]; float d = p.Other.port || p.Other.parked || p.Other.held && p.Other.by != p.by ? Vector3.Distance(p.cable.End(p.end), p.cable.End(1 - p.end)) : 0, most = p.cable.length * 1.02f + .7f;
            if (d <= most) { p.taut = 0; continue; } p.taut += Mathf.Min(Time.deltaTime, .1f); if (p.taut < .5f && d < most * 1.2f) continue;
            p.taut = 0; held.RemoveAt(i); p.held = false; Buzz("O cabo esticou até o fim e escapou da mão.");
        }
    }
    /// O disjuntor aguenta 45 s acima do limite antes de cair.
    void Overload(float dt) {
        foreach (var s in sectors) { if (s.tripped && Lv(U.Disjuntor) > 2) { if ((s.back += dt) > 20 && s.Load <= s.Limit) { s.tripped = false; s.back = s.over = 0; Say("O disjuntor novo religou a sala " + s.Title + " sozinho."); Sound(200, .25f); Changed(); } continue; } s.back = 0;
            if (!s.On || s.Load <= s.Limit + .01f) { s.over = 0; continue; } if (s.over == 0) { Say(s.Title + " passou de " + N1(s.Limit) + " kW: o disjuntor cai em " + Mathf.RoundToInt(Sector.Patience) + " s."); Sound(150, .3f); } s.over += dt; if (s.over >= Sector.Patience) { s.over = 0; s.tripped = true; Alert("Disjuntor da sala " + s.Title + " desarmou: passou de " + N1(s.Limit) + " kW."); Sound(90, .5f); Changed(); } }
    }
    void Shadows() { var l = new List<Light>(); var at = player.transform.position; foreach (var x in World.lamps) { x.shadows = LightShadows.None; if (x.enabled) l.Add(x); } l.Sort((a, b) => (a.transform.position - at).sqrMagnitude.CompareTo((b.transform.position - at).sqrMagnitude)); int n = Fx.Quality == 2 ? 6 : Fx.Quality == 1 ? 3 : 0; for (int i = 0; i < n && i < l.Count; i++) l[i].shadows = LightShadows.Soft; }
    void Knots() { int f = Lv(U.Olho); if (f < 1) return; foreach (var c in cables) if (c.knots > 0) c.KnotGlow(f > 1 || Vector3.Distance(player.transform.position, c.End(0)) < 5); }

    // ---------- guias de luz: porta, farol e caminho ----------
    readonly List<GameObject> pool = new List<GameObject>(); int used; Transform poolRoot;
    Transform Mark(Mesh m, Vector3 pos, Quaternion rot, Vector3 scale, Material mat) {
        if (!poolRoot) { poolRoot = new GameObject("Guias").transform; pool.Clear(); } if (used >= pool.Count) { var n = World.Part(poolRoot, m, pos, mat, false).gameObject; pool.Add(n); } var g = pool[used++]; g.SetActive(true); g.GetComponent<MeshFilter>().sharedMesh = m; g.GetComponent<Renderer>().sharedMaterial = mat; g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = scale; return g.transform;
    }
    static Mesh arrow; static Mesh Arrow { get { if (arrow) return arrow; arrow = new Mesh { vertices = new[] { new Vector3(-.5f, 0, -.3f), new Vector3(0, 0, .3f), new Vector3(.5f, 0, -.3f), new Vector3(0, 0, -.02f) }, triangles = new[] { 0, 1, 3, 3, 1, 2 } }; arrow.RecalculateNormals(); arrow.RecalculateBounds(); return arrow; } }
    void Guides() {
        used = 0; Beads(); FussGuides(); MachineGuides(); TrickGuides(); NovosGuias(); TutorialGuias();
        int luz = Lv(U.Vaga), sin = luz < 2 ? 0 : luz, sc = Lv(U.Giz) > 1 ? 3 : Lv(U.Giz); var seen = new HashSet<Rack>(); var went = new HashSet<Rack>(); float pulse = .75f + .25f * Mathf.Sin(Time.time * 5);
        for (int i = held.Count - 1; i >= 0; i--) {
            var p = held[i].target; var c = World.SecCol[p.rack.sector]; Vector3 at = p.transform.position, up = Vector3.up, side = p.transform.right, face = p.rack.Out; var turn = p.transform.rotation; bool main = i == held.Count - 1;
            if (luz > 0) { float s = luz == 1 ? 1 : 1.35f; var m = World.Glow(new Color(.5f, 2.2f, 2.6f) * (luz > 2 ? 1.6f : 1)); foreach (int k in new[] { -1, 1 }) { Mark(Geo.Box(new Vector3(.24f, .02f, .02f), .003f), at + up * (k * .1f * s) + face * .03f, turn, Vector3.one * (s * (.9f + .1f * pulse)), m); Mark(Geo.Box(new Vector3(.02f, .22f, .02f), .003f), at + side * (k * .12f * s) + face * .03f, turn, Vector3.one * (s * (.9f + .1f * pulse)), m); } }
            if (sin > 0 && seen.Add(p.rack)) { var top = p.rack.transform.position + up * 2.62f - face * .1f; Mark(Geo.Box(new Vector3(1.5f, .06f, .08f), .01f), top, turn, Vector3.one, World.Glow(c * 2.6f)); if (sin > 1) Mark(Arrow, top + Vector3.up * (.75f + .12f * pulse), turn * Quaternion.Euler(90, 0, 0), Vector3.one * .9f, World.Glow(c * 2.2f)); if (sin > 2) Mark(Geo.Lathe(16, .3f, 0, .3f, 1), new Vector3(top.x, 0, top.z) + face * .75f, Quaternion.identity, new Vector3(1, 8, 1), World.Glow(c * .22f)); }
            if (sc > 0 && (main || sc > 2)) {
                if (went.Count < 6 && went.Add(p.rack)) {
                var pts = World.Path(player.transform.position, p.rack.transform.position + face * 1.1f);
                float off = Time.time * 1.4f % 1.1f; for (int k = 0; k < pts.Count - 1; k++) { var d = pts[k + 1] - pts[k]; float L = d.magnitude; if (L < .4f) continue; var rot = Quaternion.LookRotation(d / L); for (float q = off + .6f; q < L; q += 1.1f) if (used < 160) Mark(Arrow, pts[k] + d / L * q, rot, Vector3.one * .42f, World.Glow(c * .9f)); } }
                if (sc > 1) for (int k = 0; k < 12; k++) { float an = k * .5236f + Time.time, R2 = .22f + .04f * pulse; Mark(Geo.Box(new Vector3(.05f, .016f, .016f), .003f), at + side * (Mathf.Cos(an) * R2) + up * (Mathf.Sin(an) * R2) + face * .05f, turn * Quaternion.Euler(0, 0, an * Mathf.Rad2Deg + 90), Vector3.one, World.Glow(new Color(2.4f, 1.6f, .4f))); }
            }
        }
        for (int i = used; i < pool.Count; i++) if (pool[i]) pool[i].SetActive(false);
    }
}
