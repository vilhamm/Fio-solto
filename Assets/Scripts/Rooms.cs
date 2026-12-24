using System.Collections.Generic;
using UnityEngine;

/// Um monte de cabos: lugar, tamanho e quanto ainda resta dele.
public class Pile {
    public Vector3 at; public float R, peak, k = 1, goal = 1; public int n; public Transform t; public bool single, gone;
    public float Y(float r) { float q = r / R; return q >= 1 ? 0 : peak * (1 - q * q) * (1 - .25f * q); }
}

/// A planta: oito salas com corredor de racks, avenida, rua do meio e montes de cabos espalhados.
public static partial class World {
    public const int Rooms = 16, PerRoom = 6, RoomCables = 60; public const float RoomW = 13, RoomD = 13, WallH = 3.6f, FrontS = -10, FrontN = 11, Street = 7;
    public static readonly string[] Room = { "Zapzum", "Vidrada", "Fofocaí", "Trocado Já", "Nuvem da Nair", "Novelei", "Arena Lagada", "Fuça-Fuça", "Fominha", "Carona Torta", "Toca Fita", "Aulinha", "Comprei Sem Ver", "Postinho", "Olho Mágico", "Robô Palpiteiro" };
    static readonly string[] Motto = { "recados e áudios compridos", "vídeos que carregam até 99%", "a rede social da calçada", "pagamentos e vaquinhas", "fotos, backups e trovoadas", "séries com final explicado", "jogos online, culpa do lag", "o buscador que mexe em tudo", "comida que chega quase quente", "chega em 3 minutos desde ontem", "música para lavar louça", "ensino à distância, bem à distância", "compras das 3 da manhã", "consulta com câmera desligada", "a rua inteira em 4 pixels", "responde errado com certeza" };
    static readonly string[] Poster = { "ÁUDIO DE 7 MINUTOS?\nRESUME, POR FAVOR", "PULAR ANÚNCIO EM\n5... 4... 5...", "NÃO É FOFOCA,\nÉ SERVIÇO PÚBLICO", "TROCO EM BALA,\nAQUI NÃO", "PREVISÃO DE HOJE:\nNUVEM O DIA TODO", "QUEM CONTAR O FINAL\nLAVA A LOUÇA", "NÃO FUI EU,\nFOI O PING", "VOCÊ QUIS DIZER:\nCABO SOLTO?", "O MOTOBOY JÁ SAIU.\nELE SÓ NÃO CHEGOU", "SEU MOTORISTA\nVIROU PARA O LADO ERRADO", "TROQUE O DISCO,\nNÃO O CABO", "LIGUE A CÂMERA,\nFULANO", "NA FOTO ERA MAIOR", "BEBA ÁGUA E\nREINICIE O ROTEADOR", "SORRIA, VOCÊ ESTÁ\nMEIO BORRADO", "BOA PERGUNTA!\nA RESPOSTA É BANANA" };
    public static readonly List<Pile> piles = new List<Pile>(); public static int PerHall; // montes por galpão
    /// Este monte é um dos dois que ficam dentro da sala do cabo?
    public static bool Own(int heap, int sector) => heap / PerHall == sector / 8 && heap % PerHall / 2 == sector % 8;
    public static Vector3 RoomAt(int s) => Novo(s) ? Entrada(s) : new Vector3((s % 4 < 2 ? 10.5f : 23.5f) * (s % 2 == 0 ? -1 : 1), 0, s % 8 < 4 ? FrontS : FrontN) + Off(s / 8);
    public static int PileAt(Vector3 p) { for (int i = 0; i < piles.Count; i++) { var h = piles[i]; float x = p.x - h.at.x, z = p.z - h.at.z, r = Mathf.Sqrt(x * x + z * z); if (h.k > .06f && r < h.R + .7f && p.y > h.at.y - 1 && p.y - h.at.y < h.Y(r) * h.k + .3f) return i; } return -1; }

    static void Walls(Transform R, int h) {
        Material wall = Mat(h > 0 ? new Color(.47f, .37f, .29f) : new Color(.42f, .41f, .39f), .2f, null, 0, 2), low = Mat(h > 0 ? new Color(.16f, .08f, .065f) : new Color(.10f, .14f, .16f), .4f, null, 0, 2), bar = Mat(new Color(.20f, .24f, .28f), .5f, null, .6f), cap = Mat(Yel * .8f, .4f);
        foreach (float z in new[] { FrontS, FrontN }) foreach (float x in new[] { -17f, -4f, 4f, 17f }) { Solid(Box(R, new Vector3(x, WallH / 2, z + RoomD / 2), new Vector3(.16f, WallH, RoomD), wall)); Box(R, new Vector3(x, .5f, z + RoomD / 2), new Vector3(.19f, 1, RoomD), low, false); Box(R, new Vector3(x, WallH + .03f, z + RoomD / 2), new Vector3(.24f, .07f, RoomD + .2f), bar, false); }
        // fachadas de grade: dá para ver o corredor de racks de fora
        for (int s = h * 8; s < h * 8 + 8; s++) foreach (float z in s % 8 < 4 ? new[] { FrontS, FrontS + RoomD } : new[] { FrontN }) { float cx = RoomAt(s).x - h * OX; foreach (int k in new[] { -1, 1 }) {
            float mx = cx + k * 4.1f; var g = new GameObject("Grade"); g.transform.SetParent(R, false); g.transform.localPosition = new Vector3(mx, WallH / 2, z); g.AddComponent<BoxCollider>().size = new Vector3(4.8f, WallH, .16f); Solid(g);
            Box(R, new Vector3(mx, .5f, z), new Vector3(4.8f, 1, .16f), low, false); Box(R, new Vector3(mx, 1.03f, z), new Vector3(4.8f, .06f, .22f), bar, false); Box(R, new Vector3(mx, 2.3f, z), new Vector3(4.8f, .05f, .06f), bar, false, .008f); Box(R, new Vector3(mx, 3.5f, z), new Vector3(4.8f, .2f, .18f), bar, false);
            for (int i = 0; i < 17; i++) Box(R, new Vector3(mx - 2.32f + i * .29f, 2.22f, z), new Vector3(.03f, 2.4f, .03f), bar, false, .005f, false); Box(R, new Vector3(cx + k * 1.78f, 1.6f, z), new Vector3(.2f, 3.2f, .3f), Mat(Color.Lerp(SecCol[s] * .6f, new Color(.2f, .2f, .2f), .25f), .5f), false, .05f); }
            Box(R, new Vector3(cx, 3.35f, z), new Vector3(3.72f, .5f, .2f), bar); }
    }

