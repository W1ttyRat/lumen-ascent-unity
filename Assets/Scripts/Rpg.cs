// The rules: levels, attributes, skills, items, loot, the merchant's prices and the save file. No scene objects in here.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using Random = UnityEngine.Random;

public static class Stat { public const int Attack = 0, Armor = 1, Life = 2, Energy = 3, Stamina = 4, Crit = 5, CritDamage = 6, Speed = 7, Lifesteal = 8, EnergyRegen = 9, StaminaRegen = 10, Count = 11; }
[Serializable] public class Item { public string id, name, slot, desc, kind, element, set; public int rarity, level, plus, tier, value; public float[] stats = new float[Stat.Count]; public bool fresh; }

public class Rpg
{
    public static readonly string[] Rarities = { "common", "uncommon", "rare", "epic", "legendary", "mythic" }, Slots = { "weapon", "helm", "chest", "gloves", "boots", "amulet" }, Attrs = { "might", "vitality", "spirit", "agility" }, SlotNames = { "Weapon", "Helm", "Chest", "Gloves", "Boots", "Amulet" };
    public static readonly string[] StatNames = { "Attack", "Armour", "Life", "Energy", "Stamina", "Critical chance", "Critical damage", "Move speed", "Life steal", "Energy per second", "Stamina per second" }; public static bool Percent(int s) => s is >= 5 and <= 8;
    public const int MaxLevel = 30, MaxPack = 30, MaxTemper = 10;
    public class Weapon { public string name, note; public float dur, mult, range, angle, stagger, knock; public string[] bases; }
    public static readonly Dictionary<string, Weapon> Weapons = new()
    {
        ["sword"] = new() { name = "Sword", note = "Quick and even", dur = 1, mult = 1, range = 0, angle = 1, stagger = 1, knock = 1, bases = new[] { "Shortsword", "Broadsword", "Falchion", "Longsword", "Greatblade" } },
        ["axe"] = new() { name = "Axe", note = "Wide, heavy cuts", dur = 1.16f, mult = 1.22f, range = .1f, angle = 1.15f, stagger = 1.4f, knock = 1.2f, bases = new[] { "Hatchet", "Hand Axe", "War Axe", "Bearded Axe", "Twinblade Axe" } },
        ["spear"] = new() { name = "Spear", note = "Long reach, narrow thrusts", dur = .94f, mult = .92f, range = 1.4f, angle = .5f, stagger = .8f, knock = .8f, bases = new[] { "Boar Spear", "Winged Spear", "Partisan", "War Pike", "Glaive" } },
        ["hammer"] = new() { name = "Hammer", note = "Slow, breaks guards and shakes the ground", dur = 1.38f, mult = 1.5f, range = .1f, angle = .95f, stagger = 2.2f, knock = 1.7f, bases = new[] { "Mallet", "Iron Maul", "Warhammer", "Great Maul", "Earthbreaker" } },
    };
    public class Element { public string name, note; public Color color; public string[] pre; }
    public static readonly Dictionary<string, Element> Elements = new()
    {
        ["fire"] = new() { name = "Fire", color = U.Hex(0xff6a1e), note = "Sets enemies on fire", pre = new[] { "Flaming", "Smouldering", "Hellforged" } },
        ["ice"] = new() { name = "Ice", color = U.Hex(0x7fd8ff), note = "Slows enemies, finishers freeze them", pre = new[] { "Frozen", "Rimebound", "Glacial" } },
        ["lightning"] = new() { name = "Lightning", color = U.Hex(0xb9a2ff), note = "Bolts leap to nearby enemies", pre = new[] { "Crackling", "Stormcalled", "Thunderous" } },
    };
    public class Skill { public string id, name, branch, icon, needs, desc; public int max, points, rank; }
    static Skill S(string id, string name, string branch, string icon, int max, string needs, string desc, int points = 0) => new() { id = id, name = name, branch = branch, icon = icon, max = max, needs = needs, desc = desc, points = points };
    public readonly Skill[] skills =
    {
        S("edge", "Honed Edge", "blade", "sword", 3, null, "+7% attack per rank."), S("precision", "Precision", "blade", "eye", 3, null, "+4% critical chance per rank."), S("bloodlight", "Bloodlight", "blade", "drop", 2, "edge", "Your strikes return 2% of the damage dealt as life, per rank."), S("savage", "Savage Light", "blade", "claw", 3, "precision", "+20% critical damage per rank."), S("trance", "Battle Trance", "blade", "flame", 1, "savage", "Each kill grants +8% damage for 8 seconds. Stacks three times.", 5),
        S("wavemastery", "Focused Light", "radiance", "wave", 3, null, "Lumen Wave and Dawn Arrow deal 20% more damage per rank."), S("conduit", "Conduit", "radiance", "bolt", 3, null, "+10% energy and +15% energy regeneration per rank."), S("starburst", "Starburst", "radiance", "nova", 3, "wavemastery", "Radiant Nova deals 20% more damage and recovers 8% faster per rank."), S("siphon", "Soul Siphon", "radiance", "soul", 2, "conduit", "Each kill restores 8 energy per rank."), S("overflow", "Overflowing Light", "radiance", "sun", 1, "starburst", "All abilities cost 25% less energy and recover 15% faster.", 5),
        S("vigor", "Vigour", "warden", "heart", 3, null, "+8% maximum life per rank."), S("plate", "Tempered Plate", "warden", "chest", 3, null, "+12% armour per rank."), S("alchemist", "Alchemist", "warden", "potion", 2, "vigor", "Potions heal 20% more and you can carry one more, per rank."), S("bulwark", "Lumen Bulwark", "warden", "shield", 3, "plate", "Aegis absorbs 20% more and recovers 8% faster per rank."), S("secondwind", "Second Wind", "warden", "wind", 1, "bulwark", "Falling below 30% life heals 25% of your maximum. Once every 60 seconds.", 5),
    };
    public static readonly (string id, string name, string desc)[] Branches = { ("blade", "Blade", "Attack, criticals and life steal"), ("radiance", "Radiance", "Abilities and energy"), ("warden", "Warden", "Life, armour and potions") };
    public class Ability { public string id, name, key, icon, desc; public float baseCost, baseCd, baseMult, mult, cooldown, shield, heal; public int unlock, cost, rank; public string[] upgrades; }
    public readonly Dictionary<string, Ability> abilities = new Ability[]
    {
        new() { id = "wave", name = "Lumen Wave", key = "1", icon = "wave", baseCost = 24, baseCd = 6, unlock = 1, baseMult = .7f, desc = "Hurl a crescent of light at the first enemy in its path.", upgrades = new[] { "Holds two charges, so you can throw a second wave right away. They refill one at a time.", "A far wider wave that cuts straight through everyone in its path.", "The wave turns around and cuts again on its way back." } },
        new() { id = "nova", name = "Radiant Nova", key = "2", icon = "nova", baseCost = 35, baseCd = 11, unlock = 2, baseMult = 2.6f, desc = "Burst with light, wounding all nearby enemies and throwing them back.", upgrades = new[] { "A second, weaker burst follows the first.", "Every burst reaches a third further.", "A third burst follows the second." } },
        new() { id = "aegis", name = "Aegis", key = "3", icon = "shield", baseCost = 40, baseCd = 20, unlock = 4, baseMult = 1, desc = "Raise a shield of light that absorbs damage and restores some life.", upgrades = new[] { "The shield bursts when it ends and wounds everything close by.", "A 40% stronger shield that heals twice as much.", "Whoever hits the shield is hurt in return." } },
        new() { id = "arrow", name = "Dawn Arrow", key = "4", icon = "arrow", baseCost = 35, baseCd = 32, unlock = 3, baseMult = 1.9f, desc = "Loose one great arrow of light that strikes hard from far away.", upgrades = new[] { "The arrow flies on through everyone it hits.", "Looses three arrows at once. The outer two are weaker.", "Every arrow explodes where it strikes." } },
    }.ToDictionary(a => a.id);
    static readonly int[] UpgradeCosts = { 150, 500, 1200 };
    public class Skin { public int gold; public string id, name, desc, needs; public Color color; }
    public static readonly Skin[] Skins = { new() { id = "aurora", name = "Aurora", color = U.Hex(0x3fe0d0), desc = "The first light. Cold teal, steady as a star." }, new() { id = "solar", name = "Solar", color = U.Hex(0xffb52e), desc = "Molten gold, carried down from the noon sky." }, new() { id = "void", name = "Void", color = U.Hex(0x9a5cff), desc = "Violet light from the dark between stars." }, new() { id = "crimson", name = "Crimson", color = U.Hex(0xff3b4a), desc = "A heart that burns red.", needs = "Clear Verdant Hollow to unlock" }, new() { id = "wild", name = "Wildheart", color = U.Hex(0x7dff4a), desc = "Green light. Something still grows in there.", needs = "Hidden in a chest in the Cinder Citadel" }, new() { id = "rime", name = "Rimecrown", color = U.Hex(0xbff2ff), desc = "Cold light that never melts.", needs = "Clear the Cinder Citadel to unlock" }, new() { id = "dragon", name = "Dragonlord", color = U.Hex(0xff6a14), desc = "The light of a dragon that did not need it any more.", needs = "Sold in the merchant's vault", gold = 25000 }, new() { id = "blood", name = "Bloodlord", color = U.Hex(0xff0a28), desc = "Nobody asks how you paid for it.", needs = "Sold in the merchant's vault", gold = 60000 } };
    public class Set { public string name, desc, kind, element; public Color color; public (int n, string text)[] tiers; }
    public static readonly Dictionary<string, Set> Sets = new() // one for each boss
    {
        ["root"] = new() { name = "Rootbound", kind = "hammer", desc = "Cut from living wood. It has not stopped growing.", color = U.Hex(0x7fe06a), tiers = new[] { (2, "+10% life"), (4, "+15% armour"), (6, "Living Bark: you regrow 1% of your life every second.") } },
        ["frost"] = new() { name = "Winterborn", kind = "axe", element = "ice", desc = "Broken from the heart of the glacier. It never melts.", color = U.Hex(0x8fdcff), tiers = new[] { (2, "+12% armour"), (4, "+10% life"), (6, "Frost Armour: when you are hit, ice bursts out and slows everyone near you. Every 4 seconds.") } },
        ["ember"] = new() { name = "Cinderborn", kind = "sword", element = "fire", desc = "Worn by the last captain of the burning host.", color = U.Hex(0xff8a3c), tiers = new[] { (2, "+6% attack"), (4, "+25% critical damage"), (6, "Detonation: critical hits explode and hurt everyone near. Every 1.5 seconds.") } },
    };
    static string BossSet => Game.level && Game.level.world == 3 ? "ember" : Game.level && Game.level.world == 2 ? "frost" : "root";
    static readonly Dictionary<string, string[]> Mythic = new() { ["weapon"] = new[] { "Godsbane", "Red Verdict", "The Last Argument" }, ["helm"] = new[] { "Gaze of the Red Moon", "Tyrant's Brow" }, ["chest"] = new[] { "Heart of the Slaughter", "Bloodforged Aegis" }, ["gloves"] = new[] { "Hands That Took the Throne", "Red Right Hands" }, ["boots"] = new[] { "March of Ruin", "Where No Grass Grows" }, ["amulet"] = new[] { "A Drop of the First Blood", "The Beating Stone" } };

