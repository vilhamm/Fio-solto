using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// O filme de abertura: passa dentro do próprio galpão, com a Dona Cida contando o serviço. Usa o mundo de verdade e no fim monta tudo de novo, então nada dele fica no save.
public partial class Game {
    static readonly string[] Falas = {
        "Ô, meu filho! O bairro inteiro ficou sem internet!",
        "Olha a bagunça. É cabo solto pra todo lado, e as portas todas vazias.",
        "O serviço é simples. Pega a ponta de um cabo.",
        "Desfaz o nó, sem pressa.",
        "E encaixa na porta com o mesmo número da etiqueta.",
        "Depois, a mesma coisa com a outra ponta.",
        "Pronto! Cabo ligado, casa acesa. E cada cabo rende crédito.",
        "Com o crédito, passa na minha vendinha, nesse computador aqui.",
        "Luva, bota, lamparina, máquina. Tudo melhora o serviço.",
        "O que você comprar cai ali fora, na área de entrega. É só abrir a caixa.",
        "Mas fica esperto, que aqui acontece de tudo.",
        "Tem vizinho com pressa, que paga em dobro.",
        "Tem cano que estoura.",
        "Tem o Gordão, que arranca cabo! Bate nele!",
        "E no escuro tem uns bichos que, olha, eu nem gosto de...",
        "Agora é com você. Boa sorte, meu filho!" };
    enum Quadro { Nada, Relogio, No, Loja, Pedido, Emergencia, Chefe, Titulo }
    Stack<IEnumerator> filme; bool filmeFecha; Quadro quadro; float preto, pretoVai, filmNevoa, falaFim, pulaT, quadroT, duck; string legenda = ""; AudioSource filmVoz, filmMus; Task<float[]>[] vozes; AudioClip[] vozClip; static Tune musTriste, musLeve; Tune musAgora;
    public bool Filmando => filme != null;
    /// Durante o filme e o tutorial nada acontece por acaso: sem emergência, pedido, chefe nem monstro.
    bool Calmo => Filmando || Aprendendo;

    static string Rep(string s, int n) { var l = new List<string>(); for (int i = 0; i < n; i++) l.Add(s); return string.Join(" ", l); }
    static void Musicas() {
        if (musLeve != null) return; string Q(string a) => a + " . . . . . . . . . . . . . . .";
        musTriste = new Tune { bpm = 66, beats = 16, slow = true, wave = 3, root = 50, chord = Q("0m") + " " + Q("-45") + " " + Q("5m") + " " + Q("-55"), lead = "12 . . . 15 . . . 14 . . . 7 . . . 8 . . . 12 . . . 10 . . . . . . . 17 . . . 15 . . . 12 . . . . . . . 14 . . . 11 . . . 7 . . . . . . ." };
        string C(int k) => $". . {k}5 . . . {k}5 . . . {k}5 . . {k}5 . ."; string B(int k) => $"{k} . . {k + 7} . . {k + 12} . {k} . . {k + 7} . . {k + 7} .";
        musLeve = new Tune { bpm = 104, beats = 32, wave = 1, root = 50, kick = "x..x....x..x....", perc = "..x..x.x..x..xx.", hat = "x.x.x.x.x.x.x.x.", rim = "....x.......x...", bassWave = 1, bass = string.Join(" ", B(0), B(0), B(5), B(0), B(0), B(9), B(7), B(0)), chord = string.Join(" ", C(0), C(0), C(5), C(0), C(0), C(5), C(7), C(0)),
            lead = "12 . . 16 . . 19 . 16 . . 12 . . . . 14 . . 16 . . 14 . 12 . . . . . . . 17 . . 21 . . 17 . 14 . . 17 . . . . 16 . . 14 . . 12 . . . . . . . . . 12 . . 16 . . 19 . 24 . . 21 . . 19 . 21 . . 19 . . 16 . 14 . . . . . . . 11 . . 14 . . 17 . 19 . . 17 . . 14 . 12 . . . . . . . . . . . . . . ." };
        _ = musTriste.Clip; _ = musLeve.Clip;
    }

