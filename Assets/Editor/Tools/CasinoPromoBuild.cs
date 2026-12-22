using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

[InitializeOnLoad]
public static class CasinoPromoBuild
{
    static CasinoPromoBuild() { EditorApplication.update += PollBuildRequest; }

    static void PollBuildRequest()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        const string request = "output/promo-test/build.request";
        if (!File.Exists(request)) return;
        File.Delete(request);
        try
        {
            Build();
            File.WriteAllText("output/promo-test/build.result", "success");
        }
        catch (Exception error)
        {
            File.WriteAllText("output/promo-test/build.result", error.ToString());
            UnityEngine.Debug.LogException(error);
        }
    }

    [MenuItem("Tools/NinelifeCat/工具/构建宣传录制程序")]
    // Unity -batchmode -projectPath ... -executeMethod CasinoPromoBuild.Build -quit
    public static void Build()
    {
        string path = Path.GetFullPath("output/promo-test/player/NinelifeCatPromo.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        bool showSplash = PlayerSettings.SplashScreen.show;
        BuildReport report;
        try
        {
            PlayerSettings.SplashScreen.show = false;
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Gym.unity" },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
        }
        finally { PlayerSettings.SplashScreen.show = showSplash; }
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Promo player build failed: " + report.summary.result);
        UnityEngine.Debug.Log("PROMO_BUILD_COMPLETE " + path);
    }
}