    static void Disk(Transform t, float x, float y, float r, Material m, float z = 0) => Part(t, Geo.Cyl(r, .05f), new Vector3(x, y, z), m, false).localRotation = Quaternion.Euler(90, 0, 0);
    /// Símbolo inventado de cada serviço, feito de discos e caixas.
    static void Icon(Transform parent, Vector3 pos, int s) {
        var t = new GameObject("Simbolo").transform; t.SetParent(parent, false); t.localPosition = pos; Material a = Mat(Color.black, .5f, SecCol[s] * 2.4f), d = Mat(Dark, .5f), w = Mat(Color.black, .5f, new Color(1.8f, 1.9f, 2)); Transform B(float x, float y, float sx, float sy, Material m, float rot = 0, float z = 0) { var q = Box(t, new Vector3(x, y, z), new Vector3(sx, sy, .05f), m, false, .012f, false).transform; q.localRotation = Quaternion.Euler(0, 0, rot); return q; }
        if (s == 0) { B(0, .06f, .62f, .42f, a); B(-.16f, -.18f, .16f, .16f, a, 45); for (int k = -1; k < 2; k++) Disk(t, k * .16f, .06f, .045f, d, -.03f); }
        else if (s == 1) { B(0, 0, .7f, .5f, a); Part(t, Geo.Lathe(3, 0, -.03f, .17f, -.03f, .17f, .03f, 0, .03f), new Vector3(-.02f, 0, -.03f), w, false).localRotation = Quaternion.Euler(90, 0, 0); }
        else if (s == 2) { Disk(t, -.13f, .1f, .17f, a); Disk(t, .13f, .1f, .17f, a); B(0, -.02f, .3f, .3f, a, 45); }
        else if (s == 3) { Disk(t, 0, 0, .32f, a); Disk(t, 0, 0, .25f, d, -.02f); B(0, 0, .07f, .3f, a, 0, -.045f); B(0, .08f, .2f, .05f, a, 0, -.045f); B(0, -.08f, .2f, .05f, a, 0, -.045f); }
        else if (s == 4) { Disk(t, -.2f, -.03f, .16f, a); Disk(t, .04f, .08f, .23f, a); Disk(t, .25f, -.04f, .15f, a); B(.02f, -.11f, .46f, .15f, a); }
        else if (s == 5) { B(0, -.04f, .66f, .46f, a); B(-.05f, -.04f, .46f, .34f, d, 0, -.02f); B(-.1f, .27f, .03f, .22f, a, 25); B(.1f, .27f, .03f, .22f, a, -25); }
        else if (s == 6) { B(0, -.16f, .62f, .2f, a); B(-.12f, .06f, .06f, .3f, a); Disk(t, -.12f, .23f, .11f, w); Disk(t, .14f, -.1f, .06f, w, -.03f); }
        else if (s == 8) { Disk(t, 0, -.02f, .3f, w); Disk(t, 0, -.02f, .2f, a, -.03f); B(-.38f, 0, .05f, .5f, a); B(.38f, 0, .07f, .5f, a); }
        else if (s == 9) { B(0, -.04f, .7f, .2f, a); B(-.03f, .12f, .36f, .18f, a); Disk(t, -.2f, -.16f, .1f, w, -.03f); Disk(t, .2f, -.16f, .1f, w, -.03f); }
        else if (s == 10) { B(0, 0, .72f, .46f, a); B(0, -.02f, .5f, .2f, d, 0, -.02f); Disk(t, -.14f, -.02f, .08f, w, -.04f); Disk(t, .14f, -.02f, .08f, w, -.04f); }
        else if (s == 11) { B(0, .08f, .5f, .5f, a, 45); B(0, -.12f, .34f, .16f, a); B(.33f, -.06f, .03f, .3f, w); }
        else if (s == 12) { B(0, -.08f, .56f, .42f, a); B(-.13f, .2f, .04f, .2f, a); B(.13f, .2f, .04f, .2f, a); B(0, .29f, .3f, .04f, a); Text("?", t, new Vector3(0, -.08f, -.035f), Quaternion.identity, .3f, Color.white); }
        else if (s == 13) { Disk(t, 0, 0, .32f, w); B(0, 0, .14f, .46f, a, 0, -.03f); B(0, 0, .46f, .14f, a, 0, -.035f); }
        else if (s == 14) { Disk(t, 0, 0, .32f, a); Disk(t, 0, 0, .22f, d, -.02f); Disk(t, 0, 0, .12f, w, -.04f); }
        else if (s == 15) { B(0, -.04f, .56f, .44f, a); B(0, .24f, .04f, .16f, a); Disk(t, 0, .34f, .06f, w); Disk(t, -.13f, 0, .07f, d, -.03f); Disk(t, .13f, 0, .07f, d, -.03f); B(0, -.17f, .26f, .04f, d, 0, -.03f); }
        else { Disk(t, -.06f, .08f, .25f, a); Disk(t, -.06f, .08f, .17f, d, -.02f); B(.2f, -.2f, .1f, .34f, a, 45); }
    }
    static void Sign(Transform parent, Vector3 pos, float yaw, int s) {
        var t = new GameObject("Placa").transform; t.SetParent(parent, false); t.localPosition = pos; t.localRotation = Quaternion.Euler(0, yaw, 0);
        Box(t, Vector3.zero, new Vector3(6.4f, 1.1f, .12f), Mat(Dark, .5f), false, .02f); Box(t, new Vector3(0, -.57f, 0), new Vector3(6.4f, .05f, .14f), Mat(Color.black, .5f, SecCol[s] * 2.2f), false, .008f); Icon(t, new Vector3(-2.6f, 0, -.1f), s);
        var nome = Text(Room[s].ToUpper(), t, new Vector3(.35f, .14f, -.075f), Quaternion.identity, Room[s].Length > 13 ? .38f : Room[s].Length > 11 ? .44f : .52f, Color.white); Text("SALA " + (s + 1) + "  ·  " + Motto[s], t, new Vector3(.35f, -.33f, -.075f), Quaternion.identity, .2f, Color.Lerp(SecCol[s], Color.white, .45f)); Neon.Poe(t, nome, s, 6.62f, 1.36f);
    }

