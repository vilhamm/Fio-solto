using System.Collections.Generic;
using UnityEngine;

/// Corda simples: pontos ligados por distância fixa, com as pontas presas à mão, às portas ou ao teleférico.
public class Cable : MonoBehaviour {
    const int N = 36, Smooth = 4; public const float Radius = .024f;
    public int id, sector, heap, order, knots, cat; public Color color; public Plug[] plugs = new Plug[2]; public bool loose, done, tied, paid; public float length; List<Vector3> way;
    readonly Vector3[] p = new Vector3[N], old = new Vector3[N]; readonly Vector3[] curve = new Vector3[(N - 1) * Smooth + 1];
    float seg; int sleep, awake; readonly Vector3[] safe = new Vector3[N]; readonly bool[] grip = new bool[N]; /* safe: último lugar livre de cada ponto */ bool dirty = true; Geo.Tube tube; Transform[] knotModel = new Transform[3]; readonly List<Block> near = new List<Block>(); readonly List<Pile> hills = new List<Pile>(); readonly float[] want = new float[N - 1]; float squash = 1; readonly bool[] shown = { true, true }; readonly GameObject[] plate = new GameObject[2];
    public static readonly string[] Types = { "Direto", "Cruzado", "Fibra" };
    public string Type => Types[id % 3]; float ease; readonly float[] rest = new float[N - 1]; public GameObject[] tags = new GameObject[4];
    public static readonly string[] Cats = { "Cat5", "Cat6", "Cat8", "Fibra" }; public static readonly float[] CatRate = { 1, 1.6f, 2.4f, 3.5f }, CatKw = { 1, 1.1f, 1.25f, 1.5f };
    public Transform Knot => knots > 0 ? knotModel[0] : null;
    /// Distância do meio do conector até a traseira dele, de onde o fio sai, e do meio até a porta.
    public const float Tail = .13f, Depth = .055f;
    bool Pinned(int i) => i == 0 ? plugs[0].Pinned : i == N - 1 ? plugs[1].Pinned : i == 1 ? plugs[0].port : i == N - 2 && plugs[1].port;

