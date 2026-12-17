using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace FreeWarlockPacts.EditorTools
{
    /// <summary>
    /// Imports every PNG under Assets/_Project/Resources/Sprites as pixel art
    /// (PPU 32, Point, uncompressed). Files named *_WxH.png are horizontal
    /// strips: they are sliced into WxH frames with a bottom-center pivot.
    /// Needs the com.unity.2d.sprite package.
    /// </summary>
    public class PixelArtSpriteImporter : AssetPostprocessor
    {
        public const string Root = "Assets/_Project/Resources/Sprites/";
        public const int PixelsPerUnit = 32;
        static readonly Regex FrameSize = new Regex(@"_(\d+)x(\d+)\.png$", RegexOptions.IgnoreCase);

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spritePixelsPerUnit = PixelsPerUnit;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;

            var m = FrameSize.Match(assetPath);
            if (!m.Success)
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                return;
            }
            int fw = int.Parse(m.Groups[1].Value);
            int fh = int.Parse(m.Groups[2].Value);
            var (w, _) = ReadPngSize(assetPath);
            if (fw <= 0 || w < fw) return;

            ti.spriteImportMode = SpriteImportMode.Multiple;
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();

            var existing = dp.GetSpriteRects();
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            var rects = new List<SpriteRect>();
            for (int i = 0; i < w / fw; i++)
            {
                string name = $"{baseName}_{i}";
                var r = Array.Find(existing, e => e.name == name)
                        ?? new SpriteRect { name = name, spriteID = GUID.Generate() };
                r.rect = new Rect(i * fw, 0, fw, fh);
                r.alignment = SpriteAlignment.BottomCenter;
                r.pivot = new Vector2(0.5f, 0f);
                rects.Add(r);
            }
            dp.SetSpriteRects(rects.ToArray());

            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names != null)
            {
                var pairs = new List<SpriteNameFileIdPair>();
                foreach (var r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
                names.SetNameFileIdPairs(pairs);
            }
            dp.Apply();
        }

        static (int w, int h) ReadPngSize(string path)
        {
            var b = new byte[24];
            using (var f = File.OpenRead(path)) f.Read(b, 0, 24);
            int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
            int h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
            return (w, h);
        }
    }

    /// <summary>Menu FWP > Genera animazioni sprite: one AnimationClip per strip, from sprites_index.json.</summary>
    public static class SpriteAnimationBuilder
    {
        [Serializable] class Entry { public string file; public string anim; public int frames; public int fps; public bool loop; }
        [Serializable] class Index { public Entry[] items; }

        [MenuItem("FWP/Genera animazioni sprite")]
        public static void Build()
        {
            string indexPath = PixelArtSpriteImporter.Root + "sprites_index.json";
            if (!File.Exists(indexPath)) { Debug.LogError("Manca " + indexPath); return; }
            var index = JsonUtility.FromJson<Index>("{\"items\":" + File.ReadAllText(indexPath) + "}");
            int made = 0;
            foreach (var e in index.items)
            {
                string png = PixelArtSpriteImporter.Root + e.file;
                var sprites = new List<Sprite>();
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(png))
                    if (o is Sprite s) sprites.Add(s);
                if (sprites.Count == 0) { Debug.LogWarning("Nessuno sprite in " + png); continue; }
                sprites.Sort((a, b) => FrameNumber(a.name).CompareTo(FrameNumber(b.name)));

                var clip = new AnimationClip { frameRate = e.fps };
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var keys = new ObjectReferenceKeyframe[sprites.Count + 1];
                for (int i = 0; i < sprites.Count; i++)
                    keys[i] = new ObjectReferenceKeyframe { time = i / (float)e.fps, value = sprites[i] };
                // hold the last frame for its full duration
                keys[sprites.Count] = new ObjectReferenceKeyframe { time = sprites.Count / (float)e.fps, value = sprites[sprites.Count - 1] };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = e.loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                string clipPath = Path.ChangeExtension(png, null) + ".anim";
                AssetDatabase.DeleteAsset(clipPath);
                AssetDatabase.CreateAsset(clip, clipPath);
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"FWP: create {made} animazioni.");
        }

        static int FrameNumber(string name)
        {
            int i = name.LastIndexOf('_');
            return i >= 0 && int.TryParse(name.Substring(i + 1), out int n) ? n : 0;
        }
    }
}
