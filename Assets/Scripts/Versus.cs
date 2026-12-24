// Duels between friends in the ring of a boss arena: rounds, places and score, led by the host. Every other hero stands in the list of enemies as a shadow, so all weapons and abilities reach it, and every machine judges the blows against its own hero.
using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.UIElements;

public static class Versus
{
    /** Is this world for a duel, and not for a climb? */ public static bool On; public const int Goal = 3; const float Part = .045f; // Part: the life a plain blow takes
    public enum Step : byte { Wait, Ready, Fight, Pause, Over } public static Step step; public static int round; static float t, calm; static int told; static readonly Dictionary<byte, int> wins = new(); static readonly Dictionary<Friend, Foe> shadows = new();
    /** Nobody moves before the start. */ public static bool Frozen => On && step == Step.Ready; static bool Live => On && step == Step.Fight; static Player P => Game.player;
    public static int Wins(byte id) => wins.GetValueOrDefault(id); static string NameOf(byte id) => id == Net.Me ? "You" : Net.Hero(id)?.peer.name ?? "A friend";
    public static string Score => string.Join("     ", shadows.Keys.Select(f => f.peer.id).OrderBy(i => i).Prepend(Net.Me).Select(i => $"{NameOf(i)}  {Wins(i)}"));
    public static string Call => step switch { Step.Wait => "Waiting for an opponent", Step.Ready => $"Round {round} begins in {Mathf.CeilToInt(Mathf.Max(.1f, 3 - t))}", Step.Fight => $"Round {round}, first to {Goal}", Step.Pause => "Next round", _ => "A new duel begins soon" };

    /** A world was built. */
    public static void Fresh() { step = Step.Wait; round = 0; t = calm = 0; wins.Clear(); shadows.Clear(); }
    /** Somebody came late: the round starts again for everyone. */
    public static void Joined() { step = Step.Wait; t = 0; }
    public static void Update(float dt)
    {
        t += dt; Shadows(dt); if (step == Step.Ready && Mathf.CeilToInt(3 - t) is > 0 and var n && n != told) { told = n; Game.sound.Play("hit_metal", .5f, null, 1.2f); } if (!Net.Host) return;
        var up = Game.heroes.FindAll(h => h.alive); if (Game.heroes.Count < 2) { if (step != Step.Wait) Tell(Step.Wait, 255); return; }
        switch (step)
        {
            case Step.Wait: if (t > 1 && Net.Whole) { round = Mathf.Max(1, round); Tell(Step.Ready, 255); } break;
            case Step.Ready: if (t > 3) Tell(Step.Fight, 255); break;
            case Step.Fight: calm = up.Count < 2 ? calm + dt : 0; if (calm < .5f) break; byte who = up.Count == 0 ? (byte)255 : up[0] is Friend f ? f.peer.id : Net.Me; if (who != 255) wins[who] = Wins(who) + 1; Tell(who != 255 && Wins(who) >= Goal ? Step.Over : Step.Pause, who); break; // both fell at once: nobody's round
            case Step.Pause: if (t > 3.5f) { round++; Tell(Step.Ready, 255); } break;
            case Step.Over: if (t > 8) { wins.Clear(); round = 1; Tell(Step.Ready, 255); } break;
        }
    }
    static void Tell(Step s, byte who) { Net.Round((byte)s, (byte)round, who, wins); Go(s, who); }
    /** What the host says about the duel. */
    public static void Heard(byte s, byte r, byte who, List<(byte id, byte n)> score) { round = r; wins.Clear(); foreach (var (id, n) in score) wins[id] = n; Go((Step)Mathf.Min(s, 4), who); }
    static void Go(Step s, byte who)
    {
        step = s; t = calm = 0; told = 0; switch (s)
        {
            case Step.Ready: P.Spawn(Place(), U.Yaw(Game.level.arena - Place())); P.Restore(); Game.I.Raised(); Fx.Burst("levelup", P.pos, P.color); Game.sound.Music("boss"); break;
            case Step.Fight: Game.ui.Banner("Fight"); Game.sound.Play("shield_break"); break;
            case Step.Pause: case Step.Over: Game.ui.Banner(who == 255 ? "Nobody is left standing" : s == Step.Over ? who == Net.Me ? "You win the duel" : $"{NameOf(who)} wins the duel" : who == Net.Me ? "Your round" : $"{NameOf(who)} takes the round", Score); Game.sound.Play(who == Net.Me ? "levelup" : "wave"); if (who == Net.Me && P.alive) P.model.Play("levelup", 1.2f); break;
        }
    }
    /** Everyone starts at the same distance from the middle, spread evenly around it. */
    static Vector3 Place()
    {
        var l = Game.level; var ids = shadows.Keys.Select(f => f.peer.id).Append(Net.Me).OrderBy(i => i).ToList(); float a = ids.IndexOf(Net.Me) * U.Tau / ids.Count, r = Mathf.Min(8, l.arenaRadius - 3);
        for (int i = 0; i < 40; i++) { var p = l.arena + U.Dir(a + (i % 2 == 0 ? i : -i) * .04f) * r; p.y = Game.phys.Ground(p.x, p.z, l.arena.y + 1.5f); if (Mathf.Abs(p.y - l.arena.y) < 1.5f && !l.Deadly(p.Up(.05f)) && l.rocks.All(q => U.Flat(q, p) > 2.2f)) return p; } return l.Gate;
    }