    static readonly Dictionary<string, string[]> Bases = new() { ["helm"] = new[] { "Leather Hood", "Iron Cap", "Sallet", "Barbute", "Greathelm" }, ["chest"] = new[] { "Padded Jack", "Ringmail", "Brigandine", "Half-Plate", "Full Plate" }, ["gloves"] = new[] { "Hide Gloves", "Studded Gloves", "Chain Mitts", "Gauntlets", "Plated Gauntlets" }, ["boots"] = new[] { "Hide Boots", "Marching Boots", "Ringmail Boots", "Greaves", "Plated Greaves" }, ["amulet"] = new[] { "Bone Charm", "Copper Pendant", "Silver Talisman", "Runed Amulet", "Star Sapphire" } };
    static readonly Dictionary<string, string> SetPiece = new() { ["helm"] = "Helm", ["chest"] = "Cuirass", ["gloves"] = "Gauntlets", ["boots"] = "Greaves", ["amulet"] = "Talisman" };
    static readonly (float a, float b, string[] pre, string[] suf)[] Affix =
    {
        (1.5f, .45f, new[] { "Brutal", "Wrathful", "Cruel" }, new[] { "of the Bear", "of Ruin" }), (2, .75f, new[] { "Stalwart", "Ironbound", "Unbroken" }, new[] { "of the Bastion", "of Stone" }), (7, 1.7f, new[] { "Hale", "Vital", "Oaken" }, new[] { "of the Ox", "of Long Winters" }), (5, .7f, new[] { "Luminous", "Gleaming", "Arcane" }, new[] { "of the Star", "of Clear Skies" }), (6, .6f, new[] { "Tireless", "Hardy", "Dogged" }, new[] { "of the Stag", "of the March" }), (.018f, .0008f, new[] { "Keen", "Hawk-eyed", "Deadly" }, new[] { "of the Falcon", "of Precision" }),
        (.07f, .004f, new[] { "Savage", "Merciless", "Vicious" }, new[] { "of Slaughter", "of the Reaver" }), (.022f, .0006f, new[] { "Fleet", "Windborne", "Swift" }, new[] { "of the Wolf", "of Haste" }), (.009f, .0003f, new[] { "Thirsting", "Sanguine", "Hungering" }, new[] { "of the Leech", "of Red Rain" }), (.5f, .05f, new[] { "Flowing", "Attuned", "Radiant" }, new[] { "of the Spring", "of Dawn" }), (1, .08f, new[] { "Restless", "Limber", "Swift-breathed" }, new[] { "of Second Breath", "of the Hunt" }),
    };
    static readonly Dictionary<string, int[]> SlotAffixes = new() { ["weapon"] = new[] { 5, 6, 8, 3, 0 }, ["helm"] = new[] { 2, 3, 9, 5, 1 }, ["chest"] = new[] { 2, 1, 4, 9, 10 }, ["gloves"] = new[] { 0, 5, 6, 8, 1 }, ["boots"] = new[] { 7, 4, 10, 2, 1 }, ["amulet"] = new[] { 3, 9, 6, 8, 0, 2, 5 } };
    static readonly Dictionary<string, (int stat, float a, float b)[]> Main = new() { ["weapon"] = new[] { (0, 3.6f, 1.6f) }, ["helm"] = new[] { (1, 2.5f, 1f), (2, 3f, .8f) }, ["chest"] = new[] { (1, 4.5f, 1.7f), (2, 5f, 1.4f) }, ["gloves"] = new[] { (1, 1.8f, .8f), (0, .8f, .25f) }, ["boots"] = new[] { (1, 1.8f, .8f), (7, .015f, .0005f) }, ["amulet"] = new[] { (3, 6f, .7f), (9, .4f, .04f) } };
    static readonly (string slot, string name, string desc, string kind, string element)[] Uniques =
    {
        ("weapon", "Dawnbreaker", "The first sword raised against the dark. It has never cast a shadow.", "sword", "fire"), ("weapon", "Oathkeeper", "Every king who swore on it is dead. The blade still remembers the words.", "sword", "lightning"), ("weapon", "Winter's Last Word", "It was drawn once, and the river has not moved since.", "sword", "ice"), ("weapon", "Emberwake", "Quenched in the blood of a mountain.", "axe", "fire"), ("weapon", "Skysplitter", "The storm followed it home.", "axe", "lightning"), ("weapon", "Frostfang", "The wound closes. The cold stays.", "axe", "ice"),
        ("weapon", "The Long Icicle", "It drips in summer, but it never gets shorter.", "spear", "ice"), ("weapon", "Stormneedle", "It threads the sky to the ground.", "spear", "lightning"), ("weapon", "Sunlance", "Thrown at noon. It came back at dusk, still warm.", "spear", "fire"), ("weapon", "Anvil of Heaven", "Every blow is answered from above.", "hammer", "lightning"), ("weapon", "Cinderfall", "They built the forge around it.", "hammer", "fire"), ("weapon", "Avalanche", "You hear it before you see it. Then you hear nothing.", "hammer", "ice"),
        ("helm", "Crown of the Quiet King", "He ruled for a hundred years and spoke once.", null, null), ("helm", "Stormwatch Visor", "Lightning looks away first.", null, null), ("chest", "Heart of the Glacier", "Cold on the outside. Colder within.", null, null), ("chest", "The Last Bastion", "The wall fell. The one who wore this did not.", null, null), ("gloves", "Hands of the Forgemother", "She shaped the peaks, then went looking for something harder.", null, null), ("gloves", "Starcatchers", "Scorched at the fingertips.", null, null), ("boots", "Skywalkers", "The mountain is only a suggestion.", null, null), ("boots", "Pilgrim's Last Mile", "Worn through twice, mended once.", null, null), ("amulet", "Tear of the Aurora", "Hold it to your ear and the northern lights hum.", null, null), ("amulet", "Eye of the Ascent", "It only ever looks up.", null, null),
    };
    static readonly Dictionary<string, string[]> Flavour = new() { ["weapon"] = new[] { "A plain edge, kept sharp by worried hands.", "The fuller still holds a trace of old light.", "Balanced for a taller warrior, but it will serve.", "Notched along one side. It has won before." }, ["helm"] = new[] { "Smells of rain and lamp oil.", "The dent on the brow saved someone once.", "Lined with wool from the low valleys." }, ["chest"] = new[] { "Mended more than once, and well.", "Heavy enough to remind you it is there.", "A pilgrim's mark is scratched inside the collar." }, ["gloves"] = new[] { "The grip is worn smooth.", "Supple at the wrist, hard at the knuckle.", "Stitched with waxed sinew." }, ["boots"] = new[] { "Hobnails for ice, soft soles for stone.", "They know the way up.", "Dry inside, which is a small miracle." }, ["amulet"] = new[] { "Warm to the touch, even in snow.", "The cord is newer than the stone.", "Something inside it is still turning." } };
    static readonly float[] Power = { 1, 1.12f, 1.26f, 1.42f, 1.62f, 1.95f }, Worth = { 1, 1.8f, 3.2f, 6, 12, 36 }, ElementChance = { 0, .3f, .5f, .8f, 1, 1 };
    static readonly Dictionary<string, (float drop, float[] w)> Tiers = new() { ["common"] = (.07f, new[] { 30, 45, 21, 3.6f, .4f, 0 }), ["elite"] = (.25f, new[] { 0, 50, 36, 12, 2f, .06f }), ["chest"] = (1, new[] { 0, 48, 36, 13, 3f, .25f }), ["boss"] = (1, new[] { 0, 0, 52, 36, 12f, 1.5f }) };
    public static readonly (string kind, float p)[] Box = { ("legendary", .04f), ("epic", .1f), ("rare", .18f), ("potion", .17f), ("gold", .26f) }; public const float Double = .42f, Jackpot = .02f;
    static readonly Dictionary<string, (float hp, float dmg, float armor, float xp, float gold)> Foe = new() { ["goblin"] = (46, 18, 2, 14, 4), ["archer"] = (34, 16, 0, 15, 5), ["brute"] = (150, 32, 8, 38, 12), ["mimic"] = (120, 26, 8, 45, 30), ["mimicling"] = (30, 15, 0, 8, 0), ["mossking"] = (1600, 32, 8, 150, 120), ["wolf"] = (44, 17, 1, 14, 3), ["wraith"] = (52, 20, 0, 20, 8), ["frostguard"] = (130, 28, 12, 34, 12), ["imp"] = (36, 17, 0, 15, 5), ["emberknight"] = (140, 30, 14, 38, 14), ["hellhound"] = (62, 21, 2, 19, 4), ["alphahound"] = (170, 30, 8, 48, 16), ["jotunn"] = (1980, 36, 10, 230, 150), ["warlord"] = (2050, 35, 12, 430, 200) };

