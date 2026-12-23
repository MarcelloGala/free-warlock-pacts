using System.Collections.Generic;
using FreeWarlockPacts.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>
    /// Da <see cref="DioramaChunk"/> (dati puri) a mesh di Unity. L'asse d del diorama (verso chi guarda) diventa -z.
    /// </summary>
    public static class DioramaMeshes
    {
        /// <summary>Una mesh ancora da caricare: solo array, si prepara su un altro thread.</summary>
        public sealed class Data
        {
            public string Name;
            public Vector3[] Pos, Normal;
            public Vector2[] Uv;
            public Vector4[] Extra;
            public Color[] Color;
            public Bounds Bounds;

            /// <summary>Sul thread principale: passa i dati alla scheda video.</summary>
            public Mesh Upload()
            {
                var mesh = new Mesh { name = Name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(Pos);
                if (Normal != null) mesh.SetNormals(Normal);
                mesh.SetUVs(0, Uv);
                if (Extra != null) mesh.SetUVs(1, Extra);
                if (Color != null) mesh.SetColors(Color);
                mesh.SetTriangles(QuadIndices(Pos.Length / 4), 0, false);
                mesh.bounds = Bounds;
                mesh.UploadMeshData(true);
                return mesh;
            }

            internal Data Fit()
            {
                if (Pos.Length == 0) return this;
                Vector3 min = Pos[0], max = Pos[0];
                foreach (var p in Pos)
                {
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
                Bounds = new Bounds((min + max) * 0.5f, max - min);
                return this;
            }
        }

        public static Data From(DioramaMesh m, string name)
        {
            var n = m.Pos.Count / 3;
            var pos = new Vector3[n];
            var nor = new Vector3[n];
            var uv = new Vector2[n];
            for (var i = 0; i < n; i++)
            {
                pos[i] = new Vector3(m.Pos[i * 3], m.Pos[i * 3 + 1], -m.Pos[i * 3 + 2]);
                nor[i] = new Vector3(m.Normal[i * 3], m.Normal[i * 3 + 1], -m.Normal[i * 3 + 2]);
                uv[i] = new Vector2(m.Uv[i * 2], m.Uv[i * 2 + 1]);
            }
            return new Data { Name = name, Pos = pos, Normal = nor, Uv = uv }.Fit();
        }

        /// <summary>Un pezzo di un luogo della Fase 1: triangoli sciolti.</summary>
        public static Mesh From(Core.PhaseOne.PlaceModel.Piece p, string name)
        {
            var pos = new Vector3[p.Count];
            var nor = new Vector3[p.Count];
            var uv = new Vector2[p.Count];
            var ix = new int[p.Count];
            for (var i = 0; i < p.Count; i++)
            {
                pos[i] = new Vector3(p.Positions[i * 3], p.Positions[i * 3 + 1], -p.Positions[i * 3 + 2]);
                nor[i] = new Vector3(p.Normals[i * 3], p.Normals[i * 3 + 1], -p.Normals[i * 3 + 2]);
                uv[i] = new Vector2(p.Uvs[i * 2], p.Uvs[i * 2 + 1]);
                ix[i] = i;
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(ix, 0, true);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static int[] QuadIndices(int quads)
        {
            var ix = new int[quads * 6];
            for (var q = 0; q < quads; q++)
            {
                var v = q * 4;
                var i = q * 6;
                ix[i] = v; ix[i + 1] = v + 1; ix[i + 2] = v + 2;
                ix[i + 3] = v; ix[i + 4] = v + 2; ix[i + 5] = v + 3;
            }
            return ix;
        }

        /// <summary>Le assi e i parapetti dei ponti.</summary>
        public static Data Wood(List<DioramaBox> boxes)
        {
            var m = new DioramaMesh();
            foreach (var b in boxes)
            {
                float x0 = b.X - b.W / 2, x1 = b.X + b.W / 2, y0 = b.Y - b.H / 2, y1 = b.Y + b.H / 2, d0 = b.D - b.Depth / 2, d1 = b.D + b.Depth / 2;
                Face(m, 0, 1, 0, x0, y1, d0, x1, y1, d0, x1, y1, d1, x0, y1, d1);
                Face(m, 0, 0, 1, x0, y1, d1, x1, y1, d1, x1, y0, d1, x0, y0, d1);
                Face(m, 0, 0, -1, x1, y1, d0, x0, y1, d0, x0, y0, d0, x1, y0, d0);
                Face(m, 1, 0, 0, x1, y1, d1, x1, y1, d0, x1, y0, d0, x1, y0, d1);
                Face(m, -1, 0, 0, x0, y1, d0, x0, y1, d1, x0, y0, d1, x0, y0, d0);
            }
            return From(m, "ponte");
        }

        private static void Face(DioramaMesh m, float nx, float ny, float nd, float ax, float ay, float ad, float bx, float by, float bd, float cx, float cy, float cd, float ex, float ey, float ed)
        {
            void V(float x, float y, float d)
            {
                m.Pos.Add(x); m.Pos.Add(y); m.Pos.Add(d);
                m.Normal.Add(nx); m.Normal.Add(ny); m.Normal.Add(nd);
                m.Uv.Add(nx != 0 ? d : x);
                m.Uv.Add(ny != 0 ? d : y);
            }
            V(ax, ay, ad); V(bx, by, bd); V(cx, cy, cd); V(ex, ey, ed);
        }

        /// <summary>Raccoglie sagome in piedi (shader FWP/Sagoma) in una sola mesh.</summary>
        public sealed class Standing
        {
            private readonly List<Vector3> _pos = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<Vector4> _pivot = new List<Vector4>();
            private readonly List<Color> _color = new List<Color>();

            /// <param name="foot">Quanto della sagoma sta sotto la base (righe vuote sotto i piedi), in unità.</param>
            /// <param name="lean">Quanto è piegata all'indietro (radianti), per i luoghi che si guardano dall'alto.</param>
            public void Add(float x, float y, float d, float w, float h, float foot, Rect uv, bool flip, float shade, float lean = 0)
            {
                float cos = Mathf.Cos(lean), sin = Mathf.Sin(lean);
                var root = new Vector3(x, y, -d);
                float u0 = flip ? uv.xMax : uv.xMin, u1 = flip ? uv.xMin : uv.xMax;
                void V(float ox, float oy, float u, float v)
                {
                    _pos.Add(root + new Vector3(ox, oy * cos, oy * sin));
                    _uv.Add(new Vector2(u, v));
                    _pivot.Add(new Vector4(root.x, root.y, root.z, ox));
                    _color.Add(new Color(shade, shade, shade, 1));
                }
                V(-w / 2, h - foot, u0, uv.yMax);
                V(w / 2, h - foot, u1, uv.yMax);
                V(w / 2, -foot, u1, uv.yMin);
                V(-w / 2, -foot, u0, uv.yMin);
            }

            public bool Empty => _pos.Count == 0;

            public Data Build(string name)
            {
                var data = new Data { Name = name, Pos = _pos.ToArray(), Uv = _uv.ToArray(), Extra = _pivot.ToArray(), Color = _color.ToArray() }.Fit();
                // L'ombra si gira attorno alla base: la scatola va allargata anche in profondità.
                data.Bounds.Expand(new Vector3(0, 0, 6));
                return data;
            }
        }

        /// <summary>Quadrati nel piano dello schermo per raggi e aloni (shader FWP/Luce).</summary>
        public static Data Cards(List<(Vector3 at, float w, float h, float tilt)> cards, string name)
        {
            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            foreach (var (at, w, h, tilt) in cards)
            {
                float cos = Mathf.Cos(tilt * Mathf.Deg2Rad), sin = Mathf.Sin(tilt * Mathf.Deg2Rad);
                Vector3 Turn(float x, float y) => new Vector3(x * cos - y * sin, x * sin + y * cos, 0);
                pos.Add(at + Turn(-w / 2, h / 2)); uv.Add(new Vector2(0, 1));
                pos.Add(at + Turn(w / 2, h / 2)); uv.Add(new Vector2(1, 1));
                pos.Add(at + Turn(w / 2, -h / 2)); uv.Add(new Vector2(1, 0));
                pos.Add(at + Turn(-w / 2, -h / 2)); uv.Add(new Vector2(0, 0));
            }
            return new Data { Name = name, Pos = pos.ToArray(), Uv = uv.ToArray() }.Fit();
        }

        /// <summary>Granelli di pulviscolo: li muove e li ripete lo shader.</summary>
        public static Data Dust(int count)
        {
            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            var extra = new List<Vector4>();
            for (var i = 0; i < count; i++)
            {
                float R(int salt) => (float)WorldGrid.Rand(i, 0, salt);
                var at = new Vector3(R(401) * 24f, 0.2f + R(402) * 4.5f, -6f + R(403) * 12f);
                foreach (var c in new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                {
                    pos.Add(at);
                    uv.Add(c * 0.5f + new Vector2(0.5f, 0.5f));
                    extra.Add(new Vector4(c.x, c.y, R(404) * 6.3f, 0.3f + R(405)));
                }
            }
            return new Data
            {
                Name = "pulviscolo", Pos = pos.ToArray(), Uv = uv.ToArray(), Extra = extra.ToArray(), Bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f)
            };
        }
    }
}
