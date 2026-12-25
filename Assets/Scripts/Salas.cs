using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// Peça da novidade de uma sala: botão, telefone, gato, alavanca. "i" diz qual peça é.
public class Trick : Interactable {
    public int s, i;
    public override bool Ready => Game.I.sectors[s].On && Game.I.TrickReady(s, i);
    public override string Prompt => Game.I.TrickPrompt(s, i);
    /// O carro da Carona Torta leva só quem apertou, no computador dele mesmo.
    public bool Mine => s == 9 && i == 1;
    public override void Use() { if (Ready) Game.I.TrickUse(s, i); }
}

/// Cada sala tem uma novidade só dela. O dono da sala decide tudo, os convidados recebem o estado pronto.
public partial class Game {
    /// a, b, c: o que a novidade precisa lembrar. t: relógio principal. u: relógio curto.
    public class Truque { public int a, b, c; public float t, u; }
    public readonly Truque[] tricks = NewTricks(); static Truque[] NewTricks() { var l = new Truque[World.Rooms]; for (int i = 0; i < l.Length; i++) l[i] = new Truque(); return l; }
    bool tricksOn; bool TricksLive => !test || tricksOn; int MeId => who ? who.id : 1; static int Dice(int n) => UnityEngine.Random.Range(0, n);

    public static readonly (string name, string what)[] Novo = {
        ("O telefone toca", "De vez em quando o telefone da parede toca. Atenda a tempo: cada recado de 7 minutos paga na hora."),
        ("Estreia no telão", "Complete um rack e aperte Estrear. A sala rende o dobro enquanto o vídeo passa. Se travar em 99%, corra e destrave."),
        ("A gata fofoqueira", "Uma gata passeia pelas salas. Faça carinho e ela conta onde estão as duas pontas de um cabo solto."),
        ("Chove moeda", "Cada cabo ligado aqui solta moedas em volta da ilha. Passe por cima antes que a sala encha."),
        ("Tempestade", "A nuvem escolhe um rack para acertar. Suba o para-raios a tempo e a sala rende o dobro. Se não, o rack esquenta."),
        ("Rack em cartaz", "Sala escura de cinema. Gire o refletor para o rack em cartaz: a sala rende mais, e cabo ligado sob a luz vale o triplo."),
        ("Partida valendo", "Aperte o botão e dispute contra a lan house rival: ligue os cabos antes dela. A cada vitória ela volta melhor."),
        ("Quente ou frio", "O buscador perdeu um cabo dourado no galpão. Comece a busca e siga o aviso: frio, morno, quente, pelando."),
        ("Entrega de marmita", "Pegue o pedido no balcão e corra até a sala marcada. Quanto mais quente chegar, maior a gorjeta."),
        ("Carona", "Escolha a sala no painel e entre no carro: você chega na hora. Às vezes o motorista erra o caminho."),
        ("No ritmo", "Ligue o som e encaixe as pontas na batida, em qualquer sala. Cada acerto seguido paga mais."),
        ("Prova surpresa", "O quadro faz perguntas de rede. Três respostas, uma certa. Acerto seguido paga mais, erro dá recuperação."),
        ("Caixa misteriosa", "Chega uma caixa que ninguém lembra de ter comprado. Pode ser dinheiro, material ou poeira. Abra e descubra."),
        ("Batimentos", "O paciente toca uma sequência de cores. Repita igual. A cada acerto ela cresce."),
        ("Estátua", "Comece na porta e chegue na câmera do fundo. Olho verde: ande. Olho vermelho: pare. Mexeu, perdeu."),
        ("Maior ou menor", "O robô mostra um número. O próximo é maior ou menor? Dobre o prêmio ou leve o que já ganhou."),
    };
    static readonly string[] Audios = { "Dona Cida: oi, tudo bem? Então, deixa eu te contar desde o começo...", "Beto: esse áudio é rapidinho. (4 minutos de vento)", "Tia Lu: bom dia, flor do dia! (e uma galinha)", "Seu Jorge: gravei sem querer no bolso. Mas ouve até o fim.", "Nina: não precisa responder, só escuta. Só escuta.", "Padaria: o pão saiu. Repito: o pão saiu." };
    public static readonly (string q, string a, string b, string c, int ok)[] Prova = {
        ("Para que serve a etiqueta\nna ponta do cabo?", "Saber a porta certa", "Enfeitar", "Pesar o cabo", 0), ("Rack muito quente:\no que ajuda?", "Mais poeira", "Ventilador virado para ele", "Um cobertor", 1), ("O que o roteador faz?", "Esquenta café", "Guarda fotos", "Escolhe o caminho dos dados", 2),
        ("A energia da sala caiu.\nPrimeiro passo?", "Religar o disjuntor", "Trocar o telhado", "Culpar o gato", 0), ("Quantos bits tem 1 byte?", "4", "8", "100", 1), ("O que é um servidor?", "Um garçom", "Uma antena", "Um computador que atende outros", 2),
        ("Por que prender os cabos\ncom velcro?", "Para não virar um nó", "Para esquentar", "Para o vizinho ver", 0), ("Wi-Fi é internet\nsem o quê?", "Sem conta", "Sem fio", "Sem senha", 1), ("Ping alto quer dizer...", "Som alto", "Internet cara", "Resposta demorada", 2),
        ("O que é maior?", "1 gigabyte", "1 megabyte", "1 kilobyte", 0), ("Fibra óptica leva dados com...", "água", "luz", "vento", 1), ("Senha boa é...", "123456", "o nome do cachorro", "comprida e só sua", 2),
        ("Cópia de segurança\ntambém se chama...", "backup", "download", "teclado", 0), ("Gerador perto do rack\nfaz o quê?", "Esfria", "Esquenta", "Canta", 1), ("Poeira no rack...", "dá sorte", "aumenta o sinal", "segura o calor", 2),
        ("Cabo esticado demais...", "escapa da mão", "fica mais rápido", "vira wi-fi", 0), ("O que é upload?", "Receber arquivos", "Enviar arquivos", "Apagar arquivos", 1), ("Quem deixa o galpão\nlimpo sozinho?", "O Zeca", "O teleférico", "O Rodolfo", 2),
    };

