using System.Collections.Generic;
using UnityEngine;

/// Uma caixa sólida para os cabos: parede, rack, móvel ou máquina, girada ou não.
public class Block {
    public Bounds b; public Vector3 c, h; float co = 1, si; bool turned;
    public Block(Bounds bounds) { b = bounds; c = b.center; h = b.extents; }
    public Block(BoxCollider k) {
        var t = k.transform; var s = t.lossyScale; c = t.TransformPoint(k.center); h = Vector3.Scale(k.size, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z))) / 2;
        // só gira em volta do eixo vertical; peça tombada vira a caixa que a envolve
        var m = Matrix4x4.Rotate(t.rotation); Vector3 e; e.x = Mathf.Abs(m.m00) * h.x + Mathf.Abs(m.m01) * h.y + Mathf.Abs(m.m02) * h.z; e.y = Mathf.Abs(m.m10) * h.x + Mathf.Abs(m.m11) * h.y + Mathf.Abs(m.m12) * h.z; e.z = Mathf.Abs(m.m20) * h.x + Mathf.Abs(m.m21) * h.y + Mathf.Abs(m.m22) * h.z; b = new Bounds(c, e * 2);
        float a = t.eulerAngles.y * Mathf.Deg2Rad; bool square = Mathf.Abs(Mathf.Sin(a * 2)) < .01f; if (t.up.y < .999f || square) h = e; else { turned = true; co = Mathf.Cos(a); si = Mathf.Sin(a); }
    }
    public Block(Vector3 centro, Vector3 size, float yaw) {
        c = centro; h = size / 2; float a = yaw * Mathf.Deg2Rad; turned = Mathf.Abs(Mathf.Sin(a * 2)) > .01f; co = Mathf.Cos(a); si = Mathf.Sin(a); float x = Mathf.Abs(co) * h.x + Mathf.Abs(si) * h.z, z = Mathf.Abs(si) * h.x + Mathf.Abs(co) * h.z; b = new Bounds(c, new Vector3(x, h.y, z) * 2); if (!turned) h = b.extents;
    }
    Vector3 In(Vector3 p) { p.x -= c.x; p.y -= c.y; p.z -= c.z; if (turned) { float x = p.x * co - p.z * si; p.z = p.x * si + p.z * co; p.x = x; } return p; }
    Vector3 Dir(Vector3 v) { if (turned) { float x = v.x * co + v.z * si; v.z = -v.x * si + v.z * co; v.x = x; } return v; }
    public bool Has(Vector3 p, float slack) { p = In(p); return Mathf.Abs(p.x) < h.x - slack && Mathf.Abs(p.y) < h.y - slack && Mathf.Abs(p.z) < h.z - slack; }
    /// Pendurada no ar: dá para o fio sair por baixo. Rack e parede do andar de cima estão no piso deles, não pendurados.
    int hangs = -1; bool Hangs { get { if (hangs < 0) { float lo = c.y - h.y; hangs = lo > .15f && !(lo > 2 && Mathf.Abs(World.Chao(new Vector3(c.x, lo + .1f, c.z)) - lo) < .15f) ? 1 : 0; } return hangs == 1; } }

    /// Leva um ponto de "a" até "q" sem atravessar a caixa: encosta na face e escorrega por ela.
    public bool Sweep(Vector3 a, ref Vector3 q, float r, float ry) {
        const float eps = .0015f; float bx = b.extents.x + r, by = b.extents.y + ry, bz = b.extents.z + r;
        if (a.x < c.x - bx && q.x < c.x - bx || a.x > c.x + bx && q.x > c.x + bx || a.y > c.y + by && q.y > c.y + by || a.y < c.y - by && q.y < c.y - by || a.z < c.z - bz && q.z < c.z - bz || a.z > c.z + bz && q.z > c.z + bz) return false;
        Vector3 u = In(a), v = In(q); float X = h.x + r, Y = h.y + ry, Z = h.z + r;
        if (Mathf.Abs(u.x) < X - eps && Mathf.Abs(u.y) < Y - eps && Mathf.Abs(u.z) < Z - eps) { // já estava dentro: sai pelo lado mais perto
            if (Mathf.Abs(v.x) >= X || Mathf.Abs(v.y) >= Y || Mathf.Abs(v.z) >= Z) return false;
            float dx = X - Mathf.Abs(v.x), dz = Z - Mathf.Abs(v.z), dy = v.y > 0 || !Hangs ? Y - v.y : Y + v.y; Vector3 o = default;
            if (dy <= dx && dy <= dz) o.y = v.y > 0 || !Hangs ? dy : -dy; else if (dx <= dz) o.x = v.x < 0 ? -dx : dx; else o.z = v.z < 0 ? -dz : dz; q += Dir(o); return true;
        }
        Vector3 d = v - u; float best = 2; int axis = -1; float face = 0;
        for (int k = 0; k < 3; k++) {
            float H = k == 0 ? X : k == 1 ? Y : Z, s = u[k], e = v[k]; float f; if (s >= H - eps && e < H) f = H; else if (s <= -H + eps && e > -H) f = -H; else continue;
            float t = Mathf.Abs(d[k]) < 1e-7f ? 0 : Mathf.Clamp01((f - s) / d[k]); if (t >= best) continue; bool ok = true;
            for (int j = 0; j < 3; j++) if (j != k && Mathf.Abs(u[j] + d[j] * t) >= (j == 0 ? X : j == 1 ? Y : Z) - eps * .5f) { ok = false; break; }
            if (ok) { best = t; axis = k; face = f; }
        }
        if (axis < 0) return false; Vector3 w = default; w[axis] = face - v[axis]; q += Dir(w); return true;
    }

    /// Trecho entre dois pontos do fio: se corta a caixa, diz para onde empurrar e em que altura do trecho.
    public bool Cut(Vector3 a, Vector3 e, float r, out Vector3 push, out float at) {
        push = default; at = .5f; float bx = b.extents.x + r, by = b.extents.y + r, bz = b.extents.z + r;
        if (a.x < c.x - bx && e.x < c.x - bx || a.x > c.x + bx && e.x > c.x + bx || a.y > c.y + by && e.y > c.y + by || a.y < c.y - by && e.y < c.y - by || a.z < c.z - bz && e.z < c.z - bz || a.z > c.z + bz && e.z > c.z + bz) return false;
        Vector3 u = In(a), d = In(e) - u; float t0 = 0, t1 = 1; Vector3 H = new Vector3(h.x + r, h.y + r, h.z + r);
        for (int k = 0; k < 3; k++) { if (Mathf.Abs(d[k]) < 1e-7f) { if (Mathf.Abs(u[k]) >= H[k]) return false; continue; } float i = 1 / d[k], x = (-H[k] - u[k]) * i, y = (H[k] - u[k]) * i; if (x > y) (x, y) = (y, x); if (x > t0) t0 = x; if (y < t1) t1 = y; if (t0 >= t1) return false; }
        Vector3 p = u + d * t0, q = u + d * t1; float best = 1e9f; Vector3 way = default;
        for (int k = 0; k < 3; k++) {
            if (Mathf.Abs(p[k] - q[k]) > 2 * H[k] - .002f) continue; // entra por um lado e sai pelo outro: por aqui não tem saída
            float up = H[k] - Mathf.Min(p[k], q[k]), dn = H[k] + Mathf.Max(p[k], q[k]); if (up < best) { best = up; way = default; way[k] = up; } if ((k != 1 || Hangs) && dn < best) { best = dn; way = default; way[k] = -dn; }
        }
        if (best > 1e8f || best < .0005f) return false; push = Dir(way); at = (t0 + t1) / 2; return true;
    }
}

