#if FWP_URP
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Le inquadrature della demo: le prime due per gli scontri, poi quelle vicine, poi quelle del paese.</summary>
    public enum Shot
    {
        Low,
        High,
        Scene,
        Walk,
        Eyes,
        Above,
        /// <summary>Tutto il paese, dall'alto.</summary>
        Roofs,
        /// <summary>Dietro a chi cammina in paese.</summary>
        Follow,
        /// <summary>Bassa, su chi parla in paese o in casa; la distanza la dà <see cref="PlaceRig.Offset"/>.</summary>
        Talk,
        /// <summary>L'interno di una casa, come un palcoscenico.</summary>
        Room,
        /// <summary>A volo sopra la scena, prima di un dialogo: la muove il giocatore con <see cref="PlaceRig.Pan"/> e <see cref="PlaceRig.Zoom"/>.</summary>
        Fly
    }

    /// <summary>
    /// La scena 3D della Fase 1: tiene i luoghi (<see cref="PlaceScene"/>), accende luci ed effetti, ci mette i personaggi e riprende
    /// tutto in <see cref="Output"/>, che la UI mostra a tutto schermo. Non conosce le regole: esegue e basta.
    /// </summary>
    public sealed partial class PlaceRig : MonoBehaviour
    {
        private const int Layer = 29;
        /// <summary>Come FWP_MAX_LAMPS in FwpComune.hlsl.</summary>
        private const int MaxLamps = 12;
        /// <summary>Porta le luci della demo HTML (three.js) a quelle di URP: diviso pi greco, più l'esposizione della demo.</summary>
        private const float LightScale = 0.51f;

        public RenderTexture Output { get; private set; }
        public PlaceScene Place { get; private set; }
        public Arena Arena => Place?.Arena;
        public GroundMarks Marks => Place?.Marks;

        // ---- telecamera
        public Shot View;
        /// <summary>Il centro delle inquadrature vicine: a terra, in coordinate di Unity.</summary>
        public Vector3 Center;
        /// <summary>Da dove guarda <see cref="Shot.Talk"/>, rispetto al centro.</summary>
        public Vector3 Offset;
        /// <summary>Spostamento deciso dal giocatore trascinando: di lato negli scontri, libero sopra i tetti e prima dei dialoghi.</summary>
        public Vector2 Pan;
        public float Zoom = 1;
        /// <summary>Quanto in fretta la telecamera raggiunge l'inquadratura (parte della distanza a ogni sessantesimo di secondo).</summary>
        public float Pace = 0.06f;
        /// <summary>Negli scontri la telecamera si sposta un poco verso di lui.</summary>
        public RoomFigure Focus;
        /// <summary>Quanta parte dello schermo, a destra, è coperta da un pannello: in una stanza si guarda nel pezzo che resta.</summary>
        public float Covered;
        public float Shake;

        /// <summary>L'ora, per Gormash e i suoi interni.</summary>
        public float Hour = 10;
        /// <summary>È sera sulla strada: si accende il fuoco dell'accampamento.</summary>
        public bool Evening;

        private readonly PlaceScene.Shaders _shaders = new PlaceScene.Shaders();
        private readonly Dictionary<string, PlaceScene> _places = new Dictionary<string, PlaceScene>();
        private readonly List<Object> _owned = new List<Object>();
        private readonly List<RoomFigure> _figures = new List<RoomFigure>();
        private const string WeaverSprite = "lord-tessitrice-tela";
        private RoomFigure _weaver;
        private readonly Dictionary<string, SkyThread> _threads = new Dictionary<string, SkyThread>();
        private Camera _cam;
        private Light _sun;
        private DepthOfField _dof;
        private Bloom _bloom;
        private ShadowsMidtonesHighlights _grade;
        private Material _threadMat, _skyMat, _glowMat, _dustMat, _dropMat;
        private Mesh _card;
        private MaterialPropertyBlock _block;
        private GameObject _dust, _goal;
        private PlaceMood _mood;

        private Vector3 _eye, _look;
        private float _lean, _sharp = 4.2f, _soft = 1;
        private bool _high = true;
        private int _lastUsed = -10;

        private bool _cocoonOpen, _lampFalling;
        private float _lampY, _lampSpeed;

        private readonly Vector4[] _lampPos = new Vector4[MaxLamps], _lampColor = new Vector4[MaxLamps];

        private struct Flame
        {
            public StandingSprite Sprite;
            public MeshRenderer Halo;
            public float Phase, Size, Always;
        }

        private readonly List<Flame> _flames = new List<Flame>();
        private readonly List<(MeshRenderer card, Vector3 at, float phase)> _smoke = new List<(MeshRenderer, Vector3, float)>();
        private SpriteLibrary.Strip _flameStrip;

        private struct Spark
        {
            public MeshRenderer Card;
            public Vector3 Speed;
            public Vector4 Color;
            public float Life;
        }

        private readonly List<Spark> _sparks = new List<Spark>();
        private readonly Stack<MeshRenderer> _freeCards = new Stack<MeshRenderer>();
        private MeshRenderer _bolt;
        private GameObject _dropLines;
        private Mesh _dropMesh;
        private Vector3? _boltAt;
        private bool _boltIsArrow;

        // ---------------------------------------------------------------- nascita

        /// <summary>Crea la scena vuota, o rende null se la grafica 3D non è disponibile (con il perché nella Console).</summary>
        public static PlaceRig Create()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogWarning("[FWP] La Fase 1 ha bisogno di URP: menu FWP > Grafica > Configura URP, poi rilancia.");
                return null;
            }
            var names = new[] { "FwpTerreno", "FwpSagoma", "FwpLuce", "FwpSegno", "FwpAcqua" };
            var loaded = new Shader[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                loaded[i] = Resources.Load<Shader>("Diorama/" + names[i]);
                if (loaded[i] != null && loaded[i].isSupported) continue;
                Debug.LogWarning($"[FWP] Lo shader {names[i]} non funziona su questo PC: la Fase 1 non si può mostrare.");
                return null;
            }
            var rig = new GameObject("Fase 1") { layer = Layer }.AddComponent<PlaceRig>();
            (rig._shaders.Terrain, rig._shaders.Standing, rig._shaders.Light, rig._shaders.Sign, rig._shaders.Water) = (loaded[0], loaded[1], loaded[2], loaded[3], loaded[4]);
            rig.Build();
            return rig;
        }

        private T Own<T>(T o) where T : Object
        {
            _owned.Add(o);
            return o;
        }

        private GameObject Child(string childName, Transform parent = null)
        {
            var go = new GameObject(childName) { layer = Layer };
            go.transform.SetParent(parent != null ? parent : transform, false);
            return go;
        }

        private void Build()
        {
            foreach (var c in Camera.allCameras) c.cullingMask &= ~(1 << Layer);
            _block = new MaterialPropertyBlock();
            BuildCamera();

            _card = Own(DioramaMeshes.Cards(new List<(Vector3, float, float, float)> { (Vector3.zero, 1, 1, 0) }, "alone").Upload());
            _glowMat = Own(new Material(_shaders.Light) { hideFlags = HideFlags.DontSave });
            _glowMat.SetFloat("_Kind", 1);
            _threadMat = Sign(Texture2D.whiteTexture, new Color(1.5f, 0.9f, 2.6f, 0.85f));
            _threadMat.SetFloat("_OverFigures", (float)CompareFunction.NotEqual);
            _skyMat = Sign(Texture2D.whiteTexture, new Color(2.4f, 1.25f, 4.2f, 1));
            _dropMat = Sign(Texture2D.whiteTexture, new Color(1.5f, 0.75f, 0.22f, 0.95f));
            _flameStrip = new SpriteLibrary.Strip { Texture = Own(DioramaRig.Pixels(WorldPixels(PlaceMood.FlameTexture()), 36, 18, false)), Frames = 3, Width = 12, Height = 18, Fps = 9, Loop = true };

            _dustMat = Own(new Material(_shaders.Light) { hideFlags = HideFlags.DontSave });
            _dustMat.SetFloat("_Kind", 2);
            _dust = Child("pulviscolo");
            DioramaRig.Show(_dust, Own(DioramaMeshes.Dust(150).Upload()), _dustMat, false, false);

            _goal = Child("meta");
            _goal.transform.localRotation = Quaternion.Euler(90, 0, 0);
            DioramaRig.Show(_goal, _card, Sign(Ring(), new Color(1.6f, 0.9f, 2.6f, 0.9f)), false, false);
            _goal.SetActive(false);

            _bolt = NewCard();
            _bolt.enabled = false;
        }

        private static Color32[] WorldPixels(Core.World.PixelImage img) => WorldAssets.ToColors(img.W, img.H, img.Px);

        /// <summary>Un cerchietto bianco: segna a terra dove sta andando Fosco.</summary>
        private Texture2D Ring()
        {
            const int n = 32;
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                px[y * n + x] = r < 15.5f && r > 11.5f ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            return Own(DioramaRig.Pixels(px, n, n, false));
        }

        private Material Sign(Texture tex, Color tint)
        {
            var m = Own(new Material(_shaders.Sign) { hideFlags = HideFlags.DontSave });
            m.SetTexture("_BaseMap", tex);
            // Come vettore: i colori oltre 1 (che accendono l'alone) non vanno toccati.
            m.SetVector("_Tint", tint);
            return m;
        }

        private void BuildCamera()
        {
            _cam = Child("Telecamera").AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.cullingMask = 1 << Layer;
            _cam.allowHDR = true;
            _cam.allowMSAA = false;
            _cam.enabled = false;
            var data = _cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.requiresDepthOption = CameraOverrideOption.On;
            data.volumeLayerMask = 1 << Layer;

            _sun = Child("Sole").AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.cullingMask = 1 << Layer;
            _sun.shadowStrength = 1f;

            var volume = Child("Effetti").AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            profile.hideFlags = HideFlags.DontSave;
            volume.sharedProfile = profile;
            _dof = profile.Add<DepthOfField>();
            _dof.mode.Override(DepthOfFieldMode.Bokeh);
            _dof.focalLength.Override(300f);
            _bloom = profile.Add<Bloom>();
            _bloom.scatter.Override(0.62f);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.36f);
            vignette.smoothness.Override(0.5f);
            var colors = profile.Add<ColorAdjustments>();
            colors.postExposure.Override(0.2f);
            colors.contrast.Override(8f);
            _grade = profile.Add<ShadowsMidtonesHighlights>();
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        }

        // ---------------------------------------------------------------- luoghi

        /// <summary>
        /// Mostra un luogo, costruendolo se serve. Una città e i suoi interni già visti restano pronti, perché si entra e si esce
        /// di continuo; gli altri si buttano via. Falso se il luogo non si può costruire.
        /// </summary>
        public bool Open(string id)
        {
            if (Place?.Id == id) return true;
            var town = CityMap.TownOf(id);
            foreach (var other in new List<string>(_places.Keys))
            {
                if (other == id || town != null && CityMap.TownOf(other) == town) continue;
                _places[other].Drop();
                _places.Remove(other);
            }
            if (!_places.TryGetValue(id, out var place))
            {
                place = PlaceScene.Load(id, transform, Layer, _shaders);
                if (place == null) return false;
                _places[id] = place;
            }
            foreach (var p in _places.Values) p.Root.SetActive(p == place);
            Place = place;
            ForgetDrop();
            Focus = null;
            Pan = Vector2.zero;
            Zoom = 1;
            Pace = 0.06f;
            BuildFlames();
            BuildWeaver();
            if (Arena != null) SetLamp(true);
            foreach (var e in Errands.All)
                if (e.Prop != null) ShowProp(e.Prop, false);
            // In paese e dal capo barricate, campana e lampadario ci sono solo quando ci si combatte; pietra e culla le accende il racconto.
            foreach (var prop in new[] { "barricate", "lampadario", "catena" }) ShowProp(prop, Arena != null);
            foreach (var prop in new[] { "reliquia", "culla" }) ShowProp(prop, false);
            // I segni della fame li accende chi apre la città, se il Divoratore ci sta bevendo.
            foreach (var prop in Devourer.Signs) ShowProp(prop, false);
            // Al muro c’è il segno della gente di questa città.
            foreach (var people in CityMap.Peoples) ShowProp("segno-" + people, town != null && CityMap.PeopleOf(town) == people);
            // Le opere di Gormash le mostra chi apre il paese, se ci sono.
            foreach (var w in City.Works)
            {
                ShowProp(w.Id, false);
                ShowProp(w.Id + "-cantiere", false);
            }
            // L’arco e lo steccato a sud stanno proprio davanti a chi guarda la piazza.
            ShowProp("ingresso", Arena == null);
            SetCocoon(true);
            _dust.SetActive(id == "gormash" || id == "piazza" || CityMap.IsCity(id));
            Goal(null);
            return true;
        }

        /// <summary>Nel sogno, al posto del ragno di palline in fondo alla tela, c'è il suo disegno, grande quasi quanto la tela.</summary>
        private void BuildWeaver()
        {
            _weaver?.Drop();
            _weaver = null;
            ClearDream();
            if (Place.Id != "sogno" || !SpriteLibrary.Has(WeaverSprite, "idle")) return;
            var spider = Place.Find("ragno");
            if (spider != null) spider.gameObject.SetActive(false);
            BuildDream();
            _weaver = new RoomFigure(WeaverSprite, Child("tessitrice"), Child("fili"), _shaders.Standing, _threadMat) { At = new Spot(0, -7.5f), Ground = -2.9f, Size = 1.2f, Shine = 0.75f };
        }

        /// <summary>Mentre parla è in primo piano, grande: allora in fondo alla tela non c'è, se no sarebbero due.</summary>
        public void ShowWeaver(bool on)
        {
            if (_weaver != null) _weaver.Visible = on;
        }

        private void BuildFlames()
        {
            foreach (var f in _flames)
            {
                f.Sprite.Drop();
                Destroy(f.Halo.gameObject);
            }
            _flames.Clear();
            foreach (var s in _smoke) Destroy(s.card.gameObject);
            _smoke.Clear();
            foreach (var m in Place.Model.Flames)
            {
                var parent = Place.At(m.Node);
                var at = new Vector3(m.X, m.Y, -m.D);
                var f = new Flame { Sprite = new StandingSprite(Child("fiamma", parent), _shaders.Standing, false), Halo = NewCard(), Phase = _flames.Count * 2f, Size = m.Size, Always = m.Always };
                f.Sprite.Mat.SetFloat("_Glow", 2.6f);
                f.Sprite.Go.transform.localPosition = at - new Vector3(0, 0.28f * m.Size, 0);
                f.Halo.transform.SetParent(parent, false);
                f.Halo.transform.localPosition = at + new Vector3(0, 0, -0.1f);
                f.Halo.transform.localScale = Vector3.one * (2.3f * m.Size);
                _flames.Add(f);
            }
            foreach (var c in Place.Model.Chimneys)
                for (var i = 0; i < 5; i++) _smoke.Add((NewCard(), new Vector3(c.X, c.Y, -c.D), i / 5f));
        }

        private MeshRenderer NewCard()
        {
            var go = Child("alone");
            DioramaRig.Show(go, _card, _glowMat, false, false);
            return go.GetComponent<MeshRenderer>();
        }

        // ---------------------------------------------------------------- comandi

        public RoomFigure AddFigure(string spriteKey, Spot at)
        {
            var f = new RoomFigure(spriteKey, Child("personaggio"), Child("fili"), _shaders.Standing, _threadMat);
            Put(f, at);
            _figures.Add(f);
            return f;
        }

        public void Remove(RoomFigure f)
        {
            if (f == null || !_figures.Remove(f)) return;
            if (Focus == f) Focus = null;
            f.Drop();
        }

        /// <summary>Mette qualcuno a terra in un punto dove si combatte. In paese l'altezza la decide chi lo muove.</summary>
        public void Put(RoomFigure f, Spot at)
        {
            f.At = at;
            if (Arena != null) f.Ground = Arena.InPit(at) ? 0 : Arena.Height(at);
        }

        public void SetCocoon(bool open)
        {
            _cocoonOpen = open;
            GlowCocoon();
        }

        private void GlowCocoon()
        {
            if (Place.Id == "cripta") Place.Paint("bozzolo", _cocoonOpen ? "bozzolo-aperto" : "bozzolo-chiuso", _cocoonOpen ? 1 : 2.2f + Mathf.Sin(Time.time * 2.6f) * 1.1f);
        }

        public void SetLamp(bool up)
        {
            _lampFalling = false;
            _lampSpeed = 0;
            _lampY = up ? Arena.Lamp.Height : 0.15f;
            ShowChain(up);
        }

        public void DropLamp()
        {
            ShowChain(false);
            _lampFalling = true;
        }

        private void ShowChain(bool on)
        {
            var chain = Place.Find("catena");
            if (chain != null) chain.gameObject.SetActive(on);
        }

        public bool LampFalling => _lampFalling;
        /// <summary>I tratteggi che scendono dalla cosa appesa al cerchio dove cadrà: dal basso sembra appesa molto più in là.</summary>
        public void ShowDrop(bool on)
        {
            if (on && _dropLines == null)
            {
                _dropLines = Child("dove-cade");
                _dropMesh = Own(DropLines(Arena.Lamp));
                DioramaRig.Show(_dropLines, _dropMesh, _dropMat, false, false);
            }
            if (_dropLines != null) _dropLines.SetActive(on);
        }

        private void ForgetDrop()
        {
            if (_dropLines == null) return;
            Destroy(_dropLines);
            _owned.Remove(_dropMesh);
            Destroy(_dropMesh);
            _dropLines = null;
        }

        private static Mesh DropLines(Disc lamp)
        {
            const float dash = 0.16f, width = 0.03f, body = 0.55f;
            var at = new List<Vector3>();
            foreach (var side in new[] { -1f, 0f, 1f })
            {
                Vector3 from = new Vector3(lamp.At.X + side * body, lamp.Height - 0.1f, -lamp.At.D), to = new Vector3(lamp.At.X + side * lamp.R, 0.05f, -lamp.At.D);
                Vector3 dir = (to - from).normalized, across = new Vector3(-dir.y, dir.x, 0) * width;
                for (var l = 0f; l < Vector3.Distance(from, to) - dash; l += dash * 1.9f)
                {
                    Vector3 a = from + dir * l, b = from + dir * (l + dash);
                    at.Add(a - across);
                    at.Add(a + across);
                    at.Add(b + across);
                    at.Add(b - across);
                }
            }
            var ix = new List<int>();
            for (var v = 0; v < at.Count; v += 4) ix.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            var mesh = new Mesh { name = "dove-cade", hideFlags = HideFlags.DontSave, vertices = at.ToArray(), uv = new Vector2[at.Count], triangles = ix.ToArray() };
            mesh.RecalculateBounds();
            return mesh;
        }

        public Vector3 LampAt => new Vector3(Arena.Lamp.At.X, _lampY, -Arena.Lamp.At.D);

        /// <summary>Il proiettile della Deflagrazione: dove si vede adesso, o null per spegnerlo.</summary>
        public void SetBolt(Vector3? at, bool arrow = false) => (_boltAt, _boltIsArrow) = (at, arrow);

        /// <summary>Mostra o nasconde un oggetto che nel luogo c'è solo ogni tanto (vedi <see cref="Errand.Prop"/>).</summary>
        public void ShowProp(string name, bool on)
        {
            var prop = Place.Find(name);
            if (prop != null) prop.gameObject.SetActive(on);
        }

        /// <summary>Il filo che vibra sopra un luogo di Gormash; null lo toglie.</summary>
        public void Thread(string id, Vector3? from)
        {
            if (from.HasValue == _threads.ContainsKey(id)) return;
            if (from.HasValue) _threads[id] = new SkyThread(Child("filo"), from.Value, _skyMat);
            else
            {
                _threads[id].Drop();
                _threads.Remove(id);
            }
        }

        public void ClearThreads()
        {
            foreach (var t in _threads.Values) t.Drop();
            _threads.Clear();
        }

        /// <summary>Il cerchietto dove sta andando Fosco.</summary>
        public void Goal(Vector3? at)
        {
            _goal.SetActive(at.HasValue);
            if (at.HasValue) _goal.transform.localPosition = at.Value + Vector3.up * 0.05f;
        }

        public void Sparks(Vector3 at, Color color, int count = 14)
        {
            for (var i = 0; i < count && _sparks.Count < 90; i++)
            {
                var card = _freeCards.Count > 0 ? _freeCards.Pop() : NewCard();
                card.enabled = true;
                card.transform.localPosition = at;
                card.transform.localScale = Vector3.one * Random.Range(0.16f, 0.36f);
                _sparks.Add(new Spark { Card = card, Life = 1, Color = color, Speed = new Vector3(Random.Range(-2f, 2f), Random.Range(0f, 3.5f), Random.Range(-1.5f, 1.5f)) });
            }
        }

        // ---------------------------------------------------------------- un frame

        /// <summary>Da chiamare a ogni frame finché la scena è a schermo.</summary>
        public void Tick(int width, int height, bool high)
        {
            if (Place == null) return;
            _lastUsed = Time.frameCount;
            var dt = Mathf.Min(0.05f * Mathf.Max(1, Time.timeScale), Time.deltaTime);
            _mood = PlaceMood.For(Place.Id, Hour, Evening);
            SetQuality(high);
            Resize(width, height);
            MoveCamera(dt, width / (float)Mathf.Max(1, height));
            Animate(Time.time);
            if (Arena != null) MoveLamp(dt);
            foreach (var f in _figures) f.Tick(dt, _lean);
            _weaver?.Tick(dt, _lean);
            TickDream(Time.time);
            MoveSparks(dt);
            foreach (var t in _threads.Values) t.Tick(Time.time);
            if (_goal.activeSelf) _goal.transform.localScale = Vector3.one * (0.78f * (1 + Mathf.Sin(Time.time * 6) * 0.12f));
            _bolt.enabled = _boltAt.HasValue;
            if (_boltAt.HasValue)
            {
                _bolt.transform.localPosition = _boltAt.Value;
                _bolt.transform.localScale = Vector3.one * (_boltIsArrow ? 0.45f : 0.9f);
                Glow(_bolt, _boltIsArrow ? new Vector4(1.7f, 1.4f, 0.9f, 0) : new Vector4(2.2f, 1f, 3.2f, 0));
            }
            SetLights();
            Marks?.Upload();
            _cam.enabled = true;
        }

        private static float Flicker(float phase) => 1 + Mathf.Sin(Time.unscaledTime * 13 + phase) * 0.08f + Mathf.Sin(Time.unscaledTime * 7.3f + phase / 2) * 0.07f;

        /// <summary>Un alone: sempre girato verso chi guarda, del colore dato.</summary>
        private void Glow(MeshRenderer card, Vector4 color)
        {
            card.transform.rotation = _cam.transform.rotation;
            _block.SetVector("_Color", color);
            card.SetPropertyBlock(_block);
        }

        private static Quaternion Turn(float x, float z) => Quaternion.Euler(-x * Mathf.Rad2Deg, 0, z * Mathf.Rad2Deg);

        /// <summary>Tutto quello che si muove da solo: pale, stendardi, la Tessitrice, fiamme e fumo.</summary>
        private void Animate(float t)
        {
            Place.Move("pale", Vector3.zero, Turn(0, -t * 0.55f));
            Place.Move("macina", Vector3.zero, Quaternion.Euler(0, t * 26, 0));
            for (var i = 0; i < 3; i++) Place.Move("stendardo" + i, Vector3.zero, Turn(Mathf.Sin(t * 1.7f + i) * 0.06f + 0.03f, 0));
            if (Place.Id == "sogno")
            {
                Place.Move("tela", Vector3.zero, Turn(0, t * 0.012f));
                Place.Move("ragno", new Vector3(0, Mathf.Sin(t * 0.7f) * 0.14f, 0), Quaternion.identity);
                for (var i = 0; i < 8; i++) Place.Move("zampa" + i, Vector3.zero, Turn(0, Mathf.Sin(t * 0.8f + i % 4 * 1.7f + (i < 4 ? -1 : 1)) * 0.06f));
                for (var i = 0; i < 2; i++) Place.Move("cosa" + i, new Vector3(0, Mathf.Sin(t * 0.5f + i * 2) * 0.18f, 0), Quaternion.identity);
            }
            var fire = Place.Find("fuoco");
            if (fire != null) fire.gameObject.SetActive(Evening);
            GlowCocoon();

            foreach (var f in _flames)
            {
                var on = Mathf.Max(f.Always, _mood.Night);
                f.Sprite.Set(_flameStrip, (int)(t * _flameStrip.Fps + f.Phase) % 3, false, Color.white, f.Size);
                Glow(f.Halo, new Vector4(1f, 0.35f, 0.08f, 0) * ((0.06f + 0.18f * on) * Flicker(f.Phase)));
            }
            foreach (var (card, at, phase) in _smoke)
            {
                var k = (phase + t * 0.09f) % 1;
                card.transform.localPosition = at + new Vector3(k * k * 1.6f + Mathf.Sin(t + phase * 9) * 0.1f, k * 2.6f, 0);
                card.transform.localScale = Vector3.one * (0.5f + k * 1.5f);
                Glow(card, Vector4.one * (0.16f * Mathf.Sin(k * Mathf.PI) * (1 - _mood.Night * 0.7f)));
            }
        }

        // ---------------------------------------------------------------- telecamera

        private void MoveCamera(float dt, float aspect)
        {
            var c = Center;
            float wide = Mathf.Max(1, 1.75f / aspect), roomy = Mathf.Max(1, 1.7f / aspect);
            Vector3 eye, look;
            float fov = 30, lean = 0, sharp = 4.2f, soft = 1;
            switch (View)
            {
                case Shot.Low:
                case Shot.High:
                    var high = View == Shot.High;
                    eye = (high ? new Vector3(0, 15, -10.8f) : new Vector3(0, 7.4f, -16.4f)) * Mathf.Min(wide, aspect < 1 ? 1.9f : 1.7f);
                    look = high ? new Vector3(0, 0, -0.2f) : new Vector3(0, 0.3f, -0.1f);
                    var aside = (Focus != null ? Focus.At.X * (aspect < 1 ? 0.8f : 0.12f) : 0) + Pan.x;
                    eye.x += aside;
                    look.x += aside;
                    if (Arena != null)
                    {
                        // Al chiuso la stanza è più piccola, e in piazza non sta al centro del paese.
                        var middle = new Vector3(Arena.Middle.X, 0, -Arena.Middle.D);
                        eye += middle;
                        look += middle;
                    }
                    fov = high ? 31 : 32;
                    lean = high ? 0.5f : 0;
                    soft = high ? 0.25f : 1;
                    break;
                case Shot.Roofs:
                    var far = Mathf.Min(1.45f, roomy) * Zoom;
                    look = new Vector3(0.6f + Pan.x, 0, 2.4f - Pan.y);
                    eye = new Vector3(0.6f + Pan.x, 25.5f * far, 1.9f - Pan.y - 25.5f * far);
                    (fov, lean, sharp, soft) = (32, 0.34f, 6.5f, 0.85f);
                    break;
                case Shot.Follow:
                    var near = Mathf.Min(1.6f, roomy) * Zoom;
                    look = c + new Vector3(0, 0.8f, 0.6f);
                    // In città le case sono alte e fitte: da più in alto non coprono chi si segue.
                    eye = c + (CityMap.IsCity(Place.Id) ? new Vector3(0, 13.9f, -8.6f) : new Vector3(0, 9.6f, -13.2f)) * near;
                    (fov, lean, sharp) = (32, 0.25f, 3.6f);
                    break;
                case Shot.Room:
                    // Le stanze più piccole della locanda si guardano un po' più da vicino.
                    var width = TownRooms.Find(Place.Id)?.Width ?? 13;
                    var stage = Mathf.Min(1.7f, roomy) * Mathf.Lerp(1, width / 13, 0.6f);
                    var x = Mathf.Clamp(c.x, 3.1f - width / 2, width / 2 - 3.1f) * (roomy > 1.15f ? 0.9f : Covered > 0 ? 0.7f : 0.3f);
                    x += Covered * Mathf.Tan(16 * Mathf.Deg2Rad) * aspect * 14 * stage;
                    look = new Vector3(x, 1.2f, 0.7f);
                    eye = look + new Vector3(0, 6, -12.6f) * stage;
                    (fov, lean, sharp, soft) = (32, 0.15f, 3.6f, 0.8f);
                    break;
                case Shot.Fly:
                    look = c + new Vector3(Pan.x, 1, 0.4f - Pan.y);
                    eye = look + new Vector3(0, 5.4f, -11.4f) * (Zoom * Mathf.Min(wide, 1.5f));
                    (lean, sharp) = (0.15f, 5);
                    break;
                case Shot.Talk:
                    look = c + new Vector3(0, 1.15f, 0.4f);
                    eye = c + Offset * Mathf.Clamp(1.2f / aspect, 1, 1.5f);
                    (fov, lean, sharp) = (32, 0.12f, 2.6f);
                    break;
                default:
                    (eye, look, fov) = View == Shot.Walk ? (new Vector3(0, 5.2f, -13.4f), new Vector3(0, 1, 0.4f), 31f)
                        : View == Shot.Eyes ? (new Vector3(0.7f, 2.3f, -6.4f), new Vector3(0, 1.15f, 0.4f), 28f)
                        : View == Shot.Above ? (new Vector3(1.5f, 8.5f, -11), new Vector3(0, 1.4f, 0), 30f)
                        : (new Vector3(0, 3.3f, -9.2f), new Vector3(0, 1.25f, 0.5f), 30f);
                    eye = eye * Mathf.Min(wide, 1.5f) + c;
                    look += c;
                    break;
            }
            var follow = 1 - Mathf.Pow(1 - Pace, dt * 60);
            _eye = Vector3.Lerp(_eye, eye, follow);
            _look = Vector3.Lerp(_look, look, follow);
            _lean = Mathf.Lerp(_lean, lean, follow);
            _sharp = Mathf.Lerp(_sharp, sharp, follow);
            _soft = Mathf.Lerp(_soft, soft, follow);
            var shake = Shake > 0.01f ? new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0) * Shake : Vector3.zero;
            Shake *= Mathf.Exp(-dt * 9);
            _cam.fieldOfView = fov;
            _cam.nearClipPlane = Arena != null ? 1 : 2;
            _cam.farClipPlane = Arena != null ? 70 : 90;
            _cam.transform.localPosition = _eye + shake;
            _cam.transform.localRotation = Quaternion.LookRotation(_look - _eye);
            var distance = (_look - _eye).magnitude;
            _dof.focusDistance.Override(distance);
            _dof.aperture.Override(Aperture(distance, _sharp, _soft));
        }

        /// <summary>
        /// Il diaframma che sfoca come la demo: quasi niente entro <paramref name="sharp"/> unità dal punto a fuoco, circa 3 pixel
        /// tre unità più in là. (URP: sfocatura = (1 - fuoco/distanza) · focale² / diaframma / (fuoco - focale), da 0 a 1.)
        /// </summary>
        internal static float Aperture(float focus, float sharp, float soft)
        {
            const float focal = 300, wanted = 0.24f;
            var beyond = (sharp + 3) / (focus + sharp + 3);
            return Mathf.Clamp(beyond * focal * focal / 1000 / (wanted * soft * Mathf.Max(0.5f, focus - focal / 1000)), 1, 32);
        }

        /// <summary>Salta subito all'inquadratura giusta, senza scivolarci (inizio scena).</summary>
        public void Cut()
        {
            var pace = Pace;
            Pace = 1;
            MoveCamera(1f, _cam.aspect);
            Pace = pace;
        }

        // ---------------------------------------------------------------- cose che cadono e volano

        private void MoveLamp(float dt)
        {
            if (_lampFalling)
            {
                _lampSpeed += 22 * dt;
                _lampY -= _lampSpeed * dt;
                if (_lampY <= 0.15f)
                {
                    _lampY = 0.15f;
                    _lampFalling = false;
                    Shake = 0.4f;
                    Sparks(LampAt, new Color(1f, 0.4f, 0.1f), 40);
                }
            }
            Place.Move("lampadario", new Vector3(0, _lampY - Arena.Lamp.Height, 0), Turn(0, _lampY < 1 ? 0.08f : 0));
        }

        private void MoveSparks(float dt)
        {
            for (var i = _sparks.Count - 1; i >= 0; i--)
            {
                var s = _sparks[i];
                s.Life -= dt * 2.1f;
                s.Speed.y -= dt * 7.2f;
                if (s.Life <= 0)
                {
                    s.Card.enabled = false;
                    _freeCards.Push(s.Card);
                    _sparks.RemoveAt(i);
                    continue;
                }
                s.Card.transform.localPosition += s.Speed * dt;
                Glow(s.Card, s.Color * s.Life);
                _sparks[i] = s;
            }
        }

        // ---------------------------------------------------------------- luci

        private static Vector4 V(float[] c, float power = 1) => new Vector4(c[0], c[1], c[2], 0) * power;
        /// <summary>Un colore lineare come lo vogliono i componenti di Unity (che lo riconvertono da soli).</summary>
        private static Color Shown(float[] c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(c[0], c[1], c[2]).gamma : new Color(c[0], c[1], c[2]);

        private void SetLights()
        {
            var m = _mood;
            var exposure = m.Exposure / PlaceMood.BaseExposure;
            var scale = LightScale * exposure;
            var peak = Mathf.Max(m.SunColor[0], Mathf.Max(m.SunColor[1], m.SunColor[2]));
            _sun.color = Shown(new[] { m.SunColor[0] / peak, m.SunColor[1] / peak, m.SunColor[2] / peak });
            _sun.intensity = peak * scale;
            _sun.transform.localRotation = Quaternion.LookRotation(-new Vector3(m.Sun.X, m.Sun.Y, -m.Sun.D));
            _sun.shadows = !m.Shadows ? LightShadows.None : _high ? LightShadows.Soft : LightShadows.Hard;
            RenderSettings.sun = _sun;
            _cam.backgroundColor = Shown(new[] { m.Background[0] * exposure, m.Background[1] * exposure, m.Background[2] * exposure });
            _bloom.threshold.Override(Arena != null ? 0.95f : 1.25f);
            _bloom.intensity.Override(Arena != null ? 0.9f : 0.85f);
            Vector4 dark = Trackball(m.Shade), bright = Trackball(m.Bright);
            _grade.shadows.Override(dark);
            _grade.midtones.Override((dark + bright) / 2);
            _grade.highlights.Override(bright);

            var n = 0;
            void Add(Vector3 at, Vector4 color, float range)
            {
                if (n >= MaxLamps) return;
                _lampPos[n] = new Vector4(at.x, at.y, at.z, range);
                _lampColor[n++] = color * scale;
            }
            for (var i = 0; i < Place.Model.Lights.Count; i++)
            {
                var l = Place.Model.Lights[i];
                var node = Place.At(l.Node);
                if (!node.gameObject.activeInHierarchy) continue;
                var power = l.Power * (l.Flicker ? Flicker(i * 2f) * Mathf.Max(l.Always, m.Night) : Place.Id == "sogno" ? 1 + Mathf.Sin(Time.time * 1.9f) * 0.22f : 1);
                if (power > 0.01f) Add(node.TransformPoint(new Vector3(l.X, l.Y, -l.D)), new Vector4(l.R, l.G, l.B, 0) * power, l.Range);
            }
            if (_boltAt.HasValue && !_boltIsArrow) Add(_boltAt.Value, V(PlaceMood.Rgb(0xb070ff, 22)), 7);
            Shader.SetGlobalFloat("_FwpLampCount", n);
            Shader.SetGlobalVectorArray("_FwpLampPos", _lampPos);
            Shader.SetGlobalVectorArray("_FwpLampColor", _lampColor);
            Shader.SetGlobalVector("_FwpSky", V(m.Sky, scale));
            Shader.SetGlobalVector("_FwpSoil", V(m.Soil, scale));
            Shader.SetGlobalVector("_FwpFog", V(m.Fog, exposure));
            // Dai tetti la foschia si dirada, o coprirebbe il paese.
            Shader.SetGlobalFloat("_FwpFogDensity", View == Shot.Roofs ? m.FogDensity / 2 : m.FogDensity);

            foreach (var (mat, material, color) in Place.Shining)
            {
                var c = material == "vetro" && m.Glass != null ? V(m.Glass) : material == "finestrone" && m.Window != null ? V(m.Window) : color;
                mat.SetVector("_Emission", c * m.Exposure);
            }
            if (m.Water != null)
                foreach (var w in Place.Waters) w.SetVector("_Tint", V(m.Water, m.Exposure));
            if (m.Dust != null) _dustMat.SetVector("_Color", V(m.Dust, 0.7f));
        }

        /// <summary>Un moltiplicatore lineare come lo vuole Shadows Midtones Highlights: in gamma, con l'ultimo numero a zero.</summary>
        private static Vector4 Trackball(float[] c) => new Vector4(Mathf.LinearToGammaSpace(c[0]), Mathf.LinearToGammaSpace(c[1]), Mathf.LinearToGammaSpace(c[2]), 0);

        private void SetQuality(bool high)
        {
            if (_high == high) return;
            _high = high;
            _bloom.active = high;
            _dof.active = high;
        }

        private void Resize(int width, int height)
        {
            var scale = _high ? 1f : 0.67f;
            var w = Mathf.Clamp(Mathf.RoundToInt(width * scale), 16, 4096);
            var h = Mathf.Clamp(Mathf.RoundToInt(height * scale), 16, 4096);
            if (Output != null && Output.width == w && Output.height == h) return;
            _cam.targetTexture = null;
            FreeOutput();
            Output = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Fase 1", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
            Output.Create();
            _cam.targetTexture = Output;
            _cam.aspect = width / (float)Mathf.Max(1, height);
        }

        private void FreeOutput()
        {
            if (Output == null) return;
            Output.Release();
            Destroy(Output);
        }

        private void LateUpdate()
        {
            if (_cam == null || !_cam.enabled || Time.frameCount - _lastUsed <= 1) return;
            _cam.enabled = false;
            Shader.SetGlobalFloat("_FwpLampCount", 0); // le scene di viaggio non hanno fiaccole
        }

        // ---------------------------------------------------------------- tra schermo e scena

        /// <summary>Un punto della scena sullo schermo: 0..1 da sinistra e dall'alto.</summary>
        public Vector2 Project(Vector3 at)
        {
            var p = _cam.WorldToViewportPoint(transform.TransformPoint(at));
            return new Vector2(p.x, 1 - p.y);
        }

        /// <summary>Il punto a terra sotto il puntatore (0..1 da sinistra e dall'alto), provando prima i piani più alti.</summary>
        public Spot? Floor(Vector2 screen)
        {
            var ray = _cam.ViewportPointToRay(new Vector3(screen.x, 1 - screen.y, 0));
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return null;
            Spot? At(float h)
            {
                var k = (h - ray.origin.y) / ray.direction.y;
                var p = ray.origin + ray.direction * k;
                return k > 0 ? new Spot(p.x, -p.z) : (Spot?)null;
            }
            if (TownRooms.Find(Place.Id) != null || CityMap.IsCity(Place.Id)) return At(0);
            if (Arena == null)
            {
                var up = At(1.5f);
                if (up.HasValue && TownMap.Height(up.Value) > 0.7f) return up;
                var down = At(0);
                return down.HasValue && TownMap.Height(down.Value) < 0.7f ? down : null;
            }
            foreach (var h in new[] { Arena.DaisHeight, Arena.StepsHeight, 0f })
            {
                var spot = At(h);
                if (spot.HasValue && Arena.Room.Has(spot.Value) && Mathf.Approximately(Arena.Height(spot.Value), h)) return spot;
            }
            return null;
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat("_FwpLampCount", 0);
            Shader.SetGlobalFloat("_FwpFogDensity", 0);
            foreach (var f in _figures) f.Drop();
            _weaver?.Drop();
            ClearDream();
            foreach (var f in _flames) f.Sprite.Drop();
            ClearThreads();
            foreach (var p in _places.Values) p.Drop();
            foreach (var o in _owned)
                if (o != null) Destroy(o);
            FreeOutput();
        }
    }
}
#endif
