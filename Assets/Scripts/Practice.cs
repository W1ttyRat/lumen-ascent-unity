// The practice area: the ring of world 1 with a target and a sparring partner, and short lessons one after another. The hero is lent like in a duel, so nothing done here reaches the save.
using System.Collections.Generic; using System.Linq; using UnityEngine;

public static class Practice
{
    public static bool On; static int step, n; static bool turn; static float down, back; static Foe target, partner; static readonly HashSet<string> cast = new(); static Player P => Game.player;
    /** What to do, how often, what counts, and whether it takes somebody who hits back. */
    class Lesson { public string name, how, what; public int need; public bool fight; }
    static readonly Lesson[] All =
    {
        new() { name = "Light attacks", how = "Press the left mouse button four times in a row, the last blow is the strongest", what = "light", need = 4 },
        new() { name = "Heavy attack", how = "Press the right mouse button. It costs stamina and breaks shields", what = "heavy", need = 2 },
        new() { name = "Charged attack", how = "Hold the right mouse button until the third flash, then let go", what = "full", need = 1 },
        new() { name = "Dodge", how = "Press C just before the raider's blow lands, and it goes through you", what = "dodge", need = 3, fight = true },
        new() { name = "Parry", how = "Face the raider and press F just before the blow lands. Press once, do not mash", what = "parry", need = 2, fight = true },
        new() { name = "Abilities", how = "Use all four with 1, 2, 3 and 4. Here they come back fast", what = "cast", need = 4 },
        new() { name = "Aim Starfall", how = "Hold 4, move the ring with the crosshair, then let go", what = "aim", need = 1 },
    };
    /** Only the Starweaver aims. */
    static Lesson[] Course => Game.rpg.cls.id == "starweaver" ? All : All[..^1]; static Lesson Now => step < Course.Length ? Course[step] : null; public static bool Done => Now == null;
    public static string Title => Now is { } l ? $"{step + 1} of {Course.Length}   {l.name}" : "Practice"; public static string Text => Now is { } l ? l.need > 1 ? $"{l.how}   {n} of {l.need}" : l.how : "You know it all. Train as long as you like, or leave from the menu";

    /** The world stands: the hero goes into the ring. */
    public static void Start() { step = 0; turn = false; target = partner = null; Place(); Set(); }
    static void Place() { P.Spawn(Game.level.Gate, U.Yaw(Game.level.arena - Game.level.Gate)); P.Restore(); }
    static void Set(int had = 0)
    {
        n = had; if (had == 0) cast.Clear(); var F = Game.foes; bool fight = Now?.fight ?? true, still = !(Now?.fight ?? false); if (!still && target != null) { F.Remove(target); target = null; } if (!fight && partner != null) { F.Remove(partner); partner = null; }
        if (still && target == null) target = F.Train("brute", Game.level.arena, true); if (fight && partner == null) partner = F.Train("goblin", Game.level.arena + U.Right(0) * 4, false);
    }
    public static void Skip() { if (Now == null) return; step++; Set(); } public static void Again() { step = 0; Set(); }
    /** The hero did something. */
    public static void Did(string what, string id = null)
    {
        if (!On || turn || Now is not { } l || l.what != what && !(l.what == "heavy" && what == "full") || id != null && !cast.Add(id) || ++n < l.need) return;
        Game.ui.Banner(l.name, "Well done"); Game.sound.Play("levelup", .7f); Fx.Burst("levelup", P.pos, P.color); turn = true;
    }
    public static void Update(float dt)
    {
        if (turn) { turn = false; Skip(); } // not at once: the partner may be in the middle of a blow
        if (step > Course.Length) step = Course.Length; if (!P.alive) { if ((down += dt) > 1.6f) { down = 0; Place(); Game.I.Raised(); } return; } // nobody dies here for long
        if (target != null && (target.barT < 3 || target.hp < target.maxHp * .4f)) target.hp = target.maxHp; if (partner != null && !Done && partner.hp < partner.maxHp * .5f) partner.hp = partner.maxHp;
        bool spar = Now?.fight ?? true, gone = spar ? partner is not { alive: true } : target is not { alive: true }; back = gone ? back + dt : 0; if (back > (Done ? 3 : 1.2f)) { back = 0; if (spar) partner = null; else target = null; Set(n); } // somebody struck down is replaced, or there would be nothing left to dodge
        if (!Done) { P.hp = Mathf.Max(P.hp, P.maxHp * .4f); if (Now.what is "cast" or "aim") { P.energy = P.maxEnergy; foreach (var a in Game.rpg.cls.abilities) if (P.cd.TryGetValue(a.id, out float t)) P.cd[a.id] = Mathf.Min(t, 1.5f); } }
    }
}

public partial class Foes
{
    /** Somebody to practise on: a still target, or one that fights. */
    public Foe Train(string type, Vector3 p, bool still) { var e = Make(type, p, Game.rpg.level, 0, true); e.still = still; e.yaw = U.Yaw(Game.player.pos - p); e.Settle(); e.hp = e.maxHp *= still ? 8 : Practice.Done ? 1 : 12; Fx.Burst("magic", e.Mid, null, 1.5f); if (!still) Set(e, "chase"); return e; }
}
