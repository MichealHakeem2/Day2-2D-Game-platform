using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Temporary play-mode test probe. It only runs when Unity is launched with
/// "-t2play" on the command line, so it has no effect on normal play.
/// </summary>
public static class T2PlayProbe
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("-t2play"))
            return;

        var host = new GameObject("T2PlayProbe");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<T2PlayProbeRunner>();
    }
}

public class T2PlayProbeRunner : MonoBehaviour
{
    readonly StringBuilder report = new StringBuilder();
    int failures;
    int errorCount;
    int warningCount;

    void Awake()
    {
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            errorCount++;
            report.AppendLine("UNITY-ERROR: " + condition);
        }
        else if (type == LogType.Warning)
        {
            warningCount++;
            report.AppendLine("UNITY-WARNING: " + condition);
        }
    }

    void Check(bool condition, string message)
    {
        report.AppendLine((condition ? "PASS" : "FAIL") + " - " + message);
        if (!condition)
            failures++;
    }

    void Note(string message)
    {
        report.AppendLine("INFO - " + message);
    }

    void ReleaseAll()
    {
        if (Keyboard.current != null)
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    }

    IEnumerator PressKey(Key key, float holdSeconds)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        yield return new WaitForSecondsRealtime(holdSeconds);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    }

    IEnumerator Start()
    {
        report.AppendLine("=== T2 PLATFORMER PLAY-MODE TEST ===");

        // Batch mode has no focused Game View, so Input System would otherwise
        // reset/disable the devices and ignore every queued event.
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif

        if (Keyboard.current == null)
        {
            InputSystem.AddDevice<Keyboard>();
            yield return null;
        }
        else
        {
            InputSystem.EnableDevice(Keyboard.current);
        }

        yield return new WaitForSecondsRealtime(0.8f);

        var player = GameObject.Find("Pixel Player");
        Check(player != null, "Pixel Player found in play mode");
        if (player == null)
        {
            Finish();
            yield break;
        }

        var body = player.GetComponent<Rigidbody2D>();
        var animator = player.GetComponent<Animator>();
        var renderer = player.GetComponent<SpriteRenderer>();
        var camera = Camera.main;

        Check(body != null && animator != null && renderer != null, "Player components present");
        Check(camera != null, "Main Camera found");
        Check(animator != null && animator.runtimeAnimatorController != null, "Animator controller active");

        yield return new WaitForSecondsRealtime(0.3f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Starts in Idle state");
        Check(animator.GetBool("IsGrounded"), "IsGrounded is true at start");

        Vector3 start = player.transform.position;
        Vector3 camStart = camera.transform.position;

        // ------------------------------------------------ run right
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.D));
        yield return new WaitForSecondsRealtime(0.6f);

        float dxRight = player.transform.position.x - start.x;
        Check(dxRight > 0.5f, $"D moves right (dx {dxRight:F2})");
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "Animator switches to Run");
        Check(animator.GetFloat("Speed") > 0.1f, $"Animator Speed > 0.1 ({animator.GetFloat("Speed"):F2})");
        Check(!renderer.flipX, "Sprite faces right while moving right");

        float camDistance = Vector2.Distance(camera.transform.position, player.transform.position);
        Check(camDistance < 3f, $"Camera follows player (distance {camDistance:F2})");
        Check(Vector3.Distance(camera.transform.position, camStart) > 0.3f, "Camera moved with player");

        // ------------------------------------------------ decelerate
        ReleaseAll();
        yield return new WaitForSecondsRealtime(0.5f);

        Check(Mathf.Abs(body.linearVelocity.x) < 0.2f,
            $"Player decelerates when input stops (vx {body.linearVelocity.x:F2})");
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Animator returns to Idle after stopping");

        // ------------------------------------------------ run left + flip
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.A));
        yield return new WaitForSecondsRealtime(0.4f);

        Check(renderer.flipX, "Sprite flips to face left");
        Check(player.transform.position.x < start.x + dxRight, "A moves left");

        ReleaseAll();
        yield return new WaitForSecondsRealtime(0.5f);

        // ------------------------------------------------ jump
        Check(animator.GetBool("IsGrounded"), "IsGrounded is true before jumping");
        float groundY = player.transform.position.y;

        yield return PressKey(Key.Space, 0.06f);

        // Sample across real time: the player may hit a ceiling in this scene,
        // so the important evidence is the upward impulse and the Jump state.
        float peakUpwardVelocity = 0f;
        bool sawJumpState = false;
        float sampleDeadline = Time.realtimeSinceStartup + 0.2f;
        while (Time.realtimeSinceStartup < sampleDeadline)
        {
            peakUpwardVelocity = Mathf.Max(peakUpwardVelocity, body.linearVelocity.y);
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("Jump"))
                sawJumpState = true;
            yield return null;
        }

        Check(peakUpwardVelocity > 1f, $"Space applies upward velocity (peak {peakUpwardVelocity:F2})");
        Check(!animator.GetBool("IsGrounded"), "IsGrounded is false after jumping");
        Check(sawJumpState, "Animator plays Jump");

        // Try to jump again in mid-air.
        float beforeSecondPress = body.linearVelocity.y;
        yield return PressKey(Key.Space, 0.05f);
        yield return new WaitForSecondsRealtime(0.1f);
        float afterSecondPress = body.linearVelocity.y;

        Check(afterSecondPress < beforeSecondPress + 0.5f,
            $"No second jump in mid-air (vy {beforeSecondPress:F2} -> {afterSecondPress:F2})");

        // ------------------------------------------------ fall and land
        bool sawFall = false;
        float fallDeadline = Time.realtimeSinceStartup + 2.5f;
        while (Time.realtimeSinceStartup < fallDeadline)
        {
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("Fall"))
                sawFall = true;
            if (sawFall)
                break;
            yield return new WaitForSecondsRealtime(0.05f);
        }

        Check(sawFall, "Animator plays Fall while descending");

        bool landed = false;
        float landDeadline = Time.realtimeSinceStartup + 4f;
        while (Time.realtimeSinceStartup < landDeadline)
        {
            if (animator.GetBool("IsGrounded") && Mathf.Abs(body.linearVelocity.y) < 0.5f)
            {
                landed = true;
                break;
            }
            yield return new WaitForSecondsRealtime(0.05f);
        }

        Check(landed, "Player lands back on the ground");
        Check(player.transform.position.y > groundY - 1.5f && player.transform.position.y < groundY + 1.5f,
            "Player returns to a similar height after landing");

        yield return new WaitForSecondsRealtime(0.4f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Animator returns to Idle after landing");

        ReleaseAll();
        Finish();
    }

    void Finish()
    {
        report.AppendLine($"Unity errors during test: {errorCount}; warnings: {warningCount}");
        report.AppendLine($"=== RESULT: {(failures == 0 ? "ALL RUNTIME CHECKS PASSED" : failures + " FAILURE(S)")} ===");

        string text = report.ToString();
        Debug.Log(text);

        try
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "T2PlayTestResult.txt"));
            File.WriteAllText(path, text);
        }
        catch (Exception exception)
        {
            Debug.LogError("Could not write play test result: " + exception.Message);
        }

#if UNITY_EDITOR
        EditorApplication.Exit(failures == 0 ? 0 : 1);
#else
        Application.Quit(failures == 0 ? 0 : 1);
#endif
    }
}