    // ---------------------------------------------------------------- the hero's progress; everything in Data goes into the save
    [Serializable] class Data { public int level = 1, xp, gold, points, skillPoints, potions = 3, cleared; public int[] attrs = { 5, 5, 5, 5 }, skills = new int[15], ranks = new int[4]; public Item[] worn = new Item[6]; public List<Item> pack = new(); public string skin = "aurora"; public bool crimson; public List<string> skins = new(); public int offerings, world = 1; }
    Data d = new(); int nextId = 1; float saveAt = -1, tranceEnd = -1, windReady; int trance; public bool active;
    public int level => d.level; public int xp => d.xp; public int gold => d.gold; public int points => d.points; public int skillPoints => d.skillPoints; public int potions => d.potions; public int cleared => d.cleared; public int world { get => d.world; set { d.world = value; QueueSave(); } } public int offerings => d.offerings; public int Reds => d.worn.Count(i => i?.rarity == 5); public string skin => d.skin; public List<Item> pack => d.pack; public List<Item> stock = new(); public int Attr(int i) => d.attrs[i];
    public readonly float[] st = new float[Stat.Count]; public float spell = 1; public int XpNext => 160 + 20 * d.level * d.level; public int MaxPotions => 5 + Rank("alchemist"); public float PotionHeal => .4f * (1 + .2f * Rank("alchemist")); public float Reduction => Cut(st[1], d.level); static float Cut(float armor, float lvl) => Mathf.Min(.7f, armor / (armor + 62 + 15 * lvl));
    static string SavePath => Path.Combine(saveDir ?? Application.persistentDataPath, "save.json"); public static string saveDir;
    public Rpg() { Fresh(); }
    public int Rank(string id) => Array.Find(skills, s => s.id == id).rank; public Item Worn(string slot) => d.worn[Array.IndexOf(Slots, slot)]; public int SetCount(string set) => d.worn.Count(i => i?.set == set); public string Power6 => Sets.Keys.FirstOrDefault(k => SetCount(k) == 6); public Item Find(string id) => d.pack.Find(i => i.id == id) ?? stock.Find(i => i.id == id) ?? Array.Find(d.worn, i => i?.id == id); public bool IsWorn(Item it) => it != null && Worn(it.slot) == it; public bool HasSkin(string id) => Array.Find(Skins, s => s.id == id)?.needs == null || d.skins.Contains(id);
    string NewId() => "i" + nextId++;
    Item Starter(string slot, string name, string desc, params (int, float)[] s) { var it = new Item { id = NewId(), name = name, slot = slot, level = 1, desc = desc, value = 3, kind = slot == "weapon" ? "sword" : null }; foreach (var (k, v) in s) it.stats[k] = v; return it; }
    void Fresh() { d = new Data { skins = d.skins, skin = d.skin }; d.worn[0] = Starter("weapon", "Pilgrim's Sword", "Given at the foot of the mountain. Few are returned.", (0, 5)); d.worn[2] = Starter("chest", "Traveller's Jerkin", "Good wool under old leather.", (1, 5), (2, 6)); trance = 0; foreach (var s in skills) s.rank = 0; Derive(); }

