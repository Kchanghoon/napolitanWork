#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class NapolitanTextureAutoImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        string path = assetPath.Replace("\\", "/");
        bool isUi = path.StartsWith("Assets/Resources/UI/");
        bool isTheme = path.StartsWith("Assets/Resources/Themes/");
        if (!isUi && !isTheme) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.filterMode = FilterMode.Bilinear;
        importer.alphaIsTransparency = true;

        if (isUi && (path.Contains("btn_") || path.Contains("panel_") || path.Contains("gauge_bar_frame")))
        {
            if (importer.spriteBorder == Vector4.zero)
                importer.spriteBorder = new Vector4(28, 28, 28, 28);
        }
    }

    [MenuItem("Napolitan/Fix All Theme & UI Image Imports (이슈 4 해결)", false, 20)]
    public static void ReimportAllGameImages()
    {
        string[] folders = { "Assets/Resources/UI", "Assets/Resources/Themes" };
        int count = 0;

        foreach (var folder in folders)
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.maxTextureSize < 2048) { importer.maxTextureSize = 2048; changed = true; }

                if (changed)
                {
                    importer.SaveAndReimport();
                    count++;
                }
            }
        }

        AssetDatabase.Refresh();
        Debug.Log($"<color=#4ADE80>[NapolitanTextureAutoImporter] 이미지 Sprite/MipMap 검사 완료 (재임포트 {count}건).</color>");
    }
}
#endif
