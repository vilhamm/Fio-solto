using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using UnityEngine;

/// Fala de uma pessoa: guarda a fila do que ela escreveu e toca a voz de onde ela está. A voz é montada fora do quadro, em Voz.cs.
public class Boca : MonoBehaviour {
    public const int MostWaiting = 3; AudioSource src; AudioClip clip; readonly ConcurrentQueue<float[]> ready = new ConcurrentQueue<float[]>(); readonly Queue<string> texts = new Queue<string>(); volatile bool making; public Voz.Tom tom; public int spoken; bool own; string whose;
    public bool Talking => src && src.isPlaying; public bool Busy => Talking || making || texts.Count > 0 || !ready.IsEmpty;
    public static Boca Of(GameObject g, string name, float height, bool own) {
        var b = g.GetComponentInChildren<Boca>(true); if (b && b.whose == name) return b; if (b) Destroy(b.gameObject); // trocou de nome: a voz é outra
        var t = new GameObject("Boca").transform; t.SetParent(g.transform, false); t.localPosition = new Vector3(0, height, 0); b = t.gameObject.AddComponent<Boca>(); var k = Look.Of(name); b.own = own; b.whose = name; b.tom = Voz.TomDe(name, k.big || k.molde == "gordao", k.strong, k.small);
        var s = b.src = t.gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = own ? 0 : .8f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 4; s.maxDistance = 75; s.dopplerLevel = 0; s.priority = 20; return b;
    }
    public void Say(string s) { if (texts.Count < MostWaiting) texts.Enqueue(s); }
    public void Hush() { texts.Clear(); while (ready.TryDequeue(out _)) { } if (src) src.Stop(); }
    void Update() {
        src.volume = Game.I.voiceVol * (own ? .55f : 1); if (src.isPlaying) return; if (ready.TryDequeue(out var d)) { if (clip) Destroy(clip); if (d.Length < 32) return; clip = AudioClip.Create("fala", d.Length, 1, Voz.Rate, false); clip.SetData(d, 0); src.clip = clip; src.Play(); spoken++; return; }
        if (making || texts.Count == 0) return; making = true; string s = texts.Dequeue(); var m = tom; ThreadPool.QueueUserWorkItem(_ => { float[] a; try { a = Voz.Falar(s, m); } catch (Exception e) { Debug.LogWarning("Voz: " + e); a = new float[0]; } ready.Enqueue(a); making = false; });
    }
    void OnDestroy() { if (clip) Destroy(clip); }
}

/// Deixa passar só tantas falas em tantos segundos.
public class Freio { readonly float[] at = { -99, -99, -99, -99, -99 }; int k; public bool Ok(float window) { float now = Time.realtimeSinceStartup; if (now - at[k] < window) return false; at[k] = now; k = (k + 1) % at.Length; return true; } }

