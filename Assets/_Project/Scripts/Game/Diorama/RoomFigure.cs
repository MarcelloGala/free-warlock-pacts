#if FWP_URP
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Un personaggio nella stanza: dove sta, che animazione fa, e i fili se ha un patto.</summary>
    public sealed class RoomFigure
    {
        private const int Strands = 3, Joints = 14;

        public Spot At;
        /// <summary>Quanto è sprofondato sotto il pavimento (chi cade nella fossa).</summary>
        public float Sunk;
        public float Ground;
        public bool Left;
        public bool Visible = true;
        /// <summary>Lampo chiaro quando viene colpito; si spegne da solo.</summary>
        public float Flash;
        /// <summary>Tirato (1) o molle (0). Negativo: nessun filo.</summary>
        public float Pull = -1f;
        /// <summary>In paese i fili salgono dritti nel cielo, invece di raccogliersi sotto il soffitto.</summary>
        public bool OpenSky;

        /// <summary>Ingrandimento e tinta di chi usa il disegno di un altro.</summary>
        public float Size = 1f;
        public Color Tint = Color.white;
        /// <summary>Quanta luce fa da sé: chi sta lontano nella foschia ne vuole di più per vedersi.</summary>
        public float Shine = 0.28f;

        private readonly StandingSprite _sprite;
        private readonly string _key;
        private string _anim;
        private SpriteLibrary.Strip _strip;
        private float _start, _fps, _lunge, _shownPull;
        private bool _loop, _reverse;

        private readonly GameObject _threads;
        private readonly Mesh _threadMesh;
        private readonly Vector3[] _threadPos;

        public RoomFigure(string key, GameObject go, GameObject threads, Shader standing, Material threadMat)
        {
            _key = key;
            _sprite = new StandingSprite(go, standing);
            _sprite.Mat.SetFloat("_Figure", 1);
            _threads = threads;
            _threadMesh = new Mesh { name = "fili", hideFlags = HideFlags.DontSave };
            _threadMesh.MarkDynamic();
            _threadPos = new Vector3[Strands * Joints * 4];
            var uv = new Vector2[_threadPos.Length];
            var ix = new int[Strands * Joints * 6];
            for (var q = 0; q < Strands * Joints; q++)
            {
                int v = q * 4, i = q * 6;
                uv[v + 1] = Vector2.right;
                uv[v + 2] = Vector2.one;
                uv[v + 3] = Vector2.up;
                ix[i] = v; ix[i + 1] = v + 1; ix[i + 2] = v + 2;
                ix[i + 3] = v; ix[i + 4] = v + 2; ix[i + 5] = v + 3;
            }
            _threadMesh.vertices = _threadPos;
            _threadMesh.uv = uv;
            _threadMesh.triangles = ix;
            _threadMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100);
            DioramaRig.Show(threads, _threadMesh, threadMat, false, false);
            Play("idle");
        }

        /// <summary>L'altezza della testa dai piedi, per appendere nome e vita.</summary>
        public float Height => _strip == null ? 1.4f : Mathf.Min(1.55f, (_strip.Height - _strip.Foot) / 32f) * Size;

        public Vector3 Feet => new Vector3(At.X, Ground - Sunk, -At.D);

        /// <summary>Cambia animazione. Se è disegnata di lato si usa quella, così guarda davvero verso il nemico.</summary>
        public void Play(string anim, float fps = 0, bool loop = true, bool reverse = false)
        {
            if (loop && _anim == anim) return;
            _anim = anim;
            _strip = SpriteLibrary.Has(_key, anim + "-lato") ? SpriteLibrary.Get(_key, anim + "-lato") : SpriteLibrary.Get(_key, anim);
            _fps = fps > 0 ? fps : _strip?.Fps ?? 6;
            _loop = loop;
            _reverse = reverse;
            _start = Time.time;
        }

        /// <summary>
        /// Un'animazione una volta sola; ritorna quanto dura. Poi torna in guardia da solo, tranne chi cade o si rialza (tiene l'ultima posa).
        /// Chi non l'ha disegnata scatta in avanti.
        /// </summary>
        public float Once(string anim, float fps = 14, bool reverse = false)
        {
            if (!SpriteLibrary.Has(_key, anim) && !SpriteLibrary.Has(_key, anim + "-lato"))
            {
                _lunge = 1f;
                return 0.56f;
            }
            Play(anim, fps, false, reverse);
            return _strip.Frames / fps;
        }

        public void Face(Spot to)
        {
            if (Mathf.Abs(to.X - At.X) > 0.05f) Left = to.X < At.X;
        }

        public void Tick(float dt, float lean)
        {
            _sprite.Go.SetActive(Visible && _strip != null);
            Flash = Mathf.Max(0, Flash - dt * 3.6f);
            _lunge = Mathf.Max(0, _lunge - dt * 1.9f);
            if (Visible && _strip != null)
            {
                var frame = (int)((Time.time - _start) * _fps);
                if (!_loop && _anim != "death" && frame >= _strip.Frames)
                {
                    Play("idle");
                    frame = 0;
                }
                frame = _loop ? frame % _strip.Frames : Mathf.Min(frame, _strip.Frames - 1);
                if (_reverse) frame = _strip.Frames - 1 - frame;
                _sprite.Set(_strip, frame, Left, Tint, Size);
                _sprite.Mat.SetFloat("_Glow", Shine + Flash * 1.6f);
                var push = Mathf.Sin(_lunge * Mathf.PI) * (Left ? -1 : 1);
                _sprite.Go.transform.localPosition = Feet + new Vector3(push * 0.42f, 0, 0);
                _sprite.Go.transform.localRotation = Quaternion.Euler(lean * Mathf.Rad2Deg, 0, -push * 12f);
            }
            DrawThreads(dt, lean);
        }

        /// <summary>
        /// Tre fili dall'alto fino a testa e mani: dritti e vibranti se tesi, morbidi se molli. Scendono dietro la figura, anche
        /// quando è inclinata verso la telecamera.
        /// </summary>
        private void DrawThreads(float dt, float lean)
        {
            var on = Visible && Pull >= 0;
            _threads.SetActive(on);
            if (!on) return;
            _shownPull = Mathf.Lerp(_shownPull, Pull, 1 - Mathf.Exp(-dt * 7f));
            var t = Time.time;
            var width = 0.007f + _shownPull * 0.009f;
            var feet = Feet;
            var slope = Mathf.Tan(lean);
            float Behind(float height) => 0.05f + Mathf.Min(height, 2) * slope;
            Vector3 Joint(int strand, float u)
            {
                if (OpenSky)
                {
                    float rise = 3 + _shownPull * 10, loose = (1 - _shownPull) * 0.6f, taut = Mathf.Sin(u * Mathf.PI) * 0.35f * _shownPull;
                    var up = (strand == 1 ? Height : 0.75f) + u * rise;
                    return feet + new Vector3((strand - 1) * 0.33f + Mathf.Sin(t * 31 + u * 9) * 0.09f * taut + Mathf.Sin(u * 5 + t * 0.9f) * loose * u, up, Behind(up) + u * 1.2f);
                }
                float x0 = feet.x + (strand - 1) * 0.33f, y0 = feet.y + (strand == 1 ? Height : 0.75f), x1 = feet.x * 0.7f + (strand - 1) * 0.5f;
                var sway = Mathf.Sin(u * Mathf.PI * 1.5f + t * 0.9f + strand * 2) * (1 - _shownPull) * 0.8f * u + Mathf.Sin(t * 38 + strand) * 0.012f * _shownPull;
                var y = y0 + (7.5f - y0) * u;
                return new Vector3(x0 + (x1 - x0) * u + sway, y, feet.z + Behind(y - feet.y) + u * 0.6f);
            }
            for (var s = 0; s < Strands; s++)
            for (var i = 0; i < Joints; i++)
            {
                Vector3 a = Joint(s, i / (float)Joints), b = Joint(s, (i + 1) / (float)Joints);
                var dir = b - a;
                var side = new Vector3(dir.y, -dir.x, 0).normalized * width;
                var v = (s * Joints + i) * 4;
                _threadPos[v] = a - side;
                _threadPos[v + 1] = a + side;
                _threadPos[v + 2] = b + side;
                _threadPos[v + 3] = b - side;
            }
            _threadMesh.vertices = _threadPos;
        }

        /// <summary>Con che animazione parte, sfasata: così chi sta fermo non respira tutto insieme.</summary>
        public void Shuffle() => _start -= Random.value * 2;

        public void Drop()
        {
            _sprite.Drop();
            Object.Destroy(_threadMesh);
            Object.Destroy(_threads);
        }
    }
}
#endif
