using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Set Up Game Scene
// Adds health and weapons to the Player prefab, and adds the Game Manager,
// enemy Spawner, Game UI and Snowman to the open scene if they are missing.
// Safe to run again: existing objects and their settings are kept.
public static class GameSceneSetup
{
    const string PlayerPrefabPath = "Assets/Entities/Player.prefab";
    const string EnemyPrefabPath = "Assets/Entities/Enemy.prefab";
    const string SnowmanPrefabPath = "Assets/Entities/Snowman.prefab";

    [MenuItem("Tools/Set Up Game Scene")]
    static void Run()
    {
        // Player prefab: health + weapons.
        GameObject playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (playerRoot.GetComponent<PlayerHealth>() == null) playerRoot.AddComponent<PlayerHealth>();
            if (playerRoot.GetComponent<PlayerWeapons>() == null) playerRoot.AddComponent<PlayerWeapons>();
            PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        Character player = Object.FindAnyObjectByType<Character>();
        if (player == null)
        {
            EditorUtility.DisplayDialog("Set Up Game Scene", "No Player found in the open scene. Drag the Player prefab into the scene and run this again.", "OK");
            return;
        }

        // Game Manager + Spawner.
        GameManager manager = Object.FindAnyObjectByType<GameManager>();
        if (manager == null)
        {
            GameObject game = new GameObject("Game");
            Undo.RegisterCreatedObjectUndo(game, "Set Up Game Scene");
            manager = game.AddComponent<GameManager>();
        }

        Spawner spawner = Object.FindAnyObjectByType<Spawner>();
        if (spawner == null)
        {
            spawner = Undo.AddComponent<Spawner>(manager.gameObject);
            spawner.areaSize = new Vector2(17f, 9f);
            spawner.minDistanceFromTarget = 4.5f;
        }

        Undo.RecordObject(spawner, "Set Up Game Scene");
        spawner.autoSpawn = false;
        // Must be the prefab file, not an enemy placed in the scene.
        if (spawner.enemyPrefab == null || spawner.enemyPrefab.gameObject.scene.IsValid())
        {
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            spawner.enemyPrefab = enemyPrefab != null ? enemyPrefab.GetComponent<Enemy>() : null;
        }

        if (spawner.followTarget == null)
        {
            spawner.followTarget = player.gameObject;
        }

        Undo.RecordObject(manager, "Set Up Game Scene");
        manager.player = player;
        manager.spawner = spawner;

        // Game UI (put your UI art in its sprite slots later).
        if (Object.FindAnyObjectByType<GameUI>() == null)
        {
            GameObject ui = new GameObject("Game UI");
            Undo.RegisterCreatedObjectUndo(ui, "Set Up Game Scene");
            ui.AddComponent<GameUI>();
        }

        // Snowman in the middle.
        if (Object.FindAnyObjectByType<Snowman>() == null)
        {
            GameObject snowmanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnowmanPrefabPath);
            if (snowmanPrefab != null)
            {
                GameObject snowman = (GameObject)PrefabUtility.InstantiatePrefab(snowmanPrefab);
                snowman.transform.position = Vector3.zero;
                Undo.RegisterCreatedObjectUndo(snowman, "Set Up Game Scene");
            }
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog("Set Up Game Scene",
            "Done. The scene now has a Game Manager, Spawner, Game UI and Snowman.\n\nSave the scene with Ctrl+S, then press Play.", "OK");
    }
}
