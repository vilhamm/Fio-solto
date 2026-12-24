using UnityEngine;

public partial class Player : MonoBehaviour {
    CharacterController cc; public Camera cam; float pitch, vy, hold, step, bob, sway; public Interactable target; public float Progress { get; private set; }
    /// Depois de uma tela: o clique que fechou não pode agir no mundo.
    public void Calm() { calm = Time.time + .25f; needRelease = true; }
    float calm, shed; bool needRelease; // calm: clique duplo ao encaixar não arranca o cabo
    Interactable pressed; public Vehicle ride; public Transform hand; readonly GameObject[] tools = new GameObject[7]; public GameObject jet; float jetTurn;

    public void Init() {
        gameObject.layer = 2; cc = gameObject.AddComponent<CharacterController>(); cc.height = 1.75f; cc.radius = .28f; cc.center = new Vector3(0, .875f, 0); cc.stepOffset = .25f; cc.minMoveDistance = 0;
        cam = new GameObject("Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.layerCullDistances = World.Far(16, 30); cam.layerCullSpherical = true; cam.transform.SetParent(transform, false); cam.transform.localPosition = new Vector3(0, 1.62f, 0);
        cam.nearClipPlane = .06f; cam.farClipPlane = 190; cam.fieldOfView = 70; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.035f, .06f, .13f); cam.gameObject.AddComponent<AudioListener>();
        cam.allowHDR = true; cam.allowMSAA = false; cam.renderingPath = RenderingPath.DeferredShading; cam.gameObject.AddComponent<Fx>(); cam.gameObject.AddComponent<PsxCam>().Apply();
        eye = new GameObject("Olhos").transform; eye.SetParent(transform, false); eye.localPosition = cam.transform.localPosition; hand = new GameObject("Mao").transform; hand.SetParent(eye, false); hand.localPosition = new Vector3(.34f, -.3f, .62f); World.MakeTools(hand, tools, out jet);
    }
    public void LookAt(Vector3 p) {
        Vector3 d = p - eye.position; transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
        pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; eye.localRotation = Quaternion.Euler(pitch, 0, 0); View(true); if (!third) return;
        for (int i = 0; i < 12; i++) { var l = Quaternion.Inverse(cam.transform.rotation) * (p - cam.transform.position); transform.Rotate(0, Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, 0); pitch = Mathf.Clamp(pitch - Mathf.Atan2(l.y, l.z) * Mathf.Rad2Deg, -85, 85); View(true); } // o ponto fica no meio da tela
    }
    public void Teleport(Vector3 p) { cc.enabled = false; transform.position = p; cc.enabled = true; }
    public void Ride(Vehicle v) { ride = v; v.height = 0; Game.I.Sound(500, .15f); Game.I.Say(v.kind == U.Andaime ? "Espaço sobe, Ctrl desce, F sai." : "F para largar."); if (v.kind == U.Frete) Volante(); else if (v.kind != U.Feira) Teleport(new Vector3(v.transform.position.x, .05f, v.transform.position.z)); }
    public void Leave() { if (!ride) return; if (ride.kind == U.Frete) Desce(); if (ride.kind == U.Andaime) { ride.height = 0; ride.lift.localPosition = Vector3.zero; Teleport(transform.position + Vector3.down * Mathf.Max(0, transform.position.y - .05f) - transform.forward * 1.1f); } ride = null; Game.I.TrimHeld(); }
    public float Pitch => pitch; public float Reach => 2.6f + .75f * Game.I.Lv(U.Vara);

