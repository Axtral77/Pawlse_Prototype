#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Full pipeline utility for the Rescue Transition sprite sheet:
/// 1. Converts solid white background to transparent if needed (flood-fill from border, preserving interior white van paint)
/// 2. Enforces crisp pixel-art TextureImporter settings (Sprite Multiple, Point, Uncompressed, PPU 32) and slices all 18 frames
/// 3. Generates Volunteer_Walk.anim, Volunteer_Assist.anim, Success_Hearts.anim, Rescue_Van_Drive.anim
/// 4. Generates Animator Controllers (RescueVolunteer, RescueVan, RescueSuccessEffect)
/// 5. Generates Prefabs (RescueVolunteer, RescueVan, RescueSuccessEffect) in Assets/Prefabs/
/// 6. Wires RescueCutsceneController on EncounterSystem in GameScreen.unity
/// </summary>
public static class RescueTransitionAssetBuilder
{
    private const string SheetPath = "Assets/Sprites/Rescue_Transition_Sheet.png";
    private const string ResourcesSheetPath = "Assets/Resources/Sprites/Rescue_Transition_Sheet.png";
    private const string AnimationsFolder = "Assets/Animations";
    private const string PrefabsFolder = "Assets/Prefabs";
    private const string GameScreenPath = "Assets/Scenes/GameScreen.unity";

    [MenuItem("Tools/Pawlse/Build Rescue Transition Assets & Prefabs")]
    public static void BuildAllRescueTransitionAssets()
    {
        if (!File.Exists(SheetPath))
        {
            Debug.LogError($"[RescueTransitionAssetBuilder] Sprite sheet not found at {SheetPath}.");
            return;
        }

        EnsureFolderExists("Assets/Sprites");
        EnsureFolderExists(AnimationsFolder);
        EnsureFolderExists(PrefabsFolder);

        // 1. Clean solid white background if present & import/slice 18 sprites
        CleanWhiteBackgroundIfOpaque(SheetPath);
        ImportAndSliceSheet(SheetPath);
        if (File.Exists(ResourcesSheetPath))
        {
            CleanWhiteBackgroundIfOpaque(ResourcesSheetPath);
            ImportAndSliceSheet(ResourcesSheetPath);
        }

        Dictionary<string, Sprite> sprites = LoadSlicedSprites(SheetPath);
        if (sprites.Count < 18)
        {
            Debug.LogError($"[RescueTransitionAssetBuilder] Expected 18 sliced sprites in {SheetPath}, found {sprites.Count}.");
            return;
        }

        // 2. Create 4 Animation Clips in Assets/Animations/
        AnimationClip walkClip = CreateSpriteAnimationClip(
            $"{AnimationsFolder}/Volunteer_Walk.anim",
            GetFrameSequence(sprites, "Volunteer_Walk_", 5),
            frameRate: 10f,
            loopTime: true);

        AnimationClip assistClip = CreateSpriteAnimationClip(
            $"{AnimationsFolder}/Volunteer_Assist.anim",
            GetFrameSequence(sprites, "Volunteer_Assist_", 4),
            frameRate: 8f,
            loopTime: false);

        AnimationClip heartsClip = CreateSpriteAnimationClip(
            $"{AnimationsFolder}/Success_Hearts.anim",
            GetFrameSequence(sprites, "Success_Heart_", 5),
            frameRate: 10f,
            loopTime: false);

        AnimationClip vanDriveClip = CreateSpriteAnimationClip(
            $"{AnimationsFolder}/Rescue_Van_Drive.anim",
            GetFrameSequence(sprites, "Rescue_Van_", 4),
            frameRate: 10f,
            loopTime: true);

        // 3. Create 3 Animator Controllers in Assets/Animations/
        AnimatorController volunteerCtrl = CreateVolunteerController(walkClip, assistClip);
        AnimatorController vanCtrl = CreateSingleStateController($"{AnimationsFolder}/RescueVan.controller", "Rescue_Van_Drive", vanDriveClip);
        AnimatorController effectCtrl = CreateSingleStateController($"{AnimationsFolder}/RescueSuccessEffect.controller", "Success_Hearts", heartsClip);

        // 4. Create 3 Prefabs in Assets/Prefabs/ (Sorting Orders match GameScreen park path layer!)
        GameObject volunteerPrefab = CreateOrUpdateSpritePrefab(
            $"{PrefabsFolder}/RescueVolunteer.prefab",
            "RescueVolunteer",
            sprites["Volunteer_Walk_0"],
            volunteerCtrl,
            sortingOrder: 6,
            localScale: Vector3.one);

        GameObject vanPrefab = CreateOrUpdateSpritePrefab(
            $"{PrefabsFolder}/RescueVan.prefab",
            "RescueVan",
            sprites["Rescue_Van_0"],
            vanCtrl,
            sortingOrder: 3,
            localScale: new Vector3(1.35f, 1.35f, 1f));

        GameObject effectPrefab = CreateOrUpdateSpritePrefab(
            $"{PrefabsFolder}/RescueSuccessEffect.prefab",
            "RescueSuccessEffect",
            sprites["Success_Heart_0"],
            effectCtrl,
            sortingOrder: 8,
            localScale: new Vector3(0.75f, 0.75f, 1f));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 5. Wire RescueCutsceneController in GameScreen.unity if openable
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("[RescueTransitionAssetBuilder] Assets and prefabs created (scene update skipped by user).");
            return;
        }

