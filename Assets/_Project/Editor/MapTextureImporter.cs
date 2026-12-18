using System;
using UnityEditor;
using UnityEngine;

namespace FreeWarlockPacts.EditorTools
{
    /// <summary>
    /// Le immagini della mappa del mondo (Assets/_Project/Resources/Map): pixel art a risoluzione nativa,
    /// leggibili da codice (la maschera delle foreste si legge pixel per pixel), senza riscalare a potenze di 2.
    /// </summary>
    public class MapTextureImporter : AssetPostprocessor
    {
        public const string Root = "Assets/_Project/Resources/Map/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.isReadable = true;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
