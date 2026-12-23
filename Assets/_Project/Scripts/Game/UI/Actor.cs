using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Un personaggio sul palco isometrico: sprite, nome, barra PF, numeri di danno.</summary>
    public sealed class Actor
    {
        public readonly string Id;
        public readonly SpriteElement Sprite = new SpriteElement();
        public readonly Label Name;
        public readonly VisualElement HpBar;
        private readonly VisualElement _hpFill;
        public readonly Label Damage;

        public string BaseAnim = "idle";
        public string TempAnim;
        public float TempUntil;
        public float DamageUntil;
        public string Key;
        public bool Flip;
        /// <summary>Verso dove cammina (per la camminata di lato degli sprite PixelLab). Di base verso sinistra, come la fila in viaggio.</summary>
        public bool WalkLeft = true;
        /// <summary>In battaglia: usa le pose girate di tre quarti ("idle-lato"...) dove ci sono, guardando verso i nemici.</summary>
        public bool Turned;
        /// <summary>Con le pose girate: guarda a sinistra (chi sta a destra del campo); le pose girate guardano a destra.</summary>
        public bool TurnedLeft;
        public Color Tint = Color.white;
        public Color Fallback = Color.gray;
        public bool Dead;
        public bool Down;

        public Actor(string id, VisualElement parent, System.Action onClick, bool big = false)
        {
            Id = id;
            if (big) Sprite.AddToClassList("sprite--big");
            parent.Add(Sprite);
            Name = Ui.Text("", "sprite-name", parent);
            Name.pickingMode = PickingMode.Ignore;
            HpBar = Ui.Bar(1f, Ui.Hp, "sprite-hp", parent);
            _hpFill = HpBar.Q(className: "bar-fill");
            Damage = Ui.Text("", "dmg", parent);
            Damage.pickingMode = PickingMode.Ignore;
            Status = Ui.Text("", "sprite-status", parent);
            Status.pickingMode = PickingMode.Ignore;
            Shadow = Ui.El("sprite-shadow", parent);
            Shadow.pickingMode = PickingMode.Ignore;
            Shadow.SendToBack();
            if (onClick != null) Sprite.RegisterCallback<ClickEvent>(_ => onClick());
        }

        public readonly VisualElement Shadow;
        public readonly Label Status;
        private Vector2? _pos;
        private Vector2 _lastTarget;
        private readonly System.Collections.Generic.Queue<Vector2> _path = new System.Collections.Generic.Queue<Vector2>();
        private Vector2 _lungeDir;
        private float _lungeStart = -10f;
        private float _shakeUntil;
        public bool Moving => _path.Count > 0;
        public Vector2 Position => _pos ?? Vector2.zero;
        public const float WalkSpeed = 260f;

        /// <summary>Mette subito l'attore in un punto (senza camminare).</summary>
        public void Place(Vector2 p)
        {
            _path.Clear();
            _pos = p;
            _lastTarget = p;
            Apply(p);
        }

        /// <summary>Cammina fino a un punto (in coda ad altri passi).</summary>
        public void WalkTo(Vector2 p)
        {
            if (_pos == null)
            {
                Place(p);
                return;
            }
            if ((p - _lastTarget).sqrMagnitude < 1f) return;
            _path.Enqueue(p);
            _lastTarget = p;
        }

        /// <summary>Affondo verso un bersaglio (attacco in mischia).</summary>
        public void Lunge(Vector2 toward)
        {
            var d = toward - Position;
            _lungeDir = d.sqrMagnitude > 1f ? d.normalized : Vector2.zero;
            _lungeStart = Time.time;
        }

        public void Shake(float seconds) => _shakeUntil = Time.time + seconds;

        public void SetActive(bool on)
        {
            Shadow.EnableInClassList("sprite-shadow--active", on);
            Name.EnableInClassList("sprite-name--active", on);
        }

        private void Apply(Vector2 p)
        {
            foreach (var e in new VisualElement[] { Sprite, Name, HpBar, Damage, Shadow, Status })
            {
                e.style.left = p.x;
                e.style.top = p.y;
            }
        }

        private void Motion()
        {
            if (_pos == null) return;
            var p = _pos.Value;
            if (_path.Count > 0)
            {
                var target = _path.Peek();
                var step = WalkSpeed * Time.deltaTime;
                var d = target - p;
                if (Mathf.Abs(d.x) > 1f) WalkLeft = d.x < 0;
                if (d.magnitude <= step)
                {
                    p = target;
                    _path.Dequeue();
                }
                else p += d.normalized * step;
                _pos = p;
            }
            var offset = Vector2.zero;
            var t = (Time.time - _lungeStart) / 0.35f;
            if (t >= 0 && t <= 1) offset += _lungeDir * Mathf.Sin(t * Mathf.PI) * 34f;
            if (Time.time < _shakeUntil) offset += new Vector2(Mathf.Sin(Time.time * 90f) * 4f, 0);
            Apply(p + offset);
        }

        /// <summary>Lo sprite e l'ombra li disegna la scena 3D: qui restano nome, barra e area cliccabile.</summary>
        public void SetIn3D(bool on)
        {
            if (Sprite.Drawn == !on) return;
            Sprite.Drawn = !on;
            Sprite.MarkDirtyRepaint();
            Ui.SetVisible(Shadow, !on);
        }

        public void SetHp(int hp, int max)
        {
            _hpFill.style.width = Length.Percent(Mathf.Clamp01(max <= 0 ? 0 : (float)hp / max) * 100f);
            _hpFill.style.backgroundColor = hp <= 0 ? Ui.Blood : (float)hp / max < 0.4f ? Ui.Gold : Ui.Hp;
        }

        public void Flash(string anim, float seconds)
        {
            TempAnim = anim;
            TempUntil = Time.time + seconds;
        }

        public void ShowDamage(string text, string kindClass)
        {
            Damage.text = text;
            Damage.RemoveFromClassList("dmg--heal");
            Damage.RemoveFromClassList("dmg--miss");
            if (kindClass != null) Damage.AddToClassList(kindClass);
            DamageUntil = Time.time + 1.1f;
        }

        public void Animate()
        {
            Motion();
            var anim = Dead ? "death" : Down ? "down" : Time.time < TempUntil ? TempAnim : Moving ? "walk" : BaseAnim;
            var flip = SpriteLibrary.FlipFor(Key, anim, WalkLeft, Flip);
            if (Turned)
            {
                // Chi non ha la posa girata giusta usa quella girata più vicina (i mostri non lanciano magie e non hanno "a terra").
                var turned = SpriteLibrary.Has(Key, anim + "-lato") ? anim + "-lato"
                    : anim == "cast" && SpriteLibrary.Has(Key, "attack-lato") ? "attack-lato"
                    : (anim == "down" || anim == "sit") && SpriteLibrary.Has(Key, "idle-lato") ? "idle-lato" : null;
                if (turned != null)
                {
                    anim = turned;
                    flip = TurnedLeft;
                }
            }
            Sprite.Set(Key, anim, flip, Dead ? new Color(Tint.r, Tint.g, Tint.b, 0.6f) : Tint, Fallback);
            Sprite.Animate();
            Ui.SetVisible(Damage, Time.time < DamageUntil);
            if (Time.time < DamageUntil)
                Damage.style.translate = new Translate(-20, -120 - (1.1f - (DamageUntil - Time.time)) * 30f, 0);
        }

        public void Remove()
        {
            Sprite.RemoveFromHierarchy();
            Name.RemoveFromHierarchy();
            HpBar.RemoveFromHierarchy();
            Damage.RemoveFromHierarchy();
            Shadow.RemoveFromHierarchy();
            Status.RemoveFromHierarchy();
        }
    }
}
