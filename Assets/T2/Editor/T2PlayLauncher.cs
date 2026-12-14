using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Batch entry point for the platformer play-mode probe.
/// Launch with: -executeMethod T2PlayLauncher.Run -t2play
/// (do not pass -quit; the probe exits the editor when it is done)
/// </summary>
public static class T2PlayLauncher
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/test 2d.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }
}
