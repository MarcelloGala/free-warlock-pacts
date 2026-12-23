#if FWP_URP
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>
    /// La cripta in 3D: costruisce <see cref="CryptModel"/>, accende luci ed effetti, ci mette i personaggi e riprende tutto
    /// in <see cref="Output"/>, che la UI mostra a tutto schermo. Non conosce le regole: esegue e basta.
    /// </summary>
    public sealed class RoomRig : MonoBehaviour
    {
        private const int Layer = 29;
        private const int MaxLamps = 8;
        /// <summary>Porta le luci della prova HTML (three.js) a quelle di URP: diviso pi greco, più l'esposizione della prova.</summary>
        private const float LightScale = 0.51f;

        private struct Shot
        {
            public Vector3 Eye, Look;
            public float Fov, Lean, Aperture;
        }

        private static readonly Shot Low = new Shot { Eye = new Vector3(0, 7.4f, -16.4f), Look = new Vector3(0, 0.3f, -0.1f), Fov = 32, Aperture = 2.8f };
        private static readonly Shot High = new Shot { Eye = new Vector3(0, 15, -10.8f), Look = new Vector3(0, 0, -0.2f), Fov = 31, Lean = 0.5f, Aperture = 12f };

        public RenderTexture Output { get; private set; }
        public GroundMarks Marks { get; private set; }
        public CryptModel Model { get; private set; }

        /// <summary>Vista dall'alto invece che di lato.</summary>
        public bool FromAbove;
        /// <summary>Tutto fuori fuoco: c'è un dialogo davanti.</summary>
        public bool Blurred;
        /// <summary>Chi sta al centro dell'attenzione: la telecamera si sposta un poco verso di lui.</summary>
        public RoomFigure Focus;
        /// <summary>Primo piano della ripresa: 0 = inquadratura normale, 1 = stretta sul bozzolo.</summary>
        public float CloseUp;
        public float Shake;

        private Shader _terrain, _standing, _light, _sign;
        private Camera _cam;
        private Light _moon;
        private VolumeProfile _profile;
        private DepthOfField _dof;
        private Bloom _bloom;
        private readonly List<Object> _owned = new List<Object>();
        private readonly List<RoomFigure> _figures = new List<RoomFigure>();
        private Material _threadMat, _glowMat;
        private Mesh _card;
        private MaterialPropertyBlock _block;

        private Vector3 _eye, _look;
        private float _lean, _blur;
        private bool _high = true;
        private int _lastUsed = -10;

        private StandingSprite _cocoon;
        private Texture2D _cocoonShut, _cocoonOpen;
        private Transform _lamp;
        private GameObject _chain;
        private float _lampY, _lampSpeed;
        private bool _lampFalling;

        private readonly Vector4[] _lampPos = new Vector4[MaxLamps], _lampColor = new Vector4[MaxLamps];

        private struct Flame
        {
            public StandingSprite Sprite;
            public MeshRenderer Halo;
            public float Phase, Size;
        }

        private readonly List<Flame> _flames = new List<Flame>();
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
        private Vector3? _boltAt;

        // ---------------------------------------------------------------- nascita

        /// <summary>Crea la stanza, o rende null se la grafica 3D non è disponibile (con il perché nella Console).</summary>
        public static RoomRig Create()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogWarning("[FWP] La Fase 1 ha bisogno di URP: menu FWP > Grafica > Configura URP, poi rilancia.");
                return null;
            }
            var names = new[] { "FwpTerreno", "FwpSagoma", "FwpLuce", "FwpSegno" };
            var loaded = new Shader[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                loaded[i] = Resources.Load<Shader>("Diorama/" + names[i]);
                if (loaded[i] != null && loaded[i].isSupported) continue;
                Debug.LogWarning($"[FWP] Lo shader {names[i]} non funziona su questo PC: la cripta non si può mostrare.");
                return null;
            }
            var rig = new GameObject("Cripta") { layer = Layer }.AddComponent<RoomRig>();
            (rig._terrain, rig._standing, rig._light, rig._sign) = (loaded[0], loaded[1], loaded[2], loaded[3]);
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
            Model = new CryptModel(Arena.Crypt);
            var room = Model.Arena.Room;
            Marks = new GroundMarks(room.X0, room.X1, room.D0, room.D1);
            Own(Marks.Texture);

            BuildCamera();
            BuildRoom();
            _eye = Low.Eye;
            _look = Low.Look;
        }

        private void BuildCamera()
        {
            _cam = Child("Telecamera").AddComponent<Camera>();
            _cam.nearClipPlane = 1f;
            _cam.farClipPlane = 70f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = DioramaRig.Rgb(0x07050d);
            _cam.cullingMask = 1 << Layer;
            _cam.allowHDR = true;
            _cam.allowMSAA = false;
            _cam.enabled = false;
            var data = _cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.requiresDepthOption = CameraOverrideOption.On;
            data.volumeLayerMask = 1 << Layer;

            var moon = Child("Luna");
            _moon = moon.AddComponent<Light>();
            _moon.type = LightType.Directional;
            _moon.cullingMask = 1 << Layer;
            _moon.color = DioramaRig.Rgb(0xa99aff);
            _moon.intensity = 1.7f * LightScale;
            _moon.shadowStrength = 1f;
            _moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.LookRotation(-new Vector3(-7, 12, -6));

            var volume = Child("Effetti").AddComponent<Volume>();
            volume.isGlobal = true;
            _profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            _profile.hideFlags = HideFlags.DontSave;
            volume.sharedProfile = _profile;
            _dof = _profile.Add<DepthOfField>();
            _dof.mode.Override(DepthOfFieldMode.Bokeh);
            _dof.focalLength.Override(300f);
            _bloom = _profile.Add<Bloom>();
            _bloom.threshold.Override(0.95f);
            _bloom.intensity.Override(0.9f);
            _bloom.scatter.Override(0.62f);
            var vignette = _profile.Add<Vignette>();
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.5f);
            var colors = _profile.Add<ColorAdjustments>();
            colors.postExposure.Override(0.2f);
            colors.contrast.Override(8f);
            _profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        }

        private GameObject Put(string part, DioramaMesh mesh, Material mat, bool cast, bool receive, Transform parent = null)
        {
            var go = Child(part, parent);
            DioramaRig.Show(go, Own(DioramaMeshes.From(mesh, part).Upload()), mat, cast, receive);
            return go;
        }

        private Material Stone(PixelImage img, bool repeat) => Own(DioramaRig.Textured(_terrain, Own(DioramaRig.Pixels(img, repeat))));

        private Material Sign(Texture tex, Color tint)
        {
            var m = Own(new Material(_sign) { hideFlags = HideFlags.DontSave });
            m.SetTexture("_BaseMap", tex);
            // Come vettore: i colori oltre 1 (che accendono l'alone) non vanno toccati.
            m.SetVector("_Tint", tint);
            return m;
        }

        /// <summary>Texture con la trasparenza e i pixel netti, per sagome e ragnatele.</summary>
        private Texture2D Cutout(PixelImage img) => Own(DioramaRig.Pixels(WorldAssets.ToColors(img.W, img.H, img.Px), img.W, img.H, false));

        private void BuildRoom()
        {
            var stone = Stone(CryptModel.BrickTexture(), true);
            var wood = Stone(CryptModel.WoodTexture(), true);
            Put("pavimento", Model.Floor, Stone(Model.FloorTexture(), false), false, true);
            Put("pietra", Model.Stone, stone, true, true);
            Put("legno", Model.Wood, wood, true, true);
            Put("buio", Model.Void, Sign(Texture2D.whiteTexture, new Color(0.003f, 0.002f, 0.008f, 1)), false, false);
            Put("fondo", Model.Glow, Sign(Texture2D.whiteTexture, new Color(0.07f, 0.014f, 0.25f, 1)), false, false);
            Put("segni", Model.Marks, Sign(Marks.Texture, Color.white), false, false);

            _card = Own(DioramaMeshes.Cards(new List<(Vector3, float, float, float)> { (Vector3.zero, 1, 1, 0) }, "alone").Upload());
            _glowMat = Own(new Material(_light) { hideFlags = HideFlags.DontSave });
            _glowMat.SetFloat("_Kind", 1);
            _threadMat = Sign(Texture2D.whiteTexture, new Color(1.5f, 0.9f, 2.6f, 0.85f));

            var web = Sign(Cutout(CryptModel.WebTexture()), new Color(0.34f, 0.3f, 0.46f, 0.9f));
            foreach (var w in Model.Webs)
            {
                var go = Child("ragnatela");
                go.transform.localPosition = new Vector3(w.X, w.Y, -w.D);
                go.transform.localRotation = Quaternion.Euler(w.Tilt, w.Turn, w.Roll);
                go.transform.localScale = Vector3.one * w.Size;
                DioramaRig.Show(go, _card, web, false, false);
            }

            _cocoonShut = Cutout(CryptModel.CocoonTexture(0));
            _cocoonOpen = Cutout(CryptModel.CocoonTexture(1));
            _cocoon = new StandingSprite(Child("bozzolo"), _standing);
            _cocoon.Mat.SetFloat("_Glow", 0.25f);
            _cocoon.Go.transform.localPosition = new Vector3(Model.Arena.Cocoon.At.X, Model.Arena.DaisHeight + 0.1f, -Model.Arena.Cocoon.At.D);
            SetCocoon(true);

            var flames = CryptModel.FlameTexture();
            _flameStrip = new SpriteLibrary.Strip { Texture = Cutout(flames), Frames = 3, Width = 12, Height = 18, Fps = 9, Loop = true };
            foreach (var (x, y, d) in Model.Torches) AddFlame(transform, new Vector3(x, y, -d), 1f);

            _lamp = Child("lampadario").transform;
            Put("ruota", Model.Lamp, wood, true, true, _lamp);
            for (var i = 0; i < 6; i++)
            {
                var a = i / 6f * Mathf.PI * 2;
                AddFlame(_lamp, new Vector3(Mathf.Cos(a) * 0.75f, 0.25f, -Mathf.Sin(a) * 0.75f), 0.5f);
            }
            _chain = Child("catena");
            _chain.transform.localPosition = new Vector3(Model.Arena.Lamp.At.X, Model.Arena.Lamp.Height, -Model.Arena.Lamp.At.D);
            DioramaRig.Show(_chain, Own(DioramaMeshes.Wood(new List<DioramaBox> { new DioramaBox { Y = 1.5f, W = 0.05f, H = 3, Depth = 0.05f } }).Upload()), stone, false, true);
            SetLamp(true);

            _bolt = NewCard();
            _bolt.enabled = false;
        }

        private MeshRenderer NewCard()
        {
            var go = Child("alone");
            DioramaRig.Show(go, _card, _glowMat, false, false);
            return go.GetComponent<MeshRenderer>();
        }

        private void AddFlame(Transform parent, Vector3 at, float size)
        {
            var f = new Flame { Sprite = new StandingSprite(Child("fiamma", parent), _standing, false), Halo = NewCard(), Phase = _flames.Count * 2f, Size = size };
            f.Sprite.Mat.SetFloat("_Glow", 2.6f);
            f.Sprite.Go.transform.localPosition = at - new Vector3(0, 0.28f * size, 0);
            f.Halo.transform.SetParent(parent, false);
            f.Halo.transform.localPosition = at + new Vector3(0, 0, -0.1f);
            f.Halo.transform.localScale = Vector3.one * (2.2f * size);
            _flames.Add(f);
        }

        // ---------------------------------------------------------------- comandi

        public RoomFigure AddFigure(string spriteKey, Spot at)
        {
            var f = new RoomFigure(spriteKey, Child("personaggio"), Child("fili"), _standing, _threadMat);
            Place(f, at);
            _figures.Add(f);
            return f;
        }

        public void Remove(RoomFigure f)
        {
            if (f == null || !_figures.Remove(f)) return;
            if (Focus == f) Focus = null;
            f.Drop();
        }

        public void Place(RoomFigure f, Spot at)
        {
            f.At = at;
            f.Ground = Model.Arena.InPit(at) ? 0 : Model.Arena.Height(at);
        }

        public void SetCocoon(bool open)
        {
            var tex = open ? _cocoonOpen : _cocoonShut;
            _cocoon.Set(new SpriteLibrary.Strip { Texture = tex, Frames = 1, Width = tex.width, Height = tex.height }, 0, false, Color.white);
        }

        public void SetLamp(bool up)
        {
            _lampFalling = false;
            _lampSpeed = 0;
            _lampY = up ? Model.Arena.Lamp.Height : 0.15f;
            _chain.SetActive(up);
        }

        public void DropLamp()
        {
            _chain.SetActive(false);
            _lampFalling = true;
        }

        public bool LampFalling => _lampFalling;

        /// <summary>Il proiettile della Deflagrazione: dove si vede adesso, o null per spegnerlo.</summary>
        public void SetBolt(Vector3? at) => _boltAt = at;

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

        /// <summary>Da chiamare a ogni frame finché la stanza è a schermo.</summary>
        public void Tick(int width, int height, bool high)
        {
            _lastUsed = Time.frameCount;
            var dt = Mathf.Min(0.05f, Time.deltaTime);
            SetQuality(high);
            Resize(width, height);
            MoveCamera(dt, width / (float)Mathf.Max(1, height));
            MoveLamp(dt);
            foreach (var f in _figures) f.Tick(dt, _lean);
            MoveSparks(dt);
            foreach (var f in _flames)
            {
                f.Sprite.Set(_flameStrip, (int)(Time.time * _flameStrip.Fps + f.Phase) % 3, false, Color.white, f.Size);
                Tint(f.Halo, new Vector4(1f, 0.35f, 0.08f, 0) * (0.2f * Flicker(f.Phase)));
            }
            _bolt.enabled = _boltAt.HasValue;
            if (_boltAt.HasValue)
            {
                _bolt.transform.localPosition = _boltAt.Value;
                _bolt.transform.localScale = Vector3.one * 0.9f;
                Tint(_bolt, new Vector4(2.2f, 1f, 3.2f, 0));
            }
            SetLights();
            Marks.Upload();
            RenderSettings.sun = _moon;
            _cam.enabled = true;
        }

        private static float Flicker(float phase) => 1 + Mathf.Sin(Time.time * 13 + phase) * 0.08f + Mathf.Sin(Time.time * 7.3f + phase / 2) * 0.07f;

        private void Tint(MeshRenderer card, Vector4 color)
        {
            _block.SetVector("_Color", color);
            card.SetPropertyBlock(_block);
        }

        private void MoveCamera(float dt, float aspect)
        {
            var shot = FromAbove ? High : Low;
            // Schermi stretti: ci si allontana finché la stanza ci sta.
            var eye = shot.Eye * Mathf.Clamp(1.75f / aspect, 1, 1.7f);
            var look = shot.Look;
            if (Focus != null)
            {
                eye.x += Focus.At.X * 0.12f;
                look.x += Focus.At.X * 0.12f;
            }
            var near = new Vector3(Model.Arena.Cocoon.At.X + 0.6f, 1.7f, -Model.Arena.Cocoon.At.D);
            eye = Vector3.Lerp(eye, near + new Vector3(0.8f, 2.2f, -9f), CloseUp);
            look = Vector3.Lerp(look, near, CloseUp);
            var follow = 1 - Mathf.Exp(-dt * 3.7f);
            _eye = Vector3.Lerp(_eye, eye, follow);
            _look = Vector3.Lerp(_look, look, follow);
            _lean = Mathf.Lerp(_lean, shot.Lean, follow);
            _blur = Mathf.MoveTowards(_blur, Blurred ? 1 : 0, dt * 3);
            var shake = Shake > 0.01f ? new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0) * Shake : Vector3.zero;
            Shake *= Mathf.Exp(-dt * 9);
            _cam.fieldOfView = shot.Fov;
            _cam.transform.localPosition = _eye + shake;
            _cam.transform.localRotation = Quaternion.LookRotation(_look - _eye);
            _dof.focusDistance.Override(Mathf.Lerp((_look - _eye).magnitude, 6f, _blur));
            _dof.aperture.Override(shot.Aperture);
        }

        /// <summary>Salta subito all'inquadratura giusta, senza scivolarci (inizio scena).</summary>
        public void Cut()
        {
            MoveCamera(10f, _cam.aspect);
        }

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
            _lamp.localPosition = LampAt;
            _lamp.localRotation = Quaternion.Euler(0, 0, _lampY < 1 ? 4.5f : 0);
        }

        public Vector3 LampAt => new Vector3(Model.Arena.Lamp.At.X, _lampY, -Model.Arena.Lamp.At.D);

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
                Tint(s.Card, s.Color * s.Life);
                _sparks[i] = s;
            }
        }

        private void SetLights()
        {
            var n = 0;
            void Add(Vector3 at, uint color, float power, float range)
            {
                if (n >= MaxLamps) return;
                _lampPos[n] = new Vector4(at.x, at.y, at.z, range);
                _lampColor[n++] = DioramaRig.Linear(color) * (power * LightScale);
            }
            for (var i = 0; i < Model.Lights.Count; i++)
            {
                var l = Model.Lights[i];
                Add(new Vector3(l.X, l.Y, -l.D), l.Color, l.Power * (l.Flicker ? Flicker(i * 2f) : 1), l.Range);
            }
            Add(LampAt + new Vector3(0.75f, 0.35f, -0.4f), 0xffa050, 13 * Flicker(6), 9);
            if (_boltAt.HasValue) Add(_boltAt.Value, 0xb070ff, 22, 7);
            Shader.SetGlobalFloat("_FwpLampCount", n);
            Shader.SetGlobalVectorArray("_FwpLampPos", _lampPos);
            Shader.SetGlobalVectorArray("_FwpLampColor", _lampColor);
            Shader.SetGlobalVector("_FwpSky", DioramaRig.Linear(0x8c86c8) * (1.15f * LightScale));
            Shader.SetGlobalVector("_FwpSoil", DioramaRig.Linear(0x2a2036) * (1.15f * LightScale));
            Shader.SetGlobalVector("_FwpFog", DioramaRig.Linear(0x140d26));
            Shader.SetGlobalVector("_FwpFogRange", new Vector4(14, 60, 0, 0));
        }

        private void SetQuality(bool high)
        {
            if (_high == high) return;
            _high = high;
            _moon.shadows = high ? LightShadows.Soft : LightShadows.Hard;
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
            Output = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Cripta", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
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
            Shader.SetGlobalFloat("_FwpLampCount", 0); // le scene all'aperto non hanno fiaccole
        }

        // ---------------------------------------------------------------- tra schermo e stanza

        /// <summary>Un punto della stanza sullo schermo: 0..1 da sinistra e dall'alto.</summary>
        public Vector2 Project(Vector3 at)
        {
            var p = _cam.WorldToViewportPoint(transform.TransformPoint(at));
            return new Vector2(p.x, 1 - p.y);
        }

        /// <summary>Il punto del pavimento sotto il puntatore (0..1 da sinistra e dall'alto), provando prima i piani più alti.</summary>
        public Spot? Floor(Vector2 screen)
        {
            var ray = _cam.ViewportPointToRay(new Vector3(screen.x, 1 - screen.y, 0));
            var a = Model.Arena;
            foreach (var h in new[] { a.DaisHeight, a.StepsHeight, 0f })
            {
                if (Mathf.Abs(ray.direction.y) < 1e-4f) return null;
                var k = (h - ray.origin.y) / ray.direction.y;
                var p = ray.origin + ray.direction * k;
                var spot = new Spot(p.x, -p.z);
                if (k > 0 && a.Room.Has(spot) && Mathf.Approximately(a.Height(spot), h)) return spot;
            }
            return null;
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat("_FwpLampCount", 0);
            foreach (var f in _figures) f.Drop();
            foreach (var f in _flames) f.Sprite.Drop();
            _cocoon?.Drop();
            foreach (var o in _owned)
                if (o != null) Destroy(o);
            FreeOutput();
        }
    }
}
#endif
