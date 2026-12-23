using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using UnityEngine;
using Proc = System.Diagnostics.Process;

/// Atualização sozinha: ao abrir, pergunta ao GitHub se existe versão nova, baixa, confere e troca os arquivos.
/// Quem troca é a cópia nova: ela espera o jogo velho fechar, copia a si mesma para o lugar dele e abre de novo.
public static class Novidade {
    public const string Casa = "https://github.com/vilhamm/Fio-solto/releases"; const string Pasta = "atualizacao", Raiz = "FioSolto/"; const long Teto = 600L << 20;
    public enum Fase { Parado, Procurando, EmDia, SemRede, Baixando, Conferindo, Pronto, Falhou }
    public static volatile Fase fase; public static volatile string versao = "", erro = ""; static long veio, total = 1; public static float Parte => Mathf.Clamp01(Interlocked.Read(ref veio) / (float)Interlocked.Read(ref total)); public static float Mega => Interlocked.Read(ref total) / 1e6f;
    public static bool Instalando { get; private set; } static string casa = Casa, aqui; static bool foi;
    static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
    static string Valor(string a) { var l = Environment.GetCommandLineArgs(); int i = Array.IndexOf(l, a); return i > 0 && i + 1 < l.Length ? l[i + 1] : null; }
    static string Exe(string dir) => Path.Combine(dir, Application.platform == RuntimePlatform.WindowsPlayer ? "FioSolto.exe" : "FioSolto.x86_64");

