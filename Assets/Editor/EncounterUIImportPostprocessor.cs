#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically imports extracted Encounter UI pixel-art PNGs with Point filtering,
/// Uncompressed quality, and 9-slice borders for frames and choice bars.
/// </summary>
public class EncounterUIImportPostprocessor : AssetPostprocessor
{
    private const string EncounterUiPrefix = "Assets/Resources/UI/Encounter/";

    private void OnPreprocessTexture()
    {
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
}
#endif