    /// O cabo nasce enrolado na encosta do monte, com as duas pontas para fora na beirada.
    public void Build(Color c, float len, int slot, Pile h) {
        color = c; length = len; seg = len / (N - 1); var r = new System.Random(77 + id); float R() => (float)r.NextDouble(); int n2 = h.n * 2; float spin = h.at.x + h.at.z, a0 = spin + 6.28318f * (slot * 2 + .5f) / n2, a1 = spin + 6.28318f * ((slot * 2 + (h.single ? 1 : 7)) % n2 + .5f) / n2, half = Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad / 2;
        float am = a0 + half + (R() - .5f) * .3f, k = (order + 1f) / h.n, rc = h.single ? 0 : h.R * (.8f - .5f * k * R() - .12f * R()), size = h.single ? .42f + R() * .14f : Mathf.Min(.85f, h.R * (.28f + R() * .16f)), turn = R() > .5f ? 1 : -1, ph = R() * 6, wob = 4 + R() * 5;
        var pc = new Vector3(Mathf.Cos(am) * rc, 0, Mathf.Sin(am) * rc);
        for (int e = 0; e < 2; e++) { float ang = e == 0 ? a0 : a1; int j = (slot * 2 + e) % 3; var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)); for (int i = 0; i < 6; i++) p[e == 0 ? i : N - 1 - i] = d * (h.R + .33f + j * (h.R < 1.2f ? .14f : .23f) - i * Mathf.Min(.3f, h.R * .15f)); }
        for (int i = 6; i < N - 6; i++) { float t = (i - 6) / (N - 13f), an = am + ph * .2f + turn * t * (7 + R() * .15f + size * 3), rad = size * (.8f + .3f * Mathf.Sin(t * wob * 2 + ph)); p[i] = pc + new Vector3(Mathf.Cos(an) * rad, 0, Mathf.Sin(an) * rad) + new Vector3(Mathf.Sin(t * wob), 0, Mathf.Cos(t * wob)) * .12f; }
        for (int i = 6; i < 9; i++) { float t = (i - 5) / 4f; p[i] = Vector3.Lerp(p[5], p[i], t); p[N - 1 - i] = Vector3.Lerp(p[N - 6], p[N - 1 - i], t); }
        for (int i = 0; i < N; i++) { float m = new Vector2(p[i].x, p[i].z).magnitude; p[i].y = Mathf.Max(Radius, h.Y(m) + .03f + .11f * k * Mathf.Clamp01((h.R + .2f - m) * 2) + (i > 5 && i < N - 6 ? .05f * Mathf.Abs(Mathf.Sin(i * 1.7f + ph)) : 0)); p[i] += h.at; }
        // monte encostado na parede: o cabo dobra nela em vez de entrar
        Nearby(); for (int i = 0; i < N; i++) { var o = new Vector3(h.at.x, p[i].y, h.at.z); World.Slide(o, ref p[i], Fat(i), Radius, near); }
        for (int i = 0; i < N - 1; i++) rest[i] = Vector3.Distance(p[i], p[i + 1]);
        for (int i = 0; i < N; i++) old[i] = safe[i] = p[i];
        tube = new Geo.Tube(Radius, 9); foot = h.at.y; gameObject.AddComponent<MeshFilter>().sharedMesh = tube.mesh; gameObject.AddComponent<MeshRenderer>().sharedMaterial = World.Plain(c, .42f);
        for (int e = 0; e < 2; e++) {
            var g = new GameObject("Ponta"); g.transform.SetParent(World.Root, false);
            World.Part(g.transform, Geo.PlugBody, Vector3.zero, World.Plain(c * .62f, .38f)); World.Part(g.transform, Geo.PlugFace, Vector3.zero, World.Plain(new Color(.52f, .58f, .6f), .9f), false);
            var pt = plate[e] = new GameObject("Etiqueta"); pt.transform.SetParent(g.transform, false); World.Part(pt.transform, Geo.Box(new Vector3(.17f, .008f, .088f), .0035f), new Vector3(0, .044f, -.01f), World.Plain(new Color(.82f, .81f, .76f), .25f), false);
            var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(.2f, .2f, .24f);
            var pl = g.AddComponent<Plug>(); pl.cable = this; pl.end = e; plugs[e] = pl;
        }
        for (int i = 0; i < knots; i++) { knotModel[i] = World.Part(World.Root, Geo.Lathe(12, 0, -.06f, .05f, -.05f, .08f, 0, .05f, .05f, 0, .06f), Vector3.zero, World.Plain(c * .8f, .5f)); }
        Draw();
    }
    float foot; /* altura do piso do monte */
    public void Tag() { int n = 0; foreach (var q in plugs) { tags[n++] = World.Text(q.target.Label, q.transform, new Vector3(0, .0495f, -.01f), Quaternion.Euler(90, 0, 0), q.target.Label.Length > 4 ? .052f : .062f, new Color(.05f, .06f, .08f)).gameObject; tags[n++] = World.Text(q.target.Label, q.transform, new Vector3(0, 0, -.142f), Quaternion.identity, .025f, Color.white).gameObject; } }
    /// Esconde as letrinhas que estão longe demais para ler.
    public void Near(Vector3 eye) { for (int e = 0; e < 2; e++) { bool on = !plugs[e].port && (End(e) - eye).sqrMagnitude < 150; bool seen = (End(e) - eye).sqrMagnitude < 484; if (seen != shown[e]) { shown[e] = seen; foreach (Transform q in plugs[e].transform) if (q.TryGetComponent<MeshRenderer>(out var mr) && !q.GetComponent<TextMesh>()) mr.enabled = seen; } Plate(e); for (int k = 0; k < 2; k++) if (tags[e * 2 + k].activeSelf != on) tags[e * 2 + k].SetActive(on); } }

    void Plate(int e) { bool on = shown[e] && !plugs[e].port; if (plate[e].activeSelf != on) plate[e].SetActive(on); }
    /// A etiqueta some quando a ponta entra na porta.
    public void Seat(int e) { Plate(e); if (plugs[e].port && tags[0]) for (int k = 0; k < 2; k++) tags[e * 2 + k].SetActive(false); }
    /// Solta o velcro: o cabo sai da calha e volta a ser corda.
    public void Untie() { tied = false; Strap(false); way = null; Stretch(); }
    /// Ponto do cabo entre a ponta 0 e a ponta 1, para o pulso de luz.
    public Vector3 Along(float t) { int n = way != null ? way.Count : curve.Length; float f = Mathf.Clamp01(t) * (n - 1); int i = Mathf.Min((int)f, n - 2); return way != null ? Vector3.Lerp(way[i], way[i + 1], f - i) : Vector3.Lerp(curve[i], curve[i + 1], f - i); }

    /// Pontos do fio desenhados dentro de um rack (para o teste).
    public int Sunk() { int n = 0; foreach (var c in curve) foreach (var r in Game.I.racks) { var q = r.transform.InverseTransformPoint(c); if (Mathf.Abs(q.x) < .7f && q.y > .1f && q.y < 2.4f && q.z > -.03f && q.z < .8f) n++; } return n; }
    /// O monte inteiro baixa conforme os cabos saem.
    public void Settle(float k) { if (!loose) squash = k; }
    void Bake() { float s = transform.localScale.y; if (s < .999f) for (int i = 0; i < N; i++) { p[i].y = foot + Mathf.Max(Radius, (p[i].y - foot) * s); old[i] = safe[i] = p[i]; } transform.localScale = Vector3.one; transform.localPosition = Vector3.zero; }
    public void Release() { if (loose) return; loose = true; ease = 1; Bake(); for (int i = 0; i < N - 1; i++) rest[i] = Vector3.Distance(p[i], p[i + 1]); sleep = 0; dirty = true; }
    public void Fling(Vector3 v) { Game.I.Flung(this, v); Release(); for (int i = 0; i < N; i++) old[i] = p[i] - (v * (.6f + .5f * Mathf.Sin(i * .7f + id)) + Vector3.up * 1.5f) * Time.fixedDeltaTime; }
    public void Untangle() { knots = 0; foreach (var k in knotModel) if (k) k.gameObject.SetActive(false); }

    public Vector3 End(int e) => p[e == 0 ? 0 : N - 1];
    public void Pin(int e, Vector3 pos) { int i = e == 0 ? 0 : N - 1; if (p[i] != pos) { p[i] = old[i] = safe[i] = pos; Wake(); } }
    public bool Over(Vector3 q) { for (int i = 0; i < N; i++) if ((p[i] - q).sqrMagnitude < 4) return true; return false; }
    public void Wake() { sleep = awake = 0; dirty = true; goal = null; }
    // ---------- o mesmo desenho em todos os computadores ----------
    Vector3[] goal; public const int Points = N; public Vector3 Node(int i) => p[i];
    /// O dono da sala diz como o fio parou; aqui ele escorrega até lá.
    public void Rest(Vector3[] q) { if (!loose || tied) return; Nearby(); ease = 0; goal = q; float far = 0; for (int i = 0; i < N; i++) far = Mathf.Max(far, (p[i] - q[i]).sqrMagnitude); if (far < .0004f || far > 9) Arrive(); }
    void Arrive() { for (int i = 0; i < N; i++) if (!Pinned(i)) p[i] = old[i] = safe[i] = goal[i]; goal = null; sleep = 101; dirty = true; }
    /// Encaixado: o fio sai reto por trás do conector e só depois cai.
    public void Plugged(int e, Transform port) { Vector3 o = port.position - port.forward * (Depth + Tail); int i = e == 0 ? 1 : N - 2; Vector3 was = End(e); p[i] = old[i] = safe[i] = o - port.forward * .06f + Vector3.down * .006f; Pin(e, o); Wake();
        // a ponta veio de longe ou de trás de uma parede (vizinhos, robô, progresso salvo): o fio dá a volta pelo chão
        if ((was - o).sqrMagnitude > 1) { Nearby(); if ((was - o).sqrMagnitude > 36 || !World.Clear(was, o - port.forward * .2f, near)) Stretch(); } }
    float Fat(int i) => i == 0 || i == N - 1 ? .09f : Radius;
    void Nearby() { var bb = new Bounds(p[0], Vector3.zero); for (int i = 1; i < N; i++) bb.Encapsulate(p[i]); bb.Expand(1); World.Around(bb, near); hills.Clear(); foreach (var h in World.piles) if (!h.single && h.at.x + h.R > bb.min.x && h.at.x - h.R < bb.max.x && h.at.z + h.R > bb.min.z && h.at.z - h.R < bb.max.z) hills.Add(h); }
    /// Estende o fio de uma ponta à outra pelo chão, contornando paredes, racks e montes.
    public void Stretch() {
        Vector3 Foot(int e) { var q = End(e); if (plugs[e].port) q -= plugs[e].port.transform.forward * (.3f + id % 5 * .05f); return q; }
        Vector3 a = Foot(0), b = Foot(1); var way = new List<Vector3> { p[0], a }; foreach (var q in World.Path(a, b)) way.Add(new Vector3(q.x, Mathf.Max(Radius, q.y - .06f + Radius), q.z)); way.Add(b); way.Add(p[N - 1]);
        float all = 0; for (int i = 1; i < way.Count; i++) all += Vector3.Distance(way[i - 1], way[i]); int s = 1; float gone = 0; var line = new Vector3[N];
        for (int i = 0; i < N; i++) { float t = all * i / (N - 1f); while (s < way.Count - 1 && gone + Vector3.Distance(way[s - 1], way[s]) < t) { gone += Vector3.Distance(way[s - 1], way[s]); s++; } line[i] = Vector3.Lerp(way[s - 1], way[s], (t - gone) / Mathf.Max(1e-4f, Vector3.Distance(way[s - 1], way[s]))); }
        // cada curva do caminho ganha um ponto do fio: sem isso, num cabo comprido o trecho cortava a quina
        gone = 0; for (int j = 1, last = 0; j < way.Count - 1; j++) { gone += Vector3.Distance(way[j - 1], way[j]); int i = Mathf.Max(last + 1, Mathf.RoundToInt(gone / Mathf.Max(all, 1e-4f) * (N - 1))); if (i > N - 2) break; line[i] = way[j]; last = i; }
        for (int i = 1; i < N - 1; i++) if (!Pinned(i)) p[i] = line[i]; Nearby();
        // a sobra faz uma curva solta para o lado
        float slack = Mathf.Clamp((length - all) * .22f, 0, .5f); for (int i = 1; i < N - 1; i++) { if (Pinned(i)) continue; var d = line[i + 1] - line[i - 1]; d.y = 0; var q = line[i] + Vector3.Cross(Vector3.up, d.normalized) * Mathf.Sin(i * .52f + id) * slack * Mathf.Sin(i / (N - 1f) * 3.14f); World.Slide(line[i], ref q, Radius, Radius, near); p[i] = q; }
        // o que ainda ficou rente demais a uma quina sai dela antes de aparecer
        for (int k = 0, cuts = 1; k < 24 && cuts > 0; k++) { cuts = 0; for (int n = 0; n < near.Count; n++) for (int i = 0; i < N - 1; i++) { bool fa = Pinned(i), fb = Pinned(i + 1); if (fa && fb || !near[n].Cut(p[i], p[i + 1], Radius, out var push, out _)) continue; cuts++; push = Vector3.ClampMagnitude(push * 1.02f, .3f); if (!fa) p[i] += push; if (!fb) p[i + 1] += push; } }
        for (int i = 0; i < N; i++) old[i] = safe[i] = p[i]; Wake();
    }

    /// Fita de velcro logo atrás de cada conector.
    readonly GameObject[] strap = new GameObject[2]; static Mesh band;
    void Strap(bool on) {
        if (on && !band) band = Geo.Lathe(14, Radius, -.017f, .034f, -.017f, .036f, 0, .034f, .017f, Radius, .017f);
        for (int e = 0; e < 2; e++) { if (on && !strap[e]) { var t = World.Part(plugs[e].transform, band, Vector3.zero, World.Plain(new Color(.95f, .9f, .78f), .15f), false); t.name = "Velcro"; t.localPosition = new Vector3(0, 0, -Tail - .022f); t.localRotation = Quaternion.Euler(90, 0, 0); strap[e] = t.gameObject; } if (strap[e]) strap[e].SetActive(on); }
    }

    /// Cabo arrumado: sobe pela lateral, corre na calha e desce até a outra porta.
    public void TieUp() {
        tied = true; Strap(true); foreach (var g in tags) g.SetActive(false); Transform a = plugs[0].port.rack.transform, b = plugs[1].port.rack.transform; Vector3 A = End(0), B = End(1), na = -a.forward, nb = -b.forward; int n = id % World.RoomCables; float ox = (n % 9 - 4) * .046f, oy = World.TrayY + .05f + n / 9 * .046f + (World.Novo(sector) ? World.Piso(sector) : 0), x = World.RoomAt(sector).x + ox, d = .07f + .012f * (id % 6);
        // sai da porta, corre até o vão entre os racks, sobe, atravessa a calha e desce do outro lado
        Vector3 Gap(Transform r, Vector3 nn, float y) { var g = r.position + r.right * (.84f + .012f * (id % 5)) + nn * d; g.y = y; return g; }
        Vector3 ga = Gap(a, na, A.y), gb = Gap(b, nb, B.y), ta = Gap(a, na, oy), tb = Gap(b, nb, oy);
        float lane = .05f + .012f * (id % 6); Vector3 oa = A + na * lane, ob = B + nb * lane; // corre por fora dos outros conectores até o vão
        Vector3 Side(Vector3 g, Vector3 o, Vector3 nn) => new Vector3(g.x, o.y, g.z) + Vector3.Project(o - g, nn); // nn aponta para onde o rack olha
        var q = new List<Vector3> { A, oa, Side(ga, oa, na), ga, ta }; if (World.Novo(sector)) q.AddRange(World.Trilha(sector, ta, tb, ox, oy)); else { q.Add(new Vector3(x, oy, ta.z)); if (Mathf.Abs(ta.z - tb.z) >= .05f) q.Add(new Vector3(x, oy, tb.z)); } q.AddRange(new[] { tb, gb, Side(gb, ob, nb), ob, B });
        q = way = Geo.Round(q); tube.Set(q, q.Count); PlacePlugs();
    }

    void FixedUpdate() {
        if (goal != null && loose && !tied) { float gap = 0; for (int i = 0; i < N; i++) if (!Pinned(i)) { p[i] = old[i] = safe[i] = Vector3.Lerp(p[i], goal[i], .18f); gap = Mathf.Max(gap, (p[i] - goal[i]).sqrMagnitude); } dirty = true; if (gap < .0001f) Arrive(); return; }
        if (!loose || tied || sleep > 100) return;
        float dt2 = Time.fixedDeltaTime * Time.fixedDeltaTime, move = 0; dirty = true; Nearby();
        float drag = awake < 400 ? .97f : .9f; awake++; float sum = 0; for (int i = 0; i < N - 1; i++) sum += Vector3.Distance(p[i], p[i + 1]);
        for (int i = 0; i < N; i++) {
            if (Pinned(i)) { safe[i] = p[i]; continue; } bool rub = grip[i] || p[i].y <= Radius + .006f; grip[i] = false;
            Vector3 v = Vector3.ClampMagnitude((p[i] - old[i]) * (rub ? .72f : drag), .4f); old[i] = p[i]; p[i] += v + Vector3.down * 9.8f * dt2; move = Mathf.Max(move, v.sqrMagnitude);
        }
        ease = Mathf.Max(0, ease - Time.fixedDeltaTime / 1.6f);
        // preso na quina e sem folga, o carretel cede um pouco em vez de o fio cortar caminho pela parede
        float unit = Pinned(0) && Pinned(N - 1) ? Mathf.Max(seg, sum / (N - 1) * .985f) : seg; for (int i = 0; i < N - 1; i++) want[i] = ease > 0 ? Mathf.Lerp(unit, rest[i], ease) : unit;
        bool a0 = Pinned(0), a1 = Pinned(1), b1 = Pinned(N - 2), b0 = Pinned(N - 1); bool Fixed(int i) => i == 0 ? a0 : i == 1 ? a1 : i == N - 2 ? b1 : i == N - 1 && b0;
        float open = seg * 1.55f, stiff = .3f * (1 - ease);
        int cuts = 0; for (int k = 0; k < 15 || k < 30 && cuts > 0; k++) {
            if (k < 15) for (int i = 0; i < N - 1; i++) {
                ref Vector3 u = ref p[i], v = ref p[i + 1]; float x = v.x - u.x, y = v.y - u.y, z = v.z - u.z, m = (float)System.Math.Sqrt(x * x + y * y + z * z); if (m < 1e-5f) continue; float f = (m - want[i]) / m; if (f < 0) f *= .15f;
                bool a = i == 0 ? a0 : i == 1 ? a1 : i == N - 2 && b1, b = i == N - 2 ? b0 : i == N - 3 ? b1 : i == 0 && a1; if (a && b) continue; float g = a || b ? f : f * .5f; x *= g; y *= g; z *= g;
                if (!a) { u.x += x; u.y += y; u.z += z; } if (!b) { v.x -= x; v.y -= y; v.z -= z; }
            }
            if (k % 3 != 2) continue;
            // o fio não dobra em bico: vizinhos de um ponto se afastam até a curva abrir
            if (stiff > 0 && k < 15) for (int i = 0; i < N - 2; i++) { Vector3 d = p[i + 2] - p[i]; float m2 = d.sqrMagnitude; if (m2 >= open * open || m2 < 1e-6f) continue; float m = Mathf.Sqrt(m2); d *= (open - m) / m * stiff * .5f; if (!Fixed(i)) p[i] -= d; if (!Fixed(i + 2)) p[i + 2] += d; }
            // o trecho entre dois pontos também bate nas quinas
            cuts = 0; for (int n = 0; n < near.Count; n++) for (int i = 0; i < N - 1; i++) {
                bool a = Fixed(i), b = Fixed(i + 1); if (a && b || !near[n].Cut(p[i], p[i + 1], Radius * .9f, out var push, out float at)) continue; float wa = a ? 0 : 1 - at, wb = b ? 0 : at, w = wa * wa + wb * wb; if (w < .01f) continue; cuts++;
                push = Vector3.ClampMagnitude(push, .12f) / Mathf.Max(w, .25f); if (!a) { p[i] += push * wa; grip[i] = true; } if (!b) { p[i + 1] += push * wb; grip[i + 1] = true; }
            }
            for (int i = 0; i < N; i++) if (!Fixed(i)) { p[i] = World.Clamp(p[i], Radius, none, hills); if (World.Slide(safe[i], ref p[i], Fat(i), Radius, near)) grip[i] = true; safe[i] = p[i]; }
        }
        sleep = !plugs[0].held && !plugs[1].held && (move < 2e-5f || awake > 900) ? sleep + 1 : 0;
    }
    public bool Asleep => sleep > 100 || tied; public float Speed { get { float m = 0; for (int i = 0; i < N; i++) m = Mathf.Max(m, (p[i] - old[i]).magnitude); return m / Time.fixedDeltaTime; } }
    public int TiedThrough() { if (way == null) return 0; var bb = new Bounds(way[0], Vector3.one); foreach (var q in way) bb.Encapsulate(q); World.Around(bb, near); int n = 0; for (int i = 8; i < way.Count - 9; i++) foreach (var k in near) if (k.Cut(way[i], way[i + 1], -.03f, out _, out _)) { if (n++ == 0) Debug.Log("   VAZOU calha " + id + " " + way[i] + " " + k.b); break; } return n; }
    static readonly List<Bounds> none = new List<Bounds>();
    /// Quantos trechos desenhados atravessam alguma coisa sólida (para o teste).
    public int Through(List<string> say = null) { if (tied || !loose) return 0; Nearby(); int n = 0; for (int i = Smooth + 1; i < curve.Length - Smooth - 1; i++) foreach (var k in near) if (k.Cut(curve[i], curve[i + 1], -.012f, out _, out _)) { n++; say?.Add("cabo " + id + " trecho " + i + " em " + curve[i] + " caixa " + k.b); break; } return n; }

    void LateUpdate() {
        if (!loose) { float s = Mathf.MoveTowards(transform.localScale.y, squash, Time.deltaTime * .25f); if (s != transform.localScale.y) { transform.localScale = new Vector3(1, s, 1); transform.localPosition = new Vector3(0, foot * (1 - s), 0); PlacePlugs(); } }
        else if (dirty && !tied) Draw();
    }

    void Draw() {
        dirty = false;
        for (int i = 0; i < N - 1; i++) {
            Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, N - 1)];
            bool hug = false;
            for (int k = 0; k < Smooth; k++) { float t = k / (float)Smooth, t2 = t * t, t3 = t2 * t; var q = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3); q.y = Mathf.Max(q.y, Radius); if (loose && k > 0) { q = World.Clamp(q, Radius, none, hills); if (near.Count > 0 && World.Slide(Vector3.Lerp(b, c, t), ref q, Radius, Radius, near)) hug = true; } curve[i * Smooth + k] = q; }
            // a curva pode raspar a quina entre dois pontos dela, mesmo com os pontos do lado de fora
            if (loose && !hug) for (int k = 0; k < Smooth && !hug; k++) { Vector3 q0 = curve[i * Smooth + k], q1 = k < Smooth - 1 ? curve[i * Smooth + k + 1] : c; for (int n = 0; n < near.Count; n++) if (near[n].Cut(q0, q1, 0, out _, out _)) { hug = true; break; } }
            if (hug) for (int k = 1; k < Smooth; k++) curve[i * Smooth + k] = World.Clamp(Vector3.Lerp(b, c, k / (float)Smooth), Radius, none, hills); // rente à quina segue reto
        }
        curve[curve.Length - 1] = p[N - 1]; tube.Set(curve, curve.Length); PlacePlugs();
    }
    void PlacePlugs() {
        for (int e = 0; e < 2; e++) {
            var pl = plugs[e]; var t = pl.transform; var q = End(e); if (!loose) q.y = foot + Mathf.Max(Radius, (q.y - foot) * transform.localScale.y); t.position = q;
            if (pl.port) { t.rotation = pl.port.transform.rotation; t.position = pl.port.transform.position - t.forward * Depth; }
            else if (pl.held) { if (Game.I.player) { t.rotation = (pl.by ? pl.by.eye : Game.I.player.eye).rotation * Quaternion.Euler(-35, 0, 0); t.position = q + t.forward * Tail; } }
            else if (pl.riding) t.rotation = Quaternion.Euler(-60, 0, 0);
            else { Vector3 d = e == 0 ? p[0] - p[1] : p[N - 1] - p[N - 2]; d.y = 0; if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(d); float ch = q.y < 3 ? 0 : World.Chao(q); if (q.y < ch + .04f) t.position = new Vector3(q.x, ch + .035f, q.z); }
        }
        for (int i = 0; i < 3; i++) if (knotModel[i] && knots > 0) { var q = p[4 + i * 2]; if (loose) q.y = Mathf.Max(.05f, q.y); else q.y = foot + Mathf.Max(.05f, (q.y - foot) * transform.localScale.y); knotModel[i].position = q; }
    }
    public void KnotGlow(bool on) { foreach (var k in knotModel) if (k) k.GetComponent<Renderer>().sharedMaterial = on ? World.Plain(color * .8f, .5f, new Color(1.6f, .5f, .05f)) : World.Plain(color * .8f, .5f); }
}
