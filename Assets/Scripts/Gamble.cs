// The merchant's games of chance as they are played: a coin that is thrown, spins and falls, and a box that shakes until it bursts open. The outcome is settled before, this only shows it.
using System; using UnityEngine; using UnityEngine.UIElements;
public partial class Ui
{
    static readonly Color Shiny = new Color32(255, 214, 120, 255), Dust = new Color32(160, 148, 134, 255); Texture2D halo;
    /** One round over the whole panel. Rank: 0 lost, 1 won, 2 the rarest. */
    void Round(VisualElement s, bool coin, int rank, string icon, Color c, string sound, Action done)
    {
        const float Up = 1.35f, End = 2.9f; s.Query<Button>().ForEach(b => b.SetEnabled(false)); var o = El(s, "chance"); o.pickingMode = PickingMode.Position; var at = El(o, "spot"); var glow = El(at, "glow"); glow.style.backgroundImage = halo ??= Tex(64, 64, (x, y) => new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - 2 * Vector2.Distance(new Vector2(x, y), Vector2.one * .5f)), 2))); glow.style.unityBackgroundImageTintColor = c; glow.style.opacity = 0;
        var dots = new VisualElement[rank > 0 ? 14 + rank * 14 : 0]; for (int i = 0; i < dots.Length; i++) { dots[i] = El(at, "dot"); dots[i].style.backgroundColor = Color.Lerp(c, Color.white, i % 3 * .3f); dots[i].style.opacity = 0; } var prize = coin ? null : Ic(at, icon, null, "prize"); if (prize != null) prize.style.opacity = 0;
        var body = El(at, coin ? "bigcoin" : "box"); var face = coin ? Ic(body, "sun", null, "face") : El(body, "lock"); var lid = coin ? null : El(at, "lid"); var shade = El(at, "shade"); var say = Big(o, deal, "h2"); say.style.color = c; say.style.opacity = 0; float t = 0; int beat = 0; bool open = false; Game.sound.Play(coin ? "swing" : "stone_crumble", .7f);
        o.schedule.Execute(ts =>
        {
            t += Mathf.Min(.05f, ts.deltaTime / 1000f); float k = Mathf.Clamp01(t / Up), after = Mathf.Max(0, t - Up), hop = after < .3f ? 4 * after / .3f * (1 - after / .3f) : 0;
            if (coin)
            {
                float y = 4 * k * (1 - k) * 330 + hop * 26, a = Mathf.PI * (12 * (1 - (1 - k) * (1 - k)) + (rank == 0 ? k : rank == 2 ? k * .5f : 0)), flat = Mathf.Cos(a); if (rank == 2 && after > 0) flat = .09f + .12f * Mathf.Abs(Mathf.Sin(after * 16)) * Mathf.Exp(-after * 5); body.style.translate = new Translate(0, -y); body.style.scale = new Scale(new Vector3(1, Mathf.Max(.09f, Mathf.Abs(flat)), 1)); body.EnableInClassList("dark", flat < 0); face.style.backgroundImage = Icon(flat < 0 ? "skull" : "sun"); shade.style.scale = new Scale(Vector3.one * (1 - y / 500)); if (k < 1 && (int)(k * 6) > beat) { beat++; Game.sound.Play("hit_metal", .16f, null, 1.7f); }
            }
            else
            {
                float jolt = k < 1 ? Mathf.Pow(Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3)), .6f) * k : 0; var turn = new Rotate(Mathf.Sin(t * 47) * 9 * jolt); var lift = new Translate(0, -14 * jolt * Mathf.Abs(Mathf.Sin(t * 23))); body.style.rotate = turn; body.style.translate = lift; if (k < 1) { lid.style.rotate = turn; lid.style.translate = lift; } else { float q = Mathf.Min(1, after / .5f); lid.style.translate = new Translate(120 * q, -190 * q + 230 * q * q); lid.style.rotate = new Rotate(150 * q); lid.style.opacity = 1 - Mathf.Clamp01(after * 2 - .7f); } if (k < 1 && (int)(k * 3) > beat) { beat++; Game.sound.Play("stone_crumble", .5f + beat * .15f); }
                float r = U.Smooth(0, .6f, after); prize.style.opacity = r; prize.style.translate = new Translate(0, rank == 0 ? -40 * r : -170 * r + 5 * Mathf.Sin(t * 4)); prize.style.scale = new Scale(Vector3.one * (.4f + .6f * r));
            }
            if (after <= 0) { glow.style.opacity = coin ? 0 : k * .35f; return; } if (!open) { open = true; Game.sound.Play(sound); }
            float g = Mathf.Exp(-after * 1.1f); glow.style.opacity = rank == 0 ? .15f * g : Mathf.Min(1, g * (.7f + rank * .3f)); glow.style.scale = new Scale(Vector3.one * (1 + rank * .5f * U.Smooth(0, .4f, after))); say.style.opacity = U.Smooth(.1f, .4f, after);
            for (int i = 0; i < dots.Length; i++) { float a = i * 2.4f, v = 190 + i * 53 % 170, d = after * v * Mathf.Exp(-after * .8f); dots[i].style.translate = new Translate(Mathf.Cos(a) * d, Mathf.Sin(a) * d - 120 * after + 260 * after * after); dots[i].style.opacity = Mathf.Clamp01(1.5f - after * 1.1f); } if (t >= End) { t = float.MinValue; o.RemoveFromHierarchy(); done(); }
        }).Every(16);
    }
}
