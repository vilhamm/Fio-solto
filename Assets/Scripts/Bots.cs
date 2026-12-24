using System.Collections.Generic;
using UnityEngine;

/// Braço de encaixe: corre no trilho do teto e liga as pontas que o teleférico deixou esperando.
public class Arm : MonoBehaviour {
    Transform car, pole, claw, rope; int baixo = -1; float carY = World.RailY; Plug job; int phase; float wait; Vector3 at; public Vector3 At => at; public Plug Load => phase == 1 ? job : null;
    public static readonly float[] Speed = { 0, 3.4f, 4.6f, 6, 7.5f };
    public void Build(Material pm, Material py, Material pk) {
        car = World.Part(transform, Geo.Box(new Vector3(.5f, .2f, .36f), .03f), Vector3.zero, py); pole = World.Part(transform, Geo.Cyl(.035f, 1), Vector3.zero, pm);
        claw = World.Part(transform, Geo.Box(new Vector3(.16f, .1f, .16f), .02f), Vector3.zero, pk); foreach (int s in new[] { -1, 1 }) World.Part(claw, Geo.Box(new Vector3(.03f, .14f, .05f), .008f), new Vector3(s * .06f, -.1f, 0), pm); World.Part(claw, Geo.Box(new Vector3(.1f, .02f, .02f), .004f), new Vector3(0, .02f, -.085f), World.Plain(Color.black, .5f, new Color(.2f, 2.4f, 1.2f)));
        rope = World.Part(transform, Geo.Cyl(.018f, 1), Vector3.zero, pm); at = Home; Place();
    }
    static Vector3 Home => new Vector3(0, World.RailY - .5f, World.Street);
    /// Embaixo das salas 15 e 16 o carrinho corre rente à laje; no resto, no trilho do teto.
    void Place() { bool low = at.y < 3.95f && World.SobLaje(at) >= 0; float hi = low ? 4.2f : World.HY; carY = Mathf.Max(at.y + .3f, Mathf.MoveTowards(carY, low ? 4.05f : World.ArmTop(at) + .5f, 8 * Time.deltaTime)); if (low) carY = Mathf.Min(carY, 4.05f); rope.position = new Vector3(at.x, (carY + hi) / 2, at.z); rope.localScale = new Vector3(1, hi - carY, 1); car.position = new Vector3(at.x, carY, at.z); claw.position = at; float h = Mathf.Max(.05f, carY - at.y); pole.position = new Vector3(at.x, at.y + h / 2, at.z); pole.localScale = new Vector3(1, h, 1); }
    bool Fits(Plug p) => p && p.parked && !p.port && !p.held && !p.target.rack.broken;
    /// Vai por cima dos racks: sobe, anda e desce.
    bool Go(Vector3 to, float step) {
        int q = World.SobLaje(to); if (q == baixo) return Fly(to, step); var g = World.GanchoAt(baixo >= 0 ? baixo : q); g.y = 3.75f; if (Fly(g, step)) baixo = baixo >= 0 ? -1 : q; return false; // sala com laje: entra e sai por cima da porta
    }
    bool Fly(Vector3 to, float step) {
        bool there = Mathf.Abs(at.x - to.x) + Mathf.Abs(at.z - to.z) < .02f; float top = baixo >= 0 ? 3.75f : World.ArmTop(at); if (there) { at = Vector3.MoveTowards(at, to, step); return (at - to).sqrMagnitude < .0004f; }
        if (Mathf.Abs(at.y - top) > .02f) { at.y = Mathf.MoveTowards(at.y, top, step); return false; } var mid = new Vector3(to.x, at.y, to.z); if (baixo < 0) mid = World.Via(at, mid); at = Vector3.MoveTowards(at, mid, step); if (baixo < 0) at.y = World.ArmTop(at); return false;
    }
    void Update() {
        int lv = Game.I.Lv(U.Zeca); bool on = lv > 0; foreach (var r in new[] { car, pole, claw, rope }) if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on); if (!on || Game.I.Frozen || Game.I.Folga) return; if (Game.I.Guest) { at = Vector3.Lerp(at, Game.I.armAt, 1 - Mathf.Exp(-Time.deltaTime * 14)); Place(); return; }
        float dt = Time.deltaTime; if (wait > 0) { wait -= dt; return; }
        if (!job) { foreach (var c in Game.I.cables) { if (!c.loose || c.done) continue; foreach (var p in c.plugs) if (Fits(p) && (!job || (p.transform.position - at).sqrMagnitude < (job.transform.position - at).sqrMagnitude)) job = p; } phase = 0; }
        if (!job) { Go(Home, Speed[lv] * dt); Place(); return; }
        if (phase == 0 && !Fits(job) || phase == 1 && job.held) { job = null; return; }
        var port = job.target.transform; var goal = phase == 0 ? job.transform.position + Vector3.up * .16f : port.position - port.forward * .3f + Vector3.up * .14f;
        bool done = Go(goal, Speed[lv] * dt * (lv > 2 ? 1.6f : 1.2f)); if (phase == 1) job.cable.Pin(job.end, at + Vector3.down * .16f);
        if (done) { if (phase == 0) { phase = 1; job.parked = false; job.riding = true; wait = .2f; } else { var p = job; job = null; p.riding = false; wait = .25f; Game.I.Everyone(() => Game.I.RobotConnect(p)); } }
        Place();
    }
}

