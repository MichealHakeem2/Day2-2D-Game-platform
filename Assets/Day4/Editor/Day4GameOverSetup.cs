using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Day4GameOverSetup
{
    public static void Run()
    {
        string gameplayPath = "Assets/Scenes/test 2d.unity";
        string gameOverPath = "Assets/Scenes/GameOver.unity";

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.02f, 0.04f, 1f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        GameObject manager = new GameObject("GameOverManager");
        GameOverScreen screen = manager.AddComponent<GameOverScreen>();
        screen.gameplayScene = gameplayPath;

        EditorSceneManager.SaveScene(scene, gameOverPath);

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool hasGameplay = false;
        bool hasGameOver = false;

        foreach (EditorBuildSettingsScene buildScene in scenes)
        {
            if (buildScene.path == gameplayPath)
            {
                buildScene.enabled = true;
                hasGameplay = true;
            }

            if (buildScene.path == gameOverPath)
            {
                buildScene.enabled = true;
                hasGameOver = true;
            }
        }

        if (!hasGameplay)
            scenes.Insert(0, new EditorBuildSettingsScene(gameplayPath, true));

        if (!hasGameOver)
            scenes.Add(new EditorBuildSettingsScene(gameOverPath, true));

        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();

        string log = "Game Over scene created for platformer. Gameplay: " + gameplayPath;
        Debug.Log(log);

        string reportPath = System.Environment.GetEnvironmentVariable("DAY4_REPORT");

        if (string.IsNullOrEmpty(reportPath))
            reportPath = Path.Combine(Path.GetTempPath(), "day4_gameover_platformer.txt");

        File.WriteAllText(reportPath, log);
    }
}
