using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Scheda di un personaggio, sopra la finestra principale.</summary>
    public sealed class HeroCard
    {
        public VisualElement Root { get; }
        private readonly ScrollView _scroll;
        private GameController _game;

        public HeroCard()
        {
            Root = Ui.El("hero-card");
            _scroll = new ScrollView();
            _scroll.style.flexGrow = 1;
            Root.Add(_scroll);
            Ui.SetVisible(Root, false);
        }

        public void Bind(GameController game) => _game = game;

        public void Refresh()
        {
            var s = _game.S;
            var h = s.Hero(_game.SelectedHeroId);
            Ui.SetVisible(Root, h != null);
            if (h != null) Ui.Rebuild(_scroll.contentContainer, c => Build(c, h));
        }

        private void Build(VisualElement c, Core.Heroes.Hero h)
        {
            var s = _game.S;
            var head = Ui.El("row", c);
            head.name = h.Id;
            Ui.Text(h.Name, "panel-title grow wrap", head);
            Ui.Btn("✕", () => _game.SelectHero(null), "btn--small", head);
            Ui.Text($"{(string.IsNullOrEmpty(h.Race) || h.Race == "nessuna" ? "" : h.Race + " · ")}{h.ClassName} liv. {h.Level} · {h.Xp}/{Core.Heroes.Hero.XpForNextLevel(h.Level)} PE", "k", c);
            Ui.Text($"Stranezza: {h.Quirk}", "k", c);
            Ui.Text($"Tratti: {string.Join(", ", h.Traits)}", "k", c);
            var att = Ui.Text($"Indole: {Core.Heroes.Attitudes.Label(h.Attitude)}. {Core.Heroes.Attitudes.Hint(h.Attitude)}", "k wrap", c);
            att.style.color = Ui.Gold;
            Ui.Text($"Scopo: {h.Ambition}", "k wrap", c);
            // Ritratto scritto dal narratore a partire dalla scheda fissa (si riscrive se cambiano indole, marchi o livello).
            var marks = h.Pact?.Marks.Count ?? 0;
            PrayerDialog.Flavor(c, _game.Sim.Describe($"eroe:{h.Id}:{h.Attitude}:{marks}:{h.Level / 5}", "il ritratto di un avventuriero",
                h.Name, new System.Collections.Generic.Dictionary<string, object> { ["livello"] = h.Level }, h));
            Ui.Text($"Dove: {s.Region(h.RegionId)?.Name}{(h.PartyId != null ? " (in missione)" : "")}", "k", c);
            Ui.Text($"PF {h.Hp}/{h.MaxHp} · CA {h.ArmorClass} · {h.WeaponName} +{h.AttackBonus}, d{h.WeaponDie}{(h.DamageBonus >= 0 ? "+" : "")}{h.DamageBonus}", "k", c);
            Ui.Text(string.Join(" · ", System.Enum.GetValues(typeof(Core.Combat.Ability)).Cast<Core.Combat.Ability>()
                .Select(a => $"{a.ToString().ToUpperInvariant()} {h.Score(a)} ({(h.Mod(a) >= 0 ? "+" : "")}{h.Mod(a)})")), "k", c);
            Ui.Bar((float)h.Hp / h.MaxHp, Ui.Hp, null, c);
            if (!h.IsCommoner)
            {
                var potions = System.Enum.GetValues(typeof(Core.Combat.PotionKind)).Cast<Core.Combat.PotionKind>().Where(k => h.Potions(k) > 0)
                    .Select(k => $"{h.Potions(k)}× {Core.Combat.PotionRules.Name(k)} ({Core.Combat.PotionRules.Formula(k)} PF)").ToList();
                Ui.Text($"Zaino ({h.PotionCount}/{Core.Combat.PotionRules.Cap(h.Level)}): {(potions.Count > 0 ? string.Join(", ", potions) : "nessuna pozione")}", "k wrap", c);
            }

            if (h.Pact != null)
            {
                var lord = s.Lord(h.Pact.LordId);
                var t = Ui.Text("Patto con " + lord?.Name + (h.Pact.Frayed ? " (sfilacciato)" : ""), "panel-title", c);
                t.style.marginTop = 8;
                if (lord != null) t.style.color = Ui.Hex(lord.ColorHex);
                Row(c, "Devozione", h.Pact.Devotion, Ui.Devotion);
                Row(c, "Diffidenza", h.Pact.Distrust, Ui.Distrust);
                if (h.Pact.Craving > 0) Row(c, "Brama", h.Pact.Craving, Ui.Blood);
                Row(c, "Stress", h.Stress, Ui.Hex("#d18a3a"));
                Row(c, "Dominio", h.Pact.Dominion, Ui.Hex("#b04ad1"), 10);
                if (h.Stress >= 10) Ui.Text(h.Stress >= 18 ? "Al limite: rifiuterà qualsiasi sfida." : "Le mani tremano: -1 a colpire" + (h.Stress >= 16 ? " (-2)" : "") + ".", "k blood", c);
                if (h.Pact.Marks.Count > 0)
                {
                    Ui.Text("Marchi", "panel-title", c);
                    foreach (var m in h.Pact.Marks) Ui.Text($"{m.Name} ({m.EffectText()}): {m.Description}", "k wrap blood", c);
                }
                if (lord != null && lord.IsPlayer)
                {
                    var notes = new System.Collections.Generic.List<string>();
                    if (h.Pact.Devotion >= 5) notes.Add("tributo +25%");
                    if (h.Pact.ObeysWithoutDistrust) notes.Add("obbedisce senza diffidare");
                    if (h.Pact.MayPrayForCompanion) notes.Add("può pregare per un compagno");
                    if (h.Pact.HidesEvents) notes.Add("nasconde alcuni eventi");
                    if (h.Pact.AttractsTemptations) notes.Add("attira le tentazioni dei rivali");
                    if (h.Pact.ApostasyRisk) notes.Add("rischio Apostasia!");
                    if (notes.Count > 0) Ui.Text(string.Join(" · ", notes), "k wrap", c);
                }
                Ui.Text("Poteri", "panel-title", c);
                foreach (var card in h.Pact.Cards) PrayerDialog.CardBox(c, card.Card, null, PrayerDialog.CardFlavor(_game, card.Card)).Q<Label>().text = card.DisplayName + " · " + card.Card.Rarity;
                if (h.Pact.Prices.Count > 0)
                {
                    Ui.Text("Prezzi", "panel-title", c);
                    foreach (var p in h.Pact.Prices) Ui.Text($"{p.Name}: {p.Description}", "k blood", c);
                }
            }
            else if (h.RenouncedLordId != null)
            {
                Ui.Text("Ha rinnegato " + s.Lord(h.RenouncedLordId)?.Name, "blood", c);
            }

            var bonds = _game.Sim.BondsOf(h).Take(6).ToList();
            if (bonds.Count > 0)
            {
                Ui.Text("Legami", "panel-title", c);
                foreach (var (other, bond) in bonds)
                    Ui.Text($"{other.FirstName}: {Simulation.BondLabel(bond, h)} ({(bond.Affinity > 0 ? "+" : "")}{bond.Affinity})", bond.Affinity < 0 ? "k blood" : "k", c);
            }

            if (h.Memories.Count > 0)
            {
                Ui.Text("Ricordi", "panel-title", c);
                foreach (var m in h.Memories.AsEnumerable().Reverse()) Ui.Text($"Giorno {m.Day}: {m.Text}", "k", c);
            }
        }

        private static void Row(VisualElement parent, string name, int value, UnityEngine.Color color, int max = 20)
        {
            var row = Ui.El("stat-row", parent);
            Ui.Text($"{name} {value}", "stat-name", row);
            var bar = Ui.Bar(value / (float)max, color, "bar--thick", row);
            bar.style.flexGrow = 1;
        }
    }
}
