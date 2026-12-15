using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Day4Inspect
{
    const string ScenePath = "Assets/Scenes/test 2d.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var sb = new StringBuilder();
        sb.AppendLine("=== PLATFORMER SCENE INSPECTION ===");

        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Dump(sb, root.transform, 0);

        sb.AppendLine();
        sb.AppendLine("=== CAMERA ===");
        Camera cam = Camera.main;
        if (cam != null)
        {
            sb.AppendLine("pos=" + cam.transform.position + " ortho=" + cam.orthographic + " size=" + cam.orthographicSize + " bg=" + cam.backgroundColor);
        }

        sb.AppendLine();
        sb.AppendLine("=== SPRITE RENDERERS SORTING ===");
        foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine(sr.name + " layer=" + sr.sortingLayerName + " order=" + sr.sortingOrder + " sprite=" + (sr.sprite != null ? sr.sprite.name : "null") + " bounds=" + sr.bounds);

        sb.AppendLine();
        sb.AppendLine("=== TEXTURES / SPRITES SUMMARY ===");
        string[] folders = { "Assets/assets/script" };
        foreach (string folder in folders)
        {
            if (!Directory.Exists(folder)) continue;
            sb.AppendLine("-- " + folder);
            foreach (string file in Directory.GetFiles(folder, "*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                TextureImporter ti = AssetImporter.GetAtPath(file) as TextureImporter;
                sb.AppendLine("   " + Path.GetFileName(file) + " mode=" + (ti != null ? ti.spriteImportMode.ToString() : "?") + " ppu=" + (ti != null ? ti.spritePixelsPerUnit.ToString() : "?"));
            }
        }

        sb.AppendLine();
        sb.AppendLine("=== FULL ASSET LIST (non-meta, excluding Library) ===");
        foreach (string f in Directory.GetFiles("Assets", "*", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).Where(p => !p.EndsWith(".meta")).OrderBy(p => p))
        {
            if (f.StartsWith("Assets/TutorialInfo")) continue;
            sb.AppendLine(f);
        }

        string path = Path.Combine(Path.GetTempPath(), "day4_inspect_platformer.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log("Inspection written to " + path);
    }

    static void Dump(StringBuilder sb, Transform t, int depth)
    {
        string indent = new string(' ', depth * 2);
        sb.AppendLine(indent + "[" + t.name + "] active=" + t.gameObject.activeSelf + " pos=" + t.position + " localScale=" + t.localScale + " tag=" + t.tag + " layer=" + LayerMask.LayerToName(t.gameObject.layer));
        foreach (Component c in t.GetComponents<Component>())
        {
            if (c == null) { sb.AppendLine(indent + "   !MISSING SCRIPT"); continue; }
            string info = Describe(c);
            sb.AppendLine(indent + "   - " + info);
        }
        foreach (Transform child in t)
            Dump(sb, child, depth + 1);
    }

    static string Describe(Component c)
    {
        switch (c)
        {
            case Transform tr: return "Transform";
            case SpriteRenderer sr: return $"SpriteRenderer sprite={(sr.sprite != null ? sr.sprite.name : "null")} layer={sr.sortingLayerName} order={sr.sortingOrder} color={sr.color} flipX={sr.flipX} maskInteraction={sr.maskInteraction} mat={(sr.sharedMaterial != null ? sr.sharedMaterial.name : "null")}";
            case Animator an: return $"Animator controller={(an.runtimeAnimatorController != null ? an.runtimeAnimatorController.name : "null")}";
            case Rigidbody2D rb: return $"Rigidbody2D type={rb.bodyType} gravity={rb.gravityScale} mass={rb.mass} drag={rb.linearDamping} freezeRot={rb.freezeRotation} constraints={rb.constraints} simulated={rb.simulated} collision={rb.collisionDetectionMode} interp={rb.interpolation}";
            case BoxCollider2D bc: return $"BoxCollider2D size={bc.size} offset={bc.offset} trigger={bc.isTrigger} enabled={bc.enabled} mat={(bc.sharedMaterial != null ? bc.sharedMaterial.name : "null")}";
            case CircleCollider2D cc: return $"CircleCollider2D radius={cc.radius} offset={cc.offset} trigger={cc.isTrigger} enabled={cc.enabled} mat={(cc.sharedMaterial != null ? cc.sharedMaterial.name : "null")}";
            case PolygonCollider2D pc: return $"PolygonCollider2D paths={pc.pathCount} trigger={pc.isTrigger} mat={(pc.sharedMaterial != null ? pc.sharedMaterial.name : "null")}";
            case EdgeCollider2D ec: return $"EdgeCollider2D points={ec.pointCount} trigger={ec.isTrigger} mat={(ec.sharedMaterial != null ? ec.sharedMaterial.name : "null")}";
            case HingeJoint2D hj: return $"HingeJoint2D connected={(hj.connectedBody != null ? hj.connectedBody.name : "null")} anchor={hj.anchor} connectedAnchor={hj.connectedAnchor} motor=({hj.useMotor},{hj.motor.motorSpeed},{hj.motor.maxMotorTorque}) limits=({hj.useLimits},{hj.limits.min},{hj.limits.max})";
            case Joint2D j: return j.GetType().Name + " connected=" + (j.connectedBody != null ? j.connectedBody.name : "null");
            case Effector2D e: return e.GetType().Name;
        }
        if (c.GetType().Name == "TilemapRenderer" || c.GetType().Name == "Tilemap")
            return c.GetType().Name + " " + DumpSO(c);
        if (c is Collider2D collider2D)
            return collider2D.GetType().Name + " bounds=" + collider2D.bounds + " trigger=" + collider2D.isTrigger + " usedByEffector=" + collider2D.usedByEffector + " mat=" + (collider2D.sharedMaterial != null ? collider2D.sharedMaterial.name : "null") + " " + DumpSO(c);
        string typeName = c.GetType().Name;
        if (typeName == "PlayerMovement" || typeName == "PlayerHealth" || typeName == "Enemy" || typeName == "Bullet" || typeName == "GameManager")
        {
            var so = new SerializedObject(c);
            var parts = new StringBuilder(typeName + " { ");
            var it = so.GetIterator();
            while (it.NextVisible(true))
            {
                if (it.propertyType == SerializedPropertyType.ObjectReference)
                    parts.Append(it.name + "=" + (it.objectReferenceValue != null ? it.objectReferenceValue.name : "null") + ", ");
                else if (it.propertyType == SerializedPropertyType.Integer || it.propertyType == SerializedPropertyType.Float || it.propertyType == SerializedPropertyType.Boolean || it.propertyType == SerializedPropertyType.String)
                    parts.Append(it.name + "=" + it.stringValue + ", ");
            }
            parts.Append("}");
            return parts.ToString();
        }
        return typeName;
    }

    static string DumpSO(Component c)
    {
        var so = new SerializedObject(c);
        var parts = new StringBuilder("{ ");
        var it = so.GetIterator();
        while (it.NextVisible(true))
        {
            if (it.propertyType == SerializedPropertyType.ObjectReference)
                parts.Append(it.name + "=" + (it.objectReferenceValue != null ? it.objectReferenceValue.name : "null") + ", ");
            else if (it.propertyType == SerializedPropertyType.Integer || it.propertyType == SerializedPropertyType.Float || it.propertyType == SerializedPropertyType.Boolean || it.propertyType == SerializedPropertyType.String || it.propertyType == SerializedPropertyType.Enum || it.propertyType == SerializedPropertyType.LayerMask)
                parts.Append(it.name + "=" + it.stringValue + ", ");
            else if (it.propertyType == SerializedPropertyType.Vector2 || it.propertyType == SerializedPropertyType.Vector3)
                parts.Append(it.name + "=" + it.stringValue + ", ");
        }
        parts.Append("}");
        return parts.ToString();
    }
}

