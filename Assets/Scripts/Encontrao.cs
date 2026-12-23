using System;
using UnityEngine;

/// O encontrão da tecla V. Quem decide se pegou é o computador do dono da sala, para todos verem a mesma coisa.
public partial class Game {
    const float BlowAt = .5f, BlowReach = 1.5f, BlowPush = .9f; bool landed = true;
    /// Pega quem está logo à frente, na mesma altura e sem parede ou rack no meio.
    public static bool Reaches(Vector3 from, float yaw, Vector3 to) {
        var d = to - from; if (Mathf.Abs(d.y) > 1.2f) return false; d.y = 0; float len = d.magnitude; if (len > BlowReach) return false;
        if (len > .1f && Vector3.Dot(d / len, Quaternion.Euler(0, yaw, 0) * Vector3.forward) < .5f) return false;
        return !Physics.Linecast(from + Vector3.up * 1.2f, to + Vector3.up * 1.2f, Player.Mask, QueryTriggerInteraction.Ignore);
    }
    /// No dono da sala, a cada quadro: os golpes que chegaram na hora de acertar. Devolve se alguém foi atingido.
    bool Blows() {
        bool any = false; if (!landed && Time.time - strikeT >= BlowAt) { landed = true; any |= Blow(null); }
        foreach (var m in mates) if (!m.landed && m.Since >= BlowAt) { m.landed = true; any |= Blow(m); } return any;
    }
    bool Blow(Mate a) {
        var from = a ? a.goal : player.transform.position; float yaw = a ? a.yaw : player.transform.eulerAngles.y; bool any = false;
        if (a && Reaches(from, yaw, player.transform.position)) { bool full = held.Count > 0; Spill(); Bumped(Push(from, player.transform.position, yaw), a.nick, full); Told(a, MyName, full); any = true; }
        foreach (var m in mates) if (m != a && Reaches(from, yaw, m.goal)) {
            bool full = m.held.Count > 0; As(m, Spill); var v = Push(from, m.goal, yaw); string by = a ? a.nick : MyName; m.link.Send(Pack('V', w => { W3(w, v); w.Write(by); w.Write(full); })); Told(a, m.nick, full); any = true;
        }
        return any;
    }
    static Vector3 Push(Vector3 from, Vector3 to, float yaw) { var d = to - from; d.y = 0; return (d.magnitude > .1f ? d.normalized : Quaternion.Euler(0, yaw, 0) * Vector3.forward) * BlowPush; }
    /// Solta só os cabos: gerador ou ventilador nos braços continua lá.
    void Spill() { int c = carry; carry = 0; try { while (held.Count > 0) Drop(); } finally { carry = c; } }
    void Told(Mate a, string whom, bool full) { Action say = () => { Sound(150, .12f); Say(full ? "Você derrubou os cabos de " + whom + "." : "Você empurrou " + whom + "."); }; if (a) As(a, say); else say(); }
    /// Aqui quem levou o encontrão é quem joga neste computador.
    void Bumped(Vector3 v, string by, bool full) { player.Knock(v); Sound(80, .3f, .3f); Say(by + (full ? " derrubou os seus cabos!" : " deu um encontrão em você.")); }
}
