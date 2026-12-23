using System.Collections.Generic;
using UnityEngine;

/// Braço de encaixe: corre no trilho do teto e liga as pontas que o teleférico deixou esperando.
public class Arm : MonoBehaviour {
    Transform car, pole, claw; Plug job; int phase; float wait; Vector3 at; public Vector3 At => at; public Plug Load => phase == 1 ? job : null;
    public static readonly float[] Speed = { 0, 3.4f, 4.6f, 6, 7.5f };
    public void Build(Material pm, Material py, Material pk) {
        car = World.Part(transform, Geo.Box(new Vector3(.5f, .2f, .36f), .03f), Vector3.zero, py); pole = World.Part(transform, Geo.Cyl(.035f, 1), Vector3.zero, pm);
        claw = World.Part(transform, Geo.Box(new Vector3(.16f, .1f, .16f), .02f), Vector3.zero, pk); foreach (int s in new[] { -1, 1 }) World.Part(claw, Geo.Box(new Vector3(.03f, .14f, .05f), .008f), new Vector3(s * .06f, -.1f, 0), pm); World.Part(claw, Geo.Box(new Vector3(.1f, .02f, .02f), .004f), new Vector3(0, .02f, -.085f), World.Plain(Color.black, .5f, new Color(.2f, 2.4f, 1.2f)));
        at = Home; Place();
    }
    static Vector3 Home => new Vector3(0, World.RailY - .5f, World.Street);
    void Place() { car.position = new Vector3(at.x, World.RailY, at.z); claw.position = at; float h = Mathf.Max(.05f, World.RailY - at.y); pole.position = new Vector3(at.x, at.y + h / 2, at.z); pole.localScale = new Vector3(1, h, 1); }
    bool Fits(Plug p) => p && p.parked && !p.port && !p.held && !p.target.rack.broken;
    /// Vai por cima dos racks: sobe, anda e desce.
    bool Go(Vector3 to, float step) { const float top = World.RailY - .5f; bool there = Mathf.Abs(at.x - to.x) + Mathf.Abs(at.z - to.z) < .02f; var mid = there ? to : at.y < top - .02f ? new Vector3(at.x, top, at.z) : World.Via(new Vector3(at.x, top, at.z), new Vector3(to.x, top, to.z)); at = Vector3.MoveTowards(at, mid, step); return there && (at - to).sqrMagnitude < .0004f; }
    void Update() {
        int lv = Game.I.Lv(U.Zeca); bool on = lv > 0; foreach (var r in new[] { car, pole, claw }) if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on); if (!on || Game.I.Frozen) return; if (Game.I.Guest) { at = Vector3.Lerp(at, Game.I.armAt, 1 - Mathf.Exp(-Time.deltaTime * 14)); Place(); return; }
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
    Transform body, brush; Dust job; List<Vector3> path; int i; float clean; static readonly Vector3 Home = new Vector3(8.4f, 0, -21.4f);
    public void Build(Material pm, Material py, Material pk) {
        body = World.Part(transform, Geo.Lathe(28, 0, .03f, .3f, .03f, .32f, .06f, .32f, .16f, .28f, .2f, .1f, .22f, 0, .22f), Vector3.zero, py); World.Part(body, Geo.Cyl(.09f, .05f), new Vector3(0, .24f, 0), pk); World.Part(body, Geo.Box(new Vector3(.2f, .02f, .02f), .004f), new Vector3(0, .13f, .315f), World.Plain(Color.black, .5f, new Color(.3f, 1.8f, 2.4f))); brush = World.Part(body, Geo.Box(new Vector3(.7f, .03f, .05f), .008f), new Vector3(0, .03f, 0), pk); World.Part(body, Geo.Cyl(.02f, 1.3f), new Vector3(0, .85f, -.05f), pm); World.Part(body, Geo.Lathe(12, 0, -.35f, .1f, -.33f, .1f, .33f, 0, .35f), new Vector3(0, 1.4f, .12f), pk);
        transform.position = Home;
    }
    void Update() {
        int lv = Game.I.Lv(U.Rodolfo); bool on = lv > 0; if (body.gameObject.activeSelf != on) body.gameObject.SetActive(on); if (!on || Game.I.Frozen) return; if (Game.I.Guest) { brush.Rotate(0, Time.deltaTime * 400, 0); float f = 1 - Mathf.Exp(-Time.deltaTime * 14); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, Game.I.sweepAt, f), Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, Game.I.sweepYaw, 0), f)); return; } float dt = Time.deltaTime; brush.Rotate(0, dt * 400, 0);
        if (!job) { float best = .3f; foreach (var d in Game.I.dust) { if (d.rack ? !Game.I.sectors[d.rack.sector].open : d.transform.position.x > World.HX && !Portao.Aberto) continue; float v = d.amount - Vector3.Distance(d.transform.position, transform.position) * .006f; if (v > best) { best = v; job = d; } } if (!job) return; clean = 0; i = 1; var to = job.rack ? job.rack.transform.TransformPoint(-.45f, 0, -.8f) : job.transform.position; path = World.Path(transform.position, to); }
        if (i < path.Count) { var t = path[i]; t.y = 0; var d = t - transform.position; float step = (1.3f + .7f * lv) * dt; if (d.magnitude <= step) { transform.position = t; i++; } else { transform.position += d.normalized * step; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 6); } return; }
        if (job.amount <= .15f) { job = null; return; } Game.I.Clean(job, dt * .2f * lv, true); if (job.amount <= .15f) job = null;
    }
}
