using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

//Windows builds. Release: Builds/ShtetlMemory. Development (autopilot, dialogue skip): Builds/Dev.
public static class GameBuild
{
    [MenuItem("Shtetl/Build Windows Release")]
    public static void Release() => Build("Builds/ShtetlMemory/ShtetlMemory.exe", BuildOptions.CompressWithLz4HC);
    [MenuItem("Shtetl/Build Windows Development")]
    public static void Development() => Build("Builds/Dev/ShtetlMemory.exe", BuildOptions.Development);

    public static void ReleaseBatch() => EditorApplication.Exit(Build("Builds/ShtetlMemory/ShtetlMemory.exe", BuildOptions.CompressWithLz4HC) ? 0 : 1);
    public static void DevelopmentBatch() => EditorApplication.Exit(Build("Builds/Dev/ShtetlMemory.exe", BuildOptions.Development) ? 0 : 1);

    static bool Build(string path, BuildOptions options)
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Story/icon.png");
        if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = options,
        });
        Debug.Log($"[build] {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime.TotalSeconds:0} s: {path}");
        return report.summary.result == BuildResult.Succeeded;
    }
}
