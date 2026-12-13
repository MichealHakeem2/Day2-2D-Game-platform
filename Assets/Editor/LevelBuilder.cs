using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Extends the existing level with Cainos ground/platform art.
// Only the playable character and the enemy come from Pixel Adventure 1.
public static class LevelBuilder
{
    const string ScenePath = "Assets/test 2d.unity";
    const string TileDir = "Assets/assets/Cainos/Pixel Art Platformer - Village Props/Tileset Palette/TP Ground";
    const string PropDir = "Assets/assets/Cainos/Pixel Art Platformer - Village Props/Prefab";
    const string MaskDudePath = "Assets/assets/Pixel Adventure 1/Assets/Main Characters/Mask Dude/Idle (32x32).png";
    const string NinjaFrogPath = "Assets/assets/Pixel Adventure 1/Assets/Main Characters/Ninja Frog/Idle (32x32).png";

    const float GroundTop = -4.965f;

    [MenuItem("Tools/Build Level Extension")]
    public static void Build()
    {
        EnsureSortingLayers();
        EnsureCharacterImport();

        var slick = EnsureMaterial("Slippery", 0.05f, 0f);
        var rough = EnsureMaterial("Rough", 1f, 0f);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var grid = GameObject.Find("Grid");
        if (grid == null)
        {
            Debug.LogError("[LevelBuilder] Grid was not found.");
            return;
        }

        var staleRoots = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t != null && t.parent == null && t.name == "Level Extension")
            .Select(t => t.gameObject)
            .ToArray();
        foreach (var stale in staleRoots) Object.DestroyImmediate(stale);

        string[] staleGround = { "Extended Ground", "Ice Platform", "Mud Platform" };
        for (int i = grid.transform.childCount - 1; i >= 0; i--)
        {
            var child = grid.transform.GetChild(i);
            if (staleGround.Contains(child.name))
                Object.DestroyImmediate(child.gameObject);
        }

        // Keep the original Layer Lab character in the scene but inactive so the
        // Pixel Adventure character is the only one receiving input.
        var man = GameObject.Find("Man_07");
        if (man != null) man.SetActive(false);

        var root = new GameObject("Level Extension");
        root.transform.position = Vector3.zero;

        var grass = AssetDatabase.LoadAssetAtPath<Tile>($"{TileDir}/TX Tileset Ground_1.asset");
        var dirt = AssetDatabase.LoadAssetAtPath<Tile>($"{TileDir}/TX Tileset Ground_25.asset");
        if (grass == null || dirt == null)
        {
            Debug.LogError("[LevelBuilder] Cainos tile assets not found.");
            return;
        }

        // ---------------------------------------------------------------- ground
        var baseRenderer = grid.transform.Find("Tilemap")?.GetComponent<TilemapRenderer>();
        var rendererMaterial = baseRenderer != null ? baseRenderer.sharedMaterial : null;

        // Plain Cainos tiles everywhere; the two special ledges differ only by the
        // Physics Material 2D on their collider.
        CreatePlatform(grid, "Extended Ground", new[]
        {
            new PlatformSpec(-11, -8, -3, false),
            new PlatformSpec(-3, -1, -1, false),
            new PlatformSpec(1, 4, 0, false),
        }, grass, dirt, null, rendererMaterial);

        CreatePlatform(grid, "Ice Platform", new[]
        {
            new PlatformSpec(-7, -5, -2, false),
        }, grass, dirt, slick, rendererMaterial);

        CreatePlatform(grid, "Mud Platform", new[]
        {
            new PlatformSpec(6, 10, 1, true),
        }, grass, dirt, rough, rendererMaterial);

        // -------------------------------------------------------------- obstacles
        var spike1 = InstantiateProp("PF Village Props - Spike", root.transform, "Props");
        PlaceOnSurface(spike1, -8.6f, -2f);
        AddSolidBox(spike1, 0.9f);

        var spike2 = InstantiateProp("PF Village Props - Spike", root.transform, "Props");
        PlaceOnSurface(spike2, 2.6f, 1f);
        AddSolidBox(spike2, 0.9f);

        // ------------------------------------------------------------- collectibles
        var apple1 = InstantiateProp("PF Village Props - Apple 01", root.transform, "Props");
        MakeCollectible(apple1, new Vector3(-2.2f, 0.7f, 0f));

