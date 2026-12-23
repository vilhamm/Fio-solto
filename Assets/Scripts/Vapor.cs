using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Steamworks;
using UnityEngine;

/// Ligação que não usa tomada própria: corta cada recado em pedaços e entrega a quem leva (a Steam, ou um cano de mentira nos testes).
public class Cano : Link {
    public const int Piece = 60000; const int MostWaiting = 16 << 20; readonly Queue<byte[]> wait = new Queue<byte[]>(); readonly byte[] box = new byte[Piece + 1]; readonly MemoryStream part = new MemoryStream(); int at, load; bool ending; float endT;
    /// Leva um pedaço; devolve falso se a fila de quem leva está cheia.
    public Func<byte[], int, bool> push; public Action hang; public bool Ending => ending;
    public override void Send(byte[] b) { if (dead || ending || b.Length == 0) return; if ((load += b.Length) > MostWaiting) { Cut(); return; } wait.Enqueue(b); Pump(); }
    public void Pump() {
        while (!dead && wait.Count > 0) { var b = wait.Peek(); int n = Math.Min(Piece, b.Length - at); box[0] = (byte)(at + n == b.Length ? 1 : 0); Buffer.BlockCopy(b, at, box, 1, n); if (!push(box, n + 1)) break; at += n; if (at == b.Length) { wait.Dequeue(); load -= b.Length; at = 0; } }
        if (ending && !dead && (wait.Count == 0 || Time.realtimeSinceStartup > endT)) Cut();
    }
    public void Feed(byte[] p, int n) { if (dead) return; if (n < 2 || p[0] > 1 || part.Length + n - 1 > limit || inbox.Count > 30000) { Cut(); return; } part.Write(p, 1, n - 1); if (p[0] == 1) { inbox.Enqueue(part.ToArray()); part.SetLength(0); } }
    public override void Cut() { if (dead) return; dead = true; wait.Clear(); hang?.Invoke(); }
    public override void Close(bool now = false) { if (dead || ending) return; ending = true; endT = Time.realtimeSinceStartup + 3; Pump(); if (now) Cut(); }
}

/// Jogo pela internet com a Steam: a sala vira um lobby com código, e os recados passam pelos servidores dela, sem mexer no roteador.
/// Usa o AppID 480 (Spacewar), o número de teste da Valve. Só liga quando a tela de amigos abre; sem Steam, o resto do jogo segue igual.
public static class Vapor {
    public const uint App = 480; const string Mark = "fiosolto", Abc = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; const int Reliable = Constants.k_nSteamNetworkingSend_ReliableNoNagle;
    public static bool On { get; private set; } public static bool Missing { get; private set; } public static string Code { get; private set; } = ""; public static readonly Queue<Link> came = new Queue<Link>(); public static ulong wanted;
    static float tryT, askT, bye; static string told; static bool hosting; static string[] card; static int turn; static CSteamID lobby; static HSteamListenSocket ear; static HSteamNetConnection calling; static Action<Link> got; static Action<string> bad;
    static readonly Dictionary<HSteamNetConnection, Cano> pipes = new Dictionary<HSteamNetConnection, Cano>(); static readonly List<(HSteamNetConnection c, CSteamID who, float t)> ring = new List<(HSteamNetConnection, CSteamID, float)>(); static readonly List<IDisposable> hooks = new List<IDisposable>(); static readonly IntPtr[] mail = new IntPtr[64];
    static CallResult<LobbyCreated_t> made; static CallResult<LobbyEnter_t> entered; static CallResult<LobbyMatchList_t> listed;

