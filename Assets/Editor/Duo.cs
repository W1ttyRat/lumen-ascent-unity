// Two copies of the game play together on this machine: one opens a lobby, the other joins, and both check that they see the same fight. Run: Tools/duo.sh
using System; using System.Collections; using System.IO; using System.Linq; using UnityEngine;
public static class Duo
{
    static Player P => Game.player; static Foes F => Game.foes; static string who; static string Dir { get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-meet"); return a[i + 1]; } }
    static void Ok(string what, bool ok) { if (ok) Check.Say($"{who}: ok, {what}"); else Debug.LogError($"{who}: WRONG, {what}"); }
    static IEnumerator Until(string what, Func<bool> done, float seconds = 12, Action each = null) { float to = Time.realtimeSinceStartup + seconds; while (!done() && Time.realtimeSinceStartup < to) { each?.Invoke(); yield return null; } Ok(what, done()); }
    static IEnumerator For(float s, Action each = null) { float to = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < to) { each?.Invoke(); yield return null; } }
    static void Mark(string s) => File.WriteAllText($"{Dir}/{s}", ""); static IEnumerator Meet(string s) { Mark($"{who}-{s}"); string o = who == "host" ? "guest" : "host"; yield return Until("both at " + s, () => File.Exists($"{Dir}/{o}-{s}"), 40); }
    static void Put(Vector3 p, Vector3 look) => P.Spawn(p, U.Yaw(look - p)); static void Live() { if (P.alive) P.hp = Mathf.Max(P.hp, P.maxHp * .7f); }
    static void Hit(Foe e) { Live(); if (e == null) return; if (U.Flat(e.pos, P.pos) > e.radius + 2.2f) Put(e.pos + (P.pos - e.pos).Y(0).normalized * (e.radius + 1.6f), e.pos); P.camYaw = U.Yaw(e.pos - P.pos); if (!P.Attacking) Game.input.Tap("attack"); }
    static IEnumerator Shot(string n) { yield return Check.Photo(who + "-" + n); }
    /** A scene plays for both: seen by this player too, and over for everyone when both skip it. */
    static IEnumerator Scene(string what, bool skip = true)
    {
        yield return Until("sees " + what, () => Game.state == "cutscene", 20, Live); yield return For(1.2f); yield return Shot("scene-" + what.Replace(' ', '-')); if (!skip) yield break; yield return Meet("scene " + what);
        if (who == "host") { Game.input.Tap("jump"); yield return For(1.2f); Ok("one vote does not end it", Game.state == "cutscene"); Mark("voted-" + what); } else { yield return Until("the friend votes", () => File.Exists($"{Dir}/voted-{what}")); Game.input.Tap("jump"); } yield return Until("back from " + what, () => Game.state == "playing", 8);
    }
    /** Chests, sacks and potions belong to whoever comes first; items can be dropped and given. */
    static IEnumerator Things()
    {
        var w = Game.world; var g = Game.rpg; Check.Say($"{who}: chests that bite {w.Bites}"); File.WriteAllText($"{Dir}/{who}-bites", w.Bites); yield return Meet("things"); Ok("the same chests bite", File.ReadAllText($"{Dir}/host-bites") == File.ReadAllText($"{Dir}/guest-bites"));
        int c = w.Bites.IndexOf('0'); var at = Game.level.chests[c].pos; Put(at + (host ? Vector3.right : Vector3.left) * 1.6f, at); yield return Meet("chest"); int gold = g.gold; float ask = 0; yield return For(1.5f, () => { Live(); if ((ask -= Time.deltaTime) < 0) { ask = .2f; w.Want(0, c); } }); File.WriteAllText($"{Dir}/{who}-gold", g.gold > gold ? "1" : "0"); yield return Meet("chest opened"); Ok("exactly one got the chest", (File.ReadAllText($"{Dir}/host-gold") + File.ReadAllText($"{Dir}/guest-gold")).Count(x => x == '1') == 1 && w.IsOpen(c));
        if (Game.level.loot.Length > 0) { at = Game.level.loot[0]; int had = g.gold + g.potions * 1000 + g.pack.Count * 100000; yield return Meet("sack"); Put(at, at + Vector3.forward); yield return For(1.5f, Live); File.WriteAllText($"{Dir}/{who}-sack", g.gold + g.potions * 1000 + g.pack.Count * 100000 != had ? "1" : "0"); yield return Meet("sack taken"); Ok("exactly one got the sack", (File.ReadAllText($"{Dir}/host-sack") + File.ReadAllText($"{Dir}/guest-sack")).Count(x => x == '1') == 1); }
        Put(Game.level.start.pos + (host ? Vector3.right : Vector3.left), Game.level.start.pos + Vector3.forward * 9); yield return Meet("gifts"); foreach (bool turn in new[] { true, false }) // first the host drops and gives, then the guest
        {
            string n = $"{(turn ? "host" : "guest")}'s "; if (host == turn) { var a = g.Roll(5, "chest", true); a.name = n + "drop"; var b = g.Roll(5, "chest", true); b.name = n + "gift"; g.Add(a, true); g.Add(b, true); Ok("they leave the pack", g.Lose(a) && g.Lose(b)); w.Drop(a); Net.Give(Net.Near.First(), b); File.WriteAllText($"{Dir}/{turn}-sum", b.stats.Sum().ToString("0.00")); }
            else { yield return Until("the gift arrives", () => g.pack.Exists(x => x.name == n + "gift"), 10, Live); yield return Until("its numbers came along", () => File.Exists($"{Dir}/{turn}-sum")); yield return For(.3f); Ok("and they match", g.pack.Find(x => x.name == n + "gift").stats.Sum().ToString("0.00") == File.ReadAllText($"{Dir}/{turn}-sum")); }
            yield return Until("the drop lies there", () => w.Lying == 1, 10, Live); yield return Meet("drop " + turn); if (host != turn) { Put(w.LiesAt, w.LiesAt + Vector3.forward); yield return For(.4f); yield return Shot("drop"); Game.input.Tap("interact"); yield return Until("the drop is picked up", () => g.pack.Exists(x => x.name == n + "drop"), 6, Live); } yield return Until("the ground is empty", () => w.Lying == 0, 10, Live); yield return Meet("picked " + turn);
        }
        if (!host) { Game.I.Panel("inventory"); yield return For(.4f); Game.ui.Pin(g.pack[^1]); yield return For(.4f); yield return Shot("give"); Game.I.Resume(); } yield return Meet("things done");
    }
    /** The warning on this screen has to end when the blow is judged, and has to be there at all. */
    static void Compare(Foe e, Vector3 p) { seen++; var due = Fx.Due(p); if (due == null || Mathf.Abs(due.Value) > .1f) Check.Say($"{e.type} {e.state} {e.model.Now} off by {due} at {p}, e {e.pos}, this hero {P.pos}"); if (due == null) blind++; else { late = Mathf.Max(late, Mathf.Abs(due.Value)); sum += Mathf.Abs(due.Value); } }
    static int seen, blind; static float late, sum; static void Report() { if (host) return; Ok($"all {seen} warned blows were shown, {blind} were not, off by {sum / Mathf.Max(1, seen):0.000} s, at most {late:0.000} s", seen > 0 && blind == 0 && sum / seen < .05f); seen = blind = 0; late = sum = 0; }
    /** The boss waits until the whole party stands in the arena, and it does not matter where. */
    static IEnumerator Gather()
    {
        var c = Game.level.arena; float r = Game.level.arenaRadius - 2; Vector3 Side(float a) { for (int i = 0; i < 40; i++) { var p = c + U.Dir(a + i * .16f) * r; p.y = Game.phys.Ground(p.x, p.z, c.y + 1.5f); if (Mathf.Abs(p.y - c.y) < 1.5f && !Game.level.Deadly(p.Up(.05f)) && Game.level.rocks.All(q => U.Flat(q, p) > 2.5f)) return p; } return Game.level.Gate; }
        if (host) Put(Side(1), c); yield return For(1.5f, Live); if (host) { Ok("the boss waits for the friend", F.boss is { active: false } && F.Missing == 1); yield return Shot("waiting"); } yield return Meet("gather"); if (!host) Put(Side(4), c);
    }
    static IEnumerator Fall() { yield return Until("this hero is knocked down", () => P.Down, 8, () => { if (P.alive) P.TakeDamage(1e6f, null); }); }
    /** Knocked down and helped up both ways, then out of time, then the whole party. */
    static IEnumerator Down()
    {
        foreach (bool turn in new[] { true, false })
        {
            if (host == turn) { yield return Fall(); yield return For(1); yield return Shot("down"); yield return Until("helped up again", () => P.alive && Game.state == "playing", 20); Ok($"with some life ({P.hp:0})", P.hp > P.maxHp * .3f && P.hp < P.maxHp * .9f); }
            else { yield return Until("the friend is down", () => Mate.Down, 12, Live); Put(Mate.pos + Vector3.right * 1.3f, Mate.pos); Game.input.keep.Add("interact"); yield return For(1.5f, Live); yield return Shot("helping"); yield return Until("the friend stands again", () => Mate.alive, 14, () => { Live(); if (U.Flat(Mate.pos, P.pos) > 2) Put(Mate.pos + Vector3.right * 1.3f, Mate.pos); }); Game.input.keep.Clear(); }
            yield return Meet("helped " + turn);
        }
        if (!host) { yield return Fall(); P.downT = .5f; yield return Until("time runs out", () => P.fallen && !P.Down, 5); yield return For(1); yield return Shot("waiting-for-the-end"); Ok("and stays down", !P.alive && P.fallen); } else yield return Until("the friend is lost", () => !Mate.alive && !Mate.Down, 14, Live); yield return Meet("lost");
        if (host) yield return Fall(); yield return Until("the whole party has fallen", () => !P.fallen && F.boss is { active: false }, 15); yield return For(1.2f); yield return Shot("wiped"); Game.I.Respawn(); Ok("both can start again", P.alive); yield return Until("both are back", () => Mate.alive, 8, Live); yield return Meet("again");
        Put(Game.level.Gate, F.boss.pos); yield return Until("the boss wakes again", () => F.boss is { active: true, hidden: false }, 15, Live); yield return For(3, Live); yield return Meet("second try");
    }
    /** A Stoneheart and a Lanternkeeper: taunts, healing, shields, circles and a raised friend reach the other machine. */
    static IEnumerator Gifts()
    {
        if (host) Game.I.Travel(1); yield return Until("playing", () => Game.state == "playing", 60); var g = Game.rpg; g.Become(host ? "stoneheart" : "lanternkeeper"); P.Refresh(); Game.input.fake = true; yield return Until("the friend is here", () => Mate != null, 30); while (g.level < 24) g.AddXp(9000); g.AddGold(900000); foreach (var a in g.cls.abilities) for (int i = 0; i < 3; i++) g.Upgrade(a.id); P.Restore(); yield return Until("same enemies", () => F.list.Count == Game.level.spawns.Length + 1 && F.boss != null, 5); yield return Until("the friend's class is known", () => Rpg.Holder(Mate.Kind).id == (host ? "lanternkeeper" : "stoneheart"));
        var e = F.list.First(x => x.type == "goblin"); var at = e.home; Put(at + new Vector3(host ? 2.5f : -2.5f, 0, 2.5f), at); yield return Meet("classes"); yield return For(1, Live);
        IEnumerator Use(int n) { P.energy = P.maxEnergy; Game.input.Tap("ability" + n); yield return For(.6f); }
        if (host) { yield return Use(1); Ok("the guard's shout holds the enemy", e.dare == P); yield return For(.3f); e.dareT = 0; } yield return Meet("shouted"); if (!host) F.Taunt(P, 20, 5); else yield return Until("a friend's shout reaches this machine", () => F.list.Exists(x => x.dare == (IHero)Mate), 5, Live); yield return Meet("dared");
        P.hp = Mathf.Round(P.maxHp * .4f); float had = P.hp; yield return Meet("hurt"); if (host) yield return Until("the healer's light reaches the friend", () => P.hp > had + P.maxHp * .12f, 6); else { yield return Use(1); Ok("and the healer", P.hp > had); } yield return Shot("mended"); yield return Meet("mended");
        if (host) yield return Use(3); else yield return Until("the friend's dome covers this hero", () => P.Guarded, 6, Live); Ok("the dome stands", P.Circles > 0); yield return Shot("dome"); yield return Meet("dome"); yield return For(9, Live); Ok("and ends", P.Circles == 0); if (!host) yield return Use(3); else yield return Until("the friend's sanctuary stands here too", () => P.Circles > 0, 6, Live); yield return Shot("sanctuary"); yield return Meet("sanctuary"); yield return For(11, Live);
        Put(Game.level.Gate + (host ? Vector3.right : Vector3.left) * 1.5f, F.boss.pos); yield return Until("the entrance", () => Game.state == "cutscene", 20, Live); Game.input.Tap("jump"); yield return Until("the boss wakes", () => Game.state == "playing" && F.boss is { active: true, hidden: false }, 25, () => { Live(); if (Game.state == "cutscene") Game.input.Tap("jump"); }); yield return Shot("boss"); yield return Meet("boss");
        if (host) { yield return Fall(); Mark("host-down"); yield return Until("the second dawn raises this hero", () => P.alive && !P.Down, 12); Ok("with full life and a shield", P.hp > P.maxHp * .5f); } else { yield return Until("the friend is down", () => File.Exists($"{Dir}/host-down") && Mate.Down, 20, Live); Put(Game.level.Gate, F.boss.pos); yield return Use(4); } yield return Shot("dawn"); yield return Meet("dawn");
    }
    static bool host => who == "host"; static Friend Mate => Game.heroes.OfType<Friend>().FirstOrDefault();

