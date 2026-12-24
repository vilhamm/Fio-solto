using System.Collections.Generic;
using UnityEngine;

/// O boneco fazendo um emote.
public partial class Mate {
    int emote, emTick = -1; byte emRaw; float emT0; Corpo shape; bool shaped;
    /// Qual emote está valendo agora. Com carga, cabo na mão ou veículo não tem dança.
    public int Dancing => emote > 0 && carry == 0 && !ride && held.Count == 0 ? emote : 0; public float DanceTime => Time.time - emT0; public Vector3 Crown => head.position; public byte EmoteRaw => emRaw;
    /// Número do emote; o bit de cima muda a cada novo começo, para repetir o mesmo valer.
    public void Dance(byte raw) {
        if (raw == emRaw) return; emRaw = raw; int id = raw & 127; emote = id <= Emote.Count ? id : 0; emTick = tickSeen = -1; emT0 = Time.time; if (emote == 0) return;
        void Same(Mate m) { if (m && m != this && m.Dancing == emote && (m.transform.position - transform.position).sqrMagnitude < 64 && m.emT0 < emT0) emT0 = m.emT0; } foreach (var m in Game.I.mates) Same(m); Same(Game.I.player.me); // quem entra na roda pega o passo de quem já está dançando
    }
    public Corpo Shape() {
        if (shaped) return shape; shaped = true; if (psx != null) return shape = psx.Medidas;
        return shape = new Corpo { hip = .87f + look.tall, waist = 0, neck = .67f, la = .42f + look.tall / 2, lb = .42f + look.tall / 2, ua = .29f, ub = .27f, hipX = .09f, armX = .205f * look.wide, armY = .51f, ankle = .1f, wide = Mathf.Max(1, look.wide), fat = 0, seat = .16f };
    }
    void DanceStep() { int fr = Mathf.FloorToInt(DanceTime * Mathf.Max(1, Psx.A.quadros)); if (psx != null) { if (fr == emTick) return; emTick = fr; } Act(emote, psx != null ? Boneco.Tick(DanceTime) : DanceTime); }
    /// Põe as juntas na pose do emote no segundo t.
    public void Act(int id, float t) {
        var g = Emote.Of(id).At(t, Shape()); float lift = psx != null ? psx.hipY : .87f; if (psx != null) { body.localRotation = g.P; body.localPosition = g.H - g.P * new Vector3(0, lift, 0); psx.chest.localPosition = new Vector3(0, psx.waist, 0); psx.chest.localRotation = Quaternion.Inverse(g.P) * g.R; } else { body.localRotation = g.R; body.localPosition = g.H - g.R * new Vector3(0, lift, 0); if (rear) { rear.localRotation = Quaternion.identity; rear.localScale = Vector3.one; } }
        head.localPosition = g.crown; head.localRotation = g.F; for (int i = 0; i < 2; i++) { void Set(Transform x, Vector3 p, Quaternion q) { x.localPosition = p; x.localRotation = q; } Set(arms[i].a, g.shoulder[i], g.upper[i]); Set(arms[i].b, g.bend[i], g.lower[i]); Set(palms[i], g.wrist[i], g.lower[i]); Set(legs[i].a, g.hipJ[i], g.thigh[i]); Set(legs[i].b, g.kneeJ[i], g.shin[i]); Set(feet[i], g.ankle[i], g.boot[i]); }
    }
}
public partial class Boneco {
    public Corpo Medidas => new Corpo { hip = la + lb + .08f, waist = waist - hipY, neck = neckY + .035f - waist, la = la, lb = lb, ua = ua, ub = ub, hipX = HipX, armX = ArmX, armY = ArmY, ankle = .08f, wide = Gordo ? 1.5f : molde == "cattani" ? 1.08f : molde == "biel" ? .84f : big ? 1.38f : strong ? 1.12f : small ? 1.12f : 1, fat = Gordo ? .34f : molde == "cattani" ? .07f : big ? .26f : strong ? .17f : small ? .14f : 0, seat = Gordo ? .21f : molde == "biel" ? .11f : big ? .19f : .15f };
}