    static void MakeSector(Game g, int s) {
        if (Novo(s)) { MakeSala(g, s); return; }
        var root = new GameObject("Sala " + (s + 1)).transform; root.SetParent(Root, false); root.localPosition = RoomAt(s); var sec = root.gameObject.AddComponent<Sector>(); sec.index = s; g.sectors.Add(sec); Color sc = SecCol[s];
        Material tile = Mat(Color.Lerp(new Color(.40f, .40f, .39f), sc, s == 0 ? .05f : .2f), .62f, null, .05f, 3), beam = Mat(new Color(.20f, .24f, .28f), .45f, null, .5f), tray = Mat(new Color(.5f, .53f, .56f), .55f, null, .8f, 4), band = Mat(sc * .55f, .35f);
        Box(root, new Vector3(0, .003f, 6.5f), new Vector3(12.8f, .014f, 12.8f), tile, false, .003f, false); Box(root, new Vector3(0, .012f, 0), new Vector3(3.3f, .014f, .5f), band, false, .003f, false); for (int i = 0; i < PerRoom; i++) { var at = RackAt(s, i, out float yw); Box(root, at + new Vector3(yw < 0 ? .14f : -.14f, .012f, 0), new Vector3(.08f, .012f, 1.8f), band, false, .003f, false); } foreach (int k in new[] { -1, 1 }) { Box(root, new Vector3(k * 6.4f, 1.5f, 6.5f), new Vector3(.03f, .22f, 12.8f), band, false, .006f); }
        // ventoinhas, luz ambiente da sala, lâmpadas compridas do corredor e luz vermelha de sala sem energia
        var fan = new Material(Resources.Load<Shader>("FioFan")); fan.SetColor("_Color", sc); Psx.Dress(fan, "FioFan"); fans.Add(fan); sec.fan = fan;
        Light Fill(Vector3 p, Color c, float range, float power) { var l = new GameObject("Luz ambiente").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = p; l.type = LightType.Point; l.color = c; l.range = range; l.intensity = power; l.shadows = LightShadows.None; return l; }
        var warm = new Color(1, .80f, .58f); foreach (float z in new[] { 6.6f, 9.9f }) sec.fill.Add(Fill(new Vector3(Shape[s] == 2 ? z < 8 ? -2.3f : 2.3f : Shape[s] == 1 ? -.35f : 0, 2.75f, Shape[s] == 2 ? 8.2f : z), Color.Lerp(new Color(1, .95f, .87f), sc, s == 0 ? 0 : .3f), Shape[s] == 0 ? 5 : 6, 1.15f));
        foreach (int k in new[] { -1, 1 }) {
            sec.fill.Add(Fill(new Vector3(k * 5.5f, 2.75f, 6.6f), s == 0 ? warm : Color.Lerp(warm, sc, .4f), 7, 2)); Box(root, new Vector3(k * 6.36f, 2.55f, 6.6f), new Vector3(.08f, .34f, .16f), beam, false, .03f); fix = false; var sc2 = Part(root, Geo.Lathe(20, 0, -.13f, .07f, -.12f, .115f, -.06f, .12f, .02f, .11f, .1f, 0, .1f), new Vector3(k * 6.24f, 2.55f, 6.6f), Mat(Color.black), false); sec.tubes.Add(sc2.GetComponent<Renderer>());
            for (int i = 0; i < 2; i++) { var tp = new Vector3(k * .62f, 3.04f, 6.75f + i * 2.9f); fix = true; Box(root, tp + Vector3.up * .05f, new Vector3(.13f, .05f, 2.6f), tray, false, .02f); fix = false; var tu = Part(root, Geo.Cyl(.02f, 2.45f, .006f), tp, Mat(Color.black), false); tu.localRotation = Quaternion.Euler(90, 0, 0); sec.tubes.Add(tu.GetComponent<Renderer>()); }
            fix = true;
        }
        sec.alarm = Fill(new Vector3(0, 2.9f, .7f), new Color(1, .13f, .07f), 7, 2.4f); Part(root, Geo.Cyl(.1f, .05f), new Vector3(0, 3.35f, .125f), beam, false).localRotation = Quaternion.Euler(90, 0, 0); fix = false; var al = Part(root, Geo.Lathe(18, .075f, 0, .075f, .05f, .05f, .09f, 0, .105f), new Vector3(0, 3.35f, .14f), Mat(Color.black), false); al.localRotation = Quaternion.Euler(90, 0, 0); sec.alarmLens = al.GetComponent<Renderer>(); fix = true;
        var rp = new GameObject("Reflexo da sala").AddComponent<ReflectionProbe>(); rp.transform.SetParent(root, false); rp.transform.localPosition = new Vector3(0, 2.1f, 3.4f); rp.center = new Vector3(0, 1.5f, 3.1f); rp.size = new Vector3(13, 7.2f, 13); rp.importance = 2; rp.blendDistance = .6f; rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; rp.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting; rp.resolution = 128; rp.hdr = true; rp.boxProjection = true; rp.nearClipPlane = .2f; rp.farClipPlane = 40; rp.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor; rp.backgroundColor = new Color(.05f, .055f, .065f); roomProbes.Add(rp);
        // corredor: três racks de cada lado, um de frente para o outro
        for (int i = 0; i < PerRoom; i++) { var at = RackAt(s, i, out float yw); MakeRack(g, sec, root, at, yw, s * PerRoom + i); }
        // calha no alto e escadinhas entre os racks
        foreach (int k in new[] { -1, 1 }) Box(root, new Vector3(k * .24f, TrayY + .07f, 8.2f), new Vector3(.025f, .16f, 5.8f), tray, false, .005f); for (int k = 0; k < 15; k++) Box(root, new Vector3(0, TrayY, 5.4f + k * .4f), new Vector3(.48f, .02f, .06f), tray, false, .004f); foreach (float z in new[] { 5.5f, 8.2f, 10.9f }) foreach (int k in new[] { -1, 1 }) Cyl(root, new Vector3(k * .24f, TrayY, z), new Vector3(k * .24f, HY, z), .012f, tray);
        for (int i = 0; i < PerRoom; i++) { var at = RackAt(s, i, out float yw); int k = at.x < 0 ? -1 : 1, o = yw < 0 ? 1 : -1; float z = at.z + .88f * o, far = Mathf.Abs(at.x) + (k == o ? .12f : .02f); Box(root, new Vector3(k * (.24f + far) / 2, TrayY, z), new Vector3(far - .24f, .02f, .14f), tray, false, .004f); foreach (int e in new[] { -1, 1 }) Box(root, new Vector3(at.x - o * .06f, 1.7f, z + e * .06f), new Vector3(.03f, 3.3f, .02f), tray, false, .004f); }
        // luminárias: a do fundo está queimada
        for (int k = 0; k < 2; k++) { var b = LampAt(root, new Vector3(0, k == 0 ? 4.7f : 3.9f + .7f * (s % 3 + 1), k == 0 ? 4.6f : 11.6f), new Color(1f, .94f, .85f), k == 0 ? 4.2f : 3.6f, 124, out var l, out var r); sec.lights.Add(l); sec.bulbs.Add(r); if (k == 1) { var lamp = Trigger<Lamp>(root, new Vector3(0, b.localPosition.y, 11.6f), new Vector3(1.2f, .8f, 1.2f)); lamp.s = sec; } }
        PanelBox(g, sec, root, new Vector3(5.9f, 0, 2.7f), 90);
        // nome da sala na fachada, cartaz e carretel
        Sign(root, new Vector3(0, 4.2f, -.06f), 0, s); if (s % 8 < 4) Sign(root, new Vector3(0, 4.2f, RoomD + .06f), 180, s);
        Box(root, new Vector3(-6.38f, 2.55f, 2.7f), new Vector3(.05f, 1.1f, 3.5f), Mat(Dark, .3f), false); Text(Poster[s], root, new Vector3(-6.34f, 2.55f, 2.7f), Quaternion.Euler(0, -90, 0), .27f, Color.Lerp(sc, Color.white, .3f));
        var wood = Mat(Wood * 1.3f, .25f); var sp = new Vector3(-5.1f, 0, 9.6f); Cyl(root, sp + Vector3.up * .02f, sp + Vector3.up * .1f, .75f, wood); Cyl(root, sp + Vector3.up * .1f, sp + Vector3.up * .8f, .42f, Mat(sc * .45f, .5f)); Cyl(root, sp + Vector3.up * .8f, sp + Vector3.up * .88f, .75f, wood); var hit = new GameObject("Carretel"); hit.transform.SetParent(root, false); hit.transform.localPosition = sp + Vector3.up * .45f; hit.AddComponent<BoxCollider>().size = new Vector3(1.3f, .9f, 1.3f); Solid(hit);
        Novelty(g, s, root);
        for (int k = 0; k < 2; k++) Box(root, new Vector3(-5.6f + k * .75f, .3f, 7.4f - k * .2f), new Vector3(.65f, .6f, .6f), Mat(new Color(.42f, .29f, .16f), .15f), true, .02f);
    }

