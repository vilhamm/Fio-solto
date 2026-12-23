using System;
using Sock = System.Net.Sockets.Socket;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

/// Uma ligação entre dois computadores. Cada recado tem o tamanho na frente; tudo roda fora do desenho do jogo.
public class Link {
    const int Quiet = 12000, MostWaiting = 16 << 20; static readonly byte[] Beat = new byte[0];
    protected Link() { }
    readonly Sock s; readonly BlockingCollection<byte[]> outbox = new BlockingCollection<byte[]>(); public readonly ConcurrentQueue<byte[]> inbox = new ConcurrentQueue<byte[]>(); readonly Thread writer; int waiting;
    /// Antes da apresentação só cabe recado pequeno.
    public volatile int limit = 1024; public volatile bool dead;
    public Link(Sock s) {
        this.s = s; s.Blocking = true; s.NoDelay = true; s.ReceiveTimeout = Quiet; s.SendTimeout = Quiet; writer = new Thread(Write) { IsBackground = true, Name = "rede sai" }; writer.Start(); new Thread(Read) { IsBackground = true, Name = "rede entra" }.Start();
    }
    public virtual void Send(byte[] b) { if (dead || outbox.IsAddingCompleted) return; if (Interlocked.Add(ref waiting, b.Length) > MostWaiting) { Cut(); return; } try { outbox.Add(b); } catch (InvalidOperationException) { } }
    void Fill(byte[] b, int n) { int at = 0; while (at < n) { int k = s.Receive(b, at, n - at, SocketFlags.None); if (k <= 0) throw new SocketException(); at += k; } }
    void Read() {
        var head = new byte[4]; try { while (!dead) { Fill(head, 4); int n = BitConverter.ToInt32(head, 0); if (n == 0) continue; if (n < 0 || n > limit || inbox.Count > 30000) break; var b = new byte[n]; Fill(b, n); inbox.Enqueue(b); } } catch (Exception) { } Cut();
    }
    void Write() {
        try {
            while (!dead) { if (!outbox.TryTake(out var b, 1000)) { if (outbox.IsCompleted) break; b = Beat; } Interlocked.Add(ref waiting, -b.Length); var all = new byte[b.Length + 4]; BitConverter.GetBytes(b.Length).CopyTo(all, 0); b.CopyTo(all, 4); int at = 0; while (at < all.Length) at += s.Send(all, at, all.Length - at, SocketFlags.None); }
            if (!dead) { s.Shutdown(SocketShutdown.Send); Thread.Sleep(200); }
        } catch (Exception) { } Cut();
    }
    public virtual void Cut() { dead = true; try { s.Close(); } catch (Exception) { } }
    /// Termina de mandar o que falta e desliga.
    public virtual void Close(bool wait = false) { try { outbox.CompleteAdding(); } catch (Exception) { } if (wait) writer.Join(500); }
}

/// A porta da sala: espera quem chega e responde a quem procura salas na rede da casa.
public class Door {
    public const int First = 47800, Tries = 5; const string Ask = "FIOSOLTO?1", Reply = "FIOSOLTO!1|";
    readonly Sock s; readonly Sock u; volatile bool shut; public readonly ConcurrentQueue<Sock> came = new ConcurrentQueue<Sock>(); public readonly int port; public volatile string card = "";
    public Door(int first) {
        for (int i = 0; ; i++) { try { s = Listen(first + i); port = first + i; break; } catch (SocketException) { if (i == Tries - 1) throw; } }
        new Thread(() => { while (!shut) try { var c = s.Accept(); if (came.Count > 8) c.Close(); else came.Enqueue(c); } catch (Exception) { if (!shut) Thread.Sleep(100); } }) { IsBackground = true, Name = "porta" }.Start();
        try { u = new Sock(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ReceiveTimeout = 1000 }; u.Bind(new IPEndPoint(IPAddress.Any, port)); new Thread(Answer) { IsBackground = true, Name = "campainha" }.Start(); } catch (Exception) { try { u?.Close(); } catch (Exception) { } }
    }
    static Sock Listen(int port) {
        Sock a = null; try { a = new Sock(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp) { DualMode = true }; a.Bind(new IPEndPoint(IPAddress.IPv6Any, port)); a.Listen(8); return a; }
        catch (Exception e) { a?.Close(); if (e is SocketException x && x.SocketErrorCode == SocketError.AddressAlreadyInUse) throw; }
        var b = new Sock(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp); try { b.Bind(new IPEndPoint(IPAddress.Any, port)); b.Listen(8); return b; } catch (Exception) { b.Close(); throw; }
    }
    void Answer() { var b = new byte[256]; while (!shut) try { EndPoint from = new IPEndPoint(IPAddress.Any, 0); int n = u.ReceiveFrom(b, ref from); if (n == Ask.Length && Encoding.ASCII.GetString(b, 0, n) == Ask) u.SendTo(Encoding.UTF8.GetBytes(Reply + card), from); } catch (SocketException) { if (!shut) Thread.Sleep(20); } catch (Exception) { return; } }
    public void Shut() { shut = true; try { s.Close(); } catch (Exception) { } try { u?.Close(); } catch (Exception) { } while (came.TryDequeue(out var c)) c.Close(); }

