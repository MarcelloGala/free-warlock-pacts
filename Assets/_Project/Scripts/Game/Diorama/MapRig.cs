#if FWP_URP
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>
    /// La mappa "Plastico e tela". Da vicino è un plastico costruito a riquadri attorno a chi guarda (<see cref="MapChunk"/>); allontanandosi si spegne e
    /// restano le curve di livello, la rete sulle zone conquistate (<see cref="MapWeb"/>) e i fili di chi è legato alla patrona (<see cref="MapTrail"/>).
    /// Riprende tutto in <see cref="Output"/>; nomi e clic li mette <see cref="MapView"/>.
    /// </summary>
    public sealed partial class MapRig : MonoBehaviour, IMapStage
    {
        private const int Layer = 28;
        private const int MaxLamps = 12;
        /// <summary>Come in <see cref="PlaceRig"/>: porta le luci della demo a quelle di URP.</summary>
        private const float LightScale = 0.51f;
        private const float Fov = 30, Back = 1.12f;
        /// <summary>Il plastico diventa Tela solo in fondo allo zoom: tra queste parti della distanza più grande.</summary>
        private const float WebFrom = 0.87f, WebTo = 0.99f;
        /// <summary>Oltre questa distanza i riquadri non servono più: basta il mondo da lontano.</summary>
        private const float TilesTo = 190, TilesFade = 172;
        /// <summary>Lo stesso per la mezza distanza.</summary>
        private const float MiddleTo = 950, MiddleFade = 860;
        private const int KeepTiles = 110, KeepExpanses = 100, Workers = 2;
        /// <summary>Più vicino di così la mezza distanza non si vede: non se ne costruisce altra, o chi scorre sentirebbe gli scatti.</summary>
        private const float MiddleFrom = 110;

        public MapLand Land { get; private set; }
        public bool Ready { get; private set; }
        public RenderTexture Output { get; private set; }
        public MapLand.Point Center { get; set; }
        public float Distance { get; set; } = 34;
        public float Now { get; private set; } = 34;
        public float Web { get; private set; }
        /// <summary>Quanto si è lontani da vedere bene i personaggi (0-1): fili e luci si rinforzano per restare leggibili.</summary>
        private float _far;
        public bool Realms { get; set; }
        public float Hour { get; set; } = 10;
        /// <summary>Per le prove: la luce di quest'ora, qualunque ora sia nella partita.</summary>
        public float? ForcedHour { get; set; }
        public float Farthest => Land == null ? 900 : 1.06f * Mathf.Max(Land.Depth, Land.Width / Aspect) / (2 * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Back);
        /// <summary>Da lontano le case si vedono più grandi del vero, o un paese sarebbe un puntino.</summary>
        public float TownGrow => TownGrowAt(Now);
        private static float TownGrowAt(float distance) => Mathf.Lerp(1, 3.6f, Mathf.Clamp01(Mathf.Log(distance / TilesTo) / Mathf.Log(16)));
        public float ViewHeight => ViewHeightAt(Now);
        public float ViewHeightAt(float distance) => 2 * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Back * distance * Roomy;
        public bool Failed { get; private set; }

        private Shader _solid, _water, _clouds, _strand, _glow, _standing;
        private readonly List<Object> _owned = new List<Object>();
        private Camera _cam;
        private Light _sun;
        private DepthOfField _dof;
        private Bloom _bloom;
        private Vignette _vignette;
        private ShadowsMidtonesHighlights _grade;
        private MaterialPropertyBlock _block;
        private Mesh _card;
        private Material _glowMat;
        private MapLand.Point _at;
        private float _pitch;
        private bool _high = true;
        private int _lastUsed = -10;
        private bool _cut = true;
        private PlaceMood _mood;
        private UniversalRenderPipelineAsset _urp;
        private float _shadowsBefore = -1;

        private float Aspect => Output != null ? Output.width / (float)Output.height : 1.6f;
        /// <summary>Su uno schermo stretto ci si allontana un po'.</summary>
        private float Roomy => Mathf.Max(1, 1.15f / Aspect);

        // ---------------------------------------------------------------- nascita

        /// <summary>
        /// Comincia a preparare la mappa (la terra si costruisce su un altro thread: è pronta quando lo dice <see cref="Ready"/>).
        /// Rende null se la grafica 3D non è disponibile: resta la mappa disegnata.
        /// </summary>
        public static MapRig Create(WorldMap map)
        {
            if (map.Grid == null || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return null;
            var names = new[] { "FwpMappa", "FwpMappaAcqua", "FwpNubi", "FwpFilo", "FwpLuce", "FwpSagoma" };
            var loaded = new Shader[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                loaded[i] = Resources.Load<Shader>("Diorama/" + names[i]);
                if (loaded[i] != null && loaded[i].isSupported) continue;
                Debug.LogWarning($"[FWP] Lo shader {names[i]} non funziona su questo PC: resta la mappa disegnata.");
                return null;
            }
            var rig = new GameObject("Mappa") { layer = Layer }.AddComponent<MapRig>();
            (rig._solid, rig._water, rig._clouds, rig._strand, rig._glow, rig._standing) = (loaded[0], loaded[1], loaded[2], loaded[3], loaded[4], loaded[5]);
            rig._urp = urp;
            rig.Build(map);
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

        private Material Mat(Shader shader)
        {
            return Own(new Material(shader) { hideFlags = HideFlags.DontSave });
        }

        private void Build(WorldMap map)
        {
            foreach (var c in Camera.allCameras) c.cullingMask &= ~(1 << Layer);
            _block = new MaterialPropertyBlock();
            BuildCamera();
            _card = Own(DioramaMeshes.Cards(new List<(Vector3, float, float, float)> { (Vector3.zero, 1, 1, 0) }, "alone").Upload());
            _glowMat = Mat(_glow);
            _glowMat.SetFloat("_Kind", 1);
            BuildStrands();
            _making = Task.Run(() =>
            {
                var land = new MapLand(map);
                var heights = land.Overview();
                var world = new World { Land = land, Heights = heights, Colors = land.OverviewColors(heights), Relief = land.Overview(Finer) };
                Plant(world);
                foreach (var skin in land.Sites.Concat(land.Halts).SelectMany(s => land.Town(s).Meshes.Select(m => (m.Key, m.Value, s))).GroupBy(m => m.Key))
                {
                    var parts = skin.Select(m => Turned(m.Value)).ToList();
                    var feet = skin.SelectMany(m => Enumerable.Repeat(new Vector3(m.s.X, m.s.Y, -m.s.D), m.Value.Count));
                    world.Towns.Add((skin.Key, parts.SelectMany(p => p.pos).ToArray(), parts.SelectMany(p => p.normal).ToArray(), parts.SelectMany(p => p.uv).ToArray(), feet.ToArray()));
                }
                return world;
            });
        }

        private void BuildCamera()
        {
            _cam = Child("Telecamera").AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.cullingMask = 1 << Layer;
            _cam.allowHDR = true;
            _cam.allowMSAA = false;
            _cam.fieldOfView = Fov;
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
            _vignette = profile.Add<Vignette>();
            _vignette.intensity.Override(0.32f);
            _vignette.smoothness.Override(0.5f);
            var colors = profile.Add<ColorAdjustments>();
            colors.postExposure.Override(0.2f);
            colors.contrast.Override(8f);
            _grade = profile.Add<ShadowsMidtonesHighlights>();
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        }

        // ---------------------------------------------------------------- un frame

        public void Cut() => _cut = true;

        /// <summary>Da chiamare a ogni frame finché la mappa è a schermo.</summary>
        public void Tick(int width, int height, bool high, IReadOnlyCollection<string> known, IReadOnlyCollection<string> owned, IReadOnlyList<MapUnit> units)
        {
            if (!Ready)
            {
                Resize(width, height);
                if (!Finish()) return;
            }
            _lastUsed = Time.frameCount;
            var dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            _mood = PlaceMood.For("gormash", ForcedHour ?? Hour, false);
            SetQuality(high);
            Resize(width, height);
            MoveCamera(dt);
            Globals();
            LookFor(known);
            Stream();
            MoveUnits(dt, units);
            Weave(owned);
            Glows(owned);
            SetLights();
            _sun.enabled = _cam.enabled = true;
        }

        private void MoveCamera(float dt)
        {
            var follow = _cut ? 1 : 1 - Mathf.Pow(0.93f, dt * 60);
            _cut = false;
            _at = new MapLand.Point(Mathf.Lerp(_at.X, Center.X, follow), Mathf.Lerp(_at.D, Center.D, follow));
            // La distanza scivola in proporzione, così avvicinarsi da molto lontano non è uno strappo.
            Now = Mathf.Exp(Mathf.Lerp(Mathf.Log(Now), Mathf.Log(Distance), follow));
            Web = MapLand.Ease(WebFrom * Farthest, WebTo * Farthest, Now);
            _far = MapLand.Ease(38, 110, Now);
            var pitch = 0.68f + 0.34f * MapLand.Ease(14, 80, Now) + 0.42f * MapLand.Ease(150, 2400, Now);
            _pitch = Mathf.Lerp(_pitch < 0.1f ? pitch : _pitch, Mathf.Max(pitch, OverThePeaks()), follow);
            var far = Now * Roomy * Back;
            var look = new Vector3(_at.X, 1, -_at.D);
            var eye = look + new Vector3(0, Mathf.Sin(_pitch) * far, -Mathf.Cos(_pitch) * far);
            _cam.nearClipPlane = Mathf.Max(1, far * 0.25f);
            _cam.farClipPlane = far * 3 + 60;
            _cam.transform.localPosition = eye;
            _cam.transform.localRotation = Quaternion.LookRotation(look - eye);
            _dof.focusDistance.Override(far);
            _dof.aperture.Override(PlaceRig.Aperture(far, far * 0.2f, Mathf.Lerp(0.9f, 0.3f, Web)));
        }

        /// <summary>
        /// Se tra chi guarda e quello che guarda c'è una cima, quanto bisogna guardare dall'alto per scavalcarla: di un luogo si deve vedere tutto,
        /// altrove basta quello che sta al centro.
        /// </summary>
        private float OverThePeaks()
        {
            if (Now > 160) return 0;
            var site = Now < 80 ? Land.Sites.Find(s => MapLand.Dist(s.X - _at.X, s.D - _at.D) < 5) : null;
            var need = 0f;
            float far = Now * Roomy * Back, end = far * 0.8f;
            void Over(float x, float d)
            {
                var foot = Land.Height(x, d);
                var steep = 0f;
                for (var s = 1.4f; s < end; s += 1.4f) steep = Mathf.Max(steep, Mathf.Atan2(Land.Height(x, d + s) + 0.3f - foot, s));
                // Chi sta più avanti del centro è visto un po' più dall'alto, chi sta dietro un po' meno.
                need = Mathf.Max(need, steep - Mathf.Asin((d - _at.D) * Mathf.Sin(steep) / far));
            }
            if (site == null)
                for (var side = -1; side <= 1; side++) Over(_at.X + side * 1.5f, _at.D);
            else
                for (var d = -site.R; d <= site.R + 1; d += 2)
                for (var x = -site.R; x <= site.R; x += 2) Over(site.X + x, site.D + d);
            return Mathf.Min(need, site == null ? 1.05f : 1.25f);
        }

        private void Globals()
        {
            Shader.SetGlobalFloat("_FwpTela", Web);
            // Una curva ogni mezza unità da vicino, sempre più rade allontanandosi.
            Shader.SetGlobalFloat("_FwpContour", Mathf.Max(0, Mathf.Log(Now / (110 * MapLand.Grow), 2)));
            // La trama delle nuvole si ingrandisce a scatti: da lontano sarebbe solo rumore.
            Shader.SetGlobalFloat("_FwpFar", Mathf.Max(0, Mathf.Log(Now / 45, 2)));
            Shader.SetGlobalFloat("_FwpNear", 1 - MapLand.Ease(TilesFade, TilesTo - 2, Now));
            Shader.SetGlobalFloat("_FwpMiddle", 1 - MapLand.Ease(MiddleFade, MiddleTo - 5, Now));
            Shader.SetGlobalFloat("_FwpTownGrow", TownGrow);
            Shader.SetGlobalTexture("_FwpSeen", _seen);
            Shader.SetGlobalVector("_FwpWorld", new Vector4(Land.Width, Land.Depth, 0, 0));
            Shader.SetGlobalTexture("_FwpTiles", _near.Mask);
            Shader.SetGlobalTexture("_FwpExpanses", _middle.Mask);
            Shader.SetGlobalTexture("_FwpZone", _zone);
            Shader.SetGlobalVector("_FwpZoneRect", new Vector4(_web.ZoneX, _web.ZoneD, _web.ZoneWidth, _web.ZoneDepth));
            Shader.SetGlobalTexture("_FwpRealms", _realmTex);
            _realms = Mathf.MoveTowards(_realms, Realms ? 1 : 0, Time.unscaledDeltaTime * 4);
            Shader.SetGlobalFloat("_FwpRealmsOn", _realms);
        }

        private float _realms;

        // ---------------------------------------------------------------- luci

        private static Vector4 V(float[] c, float power = 1) => new Vector4(c[0], c[1], c[2], 0) * power;
        private static Color Shown(Vector4 c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(c.x, c.y, c.z).gamma : new Color(c.x, c.y, c.z);
        private static Vector4 Trackball(float[] c, float calm) =>
            new Vector4(Mathf.LinearToGammaSpace(Mathf.Lerp(c[0], 1, calm)), Mathf.LinearToGammaSpace(Mathf.Lerp(c[1], 1, calm)), Mathf.LinearToGammaSpace(Mathf.Lerp(c[2], 1, calm)), 0);

        private readonly Vector4[] _lampPos = new Vector4[MaxLamps], _lampColor = new Vector4[MaxLamps];

        private void SetLights()
        {
            var m = _mood;
            var exposure = m.Exposure / PlaceMood.BaseExposure;
            var scale = LightScale * exposure;
            var peak = Mathf.Max(m.SunColor[0], Mathf.Max(m.SunColor[1], m.SunColor[2]));
            _sun.color = Shown(V(m.SunColor, 1 / peak));
            _sun.intensity = peak * scale;
            _sun.transform.localRotation = Quaternion.LookRotation(-new Vector3(m.Sun.X, m.Sun.Y, -m.Sun.D));
            _sun.shadowStrength = 1 - MapLand.Ease(70, 130, Now);
            _sun.shadows = Now > 130 ? LightShadows.None : _high ? LightShadows.Soft : LightShadows.Hard;
            RenderSettings.sun = _sun;
            // Le ombre devono arrivare fin dove si vede il plastico: più in là che nelle altre scene.
            if (_shadowsBefore < 0) _shadowsBefore = _urp.shadowDistance;
            _urp.shadowDistance = Mathf.Clamp(Now * Roomy * Back * 1.9f, 45, 130);

            Vector4 sky = V(m.Background, exposure * 0.9f), dark = new Vector4(0.006f, 0.004f, 0.016f, 0);
            _cam.backgroundColor = Shown(Vector4.Lerp(sky, dark, Web));
            _bloom.threshold.Override(Mathf.Lerp(1.25f, 0.5f, Web));
            _bloom.intensity.Override(Mathf.Lerp(0.7f, 0.95f, Web));
            Vector4 shade = Trackball(m.Shade, Web), bright = Trackball(m.Bright, Web);
            _grade.shadows.Override(shade);
            _grade.midtones.Override((shade + bright) / 2);
            _grade.highlights.Override(bright);

            Shader.SetGlobalVector("_FwpSky", V(m.Sky, scale));
            Shader.SetGlobalVector("_FwpSoil", V(m.Soil, scale));
            Shader.SetGlobalVector("_FwpFog", V(m.Fog, exposure));
            Shader.SetGlobalFloat("_FwpFogDensity", Mathf.Max(1e-6f, 0.0035f * Mathf.Min(1, 45 / Now) * (1 - Web)));

            _materials[MapSkin.Vetro].SetVector("_Emission", V(m.Glass, exposure));
            _farGlass?.SetVector("_Emission", V(m.Glass, exposure));
            Shader.SetGlobalVector("_FwpWaterTint", V(m.Water, exposure));
            foreach (var c in _cloudMats) c.SetVector("_Color", V(m.Fog, exposure));

            var n = 0;
            if (Now < TilesTo && m.Night > 0)
                foreach (var f in _fires.OrderBy(f => MapLand.Dist(f.at.x - _at.X, -f.at.z - _at.D)).Take(MaxLamps))
                {
                    _lampPos[n] = new Vector4(f.at.x, f.at.y + 0.5f, f.at.z - 0.4f, 7);
                    _lampColor[n++] = new Vector4(1, 0.35f, 0.08f, 0) * (13 * f.size * Flicker(f.phase) * m.Night * scale);
                }
            Shader.SetGlobalFloat("_FwpLampCount", n);
            Shader.SetGlobalVectorArray("_FwpLampPos", _lampPos);
            Shader.SetGlobalVectorArray("_FwpLampColor", _lampColor);
        }

        private static float Flicker(float phase) => 1 + Mathf.Sin(Time.time * 13 + phase) * 0.08f + Mathf.Sin(Time.time * 7.3f + phase / 2) * 0.07f;

        private void SetQuality(bool high)
        {
            _bloom.active = true;
            _dof.active = high && Now < 90;
            _high = high;
        }

        private void Resize(int width, int height)
        {
            var scale = _high ? 1f : 0.67f;
            var w = Mathf.Clamp(Mathf.RoundToInt(width * scale), 16, 4096);
            var h = Mathf.Clamp(Mathf.RoundToInt(height * scale), 16, 4096);
            if (Output != null && Output.width == w && Output.height == h) return;
            _cam.targetTexture = null;
            FreeOutput();
            Output = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Mappa", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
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
            // La mappa non è più a schermo: si rimette tutto com'era per le altre scene.
            _cam.enabled = false;
            _cut = true;
            Calm();
        }

        private void Calm()
        {
            if (_shadowsBefore >= 0 && _urp != null) _urp.shadowDistance = _shadowsBefore;
            _shadowsBefore = -1;
            _sun.enabled = false;
            Shader.SetGlobalFloat("_FwpTela", 0);
        }

        // ---------------------------------------------------------------- tra schermo e mondo

        public Vector3 Project(float x, float y, float d)
        {
            var p = _cam.WorldToViewportPoint(new Vector3(x, y, -d));
            return new Vector3(p.x, 1 - p.y, p.z);
        }

        public MapLand.Point? Ground(Vector2 screen)
        {
            if (!Ready) return null;
            var ray = _cam.ViewportPointToRay(new Vector3(screen.x, 1 - screen.y, 0));
            if (ray.direction.y > -1e-3f) return null;
            var at = ray.origin + ray.direction * ((1 - ray.origin.y) / ray.direction.y);
            return new MapLand.Point(at.x, -at.z);
        }

        private void OnDestroy()
        {
            Calm();
            Shader.SetGlobalFloat("_FwpLampCount", 0);
            Shader.SetGlobalFloat("_FwpFogDensity", 0);
            foreach (var c in new[] { _near, _middle })
                if (c != null)
                    foreach (var t in c.Built.Values) Drop(t);
            foreach (var u in _units.Values) u.Drop();
            _silkMesh.Drop();
            _trailMesh.Drop();
            foreach (var o in _owned)
                if (o != null) Destroy(o);
            FreeOutput();
        }
    }
}
#endif