    // ---------- ligar e desligar ----------
    /// Tenta falar com o programa da Steam. Barato para chamar sempre: só tenta a cada 5 segundos.
    public static void Start() {
        if (On || Missing || Time.realtimeSinceStartup < tryT) return; tryT = Time.realtimeSinceStartup + 5;
        try {
            Environment.SetEnvironmentVariable("SteamAppId", App.ToString()); Environment.SetEnvironmentVariable("SteamGameId", App.ToString()); var r = SteamAPI.InitEx(out string why); if (r != ESteamAPIInitResult.k_ESteamAPIInitResult_OK) { if (told != why) Debug.Log("Steam: " + r + " " + (told = why)); return; } On = true; SteamNetworkingUtils.InitRelayNetworkAccess();
            made = CallResult<LobbyCreated_t>.Create(); entered = CallResult<LobbyEnter_t>.Create(); listed = CallResult<LobbyMatchList_t>.Create(); hooks.Add(Callback<SteamNetConnectionStatusChangedCallback_t>.Create(Changed)); hooks.Add(Callback<GameLobbyJoinRequested_t>.Create(q => wanted = q.m_steamIDLobby.m_SteamID)); Debug.Log("Steam: ligada");
        } catch (Exception e) { Debug.LogWarning("Steam: " + e.Message); if (!On) Missing = true; }
    }
    public static void Stop() { if (!On) return; bool any = pipes.Count > 0 || bye > Time.realtimeSinceStartup; Unhost(); Abandon(); foreach (var c in new List<Cano>(pipes.Values)) c.Cut(); foreach (var h in hooks) h.Dispose(); hooks.Clear(); On = false; if (any) System.Threading.Thread.Sleep(200); ear = HSteamListenSocket.Invalid; try { SteamAPI.Shutdown(); } catch (Exception) { } }
    public static void Tick() {
        if (!On) return; SteamAPI.RunCallbacks(); float now = Time.realtimeSinceStartup;
        if (hosting && lobby == CSteamID.Nil && now > askT) { askT = now + 12; int mine = ++turn; made.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, Game.Most), (r, fail) => { if (fail || r.m_eResult != EResult.k_EResultOK) { Debug.LogWarning("Steam: sala " + r.m_eResult); return; } var l = new CSteamID(r.m_ulSteamIDLobby); if (!hosting || mine != turn) { SteamMatchmaking.LeaveLobby(l); return; } lobby = l; Code = NewCode(); Write(); }); }
        for (int i = ring.Count - 1; i >= 0; i--) { var (c, who, t) = ring[i]; if (Member(who)) { ring.RemoveAt(i); if (SteamNetworkingSockets.AcceptConnection(c) != EResult.k_EResultOK) Hang(c); } else if (now - t > 8) { ring.RemoveAt(i); Hang(c); } }
        if (pipes.Count > 0) foreach (var p in new List<KeyValuePair<HSteamNetConnection, Cano>>(pipes)) { Drain(p.Key, p.Value); p.Value.Pump(); }
    }
    static void Hang(HSteamNetConnection c, bool linger = false) => SteamNetworkingSockets.CloseConnection(c, 0, null, linger);
    static bool Member(CSteamID who) { if (lobby == CSteamID.Nil) return false; int n = SteamMatchmaking.GetNumLobbyMembers(lobby); for (int i = 0; i < n; i++) if (SteamMatchmaking.GetLobbyMemberByIndex(lobby, i) == who) return true; return false; }

    // ---------- recados ----------
    static Cano Pipe(HSteamNetConnection c) {
        var p = new Cano(); p.push = (b, n) => { var h = GCHandle.Alloc(b, GCHandleType.Pinned); try { var r = SteamNetworkingSockets.SendMessageToConnection(c, h.AddrOfPinnedObject(), (uint)n, Reliable, out _); if (r == EResult.k_EResultOK) return true; if (r != EResult.k_EResultLimitExceeded) p.Cut(); return false; } finally { h.Free(); } };
        p.hang = () => { if (pipes.Remove(c) && On) { bye = Time.realtimeSinceStartup + 2; SteamNetworkingSockets.FlushMessagesOnConnection(c); Hang(c, true); } }; pipes[c] = p; return p;
    }
    static void Drain(HSteamNetConnection c, Cano p) {
        for (int round = 0; round < 16 && !p.dead; round++) { int n = SteamNetworkingSockets.ReceiveMessagesOnConnection(c, mail, mail.Length); if (n <= 0) return; for (int i = 0; i < n; i++) { try { var m = Marshal.PtrToStructure<SteamNetworkingMessage_t>(mail[i]); if (m.m_cbSize < 1 || m.m_cbSize > Cano.Piece + 1) p.Cut(); else if (!p.dead) { var b = new byte[m.m_cbSize]; Marshal.Copy(m.m_pData, b, 0, b.Length); p.Feed(b, b.Length); } } finally { SteamNetworkingMessage_t.Release(mail[i]); } } if (n < mail.Length) return; }
    }
    static void Changed(SteamNetConnectionStatusChangedCallback_t q) {
        var c = q.m_hConn; var s = q.m_info.m_eState; bool mine = c == calling && got != null;
        if (s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting && ear != HSteamListenSocket.Invalid && q.m_info.m_hListenSocket == ear) { if (!hosting || ring.Count >= 8) Hang(c); else ring.Add((c, q.m_info.m_identityRemote.GetSteamID(), Time.realtimeSinceStartup)); }
        else if (s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected) { if (pipes.ContainsKey(c)) return; if (mine) { var g = got; got = null; bad = null; g(Pipe(c)); } else if (hosting && q.m_info.m_hListenSocket == ear) came.Enqueue(Pipe(c)); else Hang(c); }
        else if (s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer || s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally) { ring.RemoveAll(x => x.c == c); if (pipes.TryGetValue(c, out var p)) { Drain(c, p); p.Cut(); } else Hang(c); if (mine) Fail("A Steam não conseguiu ligar vocês dois. Tente de novo."); }
    }

    // ---------- dono da sala ----------
    static string NewCode() { var g = Guid.NewGuid().ToByteArray(); var b = new StringBuilder("FIO-"); for (int i = 0; i < 5; i++) b.Append(Abc[(g[i * 2] | g[i * 2 + 1] << 8) % Abc.Length]); return b.ToString(); }
    public static bool IsCode(string s, out string code) { code = (s ?? "").Trim().ToUpperInvariant().Replace(" ", ""); if (code.Length != 9 || !code.StartsWith("FIO-", StringComparison.Ordinal)) return false; for (int i = 4; i < 9; i++) if (Abc.IndexOf(code[i]) < 0) return false; return true; }
    /// Guarda o cartão da sala. O lobby nasce assim que a Steam estiver ligada.
    public static void Host(string version, string nick, int count, string id) { card = new[] { version, nick, count.ToString(), id }; if (!hosting) { hosting = true; askT = 0; lobby = CSteamID.Nil; Code = ""; } if (On) { if (ear == HSteamListenSocket.Invalid) ear = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null); Write(); } }
    static void Write() { if (!On || !hosting || lobby == CSteamID.Nil) return; if (ear == HSteamListenSocket.Invalid) ear = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null); void D(string k, string v) => SteamMatchmaking.SetLobbyData(lobby, k, v); D(Mark, "1"); D("codigo", Code); D("versao", card[0]); D("nome", card[1]); D("quantos", card[2]); D("sala", card[3]); }
    public static void Unhost() { if (!hosting) return; hosting = false; turn++; Code = ""; if (!On) return; foreach (var (c, _, _) in ring) Hang(c); ring.Clear(); while (came.Count > 0) came.Dequeue().Cut(); /* o ouvido fica aberto até o fim: fechar agora cortaria a despedida de quem está saindo */ if (lobby != CSteamID.Nil) SteamMatchmaking.LeaveLobby(lobby); lobby = CSteamID.Nil; }

    // ---------- quem entra ----------
    static void Fail(string s) { var b = bad; got = null; bad = null; Abandon(); b?.Invoke(s); }
    /// Sai do lobby em que entrei como visita e desiste de uma chamada pela metade.
    public static void Abandon() { if (hosting) return; turn++; got = null; bad = null; if (!On) return; if (calling != HSteamNetConnection.Invalid && !pipes.ContainsKey(calling)) Hang(calling); calling = HSteamNetConnection.Invalid; if (lobby != CSteamID.Nil) SteamMatchmaking.LeaveLobby(lobby); lobby = CSteamID.Nil; }
    public static void JoinCode(string code, Action<Link> ok, Action<string> no) {
        if (!On) { no("Abra o Steam neste computador, entre na sua conta e tente de novo."); return; } Abandon(); got = ok; bad = no; int mine = turn; SteamMatchmaking.AddRequestLobbyListStringFilter(Mark, "1", ELobbyComparison.k_ELobbyComparisonEqual); SteamMatchmaking.AddRequestLobbyListStringFilter("codigo", code, ELobbyComparison.k_ELobbyComparisonEqual); SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide); SteamMatchmaking.AddRequestLobbyListResultCountFilter(1);
        listed.Set(SteamMatchmaking.RequestLobbyList(), (r, fail) => { if (mine != turn) return; if (fail) Fail("A Steam não respondeu. Tente de novo."); else if (r.m_nLobbiesMatching < 1) Fail("Não achei sala aberta com esse código. Confira as letras e se a sala não está cheia."); else Enter(SteamMatchmaking.GetLobbyByIndex(0)); });
    }
    public static void Join(ulong id, Action<Link> ok, Action<string> no) { if (!On) { no("O Steam foi fechado."); return; } Abandon(); got = ok; bad = no; Enter(new CSteamID(id)); }
    static void Enter(CSteamID l) {
        int mine = turn; entered.Set(SteamMatchmaking.JoinLobby(l), (r, fail) => {
            bool inside = !fail && r.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess; if (mine != turn) { if (inside && l != lobby) SteamMatchmaking.LeaveLobby(l); return; } if (!inside) { Fail(r.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseFull ? "A sala está cheia." : "Essa sala não está mais aberta."); return; }
            lobby = l; if (SteamMatchmaking.GetLobbyData(l, Mark) != "1") { Fail("Essa sala é de outro jogo."); return; } var who = new SteamNetworkingIdentity(); who.SetSteamID(SteamMatchmaking.GetLobbyOwner(l)); calling = SteamNetworkingSockets.ConnectP2P(ref who, 0, 0, null); if (calling == HSteamNetConnection.Invalid) Fail("A Steam não conseguiu chamar o dono da sala.");
        });
    }
    /// Salas de amigos da Steam que estão com o jogo aberto.
    public static void Friends(Action<Door.Found> say) {
        if (!On) return; int n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate); for (int i = 0; i < n; i++) { var f = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate); if (!SteamFriends.GetFriendGamePlayed(f, out var g) || g.m_gameID.AppID().m_AppId != App || !g.m_steamIDLobby.IsValid()) continue; var l = g.m_steamIDLobby; SteamMatchmaking.RequestLobbyData(l); if (SteamMatchmaking.GetLobbyData(l, Mark) != "1" || !int.TryParse(SteamMatchmaking.GetLobbyData(l, "quantos"), out int count)) continue; string id = SteamMatchmaking.GetLobbyData(l, "sala"); if (id == "" || id.Length > 40) continue; say(new Door.Found { version = SteamMatchmaking.GetLobbyData(l, "versao"), nick = SteamMatchmaking.GetLobbyData(l, "nome"), count = count, id = id, lobby = l.m_SteamID, seen = DateTime.UtcNow }); }
    }
}
