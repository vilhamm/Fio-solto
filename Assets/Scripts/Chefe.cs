using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// O chefe Gordão: de vez em quando entra na fase, com o dobro do tamanho de um jogador, e arranca cabos já ligados até levar golpes suficientes.
/// Quem decide tudo é o dono da sala; os outros recebem o estado junto com as posições e só desenham.
public partial class Game {
    const int ChefeDesde = 30; public const float ChefeTam = 2, ChefeAlcance = .95f; enum Ch { Fora, Anda, Arranca, Tonto, Cai, Embora }
    Ch chE; int chVida, chMax, chTirou, chLim, chI; float chT, chAto, chIn = 360, chYaw, chRota, chTempo, chPasso, chGolpe, chKombi, chAlto = 1; Vector3 chPos, chSaida, chAlvo, chVer; List<Vector3> chPath; Plug chPlug; Mate chefe; readonly HashSet<int> chQuem = new HashSet<int>(); readonly HashSet<Cable> chPula = new HashSet<Cable>(); List<Vector3> chSeta; float chSetaT;
    public bool ChefeAqui => chE != Ch.Fora; bool ChefeDePe => chE != Ch.Fora && chE != Ch.Cai;
    int ChefeVida => 6 + 3 * (mates.Count + 1); int ChefeLimite => Mathf.Min(20, 8 + 2 * (mates.Count + 1)); double ChefePay => Math.Max(80e3, rate * 60);

    void ResetChefe() { chE = Ch.Fora; chIn = UnityEngine.Random.Range(300f, 480f); chPlug = null; chPath = chSeta = null; chQuem.Clear(); chPula.Clear(); if (chefe) Destroy(chefe.gameObject); chefe = null; }
    static Vector3 Frente(Rack r) => r.transform.position + r.Out * 1.55f;
    /// Onde ele fica de pé para arrancar: em frente ao rack, sem entrar em banco ou mesa.
    static Vector3 Posto(Rack r) { var c = r.transform.position; var s = Vector3.Cross(Vector3.up, r.Out); foreach (float lado in new[] { 0f, .7f, -.7f, 1.3f, -1.3f }) foreach (float d in new[] { 1.55f, 1.25f, 1.9f, 1f }) { var p = c + r.Out * d + s * lado; if (!Physics.CheckCapsule(p + Vector3.up * .5f, p + Vector3.up * 1.5f, .42f, Player.Mask, QueryTriggerInteraction.Ignore)) return p; } return World.Clearing(Frente(r)); }
    /// Para que lado cair: o de costas mais livre, para não deitar dentro de um rack.
    float Queda() { float best = -99, y = chYaw; for (int a = 0; a < 360; a += 15) { float d = 3.8f; var back = Quaternion.Euler(0, chYaw + a, 0) * Vector3.back; if (Physics.SphereCast(chPos + Vector3.up * .8f, .35f, back, out var h, 3.8f, Player.Mask, QueryTriggerInteraction.Ignore)) d = h.distance; d -= Mathf.Abs(Mathf.DeltaAngle(0, a)) / 180; if (d > best) { best = d; y = chYaw + a; } } return Mathf.DeltaAngle(0, y); }

