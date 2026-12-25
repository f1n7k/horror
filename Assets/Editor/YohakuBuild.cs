using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class YohakuBuild
{
    public static void BuildiOS()
    {
        try
        {
            YohakuBootstrap.CreateScene();
            YohakuImporter.ImportClaudeModels();
            YohakuImporter.BuildStation();
            YohakuImporter.BuildListener();
            YohakuEpisodeBuilder.AssemblePlayableEpisodeForBuild();
            Directory.CreateDirectory("build/iOS");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/YOHaku_Prototype.unity" },
                locationPathName = "build/iOS",
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"YŌHAKU iOS export result: {report.summary.result}; size: {report.summary.totalSize} bytes");
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Unity iOS export failed: " + report.summary.result);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }
}
