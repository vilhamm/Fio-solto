using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// Testes da ligação em pedaços (a mesma que a Steam usa) e da troca de arquivos da atualização.
public partial class Game {
    void PipeTest() {
        var a = new Cano(); var b = new Cano { limit = 4 << 20 }; var road = new Queue<byte[]>(); int room = 3, cut = 0; a.push = (p, n) => { if (road.Count >= room) return false; var c = new byte[n]; Buffer.BlockCopy(p, 0, c, 0, n); road.Enqueue(c); return true; }; b.push = (p, n) => true; a.hang = () => cut++; void Flow() { a.Pump(); while (road.Count > 0) { var c = road.Dequeue(); b.Feed(c, c.Length); } }
        var r = new System.Random(4); var sent = new List<byte[]>(); foreach (int n in new[] { 1, 5, Cano.Piece - 1, Cano.Piece, Cano.Piece + 1, Cano.Piece * 2, 700000, 3 }) { var m = new byte[n]; r.NextBytes(m); sent.Add(m); a.Send(m); } int turns = 0; while (b.inbox.Count < sent.Count && turns++ < 200) Flow(); bool same = b.inbox.Count == sent.Count; foreach (var m in sent) same &= b.inbox.TryDequeue(out var g) && g.AsSpan().SequenceEqual(m); Check(same && turns > 3, "recados grandes chegam inteiros e em ordem, mesmo com a fila cheia: " + turns + " voltas");
        a.Send(new byte[Cano.Piece * 5]); a.Close(); Check(!a.dead && cut == 0, "fechar espera a fila sair"); a.Send(new byte[9]); for (int i = 0; i < 9; i++) Flow(); Check(a.dead && cut == 1 && b.inbox.Count == 1, "fecha uma vez só, com tudo entregue"); a.Cut(); a.Close(); Check(cut == 1, "fechar de novo não repete");
        var s = new Cano { limit = 1024 }; s.Feed(new byte[1200], 1200); Check(s.dead, "recado acima do limite derruba a ligação"); s = new Cano(); s.Feed(new byte[] { 7, 1 }, 2); Check(s.dead, "pedaço estranho derruba a ligação"); s = new Cano { limit = 1024 }; for (int i = 0; i < 3; i++) s.Feed(new byte[600], 600); Check(s.dead && s.inbox.IsEmpty, "pedaços somados também respeitam o limite");
        bool code = Vapor.IsCode(" fio-7k3qx ", out string k) && k == "FIO-7K3QX"; foreach (var x in new[] { "", null, "192.168.0.10", "meupc", "FIO-7K3Q", "FIO-7K3Q1", "FIO7K3QXAB" }) code &= !Vapor.IsCode(x, out _); Check(code, "código da sala é reconhecido, endereço não"); Check(!Vapor.On && Vapor.Code == "", "Steam desligada nos testes");
    }
    void SwapTest() {
        string d = Path.Combine(Path.GetTempPath(), "fiosolto-troca-" + Guid.NewGuid().ToString("N")), de = d + "/novo", para = d + "/jogo"; void W(string f, string s) { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, s); } string R(string f) => File.Exists(f) ? File.ReadAllText(f) : null;
        try {
            W(de + "/a.txt", "a2"); W(de + "/x/b.txt", "b2"); W(de + "/x/c.txt", "c2"); W(de + "/instalar.log", "log"); W(para + "/a.txt", "a1"); W(para + "/x/b.txt", "b1"); W(para + "/meu.txt", "meu"); Check(Novidade.Copiar(de, para) && R(para + "/a.txt") == "a2" && R(para + "/x/b.txt") == "b2" && R(para + "/x/c.txt") == "c2" && R(para + "/meu.txt") == "meu" && Directory.GetFiles(para, "*", SearchOption.AllDirectories).Length == 4, "atualização troca os arquivos e não mexe no resto");
            Directory.Delete(d, true); W(de + "/a.txt", "a2"); W(de + "/b.txt", "b2"); W(de + "/c.txt", "c2"); W(para + "/a.txt", "a1"); W(para + "/c.txt", "c1"); Directory.CreateDirectory(para + "/b.txt"); File.WriteAllText(para + "/b.txt/dentro", "x"); bool ok = Novidade.Copiar(de, para); Check(!ok && R(para + "/a.txt") == "a1" && R(para + "/c.txt") == "c1" && Directory.GetFiles(para, "*", SearchOption.AllDirectories).Length == 3, "se um arquivo não deixa, a atualização volta tudo como era");
        } finally { try { Directory.Delete(d, true); } catch (Exception) { } }
    }
}
