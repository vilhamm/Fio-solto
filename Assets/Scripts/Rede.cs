using System;
using Sock = System.Net.Sockets.Socket;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

/// Jogo em turma: o dono da sala guarda o mundo e decide tudo; os outros mandam o que querem fazer e recebem como ficou.
public partial class Game {
    public const int Most = 8; const string Magic = "FIOSOLTO-REDE-2"; const int Loose = 100000; const float Fine = 250;
    public readonly List<Mate> mates = new List<Mate>(); bool roomUp; public bool Hosting => roomUp; public bool Guest; public bool Online => Hosting || Guest;
    Door door; Link up; int myId = 1; string roomId = ""; readonly List<(Link l, float t)> knocking = new List<(Link, float)>();
    Mate who; bool crowd, winSoon, hostSoon, joined; string leaveSoon; Mate kickSoon; int litHouses, uids; float poseT, flushT, scrubT;
    readonly List<Interactable> all = new List<Interactable>(); readonly Dictionary<Interactable, int> code = new Dictionary<Interactable, int>(); readonly List<Vehicle> cars = new List<Vehicle>(); int print;
    readonly Dictionary<Dust, float> scrub = new Dictionary<Dust, float>(), scrubAt = new Dictionary<Dust, float>(); float[] dirtNow; int[] rested; bool[] resting;
    public Vector3 armAt, sweepAt; public float sweepYaw; class Hook { public Vector3 goal, pos; public Transform t; public bool seen; } readonly Dictionary<Plug, Hook> hooks = new Dictionary<Plug, Hook>();
    /// Onde cada um aparece ao entrar: duas filas na porta do galpão.
    static Vector3 Born(int id) => new Vector3(2.2f - ((id - 1) % 4 + 1) * 1.1f, .05f, id > 4 ? -17.4f : -18.6f);
    string HostNick { get { var m = mates.Find(x => x.id == 1); return m ? m.nick : "..."; } }
    int BasePort { get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-porta"); return i > 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int p) && p > 0 && p < 65000 ? p : Door.First; } }

    /// Numera tudo o que dá para usar. O mundo nasce igual em todos os computadores, então o número vale para todos.
    void Things() {
        all.Clear(); code.Clear(); cars.Clear(); foreach (var t in World.Root.GetComponentsInChildren<Interactable>(true)) { code[t] = all.Count; all.Add(t); if (t is Vehicle v) cars.Add(v); }
        unchecked { print = all.Count; foreach (var c in cables) print = print * 31 + c.plugs[0].target.id * 1000 + c.plugs[1].target.id + c.order * 7 + c.heap; } dirtNow = new float[dust.Count]; for (int i = 0; i < dust.Count; i++) dirtNow[i] = dust[i].amount; rested = new int[cables.Count]; resting = new bool[cables.Count]; scrub.Clear(); scrubAt.Clear(); hooks.Clear(); armAt = arm.At; sweepAt = sweep.transform.position; sweepYaw = 0;
    }
    public bool Riding(U k) => who ? who.ride && who.ride.kind == k : player.ride && player.ride.kind == k;
    public bool Taken(U k) => mates.Exists(m => m.ride && m.ride.kind == k);

    // ---------- recados ----------
    static byte[] Pack(char type, Action<BinaryWriter> fill = null) { using var ms = new MemoryStream(); using var w = new BinaryWriter(ms); w.Write((byte)type); fill?.Invoke(w); w.Flush(); return ms.ToArray(); }
    static void W3(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    static float F1(BinaryReader r) { float v = r.ReadSingle(); if (float.IsNaN(v) || float.IsInfinity(v)) throw new InvalidDataException(); return Mathf.Clamp(v, -1000, 1000); }
    static Vector3 R3(BinaryReader r) => new Vector3(F1(r), F1(r), F1(r));
    void Ask(char type, Action<BinaryWriter> fill = null) => up?.Send(Pack(type, fill));
    void All(byte[] b) { foreach (var m in mates) m.link?.Send(b); }
    /// Aviso, som e dinheiro na tela vão para quem fez a ação. Devolve se já foi entregue a outro.
    bool Told(char type, Action<BinaryWriter> fill) { if (who) { who.link?.Send(Pack(type, fill)); return true; } if (crowd && Hosting && mates.Count > 0) All(Pack(type, fill)); return false; }
    public void Everyone(Action a) { var w = who; bool c = crowd; who = null; crowd = true; try { a(); } finally { who = w; crowd = c; } }
    void Pop(string s) { if (Told('E', w => w.Write(s))) return; pop = s; popT = 2.4f; }
    public void Flung(Cable c, Vector3 v) { if (Hosting) All(Pack('F', w => { w.Write((ushort)c.id); W3(w, v); })); }
    /// Faz uma ação com as mãos de outro jogador.
    void As(Mate m, Action a) {
        var (h0, t0, c0, r0, g0, v0, s0, w0, cr, cl) = (held, tool, carry, turn, magnet, moving, spot, who, crowd, carryLv); if (!who) ownCarry = carry; carryLv = m.carryLv; held = m.held; tool = m.tool; carry = m.carry; turn = 0; magnet = m.magnet; moving = m.moving; spot = null; who = m; crowd = false;
        try { a(); } finally { bool dt = tool != m.tool, dc = carry != m.carry || moving != m.moving; m.tool = tool; m.carry = carry; m.carryLv = carryLv; m.moving = moving; (held, tool, carry, turn, magnet, moving, spot, who, crowd, carryLv) = (h0, t0, c0, r0, g0, v0, s0, w0, cr, cl); if (dt || dc) m.link?.Send(Pack('Y', w => { w.Write((byte)m.carry); w.Write(m.moving ? m.moving.uid : 0); w.Write((byte)(dt ? m.tool : 255)); w.Write((byte)m.carryLv); })); }
    }
    int IdOf(Interactable t) => t is Machine m ? Loose + m.uid : t is Parcel p ? Loose + p.uid : code.TryGetValue(t, out int k) ? k : -1;
    Interactable ById(int id) { if (id >= Loose) { foreach (var m in machines) if (m.uid == id - Loose) return m; foreach (var p in boxes) if (p.uid == id - Loose) return p; return null; } return id >= 0 && id < all.Count ? all[id] : null; }
    static int ModeOf(Interactable t) => t is Port p ? p.Mode : t is Machine m ? m.Mode : 0;
    /// O jogador usou alguma coisa. Convidado pede ao dono da sala; o que é só da tela dele acontece aqui mesmo.
    public void Act(Interactable t) {
        if (!Guest || t is Computer || t is Trick { Mine: true } || t is Peca { mine: true } || t is RackDoor || t is Vehicle || t is Dust || t is Plug k && k.cable.knots > 0 && !Coxinha || t is Port q && !q.plug && (held.Count == 0 || q.rack.broken || !held.Exists(h => h.target == q))) { int bagN = data.bag.Count; t.Use(); if (!Guest) Garfo(t, bagN); return; }
        Ask('u', w => { w.Write(IdOf(t)); w.Write((byte)ModeOf(t)); w.Write((byte)tool); w.Write(Input.GetKey(KeyCode.LeftControl) || armfulInTest); });
    }
    bool armfulInTest;

    // ---------- abrir, entrar e sair ----------
    bool OpenRoom() {
        if (Online) return true; if (test) try { door = new Door(BasePort); } catch (Exception e) { Debug.LogWarning("Sala: " + e.Message); door = null; return false; } // a tomada comum só existe nos testes: no jogo só entra quem foi convidado pela Steam
        roomUp = true; given = ""; myId = 1; roomId = Guid.NewGuid().ToString("N"); roomMsg = ""; Application.runInBackground = true; Card(); return true;
    }
    void Card() { if (door != null) door.card = Application.version + "|" + MyName + "|" + (mates.Count + 1) + "|" + door.port + "|" + roomId; if (Hosting && !test) Vapor.Host(Application.version, MyName); }
    void CloseRoom(string why) { if (!Hosting) return; var bye = Pack('X', w => w.Write(why)); foreach (var m in mates.ToArray()) { m.link.Send(bye); Gone(m, false); } foreach (var (l, _) in knocking) l.Close(); knocking.Clear(); Vapor.Unhost(); door?.Shut(); door = null; roomUp = false; Application.runInBackground = test; Save(); }
    void Hangup() { if (Hosting) { var bye = Pack('X', w => w.Write("O dono da sala fechou o jogo.")); foreach (var m in mates) { m.link.Send(bye); m.link.Close(true); } door?.Shut(); door = null; roomUp = false; } else if (Guest) { up?.Close(true); up = null; } Vapor.Stop(); }
    void Gone(Mate m, bool say = true) {
        if (!mates.Contains(m)) return; As(m, () => { while (carry > 0 || held.Count > 0) Drop(); }); LeaveTeam(m); m.Mount(null); mates.Remove(m); m.link.Close(); Destroy(m.gameObject); Card(); if (say) Everyone(() => Say(m.nick + " saiu da sala.")); Save();
    }
    class Try1 { public volatile Sock s; public Link l; public bool steam; public volatile string bad; public volatile bool drop; public float t; } Try1 joining; Link hello;
    void Join(string host, int port) {
        if (Online || joining != null) return; roomMsg = "Chamando " + host + "..."; var j = joining = new Try1 { t = Time.realtimeSinceStartup };
        new Thread(() => { try { var s = Door.Call(host, port); if (j.drop) s.Close(); else j.s = s; } catch (SocketException e) when (e.SocketErrorCode == SocketError.HostNotFound || e.SocketErrorCode == SocketError.NoData) { j.bad = "Esse endereço não existe. Confira se está escrito certo."; } catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionRefused) { j.bad = "O computador respondeu, mas não tem sala aberta nele."; } catch (Exception) { j.bad = "Ninguém atendeu. Confira o endereço e se o Windows do dono da sala liberou o jogo na rede."; } }) { IsBackground = true, Name = "chamada" }.Start();
    }
    /// Entra pela Steam, na sala de quem convidou.
    void JoinSteam(ulong lobby) {
        if (Online || joining != null) return; roomMsg = "Chamando pela Steam..."; var j = joining = new Try1 { t = Time.realtimeSinceStartup, steam = true }; Vapor.Join(lobby, l => { if (j.drop) l.Close(); else j.l = l; }, s => j.bad = s);
    }
    void TickSteam() {
        if (test) return; if (screen == Screen2.Room) Vapor.Start(5); else if (screen == Screen2.Menu) Vapor.Start(15); Vapor.Tick();
        if (Vapor.fresh != null) { var c = Vapor.fresh; Vapor.fresh = null; Sound(880, .25f); if (!Online) Say(c.name + " convidou você. Aperte Esc para ver."); else if (!Guest) Say(c.name + " convidou você, mas a sua sala está aberta."); }
        if (Vapor.wanted == 0) return; ulong w = Vapor.wanted; Vapor.wanted = 0; if (Online || joining != null) { Say("Para aceitar o convite, saia primeiro da sala em que você está."); return; } Open(Screen2.Room); if (Named) JoinSteam(w); else roomMsg = "Escreva seu nome e clique em ENTRAR no convite.";
    }
    void TickJoin() {
        var j = joining; if (j == null) return; if (j.bad != null) { roomMsg = j.bad; joining = null; return; }
        if (hello == null && (j.s != null || j.l != null)) { hello = j.l ?? new Link(j.s); hello.limit = 4 << 20; /* o galpão inteiro chega logo atrás das boas-vindas */ j.t = Time.realtimeSinceStartup; string n = MyName; hello.Send(Pack('h', w => { w.Write(Magic); w.Write(Application.version); w.Write(n); })); }
        if (hello == null) { if (Time.realtimeSinceStartup - j.t > (j.steam ? 35 : 20)) { j.drop = true; if (j.steam) Vapor.Abandon(); roomMsg = "Ninguém atendeu."; joining = null; } return; } string no = null;
        if (hello.inbox.TryDequeue(out var b)) {
            try { using var r = new BinaryReader(new MemoryStream(b)); char c = (char)r.ReadByte(); if (c == 'X') no = Line(r); else if (c == 'w') { int id = r.ReadByte(), p = r.ReadInt32(); if (p != print) no = "O galpão desta sala é de outra versão do jogo."; else if (id < 2 || id > Most) no = "A sala respondeu algo que não entendi."; else { Enter(hello, id); hello = null; joining = null; return; } } else no = "A sala respondeu algo que não entendi."; } catch (Exception e) { Debug.LogWarning("Entrada: " + e); no = "A sala respondeu algo que não entendi."; }
        } else if (hello.dead) no = "A ligação caiu antes de entrar."; else if (Time.realtimeSinceStartup - j.t > 10) no = "A sala não respondeu.";
        if (no != null) { roomMsg = no; hello.Close(); hello = null; joining = null; if (j.steam) Vapor.Abandon(); }
    }
    static string Line(BinaryReader r) { var s = r.ReadString(); return (s.Length > 200 ? s.Substring(0, 200) : s).Replace("<", ""); }
    /// Guarda o meu galpão e entra no do outro.
    void Enter(Link l, int id) {
        Save(); up = l; myId = id; given = ""; Guest = true; joined = false; roomMsg = ""; Application.runInBackground = true; float t0 = Time.realtimeSinceStartup; Wipe(); Setup(false); if (test) Debug.Log("TEMPO montar o galpão " + (Time.realtimeSinceStartup - t0)); player.Teleport(Born(id)); player.LookAt(new Vector3(0, 2.4f, -6)); Open(Screen2.None); Say("Entrando na sala...");
    }
    void Leave(string why) {
        if (!Guest) return; up?.Close(); up = null; Vapor.Abandon(); foreach (var m in mates) if (m) Destroy(m.gameObject); mates.Clear(); Guest = false; given = ""; myId = 1; Application.runInBackground = test; Wipe(); Setup(!test); roomMsg = why; toastT = popT = 0; Open(Screen2.Room);
    }

    // ---------- procurar salas ----------
    readonly Dictionary<string, Door.Found> found = new Dictionary<string, Door.Found>(); readonly ConcurrentQueue<Door.Found> heard = new ConcurrentQueue<Door.Found>(); volatile bool searching; float searchT;
    void TickSearch() {
        while (heard.TryDequeue(out var f)) { f.nick = CleanName(f.nick); if (f.nick == "") f.nick = "Vizinho"; if (f.version.Length > 12) f.version = "?"; if (found.TryGetValue(f.id, out var o) && f.lobby != 0 && o.lobby == 0) continue; if (o != null && (f.seen - o.seen).TotalSeconds < 1.3) continue; if (found.Count < 12 || found.ContainsKey(f.id)) found[f.id] = f; }
        if (!test || screen != Screen2.Room || Online) return; string old = null; foreach (var p in found) if ((DateTime.UtcNow - p.Value.seen).TotalSeconds > 6) old = p.Key; if (old != null) found.Remove(old);
        if (searching || Time.realtimeSinceStartup < searchT) return; searching = true; searchT = Time.realtimeSinceStartup + 2; int port = BasePort; new Thread(() => { try { Door.Search(port, f => heard.Enqueue(f)); } catch (Exception) { } searching = false; }) { IsBackground = true, Name = "procura" }.Start();
    }

    /// Uma vez por quadro, antes de tudo.
    void Net() {
        TickSwap(); if (hostSoon) { hostSoon = false; OpenRoom(); } if (kickSoon) { var m = kickSoon; kickSoon = null; m.link.Send(Pack('X', w => w.Write("O dono da sala tirou você."))); Vapor.Bar(m.link); Gone(m); }
        if (leaveSoon != null) { var s = leaveSoon; leaveSoon = null; if (Hosting) CloseRoom("O dono fechou a sala."); else Leave(s); }
        TickSteam(); TickJoin(); TickSearch(); if (Hosting) HostTick(); else if (Guest) GuestTick();
    }

    // ---------- dono da sala ----------
    void HostTick() {
        while (Vapor.came.Count > 0) { var l = Vapor.came.Dequeue(); if (knocking.Count >= 8) l.Close(); else knocking.Add((l, Time.realtimeSinceStartup)); }
        while (door != null && door.came.TryDequeue(out var s)) { if (knocking.Count >= 8) { s.Close(); continue; } try { knocking.Add((new Link(s), Time.realtimeSinceStartup)); } catch (Exception) { s.Close(); } }
        for (int i = knocking.Count - 1; i >= 0; i--) { var (l, t) = knocking[i]; if (l.inbox.TryDequeue(out var b)) { knocking.RemoveAt(i); Welcome(l, b); } else if (l.dead || Time.realtimeSinceStartup - t > 5) { knocking.RemoveAt(i); l.Close(); } }
        bool busy = false; foreach (var m in mates.ToArray()) {
            try { int n = 0; while (n++ < 400 && mates.Contains(m) && m.link.inbox.TryDequeue(out var b)) busy |= FromGuest(m, b); } catch (Exception e) { Debug.LogWarning("Recado ruim de " + m.nick + ": " + e); m.link.Send(Pack('X', w => w.Write("A ligação com a sala se perdeu."))); Gone(m); continue; }
            if (m.link.dead && m.link.inbox.IsEmpty) Gone(m);
        }
        busy |= Blows(); float now = Time.realtimeSinceStartup; for (int i = 0; i < cables.Count; i++) { bool z = cables[i].loose && !cables[i].tied && cables[i].Asleep; if (z && !resting[i]) rested[i]++; resting[i] = z; }
        if (busy || now >= flushT) { flushT = now + .1f; foreach (var m in mates) Flush(m, now); } if (now >= poseT) { poseT = now + .05f; if (mates.Count > 0) All(Pack('P', Poses)); }
    }
    void Welcome(Link l, byte[] b) {
        void No(string s) { l.Send(Pack('X', w => w.Write(s))); l.Close(); }
        try {
            using var r = new BinaryReader(new MemoryStream(b)); if (r.ReadByte() != 'h' || r.ReadString() != Magic) { l.Close(); return; } string v = r.ReadString(), n = CleanName(r.ReadString()); if (n == "") n = "Vizinho";
            if (v != Application.version) { No("Versões diferentes: a sala usa a " + Application.version + ". Feche e abra o jogo para ele se atualizar."); return; } if (mates.Count + 1 >= Most) { No("A sala está cheia: já são " + Most + "."); return; }
            int id = 2; while (mates.Exists(m => m.id == id)) id++; n = Unique(n, id);
            var a = Mate.Make(id, n, Born(id)); a.link = l; l.limit = 32 << 10; a.cab = new int[cables.Count]; a.dirt = new int[dust.Count]; a.rest = new int[cables.Count]; Array.Fill(a.cab, -1); Array.Fill(a.dirt, -1); l.Send(Pack('w', w => { w.Write((byte)id); w.Write(print); })); for (int i = log.Count - 1; i >= 0; i--) { string s = log[i]; l.Send(Pack('L', w => w.Write(s))); }
            Everyone(() => Say(n + " chegou para ajudar.")); Sound(780, .2f); mates.Add(a); JoinTeam(id, n); Card();
        } catch (Exception) { l.Close(); }
    }
    /// Um pedido de quem está na sala. Devolve se mudou alguma coisa.
    bool FromGuest(Mate m, byte[] b) {
        using var r = new BinaryReader(new MemoryStream(b)); char c = (char)r.ReadByte(); switch (c) {
            case 'p': {
                var p = R3(r); float y = F1(r), pt = F1(r); int tb = r.ReadByte(); m.lume = (tb & 32) != 0; m.Strike((tb & 16) != 0); m.tool = Mathf.Min(tb & 15, 6); m.magnet = Mathf.Clamp(r.ReadByte(), 0, World.Rooms - 1); int k = r.ReadByte(); m.height = Mathf.Clamp(F1(r), 0, 20); m.wet = r.ReadBoolean(); m.Dance(r.ReadByte()); if (k == 247) { var dp = R3(r); float dy = F1(r); if (droneDono == m.id) { dp.y = Mathf.Clamp(dp.y, .3f, 10.5f); dronePos = dp; droneYaw = dy; } } m.modo = k >= 245 && k < 255 ? k : 0; bool desceu = k >= 245 && m.Desce(); m.Pose(p, y, pt); if (desceu) { As(m, TrimHeld); return true; } var v = k >= 245 ? null : cars.Find(x => (int)x.kind == k); if (v == m.ride) return false;
                if (v && (!Has(v.kind) || player.ride == v || Taken(v.kind))) { m.link.Send(Pack('O')); return false; } m.Mount(v); As(m, TrimHeld); return true; }
            case 'B': { int op = r.ReadByte(), a = r.ReadInt16(); Vector3 p = R3(r), v = R3(r); As(m, () => Faz(op, a, p, v)); return true; }
            case 'u': { var t = ById(r.ReadInt32()); int mode = r.ReadByte(), tl = Mathf.Clamp(r.ReadByte(), 0, 6); m.tool = tl; m.ctrl = r.ReadBoolean(); if (!t || t is Vehicle || t is Computer || t is RackDoor) return false; As(m, () => { if (!t.gameObject.activeInHierarchy || !(t is Port) && !t.Ready || ModeOf(t) != mode || carry > 0) return; int bagN = data.bag.Count; t.Use(); Garfo(t, bagN); }); m.ctrl = false; return true; }
            case 'x': { var t = ById(r.ReadUInt16()) as Port; if (t) As(m, () => Detach(t)); return true; }
            case 'q': As(m, Drop); return true; case 'l': Elevador.alto = r.ReadBoolean(); return true;
            case 'a': As(m, () => { if (carry == 0) DropAll(); }); return true;
            case 't': { m.tool = Mathf.Clamp(r.ReadByte(), 0, 6); m.magnet = Mathf.Clamp(r.ReadByte(), 0, World.Rooms - 1); var p = R3(r); var e = R3(r); if (!Owned(m.tool)) return false; var (p0, r0) = (m.eye.position, m.eye.rotation); m.eye.SetPositionAndRotation(p, Quaternion.Euler(e)); try { As(m, () => UseTool(m.eye, true, true)); } finally { m.eye.SetPositionAndRotation(p0, r0); } return true; }
            case 'c': { int n = r.ReadByte(); for (int i = 0; i < n; i++) { int d = r.ReadUInt16(); float v = Mathf.Clamp(F1(r), 0, 2); if (d < dust.Count) As(m, () => Clean(dust[d], v)); } return n > 0; }
            case 'b': { int id = r.ReadByte(); if (Up.All.ContainsKey((U)id)) As(m, () => Buy((U)id)); return true; }
            case 'j': { var s = CleanLine(r.ReadString()); if (s != "" && m.talk.Ok(6)) Spread(m.id, s); return false; }
            case 'i': { var s = CleanName(r.ReadString()); if (s == "") return false; if (m.renames.Ok(20)) Rename(m, s); else m.link.Send(Pack('T', w => w.Write("Calma: espere um pouco para trocar de nome de novo."))); return true; }
            case 'd': { int k = r.ReadByte(); As(m, () => PickRole(k)); return true; }
            case 'o': As(m, SwapOrder); return true; case 'r': Refill(); return true; case 'n': { int id = r.ReadByte(); As(m, () => BuyPack((U)id)); return true; } case 's': data.sips = Mathf.Max(0, data.sips - 1); return true; case 'g': data.sprays = Mathf.Max(0, data.sprays - 1); return true;
            case 'f': { int k = r.ReadByte(); if (k < racks.Count) As(m, () => Mend(racks[k])); return true; }
            case 'k': { if (ById(r.ReadUInt16()) is Plug p) As(m, () => Unknot(p)); return true; }
            case 'v': { int k = r.ReadByte(); As(m, () => TakeOut(k)); return true; } case 'w': As(m, StoreHand); return true;
            case 'm': { var at = R3(r); float y = F1(r); bool top = r.ReadBoolean(); if (m.carry == 0) return false; As(m, () => { spot = Try(carry, HandLv, at, y, top); Place(); }); return true; }
            case 'z': if (test) { string s = r.ReadString(); if (s == "?") m.link.Send(Pack('Z', w => { w.Write(Digest()); Shapes(w); })); else Rig(s, m); } return true;
        }
        throw new InvalidDataException("recado " + (int)c);
    }
    void Poses(BinaryWriter w) {
        var pt = player.transform; w.Write((byte)(mates.Count + 1)); void One(int id, Vector3 p, float yaw, float pitch, int tl, int cr, Vehicle ride, float h, bool wet, byte em, int modo) { w.Write((byte)id); W3(w, p); w.Write(yaw); w.Write(pitch); w.Write((byte)tl); w.Write((byte)cr); w.Write((byte)(ride ? (int)ride.kind : modo > 0 ? modo : 255)); w.Write(h); w.Write(wet); w.Write(em); }
        One(1, pt.position, player.DrawYaw, player.DrawPitch, tool | Punch | Lume, carry, player.ride, player.ride ? player.ride.height : 0, player.jet.activeSelf, player.EmoteRaw, player.Carona); foreach (var m in mates) One(m.id, m.goal, m.yaw, m.pitch, m.tool | (m.hitting ? 16 : 0) | (m.lume ? 32 : 0), m.carry, m.ride, m.height, m.wet, m.EmoteRaw, m.modo);
        W3(w, arm.At); W3(w, sweep.transform.position); w.Write(sweep.transform.eulerAngles.y); var l = Rider.all.FindAll(x => x.plug && x.plug.riding); bool load = arm.Load && arm.Load.riding; w.Write((byte)(l.Count + (load ? 1 : 0))); foreach (var x in l) { w.Write((ushort)code[x.plug]); W3(w, x.plug.cable.End(x.plug.end)); w.Write(true); } if (load) { w.Write((ushort)code[arm.Load]); W3(w, arm.Load.cable.End(arm.Load.end)); w.Write(false); }
        PosNovos(w);
    }
    static int EndOf(Plug p) => p.port ? 1 : p.riding ? 2 : p.parked ? 3 : p.held ? 4 : 0;
    static int CodeOf(Cable c) => (c.loose ? 1 : 0) | Mathf.Clamp(c.knots, 0, 3) << 1 | c.cat << 3 | (c.tied ? 32 : 0) | (c.done ? 64 : 0) | (c.paid ? 128 : 0) | EndOf(c.plugs[0]) << 8 | EndOf(c.plugs[1]) << 11;
    void Machines(BinaryWriter w) { w.Write((ushort)machines.Count); foreach (var q in machines) { w.Write(q.uid); w.Write((byte)q.kind); w.Write((byte)q.lv); w.Write((sbyte)q.room); w.Write(q.away); w.Write(q.top); w.Write(q.eff); W3(w, q.transform.position); w.Write(q.yaw); } }
    /// Manda para um jogador só o que mudou desde a última vez.
    void Flush(Mate m, float now) {
        var bag = new List<byte[]>(); void Once(string key, char type, Action<BinaryWriter> fill) { var b = Pack(type, fill); if (m.sent.TryGetValue(key, out var o) && o.AsSpan().SequenceEqual(b)) return; m.sent[key] = b; bag.Add(b); }
        Once("I", 'I', w => { w.Write((byte)(mates.Count + 1)); w.Write((byte)1); w.Write(MyName); foreach (var q in mates) { w.Write((byte)q.id); w.Write(q.nick); } }); Once("U", 'U', w => { for (int i = 0; i < Up.Most; i++) w.Write((byte)data.up[i]); }); Once("K", 'K', w => { w.Write((ushort)boxes.Count); foreach (var p in boxes) { w.Write(p.uid); w.Write((byte)p.id); W3(w, p.home); } }); Once("M", 'M', Machines); Once("EL", 'e', w => w.Write(Elevador.alto));
        var l = new List<int>(); for (int i = 0; i < cables.Count; i++) { int k = CodeOf(cables[i]); if (k != m.cab[i]) { m.cab[i] = k; l.Add(i); } } if (l.Count > 0) bag.Add(Pack('C', w => { w.Write((ushort)l.Count); foreach (int i in l) { var c = cables[i]; w.Write((ushort)i); w.Write((ushort)m.cab[i]); foreach (var p in c.plugs) if (EndOf(p) == 2 || EndOf(p) == 3) W3(w, c.End(p.end)); } }));
        void Hands(int id, List<Plug> h) => Once("H" + id, 'H', w => { w.Write((byte)id); w.Write((byte)h.Count); foreach (var p in h) w.Write((ushort)code[p]); }); Hands(1, held); foreach (var q in mates) Hands(q.id, q.held); foreach (var q in cargas.Values) if (q) Hands(q.id, q.held); Once("NV", 'n', PackNovos);
        Once("B", 'B', w => { foreach (var v in cars) { bool on = player.ride == v || Taken(v.kind); w.Write(on); if (!on) { W3(w, v.transform.position); w.Write(v.transform.eulerAngles.y); } } });
        int had = bag.Count; Once("Q", 'Q', PackTurno); if (bag.Count > had) m.tD = 0; SendTricks(m, bag);
        if (now >= m.tD) { m.tD = now + .2f; bag.Add(Pack('D', w => { w.Write(data.bytes); w.Write(data.total); w.Write(data.time); w.Write(data.goal); w.Write(data.help); w.Write(data.ties); w.Write(data.sprays); w.Write(data.sips); w.Write(data.unitStock); w.Write(data.acStock); w.Write((byte)Mathf.Min(255, data.bag.Count)); for (int i = 0; i < data.bag.Count && i < 255; i++) w.Write((byte)data.bag[i]); w.Write(liftHot); w.Write(data.scrap); w.Write(data.peak); w.Write(data.won); w.Write(data.orders); w.Write(rate); w.Write(flowT); w.Write(flowS); w.Write((sbyte)prime); w.Write(primeT); w.Write(HasOrder); if (HasOrder) { var o = Ord; w.Write((byte)o.kind); w.Write((byte)o.room); w.Write((ushort)o.need); w.Write((ushort)o.got); w.Write((byte)o.who); w.Write((short)o.rack); w.Write(o.t); } w.Write(dayT); w.Write(ev == null ? 0 : ev.t); })); }
        if (now >= m.tR) {
            m.tR = now + .5f; Once("R", 'R', w => { foreach (var r in racks) { w.Write((byte)((r.broken ? 1 : 0) | (r.off ? 2 : 0) | (rackFull[r.index] ? 4 : 0) | r.damage << 3)); w.Write((byte)Mathf.Clamp(Mathf.RoundToInt(r.temp * 3), 0, 255)); } foreach (var s in sectors) { w.Write((byte)((s.tripped ? 1 : 0) | (s.lampFixed ? 2 : 0))); w.Write((byte)Mathf.CeilToInt(s.over)); } });
            var d = new List<int>(); for (int i = 0; i < dust.Count; i++) { int v = Mathf.RoundToInt(Mathf.Clamp01(dust[i].amount) * 250); if (v != m.dirt[i]) { m.dirt[i] = v; d.Add(i); } } if (d.Count > 0) bag.Add(Pack('W', w => { w.Write((ushort)d.Count); foreach (int i in d) { w.Write((ushort)i); w.Write((byte)m.dirt[i]); } }));
        }
        for (int i = 0; i < cables.Count; i++) if (resting[i] && m.rest[i] != rested[i]) { m.rest[i] = rested[i]; var c = cables[i]; bag.Add(Pack('N', w => { w.Write((ushort)c.id); Nodes(w, c); })); }
        if (bag.Count > 0) m.link.Send(Pack('G', w => { w.Write((ushort)bag.Count); foreach (var b in bag) { w.Write(b.Length); w.Write(b); } }));
    }
    static void Nodes(BinaryWriter w, Cable c) { for (int k = 0; k < Cable.Points; k++) { var p = c.Node(k) * Fine; w.Write((short)Mathf.Clamp(Mathf.RoundToInt(p.x), -32000, 32000)); w.Write((short)Mathf.Clamp(Mathf.RoundToInt(p.y), -32000, 32000)); w.Write((short)Mathf.Clamp(Mathf.RoundToInt(p.z), -32000, 32000)); } }
    static Vector3[] Nodes(BinaryReader r) { var q = new Vector3[Cable.Points]; for (int k = 0; k < q.Length; k++) q[k] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / Fine; return q; }

    // ---------- convidado ----------
    void GuestTick() {
        string end = null; try { while (up.inbox.TryDequeue(out var b)) if ((end = FromHost(b)) != null) break; } catch (Exception e) { Debug.LogWarning("Recado ruim da sala: " + e); end = "A ligação com a sala se perdeu."; }
        if (end == null && up.dead && up.inbox.IsEmpty) end = "A ligação com a sala caiu."; if (end != null) { Leave(end); return; }
        float now = Time.realtimeSinceStartup, dt = Time.deltaTime; if (now >= poseT) { poseT = now + .05f; var pt = player.transform; Ask('p', w => { W3(w, pt.position); w.Write(player.DrawYaw); w.Write(player.DrawPitch); w.Write((byte)(tool | Punch | Lume)); w.Write((byte)magnet); w.Write((byte)(player.ride ? (int)player.ride.kind : player.Carona > 0 ? player.Carona : 255)); w.Write(player.ride ? player.ride.height : 0); w.Write(player.jet.activeSelf); w.Write(player.EmoteRaw); if (!player.ride && player.modo == 3) { W3(w, dronePos); w.Write(droneYaw); } }); }
        if (scrub.Count > 0 && now >= scrubT) { scrubT = now + .1f; Ask('c', w => { int n = Mathf.Min(255, scrub.Count); w.Write((byte)n); foreach (var p in scrub) { if (n-- <= 0) break; w.Write((ushort)dust.IndexOf(p.Key)); w.Write(p.Value); } }); scrub.Clear(); }
        for (int i = 0; i < dust.Count; i++) { if (scrubAt.TryGetValue(dust[i], out float t)) { if (now - t < .9f) continue; scrubAt.Remove(dust[i]); } dust[i].amount = dirtNow[i]; }
        foreach (var p in hooks) { var h = p.Value; h.pos = Vector3.Lerp(h.pos, h.goal, 1 - Mathf.Exp(-dt * 14)); if (p.Key.riding) p.Key.cable.Pin(p.Key.end, h.pos); if (h.t) h.t.position = h.pos + Vector3.up * .12f; }
    }
    /// Um recado do dono da sala. Devolve o motivo quando a sala acabou.
    string FromHost(byte[] b) {
        using var r = new BinaryReader(new MemoryStream(b)); switch ((char)r.ReadByte()) {
            case 'X': { var s = Line(r); return s == "" ? "A sala fechou." : s; }
            case 'G': { int n = r.ReadUInt16(), was = OpenRooms(); bool deep = false; for (int i = 0; i < n; i++) { var q = r.ReadBytes(r.ReadInt32()); deep |= q[0] != 'D' && q[0] != 'W' && q[0] != 'R' && q[0] != 'N' && q[0] != 'Q' && q[0] != 'S' && q[0] != 'n'; State(q); } if (deep || !joined) { Settle(); Homes(); } Changed(false); int open = OpenRooms(); if (!joined) { joined = true; if (!test && Role == 0) PickRole(PlayerPrefs.GetInt("funcao", 0)); StartCoroutine(Reflect()); Say("Você está no galpão de " + HostNick + "."); } else if (open != was) for (int s = 0; s < World.Rooms; s++) if ((open & ~was & 1 << s) != 0) { ShowCard(s); StartCoroutine(Reflect(s)); } return null; }
            case 'P': FromPoses(r); return null; case 'T': Say(r.ReadString()); return null; case 'E': pop = r.ReadString(); popT = 2.4f; return null; case 'L': Note(r.ReadString()); return null;
            case 'S': { float hz = Mathf.Clamp(F1b(r), 20, 5000), len = Mathf.Clamp(F1b(r), .01f, 3), v = Mathf.Clamp01(F1b(r)); Sound(hz, len, v); return null; }
            case 'F': { int id = r.ReadUInt16(); var v = R3(r); if (id < cables.Count) cables[id].Fling(v); return null; }
            case 'O': if (player.ride) { player.Leave(); Buzz("Outra pessoa pegou primeiro."); } return null;
            case 'Y': { int c = r.ReadByte(), uid = r.ReadInt32(), tl = r.ReadByte(); carryLv = r.ReadByte(); if (carry != c) turn = 0; carry = c; moving = uid == 0 ? null : machines.Find(x => x.uid == uid); if (carry == 0) HideGhost(); if (tl < 7) tool = tl; return null; }
            case 'B': FromMostra(r); return null;
            case 'V': { var v = R3(r); string s = CleanName(r.ReadString()); Bumped(Vector3.ClampMagnitude(v, 2), s, r.ReadBoolean()); return null; }
            case 'A': { int id = r.ReadByte(); string s = CleanName(r.ReadString()); if (s != "") Called(id, s); return null; }
            case 'J': { int id = r.ReadByte(); Heard(id, CleanLine(r.ReadString())); return null; }
            case 'Z': hostDigest = r.ReadString(); hostShapes = r.ReadBytes(8 << 20); return null;
        }
        return null;
    }
    static float F1b(BinaryReader r) { float v = r.ReadSingle(); return float.IsNaN(v) ? 0 : v; }
    int OpenRooms() { int k = 0; foreach (var s in sectors) if (s.open) k |= 1 << s.index; return k; }
    void Homes() { int lit = World.Lit(Linked); while (litHouses < lit) LightHouse(litHouses++); while (litHouses > lit) DarkHouse(--litHouses); }
    void State(byte[] b) {
        using var r = new BinaryReader(new MemoryStream(b)); switch ((char)r.ReadByte()) {
            case 'I': { int n = r.ReadByte(); var ids = new HashSet<int>(); for (int i = 0; i < n; i++) { int id = r.ReadByte(); string s = CleanName(r.ReadString()); if (id == myId) given = s; if (id == myId || id < 1 || id > Most) continue; ids.Add(id); var m = mates.Find(x => x.id == id); if (m && m.nick != s) { mates.Remove(m); Destroy(m.gameObject); m = null; } if (!m) mates.Add(Mate.Make(id, s, Born(id))); } foreach (var m in mates.ToArray()) if (!ids.Contains(m.id)) { m.Mount(null); foreach (var p in m.held) p.held = false; mates.Remove(m); Destroy(m.gameObject); } break; }
            case 'U': for (int i = 0; i < Up.Most; i++) data.up[i] = r.ReadByte(); break;
            case 'K': {
                int n = r.ReadUInt16(), fall = 0; var l = new List<Parcel>(); for (int i = 0; i < n; i++) { int uid = r.ReadInt32(); var id = (U)r.ReadByte(); var at = R3(r); var p = boxes.Find(x => x.uid == uid); if (!p) { int s = 0; while (s < 200 && (World.ParcelAt(s) - at).sqrMagnitude > .01f) s++; p = World.MakeParcel(id, s); p.uid = uid; p.home = at; if (joined) p.wait = .15f + Mathf.Min(fall++, 6) * .25f; else p.Land(); } else if ((p.home - at).sqrMagnitude > .0001f) { p.home = at; p.Land(); } l.Add(p); }
                foreach (var p in boxes) if (!l.Contains(p)) { p.gameObject.SetActive(false); Destroy(p.gameObject); } boxes.Clear(); boxes.AddRange(l); data.parcels.Clear(); foreach (var p in boxes) data.parcels.Add((int)p.id); Pending(); break; }
            case 'M': FromMachines(r); break; case 'e': Elevador.alto = r.ReadBoolean(); break;
            case 'C': { int n = r.ReadUInt16(); for (int i = 0; i < n; i++) { int id = r.ReadUInt16(), k = r.ReadUInt16(); SetCable(cables[id], k, r); } break; }
            case 'H': { int id = r.ReadByte(), n = r.ReadByte(); var m = id == myId ? null : id >= 200 ? Carga(id) : mates.Find(x => x.id == id); var l = m ? m.held : held; bool mine = id == myId; if (!m && !mine) { for (int i = 0; i < n; i++) r.ReadUInt16(); break; } l.Clear(); for (int i = 0; i < n; i++) if (all[r.ReadUInt16()] is Plug p) { p.by = m; l.Add(p); } break; }
            case 'B': foreach (var v in cars) if (!r.ReadBoolean()) { var p = R3(r); float y = F1(r); if (player.ride != v && !Taken(v.kind)) { v.transform.SetPositionAndRotation(p, Quaternion.Euler(0, y, 0)); if (v.height != 0) { v.height = 0; if (v.lift) v.lift.localPosition = Vector3.zero; World.Scissor(v); } } } break;
            case 'Q': ReadTurno(r); break;
            case 'S': ReadTrick(r); break;
            case 'D': {
                bool won = data.won; double d0 = r.ReadDouble(); data.bytes = d0; data.total = r.ReadDouble(); data.time = r.ReadSingle(); data.goal = Mathf.Clamp(r.ReadInt32(), 0, Goals.Length); data.help = r.ReadInt32(); data.ties = r.ReadInt32(); data.sprays = r.ReadInt32(); data.sips = r.ReadInt32(); data.unitStock = r.ReadInt32(); data.acStock = r.ReadInt32(); data.bag.Clear(); for (int i = r.ReadByte(); i > 0; i--) data.bag.Add(r.ReadByte()); liftHot = r.ReadSingle(); data.scrap = r.ReadInt32(); data.peak = r.ReadInt32(); data.won = r.ReadBoolean(); data.orders = r.ReadInt32(); rate = r.ReadDouble(); flowT = r.ReadSingle(); flowS = r.ReadSingle(); prime = r.ReadSByte(); primeT = r.ReadSingle();
                data.order = r.ReadBoolean() ? new Order { kind = r.ReadByte(), room = r.ReadByte(), need = r.ReadUInt16(), got = r.ReadUInt16(), who = r.ReadByte(), rack = r.ReadInt16(), t = r.ReadSingle() } : null; dayT = r.ReadSingle(); float et = r.ReadSingle(); if (ev != null) ev.t = et; if (joined && data.won && !won) winSoon = true; break; }
            case 'R': foreach (var k in racks) { int f = r.ReadByte(); k.broken = (f & 1) != 0; k.off = (f & 2) != 0; rackFull[k.index] = (f & 4) != 0; k.damage = f >> 3; k.temp = r.ReadByte() / 3f; } foreach (var s in sectors) { int f = r.ReadByte(); s.tripped = (f & 1) != 0; s.lampFixed = (f & 2) != 0; s.over = r.ReadByte(); } break;
            case 'W': { int n = r.ReadUInt16(); for (int i = 0; i < n; i++) { int k = r.ReadUInt16(); dirtNow[k] = r.ReadByte() / 250f; } break; }
            case 'n': ReadNovos(r); break;
            case 'N': { int id = r.ReadUInt16(); cables[id].Rest(Nodes(r)); break; }
        }
    }
    void FromMachines(BinaryReader r) {
        int n = r.ReadUInt16(); var keep = new HashSet<int>(); bool diff = false; var born = new List<(Spot s, int lv, int uid, bool away)>(); for (int i = 0; i < n; i++) {
            int uid = r.ReadInt32(), kind = r.ReadByte(), lv = Mathf.Clamp(r.ReadByte(), 0, 3), room = r.ReadSByte(); bool away = r.ReadBoolean(), top = r.ReadBoolean(); float eff = F1(r); var at = R3(r); float yaw = F1(r); keep.Add(uid); var m = machines.Find(x => x.uid == uid);
            if (!m) { var s = new Spot { kind = kind, at = at, yaw = yaw, top = top, eff = eff, room = room }; if (kind == 2) { Reach(at, top); Blow(yaw, s.share); } else if (room >= 0) { s.dist = World.Walk(at, PanelAt(room)); s.way = World.Path(at, PanelAt(room)); } born.Add((s, lv, uid, away)); }
            else { if (m.lv != lv) { m.lv = lv; m.Show(); } if (m.away != away) { m.away = away; m.gameObject.SetActive(!away); if (m.wire) m.wire.SetActive(!away); Stir(m.transform.position); diff = true; } }
        }
        foreach (var m in machines.ToArray()) if (!keep.Contains(m.uid)) { machines.Remove(m); if (m.wire) Destroy(m.wire); m.gameObject.SetActive(false); Destroy(m.gameObject); if (moving == m) moving = null; diff = true; } if (diff) Physics.SyncTransforms();
        foreach (var (s, lv, uid, away) in born) { var m = Install(s, lv); m.uid = uid; if (away) { m.away = true; m.gameObject.SetActive(false); if (m.wire) m.wire.SetActive(false); diff = true; } } if (diff) { Physics.SyncTransforms(); Blowing(); }
    }
    /// Deixa o cabo como está no computador do dono da sala.
    void SetCable(Cable c, int k, BinaryReader r) {
        int knots = k >> 1 & 3; bool tied = (k & 32) != 0, done = (k & 64) != 0; var end = new[] { k >> 8 & 7, k >> 11 & 7 }; if (knots == 0) { if (c.knots > 0) c.Untangle(); } else c.knots = knots; c.cat = k >> 3 & 3; if ((k & 1) != 0) c.Release(); if (c.tied && !tied) c.Untie();
        foreach (var p in c.plugs) {
            int e = end[p.end]; if (e != 1 && p.port) { var o = p.port; c.done = false; o.plug = null; p.port = null; p.at = -99; c.Seat(p.end); o.Show(); if (p.Other.port) p.Other.port.Show(); }
            bool rode = p.riding; p.riding = e == 2; p.parked = e == 3; p.held = e == 4; if (e != 4) { held.Remove(p); foreach (var m in mates) m.held.Remove(p); foreach (var m in cargas.Values) if (m) m.held.Remove(p); } if (e == 2 || e == 3) { var at = R3(r); if (e == 3 || !rode) c.Pin(p.end, at); } if (e == 1 && !p.port) { Attach(p, p.target); if (joined) Spark(p.port); }
        }
        c.paid = (k & 128) != 0; if (done != c.done) { c.done = done; foreach (var p in c.plugs) if (p.port) p.port.Show(); if (done && joined) Pulse(c.plugs[0]); if (done && !tied && !joined) c.Stretch(); } if (tied && !c.tied) c.TieUp();
    }
    void FromPoses(BinaryReader r) {
        int n = r.ReadByte(); for (int i = 0; i < n; i++) { int id = r.ReadByte(); var p = R3(r); float y = F1(r), pt = F1(r); int tl = r.ReadByte(), cr = r.ReadByte(), k = r.ReadByte(); float h = F1(r); bool wet = r.ReadBoolean(); byte em = r.ReadByte(); var m = id == myId ? null : mates.Find(x => x.id == id); if (!m) continue; m.lume = (tl & 32) != 0; m.Strike((tl & 16) != 0); m.tool = Mathf.Min(6, tl & 15); m.carry = Mathf.Min(3, cr); m.height = h; m.wet = wet; m.Dance(em); m.modo = k >= 245 && k < 255 ? k : 0; if (k >= 245) m.Desce(); m.Pose(p, y, pt); m.Mount(k >= 245 ? null : cars.Find(x => (int)x.kind == k)); }
        armAt = R3(r); sweepAt = R3(r); sweepYaw = F1(r); foreach (var h in hooks.Values) h.seen = false; n = r.ReadByte(); for (int i = 0; i < n; i++) { var p = all[r.ReadUInt16()] as Plug; var at = R3(r); bool rail = r.ReadBoolean(); if (!p) continue; if (!hooks.TryGetValue(p, out var h)) hooks[p] = h = new Hook { pos = at }; h.goal = at; h.seen = true; if (rail && !h.t) h.t = MakeHook(p.target.rack); else if (!rail && h.t) { Destroy(h.t.gameObject); h.t = null; } }
        List<Plug> gone = null; foreach (var p in hooks) if (!p.Value.seen) (gone ??= new List<Plug>()).Add(p.Key); if (gone != null) foreach (var p in gone) { if (hooks[p].t) Destroy(hooks[p].t.gameObject); hooks.Remove(p); } ReadPosNovos(r);
    }
    static Transform MakeHook(Rack r) { var g = new GameObject("Gancho do teleférico").transform; g.SetParent(World.Root, false); World.Part(g, Geo.Box(new Vector3(.16f, .12f, .22f), .02f), Vector3.zero, World.Plain(new Color(.9f, .55f, .05f), .5f)); World.Part(g, Geo.Box(new Vector3(.05f, .03f, .02f), .006f), new Vector3(0, .02f, -.12f), World.Plain(Color.black, .5f, World.SecCol[r.sector] * 3)); return g; }
}
