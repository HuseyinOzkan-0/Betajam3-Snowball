using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Menu: Tools > Set Up Elf
public static class ElfSetup
{
    const string Root = "Assets/Elf";

    [MenuItem("Tools/Set Up Elf")]
    static void Run()
    {
        var f = new Sprite[6];
        for (int i = 0; i < f.Length; i++)
        {
            string path = $"{Root}/Frames/elf_attack_{i}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"Missing {path}. The folder must be at Assets/Elf.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = new Vector2(0.5f, 8f / 312f);   // between the feet
            s.spritePixelsPerUnit = 200f;
            importer.SetTextureSettings(s);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            f[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        var idle = MakeClip("ElfIdle", true, new[] { f[1] }, new[] { 0f });
        // wind up, swing down, hold the strike, recover
        var attack = MakeClip("ElfAttack", false,
            new[] { f[0], f[1], f[2], f[3], f[4], f[5] },
            new[] { 0f, 2f / 12f, 3f / 12f, 4f / 12f, 6f / 12f, 7f / 12f });

        var controller = AnimatorController.CreateAnimatorControllerAtPath($"{Root}/Elf.controller");
        var machine = controller.layers[0].stateMachine;
        var idleState = machine.AddState("Idle");
        idleState.motion = idle;
        machine.defaultState = idleState;
        var attackState = machine.AddState("Attack");
        attackState.motion = attack;
        var back = attackState.AddTransition(idleState);
        back.hasExitTime = true;
        back.exitTime = 1f;
        back.duration = 0f;

        var go = new GameObject("Elf");
        go.AddComponent<SpriteRenderer>().sprite = f[1];
        go.AddComponent<Animator>().runtimeAnimatorController = controller;
        go.AddComponent<ElfAttack>();
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, $"{Root}/Elf.prefab",
            InteractionMode.AutomatedAction);
        Selection.activeGameObject = go;
        AssetDatabase.SaveAssets();
        Debug.Log("Elf ready: press Play, then Space or left click to attack.");
    }

    static AnimationClip MakeClip(string name, bool loop, Sprite[] sprites, float[] times)
    {
        var clip = new AnimationClip { frameRate = 12f };
        // Unity keeps the last key on screen for one more frame
        var keys = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = times[i], value = sprites[i] };

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, $"{Root}/{name}.anim");
        return clip;
    }
}
