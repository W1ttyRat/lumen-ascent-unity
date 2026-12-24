// Keyboard, mouse and gamepad turned into the game's own actions.
using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.Controls;
public class Controls
{
    readonly HashSet<string> held = new(), before = new(), taps = new(); public Vector2 move, look; public float wheel; float shiftAt; public bool fake; // fake: driven by the play-through check
    public bool Down(string a) => held.Contains(a); public bool Pressed(string a) => taps.Contains(a) || held.Contains(a) && !before.Contains(a); public void Hold(string a) => held.Add(a); public void Tap(string a) { taps.Add(a); if (fake && !Game.manual) queued.Add(a); } readonly HashSet<string> queued = new(); public readonly HashSet<string> keep = new(); // keep: what the check holds down
    /** Forgets what was pressed, so a key that closed a menu does nothing in the game. */
    public void Swallow() { taps.Clear(); foreach (var a in held) before.Add(a); }
    readonly HashSet<string> heldNow = new(), tapsNow = new(); Vector2 moveNow, lookNow; float wheelNow;
    /** While a menu is open and friends play on, the hero hears no keys. */
    public void Mute(bool on)
    {
        if (on) { heldNow.Clear(); heldNow.UnionWith(held); tapsNow.Clear(); tapsNow.UnionWith(taps); moveNow = move; lookNow = look; wheelNow = wheel; held.Clear(); taps.Clear(); move = look = Vector2.zero; wheel = 0; }
        else { held.UnionWith(heldNow); taps.UnionWith(tapsNow); move = moveNow; look = lookNow; wheel = wheelNow; }
    }
    public void Read()
    {
        before.Clear(); before.UnionWith(held); held.Clear(); taps.Clear(); look = Vector2.zero; wheel = 0; if (fake) { taps.UnionWith(queued); queued.Clear(); held.UnionWith(keep); return; } move = Vector2.zero; var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; void On(string a, params ButtonControl[] b) { foreach (var x in b) if (x.isPressed) { held.Add(a); if (x.wasPressedThisFrame) taps.Add(a); } }
        if (k != null)
        {
            move = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0), (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0)); On("jump", k.spaceKey); On("sprint", k.leftShiftKey, k.rightShiftKey); On("dodge", k.cKey); On("block", k.fKey); On("ability1", k.digit1Key, k.numpad1Key); On("ability2", k.digit2Key, k.numpad2Key); On("ability3", k.digit3Key, k.numpad3Key); On("ability4", k.digit4Key, k.numpad4Key); On("potion", k.qKey); On("interact", k.eKey); On("inventory", k.iKey, k.tabKey); On("skills", k.kKey); On("pause", k.escapeKey, k.pKey); On("lockon", k.tKey);
            if (k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame) shiftAt = Time.unscaledTime; if ((k.leftShiftKey.wasReleasedThisFrame || k.rightShiftKey.wasReleasedThisFrame) && Time.unscaledTime - shiftAt < .2f) taps.Add("dodge"); // a short press dodges, a long one sprints
        }
        if (m != null && Cursor.lockState == CursorLockMode.Locked) { On("attack", m.leftButton); On("heavy", m.rightButton); On("lockon", m.middleButton); look = m.delta.ReadValue() * (.0023f * Game.settings.sensitivity); wheel = -Mathf.Clamp(m.scroll.ReadValue().y, -1, 1); }
        if (g != null)
        {
            var l = g.leftStick.ReadValue(); if (l.magnitude > .15f) move = l; var r = g.rightStick.ReadValue(); if (r.magnitude > .12f) look += new Vector2(r.x * Mathf.Abs(r.x) * 3.2f, r.y * Mathf.Abs(r.y) * 2.2f) * (Time.unscaledDeltaTime * Game.settings.sensitivity);
            On("jump", g.buttonSouth); On("dodge", g.buttonEast); On("attack", g.buttonWest); On("heavy", g.buttonNorth); On("block", g.leftShoulder); On("ability1", g.rightShoulder); On("ability2", g.leftTrigger); On("ability3", g.rightTrigger); On("inventory", g.selectButton); On("pause", g.startButton); On("sprint", g.leftStickButton); On("lockon", g.rightStickButton); On("potion", g.dpad.up); On("interact", g.dpad.down, g.dpad.right); On("ability4", g.dpad.left);
        }
        look.y *= Game.settings.invertY ? 1 : -1; // positive looks down
        move = Vector2.ClampMagnitude(move, 1);
    }
}