/// A roda de emotes (tecla Z), as falas em cima da cabeça de quem dança e a música.
public partial class Game {
    int emPage, emLast, emHints; readonly Dictionary<int, AudioSource> discos = new Dictionary<int, AudioSource>(); static readonly Dictionary<int, float> miss = new Dictionary<int, float>();
    /// Todos os bonecos dançando perto, inclusive o de quem joga.
    IEnumerable<Mate> Dancers() { if (player && player.me && player.Dancing && player.me.Dancing > 0) yield return player.me; foreach (var m in mates) if (m.Dancing > 0) yield return m; }
    Mate Partner() { Mate best = null; float far = 10; foreach (var m in mates) if (m.Dancing > 0) { float d = Vector3.Distance(m.transform.position, player.transform.position); if (d < far) { far = d; best = m; } } return best; }
    string DanceNo => player.ride ? "Desça primeiro para dançar." : carry > 0 || Bearing ? "Largue o que está carregando para dançar." : held.Count > 0 ? "Solte os cabos para dançar." : "";
    void Wheel() { var no = DanceNo; if (no != "") { Buzz(no); return; } Open(Screen2.Emote); }
    public bool PlayEmote(int id) {
        if (Emote.Of(id) == null) return false; var no = DanceNo; if (screen == Screen2.Emote) Open(Screen2.None); if (no != "") { Buzz(no); return false; } emLast = id; player.Dance(id); if (emHints++ < 2) Say("Para parar, é só andar. O mouse gira a câmera."); return true;
    }
    void EmoteKeys() {
        for (int i = 0; i < Emote.PerPage; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { PlayEmote(emPage * Emote.PerPage + i + 1); return; }
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) { var p = Partner(); if (p) PlayEmote(p.Dancing); return; } float w = Input.mouseScrollDelta.y; int n = Emote.Pages.Length; if (w < 0 || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) { emPage = (emPage + 1) % n; Sound(620, .04f); } else if (w > 0 || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) { emPage = (emPage + n - 1) % n; Sound(560, .04f); }
    }
    static readonly Color[] PageCol = { Hx(0xd8432b), Hx(0x2f74b5), Hx(0x3d8b45) };
    Rect Slot(int i) { float a = (i * 45 - 90) * Mathf.Deg2Rad; return new Rect(W / 2 + Mathf.Cos(a) * 392 - 104, H / 2 + 26 + Mathf.Sin(a) * 338 - 98, 208, 196); } Rect PageTab(int i) => new Rect(W / 2 - 118, H / 2 - 78 + i * 50, 236, 44); Rect JoinBtn => new Rect(W / 2 - 124, H / 2 + 86, 248, 58);
    void EmoteUI() {
        Fill(new Rect(0, 0, W, H), new Color(.05f, .02f, 0, .42f)); int hit = 0; float t = Time.realtimeSinceStartup; for (int i = 0; i < Emote.PerPage; i++) {
            int id = emPage * Emote.PerPage + i + 1; var e = Emote.Of(id); if (e == null) continue; var r = Slot(i); bool h = Over(r); if (h) r = new Rect(r.x - 7, r.y - 7, r.width + 14, r.height + 14); Turn((i * 37 % 5 - 2) * .7f, r.center); Sheet(r, h ? "papel" : "cartolina", 1, h ? .8f : .55f); if (h || id == emLast) Edge(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), A(PageCol[emPage], h ? 1 : .45f), 3, 5);
            Stick(new Rect(r.x + 14, r.y + 12, r.width - 28, r.height - 56), id, t, PageCol[emPage]); T(new Rect(r.x + 8, r.yMax - 46, r.width - 16, 38), e.name, 29, Tinta, TextAnchor.MiddleCenter, 3); Cap(new Rect(r.x + 9, r.y + 9, 30, 28), (i + 1).ToString(), 19); Flat(); if (Hit(Slot(i))) hit = id;
        }
        var c = new Rect(W / 2 - 146, H / 2 - 142, 292, 336); Sheet(c, "pardo", 1, .6f); Tape(c.center.x, c.y + 2, -3, 120); Flat(); T(new Rect(c.x, c.y + 18, c.width, 40), "EMOTES", 32, Tinta, TextAnchor.MiddleCenter, 2); for (int i = 0; i < Emote.Pages.Length; i++) if (Chip(PageTab(i), Emote.Pages[i], emPage == i)) { emPage = i; Sound(600, .04f); }
        var p = Partner(); if (p) { if (Plank(JoinBtn, "E: junto com " + p.nick, "tabuaverde", 23)) hit = p.Dancing; } else T(new Rect(c.x + 14, c.yMax - 108, c.width - 28, 58), emLast > 0 ? "Z repete:\n" + Emote.Of(emLast).name : "Clique ou aperte\no número", 25, Tinta, TextAnchor.MiddleCenter, 3); T(new Rect(c.x + 10, c.yMax - 44, c.width - 20, 30), "A   D   troca a página", 22, A(Tinta, .75f), TextAnchor.MiddleCenter, 3); if (hit > 0) PlayEmote(hit);
    }
    readonly List<(float z, Vector2 a, Vector2 b, float w, Color c)> sticks = new List<(float, Vector2, Vector2, float, Color)>();
    /// Bonequinho de papel fazendo o emote, com o mesmo esqueleto do jogo.
    void Stick(Rect r, int id, float t, Color shirt) {
        if (Event.current.type != EventType.Repaint) return; var g = Emote.Of(id).At(Boneco.Tick(t % 60), Corpo.Comum); float u = r.height / 2.25f; var turn = Quaternion.Euler(0, 180 - 24, 0); Vector3 V(Vector3 v) { v = turn * v; return new Vector3(r.center.x + v.x * u, r.yMax - 5 - v.y * u, v.z); }
        sticks.Clear(); void Line(Vector3 a, Vector3 b, float w, Color c) { Vector3 p = V(a), q = V(b); sticks.Add(((p.z + q.z) / 2, p, q, w * u, c)); } Color skin = Hx(0xd99a6c), jeans = Hx(0x2c3b57), boot = Hx(0x3a2418); var neck = g.W + g.R * new Vector3(0, .47f, 0); Line(g.H, g.W + g.R * new Vector3(0, .08f, 0), .30f, jeans); Line(g.W + g.R * new Vector3(0, .08f, 0), g.W + g.R * new Vector3(0, .34f, 0), .33f, shirt);
        for (int i = 0; i < 2; i++) { var dark = i == 0 ? Color.Lerp(shirt, Color.black, .18f) : shirt; Line(g.hipJ[i], g.kneeJ[i], .17f, i == 0 ? Color.Lerp(jeans, Color.black, .2f) : jeans); Line(g.kneeJ[i], g.ankle[i], .14f, i == 0 ? Color.Lerp(jeans, Color.black, .2f) : jeans); Line(g.ankle[i] + g.boot[i] * new Vector3(0, -.03f, -.03f), g.ankle[i] + g.boot[i] * new Vector3(0, -.03f, .13f), .11f, boot); Line(g.shoulder[i], g.bend[i], .13f, dark); Line(g.bend[i], g.wrist[i] + g.lower[i] * new Vector3(0, -.07f, 0), .095f, skin); }
        Line(neck, g.crown + g.F * new Vector3(0, .14f, .02f), .10f, skin); { Vector3 a = V(g.crown + g.F * new Vector3(0, .09f, .01f)), b = V(g.crown + g.F * new Vector3(0, .15f, .01f)); sticks.Add((a.z - .03f, a, b, .23f * u, skin)); a = V(g.crown + g.F * new Vector3(0, .19f, -.02f)); b = V(g.crown + g.F * new Vector3(0, .205f, -.02f)); sticks.Add((a.z - .035f, a, b, .21f * u, boot)); }
        Fill(new Rect(r.center.x - r.width * .3f, r.yMax - 8, r.width * .6f, 7), new Color(.2f, .1f, 0, .18f), 4); sticks.Sort((a, b) => b.z.CompareTo(a.z)); var m = GUI.matrix; foreach (var s in sticks) for (int k = 0; k < 2; k++) { var e = s.b - s.a; float l = e.magnitude, w = s.w + (k == 0 ? 3 : 0); GUI.matrix = m * Matrix4x4.TRS(s.a, Quaternion.Euler(0, 0, Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg), Vector3.one); Fill(new Rect(-w / 2, -w / 2, l + w, w), k == 0 ? Hx(0x24100a) : s.c, w / 2); } GUI.matrix = m;
    }

    // ---------- falas de quem dança ----------
    static readonly string[] Sums = { "2 + 2 = 5?", "x²", "÷", "½", "a² + b²", "± 7", "10%", "× 0", "3x = ?", "42" };
    void Words(Mate m) {
        int id = m.Dancing; if (id == 0 || Event.current.type != EventType.Repaint) return; float t = m.DanceTime, b = t * Emote.Of(id).bpm / 60, k = Screen.height / H; var cam = player.cam; var at = m.Crown + Vector3.up * .30f; var q = cam.WorldToScreenPoint(at); if (q.z < .7f || q.z > 24) return; float x = q.x / k, y = H - q.y / k, z = Mathf.Clamp(3.2f / q.z, .42f, 1.15f), m1 = 520 / q.z; // m1: um metro na tela
        void Put(float dx, float dy, string s, float size, Color c, float a = 1, float deg = 0) { a = Mathf.Clamp01(a); if (a <= 0) return; var r = new Rect(x + dx * m1 - 260, y - dy * m1 - 60, 520, 120); if (deg != 0) Turn(deg, r.center); Ts(r, s, Mathf.Max(12, Mathf.RoundToInt(size * z)), A(c, a), TextAnchor.MiddleCenter, 2, new Color(0, 0, 0, .8f * a), 3); if (deg != 0) Flat(); }
        switch (id) {
            case Emote.SeisSete: { float w = Mathf.Sin(b * Mathf.PI); for (int i = 0; i < 2; i++) { bool six = i == 0; float up = six ? -w : w; Put(six ? -.42f : .42f, -.10f + .16f * up, six ? "6" : "7", 60 + 22 * up, six ? Ama : Hx(0x7fd4ff), .55f + .45f * up, up * 8); } break; }
            case Emote.Siu: { float l = Mathf.Repeat(b, 4.2f) - 1.15f; if (l > 0 && l < 2.2f) { int n = Mathf.Clamp((int)(l * 14), 1, 9); Put(0, .12f + .05f * l, "S" + new string('I', n) + "U!", 64 + 30 * Mathf.Exp(-l * 6), Ama, (2.2f - l) * 2, -4); } break; }
            case Emote.Conta: for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(t * .4f + i / 3f, 1); int n = (int)(t * .4f + i / 3f) * 3 + i; Put(.60f * (i - 1), (i == 1 ? .30f : -.04f) + .12f * u, Sums[n * 7 % Sums.Length], 34, Color.white, Mathf.Sin(u * Mathf.PI) * 1.6f, 9 * (i - 1)); } break;
            case Emote.Aura: for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(t * .45f + i / 3f, 1); Put(.34f * (i - 1), .05f + .45f * u, i == 1 ? "+1000 aura" : "+ aura", 36, i == 1 ? Ama : Hx(0xc79bff), Mathf.Sin(u * Mathf.PI) * 1.5f); } break;
            case Emote.Riso: for (int i = 0; i < 4; i++) { float u = Mathf.Repeat(t * .8f + i / 4f, 1); Put(i % 2 == 0 ? .30f + .12f * u : -.30f - .12f * u, .05f + .40f * u, i == 2 ? "HAHAHA" : "HA", 38, i % 2 == 0 ? Ama : Color.white, Mathf.Sin(u * Mathf.PI) * 1.6f, i % 2 == 0 ? 12 : -12); } break;
            case Emote.Sono: for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(t * .3f + i / 3f, 1); Put(.10f + .25f * u, .05f + .55f * u, "Z", 26 + 34 * u, Hx(0xbfe0ff), Mathf.Sin(u * Mathf.PI) * 1.5f, 12); } break;
            case Emote.Choro: for (int i = 0; i < 4; i++) { float u = Mathf.Repeat(t * .9f + i / 4f, 1); int s = i % 2 == 0 ? 1 : -1; Fill(new Rect(x + s * (.12f + .22f * u) * m1 - 4 * z, y + (.10f - .30f * u + .75f * u * u) * m1, 9 * z, 14 * z), new Color(.45f, .8f, 1, Mathf.Clamp01((1 - u) * 3)), 5 * z); } break;
            case Emote.TPose: Put(0, .16f, "T", 58, Color.white, .35f + .25f * Mathf.Sin(t * 2)); break;
        }
    }

    // ---------- música ----------
    /// De cada roda, só quem começou primeiro toca; os outros dançam na mesma música.
    void Discos() {
        miss.Clear(); foreach (var m in Dancers()) {
            var tune = Emote.Of(m.Dancing).tune; if (tune == null) continue; bool lead = true; foreach (var o in Dancers()) if (o != m && o.Dancing == m.Dancing && o.id < m.id && Mathf.Abs(o.DanceTime - m.DanceTime) < .01f) lead = false; if (!lead) continue; miss[m.id] = 1;
            if (!discos.TryGetValue(m.id, out var s) || !s) { s = new GameObject("Disco").AddComponent<AudioSource>(); s.transform.SetParent(transform, false); s.playOnAwake = false; s.loop = true; s.spatialBlend = .85f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 4; s.maxDistance = 30; s.dopplerLevel = 0; s.volume = 0; discos[m.id] = s; }
            s.transform.position = m.transform.position + Vector3.up; float at = Mathf.Repeat(m.DanceTime, tune.Seconds); var c = tune.Clip; if (!c) { s.Stop(); continue; } if (s.clip != c) { s.Stop(); s.clip = c; s.volume = 0; } if (!s.isPlaying) { s.time = Mathf.Min(at, c.length - .01f); s.Play(); } else { float off = Mathf.Abs(s.time - at); if (Mathf.Min(off, tune.Seconds - off) > .15f) s.time = Mathf.Min(at, c.length - .01f); } s.volume = Mathf.MoveTowards(s.volume, .42f, Time.deltaTime * 4);
        }
        foreach (var p in discos) if (p.Value && !miss.ContainsKey(p.Key) && p.Value.isPlaying && (p.Value.volume = Mathf.MoveTowards(p.Value.volume, 0, Time.deltaTime * 2.5f)) <= 0) p.Value.Stop();
    }
}