    void Derive()
    {
        int[] a = d.attrs; float L = d.level - 1; var g = new float[Stat.Count]; foreach (var it in d.worn) if (it != null) for (int i = 0; i < g.Length; i++) g[i] += it.stats[i]; int n = SetCount("root"), ice = SetCount("frost"), hot = SetCount("ember"); float gift = 1 + .01f * d.offerings;
        st[2] = Mathf.Round((56.5f + 7 * L + 7.5f * a[1] + g[2]) * (1 + .08f * Rank("vigor")) * (n >= 2 ? 1.1f : 1) * (ice >= 4 ? 1.1f : 1) * gift); st[3] = Mathf.Round((80 + 1.5f * L + 4 * a[2] + g[3]) * (1 + .1f * Rank("conduit"))); st[4] = Mathf.Round(88 + L + 2.4f * a[3] + g[4]); st[0] = Mathf.Round((5.5f + .8f * L + .9f * a[0] + g[0]) * (1 + .07f * Rank("edge")) * (hot >= 2 ? 1.06f : 1) * gift * 10) / 10; st[1] = Mathf.Round((L + .5f * a[1] + g[1]) * (1 + .12f * Rank("plate")) * (n >= 4 ? 1.15f : 1) * (ice >= 2 ? 1.12f : 1));
        st[5] = Mathf.Min(.6f, .02f + .006f * a[3] + g[5] + .04f * Rank("precision")); st[6] = 1.6f + g[6] + .2f * Rank("savage") + (hot >= 4 ? .25f : 0); st[7] = Mathf.Min(1.35f, 1 + .004f * (a[3] - 5) + g[7]); st[8] = Mathf.Min(.15f, g[8] + .02f * Rank("bloodlight")); st[9] = (3 + .2f * a[2] + g[9]) * (1 + .15f * Rank("conduit")); st[10] = 21 + .5f * a[3] + g[10]; spell = 1 + .02f * (a[2] - 5);
        int over = Rank("overflow"), k = 0; foreach (var b in abilities.Values)
        {
            float mult = b.baseMult * spell, cd = b.baseCd, cost = b.baseCost; if (b.id is "wave" or "arrow") mult *= 1 + .2f * Rank("wavemastery"); if (b.id == "nova") { mult *= 1 + .2f * Rank("starburst"); cd *= 1 - .08f * Rank("starburst"); } if (b.id == "aegis") { mult *= 1 + .2f * Rank("bulwark"); cd *= 1 - .08f * Rank("bulwark"); } if (over > 0) { cost *= .75f; cd *= .85f; }
            b.mult = mult; b.cooldown = Mathf.Round(cd * 10) / 10; b.cost = Mathf.RoundToInt(cost); b.rank = d.ranks[k++]; if (b.id == "aegis") { b.shield = Mathf.Round(st[2] * .35f * mult * (b.rank > 1 ? 1.4f : 1)); b.heal = b.rank > 1 ? .24f : .12f; }
        }
    }
    public bool Unlocked(Ability a) => d.level >= a.unlock;
    void Changed() { Derive(); active = true; QueueSave(); if (Game.I) Game.I.GearChanged(); }
    void QueueSave() { active = true; if (saveAt < 0) saveAt = Time.unscaledTime + .4f; }
    public void Update(float dt) { if (saveAt >= 0 && Time.unscaledTime > saveAt) Save(); powerT -= dt; if (Power6 == "root" && Game.player.alive && Game.state == "playing") Game.player.Regen(st[2] * .01f * dt); }

