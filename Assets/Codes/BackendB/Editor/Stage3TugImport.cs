using UnityEditor;
using UnityEngine;
namespace CookAndRun.Delivery.Editor
{
    sealed class Stage3TugImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(assetPath!="Assets/Resources/Stage3Tug/TugAtlas.png" && assetPath!="Assets/Resources/Stage3Tug/ChaseAtlas.png")return;
            var importer=(TextureImporter)assetImporter;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
        }
    }
}
