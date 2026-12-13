using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Menu: Tools > Set Up Penguin
public static class PenguinSetup
{
    const float Fps = 10f;
    const float PixelsPerUnit = 200f;   // penguin is about 1.2 units tall

    [MenuItem("Tools/Set Up Penguin")]
    static void Run()
    {
        const string root = "Assets/Penguin";
        var sprites = new Sprite[8];

        for (int i = 0; i < 8; i++)
        {
            string path = $"{root}/Frames/penguin_walk_{i}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"Missing {path}. The folder must be at Assets/Penguin.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = new Vector2(0.5f, 8f / 288f);   // between the feet
            s.spritePixelsPerUnit = PixelsPerUnit;
            importer.SetTextureSettings(s);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        var clip = new AnimationClip { frameRate = Fps };
        var keys = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / Fps, value = sprites[i] };

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, $"{root}/Walk.anim");
        var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(
            $"{root}/Penguin.controller", clip);

        var go = new GameObject("Penguin");
        go.AddComponent<SpriteRenderer>().sprite = sprites[0];
        go.AddComponent<Animator>().runtimeAnimatorController = controller;
        go.AddComponent<PenguinWalk>();
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, $"{root}/Penguin.prefab",
            InteractionMode.AutomatedAction);
        Selection.activeGameObject = go;

        AssetDatabase.SaveAssets();
        Debug.Log("Penguin ready: press Play and use A/D or the arrow keys.");
    }
}