        var apple2 = InstantiateProp("PF Village Props - Apple 01", root.transform, "Props");
        MakeCollectible(apple2, new Vector3(6.9f, 2.6f, 0f));

        // ------------------------------------------------------------- decoration
        var sign = InstantiateProp("PF Village Props - Sign 01", root.transform, "Props");
        PlaceOnSurface(sign, -12.8f, GroundTop);

        var endStone = InstantiateProp("PF Village Props - Stone of Recall", root.transform, "Props");
        PlaceOnSurface(endStone, 9.6f, 2f);
        endStone.transform.localScale = new Vector3(2f, 2f, 1f);

        // ----------------------------------------------------------------- player
        var player = new GameObject("Pixel Player");
        player.transform.SetParent(root.transform, true);
        player.transform.position = new Vector3(-11.35f, -4.46f, 0f);

        var psr = player.AddComponent<SpriteRenderer>();
        psr.sprite = LoadFirstFrame(NinjaFrogPath);
        psr.sortingLayerName = "Player";
        psr.sortingOrder = 0;

        var prb = player.AddComponent<Rigidbody2D>();
        prb.gravityScale = 1f;
        prb.freezeRotation = true;
        prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var pcol = player.AddComponent<BoxCollider2D>();
        pcol.size = new Vector2(0.55f, 0.82f);
        pcol.offset = new Vector2(0f, -0.09f);

        var pm = player.AddComponent<PlayerMovement>();
        pm.speed = 5f;
        pm.jumpForce = 10f;
        pm.health = 100f;

        // ------------------------------------------------------------------ enemy
        var enemy = new GameObject("Enemy - Mask Dude");
        enemy.transform.SetParent(root.transform, true);
        enemy.transform.position = new Vector3(8.3f, 2.5f, 0f);

        var esr = enemy.AddComponent<SpriteRenderer>();
        esr.sprite = LoadFirstFrame(MaskDudePath);
        esr.sortingLayerName = "Player";
        esr.sortingOrder = 0;
        esr.flipX = true;

        var ecol = enemy.AddComponent<BoxCollider2D>();
        ecol.size = new Vector2(0.5f, 0.72f);
        ecol.offset = new Vector2(0f, -0.14f);

        // ------------------------------------------------------------------- walls
        // Invisible colliders at the edges of the visible area keep the player
        // inside the room. The inner faces line up with the camera view (x -13.6 / 13.4).
        CreateWall(root.transform, "Left Wall", -13.75f, -2.3f, 15f);
        CreateWall(root.transform, "Right Wall", 13.55f, -2.3f, 15f);

