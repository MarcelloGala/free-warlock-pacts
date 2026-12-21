using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Il bivacco: i compagni parlano attorno al fuoco, una battuta alla volta, e alla fine il Lord
    /// può sussurrare al suo warlock. Il mondo resta fermo finché la scena è aperta.
    /// </summary>
    public sealed class CampfireDialog
    {
        public VisualElement Root { get; }
        private readonly VisualElement _box;
        private GameController _game;
        private string _fireId;
        private int _shown;
        private int _revision = -1;

        public bool IsOpen => _fireId != null;

        public CampfireDialog()
        {
            Root = Ui.El("modal-bg");
            _box = Ui.El("modal modal--campfire", Root);
            Ui.SetVisible(Root, false);
        }

        public void Bind(GameController game)
        {
            _game = game;
            _fireId = null;
            Ui.SetVisible(Root, false);
        }

        public void Refresh(bool otherModalOpen)
        {
            var sim = _game.Sim;
            var open = sim.OpenCampfire;
            if (_fireId != null && (open == null || open.Id != _fireId)) Close();
            if (_fireId == null)
            {
                if (open == null || otherModalOpen) return;
                _fireId = open.Id;
                _shown = 1;
                Build(open);
                Ui.SetVisible(Root, true);
                return;
            }
            // Il narratore integrato ha riscritto qualche battuta: ridisegna.
            if (sim.TextRevision != _revision) Build(open);
        }

        private void Close()
        {
            _fireId = null;
            Ui.SetVisible(Root, false);
            _game.MarkDirty();
        }

        private string LineText(Campfire f, int i)
        {
            var line = f.Lines[i];
            var hero = _game.S.Hero(line.HeroId);
            if (hero == null) return line.Text;
            var others = f.Lines.Select(l => _game.S.Hero(l.HeroId)?.FirstName).Where(n => n != null).Distinct().ToList();
            var facts = new System.Collections.Generic.Dictionary<string, object>
            {
                ["argomento"] = f.Topic.ToString().ToLowerInvariant(),
                ["battuta_del_gioco"] = line.Text,
                ["attorno_al_fuoco"] = others,
                ["istruzione"] = "riscrivi la battuta nello stesso senso, in prima persona, al massimo due frasi"
            };
            return _game.Sim.Describe($"bivacco:{f.Id}:{i}", "battuta di dialogo al bivacco", hero.FirstName, facts, hero) ?? line.Text;
        }

        private void Build(Campfire f)
        {
            _revision = _game.Sim.TextRevision;
            _box.Clear();
            var s = _game.S;
            var w = s.Hero(f.WarlockId);
            Ui.Text("Bivacco", "modal-title", _box);
            Ui.Text($"{s.Region(w?.RegionId)?.Name ?? "Lungo la strada"} · giorno {s.Day}. {Simulation.CampfireIntro(f.Reason)}", "k wrap", _box);

            for (var i = 0; i < _shown && i < f.Lines.Count; i++)
            {
                var hero = s.Hero(f.Lines[i].HeroId);
                var row = Ui.El("campfire-line", _box);
                var name = Ui.Text(hero?.FirstName ?? "?", "campfire-name", row);
                if (hero?.IsWarlock == true) name.AddToClassList("gold");
                Ui.Text($"«{LineText(f, i)}»", "prayer-text grow", row);
            }

            if (_shown < f.Lines.Count)
            {
                var next = Ui.El("row", _box);
                Ui.Btn("Ascolta", () => { _shown++; Build(f); }, "btn--pri", next);
                Ui.Btn("Salta", () => { _shown = f.Lines.Count; Build(f); }, "btn--small", next);
                return;
            }

            if (w != null)
            {
                Ui.Text($"Sussurra a {w.FirstName}", "panel-title", _box);
                Ui.Text($"{Attitudes.Label(w.Attitude)} · Devozione {w.Pact?.Devotion} · Diffidenza {w.Pact?.Distrust} · Dominio {w.Pact?.Dominion}", "k", _box);
            }
            for (var i = 0; i < f.Options.Count; i++)
            {
                var index = i;
                var o = f.Options[i];
                var b = new Button(() => Decide(index)) { text = "" };
                Ui.AddClasses(b, "btn card whisper-card");
                Ui.Text(o.Text, "card-name wrap", b);
                Ui.Text(o.Effect, "k wrap acc", b);
                _box.Add(b);
            }
        }

        private void Decide(int option)
        {
            var id = _fireId;
            if (!_game.Act(Command.Whisper(id, option))) return;
            Close();
        }
    }
}
