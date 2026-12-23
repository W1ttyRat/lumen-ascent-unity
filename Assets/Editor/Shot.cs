// Batch-mode camera shots of a scene, to check the look without opening the editor: -executeMethod Shot.Run -scenes A,B -out folder [-shots "x,y,z,pitch,yaw;..."]. Without shots it follows the path of the level.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class Shot
{
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i < 0 ? null : a[i + 1]; }
    static T[] All<T>() where T : UnityEngine.Object => UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None);
    public static void Run()
    {
        Directory.CreateDirectory(Arg("-out")); foreach (var scene in (Arg("-scenes") ?? "VerdantHollow").Split(','))
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity"); foreach (var i in All<Stage>()) i.Apply(); var cam = Camera.main; var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; int k = 0; var views = new List<float[]>();
            if (Arg("-shots") is { } list) foreach (var s in list.Split(';')) views.Add(Array.ConvertAll(s.Split(','), x => float.Parse(x, CultureInfo.InvariantCulture)));
            else { var p = All<Game>()[0].levelData.path; for (int i = 0; i < 9; i++) { int a = i * (p.Length - 4) / 8; var d = (p[a + 3] - p[a]).normalized; var c = p[a] - d * 4 + Vector3.up * 3.2f; views.Add(new[] { c.x, c.y, c.z, 4, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg }); } }
            foreach (var v in views)
            {
                cam.transform.position = new Vector3(v[0], v[1], v[2]); cam.transform.rotation = Quaternion.Euler(v[3], v[4], 0); for (int f = 0; f < 2; f++) { foreach (var i in All<InstanceField>()) i.SendMessage("Update"); foreach (var i in All<Stage>()) i.SendMessage("LateUpdate"); cam.Render(); }
                RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); File.WriteAllBytes($"{Arg("-out")}/{scene}{k++}.png", t.EncodeToPNG());
            }
        }
        Debug.Log("SHOTS DONE");
    }
}