    /// Escolhe por onde ele entra: longe de quem joga e perto de uma sala com bastante cabo ligado.
    bool ChamaChefe() {
        var salas = new List<int>(); foreach (var s in sectors) if (s.open) { int n = 0; foreach (var c in cables) if (c.done && c.sector == s.index) n++; if (n >= 6) salas.Add(s.index); } if (salas.Count == 0) return false; int sala = salas[UnityEngine.Random.Range(0, salas.Count)];
        var portas = new List<Vector3> { Depot(sala) }; foreach (var s in sectors) if (s.open && s.index / 8 == sala / 8) portas.Add(World.Clearing(World.Limiar(s.index, -.6f))); var centro = World.Centro(sala); Vector3 best = portas[0]; float bn = float.MaxValue;
        foreach (var p in portas) { float gente = 99; foreach (int id in Todos()) gente = Mathf.Min(gente, (Onde(id) - p).magnitude); float nota = Mathf.Max(0, 10 - gente) * 30 + Mathf.Abs(World.Walk(p, centro) - 16); if (nota < bn) { bn = nota; best = p; } }
        chPos = chSaida = best; chMax = chVida = ChefeVida; chLim = ChefeLimite; chTirou = 0; chT = 95; chYaw = 0; chQuem.Clear(); chPula.Clear(); chE = Ch.Anda; chPlug = null; chPath = null; chAlvo = centro; Procura(centro);
        Alert("O chefe Gordão entrou na " + World.Room[sala] + " e vai arrancar cabos! Acerte " + chMax + " golpes nele (tecla V)."); Everyone(() => { Sound(98, .5f, .5f); Sound(73, .8f, .5f); }); return true;
    }
    /// O cabo ligado mais perto de p, no mesmo andar.
    void Procura(Vector3 p) {
        chPlug = null; float best = float.MaxValue; foreach (var c in cables) { if (!c.done || chPula.Contains(c)) continue; foreach (var q in c.plugs) { if (!q.port) continue; var f = Frente(q.port.rack); float d = Flat(f, p) + Mathf.Abs(f.y - p.y) * 12; if (d < best) { best = d; chPlug = q; } } }
        if (best > 45) chPlug = null; chTempo = 0; chPath = null; chE = chPlug ? Ch.Anda : Ch.Embora; if (chPlug) chAlvo = Posto(chPlug.port.rack);
    }
    /// Um passo pesado na direção de to. Verdadeiro quando chegou.
    bool ChefeVai(Vector3 to, float perto, float dt) {
        var d = to - chPos; if (Mathf.Abs(d.y) < 1.2f) d.y = 0; if (d.magnitude <= perto) { chPath = null; return true; }
        chRota -= dt; if (chPath == null || chRota <= 0) { chPath = World.Path(chPos, to); chRota = 1.5f; chI = 1; } float go = 3.1f * dt;
        while (go > 0 && chI < chPath.Count) { var q = chPath[chI]; q.y = chPos.y; var e = q - chPos; float l = e.magnitude; if (l <= go) { chPos = q; go -= l; chI++; } else { chYaw = Mathf.MoveTowardsAngle(chYaw, Mathf.Atan2(e.x, e.z) * Mathf.Rad2Deg, 420 * dt); chPos += e / l * go; go = 0; } }
        if (Physics.Raycast(chPos + Vector3.up * .9f, Vector3.down, out var h, 2.5f, Player.Mask, QueryTriggerInteraction.Ignore)) chPos.y = h.point.y + .02f; return false;
    }
    void Arranca(Plug p) {
        var c = p.cable; var porta = p.port; if (!porta || !c.done) return; string nome = porta.Label; int sala = c.sector; bool foi = false; As(chefe, () => { foi = Detach(porta); Spill(); }); if (!foi) { chPula.Add(c); return; }
        chTirou++; var at = porta.transform.position; Everyone(() => { Sound(150, .18f, .35f); Say("O Gordão arrancou o cabo " + nome + " da " + World.Room[sala] + "."); });
    }
    /// Um golpe acertou o chefe. forca: quantos golpes vale.
    void FereChefe(int autor, Vector3 dir, int forca = 1) {
        if (!ChefeDePe) return; chQuem.Add(autor); chVida = Mathf.Max(0, chVida - forca); dir.y = 0; if (dir.sqrMagnitude > .01f) { var to = World.Clearing(chPos + dir.normalized * .25f); if ((to - chPos).magnitude < .9f && chE != Ch.Arranca) chPos = new Vector3(to.x, chPos.y, to.z); }
        if (chVida > 0) { int f = chVida; if (Tem(autor)) Para(autor, () => { Sound(130, .14f, .4f); Say(f == 1 ? "Falta só um golpe!" : "Acertou o Gordão. Faltam " + f + " golpes."); }); if (chE != Ch.Embora && chE != Ch.Tonto) { chE = Ch.Tonto; chAto = .55f; } return; }
        chE = Ch.Cai; chAto = 3; chYaw = Queda(); chIn = UnityEngine.Random.Range(420f, 660f); double v = ChefePay; string n = ""; foreach (int id in chQuem) if (Tem(id)) { crew[id].pts += 40; n += (n == "" ? "" : ", ") + NomeDe(id); } int t = chTirou;
        Everyone(() => { Earn(v, "Chefe Gordão derrubado"); Say(Online && n != "" ? "O chefe Gordão caiu! Quem bateu: " + n + "." : "O chefe Gordão caiu!" + (t == 0 ? " Nenhum cabo perdido." : "")); Sound(65, .6f, .5f); Sound(784, .15f); Sound(988, .2f); Sound(1175, .5f); }); Note("O chefe Gordão caiu. Cabos arrancados: " + t + "."); Changed();
    }
    bool PertoDoChefe(Vector3 p, float raio) { var d = p - chPos; float y = Mathf.Clamp(d.y, .2f, 3.3f * chAlto); d.y -= y; return d.magnitude < raio; }

