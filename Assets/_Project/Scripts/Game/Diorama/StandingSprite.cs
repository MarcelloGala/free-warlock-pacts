#if FWP_URP
using System.Collections.Generic;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Uno sprite in piedi dentro una scena 3D: un quadrato con la base ai piedi, da ridisegnare quando cambia il frame.</summary>
    public sealed class StandingSprite
    {
        public readonly GameObject Go;
        public readonly Material Mat;
        private readonly Mesh _mesh;
        private readonly Vector3[] _pos = new Vector3[4];
        private readonly Vector2[] _uv = new Vector2[4];
        private readonly List<Vector4> _pivot = new List<Vector4> { default, default, default, default };
        private readonly Color[] _color = new Color[4];

        public StandingSprite(GameObject go, Shader standing, bool castsShadow = true)
        {
            Go = go;
            _mesh = new Mesh { name = go.name, hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            Mat = new Material(standing) { hideFlags = HideFlags.DontSave };
            DioramaRig.Show(go, _mesh, Mat, castsShadow, false);
        }

        /// <param name="size">Ingrandimento rispetto alla misura naturale (32 pixel per unità).</param>
        public void Set(SpriteLibrary.Strip strip, int frame, bool flip, Color tint, float size = 1f)
        {
            // Le strisce PixelLab sono a 32 pixel per unità; i vecchi disegni a mano (32×32) si raddoppiano.
            var scale = (strip.Height == 32 && strip.Width == 32 ? 1.5f : 1f) * size / Diorama.Texels;
            float w = strip.Width * scale, h = strip.Height * scale, foot = strip.Foot * scale;
            float u0 = frame / (float)strip.Frames, u1 = (frame + 1) / (float)strip.Frames;
            if (flip) (u0, u1) = (u1, u0);
            _pos[0] = new Vector3(-w / 2, h - foot, 0);
            _pos[1] = new Vector3(w / 2, h - foot, 0);
            _pos[2] = new Vector3(w / 2, -foot, 0);
            _pos[3] = new Vector3(-w / 2, -foot, 0);
            _uv[0] = new Vector2(u0, 1);
            _uv[1] = new Vector2(u1, 1);
            _uv[2] = new Vector2(u1, 0);
            _uv[3] = new Vector2(u0, 0);
            for (var c = 0; c < 4; c++)
            {
                _pivot[c] = new Vector4(0, 0, 0, _pos[c].x);
                _color[c] = tint;
            }
            _mesh.vertices = _pos;
            _mesh.uv = _uv;
            _mesh.SetUVs(1, _pivot);
            _mesh.colors = _color;
            if (_mesh.GetIndexCount(0) == 0) _mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _mesh.bounds = new Bounds(new Vector3(0, h / 2, 0), new Vector3(w * 2, h * 2, w * 2));
            Mat.SetTexture("_BaseMap", strip.Texture);
        }

        public void Drop()
        {
            Object.Destroy(_mesh);
            Object.Destroy(Mat);
            Object.Destroy(Go);
        }
    }
}
#endif
