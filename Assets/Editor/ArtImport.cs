using UnityEditor;
public sealed class ArtImport : AssetPostprocessor {
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/"))return;
        var t=(TextureImporter)assetImporter;
        t.npotScale=TextureImporterNPOTScale.None;
        t.mipmapEnabled=false;
        t.maxTextureSize=2048;
        t.textureCompression=TextureImporterCompression.Uncompressed;
        t.alphaIsTransparency=assetPath.EndsWith("Atlas.png")||assetPath.EndsWith("Riders.png")||assetPath.EndsWith("Ui.png");
        t.wrapMode=UnityEngine.TextureWrapMode.Clamp;
    }
}
