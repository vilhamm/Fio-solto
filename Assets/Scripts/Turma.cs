using System.Collections.Generic;
using UnityEngine;

/// Outro jogador na mesma sala: o que ele carrega, onde está e o boneco dele.
public partial class Mate : MonoBehaviour {
    public int carryLv; // reforço da máquina que está na mão
    public int id; public string nick; public Link link; public List<Plug> held = new List<Plug>(); public int tool, carry, magnet; public Machine moving; public bool ctrl, wet; public Vehicle ride; public float height;
    public Vector3 goal; public float yaw, pitch; public Transform eye, guide; bool placed; /* guide: os olhos de quem joga aqui, quando o boneco é o dele */ float gait, amount, tilt; public Look look; List<Mesh> own;
    // o que já foi mandado para ele (só no computador do dono da sala)
    public readonly Dictionary<string, byte[]> sent = new Dictionary<string, byte[]>(); public int[] cab, dirt, rest; public float tD, tR, tT; public readonly Freio talk = new Freio(), renames = new Freio(); public string said = ""; public float saidT = -99;
    static readonly Color[] Tints = { new Color(.95f, .42f, .1f), new Color(.16f, .48f, .92f), new Color(.2f, .68f, .3f), new Color(.86f, .26f, .58f), new Color(.93f, .74f, .08f), new Color(.48f, .3f, .85f), new Color(.05f, .66f, .68f), new Color(.62f, .4f, .24f) };
    public static Color TintOf(int id) => Tints[Mathf.Clamp(id - 1, 0, 7)]; public Color Tint => TintOf(id);

    class Limb { public Transform a, b; public float la, lb;
        /// Dobra o membro para a ponta chegar em t, com o joelho ou cotovelo virado para onde.
        public Vector3 Bend(Vector3 s, Vector3 t, Vector3 to) { var d = t - s; float L = Mathf.Clamp(d.magnitude, .08f, la + lb - .002f); d = d.sqrMagnitude < 1e-6f ? Vector3.down : d.normalized; float c = Mathf.Clamp((la * la + L * L - lb * lb) / (2 * la * L), -1, 1); var o = Vector3.ProjectOnPlane(to, d).normalized; var k = s + d * (la * c) + o * (la * Mathf.Sqrt(1 - c * c)); t = s + d * L; a.position = s; a.rotation = Quaternion.FromToRotation(Vector3.down, k - s); b.position = k; b.rotation = Quaternion.FromToRotation(Vector3.down, t - k); return t; } }
    readonly Limb[] legs = new Limb[2], arms = new Limb[2]; readonly Transform[] feet = new Transform[2], palms = new Transform[2]; Transform body, head; readonly GameObject[] tools = new GameObject[7]; GameObject jet; readonly GameObject[] load = new GameObject[4];