    /// Quanto a novidade multiplica o que a sala rende.
    double TrickBoost(int s) { var k = tricks[s]; return s == 1 && k.a == 1 || s == 4 && k.a == 2 ? 2 : s == 5 && k.c == 1 && k.a == k.b ? 1.6 : 1; }
    /// Prêmio em segundos de tudo o que o galpão rende agora.
    double TrickPay(int s, float secs) => Math.Max(rate, CableRate(s) * 8) * secs;
    void TrickWin(int s, float secs, string why) => Everyone(() => { Earn(TrickPay(s, secs), why); Sound(1180, .3f); });
    IEnumerable<(int id, Vector3 p)> People() { yield return (1, player.transform.position); foreach (var m in mates) yield return (m.id, m.goal); }
    static bool Inside(int s, Vector3 p) => World.Inside(s, p);
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude + 4 * Mathf.Max(0, Mathf.Abs(a.y - b.y) - 2); // outro andar conta como longe
    List<int> OpenList(int not = -1) { var l = new List<int>(); foreach (var s in sectors) if (s.open && s.index != not) l.Add(s.index); return l; }
    /// Lugares livres na frente das salas, iguais em todos os computadores.
    public static Vector3 Hide(int k) => k / 4 % World.Rooms > 7 ? World.Esconde(k / 4 % World.Rooms, k % 4) : World.Clearing(World.RoomAt(k / 4 % World.Rooms) + (k % 4) switch { 0 => new Vector3(-1.4f, 0, 1.2f), 1 => new Vector3(3.2f, 0, 4.4f), 2 => new Vector3(-5.6f, 0, 5.4f), _ => new Vector3(5.2f, 0, 11.8f) });
    int FreeHide(int not) { var l = OpenList(not); return l.Count == 0 ? not * 4 : l[Dice(l.Count)] * 4 + Dice(4); }
    public int Doors(int s) { int n = 0; for (int i = 0; i < World.PerRoom; i++) if (racks[s * World.PerRoom + i].Full) n++; return n; }
    public static int Beat14(int seed, int k) => (int)((uint)(seed * 2654435761u + (uint)k * 40503u * (uint)(k + 7)) >> 13) & 3;
    static Vector3 CoinAt(int k) { float a = k * Mathf.PI / 6 + .26f; return new Vector3(Mathf.Cos(a) * 2.55f, 0, 8.2f + Mathf.Sin(a) * 4f); }
    public static Vector3 Coin(int k) => World.RoomAt(3) + CoinAt(k);
    public const float Pulse10 = 1.2f; float OffBeat { get { float x = tricks[10].t % Pulse10; return Mathf.Min(x, Pulse10 - x); } }

