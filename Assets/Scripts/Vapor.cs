using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Steamworks;
using UnityEngine;

/// Ligação que não usa tomada própria: corta cada recado em pedaços e entrega a quem leva (a Steam, ou um cano de mentira nos testes).
public class Cano : Link {
    public const int Piece = 60000; const int MostWaiting = 16 << 20; readonly Queue<byte[]> wait = new Queue<byte[]>(); readonly byte[] box = new byte[Piece + 1]; readonly MemoryStream part = new MemoryStream(); int at, load; bool ending; float endT; public ulong from; /* quem está do outro lado, na Steam */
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

/// Jogo pela internet com a Steam: a sala vira um lobby particular, onde só entra quem o dono convidou. Os recados passam pelos servidores dela, sem mexer no roteador.
/// Usa o AppID 480 (Spacewar), o número de teste da Valve. Liga na tela inicial, para os convites chegarem; sem Steam, o resto do jogo segue igual.
public static class Vapor {
    public const uint App = 480; const string Mark = "fiosolto"; const int NotAsked = 1001; const int Reliable = Constants.k_nSteamNetworkingSend_ReliableNoNagle;
    public static bool On { get; private set; } public static bool Missing { get; private set; } public static bool Ready => On && lobby != CSteamID.Nil; public static readonly Queue<Link> came = new Queue<Link>(); public static ulong wanted;
    static float tryT = -99, askT, bye; static string told; static bool hosting; static string[] card; static int turn; static CSteamID lobby; static HSteamListenSocket ear; static HSteamNetConnection calling; static Action<Link> got; static Action<string> bad;
    static readonly Dictionary<HSteamNetConnection, Cano> pipes = new Dictionary<HSteamNetConnection, Cano>(); static readonly List<(HSteamNetConnection c, CSteamID who, float t)> ring = new List<(HSteamNetConnection, CSteamID, float)>(); static readonly List<IDisposable> hooks = new List<IDisposable>(); static readonly IntPtr[] mail = new IntPtr[64];
    static CallResult<LobbyCreated_t> made; static CallResult<LobbyEnter_t> entered; 
    // ---------- convites e amigos ----------
    public class Convite { public ulong lobby, from; public string name; public float t; } public class Amigo { public ulong id; public string name, version; /* vazio: o Fio Solto não está aberto lá */ }
    /// Convites que recebi (o mais novo primeiro) e amigos que estão na Steam agora.
    public static readonly List<Convite> invites = new List<Convite>(); public static readonly List<Amigo> friends = new List<Amigo>(); public static Convite fresh; static float lookT;
    static readonly HashSet<ulong> asked = new HashSet<ulong>(), barred = new HashSet<ulong>(); static readonly Dictionary<ulong, float> askedAt = new Dictionary<ulong, float>();
    static string Name(CSteamID who) { var b = new StringBuilder(); foreach (char c in who.IsValid() ? SteamFriends.GetFriendPersonaName(who) ?? "" : "") if (!char.IsControl(c) && !char.IsSurrogate(c) && c != '<' && c != '>' && b.Length < 24) b.Append(c); var s = b.ToString().Trim(); return s == "" ? "Alguém" : s; }
    static void Got(ulong who, ulong room, bool ring) { if (room == 0) return; invites.RemoveAll(x => x.lobby == room || who != 0 && x.from == who); var c = new Convite { lobby = room, from = who, name = Name(new CSteamID(who)), t = Time.realtimeSinceStartup }; invites.Insert(0, c); if (invites.Count > 4) invites.RemoveAt(4); if (ring) fresh = c; }
    static bool IsFriend(CSteamID who) => SteamFriends.HasFriend(who, EFriendFlags.k_EFriendFlagImmediate);
    /// Convida um amigo para a minha sala. Quem foi tirado pode voltar se for convidado de novo.
    public static bool Invite(ulong id) { if (!On || !hosting || lobby == CSteamID.Nil) return false; barred.Remove(id); asked.Add(id); askedAt[id] = Time.realtimeSinceStartup; return SteamMatchmaking.InviteUserToLobby(lobby, new CSteamID(id)); }
    public static bool Waiting(ulong id) => askedAt.TryGetValue(id, out float t) && Time.realtimeSinceStartup - t < 20;
    /// Quem o dono tirou não volta sem convite novo.
    public static void Bar(Link l) { if (l is Cano c && c.from != 0) { asked.Remove(c.from); barred.Add(c.from); } }
    static bool Allowed(CSteamID who) => !barred.Contains(who.m_SteamID) && (asked.Contains(who.m_SteamID) || IsFriend(who)); // convite feito pela janela da própria Steam não avisa o jogo: por isso o amigo do dono passa
    /// Amigos que estão on-line, com os que têm o jogo aberto na frente. Barato para chamar sempre: olha a cada 2 segundos.
    public static void Friends() {
        if (!On || Time.realtimeSinceStartup < lookT) return; lookT = Time.realtimeSinceStartup + 2; friends.Clear(); int n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
        for (int i = 0; i < n; i++) { var f = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate); var st = SteamFriends.GetFriendPersonaState(f); if (st == EPersonaState.k_EPersonaStateOffline || st == EPersonaState.k_EPersonaStateInvisible) continue; string v = ""; if (SteamFriends.GetFriendGamePlayed(f, out var g) && g.m_gameID.AppID().m_AppId == App) { v = SteamFriends.GetFriendRichPresence(f, Mark) ?? ""; if (v.Length > 12) v = "?"; if (v == "") SteamFriends.RequestFriendRichPresence(f); } friends.Add(new Amigo { id = f.m_SteamID, name = Name(f), version = v }); }
        friends.Sort((a, b) => a.version == "" != (b.version == "") ? (a.version == "" ? 1 : -1) : string.Compare(a.name, b.name, StringComparison.CurrentCultureIgnoreCase));
    }