    public const int IdChefe = 211;
    public static Mate Make(int id, string nick, Vector3 at, Look visual = null) {
        var m = new GameObject("Vizinho " + id).AddComponent<Mate>(); m.id = id; m.nick = nick; m.look = visual ?? (id == IdChefe ? Look.Chefe : Look.Of(nick)); m.goal = at; m.transform.position = at; m.Model(); return m;
    }
    void Model() { Look.Low = look.lowpoly; try { Parts(); Psx.Mark(transform); } finally { Look.Low = false; } }
    /// Troca de nome sem sair do lugar: o boneco é refeito, o que ele segura, carrega ou dirige continua com ele.
    public void Rename(string n) {
        if (n == nick) return; nick = n; look = Look.Of(n); for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject); if (own != null) foreach (var q in own) Destroy(q);
        own = null; psx = null; rear = null; jet = null; System.Array.Clear(tools, 0, tools.Length); System.Array.Clear(load, 0, load.Length); shaped = false; shape = default; tickSeen = emTick = -1; Model();
    }
    void OnEnable() => Psx.People++; void OnDisable() => Psx.People--;
    Transform rear; public Boneco psx; int tickSeen = -1; float strike = -9, seconds; bool was; public bool hitting;
    /// Tecla V de quem está do outro lado: começa um golpe, um de cada vez.
    public void Strike(bool on) { hitting = on; if (on && !was && Time.time - strike > Boneco.Golpe) { strike = Time.time; landed = false; } was = on; } public bool landed = true; public float Since => Time.time - strike; public float queda; public bool Striking => Time.time - strike < Boneco.Golpe;
    /// Boneco no estilo PS1: as mesmas juntas do outro, com malha e poses próprias.
    void PsxParts() {
        own = new List<Mesh>(); psx = new Boneco(transform, look.big, look.bald, look.strong, look.small, look.molde); body = psx.body; head = psx.head; for (int i = 0; i < 2; i++) { legs[i] = new Limb { a = psx.thigh[i], b = psx.shin[i], la = psx.la, lb = psx.lb }; arms[i] = new Limb { a = psx.arm[i], b = psx.fore[i], la = psx.ua, lb = psx.ub }; feet[i] = psx.boot[i]; palms[i] = new GameObject("Mao").transform; palms[i].SetParent(transform, false); } Eyes();
    }
    /// Quanto o Trevisol é mais baixo. Só o desenho desce: a mira, o alcance e a colisão são os mesmos de todos.
    public const float Short = .90f; float Gaze => (ride && ride.kind == U.Bike ? 1.84f - (look.small ? .33f : 0) : look.small ? .76f : 1.62f); public float Tag => look.small ? (ride && ride.kind == U.Bike ? 1.72f : 1.14f) : 2.02f; public float Far => look.small ? .3f : .55f;
    void Eyes() { eye = new GameObject("Olhar").transform; eye.SetParent(transform, false); eye.localPosition = new Vector3(0, Gaze, 0); var hand = new GameObject("Ferramenta").transform; hand.SetParent(eye, false); hand.localPosition = new Vector3(.3f, -.36f, look.small ? .32f : .5f); World.MakeTools(hand, tools, out jet); jet.SetActive(false); Show(); }
    /// Doze poses por segundo, sem meio-termo.
    void PsxStep(bool bike, int way) {
        seconds += Time.deltaTime; int t = Mathf.FloorToInt(seconds * Mathf.Max(1, Psx.A.quadros)); if (t == tickSeen) return; tickSeen = t; bool busy = bike || carry > 0 || tool > 0 || held.Count > 0 || ride || modo == 245;
        if (Striking) psx.Pose(Boneco.Modo.Atacar, Boneco.Tick(Time.time - strike), 0); else if (busy) { psx.Free(); Stand(bike, way); } else psx.Pose(amount > .12f ? Boneco.Modo.Andar : Boneco.Modo.Parado, Boneco.Tick(seconds), gait * way, Mathf.Clamp(tilt, -35, 30));
    }
    void Parts() {
        if (look.psx) { PsxParts(); return; }
        Color c = Tint; var skin = World.Plain(look.skin, .35f); var shirt = World.Plain(look.shirt ?? c * .8f, .2f); var jeans = World.Plain(look.trousers ?? new Color(.07f, .1f, .18f), .15f); var boot = World.Plain(new Color(.1f, .06f, .035f), .4f); var dark = World.Plain(new Color(.03f, .03f, .035f), .45f); var tape = World.Plain(new Color(.8f, .82f, .7f), .6f);
        body = new GameObject("Corpo").transform; body.SetParent(transform, false); body.localScale = new Vector3(look.wide, 1, look.wide);
        int sg = look.lowpoly ? 10 : 30; own = new List<Mesh> { look.lowpoly ? Look.Round(10, .165f, .9f, .17f, 1.06f, .195f, 1.27f, .194f, 1.38f, .13f, 1.45f, .06f, 1.485f, .05f, 1.505f) : Look.Round(sg, .165f, .9f, .165f, .96f, .167f, 1.02f, .175f, 1.1f, .185f, 1.2f, .191f, 1.28f, .19f, 1.34f, .182f, 1.385f, .163f, 1.42f, .13f, 1.447f, .094f, 1.467f, .066f, 1.485f, .056f, 1.503f, .05f, 1.505f), Look.Round(sg, 0, .78f, .07f, .785f, .13f, .805f, .16f, .845f, .168f, .9f, .165f, .92f) }; World.Part(body, own[1], Vector3.zero, jeans).localScale = new Vector3(1.08f, 1, .7f); rear = look.Rear(body, jeans); var tr = World.Part(body, own[0], Vector3.zero, shirt); tr.localScale = new Vector3(1.08f, 1, .7f);
        var bt = World.Part(body, Look.Turn(26, .15f, .885f, .182f, .885f, .182f, .94f, .15f, .94f), Vector3.zero, dark); bt.localScale = new Vector3(1.08f, 1, .7f); World.Part(body, Geo.Box(new Vector3(.055f, .045f, .012f), .004f), new Vector3(0, .912f, .13f), tape);
        foreach (float y in new[] { 1.08f, 1.24f }) World.Part(body, Look.Turn(26, .15f, y, y < 1.1f ? .177f : .192f, y, y < 1.1f ? .18f : .193f, y + .035f, .15f, y + .035f), Vector3.zero, tape).localScale = new Vector3(1.09f, 1, .72f);
        World.Part(body, Geo.Box(new Vector3(.3f, .085f, .012f), .004f), new Vector3(0, 1.345f, -.137f), dark); World.Text(nick.ToUpper(), body, new Vector3(0, 1.345f, -.146f), Quaternion.identity, Mathf.Min(.055f, .4f / Mathf.Max(4, nick.Length)), Color.white);
        World.Part(body, Geo.Cyl(.05f, .12f, .01f), new Vector3(0, 1.51f, 0), skin);
        head = new GameObject("Cabeca").transform; head.SetParent(transform, false); head.localPosition = new Vector3(0, 1.54f, 0);
        own.AddRange(look.Build(head, c));
        Limb Two(string n, float la, float lb, float r0, float r1, float r2, Material ma, Material mb) { var l = new Limb { la = la, lb = lb }; l.a = new GameObject(n).transform; l.b = new GameObject(n + "2").transform; l.a.SetParent(transform, false); l.b.SetParent(transform, false); World.Part(l.a, Look.Turn(16, 0, -la - r1, r1 * .7f, -la - r1 * .7f, r1, -la, r0, 0, r0 * .7f, r0 * .7f, 0, r0), Vector3.zero, ma); World.Part(l.b, Look.Turn(16, 0, -lb, r2, -lb, r1 * .96f, 0, r1 * .7f, r1 * .7f, 0, r1), Vector3.zero, mb); return l; }
        for (int i = 0; i < 2; i++) {
            legs[i] = Two("Perna", .42f + look.tall / 2, .42f + look.tall / 2, .085f, .064f, .055f, jeans, jeans); float fat = look.lowpoly ? look.wide * 1.08f : 1; arms[i] = Two("Braco", .29f, .27f, .058f * fat, .043f * fat, .034f * fat, shirt, skin);
            feet[i] = new GameObject("Bota").transform; feet[i].SetParent(transform, false); World.Part(feet[i], Geo.Box(new Vector3(.1f, .1f, .25f), .035f), new Vector3(0, -.03f, .045f), boot); World.Part(feet[i], Geo.Cyl(.062f, .1f, .015f), new Vector3(0, .05f, 0), boot);
            palms[i] = new GameObject("Mao").transform; palms[i].SetParent(transform, false); World.Part(palms[i], Look.Turn(14, 0, -.05f, .032f, -.03f, .038f, 0, .03f, .035f, 0, .048f), Vector3.zero, World.Plain(new Color(.55f, .36f, .14f), .25f));
        }
        Eyes();
    }
    void OnDestroy() { if (own != null) foreach (var m in own) Destroy(m); }
    /// Parado de pé, para o retrato.
    public void Freeze() { enabled = false; if (psx != null) { psx.Pose(Boneco.Modo.Parado, 0, 0); psx.head.localRotation = Quaternion.identity; } else Stand(false, 1); }
    void Show() {
        bool cart = ride && ride.kind == U.Feira; for (int i = 0; i < tools.Length; i++) if (tools[i] && tools[i].activeSelf != (i == tool && carry == 0 && !cart && Dancing == 0)) tools[i].SetActive(!tools[i].activeSelf);
        for (int k = 1; k < 4; k++) { if (carry == k && !load[k]) { load[k] = new GameObject("Carga"); load[k].transform.SetParent(transform, false); load[k].transform.localPosition = new Vector3(0, look.small ? .30f : .62f, look.small ? .60f : .72f); World.Model(load[k].transform, k, false); if (k == 3) load[k].transform.localScale = Vector3.one * .62f; } if (load[k] && load[k].activeSelf != (carry == k)) load[k].SetActive(carry == k); }
    }
    /// Posição nova que chegou pela rede.
    public void Pose(Vector3 p, float y, float pt) { goal = p; yaw = y; pitch = Mathf.Clamp(pt, -85, 85); if (!placed || (p - transform.position).sqrMagnitude > 16) { placed = true; transform.position = p; transform.rotation = Quaternion.Euler(0, y, 0); tilt = pitch; } }
    /// Largou a kombi: ela fica onde estava, sem pular para o lugar onde a pessoa desceu.
    public bool Desce() { if (!ride || ride.kind != U.Frete) return false; Mount(null); return true; }
    public void Mount(Vehicle v) { if (ride == v) return; if (ride) { transform.position = goal; Carry(); if (ride.kind == U.Andaime) { ride.height = 0; if (ride.lift) ride.lift.localPosition = Vector3.zero; World.Scissor(ride); } } ride = v; }
    void Carry() {
        if (!ride) return; var p = transform.position; if (ride.kind == U.Andaime) { ride.height = height; ride.transform.position = new Vector3(p.x, 0, p.z); ride.lift.localPosition = Vector3.up * height; World.Scissor(ride); }
        else ride.transform.SetPositionAndRotation(new Vector3(p.x, Mathf.Max(0, p.y - .05f), p.z) + (ride.kind == U.Feira ? transform.forward * 1.05f : Vector3.zero), transform.rotation);
    }
    void Update() => Step();
    /// 0 a pé; 245 tirolesa, 246 estilingue, 247 Olho voador, 249 a 254 assento da caçamba.
    public int modo; bool sumido;
    void Some() { bool on = !guide && ride && ride.kind == U.Frete; if (on == sumido) return; sumido = on; foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = on; }
    public void Step() {
        Some(); float dt = Time.deltaTime, f = guide ? 1 : 1 - Mathf.Exp(-dt * 16); var was = transform.position; transform.position = Vector3.Lerp(was, goal, f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-queda, yaw, 0), f); tilt = Mathf.Lerp(tilt, pitch, f); eye.localRotation = guide ? guide.localRotation : Quaternion.Euler(tilt, 0, 0);
        bool bike = ride && ride.kind == U.Bike; eye.localPosition = new Vector3(0, Gaze, 0); if (!guide) Carry(); Show(); Lampeja(); if (jet.activeSelf != wet) jet.SetActive(wet); if (wet) { float len = Up.JetLen[Game.I.Lv(U.Jato)]; if (Physics.Raycast(eye.position, eye.forward, out var w, len, Player.Mask, QueryTriggerInteraction.Ignore)) len = w.distance; jet.transform.localScale = new Vector3(1, 1, len); }
        var d = transform.position - was; d.y = 0; float v = dt > 0 ? d.magnitude / dt : 0; gait += d.magnitude * (bike ? 2.2f : 3.4f) / transform.localScale.z; amount = Mathf.Lerp(amount, Mathf.Clamp01(v / 2.4f), 1 - Mathf.Exp(-dt * 9)); int way = v < .05f || Vector3.Dot(d, transform.forward) >= -.2f * d.magnitude ? 1 : -1; if (Dancing > 0) DanceStep(); else if (psx != null) PsxStep(bike, way); else Stand(bike, way);
    }
    void Stand(bool bike, int way) {
        bool low = look.small; float up = look.tall + (bike ? (low ? .78f : .2f) : Mathf.Abs(Mathf.Cos(gait)) * .02f * amount - .02f); body.localPosition = new Vector3(0, up, 0); body.localRotation = Quaternion.Euler(bike ? 12 : 4 * amount, 0, 0); head.localPosition = new Vector3(0, (low ? .635f : 1.54f) + up, bike ? .2f : .02f * amount); head.localRotation = Quaternion.Euler(Mathf.Clamp(tilt, -45, 40), 0, 0);
        if (rear) { rear.localRotation = Quaternion.Euler(0, Mathf.Sin(gait) * 7 * amount, Mathf.Sin(gait) * 9 * amount); rear.localScale = new Vector3(1, 1 + .06f * amount * Mathf.Cos(gait * 2), 1); }
        Vector3 At(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z)); bool cart = ride && (ride.kind == U.Feira || ride.kind == U.Empilhadeira), both = carry > 0 || cart || bike, one = tool > 0 || held.Count > 0;
        for (int i = 0; i < 2; i++) {
            int s = i == 0 ? -1 : 1; float g = gait * way + i * Mathf.PI; float lx = psx != null ? psx.HipX : .09f; var foot = bike ? At(s * .1f, .3f + .13f * Mathf.Sin(g), .12f + .13f * Mathf.Cos(g)) : At(s * (lx + .01f), .1f + Mathf.Max(0, Mathf.Sin(g)) * (low ? .05f : .13f) * amount, Mathf.Cos(g) * (low ? .10f : .27f) * amount); foot = legs[i].Bend(At(s * lx, (low ? .29f : psx != null ? .92f : .87f) + up, 0), foot, transform.forward); feet[i].SetPositionAndRotation(foot, transform.rotation * Quaternion.Euler(bike ? 0 : Mathf.Cos(g) * -14 * amount, s * 5, 0));
            var hand = both ? At(s * (carry > 0 ? .33f : .24f), carry > 0 ? (low ? .42f : .85f) : bike ? 1.14f : .98f, carry > 0 ? .42f : bike ? .46f : .5f) : one && i == 1 ? eye.TransformPoint(new Vector3(.3f, -.37f, low ? .28f : .46f)) : held.Count > 1 && i == 0 ? eye.TransformPoint(new Vector3(-.3f, -.4f, low ? .28f : .46f)) : At(s * (psx != null && psx.Gordo ? .50f : look.molde == "cattani" ? .31f : look.molde == "biel" ? .20f : look.big ? .45f : look.strong ? .39f : .27f), low ? .26f : look.big || look.strong || psx != null && psx.Gordo ? .96f : .9f, .04f - Mathf.Cos(g) * .2f * amount); if (Striking && !both) { float k = Boneco.Tick(Time.time - strike) / Boneco.Golpe; hand = k < .36f ? At(s * .32f, 1.75f, .1f) : k < .66f ? At(s * .14f, 1.3f, .6f) : hand; }
            if (modo == 245) hand = At(s * .16f, 2.12f, .08f); hand = arms[i].Bend(At(s * .205f * look.wide, (low ? .48f : 1.38f) + up, bike ? .1f : 0), hand, transform.rotation * new Vector3(s * .5f, -1, -.6f)); palms[i].SetPositionAndRotation(hand, arms[i].b.rotation);
        }
    }
    void LateUpdate() {
        if (modo >= 249 && Kombi.I) transform.position = World.Assento(modo - 249); if (held.Count == 0) return; var me = transform.position; World.Reach(me); var cart = ride && ride.kind == U.Feira ? ride.transform : null;
        for (int i = 0; i < held.Count; i++) held[i].cable.Pin(held[i].end, World.Hand(me, Player.HandAt(i, held.Count, tool, transform, eye, cart, Far, look.small)));
    }
}

