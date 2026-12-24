using UnityEngine;

/// Letreiro de neon da sala: o nome e o tubo em volta atravessam a névoa, mas não atravessam parede. Sala fechada fica fraca, sala sem energia pisca.
public class Neon : MonoBehaviour {
    public const float Alcance = 45; static Mesh folha; public int sala; public float ver, luz; Material letra, tubo; Transform nome; Vector3 p0, p1; float cresce = 1; Vector3 s0; Renderer rl, rt; float quando, alvo; int vez;
    static readonly int Ver = Shader.PropertyToID("_Ver"), Luz = Shader.PropertyToID("_Luz");
    public static Color Cor(int s) { var c = World.SecCol[s]; float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); return Color.Lerp(c / m, Color.white, .12f); }
    /// t: a placa; nome: o texto já montado nela; largura e altura do tubo em metros.
    public static void Poe(Transform t, TextMesh nome, int s, float w, float h) {
        var n = t.gameObject.AddComponent<Neon>(); n.sala = s; var sh = Resources.Load<Shader>("FioNeon"); var r = nome.GetComponent<MeshRenderer>(); n.letra = new Material(sh) { mainTexture = r.sharedMaterial.mainTexture }; n.letra.SetColor("_Cor", Cor(s)); n.letra.renderQueue = 3022; r.sharedMaterial = n.letra; n.rl = r; nome.gameObject.layer = Psx.Neon; n.nome = nome.transform; n.p0 = n.nome.localPosition; n.p1 = new Vector3(0, 0, n.p0.z); n.s0 = n.nome.localScale; var tam = r.localBounds.size; n.cresce = Mathf.Clamp(Mathf.Min((w - .5f) / Mathf.Max(.1f, tam.x * n.s0.x), (h - .3f) / Mathf.Max(.1f, tam.y * n.s0.y)), 1, 2.2f);
        var g = new GameObject("Tubo") { layer = Psx.Neon }; g.transform.SetParent(t, false); g.transform.localPosition = new Vector3(0, 0, -.085f); g.transform.localScale = new Vector3(w + .9f, h + .9f, 1); g.AddComponent<MeshFilter>().sharedMesh = Folha(); n.rt = g.AddComponent<MeshRenderer>(); n.tubo = new Material(sh); n.tubo.SetColor("_Cor", Cor(s)); n.tubo.SetFloat("_Moldura", 1); n.tubo.SetVector("_Tam", new Vector4(w / 2, h / 2, .16f, .022f)); n.tubo.renderQueue = 3021; n.rt.sharedMaterial = n.tubo; n.Acende(0);
    }
    static Mesh Folha() { if (folha) return folha; folha = new Mesh { name = "Folha" }; folha.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) }; folha.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }; folha.triangles = new[] { 0, 2, 1, 1, 2, 3 }; folha.RecalculateBounds(); return folha; }
    void Acende(float v) { ver = v; bool on = v > .004f; if (rl.enabled != on) rl.enabled = rt.enabled = on; if (!on) return; letra.SetFloat(Ver, v); tubo.SetFloat(Ver, v); letra.SetFloat(Luz, luz); tubo.SetFloat(Luz, luz); }
    /// Dá para ver algum pedaço da placa daqui? As grades deixam passar.
    bool Livre(Vector3 olho) { for (int k = 0; k < 3; k++) { var p = transform.TransformPoint(new Vector3(((k + vez) % 3 - 1) * 2.6f, .1f, -.4f)); if (Game.Enxerga(olho, p)) { vez = (k + vez) % 3; return true; } } return false; }
    void LateUpdate() {
        var g = Game.I; var c = g && g.player ? g.player.cam : null; if (!c) return; var olho = c.transform.position; float d = (olho - transform.position).magnitude;
        if (Time.unscaledTime >= quando) { quando = Time.unscaledTime + .10f + sala * .003f; alvo = d < Alcance && transform.InverseTransformPoint(olho).z < 0 && !Psx.Escuro && Livre(olho) ? Mathf.Clamp01((Alcance - d) / 6) : 0; }
        float longe = Mathf.SmoothStep(0, 1, (d - 9) / 7); nome.localPosition = Vector3.Lerp(p0, p1, longe); nome.localScale = s0 * Mathf.Lerp(1, cresce, longe); // de longe o ícone some na névoa e o nome toma a placa toda
        var s = g.sectors.Count > sala ? g.sectors[sala] : null; float T = Time.time + sala * 7.3f; luz = !s || s.open ? .94f + .06f * Mathf.Sin(T * 23) : .5f; if (s && s.open && s.tripped) luz = Mathf.PerlinNoise(T * 7, sala) > .5f ? .85f : .16f; else if (Mathf.PerlinNoise(T * .6f, sala * 3.1f) > .86f && Mathf.Repeat(T * 11, 1) > .5f) luz *= .55f;
        Acende(Mathf.MoveTowards(ver, alvo * (1 - Psx.Aperto), Time.unscaledDeltaTime * 5));
    }
    void OnDestroy() { if (letra) Destroy(letra); if (tubo) Destroy(tubo); }
}
