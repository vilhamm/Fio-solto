using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class Game {
    /// Os rostos de perto, a uma distância de conversa e de longe, no galpão, e os retratos da sala.
    IEnumerator FaceShots() {
        yield return null; yield return null; string dir = Application.dataPath + "/", tag = Arg("-normal") ? "n" : ""; Open(Screen2.None); foreach (var r in racks) r.broken = false; var ns = new[] { "Victor", "Nikinho", "Biassi", "Willian", "Trevisol", "Cattani", "Biel", "Gordao", "Beto", "Ana Maria", "Lia" }; var l = new List<Mate>();
        for (int i = 0; i < 8; i++) { var m = Mate.Make(i + 1, ns[i], Vector3.zero); m.yaw = 180; mates.Add(m); l.Add(m); } nick = "Dono"; if (Arg("-normal")) Psx.Set(false); if (Arg("-duas")) Psx.A.gente = 2;
        foreach (var (name, dist, gap) in new[] { ("perto", 1.25f, .72f), ("conversa", 2.6f, .85f), ("longe", 7f, 1f) }) for (int g = 0; g < (dist < 5 ? 2 : 1); g++) {
            int n = dist < 5 ? 4 : 8; Look(1, -18, new Vector3(0, 1.5f, -10)); for (int i = 0; i < 8; i++) { bool on = n == 8 || i / 4 == g; int k = i % n; l[i].gameObject.SetActive(on); l[i].Pose(new Vector3((k - (n - 1) / 2f) * gap, .05f, -18 + dist), 180, 0); l[i].transform.position = l[i].goal; } toastT = popT = 0; yield return new WaitForSeconds(.5f); toastT = popT = 0; yield return Shot("ro-" + name + (g + 1) + tag);
        }
        const int Z = 256; var sheet = new Texture2D(Z * 4, Z * 2, TextureFormat.RGB24, false); for (int i = 0; i < 8; i++) { var rt = Studio.Shoot(ns[i], i + 1, Z); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, Z, Z), Z * (i % 4), Z * (1 - i / 4)); RenderTexture.active = null; rt.Release(); Destroy(rt); } sheet.Apply(); System.IO.File.WriteAllBytes(dir + "ro-retratos" + tag + ".png", sheet.EncodeToPNG());
        Debug.Log("TESTE FIM: fotos rostos"); Application.Quit();
    }
}