    void TickChefe(float dt) {
        if (!Guest) { if (!Hosting) Blows(); Decide(dt); } else if (ChefeAqui) chAto -= dt; Desenha(dt);
    }
    void Decide(float dt) {
        if (!ChefeAqui) {
            if (test && !chefeNoTeste || data.won || Calmo) return; if ((chIn -= dt) > 0) return; if (Linked < ChefeDesde || ev != null || cables.Count - Linked < 12 || !ChamaChefe()) chIn = 20; return;
        }
        if (ev == null) evIn = Mathf.Max(evIn, 30); chAto -= dt; if (chE == Ch.Cai) { if (chAto <= 0) { chE = Ch.Fora; chPlug = null; } return; }
        // a kombi vale três golpes
        if (Motorista > 0 && kombiV > 1.5f && Time.time > chKombi && Kombi.I) { var p = Kombi.I.transform.InverseTransformPoint(chPos); if (Mathf.Abs(p.x) < 1.27f + .6f && Mathf.Abs(p.z) < 2.65f + .6f && Mathf.Abs(p.y) < 1.2f) { chKombi = Time.time + 2.5f; FereChefe(Motorista, kombiDir, 3); return; } }
        if ((chT -= dt) <= 0 && chE != Ch.Embora || chE != Ch.Embora && chTirou >= chLim) { chE = Ch.Embora; chTempo = 0; chPath = null; }
        switch (chE) {
            case Ch.Tonto: if (chAto <= 0) { chE = Ch.Anda; chTempo = 0; } break;
            case Ch.Anda:
                if (!chPlug || !chPlug.port || !chPlug.cable.done) { Procura(chPos); break; } chTempo += dt; if (chTempo > 25) { chPula.Add(chPlug.cable); Procura(chPos); break; }
                if (ChefeVai(chAlvo, .25f, dt)) { chE = Ch.Arranca; chAto = chPlug.cable.tied ? 6.5f : 3.4f; } break;
            case Ch.Arranca: {
                if (!chPlug || !chPlug.port || !chPlug.cable.done) { Procura(chPos); break; } var d = chPlug.port.transform.position - chPos; chYaw = Mathf.MoveTowardsAngle(chYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 420 * dt); if (chAto <= 0) { Arranca(chPlug); Procura(chPos); } break; }
            case Ch.Embora: chTempo += dt; if (ChefeVai(chSaida, .5f, dt) || chTempo > 14) { int t = chTirou; chE = Ch.Fora; chPlug = null; chIn = UnityEngine.Random.Range(420f, 660f); Alert("O chefe Gordão foi embora. Cabos arrancados: " + t + "."); } break;
        }
    }
    /// O boneco, igual em todos os computadores: anda, bate no rack, balança, cai de costas e pisca até sumir.
    void Desenha(float dt) {
        if (!ChefeAqui) { if (chefe) { Destroy(chefe.gameObject); chefe = null; } return; }
        if (!chefe) { chefe = Mate.Make(Mate.IdChefe, "Gordão", chPos); chefe.name = "Chefe Gordão"; chefe.transform.localScale = Vector3.one * ChefeTam; chAlto = 1; chVer = chPos; chGolpe = 0; }
        chefe.Pose(chPos, chYaw, chE == Ch.Tonto ? -22 : 0); chefe.queda = chE == Ch.Cai ? 84 : chE == Ch.Tonto ? 13 : 0;
        if (chE == Ch.Arranca) { if (chefe.Since > 1.55f) { chefe.Strike(false); chefe.Strike(true); chGolpe = Time.time + .5f; } if (chGolpe > 0 && Time.time > chGolpe) { chGolpe = 0; Perto2(110, .12f, .35f); } } else chefe.Strike(false);
        // abaixa para passar em porta e sala baixa
        var at = chefe.transform.position; float livre = 4; if (chE != Ch.Cai) foreach (float f in new[] { 0f, .8f, -.8f }) { var o = at + Vector3.up * 1.1f + chefe.transform.forward * f; if (f != 0 && Physics.Linecast(at + Vector3.up * 1.1f, o, Player.Mask, QueryTriggerInteraction.Ignore)) continue; if (Physics.Raycast(o, Vector3.up, out var h, 3, Player.Mask, QueryTriggerInteraction.Ignore)) livre = Mathf.Min(livre, h.distance + 1.1f); }
        chAlto = Mathf.MoveTowards(chAlto, Mathf.Clamp((livre - .06f) / (1.86f * ChefeTam), .58f, 1), dt * 2.2f); chefe.transform.localScale = new Vector3(ChefeTam, ChefeTam * chAlto, ChefeTam);
        var anda = at - chVer; chVer = at; anda.y = 0; if (anda.magnitude < 2) chPasso += anda.magnitude; if (chPasso > 1.35f) { chPasso = 0; Perto2(46, .16f, .5f); }
        bool some = chE == Ch.Cai && chAto < 1.1f && Mathf.Repeat(Time.time, .2f) < .1f; foreach (var r in chefe.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = some;
    }
    /// Som que só se ouve perto dele.
    void Perto2(float hz, float len, float vol) { float d = (player.transform.position - chPos).magnitude; if (d < 20) Sound(hz, len, vol * (1 - d / 20)); }

    // ---------- rede e tela ----------
    void PackChefe(BinaryWriter w) { w.Write((byte)chE); if (!ChefeAqui) return; W3(w, chPos); w.Write(chYaw); w.Write((byte)chVida); w.Write((byte)chMax); w.Write((byte)chTirou); w.Write((byte)chLim); w.Write((byte)Mathf.Clamp(chAto * 20, 0, 255)); }
    void ReadChefe(BinaryReader r) { int e = r.ReadByte(); if (e > (int)Ch.Embora) throw new InvalidDataException(); chE = (Ch)e; if (e == 0) return; chPos = R3(r); chYaw = F1(r); chVida = r.ReadByte(); chMax = Mathf.Max(1, r.ReadByte()); chTirou = r.ReadByte(); chLim = r.ReadByte(); chAto = r.ReadByte() / 20f; }
    void ChefeGuias() {
        if (!ChefeDePe || Paused) { chSeta = null; return; } var me = player.transform.position; var at = chefe ? chefe.transform.position : chPos; var red = World.Glow(new Color(2.6f, .25f, .1f)); var to = at - me; to.y = 0; if (to.sqrMagnitude > .01f) Mark(Arrow, at + Vector3.up * (1.95f * ChefeTam * chAlto + .35f + .12f * Mathf.Sin(Time.time * 5)), Quaternion.LookRotation(to) * Quaternion.Euler(90, 0, 0), Vector3.one * 1.1f, red);
        if ((at - me).magnitude < 5 || held.Count > 0 || carry > 0) { chSeta = null; return; } if (chSeta == null || Time.time > chSetaT) { chSetaT = Time.time + .5f; chSeta = World.Path(me, at); }
        float off = Time.time * 1.4f % 1.1f; for (int k = 0; k < chSeta.Count - 1; k++) { var d = chSeta[k + 1] - chSeta[k]; float L = d.magnitude; if (L < .4f) continue; var rot = Quaternion.LookRotation(d / L); for (float q = off + .6f; q < L; q += 1.1f) if (used < 120) Mark(Arrow, chSeta[k] + d / L * q, rot, Vector3.one * .42f, red); }
    }
    /// Barra de vida, no mesmo lugar do aviso de emergência: os dois nunca aparecem juntos.
    void ChefeCard() {
        if (!ChefeAqui || ev != null) return; var r = new Rect(W / 2 - 290, ShowFps && fps > 0 ? 160 : 118, 580, 96); Shade(r, .5f); Fill(r, Hx(0x7a1420), 10); Edge(r, Hx(0xffc92e), 3, 10); T(new Rect(r.x + 20, r.y + 5, 360, 36), "CHEFE GORDÃO", 28, Ama, TextAnchor.MiddleLeft, 2); T(new Rect(r.xMax - 270, r.y + 6, 250, 34), "Arrancou " + chTirou + " de " + chLim, 21, Color.white, TextAnchor.MiddleRight, 1);
        float w = (r.width - 40 - 3 * (chMax - 1)) / chMax; for (int i = 0; i < chMax; i++) Fill(new Rect(r.x + 20 + i * (w + 3), r.y + 43, w, 18), i < chVida ? Hx(0xff5a3c) : new Color(0, 0, 0, .45f), 3);
        T(new Rect(r.x + 20, r.y + 64, r.width - 40, 26), chE == Ch.Cai ? "No chão!" : chE == Ch.Embora ? "Está indo embora. Ainda dá tempo!" : chVida == 1 ? "Falta 1 golpe: chegue perto e aperte V" : "Faltam " + chVida + " golpes: chegue perto e aperte V", 21, Hx(0xffe3b8), TextAnchor.MiddleLeft, 0);
    }
    bool chefeNoTeste;
}
