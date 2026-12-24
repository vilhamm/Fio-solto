using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// "-fios": anda pelo galpão levando cabos e conta cada trecho que atravessar parede, rack ou móvel.
public partial class Game {
    int cutFrames, cutMost, seenFrames; readonly List<string> cutSay = new List<string>();
    void Watch(string what) { foreach (var c in cables) { if (!c.loose || c.tied) continue; seenFrames++; var l = new List<string>(); int n = c.Through(l); if (n == 0) continue; cutFrames++; cutMost = Mathf.Max(cutMost, n); if (cutSay.Count < 400) cutSay.Add(what + ": " + l[0] + " (" + n + ") quadro " + Time.frameCount); } }
    void Tally(string what, int most = 0) { Debug.Log("TESTE INFO " + what + ": " + cutFrames + " de " + seenFrames + " vezes, no máximo " + cutMost + " trechos"); var vistos = new HashSet<string>(); foreach (var w in cutSay) { string q = w.Substring(0, w.IndexOf(" trecho")); if (vistos.Add(q)) Debug.Log("   VAZOU " + w + ", " + cutSay.FindAll(x => x.StartsWith(q + " ")).Count + " quadros"); } Check(cutFrames <= most, what + (most > 0 ? ": no máximo " + most + " quadros com fio atravessando" : ": nenhum fio atravessa nada")); cutFrames = cutMost = seenFrames = 0; cutSay.Clear(); }
    IEnumerator Walk(Vector3 to, string what) {
        var way = World.Path(player.transform.position, to); for (int i = 1; i < way.Count; i++) { Vector3 g = way[i]; g.y = .05f; var a = player.transform.position; a.y = .05f; while ((g - a).sqrMagnitude > .01f) { a = Vector3.MoveTowards(a, g, 5 * Time.deltaTime); player.Teleport(a); if ((g - a).sqrMagnitude > .2f) player.LookAt(new Vector3(g.x, 1.5f, g.z)); yield return null; Watch(what); } }
    }
    IEnumerator Rest(float s, string what) { for (float t = 0; t < s; t += Time.deltaTime) { yield return null; if (what != null) Watch(what); } }
    IEnumerator WireTest() {
        yield return null; yield return null; Open(Screen2.None); Time.captureDeltaTime = .02f; foreach (var r in racks) r.broken = false; int part = Arg("-parte2") ? 2 : 1, slice = Arg("-b") ? 1 : Arg("-c") ? 2 : 0; var clock = System.Diagnostics.Stopwatch.StartNew();
        if (part == 1) {
            var used = new List<Cable>(); for (int s = 0; s < 8; s++) { var l = cables.FindAll(c => c.sector == s); used.Add(l[3]); used.Add(l[l.Count - 5]); }
            used = used.FindAll(c => used.IndexOf(c) % 3 == slice);
            foreach (var c in used) {
                for (int e = 0; e < 2; e++) { var q = c.plugs[e]; var from = c.End(e); if (e == 0) player.Teleport(new Vector3(from.x, .05f, from.z)); else yield return Walk(from, "buscar"); Take(q); yield return Walk(q.target.transform.position + q.target.rack.Out * 1.1f, "levar"); if (held.Contains(q)) TryConnect(q.target); else { Debug.Log("TESTE INFO escapou cabo " + c.id); Take(q); TryConnect(q.target); } Watch("ligar"); }
                yield return Rest(1, "assentar");
            }
            Check(used.TrueForAll(c => c.done), used.Count + " cabos ficaram ligados"); Tally("andar e ligar");
            yield return Rest(6, null); foreach (var c in used) Check(c.Asleep || c.Speed < .02f, "cabo " + c.id + " parou quieto: " + c.Speed.ToString("0.000")); Watch("quieto"); Tally("parados");
            // peso: 40 cabos acordados
            var sw = new System.Diagnostics.Stopwatch(); var many = cables.FindAll(c => c.sector == 2 && !c.done).GetRange(0, 40); foreach (var c in many) c.Fling(Vector3.back * 3); yield return Rest(.5f, null); sw.Start(); for (int i = 0; i < 20; i++) foreach (var c in many) { c.Wake(); c.SendMessage("FixedUpdate"); } sw.Stop(); Debug.Log("TESTE INFO peso de 40 cabos: " + (sw.Elapsed.TotalMilliseconds / 20).ToString("0.00") + " ms por passo");
        } else {
            // mão na cara da parede, dos dois lados e em vários ângulos
            var k = cables.Find(c => c.sector == 0); Take(k.plugs[0]); int bad = 0; foreach (float side in new[] { -1f, 1f }) for (int a = -60; a <= 60; a += 20) foreach (float up in new[] { .4f, 1.5f, 2.6f }) {
                float x = -4 + side * .4f; player.Teleport(new Vector3(x, .05f, -5)); player.LookAt(new Vector3(x - side * Mathf.Cos(a * Mathf.Deg2Rad), up, -5 + Mathf.Sin(a * Mathf.Deg2Rad))); yield return null; yield return null; if ((k.plugs[0].transform.position.x + 4) * side < .08f) bad++; }
            Check(bad == 0, "ponta na mão não entra na parede, falhas: " + bad);
            foreach (float side in new[] { -1f, 1f }) { player.Teleport(new Vector3(-4 + side * .4f, .05f, -5)); player.LookAt(new Vector3(-4, .3f, -5)); yield return null; if (!held.Contains(k.plugs[0])) Take(k.plugs[0]); yield return null; k.Stretch(); yield return null; Drop(); yield return Rest(1.5f, null); Check((k.plugs[0].transform.position.x + 4) * side > .05f, "ponta largada fica do lado de cá"); }
            cutFrames = seenFrames = 0; cutSay.Clear();
            // puxão de vários cabos de cada monte
            for (int h = 0; h < 22; h++) { var l = cables.FindAll(c => c.heap == h && !c.loose); for (int i = 0; i < 4 && i < l.Count; i++) l[i].Fling(Quaternion.Euler(0, h * 40 + i * 90, 0) * Vector3.forward * 5); } yield return Rest(3, "puxar"); Tally("puxar do monte");
            // progresso salvo e vizinhos: as duas pontas aparecem ligadas de uma vez
            foreach (var c in cables) if (c.id % 5 == 0) { Link(c); } yield return Rest(3, "carregar"); /* cabo curto demais para dar a volta na estante sobe por cima dela: uns décimos de segundo raspando a quina */ Tally("ligar de longe", 15); Watch("assentado"); Tally("ligados de longe e já assentados");
            // gerador em cima de cabo no chão
            var z = cables.Find(c => c.loose && !c.done && c.End(0).y < .2f); machines.Clear(); var at = z.Along(.5f); at.y = 0; Install(new Spot { kind = 1, at = at, yaw = 45, room = -1 }, 0); yield return Rest(2, null); Watch("gerador"); Tally("gerador girado sobre o cabo");
            // velcro
            int b2 = 0; foreach (var c in cables) if (c.done && c.id % 10 == 0) { c.TieUp(); c.Untie(); } yield return Rest(2, "soltar"); Tally("soltar o velcro"); foreach (var c in cables) if (c.done) { c.TieUp(); b2 += c.TiedThrough(); } Check(b2 == 0, "cabo na calha não atravessa parede: " + b2);
        }
        Debug.Log("TESTE FIM: " + failed + " falhas, " + clock.Elapsed.TotalSeconds.ToString("0") + " s"); Application.Quit(failed);
    }
    IEnumerator WirePhotos() {
        yield return null; yield return null; Open(Screen2.None); Time.captureDeltaTime = .02f; foreach (var r in racks) r.broken = false; var cam = player.cam; var l = cables.FindAll(c => c.heap == cables.Find(x => x.sector == 0).heap); l.AddRange(cables.FindAll(c => c.sector == 0 && !l.Contains(c))); var k = l[3]; cam.enabled = false;
        // cabo passando pela porta da sala e dobrando na quina, visto da avenida
        player.Teleport(k.End(0) + Vector3.up * .05f); Take(k.plugs[0]); var a = World.RoomAt(0); yield return Walk(new Vector3(a.x + 1, 0, a.z + 15), "foto"); yield return Walk(new Vector3(a.x + 6, 0, a.z + 15), "foto"); player.LookAt(new Vector3(a.x + 2, .3f, a.z + 12.8f)); yield return Rest(1, null); cam.enabled = true; toastT = 0; yield return Shot("f1-quina");
        cam.enabled = false; yield return Walk(new Vector3(a.x + 5.2f, 0, a.z + 13.45f), "foto"); player.LookAt(new Vector3(a.x + 5.2f, 1.5f, a.z + 12)); yield return Rest(1, null); cam.enabled = true; yield return Shot("f2-cara-na-parede"); cam.enabled = false; Drop();
        for (int i = 4; i < 18; i++) Link(l[i]); toastT = popT = 0; yield return Rest(6, null); var o = l[5].plugs[0].port; var f = o.transform.position + o.rack.Out * 2.2f; player.Teleport(new Vector3(f.x, .05f, f.z - 1.5f)); player.LookAt(o.transform.position + Vector3.down * .4f); cam.enabled = true; toastT = popT = 0; yield return Shot("f3-ligados");
        cam.enabled = false; for (int i = 0; i < 3; i++) l[18 + i].Fling(Vector3.left * 6); yield return Rest(4, null); player.Teleport(new Vector3(a.x - 1, .05f, a.z + .6f)); player.LookAt(new Vector3(a.x - 5.5f, .3f, a.z + 3)); cam.enabled = true; toastT = popT = 0; yield return Shot("f4-monte-na-parede"); Debug.Log("TESTE FIM: fotos cabos"); Application.Quit(0);
    }
}
