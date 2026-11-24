using UnityEditor;
using UnityEngine;

/// <summary>5번 신규 원화에만 적용. 기존 팀원의 임포트 설정은 변경하지 않는다.</summary>
public sealed class Stage5TextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/Stage5/") || !assetPath.Contains("/Resources/Stage5/")) return;
        var name=System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if (name != "DuelKitchen" && name != "Rival" && name != "Protagonist" &&
            name != "ProtagonistIdleWalkV4" && !name.StartsWith("ProtagonistRunV") &&
            !name.StartsWith("RivalRunV") && !name.StartsWith("RivalGauge") &&
            !name.Contains("KitchenIdleWalk") && !name.EndsWith("KitchenRun")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default; importer.isReadable = true;
        if (assetPath.EndsWith("/DuelKitchen.png") || assetPath.EndsWith("/Protagonist.png") || assetPath.EndsWith("/Rival.png") || assetPath.EndsWith("/ProtagonistIdleWalkV4.png") || name.EndsWith("KitchenIdleWalk"))
        { importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple; }
        importer.textureShape = TextureImporterShape.Texture2D;
        importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None; // 3×2 원본의 1536 폭을 2048로 늘려 자세가 찌그러지지 않게 한다.
        importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