/// Faxineiro: disco de piso que procura a pior sujeira e limpa sozinho.
public class Sweeper : MonoBehaviour {
    Transform body, brush; Dust job; List<Vector3> path; int i; float age, look; Dust skip; public Dust Job => job; static readonly Vector3 Home = new Vector3(8.4f, 0, -21.4f);
    public void Build(Material pm, Material py, Material pk) {
        body = World.Part(transform, Geo.Lathe(28, 0, .03f, .3f, .03f, .32f, .06f, .32f, .16f, .28f, .2f, .1f, .22f, 0, .22f), Vector3.zero, py); World.Part(body, Geo.Cyl(.09f, .05f), new Vector3(0, .24f, 0), pk); World.Part(body, Geo.Box(new Vector3(.2f, .02f, .02f), .004f), new Vector3(0, .13f, .315f), World.Plain(Color.black, .5f, new Color(.3f, 1.8f, 2.4f))); brush = World.Part(body, Geo.Box(new Vector3(.7f, .03f, .05f), .008f), new Vector3(0, .03f, 0), pk); World.Part(body, Geo.Cyl(.02f, 1.3f), new Vector3(0, .85f, -.05f), pm); World.Part(body, Geo.Lathe(12, 0, -.35f, .1f, -.33f, .1f, .33f, 0, .35f), new Vector3(0, 1.4f, .12f), pk);
        transform.position = Home;
    }
    void Update() {
        int lv = Game.I.Lv(U.Rodolfo); bool on = lv > 0; if (body.gameObject.activeSelf != on) body.gameObject.SetActive(on); if (!on || Game.I.Frozen || Game.I.Folga) return; if (Game.I.Guest) { brush.Rotate(0, Time.deltaTime * 400, 0); float f = 1 - Mathf.Exp(-Time.deltaTime * 14); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, Game.I.sweepAt, f), Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, Game.I.sweepYaw, 0), f)); return; } float dt = Time.deltaTime; brush.Rotate(0, dt * 400, 0);
        if (job && job.amount <= .15f) { job = null; path = null; } // alguém limpou antes
        if (!job && (look -= dt) <= 0) {
            look = .5f; float best = .22f; foreach (var d in Game.I.dust) { if (d == skip || (d.rack ? !Game.I.sectors[d.rack.sector].open : d.transform.position.x > World.HX && !Portao.Aberto)) continue; if (d.amount < .25f) continue; float v = d.amount + .5f - Vector3.Distance(d.transform.position, transform.position) * .006f; if (v > best) { best = v; job = d; } }
            if (job) { age = 0; i = 1; path = World.Path(transform.position, job.rack ? job.rack.transform.TransformPoint(-.45f, 0, -.8f) : job.transform.position); }
        }
        if (!job && (path == null || i >= path.Count)) { // nada sujo: ronda as salas abertas em vez de ficar parado
            var go = Game.I.sectors.FindAll(s => s.open && (s.index < 8 || Portao.Aberto)); if (go.Count == 0) return; i = 1; path = World.Path(transform.position, World.Volta(go[Random.Range(0, go.Count)].index));
        }
        if (i < path.Count) { var t = path[i]; t.y = Mathf.Max(0, t.y - .06f); var d = t - transform.position; float step = (1.3f + .7f * lv) * dt * (job ? 1 : .6f); if (d.magnitude <= step) { transform.position = t; i++; } else { transform.position += d.normalized * step; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(d.x, 0, d.z + 1e-5f)), dt * 6); } return; }
        if ((age += dt) > 20) { skip = job; job = null; path = null; return; } // sujeira que não sai: tenta outra
        Game.I.Clean(job, dt * .2f * lv, true); transform.Rotate(0, dt * 90, 0); if (job.amount <= .15f) { job = null; path = null; }
    }
}
