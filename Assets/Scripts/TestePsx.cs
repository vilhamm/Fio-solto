using System.Collections;
using UnityEngine;

/// Fotos do estilo PS1 dentro do galpão, com e sem o estilo.
public partial class Game {
    IEnumerator PsxShots() {
        yield return null; yield return null; yield return null; yield return Shot("x1-menu"); foreach (var r in racks) r.broken = false; int n = 0; foreach (var c in cables) if (c.sector < 2 && n++ < 90) Link(c); Changed(); Open(Screen2.None);
        Look(1, -18, new Vector3(0, 1.8f, -8)); toastT = popT = 0; yield return Shot("x2-patio"); var a = World.RoomAt(0); Look(a.x + 1.4f, a.z + 1.2f, a + new Vector3(-.3f, 1.2f, 5)); toastT = popT = 0; yield return Shot("x3-sala");
        var k = racks[0]; var p = k.transform.position + k.Out * 1.3f; Look(p.x, p.z, k.transform.position + Vector3.up * 1.3f); toastT = popT = 0; yield return Shot("x4-rack"); PsxPanel(); yield return Shot("x5-painel"); PsxPanel();
        Psx.Set(false); yield return null; yield return null; yield return null; toastT = popT = 0; yield return Shot("x6-rack-normal"); Psx.Set(true); yield return Shot("x7-rack-de-volta"); Debug.Log("TESTE FIM: fotos ps1"); Application.Quit();
    }
}
