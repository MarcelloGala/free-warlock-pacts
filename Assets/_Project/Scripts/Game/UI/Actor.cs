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
            if (onClick != null) Sprite.RegisterCallback<ClickEvent>(_ => onClick());
        }

        public void Place(Vector2 p)
        {
            foreach (var e in new VisualElement[] { Sprite, Name, HpBar, Damage })
            {
                e.style.left = p.x;
                e.style.top = p.y;
            }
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
            var anim = Dead ? "death" : Down ? "down" : Time.time < TempUntil ? TempAnim : BaseAnim;
            Sprite.Set(Key, anim, Flip, Dead ? new Color(Tint.r, Tint.g, Tint.b, 0.6f) : Tint, Fallback);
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
        }
    }
}
