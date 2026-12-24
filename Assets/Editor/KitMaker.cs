// Makes the building materials of the depths, one set per world, from the textures the worlds already use. Run: Tools/unity.sh KitMaker.Run
using System.Collections.Generic; using System.IO; using UnityEditor; using UnityEngine;
public static class KitMaker
{
    const string Out = "Assets/World"; static List<PropLibrary.Prop> set; static int w;
    static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Out}/Textures/{n}.png") is { } t && t ? t : throw new FileNotFoundException(n);
    static void M(string name, string tex, float r, float g, float b, float scale = .16f, float rough = 1, float metal = 0, Color? glow = null)
    {
        string at = $"{Out}/Materials/kit/{w}_{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (!m) { m = new Material(Shader.Find("Lumen/World")); AssetDatabase.CreateAsset(m, at); } m.shader = Shader.Find("Lumen/World"); m.shaderKeywords = new string[0];
        m.SetTexture("txA0", T($"tri_{tex}_txA0.srgb.repeat")); m.SetTexture("txN0", T($"tri_{tex}_txN0.linear.repeat")); m.SetColor("_Color", new Color(r, g, b)); m.SetVector("_TxScale", new Vector4(scale, scale, scale, .31f)); m.SetVector("_TxK", new Vector4(1, .5f, .42f, 5)); m.SetVector("_TxK2", new Vector4(.82f, .6f, 0, 1)); m.SetVector("_Heat", new Vector4(0, 1, metal, rough)); m.SetColor("_Emission", glow ?? Color.black); EditorUtility.SetDirty(m); set.Add(new PropLibrary.Prop { name = name, material = m });
    }
    static Color C(int h, float k) => U.Hex(h) * k;
    public static void Run()
    {
        Directory.CreateDirectory(Out + "/Materials/kit"); AssetDatabase.Refresh(); var glow = new[] { 0x9dffb0, 0x8adcff, 0xff8a30, 0xffc45a, 0xb47aff, 0xffa030, 0x8accff, 0xffd070, 0x9a7aff, 0x7ae0ff };
        for (w = 1; w <= 10; w++)
        {
            set = new(); switch (w)
            {
                case 1: M("wall", "mossbrick", .95f, 1, .95f); M("floor", "cobble", .85f, .9f, .85f, .22f); M("trim", "mossrock", 1, 1.05f, 1); M("dark", "obsidian", .7f, .75f, .7f); M("accent", "bone", 1.1f, 1.05f, .9f, .4f); M("soft", "forestfloor", 1, 1, 1); break;
                case 2: M("wall", "stonebrick", .72f, .86f, 1.05f); M("floor", "rock_snow", .85f, .95f, 1.1f); M("trim", "rock", .75f, .88f, 1.05f); M("dark", "obsidian", .7f, .85f, 1); M("accent", "plaster", .45f, .8f, 1.1f, .3f, .22f, 0, C(0x3aa0e0, .16f)); M("soft", "plaster", .16f, .28f, .6f, .5f); break;
                case 3: M("wall", "darkbrick", 1, .85f, .78f); M("floor", "cobble", .8f, .62f, .55f, .2f); M("trim", "stonebrick", .75f, .6f, .55f); M("dark", "obsidian", .5f, .45f, .45f); M("accent", "gold", .9f, .5f, .28f, .4f, .8f, .9f); M("soft", "plaster", .5f, .12f, .06f); break;
                case 4: M("wall", "stonebrick", 1.2f, .98f, .68f); M("floor", "cobble", 1.2f, 1, .7f, .2f); M("trim", "plaster", 1, .8f, .52f); M("dark", "obsidian", 1, .8f, .55f); M("accent", "gold", 1, .9f, .6f, .4f, .8f, .9f); M("soft", "plaster", .1f, .5f, .4f, .4f, .4f); break;
                case 5: M("wall", "obsidian", .95f, .8f, 1.35f); M("floor", "plaster", .3f, .26f, .46f); M("trim", "plaster", .5f, .42f, .7f); M("dark", "obsidian", .5f, .42f, .75f); M("accent", "gold", 1, .85f, .6f, .4f, .8f, .9f); M("soft", "plaster", .3f, .1f, .5f); break;
                case 6: M("wall", "cliff", 1.05f, .62f, .5f); M("floor", "rock", .95f, .6f, .48f); M("trim", "bark", 1.1f, .75f, .62f); M("dark", "obsidian", .7f, .45f, .42f); M("accent", "plaster", 1, .48f, .1f, .3f, .3f, 0, C(0xff7a10, .1f)); M("soft", "bone", .8f, .5f, .4f); break;
                case 7: M("wall", "plaster", .95f, .93f, .88f); M("floor", "wood", .8f, .68f, .58f, .3f); M("trim", "wood", 1.5f, .25f, .16f, .3f); M("dark", "obsidian", .45f, .45f, .5f); M("accent", "gold", 1, .85f, .5f, .4f, .8f, .9f); M("soft", "plaster", .8f, .68f, .48f); break;
                case 8: M("wall", "plaster", 1.05f, 1.02f, .96f); M("floor", "cobble", 1.15f, 1.12f, 1.05f, .2f); M("trim", "plaster", .88f, .86f, .8f); M("dark", "rock", .7f, .7f, .68f); M("accent", "gold", 1, .85f, .5f, .4f, .8f, .9f); M("soft", "leaf", .8f, 1, .7f); break;
                case 9: M("wall", "darkbrick", .8f, .8f, 1.35f); M("floor", "wood", .5f, .42f, .52f, .3f); M("trim", "stonebrick", .55f, .55f, .85f); M("dark", "obsidian", .5f, .45f, .8f); M("accent", "gold", 1, .8f, .5f, .4f, .8f, .9f); M("soft", "plaster", .42f, .1f, .16f); break;
                case 10: M("wall", "rock_snow", .9f, .88f, .95f); M("floor", "rock", .85f, .8f, .85f); M("trim", "cliff", .85f, .78f, .8f); M("dark", "obsidian", .8f, .75f, .85f); M("accent", "bone", 1.2f, 1.1f, .98f, .4f); M("soft", "plaster", .1f, .28f, .5f); break;
            }
            M("wood", w is 2 or 10 ? "wood_snow" : "wood", 1, .85f, .72f, .35f); M("metal", "plaster", .2f, .2f, .22f, .35f, .55f, .85f); M("mirror", "plaster", .9f, .95f, 1, .1f, .08f, 1); M("glow", "plaster", .3f, .3f, .3f, .3f, 1, 0, C(glow[w - 1], 2.2f)); M("abyss", "plaster", .02f, .02f, .02f, .05f, 1, 0, w == 3 ? C(0xff4a10, 1.6f) : C(glow[w - 1], .035f));
            string at = $"{Out}/Resources/Kit{w}.asset"; var lib = AssetDatabase.LoadAssetAtPath<PropLibrary>(at); if (!lib) { lib = ScriptableObject.CreateInstance<PropLibrary>(); AssetDatabase.CreateAsset(lib, at); } lib.props = set.ToArray(); lib.textures = new Texture2D[0]; EditorUtility.SetDirty(lib);
        }
        AssetDatabase.SaveAssets(); Debug.Log("LUMEN KIT DONE");
    }
}
