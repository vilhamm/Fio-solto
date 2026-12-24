using System;
using System.Collections.Generic;
using UnityEngine;

/// Teclas das telas, nós e conserto. O desenho fica em Telas.cs, Loja.cs e Lousa.cs.
public partial class Game {
    string toast = "", pop = ""; float toastT, popT; int area, conTab, conSector; U pick = U.Bota; readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>(); float W; const float H = 1080;

    void Keys() {
        CountFps(); if (swapTo >= 0) return;
        if (Input.GetKeyDown(KeyCode.F4) && (screen == Screen2.None || screen == Screen2.Menu || screen == Screen2.Psx)) { PsxPanel(); return; }
        if (screen == Screen2.Psx && Input.GetKeyDown(KeyCode.Escape)) { PsxPanel(); return; }
        if (screen == Screen2.Chat) { if (!Input.GetKey(KeyCode.Return) && !Input.GetKey(KeyCode.KeypadEnter)) chatArm = true; if (Input.GetKeyDown(KeyCode.Escape)) { typing = ""; CloseChat(); } return; }
        if (screen == Screen2.Emote) { if (Input.GetKeyDown(KeyCode.Escape)) Open(Screen2.None); else if (Input.GetKeyDown(KeyCode.Z)) { if (emLast > 0) PlayEmote(emLast); else Open(Screen2.None); } else EmoteKeys(); return; }
        if (screen == Screen2.None && Input.GetKeyDown(KeyCode.Z)) { Wheel(); return; }
        if (screen == Screen2.None && Time.frameCount > chatFrame + 1 && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) { OpenChat(); return; }
        if (Input.GetKeyDown(KeyCode.Escape) && Time.frameCount > chatFrame + 1) Open(screen == Screen2.Nome ? nameFrom : screen == Screen2.None || screen == Screen2.Room || screen == Screen2.Saves ? Screen2.Menu : Screen2.None);
        else if (Input.GetKeyDown(KeyCode.Tab) && (screen == Screen2.None || screen == Screen2.Shop)) TabKey();
        else if (Input.GetKeyDown(KeyCode.C) && (screen == Screen2.None || screen == Screen2.Console)) Open(screen == Screen2.Console ? Screen2.None : Screen2.Console);
        else if (Input.GetKeyDown(KeyCode.N) && (screen == Screen2.None || screen == Screen2.Turno)) Open(screen == Screen2.Turno ? Screen2.None : Screen2.Turno);
        else if (Input.GetKeyDown(KeyCode.I) && (screen == Screen2.None || screen == Screen2.Bag)) Open(screen == Screen2.Bag ? Screen2.None : Screen2.Bag);
        else if (screen == Screen2.Bag) { for (int i = 1; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i)) PickBag(i); }
        else if (screen == Screen2.Ima) MagnetKeys();
        else if (screen == Screen2.Turno) { for (int i = 1; i < 5; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i)) PickRole(i); }
        else if (Input.GetKeyDown(KeyCode.M) && (screen == Screen2.None || screen == Screen2.Console)) { bool close = screen == Screen2.Console && conTab == 3; conTab = 3; Open(close ? Screen2.None : Screen2.Console); }
        if (Paused) return; if (NovosTeclas()) return; if (Input.GetKeyDown(KeyCode.V)) Strike(); if (Input.GetKeyDown(KeyCode.B)) Swap3(); if (Input.GetKeyDown(KeyCode.G)) Sip(); if (Input.GetKeyDown(KeyCode.P)) SwapOrder(); if (carry > 0) { float tw = Input.mouseScrollDelta.y; if (tw != 0) Spin(tw > 0 ? -1 : 1); return; } if (Input.GetKeyDown(KeyCode.T)) { if (Has(U.Oculos)) { thermal = !thermal; Sound(700, .06f); } else Buzz("Os óculos de calor estão na vendinha."); } for (int i = 0; i < 7; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { if (Owned(i)) tool = i; else Buzz("Essa ferramenta está na vendinha."); }
        float w = Input.mouseScrollDelta.y; if (w != 0) { int d = w > 0 ? -1 : 1; do tool = (tool + d + 7) % 7; while (!Owned(tool)); }
    }

    /// Tecla B: troca entre ver pelos olhos e ver o próprio boneco por trás.
    void Swap3() { player.SetThird(!player.Chosen); if (!test) PlayerPrefs.SetInt("terceira", player.Chosen ? 1 : 0); Sound(player.Chosen ? 620 : 520, .06f); Say(player.Chosen ? "Terceira pessoa. B volta para a primeira." : "Primeira pessoa."); }

    // ---------- nó: acerte a zona ----------
    // três nós: simples (E na zona), dois lados (A à esquerda, D à direita) e preso (segure E e solte na zona)
    Plug knot; float zoneAt, zoneT, missT, charge; int knotDone, knotNeed, knotKind; bool pulling;
    void OpenKnot(Plug p) { knot = p; knotKind = p.cable.id % 3; knotDone = 0; knotNeed = p.cable.knots + (knotKind == 2 ? 1 : 2); pulling = false; charge = 0; NextZone(); Open(Screen2.Knot); }
    void NextZone() => zoneAt = knotKind == 1 ? (knotDone % 2 == 0 ? UnityEngine.Random.Range(.1f, .4f) : UnityEngine.Random.Range(.6f, .9f)) : UnityEngine.Random.Range(knotKind == 2 ? .4f : .12f, .88f);
    float ZoneW => (knotKind == 2 ? .16f : .13f) * (1 + .2f * Lv(U.Croche)); float Mark01 => knotKind == 2 ? charge : Mathf.PingPong(zoneT * .85f, 1);
    bool InZone => Mathf.Abs(Mark01 - zoneAt) <= ZoneW / 2;
    void TickKnot() {
        zoneT += Time.deltaTime; missT -= Time.deltaTime; if (Input.GetKeyDown(KeyCode.R) && data.sprays > 0) { data.sprays--; if (Guest) Ask('g'); knotDone += 2; Sound(1500, .15f, .12f); KnotCheck(); return; }
        if (missT > 0 || zoneT < .15f) return;
        if (knotKind == 2) { bool press = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0), hold = Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0); if (press) { pulling = true; charge = 0; } if (!pulling) return; if (hold) { charge += Time.deltaTime * .62f; if (charge >= 1) { pulling = false; KnotHit(false); } } else { pulling = false; KnotHit(InZone); } }
        else if (knotKind == 1) { bool l = Input.GetKeyDown(KeyCode.A), d = Input.GetKeyDown(KeyCode.D); if (l || d) KnotHit(InZone && l == zoneAt < .5f); }
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) KnotHit(InZone);
    }
    void KnotHit(bool ok) { charge = 0; if (ok) { knotDone++; Sound(500 + 80 * knotDone, .1f); NextZone(); KnotCheck(); } else { missT = .45f; Sound(120, .15f); } }
    void KnotCheck() { if (knotDone < knotNeed) return; Open(Screen2.None); if (Guest) Ask('k', w => w.Write((ushort)code[knot])); else Unknot(knot); }
    void Unknot(Plug p) { if (p.cable.knots > 0) { p.cable.Untangle(); Earn(CableRate(p.cable.sector) * 8, "Nó solto"); } Grab(p); }

    // ---------- conserto: ligue os pares do mesmo tipo ----------
    Rack fixing; int[] left, right; int sel = -1; bool[] okL, okR; float wrongT;
    public void OpenRepair(Rack r) {
        if (Lv(U.Maleta) < r.damage) { Buzz(Has(U.Maleta) ? "Esse defeito pede a maleta no nível " + r.damage + "." : "Compre a maleta na vendinha para consertar."); return; }
        fixing = r; int n = Mathf.Min(6, 3 + r.damage) - (Role == 2 ? 1 : 0); left = new int[n]; right = new int[n]; okL = new bool[n]; okR = new bool[n]; sel = -1; for (int i = 0; i < n; i++) left[i] = right[i] = i; for (int i = n - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (right[i], right[j]) = (right[j], right[i]); j = UnityEngine.Random.Range(0, i + 1); (left[i], left[j]) = (left[j], left[i]); } Open(Screen2.Repair);
    }
    bool RepairLink(int l, int r) {
        if (okL[l] || okR[r]) return false; if (left[l] != right[r]) { wrongT = .5f; Sound(120, .2f); return false; } okL[l] = okR[r] = true; Sound(620 + l * 60, .1f); if (Array.TrueForAll(okL, x => x)) { Open(Screen2.None); if (Guest) Ask('f', w => w.Write((byte)fixing.index)); else Mend(fixing); } return true;
    }
    void Mend(Rack r) { if (!r.broken) return; r.broken = false; Score(3, 25); Earn(Math.Max(100e3, rate * 30) * (1 + Lv(U.Chave)) * (Role == 2 ? 1.5 : 1), "Rack " + r.Letter + " consertado"); Say("Rack " + r.Letter + " de volta."); Sound(880, .3f); Changed(); }
    static readonly Color[] Wire = { new Color(1f, .35f, .2f), new Color(.25f, .65f, 1), new Color(1, .8f, .2f), new Color(.45f, .9f, .4f), new Color(.85f, .45f, 1), new Color(.95f, .95f, .95f) };
    static readonly string[] Shape = { "Direto 1", "Cruzado 1", "Fibra 1", "Direto 2", "Cruzado 2", "Fibra 2" };
}
