#if FWP_URP
using System.Collections.Generic;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Il sogno: le cose che galleggiano nel buio, mezze svanite, e la nebbia in cui si perdono.</summary>
    public sealed partial class PlaceRig
    {
        private sealed class Drifter
        {
            public StandingSprite Sprite;
            public SpriteLibrary.Strip Strip;
            public Vector3 At;
            public float Size, Phase;
        }

        private static readonly (string key, Vector3 at, float size)[] DreamThings =
        {
            ("sogno-luna", new Vector3(-6.4f, 0.9f, 8), 0.9f),
            ("sogno-letto", new Vector3(6.5f, 0.9f, 8), 0.85f),
            ("sogno-scala", new Vector3(5.7f, -2.4f, 5), 0.85f),
            ("sogno-orologio", new Vector3(-5.6f, -2.2f, 5), 0.7f)
        };

        /// <summary>Dove sta ogni banco di nebbia, quanto è largo e quanto si vede.</summary>
        private static readonly (Vector3 at, float wide, float alpha)[] MistBanks =
        {
            (new Vector3(0, 5.8f, 8.6f), 20, 0.6f), (new Vector3(-5.5f, 0.6f, 8.5f), 15, 0.5f), (new Vector3(5.8f, 0.2f, 8.4f), 16, 0.5f),
            (new Vector3(-3, -2.4f, 4.4f), 22, 0.45f), (new Vector3(4, -3, 3.8f), 22, 0.4f)
        };

        private readonly List<Drifter> _drifters = new List<Drifter>();
        private readonly List<GameObject> _mist = new List<GameObject>();
        private readonly List<Material> _mistMats = new List<Material>();
        private Texture2D _mistTex;

        private void BuildDream()
        {
            for (var i = 0; i < 2; i++)
            {
                var old = Place.Find("cosa" + i);
                if (old != null) old.gameObject.SetActive(false);
            }
            foreach (var (key, at, size) in DreamThings)
            {
                if (!SpriteLibrary.Has(key, "idle")) continue;
                var d = new Drifter { Sprite = new StandingSprite(Child(key), _shaders.Standing, false), Strip = SpriteLibrary.Get(key, "idle"), At = at, Size = size, Phase = _drifters.Count * 1.7f };
                d.Sprite.Mat.SetFloat("_Glow", 0.5f);
                _drifters.Add(d);
            }
            if (_mistTex == null) _mistTex = Mist();
            for (var i = 0; i < MistBanks.Length; i++)
            {
                if (_mistMats.Count <= i) _mistMats.Add(Sign(_mistTex, new Color(0.075f, 0.035f, 0.18f, MistBanks[i].alpha)));
                var go = Child("nebbia");
                DioramaRig.Show(go, _card, _mistMats[i], false, false);
                _mist.Add(go);
            }
        }

        private void TickDream(float t)
        {
            foreach (var d in _drifters)
            {
                d.Sprite.Set(d.Strip, (int)(t * d.Strip.Fps + d.Phase * 3) % d.Strip.Frames, false, Color.white, d.Size);
                d.Sprite.Go.transform.localPosition = d.At + new Vector3(Mathf.Sin(t * 0.21f + d.Phase) * 0.3f, Mathf.Sin(t * 0.5f + d.Phase) * 0.22f, 0);
                d.Sprite.Go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.33f + d.Phase) * 5);
            }
            for (var i = 0; i < _mist.Count; i++)
            {
                var (at, wide, alpha) = MistBanks[i];
                _mist[i].transform.localPosition = at + new Vector3(Mathf.Sin(t * 0.13f + i * 2.1f) * 1.6f, Mathf.Sin(t * 0.19f + i) * 0.3f, 0);
                _mist[i].transform.localScale = new Vector3(i % 2 == 0 ? wide : -wide, wide * 0.42f, 1);
                _mistMats[i].SetVector("_Tint", new Vector4(0.075f, 0.035f, 0.18f, alpha * (0.8f + 0.2f * Mathf.Sin(t * 0.4f + i * 1.3f))));
            }
        }

        private void ClearDream()
        {
            foreach (var d in _drifters) d.Sprite.Drop();
            foreach (var m in _mist) Destroy(m);
            _drifters.Clear();
            _mist.Clear();
        }

        /// <summary>Un banco di nebbia a pixel: pochi gradini di trasparenza, sfrangiato e più fitto al centro.</summary>
        private Texture2D Mist()
        {
            const int w = 128, h = 64;
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                float dx = (x - w / 2f) / (w / 2f), dy = (y - h / 2f) / (h / 2f);
                var puff = Mathf.PerlinNoise(x * 0.045f + 3, y * 0.09f + 7) * 0.65f + Mathf.PerlinNoise(x * 0.12f + 31, y * 0.2f + 5) * 0.35f;
                var a = Mathf.Clamp01((1 - Mathf.Sqrt(dx * dx + dy * dy)) * 1.5f) * Mathf.Clamp01(puff * 2.2f - 0.45f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Round(a * 7) / 7 * 255));
            }
            return Own(DioramaRig.Pixels(px, w, h, false));
        }
    }
}
#endif
