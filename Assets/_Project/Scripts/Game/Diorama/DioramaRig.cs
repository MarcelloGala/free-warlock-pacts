#if FWP_URP
using System.Collections.Generic;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>
    /// La scena di viaggio in 3D: costruisce i pezzi del <see cref="Diorama"/> attorno alla compagnia, ci mette dentro gli sprite
    /// e riprende tutto con una sua telecamera in <see cref="Output"/>, che la UI mostra nel riquadro della scena.
    /// Sta su un livello tutto suo: la telecamera principale non la vede. Se nessuno la usa si spegne da sola.
    /// </summary>
    public sealed class DioramaRig : MonoBehaviour
    {
        private const int Layer = 30;
        private const float Fov = 27f;
        private static readonly Vector3 Eye = new Vector3(0, 6.5f, -16.2f);
        private static readonly Vector3 Look = new Vector3(0, 1.05f, 0.4f);
        /// <summary>Distanza (lungo lo sguardo) della compagnia: lì l'immagine è a fuoco.</summary>
        private const float Focus = 16.2f;

        /// <summary>Quello che serve per disegnare un personaggio in questo frame.</summary>
        public struct Figure
        {
            public SpriteLibrary.Strip Strip;
            public int Frame;
            public bool Flip;
            public Color Tint;
            /// <summary>Posto nella fila: distanza dal centro della scena, in unità.</summary>
            public float Offset;
            public float Side;
        }

        public RenderTexture Output { get; private set; }
        /// <summary>C'è un paesaggio pronto da mostrare.</summary>
        public bool Ready => _shown != null;

        private Camera _cam;
        private UniversalAdditionalCameraData _camData;
        private Light _sun;
        private Volume _volume;
        private VolumeProfile _profile;
        private DepthOfField _dof;
        private Bloom _bloom;
        private Vignette _vignette;
        private ColorAdjustments _colors;
        private Shader _terrain, _standing, _water, _light;
        private Material _woodMat, _propMat, _rayMat, _dustMat, _haloMat;
        private Texture2D _woodTex, _atlas;
        private readonly Dictionary<string, (Rect uv, int w, int h, int foot)> _props = new Dictionary<string, (Rect, int, int, int)>();
        private readonly List<FigureView> _figures = new List<FigureView>();
        private int _lastUsed = -10;
        private bool _high = true;

        /// <summary>Quanto dura il passaggio da un paesaggio all'altro, in secondi.</summary>
        private const float FadeTime = 0.9f;
        /// <summary><see cref="_old"/> è quello che sta svanendo mentre compare <see cref="_shown"/>; <see cref="_fade"/> va da 0 a 1.</summary>
        private Landscape _shown, _next, _old;
        private float _fade = 1f;

        /// <summary>Un paesaggio (una chiave di bioma e quota) con i suoi pezzi già costruiti.</summary>
        private sealed class Landscape
        {
            public string Key;
            /// <summary>Quello che serve per nascere, calcolato su un altro thread; poi <see cref="D"/> non è più null.</summary>
            public Task<(Diorama d, DioramaMood mood, Color32[] cliff, int cliffW, int cliffH, Color32[] grass, int grassW, int grassH)> Birth;
            public bool Failed;
            public Diorama D;
            public DioramaMood Mood;
            public Transform Root;
            public Texture2D Cliff, Grass;
            public Material CliffMat, GrassMat, WaterMat, WoodMat, PropMat, RayMat, HaloMat;
            public readonly Dictionary<int, Piece> Pieces = new Dictionary<int, Piece>();
            public readonly Dictionary<int, Task<Prepared>> Jobs = new Dictionary<int, Task<Prepared>>();
            /// <summary>Il pezzo che si sta montando, un passo per frame.</summary>
            public Prepared Mounting;
            public Piece Half;
            public int Step;
        }

        private enum Surface { Ground, Cliff, Water, Wood, Prop, Grass, Ray, Halo }

        /// <summary>Un pezzo già tutto calcolato: al thread principale resta solo da passarlo alla scheda video.</summary>
        private sealed class Prepared
        {
            public int K, W, H;
            public Color32[] Ground;
            public readonly List<(string name, DioramaMeshes.Data mesh, Surface surface, bool cast, bool receive)> Parts
                = new List<(string, DioramaMeshes.Data, Surface, bool, bool)>();
        }

        private sealed class Piece
        {
            public GameObject Go;
            public Material Ground;
            public readonly List<Object> Owned = new List<Object>();
        }

        private sealed class FigureView
        {
            public GameObject Go;
            public Mesh Mesh;
            public Material Mat;
            public readonly Vector3[] Pos = new Vector3[4];
            public readonly Vector2[] Uv = new Vector2[4];
            public readonly List<Vector4> Pivot = new List<Vector4> { default, default, default, default };
            public readonly Color[] Color = new Color[4];
        }

        // ---------------------------------------------------------------- nascita

        /// <summary>Crea la scena 3D, o rende null se manca qualcosa (URP non attivo, shader non caricati): si resta sulla scena 2D.</summary>
        public static DioramaRig Create()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogWarning("[FWP] Scene 3D spente: URP non è attivo (menu FWP > Grafica > Configura URP). Uso la scena 2D.");
                return null;
            }
            var shaders = new[] { "FwpTerreno", "FwpSagoma", "FwpAcqua", "FwpLuce" };
            var loaded = new Shader[shaders.Length];
            for (var i = 0; i < shaders.Length; i++)
            {
                loaded[i] = Resources.Load<Shader>("Diorama/" + shaders[i]);
                if (loaded[i] != null && loaded[i].isSupported) continue;
                Debug.LogWarning($"[FWP] Scene 3D spente: lo shader {shaders[i]} non funziona su questo PC. Uso la scena 2D.");
                return null;
            }
            var rig = new GameObject("Diorama") { layer = Layer }.AddComponent<DioramaRig>();
            rig._terrain = loaded[0];
            rig._standing = loaded[1];
            rig._water = loaded[2];
            rig._light = loaded[3];
            rig.Build();
            return rig;
        }

        private void Build()
        {
            foreach (var c in Camera.allCameras) c.cullingMask &= ~(1 << Layer);

            var camGo = Child("Telecamera", transform);
            _cam = camGo.AddComponent<Camera>();
            _cam.fieldOfView = Fov;
            _cam.nearClipPlane = 1f;
            _cam.farClipPlane = 70f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.cullingMask = 1 << Layer;
            _cam.allowHDR = true;
            _cam.allowMSAA = false;
            _cam.enabled = false;
            _camData = _cam.GetUniversalAdditionalCameraData();
            _camData.renderPostProcessing = true;
            _camData.renderShadows = true;
            _camData.requiresDepthOption = CameraOverrideOption.On;
            _camData.volumeLayerMask = 1 << Layer;

            var sunGo = Child("Sole", transform);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.cullingMask = 1 << Layer;
            // Da dietro a sinistra: le ombre cadono in avanti, verso chi guarda.
            sunGo.transform.rotation = Quaternion.LookRotation(-new Vector3(-9f, 10.5f, 4.5f));
            _sun.shadowStrength = 1f;

            var volGo = Child("Effetti", transform);
            _volume = volGo.AddComponent<Volume>();
            _volume.isGlobal = true;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.hideFlags = HideFlags.DontSave;
            _volume.sharedProfile = _profile;

            _dof = _profile.Add<DepthOfField>();
            _dof.mode.Override(DepthOfFieldMode.Bokeh);
            _dof.focusDistance.Override(Focus);
            _dof.focalLength.Override(300f);
            _dof.aperture.Override(2.8f);
            _bloom = _profile.Add<Bloom>();
            _bloom.threshold.Override(1f);
            _bloom.intensity.Override(0.7f);
            _bloom.scatter.Override(0.62f);
            _vignette = _profile.Add<Vignette>();
            _vignette.intensity.Override(0.32f);
            _vignette.smoothness.Override(0.45f);
            _colors = _profile.Add<ColorAdjustments>();
            _profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);

            _woodTex = Pixels(Diorama.WoodTexture(), true);
            _woodMat = Textured(_terrain, _woodTex);
            BuildAtlas();
            _propMat = Textured(_standing, _atlas);
            _rayMat = new Material(_light) { hideFlags = HideFlags.DontSave };
            _rayMat.SetFloat("_Kind", 0);
            _haloMat = new Material(_light) { hideFlags = HideFlags.DontSave };
            _haloMat.SetFloat("_Kind", 1);
            _dustMat = new Material(_light) { hideFlags = HideFlags.DontSave };
            _dustMat.SetFloat("_Kind", 2);
            Show(Child("Pulviscolo", transform), DioramaMeshes.Dust(150).Upload(), _dustMat, false, false);
        }

        /// <summary>Gli oggetti "da vicino" della mappa in un'unica texture, con la riga dove toccano terra.</summary>
        private void BuildAtlas()
        {
            var tex = new List<Texture2D>();
            foreach (var t in Resources.LoadAll<Texture2D>("Map/vicino"))
                if (t.isReadable) tex.Add(t);
            _atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var rects = _atlas.PackTextures(tex.ToArray(), 2, 4096);
            _atlas.filterMode = FilterMode.Point;
            _atlas.wrapMode = TextureWrapMode.Clamp;
            for (var i = 0; rects != null && i < tex.Count; i++)
            {
                var px = tex[i].GetPixels32();
                int w = tex[i].width, h = tex[i].height, foot = 0;
                for (var p = 0; p < px.Length; p++)
                    if (px[p].a > 128) { foot = p / w; break; }
                _props[tex[i].name] = (rects[i], w, h, foot);
            }
        }

        // ---------------------------------------------------------------- uso, un frame alla volta

        /// <summary>
        /// Da chiamare ogni frame finché la scena è a schermo. <paramref name="make"/> costruisce il paesaggio della chiave se è nuovo (su un altro thread);
        /// <paramref name="x"/> è la strada fatta, in unità.
        /// </summary>
        public void Tick(string key, System.Func<Diorama> make, float x, int width, int height, bool high, IReadOnlyList<Figure> figures)
        {
            _lastUsed = Time.frameCount;
            SetQuality(high);
            Resize(width, height);

            if (_shown?.Key != key && _next?.Key != key)
            {
                Drop(_next);
                _next = NewLandscape(key, make);
            }
            else if (_shown?.Key == key && _next != null)
            {
                Drop(_next); // si è tornati indietro prima che fosse pronto
                _next = null;
            }

            // Mezza larghezza inquadrata in fondo alla scena.
            var depth = -Diorama.Back - Eye.z;
            var half = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * depth * width / Mathf.Max(1f, height) + 1f;
            if (_shown != null) Fill(_shown, x, half);
            if (_next != null && Fill(_next, x, half) && _old == null)
            {
                _old = _shown;
                _shown = _next;
                _next = null;
                _shown.Root.gameObject.SetActive(true);
                _fade = 0f;
                if (_old == null) EndFade();
            }
            if (_old != null)
            {
                Fill(_old, x, half);
                _fade += Time.deltaTime / FadeTime;
                if (_fade >= 1f) EndFade();
                else
                {
                    var f = Mathf.SmoothStep(0f, 1f, _fade);
                    Dissolve(_old, f, 1f, 1f - f);
                    Dissolve(_shown, 0f, f, f);
                    Apply(_old.Mood, _shown.Mood, f);
                }
            }
            if (_shown == null)
            {
                _cam.enabled = false;
                return;
            }

            _cam.transform.localPosition = new Vector3(x + Eye.x, Eye.y, Eye.z);
            _cam.transform.localRotation = Quaternion.LookRotation(Look - Eye);
            RenderSettings.sun = _sun;
            PlaceFigures(x, figures);
            _cam.enabled = true;
        }

        /// <summary>Dove cadono a schermo i piedi di un personaggio: 0..1 da sinistra e dall'alto.</summary>
        public Vector2 Project(float x, float offset, float side)
        {
            var at = At(x + offset, side);
            var p = _cam.WorldToViewportPoint(transform.TransformPoint(at));
            return new Vector2(p.x, 1f - p.y);
        }

        private Vector3 At(float x, float side)
        {
            var y = _shown?.D.WalkHeight(x) ?? 0f;
            if (_old != null) y = Mathf.Lerp(_old.D.WalkHeight(x), y, Mathf.SmoothStep(0f, 1f, _fade));
            return new Vector3(x, y, -(Diorama.PathD(x) + side));
        }

        private void EndFade()
        {
            Drop(_old);
            _old = null;
            _fade = 1f;
            Dissolve(_shown, 0f, 1f, 1f);
            Apply(_shown.Mood, _shown.Mood, 1f);
        }

        /// <summary>Lascia vedere solo i puntini tra <paramref name="from"/> e <paramref name="to"/> (vedi FwpDissolve); raggi e aloni si smorzano con <paramref name="light"/>.</summary>
        private static void Dissolve(Landscape l, float from, float to, float light)
        {
            var range = new Vector4(from, to);
            l.CliffMat.SetVector(DissolveId, range);
            l.GrassMat.SetVector(DissolveId, range);
            l.WaterMat.SetVector(DissolveId, range);
            l.WoodMat.SetVector(DissolveId, range);
            l.PropMat.SetVector(DissolveId, range);
            foreach (var p in l.Pieces.Values)
                if (p.Ground != null) p.Ground.SetVector(DissolveId, range);
            l.RayMat.SetVector(ColorId, Linear(l.Mood.Ray) * (l.Mood.RayPower * light));
            l.HaloMat.SetColor(ColorId, HaloColor * light);
        }

        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve"), ColorId = Shader.PropertyToID("_Color");
        private static readonly Color HaloColor = new Color(0.5f, 0.28f, 0.1f);

        private void LateUpdate()
        {
            // Nessuno la guarda più (mappa, menu, battaglia): la telecamera si spegne.
            if (_cam != null && _cam.enabled && Time.frameCount - _lastUsed > 1) _cam.enabled = false;
        }

        private void SetQuality(bool high)
        {
            _sun.shadows = high ? LightShadows.Soft : LightShadows.Hard;
            if (_high == high) return;
            _high = high;
            _dof.active = high;
            _bloom.active = high;
        }

        private void Resize(int width, int height)
        {
            var scale = _high ? 1f : 0.67f;
            var w = Mathf.Clamp(Mathf.RoundToInt(width * scale), 16, 4096);
            var h = Mathf.Clamp(Mathf.RoundToInt(height * scale), 16, 4096);
            if (Output != null && Output.width == w && Output.height == h) return;
            _cam.targetTexture = null;
            if (Output != null)
            {
                Output.Release();
                Destroy(Output);
            }
            Output = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Diorama", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear
            };
            Output.Create();
            _cam.targetTexture = Output;
            _cam.aspect = width / (float)Mathf.Max(1, height);
        }

        /// <summary>Luce e aria tra due paesaggi: <paramref name="t"/> 0 = tutto <paramref name="a"/>, 1 = tutto <paramref name="b"/>.</summary>
        private void Apply(DioramaMood a, DioramaMood b, float t)
        {
            Shader.SetGlobalVector("_FwpSky", Vector4.Lerp(Linear(a.Sky) * a.Ambient, Linear(b.Sky) * b.Ambient, t));
            Shader.SetGlobalVector("_FwpSoil", Vector4.Lerp(Linear(a.Soil) * a.Ambient, Linear(b.Soil) * b.Ambient, t));
            Shader.SetGlobalVector("_FwpFog", Vector4.Lerp(Linear(a.Fog), Linear(b.Fog), t));
            Shader.SetGlobalVector("_FwpFogRange", Vector4.Lerp(new Vector4(a.FogStart, a.FogEnd), new Vector4(b.FogStart, b.FogEnd), t));
            _cam.backgroundColor = Color.Lerp(Rgb(a.Fog), Rgb(b.Fog), t);
            _sun.color = Color.Lerp(Rgb(a.Sun), Rgb(b.Sun), t);
            _sun.intensity = Mathf.Lerp(a.SunPower, b.SunPower, t);
            _dustMat.SetVector(ColorId, Vector4.Lerp(Linear(a.Dust), Linear(b.Dust), t) * 0.7f);
            _colors.postExposure.Override(Mathf.Lerp(a.Exposure, b.Exposure, t));
            _colors.saturation.Override(Mathf.Lerp(a.Saturation, b.Saturation, t));
            _colors.contrast.Override(Mathf.Lerp(a.Contrast, b.Contrast, t));
        }

        private static Color Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        /// <summary>I colori passati con SetVector non li converte Unity: qui diventano lineari (se il progetto lavora in lineare).</summary>
        private static Vector4 Linear(uint c)
        {
            var k = Rgb(c);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? k.linear : k;
        }

        // ---------------------------------------------------------------- paesaggi e pezzi

        private Landscape NewLandscape(string key, System.Func<Diorama> make)
        {
            var l = new Landscape { Key = key, Root = Child("Paesaggio " + key, transform).transform };
            l.Root.gameObject.SetActive(false);
            l.Birth = Task.Run(() =>
            {
                var d = make();
                PixelImage cliff = d.CliffTexture(), grass = d.GrassTexture();
                return (d, DioramaMood.For(d), WorldAssets.ToColors(cliff.W, cliff.H, cliff.Px), cliff.W, cliff.H,
                    WorldAssets.ToColors(grass.W, grass.H, grass.Px), grass.W, grass.H);
            });
            return l;
        }

        /// <summary>Vero quando il paesaggio ha i suoi materiali e si possono montare i pezzi.</summary>
        private bool Born(Landscape l)
        {
            if (l.D != null) return true;
            if (l.Failed || !l.Birth.IsCompleted) return false;
            if (l.Birth.IsFaulted)
            {
                l.Failed = true;
                Debug.LogWarning("[FWP] Paesaggio non riuscito: " + l.Birth.Exception?.GetBaseException().Message);
                return false;
            }
            var b = l.Birth.Result;
            l.Mood = b.mood;
            l.Cliff = Pixels(b.cliff, b.cliffW, b.cliffH, true, true);
            l.CliffMat = Textured(_terrain, l.Cliff);
            l.Grass = Pixels(b.grass, b.grassW, b.grassH, false);
            l.GrassMat = Textured(_standing, l.Grass);
            l.GrassMat.SetFloat("_ReceiveShadows", 1);
            l.GrassMat.SetVector("_Normal", new Vector4(0, 1, 0, 0));
            l.WaterMat = new Material(_water) { hideFlags = HideFlags.DontSave };
            l.WaterMat.SetColor("_Tint", Rgb(l.Mood.Water));
            // Una copia per paesaggio: mentre uno svanisce l'altro compare.
            l.WoodMat = new Material(_woodMat) { hideFlags = HideFlags.DontSave };
            l.PropMat = new Material(_propMat) { hideFlags = HideFlags.DontSave };
            l.RayMat = new Material(_rayMat) { hideFlags = HideFlags.DontSave };
            l.HaloMat = new Material(_haloMat) { hideFlags = HideFlags.DontSave };
            l.D = b.d;
            return true;
        }

        /// <summary>Chiede e monta i pezzi attorno a x, butta quelli lontani. Vero quando tutto quello che si vede è pronto.</summary>
        private bool Fill(Landscape l, float x, float half)
        {
            if (!Born(l)) return false;
            var first = Mathf.FloorToInt((x - half) / Diorama.ChunkWidth);
            var last = Mathf.FloorToInt((x + half) / Diorama.ChunkWidth);
            var ready = true;
            // Un passo per frame, così camminando non si perde mai un frame; solo quando non c'è ancora niente a schermo si monta tutto insieme.
            var steps = _shown == null ? int.MaxValue : 1;
            for (var k = first; k <= last + 1; k++) // uno in più davanti, che si prepari per tempo
            {
                if (l.Pieces.ContainsKey(k)) continue;
                if (!l.Jobs.TryGetValue(k, out var job))
                {
                    var n = k;
                    var d = l.D;
                    l.Jobs[k] = Task.Run(() => Prepare(d.Build(n)));
                }
                else if (job.IsFaulted)
                {
                    Debug.LogWarning("[FWP] Pezzo di paesaggio non riuscito: " + job.Exception?.GetBaseException().Message);
                    l.Jobs.Remove(k);
                    l.Pieces[k] = new Piece { Go = Child("vuoto", l.Root) };
                    continue;
                }
                else if (job.IsCompleted && steps > 0 && (l.Mounting == null || l.Mounting.K == k))
                {
                    var done = false;
                    while (!done && steps-- > 0) done = Mount(l, job.Result);
                    if (done)
                    {
                        l.Jobs.Remove(k);
                        continue;
                    }
                }
                if (k <= last) ready = false;
            }
            if (l.Mounting != null && (l.Mounting.K < first || l.Mounting.K > last + 1))
            {
                // Montato a metà e già uscito di scena.
                l.Jobs.Remove(l.Mounting.K);
                Drop(l.Half);
                l.Mounting = null;
                l.Half = null;
            }
            List<int> far = null;
            foreach (var k in l.Pieces.Keys)
                if (k < first - 1 || k > last + 2) (far ?? (far = new List<int>())).Add(k);
            if (far != null)
                foreach (var k in far)
                {
                    Drop(l.Pieces[k]);
                    l.Pieces.Remove(k);
                }
            return ready;
        }

        /// <summary>Su un altro thread: dal pezzo di paesaggio agli array per la scheda video.</summary>
        private Prepared Prepare(DioramaChunk c)
        {
            var o = new Prepared { K = c.K, W = c.Ground.W, H = c.Ground.H, Ground = WorldAssets.ToColors(c.Ground.W, c.Ground.H, c.Ground.Px) };
            void Part(string name, DioramaMeshes.Data mesh, Surface surface, bool cast, bool receive) => o.Parts.Add((name, mesh, surface, cast, receive));

            Part("terreno", DioramaMeshes.From(c.Top, "terreno"), Surface.Ground, true, true);
            if (c.Sides.Quads > 0) Part("pareti", DioramaMeshes.From(c.Sides, "pareti"), Surface.Cliff, true, true);
            if (c.Water.Quads > 0) Part("acqua", DioramaMeshes.From(c.Water, "acqua"), Surface.Water, false, false);
            if (c.Wood.Count > 0) Part("ponte", DioramaMeshes.Wood(c.Wood), Surface.Wood, true, true);

            const float px = 1f / Diorama.Texels;
            var props = new DioramaMeshes.Standing();
            var halos = new List<(Vector3, float, float, float)>();
            foreach (var p in c.Props)
            {
                if (!_props.TryGetValue(p.Name, out var s)) continue;
                props.Add(p.X, p.Y, p.D, s.w * px * p.Scale, s.h * px * p.Scale, s.foot * px * p.Scale, s.uv, p.Flip, p.Shade);
                if (p.Name.StartsWith("lanterna", System.StringComparison.Ordinal))
                    halos.Add((new Vector3(p.X, p.Y + 0.95f * p.Scale, -p.D - 0.05f), 1.8f, 1.8f, 0f));
            }
            if (!props.Empty) Part("oggetti", props.Build("oggetti"), Surface.Prop, true, false);

            var grass = new DioramaMeshes.Standing();
            for (var i = 0; i < c.Grass.Count; i += 4)
            {
                var s = c.Grass[i + 3];
                grass.Add(c.Grass[i], c.Grass[i + 1], c.Grass[i + 2], 0.5f * s, 0.375f * s, 0.02f, new Rect(0, 0, 1, 1), false, 1f);
            }
            if (!grass.Empty) Part("erba", grass.Build("erba"), Surface.Grass, false, true);

            // Raggi di sole tra gli alberi, fermi nel mondo.
            var rays = new List<(Vector3, float, float, float)>();
            for (var i = 0; i < 4; i++)
            {
                float R(int salt) => (float)WorldGrid.Rand(c.K, i, salt);
                if (R(411) < 0.25f) continue;
                rays.Add((new Vector3((c.K + (i + R(412)) / 4f) * Diorama.ChunkWidth, 3.6f, 3.6f - R(413) * 1.8f), 1f + R(414) * 1.2f, 11f, -31f));
            }
            if (rays.Count > 0) Part("raggi", DioramaMeshes.Cards(rays, "raggi"), Surface.Ray, false, false);
            if (halos.Count > 0) Part("aloni", DioramaMeshes.Cards(halos, "aloni"), Surface.Halo, false, false);
            return o;
        }

        /// <summary>Un passo del montaggio: prima la texture del terreno, poi una mesh alla volta. Vero quando il pezzo è finito (e si vede).</summary>
        private bool Mount(Landscape l, Prepared c)
        {
            if (l.Mounting == null)
            {
                l.Mounting = c;
                l.Step = 0;
                l.Half = new Piece { Go = Child("pezzo " + c.K, l.Root) };
                l.Half.Go.SetActive(false);
                var ground = Pixels(c.Ground, c.W, c.H, false, true);
                l.Half.Owned.Add(ground);
                l.Half.Ground = Textured(_terrain, ground);
                l.Half.Owned.Add(l.Half.Ground);
                return false;
            }
            if (l.Step < c.Parts.Count)
            {
                var (name, data, surface, cast, receive) = c.Parts[l.Step++];
                var mesh = data.Upload();
                l.Half.Owned.Add(mesh);
                Show(Child(name, l.Half.Go.transform), mesh, MaterialOf(l, surface), cast, receive);
                if (l.Step < c.Parts.Count) return false;
            }
            l.Half.Go.SetActive(true);
            l.Pieces[c.K] = l.Half;
            l.Mounting = null;
            l.Half = null;
            return true;
        }

        private Material MaterialOf(Landscape l, Surface s) => s switch
        {
            Surface.Ground => l.Half.Ground,
            Surface.Cliff => l.CliffMat,
            Surface.Water => l.WaterMat,
            Surface.Wood => l.WoodMat,
            Surface.Prop => l.PropMat,
            Surface.Grass => l.GrassMat,
            Surface.Ray => l.RayMat,
            _ => l.HaloMat
        };

        private static void Show(GameObject go, Mesh mesh, Material mat, bool cast, bool receive)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = cast ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            r.receiveShadows = receive;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static GameObject Child(string name, Transform parent)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Material Textured(Shader shader, Texture2D tex)
        {
            var m = new Material(shader) { hideFlags = HideFlags.DontSave };
            m.SetTexture("_BaseMap", tex);
            return m;
        }

        private static Texture2D Pixels(PixelImage img, bool repeat) => Pixels(WorldAssets.ToColors(img.W, img.H, img.Px), img.W, img.H, repeat, true);

        /// <param name="smooth">Filtro bilineare, per lo shader del terreno: i pixel restano netti ma non tremolano scorrendo (vedi FwpTexel).</param>
        private static Texture2D Pixels(Color32[] px, int w, int h, bool repeat, bool smooth = false)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point, wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            tex.SetPixelData(px, 0);
            tex.Apply(false, true);
            return tex;
        }

        // ---------------------------------------------------------------- personaggi

        private void PlaceFigures(float x, IReadOnlyList<Figure> figures)
        {
            for (var i = 0; i < Mathf.Max(figures.Count, _figures.Count); i++)
            {
                if (i >= _figures.Count) _figures.Add(NewFigure());
                var v = _figures[i];
                var on = i < figures.Count && figures[i].Strip != null;
                if (v.Go.activeSelf != on) v.Go.SetActive(on);
                if (!on) continue;
                var f = figures[i];
                const float px = 1f / Diorama.Texels;
                // Le strisce PixelLab sono a 32 pixel per unità; i vecchi disegni a mano (32×32) si raddoppiano.
                var scale = (f.Strip.Height < 40 ? 1.5f : 1f) * px;
                float w = f.Strip.Width * scale, h = f.Strip.Height * scale, foot = f.Strip.Foot * scale;
                float u0 = f.Frame / (float)f.Strip.Frames, u1 = (f.Frame + 1) / (float)f.Strip.Frames;
                if (f.Flip) (u0, u1) = (u1, u0);
                v.Pos[0] = new Vector3(-w / 2, h - foot, 0);
                v.Pos[1] = new Vector3(w / 2, h - foot, 0);
                v.Pos[2] = new Vector3(w / 2, -foot, 0);
                v.Pos[3] = new Vector3(-w / 2, -foot, 0);
                v.Uv[0] = new Vector2(u0, 1);
                v.Uv[1] = new Vector2(u1, 1);
                v.Uv[2] = new Vector2(u1, 0);
                v.Uv[3] = new Vector2(u0, 0);
                for (var c = 0; c < 4; c++)
                {
                    v.Pivot[c] = new Vector4(0, 0, 0, v.Pos[c].x);
                    v.Color[c] = f.Tint;
                }
                v.Mesh.vertices = v.Pos;
                v.Mesh.uv = v.Uv;
                v.Mesh.SetUVs(1, v.Pivot);
                v.Mesh.colors = v.Color;
                if (v.Mesh.GetIndexCount(0) == 0) v.Mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                v.Mesh.bounds = new Bounds(new Vector3(0, h / 2, 0), new Vector3(w * 2, h * 2, w * 2));
                v.Mat.SetTexture("_BaseMap", f.Strip.Texture);
                v.Go.transform.localPosition = At(x + f.Offset, f.Side);
            }
        }

        private FigureView NewFigure()
        {
            var v = new FigureView
            {
                Go = Child("personaggio", transform), Mesh = new Mesh { name = "personaggio", hideFlags = HideFlags.DontSave },
                Mat = new Material(_standing) { hideFlags = HideFlags.DontSave }
            };
            v.Mesh.MarkDynamic();
            Show(v.Go, v.Mesh, v.Mat, true, false);
            return v;
        }

        // ---------------------------------------------------------------- pulizia

        private static void Drop(Piece p)
        {
            Destroy(p.Go);
            foreach (var o in p.Owned) Destroy(o);
        }

        private static void Drop(Landscape l)
        {
            if (l == null) return;
            foreach (var p in l.Pieces.Values) Drop(p);
            if (l.Half != null) Drop(l.Half);
            Destroy(l.Root.gameObject);
            foreach (var o in new Object[] { l.Cliff, l.Grass, l.CliffMat, l.GrassMat, l.WaterMat, l.WoodMat, l.PropMat, l.RayMat, l.HaloMat })
                if (o != null) Destroy(o);
        }

        private void OnDestroy()
        {
            Drop(_shown);
            Drop(_next);
            Drop(_old);
            foreach (var f in _figures)
            {
                Destroy(f.Mesh);
                Destroy(f.Mat);
            }
            foreach (var o in new Object[] { _woodMat, _propMat, _rayMat, _dustMat, _haloMat, _woodTex, _atlas, _profile })
                if (o != null) Destroy(o);
            if (Output == null) return;
            Output.Release();
            Destroy(Output);
        }
    }
}
#endif
