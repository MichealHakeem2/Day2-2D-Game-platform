using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Edit-mode checks for the platformer setup. Run after Tools > T2 > Setup Platformer.
/// Menu: Tools > T2 > Verify Platformer
/// Batch: -executeMethod T2VerificationPlatformer.VerifyPlatformer -quit
/// </summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class T2VerificationPlatformer
{
    static StringBuilder report;
    static int failures;

    [MenuItem("Tools/T2/Verify Platformer")]
    public static void VerifyPlatformer()
    {
        report = new StringBuilder();
        failures = 0;

        report.AppendLine("=== T2 PLATFORMER VERIFICATION ===");

        EditorSceneManager.OpenScene("Assets/test 2d.unity", OpenSceneMode.Single);

        GameObject player = GameObject.Find("Pixel Player");
        Check(player != null, "Pixel Player GameObject exists");

        if (player == null)
        {
            Finish();
            return;
        }

        var body = player.GetComponent<Rigidbody2D>();
        Check(body != null, "Player has Rigidbody2D");
        Check(body != null && body.constraints.HasFlag(RigidbodyConstraints2D.FreezeRotation), "Rigidbody2D rotation is frozen");
        Check(body != null && body.interpolation == RigidbodyInterpolation2D.Interpolate,
            "Rigidbody2D interpolation is Interpolate (smooth camera)");

        var renderer = player.GetComponent<SpriteRenderer>();
        Check(renderer != null && renderer.sprite != null, "Player SpriteRenderer has a sprite");

        var animator = player.GetComponent<Animator>();
        Check(animator != null, "Player has Animator");
        Check(animator != null && animator.runtimeAnimatorController != null, "Animator has a controller");

        var controller = animator != null
            ? animator.runtimeAnimatorController as AnimatorController
            : null;

        Check(controller != null, "Controller is a readable AnimatorController");

        if (controller != null)
        {
            AnimatorControllerParameter[] parameters = controller.parameters;

            Check(parameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float),
                "Parameter Speed (Float) exists");

            Check(parameters.Any(p => p.name == "IsGrounded" && p.type == AnimatorControllerParameterType.Bool),
                "Parameter IsGrounded (Bool) exists");

            Check(parameters.Any(p => p.name == "VerticalSpeed" && p.type == AnimatorControllerParameterType.Float),
                "Parameter VerticalSpeed (Float) exists");

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            List<AnimatorState> states = machine.states.Select(s => s.state).ToList();

            AnimatorState idle = states.FirstOrDefault(s => s.name == "Idle");
            AnimatorState run = states.FirstOrDefault(s => s.name == "Run");
            AnimatorState jump = states.FirstOrDefault(s => s.name == "Jump");
            AnimatorState fall = states.FirstOrDefault(s => s.name == "Fall");

            Check(idle != null && idle.motion != null, "State 'Idle' exists and has a motion");
            Check(run != null && run.motion != null, "State 'Run' exists and has a motion");
            Check(jump != null && jump.motion != null, "State 'Jump' exists and has a motion");
            Check(fall != null && fall.motion != null, "State 'Fall' exists and has a motion");
            Check(machine.defaultState == idle, "Default state is Idle");

            if (idle != null && run != null)
            {
                Check(idle.transitions.Any(t =>
                        t.destinationState == run &&
                        !t.hasExitTime &&
                        t.conditions.Any(c => c.parameter == "IsGrounded" && c.mode == AnimatorConditionMode.If) &&
                        t.conditions.Any(c => c.parameter == "Speed" && c.mode == AnimatorConditionMode.Greater)),
                    "Idle -> Run is immediate and uses IsGrounded and Speed > 0.1");

                Check(run.transitions.Any(t =>
                        t.destinationState == idle &&
                        !t.hasExitTime &&
                        t.conditions.Any(c => c.parameter == "Speed" && c.mode == AnimatorConditionMode.Less)),
                    "Run -> Idle is immediate and uses Speed < 0.1");
            }

            if (jump != null && fall != null)
            {
                Check(jump.transitions.Any(t =>
                        t.destinationState == fall &&
                        t.conditions.Any(c => c.parameter == "VerticalSpeed" && c.mode == AnimatorConditionMode.Less)),
                    "Jump -> Fall uses VerticalSpeed < -0.1");
            }

            if (fall != null && idle != null)
            {
                Check(fall.transitions.Any(t =>
                        t.destinationState == idle &&
                        t.conditions.Any(c => c.parameter == "IsGrounded" && c.mode == AnimatorConditionMode.If)),
                    "Fall -> Idle uses IsGrounded");
            }

            CheckClip(idle != null ? idle.motion as AnimationClip : null, 11, "Idle clip sprite frames");
            CheckClip(run != null ? run.motion as AnimationClip : null, 12, "Run clip sprite frames");
            CheckClip(jump != null ? jump.motion as AnimationClip : null, 1, "Jump clip sprite frames");
            CheckClip(fall != null ? fall.motion as AnimationClip : null, 1, "Fall clip sprite frames");
        }

        Transform groundCheck = player.transform.Find("GroundCheck");
        Check(groundCheck != null, "GroundCheck child exists");
        Check(groundCheck != null && Mathf.Abs(groundCheck.localPosition.y + 0.52f) < 0.01f,
            "GroundCheck is positioned under the feet");

        var movement = player.GetComponent<PlayerMovement>();
        Check(movement != null, "PlayerMovement component exists");

        if (movement != null)
        {
            var serialized = new SerializedObject(movement);
            Check(serialized.FindProperty("cam").objectReferenceValue != null, "Camera is assigned");
            Check(serialized.FindProperty("groundCheck").objectReferenceValue != null, "groundCheck is assigned");
            Check(serialized.FindProperty("animator").objectReferenceValue != null, "animator is assigned");
            Check(serialized.FindProperty("deceleration").floatValue > 0f, "Deceleration is configured");
            Check(serialized.FindProperty("coyoteTime").floatValue > 0f, "Coyote time is configured");
            Check(serialized.FindProperty("jumpBufferTime").floatValue > 0f, "Jump buffer is configured");
        }

        Finish();
    }

    static void CheckClip(AnimationClip clip, int expectedFrames, string label)
    {
        if (clip == null)
        {
            Check(false, label + " (clip missing)");
            return;
        }

        var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        if (bindings.Length == 0)
        {
            Check(false, label + " (no sprite curve)");
            return;
        }

        ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
        Check(keys.Length == expectedFrames, $"{label}: expected {expectedFrames}, found {keys.Length}");
    }

    static void Check(bool condition, string message)
    {
        report.AppendLine((condition ? "PASS" : "FAIL") + " - " + message);
        if (!condition)
            failures++;
    }

    static void Finish()
    {
        report.AppendLine($"=== RESULT: {(failures == 0 ? "ALL CHECKS PASSED" : failures + " FAILURE(S)")} ===");
        Debug.Log(report.ToString());

        if (Application.isBatchMode)
            EditorApplication.Exit(failures == 0 ? 0 : 1);
    }
}