    /// Painel de energia encostado na parede: quatro tomadas para unidades, alavanca e telinha.
    static void PanelBox(Game g, Sector sec, Transform root, Vector3 at, float yaw) {
        Color sc = SecCol[sec.index];
        var P = new GameObject("Painel").transform; P.SetParent(root, false); P.localPosition = at; P.localRotation = Quaternion.Euler(0, yaw, 0); var cab = Mat(new Color(.24f, .29f, .31f), .45f, null, .3f);
        Corpo(Box(P, new Vector3(0, 1.1f, .25f), new Vector3(1.3f, 2.2f, .5f), cab, true, .03f)); Box(P, new Vector3(0, 2.0f, -.01f), new Vector3(1.2f, .3f, .04f), Mat(Dark, .6f), false, .01f); Box(P, new Vector3(0, .1f, .22f), new Vector3(1.34f, .2f, .54f), Mat(Yel, .4f, null, 0, 6), false);
        fix = false; sec.screen = Text("", P, new Vector3(.12f, 2.0f, -.04f), Quaternion.identity, .085f, Color.white); fix = true;
        Text("ENERGIA " + sec.Name, P, new Vector3(0, 2.32f, 0), Quaternion.identity, .12f, sc);
        for (int i = 0; i < 4; i++) {
            var pos = new Vector3(-.36f + i % 2 * .5f, 1.38f - i / 2 * .58f, 0); Box(P, pos, new Vector3(.42f, .5f, .03f), Mat(Dark, .3f), false, .01f); foreach (int k in new[] { -1, 1 }) Box(P, pos + new Vector3(k * .08f, 0, -.02f), new Vector3(.03f, .08f, .02f), Mat(new Color(.8f, .55f, .2f), .7f, null, .9f), false, .004f);
            var so = Trigger<Socket>(P, pos + Vector3.back * .08f, new Vector3(.44f, .52f, .24f)); Object.DestroyImmediate(so.GetComponent<Collider>()); so.s = sec; so.slot = i; sec.sockets[i] = so; fix = false;
            var u = new GameObject("Unidade"); u.transform.SetParent(so.transform, false); so.unit = u; Part(u.transform, Geo.Box(new Vector3(.38f, .46f, .2f), .025f), Vector3.zero, Plain(new Color(.5f, .52f, .54f), .55f, null, .7f)); so.band = Part(u.transform, Geo.Box(new Vector3(.28f, .04f, .02f), .008f), new Vector3(0, .14f, -.1f), Plain(Dark)).GetComponent<Renderer>(); for (int k = 0; k < 4; k++) Part(u.transform, Geo.Box(new Vector3(.26f, .02f, .02f), .004f), new Vector3(0, .02f - k * .05f, -.1f), Plain(Dark)); fix = true;
        }
        Box(P, new Vector3(.47f, 1.1f, 0), new Vector3(.22f, .5f, .05f), Mat(new Color(.55f, .06f, .04f), .4f), false, .01f); fix = false; var lev = new GameObject("Alavanca").transform; lev.SetParent(P, false); lev.localPosition = new Vector3(.47f, 1.1f, -.03f); Part(lev, Geo.Box(new Vector3(.06f, .05f, .24f), .012f), new Vector3(0, 0, -.1f), Plain(Yel, .5f)); sec.lever = lev; fix = true;
        var br = Trigger<Breaker>(P, new Vector3(.47f, 1.1f, -.1f), new Vector3(.3f, .56f, .34f)); br.s = sec;
    }

