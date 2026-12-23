using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Cena de teste do estilo PS1: um corredor escuro com uma única lâmpada. Fica em Assets/CorredorPSX.unity.
public partial class Corredor : MonoBehaviour {
    public const string Scene = "CorredorPSX"; const float L = 22, HW = 1.35f, HH = 2.7f; Camera cam; CharacterController cc; float yaw, pitch, bob, vy; Light lamp; Material bulb; bool test, wasOn; float flick = 1; readonly System.Random rnd = new System.Random(3);
    static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Hook() { SceneManager.sceneLoaded -= Back; SceneManager.sceneLoaded += Back; }
    static void Back(Scene s, LoadSceneMode m) { if (s.name != Scene && !Game.I && Time.frameCount > 2) new GameObject("Jogo").AddComponent<Game>(); }
    public static void Go() => SceneManager.LoadScene(Scene);

    void Awake() { Psx.Escuro = true;
        test = Arg("-fotos"); wasOn = Psx.On; Psx.Load(test); if (Arg("-vhs")) Psx.A.vhs = .6f; Psx.On = true; Psx.Panel = false; Psx.Clear(); if (test) Application.runInBackground = true;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.black; Hall();
        var g = new GameObject("Jogador"); g.layer = 2; g.transform.position = new Vector3(0, .1f, 1.6f); cc = g.AddComponent<CharacterController>(); cc.height = 1.75f; cc.radius = .28f; cc.center = new Vector3(0, .875f, 0);
        cam = new GameObject("Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.transform.SetParent(g.transform, false); cam.transform.localPosition = new Vector3(0, 1.62f, 0); cam.nearClipPlane = .06f; cam.farClipPlane = 60; cam.fieldOfView = 70; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowMSAA = false; cam.gameObject.AddComponent<AudioListener>(); cam.gameObject.AddComponent<PsxCam>().Apply();
        Cast(); if (test) StartCoroutine(Shots()); else Mouse(false);
    }
    void OnDestroy() { Psx.Escuro = false; if (!Psx.On) return; Psx.On = wasOn; }
    static void Mouse(bool free) { Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free; }

    static GameObject Box(Vector3 p, Vector3 s, Material m, bool col = true) { var me = UnityEngine.Object.Instantiate(Geo.Box(s, .004f)); Geo.Fine(me, .9f); me.RecalculateBounds(); var t = World.Part(null, me, p, m); if (col) t.gameObject.AddComponent<BoxCollider>().size = s; return t.gameObject; }
    void Hall() {
        Material floor = World.Mat(new Color(.42f, .40f, .36f), 0, null, 0, 1), wall = World.Mat(new Color(.52f, .49f, .42f), 0, null, 0, 2), low = World.Mat(new Color(.20f, .30f, .27f), 0, null, 0, 0), roof = World.Mat(new Color(.30f, .30f, .29f), 0, null, 0, 1), door = World.Mat(new Color(.34f, .20f, .13f), 0, null, 0, 4), iron = World.Mat(new Color(.36f, .34f, .32f), 0, null, 0, 4), dark = World.Mat(new Color(.05f, .05f, .055f), 0);
        Box(new Vector3(0, -.1f, L / 2), new Vector3(2 * HW, .2f, L), floor); Box(new Vector3(0, HH + .1f, L / 2), new Vector3(2 * HW, .2f, L), roof); Box(new Vector3(0, HH / 2, -.1f), new Vector3(2 * HW, HH, .2f), wall); Box(new Vector3(0, HH / 2, L + .1f), new Vector3(2 * HW, HH, .2f), wall);
        foreach (int s in new[] { -1, 1 }) {
            Box(new Vector3(s * (HW + .1f), HH / 2, L / 2), new Vector3(.2f, HH, L), wall); Box(new Vector3(s * (HW - .01f), .5f, L / 2), new Vector3(.03f, 1, L), low, false); Box(new Vector3(s * (HW - .02f), 1.02f, L / 2), new Vector3(.05f, .06f, L), dark, false);
            for (int k = 0; k < 4; k++) { float z = 3.4f + k * 5 + (s > 0 ? 2.2f : 0); Box(new Vector3(s * (HW - .02f), 1.05f, z), new Vector3(.07f, 2.1f, 1), door, false); foreach (int e in new[] { -1, 1 }) Box(new Vector3(s * (HW - .03f), 1.08f, z + e * .54f), new Vector3(.12f, 2.2f, .09f), dark, false); Box(new Vector3(s * (HW - .03f), 2.16f, z), new Vector3(.12f, .09f, 1.17f), dark, false); Box(new Vector3(s * (HW - .08f), 1, z - .38f), new Vector3(.05f, .05f, .12f), iron, false); }
        }
        foreach (float x in new[] { -.95f, -.75f }) { var m = Instantiate(Geo.Cyl(.05f, L, .01f)); Geo.Fine(m, 1); World.Part(null, m, new Vector3(x, HH - .14f, L / 2), iron).localRotation = Quaternion.Euler(90, 0, 0); }
        Box(new Vector3(HW - .3f, .22f, 9.2f), new Vector3(.42f, .44f, .5f), World.Mat(new Color(.36f, .27f, .16f), 0)); Box(new Vector3(-HW + .28f, .16f, 14.6f), new Vector3(.4f, .32f, .46f), World.Mat(new Color(.36f, .27f, .16f), 0));
        World.Text("SAÍDA", null, new Vector3(0, 2.32f, L - .02f), Quaternion.identity, .3f, new Color(.95f, .25f, .18f)); World.Text("SALA 1", null, new Vector3(-HW + .06f, 1.68f, 3.4f), Quaternion.Euler(0, -90, 0), .12f, new Color(.95f, .9f, .75f));
        // a única luz
        var at = new Vector3(0, HH - .42f, 8.6f); World.Part(null, Geo.Cyl(.008f, .4f, .002f), at + Vector3.up * .24f, dark); bulb = new Material(World.Mat(new Color(.9f, .8f, .6f), 0, new Color(2.4f, 1.9f, 1.1f))); World.Part(null, Geo.Lathe(8, 0, -.07f, .055f, -.03f, .05f, .03f, 0, .07f), at, bulb, false);
        lamp = new GameObject("Lampada").AddComponent<Light>(); lamp.transform.position = at + Vector3.down * .1f; lamp.type = LightType.Point; lamp.range = 11; lamp.intensity = 5; lamp.color = new Color(1, .86f, .66f);
    }
    void Update() {
        if (Time.frameCount % 5 == 0) flick = rnd.NextDouble() < .06 ? .25f + (float)rnd.NextDouble() * .4f : Mathf.Lerp(flick, .92f + (float)rnd.NextDouble() * .16f, .6f); if (test) flick = 1; lamp.intensity = 5 * flick; bulb.SetColor("_Glow", new Color(2.4f, 1.9f, 1.1f) * flick);
        if (test) return; if (Input.GetKeyDown(KeyCode.Escape)) { if (Psx.Panel) { Psx.Panel = false; Mouse(false); } else { Psx.On = wasOn; SceneManager.LoadScene(0); return; } } if (Input.GetKeyDown(KeyCode.F4)) { Psx.Panel = !Psx.Panel; Mouse(Psx.Panel); }
        float dt = Time.deltaTime, sens = PlayerPrefs.GetFloat("sens", 2f); if (!Psx.Panel) { yaw += Input.GetAxisRaw("Mouse X") * sens; pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sens, -80, 80); }
        cc.transform.rotation = Quaternion.Euler(0, yaw, 0); var m = Vector3.ClampMagnitude(cc.transform.right * Input.GetAxisRaw("Horizontal") + cc.transform.forward * Input.GetAxisRaw("Vertical"), 1) * (Input.GetKey(KeyCode.LeftShift) ? 3.4f : 2); if (Psx.Panel) m = Vector3.zero; vy = cc.isGrounded ? -1 : vy - 14 * dt; cc.Move((m + Vector3.up * vy) * dt);
        bob += m.magnitude * dt * 3; cam.transform.localPosition = new Vector3(0, 1.62f + Mathf.Abs(Mathf.Sin(bob)) * .035f, 0); cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0); Keys();
    }
    void OnGUI() {
        float k = Screen.height / 1080f, W = Screen.width / k; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); if (Psx.Panel) { if (!Psx.PanelGUI(W, 1080, false)) { Psx.Panel = false; Mouse(false); } return; }
        var s = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerLeft }; foreach (int p in new[] { 1, 0 }) { s.normal.textColor = s.hover.textColor = p == 1 ? Color.black : new Color(.88f, .86f, .78f); GUI.Label(new Rect(34 + p * 2, 860 + p * 2, 1400, 190), Hint, s); }
    }
}
