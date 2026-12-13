using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Set Up Game Art
// Imports the penguin, elf, Santa, snowman, snowball, tree and map art, builds their animations and
// attaches everything to the prefabs in Assets/Entities. It also cleans up the
// open scene: removes old Animation components and hand-added Animators on the
// player/enemies (the prefab now has the Animator). Safe to run again.
public static class GameArtSetup
{
    const string PenguinDir = "Assets/Assets/Penguin";
    const string ElfDir = "Assets/Assets/Elf";
    const string SnowmanDir = "Assets/Assets/Snowman";
    const string EntitiesDir = "Assets/Entities";
    const string MapPath = "Assets/Assets/Map/Map.png";
    const string SnowballPath = "Assets/Assets/Snowball/Snowball.png";
    const string SantaDir = "Assets/Assets/Santa";
    const string GingerDir = "Assets/Assets/Gingerbread";
    const string ThiefDir = "Assets/Assets/OrnamentThief";

    // The map is 1600x900: at 90 pixels per unit it is 17.8 x 10 units,
    // exactly what a camera of size 5 shows at 16:9.
    const float MapPixelsPerUnit = 90f;

    [MenuItem("Tools/Set Up Game Art")]
    static void Run()
    {
        Sprite[] walk = ImportFrames(PenguinDir + "/Frames/penguin_walk_{0}.png", 0, 8, 200f);
        Sprite[] elf = ImportFrames(ElfDir + "/Frames/elf_attack_{0}.png", 0, 6, 200f);
        Sprite[] stages = ImportFrames(SnowmanDir + "/Snowman_Stage{0}.png", 1, 5, 100f);
        Sprite tree = ImportSprite(SnowmanDir + "/Tree.png", 150f);
        Sprite map = ImportSprite(MapPath, MapPixelsPerUnit);
        Sprite snowball = ImportSprite(SnowballPath, 51f); // 1 unit wide, like the old circle
        Sprite[] santa = ImportFrames(SantaDir + "/Frames/santa_walk_{0}.png", 0, 6, 200f);
        Sprite[] santaAttack = ImportFrames(SantaDir + "/Frames/santa_attack_{0}.png", 0, 8, 200f);
        Sprite[] ginger = ImportFrames(GingerDir + "/Frames/gingerbread_walk_{0}.png", 0, 3, 200f);
        Sprite[] thief = ImportFrames(ThiefDir + "/Frames/thief_walk_{0}.png", 0, 8, 190f); // ~2 units tall with its outline
        // Throw puff frames, loaded by ThrowPuff from Resources.
        ImportFrames("Assets/Resources/FX/puff_{0}.png", 0, 12, 184f);
        // Upgrade card frame, loaded by the Game UI from Resources.
        ImportSprite("Assets/Resources/UI/UpgradeCard.png", 100f);
        if (walk == null || elf == null || stages == null || tree == null || map == null || snowball == null || santa == null || santaAttack == null || ginger == null || thief == null)
        {
            return;
        }

        // Santa boss: looping walk, and a sack slam that plays once then goes back to walking.
        AnimationClip santaWalk = LoadOrCreateClip(SantaDir + "/SantaWalk.anim");
        SetSpriteKeys(santaWalk, santa, new[] { 0f, 1f, 2f, 3f, 4f, 5f, 6f }, 8f, true);
        AnimationClip santaSlam = LoadOrCreateClip(SantaDir + "/SantaAttack.anim");
        // lift the sack, swing it overhead, slam (held a moment), recover (frames at 12 fps)
        SetSpriteKeys(santaSlam, santaAttack, new[] { 0f, 1f, 2f, 3f, 4f, 5f, 6f, 8f, 9f }, 12f, false);
        AnimatorController santaController = LoadOrCreateController(SantaDir + "/Santa.controller");
        AnimatorStateMachine santaMachine = ClearStates(santaController);
        AnimatorState santaState = santaMachine.AddState("Walk");
        santaState.motion = santaWalk;
        AnimatorState santaAttackState = santaMachine.AddState("Attack");
        santaAttackState.motion = santaSlam;
        santaMachine.defaultState = santaState;
        AnimatorStateTransition santaBack = santaAttackState.AddTransition(santaState);
        santaBack.hasExitTime = true;
        santaBack.exitTime = 1f;
        santaBack.duration = 0f;
        EditorUtility.SetDirty(santaController);

        // Gingerbread spearman: three-frame walk (1, 2, 3, 2) that loops.
        AnimationClip gingerWalk = LoadOrCreateClip(GingerDir + "/GingerbreadWalk.anim");
        SetSpriteKeys(gingerWalk, new[] { ginger[0], ginger[1], ginger[2], ginger[1] }, new[] { 0f, 1f, 2f, 3f, 4f }, 7f, true);
        AnimatorController gingerController = LoadOrCreateController(GingerDir + "/Gingerbread.controller");
        AnimatorStateMachine gingerMachine = ClearStates(gingerController);
        AnimatorState gingerState = gingerMachine.AddState("Walk");
        gingerState.motion = gingerWalk;
        gingerMachine.defaultState = gingerState;
        EditorUtility.SetDirty(gingerController);

        // Ornament Thief: eight-frame walk that loops.
        AnimationClip thiefWalk = LoadOrCreateClip(ThiefDir + "/OrnamentThiefWalk.anim");
        // The last drawing is the same standing pose as the first, so the loop skips it.
        SetSpriteKeys(thiefWalk, new[] { thief[0], thief[1], thief[2], thief[3], thief[4], thief[5], thief[6] },
            new[] { 0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f }, 9f, true);
        AnimatorController thiefController = LoadOrCreateController(ThiefDir + "/OrnamentThief.controller");
        AnimatorStateMachine thiefMachine = ClearStates(thiefController);
        AnimatorState thiefState = thiefMachine.AddState("Walk");
        thiefState.motion = thiefWalk;
        thiefMachine.defaultState = thiefState;
        EditorUtility.SetDirty(thiefController);

        // Player (penguin): one looping walk clip. Reuses your walking.anim and Player.controller.
        AnimationClip walkClip = LoadOrCreateClip(PenguinDir + "/walking.anim");
        SetSpriteKeys(walkClip, walk, new[] { 0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f }, 10f, true);
        AnimatorController playerController = LoadOrCreateController(PenguinDir + "/Player.controller");
        AnimatorStateMachine playerMachine = ClearStates(playerController);
        AnimatorState walkState = playerMachine.AddState("Walk");
        walkState.motion = walkClip;
        playerMachine.defaultState = walkState;
        EditorUtility.SetDirty(playerController);

        // Enemy (elf): idle on one frame, attack plays once then goes back to idle.
        AnimationClip idleClip = LoadOrCreateClip(ElfDir + "/ElfIdle.anim");
        SetSpriteKeys(idleClip, new[] { elf[1] }, new[] { 0f, 1f }, 12f, true);
        AnimationClip attackClip = LoadOrCreateClip(ElfDir + "/ElfAttack.anim");
        // wind up, swing down, hold the strike, recover (times in frames at 12 fps)
        SetSpriteKeys(attackClip, elf, new[] { 0f, 2f, 3f, 4f, 6f, 7f, 8f }, 12f, false);

        AnimatorController elfController = LoadOrCreateController(ElfDir + "/Elf.controller");
        AnimatorStateMachine elfMachine = ClearStates(elfController);
        AnimatorState idleState = elfMachine.AddState("Idle");
        idleState.motion = idleClip;
        AnimatorState attackState = elfMachine.AddState("Attack");
        attackState.motion = attackClip;
        elfMachine.defaultState = idleState;
        AnimatorStateTransition back = attackState.AddTransition(idleState);
        back.hasExitTime = true;
        back.exitTime = 1f;
        back.duration = 0f;
        EditorUtility.SetDirty(elfController);

        EditPrefab(EntitiesDir + "/Player.prefab", root =>
        {
            SetupSpriteAndAnimator(root, walk[0], playerController);
            GetOrAdd<PlayerAnimation>(root);
        });

        EditPrefab(EntitiesDir + "/Enemy.prefab", root =>
        {
            SetupSpriteAndAnimator(root, elf[1], elfController);
            GetOrAdd<EnemyAnimation>(root);
        });

        CreateOrEditPrefab(EntitiesDir + "/Snowman.prefab", "Snowman", root =>
        {
            Snowman snowman = GetOrAdd<Snowman>(root);
            snowman.stageSprites = stages;
        });

        CreateOrEditPrefab(EntitiesDir + "/Tree.prefab", "Tree", root =>
        {
            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(root);
            sr.sprite = tree;
        });

        // Snowball pickups and every weapon's shots use the snowball art.
        EditPrefab(EntitiesDir + "/Snowball.prefab", root =>
        {
            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(root);
            sr.sprite = snowball;
            sr.color = Color.white;
            sr.sortingOrder = 5;
        });

        EditPrefab(EntitiesDir + "/Player.prefab", root =>
        {
            PlayerWeapons weapons = root.GetComponent<PlayerWeapons>();
            if (weapons != null)
            {
                foreach (WeaponDefinition weapon in weapons.weaponCatalog)
                {
                    weapon.projectileSprite = snowball;
                }
            }
        });

        AssetDatabase.SaveAssets();

        SetUpMapAndCamera(map);
        SetUpBossArt(santa[0], santaController);
        SetUpEnemyArt("Gingerbread", ginger[0], gingerController);
        SetUpEnemyArt("Ornament Thief", thief[0], thiefController);
        SetUpResolution();

        int sceneFixes = FixOpenScene(stages);
        string sceneNote = sceneFixes > 0
            ? $" Fixed {sceneFixes} thing(s) in the open scene: save it with Ctrl+S."
            : "";
        Debug.Log("Game art set up: Player, Enemy, Snowman and Tree prefabs are ready in Assets/Entities." + sceneNote);
        EditorUtility.DisplayDialog("Game art set up",
            "Player, Enemy, Snowball, Snowman and Tree prefabs are ready, the map is in the scene and the boss is Santa." + sceneNote +
            "\n\nIn the Game view, pick a 16:9 size (e.g. Full HD 1920x1080) so it looks like the final game.", "OK");
    }

