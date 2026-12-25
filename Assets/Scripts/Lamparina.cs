using UnityEngine;

/// A lamparina da vendinha: luz de querosene que empurra a névoa. Uma compra serve para a turma toda, e cada um acende e apaga a sua com a tecla L.
public partial class Game {
    static readonly float[] LumeAlcance = { 0, 6.5f, 8.5f, 11 }, LumeNevoa = { 0, 3, 6, 9 }; bool acesa = true; public static float LumeNevoaDe(int l) => LumeNevoa[l]; float sopro = -1; Lampada minha;
    /// Bit que vai junto com a ferramenta nas posições: 32 é lamparina acesa.
    public int Lume => acesa && Has(U.Lamparina) && Time.time > sopro ? 32 : 0; public float LumeRaio => LumeAlcance[Lv(U.Lamparina)];
    void Acende() { if (!Has(U.Lamparina)) { Buzz("A lamparina está na vendinha, em Uniforme."); return; } acesa = !acesa; if (acesa) { Sound(1900, .05f, .2f); Sound(320, .12f, .15f); } else Sound(210, .1f, .2f); }
    /// Uma lufada apaga a chama por um instante; ela volta sozinha.
    void Sopra(float s) => sopro = Time.time + s;
    void TickLamparina(float dt) {
        if (Filmando) { Psx.Extra = filmNevoa; if (minha) minha.gameObject.SetActive(false); return; }
        bool on = Lume > 0; Psx.Extra = Mathf.MoveTowards(Psx.Extra, on ? LumeNevoa[Lv(U.Lamparina)] : 0, dt * (on ? 9 : 22)); bool mao = on && player.hand.gameObject.activeInHierarchy && carry == 0;
        if (on && !minha) minha = Lampada.Faz(player.eye, new Vector3(-.42f, -.31f, .70f), .85f); if (minha) { bool ver = on && !(player.me && player.me.gameObject.activeSelf); if (minha.gameObject.activeSelf != ver) minha.gameObject.SetActive(ver); minha.Corpo(mao); }
    }
}

/// O objeto: base, vidro, chama e uma luz que treme.
public class Lampada : MonoBehaviour {
    Light luz; Transform corpo, chama; float seed;
    public static Lampada Faz(Transform pai, Vector3 onde, float tam) {
        var l = new GameObject("Lamparina").AddComponent<Lampada>(); l.transform.SetParent(pai, false); l.transform.localPosition = onde; l.transform.localScale = Vector3.one * tam; l.seed = Random.value * 50; var c = l.corpo = new GameObject("Corpo").transform; c.SetParent(l.transform, false);
        var lata = World.Plain(new Color(.42f, .10f, .05f), .4f); var ferro = World.Plain(new Color(.16f, .14f, .12f), .5f);
        World.Part(c, Geo.Cyl(.062f, .05f, .01f), new Vector3(0, -.09f, 0), lata, false); World.Part(c, Geo.Cyl(.045f, .025f, .005f), new Vector3(0, -.055f, 0), ferro, false); World.Part(c, Geo.Cyl(.048f, .02f, .005f), new Vector3(0, .062f, 0), lata, false); World.Part(c, Geo.Cyl(.026f, .025f, .005f), new Vector3(0, .083f, 0), ferro, false);
        for (int i = 0; i < 4; i++) { float a = (i * 90 + 45) * Mathf.Deg2Rad; World.Part(c, Geo.Box(new Vector3(.007f, .115f, .007f), .001f), new Vector3(Mathf.Cos(a) * .046f, .003f, Mathf.Sin(a) * .046f), ferro, false); }
        World.Part(c, Geo.Box(new Vector3(.006f, .07f, .006f), .001f), new Vector3(-.052f, .10f, 0), ferro, false); World.Part(c, Geo.Box(new Vector3(.006f, .07f, .006f), .001f), new Vector3(.052f, .10f, 0), ferro, false); World.Part(c, Geo.Box(new Vector3(.11f, .008f, .012f), .002f), new Vector3(0, .137f, 0), ferro, false);
        l.chama = World.Part(c, Geo.Lathe(6, .020f, -.03f, .026f, -.012f, .014f, .018f, .002f, .040f), Vector3.zero, World.Glow(new Color(3.2f, 1.7f, .45f)), false);
        l.luz = new GameObject("Luz").AddComponent<Light>(); l.luz.transform.SetParent(l.transform, false); l.luz.transform.localPosition = new Vector3(0, .12f, 0); l.luz.type = LightType.Point; l.luz.color = new Color(1, .66f, .32f); l.luz.shadows = LightShadows.None; l.Update(); return l;
    }
    public void Corpo(bool on) { if (corpo.gameObject.activeSelf != on) corpo.gameObject.SetActive(on); }
    void Update() { float t = Time.time * 1.0f + seed, k = .88f + .12f * Mathf.PerlinNoise(t * 5, seed) + .05f * Mathf.Sin(t * 11); luz.range = Game.I ? Mathf.Max(5, Game.I.LumeRaio) : 6; luz.intensity = 5.2f * k; chama.localScale = new Vector3(1, .8f + .4f * Mathf.PerlinNoise(t * 7, seed + 3), 1); }
}

public partial class Mate {
    public bool lume; Lampada lampada;
    /// Pendurada no cinto do boneco.
    void Lampeja() { if (lume && !lampada && body) lampada = Lampada.Faz(transform, look.small ? new Vector3(-.30f, .52f, .08f) : new Vector3(look.wide > 1.2f ? -.46f : -.31f, .86f, .08f), .9f); if (lampada && lampada.gameObject.activeSelf != lume) lampada.gameObject.SetActive(lume); }
}
