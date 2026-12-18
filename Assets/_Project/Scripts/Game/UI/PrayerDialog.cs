using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Una preghiera aperta: il mondo si ferma finché non rispondi o la richiudi.</summary>
    public sealed class PrayerDialog
    {
        public VisualElement Root { get; }
        private readonly VisualElement _box;
        private Label _text;
        private Label _error;
        private GameController _game;
        private string _prayerId;
        private int _alternative;
        private int _price;

        public bool IsOpen => _prayerId != null;

        public PrayerDialog()
        {
            Root = Ui.El("modal-bg");
            _box = Ui.El("modal", Root);
            Ui.SetVisible(Root, false);
        }

        public void Bind(GameController game)
        {
            _game = game;
            Close();
        }

        public void Open(string prayerId)
        {
            _prayerId = prayerId;
            _alternative = 0;
            _price = 0;
            Build();
            Ui.SetVisible(Root, true);
            _game.MarkDirty();
        }

        /// <summary>Scatta quando la preghiera si chiude (risposta data o finestra chiusa).</summary>
        public event System.Action Closed;

        private void Close()
        {
            var wasOpen = _prayerId != null;
            _prayerId = null;
            if (wasOpen) Closed?.Invoke();
            Ui.SetVisible(Root, false);
            _game?.MarkDirty();
        }

        public void Refresh()
        {
            if (_prayerId == null) return;
            var p = _game.S.Altar.Find(_prayerId);
            if (p == null)
            {
                Close();
                return;
            }
            if (_text != null && p.Text != null && _text.text != "«" + p.Text + "»") _text.text = "«" + p.Text + "»";
        }

        private void Build()
        {
            _box.Clear();
            var s = _game.S;
            var p = s.Altar.Find(_prayerId);
            var hero = p != null ? s.Hero(p.HeroId) : null;
            if (p == null || hero == null)
            {
                Close();
                return;
            }

            var scroll = new ScrollView();
            _box.Add(scroll);
            var c = scroll.contentContainer;

            Ui.Text($"{Simulation.PrayerTitle(p)} · {hero.Name}", "modal-title", c);
            var bond = hero.Pact;
            Ui.Text($"{hero.ClassName} liv. {hero.Level} · {string.Join(", ", hero.Traits)} · {hero.Quirk}", "k", c);
            var bars = Ui.El("row", c);
            Stat(bars, "Devozione", bond.Devotion, Ui.Devotion);
            Stat(bars, "Diffidenza", bond.Distrust, Ui.Distrust);
            if (bond.Craving > 0) Stat(bars, "Brama", bond.Craving, Ui.Blood);

            _text = Ui.Text(p.Text != null ? "«" + p.Text + "»" : "…sta ancora pregando…", "prayer-text", c);
            if (!string.IsNullOrEmpty(p.Reason)) Ui.Text("Perché: " + p.Reason, "k", c);

            if (p.Requested != null)
            {
                var choices = p.Choices;
                Ui.Text(choices.Count > 1 ? "Scegli il dono (la prima è quella che chiede)" : "Chiede", "panel-title", c);
                var row = Ui.El("row-wrap", c);
                for (var i = 0; i < choices.Count; i++)
                {
                    var idx = i;
                    var b = CardBox(row, choices[i], choices.Count > 1 ? () => { _alternative = idx; Build(); } : (System.Action)null, CardFlavor(_game, choices[i]));
                    if (choices.Count > 1)
                    {
                        b.AddToClassList("choice");
                        b.EnableInClassList("choice--on", i == _alternative);
                    }
                }
            }
            if (p.TempterLordId != null) Ui.Text($"Lo tenta: {s.Lord(p.TempterLordId)?.Name}. {(bond.ApostasyRisk ? "Con questa Diffidenza, se taci passa a lui." : "Per ora la Diffidenza non basta a farlo andare via.")}", "wrap blood", c);
            if (p.CompanionId != null) Ui.Text($"Prega per {s.Hero(p.CompanionId)?.Name}: se concedi, diventa un tuo warlock (serve Presa libera).", "wrap", c);
            if (p.Blocking) Ui.Text("Finché non rispondi non sale di livello.", "k", c);

            var allowed = p.AllowedAnswers;
            var answers = Ui.El("answers", c);
            foreach (var a in allowed)
            {
                var answer = a;
                var cost = PrayerRules.Cost(p, a, _alternative);
                var (dev, dis) = PrayerRules.BondDelta(p, a, hero);
                var b = new Button(() => Answer(answer)) { text = "" };
                Ui.AddClasses(b, "btn answer " + (a == PrayerAnswer.Taci ? "btn--bad" : a == PrayerAnswer.Rilancia ? "btn--gold" : "btn--pri"));
                Ui.Text(p.AnswerLabel(a), "answer-title", b);
                Ui.Text(cost > 0 ? $"{cost} Potere" : "gratis", "answer-sub", b);
                Ui.Text(Explain(p, a, dev, dis), "answer-sub", b);
                b.SetEnabled(s.Player.Power >= cost);
                answers.Add(b);
            }

            _error = Ui.Text("", "error", c);
            var bottom = Ui.El("row", c);
            Ui.El("spacer", bottom);
            Ui.Btn("Più tardi", Close, null, bottom);
        }

        private string Explain(Prayer p, PrayerAnswer a, int dev, int dis)
        {
            string Sign(int v) => v > 0 ? "+" + v : v.ToString();
            var bond = $"Devozione {Sign(dev)}, Diffidenza {Sign(dis)}";
            return (p.Type, a) switch
            {
                (PrayerType.Supplica, PrayerAnswer.Taci) => "Muore. " + bond,
                (PrayerType.Supplica, _) => (p.Choice(_alternative)?.Description ?? "Si rialza.") + " " + bond,
                (PrayerType.Ascensione, PrayerAnswer.Concedi) => "Lascia il mondo e ti serve per sempre: +1 Presa, +50 Potere.",
                (PrayerType.Ascensione, PrayerAnswer.Rilancia) => "Lo liberi: diventa leggenda. +3 Essenza.",
                (PrayerType.Ascensione, _) => "Resta com'è.",
                (_, PrayerAnswer.Rilancia) => "La carta scelta, potenziata. Sale la Brama. " + bond,
                (_, PrayerAnswer.Concedi) when p.Choices.Count > 1 => "Gli dai la carta scelta sopra. " + bond,
                _ => bond
            };
        }

        private void Answer(PrayerAnswer a)
        {
            var error = _game.Do(Command.Answer(_prayerId, a, _alternative, _price));
            if (error != null)
            {
                _error.text = error;
                return;
            }
            Close();
        }

        private static void Stat(VisualElement parent, string name, int value, UnityEngine.Color color)
        {
            var col = Ui.El(null, parent);
            col.style.width = 160;
            col.style.marginRight = 10;
            Ui.Text($"{name} {value}/20", "k", col);
            Ui.Bar(value / 20f, color, "bar--thick", col);
        }

        /// <summary>La riga di colore del narratore per una carta (scritta una volta, poi dalla cache).</summary>
        public static string CardFlavor(GameController game, Card card)
        {
            if (game?.Sim == null || card == null) return null;
            var facts = new System.Collections.Generic.Dictionary<string, object>
            {
                ["tipo"] = WarlockCatalog.KindName(card.Kind),
                ["effetto"] = card.Description
            };
            return game.Sim.Describe("carta:" + card.Id, "un potere concesso da un Lord a un warlock", card.Name, facts);
        }

        /// <summary>Aggiunge la riga di colore (in corsivo) se il narratore l'ha già scritta.</summary>
        public static void Flavor(VisualElement parent, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var l = Ui.Text(text, "k wrap", parent);
            l.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Italic;
            l.style.color = Ui.Gold;
        }

        public static VisualElement CardBox(VisualElement parent, Card card, System.Action onClick = null, string flavor = null)
        {
            VisualElement box;
            if (onClick != null)
            {
                var b = new Button(onClick) { text = "" };
                b.AddToClassList("btn");
                box = b;
            }
            else box = new VisualElement();
            box.AddToClassList("card");
            box.AddToClassList("card--" + card.Rarity);
            box.style.maxWidth = 340;
            Ui.Text($"{card.Name} · {card.Rarity}", "card-name", box);
            Ui.Text(card.Description, "k", box);
            Flavor(box, flavor);
            var fx = card.Effect;
            var parts = new System.Collections.Generic.List<string>();
            if (fx.Attack != 0) parts.Add($"colpire {fx.Attack:+0;-0}");
            if (fx.Damage != 0) parts.Add($"danni {fx.Damage:+0;-0}");
            if (fx.Armor != 0) parts.Add($"CA {fx.Armor:+0;-0}");
            if (fx.MaxHp != 0) parts.Add($"PF {fx.MaxHp:+0;-0}");
            if (fx.AreaDamage != 0) parts.Add($"area {fx.AreaDamage}");
            if (parts.Count > 0) Ui.Text(string.Join(" · ", parts), "k acc", box);
            parent.Add(box);
            return box;
        }
    }
}
