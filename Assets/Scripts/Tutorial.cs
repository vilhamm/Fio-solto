using System;
using System.Collections.Generic;
using UnityEngine;

/// O primeiro dia de serviço: um bilhete diz o que fazer agora e setas no chão levam até lá. O passo sai do que já foi feito de verdade, então dá para fazer fora de ordem, parar e voltar outro dia.
public partial class Game {
    enum Tu { Nada, Anda, Pega, No, Liga, Troca, Pega2, Liga2, Loja, Compra, Fecha, Caixa, Fim }
    /// tutPref: 0 nunca viu, 1 viu o filme, 2 já aprendeu.
    bool tutOn, tutAndou; int tutPref = -1, tutPasso = -1; float tutPula, tutRota, tutBrilho; Vector3 tutDe; Cable tutCabo; List<Vector3> tutCaminho; Vector3 tutAlvo; Computer tutPc;
    public bool Aprendendo => tutOn && !Online; const int TutPassos = 7;

    int TutPref { get { if (tutPref < 0) tutPref = test ? 2 : PlayerPrefs.GetInt("tutorial", 0); return tutPref; } set { tutPref = value; if (!test) { PlayerPrefs.SetInt("tutorial", value); PlayerPrefs.Save(); } } }
    /// Ninguém jogou neste computador ainda?
    bool Estreante { get { if (Linked > 0 || data.peak > 0) return false; for (int k = 0; k < Slots3; k++) if (Look3(k) != null) return false; return true; } }
    /// Chamado enquanto se joga: decide se é a primeira vez.
    void VeTutorial() {
        if (tutOn || Filmando || screen != Screen2.None || swapTo >= 0 || joining != null) return;
        if (Online) { if (!test && TutPref == 0 && PlayerPrefs.GetInt("avisos", 0) == 0) { PlayerPrefs.SetInt("avisos", 1); if (Estreante || Guest) Open(Screen2.Aviso); } return; }
        if (TutPref == 0) { if (Estreante) { TutPref = 1; ComecaFilme(); } else TutPref = 2; } else if (TutPref == 1) ComecaTutorial();
    }
    void ComecaTutorial() { TutPref = 1; tutOn = true; tutAndou = false; tutPasso = -1; tutCabo = null; tutCaminho = null; tutPula = 0; tutDe = player.transform.position; }
    void FimTutorial(bool pulou) { tutOn = false; TutPref = 2; if (pulou) Say("Tutorial pulado. No menu, o botão \"tutorial\" mostra tudo de novo."); }
    /// Botão do menu: vê o filme e o tutorial de novo, sem perder nada.
    void ReveTutorial() { if (Online || Filmando) return; TutPref = 1; ComecaFilme(); }

