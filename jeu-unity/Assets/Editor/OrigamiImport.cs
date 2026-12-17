// Réglages d'import des images du jeu.
// img/ : sans compression (anciens sprites) ; ui/ et jeu/ : maquettes de la créa, compressées (DXT crunch) pour garder un build léger.
using UnityEditor;
using UnityEngine;

public class OrigamiImport : AssetPostprocessor {
  void OnPreprocessTexture() {
    var ti = (TextureImporter)assetImporter;
    if (assetPath.Contains("Resources/ui/") || assetPath.Contains("Resources/jeu/")) {
      bool ui = assetPath.Contains("Resources/ui/");
      string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
      bool opaque = n.StartsWith("bg_") || n.StartsWith("fin_") || n == "volcan";
      ti.textureType = TextureImporterType.Default;
      ti.npotScale = TextureImporterNPOTScale.None;
      ti.alphaIsTransparency = !opaque;
      ti.alphaSource = opaque ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
      ti.sRGBTexture = true;
      ti.mipmapEnabled = !ui;
      ti.wrapMode = TextureWrapMode.Clamp;
      ti.filterMode = FilterMode.Bilinear;
      ti.maxTextureSize = 2048;
      ti.textureCompression = TextureImporterCompression.Compressed;
      ti.crunchedCompression = true;
      ti.compressionQuality = ui ? 85 : 75;
      ti.isReadable = false;
      var ps = ti.GetPlatformTextureSettings("WebGL");
      ps.overridden = true; ps.maxTextureSize = 2048; ps.crunchedCompression = true; ps.compressionQuality = ti.compressionQuality;
      ps.format = opaque ? TextureImporterFormat.DXT1Crunched : TextureImporterFormat.DXT5Crunched;
      ti.SetPlatformTextureSettings(ps);
      return;
    }
    if (!assetPath.Contains("Resources/img")) return;
    ti.textureType = TextureImporterType.Default;
    ti.npotScale = TextureImporterNPOTScale.None;
    ti.alphaIsTransparency = true;
    ti.sRGBTexture = true;
    bool small = assetPath.Contains("sprites") || assetPath.Contains("/obstacles/") || assetPath.Contains("/ui/");
    ti.mipmapEnabled = small;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.filterMode = FilterMode.Bilinear;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.maxTextureSize = 2048;
    ti.isReadable = assetPath.EndsWith("coeur.png");
  }
}
