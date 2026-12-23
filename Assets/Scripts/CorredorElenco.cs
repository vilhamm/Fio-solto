using System.Collections;
using UnityEngine;

/// O personagem no corredor de teste.
public partial class Corredor {
    const string Hint = "WASD anda, mouse olha, Shift corre\n1 parado, 2 andando, 3 ataque, 0 automático\nF4 ajusta o estilo, Esc volta ao jogo"; Transform actor; Boneco who; int act; float actT, step, turnTo; Vector3 real; float realYaw;
    static readonly float[] Script = { 4, 0, 3.6f, 1, 1.25f, 2, 2, 0, 1.25f, 2 }; int beat;
    void Cast() { actor = new GameObject("Victor").transform; who = new Boneco(actor); Psx.Mark(actor); real = actor.position = new Vector3(.1f, 0, 6.4f); realYaw = 180; actor.rotation = Quaternion.Euler(0, 180, 0); }
    void Keys() {
        for (int k = 0; k < 4; k++) if (Input.GetKeyDown(KeyCode.Alpha0 + k) || Input.GetKeyDown(KeyCode.Keypad0 + k)) { act = k; actT = 0; beat = 0; }
        float dt = Time.deltaTime; actT += dt; int mode = act - 1; if (act == 0) { if (actT > Script[beat * 2]) { actT = 0; beat = (beat + 1) % (Script.Length / 2); } mode = (int)Script[beat * 2 + 1]; } else if (act == 3 && actT > Boneco.Golpe + .6f) actT = 0;
        var me = cc.transform.position; var to = me - real; to.y = 0; if (mode == 1) { if (act == 2 || to.magnitude > 1.3f) { step += dt * 5.2f; if (act == 2 && to.magnitude < 1.2f) turnTo = 0; else { float want = Quaternion.LookRotation(to).eulerAngles.y; realYaw = Mathf.MoveTowardsAngle(realYaw, want, 150 * dt); if (to.magnitude > 1.2f) real += Quaternion.Euler(0, realYaw, 0) * Vector3.forward * (.95f * dt); } real.x = Mathf.Clamp(real.x, -HW + .4f, HW - .4f); real.z = Mathf.Clamp(real.z, .5f, L - .5f); } else mode = 0; }
        else if (to.sqrMagnitude > .1f) realYaw = Mathf.MoveTowardsAngle(realYaw, Quaternion.LookRotation(to).eulerAngles.y, 60 * dt);
        float tick = Boneco.Tick(Time.time); if (tick == turnTo) return; turnTo = tick; actor.SetPositionAndRotation(real, Quaternion.Euler(0, realYaw, 0)); who.Pose((Boneco.Modo)mode, Boneco.Tick(actT), step);
    }
    IEnumerator Shot(string n) { yield return null; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(n + ".png"); yield return null; yield return null; }
    void See(Vector3 from, Vector3 at, float fov) { cam.transform.position = from; cam.transform.LookAt(at); cam.fieldOfView = fov; }
    IEnumerator Shots() {
        yield return null; yield return null; string s = Boneco.Rosto == "psx_rosto" ? "" : "64"; var e = cam.transform.position; yield return Shot("c1-corredor" + s); cc.enabled = false; who.head.localRotation = Quaternion.identity; var p = actor.position; var h = p + Vector3.up * 1.63f; lamp.transform.position = p + new Vector3(.5f, 2.2f, -1.7f); lamp.intensity = 2.4f;
        See(h + new Vector3(0, .02f, -1.1f), h, 28); yield return Shot("c2-frente" + s); See(h + new Vector3(-1.05f, .02f, 0), h, 28); lamp.transform.position = p + new Vector3(-1.1f, 2.2f, -.9f); yield return Shot("c3-perfil" + s); See(h + new Vector3(-.7f, .1f, -.8f), h, 28); yield return Shot("c4-tres" + s); if (s != "") { Debug.Log("TESTE FIM: corredor 64"); Application.Quit(); yield break; }
        lamp.transform.position = p + new Vector3(-.6f, 2.2f, 1.5f); See(h + new Vector3(-.5f, .1f, .95f), h, 28); yield return Shot("c5-costas"); lamp.transform.position = p + new Vector3(.3f, 2.2f, -1.8f); See(p + new Vector3(-.6f, 1.1f, -2.7f), p + Vector3.up * .92f, 42); yield return Shot("c6-corpo"); lamp.transform.position = p + new Vector3(-1.1f, 2.2f, .2f); See(p + new Vector3(-1.15f, 1.0f, .1f), p + Vector3.up * .95f, 80); yield return Shot("c6-lado"); lamp.transform.position = p + new Vector3(-.8f, 2.2f, 1.6f); See(p + new Vector3(-.75f, 1.1f, 2.5f), p + Vector3.up * .92f, 42); yield return Shot("c6-tras"); lamp.transform.position = p + new Vector3(.3f, 2.2f, -1.8f);
        foreach (var (m, n, a) in new[] { (1, 0, 0f), (1, 1, 1.05f), (1, 2, 2.1f), (1, 3, 3.14f), (2, 0, .2f), (2, 1, .36f), (2, 2, .52f), (2, 3, .9f) }) { who.Pose((Boneco.Modo)m, m == 2 ? a : 0, a); if (m == 1) See(p + new Vector3(-1.2f, 1.1f, -2.4f), p + Vector3.up * .92f, 42); yield return Shot((m == 1 ? "c7-andar" : "c8-ataque") + n); }
        Debug.Log("TESTE FIM: corredor"); Application.Quit();
    }
}