    // ---------- procurar e baixar ----------
    /// Chamado uma vez quando o jogo abre. Nos testes e no editor não faz nada.
    public static void Procurar(bool test) {
        if (fase != Fase.Parado || Application.isEditor || Application.isBatchMode && !Arg("-atualiza") || test) return; aqui = Path.GetDirectoryName(Application.dataPath);
        if (Arg("-falhou")) { fase = Fase.Falhou; erro = "A atualização não entrou desta vez. O jogo continua na versão de antes."; Limpar(); return; } if (Arg("-atualizado")) { fase = Fase.EmDia; Limpar(); return; }
#if UNITY_STANDALONE_LINUX
        if (!Arg("-atualiza")) return; casa = Valor("-atualiza") ?? Casa;
#endif
        fase = Fase.Procurando; string minha = Application.version; new Thread(() => Trabalho(minha)) { IsBackground = true, Name = "novidade" }.Start();
    }
    static void Limpar() { string d = Path.Combine(aqui, Pasta), a = aqui; new Thread(() => { for (int i = 0; i < 40; i++) { try { if (Directory.Exists(d)) Directory.Delete(d, true); foreach (var f in Directory.GetFiles(a, "*.velho", SearchOption.AllDirectories)) File.Delete(f); return; } catch (Exception) { Thread.Sleep(500); } } }) { IsBackground = true, Name = "faxina" }.Start(); }
    static HttpWebResponse Pedir(string url) { var q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = "FioSolto"; q.Timeout = 15000; q.ReadWriteTimeout = 20000; q.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore); return (HttpWebResponse)q.GetResponse(); }
    static void Trabalho(string minha) {
        string v, soma; long tam;
        try {
            string s; using (var r = Pedir(casa + "/latest/download/versao.txt")) using (var t = new StreamReader(r.GetResponseStream())) { var b = new char[400]; int n = t.ReadBlock(b, 0, 400); s = new string(b, 0, n).Trim(); }
            var p = s.Split('|'); if (p.Length != 3 || !Version.TryParse(p[0], out var nova) || nova.ToString() != p[0] || p[1].Length != 64 || !long.TryParse(p[2], out tam) || tam < 1 || tam > Teto) throw new InvalidDataException("versao.txt"); (v, soma) = (p[0], p[1].ToLowerInvariant()); if (nova <= Version.Parse(minha)) { fase = Fase.EmDia; Limpar(); return; }
        } catch (Exception e) { Debug.Log("Novidade: " + e.Message); fase = Fase.SemRede; return; }
        versao = v; Interlocked.Exchange(ref total, tam); fase = Fase.Baixando; string dir = Path.Combine(aqui, Pasta), zip = Path.Combine(dir, "novo.zip");
        if (!Insistir(() => { if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir); })) { erro = "O Windows não deixou gravar na pasta do jogo. Mude a pasta para a Área de Trabalho ou Documentos e abra de novo."; fase = Fase.Falhou; return; }
        for (int vez = 1; ; vez++) try {
            Interlocked.Exchange(ref veio, 0); fase = Fase.Baixando; using (var r = Pedir(casa + "/download/v" + v + "/FioSolto-" + v + (Application.platform == RuntimePlatform.WindowsPlayer ? "-Windows.zip" : "-Linux.zip"))) using (var de = r.GetResponseStream()) using (var para = File.Create(zip)) { var b = new byte[1 << 16]; int n; long tudo = 0; while ((n = de.Read(b, 0, b.Length)) > 0) { tudo += n; if (tudo > tam) throw new InvalidDataException("maior que o combinado"); para.Write(b, 0, n); Interlocked.Add(ref veio, n); } }
            fase = Fase.Conferindo; if (new FileInfo(zip).Length != tam || Soma(zip) != soma) throw new InvalidDataException("arquivo incompleto"); Abrir(zip, Path.Combine(dir, "novo")); File.Delete(zip); fase = Fase.Pronto; return;
        } catch (Exception e) { Debug.LogWarning("Novidade " + vez + ": " + e.Message); if (vez < 3) { Thread.Sleep(1500 * vez); continue; } erro = "Não consegui baixar a versão " + v + ". Tento de novo quando você abrir o jogo outra vez."; fase = Fase.Falhou; Limpar(); return; }
    }
    static string Soma(string f) { using var s = File.OpenRead(f); using var h = SHA256.Create(); return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }
    static void Abrir(string zip, string dir) {
        if (Directory.Exists(dir)) Directory.Delete(dir, true); string raiz = Path.GetFullPath(dir) + Path.DirectorySeparatorChar; long soma = 0; using var z = new ZipArchive(File.OpenRead(zip), ZipArchiveMode.Read);
        foreach (var e in z.Entries) { if (e.FullName.EndsWith("/")) continue; if (!e.FullName.StartsWith(Raiz, StringComparison.Ordinal)) throw new InvalidDataException("pasta estranha"); string f = Path.GetFullPath(Path.Combine(dir, e.FullName.Substring(Raiz.Length))); if (!f.StartsWith(raiz, StringComparison.Ordinal) || (soma += e.Length) > Teto * 3) throw new InvalidDataException("caminho estranho"); Directory.CreateDirectory(Path.GetDirectoryName(f)); using var de = e.Open(); using var para = File.Create(f); de.CopyTo(para); }
        if (!File.Exists(Exe(dir))) throw new InvalidDataException("sem o jogo dentro");
#if UNITY_STANDALONE_LINUX
        Proc.Start("chmod", "+x \"" + Exe(dir) + "\"").WaitForExit();
#endif
    }
    static void Ligar(string dir, string args) => Proc.Start(new System.Diagnostics.ProcessStartInfo(Exe(dir), args) { WorkingDirectory = dir, UseShellExecute = false });
    /// Passa a vez para a cópia nova. Quem chama fecha o jogo logo em seguida.
    public static bool Trocar(bool abrirDepois) {
        if (fase != Fase.Pronto || foi) return false; foi = true; try { string novo = Path.Combine(aqui, Pasta, "novo"); Ligar(novo, "-batchmode -nographics -instalar -espera " + Proc.GetCurrentProcess().Id + (abrirDepois ? "" : " -quieto") + " -logFile instalar.log"); return true; } catch (Exception e) { Debug.LogWarning("Novidade: " + e.Message); erro = "Não consegui trocar os arquivos. O jogo continua na versão de antes."; fase = Fase.Falhou; return false; }
    }

    // ---------- instalar (roda na cópia nova, sem janela) ----------
    class Pedreiro : MonoBehaviour { public volatile bool fim; void Update() { if (fim) Application.Quit(); } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Gancho() {
        if (!Arg("-instalar")) return; Instalando = true; var p = new GameObject("Pedreiro").AddComponent<Pedreiro>(); UnityEngine.Object.DontDestroyOnLoad(p.gameObject); string de = Path.GetDirectoryName(Application.dataPath); int.TryParse(Valor("-espera"), out int quem); bool quieto = Arg("-quieto");
        new Thread(() => { try { Instalar(de, quem, quieto); } catch (Exception e) { Debug.LogError("Instalar: " + e); } p.fim = true; }) { Name = "pedreiro" }.Start();
    }
    static void Instalar(string de, int quem, bool quieto) {
        string meio = Path.GetDirectoryName(de), para = meio == null ? null : Path.GetDirectoryName(meio); if (para == null || Path.GetFileName(de) != "novo" || Path.GetFileName(meio) != Pasta || !File.Exists(Exe(para))) { Debug.LogError("Instalar: lugar errado"); return; }
        if (quem > 0) if (!Fechou(quem, 60)) { Debug.LogError("Instalar: o jogo não fechou"); return; }
        bool ok = Copiar(de, para); Debug.Log("Instalar: " + (ok ? "pronto" : "voltei atrás")); if (!quieto) Ligar(para, ok ? "-atualizado" : "-falhou");
    }
    /// Pergunta de novo a cada pouco: em alguns sistemas a espera por um programa que não é filho volta na hora.
    static bool Fechou(int quem, int segundos) { for (int i = 0; i < segundos * 5; i++) { try { using var p = Proc.GetProcessById(quem); if (p.HasExited) return true; } catch (ArgumentException) { return true; } catch (InvalidOperationException) { return true; } catch (Exception) { } Thread.Sleep(200); } return false; }
    static bool Insistir(Action a) { for (int i = 0; ; i++) try { a(); return true; } catch (Exception e) { if (i >= 24) { Debug.LogWarning("Instalar: " + e.Message); return false; } Thread.Sleep(250); } }
    /// Primeiro copia tudo com outro nome; só depois troca, e desfaz se algum arquivo não deixar.
    public static bool Copiar(string de, string para) {
        var l = new List<string>(); foreach (var f in Directory.GetFiles(de, "*", SearchOption.AllDirectories)) { string r = f.Substring(de.Length + 1); if (!r.EndsWith(".log")) l.Add(r); } int k = 0; bool ok = true;
        foreach (var r in l) { string f = Path.Combine(para, r); if (!Insistir(() => { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.Copy(Path.Combine(de, r), f + ".novo", true); })) { ok = false; break; } }
        for (; ok && k < l.Count; k++) { string f = Path.Combine(para, l[k]); ok = Insistir(() => { if (!File.Exists(f + ".novo")) return; if (File.Exists(f)) { if (File.Exists(f + ".velho")) File.Delete(f + ".velho"); File.Move(f, f + ".velho"); } File.Move(f + ".novo", f); }); if (!ok) k++; if (!ok) break; }
        if (!ok) { for (int i = k - 1; i >= 0; i--) { string f = Path.Combine(para, l[i]); Insistir(() => { if (!File.Exists(f + ".velho")) return; if (File.Exists(f)) File.Delete(f); File.Move(f + ".velho", f); }); } foreach (var r in l) { try { File.Delete(Path.Combine(para, r) + ".novo"); } catch (Exception) { } } }
        else foreach (var r in l) { try { File.Delete(Path.Combine(para, r) + ".velho"); } catch (Exception) { } }
        return ok;
    }
}