/// Tela da sala, nomes em cima das cabeças.
public partial class Game {
    string nick = "", roomMsg = "";
    float strikeT = -9; public int MyId => myId; public int Punch => Time.time - strikeT < .4f ? 16 : 0;
    /// Tecla V: um encontrão. Quem estiver logo à frente é empurrado de leve e solta os cabos (Encontrao.cs).
    public void Strike() { if (Time.time - strikeT < Boneco.Golpe) return; strikeT = Time.time; landed = false; Sound(95, .35f); }
    public float Kick { get { float k = (Time.time - strikeT) / Boneco.Golpe; return k < 0 || k > 1 ? 0 : k < .3f ? -5 * k / .3f : k < .42f ? Mathf.Lerp(-5, 8, (k - .3f) / .12f) : Mathf.Lerp(8, 0, (k - .42f) / .4f); } }
    static string CleanName(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if (!char.IsControl(c) && !char.IsSurrogate(c) && c != '<' && c != '>' && c != '|' && b.Length < 14) b.Append(c); return b.ToString().Trim(); }
    public string MyName { get { if (Online && given != "") return given; var n = CleanName(nick); return n == "" ? "Vizinho" : n; } }
    string Field(Rect r, string v, int max, string hint) {
        bool h = Over(r); Fill(new Rect(r.x + 1, r.y + 4, r.width, r.height), new Color(.2f, .08f, 0, .3f), 5); Fill(r, h ? Color.white : Creme, 5); Edge(r, Tinta, 2, 5); GUI.skin.settings.cursorColor = Tinta; GUI.skin.settings.selectionColor = new Color(1, .75f, .2f, .6f); var s = new GUIStyle(St(28, TextAnchor.MiddleLeft, 3)) { padding = new RectOffset(14, 10, 0, 0), wordWrap = false, clipping = TextClipping.Clip }; s.normal.textColor = Tc(Tinta);
        if (v == "") T(new Rect(r.x + 14, r.y, r.width - 20, r.height), hint, 24, Apag, TextAnchor.MiddleLeft, 3); return GUI.TextField(r, v, max, s);
    }
    void Person(Rect r, int id, string name, string note, float keep = 0) { float z = r.height; var q = new Rect(r.x + 2, r.y, z, z); Face(q, name, id, 7); T(new Rect(r.x + z + 12, r.y, r.width - z - 16 - keep, r.height), name + note, 28, Tinta, TextAnchor.MiddleLeft, 3); }
    bool Tag2(Rect k, string t, Color c, bool on = true) { bool h = on && Over(k); Fill(k, h ? Ama : A(Creme, on ? 1 : .5f), 5); Edge(k, A(Tinta, on ? 1 : .35f), 2, 5); T(k, t, 23, on ? c : Apag, TextAnchor.MiddleCenter, 3); return on && Hit(k); }
    void Face(Rect q, string name, int id, float round) { Fill(q, Mate.TintOf(id), round); var t = name == "" ? null : Studio.Of(name, id); if (t) GUI.DrawTexture(q, t, ScaleMode.ScaleAndCrop, false, 0, Color.white, 0, round); Edge(q, Tinta, 2, round); }
    bool Named => CleanName(nick) != "";
    void RoomUI() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .34f)); var r = new Rect(W / 2 - 560, 96, 1120, 830); Turn(-.4f, r.center); Sheet(r, "cartolina", 1, .7f); Tape(r.x + 26, r.y + 14, -42, 130); Tape(r.xMax - 26, r.y + 14, 42, 130);
        Ts(new Rect(r.x, r.y + 26, r.width, 64), "SERVIÇO EM TURMA", 50, Verm, TextAnchor.MiddleCenter, 2, Hx(0xffc92e), 3); T(new Rect(r.x + 60, r.y + 92, r.width - 120, 36), "Até " + Most + " pessoas no mesmo galpão, com o mesmo dinheiro e a mesma vendinha.", 27, Tinta, TextAnchor.MiddleCenter, 3);
        if (Online) RoomOpen(r); else RoomPick(r); if (roomMsg != "") T(new Rect(r.x + 60, r.y + 668, r.width - 120, 46), roomMsg, 27, Verm, TextAnchor.MiddleCenter, 3); if (screen != Screen2.Room) return;
        if (Online) { if (Plank(new Rect(r.center.x - 420, r.y + 722, 400, 84), Hosting ? "FECHAR A SALA" : "SAIR DA SALA", "tabua", 29, true, .4f)) leaveSoon = ""; if (Plank(new Rect(r.center.x + 20, r.y + 722, 400, 84), "VOLTAR AO SERVIÇO", "tabuaverde", 29, true, -.4f)) Open(Screen2.None); }
        else if (Plank(new Rect(r.center.x - 170, r.y + 722, 340, 84), "VOLTAR", "tabua", 30, true, .4f)) Open(Screen2.Menu); Flat();
    }
    void RoomPick(Rect r) {
        float x = r.x + 60, y = r.y + 142; bool named = Named; var f0 = new Rect(x, y, 168, 168); if (named) Face(f0, CleanName(nick), 1, 12); else { Fill(f0, new Color(1, 1, 1, .45f), 12); Edge(f0, Tinta, 2, 12); T(f0, "?", 90, Apag, TextAnchor.MiddleCenter, 3); }
        T(new Rect(x + 188, y - 4, 280, 44), "Seu nome", 32, Tinta, TextAnchor.MiddleLeft, 3); var n = Field(new Rect(x + 188, y + 42, 282, 54), nick, 14, "Escreva aqui"); if (n != nick) { nick = CleanName(n) == n.Trim() ? n : CleanName(n); PlayerPrefs.SetString("nick", nick); }
        T(new Rect(x + 188, y + 102, 282, 66), named ? "O nome escolhe o seu personagem." : "Sem nome não dá para abrir nem entrar.", 25, named ? Tinta : Verm, TextAnchor.UpperLeft, 3);
        var a = new Rect(x, r.y + 328, 470, 328); Sheet(a, "pardo", 1, .4f); T(new Rect(a.x, a.y + 12, a.width, 44), "Abrir a minha sala", 35, Azul, TextAnchor.MiddleCenter, 3); T(new Rect(a.x + 30, a.y + 60, a.width - 60, 140), "Escolha o save. Os amigos entram nele, e o progresso fica guardado no seu computador.", 25, Tinta, TextAnchor.UpperLeft, 3); for (int k = 0; k < Slots3; k++) if (Chip(new Rect(a.x + 30 + k * 140, a.y + 130, 130, 66), "Save " + (k + 1) + "\n" + Brief(k), k == roomPick) && joining == null) roomPick = k;
        if (Plank(new Rect(a.x + 45, a.yMax - 118, a.width - 90, 90), "ABRIR SALA", "tabuavermelha", 34, named && joining == null, -.5f)) Swap(roomPick, () => hostSoon = true);
        var b = new Rect(r.xMax - 560, r.y + 150, 500, 506); Sheet(b, "papel", 1, .4f); T(new Rect(b.x + 24, b.y + 12, b.width - 48, 44), "Convites que você recebeu", 35, Azul, TextAnchor.MiddleCenter, 3); int i = 0;
        foreach (var c in Vapor.invites) { var q = new Rect(b.x + 20, b.y + 72 + i++ * 78, b.width - 40, 68); Fill(q, new Color(1, 1, 1, .55f), 6); Edge(q, Tinta, 2, 6); T(new Rect(q.x + 16, q.y, 270, 68), "Sala de " + c.name, 29, Tinta, TextAnchor.MiddleLeft, 3); if (Plank(new Rect(q.xMax - 164, q.y + 8, 152, 50), joining != null ? "..." : "ENTRAR", "tabuaverde", 25, named && joining == null, .3f)) { JoinSteam(c.lobby); break; } }
        if (i == 0) { T(new Rect(b.x + 40, b.y + 84, b.width - 80, 150), "Só entra na sala quem é convidado pela Steam. Peça ao dono da sala para convidar você.", 30, Tinta, TextAnchor.UpperLeft, 3); T(new Rect(b.x + 40, b.y + 224, b.width - 80, 90), SteamOk ? "O convite aparece aqui e na conversa da Steam" + new string('.', 1 + (int)(Time.realtimeSinceStartup * 2) % 3) : "", 26, Apag, TextAnchor.UpperLeft, 3); }
        if (!SteamOk) T(new Rect(b.x + 40, b.y + 392, b.width - 80, 90), "Abra o Steam neste computador e entre na sua conta para receber convites.", 27, Verm, TextAnchor.MiddleLeft, 3);
    }
    bool steamInTest; bool SteamOk => Vapor.On || steamInTest; bool LobbyOk => Vapor.Ready || steamInTest; int friendPage;
    void RoomOpen(Rect r) {
        var a = new Rect(r.x + 60, r.y + 142, Hosting ? 490 : 1000, 516); Sheet(a, "papel", 1, .4f); T(new Rect(a.x, a.y + 10, a.width, 44), Hosting ? "Na sua sala: Save " + (slot + 1) : "Sala de " + HostNick, 36, Azul, TextAnchor.MiddleCenter, 3); int i = 0; var l = new List<(int id, string name, string note, Mate m)> { (myId, MyName, Hosting ? "  (você, dono)" : "  (você)", null) }; foreach (var m in mates) l.Add((m.id, m.nick, m.id == 1 ? "  (dono da sala)" : "", m)); l.Sort((p, q) => p.id.CompareTo(q.id));
        foreach (var p in l) { var q = new Rect(a.x + 20, a.y + 58 + i++ * 46, a.width - 40, 42); Person(q, p.id, p.name, p.note, p.m ? Hosting ? 196 : 104 : 156); if (!p.m) { if (Tag2(new Rect(q.xMax - 148, q.y + 4, 144, 34), "trocar nome", Azul)) { OpenName(); return; } continue; } bool off = hushed.Contains(p.name); if (Tag2(new Rect(q.xMax - (Hosting ? 188 : 96), q.y + 4, 92, 34), off ? "ouvir" : "calar", off ? Verde : Tinta)) Hush(p.m); if (Hosting && Tag2(new Rect(q.xMax - 90, q.y + 4, 86, 34), "tirar", Verm)) kickSoon = p.m; }
        for (; i < Most; i++) T(new Rect(a.x + 76, a.y + 58 + i * 46, a.width - 100, 42), "lugar livre", 26, A(Apag, .8f), TextAnchor.MiddleLeft, 3); T(new Rect(a.x + 24, a.y + 430, a.width - 48, 76), Hosting ? "Pode voltar ao serviço: a sala continua aberta e quem chegar aparece no galpão." : "O progresso fica com o dono da sala. O seu galpão continua guardado aqui, do jeito que estava.", 24, Tinta, TextAnchor.MiddleLeft, 3); if (!Hosting) return;
        var b = new Rect(r.xMax - 550, r.y + 142, 490, 516); Sheet(b, "pardo", 1, .4f); T(new Rect(b.x, b.y + 10, b.width, 44), "Convidar pela Steam", 36, Azul, TextAnchor.MiddleCenter, 3); string dots = new string('.', 1 + (int)(Time.realtimeSinceStartup * 2) % 3); Vapor.Friends(); var f = Vapor.friends; string say = !SteamOk ? "Abra o Steam neste computador e entre na sua conta. Os amigos aparecem aqui sozinhos." : !LobbyOk ? "Preparando a sala na Steam" + dots : f.Count == 0 ? "Nenhum amigo da Steam está on-line agora. Quem entrar aparece aqui." : "";
        if (say != "") { T(new Rect(b.x + 36, b.y + 90, b.width - 72, 150), say, 29, SteamOk ? Tinta : Verm, TextAnchor.UpperLeft, 3); return; }
        const int Rows = 7; int pages = (f.Count + Rows - 1) / Rows; friendPage = Mathf.Clamp(friendPage, 0, pages - 1); for (int k = 0; k < Rows && friendPage * Rows + k < f.Count; k++) {
            var p = f[friendPage * Rows + k]; var q = new Rect(b.x + 20, b.y + 58 + k * 46, b.width - 40, 42); bool here = p.version != "", same = p.version == Application.version, inside = mates.Exists(m => m.link is Cano c && c.from == p.id), wait = Vapor.Waiting(p.id); Fill(q, new Color(1, 1, 1, here ? .55f : .25f), 6); Fill(new Rect(q.x + 12, q.y + 15, 12, 12), here ? Verde : Apag, 6);
            string note = here && !same ? "  (versão " + p.version + ")" : ""; T(new Rect(q.x + 34, q.y, q.width - 170, 42), p.name + note, 27, here ? Tinta : Hx(0x5a4630), TextAnchor.MiddleLeft, 3); if (Tag2(new Rect(q.xMax - 126, q.y + 4, 120, 34), inside ? "na sala" : wait ? "convidado" : "convidar", Verm, !inside && !wait)) { if (steamInTest) continue; if (!Vapor.Invite(p.id)) roomMsg = "A Steam não mandou o convite. Tente de novo."; }
        }
        if (pages > 1) { if (Tag2(new Rect(b.x + 20, b.y + 384, 110, 36), "« antes", Tinta, friendPage > 0)) friendPage--; T(new Rect(b.x + 140, b.y + 384, b.width - 280, 36), (friendPage + 1) + " de " + pages, 25, Tinta, TextAnchor.MiddleCenter, 3); if (Tag2(new Rect(b.xMax - 130, b.y + 384, 110, 36), "mais »", Tinta, friendPage < pages - 1)) friendPage++; }
        T(new Rect(b.x + 24, b.y + 426, b.width - 48, 84), "Bolinha verde: está com o jogo aberto. Os outros precisam abrir antes de aceitar.", 24, Tinta, TextAnchor.MiddleLeft, 3);
    }
    void Nicks() { float k = Screen.height / H; foreach (var m in mates) { var q = player.cam.WorldToScreenPoint(m.transform.position + Vector3.up * m.Tag); if (q.z < .7f || q.z > 60) continue; float x = q.x / k, y = H - q.y / k; int f = Mathf.RoundToInt(Mathf.Lerp(30, 19, q.z / 16)); float over = y; if (m.Dancing > Emote.PerPage) { var foot = player.cam.WorldToScreenPoint(m.transform.position + Vector3.down * .15f); if (foot.z > .7f) { x = foot.x / k; y = Mathf.Min(H - foot.y / k, H - 190); } } /* quem faz meme ou gesto tem falas na cabeça: o nome vai para os pés */ if (Role9(m.id) != "") Ts(new Rect(x - 150, y + f * .32f, 300, 26), Role9(m.id), Mathf.RoundToInt(f * .66f), Creme, TextAnchor.MiddleCenter, 0, new Color(0, 0, 0, .85f)); Ts(new Rect(x - 150, y - 20, 300, 40), m.nick, f, Color.Lerp(m.Tint, Color.white, .45f), TextAnchor.MiddleCenter, 1, new Color(0, 0, 0, .85f)); Balloon(q.x / k, over - 24, q.z, m.said, m.saidT); } if (player.Third && player.me) { var q = player.cam.WorldToScreenPoint(player.me.transform.position + Vector3.up * player.me.Tag); if (q.z > .7f) Balloon(q.x / k, H - q.y / k - 4, q.z, mySaid, mySaidT); } foreach (var m in Dancers()) Words(m); }
}
