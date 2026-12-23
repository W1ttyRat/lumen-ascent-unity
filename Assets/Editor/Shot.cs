// Batch-mode camera shots of the scene, to check the look without opening the editor: -executeMethod Shot.Run -shots "x,y,z,pitch,yaw;..." -out folder
using System; using System.Globalization; using System.IO; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class Shot
{
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i < 0 ? null : a[i + 1]; }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerdantHollow.unity"); foreach (var i in UnityEngine.Object.FindObjectsByType<Stage>(FindObjectsSortMode.None)) i.Apply(); var cam = Camera.main; var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; int k = 0; Directory.CreateDirectory(Arg("-out"));
        foreach (var s in Arg("-shots").Split(';'))
        {
            var v = Array.ConvertAll(s.Split(','), x => float.Parse(x, CultureInfo.InvariantCulture)); cam.transform.position = new Vector3(v[0], v[1], v[2]); cam.transform.rotation = Quaternion.Euler(v[3], v[4], 0);
            for (int f = 0; f < 2; f++) { foreach (var i in UnityEngine.Object.FindObjectsByType<InstanceField>(FindObjectsSortMode.None)) i.SendMessage("Update"); foreach (var i in UnityEngine.Object.FindObjectsByType<Stage>(FindObjectsSortMode.None)) i.SendMessage("LateUpdate"); cam.Render(); }
            RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); File.WriteAllBytes($"{Arg("-out")}/{k++}.png", t.EncodeToPNG());
        }
        Debug.Log("SHOTS DONE");
    }
}