    // ---------- relógio, só no dono da sala ----------
    void TickTricks(float dt) {
        TrickLocal(dt); if (Guest) { foreach (var k in tricks) { k.t = Mathf.Max(0, k.t - dt); k.u = Mathf.Max(0, k.u - dt); } return; } if (!TricksLive) return;
        for (int s = 0; s < tricks.Length; s++) {
            var k = tricks[s]; if (!sectors[s].On) { if (k.a != 0 && s != 5 && s != 9 && s != 2) { k.a = 0; k.t = 20; Recount(); } continue; } float t0 = k.t; k.t = Mathf.Max(0, k.t - dt); k.u = Mathf.Max(0, k.u - dt); bool end = k.t <= 0;
            switch (s) {
                case 0: if (!end) break; if (k.c == 0) { k.c = 1; k.t = 45; } else if (k.a == 0) { k.a = 1; k.b = Dice(Audios.Length); k.t = 25; Say("O telefone da Zapzum está tocando."); } else { k.a = 0; k.t = 110; } break;
                case 1: if (k.a == 1) { if (k.b > 0 && k.t < k.b * 20) { k.b--; k.a = 2; k.u = 12; Say("O vídeo travou em 99%! Destrave no telão da Vidrada."); Sound(180, .4f); Recount(); } else if (end) { k.a = 0; k.t = 90; TrickWin(1, 20, "Estreia completa"); Recount(); } } else if (k.a == 2) { k.t = t0; if (k.u <= 0) { k.a = 0; k.t = 60; Say("O público desistiu da estreia."); Recount(); } } break;
                case 2: if (k.b > 0 && (k.u <= 0 || cables[k.b - 1].done)) k.b = 0; break;
                case 3: {
                    int n = sectors[3].Cables; if (end) { k.t = Mathf.Max(3, 13 - n * .2f); if (n > 0 && k.a != 4095) { int q = Dice(12); while ((k.a >> q & 1) != 0) q = (q + 1) % 12; k.a |= 1 << q; } }
                    if (k.a != 0) foreach (var (_, p) in People()) for (int q = 0; q < 12; q++) if ((k.a >> q & 1) != 0 && Flat(p, Coin(q)) < .85f) { k.a &= ~(1 << q); k.c = k.u > 0 ? Mathf.Min(k.c + 1, 12) : 1; k.u = 5; double v = TrickPay(3, 1.2f + .1f * k.c); int cc = k.c; Everyone(() => { Earn(v, cc > 1 ? "Moeda ×" + cc : "Moeda"); Sound(900 + cc * 70, .09f, .2f); }); }
                    break;
                }
                case 4: if (!end) break; if (k.a == 0) { if (k.c == 0) { k.c = 1; k.t = 40; break; } k.a = 1; k.b = Dice(6); k.t = 15; Say("Trovoada na Nuvem da Nair: suba o para-raios!"); Sound(70, 1); } else if (k.a == 1) { var r = racks[24 + k.b]; r.temp += 18; r.dust.amount = Mathf.Min(1, r.dust.amount + .3f); k.a = 0; k.t = 85; k.c++; Say("O raio acertou o rack " + r.Letter + ". Ele esquentou."); Sound(60, .8f, .5f); } else { k.a = 0; k.t = 85; Recount(); } break;
                case 5: if (!end) break; { int n = Dice(6); while (n == k.b || n == k.a) n = (n + 1) % 6; k.b = n; k.c = 1; k.t = 75; Recount(); } break;
                case 6: if (k.a == 1 && end) { k.a = 0; k.c = Mathf.Max(0, k.c - 1); k.t = 30; Alert("A lan house rival venceu a partida. Revanche em 30 s."); Sound(140, .5f); } break;
                case 7: if (k.a == 1) { bool got = false; foreach (var (_, p) in People()) got |= Flat(p, Hide(k.b)) < 1.3f; if (got) { k.a = 0; float left = k.t; k.t = 45; TrickWin(7, 25 + left * .3f, "Cabo dourado"); } else if (end) { k.a = 0; k.t = 30; Say("O buscador desistiu do cabo dourado."); } } break;
                case 8: if (k.a == 1) { bool got = false; foreach (var (_, p) in People()) got |= Flat(p, DropAt(k.b)) < 1.9f; if (got) { k.a = 0; float left = k.t; k.c++; k.t = 8; TrickWin(8, 8 + left * .8f, left > k.u ? "Marmita quentinha" : "Marmita entregue"); } else if (end) { k.a = 0; k.c = 0; k.t = 15; Say("A marmita esfriou. O cliente pediu desconto."); } } break;
                case 10: if (k.a == 1 && end) { k.a = 0; k.t = 45; k.c = 0; Say("Fim da música."); } break;
                case 11: if (k.a == 1 && end) { k.a = 0; int n = Dice(Prova.Length); while (n == k.b) n = Dice(Prova.Length); k.b = n; } else if (k.a == 0 && k.b == 0 && k.u == 0 && k.c == 0) k.b = Dice(Prova.Length); break;
                case 12: if (k.a == 0 && end) { if (k.b == 0) { k.b = 1; k.t = 12; } else { k.a = 1; Say("Chegou uma caixa misteriosa na Comprei Sem Ver."); Sound(420, .3f); } } break;
                case 13: { int len = k.c >> 4; if (k.a == 1 && end) { k.a = 2; k.t = 6 + len * 2; k.c = len << 4; } else if (k.a == 2 && end) { k.a = 0; k.t = 10; Say("O paciente dormiu de tanto esperar."); } break; }
                case 14: Watch(k, dt, end); break;
            }
        }
    }
    Vector3 seenAt; float seenFor;
    /// Estátua: anda no verde, para no vermelho.
    void Watch(Truque k, float dt, bool end) {
        if (k.a == 0) return; if (end) { k.a = 0; k.t = 10; Say("Acabou o tempo da câmera."); return; } Vector3 at = Vector3.zero; bool here = false; foreach (var (id, p) in People()) if (id == k.c) { at = p; here = true; } if (!here || !Inside(14, at)) { k.a = 0; k.t = 6; return; }
        if (k.u <= 0) { k.a = 3 - k.a; k.u = k.a == 2 ? 2.2f + Dice(10) * .1f : 1.4f + Dice(20) * .1f; seenFor = 0; Everyone(() => Sound(k.a == 2 ? 220 : 880, .15f)); return; }
        if (k.a != 2) return; seenFor += dt; if (seenFor < .55f) { seenAt = at; return; } if (Flat(at, seenAt) > .16f) { k.a = 0; k.t = 6; Everyone(() => { Say("A câmera viu você se mexer. De volta para a porta."); Sound(130, .4f); }); }
    }

