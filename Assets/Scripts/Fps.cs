using UnityEngine;

/// Contador de quadros por segundo. F3 liga e desliga; a escolha fica salva.
public partial class Game {
    int fpsOn = -1, fpsN, fps, fpsLow; float fpsT, fpsWorst;
    bool ShowFps { get { if (fpsOn < 0) fpsOn = PlayerPrefs.GetInt("fps", 1); return fpsOn == 1; } }
    void CountFps() {
        if (Input.GetKeyDown(KeyCode.F3)) { bool on = !ShowFps; fpsOn = on ? 1 : 0; PlayerPrefs.SetInt("fps", fpsOn); }
        float dt = Time.unscaledDeltaTime; fpsN++; fpsT += dt; fpsWorst = Mathf.Max(fpsWorst, dt); if (fpsT < .5f) return;
        fps = Mathf.Max(1, Mathf.RoundToInt(fpsN / fpsT)); fpsLow = Mathf.Clamp(Mathf.RoundToInt(1 / fpsWorst), 1, fps); fpsN = 0; fpsT = fpsWorst = 0;
    }
    /// Plaquinha: média de meio segundo e o quadro mais lento dela.
    void FpsTag() {
        if (!ShowFps || fps == 0) return; bool menu = screen == Screen2.Menu; var r = menu ? new Rect(W - 236, H - 92, 206, 38) : new Rect(W / 2 - 103, 114, 206, 38);
        Fill(r, Hx(0x2a211d, .88f), 9); Edge(r, Hx(0x6a5a4c), 2, 9); var c = fps >= 50 ? Hx(0xa8e6a0) : fps >= 30 ? Ama : Hx(0xff9d8c); T(new Rect(r.x + 12, r.y, 100, r.height), fps + " FPS", 23, c, TextAnchor.MiddleLeft, 1); T(new Rect(r.x + 104, r.y, r.width - 116, r.height), "mín " + fpsLow, 19, Hx(0xc9b89f), TextAnchor.MiddleRight, 1);
    }
}
