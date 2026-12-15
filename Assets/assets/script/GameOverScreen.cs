using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameOverScreen : MonoBehaviour
{
    public string gameplayScene = "Assets/Scenes/test 2d.unity";

    void Start()
    {
        Time.timeScale = 1f;
    }

    void Update()
    {
        bool restart = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.rKey.wasPressedThisFrame)
                restart = true;

            if (Keyboard.current.enterKey.wasPressedThisFrame)
                restart = true;

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
                restart = true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            restart = true;

        if (restart)
            SceneManager.LoadScene(gameplayScene);
    }

    void OnGUI()
    {
        GUIStyle title = new GUIStyle(GUI.skin.label);
        title.fontSize = 72;
        title.alignment = TextAnchor.MiddleCenter;
        title.normal.textColor = Color.white;

        GUIStyle hint = new GUIStyle(GUI.skin.label);
        hint.fontSize = 28;
        hint.alignment = TextAnchor.MiddleCenter;
        hint.normal.textColor = Color.white;

        GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 100), "GAME OVER", title);
        GUI.Label(new Rect(0, Screen.height * 0.5f, Screen.width, 60), "Press R to Restart", hint);
    }
}