    float powerT;
    /** The power of a full set answers a blow: Frost Armour when the hero is hit, Detonation on a critical hit. Struck a moment later, outside the loop that caused it. */
    public void Unleash(string set, Vector3 at)
    {
        if (powerT > 0 || Power6 != set) return; bool ice = set == "frost"; powerT = ice ? 4 : 1.5f; float r = ice ? 5 : 3.5f;
        Game.player.Later(() => { if (ice) foreach (var e in Game.foes.list) if (e.alive && Vector3.Distance(e.pos, at) < r + e.radius) Game.foes.Afflict(e, "ice", 0, 0, false); Game.foes.DamageRadius(at, r, ice ? .8f : .7f, new Blow { knock = 3, kind = "set" }); Fx.Burst(ice ? "nova" : "explosion", at.Up(1), ice ? Sets["frost"].color : null, r / 5); Game.sound.Play(ice ? "ice_hit" : "explosion", .6f, at); });
    }

    // ---------------------------------------------------------------- growing
    public string WhyNot(Skill s)
    {
        if (s.rank >= s.max) return "Mastered"; if (s.needs != null && Rank(s.needs) == 0) return "Requires " + Array.Find(skills, x => x.id == s.needs).name; if (skills.Where(x => x.branch == s.branch).Sum(x => x.rank) < s.points) return $"Requires {s.points} points in {Array.Find(Branches, b => b.id == s.branch).name}"; return d.skillPoints < 1 ? "No skill points" : null;
    }
    public bool Learn(string id) { var s = Array.Find(skills, x => x.id == id); if (WhyNot(s) != null) return false; s.rank++; d.skillPoints--; Changed(); return true; }
    public int UpgradeCost(string id) { int r = abilities[id].rank; return r < 3 ? UpgradeCosts[r] : 0; }
    public bool Upgrade(string id) { int c = UpgradeCost(id); if (c == 0 || !Unlocked(abilities[id]) || d.gold < c) return false; d.gold -= c; d.ranks[Array.IndexOf(abilities.Keys.ToArray(), id)]++; Changed(); return true; }
    public int RespecCost => 40 + 20 * d.level; public bool Spent => skills.Any(s => s.rank > 0) || d.attrs.Any(a => a > 5);
    public bool Respec() { if (!Spent || d.gold < RespecCost) return false; d.gold -= RespecCost; foreach (var s in skills) s.rank = 0; d.attrs = new[] { 5, 5, 5, 5 }; d.points = 3 * (d.level - 1); d.skillPoints = d.level - 1; d.potions = Mathf.Min(d.potions, MaxPotions); Changed(); return true; }
    public bool SpendPoint(int i) { if (d.points < 1) return false; d.points--; d.attrs[i]++; Changed(); return true; }
    public void AddXp(int n) { if (n <= 0 || d.level >= MaxLevel) return; d.xp += n; bool up = false; while (d.level < MaxLevel && d.xp >= XpNext) { d.xp -= XpNext; d.level++; d.points += 3; d.skillPoints++; up = true; } if (!up) { QueueSave(); return; } Changed(); Game.I.LevelUp(); }
    public void AddGold(int n) { if (n <= 0) return; d.gold = Mathf.Min(9999999, d.gold + n); Game.ui.Gold(n); Game.sound.Play("gold", .8f); QueueSave(); }

