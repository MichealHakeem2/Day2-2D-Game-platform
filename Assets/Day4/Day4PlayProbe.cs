using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

public static class Day4PlayProbe
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Environment.GetEnvironmentVariable("DAY4PLAY") != "1" && !Environment.GetCommandLineArgs().Contains("-day4play"))
            return;

        GameObject host = new GameObject("Day4PlayProbe");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<Day4PlayProbeRunner>();
    }
}

public class Day4PlayProbeRunner : MonoBehaviour
{
    readonly StringBuilder report = new StringBuilder();
    readonly List<string> logs = new List<string>();
    readonly HashSet<Key> held = new HashSet<Key>();
    int failures;
    int errorCount;
    int warningCount;

    GameObject player;
    Rigidbody2D rb;
    PlayerMovement movement;
    PlayerScore score;
    Animator animator;
    SpriteRenderer playerSprite;
    Camera cam;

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
        }
        else
        {
            if (condition.StartsWith("Score:") || condition.StartsWith("Collected") || condition.StartsWith("Player healed"))
                logs.Add(condition + " @player=" + (player != null ? player.transform.position.ToString("F2") : "none"));
            else
                logs.Add(condition);
        }
    }

    void Check(bool condition, string message)
    {
        report.AppendLine((condition ? "PASS" : "FAIL") + " - " + message);
        if (!condition)
            failures++;
    }

    bool AnyLog(string part)
    {
        return logs.Any(l => l.Contains(part));
    }

    bool InState(string name)
    {
        return animator.GetCurrentAnimatorStateInfo(0).IsName(name);
    }

    void SetupInput()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        if (Keyboard.current == null)
            InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(Keyboard.current);
        if (Mouse.current == null)
            InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(Mouse.current);
    }

    void QueueKeys()
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(new List<Key>(held).ToArray()));
    }

    IEnumerator Hold(params Key[] keys)
    {
        foreach (Key key in keys)
            held.Add(key);
        QueueKeys();
        yield return null;
        yield return null;
    }

    IEnumerator Release(params Key[] keys)
    {
        foreach (Key key in keys)
            held.Remove(key);
        QueueKeys();
        yield return null;
        yield return null;
    }

    IEnumerator Press(Key key)
    {
        held.Add(key);
        QueueKeys();
        yield return null;
        held.Remove(key);
        QueueKeys();
        yield return null;
    }

    void ReleaseAll()
    {
        held.Clear();
        if (Keyboard.current != null)
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        if (Mouse.current != null)
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) });
    }

    IEnumerator Teleport(Vector2 position)
    {
        ReleaseAll();
        rb.simulated = true;
        movement.SetLadder(false);
        rb.gravityScale = 1f;
        rb.linearVelocity = Vector2.zero;
        player.transform.position = new Vector3(position.x, position.y, 0f);
        rb.position = position;
        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
    }

    IEnumerator Start()
    {
        SetupInput();
        yield return new WaitForSecondsRealtime(0.4f);

        player = GameObject.FindGameObjectWithTag("Player");
        rb = player.GetComponent<Rigidbody2D>();
        movement = player.GetComponent<PlayerMovement>();
        score = player.GetComponent<PlayerScore>();
        animator = player.GetComponent<Animator>();
        playerSprite = player.GetComponent<SpriteRenderer>();
        cam = Camera.main;

        RunSceneChecks();
        yield return MovementTests();
        yield return CameraTest();
        yield return CollectiblesTest();
        yield return ShootingTest();
        yield return LadderTest();
        yield return BridgeTest();
        yield return BouncyPadTest();
        yield return FanTest();
        yield return MagnetTests();
        yield return WaterTest();
        yield return MaskTest();
        yield return HazardTests();
        yield return EnemyContactTest();
        yield return PitTest();
        yield return GameOverTest();

        Finish();
    }

    void RunSceneChecks()
    {
        Check(score.maxHealth == 5 && score.CurrentHealth == 5, "Player starts with 5/5 health");
        Check(movement.bulletPrefab != null, "Player has a bullet prefab assigned");
        Check(cam != null && movement.cam == cam, "Main camera is linked to the player movement script");
        Check(movement.maxX > 40f && movement.cameraMaxX > 40f, "Level and camera bounds extended to the new area");

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        Check(clips != null && clips.Length >= 4, "Animator has at least 4 animations (" + (clips != null ? clips.Length : 0) + ")");
        Check(animator.parameters.Any(p => p.name == "Speed") && animator.parameters.Any(p => p.name == "IsGrounded"), "Animator has movement parameters");

        UnityEngine.Tilemaps.Tilemap ground = GameObject.Find("Day4 Ground")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        UnityEngine.Tilemaps.Tilemap platforms = GameObject.Find("Day4 Platforms")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        Check(ground != null && ground.GetTile(new Vector3Int(18, -6, 0)) != null && ground.GetTile(new Vector3Int(47, -6, 0)) != null,
            "Ground expanded horizontally to x=47");
        Check(ground != null && ground.GetTile(new Vector3Int(34, -6, 0)) == null, "Pit gap cut into the ground");
        Check(platforms != null &&
              platforms.GetTile(new Vector3Int(20, -3, 0)) != null &&
              platforms.GetTile(new Vector3Int(25, -1, 0)) != null &&
              platforms.GetTile(new Vector3Int(30, 1, 0)) != null &&
              platforms.GetTile(new Vector3Int(35, 0, 0)) != null &&
              platforms.GetTile(new Vector3Int(42, 2, 0)) != null,
            "Five platforms exist at varied heights");
        Check(GameObject.Find("Tilemap") != null && GameObject.Find("Tilemap").GetComponent<UnityEngine.Tilemaps.Tilemap>() != null,
            "Original ground tilemap is preserved");

        HingeJoint2D[] hinges = FindObjectsByType<HingeJoint2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        AreaEffector2D[] areas = FindObjectsByType<AreaEffector2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        PointEffector2D[] points = FindObjectsByType<PointEffector2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        BuoyancyEffector2D[] buoys = FindObjectsByType<BuoyancyEffector2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(hinges.Length >= 1 && hinges.Any(h => h.gameObject.name == "Day4_HingeBridge_Plank"), "Hinge Joint 2D bridge present");
        Check(areas.Length >= 1, "Area Effector 2D fan present");
        Check(points.Length >= 2, "Point Effector 2D magnets present (" + points.Length + ")");
        Check(buoys.Length >= 1, "Buoyancy Effector 2D water present");

        SpriteMask[] masks = FindObjectsByType<SpriteMask>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.enabled && m.gameObject.activeInHierarchy).ToArray();
        SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool inside = renderers.Any(r => r.maskInteraction == SpriteMaskInteraction.VisibleInsideMask);
        bool outside = renderers.Any(r => r.maskInteraction == SpriteMaskInteraction.VisibleOutsideMask);
        Check(masks.Length >= 1 && inside && outside, "Sprite Mask is active with masked renderers (" + masks.Length + ")");

        Collider2D[] colliders = FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool bouncy = colliders.Any(c => c.name == "Day4_Bouncy_Pad" && c.sharedMaterial != null && c.sharedMaterial.bounciness > 0.8f);
        Check(bouncy, "Bouncy pad uses a bouncy Physics Material 2D");

        enemy[] enemies = FindObjectsByType<enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(enemies.Length >= 3 && enemies.All(e => e.maxHealth == 3), "Three moving enemies with 3 health present (" + enemies.Length + ")");
        collect[] pickups = FindObjectsByType<collect>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        HealthPickup[] healthPickups = FindObjectsByType<HealthPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(pickups.Length >= 7 && healthPickups.Length >= 2 && healthPickups.Any(h => h.healAmount > 0),
            "Collectibles + health-restoring pickups present (" + pickups.Length + " / " + healthPickups.Length + ")");
        spike[] spikes = FindObjectsByType<spike>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(spikes.Length >= 4, "Spikes present with a single damage component each (" + spikes.Length + ")");
        Check(FindObjectsByType<LadderZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length >= 1, "Ladder zone present");
        Check(FindObjectsByType<PitZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length >= 1, "Pit zone present");
        Check(FindObjectsByType<HazardZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length >= 1, "Water hazard zone present");
    }

    IEnumerator MovementTests()
    {
        yield return Teleport(new Vector2(-2f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);

        bool sawIdle = false;
        float idleTimer = 0f;
        while (idleTimer < 0.4f && !sawIdle)
        {
            idleTimer += Time.unscaledDeltaTime;
            if (InState("Idle"))
                sawIdle = true;
            yield return null;
        }
        Check(sawIdle, "Idle animation plays while standing still");

        Vector3 start = player.transform.position;
        bool sawRun = false;
        yield return Hold(Key.D);
        float runTimer = 0f;
        while (runTimer < 0.45f)
        {
            runTimer += Time.deltaTime;
            if (InState("Run"))
                sawRun = true;
            yield return null;
        }
        yield return Release(Key.D);
        Check(player.transform.position.x - start.x > 0.8f, "D moves right (dx=" + (player.transform.position.x - start.x).ToString("F2") + ")");
        Check(movement.Facing == 1 && !playerSprite.flipX, "Player faces right while moving right");
        Check(sawRun, "Run animation plays while moving");

        float rightX = player.transform.position.x;
        yield return Hold(Key.A);
        float leftTimer = 0f;
        while (leftTimer < 0.9f)
        {
            leftTimer += Time.deltaTime;
            yield return null;
        }
        yield return Release(Key.A);
        float leftX = player.transform.position.x;
        Check(leftX - rightX < -0.8f, "A moves left (dx=" + (leftX - rightX).ToString("F2") + ")");
        Check(movement.Facing == -1 && playerSprite.flipX, "Player flips to face left");

        yield return new WaitForSecondsRealtime(0.25f);
        yield return Press(Key.Space);
        yield return new WaitForSecondsRealtime(0.1f);
        float jumpVelocity = rb.linearVelocity.y;
        Check(jumpVelocity > 4f, "Space jumps from the ground (vy=" + jumpVelocity.ToString("F2") + ")");
        bool sawJump = false;
        bool sawFall = false;
        float air = 0f;
        while (air < 0.3f)
        {
            air += Time.deltaTime;
            if (InState("Jump"))
                sawJump = true;
            if (InState("Fall"))
                sawFall = true;
            yield return null;
        }
        float beforeSecond = rb.linearVelocity.y;
        yield return Press(Key.Space);
        float afterSecond = rb.linearVelocity.y;
        Check(afterSecond < 8.5f && afterSecond < beforeSecond + 0.5f, "Jump only works while grounded (no double jump, vy=" + afterSecond.ToString("F2") + ")");
        float fallTimer = 0f;
        while (fallTimer < 1.4f && !(Mathf.Abs(rb.linearVelocity.y) < 0.2f && player.transform.position.y < -4.2f))
        {
            fallTimer += Time.deltaTime;
            if (InState("Jump"))
                sawJump = true;
            if (InState("Fall"))
                sawFall = true;
            yield return null;
        }
        Check(sawJump && sawFall, "Jump and Fall animations play during the jump");
        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator CameraTest()
    {
        yield return Teleport(new Vector2(12f, -4.45f));
        yield return new WaitForSecondsRealtime(0.8f);
        float camFollow = cam.transform.position.x;
        Check(camFollow > 5f && Mathf.Abs(camFollow - 12f) < 2.5f, "Camera follows the player to the right (x=" + camFollow.ToString("F2") + ")");

        yield return Teleport(new Vector2(42.6f, 3.55f));
        yield return new WaitForSecondsRealtime(0.85f);
        float camMax = cam.transform.position.x;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float expected = (movement.cameraMaxX - movement.cameraMinX <= halfWidth * 2f)
            ? (movement.cameraMinX + movement.cameraMaxX) * 0.5f
            : movement.cameraMaxX - halfWidth;
        Check(camMax <= movement.cameraMaxX + 0.01f && Mathf.Abs(camMax - expected) < 1.5f,
            "Camera stops at the right camera bound (x=" + camMax.ToString("F2") + ", expected " + expected.ToString("F2") + ")");
        Check(player.transform.position.y > 3.35f, "Platform E holds the player at height (y=" + player.transform.position.y.ToString("F2") + ")");
    }

    IEnumerator CollectiblesTest()
    {
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.15f);
        int scoreBefore = score.score;
        yield return Teleport(new Vector2(21.2f, -1.48f));
        yield return new WaitForSecondsRealtime(0.35f);
        Check(score.score == scoreBefore + 1, "Collecting an apple adds score (" + scoreBefore + " -> " + score.score + ")");
        Check(GameObject.Find("Day4_Apple_1") == null, "Collected apple disappears");
        Check(AnyLog("Score:") && AnyLog("Collected item"), "Collection and score are logged to console");
        Check(Mathf.Abs(player.transform.position.y + 1.5f) < 0.2f, "Platform A holds the player (y=" + player.transform.position.y.ToString("F2") + ")");
    }

    IEnumerator ShootingTest()
    {
        yield return Teleport(new Vector2(32.6f, -4.45f));
        yield return Hold(Key.A);
        yield return Release(Key.A);
        yield return new WaitForSecondsRealtime(0.1f);

        GameObject enemyGo = GameObject.Find("Day4_Enemy_1");
        enemy target = enemyGo != null ? enemyGo.GetComponent<enemy>() : null;
        Check(target != null && target.CurrentHealth == 3, "Shooting target enemy exists with 3/3 health");
        if (target == null)
            yield break;

        Check(movement.Facing == -1, "Player faces left toward the enemy");
        int damageBefore = score.DamageTakenCount;
        int shootBefore = movement.ShootCount;
        int knockBefore = target.KnockbackCount;
        bool sawBulletLeft = false;
        bool sawKnockback = false;
        bool sawFlash = false;
        bool gotHit = false;
        int firstHitHealth = 3;

        for (int shot = 0; shot < 4 && target != null && !target.IsDead; shot++)
        {
            held.Add(Key.F);
            QueueKeys();
            yield return null;
            held.Remove(Key.F);
            QueueKeys();

            float t = 0f;
            while (t < 0.32f && target != null && !target.IsDead)
            {
                t += Time.deltaTime;
                PlayerBullet bullet = FindFirstObjectByType<PlayerBullet>();
                if (bullet != null)
                {
                    Rigidbody2D bulletBody = bullet.GetComponent<Rigidbody2D>();
                    if (bulletBody != null && bulletBody.linearVelocity.x < -2f)
                        sawBulletLeft = true;
                }
                if (target != null && target.KnockbackCount > knockBefore)
                {
                    Rigidbody2D enemyBody = target.GetComponent<Rigidbody2D>();
                    if (target.IsKnockedBack && enemyBody != null && enemyBody.linearVelocity.x < -0.5f)
                        sawKnockback = true;
                    SpriteRenderer enemySprite = target.GetComponent<SpriteRenderer>();
                    if (enemySprite != null && enemySprite.color.g < 0.8f)
                        sawFlash = true;
                }
                if (target != null && target.CurrentHealth < 3 && !gotHit)
                {
                    gotHit = true;
                    firstHitHealth = target.CurrentHealth;
                }
                yield return null;
            }
        }

        yield return null;
        Check(movement.ShootCount > shootBefore, "F shoots bullets (" + (movement.ShootCount - shootBefore) + ")");
        Check(sawBulletLeft, "Bullets fly in the facing direction (left)");
        Check(gotHit && firstHitHealth == 2, "Bullets damage the enemy (3 -> " + firstHitHealth + ")");
        Check(sawKnockback, "Enemy is knocked back left, away from the bullet");
        Check(sawFlash, "Enemy shows a visible hit reaction (red flash)");
        Check(target == null || target.IsDead, "Enemy is destroyed at 0 health");
        Check(GameObject.Find("Day4_Enemy_1") == null, "Defeated enemy object is removed");
        Check(score.DamageTakenCount == damageBefore, "Player bullets never hurt the player");
        Check(AnyLog("Enemy health:") && AnyLog("Enemy defeated"), "Enemy health and defeat are logged to console");

        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(2.6f);
        int bulletsLeft = FindObjectsByType<PlayerBullet>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        Check(bulletsLeft == 0, "Bullets despawn after lifetime/collision (left " + bulletsLeft + ")");
    }

    IEnumerator LadderTest()
    {
        yield return Teleport(new Vector2(19.6f, -4.3f));
        float wait = 0f;
        while (wait < 0.8f && !movement.IsOnLadder)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        Check(movement.IsOnLadder && movement.LadderAttachCount >= 1, "Ladder zone attaches the player to the ladder");
        Check(Mathf.Abs(rb.gravityScale) < 0.01f, "Gravity is disabled while climbing");

        float yStart = player.transform.position.y;
        bool sawClimb = false;
        yield return Hold(Key.W);
        float climbTimer = 0f;
        while (climbTimer < 0.5f)
        {
            climbTimer += Time.deltaTime;
            if (movement.LastClimbVelocity > 1f)
                sawClimb = true;
            yield return null;
        }
        yield return Release(Key.W);
        Check(sawClimb && player.transform.position.y - yStart > 0.7f, "W climbs up the ladder (dy=" + (player.transform.position.y - yStart).ToString("F2") + ")");
        Check(movement.IsOnLadder, "Player stays attached to the ladder while holding position");

        yield return Press(Key.Space);
        yield return null;
        Check(!movement.IsOnLadder && rb.linearVelocity.y > 5f, "Space jumps off the ladder (vy=" + rb.linearVelocity.y.ToString("F2") + ")");
        yield return new WaitForSecondsRealtime(1.1f);

        yield return Teleport(new Vector2(19.6f, -4.3f));
        wait = 0f;
        while (wait < 0.8f && !movement.IsOnLadder)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        yield return Hold(Key.W);
        yield return new WaitForSecondsRealtime(0.95f);
        yield return Release(Key.W);
        Check(movement.IsOnLadder && player.transform.position.y > -1.6f, "Player can climb to the top of the ladder (y=" + player.transform.position.y.ToString("F2") + ")");
        yield return Hold(Key.D);
        yield return new WaitForSecondsRealtime(0.55f);
        yield return Release(Key.D);
        yield return new WaitForSecondsRealtime(0.5f);
        Check(!movement.IsOnLadder && player.transform.position.x > 20.2f && player.transform.position.y > -1.9f,
            "Player can step off the ladder onto platform A (x=" + player.transform.position.x.ToString("F2") + ", y=" + player.transform.position.y.ToString("F2") + ")");
    }

    IEnumerator BridgeTest()
    {
        GameObject plank = GameObject.Find("Day4_HingeBridge_Plank");
        HingeJoint2D hinge = plank != null ? plank.GetComponent<HingeJoint2D>() : null;
        Rigidbody2D plankBody = plank != null ? plank.GetComponent<Rigidbody2D>() : null;
        Check(plank != null && hinge != null && plankBody != null && hinge.useLimits, "Hinge bridge plank has a Rigidbody2D + limited HingeJoint2D");
        if (plank == null || hinge == null)
            yield break;

        int fallsBefore = score.FallCount;
        yield return Teleport(new Vector2(34.4f, -4.3f));
        yield return new WaitForSecondsRealtime(0.6f);
        float tilt = Mathf.Abs(Mathf.DeltaAngle(0f, plank.transform.eulerAngles.z));
        Vector2 anchorWorld = plank.transform.TransformPoint(hinge.anchor);
        Check(tilt > 0.1f, "Bridge plank swings on its hinge under the player's weight (tilt " + tilt.ToString("F2") + " deg)");
        Check(Vector2.Distance(anchorWorld, new Vector2(35.2f, -5.05f)) < 0.1f, "Bridge plank stays anchored at its hinge pivot");
        Check(player.transform.position.y > -5.2f && score.FallCount == fallsBefore, "Player is supported by the bridge plank over the pit");

        yield return Teleport(new Vector2(32.4f, -4.45f));
        yield return new WaitForSecondsRealtime(0.15f);
        yield return Hold(Key.D);
        yield return new WaitForSecondsRealtime(1.03f);
        yield return Release(Key.D);
        yield return new WaitForSecondsRealtime(0.15f);
        Check(player.transform.position.x > 37.0f && player.transform.position.y > -5.2f && score.FallCount == fallsBefore,
            "Player walks across the hinged bridge over the pit (x=" + player.transform.position.x.ToString("F2") + ")");
        Check(plankBody != null, "Bridge body remains valid");
    }

    IEnumerator BouncyPadTest()
    {
        yield return Teleport(new Vector2(24.5f, -3.0f));
        bool bounced = false;
        float t = 0f;
        while (t < 1.3f && !bounced)
        {
            t += Time.deltaTime;
            yield return null;
            if (player.transform.position.y < -4.0f && rb.linearVelocity.y > 2.5f)
                bounced = true;
        }
        Check(bounced, "Bouncy pad bounces the player upward (vy=" + rb.linearVelocity.y.ToString("F2") + ")");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator FanTest()
    {
        yield return Teleport(new Vector2(40.5f, -4.3f));
        yield return new WaitForSecondsRealtime(0.35f);
        Check(rb.linearVelocity.y > 1.2f && player.transform.position.y > -4.25f,
            "Fan (Area Effector 2D) pushes the player upward (vy=" + rb.linearVelocity.y.ToString("F2") + ")");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator MagnetTests()
    {
        yield return Teleport(new Vector2(32f, 2.53f));
        yield return new WaitForSecondsRealtime(0.35f);
        Check(rb.linearVelocity.y > 0.3f || player.transform.position.y > 2.62f,
            "Pull magnet (Point Effector 2D) pulls the player upward (vy=" + rb.linearVelocity.y.ToString("F2") + ")");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);

        yield return Teleport(new Vector2(46.8f, -3.0f));
        yield return new WaitForSecondsRealtime(0.22f);
        Check(rb.linearVelocity.x < -0.3f, "Push magnet (Point Effector 2D) pushes the player away (vx=" + rb.linearVelocity.x.ToString("F2") + ")");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator WaterTest()
    {
        float wait = 0f;
        while (wait < 1.3f && score.IsInvincible)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        int dmgBefore = score.DamageTakenCount;
        int hpBefore = score.CurrentHealth;
        yield return Teleport(new Vector2(44.5f, -3.5f));
        yield return new WaitForSecondsRealtime(0.45f);
        Check(score.DamageTakenCount == dmgBefore + 1 && score.CurrentHealth == hpBefore - 1,
            "Water hazard damages the player (health " + hpBefore + " -> " + score.CurrentHealth + ")");
        Check(rb.linearVelocity.y > 0.05f || player.transform.position.y > -3.42f,
            "Buoyancy Effector 2D keeps the player afloat (vy=" + rb.linearVelocity.y.ToString("F2") + ", y=" + player.transform.position.y.ToString("F2") + ")");
        Check(AnyLog("Player health:"), "Player health is logged to console");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator MaskTest()
    {
        int scoreBefore = score.score;
        yield return Teleport(new Vector2(44.2f, 3.55f));
        yield return new WaitForSecondsRealtime(0.35f);
        Check(score.score == scoreBefore + 5, "Secret collectible revealed through the Sprite Mask can be collected (+" + (score.score - scoreBefore) + ")");
        Check(GameObject.Find("Day4_Secret_Collectible") == null, "Secret collectible disappears after pickup");
        Check(player.transform.position.y > 3.3f, "Platform E holds the player beside the Sprite Mask (y=" + player.transform.position.y.ToString("F2") + ")");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator HazardTests()
    {
        float wait = 0f;
        while (wait < 1.3f && score.IsInvincible)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        int dmgBefore = score.DamageTakenCount;
        int hpBefore = score.CurrentHealth;
        spike testSpike = null;
        spike[] allSpikes = FindObjectsByType<spike>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (spike foundSpike in allSpikes)
        {
            if (foundSpike.transform.position.x > 20f && foundSpike.transform.position.x < 40f)
                testSpike = foundSpike;
        }
        if (testSpike == null && allSpikes.Length > 0)
            testSpike = allSpikes[0];
        Check(testSpike != null, "A spike hazard exists for the damage test");
        Vector2 spikePosition = testSpike != null ? (Vector2)testSpike.transform.position : new Vector2(27.8f, -4.95f);
        yield return Teleport(new Vector2(spikePosition.x + 0.2f, spikePosition.y + 0.5f));
        bool damaged = false;
        float poll = 0f;
        bool knockedAway = false;
        bool invincible = false;
        while (poll < 1.0f && !damaged)
        {
            poll += Time.deltaTime;
            yield return null;
            if (score.DamageTakenCount > dmgBefore)
            {
                damaged = true;
                knockedAway = score.LastDamageTime > 0f && rb.linearVelocity.x > 0.5f && movement.LastKnockbackVelocity.x > 1f;
                invincible = score.IsInvincible;
            }
        }
        Check(damaged && score.CurrentHealth == hpBefore - 1, "Spikes damage the player (health " + hpBefore + " -> " + score.CurrentHealth + ")");
        Check(knockedAway, "Player is knocked right, away from the spike on the left (vx=" + rb.linearVelocity.x.ToString("F2") + ")");
        Check(invincible, "Player gets temporary invincibility after damage");

        held.Add(Key.A);
        QueueKeys();
        yield return null;
        yield return null;
        bool suppressed = rb.linearVelocity.x > 0.5f && movement.IsKnockedBack;
        held.Remove(Key.A);
        QueueKeys();
        yield return null;
        Check(suppressed, "Player input is suppressed during knockback");

        int dmgNow = score.DamageTakenCount;
        int hpNow = score.CurrentHealth;
        score.TakeDamage(1, (Vector2)player.transform.position + Vector2.right);
        Check(score.DamageTakenCount == dmgNow && score.CurrentHealth == hpNow, "Invincibility blocks further damage");

        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(1.15f);
        Check(!score.IsInvincible, "Invincibility expires after the temporary window");

        int hpPickup = score.CurrentHealth;
        yield return Teleport(new Vector2(23.3f, -1.48f));
        yield return new WaitForSecondsRealtime(0.35f);
        Check(score.CurrentHealth == Mathf.Min(score.maxHealth, hpPickup + 2) && GameObject.Find("Day4_HealthPickup_1") == null,
            "Health pickup restores health and disappears (" + hpPickup + " -> " + score.CurrentHealth + ")");
        Check(AnyLog("Player healed"), "Healing is logged to console");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator EnemyContactTest()
    {
        GameObject enemyGo = GameObject.Find("Day4_Enemy_2");
        Check(enemyGo != null, "Second patrolling enemy exists");
        if (enemyGo == null)
            yield break;
        enemy patroller = enemyGo.GetComponent<enemy>();
        Vector3 epos = patroller.transform.position;
        int dmgBefore = score.DamageTakenCount;
        int hpBefore = score.CurrentHealth;

        yield return Teleport(new Vector2(epos.x - 0.3f, epos.y));
        bool damaged = false;
        float poll = 0f;
        bool knockedLeft = false;
        while (poll < 0.9f && !damaged)
        {
            poll += Time.deltaTime;
            yield return null;
            if (score.DamageTakenCount > dmgBefore)
            {
                damaged = true;
                knockedLeft = rb.linearVelocity.x < -0.5f && movement.LastKnockbackVelocity.x < -1f;
            }
        }
        Check(damaged && score.CurrentHealth == hpBefore - 1, "Moving enemy contact damages the player (health " + hpBefore + " -> " + score.CurrentHealth + ")");
        Check(knockedLeft, "Player is knocked left, away from the enemy on the right (vx=" + rb.linearVelocity.x.ToString("F2") + ")");
        yield return Teleport(new Vector2(10f, -4.45f));
        yield return new WaitForSecondsRealtime(1.2f);
    }

    IEnumerator PitTest()
    {
        float wait = 0f;
        while (wait < 1.3f && score.IsInvincible)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        int fallsBefore = score.FallCount;
        int dmgBefore = score.DamageTakenCount;
        int hpBefore = score.CurrentHealth;
        yield return Teleport(new Vector2(35f, -6.6f));
        yield return new WaitForSecondsRealtime(0.35f);
        Check(score.FallCount == fallsBefore + 1, "Falling into the pit triggers the pit zone");
        Check(score.DamageTakenCount == dmgBefore + 1 && score.CurrentHealth == hpBefore - 1, "Pit fall costs health");
        Check(Mathf.Abs(player.transform.position.x + 13.8f) < 3.5f && player.transform.position.y > -5.5f,
            "Pit fall respawns the player near the spawn point (x=" + player.transform.position.x.ToString("F2") + ", y=" + player.transform.position.y.ToString("F2") + ")");
        Check(AnyLog("pit"), "Pit respawn is logged to console");
        yield return new WaitForSecondsRealtime(0.2f);
        yield return Teleport(new Vector2(10f, -4.45f));
        wait = 0f;
        while (wait < 1.3f && score.IsInvincible)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    IEnumerator GameOverTest()
    {
        yield return Teleport(new Vector2(5f, -4.45f));
        yield return new WaitForSecondsRealtime(0.1f);
        score.TakeDamage(100, (Vector2)player.transform.position + Vector2.right);
        Check(score.CurrentHealth == 0 && score.IsDead, "Health reaching 0 kills the player");
        Check(!movement.enabled && !rb.simulated, "Movement and physics are disabled on Game Over");
        Check(score.IsDead, "Game Over state is raised");
        Check(AnyLog("Game Over"), "Game Over is logged to console");

        float sceneWait = 0f;
        while (SceneManager.GetActiveScene().name != "GameOver" && sceneWait < 5f)
        {
            sceneWait += Time.unscaledDeltaTime;
            yield return null;
        }

        Check(SceneManager.GetActiveScene().name == "GameOver", "Game Over scene loads after the player dies");
        GameOverScreen screen = FindFirstObjectByType<GameOverScreen>();
        Check(screen != null, "Game Over scene contains the restart screen");

        yield return new WaitForSecondsRealtime(0.3f);
        yield return Press(Key.R);

        float restartWait = 0f;
        while (SceneManager.GetActiveScene().name == "GameOver" && restartWait < 5f)
        {
            restartWait += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.5f);
        Check(SceneManager.GetActiveScene().name == "test 2d", "R on the Game Over scene restarts the gameplay scene");
        Check(GameObject.FindGameObjectWithTag("Player") != null, "Player is back after restart");
    }

    void Finish()
    {
        ReleaseAll();
        report.AppendLine("Unity errors during test: " + errorCount + "; warnings: " + warningCount);
        report.AppendLine("=== RESULT: " + (failures == 0 ? "ALL RUNTIME CHECKS PASSED" : failures + " FAILURE(S)") + " ===");
        string text = report.ToString();
        Debug.Log(text);
        try
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Day4PlayTestResult.txt"));
            File.WriteAllText(path, text);
        }
        catch (Exception exception)
        {
            Debug.LogError("Could not write Day4 play test result: " + exception.Message);
        }
#if UNITY_EDITOR
        EditorApplication.Exit(failures == 0 ? 0 : 1);
#else
        Application.Quit(failures == 0 ? 0 : 1);
#endif
    }
}