        var scene = EditorSceneManager.OpenScene(GameScreenPath, OpenSceneMode.Single);
        WireCutsceneControllerInOpenScene(volunteerPrefab, vanPrefab, effectPrefab);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[RescueTransitionAssetBuilder] Built 18 sprites, 4 .anim clips, 3 Animator Controllers, 3 Prefabs, and wired RescueCutsceneController in GameScreen.unity!");
    }

    public static void WireCutsceneControllerInOpenScene(
        GameObject volunteerPrefab,
        GameObject vanPrefab,
        GameObject effectPrefab)
    {
        GameObject systemGo = GameObject.Find("EncounterSystem");
        if (systemGo == null)
        {
            systemGo = new GameObject("EncounterSystem");
        }

        RescueCutsceneController cutscene = systemGo.GetComponent<RescueCutsceneController>();
        if (cutscene == null)
        {
            cutscene = systemGo.AddComponent<RescueCutsceneController>();
        }

        SerializedObject cutSO = new SerializedObject(cutscene);
        cutSO.FindProperty("volunteerPrefab").objectReferenceValue = volunteerPrefab;
        cutSO.FindProperty("rescueVanPrefab").objectReferenceValue = vanPrefab;
        cutSO.FindProperty("successEffectPrefab").objectReferenceValue = effectPrefab;
        cutSO.ApplyModifiedPropertiesWithoutUndo();

        AnimalEncounterManager manager = systemGo.GetComponent<AnimalEncounterManager>();
        if (manager != null)
        {
            SerializedObject mgrSO = new SerializedObject(manager);
            mgrSO.FindProperty("cutsceneController").objectReferenceValue = cutscene;
            mgrSO.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void CleanWhiteBackgroundIfOpaque(string assetPath)
    {
        byte[] bytes = File.ReadAllBytes(assetPath);
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(bytes))
        {
            Object.DestroyImmediate(tex);
            return;
        }

        // Only run white-to-transparent flood fill if border corners are opaque near-white
        Color32[] pixels = tex.GetPixels32();
        int w = tex.width;
        int h = tex.height;
        Color32 corner = pixels[0];
        bool hasOpaqueWhiteBg = corner.a > 240 && corner.r > 240 && corner.g > 240 && corner.b > 240;

        if (hasOpaqueWhiteBg)
        {
            bool[] visited = new bool[w * h];
            Queue<int> queue = new Queue<int>();

            void TrySeed(int x, int y)
            {
                int idx = y * w + x;
                if (!visited[idx] && IsNearWhite(pixels[idx]))
                {
                    visited[idx] = true;
                    queue.Enqueue(idx);
                }
            }

            for (int x = 0; x < w; x++) { TrySeed(x, 0); TrySeed(x, h - 1); }
            for (int y = 0; y < h; y++) { TrySeed(0, y); TrySeed(w - 1, y); }

            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                pixels[idx] = new Color32(0, 0, 0, 0);
                int x = idx % w;
                int y = idx / w;

                if (x + 1 < w) TrySeed(x + 1, y);
                if (x - 1 >= 0) TrySeed(x - 1, y);
                if (y + 1 < h) TrySeed(x, y + 1);
                if (y - 1 >= 0) TrySeed(x, y - 1);
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Debug.Log($"[RescueTransitionAssetBuilder] Converted solid white background to transparent on {assetPath}.");
        }

        Object.DestroyImmediate(tex);
    }

    private static bool IsNearWhite(Color32 c)
    {
        return c.a > 220 && c.r >= 242 && c.g >= 242 && c.b >= 242;
    }

    private static void ImportAndSliceSheet(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.isReadable = true;

        EncounterUIImportPostprocessor.ApplyRescueTransitionSlices(importer);
        importer.SaveAndReimport();
    }

    private static Dictionary<string, Sprite> LoadSlicedSprites(string assetPath)
    {
        Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (Object obj in all)
        {
            if (obj is Sprite sprite)
            {
                map[sprite.name] = sprite;
            }
        }
        return map;
    }

    private static Sprite[] GetFrameSequence(Dictionary<string, Sprite> sprites, string prefix, int count)
    {
        Sprite[] frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            sprites.TryGetValue(prefix + i, out frames[i]);
        }
        return frames;
    }

    private static AnimationClip CreateSpriteAnimationClip(string path, Sprite[] frames, float frameRate, bool loopTime)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.frameRate = frameRate;
        EditorCurveBinding binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / frameRate,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loopTime;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateVolunteerController(AnimationClip walkClip, AnimationClip assistClip)
    {
        string path = $"{AnimationsFolder}/RescueVolunteer.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("IsAssisting", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState walkState = sm.AddState("Volunteer_Walk");
        walkState.motion = walkClip;

        AnimatorState assistState = sm.AddState("Volunteer_Assist");
        assistState.motion = assistClip;

        sm.defaultState = walkState;

        AnimatorStateTransition toAssist = walkState.AddTransition(assistState);
        toAssist.hasExitTime = false;
        toAssist.duration = 0f;
        toAssist.AddCondition(AnimatorConditionMode.If, 0f, "IsAssisting");

        AnimatorStateTransition toWalk = assistState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0f;
        toWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAssisting");

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static AnimatorController CreateSingleStateController(string path, string stateName, AnimationClip clip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState state = sm.AddState(stateName);
        state.motion = clip;
        sm.defaultState = state;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static GameObject CreateOrUpdateSpritePrefab(
        string prefabPath,
        string objectName,
        Sprite defaultSprite,
        RuntimeAnimatorController controller,
        int sortingOrder,
        Vector3 localScale)
    {
        GameObject temp = new GameObject(objectName);
        temp.transform.localScale = localScale;

        SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
        sr.sprite = defaultSprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = sortingOrder;

        Animator anim = temp.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    private static void EnsureFolderExists(string assetFolderPath)
    {
        if (!AssetDatabase.IsValidFolder(assetFolderPath))
        {
            string parent = Path.GetDirectoryName(assetFolderPath).Replace("\\", "/");
            string name = Path.GetFileName(assetFolderPath);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