    // ---------------------------------------------------------------- items
    public bool Add(Item it, bool quiet = false) { if (d.pack.Count >= MaxPack) { Game.ui.Toast($"Pack full. {it.name} salvaged for {it.value} gold.", "warn"); AddGold(it.value); return false; } it.fresh = true; d.pack.Add(it); if (!quiet) { Game.ui.Loot(it); Game.sound.Play("loot_" + Rarities[it.rarity]); } Changed(); return true; }
    public void Equip(Item it) { int i = d.pack.IndexOf(it), s = Array.IndexOf(Slots, it.slot); if (i < 0) return; it.fresh = false; int had = it.set != null ? SetCount(it.set) : 0; var old = d.worn[s]; if (old != null) d.pack[i] = old; else d.pack.RemoveAt(i); d.worn[s] = it; Game.sound.Play("equip"); Changed(); if (string.IsNullOrEmpty(it.set)) return; int n = SetCount(it.set); if (n > had) foreach (var t in Sets[it.set].tiers) if (t.n == n) { Game.ui.Toast($"{Sets[it.set].name} {(n == 6 ? "set complete" : $"set, {n} pieces")}. {t.text}", "epic"); Game.sound.Play(n == 6 ? "loot_legendary" : "skill_learn"); } }
    public bool Unequip(string slot) { int s = Array.IndexOf(Slots, slot); if (d.worn[s] == null || d.pack.Count >= MaxPack) return false; d.pack.Add(d.worn[s]); d.worn[s] = null; Game.sound.Play("equip"); Changed(); return true; }
    public void Sell(Item it) { if (d.pack.Remove(it)) { AddGold(it.value); Changed(); } }
    public int TemperCost(Item it) => it.plus >= MaxTemper ? 0 : Mathf.RoundToInt((14 + 6 * it.level) * (1 + .6f * it.plus) * (1 + .2f * it.rarity) * (it.plus >= 5 ? 6 * (it.plus - 3) : 1));
    public bool Temper(Item it) { int c = TemperCost(it); if (c == 0 || d.gold < c) return false; d.gold -= c; it.plus++; for (int k = 0; k < it.stats.Length; k++) if (it.stats[k] > 0) { float r = Unit(k), v = it.stats[k]; it.stats[k] = Mathf.Max(Rnd(k, v * (it.plus > 5 ? 1.04f : 1.08f)), it.plus > 5 ? v : Mathf.Round(v * r + 1) / r); } it.value = Mathf.RoundToInt(it.value * 1.12f) + 2; Changed(); return true; }
    static float Unit(int k) => k switch { 5 or 7 or 8 => 1000, 6 => 100, 9 or 10 => 10, _ => 1 }; static float Rnd(int k, float v) => Mathf.Max(1, Mathf.Round(v * Unit(k))) / Unit(k);
    /** A rough worth, only for the green arrow in the pack. */
    public static float Score(Item it) { float[] w = { 3, 1, .35f, .15f, .1f, 250, 25, 60, 500, 2, .5f }; float n = it.element is { Length: > 0 } ? 8 + it.level : 0; for (int i = 0; i < w.Length; i++) n += it.stats[i] * w[i]; return n; }
    public bool Better(Item it) { var c = Worn(it.slot); return c == null || Score(it) > Score(c) * 1.02f; }

    public Item Roll(int lvl, string tier = "common", bool force = false, string slot = null, int rarity = -1, string kind = null, string element = null)
    {
        var t = Tiers[tier]; if (!force && !U.Chance(t.drop)) return null; lvl = Mathf.Clamp(lvl, 1, MaxLevel); int r = rarity; if (r < 0) { var w = t.w.Select((x, i) => i >= 3 ? x * (1 + lvl * .06f) : x).ToArray(); float roll = Random.value * w.Sum(); for (r = 0; r < 5; r++) if ((roll -= w[r]) < 0) break; }
        if (r is 3 or 4 && slot == null && kind == null && element == null && U.Chance(.4f)) return RollSet(lvl, r);
        if (slot == null) { var w = Slots.Select(s => { var e = Worn(s); return e == null ? 2.6f : e.level + 2 < lvl ? 1.7f : 1; }).ToArray(); float roll = Random.value * w.Sum(); int i = 0; for (; i < 5; i++) if ((roll -= w[i]) < 0) break; slot = Slots[i]; } // leans towards slots that are empty or behind
        return Make(slot, r, lvl, kind, element, null);
    }
    public Item RollSet(int lvl, int r = -1) { if (r < 0) r = U.Chance(.15f) ? 4 : 3; var own = d.pack.Concat(d.worn.Where(x => x != null)).Where(x => x.set == BossSet).Select(x => x.slot).ToArray(); var free = Slots.Except(own).ToArray(); return Make(U.Pick(free.Length > 0 ? free : Slots), r, lvl, Sets[BossSet].kind, Sets[BossSet].element, BossSet); }
    Item Make(string slot, int r, int lvl, string kind, string element, string set)
    {
        lvl = Mathf.Clamp(lvl + (U.Chance(.3f) ? 1 : 0) - (U.Chance(.25f) ? 1 : 0), 1, MaxLevel); var it = new Item { id = NewId(), slot = slot, rarity = r, level = lvl, set = set, desc = U.Pick(Flavour[slot]), tier = Mathf.Clamp(Mathf.Max(r, (lvl - 1) / 4), 0, 4) }; if (r == 5) it.desc = "Red gear. Every piece you wear adds 3% to all damage you deal.";
        foreach (var (s, a, b) in Main[slot]) it.stats[s] = (a + b * lvl) * Power[r] * (.92f + .16f * Random.value); var pool = SlotAffixes[slot].ToList(); var used = new List<int>(); for (int i = 0; i < Mathf.Min(r, 4) && pool.Count > 0; i++) { int j = Random.Range(0, pool.Count), k = pool[j]; pool.RemoveAt(j); it.stats[k] += (Affix[k].a + Affix[k].b * lvl) * (.85f + .12f * r) * (.85f + .3f * Random.value); used.Add(k); }
        for (int k = 0; k < it.stats.Length; k++) if (it.stats[k] > 0) it.stats[k] = Rnd(k, it.stats[k]); bool w = slot == "weapon"; var u = r == 4 && set == null ? U.Pick(Uniques.Where(x => x.slot == slot && (!w || (kind == null || x.kind == kind) && (element == null || x.element == element))).ToArray()) : default;
        if (w) { it.kind = u.kind ?? kind ?? (U.Chance(.4f) ? "sword" : U.Pick("axe", "spear", "hammer")); it.element = set != null ? element : u.element ?? element ?? (U.Chance(ElementChance[r]) ? U.Pick("fire", "ice", "lightning") : null); }
        string b0 = (w ? Weapons[it.kind].bases : Bases[slot])[Mathf.Clamp((int)((lvl - 1) / 3.2f) + (U.Chance(.3f) ? 1 : 0), 0, 4)]; string Pre() => U.Pick(Affix[used[0]].pre); string Suf(int i) => U.Pick(Affix[used[i]].suf);
        if (r == 5) it.name = U.Pick(Mythic[slot]); else if (u.name != null) { it.name = u.name; it.desc = u.desc; } else if (set != null) { it.name = Sets[set].name + " " + (w ? Weapons[it.kind].name : SetPiece[slot]); it.desc = Sets[set].desc; } else if (it.element != null) it.name = U.Pick(Elements[it.element].pre) + " " + b0 + (r > 1 ? " " + Suf(0) : ""); else it.name = r == 0 ? new[] { "Worn", "Sturdy", "Fine", "Masterwork" }[Mathf.Clamp(lvl / 4, 0, 3)] + " " + b0 : r == 1 ? U.Chance(.5f) ? Pre() + " " + b0 : b0 + " " + Suf(0) : Pre() + " " + b0 + " " + Suf(1);
        it.value = Mathf.RoundToInt((5 + 2.2f * lvl) * Worth[r] * (it.element != null ? 1.3f : 1)); return it;
    }