/// Conversa: Enter abre, a frase aparece para todos, em cima da cabeça de quem falou, e é dita em voz alta.
public partial class Game {
    public const int MostText = 120; class Fala { public int id; public string name, text; public float t; } readonly List<Fala> chat = new List<Fala>(); string typing = "", chatNote = ""; float chatNoteT, mySaidT = -99; string mySaid = ""; int chatFrame = -9; bool chatArm; readonly Freio talk = new Freio(); public float voiceVol = .8f; readonly HashSet<string> hushed = new HashSet<string>();
    /// Uma linha só, sem marca escondida nem figurinha que a letra do jogo não tem.
    public static string CleanLine(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") { if (char.IsSurrogate(c) || c == '<' || c == '>' || c == '\u200d' || c == '\ufe0f') continue; bool gap = char.IsControl(c) || char.IsWhiteSpace(c); if (gap && (b.Length == 0 || b[b.Length - 1] == ' ')) continue; if (b.Length >= MostText) break; b.Append(gap ? ' ' : c); } return b.ToString().Trim(); }
    void SetVoice(float v) { voiceVol = Mathf.Clamp01(v); PlayerPrefs.SetFloat("voz", voiceVol); }
    void OpenChat() { chatArm = false; chatNoteT = 0; Open(Screen2.Chat); }
    void CloseChat() { chatFrame = Time.frameCount; Open(Screen2.None); }
    /// Manda o que foi escrito. Falso quando a pessoa está falando rápido demais.
    bool SendChat(string s) { s = CleanLine(s); if (s == "") return true; if (!talk.Ok(8)) { chatNote = "Calma, espere um pouquinho para falar de novo."; chatNoteT = Time.realtimeSinceStartup + 3; return false; } if (Guest) Ask('j', w => w.Write(s)); else Spread(myId, s); return true; }
    /// O dono da sala repassa a fala para todos, inclusive para quem falou.
    void Spread(int id, string s) { All(Pack('J', w => { w.Write((byte)id); w.Write(s); })); Heard(id, s); }
    void Heard(int id, string s) {
        if (s == "") return; var m = id == myId ? null : mates.Find(x => x.id == id); if (id != myId && (!m || hushed.Contains(m.nick))) return; float now = Time.realtimeSinceStartup; chat.Add(new Fala { id = id, name = m ? m.nick : MyName, text = s, t = now }); if (chat.Count > 40) chat.RemoveAt(0);
        if (m) { m.said = s; m.saidT = now; } else { mySaid = s; mySaidT = now; } if (voiceVol < .005f) { if (m) Sound(660, .08f, .15f); return; } (m ? Boca.Of(m.gameObject, m.nick, m.Tag - .4f, false) : Boca.Of(player.gameObject, MyName, 1.5f, true)).Say(s);
    }
    void Hush(Mate m) { if (!hushed.Remove(m.nick)) { hushed.Add(m.nick); m.saidT = -99; var b = m.GetComponentInChildren<Boca>(); if (b) b.Hush(); } }
    static float Lasts(string s) => 3.5f + s.Length * .07f;

    /// Últimas frases no canto esquerdo e, com a conversa aberta, a linha de escrever.
    void ChatUI() {
        bool open = screen == Screen2.Chat; float now = Time.realtimeSinceStartup, y = open ? H - 238 : H - 176, w = Mathf.Min(600, W * .4f); int most = open ? 10 : 6;
        if (Event.current.type == EventType.Repaint) for (int i = chat.Count - 1; i >= 0 && most-- > 0; i--) {
            var f = chat[i]; float left = 12 - (now - f.t); if (!open && left <= 0) break; float a = open ? 1 : Mathf.Clamp01(left); var c = Color.Lerp(Mate.TintOf(f.id), Color.white, .4f); string line = "<b><color=#" + ColorUtility.ToHtmlStringRGBA(Tc(A(c, a))) + ">" + f.name + ":</color></b> " + f.text; var s = St(25, TextAnchor.UpperLeft, 0); float wide = Mathf.Min(w - 24, Wide(line, 25, 0) + 2), h = s.CalcHeight(new GUIContent(line), wide) + 8; if (y - h < 330) break;
            y -= h + 4; Fill(new Rect(26, y, wide + 24, h), new Color(.07f, .035f, .02f, .74f * a), 8); s.normal.textColor = Tc(A(Creme, a)); GUI.Label(new Rect(38, y + 4, wide, h), line, s);
        }
        if (!open) return; var e = Event.current; if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); typing = ""; CloseChat(); return; } // com a linha aberta, a Unity não mostra o Esc para o resto do jogo
        if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n')) { e.Use(); if (chatArm) { chatArm = false; if (SendChat(typing)) { typing = ""; CloseChat(); return; } } }
        var r = new Rect(26, H - 228, Mathf.Max(w, 560), 52); GUI.SetNextControlName("fala"); typing = Field(r, typing, MostText, "Escreva e aperte Enter"); if (GUI.GetNameOfFocusedControl() != "fala") GUI.FocusControl("fala"); if (chatNoteT > now) Ts(new Rect(r.x + 4, r.yMax + 6, 600, 34), chatNote, 25, Ama, TextAnchor.MiddleLeft, 3, new Color(0, 0, 0, .85f)); else if (typing.Length > MostText - 25) Ts(new Rect(r.xMax - 200, r.yMax + 6, 196, 30), "faltam " + (MostText - typing.Length), 22, Creme, TextAnchor.MiddleRight, 3, new Color(0, 0, 0, .85f));
    }
    /// Balão de papel em cima da cabeça.
    void Balloon(float x, float y, float far, string s, float t) {
        float left = Lasts(s) - (Time.realtimeSinceStartup - t); if (left <= 0 || far > 26 || Event.current.type != EventType.Repaint) return; float a = Mathf.Clamp01(left * 3); int f = Mathf.RoundToInt(Mathf.Lerp(27, 17, far / 16)); var st = St(f, TextAnchor.MiddleCenter, 3); float w = Mathf.Min(f * 13, Wide(s, f, 3) + 4), h = st.CalcHeight(new GUIContent(s), w) + 14; var r = new Rect(x - w / 2 - 14, y - h, w + 28, h); Fill(new Rect(r.x + 2, r.y + 4, r.width, r.height), new Color(0, 0, 0, .3f * a), 12); Fill(r, A(Creme, a), 12); Edge(r, A(Tinta, a), 2, 12); st.normal.textColor = Tc(A(Tinta, a)); GUI.Label(new Rect(r.x + 14, r.y + 6, w, h - 12), s, st);
    }
}
