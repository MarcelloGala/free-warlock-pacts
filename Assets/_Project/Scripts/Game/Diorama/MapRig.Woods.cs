#if FWP_URP
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>
    /// I boschi visti da lontano: gli stessi alberi dei riquadri, negli stessi posti, con poche facce e uniti a zone in una mesh sola.
    /// </summary>
    public sealed partial class MapRig
    {
        /// <summary>Punti per cella della terra vista da lontano.</summary>
        private const int Finer = 2;
        /// <summary>Distese per lato di una zona di bosco.</summary>
        private const int WoodSide = 6;

        private sealed class Wood
        {
            public Vector3[] Pos, Normal;
            public Vector2[] Uv, Foot;
            public Color32[] Color;
            public int[] Ix;
        }

        /// <summary>Una chioma fatta di anelli sovrapposti: ogni punto ha posizione, normale e colore.</summary>
        private sealed class Crown
        {
            public readonly List<Vector3> Pos = new List<Vector3>(), Normal = new List<Vector3>();
            public readonly List<Color32> Color = new List<Color32>();
            public readonly List<int> Ix = new List<int>();

            /// <summary>Un anello dopo l'altro dal basso, poi la punta.</summary>
            public Crown Stack(int sides, float tip, Color color, params (float r, float y)[] rings)
            {
                var first = Pos.Count;
                for (var k = 0; k < rings.Length; k++)
                for (var i = 0; i < sides; i++)
                {
                    var a = i * Mathf.PI * 2 / sides;
                    var next = k + 1 < rings.Length ? rings[k + 1] : (r: 0, y: tip);
                    var slope = (rings[k].r - next.r) / Mathf.Max(0.01f, next.y - rings[k].y);
                    Add(new Vector3(Mathf.Cos(a) * rings[k].r, rings[k].y, Mathf.Sin(a) * rings[k].r), new Vector3(Mathf.Cos(a), Mathf.Max(-0.3f, slope), Mathf.Sin(a)).normalized, color);
                    var (p, q) = (first + k * sides + i, first + k * sides + (i + 1) % sides);
                    if (k + 1 < rings.Length) Ix.AddRange(new[] { p, p + sides, q, q, p + sides, q + sides });
                    else Ix.AddRange(new[] { p, first + rings.Length * sides, q });
                }
                Add(new Vector3(0, tip, 0), Vector3.up, color);
                return this;
            }

            private void Add(Vector3 pos, Vector3 normal, Color color)
            {
                Pos.Add(pos);
                Normal.Add(normal);
                Color.Add(color);
            }
        }

        private static Crown CrownOf(MapTreeKind kind)
        {
            switch (kind)
            {
                case MapTreeKind.Abete:
                    return new Crown().Stack(5, 1.6f, new Color(0.17f, 0.32f, 0.21f), (0.72f, 0.4f)).Stack(5, 2.45f, new Color(0.22f, 0.39f, 0.25f), (0.52f, 1.1f));
                case MapTreeKind.Quercia:
                    return new Crown().Stack(6, 2.25f, new Color(0.23f, 0.40f, 0.12f), (0.55f, 0.75f), (0.86f, 1.2f), (0.52f, 1.95f));
                case MapTreeKind.Cespuglio:
                    return new Crown().Stack(5, 1, new Color(0.40f, 0.42f, 0.17f), (0.32f, 0.2f), (0.46f, 0.55f));
                default:
                    return new Crown().Stack(3, 2, new Color(0.31f, 0.26f, 0.25f), (0.14f, 0), (0.3f, 1.3f));
            }
        }

        private static void Plant(World world)
        {
            var land = world.Land;
            int zx = Mathf.CeilToInt(land.Width / (WoodSide * MapExpanse.Size)), zd = Mathf.CeilToInt(land.Depth / (WoodSide * MapExpanse.Size));
            world.Woods = new Wood[zx * zd];
            Parallel.For(0, zx * zd, z =>
            {
                var trees = new List<MapTree>();
                for (var j = 0; j < WoodSide; j++)
                for (var i = 0; i < WoodSide; i++) trees.AddRange(land.Forest(z % zx * WoodSide + i, z / zx * WoodSide + j, MapExpanse.Size, MapLand.Grow, 2));
                world.Woods[z] = Plant(trees);
            });
        }

        private static readonly Dictionary<MapTreeKind, Crown> Crowns = System.Enum.GetValues(typeof(MapTreeKind)).Cast<MapTreeKind>().ToDictionary(k => k, CrownOf);

        /// <summary>Tanti alberi in una mesh sola.</summary>
        private static Wood Plant(IReadOnlyList<MapTree> trees)
        {
            int points = 0, corners = 0;
            foreach (var t in trees) (points, corners) = (points + Crowns[t.Kind].Pos.Count, corners + Crowns[t.Kind].Ix.Count);
            var w = new Wood { Pos = new Vector3[points], Normal = new Vector3[points], Uv = new Vector2[points], Foot = new Vector2[points], Color = new Color32[points], Ix = new int[corners] };
            int v = 0, x = 0;
            foreach (var t in trees)
            {
                var c = Crowns[t.Kind];
                foreach (var k in c.Ix) w.Ix[x++] = v + k;
                float sin = Mathf.Sin(t.Turn), cos = Mathf.Cos(t.Turn);
                Vector3 Turn(Vector3 p) => new Vector3(p.x * cos + p.z * sin, p.y, p.z * cos - p.x * sin);
                for (var k = 0; k < c.Pos.Count; k++, v++)
                {
                    var p = Turn(c.Pos[k]) * t.Size;
                    w.Pos[v] = new Vector3(t.X + p.x, t.Y + p.y, -t.D + p.z);
                    w.Normal[v] = Turn(c.Normal[k]);
                    w.Uv[v] = new Vector2((p.x + p.z) / MapMesh.SkinSize, p.y / MapMesh.SkinSize);
                    w.Foot[v] = new Vector2(t.X, -t.D);
                    w.Color[v] = c.Color[k];
                }
            }
            return w;
        }

        private static Mesh Upload(Wood w)
        {
            var mesh = new Mesh { name = "boschi", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(w.Pos);
            mesh.SetNormals(w.Normal);
            mesh.SetUVs(0, w.Uv);
            mesh.SetUVs(1, w.Foot);
            mesh.SetColors(w.Color);
            mesh.SetTriangles(w.Ix, 0, true);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void ShowWoods(Wood[] woods)
        {
            var mat = Own(new Material(_treeMat) { hideFlags = HideFlags.DontSave, enableInstancing = false });
            mat.SetFloat("_Kind", 5);
            _middleWoodMat = Own(new Material(mat) { hideFlags = HideFlags.DontSave });
            _middleWoodMat.SetFloat("_Kind", 7);
            foreach (var w in woods)
                if (w.Pos.Length > 0) DioramaRig.Show(Child("boschi lontani"), Own(Upload(w)), mat, false, true);
        }
    }
}
#endif
