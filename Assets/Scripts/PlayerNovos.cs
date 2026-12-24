using UnityEngine;

/// Quando quem joga está descendo a tirolesa, no estilingue, pilotando o Olho voador, na caçamba ou ao volante.
public partial class Player {
    /// 0 a pé, 1 tirolesa, 2 estilingue, 3 Olho voador, 4 caçamba da kombi.
    public int modo, municao; int lugar; float andou, veloz, giraCam, saiu = -9, antesK, distK; World.Descida linha; CharacterController voo; static BoxCollider casco;
    public int Carona => modo == 0 ? 0 : modo == 4 ? 249 + lugar : 244 + modo; public bool SaiuAgora => Time.time - saiu < 1; public float Veloz => veloz;
    public void Entra(int m, int i) {
        if (ride || modo != 0) return; var g = Game.I; StopDance(); modo = m; lugar = i; hold = 0; needRelease = true; if (m == 1) { linha = World.descidas[i]; andou = 0; veloz = 3; cc.enabled = false; var d = linha.para - linha.de; transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); pitch = 12; g.Sound(700, .5f, .2f); }
        else if (m == 2) { Teleport(World.tripes[i].position); municao = g.held.Count > 0 ? 0 : 1; pitch = -12; g.Say("Segure a mira pelo pontilhado e clique."); } else if (m == 3) { pitch = 10; giraCam = g.droneYaw; if (!voo) { var o = new GameObject("Corpo do Olho"); o.layer = 2; voo = o.AddComponent<CharacterController>(); voo.radius = .26f; voo.height = .52f; voo.stepOffset = .05f; voo.minMoveDistance = 0; } voo.enabled = false; voo.transform.position = g.dronePos + Vector3.up * .3f; voo.enabled = true; }
        else if (m == 4) { if (i < 0) { modo = 0; return; } cc.enabled = false; antesK = Kombi.I.transform.eulerAngles.y; g.Say("Segura firme! F desce."); }
    }
    public void Sai() {
        int m = modo; if (m == 0) return; modo = 0; saiu = Time.time; hold = 0; needRelease = true; if (m == 1) Teleport(transform.position); else if (m == 4) Teleport(Ladeira()); else if (m == 3) { if (voo) voo.enabled = false; Game.I.Pede(3); } vy = 0; pitch = Mathf.Clamp(pitch, -60, 60); View(true);
    }
    /// Um lugar vazio ao lado da kombi, para descer.
    Vector3 Ladeira() { var k = Kombi.I.transform; foreach (var l in new[] { new Vector3(-1.5f, 0, 1.3f), new Vector3(1.5f, 0, 1.3f), new Vector3(-1.5f, 0, -.8f), new Vector3(1.5f, 0, -.8f), new Vector3(0, 0, -2.8f), new Vector3(0, 0, 2.8f) }) { var p = k.TransformPoint(l); p.y = k.position.y + .05f; if (!Physics.CheckCapsule(p + Vector3.up * .4f, p + Vector3.up * 1.4f, .3f, Mask, QueryTriggerInteraction.Ignore) && !Physics.Linecast(k.position + Vector3.up * 2.1f, p + Vector3.up * 1.2f, Mask, QueryTriggerInteraction.Ignore)) return p; } return k.TransformPoint(new Vector3(0, .95f, -.8f)); }
    void Olha(bool on, ref float y) { if (!on) return; float s = Game.I.sensitivity; y += Input.GetAxisRaw("Mouse X") * s; pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * s, -85, 85); }
    void Frente() { eye.localPosition = new Vector3(0, 1.62f, 0); eye.localRotation = Quaternion.Euler(pitch, 0, Jolt); if (hand.gameObject.activeSelf) hand.gameObject.SetActive(false); if (me && me.gameObject.activeSelf) me.gameObject.SetActive(false); cam.transform.SetPositionAndRotation(eye.position, eye.rotation); }
    /// Verdadeiro quando já cuidou deste quadro inteiro.
    bool Pilota(Vector3 slide) {
        bool volante = ride && ride.kind == U.Frete; if (modo == 0 && !volante) return false; var g = Game.I; float dt = Time.deltaTime; bool on = !g.Paused; target = null; Progress = 0; hold = 0; jet.SetActive(false); needRelease = true; float y = transform.eulerAngles.y; if (volante) { Dirige(on, dt); return true; }
        bool sair = on && Input.GetKeyDown(KeyCode.F); switch (modo) {
            case 1: { Olha(on, ref y); transform.rotation = Quaternion.Euler(0, y, 0); veloz = Mathf.Min(10, veloz + 7 * dt); andou += veloz * dt; float len = (linha.para - linha.de).magnitude, k = Mathf.Clamp01(andou / len); transform.position = Vector3.Lerp(linha.de, linha.para, k) + Vector3.down * World.Pendura; Frente(); if (k >= 1) { var d = linha.para - linha.de; d.y = 0; var p = transform.position; p.y = .05f; transform.position = p; Sai(); g.Pede(11, lugar, p, d.normalized); g.Sound(150, .2f); } break; }
            case 2: Olha(on, ref y); transform.rotation = Quaternion.Euler(0, y, 0); Frente(); if (sair) { Sai(); break; } if (on && Input.GetKeyDown(KeyCode.R)) { municao = 1 - municao; g.Sound(600, .05f); } if (on && Input.GetMouseButtonDown(0)) { var (p, v) = Mira(); g.Pede(1, municao, p, v); } break;
            case 3: { if (g.droneDono != g.MyId || sair) { Sai(); break; } Olha(on, ref giraCam); var r = Quaternion.Euler(0, giraCam, 0); var m = on ? Vector3.ClampMagnitude(r * new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")), 1) * 7 + Vector3.up * ((Input.GetKey(KeyCode.Space) ? 1 : 0) - (Input.GetKey(KeyCode.LeftControl) ? 1 : 0)) * 4 : Vector3.zero; leva = Vector3.Lerp(leva, m, 1 - Mathf.Exp(-dt * 6)); Voa(leva * dt); Body(true); cam.transform.SetPositionAndRotation(g.dronePos + Vector3.down * .04f, Quaternion.Euler(pitch, giraCam, -Vector3.Dot(leva, r * Vector3.right) * .9f)); if (on && Input.GetKeyDown(KeyCode.E)) g.Pede(4); if (on && Input.GetKeyDown(KeyCode.Q)) g.Pede(5); break; }
            case 4: Olha(on, ref y); transform.rotation = Quaternion.Euler(0, y, 0); if (!Kombi.I || sair || on && Input.GetKeyDown(KeyCode.E)) { Sai(); break; } if (on && Input.GetKeyDown(KeyCode.Q)) g.Drop(); break;
        }
        return true;
    }
    Vector3 leva; public void Voa(Vector3 d) { var g = Game.I; voo.Move(d); var p = voo.transform.position; p.y = Mathf.Clamp(p.y, .3f, 10.5f); g.dronePos = p; g.droneYaw = giraCam; }
    /// De onde sai o tiro e com que força.
    public (Vector3, Vector3) Mira() => (eye.position + eye.forward * .7f, eye.forward * Mathf.Sqrt(Up.Longe[Mathf.Max(1, Game.I.Lv(U.Estilingue))] * Game.Puxo));
    void Gruda() { if (modo != 4 || !Kombi.I) return; var k = Kombi.I.transform; float y = k.eulerAngles.y; transform.Rotate(0, Mathf.DeltaAngle(antesK, y), 0); antesK = y; transform.position = World.Assento(lugar); Frente(); }

    // ---------- kombi ----------
    public void Volante() { cc.enabled = false; veloz = 0; giraCam = 0; pitch = 12; distK = 5.5f; transform.SetPositionAndRotation(ride.transform.position + Vector3.up * .05f, ride.transform.rotation); }
    void Dirige(bool on, float dt) { if (on && Input.GetKeyDown(KeyCode.F)) { Leave(); return; } if (on && Input.GetKeyDown(KeyCode.Space)) Game.I.Pede(12); Olha(on, ref giraCam); pitch = Mathf.Clamp(pitch, -8, 60); Anda(on ? Input.GetAxisRaw("Vertical") : 0, on ? Input.GetAxisRaw("Horizontal") : 0, dt); Atras(dt); }
    public void Anda(float gas, float vira, float dt) { if (!ride) return;
        var k = ride.transform; float alvo = gas > 0 ? gas * Up.Marcha[Mathf.Max(1, Game.I.Lv(U.Frete))] : gas * 3; veloz = Mathf.MoveTowards(veloz, alvo, dt * (veloz * alvo < 0 || alvo == 0 ? 11 : 5)); var rot = k.rotation * Quaternion.Euler(0, vira * dt * 80 * Mathf.Clamp(veloz / 3, -1, 1), 0); var de = k.position; var p = de + rot * Vector3.forward * veloz * dt; if (!Cabe(ref p, rot)) { p = de; if (!Cabe(ref p, rot) || (p - de).magnitude > .1f) { p = de; rot = k.rotation; } veloz = 0; } else { float fez = Vector3.Dot(p - de, rot * Vector3.forward) / Mathf.Max(dt, .001f); if (Mathf.Abs(fez) < Mathf.Abs(veloz) * .5f) veloz = Mathf.MoveTowards(veloz, fez, dt * 30); }
        p.y = de.y; k.SetPositionAndRotation(p, rot); transform.SetPositionAndRotation(p + Vector3.up * .05f, rot); if (Kombi.I) { foreach (var r in Kombi.I.rodas) if (r.localPosition.z > 0) r.localRotation = Quaternion.Euler(0, vira * 24, 0); if (Kombi.I.corpo) Kombi.I.corpo.localRotation = Quaternion.Euler(Mathf.Clamp((veloz - alvo) * .25f, -1.5f, 1.5f), 0, vira * veloz * .15f); }
    }
    static readonly Collider[] perto = new Collider[64];
    /// Empurra a kombi para fora de paredes e racks; falso se ainda sobrar encostando.
    bool Cabe(ref Vector3 p, Quaternion rot) {
        if (!casco) { var o = new GameObject("Casco"); o.layer = 2; o.transform.position = Vector3.down * 500; casco = o.AddComponent<BoxCollider>(); casco.size = new Vector3(1.96f, 1.3f, 4.62f); casco.isTrigger = true; }
        for (int n = 0; n < 5; n++) {
            var c = p + Vector3.up * 1; int q = Physics.OverlapBoxNonAlloc(c, casco.size / 2, perto, rot, Mask, QueryTriggerInteraction.Ignore); var tira = Vector3.zero; float pior = 0; for (int i = 0; i < q; i++) { var h = perto[i]; if (h.transform.IsChildOf(ride.transform) || h.GetComponent<Plug>()) continue; if (!Physics.ComputePenetration(casco, c, rot, h, h.transform.position, h.transform.rotation, out var d, out float l) || d.y > .8f) continue; d.y = 0; if (d.sqrMagnitude < .01f) continue; if (l > pior) { pior = l; tira = d.normalized * (l + .002f); } } if (pior <= .004f) return true; p += tira;
        } return false;
    }
    void Atras(float dt) { if (hand.gameObject.activeSelf) hand.gameObject.SetActive(false); if (me && me.gameObject.activeSelf) me.gameObject.SetActive(false); if (Mathf.Abs(veloz) > 1 && Mathf.Abs(Input.GetAxisRaw("Mouse X")) < .05f) giraCam = Mathf.LerpAngle(giraCam, 0, 1 - Mathf.Exp(-dt * 1.2f)); var k = ride.transform; var turn = Quaternion.Euler(pitch, k.eulerAngles.y + giraCam, 0); var de = k.position + Vector3.up * 2.35f; float d = Sweep(de, turn * Vector3.back, 5.5f, .22f); distK = d < distK ? d : Mathf.Lerp(distK, d, 1 - Mathf.Exp(-dt * 4)); cam.transform.SetPositionAndRotation(de + turn * Vector3.back * distK, turn); eye.localRotation = Quaternion.identity; cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, veloz > 5 ? 78 : 70, dt * 3); }
    void Desce() { if (Kombi.I) { Kombi.I.corpo.localRotation = Quaternion.identity; Teleport(Ladeira()); } veloz = 0; vy = 0; pitch = 0; saiu = Time.time; }
    void Limpa() { if (voo) Destroy(voo.gameObject); }
}