    void Update() {
        var g = Game.I;
        for (int i = 0; i < tools.Length; i++) if (tools[i]) tools[i].SetActive(i == g.tool && g.carry == 0 && !(ride && ride.kind == U.Feira));
        var slide = Slide(Time.deltaTime); if (Pilota(slide)) return; if (g.Paused) { if (!ride && slide != Vector3.zero) Walk(slide); target = null; Progress = 0; hold = 0; needRelease = true; jet.SetActive(false); View(false); return; }
        if (Dancing && DanceStep(slide)) return;
        float s = g.sensitivity, dt = Time.deltaTime;
        transform.Rotate(0, Input.GetAxisRaw("Mouse X") * s, 0); pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * s, -85, 85);
        float speed = (Input.GetKey(KeyCode.LeftShift) && !g.SemCorrer ? 5.4f : 3.6f) * (1 + .14f * g.Lv(U.Bota)) * (g.Coffee ? 1.35f : 1) * g.Beat * g.Stride; if (g.Lv(U.Bota) < 3 && g.Role != 3 && g.OnStain(transform.position)) speed *= .7f;
        if (ride) speed = ride.kind == U.Bike ? Up.Pedal[g.Lv(U.Bike)] : ride.kind == U.Andaime ? (ride.height > .3f ? .8f : 2.2f) : speed * .9f;
        Vector3 m = Vector3.ClampMagnitude(transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical"), 1) * speed;
        if (ride && ride.kind == U.Andaime) {
            float max = Up.Climb[g.Lv(U.Andaime)]; ride.height = Mathf.Clamp(ride.height + ((Input.GetKey(KeyCode.Space) ? 1 : 0) - (Input.GetKey(KeyCode.LeftControl) ? 1 : 0)) * dt * 1.2f, 0, max);
            Walk(m * dt); var q = transform.position; q.y = .35f + ride.height; Teleport(q); ride.transform.position = new Vector3(q.x, 0, q.z); ride.lift.localPosition = Vector3.up * ride.height; World.Scissor(ride);
        } else {
            if (cc.isGrounded) { vy = -1; if (Input.GetKeyDown(KeyCode.Space) && !(ride && (ride.kind == U.Feira || ride.kind == U.Empilhadeira))) vy = Mathf.Sqrt(2 * 14 * .75f * (1 + .08f * g.Lv(U.Bota))); } else vy -= 14 * dt;
            Walk((m + Vector3.up * vy) * dt + slide + Apart(dt));
            if (ride) { var fwd = ride.kind == U.Feira ? transform.forward * 1.05f : Vector3.zero; ride.transform.SetPositionAndRotation(new Vector3(transform.position.x, Mathf.Max(0, transform.position.y - .05f), transform.position.z) + fwd, transform.rotation); }
        }
        float v = new Vector2(m.x, m.z).magnitude; bool walk = !ride || ride.kind == U.Feira;
        if (walk && cc.isGrounded) { step += v * dt; bob += v * dt * 2.1f; } if (step > 2f) { step = 0; g.Step(); }
        sway = Mathf.Lerp(sway, walk && v > .1f ? 1 : 0, dt * 8);
        eye.localPosition = new Vector3(Mathf.Cos(bob) * .012f * sway, 1.62f + Mathf.Abs(Mathf.Sin(bob)) * .028f * sway + (ride && ride.kind == U.Bike ? .22f : 0), 0); eye.localRotation = Quaternion.Euler(pitch + g.Kick, 0, Jolt);
        hand.localPosition = new Vector3(.34f + Mathf.Cos(bob) * .008f * sway, -.3f + Mathf.Abs(Mathf.Sin(bob)) * .012f * sway, .62f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, ride && ride.kind == U.Bike && v > 1 ? 80 : 70, dt * 4);

        View(false); target = g.carry > 0 ? null : Find(); g.Aim(eye); bool lmb = Input.GetMouseButton(0), hands = g.tool == 0 || g.tool == 1 || g.tool == 6, down = Input.GetKey(KeyCode.E) || (lmb && hands);
        if (!down) { needRelease = false; pressed = null; } else if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) pressed = Time.time < calm ? null : target;
        if (g.carry > 0 && down && !needRelease) { needRelease = true; g.Place(); }
        else if (down && !needRelease && target && !(target is Port q0 && (q0.Safe || q0.Pull && pressed != target))) { // tirar cabo pede um toque novo, mirando nele
            hold += dt * (g.Coffee ? 1.35f : 1) * g.Handy(target); Progress = target.Hold > 0 ? Mathf.Clamp01(hold / target.Hold) : 1;
            if (hold >= target.Hold) { var t = target; hold = 0; Progress = 0; needRelease = !t.Chain; if (t is Port) calm = Time.time + .4f; g.Act(t); }
        } else { hold = 0; Progress = 0; if (target is Port q2 && q2.Safe && pressed == target && (Input.GetKeyDown(KeyCode.E) || (hands && Input.GetMouseButtonDown(0)))) g.Say(q2.plug.cable.tied ? "Este cabo já está preso e ligado. Para tirar, aperte X." : "Ligue a outra ponta antes de prender."); }
        bool off = Input.GetKeyDown(KeyCode.Q) || Input.GetMouseButtonDown(1);
        if (target is Port q1 && q1.plug && (Input.GetKeyDown(KeyCode.X) || (off && g.held.Count == 0 && g.carry == 0 && g.tool != 6))) { g.Detach(q1); needRelease = true; } else if (off) { g.Drop(); shed = .55f; }
        if (!Input.GetKey(KeyCode.Q) && !Input.GetMouseButton(1)) shed = 0; else if (shed > 0 && (shed -= dt) <= 0) g.DropAll(); // segurar Q larga tudo
        if (g.carry > 0 && Input.GetKeyDown(KeyCode.X)) { g.StoreHand(); needRelease = true; }
        if (Input.GetKeyDown(KeyCode.F)) Leave();
        if (Input.GetKeyDown(KeyCode.R)) { if (g.carry > 0) g.Spin(3); else if (ride && ride.kind == U.Empilhadeira) { } else if (g.tool == 4) g.Open(Screen2.Ima); else if (g.tool == 2) jetTurn = jetTurn == 0 ? 90 : 0; g.Sound(600, .05f); }
        if (!ride) g.UseTool(eye, lmb, Input.GetMouseButtonDown(0));
        bool spray = g.tool == 2 && lmb && !ride && g.carry == 0; jet.SetActive(spray); if (spray) { float len = Up.JetLen[g.Lv(U.Jato)]; if (Physics.Raycast(eye.position, eye.forward, out var w, len, Mask, QueryTriggerInteraction.Ignore)) len = w.distance; jet.transform.localRotation = Quaternion.Euler(0, 0, jetTurn + Random.Range(-3f, 3f)); jet.transform.localScale = new Vector3(1, 1, len); }
    }

    public const int Mask = ~(1 << 2); // ignora o próprio corpo
    Interactable last;
    Interactable Find() {
        float reach = Reach; var g = Game.I; var ray = new Ray(eye.position, eye.forward); Interactable best = null; float score = float.MaxValue;
        float wall = Physics.Raycast(ray, out var w, reach, Mask, QueryTriggerInteraction.Ignore) ? w.distance + .14f : reach;
        foreach (var h in Physics.SphereCastAll(ray, .06f, reach, Mask, QueryTriggerInteraction.Collide)) {
            var i = h.collider.GetComponent<Interactable>(); if (!i || !i.Ready || h.distance > wall) continue;
            Vector3 c = h.collider.bounds.center; float off = Vector3.Cross(ray.direction, c - ray.origin).magnitude;
            if (i is Dust) off = .12f + off * .2f; if (i is Port p && (p.plug ? g.held.Count > 0 && !p.Chain : g.held.Count == 0)) off += p.plug ? .06f : .3f; if (i is RackDoor) off = .05f; if (i is Machine) off = .1f + off * .3f; if (i is Parcel) off *= .5f;
            if (g.tool == 6 && g.held.Count == 0) { if (i is Port v && v.CanTie) off -= .03f; if (i == last && Progress > 0) off -= .03f; } // o velcro procura cabo solto e não larga no meio
            if (i is Plug pl && !pl.cable.loose) off += h.distance * .02f;
            if (off < score) { score = off; best = i; }
        }
        if (best != last) { hold = 0; last = best; } return best;
    }

    /// O piso do elevador mexeu: o corpo vai junto.
    public void Sobe(float dy) { cc.enabled = false; transform.position += Vector3.up * dy; cc.enabled = true; if (dy < 0) vy = -1; }

    // ---------- esbarrar nos outros ----------
    public const float Girth = .58f; Vector3 shove; float joltT = -9;
    float Jolt { get { float k = Time.time - joltT; return k > .6f ? 0 : Mathf.Sin(k * 16) * 5 * (1 - k / .6f); } }
    /// Leva um empurrão: v é o quanto anda, em metros. Quem está no andaime só balança.
    public void Knock(Vector3 v) { StopDance(); if (modo != 0) Sai(); v.y = 0; joltT = Time.time; hold = 0; needRelease = true; if (!(ride && ride.kind == U.Andaime)) shove = v; }
    Vector3 Slide(float dt) { if (shove == Vector3.zero) return shove; var d = shove * (1 - Mathf.Exp(-7 * dt)); shove -= d; if (shove.sqrMagnitude < 1e-4f) shove = Vector3.zero; return d; }
    /// Distância no chão até outra pessoa, ou falso se ela está bem acima ou abaixo.
    bool Beside(Mate m, out Vector3 o) { o = transform.position - m.transform.position; bool near = Mathf.Abs(o.y) < 1.6f; o.y = 0; if (o.sqrMagnitude < 1e-4f) o = (Game.I.MyId > m.id ? Vector3.right : Vector3.left) * .01f; return near; }
    /// Dois no mesmo lugar (ao entrar na sala, por exemplo) se afastam devagar.
    Vector3 Apart(float dt) { var s = Vector3.zero; foreach (var m in Game.I.mates) if (Beside(m, out var o) && o.magnitude < Girth - .01f) s += o.normalized * Mathf.Min(Girth - o.magnitude, 1.5f * dt); return s; }
    /// Anda sem atravessar ninguém: de lado escorrega em volta, de frente para. Passos curtos, para não pular a pessoa quando o jogo está lento.
    public void Walk(Vector3 d) {
        var l = Game.I.mates; if (l.Count == 0) { cc.Move(d); return; } int n = Mathf.Clamp(Mathf.CeilToInt(new Vector2(d.x, d.z).magnitude / .15f), 1, 60); d /= n;
        for (int i = 0; i < n; i++) { var s = d; for (int k = 0; k < 2; k++) foreach (var m in l) if (Beside(m, out var o)) { var q = o + new Vector3(s.x, 0, s.z); float min = Mathf.Min(o.magnitude, Girth); if (q.magnitude < min) { q = q.normalized * min; s.x = q.x - o.x; s.z = q.z - o.z; } } cc.Move(s); }
    }

    // ---------- terceira pessoa (tecla B) ----------
    /// Os olhos ficam sempre na cabeça e é deles que saem a mira, as ferramentas e os cabos. A câmera ou fica junto deles ou vai para trás do ombro.
    public Transform eye; bool chosen; bool third => chosen || Dancing; float back; /* chosen: a tecla B */ public bool Chosen => chosen; public Mate me { get; private set; } public bool Third => third;
    public void SetThird(bool on) { chosen = on; back = 0; View(false); }
    void OnDestroy() { Limpa(); if (me) Destroy(me.gameObject); }
    public void View(bool snap) {
        if (hand.gameObject.activeSelf == third) hand.gameObject.SetActive(!third);
        if (!third) { if (me && me.gameObject.activeSelf) me.gameObject.SetActive(false); cam.transform.SetPositionAndRotation(eye.position, eye.rotation); return; }
        if (Dancing) { DanceView(snap); return; }
        bool wide = ride; var turn = transform.rotation * Quaternion.Euler(pitch, 0, 0); var head = transform.position + Vector3.up * (ride && ride.kind == U.Bike ? 1.84f : me && me.look.small ? 1.18f : 1.62f);
        var side = head + transform.right * Sweep(head, transform.right, wide ? .7f : .55f, .2f); float room = Sweep(side, turn * Vector3.back, wide ? 3.4f : 2.4f, .17f);
        float free = wide ? room : Strands(side, turn * Vector3.back, room); clear = snap ? free : Mathf.MoveTowards(clear, free, Time.deltaTime * (free < clear ? 6 : 2)); room = Mathf.Min(room, clear);
        back = snap || room < back ? room : Mathf.Lerp(back, room, 1 - Mathf.Exp(-Time.deltaTime * 7)); var at = side + turn * Vector3.back * back; cam.transform.SetPositionAndRotation(at, turn);
        eye.rotation = Quaternion.LookRotation(Under(at, turn * Vector3.forward) - eye.position); Body(back > .7f);
    }
    float clear, strandT; readonly System.Collections.Generic.List<Vector3> strands = new System.Collections.Generic.List<Vector3>();
    /// Até onde a câmera recua sem entrar no feixe de cabos ligados que pende dos racks.
    float Strands(Vector3 from, Vector3 dir, float len) {
        if (Time.time >= strandT || strandT > Time.time + 1) {
            strandT = Time.time + .2f; strands.Clear(); foreach (var c in Game.I.cables) {
                if (!(c.plugs[0].port && (c.End(0) - from).sqrMagnitude < 25) && !(c.plugs[1].port && (c.End(1) - from).sqrMagnitude < 25)) continue;
                for (int k = 0; k < Cable.Points - 1; k++) { var u = c.Node(k); if ((u - from).sqrMagnitude > 12) continue; var v = c.Node(k + 1); for (int n = 0; n < 4; n++) { var q = Vector3.Lerp(u, v, n * .25f); if (q.y > .35f) strands.Add(q); } }
            }
        }
        float best = len; foreach (var q in strands) { var d = q - from; float z = Vector3.Dot(d, dir); if (z < 1.1f || z - .35f > best) continue; if ((d - dir * z).sqrMagnitude < .09f) best = z - .35f; }
        return Mathf.Max(best, Mathf.Min(len, .85f));
    }
    /// Quanto dá para andar nessa direção sem encostar em parede ou rack.
    float Sweep(Vector3 from, Vector3 dir, float len, float r) {
        float best = len; foreach (var h in Physics.SphereCastAll(from, r, dir, len, Mask, QueryTriggerInteraction.Ignore)) if (h.distance > 0 && h.distance < best && !(ride && h.collider.transform.IsChildOf(ride.transform)) && !h.collider.GetComponent<Plug>()) best = h.distance;
        return Mathf.Max(0, best - (best < len ? .04f : 0));
    }
    /// O que está no meio da tela, sem contar o que ficou entre a câmera e o boneco.
    Vector3 Under(Vector3 at, Vector3 dir) {
        float skip = Mathf.Max(0, Vector3.Dot(eye.position - at, dir)) + .15f, best = 30; var ray = new Ray(at + dir * skip, dir);
        if (Physics.Raycast(ray, out var w, 30, Mask, QueryTriggerInteraction.Ignore)) best = w.distance; float wall = best + .12f, off = 9;
        foreach (var h in Physics.SphereCastAll(ray, .06f, Mathf.Min(wall, Reach + 1), Mask, QueryTriggerInteraction.Collide)) if (h.collider.TryGetComponent<Interactable>(out var i) && i.Ready && (i is Plug || i is Port)) { // ponta e porta são pequenas: vale a profundidade delas, não a do chão atrás
            var c = h.collider.bounds.center - ray.origin; float z = Vector3.Dot(c, dir), o = Vector3.Cross(dir, c).magnitude; if (z > .05f && o < off) { off = o; best = z; } }
        return ray.GetPoint(best);
    }
    void Body(bool show) {
        var g = Game.I; if (me && (me.nick != g.MyName || me.id != g.MyId)) { Destroy(me.gameObject); me = null; }
        if (!me) { me = Mate.Make(g.MyId, g.MyName, transform.position); me.name = "Meu boneco"; me.guide = eye; me.enabled = false; }
        me.held = g.held; me.tool = g.tool; me.carry = g.carry; me.ride = ride; me.modo = Carona; me.wet = jet.activeSelf && !g.Paused; me.lume = g.Lume > 0; me.Strike(g.Punch > 0); me.Dance(emRaw); me.Pose(transform.position, DrawYaw, DrawPitch); if (me.gameObject.activeSelf != show) me.gameObject.SetActive(show); me.Step();
    }

    void LateUpdate() {
        Gruda(); var g = Game.I; g.PrendeCargas(); bool cart = ride && ride.kind == U.Feira; bool low = third && this.me && this.me.look.small; Vector3 me = transform.position; if (g.held.Count > 0) World.Reach(me);
        for (int i = 0; i < g.held.Count; i++) g.held[i].cable.Pin(g.held[i].end, World.Hand(me, HandAt(i, g.held.Count, g.tool, transform, low ? this.me.eye : eye, cart ? ride.transform : null, third && this.me ? this.me.Far : third ? .55f : 1, low)));
    }
    /// Onde fica cada ponta carregada: na mão, no cinto, nas costas ou no carrinho.
    public static Vector3 HandAt(int i, int n, int tool, Transform body, Transform eye, Transform cart, float far, bool low = false) {
            // a pé, a ponta mais nova fica na mão, as outras no cinto e o resto nas costas
            int k = n - 1 - i; if (!cart && k > 8) return body.TransformPoint(new Vector3(-.24f + (k - 9) % 7 * .08f, (low ? .46f : .95f) - (k - 9) / 7 * .08f, -.34f));
            Vector3 l = cart ? new Vector3(-.3f + i % 5 * .15f, -.62f, .95f + i / 5 * .16f) : k == 0 ? new Vector3(tool == 0 ? .3f : -.3f, -.36f, 1f) : k == 1 ? new Vector3(tool == 0 ? -.3f : -.44f, -.38f, 1.02f) : new Vector3(-.54f + (k - 2) * .18f, -.56f, 1.05f);
            return cart ? cart.TransformPoint(new Vector3(l.x, .78f, -.25f + i / 5 * .2f)) : eye.TransformPoint(new Vector3(l.x, l.y, l.z * far));
    }
}