    public static IEnumerator Play(bool first)
    {
        Codes(); who = first ? "host" : "guest"; Game.manual = false; Application.targetFrameRate = 60; Net.alone = true; Net.lag = 60; Foes.watch = Compare; Net.Name = host ? "Ada" : "Bo"; string file = Dir + "/code"; Game.input.fake = true; yield return For(1);
        if (host) { Ok("lobby open", Net.Create()); File.WriteAllText(file + ".tmp", Net.code); File.Move(file + ".tmp", file); } else { yield return Until("an invite code", () => File.Exists(file), 60); Ok("a wrong code is refused", !Net.Join("ABCD-EFGH")); Ok("the code is read", Net.Join(File.ReadAllText(file))); }
        yield return Until("two names in the lobby", () => Net.Names().Count() == 2, 60); Game.ui.Show("friends"); yield return Shot("lobby"); yield return Meet("lobby"); if (Environment.GetCommandLineArgs() is var line && Array.IndexOf(line, "-later") is > 0 and var arg) { yield return Later(host, int.Parse(line[arg + 1])); yield break; } if (host) Game.I.Travel(1); yield return Until("playing", () => Game.state == "playing", 40); Game.input.fake = true; yield return Until("the friend is here", () => Mate != null, 30); yield return Meet("world 1");

        // an ordinary enemy, hit by the guest
        yield return Until("same enemies", () => F.list.Count == Game.level.spawns.Length + 1 && F.boss != null, 5); var e = F.list.First(x => x.type == "goblin"); int id = e.id; yield return Until("enemies are stronger for two", () => Mathf.Abs(e.maxHp / Game.rpg.FoeStats(e.type, e.level).hp - 1.6f) < .05f, 3); if (host) Put(e.pos + Vector3.forward * 5, e.pos); else { yield return For(1); Put(e.pos + Vector3.back * 1.5f, e.pos); } yield return For(1.5f, Live); int xp = Game.rpg.xp + Game.rpg.level * 100000; yield return Shot("goblin");
        yield return Until("the goblin dies", () => !F.list.Exists(x => x.id == id && x.alive), 25, () => { if (host) Live(); else Hit(F.list.Find(x => x.id == id)); }); yield return For(.5f, Live); Ok("both got experience", Game.rpg.xp + Game.rpg.level * 100000 > xp); yield return Meet("goblin");
        Ok($"the friend stands where they are ({Mate.pos})", Mate.alive && Game.phys.Ground(Mate.pos.x, Mate.pos.z, Mate.pos.y + 1) > Mate.pos.y - 3); Mark($"{who}-pos"); File.WriteAllText($"{Dir}/{who}-at", $"{P.pos.x:0.0} {P.pos.z:0.0}"); yield return For(1); var o = File.ReadAllText($"{Dir}/{(host ? "guest" : "host")}-at").Split(' ').Select(float.Parse).ToArray(); Ok("and the place is right", U.Flat(new Vector3(o[0], 0, o[1]), Mate.pos) < 1.5f); yield return Meet("place"); if (host) { Put(Mate.pos + new Vector3(1.2f, 0, 2.6f), Mate.pos); } else yield return For(.6f, () => { Live(); Game.input.Tap("attack"); }); yield return For(.5f, Live); yield return Shot("mate"); yield return Meet("photo");
        if (!host) Game.world.quest.Count(0); yield return Until("the errand is shared", () => Game.world.quest.Mask == 1); yield return Meet("errand"); yield return Things();

        // the boss
        var b = F.boss; yield return Gather(); yield return Scene("the entrance"); yield return Until("the boss wakes", () => F.boss is { active: true, hidden: false }, 15, Live); yield return For(3, Live); b = F.boss; Ok($"the boss is as strong as for two ({b.maxHp})", b.maxHp > Game.rpg.FoeStats(b.type, b.level).hp * 1.9f); float low = 1; int hurt = 0; float was = P.hp;
        void Bear() { if (P.hp < was - 1) hurt++; Live(); was = P.hp; if (P.alive) low = Mathf.Min(low, P.hp / P.maxHp); }
        string end = "bossend"; if (host) { foreach (var a in F.Attacks.ToArray()) { if (F.boss.state is "downed" or "phase") break; F.Force(a); yield return For(2.6f, Bear); } Mark(end); } else { yield return For(1.5f, Bear); while (!File.Exists($"{Dir}/{end}")) { yield return For(3.5f, () => { Bear(); if (P.pos.y > 0 && Time.frameCount % 50 == 0) Game.input.Tap("jump"); }); } }
        Ok($"the boss hurt this hero {hurt} times", hurt > 0); Report(); yield return Meet("attacks"); yield return Down(); if (host) { F.boss.hp = F.boss.maxHp * .61f; } yield return Until("the boss falls to its knees", () => F.boss.state == "downed", 25, () => Hit(F.boss)); yield return For(.5f, Live);
        if (!host) { yield return Until("near enough to finish it", () => F.Finishable != null, 6, () => Hit(F.boss)); Game.I.StartFinish(F.boss); yield return Until("the dial is hit", () => Game.state is "playing" or "cutscene", 8, () => { var d = Game.cinema.dial; if (d != null && d.state == "run" && d.angle > d.from + 10 && d.angle < d.from + Cinema.Dial.Arc - 8) Game.input.Tap("jump"); }); }
        yield return Scene("the finisher"); yield return Until("the boss gets up", () => F.boss.state is "phase" or "fight" or "attack" && F.boss.phase == 2, 15, Live); Ok($"the finishing blow counted ({F.boss.hp / F.boss.maxHp:0.00})", F.boss.hp / F.boss.maxHp < .6f); yield return Meet("stage 2");
        if (host) { F.boss.hp = 3; F.boss.pendingPhase = false; F.boss.phase = 3; } yield return Until("the boss dies", () => F.boss is not { alive: true }, 30, () => { if (!host) Hit(F.boss); else Live(); }); yield return Scene("the fall", false); yield return Until("both have won", () => Game.state == "complete", 30); Ok("world 2 is open", Game.rpg.cleared >= 1); yield return Shot("won"); yield return Meet("won");

        // on to the next world, then the guest leaves
        if (host) Game.I.Travel(2); yield return Until("in world 2", () => Game.level.world == 2 && Game.state == "playing", 40); Game.input.fake = true; yield return Until("the friend came along", () => Mate != null, 30); yield return Until("enemies of world 2", () => F.list.Count == Game.level.spawns.Length + 1, 5); yield return Meet("world 2"); if (host) yield return Until("the host died", () => !P.alive, 5, () => P.TakeDamage(1e6f, null)); else yield return Until("the friend is seen dying", () => !Mate.alive, 6); yield return Meet("death"); if (host) { Game.I.Respawn(); Ok("and rises", P.alive); } else yield return Until("and rising", () => Mate.alive, 6); yield return Shot("world2"); yield return Meet("rise");
        if (!host) { Game.I.Menu(); yield return Until("back at the title", () => Game.state == "menu" && !Net.On, 20); } else { yield return Until("the friend left", () => Mate == null && Game.heroes.Count == 1, 25); Ok("the host plays on", Game.state == "playing"); } PlayerPrefs.DeleteKey("name");
    }
    /** A later world for two: the same enemies, the errand shared, every attack of every boss seen by both, and the last blow. */
    static IEnumerator Later(bool first, int w)
    {
        if (w == 0) { yield return Gifts(); yield break; }
        if (host) Game.I.Travel(w); yield return Until("playing", () => Game.level.world == w && Game.state == "playing", 60); Game.input.fake = true; yield return Until("the friend is here", () => Mate != null, 30); yield return Meet("world " + w); while (Game.rpg.level < 28) Game.rpg.AddXp(5000); while (Game.rpg.points > 0) Game.rpg.SpendPoint(1); Bot.Dress(28); P.Restore(); yield return Until("same enemies", () => F.list.Count(x => !x.summoned) == Game.level.spawns.Length + 1 && F.boss != null, 5);
        var q = Game.world.quest; var kind = Game.level.task?.name is { Length: > 0 } ? Game.level.task.kind : ""; Net.alone = true;
        if (kind == "chase") { if (!host) Put(Game.level.petals[0] + Vector3.right * 2, Game.level.petals[0]); yield return Until("the page flies for both", () => q.State > 0, 15, Live); }
        else if (kind == "rite") { if (!host) { Put(Game.level.hermit + Vector3.right * 2, Game.level.hermit); q.Update(.01f).run?.Invoke(); } else Put(Game.level.hermit + Vector3.left * 2, Game.level.hermit); yield return Until("the rite runs for both", () => q.State == 1, 15, Live); yield return For(9, Live); yield return Shot("rite"); Ok("its enemies are here for both", F.list.Exists(x => x.type is "viper" or "gorgon" && x.alive && U.Flat(x.pos, Game.level.hermit) < 14)); }
        else if (kind != "") { if (!host) q.Count(0); yield return Until("the errand is shared", () => q.Mask == 1); }
        yield return Meet("errand"); if (host) q.Open(); yield return Until("the way is open for both", () => q.open); yield return Meet("open");
        var place = Game.level.Gate; yield return Gather(); yield return Scene("the entrance"); yield return Until("the boss wakes", () => F.boss is { active: true, hidden: false }, 15, Live); yield return For(3, Live); int stage = 0, shots = 0;
        while (true)
        {
            var type = F.boss.type; if (!host) Mark(type); yield return Meet($"boss {++stage}"); Ok($"both fight {type}", File.Exists($"{Dir}/{type}") || !host); string end = "end-" + type;
            if (host) { foreach (var a in F.Attacks.ToArray()) { if (F.boss.type != type || F.boss.state is "downed" or "phase") break; F.Force(a); yield return For(2.4f, Live); } Mark(end); } else while (!File.Exists($"{Dir}/{end}")) { yield return For(3, () => { Live(); if (P.alive && U.Flat(P.pos, F.boss.pos) > 11) Put(place, F.boss.pos); }); if (shots++ < 9) yield return Shot(type + shots); }
            yield return Meet("attacks of " + type); Report(); Live(); bool last = F.boss.def.heir == null; if (host) { var b = F.boss; b.pendingPhase = false; b.phase = b.def.thresholds.Length + (last ? 1 : 0); b.hp = last ? 3 : b.maxHp * b.def.thresholds[^1]; } yield return For(1, Live);
            if (last) { if (host) { yield return Fall(); yield return For(.5f); } yield return Meet("one is down"); Ok("only one is on their feet", host ? P.Down : P.alive && Mate.Down); break; } yield return Until(type + " is beaten", () => Game.state == "cutscene", 40, () => { if (!host) Hit(F.boss); else Live(); }); yield return Scene(type + " falls"); yield return Until(type + " falls and another comes", () => F.boss is { alive: true } b && b.type != type, 40, () => { if (!host && F.boss?.type == type) Hit(F.boss); else Live(); }); yield return For(4, Live);
        }
        yield return Until("the last boss dies", () => F.boss is not { alive: true }, 40, () => { if (!host) Hit(F.boss); }); yield return Until("both have won", () => Game.state == "complete", 40); Ok("and both stand", P.alive && !P.fallen); yield return Shot("won"); yield return Meet("won"); PlayerPrefs.DeleteKey("name");
    }
    /** The invite code survives a round trip, and typing errors are caught. */
    static void Codes()
    {
        var r = new System.Random(5); for (int i = 0; i < 300; i++) { uint a = (uint)r.Next(), b = i % 2 == 0 ? 0 : (uint)r.Next(1, int.MaxValue); int p = r.Next(1, 65536), k = r.Next(1 << 24); var s = Net.Encode(a, b, p, k); if (!Net.Decode(s.ToLower(), out var a2, out var b2, out int p2, out int k2) || a != a2 || b != b2 || p != p2 || k != k2) { Debug.LogError("code broke: " + s); return; } } Ok("junk is no code", !Net.Decode("hello", out _, out _, out _, out _) && !Net.Decode(null, out _, out _, out _, out _) && !Net.Decode(new string('Z', 4000), out _, out _, out _, out _));
    }
}