    /// Placas da avenida e da rua, faixas no piso e luz dos corredores.
    static void Streets(Transform R, int h) {
        Material dk = Mat(Dark, .5f), paint = Mat(Yel * .8f, .35f), beam = Mat(new Color(.20f, .24f, .28f), .45f, null, .5f);
        void Board(Vector3 p, float yaw, string top, string sub, float w) { var t = new GameObject("Placa").transform; t.SetParent(R, false); t.localPosition = p; t.localRotation = Quaternion.Euler(0, yaw, 0); Box(t, Vector3.zero, new Vector3(w, .95f, .08f), dk, false, .02f); Text(top, t, new Vector3(0, .17f, -.05f), Quaternion.identity, .32f, new Color(1, .75f, .25f)); Text(sub, t, new Vector3(0, -.24f, -.05f), Quaternion.identity, .19f, Color.white); foreach (int k in new[] { -1, 1 }) Cyl(R, p + t.localRotation * new Vector3(k * w * .42f, .45f, 0), new Vector3(p.x, HY, p.z) + t.localRotation * new Vector3(k * w * .42f, 0, 0), .012f, beam); }
        if (h > 0) { Obra(R); Novos12(R); Luzes2(R); return; }
        { Board(new Vector3(0, 4.1f, -9.2f), 0, "AVENIDA DOS FIOS", "em frente: rua do Meio, salas 5 a 8", 5.4f); Board(new Vector3(0, 4.1f, 3.6f), 0, "RUA DO MEIO", "<  5 Nuvem da Nair   7 Arena Lagada      6 Novelei   8 Fuça-Fuça  >", 7.4f); Board(new Vector3(0, 4.1f, 10.6f), 180, "RUA DO MEIO", "<  2 Vidrada   4 Trocado Já      1 Zapzum   3 Fofocaí  >", 6.8f); Board(new Vector3(0, 4.1f, 11.2f), 0, "DEPÓSITO", "cabo que ninguém quis arrumar", 4.6f); }
        foreach (float x in new[] { -3.55f, 3.55f }) foreach (float z in new[] { FrontS + 6.5f, FrontN + 6.5f }) Box(R, new Vector3(x, .002f, z), new Vector3(.14f, .018f, 13), paint, false, .001f, false); foreach (float z in new[] { 3.5f, 10.5f, -10.6f }) Box(R, new Vector3(0, .002f, z), new Vector3(2 * HX - 1, .018f, .14f), paint, false, .001f, false);
        for (int k = 0; k < 14; k++) Box(R, new Vector3(-26 + k * 4, .002f, Street), new Vector3(1.4f, .008f, .14f), Mat(new Color(.7f, .74f, .78f), .3f), false, .001f, false);
        var cool = new Color(1f, .93f, .83f); foreach (float x in new[] { -24f, -12f, 0, 12f, 24f }) LampAt(R, new Vector3(x, 7f, Street), cool, 4.4f, 112, out _, out _); foreach (float z in new[] { -4f, 18f }) LampAt(R, new Vector3(0, 6.6f, z), cool, 4.2f, 100, out _, out _);
    }

