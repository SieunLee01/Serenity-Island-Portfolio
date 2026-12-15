using UnityEditor;

/// <summary>Import settings for flipbook sheets in Assets/MyFX/Textures.</summary>
public class MyFXTexturePostprocessor : AssetPostprocessor
{
    public const string Folder = "Assets/MyFX/Textures";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        Apply((TextureImporter)assetImporter);
    }

    public static bool Apply(TextureImporter ti)
    {
        bool changed = ti.textureType != TextureImporterType.Default
                       || !ti.alphaIsTransparency
                       || ti.mipmapEnabled
                       || ti.wrapMode != UnityEngine.TextureWrapMode.Clamp
                       || ti.maxTextureSize != 2048;
        ti.textureType = TextureImporterType.Default;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = true;
        ti.sRGBTexture = true;
        ti.mipmapEnabled = false; // avoids bleeding between flipbook cells
        ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        ti.filterMode = UnityEngine.FilterMode.Bilinear;
        ti.maxTextureSize = 2048;
        return changed;
    }
}