    // ---------- quem procura ----------
    public class Found { public string nick, version, id; public int count, port; public ulong lobby; public IPAddress at; public DateTime seen; }
    public static List<IPAddress> Mine() {
        var l = new List<IPAddress>(); try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.OperationalStatus == OperationalStatus.Down || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue; foreach (var a in n.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address)) { var q = a.Address.GetAddressBytes(); if (q[0] != 169 && !l.Contains(a.Address)) l.Add(a.Address); } } } catch (Exception) { }
        if (l.Count == 0) try { foreach (var a in Dns.GetHostAddresses(Dns.GetHostName())) if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) l.Add(a); } catch (Exception) { } return l;
    }
    /// Pergunta uma vez em cada rede deste computador e junta as respostas por pouco mais de um segundo.
    public static void Search(int first, Action<Found> got) {
        var ask = Encoding.ASCII.GetBytes(Ask); var l = new List<Sock>(); void Try(IPAddress from, IPAddress to) { Sock q = null; try { q = new Sock(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { EnableBroadcast = true }; q.Bind(new IPEndPoint(from, 0)); for (int i = 0; i < Tries; i++) q.SendTo(ask, new IPEndPoint(to, first + i)); l.Add(q); } catch (Exception) { q?.Close(); } }
        Try(IPAddress.Loopback, IPAddress.Loopback); foreach (var a in Mine()) Try(a, IPAddress.Broadcast); var b = new byte[512];
        for (int t = 0; t < 14; t++) { Thread.Sleep(90); foreach (var q in l) try { while (q.Available > 0) { EndPoint from = new IPEndPoint(IPAddress.Any, 0); int n = q.ReceiveFrom(b, ref from); var s = Encoding.UTF8.GetString(b, 0, n); if (!s.StartsWith(Reply, StringComparison.Ordinal)) continue; var f = s.Split('|'); if (f.Length != 6 || !int.TryParse(f[3], out int count) || !int.TryParse(f[4], out int port) || port < 1 || port > 65535 || f[5].Length > 40) continue; got(new Found { version = f[1], nick = f[2], count = count, port = port, id = f[5], at = ((IPEndPoint)from).Address, seen = DateTime.UtcNow }); } } catch (Exception) { } }
        foreach (var q in l) q.Close();
    }
    /// Endereço escrito à mão: número, nome, com ou sem porta.
    public static bool Split(string s, out string host, out int port) {
        host = s = s.Trim(); port = First; if (s == "") return false; int k = s.LastIndexOf(':'); if (s[0] == '[') { int e = s.IndexOf(']'); if (e < 2) return false; host = s.Substring(1, e - 1); if (e + 1 < s.Length) return s[e + 1] == ':' && int.TryParse(s.Substring(e + 2), out port) && port > 0 && port < 65536; return true; }
        if (k > 0 && s.IndexOf(':') == k) { host = s.Substring(0, k).Trim(); return int.TryParse(s.Substring(k + 1), out port) && port > 0 && port < 65536; } return s.IndexOf(' ') < 0;
    }
    public static Sock Call(string host, int port) {
        var l = IPAddress.TryParse(host, out var ip) ? new[] { ip } : Dns.GetHostAddresses(host); Exception last = null;
        foreach (var a in l) { if (a.AddressFamily != AddressFamily.InterNetwork && a.AddressFamily != AddressFamily.InterNetworkV6) continue; var s = new Sock(a.AddressFamily, SocketType.Stream, ProtocolType.Tcp); try { var r = s.BeginConnect(a, port, null, null); if (!r.AsyncWaitHandle.WaitOne(7000)) throw new TimeoutException(); s.EndConnect(r); return s; } catch (Exception e) { last = e; s.Close(); } }
        throw last ?? new SocketException((int)SocketError.HostNotFound);
    }
}
