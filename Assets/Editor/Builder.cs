// Builds the Windows game into Build/. Run from the Lumen menu or with Tools/unity.sh Builder.Build
using System; using UnityEditor; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.Rendering;
public static class Builder
{
    [MenuItem("Lumen/Build Windows game")] public static void Build()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 }); PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.SplashScreen.show = false;
        var r = BuildPipeline.BuildPlayer(Array.ConvertAll(EditorBuildSettings.scenes, s => s.path), "Build/Lumen Ascent.exe", BuildTarget.StandaloneWindows64, BuildOptions.None).summary;
        Debug.Log($"LUMEN BUILD {r.result}, {r.totalSize / 1048576} MB, {r.totalErrors} errors"); if (r.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }
}
