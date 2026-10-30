using UnityEditor;
using UnityEngine;
/// <summary>포장 화면에서 복사해 사용하는 PNG에만 원본 비율/Point/무압축을 적용한다. 다른 팀원의 원본 importer는 변경하지 않는다.</summary>
public sealed class PackingTextureImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Packing/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true; importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 4096; importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
