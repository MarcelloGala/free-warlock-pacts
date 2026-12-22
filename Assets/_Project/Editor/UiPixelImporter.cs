using System;
using UnityEditor;
using UnityEngine;

namespace FreeWarlockPacts.EditorTools
{
    /// <summary>
    /// Importa i PNG della UI pixel art (Assets/_Project/Resources/UI/Pixel, generati da tools/ui/genera_ui.py)
    /// come texture nitide: filtro Point, niente mipmap né compressione, così i bordi 9-slice restano puliti.
    /// </summary>
    public class UiPixelImporter : AssetPostprocessor
    {
        public const string Root = "Assets/_Project/Resources/UI/Pixel/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
