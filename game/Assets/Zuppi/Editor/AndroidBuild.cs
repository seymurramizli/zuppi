using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds a development APK for a connected test phone. Not a store build.
public static class AndroidBuild
{
    const string Output = "Builds/Zuppi-dev.apk";

    [MenuItem("Zuppi/Build Android test APK")]
    public static void Run()
    {
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = Output,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.Development
        });
        Debug.Log("Android build " + report.summary.result + " " + report.summary.totalSize / 1048576 + " MB");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
