using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor utility to populate the active 3D scene with a flat surface, a movable capsule, and a framed camera.
/// </summary>
public static class MovableCapsuleSceneSetup
{
    private const string GroundName = "Ground";
    private const string PlayerName = "Player";
    private const string MaterialsFolder = "Assets/Materials";

    [MenuItem("Tools/Setup Movable Capsule Scene")]
    public static void SetupScene()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Setup Movable Capsule Scene");
        int undoGroup = Undo.GetCurrentGroup();

        EnsureFolder(MaterialsFolder);
        Material groundMat = GetOrCreateMaterial($"{MaterialsFolder}/GroundMaterial.mat", new Color(0.28f, 0.32f, 0.36f));
        Material playerMat = GetOrCreateMaterial($"{MaterialsFolder}/PlayerMaterial.mat", new Color(0.20f, 0.65f, 0.90f));

        GameObject ground = GameObject.Find(GroundName);
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = GroundName;
            Undo.RegisterCreatedObjectUndo(ground, "Create Ground");
        }
        else
        {
            Undo.RecordObject(ground.transform, "Update Ground Transform");
        }

        ground.transform.position = Vector3.zero;
        ground.transform.rotation = Quaternion.identity;
        ground.transform.localScale = new Vector3(3f, 1f, 3f);

        if (groundMat != null && ground.TryGetComponent(out Renderer groundRenderer))
        {
            Undo.RecordObject(groundRenderer, "Assign Ground Material");
            groundRenderer.sharedMaterial = groundMat;
        }

        GameObject player = GameObject.Find(PlayerName);
        if (player == null)
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = PlayerName;
            Undo.RegisterCreatedObjectUndo(player, "Create Player Capsule");
        }
        else
        {
            Undo.RecordObject(player.transform, "Update Player Transform");
        }

        player.transform.position = new Vector3(0f, 1f, 0f);
        player.transform.rotation = Quaternion.identity;
        player.transform.localScale = Vector3.one;

        if (playerMat != null && player.TryGetComponent(out Renderer playerRenderer))
        {
            Undo.RecordObject(playerRenderer, "Assign Player Material");
            playerRenderer.sharedMaterial = playerMat;
        }

        if (player.TryGetComponent(out CapsuleCollider capsuleCollider))
        {
            Undo.DestroyObjectImmediate(capsuleCollider);
        }

        if (!player.TryGetComponent(out CharacterController controller))
        {
            controller = Undo.AddComponent<CharacterController>(player);
        }
        else
        {
            Undo.RecordObject(controller, "Configure CharacterController");
        }

        controller.height = 2f;
        controller.radius = 0.5f;
        controller.center = Vector3.zero;

        if (!player.TryGetComponent<PlayerCapsuleController>(out _))
        {
            Undo.AddComponent<PlayerCapsuleController>(player);
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            Undo.RecordObject(mainCamera.transform, "Frame Main Camera");
            mainCamera.transform.position = new Vector3(0f, 6f, -10f);
            mainCamera.transform.LookAt(new Vector3(0f, 1f, 0f));
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = player;
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("Movable capsule scene setup complete. Press Play and move with WASD / Arrow keys and Space to jump.");
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static Material GetOrCreateMaterial(string assetPath, Color color)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            return null;
        }

        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        else if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        AssetDatabase.CreateAsset(material, assetPath);
        AssetDatabase.SaveAssets();
        return material;
    }
}
