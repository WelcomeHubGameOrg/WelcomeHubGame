using UnityEditor;
using UnityEngine;

// Editor script: every PNG in a "Resources/BottleReturn" folder is imported as a Sprite automatically,
// so you only have to drop the pictures in, no import settings to click.
// This file must stay inside a folder called "Editor".
public class BottleReturnSpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/BottleReturn/"))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 2048;

        // the rounded rectangle used for buttons and cards is stretched in 9 parts
        if (assetPath.EndsWith("ui_round.png"))
        {
            importer.spriteBorder = new Vector4(40f, 40f, 40f, 40f);
        }
    }
}
