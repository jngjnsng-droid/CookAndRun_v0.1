using UnityEditor;
using UnityEngine;

/// <summary>오프닝 원본 PNG만 Point/무압축으로 가져와 프레임 경계와 투명도를 보존한다.</summary>
public sealed class OpeningTextureImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/Tutorial/Opening/")) return;
        var importer = (TextureImporter)assetImporter;
        // 새 전화기/캐릭터 시트의 Sprite 분할 설정은 연결 도구가 소유한다.
        if (assetPath.EndsWith("ChefSigh.png") || assetPath.EndsWith("ChefResolve.png") || assetPath.EndsWith("SpeechBubble.png"))
            importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 4096;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
