using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builds the game as a Windows program that runs without Unity.
// Menu: Tools > Build Windows Game (asks for a folder).
// Command line: Unity.exe -batchmode -quit -projectPath <project> -executeMethod BuildGame.FromCommandLine -buildPath <folder>
public static class BuildGame
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Build Windows Game")]
    static void FromMenu()
    {
        string folder = EditorUtility.SaveFolderPanel("Build the game into this folder", "", "BetajamGame");
        if (!string.IsNullOrEmpty(folder))
        {
            Build(folder);
        }
    }

    public static void FromCommandLine()
    {
        string folder = null;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-buildPath")
            {
                folder = args[i + 1];
            }
        }

        bool ok = !string.IsNullOrEmpty(folder) && Build(folder);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool Build(string folder)
    {
        // Open the scene once so the data upgrades (new waves, weapons) run, and keep them.
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory(folder);
        string exe = Path.Combine(folder, PlayerSettings.productName + ".exe");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });

        bool ok = report.summary.result == BuildResult.Succeeded;
        Debug.Log(ok
            ? $"BuildGame: done. Game is at {exe} ({report.summary.totalSize / (1024 * 1024)} MB)"
            : $"BuildGame: failed ({report.summary.result}, {report.summary.totalErrors} errors).");
        return ok;
    }
}
