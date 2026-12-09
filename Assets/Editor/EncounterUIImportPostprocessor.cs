#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Automatically imports extracted Encounter UI pixel-art PNGs, Park_Wide_BG.png,
/// and Rescue_Transition_Sheet.png with crisp Point filtering, Uncompressed quality,
/// proper PPU, 9-slice borders, and exact 18-frame slicing for Rescue_Transition_Sheet.
/// </summary>
public class EncounterUIImportPostprocessor : AssetPostprocessor
{
    private const string EncounterUiPrefix = "Assets/Resources/UI/Encounter/";

    private void OnPreprocessTexture()
    {
        if (assetPath.EndsWith("Park_Wide_BG.png"))
        {
            TextureImporter parkImporter = (TextureImporter)assetImporter;
            parkImporter.textureType = TextureImporterType.Sprite;
            parkImporter.spriteImportMode = SpriteImportMode.Single;
            parkImporter.spritePixelsPerUnit = 16f;
            parkImporter.filterMode = FilterMode.Point;
            parkImporter.textureCompression = TextureImporterCompression.Uncompressed;
            parkImporter.maxTextureSize = 2048;
            parkImporter.mipmapEnabled = false;
            parkImporter.alphaIsTransparency = true;
            return;
        }

        if (assetPath.Contains("Shelter_Exterior") || assetPath.Contains("Shelter_Interior"))
        {
            TextureImporter shelterImporter = (TextureImporter)assetImporter;
            shelterImporter.textureType = TextureImporterType.Sprite;
            shelterImporter.spriteImportMode = SpriteImportMode.Single;
            shelterImporter.spritePixelsPerUnit = 26f; // Matches Boy/Girl Player character sprite PPU
            shelterImporter.filterMode = FilterMode.Point;
            shelterImporter.textureCompression = TextureImporterCompression.Uncompressed;
            shelterImporter.maxTextureSize = 2048;
            shelterImporter.mipmapEnabled = false;
            shelterImporter.alphaIsTransparency = true;
            return;
        }

        if (assetPath.EndsWith("Rescue_Transition_Sheet.png"))
        {
            TextureImporter rescueImporter = (TextureImporter)assetImporter;
            rescueImporter.textureType = TextureImporterType.Sprite;
            rescueImporter.spriteImportMode = SpriteImportMode.Multiple;
            rescueImporter.spritePixelsPerUnit = 32f; // Matches Dog_BG.png pixel density
            rescueImporter.filterMode = FilterMode.Point;
            rescueImporter.textureCompression = TextureImporterCompression.Uncompressed;
            rescueImporter.maxTextureSize = 2048;
            rescueImporter.mipmapEnabled = false;
            rescueImporter.alphaIsTransparency = true;
            rescueImporter.isReadable = true;

            ApplyRescueTransitionSlices(rescueImporter);
            return;
        }

        if (!assetPath.StartsWith(EncounterUiPrefix))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        if (assetPath.EndsWith("Dialogue_Box_Frame.png"))
        {
            importer.spriteBorder = new Vector4(22f, 22f, 22f, 22f);
        }
        else if (assetPath.EndsWith("Dialogue_Speaker_Tab.png"))
        {
            importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
        }
        else if (assetPath.EndsWith("Dialogue_Portrait_Box.png"))
        {
            importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
        }
        else if (assetPath.EndsWith("Dialogue_Choice_Bar.png"))
        {
            importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
        }
    }

    public static void ApplyRescueTransitionSlices(TextureImporter importer)
    {
        if (importer == null) return;

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null) return;

        dataProvider.InitSpriteEditorDataProvider();
        SpriteRect[] existing = dataProvider.GetSpriteRects();
        SpriteRect[] targetRects = BuildRescueSpriteRects(existing);
        dataProvider.SetSpriteRects(targetRects);
        dataProvider.Apply();
    }

    public static SpriteRect[] BuildRescueSpriteRects(SpriteRect[] existingRects = null)
    {
        var specs = new (string name, Rect rect, Vector2 pivot, SpriteAlignment alignment)[]
        {
            // Row 1: Volunteer_Walk_0..4 (5 frames, Pivot Bottom)
            ("Volunteer_Walk_0", new Rect(258, 499, 65, 140), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Volunteer_Walk_1", new Rect(389, 499, 82, 140), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Volunteer_Walk_2", new Rect(532, 499, 66, 141), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Volunteer_Walk_3", new Rect(664, 499, 79, 140), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Volunteer_Walk_4", new Rect(801, 499, 74, 140), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),

            // Row 2: Volunteer_Assist_0..3 (4 frames, Pivot Bottom)
            ("Volunteer_Assist_0", new Rect(251, 342, 88, 127), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Volunteer_Assist_1", new Rect(385, 345, 90, 116), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Volunteer_Assist_2", new Rect(525, 345, 94, 112), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Volunteer_Assist_3", new Rect(662, 345, 97, 116), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),

            // Row 3: Success_Heart_0..4 (5 frames, Pivot Center)
            ("Success_Heart_0", new Rect(271, 232, 43, 44), new Vector2(0.5f, 0.5f), SpriteAlignment.Center),
            ("Success_Heart_1", new Rect(395, 225, 64, 66), new Vector2(0.5f, 0.5f), SpriteAlignment.Center),
            ("Success_Heart_2", new Rect(523, 212, 87, 86), new Vector2(0.5f, 0.5f), SpriteAlignment.Center),
            ("Success_Heart_3", new Rect(671, 206, 65, 98), new Vector2(0.5f, 0.5f), SpriteAlignment.Center),
            ("Success_Heart_4", new Rect(787, 200, 107, 110), new Vector2(0.5f, 0.5f), SpriteAlignment.Center),

            // Row 4: Rescue_Van_0..3 (4 frames, Pivot Bottom)
            ("Rescue_Van_0", new Rect(232, 45, 167, 110), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Rescue_Van_1", new Rect(424, 45, 168, 113), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Rescue_Van_2", new Rect(601, 45, 186, 113), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
            ("Rescue_Van_3", new Rect(801, 45, 190, 113), new Vector2(0.5f, 0f), SpriteAlignment.BottomCenter),
        };

        SpriteRect[] result = new SpriteRect[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            GUID spriteId = GUID.Generate();
            if (existingRects != null)
            {
                for (int j = 0; j < existingRects.Length; j++)
                {
                    if (existingRects[j].name == specs[i].name)
                    {
                        spriteId = existingRects[j].spriteID;
                        break;
                    }
                }
            }

            result[i] = new SpriteRect
            {
                name = specs[i].name,
                rect = specs[i].rect,
                pivot = specs[i].pivot,
                alignment = specs[i].alignment,
                spriteID = spriteId
            };
        }

        return result;
    }
}
#endif