    // ---------------------------------------------------------------- potions and the merchant
    public bool AddPotion(int n = 1) { if (d.potions >= MaxPotions) return false; d.potions = Mathf.Min(MaxPotions, d.potions + n); QueueSave(); return true; } public float UsePotion() { if (d.potions < 1) return 0; d.potions--; QueueSave(); return PotionHeal; }
    public int PotionCost => 20 + 6 * d.level; public bool BuyPotion() { if (d.gold < PotionCost || d.potions >= MaxPotions) return false; d.gold -= PotionCost; d.potions++; Changed(); return true; }
    public void Restock() { int first = Random.Range(0, 4), lvl = Mathf.Min(MaxLevel, d.level + 1); stock = Weapons.Keys.Select((k, i) => Roll(lvl, "chest", true, "weapon", i == first ? 3 : -1, k, (i + first) % 2 == 0 ? U.Pick("fire", "ice", "lightning") : null)).ToList(); stock.Add(Roll(lvl, "chest", true, Slots[Random.Range(1, 6)])); stock.Add(RollSet(lvl, 3)); }
    public static int Price(Item it) => it.value * 4; public bool Buy(Item it) { if (!stock.Contains(it) || d.gold < Price(it) || d.pack.Count >= MaxPack) return false; d.gold -= Price(it); stock.Remove(it); Add(it); return true; }
    public int BoxCost => 40 + 15 * d.level;
    /** The mystery box: what was in it, with an item or gold. Null when it cannot be paid. */
    public (string kind, Item item, int gold)? OpenBox()
    {
        int c = BoxCost; if (d.gold < c) return null; d.gold -= c; float roll = Random.value; string hit = "empty"; foreach (var (k, p) in Box) if ((roll -= p) < 0) { hit = k; break; } (string, Item, int) o = ("empty", null, 0);
        if (hit == "gold") { int g = Mathf.RoundToInt(c * (.8f + 1.4f * Random.value)); d.gold += g; o = ("gold", null, g); } else if (hit == "potion" && AddPotion(2)) o = ("potion", null, 0); else if (hit != "empty") { var it = Roll(d.level + 1, "common", true, null, hit == "potion" ? 1 : Array.IndexOf(Rarities, hit)); o = ("item", it, 0); Add(it, true); } Changed(); return o;
    }
    /** Double or nothing: how many times the stake came back (0, 2 or 5). */
    public int Wager(int stake) { if (stake < 1 || d.gold < stake) return -1; d.gold -= stake; float r = Random.value; int m = r < Jackpot ? 5 : r < Jackpot + Double ? 2 : 0; d.gold = Mathf.Min(9999999, d.gold + stake * m); Changed(); return m; }

    // ---------------------------------------------------------------- the vault: what a fortune is good for
    public int ForgeCost => 6000 + 300 * d.level;
    /** A red piece for a slot that has none yet. */
    public Item Forge() { if (d.gold < ForgeCost || d.pack.Count >= MaxPack) return null; var own = d.pack.Concat(d.worn.Where(x => x != null)).Where(x => x.rarity == 5).Select(x => x.slot); var free = Slots.Except(own).ToArray(); d.gold -= ForgeCost; var it = Make(U.Pick(free.Length > 0 ? free : Slots), 5, d.level + 1, null, null, null); Add(it, true); return it; }
    public const int MaxOfferings = 25; public int OfferingCost => d.offerings >= MaxOfferings ? 0 : Mathf.RoundToInt(2500 * Mathf.Pow(1.18f, d.offerings) / 50) * 50;
    public bool Offer() { int c = OfferingCost; if (c == 0 || d.gold < c) return false; d.gold -= c; d.offerings++; Changed(); return true; }
    public void Unlock(string id) { if (HasSkin(id)) return; d.skins.Add(id); Game.ui.Toast("New skin unlocked: " + Array.Find(Skins, s => s.id == id).name, "epic"); QueueSave(); }
    public bool BuySkin(Skin s) { if (s.gold == 0 || HasSkin(s.id) || d.gold < s.gold) return false; d.gold -= s.gold; Unlock(s.id); return SetSkin(s.id); }