    /// O melhor cabo para aprender: da primeira sala, livre, por cima do monte, com um nó simples e perto.
    Cable PrimeiroCabo(Vector3 perto) {
        Cable best = null; float bn = float.MaxValue; foreach (var c in cables) { if (c.sector != 0 || c.done || c.plugs[0].Pinned || c.plugs[1].Pinned || c.plugs[0].target.plug || c.plugs[1].target.plug || c.plugs[0].target.rack.broken || c.plugs[1].target.rack.broken) continue; float n = Vector3.Distance(c.plugs[0].transform.position, perto) + CablesOver(c) * 6 + (c.knots == 1 ? 0 : c.knots == 0 ? 8 : 5) + (c.id % 3 == 0 ? 0 : 6); if (n < bn) { bn = n; best = c; } } return best;
    }
    bool RuimPara(Plug p) => p.target.rack.broken || !sectors[p.target.rack.sector].open;
    Tu Passo() {
        if (!Aprendendo) return Tu.Nada; bool ligou = data.peak > 0; if (!ligou) {
            if (screen == Screen2.Knot) return Tu.No; if (held.Count > 0) { var p = held[held.Count - 1]; return RuimPara(p) ? Tu.Troca : p.Other.port ? Tu.Liga2 : Tu.Liga; } if (Meia()) return Tu.Pega2; if (!tutAndou) return Tu.Anda; return Tu.Pega;
        }
        bool comprou = data.parcels.Count > 0; if (!comprou) foreach (int n in data.up) if (n > 0) { comprou = true; break; }
        if (!comprou) return screen == Screen2.Shop ? Tu.Compra : Tu.Loja; if (screen == Screen2.Shop) return Tu.Fecha; return data.parcels.Count > 0 ? Tu.Caixa : Tu.Fim;
    }
    /// O cabo que já está com uma ponta na porta.
    Cable Meia() { foreach (var c in cables) if (!c.done && (c.plugs[0].port != null) != (c.plugs[1].port != null)) return c; return null; }
    static int Numero(Tu p) => p switch { Tu.Anda => 1, Tu.Pega => 2, Tu.No => 2, Tu.Troca => 2, Tu.Liga => 3, Tu.Pega2 => 4, Tu.Liga2 => 4, Tu.Loja => 5, Tu.Compra => 5, Tu.Fecha => 6, Tu.Caixa => 6, _ => 7 };
    void TickTutorial(float dt) {
        VeTutorial(); if (!Aprendendo) return; if (!tutAndou && Flat(player.transform.position, tutDe) > 2) tutAndou = true; tutBrilho = Mathf.Max(0, tutBrilho - dt);
        bool livre = screen == Screen2.None || screen == Screen2.Knot; if (livre && Input.GetKey(KeyCode.Backspace)) { if ((tutPula += dt) > 1) { FimTutorial(true); return; } } else tutPula = 0;
        var p = Passo(); int n = Numero(p); if (n != tutPasso) { if (tutPasso > 0 && n > tutPasso) { Sound(880, .12f, .25f); Sound(1320, .25f, .25f); tutBrilho = 1; } tutPasso = n; tutCaminho = null; }
        if (p == Tu.Compra && tutLoja != 1) { tutLoja = 1; area = Up.All[U.Pregador].area; pick = U.Pregador; } else if (p != Tu.Compra) tutLoja = 0;
        if (p == Tu.Fim && screen == Screen2.None && popT <= 0) { FimTutorial(false); Open(Screen2.Aviso); }
    }
    int tutLoja;
    /// Onde ir agora. Falso quando o passo não tem lugar.
    bool Destino(out Vector3 at, out Vector3 chao) {
        at = chao = default; switch (Passo()) {
            case Tu.Pega: { if (!tutCabo || tutCabo.done || tutCabo.plugs[0].Pinned || tutCabo.plugs[1].Pinned) tutCabo = PrimeiroCabo(player.transform.position); if (!tutCabo) return false; var a = tutCabo.plugs[0]; var b = tutCabo.plugs[1]; var eu = player.transform.position; var q = Flat(a.transform.position, eu) < Flat(b.transform.position, eu) + .5f ? a : b; at = chao = q.transform.position; return true; }
            case Tu.Liga: case Tu.Liga2: { var t = held[held.Count - 1].target; at = t.transform.position; chao = t.rack.transform.position + t.rack.Out * 1.1f; return true; }
            case Tu.Pega2: { var c = Meia(); var q = c.plugs[0].port ? c.plugs[1] : c.plugs[0]; at = chao = q.transform.position; return true; }
            case Tu.Loja: { if (!tutPc) tutPc = Vendinha; if (!tutPc) return false; at = Meio(tutPc); chao = at + Vector3.back * 1.1f; return true; }
            case Tu.Caixa: { if (boxes.Count == 0) return false; at = chao = boxes[0].home; return true; }
        } return false;
    }
    void TutorialGuias() {
        if (!Aprendendo || Filmando || screen != Screen2.None || !Destino(out var at, out var chao)) return; var eu = player.transform.position; float pulse = .75f + .25f * Mathf.Sin(Time.time * 5), longe = Flat(eu, chao); var cor = new Color(2.6f, 1.7f, .3f);
        if (tutCaminho == null || (tutRota -= Time.deltaTime) <= 0 || (tutAlvo - chao).sqrMagnitude > .1f) { tutRota = .3f; tutAlvo = chao; tutCaminho = World.Path(eu, chao); }
        if (longe > 1.8f) { float off = Time.time * 1.4f % 1.1f; for (int k = 0; k < tutCaminho.Count - 1; k++) { var d = tutCaminho[k + 1] - tutCaminho[k]; float L = d.magnitude; if (L < .4f) continue; var rot = Quaternion.LookRotation(d / L); for (float q = off + .5f; q < L; q += 1.1f) if (used < 160) Mark(Arrow, tutCaminho[k] + d / L * q + Vector3.up * .03f, rot, Vector3.one * .5f, World.Glow(cor * .55f)); } }
        var pe = new Vector3(chao.x, eu.y > chao.y + 2 ? chao.y : 0, chao.z); if (longe > 2.2f) Mark(Geo.Lathe(16, .3f, 0, .3f, 1), pe, Quaternion.identity, new Vector3(.8f, 8, .8f), World.Glow(cor * .16f));
        var cam = player.cam.transform; var cima = at + Vector3.up * (.34f + .06f * pulse); Mark(Arrow, cima, Quaternion.LookRotation(Vector3.down, -cam.forward), Vector3.one * .26f, World.Glow(cor));
        if (held.Count > 0) { var p = held[held.Count - 1].target; var m = World.Glow(cor); var turn = p.transform.rotation; var face = p.rack.Out * .035f; float s = 1.1f + .12f * pulse; foreach (int k in new[] { -1, 1 }) { Mark(Geo.Box(new Vector3(.24f, .02f, .02f), .003f), at + Vector3.up * (k * .1f * s) + face, turn, Vector3.one * s, m); Mark(Geo.Box(new Vector3(.02f, .22f, .02f), .003f), at + p.transform.right * (k * .12f * s) + face, turn, Vector3.one * s, m); } }
    }

