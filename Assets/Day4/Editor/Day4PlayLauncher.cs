using UnityEditor;
using UnityEditor.SceneManagement;

public static class Day4PlayLauncher
{
    public static void Run()
    {
        System.Environment.SetEnvironmentVariable("DAY4PLAY", "1");
        EditorSceneManager.OpenScene("Assets/Scenes/test 2d.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }
}
