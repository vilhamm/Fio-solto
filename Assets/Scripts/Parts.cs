using System.Collections.Generic;
using UnityEngine;

/// Tudo com que o jogador interage (olhar e segurar E).
public abstract class Interactable : MonoBehaviour {
    public abstract string Prompt { get; }
    public virtual float Hold => 0f;
    public virtual bool Ready => true;
    public virtual bool Chain => false;
    /// Tecla mostrada na etiqueta da mira.
    public virtual string Key => "E";
    public abstract void Use();
}

public class Plug : Interactable {
    public Cable cable; public int end; public Port target, port; public bool held, riding, parked, used; public float at = -99, taut; /// Quem segura, quando não é o jogador deste computador.
    public Mate by;
    public bool Pinned => held || port || riding; // parked: entregue pelo teleférico, solta no chão da sala
    public Plug Other => cable.plugs[1 - end];
    public override string Prompt {
        get {
            int over = Game.I.CablesOver(cable); string s = "Pegar ponta " + target.Label;
            if (cable.knots > 0 && Game.I.Lv(U.Olho) > 0) s += "  · com nó";
            return over > 0 ? s + "  · presa sob " + over : s;
        }
    }
    public override float Hold => .15f + .16f * Game.I.CablesOver(cable);
    public override bool Ready => !port && !held && !riding;
    public override void Use() { if (Game.I.Grab(this)) Game.I.Armful(this); }
}

public class Port : Interactable {
    public int id; public Rack rack; public Plug plug; public Renderer led; public float bad; public bool aim; int shown = -1;
    public string Label => rack.Letter + "-" + (id % 20 + 1);
    bool Tie => plug && plug.cable.done && !plug.cable.tied && Game.I.Has(U.Velcro);
    bool Velcro => Game.I.tool == 6;
    bool Crimp => plug && !Velcro && plug.cable.done && plug.cable.cat < Game.I.Lv(U.Alicate);
    /// E tira o cabo só antes de existir velcro ou com uma ponta só. Depois disso, ligado só sai com X.
    public bool Pull => plug && !Tie && !Crimp && !Velcro && !(plug.cable.done && Game.I.Has(U.Velcro));
    /// Cabo guardado: E e clique não fazem nada aqui.
    public bool Safe => plug && !Tie && !Crimp && !Pull;
    public bool CanTie => Tie;
    public override string Key => Safe ? "X" : "E";
    public override float Hold => !plug ? 0 : Tie ? Up.TieSec[Game.I.Lv(U.Velcro)] : Crimp ? Up.CrimpSec[Game.I.Lv(U.Alicate)] : .08f;
    public override bool Chain => Tie || Crimp;
    /// Luz da porta: apagada, âmbar com uma ponta, verde com o cabo inteiro, vermelha no erro.
    public int State => bad > Time.time ? 3 : plug ? (plug.cable.done ? (Game.I.sectors[rack.sector].On && !rack.broken && !rack.off ? 2 : 5) : 1) : aim ? 4 : 0;
    public void Show() { int s = State; led.enabled = s != 0 || rack.near; if (s == shown) return; shown = s; led.sharedMaterial = World.Led(s); }
    /// O que o toque faz agora: 0 ligar, 1 prender, 2 trocar conector, 3 tirar, 4 nada.
    public int Mode => !plug ? 0 : Tie ? 1 : Crimp ? 2 : Pull ? 3 : 4;
    public override string Prompt => Safe ? "Tirar o cabo " + Label + (plug.cable.tied ? "   ·   já preso com velcro" : "   ·   falta ligar a outra ponta") : Pull ? "Tirar o cabo " + Label : plug ? (Tie ? (Game.I.data.ties > 0 ? "Prender o cabo " + Label : "Sem velcro: compre mais na vendinha") : "Trocar o conector " + Label + " para " + Cable.Cats[Game.I.Lv(U.Alicate)]) + "   ·   X tira o cabo"
        : rack.broken ? "Rack " + rack.Letter + " com defeito" : Game.I.held.Exists(h => h.target == this) ? "Encaixar em " + Label : "Porta " + Label;
    public override void Use() { if (!plug) Game.I.TryConnect(this); else if (Tie) Game.I.TieAt(this); else if (Crimp) Game.I.Crimp(plug.cable); else if (Pull) Game.I.Detach(this); }
}