    // ---------------------------------------------------------------- the shadows
    static void Shadows(float dt)
    {
        var list = Game.foes.list; foreach (var f in shadows.Keys.Where(f => !Game.heroes.Contains(f)).ToList()) { Drop(shadows[f]); shadows.Remove(f); }
        foreach (var h in Game.heroes) if (h is Friend f)
        {
            if (!shadows.TryGetValue(f, out var e) || !list.Contains(e)) { shadows[f] = e = new Foe { type = "goblin", def = new Kind { name = f.peer.name, loot = "none" }, model = new FoeModel("goblin"), rival = f, height = 1.8f, radius = .45f, hp = 100, maxHp = 100, level = Game.rpg.level, state = "rival", spawn = -1 }; e.model.Show(false); list.Add(e); }
            float hp = f.alive ? Mathf.Max(.5f, f.Health * 100) : 0; if (step == Step.Fight && hp < e.hp - .4f) { Fx.Number(f.pos.Up(2.1f), Mathf.Max(1, Mathf.Round(e.hp - hp)), e.hp - hp > 14); e.barT = 5; } e.hp = hp; e.alive = f.alive; e.pos = e.home = e.prev = f.pos; e.yaw = e.vyaw = U.Yaw(f.Model.root.forward); if (f.alive) e.dead = 0; else e.dead += dt;
        }
    }
    static void Drop(Foe e) { if (!Game.foes.list.Remove(e)) return; e.model.Destroy(); }
    /** A blow of this hero reaches a shadow: its owner hears of it. What gear adds is left out, only class, skill and timing count. */
    public static float Strike(Foe e, float mult, Blow o)
    {
        if (!Live || !P.alive || !e.rival.alive) return 0; var (raw, crit) = Game.rpg.Damage(mult, o.kind); float share = raw / Mathf.Max(1, Game.rpg.st[0]) * Game.rpg.cls.attack; var d = (o.dir != default ? o.dir : e.pos - P.pos).Y(0); d = d.sqrMagnitude < 1e-6f ? U.Dir(P.yaw) : d.normalized;
        var at = (e.pos - d * .35f).Up(1.2f); Fx.Burst(crit ? "crit" : "hit", at, null, 1, d.Y(.3f)); if (Game.rpg.cls.hit is { } own) Fx.Burst(own, at, Game.rpg.cls.color, .8f, d.Y(.3f)); Game.sound.Play("hit_flesh", 1, at); Game.sound.Heat(.15f); Game.ui.Target(e); Game.player.Landed(share * Part * P.maxHp); Net.Strike(e.rival.peer.id, share, o.knock, d, o.kind == "heavy", o.kind == "reflect", ""); return Mathf.Max(1, share);
    }
    /** Fire burns, ice slows, and an ability made of cold shuts the other in. */
    public static void Mark(Foe e, bool fire, bool hold) { if (Live) Net.Strike(e.rival.peer.id, 0, 0, Vector3.forward, false, true, fire ? "fire" : hold ? "ice" : "slow"); }
    /** Somebody's blow reached this hero. Glass breaks sooner than stone, whatever anyone wears. */
    public static void Struck(Friend by, float share, float knock, Vector3 dir, bool heavy, bool thorn, string mark)
    {
        if (!Live || !P.alive) return; if (mark == "slow") P.Chill(2); else if (mark != "") P.Afflict(mark); if (share <= 0) return; var c = Game.rpg.cls; shadows.TryGetValue(by, out var e); if (P.TakeDamage(P.maxHp * Part * share / Mathf.Sqrt(c.life * c.armor), thorn ? null : e, dir, heavy, knock) == "parried") Net.Parried(by.peer.id);
    }
}

public partial class Ui
{
    Label versusScore, versusCall;
    /** The score of a duel, where a boss would show its life; in the practice area the lesson. */
    void UpdateVersus() { if (versusScore == null || versusScore.panel == null) { if (!Versus.On && !Practice.On) return; var b = El(hud, "versus"); versusScore = Big(b, "", "h2"); versusCall = Txt(b, "", "gold"); if (Practice.On) { b.style.top = 118; b.style.left = b.style.right = new Length(27, LengthUnit.Percent); b.style.paddingTop = 4; b.style.paddingBottom = 8; b.style.backgroundColor = new Color(.02f, .045f, .065f, .72f); versusCall.style.fontSize = 19; } } Set(versusScore, Practice.On ? Practice.Title : Versus.Score); Set(versusCall, Practice.On ? Practice.Text : Versus.Call); }
}
