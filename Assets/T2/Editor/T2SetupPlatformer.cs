using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-shot editor setup for the platformer.
/// Creates Idle / Run / Jump / Fall clips from the existing Ninja Frog sprites,
/// builds the AnimatorController and wires the Animator, ground check and camera
/// on the Pixel Player in test 2d.unity.
///
/// Run from the menu: Tools > T2 > Setup Platformer
/// </summary>
public static class T2SetupPlatformer
{
    const string ScenePath = "Assets/test 2d.unity";
    const string CharacterDir = "Assets/assets/Pixel Adventure 1/Assets/Main Characters/Ninja Frog";

    const string AnimDir = "Assets/T2/Animations";
    const string ControllerDir = "Assets/T2/Animators";

    [MenuItem("Tools/T2/Setup Platformer")]
    public static void SetupPlatformer()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureFolder("Assets/T2");
        EnsureFolder(AnimDir);
        EnsureFolder(ControllerDir);

        // Idle/Run are already 32 pixels-per-unit sprite sheets. Jump/Fall are
        // single images that were imported at 100 PPU, which would make those two
        // poses much smaller than the rest of the character, so normalise them.
        EnsurePixelSprite(CharacterDir + "/Idle (32x32).png");
        EnsurePixelSprite(CharacterDir + "/Run (32x32).png");
        EnsurePixelSprite(CharacterDir + "/Jump (32x32).png");
        EnsurePixelSprite(CharacterDir + "/Fall (32x32).png");

        Sprite[] idleFrames = LoadSprites(CharacterDir + "/Idle (32x32).png");
        Sprite[] runFrames = LoadSprites(CharacterDir + "/Run (32x32).png");
        Sprite[] jumpFrames = LoadSprites(CharacterDir + "/Jump (32x32).png");
        Sprite[] fallFrames = LoadSprites(CharacterDir + "/Fall (32x32).png");

        if (idleFrames.Length == 0 || runFrames.Length == 0)
        {
            Debug.LogError("[T2Setup] Ninja Frog idle/run sprites were not found.");
            return;
        }

        if (jumpFrames.Length == 0)
            Debug.LogWarning("[T2Setup] Jump is a single imported image; using it as a one-frame pose.");

        if (fallFrames.Length == 0)
            Debug.LogWarning("[T2Setup] Fall is a single imported image; using it as a one-frame pose.");

        AnimationClip idleClip = CreateSpriteClip("NinjaFrogIdle", idleFrames, 12f, true);
        AnimationClip runClip = CreateSpriteClip("NinjaFrogRun", runFrames, 12f, true);
        AnimationClip jumpClip = CreateSpriteClip("NinjaFrogJump", jumpFrames, 12f, false);
        AnimationClip fallClip = CreateSpriteClip("NinjaFrogFall", fallFrames, 12f, false);

        AnimatorController controller = CreateController(
            ControllerDir + "/NinjaFrogAnimator.controller",
            idleClip,
            runClip,
            jumpClip,
            fallClip
        );

