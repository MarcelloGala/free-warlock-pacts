using System.Linq;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Le 3 carte di una scelta di livello, sopra la mappa: pacchetto di livello 1, poi trucchetti, incantesimi,
    /// invocazioni, talenti... una scelta alla volta. Gratis: si clicca una carta e basta.
    /// </summary>
    public sealed class LevelCardsView
    {
        public VisualElement Root { get; }
        private GameController _game;
        private string _prayerId;
        private Label _text;
        private Label _error;

        public bool IsOpen => _prayerId != null;
        public event System.Action Closed;

        public LevelCardsView()
        {
            Root = new VisualElement();
            Root.style.position = Position.Absolute;
            Root.style.left = 0;
            Root.style.top = 0;
            Root.style.right = 0;
            Root.style.bottom = 0;
            Root.style.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 0.72f);
            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            Root.style.paddingLeft = 16;
            Root.style.paddingRight = 16;
            Ui.SetVisible(Root, false);
        }

        public void Bind(GameController game)
        {
            _game = game;
            _prayerId = null;
            Ui.SetVisible(Root, false);
        }

        public void Open(string prayerId)
        {
            _prayerId = prayerId;
            Build();
            Ui.SetVisible(Root, true);
            _game.MarkDirty();
        }

        private void Close()
        {
            var was = _prayerId != null;
            _prayerId = null;
            Ui.SetVisible(Root, false);
            if (was) Closed?.Invoke();
            _game?.MarkDirty();
        }

        private int _revision;

        public void Refresh()
        {
            if (_prayerId == null) return;
            var p = _game.S.Altar.Find(_prayerId);
            if (p == null)
            {
                Close();
                return;
            }
            // Il narratore ha scritto qualcosa di nuovo (righe di colore delle carte): ridisegna.
            if (_revision != _game.Sim.TextRevision)
            {
                _revision = _game.Sim.TextRevision;
                Build();
                return;
            }
            if (_text != null && p.Text != null && _text.text != "«" + p.Text + "»") _text.text = "«" + p.Text + "»";
        }

        private void Build()
        {
            Root.Clear();
            var s = _game.S;
            var p = s.Altar.Find(_prayerId);
            var hero = p != null ? s.Hero(p.HeroId) : null;
            if (p == null || hero == null)
            {
                Close();
                return;
            }

            Ui.Text($"{Simulation.PrayerTitle(p)} · {hero.Name}", "modal-title", Root);
            var sub = p.ChoiceKind == CardKind.Pacchetto
                ? "Scegli il pacchetto di livello 1: 2 trucchetti, 2 incantesimi, 1 invocazione."
                : $"Scegli una carta. {(p.ChoicesLeft > 0 ? $"Dopo questa: ancora {p.ChoicesLeft} scelt{(p.ChoicesLeft == 1 ? "a" : "e")} per questo livello." : "È l'ultima scelta di questo livello.")} Non costa Potere.";
            Ui.Text(sub, "k", Root);
            _text = Ui.Text(p.Text != null ? "«" + p.Text + "»" : "…sta pregando…", "prayer-text", Root);
            _text.style.maxWidth = 900;

            var row = Ui.El("row", Root);
            row.style.justifyContent = Justify.Center;
            row.style.alignItems = Align.Stretch;
            var choices = p.Choices;
            for (var i = 0; i < choices.Count; i++)
            {
                var idx = i;
                row.Add(BigCard(choices[i], i == 0, () => Answer(PrayerAnswer.Concedi, idx)));
            }

            _error = Ui.Text("", "error", Root);
            var bottom = Ui.El("row", Root);
            var self = Ui.Btn("Lascia scegliere a lui", () => Answer(PrayerAnswer.Taci, 0), "btn--bad", bottom);
            self.tooltip = $"Prende la carta che voleva lui ({p.Requested?.Name}). Diffidenza +1.";
            Ui.Btn("Più tardi", Close, null, bottom);
            Ui.Text("Finché non scegli, non sale di livello. Scegliere tu: Devozione +1.", "k", Root);
        }

        private VisualElement BigCard(Card card, bool wanted, System.Action onClick)
        {
            var b = new Button(onClick) { text = "" };
            b.AddToClassList("btn");
            b.AddToClassList("card");
            b.AddToClassList("card--" + card.Rarity);
            b.style.width = 250;
            b.style.minHeight = 300;
            b.style.marginLeft = 8;
            b.style.marginRight = 8;
            b.style.flexDirection = FlexDirection.Column;
            b.style.alignItems = Align.Stretch;
            b.style.justifyContent = Justify.FlexStart;
            b.style.borderTopWidth = 2;
            b.style.borderBottomWidth = 2;
            b.style.borderRightWidth = 2;

            var kind = card.Kind == CardKind.Incantesimo ? $"Incantesimo di {card.SpellLevel}° livello" : WarlockCatalog.KindName(card.Kind);
            Ui.Text(kind.ToUpperInvariant(), "k", b);
            Ui.Text(card.Name, "card-name", b);
            if (wanted) Ui.Text("è quella che vorrebbe", "k acc", b);
            Ui.Text(card.Description, "wrap", b);
            PrayerDialog.Flavor(b, PrayerDialog.CardFlavor(_game, card));

            if (card.Bundle != null)
            {
                foreach (var id in card.Bundle)
                {
                    var inner = CardPool.Get(id);
                    if (inner == null) continue;
                    var label = inner.Kind == CardKind.Trucchetto ? "Trucchetto" : inner.Kind == CardKind.Incantesimo ? "Incantesimo" : "Invocazione";
                    var line = Ui.Text($"{label}: {inner.Name}", "wrap", b);
                    line.tooltip = inner.Description;
                }
            }
            var fx = card.Effect;
            var parts = new System.Collections.Generic.List<string>();
            if (fx.Attack != 0) parts.Add($"colpire {fx.Attack:+0;-0}");
            if (fx.Damage != 0) parts.Add($"danni {fx.Damage:+0;-0}");
            if (fx.Armor != 0) parts.Add($"CA {fx.Armor:+0;-0}");
            if (fx.MaxHp != 0) parts.Add($"PF {fx.MaxHp:+0;-0}");
            if (fx.AreaDamage != 0) parts.Add($"area {fx.AreaDamage}");
            if (card.Spell != null && card.Spell.Use == SpellUse.Nessuno) parts.Add("fuori dalla battaglia");
            if (parts.Count > 0) Ui.Text(string.Join(" · ", parts), "k acc", b);
            var tags = PrayerRules.TagsOf(card);
            if (tags.Count > 0) Ui.Text(string.Join(" · ", tags.Select(t => t.ToString().ToLowerInvariant())), "k", b);
            return b;
        }

        private void Answer(PrayerAnswer a, int index)
        {
            var error = _game.Do(Command.Answer(_prayerId, a, index, 0));
            if (error != null)
            {
                _error.text = error;
                return;
            }
            // La prossima scelta dello stesso warlock si apre subito, così si sceglie di fila.
            var s = _game.S;
            var next = s.Altar.Open.FirstOrDefault(x => x.Type == PrayerType.Crescita && s.Hero(x.HeroId)?.Pact?.LordId == s.Player.Id);
            if (next != null)
            {
                _prayerId = next.Id;
                Build();
                _game.MarkDirty();
                return;
            }
            Close();
        }
    }
}
