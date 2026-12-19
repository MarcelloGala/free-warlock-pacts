using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Un warlock ha rifiutato la sfida: scegli il marchio con cui punirlo, o perdonalo.
    /// Si apre da solo quando c'è un giudizio in sospeso; il mondo resta fermo finché non decidi.
    /// </summary>
    public sealed class JudgmentDialog
    {
        public VisualElement Root { get; }
        private readonly VisualElement _box;
        private GameController _game;
        private string _judgmentId;

        public bool IsOpen => _judgmentId != null;

        public JudgmentDialog()
        {
            Root = Ui.El("modal-bg");
            _box = Ui.El("modal modal--judgment", Root);
            Ui.SetVisible(Root, false);
        }

        public void Bind(GameController game)
        {
            _game = game;
            _judgmentId = null;
            Ui.SetVisible(Root, false);
        }

        /// <summary>Apre il primo giudizio in sospeso, se c'è e se non ce n'è già uno aperto.</summary>
        public void Refresh(bool otherModalOpen)
        {
            var s = _game.S;
            if (_judgmentId != null && s.Judgment(_judgmentId) == null) Close();
            if (_judgmentId != null || otherModalOpen) return;
            var next = s.Judgments.FirstOrDefault(j => j.LordId == s.Player.Id);
            if (next == null) return;
            _judgmentId = next.Id;
            Build(next);
            Ui.SetVisible(Root, true);
        }

        private void Close()
        {
            _judgmentId = null;
            Ui.SetVisible(Root, false);
            _game.MarkDirty();
        }

        private void Build(Judgment j)
        {
            _box.Clear();
            var s = _game.S;
            var hero = s.Hero(j.HeroId);
            var quest = s.RelicQuest(j.QuestId);
            if (hero == null)
            {
                _game.Do(Command.Judge(j.Id, -1));
                Close();
                return;
            }

            Ui.Text($"{hero.Name} ha rifiutato", "modal-title", _box);
            Ui.Text($"L'ordine: {j.What ?? quest?.Name}. La risposta:", "k", _box);
            Ui.Text($"«{j.Line}»", "prayer-text", _box);
            Ui.Text($"{Attitudes.Label(hero.Attitude)}. {Attitudes.Hint(hero.Attitude)}", "k wrap gold", _box);
            Ui.Text($"Dominio {hero.Pact.Dominion}/10 · Devozione {hero.Pact.Devotion} · Diffidenza {hero.Pact.Distrust} · Stress {hero.Stress}", "k", _box);

            Ui.Text("Punisci con un marchio", "panel-title", _box);
            Ui.Text("Il marchio resta per sempre: in battaglia aiuta, nella vita di tutti i giorni no. " + Reaction(hero.Attitude), "k wrap", _box);
            var row = Ui.El("row-wrap", _box);
            for (var i = 0; i < j.Options.Count; i++)
            {
                var index = i;
                var m = j.Options[i];
                var b = new Button(() => Decide(index)) { text = "" };
                Ui.AddClasses(b, "btn card mark-card");
                Ui.Text(m.Name, "card-name", b);
                Ui.Text(m.Description, "k wrap", b);
                Ui.Text(m.EffectText(), "k acc", b);
                row.Add(b);
            }
            if (j.Options.Count == 0) Ui.Text("Non c'è più niente da corrompere in lui.", "k", row);

            var bottom = Ui.El("row", _box);
            bottom.style.marginTop = 12;
            Ui.Btn("Perdona", () => Decide(-1), "btn--pri", bottom);
            Ui.Text(Forgive(hero.Attitude), "k wrap grow", bottom);
        }

        private void Decide(int option)
        {
            var id = _judgmentId;
            Close();
            _game.Act(Command.Judge(id, option));
        }

        private static string Reaction(PowerAttitude a) => a switch
        {
            PowerAttitude.Affamato => "A lui piacerà: Devozione +2.",
            PowerAttitude.Devoto => "Lo accetterà come giusto, ma gli peserà: Devozione +1, Stress +2.",
            PowerAttitude.Calcolatore => "Se lo segnerà sul conto: Diffidenza +2.",
            _ => "Sarà ancora più tuo, e ti odierà di più: Dominio +2, Diffidenza +3, Stress +3.",
        };

        private static string Forgive(PowerAttitude a) => a switch
        {
            PowerAttitude.Affamato => "Lo prenderà per debolezza: sale la Brama.",
            PowerAttitude.Tormentato => "Non se lo aspetta: Devozione +3, Dominio -1.",
            _ => "Devozione +2, Stress -2, Dominio -1.",
        };
    }
}