        ConfigureScene(controller, idleFrames[0]);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[T2Setup] Platformer setup finished.");
    }

    // ---------------------------------------------------------------- artwork

    static void EnsurePixelSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[T2Setup] Missing texture: " + path);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spritePixelsPerUnit = 32f;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
    }

    static Sprite[] LoadSprites(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(SpriteIndex)
            .ToArray();
    }

    static int SpriteIndex(Sprite sprite)
    {
        Match match = Regex.Match(sprite.name, @"_(\d+)$");
        return match.Success ? int.Parse(match.Groups[1].Value) : 0;
    }

    // -------------------------------------------------------------- animation

    static AnimationClip CreateSpriteClip(string name, Sprite[] frames, float framesPerSecond, bool loop)
    {
        if (frames.Length == 0)
            return null;

        var clip = new AnimationClip { frameRate = framesPerSecond };

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keys = new ObjectReferenceKeyframe[frames.Length];

        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / framesPerSecond,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = AnimDir + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);

        return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    }

    static AnimatorController CreateController(
        string path,
        AnimationClip idleClip,
        AnimationClip runClip,
        AnimationClip jumpClip,
        AnimationClip fallClip)
    {
        AssetDatabase.DeleteAsset(path);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimatorState idle = machine.AddState("Idle");
        idle.motion = idleClip;

        AnimatorState run = machine.AddState("Run");
        run.motion = runClip;

        AnimatorState jump = machine.AddState("Jump");
        jump.motion = jumpClip;

        AnimatorState fall = machine.AddState("Fall");
        fall.motion = fallClip;

        machine.defaultState = idle;

        AddTransition(idle, run, 0.1f,
            Condition(AnimatorConditionMode.If, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Greater, 0.1f, "Speed"));

        AddTransition(run, idle, 0.1f,
            Condition(AnimatorConditionMode.If, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Less, 0.1f, "Speed"));

        AddTransition(idle, jump, 0.1f, false,
            Condition(AnimatorConditionMode.IfNot, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Greater, 0.1f, "VerticalSpeed"));

        AddTransition(run, jump, 0.1f, false,
            Condition(AnimatorConditionMode.IfNot, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Greater, 0.1f, "VerticalSpeed"));

        AddTransition(idle, fall, 0.1f, false,
            Condition(AnimatorConditionMode.IfNot, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Less, -0.1f, "VerticalSpeed"));

        AddTransition(run, fall, 0.1f, false,
            Condition(AnimatorConditionMode.IfNot, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Less, -0.1f, "VerticalSpeed"));

        AddTransition(jump, fall, 0.1f, false,
            Condition(AnimatorConditionMode.Less, -0.1f, "VerticalSpeed"));

        AddTransition(jump, idle, 0.1f, false,
            Condition(AnimatorConditionMode.If, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Less, 0.1f, "Speed"));

        AddTransition(jump, run, 0.1f, false,
            Condition(AnimatorConditionMode.If, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Greater, 0.1f, "Speed"));

        AddTransition(fall, idle, 0.1f, false,
            Condition(AnimatorConditionMode.If, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Less, 0.1f, "Speed"));

        AddTransition(fall, run, 0.1f, false,
            Condition(AnimatorConditionMode.If, 0f, "IsGrounded"),
            Condition(AnimatorConditionMode.Greater, 0.1f, "Speed"));

        return AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
    }

    static AnimatorCondition Condition(AnimatorConditionMode mode, float threshold, string parameter)
    {
        return new AnimatorCondition
        {
            mode = mode,
            threshold = threshold,
            parameter = parameter
        };
    }

    static void AddTransition(
        AnimatorState from,
        AnimatorState to,
        float duration,
        params AnimatorCondition[] conditions)
    {
        AddTransition(from, to, duration, false, conditions);
    }

    static void AddTransition(
        AnimatorState from,
        AnimatorState to,
        float duration,
        bool hasExitTime,
        params AnimatorCondition[] conditions)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = hasExitTime;
        transition.exitTime = hasExitTime ? 0.9f : 0f;
        transition.duration = duration;

        foreach (AnimatorCondition condition in conditions)
            transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
    }

    // ------------------------------------------------------------------ scene

    static void ConfigureScene(AnimatorController controller, Sprite idleSprite)
    {
        UnityEngine.SceneManagement.Scene scene =
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject player = GameObject.Find("Pixel Player");
        if (player == null)
        {
            Debug.LogError("[T2Setup] Pixel Player was not found in the scene.");
            return;
        }

        var renderer = player.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.sprite = idleSprite;

        var body = player.GetComponent<Rigidbody2D>();
        if (body != null)
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

        Animator animator = player.GetComponent<Animator>();
        if (animator == null)
            animator = player.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        Transform groundCheck = player.transform.Find("GroundCheck");
        if (groundCheck == null)
        {
            var checkObject = new GameObject("GroundCheck");
            checkObject.transform.SetParent(player.transform, false);
            checkObject.transform.localPosition = new Vector3(0f, -0.52f, 0f);
            groundCheck = checkObject.transform;
        }

        var movement = player.GetComponent<PlayerMovement>();
        if (movement == null)
        {
            Debug.LogError("[T2Setup] PlayerMovement was not found on Pixel Player.");
            return;
        }

        var serialized = new SerializedObject(movement);
        serialized.FindProperty("cam").objectReferenceValue = Camera.main;
        serialized.FindProperty("animator").objectReferenceValue = animator;
        serialized.FindProperty("groundCheck").objectReferenceValue = groundCheck;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------------------------------------------------------------- helpers

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string name = System.IO.Path.GetFileName(path);

        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, name);
    }
}