    // ---------- ligar e desligar ----------
    /// Tenta falar com o programa da Steam. Barato para chamar sempre: só tenta de tantos em tantos segundos.
    public static void Start(float every) {
        if (On || Missing || Time.realtimeSinceStartup < tryT + every) return; tryT = Time.realtimeSinceStartup;
        try {
            Environment.SetEnvironmentVariable("SteamAppId", App.ToString()); Environment.SetEnvironmentVariable("SteamGameId", App.ToString()); var r = SteamAPI.InitEx(out string why); if (r != ESteamAPIInitResult.k_ESteamAPIInitResult_OK) { if (told != why) Debug.Log("Steam: " + r + " " + (told = why)); return; } On = true; SteamNetworkingUtils.InitRelayNetworkAccess();
            made = CallResult<LobbyCreated_t>.Create(); entered = CallResult<LobbyEnter_t>.Create(); hooks.Add(Callback<SteamNetConnectionStatusChangedCallback_t>.Create(Changed)); hooks.Add(Callback<GameLobbyJoinRequested_t>.Create(q => { Got(q.m_steamIDFriend.m_SteamID, q.m_steamIDLobby.m_SteamID, false); wanted = q.m_steamIDLobby.m_SteamID; })); hooks.Add(Callback<LobbyInvite_t>.Create(q => { if (new CGameID(q.m_ulGameID).AppID().m_AppId == App) Got(q.m_ulSteamIDUser, q.m_ulSteamIDLobby, true); })); SteamFriends.SetRichPresence(Mark, Application.version); Debug.Log("Steam: ligada");
        } catch (Exception e) { Debug.LogWarning("Steam: " + e.Message); if (!On) Missing = true; }
    }
    public static void Stop() { if (!On) return; bool any = pipes.Count > 0 || bye > Time.realtimeSinceStartup; Unhost(); Abandon(); foreach (var c in new List<Cano>(pipes.Values)) c.Cut(); foreach (var h in hooks) h.Dispose(); hooks.Clear(); On = false; if (any) System.Threading.Thread.Sleep(200); ear = HSteamListenSocket.Invalid; try { SteamAPI.Shutdown(); } catch (Exception) { } }
    public static void Tick() {
        if (!On) return; SteamAPI.RunCallbacks(); float now = Time.realtimeSinceStartup;
        if (hosting && lobby == CSteamID.Nil && now > askT) { askT = now + 12; int mine = ++turn; made.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePrivate, Game.Most), (r, fail) => { if (fail || r.m_eResult != EResult.k_EResultOK) { Debug.LogWarning("Steam: sala " + r.m_eResult); return; } var l = new CSteamID(r.m_ulSteamIDLobby); if (!hosting || mine != turn) { SteamMatchmaking.LeaveLobby(l); return; } lobby = l; Write(); }); } invites.RemoveAll(x => now - x.t > 600);
        for (int i = ring.Count - 1; i >= 0; i--) { var (c, who, t) = ring[i]; if (Member(who)) { ring.RemoveAt(i); if (!Allowed(who)) { Debug.Log("Steam: chamada sem convite"); SteamNetworkingSockets.CloseConnection(c, NotAsked, null, false); } else if (SteamNetworkingSockets.AcceptConnection(c) != EResult.k_EResultOK) Hang(c); } else if (now - t > 8) { ring.RemoveAt(i); Hang(c); } }
        if (pipes.Count > 0) foreach (var p in new List<KeyValuePair<HSteamNetConnection, Cano>>(pipes)) { Drain(p.Key, p.Value); p.Value.Pump(); }
    }
    static void Hang(HSteamNetConnection c, bool linger = false) => SteamNetworkingSockets.CloseConnection(c, 0, null, linger);
    static bool Member(CSteamID who) { if (lobby == CSteamID.Nil) return false; int n = SteamMatchmaking.GetNumLobbyMembers(lobby); for (int i = 0; i < n; i++) if (SteamMatchmaking.GetLobbyMemberByIndex(lobby, i) == who) return true; return false; }

    // ---------- recados ----------
    static Cano Pipe(HSteamNetConnection c, ulong who = 0) {
        var p = new Cano { from = who }; p.push = (b, n) => { var h = GCHandle.Alloc(b, GCHandleType.Pinned); try { var r = SteamNetworkingSockets.SendMessageToConnection(c, h.AddrOfPinnedObject(), (uint)n, Reliable, out _); if (r == EResult.k_EResultOK) return true; if (r != EResult.k_EResultLimitExceeded) p.Cut(); return false; } finally { h.Free(); } };
        p.hang = () => { if (pipes.Remove(c) && On) { bye = Time.realtimeSinceStartup + 2; SteamNetworkingSockets.FlushMessagesOnConnection(c); Hang(c, true); } }; pipes[c] = p; return p;
    }
    static void Drain(HSteamNetConnection c, Cano p) {
        for (int round = 0; round < 16 && !p.dead; round++) { int n = SteamNetworkingSockets.ReceiveMessagesOnConnection(c, mail, mail.Length); if (n <= 0) return; for (int i = 0; i < n; i++) { try { var m = Marshal.PtrToStructure<SteamNetworkingMessage_t>(mail[i]); if (m.m_cbSize < 1 || m.m_cbSize > Cano.Piece + 1) p.Cut(); else if (!p.dead) { var b = new byte[m.m_cbSize]; Marshal.Copy(m.m_pData, b, 0, b.Length); p.Feed(b, b.Length); } } finally { SteamNetworkingMessage_t.Release(mail[i]); } } if (n < mail.Length) return; }
    }
    static void Changed(SteamNetConnectionStatusChangedCallback_t q) {
        var c = q.m_hConn; var s = q.m_info.m_eState; bool mine = c == calling && got != null;
        if (s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting && ear != HSteamListenSocket.Invalid && q.m_info.m_hListenSocket == ear) { if (!hosting || ring.Count >= 8) Hang(c); else ring.Add((c, q.m_info.m_identityRemote.GetSteamID(), Time.realtimeSinceStartup)); }
        else if (s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected) { if (pipes.ContainsKey(c)) return; if (mine) { var g = got; got = null; bad = null; g(Pipe(c)); } else if (hosting && q.m_info.m_hListenSocket == ear) came.Enqueue(Pipe(c, q.m_info.m_identityRemote.GetSteamID().m_SteamID)); else Hang(c); }
        else if (s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer || s == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally) { ring.RemoveAll(x => x.c == c); if (pipes.TryGetValue(c, out var p)) { Drain(c, p); p.Cut(); } else Hang(c); if (mine) Fail(q.m_info.m_eEndReason == NotAsked ? "Só entra quem o dono da sala convidou. Peça um convite a ele." : "A Steam não conseguiu ligar vocês dois. Tente de novo."); }
    }

    // ---------- dono da sala ----------
    /// Guarda o cartão da sala. O lobby nasce assim que a Steam estiver ligada.
    public static void Host(string version, string nick) { card = new[] { version, nick }; if (!hosting) { hosting = true; askT = 0; lobby = CSteamID.Nil; asked.Clear(); barred.Clear(); askedAt.Clear(); } if (On) { if (ear == HSteamListenSocket.Invalid) ear = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null); Write(); } }
    static void Write() { if (!On || !hosting || lobby == CSteamID.Nil) return; if (ear == HSteamListenSocket.Invalid) ear = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null); void D(string k, string v) => SteamMatchmaking.SetLobbyData(lobby, k, v); D(Mark, "1"); D("versao", card[0]); D("nome", card[1]); }
    public static void Unhost() { if (!hosting) return; hosting = false; turn++; if (!On) return; foreach (var (c, _, _) in ring) Hang(c); ring.Clear(); while (came.Count > 0) came.Dequeue().Cut(); /* o ouvido fica aberto até o fim: fechar agora cortaria a despedida de quem está saindo */ if (lobby != CSteamID.Nil) SteamMatchmaking.LeaveLobby(lobby); lobby = CSteamID.Nil; }

    // ---------- quem entra ----------
    static void Fail(string s) { var b = bad; got = null; bad = null; Abandon(); b?.Invoke(s); }
    /// Sai do lobby em que entrei como visita e desiste de uma chamada pela metade.
    public static void Abandon() { if (hosting) return; turn++; got = null; bad = null; if (!On) return; if (calling != HSteamNetConnection.Invalid && !pipes.ContainsKey(calling)) Hang(calling); calling = HSteamNetConnection.Invalid; if (lobby != CSteamID.Nil) SteamMatchmaking.LeaveLobby(lobby); lobby = CSteamID.Nil; }
    public static void Join(ulong id, Action<Link> ok, Action<string> no) { if (!On) { no("Abra o Steam neste computador, entre na sua conta e tente de novo."); return; } Abandon(); got = ok; bad = no; Enter(new CSteamID(id)); }
    static void Enter(CSteamID l) {
        int mine = turn; entered.Set(SteamMatchmaking.JoinLobby(l), (r, fail) => {
            bool inside = !fail && r.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess; if (mine != turn) { if (inside && l != lobby) SteamMatchmaking.LeaveLobby(l); return; } if (!inside) { Fail(r.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseFull ? "A sala está cheia." : "Essa sala não está mais aberta."); invites.RemoveAll(x => x.lobby == l.m_SteamID && r.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseFull); return; }
            lobby = l; if (SteamMatchmaking.GetLobbyData(l, Mark) != "1") { Fail("Essa sala é de outro jogo."); return; } var who = new SteamNetworkingIdentity(); who.SetSteamID(SteamMatchmaking.GetLobbyOwner(l)); calling = SteamNetworkingSockets.ConnectP2P(ref who, 0, 0, null); if (calling == HSteamNetConnection.Invalid) Fail("A Steam não conseguiu chamar o dono da sala.");
        });
    }
}
