using System.Linq;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>In basso a destra: il tuo Lord e la Minaccia dei Lord. L'Altare sta sulla mappa (<see cref="AltarPanel"/>).</summary>
    public sealed class LordPanel
    {
        public VisualElement Root { get; }
        private readonly VisualElement _eye;
        private readonly SpriteElement _portrait;
        private readonly Label _name;
        private readonly Label _stats;
        private readonly VisualElement _threats;
        private readonly VisualElement _relics;
        private GameController _game;

        public LordPanel()
        {
            Root = Ui.El("panel lord");
            var head = Ui.El("lord-head", Root);
            // Il ritratto animato del tuo Lord (sprite "lord-<id>", sempre in idle). Finché non c'è, resta l'occhio.
            _portrait = new SpriteElement();
            _portrait.AddToClassList("lord-portrait");
            _portrait.style.display = DisplayStyle.None;
            head.Add(_portrait);
            _eye = Ui.El("lord-eye", head);
            var col = Ui.El("grow", head);
            _name = Ui.Text("", "lord-name", col);
            _stats = Ui.Text("", "k", col);
            _threats = Ui.El(null, Root);
            _threats.style.marginTop = 6;
            _relics = Ui.El(null, Root);
            _relics.style.marginTop = 6;
        }

        public void Bind(GameController game) => _game = game;

        public void Refresh()
        {
            if (_game == null) return;
            var s = _game.S;
            var me = s.Player;
            var mine = s.WarlocksOf(me.Id).ToList();
            var avgDistrust = mine.Count > 0 ? mine.Average(h => h.Pact.Distrust) : 0;
            var key = "lord-" + me.Id;
            var hasPortrait = SpriteLibrary.Has(key, "idle");
            _portrait.style.display = hasPortrait ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasPortrait && _portrait.Key != key) _portrait.Set(key, "idle", false, Color.white, Ui.Hex(me.ColorHex));
            _name.text = me.Name;
            _name.style.color = Ui.Hex(me.ColorHex);
            var next = me.RenownToNext;
            _stats.text = $"{me.Power} Potere · Rinomanza {me.Renown}, grado {me.RenownTier} ({Simulation.TierName(me.RenownTier)})" + (next > 0 ? $", {next} al prossimo" : "") +
                $" · zone {_game.Sim.OwnedZones(me)}/{me.ZoneCap} · Presa {mine.Count}/{me.Grip} · notabili {_game.Sim.NotablesOf(me.Id).Count()} · Sigilli {me.SealsCompleted}/5 · Diffidenza media {avgDistrust:0.#} · caduti {s.Dead.Count(d => d.LordId == me.Id)}" +
                (_game.Sim.CoalitionAgainst(me.Id) is { } coal ? $" · i regni ti muovono guerra (crociata il giorno {coal.NextCrusadeDay})" : "");

            // Minaccia: chi è in testa diventa il bersaglio di tutti.
            var max = Mathf.Max(1, s.Lords.Max(l => _game.Sim.ThreatScore(l)));
            Ui.Rebuild(_threats, root =>
            {
                foreach (var lord in s.Lords)
                {
                    var row = Ui.El("threat-row", root);
                    var name = Ui.Text(lord.Name + (lord.IsPlayer ? " ★" : ""), "threat-name", row);
                    name.style.color = Ui.Hex(lord.ColorHex);
                    var bar = Ui.Bar((float)_game.Sim.ThreatScore(lord) / max, Ui.Hex(lord.ColorHex), "threat-bar", row);
                    bar.style.flexGrow = 1;
                    Ui.Text(lord.InOblivion ? "oblio" : NewsPanel.LevelText(_game.Sim.ThreatLevelOf(lord)), "threat-level k", row);
                }
            });

            Ui.Rebuild(_relics, root => ConquestUi.RelicList(_game, root));

            var open = s.Altar.Open.ToList();
            var anyUrgent = open.Any(p => p.Urgent);
            _eye.style.backgroundColor = anyUrgent ? Ui.Blood : avgDistrust > 10 ? Ui.Gold : Ui.Accent;
        }

        public void Animate()
        {
            if (_portrait.style.display == DisplayStyle.Flex) _portrait.Animate();
        }
    }
}
