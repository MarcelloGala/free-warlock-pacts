using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Un luogo della Fase 1 (cripta, strada, sogno, Gormash, locanda) già costruito: forme, texture, luci e piante.
    /// I file in Resources/Luoghi li scrive tools/luoghi/esporta.js dalla demo HTML approvata, così in Unity i luoghi sono gli stessi.
    /// Dati puri, senza Unity. Misure: x a destra, y in alto, d verso chi guarda.
    /// </summary>
    public sealed class PlaceModel
    {
        public const int Version = 1;

        public enum Kind
        {
            Lit,
            /// <summary>Resta del suo colore con qualunque luce.</summary>
            Unlit,
            /// <summary>Con la luce, e bucato dove la texture è trasparente.</summary>
            Cutout,
            Transparent,
            Water
        }

        public sealed class Texture
        {
            public string Name;
            public bool Repeat;
            public byte[] Png;
        }

        public sealed class Material
        {
            public string Name;
            public Kind Kind;
            /// <summary>Indice in <see cref="Textures"/>, -1 = solo il colore.</summary>
            public int Texture;
            /// <summary>Colore lineare rgba.</summary>
            public float[] Color;
            public float[] Glow;
        }

        /// <summary>Una parte che si muove, o che si accende e si spegne.</summary>
        public sealed class Node
        {
            public string Name;
            public int Parent;
            public float[] Position, Rotation, Scale;
        }

        /// <summary>Triangoli sciolti con lo stesso materiale, nelle misure della parte a cui appartengono.</summary>
        public sealed class Piece
        {
            /// <summary>Indice in <see cref="Nodes"/>, -1 = non si muove.</summary>
            public int Node;
            public int Material;
            public bool Casts, Receives;
            public int Count;
            public float[] Positions, Normals, Uvs;
        }

        /// <summary>Un disegno in piedi: alberi, cespugli, sassi.</summary>
        public struct Plant
        {
            public int Texture;
            public float X, Y, D, Scale, Shade, Flip, Width, Top, Foot;
        }

        public struct Light
        {
            public int Node;
            public float X, Y, D, R, G, B, Power, Range;
            public bool Flicker;
            /// <summary>Quanto è accesa di giorno (0-1); di notte tutte arrivano a 1.</summary>
            public float Always;
        }

        public struct Flame
        {
            public int Node;
            public float X, Y, D, Size, Always;
        }

        public readonly List<Texture> Textures = new List<Texture>();
        public readonly List<Material> Materials = new List<Material>();
        public readonly List<Node> Nodes = new List<Node>();
        public readonly List<Piece> Pieces = new List<Piece>();
        public readonly List<Plant> Plants = new List<Plant>();
        public readonly List<Light> Lights = new List<Light>();
        public readonly List<Flame> Flames = new List<Flame>();
        /// <summary>Le cime dei camini, da cui esce il fumo.</summary>
        public readonly List<Spot3> Chimneys = new List<Spot3>();

        public static PlaceModel Load(byte[] file)
        {
            using var zip = new GZipStream(new MemoryStream(file), CompressionMode.Decompress);
            using var all = new MemoryStream();
            zip.CopyTo(all);
            all.Position = 0;
            using var r = new BinaryReader(all);
            var version = r.ReadInt32();
            if (version != Version) throw new InvalidDataException($"Luogo scritto con la versione {version}, qui si legge la {Version}: rilancia tools/luoghi/esporta.js.");
            var m = new PlaceModel();
            for (var n = r.ReadInt32(); n > 0; n--) m.Textures.Add(new Texture { Name = Text(r), Repeat = r.ReadByte() != 0, Png = Data(r) });
            for (var n = r.ReadInt32(); n > 0; n--)
                m.Materials.Add(new Material { Name = Text(r), Kind = (Kind)r.ReadByte(), Texture = r.ReadInt32(), Color = Floats(r, 4), Glow = Floats(r, 3) });
            for (var n = r.ReadInt32(); n > 0; n--)
                m.Nodes.Add(new Node { Name = Text(r), Parent = r.ReadInt32(), Position = Floats(r, 3), Rotation = Floats(r, 4), Scale = Floats(r, 3) });
            for (var n = r.ReadInt32(); n > 0; n--)
            {
                var p = new Piece { Node = r.ReadInt32(), Material = r.ReadInt32() };
                var flags = r.ReadByte();
                p.Casts = (flags & 1) != 0;
                p.Receives = (flags & 2) != 0;
                p.Count = r.ReadInt32();
                p.Positions = Floats(r, p.Count * 3);
                p.Normals = new float[p.Count * 3];
                for (var i = 0; i < p.Normals.Length; i++) p.Normals[i] = r.ReadSByte() / 127f;
                p.Uvs = Floats(r, p.Count * 2);
                m.Pieces.Add(p);
            }
            for (var n = r.ReadInt32(); n > 0; n--)
            {
                var texture = r.ReadInt32();
                var f = Floats(r, 9);
                m.Plants.Add(new Plant { Texture = texture, X = f[0], Y = f[1], D = f[2], Scale = f[3], Shade = f[4], Flip = f[5], Width = f[6], Top = f[7], Foot = f[8] });
            }
            for (var n = r.ReadInt32(); n > 0; n--)
            {
                var node = r.ReadInt32();
                var f = Floats(r, 10);
                m.Lights.Add(new Light { Node = node, X = f[0], Y = f[1], D = f[2], R = f[3], G = f[4], B = f[5], Power = f[6], Range = f[7], Flicker = f[8] > 0, Always = f[9] });
            }
            for (var n = r.ReadInt32(); n > 0; n--)
            {
                var node = r.ReadInt32();
                var f = Floats(r, 5);
                m.Flames.Add(new Flame { Node = node, X = f[0], Y = f[1], D = f[2], Size = f[3], Always = f[4] });
            }
            for (var n = r.ReadInt32(); n > 0; n--) m.Chimneys.Add(new Spot3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
            return m;
        }

        private static byte[] Data(BinaryReader r) => r.ReadBytes(r.ReadInt32());
        private static string Text(BinaryReader r) => Encoding.UTF8.GetString(Data(r));

        private static float[] Floats(BinaryReader r, int n)
        {
            var f = new float[n];
            for (var i = 0; i < n; i++) f[i] = r.ReadSingle();
            return f;
        }
    }

    /// <summary>Un punto nello spazio di un luogo: x a destra, y in alto, d verso chi guarda.</summary>
    public readonly struct Spot3
    {
        public readonly float X, Y, D;

        public Spot3(float x, float y, float d)
        {
            X = x;
            Y = y;
            D = d;
        }
    }
}
