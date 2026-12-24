using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// Os monstros: ficam escondidos, imóveis, e dão um susto em quem chega perto demais. Não tiram nada de ninguém.
/// O dono da sala escolhe onde e quando; os outros recebem o estado junto com as posições.
public partial class Game {
    public const float SustoPerto = 2.5f, SustoDura = 1.15f; const int Vagas = 3; enum Mo { Nada, Espreita, Susto }
    class Vaga { public Mo e; public int tipo, alvo; public byte vez, visto; public float yaw, vida, olhado, t, alto = 1; public Vector3 pos, ini; public Monstro m; } readonly Vaga[] vagas = { new Vaga(), new Vaga(), new Vaga() };
    bool monstroNoTeste; float moIn = 80; int moUltimo = -1; readonly Dictionary<int, float> moFolga = new Dictionary<int, float>(); int MonstrosMax => mates.Count > 2 ? 3 : 2;

    void ResetMonstros() { foreach (var v in vagas) { v.e = Mo.Nada; if (v.m) Destroy(v.m.gameObject); v.m = null; v.visto = v.vez; } moIn = UnityEngine.Random.Range(70f, 130f); moFolga.Clear(); SoltaSusto(); }
    static bool Livre(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Player.Mask, QueryTriggerInteraction.Ignore);
    static readonly Vector3 Peito = Vector3.up * 1.25f, Olhos = Vector3.up * 1.6f;
    /// Alguém consegue ver este lugar agora? Atrás da névoa não conta.
    bool AVista(Vector3 p, bool olhando) {
        foreach (int id in Todos()) { var o = Onde(id); float d = (o - p).magnitude; if (d > 20 || !olhando && d < 5) { if (d < 5) return true; continue; } if (olhando) { float y = id == MyId ? player.DrawYaw : Amigo(id).yaw; var f = p - o; f.y = 0; if (Vector3.Dot(Quaternion.Euler(0, y, 0) * Vector3.forward, f.normalized) < .45f) continue; } if (Livre(o + Olhos, p + Peito) || Livre(o + Olhos, p + Vector3.up * .5f)) return true; } return false;
    }
    /// Um canto escuro perto de alguém: fora da vista, com parede ou rack encostado e um lado aberto para dar o bote.
    bool Esconderijo(out Vector3 best, out float yaw) {
        best = default; yaw = 0; float bn = 2.4f; var ids = new List<int>(Todos()); var o = Onde(ids[UnityEngine.Random.Range(0, ids.Count)]);
        for (int i = 0; i < 46; i++) {
            float a = UnityEngine.Random.value * 6.2832f, r = Mathf.Lerp(6.5f, 19, UnityEngine.Random.value); var p = World.Clearing(o + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r)); if (Mathf.Abs(p.y - o.y) > 1.2f) continue; bool ruim = false; foreach (int id in ids) ruim |= (Onde(id) - p).magnitude < 6; foreach (var v in vagas) ruim |= v.e != Mo.Nada && (v.pos - p).magnitude < 9; if (ruim) continue;
            int s = RoomIn(p); if (s >= 0 && !sectors[s].open) continue; if (Physics.CheckCapsule(p + Vector3.up * .5f, p + Vector3.up * 1.5f, .30f, Player.Mask, QueryTriggerInteraction.Ignore)) continue;
            int perto = 0; float longe = 0; var abre = Vector3.zero; for (int k = 0; k < 12; k++) { var d = Quaternion.Euler(0, k * 30, 0) * Vector3.forward; float l = Physics.Raycast(p + Peito, d, out var h, 5, Player.Mask, QueryTriggerInteraction.Ignore) ? h.distance : 5; if (l < 1.5f) perto++; abre += d * l; longe = Mathf.Max(longe, l); } if (perto < 3 || perto > 9 || longe < 2.2f) continue;
            float nota = Mathf.Min(perto, 7) * .7f + UnityEngine.Random.value * 1.6f - Mathf.Abs(r - 10) * .08f; if (nota <= bn || AVista(p, false) || World.Walk(p, o) > 34) continue; bn = nota; best = p; yaw = Mathf.Atan2(abre.x, abre.z) * Mathf.Rad2Deg;
        }
        return bn > 2.4f;
    }
    static float Teto(Vector3 p) => Physics.Raycast(p + Vector3.up * .9f, Vector3.up, out var h, 3, Player.Mask, QueryTriggerInteraction.Ignore) ? h.distance + .9f : 4;
    bool Surge(Vaga v, int tipo = -1) {
        if (!Esconderijo(out var p, out float y)) return false; if (tipo < 0) do tipo = UnityEngine.Random.Range(0, Monstro.Tipos); while (tipo == moUltimo); moUltimo = tipo; Poe(v, tipo, p, y); return true;
    }
    void Poe(Vaga v, int tipo, Vector3 p, float y) { v.e = Mo.Espreita; v.tipo = tipo; v.pos = p; v.yaw = y; v.vida = UnityEngine.Random.Range(150f, 240f); v.olhado = 0; v.t = 0; }

    void TickMonstros(float dt) {
        if (!Guest) Assombra(dt); foreach (var v in vagas) Mostra(v, dt); TickSusto(dt);
    }
    void Assombra(float dt) {
        if (test && !monstroNoTeste || data.won) return; int n = 0; foreach (var v in vagas) if (v.e != Mo.Nada) n++;
        if ((moIn -= dt) <= 0) { if (n >= MonstrosMax) moIn = 20; else foreach (var v in vagas) if (v.e == Mo.Nada) { moIn = Surge(v) ? UnityEngine.Random.Range(80f, 170f) : 4; break; } }
        foreach (var v in vagas) {
            if (v.e == Mo.Nada) continue; if (v.e == Mo.Susto) { if ((v.t -= dt) <= 0) { v.e = Mo.Nada; moIn = Mathf.Max(moIn, UnityEngine.Random.Range(50f, 110f)); } continue; }
            v.vida -= dt; bool vendo = false; if ((v.t -= dt) <= 0) { v.t = .25f; vendo = AVista(v.pos, true); if (vendo) v.olhado += .25f; else if (v.vida <= 0) { v.e = Mo.Nada; continue; } else if (v.olhado > 5) { if (Esconderijo(out var p, out float y)) { v.pos = p; v.yaw = y; } v.olhado = 0; } }
            foreach (int id in Todos()) { var o = Onde(id); if (moFolga.TryGetValue(id, out float f) && Time.time < f || ModoDe(id) != 0 || Mathf.Abs(o.y - v.pos.y) > 1.2f || Flat(o, v.pos) > SustoPerto || id == MyId && Paused || !Livre(o + Peito, v.pos + Peito)) continue; v.e = Mo.Susto; v.alvo = id; v.t = SustoDura + .25f; v.vez++; moFolga[id] = Time.time + 45; break; }
        }
    }
    void Mostra(Vaga v, float dt) {
        if (v.e == Mo.Nada) { if (v.m) Destroy(v.m.gameObject); v.m = null; v.visto = v.vez; return; }
        if (v.m && v.m.tipo != v.tipo) { Destroy(v.m.gameObject); v.m = null; } if (!v.m) { v.m = Monstro.Faz(v.tipo, null); v.m.Respira(Bafo()); v.ini = Vector3.one * 999; }
        if ((v.ini - v.pos).sqrMagnitude > .01f) { v.ini = v.pos; v.m.transform.SetPositionAndRotation(v.pos, Quaternion.Euler(0, v.yaw, 0)); v.alto = Mathf.Clamp((Teto(v.pos) - .05f) / Monstro.Altura[v.tipo], .6f, 1); v.m.transform.localScale = new Vector3(1, v.alto, 1); }
        var cam = player.cam.transform.position; if (v.e == Mo.Espreita) { v.visto = v.vez; float d = (cam - v.pos).magnitude, olho = Mathf.Repeat(Time.time + v.tipo * 1.7f, 6.3f) < .16f ? 0 : 1; v.m.Espreita(cam, dt); v.m.Luz(v.tipo == 2 ? .30f : .42f, olho * Mathf.Lerp(.9f, .35f, Mathf.InverseLerp(3, 10, d))); return; }
        if (v.visto != v.vez) { v.visto = v.vez; if (v.alvo == MyId) Assusta(v.tipo); else { float d = (cam - v.pos).magnitude; if (d < 28) audioSrc.PlayOneShot(Grito(v.tipo), .55f * (1 - d / 28)); } v.t = Guest ? SustoDura : v.t; }
        bool meu = v.alvo == MyId && susto; if (v.m.gameObject.activeSelf == meu) v.m.gameObject.SetActive(!meu); if (meu) return; // quem assiste vê o bote no outro
        var to = Tem(v.alvo) ? Onde(v.alvo) : v.pos; to.y = v.pos.y; var dir = to - v.pos; if (dir.magnitude > .8f) { var at = Vector3.MoveTowards(v.m.transform.position, to - dir.normalized * .75f, dt * 9); v.m.transform.position = at; } if (dir.sqrMagnitude > .01f) v.m.transform.rotation = Quaternion.LookRotation(dir); v.m.Luz(.9f, 1.4f); v.m.Bote(1, .5f);
    }

    // ---------- o susto em quem chegou perto ----------
    Monstro susto; Light sustoLuz; float sustoT = -1;
    void Assusta(int tipo) {
        audioSrc.PlayOneShot(Grito(tipo), .85f); if (screen != Screen2.None && screen != Screen2.Chat) return; SoltaSusto(); if (player.Dancing) player.StopDance(); Sopra(1.7f); sustoT = 0; susto = Monstro.Faz(tipo, player.cam.transform); susto.name = "Susto"; susto.Luz(1.15f, 1.6f);
        sustoLuz = new GameObject("Luz do susto").AddComponent<Light>(); sustoLuz.transform.SetParent(player.cam.transform, false); sustoLuz.transform.localPosition = new Vector3(.25f, -.45f, 0); sustoLuz.type = LightType.Point; sustoLuz.range = 2.6f; sustoLuz.intensity = 3.2f; sustoLuz.color = tipo == 1 ? new Color(1, .55f, .45f) : new Color(.85f, .92f, 1); sustoLuz.shadows = LightShadows.None; Psx.Lights(player.cam.transform.position, 12, true); Avanca();
    }
    void SoltaSusto() { if (susto) Destroy(susto.gameObject); if (sustoLuz) Destroy(sustoLuz.gameObject); susto = null; sustoLuz = null; sustoT = -1; Psx.Aperto = 0; }
    /// Vem do fundo até colar no rosto, treme, e some no escuro.
    void Avanca() {
        float k = 1 - Mathf.Pow(1 - Mathf.Clamp01(sustoT / .17f), 2), max = 3, tr = sustoT < .8f ? 1 : .4f; var c = player.cam.transform; if (Physics.Raycast(c.position, c.forward, out var h, 3, Player.Mask, QueryTriggerInteraction.Ignore)) max = Mathf.Max(.42f, h.distance - .12f);
        float perto = susto.tipo == 1 ? .46f : .41f, d = Mathf.Min(max, Mathf.Lerp(1.9f, perto, k) - .05f * Mathf.Clamp01(sustoT - .2f)); var rosto = susto.cabeca.localPosition + new Vector3(0, .13f, 0); var j = UnityEngine.Random.insideUnitSphere * (.016f * tr * k); susto.Bote(Mathf.Clamp01(sustoT / .13f), tr * .6f); susto.transform.localRotation = Quaternion.Euler(0, 180, 0); susto.transform.localPosition = new Vector3(0, -rosto.y, d + rosto.z) + j;
    }
    void TickSusto(float dt) {
        if (sustoT < 0) { Psx.Aperto = Mathf.MoveTowards(Psx.Aperto, 0, dt * .7f); return; } sustoT += dt; if (sustoT > SustoDura || !susto) { SoltaSusto(); Psx.Aperto = 1; return; } Psx.Aperto = Mathf.MoveTowards(Psx.Aperto, 1, dt * 8); Avanca();
    }

    // ---------- sons próprios ----------
    AudioClip Clipe(string n, float seg, Func<float, float, System.Random, float> f) { if (clips.TryGetValue(n, out var c)) return c; int q = (int)(44100 * seg); var d = new float[q]; var r = new System.Random(5); for (int i = 0; i < q; i++) d[i] = Mathf.Clamp(f(i / 44100f, i / (float)q, r), -.85f, .85f); c = AudioClip.Create(n, q, 1, 44100, false); c.SetData(d, 0); return clips[n] = c; }
    /// Inspira e solta o ar, devagar.
    AudioClip Bafo() { float y = 0, z = 0; return Clipe("bafo", 4.2f, (t, k, r) => { float a = k < .36f ? Mathf.Sin(k / .36f * 3.1416f) * .5f : k > .44f && k < .92f ? Mathf.Sin(Mathf.Pow((k - .44f) / .48f, .6f) * 3.1416f) : 0; y += ((float)r.NextDouble() * 2 - 1 - y) * (k < .4f ? .20f : .11f); z += (y - z) * .5f; return a * (z * 2.4f + Mathf.Sin(6.2832f * 58 * t) * .05f * (1 + Mathf.Sin(6.2832f * 23 * t))); }); }
    /// Berro rasgado, um para cada monstro.
    AudioClip Grito(int tipo) {
        float f0 = tipo == 0 ? 620 : tipo == 1 ? 340 : 1050, a = 0, b = 0, y = 0; return Clipe("grito" + tipo, 1.35f, (t, k, r) => { float w = f0 * (1.25f - .55f * k + .06f * Mathf.Sin(6.2832f * 27 * t) + .03f * Mathf.Sin(6.2832f * 61 * t)), n = (float)r.NextDouble() * 2 - 1; a += w / 44100; b += w * 1.414f / 44100; y += (n - y) * .55f; float serra = (a % 1 * 2 - 1) * .55f + (b % 1 * 2 - 1) * .45f + y * (tipo == 1 ? 1.1f : .7f) + Mathf.Sin(6.2832f * 52 * t) * .5f; if (tipo == 1 && Mathf.Repeat(t, .09f) < .02f) serra *= .15f; float e = Mathf.Min(1, t / .008f) * Mathf.Pow(1 - k, .7f); return (float)Math.Tanh(serra * 1.7f) * .62f * e; });
    }

    // ---------- rede ----------
    void PackMonstros(BinaryWriter w) { foreach (var v in vagas) { w.Write((byte)((int)v.e | v.tipo << 4)); if (v.e == Mo.Nada) continue; W3(w, v.pos); w.Write(v.yaw); w.Write((byte)v.alvo); w.Write(v.vez); } }
    void ReadMonstros(BinaryReader r) { foreach (var v in vagas) { int k = r.ReadByte(), t = k >> 4; k &= 15; if (k > 2 || t >= Monstro.Tipos) throw new InvalidDataException("monstro"); v.e = (Mo)k; v.tipo = t; if (k == 0) continue; v.pos = R3(r); v.yaw = F1(r); v.alvo = r.ReadByte(); v.vez = r.ReadByte(); } }
}