    // ---------- montes ----------
    static void Piles(Transform R, int hall) {
        if (hall == 0) piles.Clear(); int first = piles.Count; if (hall > 0) { Montes2(); goto monta; } void P(float x, float z, float r, int n) => piles.Add(new Pile { at = new Vector3(x + hall * OX, 0, z), R = r, peak = n == 1 ? .02f : .62f * r, n = n, single = n == 1 });
        for (int s = 0; s < 8; s++) { var a = RoomAt(s); P(a.x - 3.6f, a.z + 2.95f, 1.5f, 24); P(a.x + 4.42f, a.z + 8.4f, .98f, 12); }
        P(-17, 7, 2.1f, 28); P(17, 7, 2.1f, 28); P(-1, -4, 2, 28); P(0, 18, 2.1f, 28); P(-8, -15, 2.1f, 28); P(15.5f, -15, 2.1f, 28);
        float[] q = { 2.5f, -8, 2.5f, -1, -2.5f, 1.2f, 2.5f, 1.5f, -24, 5, -27.5f, 8.5f, -12.5f, 4.8f, -7.5f, 9.3f, 6, 4.8f, 8.2f, 9.2f, 13, 5.2f, 22, 9, 26.5f, 4.9f, 27.8f, 9, -2.5f, 12.8f, 2.5f, 13, -2.5f, 22, 2.5f, 22.3f, -1.5f, -12.5f, 2.6f, -14, 9, -13.2f, 20.5f, -12.6f, 24.8f, -15, -19, -13.5f }; for (int i = 0; i < q.Length; i += 2) P(q[i], q[i + 1], .5f, 1);
        monta:
        PerHall = piles.Count - first; fix = false; var rnd = new System.Random(31 + hall); float F() => (float)rnd.NextDouble(); Color[] old = { new Color(.05f, .06f, .075f), new Color(.10f, .115f, .13f), new Color(.05f, .11f, .16f), new Color(.19f, .10f, .05f), new Color(.16f, .15f, .11f), new Color(.05f, .12f, .11f) };
        for (int id = first; id < piles.Count; id++) {
            var h = piles[id]; if (h.single) continue; h.t = new GameObject("Monte " + (id + 1)).transform; h.t.SetParent(R, false); h.t.localPosition = h.at; var prof = new List<float>(); for (int i = 0; i <= 10; i++) { float r = i / 10f * h.R * .97f; prof.Insert(0, Mathf.Max(0, h.Y(r) - .1f)); prof.Insert(0, r); }
            var core = Part(h.t, Geo.Lathe(28, prof.ToArray()), Vector3.zero, Plain(new Color(.022f, .024f, .03f), .2f)); core.gameObject.AddComponent<MeshCollider>().sharedMesh = core.GetComponent<MeshFilter>().sharedMesh;
            for (int c = 0; c < 2; c++) {
                var join = new List<CombineInstance>(); int m = Mathf.CeilToInt(h.R * h.R * 3.4f); for (int n = 0; n < m; n++) {
                    float a = F() * 6.283f, rc = h.R * .85f * Mathf.Sqrt(F()), turn = F() > .5f ? 1 : -1, size = h.R * (.22f + F() * .2f), ph = F() * 6, wob = 3 + F() * 5; var pc = new Vector3(Mathf.Cos(a) * rc, 0, Mathf.Sin(a) * rc); var l = new List<Vector3>();
                    for (int k = 0; k < 48; k++) { float t = k / 47f, an = ph + turn * t * 13, rad = size * (.75f + .35f * Mathf.Sin(t * wob * 2 + ph)); var q3 = pc + new Vector3(Mathf.Cos(an) * rad, 0, Mathf.Sin(an) * rad * .8f) + new Vector3(Mathf.Sin(t * wob), 0, Mathf.Cos(t * wob)) * .15f; float mg = q3.magnitude; q3.y = Mathf.Max(.03f, h.Y(mg) + .05f * Mathf.Sin(t * 19 + ph)); l.Add(q3); }
                    var tb = new Geo.Tube(.024f, 5); tb.Set(l, l.Count); join.Add(new CombineInstance { mesh = tb.mesh, transform = Matrix4x4.identity });
                }
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.CombineMeshes(join.ToArray()); foreach (var x in join) Object.Destroy(x.mesh); Part(h.t, mesh, Vector3.zero, Plain(old[(id + c * 3) % 6], .55f));
            }
        }
        fix = true;
    }