/// Quem joga aqui dançando: a câmera vai para trás, vira para mostrar o rosto e o boneco fica no lugar.
public partial class Player {
    byte emRaw; float emYaw, emT, swung, swing, tipped; bool dancing; public byte EmoteRaw => emRaw; public bool Dancing => dancing; public float DrawYaw => dancing ? emYaw : transform.eulerAngles.y; public float DrawPitch => dancing ? 0 : pitch; public float DanceFor => dancing ? Time.time - emT : 0;
    public void Dance(int id) {
        emRaw = (byte)((emRaw ^ 128) & 128 | id); emT = Time.time; needRelease = true; if (dancing) return; dancing = true; emYaw = transform.eulerAngles.y; back = 0; swung = tipped = 0; var from = transform.position + Vector3.up * 1.2f; swing = 0; float best = 1.6f; foreach (float a in new[] { 160f, -160, 135, -135, 90, -90 }) { float room = Sweep(from, Quaternion.Euler(0, emYaw + a, 0) * Vector3.back, 3.2f, .2f); if (room > best + .3f) { best = room; swing = a; } }
    }
    public void StopDance() { if (!dancing) return; dancing = false; emRaw &= 128; back = 0; needRelease = true; transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y - swung, 0); pitch = Mathf.Clamp(pitch - tipped, -85, 85); eye.localRotation = Quaternion.Euler(pitch, 0, 0); View(true); }
    /// Falso quando a dança acabou neste quadro.
    bool DanceStep(Vector3 slide) {
        var g = Game.I; float dt = Time.deltaTime, age = Time.time - emT; bool stir = Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0 || Input.GetKey(KeyCode.Space) || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1); foreach (var k in new[] { KeyCode.E, KeyCode.Q, KeyCode.X, KeyCode.F, KeyCode.R, KeyCode.V }) stir |= Input.GetKeyDown(k);
        if (age > .25f && stir || ride || g.carry > 0 || g.held.Count > 0) { StopDance(); return false; }
        float to = swing * Mathf.SmoothStep(0, 1, age / .7f); if (Mathf.Abs(to) > Mathf.Abs(swung)) { transform.Rotate(0, to - swung, 0); swung = to; } if (age < .7f && swung != swing) { float p = Mathf.Lerp(pitch, 9, 1 - Mathf.Exp(-dt * 7)); tipped += p - pitch; pitch = p; }
        transform.Rotate(0, Input.GetAxisRaw("Mouse X") * g.sensitivity, 0); pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * g.sensitivity, -40, 80); if (cc.isGrounded) vy = -1; else vy -= 14 * dt; Walk(Vector3.up * vy * dt + slide + Apart(dt)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 70, dt * 4); eye.localPosition = new Vector3(0, 1.62f, 0); target = null; Progress = 0; hold = 0; jet.SetActive(false); View(false); return true;
    }
    void DanceView(bool snap) {
        bool low = me && me.look.small; var turn = transform.rotation * Quaternion.Euler(pitch, 0, 0); var from = transform.position + Vector3.up * (low ? .72f : 1.15f); float room = Sweep(from, turn * Vector3.back, low ? 2.5f : 3.2f, .17f); back = snap || room < back ? room : Mathf.Lerp(back, room, 1 - Mathf.Exp(-Time.deltaTime * 7)); cam.transform.SetPositionAndRotation(from + turn * Vector3.back * back, turn); eye.rotation = Quaternion.Euler(0, emYaw, 0); Body(back > .55f);
    }
}
public partial class Game {
    /// Tab fecha a vendinha; para abrir, só no computador dela.
    void TabKey() {
        if (screen == Screen2.Shop) { Open(Screen2.None); return; } if (player.target is Computer pc && !pc.console) { Open(Screen2.Shop); return; } float d = Vector3.Distance(player.transform.position, ShopPc().transform.position); Buzz("A vendinha só abre no computador dela, no pátio, a " + Mathf.Max(1, Mathf.RoundToInt(d)) + " m daqui. Aperte E nele.");
    }
    Computer[] pcs; /// O computador da vendinha mais perto.
    Computer ShopPc() { if (pcs == null || pcs.Length == 0 || !pcs[0]) pcs = FindObjectsByType<Computer>(FindObjectsSortMode.None); Computer best = null; float far = 1e9f; foreach (var p in pcs) if (!p.console) { float d = (p.transform.position - player.transform.position).sqrMagnitude; if (d < far) { far = d; best = p; } } return best; }
}
