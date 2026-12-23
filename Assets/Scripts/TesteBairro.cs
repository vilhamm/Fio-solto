using System.Collections;
using UnityEngine;

/// Fotos da versão 0.21: portão, bairro novo, lousa e as quatro prateleiras da vendinha.
public partial class Game {
    IEnumerator HallShots() {
        yield return null; yield return null; yield return null; string k = Psx.On ? "p" : "n"; IEnumerator Foto(string n) { toastT = popT = 0; Shadows(); yield return null; yield return Shot("b-" + k + "-" + n); }
        void At2(float x, float z, Vector3 at) { player.Teleport(new Vector3(x, .05f, z)); player.LookAt(at); } Vector3 V(float x, float y, float z) => new Vector3(x, y, z); float gx = World.HX, gz = World.Street;
        yield return Foto("00-menu"); foreach (var r in racks) r.broken = false; Open(Screen2.None); At2(gx - 7, gz, V(gx, 1.8f, gz)); yield return Foto("01-portao-fechado");
        if (Psx.On) { data.bytes = 3.2e13; Recount(); foreach (var u in Up.All.Values) data.up[(int)u.id] = u.area == 0 ? u.Max : Mathf.Min(u.Max, 2); Open(Screen2.Shop); for (int a = 0; a < 4; a++) { area = a; foreach (var u in Up.All.Values) if (u.area == a && (int)u.id > 40) pick = u.id; yield return Foto("1" + a + "-vendinha"); } System.Array.Clear(data.up, 0, 64); Open(Screen2.None); }
        int n = 0; foreach (var c in cables) if (c.sector < 8 && n++ < 480 && c.id % 9 != 0) { c.Untangle(); Link(c); } foreach (var c in cables) if (Linked < 470 && !c.done && c.sector < 8) Link(c); Changed(); yield return new WaitForSeconds(.8f);
        At2(gx - 7, gz, V(gx, 1.8f, gz)); yield return Foto("02-portao-aberto"); At2(gx + 3, gz, V(gx + 14, 1.6f, gz)); yield return Foto("03-entrada"); At2(gx + 5, gz, V(gx, 1.8f, gz)); yield return Foto("04-portao-de-volta");
        var o = V(World.OX, 0, 0); At2(o.x + 1, -18, o + V(0, 2.4f, -6)); yield return Foto("05-patio-novo"); At2(o.x - 6, -11, o + V(-14, 1.5f, -18)); yield return Foto("06-kombi"); At2(o.x + 6, -11, o + V(14, 1.5f, -18)); yield return Foto("07-canto"); At2(o.x + 9, -14, o + V(13, .5f, -18.5f)); yield return Foto("08-entrega");
        for (int s = 8; s < 16; s += 2) { var a = World.RoomAt(s); At2(a.x + 1.4f, a.z + 1.2f, a + V(-.3f, 1.4f, 5)); yield return Foto((s + 1) + "-sala"); }
        Open(Screen2.Console); for (int h = 0; h < 2; h++) { conHall = h; for (int t = 0; t < 2; t++) { conTab = t; yield return Foto("2" + h + t + "-lousa"); } } conTab = 2; yield return Foto("22-lousa-aba3"); conTab = 3; for (int h = 0; h < 2; h++) { conHall = h; yield return Foto("23-planta" + h); } conTab = 0; conHall = 0; Open(Screen2.None);
        Debug.Log("FOTOS FIM"); Application.Quit(0);
    }
}