    // ---------- uso ----------
    public bool TrickReady(int s, int i) {
        var k = tricks[s]; switch (s) {
            case 0: return k.a == 1; case 1: return k.a == 2 || k.a == 0; case 2: return k.t <= 0; case 4: return k.a == 1; case 6: return k.a == 0; case 7: return k.a == 0; case 8: return k.a == 0; case 10: return k.a == 0; case 11: return k.a == 0; case 12: return k.a == 1; case 13: return k.a == 0 ? true : k.a == 2 && i < 4; case 14: return i == 0 ? k.a == 0 : k.a > 0; default: return true;
        }
    }
    static string Wait(Truque k) => k.t > 0 ? "  ·  " + Mathf.CeilToInt(k.t) + " s" : "";
    public string TrickPrompt(int s, int i) {
        var k = tricks[s]; switch (s) {
            case 0: return "Atender o telefone"; case 1: return k.a == 2 ? "Destravar o vídeo" : Doors(1) == 0 ? "Telão: complete um rack da Vidrada" : "Estrear o vídeo" + Wait(k); case 2: return "Fazer carinho na gata"; case 4: return "Subir o para-raios"; case 5: return "Girar o refletor para o rack " + racks[30 + (k.a + 1) % 6].Letter;
            case 6: return "Começar a partida: " + ArenaGoal(k.c) + " cabos em 2 minutos" + Wait(k); case 7: return "Procurar o cabo dourado" + Wait(k); case 8: return "Pegar a marmita" + Wait(k); case 9: return i == 0 ? "Destino: " + World.Room[Dest] + "  ·  trocar" : held.Count > 0 ? "Carona: solte os cabos primeiro" : "Entrar no carro para " + World.Room[Dest]; case 10: return "Ligar o som" + Wait(k);
            case 11: { var q = Prova[k.b % Prova.Length]; return "Responder: " + (i == 0 ? q.a : i == 1 ? q.b : q.c); } case 12: return "Abrir a caixa misteriosa"; case 13: return k.a == 0 ? "Ouvir os batimentos" + Wait(k) : "Tocar " + Cor[i & 3]; case 14: return i == 0 ? "Começar a estátua" + Wait(k) : "Tirar a foto";
            case 15: return i == 2 ? k.b > 0 ? "Levar o prêmio de " + Fmt(TrickPay(15, Pot(k.b))) : "Sem prêmio ainda" : (i == 0 ? "Vai ser menor que " : "Vai ser maior que ") + k.a + Wait(k);
        } return "";
    }
    public static readonly string[] Cor = { "vermelho", "azul", "amarelo", "verde" }; public static int ArenaGoal(int lv) => Mathf.Min(8, 3 + lv); static float Pot(int n) => n <= 0 ? 0 : 5 * Mathf.Pow(2, n - 1); public int Dest => tricks[9].a == 9 || !sectors[tricks[9].a].open ? 0 : tricks[9].a;
    public void TrickUse(int s, int i) {
        var k = tricks[s]; if (s == 9 && i == 1) { Ride(); return; } if (Guest) return; bool late = k.t > 0 && k.a == 0 && (s == 1 || s == 6 || s == 7 || s == 8 || s == 10 || s == 13 || s == 14 || s == 15 && i < 2); if (late) { Buzz("Ainda não. Volte em " + Mathf.CeilToInt(k.t) + " s."); return; }
        switch (s) {
            case 0: k.a = 0; k.t = 120; Say(Audios[k.b % Audios.Length]); Earn(TrickPay(0, 15), "Recado ouvido"); Sound(760, .2f); break;
            case 1: if (k.a == 2) { k.a = 1; Sound(980, .25f); Everyone(() => Say("Destravou! A estreia continua.")); } else if (Doors(1) == 0) { Buzz("Complete um rack da Vidrada para ter o que estrear."); return; } else { k.a = 1; k.t = 60; k.b = 2; Alert("Estreia na Vidrada: a sala rende o dobro por 1 minuto."); Sound(520, .5f); } Recount(); break;
            case 2: { var l = cables.FindAll(c => !c.done && sectors[c.sector].open && !c.plugs[0].held && !c.plugs[1].held); k.a = FreeHide(-1); k.t = 30; if (l.Count == 0) { Say("Miau. Não sobrou nenhum cabo para fofocar."); break; } var g = l[Dice(l.Count)]; k.b = g.id + 1; k.u = 40; Sound(620, .3f); string say = "Miau! O par " + g.plugs[0].target.Label + " e " + g.plugs[1].target.Label + " está " + (g.loose ? "solto no chão" : "num monte") + ". Siga as luzes."; Everyone(() => Say(say)); break; }
            case 4: k.a = 2; k.t = 45; TrickWin(4, 5, "Raio capturado"); Everyone(() => Say("O para-raios pegou! A sala rende o dobro por 45 s.")); Recount(); break;
            case 5: k.a = (k.a + 1) % 6; Sound(440 + k.a * 60, .12f); if (k.c == 1 && k.a == k.b) { TrickWin(5, 4, "Luz no rack certo"); } Recount(); break;
            case 6: k.a = 1; k.b = 0; k.t = 120; Alert("Partida na Arena: ligue " + ArenaGoal(k.c) + " cabos, em qualquer sala, antes da lan house rival."); Sound(880, .5f); break;
            case 7: k.a = 1; k.b = FreeHide(7); k.t = 90; Everyone(() => { Say("Busca iniciada. O aviso na tela diz se está quente ou frio."); Sound(700, .3f); }); break;
            case 8: { var l = OpenList(8); if (l.Count == 0) return; k.a = 1; k.b = l[Dice(l.Count)]; float far = World.Walk(World.Limiar(8, 0), World.Limiar(k.b, 0)); k.t = 14 + far / 3.4f; k.u = k.t * .4f; Everyone(() => { Say("Marmita para a " + World.Room[k.b] + ". Corre que esfria!"); Sound(640, .25f); }); break; }
            case 9: { int n = Dest; for (int q = 0; q < World.Rooms; q++) { n = (n + 1) % World.Rooms; if (n != 9 && sectors[n].open) break; } k.a = n; Sound(560, .08f); break; }
            case 10: k.a = 1; k.t = 60; k.c = 0; Everyone(() => Say("Som na caixa! Encaixe as pontas quando o anel fechar.")); break;
            case 11: { bool ok = Prova[k.b % Prova.Length].ok == i; k.a = 1; if (ok) { k.c = Mathf.Min(k.c + 1, 5); k.t = 9; k.u = 9; TrickWin(11, 4 + 3 * k.c, k.c > 1 ? "Acertou " + k.c + " seguidas" : "Resposta certa"); } else { k.c = 0; k.t = 25; k.u = 0; Buzz("Errou. Recuperação em 25 s."); } break; }
            case 12: Unbox(k); break;
            case 13: Simon(k, i); break;
            case 14: if (i == 0) { k.a = 1; k.t = 60; k.u = 2.5f; k.c = MeId; Say("Valendo! Chegue na câmera do fundo. Vermelho, congele."); Sound(880, .3f); } else if (k.c != MeId) Buzz("Só quem começou na porta pode tirar a foto."); else { k.a = 0; k.t = 45; TrickWin(14, 30, "Foto tirada"); } break;
            case 15:
                if (k.a == 0) k.a = 50; if (i == 2) { if (k.b == 0) { Buzz("Acerte um palpite primeiro."); return; } int won = k.b; k.b = 0; k.t = 25; TrickWin(15, Pot(won), "Palpite certeiro"); break; }
                int next = 1 + Dice(99); if (next >= k.a) next++; bool hit = i == 1 ? next > k.a : next < k.a; k.a = next; if (!hit) { k.b = 0; k.t = 25; Buzz("Saiu " + next + ". O robô ri em binário."); } else if (++k.b >= 5) { k.b = 0; k.t = 40; TrickWin(15, Pot(5), "Cinco palpites seguidos"); } else { Say("Saiu " + next + ". Você acertou! Dobra ou leva?"); Sound(700 + k.b * 120, .2f); } break;
        }
    }
    void Unbox(Truque k) {
        k.a = 0; k.t = 100; int d = Dice(100); Sound(500, .3f); if (d < 45) { TrickWin(12, 15 + Dice(20), "Era dinheiro"); Say("Dentro da caixa: dinheiro em notas de três."); } else if (d < 62 && Has(U.Velcro)) { data.ties += 12; Say("Dentro da caixa: 12 tiras de velcro."); } else if (d < 78 && Has(U.Grafite)) { data.sprays += 5; Say("Dentro da caixa: 5 cargas de grafite."); } else if (d < 90) { TrickWin(12, 8, "Troco esquecido"); Say("Dentro da caixa: outra caixa. E um troco."); } else { foreach (var q in dust) if (q.rack && q.rack.sector == 12) q.amount = Mathf.Min(1, q.amount + .25f); Say("Dentro da caixa: poeira. Muita poeira."); Sound(110, .5f); }
    }
    void Simon(Truque k, int i) {
        void Show(int len) { k.a = 1; k.c = len << 4; k.t = .8f + len * .7f; } if (k.a == 0) { k.b = Dice(1 << 20); Show(3); Say("Escute a sequência e repita."); return; }
        int n = k.c >> 4, at = k.c & 15; Sound(330 + i * 110, .2f); if (Beat14(k.b, at) != i) { k.a = 0; k.t = 15; Buzz("Batimento errado. O paciente pediu outra opinião."); return; }
        if (at + 1 < n) { k.c++; k.t += 1; return; } if (n >= 7) { k.a = 0; k.t = 60; TrickWin(13, 30, "Alta médica"); } else { TrickWin(13, 3 + n, "Batimento certo"); Show(n + 1); }
    }
    /// A carona é de cada um: quem apertou aparece na porta da sala escolhida.
    void Ride() {
        if (held.Count > 0 || carry > 0) { Buzz("O carro não leva cabos nem máquinas. Solte primeiro."); return; } int s = Dest; var l = OpenList(9); l.Remove(s); bool lost = l.Count > 0 && Dice(5) == 0; if (lost) s = l[Dice(l.Count)]; player.Leave(); player.Teleport(World.Clearing(World.Limiar(s, 1.6f)) + Vector3.up * .05f); Shadows(); Sound(300, .5f); Say(lost ? "O motorista errou: você está na " + World.Room[s] + "." : "Chegou na " + World.Room[s] + ". Cinco estrelas?");
    }
    /// Uma ponta foi encaixada com a mão.
    void TrickPlug(Cable c) {
        var k = tricks[10]; if (k.a == 1) { if (OffBeat < .3f) { k.c = Mathf.Min(k.c + 1, 9); Earn(TrickPay(10, 1 + k.c * .7f), "No ritmo ×" + k.c); Sound(600 + k.c * 60, .15f); } else k.c = 0; }
    }
    /// Um cabo inteiro foi ligado com a mão.
    void TrickCable(Cable c) {
        var k = tricks[6]; if (k.a == 1 && ++k.b >= ArenaGoal(k.c)) { float left = k.t; k.a = 0; k.t = 45; k.c++; TrickWin(6, 30 + left * .25f, "Partida vencida"); Alert("Vitória na Arena! A lan house rival promete treinar."); }
    }
    double TrickCablePay(Cable c) => c.sector == 5 && Array.Exists(c.plugs, p => p.target.rack.index == 30 + tricks[5].a) ? 3 : 1;

