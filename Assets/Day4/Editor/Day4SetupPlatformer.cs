using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class Day4SetupPlatformer
{
    const string ScenePath = "Assets/Scenes/test 2d.unity";
    const string Day4Dir = "Assets/Day4";
    const string Cainos = "Assets/assets/Cainos/Pixel Art Platformer - Village Props";
    const string Pixel = "Assets/assets/Pixel Adventure 1/Assets";

    static readonly StringBuilder log = new StringBuilder();

    static void Log(string message)
    {
        log.AppendLine(message);
        Debug.Log(message);
    }

    public static void Run()
    {
        EnsureFolder("Assets", "Day4");
        EnsureFolder(Day4Dir, "Materials");
        EnsureFolder(Day4Dir, "Tiles");
        EnsureFolder(Day4Dir, "Prefabs");

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Cleanup();

        GameObject root = new GameObject("Day4 Root");

        FixExistingObjects(root.transform);
        BuildGroundAndPlatforms(root.transform);
        BuildWater(root.transform);
        BuildLadder(root.transform);
        BuildBridgeAndPit(root.transform);
        BuildFanAndMagnets(root.transform);
        BuildBouncyPad(root.transform);
        BuildPickupsAndMask(root.transform);
        BuildEnemies(root.transform);
        BuildBulletPrefabAndPlayer(root.transform);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string reportPath = System.Environment.GetEnvironmentVariable("DAY4_REPORT");
        if (string.IsNullOrEmpty(reportPath))
            reportPath = Path.Combine(Path.GetTempPath(), "day4_setup_platformer.txt");
        File.WriteAllText(reportPath, log.ToString());
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }

    static void Cleanup()
    {
        string[] names = { "Day4 Root", "Day4 Ground", "Day4 Platforms", "Day4 Water" };
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            if (t != null && names.Contains(t.name))
                Object.DestroyImmediate(t.gameObject);
        }
    }

    static GameObject FindByName(string name)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            if (t.name == name)
                return t.gameObject;
        }
        return null;
    }

    static Sprite LoadSprite(string path, float ppu)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }
        if (sprite == null)
            Log("WARNING: sprite not found " + path);
        return sprite;
    }

    static SpriteRenderer MakeVisual(string name, Transform parent, Vector3 worldPosition, Sprite sprite, Color color, string sortingLayer, int order, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = worldPosition;
        go.transform.localScale = scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    static void FixExistingObjects(Transform root)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int removed = 0;
        foreach (Transform t in all)
        {
            if (t == null)
                continue;
            spike[] spikes = t.GetComponents<spike>();
            for (int i = 1; i < spikes.Length; i++)
            {
                Object.DestroyImmediate(spikes[i]);
                removed++;
            }
        }
        Log("Removed duplicate spike components: " + removed);

        int removedColliders = 0;
        foreach (Transform t in all)
        {
            if (t == null)
                continue;
            enemy enemyComponent = t.GetComponent<enemy>();
            if (enemyComponent == null)
                continue;
            Collider2D[] enemyColliders = t.GetComponents<Collider2D>();
            for (int i = 1; i < enemyColliders.Length; i++)
            {
                Object.DestroyImmediate(enemyColliders[i]);
                removedColliders++;
            }
        }
        Log("Removed duplicate enemy colliders: " + removedColliders);

        GameObject rightWall = FindByName("Right Wall");
        if (rightWall != null)
        {
            rightWall.transform.position = new Vector3(48.6f, 2f, 0f);
            BoxCollider2D box = rightWall.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = new Vector2(0.3f, 40f);
                box.offset = Vector2.zero;
            }
            EditorUtility.SetDirty(rightWall);
        }

        GameObject existingEnemy = FindByName("Enemy - Mask Dude");
        if (existingEnemy != null)
        {
            Transform a = new GameObject("Patrol_Mud_A").transform;
            a.SetParent(root, false);
            a.position = new Vector3(7.0f, 2.5f, 0f);
            Transform b = new GameObject("Patrol_Mud_B").transform;
            b.SetParent(root, false);
            b.position = new Vector3(9.5f, 2.5f, 0f);
            ConfigureEnemy(existingEnemy, a, b, 1.4f, 4.2f, 2.4f);
        }
    }

    static void ConfigureEnemy(GameObject go, Transform a, Transform b, float speed, float chaseRange, float chaseSpeed)
    {
        enemy e = go.GetComponent<enemy>();
        if (e == null)
            return;
        e.speed = speed;
        e.chaseRange = chaseRange;
        e.chaseSpeed = chaseSpeed;
        e.pointA = a;
        e.pointB = b;
        e.currentTarget = a;
        e.maxHealth = 3;
        e.knockbackForce = 7f;
        e.knockbackTime = 0.22f;
        e.hurtFlashTime = 0.15f;
        e.contactDamage = 1;
        EditorUtility.SetDirty(e);
    }

    static void BuildGroundAndPlatforms(Transform root)
    {
        GameObject grid = FindByName("Grid");
        GameObject oldGround = FindByName("Tilemap");
        TilemapRenderer oldRenderer = oldGround.GetComponent<TilemapRenderer>();
        TilemapRenderer oldGridRenderer = oldGround.GetComponent<Tilemap>() != null ? oldGround.GetComponent<TilemapRenderer>() : null;
        string sortingLayer = oldRenderer != null ? oldRenderer.sortingLayerName : "Default";
        int sortingOrder = oldRenderer != null ? oldRenderer.sortingOrder : 0;

        string grassPath = Cainos + "/Tileset Palette/TP Ground/TX Tileset Ground_1.asset";
        string dirtPath = Cainos + "/Tileset Palette/TP Ground/TX Tileset Ground_25.asset";
        TileBase grass = AssetDatabase.LoadAssetAtPath<TileBase>(grassPath);
        TileBase dirt = AssetDatabase.LoadAssetAtPath<TileBase>(dirtPath);
        if (grass == null || dirt == null)
        {
            Log("ERROR: could not load ground tiles");
            return;
        }

        GameObject groundGo = new GameObject("Day4 Ground");
        groundGo.transform.SetParent(grid.transform, false);
        Tilemap ground = groundGo.AddComponent<Tilemap>();
        TilemapRenderer groundRenderer = groundGo.AddComponent<TilemapRenderer>();
        groundRenderer.sortingLayerName = sortingLayer;
        groundRenderer.sortingOrder = sortingOrder;
        TilemapCollider2D groundCollider = groundGo.AddComponent<TilemapCollider2D>();

        for (int x = 18; x <= 47; x++)
        {
            for (int y = -10; y <= -6; y++)
            {
                bool pit = x >= 33 && x <= 36;
                if (pit)
                    continue;
                ground.SetTile(new Vector3Int(x, y, 0), y == -6 ? grass : dirt);
            }
        }

        GameObject platformsGo = new GameObject("Day4 Platforms");
        platformsGo.transform.SetParent(grid.transform, false);
        Tilemap platforms = platformsGo.AddComponent<Tilemap>();
        TilemapRenderer platformRenderer = platformsGo.AddComponent<TilemapRenderer>();
        platformRenderer.sortingLayerName = sortingLayer;
        platformRenderer.sortingOrder = sortingOrder;
        platformsGo.AddComponent<TilemapCollider2D>();

        int[][] defs =
        {
            new[] { 20, 23, -3 },
            new[] { 25, 28, -1 },
            new[] { 30, 33, 1 },
            new[] { 35, 38, 0 },
            new[] { 42, 45, 2 }
        };
        foreach (int[] def in defs)
        {
            for (int x = def[0]; x <= def[1]; x++)
            {
                platforms.SetTile(new Vector3Int(x, def[2], 0), grass);
                platforms.SetTile(new Vector3Int(x, def[2] - 1, 0), dirt);
            }
        }

        Log("Ground + 5 platforms built (tilemap " + groundGo.name + ", sorting layer " + sortingLayer + ")");
    }

    static void BuildWater(Transform root)
    {
        GameObject grid = FindByName("Grid");
        GameObject oldGround = FindByName("Tilemap");
        TilemapRenderer oldRenderer = oldGround.GetComponent<TilemapRenderer>();

        string dirtPath = Cainos + "/Tileset Palette/TP Ground/TX Tileset Ground_25.asset";
        UnityEngine.Tilemaps.Tile dirtTileAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(dirtPath);
        string waterTilePath = Day4Dir + "/Tiles/Tile_Water.asset";
        Tile waterTile = AssetDatabase.LoadAssetAtPath<Tile>(waterTilePath);
        if (waterTile == null)
        {
            waterTile = ScriptableObject.CreateInstance<Tile>();
            waterTile.sprite = dirtTileAsset != null ? dirtTileAsset.sprite : null;
            waterTile.color = new Color(0.22f, 0.58f, 0.95f, 0.72f);
            waterTile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(waterTile, waterTilePath);
        }

        GameObject waterGo = new GameObject("Day4 Water");
        waterGo.transform.SetParent(grid.transform, false);
        Tilemap water = waterGo.AddComponent<Tilemap>();
        TilemapRenderer renderer = waterGo.AddComponent<TilemapRenderer>();
        renderer.sortingLayerName = oldRenderer != null ? oldRenderer.sortingLayerName : "Default";
        renderer.sortingOrder = (oldRenderer != null ? oldRenderer.sortingOrder : 0) + 1;

        for (int y = -5; y <= -3; y++)
        {
            for (int x = 43; x <= 45; x++)
                water.SetTile(new Vector3Int(x, y, 0), waterTile);
        }

        GameObject pool = new GameObject("Day4_Water_Pool");
        pool.transform.SetParent(root, false);
        pool.transform.position = new Vector3(44.5f, -3.5f, 0f);
        BoxCollider2D box = pool.AddComponent<BoxCollider2D>();
        box.size = new Vector2(3f, 3f);
        box.isTrigger = true;
        box.usedByEffector = true;
        BuoyancyEffector2D buoyancy = pool.AddComponent<BuoyancyEffector2D>();
        buoyancy.density = 1.5f;
        buoyancy.linearDamping = 4f;
        buoyancy.angularDamping = 1f;
        buoyancy.flowMagnitude = 0f;
        buoyancy.surfaceLevel = 0f;
        HazardZone hazard = pool.AddComponent<HazardZone>();
        hazard.damage = 1;
        hazard.interval = 1f;

        Log("Water pool built (BuoyancyEffector2D + HazardZone)");
    }

    static void BuildLadder(Transform root)
    {
        string prefabPath = Cainos + "/Prefab/PF Village Props - Ladder 01.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            GameObject ladder = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            ladder.name = "Day4_Ladder_Visual";
            ladder.transform.SetParent(root, true);
            ladder.transform.position = new Vector3(19.55f, -3.4f, 0f);
            foreach (Collider2D col in ladder.GetComponentsInChildren<Collider2D>(true))
                Object.DestroyImmediate(col);
            foreach (Rigidbody2D rb in ladder.GetComponentsInChildren<Rigidbody2D>(true))
                Object.DestroyImmediate(rb);
            foreach (SpriteRenderer sr in ladder.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "Props";
                sr.sortingOrder = 5;
            }
            Log("Ladder visual instantiated from " + prefabPath);
        }
        else
        {
            Log("WARNING: ladder prefab not found, using tile visual");
        }

        GameObject zone = new GameObject("Day4_Ladder_Zone");
        zone.transform.SetParent(root, false);
        zone.transform.position = new Vector3(19.6f, -3.15f, 0f);
        BoxCollider2D box = zone.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.9f, 3.7f);
        box.isTrigger = true;
        zone.AddComponent<LadderZone>();
        Log("Ladder zone built");
    }

    static void BuildBridgeAndPit(Transform root)
    {
        Sprite plankSprite = LoadSprite(Pixel + "/Traps/Platforms/Brown On (32x8).png", 32f);
        PhysicsMaterial2D plankMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Day4Dir + "/Materials/Plank.physicsMaterial2D");
        if (plankMaterial == null)
        {
            plankMaterial = new PhysicsMaterial2D("Plank");
            plankMaterial.friction = 0.8f;
            plankMaterial.bounciness = 0f;
            AssetDatabase.CreateAsset(plankMaterial, Day4Dir + "/Materials/Plank.physicsMaterial2D");
        }

        GameObject plank = new GameObject("Day4_HingeBridge_Plank");
        plank.transform.SetParent(root, false);
        plank.transform.position = new Vector3(35.2f, -5.05f, 0f);
        Rigidbody2D body = plank.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0.2f;
        body.mass = 3f;
        body.linearDamping = 1.5f;
        body.angularDamping = 3f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D box = plank.AddComponent<BoxCollider2D>();
        box.size = new Vector2(4.4f, 0.3f);
        box.sharedMaterial = plankMaterial;
        HingeJoint2D hinge = plank.AddComponent<HingeJoint2D>();
        hinge.autoConfigureConnectedAnchor = false;
        hinge.connectedBody = null;
        hinge.anchor = new Vector2(0f, 0f);
        hinge.connectedAnchor = new Vector2(35.2f, -5.05f);
        hinge.useLimits = true;
        JointAngleLimits2D limits = new JointAngleLimits2D();
        limits.min = -6f;
        limits.max = 6f;
        hinge.limits = limits;
        MakeVisual("PlankVisual", plank.transform, new Vector3(35.2f, -5.05f, 0f), plankSprite, new Color(0.9f, 0.75f, 0.55f, 1f), "Props", 4, new Vector3(4.6f, 1.3f, 1f));

        GameObject pit = new GameObject("Day4_PitZone");
        pit.transform.SetParent(root, false);
        pit.transform.position = new Vector3(35f, -8.8f, 0f);
        BoxCollider2D pitBox = pit.AddComponent<BoxCollider2D>();
        pitBox.size = new Vector2(4f, 6.4f);
        pitBox.isTrigger = true;
        pit.AddComponent<PitZone>();

        Log("Hinge bridge + pit zone built");
    }

    static void BuildFanAndMagnets(Transform root)
    {
        GameObject fan = new GameObject("Day4_Fan_Up");
        fan.transform.SetParent(root, false);
        fan.transform.position = new Vector3(40.5f, -0.75f, 0f);
        BoxCollider2D fanBox = fan.AddComponent<BoxCollider2D>();
        fanBox.size = new Vector2(3f, 8.5f);
        fanBox.isTrigger = true;
        fanBox.usedByEffector = true;
        AreaEffector2D area = fan.AddComponent<AreaEffector2D>();
        area.forceAngle = 90f;
        area.forceMagnitude = 17f;
        area.forceVariation = 0f;
        area.linearDamping = 0f;
        area.angularDamping = 0f;
        Sprite fanSprite = LoadSprite(Pixel + "/Traps/Fan/On (24x8).png", 32f);
        MakeVisual("FanBase", fan.transform, new Vector3(40.5f, -4.7f, 0f), fanSprite, Color.white, "Props", 5, new Vector3(2f, 2f, 1f));
        MakeVisual("FanWind", fan.transform, new Vector3(40.5f, 0.5f, 0f), fanSprite, new Color(1f, 1f, 1f, 0.22f), "Props", 6, new Vector3(2f, 22f, 1f));

        Sprite ballSprite = LoadSprite(Pixel + "/Traps/Spiked Ball/Spiked Ball.png", 32f);

        GameObject pull = new GameObject("Day4_Magnet_Pull");
        pull.transform.SetParent(root, false);
        pull.transform.position = new Vector3(32f, 4f, 0f);
        CircleCollider2D pullCircle = pull.AddComponent<CircleCollider2D>();
        pullCircle.radius = 1.8f;
        pullCircle.isTrigger = true;
        pullCircle.usedByEffector = true;
        PointEffector2D pullEffector = pull.AddComponent<PointEffector2D>();
        pullEffector.forceMagnitude = -16f;
        pullEffector.forceVariation = 0f;
        pullEffector.distanceScale = 1f;
        pullEffector.forceMode = EffectorForceMode2D.Constant;
        pullEffector.linearDamping = 0f;
        pullEffector.angularDamping = 0f;
        MakeVisual("MagnetPullVisual", pull.transform, new Vector3(32f, 4f, 0f), ballSprite, new Color(0.4f, 0.65f, 1f, 1f), "Props", 6, new Vector3(1.4f, 1.4f, 1f));

        GameObject push = new GameObject("Day4_Magnet_Push");
        push.transform.SetParent(root, false);
        push.transform.position = new Vector3(47.4f, -2.2f, 0f);
        CircleCollider2D pushCircle = push.AddComponent<CircleCollider2D>();
        pushCircle.radius = 2f;
        pushCircle.isTrigger = true;
        pushCircle.usedByEffector = true;
        PointEffector2D pushEffector = push.AddComponent<PointEffector2D>();
        pushEffector.forceMagnitude = 14f;
        pushEffector.forceVariation = 0f;
        pushEffector.distanceScale = 1f;
        pushEffector.forceMode = EffectorForceMode2D.Constant;
        pushEffector.linearDamping = 0f;
        pushEffector.angularDamping = 0f;
        MakeVisual("MagnetPushVisual", push.transform, new Vector3(47.4f, -2.2f, 0f), ballSprite, new Color(1f, 0.45f, 0.35f, 1f), "Props", 6, new Vector3(1.2f, 1.2f, 1f));

        Log("Fan (AreaEffector2D) + pull/push magnets (PointEffector2D) built");
    }

    static void BuildBouncyPad(Transform root)
    {
        PhysicsMaterial2D bouncy = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Day4Dir + "/Materials/Bouncy.physicsMaterial2D");
        if (bouncy == null)
        {
            bouncy = new PhysicsMaterial2D("Bouncy");
            bouncy.bounciness = 0.9f;
            bouncy.friction = 0.2f;
            bouncy.bounceCombine = PhysicsMaterialCombine2D.Maximum;
            bouncy.frictionCombine = PhysicsMaterialCombine2D.Minimum;
            AssetDatabase.CreateAsset(bouncy, Day4Dir + "/Materials/Bouncy.physicsMaterial2D");
        }

        GameObject pad = new GameObject("Day4_Bouncy_Pad");
        pad.transform.SetParent(root, false);
        pad.transform.position = new Vector3(24.5f, -4.96f, 0f);
        BoxCollider2D box = pad.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.4f, 0.3f);
        box.sharedMaterial = bouncy;
        Sprite ballSprite = LoadSprite(Pixel + "/Traps/Spiked Ball/Spiked Ball.png", 32f);
        MakeVisual("BouncyPadVisual", pad.transform, new Vector3(24.5f, -4.78f, 0f), ballSprite, new Color(0.45f, 1f, 0.55f, 1f), "Props", 5, new Vector3(1.3f, 1.3f, 1f));
        Log("Bouncy pad built (Physics Material 2D bounciness 0.9)");
    }

    static void BuildPickupsAndMask(Transform root)
    {
        GameObject existingApple = FindByName("PF Village Props - Apple 01");
        Vector3[] applePositions =
        {
            new Vector3(21.2f, -1.3f, 0f), new Vector3(26.5f, 0.85f, 0f), new Vector3(31.5f, 2.85f, 0f),
            new Vector3(37f, 1.85f, 0f), new Vector3(43.3f, 3.85f, 0f)
        };
        for (int i = 0; i < applePositions.Length; i++)
        {
            if (existingApple == null)
            {
                Log("WARNING: existing apple not found");
                break;
            }
            GameObject apple = Object.Instantiate(existingApple);
            apple.name = "Day4_Apple_" + (i + 1);
            apple.transform.SetParent(root, true);
            apple.transform.position = applePositions[i];
            collect c = apple.GetComponent<collect>();
            if (c != null)
                c.points = 1;
        }

        Sprite melon = LoadSprite(Pixel + "/Items/Fruits/Melon.png", 32f);
        Vector3[] healthPositions = { new Vector3(23.3f, -1.3f, 0f), new Vector3(38f, 1.9f, 0f) };
        for (int i = 0; i < healthPositions.Length; i++)
        {
            GameObject pickup = new GameObject("Day4_HealthPickup_" + (i + 1));
            pickup.transform.SetParent(root, false);
            pickup.transform.position = healthPositions[i];
            SpriteRenderer sr = pickup.AddComponent<SpriteRenderer>();
            sr.sprite = melon;
            sr.color = new Color(0.75f, 1f, 0.75f, 1f);
            sr.sortingLayerName = "Props";
            sr.sortingOrder = 6;
            pickup.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            CircleCollider2D circle = pickup.AddComponent<CircleCollider2D>();
            circle.radius = 0.35f;
            circle.isTrigger = true;
            HealthPickup hp = pickup.AddComponent<HealthPickup>();
            hp.healAmount = 2;
        }

        GameObject maskGo = new GameObject("Day4_SpriteMask");
        maskGo.transform.SetParent(root, false);
        maskGo.transform.position = new Vector3(44.2f, 4.2f, 0f);
        maskGo.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
        SpriteMask mask = maskGo.AddComponent<SpriteMask>();
        mask.sprite = melon;
        mask.alphaCutoff = 0.15f;
        mask.sortingLayerName = "Props";
        mask.sortingOrder = 15;

        Sprite block = LoadSprite(Pixel + "/Traps/Blocks/Idle.png", 32f);
        GameObject cover = new GameObject("Day4_MaskCover");
        cover.transform.SetParent(root, false);
        cover.transform.position = new Vector3(44.2f, 4.2f, 0f);
        cover.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
        SpriteRenderer coverRenderer = cover.AddComponent<SpriteRenderer>();
        coverRenderer.sprite = block;
        coverRenderer.color = new Color(0.04f, 0.04f, 0.08f, 0.97f);
        coverRenderer.sortingLayerName = "Props";
        coverRenderer.sortingOrder = 20;
        coverRenderer.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;

        GameObject secret = new GameObject("Day4_Secret_Collectible");
        secret.transform.SetParent(root, false);
        secret.transform.position = new Vector3(44.2f, 4.2f, 0f);
        SpriteRenderer secretRenderer = secret.AddComponent<SpriteRenderer>();
        secretRenderer.sprite = LoadSprite(Pixel + "/Items/Fruits/Bananas.png", 32f);
        secretRenderer.sortingLayerName = "Props";
        secretRenderer.sortingOrder = 16;
        secretRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        secret.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
        CircleCollider2D secretCircle = secret.AddComponent<CircleCollider2D>();
        secretCircle.radius = 0.4f;
        secretCircle.isTrigger = true;
        collect secretCollect = secret.AddComponent<collect>();
        secretCollect.points = 5;

        Log("Pickups, health pickups and Sprite Mask secret built");
    }

    static void BuildEnemies(Transform root)
    {
        GameObject existingEnemy = FindByName("Enemy - Mask Dude");
        if (existingEnemy == null)
        {
            Log("ERROR: existing enemy not found");
            return;
        }

        Vector3[] positions = { new Vector3(29.5f, -4.46f, 0f), new Vector3(36f, 1.55f, 0f) };
        Vector3[] patrolA = { new Vector3(28f, -4.46f, 0f), new Vector3(35.7f, 1.55f, 0f) };
        Vector3[] patrolB = { new Vector3(31.4f, -4.46f, 0f), new Vector3(38.3f, 1.55f, 0f) };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject clone = Object.Instantiate(existingEnemy);
            clone.name = "Day4_Enemy_" + (i + 1);
            clone.transform.SetParent(root, true);
            clone.transform.position = positions[i];
            Transform a = new GameObject("Patrol_" + (i + 1) + "_A").transform;
            a.SetParent(root, false);
            a.position = patrolA[i];
            Transform b = new GameObject("Patrol_" + (i + 1) + "_B").transform;
            b.SetParent(root, false);
            b.position = patrolB[i];
            ConfigureEnemy(clone, a, b, 1.3f, 4f, 2.4f);
        }

        GameObject spikeVisual = FindByName("PF Village Props - Spike");
        if (spikeVisual != null)
        {
            Sprite spikeSprite = spikeVisual.GetComponent<SpriteRenderer>().sprite;
            float[] spikeX = { 38.5f, 27.8f };
            for (int i = 0; i < spikeX.Length; i++)
            {
                GameObject sp = new GameObject("Day4_Spike_" + (i + 1));
                sp.transform.SetParent(root, false);
                sp.transform.position = new Vector3(spikeX[i], -4.95f, 0f);
                SpriteRenderer sr = sp.AddComponent<SpriteRenderer>();
                sr.sprite = spikeSprite;
                sr.sortingLayerName = "Props";
                sr.sortingOrder = 5;
                BoxCollider2D box = sp.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.9f, 0.31f);
                box.offset = new Vector2(0f, 0.17f);
                spike s = sp.AddComponent<spike>();
                s.damage = 1;
            }
        }
        Log("Enemies + 2 extra spikes built");
    }

    static void BuildBulletPrefabAndPlayer(Transform root)
    {
        string bulletPath = Day4Dir + "/Prefabs/PlayerBullet.prefab";
        Sprite collected = LoadSprite(Pixel + "/Items/Fruits/Collected.png", 32f);

        GameObject bulletGo = new GameObject("PlayerBullet");
        SpriteRenderer bulletRenderer = bulletGo.AddComponent<SpriteRenderer>();
        bulletRenderer.sprite = collected;
        bulletRenderer.color = new Color(1f, 0.9f, 0.25f, 1f);
        bulletRenderer.sortingLayerName = "Props";
        bulletRenderer.sortingOrder = 8;
        bulletGo.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
        Rigidbody2D bulletBody = bulletGo.AddComponent<Rigidbody2D>();
        bulletBody.bodyType = RigidbodyType2D.Dynamic;
        bulletBody.gravityScale = 0f;
        bulletBody.mass = 0.05f;
        bulletBody.freezeRotation = true;
        bulletBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        bulletBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        CircleCollider2D bulletCollider = bulletGo.AddComponent<CircleCollider2D>();
        bulletCollider.radius = 0.25f;
        bulletCollider.isTrigger = true;
        PlayerBullet playerBullet = bulletGo.AddComponent<PlayerBullet>();
        playerBullet.lifeTime = 2.5f;
        playerBullet.damage = 1;

        GameObject bulletPrefab = PrefabUtility.SaveAsPrefabAsset(bulletGo, bulletPath);
        Object.DestroyImmediate(bulletGo);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        movement.bulletPrefab = bulletPrefab;
        movement.minX = -17f;
        movement.maxX = 48.2f;
        movement.cameraMinX = -17.2f;
        movement.cameraMaxX = 48.6f;
        movement.climbSpeed = 3.5f;
        movement.bulletSpeed = 15f;
        movement.fireRate = 0.25f;
        movement.cameraOffset = new Vector2(0f, 0.6f);
        EditorUtility.SetDirty(movement);

        Transform spawn = new GameObject("PlayerSpawn").transform;
        spawn.SetParent(root, false);
        spawn.position = new Vector3(-13.8f, -4.46f, 0f);

        PlayerScore score = player.GetComponent<PlayerScore>();
        score.maxHealth = 5;
        score.lives = 5;
        score.invincibilityTime = 1f;
        score.knockbackForce = 8f;
        score.knockbackUp = 4.5f;
        score.knockbackLockTime = 0.22f;
        score.movement = movement;
        score.body = player.GetComponent<Rigidbody2D>();
        score.spriteRenderer = player.GetComponent<SpriteRenderer>();
        score.spawnPoint = spawn;
        EditorUtility.SetDirty(score);

        Log("Bullet prefab + player config built");
    }
}