    // ---------- map, camera, boss, resolution ----------

    static void SetUpMapAndCamera(Sprite mapSprite)
    {
        GameObject mapObject = GameObject.Find("Map");
        if (mapObject == null)
        {
            mapObject = new GameObject("Map");
            Undo.RegisterCreatedObjectUndo(mapObject, "Set up map");
        }

        SpriteRenderer sr = mapObject.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = Undo.AddComponent<SpriteRenderer>(mapObject);
        }

        Undo.RecordObject(mapObject.transform, "Set up map");
        Undo.RecordObject(sr, "Set up map");
        mapObject.transform.position = Vector3.zero;
        mapObject.transform.localScale = Vector3.one;
        sr.sprite = mapSprite;
        sr.sortingOrder = -100;

        Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            CameraFit fit = cam.GetComponent<CameraFit>();
            if (fit == null)
            {
                fit = Undo.AddComponent<CameraFit>(cam.gameObject);
            }

            Undo.RecordObject(fit, "Set up map");
            Undo.RecordObject(cam, "Set up map");
            fit.map = sr;
            cam.orthographic = true;
            cam.orthographicSize = mapSprite.bounds.extents.y;
            cam.backgroundColor = new Color(0.93f, 0.95f, 0.97f);
        }

        EditorSceneManager.MarkAllScenesDirty();
    }

    static void SetUpBossArt(Sprite sprite, RuntimeAnimatorController controller)
    {
        GameManager manager = Object.FindAnyObjectByType<GameManager>();
        if (manager == null)
        {
            return;
        }

        Undo.RecordObject(manager, "Set up boss art");
        foreach (EnemyType type in manager.enemyTypes)
        {
            if (type.isBoss)
            {
                type.sprite = sprite;
                type.animator = controller;
                type.artFacesLeft = false;
                type.tint = Color.white;
            }
        }

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkAllScenesDirty();
    }

    // Gives one enemy type (by name) its own art on the Game Manager in the open scene.
    static void SetUpEnemyArt(string typeName, Sprite sprite, RuntimeAnimatorController controller)
    {
        GameManager manager = Object.FindAnyObjectByType<GameManager>();
        if (manager == null)
        {
            return;
        }

        Undo.RecordObject(manager, "Set up enemy art");
        foreach (EnemyType type in manager.enemyTypes)
        {
            if (type.name == typeName)
            {
                type.sprite = sprite;
                type.animator = controller;
                type.artFacesLeft = false;
                type.tint = Color.white;
            }
        }

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkAllScenesDirty();
    }

    // The art is drawn for 16:9 (the map is 1600x900), so builds open in a 16:9 window.
    static void SetUpResolution()
    {
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
    }

    // ---------- open scene ----------

    static int FixOpenScene(Sprite[] stages)
    {
        int fixes = 0;

        foreach (Character player in Object.FindObjectsByType<Character>(FindObjectsInactive.Include))
        {
            fixes += CleanInstance(player.gameObject);
        }

        foreach (Enemy enemy in Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include))
        {
            fixes += CleanInstance(enemy.gameObject);
        }

        foreach (Snowman snowman in Object.FindObjectsByType<Snowman>(FindObjectsInactive.Include))
        {
            if (snowman.stageSprites == null || snowman.stageSprites.Length == 0)
            {
                Undo.RecordObject(snowman, "Set snowman stages");
                snowman.stageSprites = stages;
                PrefabUtility.RecordPrefabInstancePropertyModifications(snowman);
                fixes++;
            }
        }

        if (fixes > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
        }

        return fixes;
    }

    static int CleanInstance(GameObject go)
    {
        int fixes = 0;

        // The old "Animation" component fights the Animator and can't play these clips.
        foreach (Animation legacy in go.GetComponents<Animation>())
        {
            Undo.DestroyObjectImmediate(legacy);
            fixes++;
        }

        if (!PrefabUtility.IsPartOfPrefabInstance(go))
        {
            return fixes;
        }

        // An Animator added by hand in the scene would be a second Animator next to the prefab's one.
        foreach (Animator animator in go.GetComponents<Animator>())
        {
            if (PrefabUtility.IsAddedComponentOverride(animator))
            {
                Undo.DestroyObjectImmediate(animator);
                fixes++;
            }
        }

        // Use the prefab's sprite instead of a sprite picked in the scene.
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null && PrefabUtility.HasPrefabInstanceAnyOverrides(go, false))
        {
            SerializedObject so = new SerializedObject(sr);
            SerializedProperty sprite = so.FindProperty("m_Sprite");
            if (sprite.prefabOverride)
            {
                PrefabUtility.RevertPropertyOverride(sprite, InteractionMode.UserAction);
                fixes++;
            }
        }

        return fixes;
    }

    // ---------- import ----------

    static Sprite[] ImportFrames(string pathFormat, int first, int count, float pixelsPerUnit)
    {
        Sprite[] sprites = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            sprites[i] = ImportSprite(string.Format(pathFormat, first + i), pixelsPerUnit);
            if (sprites[i] == null)
            {
                return null;
            }
        }

        return sprites;
    }

    static Sprite ImportSprite(string path, float pixelsPerUnit)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Game art setup: missing {path}");
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePixelsPerUnit = pixelsPerUnit;
        importer.SetTextureSettings(settings);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        // Keep the drawn art sharp: no compression, and never shrink big images.
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- animation ----------

    static AnimationClip LoadOrCreateClip(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        return clip;
    }

    // frameTimes has one more entry than sprites: the last one is where the clip ends,
    // so the final sprite stays on screen for its full time.
    static void SetSpriteKeys(AnimationClip clip, Sprite[] sprites, float[] frameTimes, float fps, bool loop)
    {
        clip.ClearCurves();
        clip.frameRate = fps;

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe { time = frameTimes[i] / fps, value = sprites[i] };
        }

        keys[sprites.Length] = new ObjectReferenceKeyframe
        {
            time = frameTimes[sprites.Length] / fps,
            value = sprites[sprites.Length - 1],
        };

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    static AnimatorController LoadOrCreateController(string path)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        return controller != null ? controller : AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    static AnimatorStateMachine ClearStates(AnimatorController controller)
    {
        if (controller.layers.Length == 0)
        {
            controller.AddLayer("Base Layer");
        }

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states)
        {
            machine.RemoveState(child.state);
        }

        return machine;
    }

    // ---------- prefabs ----------

    static void SetupSpriteAndAnimator(GameObject root, Sprite sprite, RuntimeAnimatorController controller)
    {
        SpriteRenderer sr = GetOrAdd<SpriteRenderer>(root);
        sr.sprite = sprite;
        sr.color = Color.white;

        Animator animator = GetOrAdd<Animator>(root);
        animator.runtimeAnimatorController = controller;
    }

    static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogError($"Game art setup: missing prefab {path}");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void CreateOrEditPrefab(string path, string name, System.Action<GameObject> edit)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            EditPrefab(path, edit);
            return;
        }

        GameObject root = new GameObject(name);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }
}
