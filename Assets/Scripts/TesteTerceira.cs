using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Terceira pessoa: mesma mira, câmera do lado de dentro e boneco só daqui. "-fotos -terceira" tira as fotos.
public partial class Game {
    IEnumerator ThirdTest(List<(Interactable i, Vector3 from)> list) {
        int n0 = mates.Count; Look(1, -16, new Vector3(0, 1.8f, -8)); Swap3(); yield return new WaitForSeconds(.6f); Check(player.Third && player.me && player.me.gameObject.activeSelf && !player.hand.gameObject.activeInHierarchy, "B mostra o boneco e guarda a mão da primeira pessoa"); Check(Psx.Seen, "sozinho, o próprio boneco também é desenhado"); Check(mates.Count == n0 && !mates.Contains(player.me), "o próprio boneco não conta como visita");
        int hit = 0, tot = 0, blocked = 0; foreach (var (i, from) in list) {
            if (!i.Ready) continue; tot++; yield return AimAt(i, from); for (int k = 1; k < 8 && (i is Plug || i is Port) && player.target != i && from.x > World.HX; k++) yield return AimAt(i, i.transform.position + Quaternion.Euler(0, i is Port ? (k % 2 * 2 - 1) * k * 4 : k * 45, 0) * (from - i.transform.position)); if (player.target == i || (i is Dust && (player.target is Port || player.target is RackDoor))) hit++; else Debug.Log("MIRA3: " + i.GetType().Name + " " + i.transform.position + " -> " + (player.target ? player.target.GetType().Name + " " + player.target.transform.position : "nada") + " de " + from);
            var c = player.cam.transform.position; var h = player.transform.position + Vector3.up * 1.62f; if (Physics.CheckSphere(c, .1f, Player.Mask, QueryTriggerInteraction.Ignore) || c.y < .05f) blocked++; foreach (var b in World.solids) if (b.Contains(c)) { blocked++; break; }
        }
        Check(hit == tot, "terceira pessoa: mira alcança " + hit + " de " + tot); Check(blocked == 0, "câmera nunca entra em parede: " + blocked);
        var old = nick; nick = "Victor"; yield return null; yield return null; Check(player.me.nick == "Victor" && player.me.look.psx, "o boneco segue o nome"); nick = old; Strike(); yield return null; Check(player.me.Striking, "o susto aparece no próprio boneco"); strikeT = -9;
        Swap3(); yield return null; Check(!player.me.gameObject.activeSelf && player.hand.gameObject.activeInHierarchy && (player.cam.transform.position - player.eye.position).sqrMagnitude < 1e-6f, "B de novo volta para os olhos");
    }
    /// Ninguém atravessa ninguém, nem correndo com o jogo a 5 quadros por segundo; e o encontrão só pega de perto e de frente.
    IEnumerator BumpTest() {
        var c = new Vector3(1, .05f, -15); var m = Mate.Make(3, "Beto", c); mates.Add(m); m.Pose(c, 0, 0); m.Strike(false); float Gap() { var d = player.transform.position - m.transform.position; d.y = 0; return d.magnitude; }
        foreach (float step in new[] { .05f, 1.1f }) foreach (float off in new[] { 0, .2f }) {
            Look(1 + off, -17, c); yield return null; float near = 9; for (float t = 0; t < 2.6f; t += step) { player.Walk(new Vector3(0, -.01f, step)); near = Mathf.Min(near, Gap()); }
            float z = player.transform.position.z; Check(near > .56f && (off == 0 ? z < -15.5f : z > -15), (off == 0 ? "de frente para" : "de raspão contorna") + ", passo de " + step + " m, chegou a " + near.ToString("0.00") + " m");
        }
        player.Teleport(c); yield return new WaitForSeconds(.8f); Check(Gap() > .5f, "dois no mesmo lugar se afastam: " + Gap().ToString("0.00") + " m"); m.Pose(c + Vector3.up * 3, 0, 0); m.transform.position = m.goal; Look(1, -16, c); for (int i = 0; i < 20; i++) player.Walk(Vector3.forward * .1f); Check(player.transform.position.z > -14.2f, "passa por baixo de quem está no andaime");
        mates.Remove(m); DestroyImmediate(m.gameObject); Look(1, -16, c); yield return null; var p0 = player.transform.position; player.Knock(Vector3.back * .9f); yield return new WaitForSeconds(1.2f); float went = p0.z - player.transform.position.z; Check(went > .8f && went < 1, "o empurrão anda " + went.ToString("0.00") + " m");
        Open(Screen2.Shop); p0 = player.transform.position; player.Knock(Vector3.back * .9f); yield return new WaitForSeconds(1.2f); Check((p0 - player.transform.position).magnitude > .7f, "empurra também quem está num menu"); Open(Screen2.None);
        Check(Reaches(c, 0, c + Vector3.forward * 1.3f) && !Reaches(c, 0, c + Vector3.forward * 1.7f) && !Reaches(c, 180, c + Vector3.forward) && !Reaches(c, 0, c + Vector3.forward + Vector3.up * 2), "o encontrão pega de perto, de frente e na mesma altura");
        var r = racks[0]; var f = r.transform.position + r.Out * .7f; var b = r.transform.position - r.Out * .7f; f.y = b.y = .05f; Check(!Reaches(f, Quaternion.LookRotation(-r.Out).eulerAngles.y, b), "não atravessa rack");
    }
    /// Pegar uma ponta que ainda está sendo puxada não pode derrubar o cabo na hora; esticar de verdade derruba.
    IEnumerator SlipTest() {
        var c = cables.Find(x => !x.done && x.knots == 0 && sectors[x.sector].open && !x.plugs[0].Pinned && !x.plugs[1].Pinned && !x.plugs[0].target.rack.broken && !x.plugs[0].target.plug); DropAll(); var a = c.plugs[0]; var b = c.plugs[1]; Take(a); TryConnect(a.target); float most = c.length * 1.02f + .7f; var o = a.port.transform.position; float Far() => Vector3.Distance(c.End(0), c.End(1));
        void At(float d) { player.Teleport(new Vector3(o.x, .05f, o.z) + a.port.rack.Out * d); Physics.SyncTransforms(); } At(2); Take(b); yield return new WaitForSeconds(.3f); Check(held.Contains(b), "ponta na mão perto da porta");
        At(most + .5f); yield return null; yield return null; float far = Far(); At(2); yield return new WaitForSeconds(.3f); Check(far > most && far < most * 1.2f && held.Contains(b), "esticou " + far.ToString("0.0") + " m por um instante e o cabo ficou na mão (limite " + most.ToString("0.0") + ")");
        At(most + .5f); yield return new WaitForSeconds(.9f); Check(held.Count == 0 && !b.held && toast.Contains("escapou"), "continuou esticado e escapou"); At(2); yield return null; Take(b); At(most * 1.5f); yield return null; yield return null; yield return null; Check(held.Count == 0, "esticou demais e escapou na hora"); Detach(a.port); DropAll(); a.used = false; flowS = flowT = 0; Recount();
    }
    IEnumerator ThirdShots() {
        yield return null; yield return null; yield return null; yield return Shot("k0-menu"); nick = Arg("-nikinho") ? "Nikinho" : Arg("-biassi") ? "Biassi" : Arg("-willian") ? "Willian" : Arg("-trevisol") ? "Trevisol" : Arg("-cattani") ? "Cattani" : Arg("-biel") ? "Biel" : Arg("-gordao") ? "Gordao" : "Victor"; foreach (var r in racks) r.broken = false; int n = 0; foreach (var c in cables) if (c.sector < 2 && n++ < 60) Link(c); Give(U.Jato); Give(U.Feira); Give(U.Bike); Give(U.Andaime); Give(U.Cinto); Give(U.Pregador); Changed(); Open(Screen2.None); player.SetThird(true);
        IEnumerator S(string s) { yield return new WaitForSeconds(1); toastT = popT = 0; yield return Shot(s); }
        Look(1, -18, new Vector3(0, 1.8f, -8)); yield return S("k1-patio"); var a = World.RoomAt(0); var k = racks[0]; var p = k.transform.position + k.Out * 1.3f; Look(p.x, p.z, k.transform.position + Vector3.up * 1.3f); yield return S("k2-rack");
        { int m = 0; foreach (var c in cables) if (!c.done && c.sector == 2 && m++ < 2) Take(c.plugs[0]); } Look(a.x + 1.4f, a.z + 1.2f, a + new Vector3(-.3f, 1.2f, 5)); yield return S("k3-cabos"); DropAll(); tool = 2; yield return S("k4-jato"); tool = 0;
        Look(1, -16, new Vector3(1, 1.2f, -20)); carry = 2; yield return S("k5-carga"); carry = 0; HideGhost(); int q = 5; foreach (var v in FindObjectsByType<Vehicle>(FindObjectsSortMode.None)) { v.Use(); Look(1, -17, new Vector3(0, 1.4f, -8)); q++; yield return S("k" + q + "-" + v.kind); player.Leave(); }
        nick = "Beto"; Look(1, -18, new Vector3(0, 1.8f, -8)); Strike(); yield return S("k9-beto"); Debug.Log("TESTE FIM: terceira pessoa"); Application.Quit();
    }
}