    // ---------- rede ----------
    void SendTricks(Mate m, List<byte[]> bag) {
        for (int s = 0; s < tricks.Length; s++) { var k = tricks[s]; int q = s; var sig = Pack('S', w => { w.Write(k.a); w.Write(k.b); w.Write(k.c); }); string key = "S" + s; bool same = m.sent.TryGetValue(key, out var o) && o.AsSpan().SequenceEqual(sig); if (same && !(Time.time > m.tT)) continue; m.sent[key] = sig; bag.Add(Pack('S', w => { w.Write((byte)q); w.Write(k.a); w.Write(k.b); w.Write(k.c); w.Write(k.t); w.Write(k.u); })); }
        if (Time.time > m.tT) m.tT = Time.time + 3;
    }
    void ReadTrick(BinaryReader r) { int s = r.ReadByte(); int a = r.ReadInt32(), b = r.ReadInt32(), c = r.ReadInt32(); float t = r.ReadSingle(), u = r.ReadSingle(); if (s >= tricks.Length) return; var k = tricks[s]; k.a = a; k.b = Mathf.Clamp(b, 0, s == 2 ? cables.Count : 1 << 20); k.c = c; k.t = Mathf.Clamp(t, 0, 999); k.u = Mathf.Clamp(u, 0, 999); if (s == 5) k.a = Mathf.Clamp(a, 0, 5); if (s == 9) k.a = Mathf.Clamp(a, 0, World.Rooms - 1); if (s == 7 || s == 5) k.b = Mathf.Clamp(b, 0, 63); if (s == 8) k.b = Mathf.Clamp(b, 0, World.Rooms - 1); if (s == 4 || s == 5) k.b = Mathf.Clamp(b, 0, 5); if (s == 2) k.a = Mathf.Clamp(a, 0, 63); }
    void ResetTricks() { for (int i = 0; i < tricks.Length; i++) tricks[i] = new Truque(); tricks[2].a = 2 * 4; cardS = -1; inRoom = -1; }