    /// Começa o filme. O progresso em uso é guardado antes e volta depois.
    void ComecaFilme() {
        if (Online || joining != null || Filmando) return; bool usado = data.time > 5 || data.total > 0 || Linked > 0; if (usado) Save(); tutOn = false; Musicas();
        if (vozes == null) { vozes = new Task<float[]>[Falas.Length]; vozClip = new AudioClip[Falas.Length]; var tom = new Voz.Tom { f0 = 208, size = 1.14f, speed = 1.02f, range = 1.15f, breath = .8f }; for (int i = 0; i < Falas.Length; i++) { string s = Falas[i]; vozes[i] = Task.Run(() => Voz.Falar(s, tom)); } }
        if (!filmVoz) { filmVoz = gameObject.AddComponent<AudioSource>(); filmMus = gameObject.AddComponent<AudioSource>(); filmMus.loop = true; }
        filme = new Stack<IEnumerator>(); filmeFecha = false; legenda = ""; quadro = Quadro.Nada; preto = pretoVai = 1; pulaT = 0; falaFim = 0; toastT = popT = 0; filme.Push(Filme(usado)); if (screen != Screen2.Filme) Open(Screen2.Filme);
    }
    void TickFilme(float dt) {
        if (!Filmando) { if (preto > 0) preto = Mathf.MoveTowards(preto, 0, dt * 1.6f); return; } dt = Mathf.Min(dt, .1f); preto = Mathf.MoveTowards(preto, pretoVai, dt * 2.8f); quadroT += dt; if (Time.time > falaFim + .25f) legenda = "";
        duck = Mathf.MoveTowards(duck, Time.time < falaFim ? .42f : 1, dt * 3); if (musAgora != null) { var c = musAgora.Clip; if (c && filmMus.clip != c) { filmMus.clip = c; filmMus.Play(); Anota(c, filmMus); } filmMus.volume = .34f * duck * (1 - preto * .6f); } else if (filmMus.isPlaying && (filmMus.volume = Mathf.MoveTowards(filmMus.volume, 0, dt * .5f)) <= 0) filmMus.Stop();
        if (!filmeFecha) { if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Escape)) { if ((pulaT += dt) > .6f) PulaFilme(); } else pulaT = 0; }
        for (int volta = 0; volta < 99; volta++) {
            if (filme.Count == 0) { if (filmeFecha) { Estreia(); return; } filmeFecha = true; filme.Push(Fecha()); }
            var e = filme.Peek(); bool segue; try { segue = e.MoveNext(); } catch (Exception x) { Debug.LogException(x); bool ja = filmeFecha; filme.Clear(); filmeFecha = true; if (ja) { Estreia(); return; } filme.Push(Fecha()); return; }
            if (!segue) { filme.Pop(); continue; } if (e.Current is IEnumerator n) { filme.Push(n); continue; } return;
        }
    }
    void PulaFilme() { if (!Filmando || filmeFecha) return; filme.Clear(); }
    /// Apaga a luz, monta o galpão de novo com o progresso de quem joga e acende.
    IEnumerator Fecha() { pretoVai = 1; legenda = ""; musAgora = null; filmVoz.Stop(); falaFim = 0; while (preto < 1) yield return null; quadro = Quadro.Nada; SoltaSusto(); yield return null; yield return null; Wipe(); Setup(!test); yield return null; }
    void Estreia() { filme = null; filmMus.Stop(); musAgora = null; toastT = popT = 0; toast = pop = ""; Psx.Extra = 0; preto = 1; pretoVai = 0; ComecaTutorial(); Open(Screen2.None); player.Calm(); }

    // ---------- câmera, voz e luz ----------
    void Cam(Vector3 at, Vector3 look, float fov = 62) { player.eye.localPosition = Vector3.up * 1.62f; player.Teleport(at + Vector3.down * 1.62f); player.LookAt(look); player.cam.fieldOfView = fov; }
    void Mao(bool on) => player.hand.localScale = on ? Vector3.one : Vector3.zero;
    void Diz(int i) {
        legenda = Falas[i]; float sec = 1.2f + legenda.Length * .055f; if (vozes[i].IsCompleted && !vozes[i].IsFaulted) { var d = vozes[i].Result; if (!vozClip[i] && d.Length > 32) { vozClip[i] = AudioClip.Create("cida" + i, d.Length, 1, Voz.Rate, false); vozClip[i].SetData(d, 0); } if (vozClip[i]) { sec = vozClip[i].length; if (voiceVol > .005f) { filmVoz.Stop(); filmVoz.volume = Mathf.Min(1, voiceVol * 1.15f); filmVoz.clip = vozClip[i]; filmVoz.Play(); Anota(vozClip[i], null, filmVoz.volume); } } } falaFim = Time.time + sec;
    }
    /// Uma tomada: a câmera vai de a até b pelo menos pelo tempo pedido e até a fala acabar.
    IEnumerator Plano(float min, Vector3 a, Vector3 la, Vector3 b, Vector3 lb, Action<float> cada = null, float f0 = 62, float f1 = 62, float sobra = .3f) {
        float t = 0, dur = Mathf.Max(min, falaFim - Time.time + sobra); slowT = 1; while (t < dur) { float k = t / dur; k = Mathf.Lerp(k, k * k * (3 - 2 * k), .7f); Cam(Vector3.Lerp(a, b, k), Vector3.Lerp(la, lb, k), Mathf.Lerp(f0, f1, k)); cada?.Invoke(t); yield return null; t += Mathf.Min(Time.deltaTime, .1f); }
    }
    IEnumerator Apaga() { pretoVai = 1; while (preto < 1) yield return null; } void Clareia() => pretoVai = 0;
    void Mostra(Quadro q) { quadro = q; quadroT = 0; }
    /// Lugar livre para a câmera, a certa distância do alvo e o mais perto possível da direção pedida.
    static Vector3 Angulo(Vector3 alvo, Vector3 dir, float dist, float h) {
        dir.y = 0; if (dir.sqrMagnitude < .01f) dir = Vector3.back; dir.Normalize(); Vector3 best = alvo + dir * dist; float bn = -99; var de = alvo + Vector3.up * .5f;
        for (int k = 0; k < 24; k++) { float g = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 15; var d = Quaternion.Euler(0, g, 0) * dir; float l = Physics.SphereCast(de, .2f, d, out var hit, dist, Player.Mask, QueryTriggerInteraction.Ignore) ? hit.distance - .1f : dist; float n = l / dist * 3 - Mathf.Abs(g) / 90; if (n > bn) { bn = n; best = alvo + d * Mathf.Max(.6f, l); } }
        best.y = alvo.y + h; return best;
    }
    /// Cabos ligados sem prêmio nem aviso, só para a cena.
    int Cenario(int sala, int n) { int k = 0; foreach (var c in cables) { if (k >= n) break; if (c.sector != sala || c.done || c.plugs[0].Pinned || c.plugs[1].Pinned || c.plugs[0].target.plug || c.plugs[1].target.plug || c.plugs[0].target.rack.broken || c.plugs[1].target.rack.broken) continue; c.Untangle(); Attach(c.plugs[0], c.plugs[0].target); Attach(c.plugs[1], c.plugs[1].target); c.done = c.paid = true; c.Stretch(); k++; } Settle(); return k; }
    /// O computador da loja no pátio onde o jogo começa (existe outro igual no Bairro Novo).
    static Computer Vendinha { get { Computer best = null; foreach (var c in FindObjectsByType<Computer>(FindObjectsSortMode.None)) if (!c.console && !c.bairro && (!best || c.transform.position.x < best.transform.position.x)) best = c; return best; } }
    static Vector3 Meio(Component c) { var k = c.GetComponent<Collider>(); return k ? k.bounds.center : c.transform.position; }

    IEnumerator Filme(bool usado) {
        yield return null; yield return null; if (usado) { Wipe(); Setup(false); yield return null; } player.SetThird(false); Mao(false); tool = 0; data.bytes = 0; orderIn = 999; UnityEngine.Random.InitState(7);
        float espera = 0; while (espera < 6 && !(musTriste.Clip && musLeve.Clip && Array.TrueForAll(vozes, v => v.IsCompleted))) { espera += Time.unscaledDeltaTime; yield return null; }
        // 1: as casas do morro apagam
        filmNevoa = 46; for (int i = 0; i < 150; i++) LightHouse(i); musAgora = musTriste; Vector3 fora = new Vector3(0, 11.5f, 27), morro = new Vector3(0, 7, 48); float acaba = 0; int vivas = 150; bool falou = false; Clareia();
        yield return Plano(8, fora, morro, fora + new Vector3(0, .6f, 4), morro + Vector3.up * .5f, t => { if (t > 1.6f && vivas > 0 && (acaba += Mathf.Min(Time.deltaTime, .1f)) > .012f) { int n = Mathf.CeilToInt(acaba / .012f); acaba = 0; while (n-- > 0 && vivas > 0) DarkHouse(--vivas); if (vivas % 25 < 3) Sound(300 - (150 - vivas), .2f, .16f); if (vivas == 0) Sound(70, .8f, .5f); } if (t > 3.9f && !falou) { falou = true; Diz(0); } }, 56, 50);
        // 2: a bagunça e as portas vazias
        yield return Apaga(); filmNevoa = 8; musAgora = musLeve; var sala = World.RoomAt(0); Clareia(); Diz(1);
        yield return Plano(3.6f, new Vector3(0, 2.6f, -19.5f), new Vector3(0, 1.2f, -8), new Vector3(0, 1.7f, -12.5f), new Vector3(0, .7f, -3), null, 66, 60, -2.4f);
        var vazio = racks.Find(r => r.sector == 0 && !r.broken); var lado = Vector3.Cross(Vector3.up, vazio.Out); var pv = vazio.transform.position; yield return Plano(2.4f, pv + vazio.Out * 2.2f + lado * 1.1f + Vector3.up * 1.7f, pv + lado * .4f + Vector3.up * 1.4f, pv + vazio.Out * 1.5f - lado * .7f + Vector3.up * 1.5f, pv - lado * .2f + Vector3.up * 1.3f);
        // 3: pega, desfaz o nó e encaixa, pelos olhos de quem trabalha
        var cabo = PrimeiroCabo(new Vector3(0, 0, -12)); if (cabo) {
            Mao(true); filmNevoa = 5; var p = cabo.plugs[0]; var onde = p.transform.position; var h = World.piles[cabo.heap]; var de = Angulo(onde, h.single ? new Vector3(0, 0, -1) : onde - h.at, 2.6f, 1.55f); var perto = Vector3.Lerp(de, onde, .52f); perto.y = onde.y + 1.15f; cabo.KnotGlow(true); Diz(2); yield return Plano(2.6f, de, onde, perto, onde, null, 64, 52); Sound(420, .07f);
            Diz(3); yield return DesataSozinho(p); Grab(p); Sound(700, .12f);
            for (int e = 0; e < 2; e++) { var q = cabo.plugs[e]; if (e == 1 && !q.held) Grab(q); var porta = q.target; var at = porta.transform.position; var o = porta.rack.Out; var sd = Vector3.Cross(Vector3.up, o) * .25f; Diz(4 + e); var olho = at + o * 1.9f + sd * 2 + Vector3.up * .25f; if (!q.held) { q.held = true; held.Add(q); } porta.aim = true; porta.Show(); yield return Plano(e == 0 ? 2.4f : 2, olho, at, at + o * .8f + sd + Vector3.up * .08f, at, null, 60, 48, .1f); held.Remove(q); toastT = 0; Snap(q, false); toastT = 0; porta.aim = false; yield return Plano(.55f, at + o * .8f + sd + Vector3.up * .08f, at, at + o * .85f + sd * 1.2f + Vector3.up * .1f, at, null, 48, 50, 0); }
        }
        // 4: as casas acendem uma por uma
        Mao(false); filmNevoa = 46; for (int i = 0; i < 200; i++) DarkHouse(i); int luz = 0; float vem = 0; data.bytes = 0; Mostra(Quadro.Relogio); Diz(6);
        yield return Plano(6, fora + Vector3.up * -1, morro, fora + new Vector3(0, .3f, 2.5f), morro, t => { if (t < .5f) return; vem += Mathf.Min(Time.deltaTime, .1f) * (luz == 0 ? 99 : Mathf.Min(70, 1.5f + t * t * 2.2f)); while (vem >= 1 && luz < 200) { if (luz == 0) vem = 1; vem--; LightHouse(luz); if (luz < 14 || luz % 9 == 0) Sound(520 + luz * 4, .12f, .12f); luz++; data.bytes += 36e3; } }, 50, 58);
        // 5: a vendinha e a entrega
        yield return Apaga(); filmNevoa = 7; Mostra(Quadro.Nada); data.bytes = 400e3; rate = 0; var pc = Vendinha; var tela = Meio(pc); var fr = tela + new Vector3(.5f, .35f, -2.7f); Clareia(); Diz(7); yield return Plano(3, fr, tela, Vector3.Lerp(fr, tela, .55f), tela, null, 60, 46);
        area = 0; pick = U.Bota; Mostra(Quadro.Loja); Diz(8); var lista = new[] { U.Luva, U.Bota, U.Lamparina, U.Cafe, U.Bota }; int ultimo = -1; yield return Plano(3.8f, fr, tela, fr, tela, t => { int k = Mathf.Min(lista.Length - 1, (int)(t / .8f)); if (k == ultimo) return; ultimo = k; pick = lista[k]; Sound(600 + k * 60, .05f, .2f); });
        Buy(U.Bota); toastT = 0; Mostra(Quadro.Nada); Diz(9); var cx = boxes.Count > 0 ? boxes[0] : null; var chao = cx ? cx.home : World.ParcelAt(0); var vista = Angulo(chao, new Vector3(-.5f, 0, 1), 3.6f, 1.5f); var abre = false;
        yield return Plano(4.6f, vista, chao + Vector3.up * .5f, Vector3.Lerp(vista, chao + Vector3.up * 1.2f, .4f), chao + Vector3.up * .25f, t => { if (t > 3.9f && !abre && cx) { abre = true; if (cx.Ready) Unpack(cx); toastT = 0; } });
        // 6: acontece de tudo
        yield return Apaga(); Cenario(0, 44); Changed(false); Recount(); popT = toastT = 0; data.order = new Order { kind = 1, who = 1, room = 0, need = 3, got = 1, rack = -1, t = 74 }; Clareia(); Diz(10); var c1 = sala + new Vector3(0, 1.7f, 0); yield return Plano(2, sala + new Vector3(0, 1.75f, -5.4f), c1, sala + new Vector3(0, 1.7f, -3.4f), c1, null, 68, 66);
        Mostra(Quadro.Pedido); Sound(1180, .12f, .2f); Sound(1480, .3f, .2f); Diz(11); yield return Plano(2.4f, sala + new Vector3(0, 1.7f, -3.4f), c1, sala + new Vector3(0, 1.7f, -1.8f), c1, t => Ord.t -= Time.deltaTime, 66, 64);
        StartFuss(1); toastT = 0; if (ev != null) { ev.t = 58; var lama = FussAt(0); var ol = Angulo(lama, lama - sala, 3.2f, 1.6f); Mostra(Quadro.Emergencia); Diz(12); yield return Plano(2.6f, ol, lama, Vector3.Lerp(ol, lama + Vector3.up * 1.4f, .35f), lama, t => ev.t -= Time.deltaTime, 66, 60); foreach (int i in ev.at) dust[i].amount = 0; ev = null; }
        yield return CenaDoChefe(sala);
        // o bicho corta a frase no meio
        yield return Apaga(); Mostra(Quadro.Nada); filmNevoa = 0; musAgora = null; var canto = World.Clearing(sala + new Vector3(4.6f, 0, -4.4f)); var foco = Angulo(canto, sala - canto, 4.6f, 1.6f); var rumo = foco - canto; Poe(vagas[0], 2, canto, Mathf.Atan2(rumo.x, rumo.z) * Mathf.Rad2Deg); Clareia(); Diz(14); var fim = Vector3.Lerp(foco, canto + Vector3.up * 1.5f, .42f); var bicho = canto + Vector3.up * .8f;
        yield return Plano(1, foco, bicho + Vector3.left * 1.5f, fim, bicho, null, 64, 56, -.15f); filmVoz.Stop(); falaFim = 0; legenda = "—"; Assusta(2); vagas[0].e = Mo.Nada; yield return Plano(1.05f, fim, bicho, fim, bicho, null, 60, 60, 0); preto = pretoVai = 1; legenda = ""; SoltaSusto(); Psx.Aperto = 0;
        for (float t = 0; t < .8f; t += Mathf.Min(Time.deltaTime, .1f)) yield return null;
        // 7: o bairro aceso e o título
        filmNevoa = 46; for (int i = 0; i < 200; i++) LightHouse(i); musAgora = musLeve; Clareia(); Diz(15); Mostra(Quadro.Titulo); yield return Plano(5.2f, fora + new Vector3(0, .6f, 5), morro, fora + new Vector3(0, 0, .5f), morro + Vector3.up, null, 50, 58);
    }
    /// A marca passa na fita verde e o nó cede, como se alguém estivesse jogando.
    IEnumerator DesataSozinho(Plug p) {
        knot = p; knotKind = 0; knotDone = 0; knotNeed = 3; charge = 0; missT = 0; zoneT = .2f; pulling = false; Mostra(Quadro.No); void Vem(float s) => zoneAt = Mathf.Clamp(Mathf.PingPong((zoneT + s) * .85f, 1), .1f, .9f); Vem(.75f); float folga = .6f;
        while (knotDone < knotNeed) { float dt = Mathf.Min(Time.deltaTime, .1f); zoneT += dt; folga -= dt; if (folga <= 0 && Mathf.Abs(Mark01 - zoneAt) < ZoneW * .35f || folga < -1.6f) { knotDone++; Sound(500 + 80 * knotDone, .1f); if (knotDone < knotNeed) Vem(.62f); folga = .45f; } yield return null; }
        for (float t = 0; t < .35f; t += Mathf.Min(Time.deltaTime, .1f)) yield return null; p.cable.Untangle(); Mostra(Quadro.Nada);
    }
    IEnumerator CenaDoChefe(Vector3 sala) {
        chPula.Clear(); chQuem.Clear(); chMax = chVida = 4; chLim = 9; chT = 95; chTirou = 0; chE = Ch.Anda; Procura(sala); if (!chPlug) { ResetChefe(); yield break; } var rk = chPlug.port.rack; var ld = Vector3.Cross(Vector3.up, rk.Out); chPos = chSaida = World.Clearing(chAlvo + ld * 1.6f + rk.Out * .4f); chPos.y = chAlvo.y; chYaw = Mathf.Atan2(-ld.x, -ld.z) * Mathf.Rad2Deg;
        var ol = Angulo(chAlvo, rk.Out * 2 - ld, 4.4f, 1.75f); filmNevoa = 7; Mostra(Quadro.Chefe); var peito = chAlvo + Vector3.up * 1.9f; Sound(98, .5f, .5f); Sound(73, .8f, .5f); Diz(13); bool puxou = false; int golpes = 0;
        yield return Plano(5.6f, ol, peito + ld * .8f, Vector3.Lerp(ol, peito, .12f), peito, t => { if (chE == Ch.Arranca && !puxou && t > 1.6f) { puxou = true; chAto = Mathf.Min(chAto, .5f); } if (t > 3 + golpes * .38f && golpes < 4) { golpes++; FereChefe(myId, chPos - ol); toastT = 0; } }, 66, 60); chE = Ch.Fora; toastT = popT = 0;
    }

    // ---------- desenho ----------
    void FilmeUI() {
        if (Event.current.type != EventType.Repaint) return; toastT = popT = 0;
        if (quadro == Quadro.Loja) Shop(); else { if (quadro == Quadro.No && knot) KnotUI(); else if (quadro == Quadro.Relogio) Meter(); else if (quadro == Quadro.Pedido) OrderCard(); else if (quadro == Quadro.Emergencia) FussCard(); else if (quadro == Quadro.Chefe && ChefeAqui) ChefeCard(); }
        Flat(); if (quadro != Quadro.Loja) { Fill(new Rect(0, 0, W, 12), Color.black); Fill(new Rect(0, H - 12, W, 12), Color.black); }
        if (quadro == Quadro.Titulo) { float k = Mathf.Clamp01(quadroT / .7f), z = 1 + .12f * (1 - k) * (1 - k); var old = GUI.color; GUI.color = new Color(1, 1, 1, k); Img(new Rect(W / 2 - 560 * z, 180 - 20 * z, 1120 * z, 430 * z), "letreiro"); GUI.color = old; }
        if (preto > 0) Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, preto)); if (legenda != "") Legenda(legenda);
        if (filmeFecha) { if (preto >= 1) T(new Rect(0, H / 2 - 40, W, 80), "Abrindo o galpão...", 40, Creme, TextAnchor.MiddleCenter, 3); return; }
        var b = new Rect(W - 372, H - 56, 350, 34); if (quadro != Quadro.Loja || pulaT > 0) { Cap(new Rect(b.x, b.y, 88, 30), "Espaço", 19); Ts(new Rect(b.x + 98, b.y - 3, 250, 34), "segure para pular", 25, Creme, TextAnchor.MiddleLeft, 3, new Color(0, 0, 0, .9f)); if (pulaT > 0) Fill(new Rect(b.x, b.y + 38, 300 * Mathf.Clamp01(pulaT / .6f), 5), Ama, 2.5f); }
    }
    void Legenda(string s) {
        int f = 38; while (f > 24 && Wide(s, f, 1) > W - 240) f--; float w = Wide(s, f, 1), nome = Wide("Dona Cida", 25, 1); var r = new Rect(W / 2 - w / 2 - 34, H - 182, w + 68, 70); Fill(r, new Color(.03f, .02f, .02f, .82f), 10); var t = new Rect(r.x + 24, r.y - 24, nome + 30, 36); Fill(t, Verm, 7); T(t, "Dona Cida", 25, Creme, TextAnchor.MiddleCenter, 1); T(new Rect(r.x, r.y + 4, r.width, r.height - 4), s, f, Creme, TextAnchor.MiddleCenter, 1);
    }
}