    /// Sorteia os pares de cada sala e espalha os cabos: um terço perto, o resto pelos montes do prédio.
    static void MakeCables(Game g, int hall) {
        int s0 = hall * 8, s1 = s0 + 8, h0 = hall * PerHall, i0 = s0 * RoomCables; fix = false; var rnd = new System.Random(2024 + hall); var list = new List<(int s, Port a, Port b)>();
        for (int s = s0; s < s1; s++) {
            var free = new List<List<Port>>(); for (int r = 0; r < PerRoom; r++) { var f = new List<Port>(g.racks[s * PerRoom + r].ports); for (int i = f.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (f[i], f[j]) = (f[j], f[i]); } free.Add(f); }
            Port Take(int r) { var p = free[r][0]; free[r].RemoveAt(0); return p; }
            for (int n = 0; n < RoomCables; n++) { int a = 0; for (int r = 1; r < PerRoom; r++) if (free[r].Count > free[a].Count) a = r; int sum = 0; for (int r = 0; r < PerRoom; r++) if (r != a) sum += free[r].Count; int t = rnd.Next(sum), b = 0; for (int r = 0; r < PerRoom; r++) if (r != a) { if (t < free[r].Count) { b = r; break; } t -= free[r].Count; } list.Add((s, Take(a), Take(b))); }
        }
        int N = list.Count; var room = new int[PerHall]; for (int i = 0; i < room.Length; i++) room[i] = piles[h0 + i].n; var where = new int[N];
        for (int s = 0; s < 8; s++) for (int n = 0; n < 21; n++) { int h = s * 2 + (n < 14 ? 0 : 1); if (hall == 0 && s == 0 && n > 17) h = 22 + n; /* perto da entrada só cabo que já dá para ligar */ where[s * RoomCables + n] = h; room[h]--; }
        for (int s = 0; s < 8; s++) for (int n = 21; n < RoomCables; n++) { float sum = 0; float We(int h) => room[h] / (5 + Vector3.Distance(piles[h0 + h].at, hall > 0 ? Centro(s0 + s) : RoomAt(s0 + s) + Vector3.forward * 5)); for (int h = 0; h < room.Length; h++) sum += We(h); float t = (float)rnd.NextDouble() * sum; int best = -1; for (int h = 0; h < room.Length; h++) if (room[h] > 0) { best = h; if ((t -= We(h)) <= 0) break; } where[s * RoomCables + n] = best; room[best]--; }
        var order = new int[N]; var slot = new int[N]; for (int h = 0; h < PerHall; h++) { // os das primeiras salas ficam por cima
            var l = new List<(float k, int i)>(); for (int i = 0; i < N; i++) if (where[i] == h) l.Add((list[i].s * 10 + rnd.Next(13) + i * .001f, i)); l.Sort((a, b) => b.k.CompareTo(a.k)); var sl = new List<int>(); for (int i = 0; i < l.Count; i++) sl.Insert(rnd.Next(i + 1), i); for (int i = 0; i < l.Count; i++) { order[l[i].i] = i; slot[l[i].i] = sl[i]; } }
        for (int i = 0; i < N; i++) {
            var (s, a, b) = list[i]; var c = new GameObject("Cabo " + (i0 + i + 1)).AddComponent<Cable>(); c.transform.SetParent(Root, false); c.id = i0 + i; c.sector = s; c.heap = h0 + where[i]; c.order = order[i]; float kn = (float)rnd.NextDouble(); c.knots = s == 0 && i % 5 != 1 ? 0 : kn < (hall > 0 ? .5f : .2f + s * .05f) ? 1 + rnd.Next(s < 3 ? 1 : 3) : 0;
            Color.RGBToHSV(SecCol[s], out float hh, out float ss, out float vv); var col = Color.HSVToRGB(Mathf.Repeat(hh + (rnd.Next(100) - 50) * .0005f, 1), ss * (.68f + rnd.Next(20) * .01f), vv * (.45f + rnd.Next(45) * .01f));
            g.cables.Add(c); c.Build(col, Vector3.Distance(a.transform.position, b.transform.position) * 1.25f + 7.5f, slot[i], piles[h0 + where[i]]); c.plugs[0].target = a; c.plugs[1].target = b; c.Tag();
        }
        fix = true;
    }

