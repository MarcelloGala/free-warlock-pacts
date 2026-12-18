using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Disegno di quadrati testurizzati con MeshGenerationContext (pixel art, atlanti, strip).</summary>
    public static class MeshDraw
    {
        /// <param name="uv">Porzione della texture, in 0..1 con v=0 in basso.</param>
        public static void Quad(MeshGenerationContext mgc, Rect rect, Color color, Texture2D texture, Rect uv)
        {
            var mesh = mgc.Allocate(4, 6, texture);
            // Se la texture finisce nell'atlante dinamico, le UV vanno rimappate nella sua regione.
            var reg = texture != null ? mesh.uvRegion : new Rect(0, 0, 1, 1);
            uv = new Rect(reg.x + uv.x * reg.width, reg.y + uv.y * reg.height, uv.width * reg.width, uv.height * reg.height);
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMax, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMin, uv.yMin) });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMin, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMin, uv.yMax) });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMin, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMax, uv.yMax) });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMax, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMax, uv.yMin) });
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(1);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(3);
            mesh.SetNextIndex(0);
        }

        /// <summary>Frame <paramref name="index"/> di una strip orizzontale di <paramref name="count"/> frame.</summary>
        public static Rect StripUv(int index, int count, bool flip = false)
        {
            var u0 = (float)index / count;
            var u1 = (float)(index + 1) / count;
            return flip ? new Rect(u1, 0, u0 - u1, 1) : new Rect(u0, 0, u1 - u0, 1);
        }

        /// <summary>Cella (col, riga dall'alto) di una griglia di celle quadrate.</summary>
        public static Rect GridUv(Texture2D tex, int col, int row, int cell)
        {
            var cols = tex.width / (float)cell;
            var rows = tex.height / (float)cell;
            return new Rect(col / cols, 1f - (row + 1) / rows, 1f / cols, 1f / rows);
        }
    }
}
