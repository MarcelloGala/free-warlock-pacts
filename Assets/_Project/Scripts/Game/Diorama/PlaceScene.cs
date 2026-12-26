#if FWP_URP
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>
    /// Un luogo della Fase 1 costruito in Unity da <see cref="PlaceModel"/>: mesh, materiali, piante, e le parti che si muovono.
    /// Non sa cosa ci succede dentro: lo anima e lo illumina <see cref="PlaceRig"/>.
    /// </summary>
    public sealed class PlaceScene
    {
        /// <summary>Quanto le piante di Gormash sono piegate all'indietro: il paese si guarda dall'alto.</summary>
        private const float TownLean = 0.22f;

        public sealed class Shaders
        {
            public Shader Terrain, Standing, Light, Sign, Water;
        }

        public readonly string Id;
        public readonly PlaceModel Model;
        /// <summary>Le regole del pavimento, se qui si combatte; null in paese e nelle case.</summary>
        public readonly Arena Arena;
        /// <summary>Il foglio per i segni a terra; null dove non si combatte.</summary>
        public readonly GroundMarks Marks;
        public readonly GameObject Root;
        /// <summary>I materiali della loro luce (finestre, braci, buio), con il colore di partenza e il nome.</summary>
        public readonly List<(Material mat, string name, Vector4 color)> Shining = new List<(Material, string, Vector4)>();
        public readonly List<Material> Waters = new List<Material>();

        private readonly Dictionary<string, Transform> _nodes = new Dictionary<string, Transform>();
        private readonly Dictionary<string, (Vector3 at, Quaternion turn)> _rest = new Dictionary<string, (Vector3, Quaternion)>();
        private readonly Transform[] _byIndex;
        private readonly Dictionary<string, Texture2D> _named = new Dictionary<string, Texture2D>();
        private readonly List<Object> _owned = new List<Object>();
        private readonly int _layer;

        /// <summary>La piazza e la sala dello scontro finale sono il paese e la casa del capo: stesso file, ma ci si combatte.</summary>
        private static string FileOf(string id) => id == "piazza" ? "gormash" : id == "salone" ? "capo" : CityMap.KindOf(id);

        /// <summary>Costruisce il luogo, o rende null se il file non c'è.</summary>
        public static PlaceScene Load(string id, Transform parent, int layer, Shaders shaders)
        {
            var name = FileOf(id);
            var file = Resources.Load<TextAsset>("Luoghi/" + name);
            if (file == null)
            {
                Debug.LogWarning($"[FWP] Manca Resources/Luoghi/{name}.bytes: si rifà con tools/luoghi/esporta.js.");
                return null;
            }
            var model = PlaceModel.Load(file.bytes);
            Resources.UnloadAsset(file);
            return new PlaceScene(id, model, parent, layer, shaders);
        }

        private PlaceScene(string id, PlaceModel model, Transform parent, int layer, Shaders shaders)
        {
            Id = id;
            Model = model;
            _layer = layer;
            Arena = Arena.Of(id);
            Root = Child(id, parent);

            var standing = new HashSet<int>();
            foreach (var p in model.Plants) standing.Add(p.Texture);
            var textures = new Texture2D[model.Textures.Count];
            for (var i = 0; i < textures.Length; i++)
            {
                var t = Own(new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = id + " " + i, hideFlags = HideFlags.DontSave });
                t.LoadImage(model.Textures[i].Png, true);
                // Le piante usano uno shader senza bordi ammorbiditi: lì i pixel devono restare netti da soli.
                t.filterMode = standing.Contains(i) ? FilterMode.Point : FilterMode.Bilinear;
                t.wrapMode = model.Textures[i].Repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                textures[i] = t;
                if (!string.IsNullOrEmpty(model.Textures[i].Name)) _named[model.Textures[i].Name] = t;
            }

            var materials = new Material[model.Materials.Count];
            for (var i = 0; i < materials.Length; i++) materials[i] = Make(model.Materials[i], textures, shaders);

            _byIndex = new Transform[model.Nodes.Count];
            for (var i = 0; i < _byIndex.Length; i++)
            {
                var n = model.Nodes[i];
                var t = Child(n.Name, n.Parent < 0 ? Root.transform : _byIndex[n.Parent]).transform;
                t.localPosition = new Vector3(n.Position[0], n.Position[1], -n.Position[2]);
                // Specchiando la profondità il verso delle rotazioni attorno a x e y si inverte.
                t.localRotation = new Quaternion(-n.Rotation[0], -n.Rotation[1], n.Rotation[2], n.Rotation[3]);
                t.localScale = new Vector3(n.Scale[0], n.Scale[1], n.Scale[2]);
                _byIndex[i] = t;
                _nodes[n.Name] = t;
                _rest[n.Name] = (t.localPosition, t.localRotation);
            }

            foreach (var p in model.Pieces)
                DioramaRig.Show(Child("pezzo", At(p.Node)), Own(DioramaMeshes.From(p, id)), materials[p.Material], p.Casts, p.Receives);

            BuildPlants(textures, shaders.Standing, FileOf(id) == "gormash" || CityMap.IsCity(id) ? TownLean : 0);
            if (CityMap.IsCity(id))
            {
                // Qui si disegna il giro di chi si segue.
                var ground = CityMap.Ground;
                Marks = new GroundMarks(ground.X0, ground.X1, ground.D0, ground.D1);
                Own(Marks.Texture);
                BuildMarks(shaders.Sign, ground, (ground, 0));
            }
            if (Arena == null || id == "sogno") return;
            Marks = new GroundMarks(Arena.Room.X0, Arena.Room.X1, Arena.Room.D0, Arena.Room.D1);
            Own(Marks.Texture);
            // Pedana, gradini e pavimento (che passa sotto agli altri due).
            BuildMarks(shaders.Sign, Arena.Room, (new Area(Mathf.Max(Arena.Room.X0, Arena.Dais.X0), Arena.Dais.X1, Arena.Room.D0, Arena.Dais.D1), Arena.DaisHeight), (Arena.Steps, Arena.StepsHeight), (Arena.Room, 0));
        }

        // ---------------------------------------------------------------- costruzione

        private T Own<T>(T o) where T : Object
        {
            _owned.Add(o);
            return o;
        }

        private GameObject Child(string childName, Transform parent)
        {
            var go = new GameObject(childName) { layer = _layer };
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>La parte a cui appartiene un pezzo; -1 = il luogo stesso.</summary>
        public Transform At(int node) => node < 0 ? Root.transform : _byIndex[node];

        private Material Make(PlaceModel.Material m, Texture2D[] textures, Shaders shaders)
        {
            var color = Vector4.Scale(new Vector4(m.Color[0], m.Color[1], m.Color[2], m.Color[3]), RoomPaint.Of(Id, m.Name));
            var glow = new Vector4(m.Glow[0], m.Glow[1], m.Glow[2], 0);
            var texture = m.Texture < 0 ? Texture2D.whiteTexture : textures[m.Texture];
            var shader = m.Kind == PlaceModel.Kind.Water ? shaders.Water : m.Kind == PlaceModel.Kind.Transparent ? shaders.Sign : shaders.Terrain;
            var mat = Own(new Material(shader) { name = m.Name, hideFlags = HideFlags.DontSave });
            if (m.Kind == PlaceModel.Kind.Water)
            {
                Waters.Add(mat);
                return mat;
            }
            mat.SetTexture("_BaseMap", texture);
            switch (m.Kind)
            {
                case PlaceModel.Kind.Unlit:
                    mat.SetVector("_Tint", Vector4.zero);
                    Shining.Add((mat, m.Name, color));
                    break;
                case PlaceModel.Kind.Transparent:
                    // Le ragnatele prendono poca luce: basta un colore fisso. La tela del sogno invece brilla da sola.
                    mat.SetVector("_Tint", glow.sqrMagnitude > 0 ? new Vector4(0.34f, 0.3f, 0.46f, 0.9f) : new Vector4(color.x * PlaceMood.BaseExposure, color.y * PlaceMood.BaseExposure, color.z * PlaceMood.BaseExposure, color.w));
                    mat.SetFloat("_Fogged", 1);
                    break;
                default:
                    mat.SetVector("_Tint", color);
                    mat.SetVector("_Emission", glow * PlaceMood.BaseExposure);
                    if (m.Kind == PlaceModel.Kind.Cutout) mat.SetFloat("_Cutoff", 0.5f);
                    break;
            }
            return mat;
        }

        private void BuildPlants(Texture2D[] textures, Shader shader, float lean)
        {
            var groups = new Dictionary<int, DioramaMeshes.Standing>();
            foreach (var p in Model.Plants)
            {
                if (!groups.TryGetValue(p.Texture, out var g)) groups[p.Texture] = g = new DioramaMeshes.Standing();
                g.Add(p.X, p.Y, p.D, p.Width * p.Scale, (p.Top + p.Foot) * p.Scale, p.Foot * p.Scale, new Rect(0, 0, 1, 1), p.Flip > 0.5f, p.Shade, lean);
            }
            foreach (var g in groups)
                DioramaRig.Show(Child("piante", Root.transform), Own(g.Value.Build("piante").Upload()), Own(DioramaRig.Textured(shader, textures[g.Key])), true, false);
        }

        /// <summary>I piani per i segni a terra, ognuno alla sua altezza: tutti insieme mostrano il foglio che copre <paramref name="room"/>.</summary>
        private void BuildMarks(Shader shader, Area room, params (Area at, float height)[] planes)
        {
            var m = new Core.World.DioramaMesh();
            void Plane(float x0, float x1, float d0, float d1, float h)
            {
                foreach (var (x, d) in new[] { (x0, d0), (x1, d0), (x1, d1), (x0, d1) })
                {
                    m.Pos.Add(x);
                    m.Pos.Add(h + 0.035f);
                    m.Pos.Add(d);
                    m.Normal.Add(0);
                    m.Normal.Add(1);
                    m.Normal.Add(0);
                    m.Uv.Add((x - room.X0) / (room.X1 - room.X0));
                    m.Uv.Add(1 - (d - room.D0) / (room.D1 - room.D0));
                }
            }
            foreach (var (at, height) in planes) Plane(at.X0, at.X1, at.D0, at.D1, height);
            var mat = Own(new Material(shader) { hideFlags = HideFlags.DontSave });
            mat.SetTexture("_BaseMap", Marks.Texture);
            DioramaRig.Show(Child("segni", Root.transform), Own(DioramaMeshes.From(m, "segni").Upload()), mat, false, false);
        }

        // ---------------------------------------------------------------- parti che si muovono

        public Transform Find(string node) => _nodes.TryGetValue(node, out var t) ? t : null;

        /// <summary>Sposta e gira una parte rispetto a dov'era nel file. Se qui non c'è non fa niente.</summary>
        public void Move(string node, Vector3 by, Quaternion turn)
        {
            if (!_nodes.TryGetValue(node, out var t)) return;
            var (at, rest) = _rest[node];
            t.localPosition = at + by;
            t.localRotation = rest * turn;
        }

        /// <summary>Cambia il disegno di una parte (il bozzolo chiuso o aperto) e la sua luce.</summary>
        public void Paint(string node, string texture, float glow)
        {
            var r = Find(node)?.GetComponentInChildren<MeshRenderer>();
            if (r == null) return;
            r.sharedMaterial.SetTexture("_BaseMap", _named[texture]);
            var e = Model.Materials[Model.Pieces.Find(p => p.Node >= 0 && Model.Nodes[p.Node].Name == node).Material].Glow;
            r.sharedMaterial.SetVector("_Emission", new Vector4(e[0], e[1], e[2], 0) * (glow * PlaceMood.BaseExposure));
        }

        public void Drop()
        {
            foreach (var o in _owned)
                if (o != null) Object.Destroy(o);
            Object.Destroy(Root);
        }
    }
}
#endif
