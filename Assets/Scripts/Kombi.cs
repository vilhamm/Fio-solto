using System.Collections.Generic;
using UnityEngine;

/// A kombi amarela da sala 10. Porta do carona: a carona torta. Volante: o frete. A frente aponta para +z.
public partial class Kombi : MonoBehaviour {
    public static Kombi I; public readonly List<Transform> rodas = new List<Transform>(); public Transform corpo, volante;
    public static void Make(Palco pal, Transform root, Vector3 at, System.Func<Transform, int, Vector3, Vector3, Trick> btn) => World.MakeKombi(pal, root, at, btn);
}
public static partial class World {
    public static void MakeKombi(Palco pal, Transform root, Vector3 at, System.Func<Transform, int, Vector3, Vector3, Trick> btn) {
        bool was = fix; fix = false; var K = No(root, "Kombi", at, Quaternion.Euler(0, 90, 0)); var k = K.gameObject.AddComponent<Kombi>(); Kombi.I = k; var C = No(K, "Carroceria", Vector3.zero, Quaternion.identity); k.corpo = C;
        Material am = Plain(new Color(.86f, .66f, .05f), .7f), creme = Plain(new Color(.8f, .75f, .62f), .7f), ink = Plain(new Color(.02f, .02f, .022f), .2f), cr = Plain(new Color(.75f, .77f, .8f), .85f, null, .95f), gl = Plain(new Color(.012f, .018f, .025f), .95f), wd = Plain(Wood * 1.2f, .3f);
        Transform B(Vector3 p, Vector3 s, Material m, float b = .02f) => Part(C, Geo.Box(s, b), p, m);
        // cabine na frente, caçamba aberta atrás
        B(new Vector3(0, .62f, 0), new Vector3(1.84f, .42f, 4.5f), am, .1f); B(new Vector3(0, .98f, 1.42f), new Vector3(1.86f, .6f, 1.66f), am, .16f); B(new Vector3(0, 1.5f, 1.36f), new Vector3(1.76f, .7f, 1.5f), creme, .18f); B(new Vector3(0, 1.2f, 1.42f), new Vector3(1.88f, .06f, 1.68f), cr); B(new Vector3(0, 1.56f, 2.08f), new Vector3(1.5f, .46f, .07f), gl, .03f); B(new Vector3(0, 1.56f, .62f), new Vector3(1.2f, .36f, .06f), gl, .03f);
        foreach (int s in new[] { -1, 1 }) { B(new Vector3(s * .875f, 1.55f, 1.42f), new Vector3(.05f, .42f, .86f), gl, .03f); B(new Vector3(s * .94f, .98f, 1.12f), new Vector3(.03f, .04f, .2f), cr); B(new Vector3(s * .9f, 1.06f, -.8f), new Vector3(.06f, .46f, 2.86f), am); B(new Vector3(s * 1.05f, 1.45f, 1.95f), new Vector3(.18f, .2f, .06f), ink); B(new Vector3(0, .5f, s * 2.28f), new Vector3(1.8f, .16f, .1f), cr); Text("FRETE TORTO", C, new Vector3(s * .938f, 1.06f, -.8f), Quaternion.Euler(0, -90 * s, 0), .24f, new Color(.25f, .05f, .02f)); }
        B(new Vector3(0, 1.06f, -2.22f), new Vector3(1.8f, .46f, .06f), am); B(new Vector3(0, .85f, -.8f), new Vector3(1.74f, .05f, 2.8f), wd); Text("CTRL-7777", C, new Vector3(0, .6f, -2.29f), Quaternion.identity, .13f, Color.white); Text("CARONA TORTA", C, new Vector3(0, 1.93f, 2.1f), Quaternion.Euler(0, 180, 0), .16f, Color.black); B(new Vector3(0, 1.93f, 2), new Vector3(1.3f, .24f, .16f), Plain(Yel, .5f, Yel * .3f));
        foreach (float z in new[] { -1.4f, 1.4f }) foreach (int s in new[] { -1, 1 }) { var r = No(C, "Roda", new Vector3(s * .86f, .36f, z), Quaternion.identity); k.rodas.Add(r); Part(r, Geo.Lathe(20, 0, -.1f, .2f, -.1f, .34f, -.08f, .36f, 0, .34f, .08f, .2f, .1f, 0, .1f), Vector3.zero, ink).localRotation = Quaternion.Euler(0, 0, 90); Part(r, Geo.Box(new Vector3(.24f, .1f, .26f), .02f), Vector3.zero, cr); }
        foreach (int s in new[] { -1, 1 }) pal.lit.Add(Part(C, Geo.Cyl(.13f, .06f, .02f), new Vector3(s * .62f, .92f, 2.27f), Mat(Color.black), false).GetComponent<Renderer>()); foreach (int s in new[] { -1, 1 }) pal.lit[pal.lit.Count - (s < 0 ? 2 : 1)].transform.localRotation = Quaternion.Euler(90, 0, 0);
        foreach (var (c, z) in new[] { (new Vector3(0, .7f, 0), new Vector3(1.84f, .6f, 4.5f)), (new Vector3(0, 1.35f, 1.4f), new Vector3(1.84f, 1, 1.66f)), (new Vector3(-.9f, 1.1f, -.8f), new Vector3(.08f, .5f, 2.86f)), (new Vector3(.9f, 1.1f, -.8f), new Vector3(.08f, .5f, 2.86f)), (new Vector3(0, 1.1f, -2.22f), new Vector3(1.8f, .5f, .08f)) }) { var b = No(K, "Lataria", c, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); b.size = z; }
        btn(K, 1, new Vector3(1.02f, 1.2f, 1.35f), new Vector3(.3f, 1, 1.1f)); Frete(K); fix = was;
    }
}