    // ---------------------------------------------------------------- blows
    public (float amount, bool crit) Damage(float mult) { bool crit = U.Chance(st[5]); float a = st[0] * mult * (.93f + .14f * Random.value); if (Game.time < tranceEnd) a *= 1 + .08f * trance; a *= 1 + .03f * Reds; if (crit) a *= st[6]; return (Mathf.Max(1, Mathf.Round(a)), crit); }
    public float Mitigate(float raw, int lvl) => Mathf.Max(1, Mathf.Round(raw * (1 - Cut(st[1], lvl)))); public float FoeMitigate(float a, float armor) => Mathf.Max(1, Mathf.Round(a * (1 - Mathf.Min(.6f, armor / (armor + 40 + 16 * d.level)))));
    public (float hp, float dmg, float armor, int xp, int gold) FoeStats(string type, int lvl) { var b = Foe[type]; float l = lvl - 1, over = d.level - lvl - 3, xs = over > 0 ? Mathf.Max(.15f, 1 - .14f * over) : 1; return (Mathf.Round(b.hp * (1 + .31f * l + .003f * l * l)), Mathf.Round(b.dmg * (1 + .175f * l + .004f * l * l)), Mathf.Round(b.armor * (1 + .3f * l)), Mathf.Max(1, Mathf.RoundToInt(b.xp * (1 + .27f * l) * xs)), Mathf.RoundToInt(b.gold * (1 + .14f * l))); }
    public void Killed() { if (Rank("trance") > 0) { trance = Mathf.Min(3, (Game.time < tranceEnd ? trance : 0) + 1); tranceEnd = Game.time + 8; } if (Rank("siphon") > 0) Game.player.energy = Mathf.Min(st[3], Game.player.energy + 8 * Rank("siphon")); }
    public void Hurt() { var p = Game.player; if (Rank("secondwind") == 0 || !p.alive || p.hp >= st[2] * .3f || Game.time < windReady) return; windReady = Game.time + 60; p.Heal(Mathf.Round(st[2] * .25f)); Game.ui.Toast("Second Wind", "good"); }
    public bool SetSkin(string id) { if (!HasSkin(id)) return false; d.skin = id; Changed(); return true; }
    public void Complete(int world) { d.cleared = Mathf.Max(d.cleared, world); Unlock("crimson"); if (world == 3) Unlock("rime"); Save(); }

    // ---------------------------------------------------------------- save file
    public static bool test; // the automatic play-through must not touch the player's save
    public void Save() { saveAt = -1; active = true; if (test) return; for (int i = 0; i < skills.Length; i++) d.skills[i] = skills[i].rank; try { string tmp = SavePath + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(d)); if (File.Exists(SavePath)) File.Replace(tmp, SavePath, null); else File.Move(tmp, SavePath); } catch (Exception e) { Debug.LogWarning("Could not save: " + e.Message); } }
    static Data Read() { if (test) return null; try { var o = File.Exists(SavePath) ? JsonUtility.FromJson<Data>(File.ReadAllText(SavePath)) : null; return o is { attrs: { Length: 4 }, skills: { Length: 15 }, ranks: { Length: 4 }, worn: { Length: 6 }, pack: not null } && o.level is >= 1 and <= MaxLevel ? o : null; } catch (Exception e) { Debug.LogWarning("Save could not be read: " + e.Message); return null; } }
    public static bool HasSave => Read() != null; public static int SavedLevel => Read()?.level ?? 0;
    public bool Load()
    {
        var o = Read(); if (o == null) return false; d = o; Item Ok(Item i) { if (i == null || string.IsNullOrEmpty(i.id) || i.stats?.Length != Stat.Count || Array.IndexOf(Slots, i.slot) < 0) return null; if (string.IsNullOrEmpty(i.kind) || !Weapons.ContainsKey(i.kind)) i.kind = i.slot == "weapon" ? "sword" : null; if (string.IsNullOrEmpty(i.element) || !Elements.ContainsKey(i.element)) i.element = null; if (string.IsNullOrEmpty(i.set) || !Sets.ContainsKey(i.set)) i.set = null; i.rarity = Mathf.Clamp(i.rarity, 0, 5); i.tier = Mathf.Clamp(i.tier, 0, 4); nextId = Mathf.Max(nextId, int.TryParse(i.id[1..], out int n) ? n + 1 : 1); return i; }
        d.worn = d.worn.Select(Ok).ToArray(); d.pack = d.pack.Select(Ok).Where(i => i != null).Take(MaxPack).ToList(); for (int i = 0; i < 4; i++) d.ranks[i] = Mathf.Clamp(d.ranks[i], 0, 3); for (int i = 0; i < skills.Length; i++) skills[i].rank = Mathf.Clamp(d.skills[i], 0, skills[i].max); if (!HeroModel.Skins.ContainsKey(d.skin ?? "")) d.skin = "aurora"; d.gold = Mathf.Max(0, d.gold); d.skins ??= new(); if (d.crimson && !d.skins.Contains("crimson")) d.skins.Add("crimson"); if (!HasSkin(d.skin)) d.skin = "aurora"; d.offerings = Mathf.Clamp(d.offerings, 0, MaxOfferings); d.cleared = Mathf.Clamp(d.cleared, 0, 3); d.world = Mathf.Clamp(d.world, 1, 3); trance = 0; Derive(); active = true; return true;
    }
    public void Reset() { var o = Read(); if (o != null) { d.skins = d.skins.Union(o.skins ?? new()).ToList(); if (o.crimson && !d.skins.Contains("crimson")) d.skins.Add("crimson"); if (!active) d.skin = o.skin; } Fresh(); if (!test && File.Exists(SavePath)) File.Delete(SavePath); active = false; }
}
