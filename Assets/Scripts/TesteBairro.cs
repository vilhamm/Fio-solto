using System.Collections;
using UnityEngine;

/// Fotos da versão 0.21: portão, bairro novo, lousa e as quatro prateleiras da vendinha.
public partial class Game {
    IEnumerator HallShots() {
        yield return null; yield return null; yield return null; string k = Psx.On ? "p" : "n"; IEnumerator Foto(string n) { toastT = popT = 0; Shadows(); yield return null; yield return Shot("b-" + k + "-" + n); }
        void At2(float x, float z, Vector3 at) { player.Teleport(new Vector3(x, .05f, z)); player.LookAt(at); } Vector3 V(float x, float y, float z) => new Vector3(x, y, z); float gx = World.HX, gz = World.Street;
        yield return Foto("00-menu"); foreach (var r in racks) r.broken = false; Open(Screen2.None); At2(gx - 7, gz, V(gx, 1.8f, gz)); yield return Foto("01-portao-fechado");
        if (Psx.On || Arg("-loja")) { int pk0 = data.peak; data.peak = 900; data.bytes = 3.2e13; Changed(); Recount(); foreach (var u in Up.All.Values) data.up[(int)u.id] = u.area == 0 ? u.Max : Mathf.Min(u.Max, 2); Open(Screen2.Shop); for (int a = 0; a < 5; a++) { area = a; foreach (var u in Up.All.Values) if (u.area == a && (int)u.id > 40) pick = u.id; yield return Foto("1" + a + "-vendinha"); } data.peak = 500; foreach (var s0 in sectors) s0.open = s0.index < 9; Changed(); area = 4; pick = U.Tirolesa; yield return Foto("15-vendinha"); data.peak = pk0; Changed(); System.Array.Clear(data.up, 0, data.up.Length); Open(Screen2.None); } if (Arg("-loja")) { Debug.Log("FOTOS FIM"); Application.Quit(0); yield break; }
        int n = 0; foreach (var c in cables) if (c.sector < 8 && n++ < 480 && c.id % 9 != 0) { c.Untangle(); Link(c); } foreach (var c in cables) if (Linked < 470 && !c.done && c.sector < 8) Link(c); Changed(); yield return new WaitForSeconds(.8f);
        At2(gx - 7, gz, V(gx, 1.8f, gz)); yield return Foto("02-portao-aberto"); At2(gx + 3, gz, V(gx + 14, 1.6f, gz)); yield return Foto("03-entrada"); At2(gx + 5, gz, V(gx, 1.8f, gz)); yield return Foto("04-portao-de-volta");
        void De(float x, float y, float h, float tx, float ty, float th) { player.Teleport(World.PW(x, y, h + .05f)); player.LookAt(World.PW(tx, ty, th)); }
        foreach (var (nome, x, y, h, tx, ty, th) in new (string, float, float, float, float, float, float)[] { ("05-praca", 30, 14.5f, 0, 30, 25, 2.4f), ("06-kombi", 14, 7, 0, 20, 5, 1), ("07-elevador", 34, 14.6f, 0, 37.6f, 17.4f, 1.6f), ("08-entrega", 27, 7, 0, 24, 3, .5f), ("09a-passarela", 30, 14.8f, 4.5f, 38, 24, 4.4f), ("09b-lanternas", 38, 33, 0, 30, 25, 3), ("09c-escada", 24, 12.5f, 0, 30, 17, 3), ("09d-alto", 22, 32, 4.5f, 36, 18, 3), ("09e-becos", 3, 16, 0, 16, 17, 1.6f) }) { De(x, y, h, tx, ty, th); yield return new WaitForSeconds(.15f); yield return Foto(nome); }
        for (int s = 8; s < 16; s++) { player.Teleport(World.Limiar(s, 1.2f) + Vector3.up * .05f); player.LookAt(World.Centro(s) + Vector3.up * 1.4f); yield return null; yield return Foto("s" + (s + 1) + "a"); player.Teleport(World.PanelAt(s) + Vector3.up * .05f); player.LookAt(World.Centro(s) + Vector3.up * 1.2f); yield return Foto("s" + (s + 1) + "b"); player.Teleport(World.Limiar(s, -4) + Vector3.up * .05f); player.LookAt(World.Limiar(s, 0) + Vector3.up * 2); yield return Foto("s" + (s + 1) + "c"); }
        player.Teleport(World.PW(30, 14.5f, 0.05f));
        Open(Screen2.Console); for (int h = 0; h < 2; h++) { conHall = h; for (int t = 0; t < 2; t++) { conTab = t; yield return Foto("2" + h + t + "-lousa"); } } conTab = 2; yield return Foto("22-lousa-aba3"); conTab = 3; for (int h = 0; h < 2; h++) { conHall = h; yield return Foto("23-planta" + h); } player.Teleport(World.PW(30, 14.8f, 4.55f)); yield return Foto("23-planta2"); conTab = 0; conHall = 0; Open(Screen2.None);
        Debug.Log("FOTOS FIM"); Application.Quit(0);
    }
}
