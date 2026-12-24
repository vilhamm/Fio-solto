using System.Collections.Generic;
using UnityEngine;

/// Luz das portas: anel em cada porta, claridade real nos racks perto do jogador e pulso no cabo ligado.
public partial class Game {
    readonly List<Port> blink = new List<Port>(); Port aimed; Light[] rowLight; int[] rowOf; float[] rowGoal; Color[] rowColor; float rowT; Light spark; float sparkT;
    class Bead { public Cable c; public bool back; public float t; } readonly List<Bead> beads = new List<Bead>(); Transform glowRoot;

    Light NewLight(float range) { var l = new GameObject("Luz de porta").AddComponent<Light>(); l.transform.SetParent(glowRoot, false); l.type = LightType.Point; l.range = range; l.intensity = 0; l.shadows = LightShadows.None; l.enabled = false; return l; }
    void GlowSetup() { if (glowRoot) return; glowRoot = new GameObject("Luzes das portas").transform; rowLight = new Light[36]; rowOf = new int[36]; rowGoal = new float[36]; rowColor = new Color[36]; for (int i = 0; i < 36; i++) { rowLight[i] = NewLight(1.15f); rowOf[i] = -1; } spark = NewLight(3); }
    /// Clarão curto no encaixe: âmbar na primeira ponta, verde quando fecha o cabo.
    void Spark(Port p) { GlowSetup(); if (!spark) return; spark.transform.position = p.transform.position + p.rack.Out * .35f; spark.color = p.plug && p.plug.Other.port ? new Color(.25f, 1, .5f) : new Color(1, .62f, .15f); sparkT = .55f; }
    void Pulse(Plug p) { if (beads.Count < 12) beads.Add(new Bead { c = p.cable, back = p.end == 1 }); }
    void Beads() {
        for (int i = beads.Count - 1; i >= 0; i--) {
            var b = beads[i]; b.t += Time.deltaTime / 1.1f; if (b.t > 1.12f || !b.c || !b.c.done) { beads.RemoveAt(i); continue; }
            for (int k = 0; k < 5; k++) { float t = b.t - k * .022f; if (t < 0 || t > 1) continue; Mark(Geo.Lathe(10, 0, -1, .7f, -.7f, 1, 0, .7f, .7f, 0, 1), b.c.Along(b.back ? 1 - t : t), Quaternion.identity, Vector3.one * (.05f - k * .006f), World.Glow(new Color(.35f, 2.6f, 1.1f) * (1 - k * .18f))); }
        }
    }
    void PortLights() {
        GlowSetup(); float dt = Time.deltaTime;
        for (int i = blink.Count - 1; i >= 0; i--) if (!blink[i] || blink[i].bad <= Time.time) { if (blink[i]) blink[i].Show(); blink.RemoveAt(i); }
        var now = !Paused && player.target is Port q && !q.plug && !q.rack.broken && held.Exists(h => h.target == q) ? q : null;
        if (now != aimed) { if (aimed) { aimed.aim = false; aimed.Show(); } aimed = now; if (now) { now.aim = true; now.Show(); } }
        sparkT -= dt; spark.enabled = sparkT > 0; spark.intensity = Mathf.Max(0, sparkT / .55f) * 3.2f;
        if ((rowT -= dt) <= 0) { rowT = .2f; PickRows(); }
        for (int i = 0; i < rowLight.Length; i++) { var l = rowLight[i]; l.intensity = Mathf.MoveTowards(l.intensity, rowGoal[i], dt * 4); l.color = Color.Lerp(l.color, rowColor[i], dt * 6); bool on = l.intensity > .004f; if (l.enabled != on) l.enabled = on; if (!on && rowGoal[i] == 0) rowOf[i] = -1; }
    }
    /// Cada fileira de quatro portas acesas perto do jogador ganha uma luz de verdade.
    void PickRows() {
        int max = Fx.Quality == 2 ? 36 : Fx.Quality == 1 ? 14 : 0; var eye = player.cam.transform.position; var l = new List<(float d, int row, float power, Color c)>();
        if (max > 0) foreach (var r in racks) {
            float d = Vector3.Distance(r.transform.position + Vector3.up * 1.2f, eye); if (d > 11) continue;
            for (int u = 0; u < 5; u++) { float n = 0; var c = Color.black; for (int k = 0; k < 4; k++) { int s = r.ports[u * 4 + k].State; if (s == 0 || s == 5) continue; n++; c += World.LedLight[s]; } if (n > 0) l.Add((d + u * .01f, r.index * 5 + u, (.35f + .16f * n) * Mathf.Clamp01((11 - d) / 4), c / n)); }
        }
        l.Sort((a, b) => a.d.CompareTo(b.d)); if (l.Count > max) l.RemoveRange(max, l.Count - max);
        for (int i = 0; i < rowGoal.Length; i++) { int j = l.FindIndex(x => x.row == rowOf[i]); if (rowOf[i] >= 0 && j >= 0) { rowGoal[i] = l[j].power; rowColor[i] = l[j].c; l.RemoveAt(j); } else rowGoal[i] = 0; }
        foreach (var x in l) for (int i = 0; i < rowOf.Length; i++) if (rowOf[i] < 0) { var r = racks[x.row / 5]; int u = x.row % 5; rowOf[i] = x.row; rowGoal[i] = x.power; rowColor[i] = rowLight[i].color = x.c; rowLight[i].transform.position = (r.ports[u * 4 + 1].transform.position + r.ports[u * 4 + 2].transform.position) / 2 + r.Out * .2f; break; }
    }
}