public class Dust : Interactable {
    public Rack rack; public int index; public float amount = 1; public bool lamp; Material m; float shown = -1; Color baseColor;
    public override bool Ready => amount > .15f;
    public override string Prompt => rack ? "Tirar a poeira do rack " + rack.Letter : "Limpar a mancha";
    public override float Hold => 1.1f; public override bool Chain => true;
    public override void Use() { Game.I.Clean(this, 1); }
    public void Init(Material mat) { m = mat; baseColor = m.GetColor("_Color"); }
    void Update() {
        if (rack && !Game.I.Frozen && !Game.I.Guest) amount = Mathf.Min(1, amount + Time.deltaTime / 600f * (1 - .15f * Game.I.Lv(U.Cortina)) * (1 - .12f * Game.I.Lv(U.Cera)));
        if (Mathf.Abs(shown - amount) < .02f) return; shown = amount; var c = baseColor; c.a *= Mathf.Clamp01(amount * 1.1f); m.SetColor("_Color", c); GetComponent<Renderer>().enabled = amount > .04f;
    }
}

public class Rack : MonoBehaviour {
    public int index, sector; public Port[] ports = new Port[20]; public bool broken, near = true; public int damage = 1; public Dust dust;
    public GameObject labels; public Vector3 Out => -transform.forward; public Renderer status; public Light beacon; public GameObject smoke;
    public string Letter => (index / World.PerRoom + 1) + ((char)('A' + index % World.PerRoom)).ToString();
    public int Used { get { int n = 0; foreach (var p in ports) if (p.plug) n++; return n; } }
    public bool Full => Used == 20;
    // calor: ambiente a 20 graus, sobe conforme o consumo dividido pelo frio disponível
    public float temp = 20, offT; public bool off;
    public float Kw { get { int u = 0; float k = 0, half = Sector.Kw[sector] / 2; foreach (var p in ports) if (p.plug) { u++; k += half * Cable.CatKw[p.plug.cable.cat]; } return u == 0 ? 0 : k + .4f; } }
    public float Tied { get { int u = 0, t = 0; foreach (var p in ports) if (p.plug) { u++; if (p.plug.cable.tied) t++; } return u == 0 ? 0 : t / (float)u; } }
    /// Frio que chega no rack: o ambiente mais o vento dos ventiladores.
    public float CoolingWith(float wind) { var g = Game.I; return (3 + (Game.SemVento ? 0 : Game.Wind * wind)) * (1 + .4f * g.Lv(U.Serpentina)) * (1 + .12f * g.Lv(U.Cortina)); }
    public float Cooling => CoolingWith(Game.I.air[index]);
    public float TargetWith(float wind, float motor) => broken || off || !Game.I.sectors[sector].On ? 20 : 20 + motor + 16 * Kw * (1 + .5f * dust.amount) * (1 - .2f * Tied) / CoolingWith(wind);
    public float Target { get { float t = TargetWith(Game.I.air[index], Game.I.heat[index]); return t > 20 ? Mathf.Max(20, t + Game.I.Clima(index)) : t; } }
    public static float HotAt => 38 + 2 * Game.I.Lv(U.Exaustor); public static float OffAt => 55 + 3 * Game.I.Lv(U.Exaustor); public bool Hot => temp > HotAt;
    /// Nota 10: cheio, todo preso, frio e sem poeira.
    public bool Ten => Full && !broken && !off && !Hot && Tied > .99f && dust.amount < .3f;
    /// Quanto do sinal passa: zero com defeito, calor e poeira.
    public float Factor => broken || off ? 0 : Mathf.Lerp(1, .6f, (temp - HotAt) / (OffAt - HotAt - 3)) * (1 - .4f * dust.amount);
    public void Tick(float dt) {
        float t = Target; temp += (t - temp) * (1 - Mathf.Exp(-dt / (t > temp ? 40 : 25)));
        if (!off && temp >= OffAt) { off = true; offT = 0; Game.I.Alert("Rack " + Letter + " desligou por calor. Limpe, prenda os cabos ou esfrie."); Game.I.Sound(90, .5f); }
        if (off) { offT += dt; if (offT > 20 && temp <= 36) { off = false; Game.I.Alert("Rack " + Letter + " esfriou e voltou."); } }
    }
    public void Refresh() {
        Color c = broken ? new Color(1, .08f, .04f) : !Game.I.sectors[sector].On ? new Color(.05f, .06f, .08f) : off ? new Color(1, .2f, .02f) : Hot ? new Color(1, .5f, .02f) : new Color(.05f, .9f, .45f);
        status.sharedMaterial = World.Mat(Color.black, .5f, c * 2.4f); if (smoke) smoke.SetActive(broken);
    }
}
public class RackDoor : Interactable {
    public Rack rack;
    public override bool Ready => rack.broken;
    public override string Prompt => Game.I.Lv(U.Maleta) >= rack.damage ? "Consertar o rack " + rack.Letter : Game.I.Has(U.Maleta) ? "Defeito de nível " + rack.damage + ": melhore a maleta" : "Rack com defeito: compre a maleta na vendinha";
    public override float Hold => .4f;
    public override void Use() { Game.I.OpenRepair(rack); }
}
public class Sector : MonoBehaviour {
    public int index; public string Title => World.Room[index]; public bool tripped, open; public List<Light> lights = new List<Light>(); public List<Renderer> bulbs = new List<Renderer>(), tubes = new List<Renderer>(), strips = new List<Renderer>(); public List<Light> fill = new List<Light>(); public Material fan; public Light alarm; public Renderer alarmLens; public Socket[] sockets = new Socket[4]; public bool lampFixed; public Transform lever; public TextMesh screen; public Renderer screenLed;
    public static readonly double[] Rate = { 1450, 20e3, 130e3, 480e3, 1.3e6, 2.8e6, 5e6, 8e6, 12e6, 17e6, 24e6, 33e6, 45e6, 60e6, 80e6, 105e6 }; public static readonly float[] Kw = { .15f, .26f, .38f, .5f, .62f, .76f, .95f, 1.2f, 1.25f, 1.3f, 1.35f, 1.4f, 1.45f, 1.5f, 1.55f, 1.6f }; public static readonly int[] Need = { 0, 36, 84, 135, 190, 245, 300, 360, 440, 500, 560, 620, 680, 740, 800, 860 };
    public string Name => "S" + (index + 1);
    public bool On => open && !tripped;
    public int Cables { get { int n = 0; foreach (var c in Game.I.cables) if (c.done && c.sector == index) n++; return n; } }
    public float over, back; public static float Patience => 45 + 20 * Game.I.Lv(U.Disjuntor);
    public float Load { get { float k = 0; for (int i = 0; i < World.PerRoom; i++) k += Game.I.racks[index * World.PerRoom + i].Kw; return k; } }
    /// A sala tem 12 kW da rua. O resto vem dos geradores ligados no quadro dela.
    public float Limit { get { float k = UnitKw[0] + 6 * Game.I.Lv(U.Solar); foreach (var m in Game.I.machines) if (m.room == index && !m.away) k += m.Kw; return k + Game.I.gk[index]; } }
    public static readonly int[] UnitKw = { 12, 22, 36, 60 };
    public void Refresh() {
        for (int i = 0; i < lights.Count; i++) { bool lit = On && (i == 0 || lampFixed && !Game.I.Fraca); lights[i].enabled = lit; bulbs[i].sharedMaterial = World.Mat(new Color(.3f, .3f, .3f), .4f, lit ? World.LampGlow : Color.black); }
        foreach (var l in fill) l.enabled = On; foreach (var t in tubes) t.sharedMaterial = World.Mat(new Color(.5f, .5f, .5f), .5f, On ? World.TubeGlow : Color.black); foreach (var t in strips) t.sharedMaterial = World.Mat(new Color(.03f, .03f, .03f), .6f, On ? World.SecCol[index] * 1.7f : Color.black);
        fan.SetFloat("_Spin", On ? 9 + index : 0); alarm.enabled = !On; alarmLens.sharedMaterial = World.Mat(new Color(.25f, .02f, .01f), .8f, On ? Color.black : new Color(3.2f, .25f, .1f));
        lever.localRotation = Quaternion.Euler(On ? -35 : 35, 0, 0);
        screen.text = !open ? Name + "\nSEM REDE" : tripped ? Name + "\nDESARMOU" : Name + "\n" + Load.ToString("0.0") + " / " + Game.N1(Limit) + " kW"; screen.color = !On ? new Color(1, .4f, .3f) : Load > Limit ? new Color(1, .75f, .2f) : new Color(.5f, 1, .8f);
        int at = 0; foreach (var m in Game.I.machines) if (m.kind == 1 && m.room == index && !m.away && at < 4) sockets[at++].Show(m.lv); while (at < 4) sockets[at++].Show(-1);
    }
}
public class Breaker : Interactable {
    public Sector s;
    public override bool Ready => s.open && s.tripped;
    public override string Prompt => "Religar o disjuntor da sala " + s.Title; public override float Hold => .7f;
    public override void Use() { s.tripped = false; s.over = 0; Game.I.Flipped(s); Game.I.Sound(200, .25f); Game.I.Say(s.Load > s.Limit ? "Religado, mas ainda passa do limite: em 45 s ele cai de novo. Ponha mais um gerador perto do quadro." : s.Title + " de volta ao ar."); Game.I.Changed(); }
}
/// Tomada do quadro: mostra um gerador ligado.
public class Socket : MonoBehaviour {
    public Sector s; public int slot; public GameObject unit; public Renderer band;
    public void Show(int lv) { unit.SetActive(lv >= 0); if (lv >= 0) band.sharedMaterial = World.Mat(Color.black, .5f, Color.HSVToRGB(.5f - lv * .11f, .85f, 1) * 1.6f); }
}
public class Crate : Interactable {
    public int kind; // 1 gerador, 2 ventilador
    int Stock => kind == 1 ? Game.I.data.unitStock : Game.I.data.acStock; int shown = -1;
    public GameObject model; public TextMesh count; void Update() { if (Stock == shown) return; shown = Stock; model.SetActive(shown > 0); count.text = "×" + shown; }
    public override bool Ready => Stock > 0 && Game.I.carry == 0;
    public override string Prompt => "Guardar no inventário: " + Stock + (kind == 1 ? Stock == 1 ? " gerador" : " geradores" : Stock == 1 ? " ventilador" : " ventiladores");
    public override float Hold => .3f;
    public override void Use() => Game.I.Collect(kind);
}
public class Computer : Interactable {
    public bool console, bairro;
    public override string Prompt => console ? "Ver a central de operações" : bairro ? "Abrir a vendinha do bairro" : "Abrir a vendinha";
    public override void Use() { if (bairro) Game.I.ShopBairro(); else Game.I.Open(console ? Screen2.Console : Screen2.Shop); }
}
/// Uma ponta viajando pelo trilho até a sala dela, onde cai solta no chão.
public class Rider : MonoBehaviour {
    public static readonly List<Rider> all = new List<Rider>(); void OnEnable() => all.Add(this); void OnDisable() => all.Remove(this);
    public Plug plug; public List<Vector3> path; public float wait; int i; Vector3 pos; bool above;
    /// A outra ponta do mesmo cabo ainda vem pelo trilho: espera, para uma não arrastar a outra para fora da sala.
    bool PairLate { get { var o = plug.cable.plugs[1 - plug.end]; return o.riding && all.Exists(r => r.plug == o && !r.above); } }
    void Start() { pos = path[0]; }
    void Update() {
        if (Game.I.Frozen || Game.I.Folga) return; if (wait > 0) { wait -= Time.deltaTime; return; }
        float go = Up.Cable[Game.I.Lv(U.Teleferico)] * Time.deltaTime;
        while (go > 0 && i < path.Count - 1) { float d = Vector3.Distance(pos, path[i + 1]); if (d <= go) { pos = path[++i]; go -= d; if (i == path.Count - 2) { above = true; if (PairLate) { i--; break; } } } else { pos = Vector3.MoveTowards(pos, path[i + 1], go); go = 0; } }
        transform.position = pos; plug.cable.Pin(plug.end, pos + Vector3.down * .12f);
        if (i >= path.Count - 1) { Game.I.Arrive(plug); Destroy(gameObject); }
    }
}
public class Vehicle : Interactable {
    public U kind; public GameObject model; public Transform lift; public float height; Vector3 home; Quaternion homeRot;
    void Start() { home = transform.position; homeRot = transform.rotation; }
    void Update() { if (model) model.SetActive(Game.I.Has(kind)); }
    public override bool Ready => Game.I.Has(kind) && !Game.I.player.ride && !Game.I.Taken(kind);
    public override string Prompt => kind == U.Bike ? "Pedalar" : kind == U.Feira ? "Empurrar o carrinho" : kind == U.Frete ? "Dirigir a kombi" : kind == U.Empilhadeira ? "Subir na empilhadeira" : "Subir no andaime"; public override float Hold => .2f;
    public override void Use() { if (kind == U.Frete && Game.I.held.Count > 0) Game.I.Buzz("Ponha os cabos na caçamba primeiro: dirigir pede as duas mãos."); else if (kind == U.Frete && Game.I.player.modo != 0) return; else Game.I.player.Ride(this); }
    public void Home() { transform.SetPositionAndRotation(home, homeRot); }
}
public class Lamp : Interactable {
    public Sector s;
    public override bool Ready => !s.lampFixed && Game.I.Riding(U.Andaime);
    public override string Prompt => "Trocar a lâmpada da sala " + s.Title; public override float Hold => 1.2f;
    public override void Use() { s.lampFixed = true; Game.I.Sound(900, .3f); Game.I.Earn(System.Math.Max(200e3, Game.I.Rate * 60), "Luminária"); Game.I.Say("Luz nova na sala " + s.Title + ": ela rende " + 4 * Game.I.Lv(U.Andaime) + "% a mais."); Game.I.Changed(); }
}
public class Shredder : Interactable {
    public GameObject model; void Update() { model.SetActive(Game.I.Has(U.Ferro)); }
    public override bool Ready => Game.I.Has(U.Ferro) && Game.I.data.scrap > 0;
    public override string Prompt => "Pesar " + Game.I.data.scrap + " conectores velhos"; public override float Hold => 1;
    public override void Use() { var g = Game.I; g.Earn(g.data.scrap * Up.ScrapSec[g.Lv(U.Ferro)] * g.Rate / Mathf.Max(1, g.Linked), "Sucata"); g.data.scrap = 0; g.Sound(90, .5f); g.Changed(); }
}