    // ---------- tela ----------
    int cardS = -1, inRoom = -1, lastBeat; float newT; const string SeenKey = "novidades"; bool IsNew(int s) => (PlayerPrefs.GetInt(SeenKey, 0) >> s & 1) == 0;
    /// Cartão "o que tem de novo", quando a sala abre e na primeira visita.
    void ShowCard(int s) { cardS = s; newT = 11; }
    void TrickLocal(float dt) {
        if (newT > 0 && !Paused) newT -= dt; inRoom = -1; for (int s = 0; s < World.Rooms; s++) if (Inside(s, player.transform.position)) inRoom = s;
        if (inRoom >= 0 && !test && !Paused && sectors[inRoom].open && newT <= 0 && IsNew(inRoom)) { ShowCard(inRoom); PlayerPrefs.SetInt(SeenKey, PlayerPrefs.GetInt(SeenKey, 0) | 1 << inRoom); }
        var k = tricks[10]; if (k.a == 1) { int n = (int)(k.t / Pulse10); if (n != lastBeat) { lastBeat = n; int[] nota = { 262, 330, 392, 330, 294, 349, 440, 392 }; Toca(Bip(nota[n & 7]), .12f); Toca(Bip(n % 2 == 0 ? 65 : 98), .22f); } }
    }
    readonly Dictionary<int, AudioClip> bips = new Dictionary<int, AudioClip>(); AudioClip Bip(int hz) { if (bips.TryGetValue(hz, out var c)) return c; int n = 9000; var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Sin(6.28318f * hz * i / 44100f) * Mathf.Exp(-i / 2200f) * Mathf.Min(1, i / 80f); c = AudioClip.Create("bip" + hz, n, 1, 44100, false); c.SetData(d, 0); return bips[hz] = c; }
    /// Uma linha sobre como a novidade está agora.
    string TrickLine(int s, out float v, out Color c) {
        var k = tricks[s]; v = -1; c = Azul; switch (s) {
            case 0: if (k.a == 1) { v = k.t / 25; c = Verm; return "Está tocando! Atenda na parede."; } return "Telefone em silêncio, por enquanto.";
            case 1: if (k.a == 1) { v = k.t / 60; c = Verde; return "Em cartaz: a sala rende o dobro."; } if (k.a == 2) { v = k.u / 12; c = Verm; return "Travou em 99%! Destrave no telão."; } return Doors(1) == 0 ? "Complete um rack para estrear um vídeo." : k.t > 0 ? "Próxima estreia em " + Mathf.CeilToInt(k.t) + " s." : "Aperte Estrear no telão.";
            case 2: if (k.b > 0) { v = k.u / 40; c = Hx(0x8a4600); var q = cables[k.b - 1]; return "Fofoca: " + q.plugs[0].target.Label + " com " + q.plugs[1].target.Label + "."; } return "A gata está na " + World.Room[k.a / 4 % World.Rooms] + (k.t > 0 ? ", cochilando." : ".");
            case 3: { int n = 0; for (int q = 0; q < 12; q++) n += k.a >> q & 1; return sectors[3].Cables == 0 ? "Ligue um cabo aqui para chover moeda." : n == 0 ? "A próxima moeda já vem." : n + (n == 1 ? " moeda" : " moedas") + " no chão em volta da ilha."; }
            case 4: if (k.a == 1) { v = k.t / 15; c = Verm; return "O raio mira o rack " + racks[24 + k.b].Letter + "! Suba o para-raios."; } if (k.a == 2) { v = k.t / 45; c = Verde; return "Para-raios carregado: rende o dobro."; } return "Céu limpo. Desconfie.";
            case 5: if (k.c == 0) return "O filme já vai começar."; v = k.t / 75; c = k.a == k.b ? Verde : Azul; return k.a == k.b ? "Rack " + racks[30 + k.b].Letter + " sob a luz: rende 60% a mais." : "Em cartaz: rack " + racks[30 + k.b].Letter + ". Gire o refletor.";
            case 6: if (k.a == 1) { v = k.t / 120; c = Verm; return "Vocês " + k.b + " × " + (int)(ArenaGoal(k.c) * (1 - k.t / 120)) + " Rival. Meta: " + ArenaGoal(k.c) + "."; } return k.t > 0 ? "Próxima partida em " + Mathf.CeilToInt(k.t) + " s." : "Aperte o botão para jogar.";
            case 7: if (k.a == 1) { float d = Flat(player.transform.position, Hide(k.b)); v = Mathf.Clamp01(1 - d / 40); c = d < 4 ? Verm : d < 12 ? Hx(0xd8661a) : d < 24 ? Ama : Azul; return (d < 4 ? "PELANDO!" : d < 12 ? "Quente" : d < 24 ? "Morno" : "Frio") + "  ·  " + Mathf.CeilToInt(k.t) + " s"; } return k.t > 0 ? "Buscador descansando: " + Mathf.CeilToInt(k.t) + " s." : "Aperte Procurar no terminal.";
            case 8: if (k.a == 1) { v = Mathf.Clamp01(k.t / 45); c = k.t > k.u ? Verm : Azul; return "Marmita para a " + World.Room[k.b] + ": " + Mathf.CeilToInt(k.t) + " s."; } return "Pegue o próximo pedido no balcão.";
            case 9: return "Destino do carro: " + World.Room[Dest] + "."; case 10: if (k.a == 1) { v = k.t / 60; c = Verde; return k.c > 1 ? "No ritmo ×" + k.c : "Encaixe quando o anel fechar."; } return k.t > 0 ? "Trocando o disco: " + Mathf.CeilToInt(k.t) + " s." : "Ligue o som na vitrola.";
            case 11: return k.a == 1 ? (k.u > 0 ? "Certa! Próxima pergunta em " : "Recuperação: ") + Mathf.CeilToInt(k.t) + " s." : k.c > 0 ? k.c + " certas seguidas. Continue." : "Responda no quadro."; case 12: return k.a == 1 ? "Tem caixa esperando!" : "Próxima caixa em " + Mathf.CeilToInt(k.t) + " s.";
            case 13: return k.a == 1 ? "Escute..." : k.a == 2 ? "Repita: " + (k.c & 15) + " de " + (k.c >> 4) + "." : k.t > 0 ? "Próximo paciente em " + Mathf.CeilToInt(k.t) + " s." : "Aperte qualquer cor para começar.";
            case 14: if (k.a > 0) { v = k.t / 60; c = k.a == 2 ? Verm : Verde; return k.a == 2 ? "VERMELHO: parado!" : "Verde: ande."; } return k.t > 0 ? "Câmera pronta em " + Mathf.CeilToInt(k.t) + " s." : "Comece no botão da porta."; default: return k.b > 0 ? "Em jogo: " + Fmt(TrickPay(15, Pot(k.b))) + ". Dobra ou leva?" : k.t > 0 ? "O robô pensa por " + Mathf.CeilToInt(k.t) + " s." : "Maior ou menor que " + (k.a == 0 ? 50 : k.a) + "?";
        }
    }
    /// O que mostrar: a novidade da sala onde estou, ou a que está valendo no galpão todo.
    int TrickShown { get { foreach (int s in new[] { 7, 8, 6, 10 }) if (tricks[s].a == 1 && sectors[s].open) return s; if (tricks[2].b > 0) return 2; if (inRoom >= 0 && sectors[inRoom].open) return inRoom; if (tricks[1].a == 2) return 1; if (tricks[4].a == 1) return 4; if (tricks[0].a == 1) return 0; return -1; } }
    void TrickHud() {
        if (Aprendendo) return;
        if (Paused) return; int s = TrickShown; if (s >= 0 && carry == 0) {
            string line = TrickLine(s, out float v, out var c); int todo = Mathf.Min(6, Todo().Count); float y = (todo > 0 ? 106 + todo * 34 : 26); var r = new Rect(26, y, 446, v >= 0 ? 104 : 88); Sheet(r, "cartolina", 1, .45f); Fill(new Rect(r.x, r.y, 10, r.height), World.SecCol[s] * .9f); T(new Rect(r.x + 24, r.y + 6, 400, 36), Novo[s].name + "  ·  " + World.Room[s], 25, Tinta, TextAnchor.MiddleLeft, 2); T(new Rect(r.x + 24, r.y + 42, 410, 34), line, 23, v >= 0 && c == Verm ? Verm : Tinta, TextAnchor.MiddleLeft, 0); if (v >= 0) Bar(new Rect(r.x + 24, r.y + 82, r.width - 48, 10), Mathf.Clamp01(v), c, Hx(0x7a5a18, .35f));
        }
        if (tricks[10].a == 1) { float x = tricks[10].t % Pulse10 / Pulse10, d = 70 + 120 * x; Edge(new Rect(W / 2 - d / 2, H / 2 - d / 2, d, d), A(OffBeat < .3f ? Verde : Creme, .75f), 4, d / 2); Edge(new Rect(W / 2 - 35, H / 2 - 35, 70, 70), A(Creme, .5f), 2, 35); }
        if (cardS >= 0 && newT > 0) {
            float k = Mathf.Clamp01(Mathf.Min((11 - newT) * 4, newT * 2)); var r = new Rect(W / 2 - 390, Mathf.Lerp(-240, 210, k), 780, 200); Sheet(r, "papel", 1, .6f); Fill(new Rect(r.x, r.y, r.width, 12), World.SecCol[cardS] * .9f); T(new Rect(r.x + 30, r.y + 20, 720, 34), "SALA " + (cardS + 1) + ", " + World.Room[cardS].ToUpper(), 24, Apag, TextAnchor.MiddleCenter, 1); T(new Rect(r.x + 30, r.y + 50, 720, 54), "Novidade: " + Novo[cardS].name, 42, Verm, TextAnchor.MiddleCenter, 2); T(new Rect(r.x + 46, r.y + 104, 688, 84), Novo[cardS].what, 25, Tinta, TextAnchor.UpperCenter, 0);
        }
    }
    /// Luzes que apontam o cabo da fofoca, a sala da entrega e o rack na mira do raio.
    void TrickGuides() {
        void Beam(Vector3 p, Color c, float w = .06f) { if (used < 190) Mark(Geo.Box(new Vector3(1, 1, 1), .01f), p + Vector3.up * 2.5f, Quaternion.identity, new Vector3(w, 5, w), World.Guide(c * (.7f + .3f * Mathf.Sin(Time.time * 6)), false, 1)); }
        var g = tricks[2]; if (g.b > 0 && g.b <= cables.Count) { var c = cables[g.b - 1]; foreach (var p in c.plugs) if (!p.port && !p.held) { Beam(c.loose ? p.transform.position : World.piles[c.heap].at, new Color(1.8f, .9f, .2f)); Beam(p.target.transform.position + p.target.rack.Out * .4f - Vector3.up * (p.target.transform.position.y - p.target.rack.transform.position.y), new Color(.3f, 1.4f, 1.8f)); } }
        if (tricks[8].a == 1) { var d = DropAt(tricks[8].b); Beam(d, new Color(1.8f, .4f, .2f), .14f); } if (tricks[7].a == 1 && Flat(player.transform.position, Hide(tricks[7].b)) < 5) { var h = Hide(tricks[7].b); Beam(h, new Color(2, 1.4f, .2f), .1f); }
        if (tricks[4].a == 1) { var r = racks[24 + tricks[4].b].transform; Beam(r.position, new Color(1.6f, 1.8f, 2.4f), .12f); }
        if (tricks[5].c == 1 && sectors[5].On) { var r = racks[30 + tricks[5].b]; if (used < 190) Mark(Geo.Box(new Vector3(1.5f, .08f, .06f), .01f), r.transform.position + Vector3.up * 2.62f, r.transform.rotation, Vector3.one, World.Guide(new Color(1.8f, .3f, .7f), false, 1)); }
    }
}