public partial class Game {
    bool jaJogou, agoraNao, fundoNovo;
    void TickNews() { if (screen != Screen2.Menu) jaJogou = true; bool vindo = !jaJogou && !agoraNao && Novidade.fase is (Novidade.Fase.Baixando or Novidade.Fase.Conferindo or Novidade.Fase.Pronto); if (vindo != fundoNovo) Application.runInBackground = fundoNovo = vindo; if (Novidade.fase == Novidade.Fase.Pronto && !jaJogou && !agoraNao && Novidade.Trocar(true)) Application.Quit(); }
    /// Bilhete na tela inicial enquanto a versão nova chega. Devolve se ele está na frente do menu.
    bool NewsUI() {
        var f = Novidade.fase; if (jaJogou || agoraNao || f != Novidade.Fase.Baixando && f != Novidade.Fase.Conferindo && f != Novidade.Fase.Pronto) return false;
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .5f)); var r = new Rect(W / 2 - 400, H / 2 - 230, 800, 460); Turn(-.6f, r.center); Sheet(r, "cartolina", 1, .7f); Tape(r.x + 26, r.y + 14, -42, 130); Tape(r.xMax - 26, r.y + 14, 42, 130);
        Ts(new Rect(r.x, r.y + 34, r.width, 70), "CHEGOU A VERSÃO " + Novidade.versao, 48, Verm, TextAnchor.MiddleCenter, 2, Hx(0xffc92e), 3); T(new Rect(r.x + 50, r.y + 112, r.width - 100, 80), "O jogo se atualiza e abre de novo sozinho. O seu progresso fica guardado.", 28, Tinta, TextAnchor.UpperCenter, 3);
        float k = f == Novidade.Fase.Baixando ? Novidade.Parte : 1; var b = new Rect(r.x + 90, r.y + 214, r.width - 180, 46); Fill(b, Creme, 8); if (k > .01f) Fill(new Rect(b.x, b.y, Mathf.Max(16, b.width * k), b.height), Hx(0x3fa64a), 8); Edge(b, Tinta, 3, 8);
        T(new Rect(b.x, b.yMax + 8, b.width, 40), f == Novidade.Fase.Baixando ? Pct(k) + " de " + Mathf.RoundToInt(Novidade.Mega) + " MB" : "Conferindo os arquivos...", 27, Tinta, TextAnchor.MiddleCenter, 3); if (Plank(new Rect(r.center.x - 150, r.y + 344, 300, 70), "JOGAR ASSIM MESMO", "tabua", 23, true, .5f)) agoraNao = true; Flat(); return true;
    }
    string NewsLine() => Novidade.fase switch { Novidade.Fase.Procurando => "procurando versão nova...", Novidade.Fase.EmDia => "é a versão mais nova", Novidade.Fase.SemRede => "não consegui procurar versão nova", Novidade.Fase.Baixando => "baixando a versão " + Novidade.versao + ": " + Pct(Novidade.Parte), Novidade.Fase.Conferindo => "conferindo a versão " + Novidade.versao, Novidade.Fase.Pronto => "a versão " + Novidade.versao + " entra quando você fechar o jogo", Novidade.Fase.Falhou => Novidade.erro, _ => "" };
}
