using UnityEditor;
using UnityEngine;

// 신규 직원/심판 시트만 런타임 프레임 분리에 맞춰 가져온다. 팀원의 기존 텍스처 설정에는 적용하지 않는다.
public sealed class Stage5FoulTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Stage5/Fouls/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default; importer.isReadable = true;
        importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point;
        importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048;
    }
}