    // ---------- bilhete ----------
    (string t, string a, string b, string k) TutTexto(Tu p) {
        string Et() => held.Count > 0 ? held[held.Count - 1].target.Label : ""; switch (p) {
            case Tu.Anda: return ("Ande um pouco", "O mouse olha em volta. Shift corre", "e Espaço pula.", "W A S D");
            case Tu.Pega: return ("Pegue uma ponta de cabo", "Siga as setas amarelas até o cabo", "marcado, mire na ponta e aperte:", "E");
            case Tu.No: return ("Desfaça o nó", new[] { "Aperte E quando o conector amarelo", "Fita verde na esquerda, aperte A.", "Segure E para puxar o conector e" }[knotKind], new[] { "passar em cima da fita verde.", "Fita verde na direita, aperte D.", "solte em cima da fita verde." }[knotKind], knotKind == 1 ? "A   D" : "E");
            case Tu.Liga: return ("Ligue na porta " + Et(), "É a etiqueta da ponta que está na mão.", "Siga as setas, mire na porta e aperte:", "E");
            case Tu.Troca: return ("Esta ponta fica para depois", "O rack ou a sala dela ainda não funciona.", "Solte e pegue a ponta marcada:", "Q");
            case Tu.Pega2: return ("Agora a outra ponta", "O cabo só funciona com as duas ligadas.", "Pegue a outra ponta dele:", "E");
            case Tu.Liga2: return ("Ligue na porta " + Et(), "É a última: com as duas pontas ligadas,", "o cabo rende crédito. Aperte:", "E");
            case Tu.Loja: return ("Vá até a vendinha", "O crédito já caiu. As melhorias se compram", "no computador da Dona Cida (ou tecla Tab):", "E");
            case Tu.Caixa: return ("Busque a sua compra", "Ela caiu na área de entrega, aqui no pátio.", "Mire na caixa e segure:", "E");
            default: return ("Muito bem!", "O básico você já sabe.", "", "");
        }
    }
    void TutorialUI() {
        var p = Passo(); if (p == Tu.Nada) return; if (screen == Screen2.Shop) { TutorialLoja(p); return; } if (p == Tu.Fim) return; var (t, a, b, k) = TutTexto(p); int n = Numero(p);
        var r = new Rect(26, 26, 560, 226); Turn(-.5f, r.center); Sheet(r, "cartolina", 1, .6f); if (tutBrilho > 0) Edge(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), A(Verde, tutBrilho), 7, 6); T(new Rect(r.x + 24, r.y + 14, 300, 32), "Primeiro dia", 27, Azul, TextAnchor.MiddleLeft, 3);
        for (int i = 1; i <= TutPassos; i++) { var q = new Rect(r.xMax - 24 - (TutPassos - i + 1) * 28, r.y + 21, 18, 18); if (i < n) Fill(q, Hx(0x2f9e5a), 9); else if (i == n) Fill(q, Verm, 9); Edge(q, Tinta, 2, 9); }
        int f = 37; while (f > 24 && Wide(t, f, 2) > r.width - 48) f--; T(new Rect(r.x + 24, r.y + 50, r.width - 48, 48), t, f, Verm, TextAnchor.MiddleLeft, 2); T(new Rect(r.x + 24, r.y + 102, r.width - 40, 34), a, 27, Tinta, TextAnchor.MiddleLeft, 3); T(new Rect(r.x + 24, r.y + 136, r.width - 40, 34), b, 27, Tinta, TextAnchor.MiddleLeft, 3);
        if (k != "") { float w = Wide(k, 26, 1) + 28; Cap(new Rect(r.x + 24, r.y + 176, w, 36), k, 26); } float d = Wide("Backspace", 17, 1) + 16; Cap(new Rect(r.xMax - 172 - d, r.y + 184, d, 26), "Backspace", 17); T(new Rect(r.xMax - 162, r.y + 180, 150, 32), "segure: pular", 21, Tinta, TextAnchor.MiddleLeft, 3); if (tutPula > 0) Fill(new Rect(r.xMax - 172 - d, r.y + 213, (d + 140) * Mathf.Clamp01(tutPula), 5), Verm, 2.5f);
        Tape(r.x + 20, r.y + 8, -38, 84); Tape(r.xMax - 20, r.y + 8, 38, 84); Flat(); if (screen == Screen2.None) TutorialVire();
    }
    /// Quando o caminho está fora da vista, uma seta na borda diz para que lado virar.
    void TutorialVire() {
        if (!Destino(out _, out var chao)) return; var cam = player.cam.transform; var ir = chao; if (tutCaminho != null) foreach (var q in tutCaminho) if (Flat(q, cam.position) > 1.2f) { ir = q; break; }
        var d = ir - cam.position; d.y = 0; if (d.magnitude < .9f) return; float g = Vector3.SignedAngle(new Vector3(cam.forward.x, 0, cam.forward.z), d, Vector3.up); if (Mathf.Abs(g) < 42) return; int s = g > 0 ? 1 : -1; float x = (s > 0 ? W - 150 : 150) + s * 10 * Mathf.Sin(Time.time * 6), y = H / 2 - 20;
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) { float a = Mathf.Abs(i - 12.5f) * 3.2f; Fill(new Rect(x - s * a - 15 - (1 - p) * 5, y + (i - 13) * 3.2f - (1 - p) * 5, 30 + (1 - p) * 10, 4 + (1 - p) * 10), p == 0 ? Tinta : Ama); }
        Ts(new Rect(x - 130, y + 54, 260, 44), "vire para cá", 30, Creme, TextAnchor.MiddleCenter, 1, new Color(0, 0, 0, .9f));
    }
    /// Na vendinha o bilhete fica pendurado no toldo, à esquerda da placa.
    void TutorialLoja(Tu p) {
        float w = Mathf.Min(560, W / 2 - 330 - 36); var r = new Rect(18, 8, w, 94); Turn(-.4f, r.center); Sheet(r, "cartolina", 1, .6f); bool foi = p == Tu.Fecha || p == Tu.Fim; string t = foi ? "Comprado!" : "Escolha uma melhoria", s = !foi ? "Dica: o Pregador de varal leva mais uma ponta." : data.parcels.Count > 0 ? "Feche aqui e abra a caixa lá no pátio." : "Essa já está valendo. Pode fechar.";
        T(new Rect(r.x + 20, r.y + 6, w - 36, 44), t, 32, foi ? Verde : Verm, TextAnchor.MiddleLeft, 2); int f = 25; while (f > 17 && Wide(s, f, 3) > w - 40) f--; T(new Rect(r.x + 20, r.y + 50, w - 36, 34), s, f, Tinta, TextAnchor.MiddleLeft, 3); Flat();
    }

    // ---------- o papel dos imprevistos ----------
    static readonly (string t, string a, string b, string c, int ico)[] Avisos = {
        ("Pedidos dos vizinhos", "Aparecem no canto direito da tela.", "Rápido, a gorjeta vem em dobro.", "Tecla P troca o pedido.", 0),
        ("Emergências", "Cano furado, falta de luz, encomenda", "urgente: siga as setas e resolva antes", "do prazo para ganhar o prêmio.", 1),
        ("Racks e disjuntores", "Rack com defeito se conserta com a maleta,", "da vendinha. Disjuntor que caiu se religa", "no painel da sala.", 2),
        ("O chefe Gordão", "Entra na fase e arranca cabos ligados.", "Chegue perto e bata nele até cair:", "tecla V.", 3),
        ("Os bichos do escuro", "Ficam escondidos e dão um susto em quem", "passa perto. Não tiram nada. A lamparina", "ajuda a ver: tecla L.", 4),
        ("Metas e salas novas", "A placa no alto mostra a próxima meta.", "Quanto mais cabos ligados, mais salas", "abrem, e cada uma rende mais.", 5) };
    void AvisoUI() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .5f)); var r = new Rect(W / 2 - 720, 60, 1440, 960); Turn(-.3f, r.center); Sheet(r, "papel", 1, .7f); Tape(r.x + 26, r.y + 14, -42, 140); Tape(r.xMax - 26, r.y + 14, 42, 140);
        Ts(new Rect(r.x, r.y + 28, r.width, 70), "FIQUE ESPERTO!", 56, Verm, TextAnchor.MiddleCenter, 2, Hx(0xffc92e), 3); T(new Rect(r.x + 60, r.y + 100, r.width - 120, 40), "Pegue a ponta, ligue na porta de mesma etiqueta, compre melhorias na vendinha (Tab). E de vez em quando:", 29, Tinta, TextAnchor.MiddleCenter, 3);
        for (int i = 0; i < Avisos.Length; i++) { var v = Avisos[i]; var c = new Rect(r.x + 50 + i % 2 * 680, r.y + 158 + i / 2 * 220, 660, 204); Sheet(c, "cartolina", 1, .4f); AvisoIco(new Rect(c.x + 18, c.y + 32, 140, 140), v.ico); T(new Rect(c.x + 176, c.y + 12, c.width - 190, 46), v.t, 34, Verm, TextAnchor.MiddleLeft, 2); string[] l = { v.a, v.b, v.c }; for (int k = 0; k < 3; k++) T(new Rect(c.x + 176, c.y + 62 + k * 42, c.width - 186, 40), l[k], 27, Tinta, TextAnchor.MiddleLeft, 3); }
        if (Plank(new Rect(r.center.x - 210, r.y + 838, 420, 96), "ENTENDI", "tabuavermelha", 40, true, .4f)) { Open(Screen2.None); player.Calm(); } Flat();
    }
    void AvisoIco(Rect r, int k) {
        var c = r.center; Fill(r, new[] { Hx(0x2f9e5a), Hx(0x2f7fd0), Hx(0xe8a81c), Verm, Hx(0x2a2438), Azul }[k], 18); Edge(r, Tinta, 4, 18);
        if (k == 0) { T(r, "x2", 74, Creme, TextAnchor.MiddleCenter, 2); return; } if (k == 1) { T(r, "!", 110, Creme, TextAnchor.MiddleCenter, 2); return; } if (k == 2) { Ico(new Rect(r.x + 16, r.y + 16, 108, 108), Up.Ic(U.Maleta)); return; } if (k == 3) { T(r, "V", 96, Creme, TextAnchor.MiddleCenter, 2); return; }
        if (k == 4) { foreach (int s in new[] { -1, 1 }) { Fill(new Rect(c.x + s * 28 - 15, c.y - 14, 30, 30), Creme, 15); Fill(new Rect(c.x + s * 28 - 5, c.y - 4, 10, 10), Tinta, 5); } return; } Fill(new Rect(c.x - 46, c.y - 8, 92, 60), Creme, 4); for (int i = 0; i < 9; i++) Fill(new Rect(c.x - 58 + i * 6.4f, c.y - 8 - i * 5.4f, 116 - i * 12.8f, 6), Verm); Fill(new Rect(c.x - 12, c.y + 16, 24, 36), Hx(0x7a482a), 2); foreach (int s in new[] { -1, 1 }) Fill(new Rect(c.x + s * 30 - 9, c.y + 8, 18, 18), Ama, 2);
    }
}
