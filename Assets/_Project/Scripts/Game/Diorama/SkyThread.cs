#if FWP_URP
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Un filo della Tessitrice che scende dal cielo su un luogo di Gormash e vibra finché lì succede qualcosa.</summary>
    public sealed class SkyThread
    {
        private const int Joints = 26;
        private const float Rise = 15, Width = 0.05f;

        private readonly GameObject _go;
        private readonly Mesh _mesh;
        private readonly Vector3[] _pos = new Vector3[Joints * 4];
        private readonly Vector3 _from;

        /// <param name="from">La punta in basso.</param>
        public SkyThread(GameObject go, Vector3 from, Material mat)
        {
            _go = go;
            _from = from;
            _mesh = new Mesh { name = "filo", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            _mesh.vertices = _pos;
            _mesh.uv = new Vector2[_pos.Length];
            var ix = new int[Joints * 6];
            for (var q = 0; q < Joints; q++)
            {
                int v = q * 4, i = q * 6;
                ix[i] = v; ix[i + 1] = v + 1; ix[i + 2] = v + 2;
                ix[i + 3] = v; ix[i + 4] = v + 2; ix[i + 5] = v + 3;
            }
            _mesh.triangles = ix;
            _mesh.bounds = new Bounds(from + Vector3.up * Rise / 2, Vector3.one * Rise * 2);
            DioramaRig.Show(go, _mesh, mat, false, false);
        }

        public void Tick(float t)
        {
            Vector3 Joint(float u)
            {
                var sway = Mathf.Sin(u * Mathf.PI);
                return _from + new Vector3(Mathf.Sin(t * 31 + u * 9) * 0.09f * sway, u * Rise, -Mathf.Cos(t * 27 + u * 7) * 0.05f * sway + u * 1.2f);
            }
            for (var i = 0; i < Joints; i++)
            {
                Vector3 a = Joint(i / (float)Joints), b = Joint((i + 1) / (float)Joints), dir = b - a;
                // Ogni tanto corre su un nodo di luce più grosso.
                var side = new Vector3(dir.y, -dir.x, 0).normalized * (Width * (1 + 1.6f * Mathf.Max(0, Mathf.Sin(i / (float)Joints * 9 + t * 5) - 0.7f)));
                _pos[i * 4] = a - side;
                _pos[i * 4 + 1] = a + side;
                _pos[i * 4 + 2] = b + side;
                _pos[i * 4 + 3] = b - side;
            }
            _mesh.vertices = _pos;
        }

        public void Drop()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_go);
        }
    }
}
#endif
