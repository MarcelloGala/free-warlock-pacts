using System.Collections.Generic;
using System.Text;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using UnityEngine;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Sopra il terreno: le province (confini, colore del Lord che le tiene) e la nebbia sui luoghi che il giocatore
    /// non conosce ancora. Si ridisegna solo quando cambiano padroni o luoghi scoperti.
    /// </summary>
    public sealed class ProvinceOverlay
    {
        private const uint FogColor = 0x0e0b14;

        public Texture2D Texture { get; private set; }
        private string _signature;
        private uint[] _px;
        private Color32[] _colors;
        private bool[] _visible;
        private bool[] _provinceVisible;

        /// <summary>Vero se la cella si vede (niente nebbia). Senza griglia è tutto visibile.</summary>
        public bool CellVisible(int cell) => _visible == null || cell < 0 || cell >= _visible.Length || _visible[cell];

        /// <summary>Aggiorna la texture se serve. Torna vero se è cambiata.</summary>
        public bool Update(GameState s, bool fog)
        {
            var g = s.Map.Grid;
            if (g?.Province == null) return false;
            var sb = new StringBuilder(fog ? "f" : "n");
            foreach (var id in g.ProvinceSites)
            {
                var r = s.Map.Get(id);
                sb.Append(r?.OwnerLordId ?? "-").Append(fog && s.Discovered.Contains(id) ? '+' : '.');
            }
            var signature = sb.ToString();
            if (signature == _signature && Texture != null) return false;
            _signature = signature;
            Build(s, g, fog);
            return true;
        }

        private void Build(GameState s, WorldGrid g, bool fog)
        {
            var w = g.W;
            var h = g.H;
            var n = w * h;
            _px ??= new uint[n];
            _visible ??= new bool[n];
            var sites = g.ProvinceSites;
            _provinceVisible = new bool[sites.Count];
            var owners = new uint?[sites.Count];
            for (var p = 0; p < sites.Count; p++)
            {
                var r = s.Map.Get(sites[p]);
                _provinceVisible[p] = !fog || s.Discovered.Contains(sites[p]);
                var lord = r != null ? s.Lord(r.OwnerLordId) : null;
                if (lord != null) owners[p] = WorldGrid.ParseColor(lord.ColorHex) & 0xffffff;
            }

            for (var i = 0; i < n; i++)
            {
                var p = g.Province[i] >= 0 ? g.Province[i] : g.SeaProvince[i];
                _visible[i] = p >= 0 ? _provinceVisible[p] : !fog;
            }

            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var i = y * w + x;
                if (!_visible[i])
                {
                    // Bordo della nebbia sfumato a scacchi: due celle di passaggio.
                    var near = NearVisible(w, h, x, y, 2);
                    var alpha = near == 1 ? ((x + y) % 2 == 0 ? 150u : 215u) : near == 2 ? 215u : 245u;
                    _px[i] = (alpha << 24) | FogColor;
                    continue;
                }
                var p = g.Province[i];
                if (p < 0)
                {
                    _px[i] = 0;
                    continue;
                }
                var owner = owners[p];
                var border = IsBorder(g, x, y, p);
                if (border && owner.HasValue) _px[i] = 0xe6000000u | owner.Value;
                else if (border) _px[i] = (x + y) % 2 == 0 ? 0x5a1a1220u : 0u;
                else if (owner.HasValue) _px[i] = 0x48000000u | owner.Value;
                else _px[i] = 0;
            }

            if (Texture == null)
                Texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _colors = WorldAssets.ToColors(w, h, _px, _colors);
            Texture.SetPixels32(_colors);
            Texture.Apply(false);
        }

        /// <summary>Distanza (1..r) dalla cella visibile più vicina, 0 se non ce n'è entro r.</summary>
        private int NearVisible(int w, int h, int x, int y, int r)
        {
            for (var d = 1; d <= r; d++)
            for (var dy = -d; dy <= d; dy++)
            for (var dx = -d; dx <= d; dx++)
            {
                var nx = x + dx;
                var ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                if (_visible[ny * w + nx]) return d;
            }
            return 0;
        }

        private static bool IsBorder(WorldGrid g, int x, int y, int p)
        {
            bool Other(int nx, int ny) => g.IsLand(nx, ny) && g.Province[ny * g.W + nx] != p;
            return Other(x + 1, y) || Other(x - 1, y) || Other(x, y + 1) || Other(x, y - 1);
        }

        /// <summary>Il luogo è sotto la nebbia?</summary>
        public static bool Hidden(GameState s, string regionId) =>
            s.Map.Grid != null && regionId != null && !s.Discovered.Contains(regionId);
    }
}
