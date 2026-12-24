using System;
using System.Collections.Generic;
using UnityEngine;

public enum U { Bota, Luva, Cinto, Par, Vara, Bike, Cafe, Olho, Croche, Grafite, Rastelo, Ima, Feira, Andaime, Maleta, Alicate, Ferro, Jato, Oculos, Vaga, Giz, Velcro, Chicote, Sinal, Embalo, Capricho, Ar, Serpentina, Cortina, Caixa, Reforco, Teleferico, Zeca, Rodolfo, Mutirao, Novela, Fiado, Pregador, Mochila, Elastico, Bracada, Radinho, Cinta, Etiqueta, Cera, Vassoura, Chave, Antena, Placa, Torre, Solar, Disjuntor, Exaustor, Gorjeta, Agenda, Cesto, Zap, Festa, Radio,
    // só do bairro novo
    Frete, Tirolesa, Estilingue, Drone, Paredao, Carta, Choque, Estagiario, Empilhadeira, Cardapio, Horta, Gambiarra, Lamparina }

/// A vendinha: nome, balcão, requisito, posição na tela, preços e efeito por nível.
public class Up {
    /// Sala que põe o produto na prateleira (só nas do bairro novo); −1 é desde o começo.
    public int room = -1; public U id, req; public int area, reqLv, col, row; public string name, info; public double[] price; public Func<int, string> fx;
    public const int Most = 96; // lugares guardados para melhorias no progresso salvo
    public int Max => price.Length;
    public static readonly string[] Areas = { "Uniforme", "Bancada", "Casa de força", "Vizinhança", "Bairro novo" };
    public static readonly Dictionary<U, Up> All = new Dictionary<U, Up>();
    const double K = 1e3, M = 1e6, G = 1e9, T = 1e12;
    /// Preço de etiqueta: dois algarismos, multiplicando por nível. Acima de 50 GB sobe mais devagar.
    static double[] X(double first, double times, int n) { var r = new double[n]; for (int i = 0; i < n; i++) { double v = first * Math.Pow(times, i); if (v > 50 * G) v = 50 * G * Math.Pow(v / (50 * G), .5); double m = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); r[i] = Math.Round(v / m) * m; } return r; }
    /// Preço das melhorias do bairro novo: sobe sempre no mesmo passo.
    static double[] Y(double first, double times, int n) { var r = new double[n]; for (int i = 0; i < n; i++) { double v = first * Math.Pow(times, i), m = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); r[i] = Math.Round(v / m) * m; } return r; }
    static void A(U id, int area, int col, int row, string name, U req, int reqLv, double[] price, string info, Func<int, string> fx) => All[id] = new Up { id = id, area = area, col = col, row = row, name = name, req = req, reqLv = reqLv, price = price, info = info, fx = fx };
    static void B(U id, int room, int col, int row, string name, double[] price, string info, Func<int, string> fx) { A(id, 4, col, row, name, U.Bota, 0, price, info, fx); All[id].room = room; }
    static string Pc(double v) => "+" + Math.Round(v) + "%"; static string N(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

    /// Lugar do desenho na folha: os 41 primeiros, depois sete de tela, depois os da versão 0.21.
    public static int Ic(U u) => (int)u < 41 ? (int)u : (int)u + 7;
    // bairro novo
    public static readonly int[] Maco = { 0, 3, 6, 10 }, Longe = { 0, 22, 32, 45 }, Descidas = { 0, 2, 4, 6 }, Fios = { 0, 1, 2, 4 }, KwFio = { 0, 12, 18, 26 }, Pratos = { 0, 3, 4, 5 }, Lanche = { 0, 90, 150, 240 }, Cacamba = { 0, 8, 14, 20 }, Grave = { 0, 6, 9, 13 }, Erro = { 0, 25, 12, 4 }, Garfo = { 0, 2, 3, 5 }, Recarga = { 0, 180, 120, 70 }, Cresce = { 0, 90, 65, 45 }, Bateria = { 0, 45, 75, 120 }, Garra = { 0, 1, 2, 4 };
    public static readonly float[] Marcha = { 0, 6.5f, 8.5f, 10.5f };
    // efeitos usados pelo jogo e pelos textos da loja
    public static readonly int[] Ties = { 0, 60, 120, 200 }, Rake = { 0, 2, 3, 5 }, Help = { 0, 9, 7, 5, 4 }, ScrapSec = { 0, 90, 150, 240 }, Loop = { 1, 2, 3, 4, 4 }, Armful = { 0, 1, 2, 4 };
    public static readonly float[] TieSec = { .6f, .6f, .4f, .25f }, CrimpSec = { .6f, .55f, .45f, .35f }, Climb = { 0, 2.5f, 4 }, Credit = { 0, 1, 2, 4 }, JetLen = { 2.6f, 3.5f, 4.5f, 5.5f }, JetForce = { 1, 2, 3.5f, 5 }, Pedal = { 0, 8, 10.5f }, Cable = { 0, 4.5f, 6, 8, 10 };

    static Up() {
        // Uniforme: o que vai no corpo
        A(U.Bota, 0, 0, 0, "Bota de borracha", U.Bota, 0, X(60 * K, 5.5, 6), "Passo mais rápido e pulo mais alto. No nível 3, mancha de óleo não atrasa mais.", l => Pc(l * 14) + " de velocidade" + (l > 2 ? ", firme no óleo" : ""));
        A(U.Lamparina, 0, 3, 3, "Lamparina", U.Lamparina, 0, X(20 * K, 14, 3), "Luz de querosene para a turma toda: clareia em volta e empurra a névoa. [L] acende e apaga.", l => l == 0 ? "no escuro" : "enxerga " + N(Game.LumeNevoaDe(l)) + " m mais longe");
        A(U.Bike, 0, 1, 0, "Bicicleta da entrega", U.Bota, 2, X(260 * M, 24, 2), "Fica no pátio. A cestinha leva mais pontas enquanto você pedala. F larga.", l => l == 0 ? "a pé" : N(Pedal[l]) + " m/s, +" + 2 * l + " pontas");
        A(U.Cafe, 0, 2, 0, "Garrafa de café", U.Cafe, 0, X(900 * K, 11, 4), "[G] toma um gole: pés 35% mais rápidos e mãos também. Depois a garrafa passa outro, ou compre goles à vontade.", l => l == 0 ? "sem café" : Game.CoffeeLen(l) + " s de pique, novo gole em " + Game.CoffeeWait(l) + " s");
        A(U.Luva, 0, 0, 1, "Luva de pedreiro", U.Luva, 0, X(210 * K, 6.5, 6), "As pontas e o cabo arrastado pesam menos.", l => "peso −" + l * 12 + "%");
        A(U.Cinto, 0, 1, 1, "Cinto de ferramentas", U.Luva, 1, X(3.5 * M, 13, 6), "Mais um lugar para pendurar pontas.", l => (1 + l) + (l == 0 ? " ponta" : " pontas"));
        A(U.Par, 0, 2, 1, "Par casado", U.Cinto, 3, X(85 * G, 1, 1), "Segure as duas pontas do mesmo cabo. O par ocupa um lugar só.", l => l == 0 ? "uma ponta por cabo" : "as duas pontas contam como uma");
        A(U.Vara, 0, 1, 2, "Vara de pescar cabo", U.Luva, 2, X(7 * M, 11, 4), "Alcance pontas e portas de mais longe.", l => "+" + N(l * .75) + " m de alcance");
        A(U.Pregador, 0, 3, 0, "Pregador de varal", U.Pregador, 0, X(45 * K, 12, 2), "Prenda pontas na camisa. Mais um lugar por nível, logo no começo do serviço.", l => l == 0 ? "sem pregador" : "+" + l + (l == 1 ? " lugar" : " lugares"));
        A(U.Bracada, 0, 3, 1, "Braçada", U.Pregador, 2, X(9 * M, 14, 3), "Um toque pega também pontas vizinhas sem nó, só da mesma sala. Segure Ctrl para pegar só uma.", l => l == 0 ? "uma ponta por toque" : "até " + (1 + Armful[l]) + " pontas por toque");
        A(U.Mochila, 0, 2, 2, "Mochila de escola", U.Cinto, 2, X(150 * M, 13, 4), "Mais dois lugares por nível, nas costas. O que vai na mochila pesa metade.", l => l == 0 ? "sem mochila" : "+" + 2 * l + " lugares");
        A(U.Elastico, 0, 3, 2, "Elástico de dinheiro", U.Mochila, 1, X(900 * M, 9, 4), "Junta pontas que vão para o mesmo rack. O maço ocupa um lugar só.", l => l == 0 ? "sem maço" : "maço de " + Loop[l] + (l > 3 ? ", basta ser a mesma sala" : ", mesmo rack"));
        A(U.Croche, 0, 0, 3, "Paciência de crochê", U.Croche, 0, X(2.2 * M, 7, 5), "Nós mais fáceis, e parte dos cabos do monte já sai sem nó.", l => "zona " + Pc(l * 20) + ", nós −" + l * 15 + "%");
        A(U.Grafite, 0, 1, 3, "Grafite em pó", U.Croche, 1, X(42 * M, 12, 3), "Um sopro solta um nó. O computador enche de graça, rack completo devolve um pouco, e há pacotes à vontade.", l => l == 0 ? "sem grafite" : 5 * l + " sopros, +" + l + " por rack completo");
        A(U.Olho, 0, 1, 4, "Olho de vizinha", U.Croche, 2, X(28 * M, 30, 2), "Nada escapa: veja quais cabos têm nó antes de puxar.", l => l == 0 ? "só ao puxar" : l == 1 ? "nós brilham de perto" : "nós brilham de longe");
        A(U.Radinho, 0, 2, 3, "Radinho de pilha", U.Radinho, 0, X(35 * M, 16, 4), "Toca enquanto o embalo dura. No ritmo, o pé anda mais.", l => l == 0 ? "sem música" : Pc(l * 5) + " de velocidade no embalo");
        A(U.Cinta, 0, 0, 2, "Cinta de carregador", U.Luva, 3, X(320 * M, 22, 3), "Segura as costas: pontas pesam menos e máquina no colo quase não atrasa.", l => l == 0 ? "sem cinta" : "peso −" + l * 8 + "%, com máquina anda a " + (80 + l * 7 > 100 ? 100 : 80 + l * 7) + "%");
        // Bancada: o que vai na mão
        A(U.Rastelo, 1, 0, 0, "Rastelo de quintal", U.Rastelo, 0, X(230 * M, 14, 3), "Puxa vários cabos do monte para o chão.", l => l == 0 ? "sem rastelo" : Rake[l] + " cabos por puxada");
        A(U.Ima, 1, 1, 0, "Ímã de alto-falante", U.Rastelo, 1, X(24 * G, 5, 3), "Puxa só cabos de uma sala. [R] abre a tela para escolher qual.", l => l == 0 ? "sem ímã" : 2 * l + " cabos, a " + N(4 + .5 * l) + " m");
        A(U.Feira, 1, 2, 0, "Carrinho de feira", U.Ima, 1, X(55 * G, 4, 3), "Empurre o carrinho e leve mais pontas.", l => "+" + l * 5 + " pontas");
        A(U.Andaime, 1, 3, 3, "Andaime de rodinha", U.Andaime, 0, X(3.4 * G, 12, 2), "Suba até as lâmpadas queimadas. Cada sala bem iluminada rende mais.", l => l == 0 ? "sem andaime" : "sobe " + N(Climb[l]) + " m, luz nova " + Pc(l * 4));
        A(U.Maleta, 1, 0, 1, "Maleta de conserto", U.Maleta, 0, X(250 * K, 42, 3), "Conserta racks e reforça geradores.", l => l == 0 ? "sem maleta" : "defeitos até nível " + l);
        A(U.Alicate, 1, 1, 1, "Alicate de ponta nova", U.Maleta, 2, X(6.5 * G, 8, 3), "Troca o conector de um cabo ligado. Envia mais e gasta mais luz.", l => global::Cable.Cats[l] + (l == 0 ? "" : ": " + Pc((global::Cable.CatRate[l] - 1) * 100)));
        A(U.Ferro, 1, 2, 1, "Balança do ferro-velho", U.Alicate, 1, X(11 * G, 6, 3), "Conector velho vira bytes na balança do pátio.", l => l == 0 ? "sucata sem uso" : ScrapSec[l] + " s de sinal por peça");
        A(U.Jato, 1, 3, 1, "Mangueira de pressão", U.Jato, 0, X(2.8 * M, 12, 3), "Lava de longe. [R] gira o jato.", l => l == 0 ? "só o pano" : "alcance " + N(JetLen[l]) + " m, força ×" + N(JetForce[l]));
        A(U.Velcro, 1, 0, 2, "Rolo de velcro", U.Velcro, 0, X(120 * K, 14, 3), "Cabo preso esquenta menos, e rack todo preso rende 5% a mais. Compre tiras à vontade.", l => l == 0 ? "sem velcro" : Ties[l] + " tiras, " + N(TieSec[l]) + " s cada");
        A(U.Chicote, 1, 1, 2, "Chicote de cabos", U.Velcro, 1, X(1.4 * M, 500, 2), "Prende os cabos em conjunto, como chicote de carro.", l => l == 0 ? "um cabo por vez" : l == 1 ? "o rack inteiro de uma vez" : "cabo ligado já se prende sozinho");
        A(U.Oculos, 1, 3, 2, "Óculos de calor", U.Oculos, 0, X(95 * M, 20, 2), "[T] mostra a temperatura dos racks, até através das paredes.", l => l == 0 ? "sem óculos" : l == 1 ? "temperatura de agora" : "agora e para onde ela vai");
        A(U.Vaga, 1, 0, 3, "Vaga-lume", U.Vaga, 0, X(350 * K, 60, 3), "Acende a porta certa da ponta na sua mão.", l => new[] { "apagado", "moldura na porta", "moldura e farol no rack", "coluna de luz no rack" }[l]);
        A(U.Giz, 1, 1, 3, "Rastro de giz", U.Vaga, 1, X(40 * M, 45, 2), "Risca no chão o caminho até a porta.", l => new[] { "sem risco", "o caminho da última ponta", "o caminho de todas as pontas" }[l]);
        A(U.Etiqueta, 1, 2, 2, "Etiquetadora", U.Chicote, 1, X(120 * M, 14, 4), "Cabo ligado de primeira paga mais, e você tem mais tempo entre uma ponta e outra.", l => "bônus ×" + N(1 + l * 2 / 3f) + ", em até " + (5 + 2 * l) + " s");
        A(U.Cera, 1, 2, 3, "Cera de chão", U.Cera, 0, X(8 * M, 15, 4), "Limpar rende mais, e a poeira demora mais para voltar.", l => l == 0 ? "sem cera" : "limpeza " + Pc(l * 50) + ", poeira −" + l * 12 + "%");
        A(U.Vassoura, 1, 3, 0, "Cabo de vassoura", U.Feira, 1, Y(600 * G, 3.2, 4), "Emenda no rastelo e no ímã: alcança mais longe e puxa mais cabos.", l => l == 0 ? "cabo curto" : "+" + N(l * .6) + " m, +" + l + (l == 1 ? " cabo" : " cabos") + " por puxada");
        A(U.Chave, 1, 0, 4, "Chave de rosca", U.Chave, 0, Y(3 * G, 9, 4), "Aperta tudo antes de soltar. Rack quebra menos e o conserto paga mais.", l => l == 0 ? "sem revisão" : "defeito " + l * 25 + "% mais raro, conserto ×" + (1 + l));
        // Casa de força: sinal, frio e luz
        A(U.Sinal, 2, 0, 0, "Sinal encorpado", U.Sinal, 0, X(1.2 * M, 7.5, 10), "Cada cabo envia mais.", l => Pc(l * 18) + " por cabo");
        A(U.Embalo, 2, 1, 0, "Embalo", U.Sinal, 1, X(24 * M, 13, 4), "Cada encaixe seguido dá 2%. Quando você para, o embalo esfria aos poucos.", l => "até +" + (12 + 6 * l) + "%, espera " + (12 + 4 * l) + " s");
        A(U.Capricho, 2, 1, 1, "Rack nota 10", U.Sinal, 2, X(55 * M, 10, 5), "Bônus para rack cheio, todo preso, frio e sem poeira. O capricho paga.", l => l == 0 ? "sem bônus" : Pc(l * 8) + " no rack nota 10");
        A(U.Ar, 2, 0, 2, "Ventilador no gelo", U.Ar, 0, X(5 * M, 2.8, 23), "Dois por compra, na área de entrega. Ponha onde quiser. Depois do último nível, compre à vontade.", l => l * 2 + " ventiladores");
        A(U.Serpentina, 2, 1, 2, "Serpentina gelada", U.Ar, 1, X(900 * M, 8, 4), "O gelo dura e todo ventilador refresca mais.", l => Pc(l * 40) + " de frio");
        A(U.Cortina, 2, 2, 2, "Cortina de açougue", U.Serpentina, 1, X(18 * G, 3.5, 4), "Tiras de plástico nas bocas do corredor: seguram o frio e a poeira.", l => Pc(l * 12) + " de frio, poeira −" + l * 15 + "%");
        A(U.Caixa, 2, 0, 3, "Gerador", U.Caixa, 0, X(6.5 * M, 3.1, 16), "Três por compra, na área de entrega. Ponha perto do quadro. Depois do último nível, compre à vontade.", l => l * 3 + " geradores");
        A(U.Reforco, 2, 1, 3, "Fio grosso", U.Caixa, 1, X(75 * M, 15, 3), "Reforce cada gerador com a maleta. A conta de luz também cai.", l => Sector.UnitKw[l] + " kW por gerador, conta de " + (15 - 3 * l) + "%");
        A(U.Antena, 2, 2, 0, "Antena com palha de aço", U.Embalo, 2, Y(40 * G, 4, 6), "Rack completo pega melhor: o bônus dele cresce.", l => "rack completo " + Pc(8 + l * 3));
        A(U.Torre, 2, 3, 0, "Torre no morro", U.Antena, 3, Y(1.8 * T, 1.55, 14), "O bairro inteiro rende mais. Cada andar custa caro.", l => l == 0 ? "sem torre" : l + (l == 1 ? " andar, " : " andares, ") + Pc(l * 6) + " em tudo");
        A(U.Placa, 2, 2, 1, "Placa de sala completa", U.Capricho, 2, Y(70 * G, 4.5, 5), "Sala com os seis racks cheios ganha placa na parede e rende mais.", l => "sala completa " + Pc(8 + l * 4));
        A(U.Exaustor, 2, 3, 2, "Exaustor de padaria", U.Cortina, 1, Y(900 * G, 3.5, 4), "O rack aguenta mais calor antes de ficar lento e de desligar.", l => "lento a " + (38 + 2 * l) + "°, desliga a " + (55 + 3 * l) + "°");
        A(U.Solar, 2, 2, 3, "Placa de sol", U.Reforco, 1, Y(4 * G, 6, 6), "Energia do telhado: cada sala ganha luz antes de ligar gerador.", l => (12 + 6 * l) + " kW de graça por sala");
        A(U.Disjuntor, 2, 3, 3, "Disjuntor novo", U.Solar, 1, Y(90 * G, 6, 3), "Aguenta mais tempo acima do limite. No nível 3 ele se religa sozinho.", l => "cai em " + (45 + 20 * l) + " s" + (l > 2 ? ", volta sozinho" : ""));
        // Vizinhança: quem ajuda
        A(U.Teleferico, 3, 0, 0, "Teleférico", U.Teleferico, 0, X(650 * M, 6, 4), "Uma máquina só, você põe onde quiser. Os trilhos vão até cada sala e largam o cabo no chão da sala certa. O motor esquenta.", l => l == 0 ? "sem teleférico" : N(Cable[l]) + " m/s, até " + 6 * l + " pontas");
        A(U.Zeca, 3, 1, 0, "Zeca, o braço", U.Teleferico, 1, X(1.5 * G, 9, 4), "Mora no teto. Pega do chão o que o teleférico entregou e liga na porta.", l => l == 0 ? "Zeca de folga" : N(Arm.Speed[l]) + " m/s" + (l > 2 ? ", descida rápida" : ""));
        A(U.Rodolfo, 3, 0, 1, "Rodolfo, o rodo", U.Rodolfo, 0, X(540 * M, 8, 4), "Limpa a pior sujeira do prédio e faz ronda nas salas.", l => l == 0 ? "Rodolfo na caixa" : "força ×" + l);
        A(U.Mutirao, 3, 0, 2, "Mutirão", U.Mutirao, 0, X(16 * M, 14, 4), "Os vizinhos veem você trabalhar e ligam um cabo inteiro por conta deles.", l => l == 0 ? "ninguém veio ainda" : "1 cabo a cada " + Help[l] + " que você liga");
        A(U.Novela, 3, 1, 2, "Horário nobre", U.Mutirao, 1, X(180 * M, 11, 4), "A cada 4 minutos uma sala acesa vira o assunto do bairro e rende o dobro.", l => l == 0 ? "sem audiência" : (30 + 15 * l) + " s valendo o dobro");
        A(U.Fiado, 3, 0, 3, "Caderneta de fiado", U.Fiado, 0, X(85 * M, 28, 3), "Dona Cida anota: compre agora e pague com o sinal que entrar. Sem juros.", l => l == 0 ? "só à vista" : "até " + N(Credit[l]) + " min de sinal fiado");
        A(U.Cesto, 3, 2, 0, "Cesto maior", U.Zeca, 1, Y(120 * G, 4.5, 4), "Mais ganchos no teleférico: cabem mais pontas de uma vez.", l => l == 0 ? "cesto comum" : "+" + 6 * l + " pontas no fio");
        A(U.Gorjeta, 3, 1, 1, "Pote de gorjeta", U.Gorjeta, 0, X(25 * M, 12, 6), "Fica no balcão com o nome da turma. Os pedidos dos vizinhos pagam mais.", l => l == 0 ? "sem pote" : Pc(l * 30) + " por pedido");
        A(U.Agenda, 3, 2, 1, "Caderno de pedidos", U.Gorjeta, 1, X(400 * M, 13, 4), "Anota tudo: mais tempo para ganhar em dobro, e o próximo pedido vem antes.", l => l == 0 ? "de cabeça" : Pc(l * 25) + " de tempo, outro em " + (45 - 8 * l) + " s");
        A(U.Festa, 3, 3, 1, "Festa na laje", U.Agenda, 1, Y(250 * G, 4, 5), "Cada meta e cada rack completo viram festa, e o bairro paga mais.", l => l == 0 ? "sem festa" : "metas e racks " + Pc(l * 50));
        A(U.Zap, 3, 1, 3, "Grupo do zap", U.Mutirao, 2, Y(300 * G, 7, 3), "Um vizinho chama o outro: o mutirão liga mais cabos por vez.", l => (1 + l) + (l == 0 ? " cabo" : " cabos") + " por mutirão");
        A(U.Radio, 3, 2, 2, "Rádio do bairro", U.Novela, 2, Y(200 * G, 4, 4), "Menos espera entre um horário nobre e outro.", l => "um a cada " + (240 - 40 * l) + " s");
        // Bairro novo: cada produto só aparece quando a sala dele abre
        B(U.Estilingue, 8, 0, 0, "Estilingue", Y(400 * G, 6, 3), "Dois na passarela e um na praça. Atira um maço de cabos para um amigo ou uma bola de estopa em alguém.", l => l == 0 ? "sem estilingue" : "maço de " + Maco[l] + " pontas, voa " + Longe[l] + " m");
        B(U.Tirolesa, 8, 1, 0, "Tirolesa da antena", Y(300 * G, 5, 3), "Da passarela até a porta das salas, com os cabos na mão. Quem estiver na chegada leva um encontrão.", l => l == 0 ? "sem tirolesa" : "vai a " + Descidas[l] + " salas");
        B(U.Gambiarra, 8, 2, 0, "Gambiarra do beco", Y(500 * G, 5, 3), "Quadro no Beco da Gambiarra: a sala com energia sobrando ajuda a que está sem.", l => l == 0 ? "sem quadro" : l == 1 ? "1 ligação de até 12 kW" : Fios[l] + " ligações de até " + KwFio[l] + " kW");
        B(U.Cardapio, 8, 3, 0, "Cardápio da Fominha", Y(350 * G, 5, 3), "Um lanche para a turma toda: pastel dá força, caldo de cana dá pressa e coxinha solta os nós.", l => l == 0 ? "cozinha fechada" : Pratos[l] + " lanches, efeito de " + Lanche[l] + " s");
        B(U.Frete, 9, 0, 1, "Kombi do frete", Y(1.2 * T, 5, 3), "Encha a caçamba de cabos e dirija até a porta da sala. Os amigos vão na carroceria.", l => l == 0 ? "kombi no prego" : "leva " + Cacamba[l] + " pontas a " + N(Marcha[l] * 3.6) + " km/h");
        B(U.Paredao, 10, 1, 1, "Paredão de som", Y(2 * T, 4, 3), "O grave treme os montes, solta os nós por perto e empurra quem estiver na pista da Toca Fita.", l => l == 0 ? "sem paredão" : "alcança " + Grave[l] + " m e tira " + (l == 3 ? "todos os nós" : l == 2 ? "2 nós por cabo" : "1 nó por cabo"));
        B(U.Estagiario, 11, 2, 1, "Estagiário", Y(3 * T, 4, 3), "Ensine a carregar, limpar ou prender cabos, e ele repete atrás de você.", l => l == 0 ? "vaga aberta" : (l == 1 ? "aprende 1 tarefa" : "aprende " + l + " tarefas") + ", erra " + Erro[l] + "% das vezes");
        B(U.Empilhadeira, 12, 3, 1, "Empilhadeira", Y(4 * T, 4, 3), "Leva vários geradores e ventiladores de uma vez, e sobe com eles no elevador.", l => l == 0 ? "sem empilhadeira" : "leva " + Garfo[l] + " máquinas por viagem");
        B(U.Choque, 13, 0, 2, "Choque no rack", Y(6 * T, 4, 3), "Um choque do Postinho ressuscita na hora o rack que quebrou ou desligou.", l => l == 0 ? "sem aparelho" : "recarrega em " + Recarga[l] + " s" + (l == 1 ? "" : l == 2 ? ", pega os vizinhos" : ", pega a sala inteira"));
        B(U.Horta, 13, 1, 2, "Horta gelada", Y(5 * T, 4, 3), "Plante hortelã no jardim, regue e colha. Um maço no rack esfria tudo em volta.", l => l == 0 ? "só terra" : (1 + l) + " canteiros, cresce em " + Cresce[l] + " s");
        B(U.Drone, 14, 2, 2, "Olho voador", Y(9 * T, 3.5, 3), "Pilote pela câmera, busque pontas longe e dê rasante em quem estiver no caminho.", l => l == 0 ? "sem drone" : "bateria de " + Bateria[l] + " s, leva " + (l == 1 ? "1 ponta" : Garra[l] + " pontas"));
        B(U.Carta, 15, 3, 2, "Carta do palpite", Y(15 * T, 3, 3), "O robô mostra três cartas e a turma escolhe uma: um aperto agora, um prêmio enquanto durar.", l => l == 0 ? "baralho guardado" : l == 1 ? "cartas mansas" : l == 2 ? "cartas ousadas" : "cartas ousadas e uma troca");
    }
}