public static partial class World {
    public static readonly List<Block> hard = new List<Block>();
    /// Junta tudo que segura cabo: as paredes e racks já conhecidos e cada móvel com corpo.
    public static void Harden() {
        hard.Clear(); Physics.SyncTransforms(); foreach (var s in solids) hard.Add(new Block(s)); hard.AddRange(tortos); hard.AddRange(degraus);
        foreach (var k in Root.GetComponentsInChildren<BoxCollider>()) {
            if (k.isTrigger || k.name == "Rampa" || k.GetComponentInParent<Vehicle>() || k.GetComponentInParent<Kombi>() || k.GetComponentInParent<Elevador>() || k.GetComponentInParent<Machine>()) continue; var n = new Block(k); if (n.b.max.y < .05f || n.b.size.magnitude < .12f) continue;
            if (!solids.Exists(s => { s.Expand(.004f); return s.Contains(n.b.min) && s.Contains(n.b.max); }) && !tortos.Exists(q => (q.c - n.c).sqrMagnitude < .0001f && (q.h - n.h).sqrMagnitude < .0001f)) hard.Add(n);
        }
    }
    /// As caixas perto de uma região, com as máquinas que o jogador pôs.
    public static void Around(Bounds r, List<Block> l) { l.Clear(); foreach (var k in hard) if (k.b.Intersects(r)) l.Add(k); foreach (var m in Game.I.machines) if (m && m.body != null && m.gameObject.activeSelf && m.body.b.Intersects(r)) l.Add(m.body); }
    public static bool Slide(Vector3 from, ref Vector3 to, float r, float ry, List<Block> l) { bool hit = false; for (int k = 0; k < 3; k++) { bool any = false; for (int i = 0; i < l.Count; i++) any |= l[i].Sweep(from, ref to, r, ry); if (!any) break; hit = true; } return hit; }
    static readonly List<Block> hands = new List<Block>();
    /// Prepara as caixas perto do corpo, uma vez por quadro.
    public static void Reach(Vector3 body) => Around(new Bounds(body, new Vector3(5, 5, 5)), hands);
    /// A mão recua quando encosta na parede: a ponta nunca passa para o outro lado.
    public static Vector3 Hand(Vector3 body, Vector3 p) { var o = new Vector3(body.x, Mathf.Clamp(p.y, Chao(body + Vector3.up * .3f) + .3f, body.y + 1.7f), body.z); float ch = Chao(p) + .06f; if (p.y < ch) p.y = ch; Slide(o, ref p, .15f, .05f, hands); return p; }
    public static bool Clear(Vector3 a, Vector3 b, List<Block> l) { foreach (var k in l) if (k.Cut(a, b, 0, out _, out _)) return false; return true; }
}