    // ---------- caminho pelo chão: malha de meio metro ----------
    const float Cell = .5f; const int GX = 241, GZ = 96, GL = GX * GZ; static bool[] wall; static float[] alto; static readonly Dictionary<int, ushort[]> fields = new Dictionary<int, ushort[]>(); // duas camadas: chão e andar de cima do bairro novo
    static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static float Nivel(int c) => c < GL ? 0 : Mathf.Max(0, alto[c - GL]);
    static Vector3 Mid(int c) { int q = c % GL; return new Vector3(-HX + (q % GX + .5f) * Cell, .06f + Nivel(c), -HZ + (q / GX + .5f) * Cell); }
    static int At(Vector3 p) { int c = Mathf.Clamp((int)((p.z + HZ) / Cell), 0, GZ - 1) * GX + Mathf.Clamp((int)((p.x + HX) / Cell), 0, GX - 1); float h = alto[c]; return h >= 0 && p.y >= h - .45f && !(h < .6f && wall[c + GL] && !wall[c]) ? c + GL : c; }
    static bool Solid(int c) {
        var m = Mid(c); float y = Nivel(c); if (c >= GL && !Firme(m)) return true; if (c < GL && m.x > HX + .3f) { float e = Cima(Pl(m)); if (e >= 0 && e < 2.2f && (e > .35f || Firme(m))) return true; }
        foreach (var b in solids) if (b.min.y < y + 1.5f && (y == 0 || b.max.y > y + .1f) && m.x > b.min.x - .3f && m.x < b.max.x + .3f && m.z > b.min.z - .3f && m.z < b.max.z + .3f) return true;
        foreach (var k in tortos) if (k.b.min.y < y + 1.5f && k.b.max.y > y + .1f && k.Has(new Vector3(m.x, k.b.center.y, m.z), -.3f)) return true;
        foreach (var h in piles) if (!h.single && !h.gone && Mathf.Abs(h.at.y - y) < 1) { float x = m.x - h.at.x, z = m.z - h.at.z; if (x * x + z * z < (h.R + .1f) * (h.R + .1f)) return true; } return false;
    }
    static bool Firme(Vector3 m) { var q = Pl(m); return Cima(q) >= 0 && Cima(q + V(.3f, 0)) >= 0 && Cima(q - V(.3f, 0)) >= 0 && Cima(q + V(0, .3f)) >= 0 && Cima(q - V(0, .3f)) >= 0; }
    public static bool Blocked(Vector3 p) => wall[At(p)];
    static void Grid() {
        fields.Clear(); wall = new bool[2 * GL]; alto = new float[GL]; for (int c = 0; c < GL; c++) { var m = new Vector3(-HX + (c % GX + .5f) * Cell, 1, -HZ + (c / GX + .5f) * Cell); if (m.x < HX + .3f) { alto[c] = -1; continue; } var q = Pl(m); float h = Cima(q); if (h < 0) for (int k = 0; k < 8; k++) h = Mathf.Max(h, Cima(q + V(DX[k], DZ[k]) * .4f)); alto[c] = h; }
        for (int c = 0; c < GL; c++) { wall[c] = Solid(c); wall[c + GL] = alto[c] < 0 || Solid(c + GL); }
    }
    /// O monte acabou (ou voltou): refaz só os quadradinhos em volta dele.
    public static void Regrid(Pile h) { if (wall == null || h.single) return; fields.Clear(); for (float x = -h.R - 1; x <= h.R + 1; x += Cell) for (float z = -h.R - 1; z <= h.R + 1; z += Cell) { int c = At(h.at + new Vector3(x, 0, z)) % GL; wall[c] = Solid(c); wall[c + GL] = alto[c] < 0 || Solid(c + GL); } }
    static int Free(int c) { if (!wall[c]) return c; int best = c; float bd = 1e9f; var m = Mid(c); for (int i = 0; i < wall.Length; i++) if (!wall[i]) { var d = Mid(i) - m; d.y *= 3; float q = d.sqrMagnitude; if (q < bd) { bd = q; best = i; } } return best; }
    static bool Step(int c, int k, out int to) {
        int q = c % GL, x = q % GX + DX[k], z = q / GX + DZ[k]; to = 0; if (x < 0 || z < 0 || x >= GX || z >= GZ) return false; int d = DZ[k] * GX + DX[k]; to = c + d; if (!wall[to] && Mathf.Abs(Nivel(to) - Nivel(c)) < .8f) return k < 4 || !wall[c + DX[k]] && !wall[c + DZ[k] * GX];
        if (k > 3) return false; to = c < GL ? q + d + GL : q + d; return !wall[to] && Mathf.Abs(Nivel(to) - Nivel(c)) < .62f; // pé da escada: troca de camada
    }
    static ushort[] Field(int goal) {
        if (fields.TryGetValue(goal, out var f)) return f; if (fields.Count > 120) fields.Clear(); f = new ushort[wall.Length]; for (int i = 0; i < f.Length; i++) f[i] = ushort.MaxValue; f[goal] = 0; var q = new Queue<int>(); q.Enqueue(goal);
        while (q.Count > 0) { int c = q.Dequeue(); for (int k = 0; k < 8; k++) if (Step(c, k, out int t)) { int v = f[c] + (k < 4 ? 10 : 14); if (v < f[t]) { f[t] = (ushort)v; q.Enqueue(t); } } } return fields[goal] = f;
    }
    static bool Sees(Vector3 a, Vector3 b) { float d = Vector3.Distance(a, b); int n = Mathf.CeilToInt(d / .2f); for (int i = 1; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); int c = At(p); if (wall[c] || Mathf.Abs(p.y - .06f - (p.x > HX + .3f && c >= GL ? Mathf.Max(0, Cima(Pl(p))) : 0)) > .3f) return false; } return true; }
    /// Rota mais curta entre dois pontos, desviando de paredes, racks e montes; sobe e desce escada no bairro novo.
    public static List<Vector3> Path(Vector3 a, Vector3 b) {
        int c = At(a), goal = At(b); a.y = c < GL ? .06f : .06f + Mathf.Max(0, Cima(Pl(a))); b.y = goal < GL ? .06f : .06f + Mathf.Max(0, Cima(Pl(b))); c = Free(c); goal = Free(goal); var f = Field(goal); var raw = new List<Vector3> { a }; for (int n = 0; n < 1400 && c != goal; n++) { int best = -1; for (int k = 0; k < 8; k++) if (Step(c, k, out int t) && f[t] < f[c] && (best < 0 || f[t] + (k < 4 ? 10 : 14) < f[best])) best = t; if (best < 0) break; c = best; raw.Add(Mid(c)); } raw.Add(b);
        var l = new List<Vector3> { a }; int i = 0; while (i < raw.Count - 1) { int j = Mathf.Min(raw.Count - 1, i + 40); while (j > i + 1 && !Sees(raw[i], raw[j])) j--; l.Add(raw[j]); i = j; } return l;
    }
}