        // ------------------------------------------------------------------- save
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[LevelBuilder] Level extension built and saved.");
        Verify();
    }

    // ------------------------------------------------------------------ helpers

    static void EnsureSortingLayers()
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
        if (asset == null)
        {
            Debug.LogError("[LevelBuilder] TagManager.asset not found.");
            return;
        }

        var so = new SerializedObject(asset);
        var layers = so.FindProperty("m_SortingLayers");
        if (layers == null) return;

        bool Has(string n)
        {
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == n)
                    return true;
            return false;
        }

        void Add(string n, int id)
        {
            if (Has(n)) return;
            layers.arraySize++;
            var e = layers.GetArrayElementAtIndex(layers.arraySize - 1);
            e.FindPropertyRelative("name").stringValue = n;
            e.FindPropertyRelative("uniqueID").intValue = id;
            e.FindPropertyRelative("locked").boolValue = false;
        }

        Add("Ground", 101);
        Add("Props", 102);
        Add("Player", 103);

        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    static void EnsureCharacterImport()
    {
        foreach (var path in new[] { MaskDudePath, NinjaFrogPath })
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning($"[LevelBuilder] Missing texture importer: {path}");
                continue;
            }
            bool dirty = false;
            if (!Mathf.Approximately(ti.spritePixelsToUnits, 32f))
            {
                ti.spritePixelsToUnits = 32f;
                dirty = true;
            }
            if (ti.filterMode != FilterMode.Point)
            {
                ti.filterMode = FilterMode.Point;
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
        }
    }

    static PhysicsMaterial2D EnsureMaterial(string name, float friction, float bounciness)
    {
        const string dir = "Assets/Physics Materials";
        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets", "Physics Materials");

        string path = $"{dir}/{name}.physicsMaterial2D";
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (mat == null)
        {
            mat = new PhysicsMaterial2D(name) { friction = friction, bounciness = bounciness };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.friction = friction;
            mat.bounciness = bounciness;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    static GameObject InstantiateProp(string prefabName, Transform parent, string layerName)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/{prefabName}.prefab");
        if (prefab == null)
        {
            Debug.LogError($"[LevelBuilder] Prefab not found: {prefabName}");
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.sortingLayerName = layerName;
            sr.sortingOrder = 0;
        }
        return go;
    }

    static void PlaceOnSurface(GameObject go, float x, float surfaceY)
    {
        if (go == null) return;
        var sr = go.GetComponent<SpriteRenderer>();
        float bottom = sr != null ? sr.sprite.bounds.min.y : 0f;
        go.transform.position = new Vector3(x, surfaceY - bottom, 0f);
    }

    static void AddSolidBox(GameObject go, float width)
    {
        if (go == null) return;
        var sr = go.GetComponent<SpriteRenderer>();
        var col = go.AddComponent<BoxCollider2D>();
        if (sr != null)
        {
            col.size = new Vector2(width, sr.sprite.bounds.size.y * 0.9f);
            col.offset = new Vector2(0f, sr.sprite.bounds.center.y);
        }
        else
        {
            col.size = new Vector2(width, 0.3f);
        }
    }

    static void MakeCollectible(GameObject go, Vector3 position)
    {
        if (go == null) return;
        go.transform.position = position;
        go.transform.localScale = new Vector3(2f, 2f, 1f);

        var rb = go.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Static;
            rb.gravityScale = 0f;
        }

        var col = go.GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
            col.offset = Vector2.zero;
        }
    }

    struct PlatformSpec
    {
        public readonly int X0, X1, Row;
        public readonly bool Thick;

        public PlatformSpec(int x0, int x1, int row, bool thick)
        {
            X0 = x0;
            X1 = x1;
            Row = row;
            Thick = thick;
        }
    }

    static void CreatePlatform(GameObject grid, string name, PlatformSpec[] platforms, Tile top, Tile fill,
        PhysicsMaterial2D material, Material rendererMaterial)
    {
        var go = new GameObject(name);
        go.transform.SetParent(grid.transform, false);

        var tm = go.AddComponent<Tilemap>();
        var tr = go.AddComponent<TilemapRenderer>();
        if (rendererMaterial != null) tr.sharedMaterial = rendererMaterial;
        tr.sortingLayerName = "Ground";
        tr.sortingOrder = 0;
        go.layer = grid.layer;

        foreach (var p in platforms)
        {
            for (int x = p.X0; x < p.X1; x++)
            {
                tm.SetTile(new Vector3Int(x, p.Row, 0), top);
                if (p.Thick) tm.SetTile(new Vector3Int(x, p.Row - 1, 0), fill);
            }
        }
        tm.RefreshAllTiles();

        var tmc = go.AddComponent<TilemapCollider2D>();
        var cc = go.AddComponent<CompositeCollider2D>();
        var body = go.GetComponent<Rigidbody2D>();
        if (body != null) body.bodyType = RigidbodyType2D.Static;
        tmc.usedByComposite = true;
        cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
        cc.generationType = CompositeCollider2D.GenerationType.Synchronous;
        if (material != null) cc.sharedMaterial = material;
        cc.GenerateGeometry();
    }

    static void CreateWall(Transform parent, string name, float x, float y, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.3f, height);
    }

    static Sprite LoadFirstFrame(string path)
    {
        return AssetDatabase.LoadAllAssetRepresentationsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(s => s.name)
            .FirstOrDefault();
    }

    // --------------------------------------------------------------- validation

    [MenuItem("Tools/Verify Level Extension")]
    public static void VerifyMenu() => Verify();

    public static void Verify()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var report = new List<string>();
        var root = GameObject.Find("Level Extension");
        report.Add(root != null ? "Level Extension: present" : "Level Extension: MISSING");

        var tm = null as Tilemap;
        var grid = GameObject.Find("Grid");
        if (grid != null)
        {
            var t = grid.transform.Find("Extended Ground");
            if (t != null) tm = t.GetComponent<Tilemap>();
        }
        if (tm != null)
        {
            int tiles = 0;
            var rows = new SortedDictionary<int, int>();
            foreach (var pos in tm.cellBounds.allPositionsWithin)
            {
                if (!tm.HasTile(pos)) continue;
                tiles++;
                rows.TryGetValue(pos.y, out int n);
                rows[pos.y] = n + 1;
            }
            report.Add($"Extended Ground tiles used: {tiles}");
            report.Add("  rows: " + string.Join(", ", rows.Select(kv => $"y={kv.Key}:{kv.Value}")));
            var comp = tm.GetComponent<CompositeCollider2D>();
            report.Add($"CompositeCollider2D paths: {(comp != null ? comp.pathCount : -1)}");
        }
        else
        {
            report.Add("Extended Ground tilemap: MISSING");
        }

        var player = GameObject.Find("Pixel Player");
        if (player != null)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            var col = player.GetComponent<BoxCollider2D>();
            var mv = player.GetComponent<PlayerMovement>();
            var sr = player.GetComponent<SpriteRenderer>();
            report.Add($"Player: rb={(rb != null)} col={(col != null)} movement={(mv != null)} sprite={(sr != null && sr.sprite != null)} spriteName={(sr != null && sr.sprite != null ? sr.sprite.name : "-")} layer={(sr != null ? sr.sortingLayerName : "-")} colSize={(col != null ? col.size.ToString() : "-")} speed={(mv != null ? mv.speed : -1)} jump={(mv != null ? mv.jumpForce : -1)}");
        }
        else
        {
            report.Add("Pixel Player: MISSING");
        }

        var enemy = GameObject.Find("Enemy - Mask Dude");
        var enemySr = enemy != null ? enemy.GetComponent<SpriteRenderer>() : null;
        report.Add($"Enemy: {(enemy != null ? "present" : "MISSING")} spriteName={(enemySr != null && enemySr.sprite != null ? enemySr.sprite.name : "-")} hasMovement={(enemy != null && enemy.GetComponent<PlayerMovement>() != null)} solid={(enemy != null && enemy.GetComponent<BoxCollider2D>() != null)}");

        var man = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(g => g.name == "Man_07");
        report.Add($"Man_07 found: {(man != null)} active: {(man != null ? man.activeSelf.ToString() : "-")}");

        foreach (var name in new[] { "Extended Ground", "Ice Platform", "Mud Platform" })
        {
            var t = grid != null ? grid.transform.Find(name) : null;
            var comp = t != null ? t.GetComponent<CompositeCollider2D>() : null;
            var mat = comp != null ? comp.sharedMaterial : null;
            report.Add($"{name}: {(t != null ? "present" : "MISSING")} paths={(comp != null ? comp.pathCount : -1)} material={(mat != null ? mat.name + " f=" + mat.friction : "none")}");
        }

        foreach (var mat in new[]
                 {
                     AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics Materials/Slippery.physicsMaterial2D"),
                     AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics Materials/Rough.physicsMaterial2D"),
                 })
        {
            if (mat == null) { report.Add("physics material: MISSING"); continue; }
            report.Add($"{mat.name}: friction={mat.friction} combine={mat.frictionCombine} bounce={mat.bounceCombine} " +
                       $"enum=[{string.Join(",", System.Enum.GetNames(typeof(PhysicsMaterialCombine2D)))}]");
        }

        foreach (var name in new[] { "Left Wall", "Right Wall" })
        {
            var w = root != null ? root.transform.Find(name) : null;
            var wc = w != null ? w.GetComponent<BoxCollider2D>() : null;
            report.Add($"{name}: {(w != null ? "present" : "MISSING")} bounds={(wc != null ? wc.bounds.ToString() : "-")}");
        }

        var missingRefs = GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None)
            .SelectMany(g => g.GetComponents<Component>())
            .Count(c => c == null);
        report.Add($"Null components: {missingRefs}");

        var cam = Camera.main;
        if (cam != null)
            report.Add($"Camera ortho={cam.orthographic} pos={cam.transform.position}");

        report.Add("Sorting layers: " + string.Join(", ", SortingLayer.layers.Select(l => l.name + "=" + l.id)));
        report.Add($"Existing crates: {Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None).Count(g => g.name.StartsWith("PF Village Props - Crate"))}");
        report.Add($"Bushes: {Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None).Count(g => g.name.StartsWith("PF Village Props - Bush"))}");
        report.Add($"'line' trigger present: {GameObject.Find("line") != null}");

        Debug.Log("[LevelBuilder] VERIFY\n" + string.Join("\n", report));

        var logPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "level_verify.txt");
        System.IO.File.WriteAllText(logPath, string.Join("\n", report));
    }
}
