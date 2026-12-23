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
        Check(!Vapor.On && !Vapor.Ready && Vapor.invites.Count == 0, "Steam desligada nos testes");
    }
    /// Conversa sem rede: texto limpo, freio de falas e leitura em voz alta.
    void ChatTest() {
        Check(CleanLine("  oi \n\t gente  ") == "oi gente" && CleanLine("<b>oi</b>") == "boi/b" && CleanLine(null) == "" && CleanLine("\u200d \ud83d\ude00 ") == "" && CleanLine(new string('a', 999)).Length == MostText, "a fala chega em uma linha, sem marca escondida e no tamanho certo"); var f = new Freio(); int n = 0; for (int i = 0; i < 9; i++) if (f.Ok(60)) n++; Check(n == 5, "cinco falas seguidas e depois espera");
        bool Is(string t, string want) { var b = new System.Text.StringBuilder(); foreach (var q in Voz.Ler(t)) b.Append(q.p == '_' ? '.' : q.p); bool ok = b.ToString() == want; if (!ok) Debug.Log("LEITURA " + t + " -> " + b); return ok; } Check(Is("hoje", "oZI.") && Is("vc", "vose.") && Is("os amigos", "UzamigUs.") && Is("kkk", "kwakwakwa."), "lê palavra, abreviação, encontro de palavras e risada");
        bool fine = true; float slow = 0; var r = new System.Random(3); var t0 = Voz.TomDe("Ana"); foreach (var s in new[] { "", " ", "?!?!", "xyz qwrt", "123456789012345678", "ŷ日本", "aaaaaaaaaaaaaaaaaaaaaaaa", "R$ 1.250,50 às 12:30, 45% a 30°!", CleanLine(new string('m', 200)), CleanLine(string.Concat(System.Linq.Enumerable.Repeat("não vai dar ", 20))) }) { var w = System.Diagnostics.Stopwatch.StartNew(); var d = Voz.Falar(s, t0); slow = Mathf.Max(slow, w.ElapsedMilliseconds); foreach (float x in d) fine &= x >= -1 && x <= 1; fine &= d.Length < Voz.Rate * 60; }
        for (int i = 0; i < 60; i++) { var b = new char[r.Next(1, 40)]; for (int k = 0; k < b.Length; k++) b[k] = (char)r.Next(32, i % 2 == 0 ? 127 : 600); foreach (float x in Voz.Falar(new string(b), t0)) fine &= x >= -1 && x <= 1; } Check(fine, "qualquer coisa escrita vira som sem estourar (a mais demorada: " + slow + " ms, fora do quadro)");
    }
    void SwapTest() {
        string d = Path.Combine(Path.GetTempPath(), "fiosolto-troca-" + Guid.NewGuid().ToString("N")), de = d + "/novo", para = d + "/jogo"; void W(string f, string s) { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, s); } string R(string f) => File.Exists(f) ? File.ReadAllText(f) : null;
        try {
            W(de + "/a.txt", "a2"); W(de + "/x/b.txt", "b2"); W(de + "/x/c.txt", "c2"); W(de + "/instalar.log", "log"); W(para + "/a.txt", "a1"); W(para + "/x/b.txt", "b1"); W(para + "/meu.txt", "meu"); Check(Novidade.Copiar(de, para) && R(para + "/a.txt") == "a2" && R(para + "/x/b.txt") == "b2" && R(para + "/x/c.txt") == "c2" && R(para + "/meu.txt") == "meu" && Directory.GetFiles(para, "*", SearchOption.AllDirectories).Length == 4, "atualização troca os arquivos e não mexe no resto");
            Directory.Delete(d, true); W(de + "/a.txt", "a2"); W(de + "/b.txt", "b2"); W(de + "/c.txt", "c2"); W(para + "/a.txt", "a1"); W(para + "/c.txt", "c1"); Directory.CreateDirectory(para + "/b.txt"); File.WriteAllText(para + "/b.txt/dentro", "x"); bool ok = Novidade.Copiar(de, para); Check(!ok && R(para + "/a.txt") == "a1" && R(para + "/c.txt") == "c1" && Directory.GetFiles(para, "*", SearchOption.AllDirectories).Length == 3, "se um arquivo não deixa, a atualização volta tudo como era");
        } finally { try { Directory.Delete(d, true); } catch (Exception) { } }
    }
}
