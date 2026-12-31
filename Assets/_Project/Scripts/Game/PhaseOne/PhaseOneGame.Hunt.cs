#if FWP_URP
using System.Collections;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Gli eroi chiamati dalla gente: la scheda sulla mappa con chi mandargli contro, l'incontro sulla strada, lo scontro, e la sorte dell'ultimo. E il
    /// paesino in rivolta, davanti al pozzo chiuso. Le regole sono in <see cref="Hunt"/> e <see cref="Upkeep"/>, le parole in <see cref="HuntTales"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        // ---------------------------------------------------------------- la scheda

        private void ShowHunt()
        {
            var army = Core.PhaseOne.Army.Fit(State);
            var guards = Hunt.WhyNotGuards(State);
            var ally = Hunt.WhyNotAlly(State);
            var helper = Hunt.Helper(State);
            _view.PlaceCard(WorldBoard.Hunters, Hunt.Doing(State, Trip.Map),
                army == 0 ? default : ($"Manda i soldati · {Mathf.Min(army, Hunt.Guards)}", guards == null, true, SendGuards),
                helper == null || State.hunt.ally.Length > 0 ? default : ($"Manda {Cast.Name(helper.who)} · {Hunt.Summons} Potere", ally == null, true, SummonAlly));
        }

        private void SendGuards()
        {
            if (!Playing || !Hunt.SendGuards(State, Trip.Map)) return;
            Sent("Nei nidi qualcuno si mette il cappello e spegne la luce. Vanno a piedi, e nessuno li saluta.");
        }

        private void SummonAlly()
        {
            var who = Hunt.Helper(State)?.who;
            if (!Playing || !Hunt.Summon(State)) return;
            Sent($"{Cast.Name(who)} alza la testa, come se l’avessero chiamat{(BandTales.Voice(who).Female ? "a" : "o")} da un’altra stanza. Parte appena si sveglia.");
        }

        private void Sent(string told)
        {
            _game.SavePhaseOne();
            Board.Sync();
            _view.Toast(told, Timing.Reading(told));
            TellNews();
            ShowHunt();
        }

        private void CalmVillage()
        {
            if (!Playing || !Upkeep.Order(State)) return;
            _game.SavePhaseOne();
            _view.Toast("Fosco si ferma. «Un pozzo arrabbiato. Va bene. Ho parlato con di peggio, e uno ero io.»", 6);
            TellNews();
            ShowVillage();
        }

        // ---------------------------------------------------------------- le scene

        private IEnumerator HuntersMeet()
        {
            yield return Curtain(true);
            Enter("strada");
            _rig.Evening = false;
            _rig.Hour = State.Hour;
            ClearFigures();
            // Gli stessi posti dello scontro: quando comincia nessuno salta da un'altra parte.
            foreach (var f in Hunt.Fighters(State))
                if (f.id == Cast.Fosco) AddFosco(f.At, 0);
                else Add(f.id, f.kind, f.At).Figure.Left = !f.mine;
            Look(Shot.Above, 0.6f, 0, 0, true);
            yield return Curtain(false);
            yield return Talk(() => HuntTales.Meet(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator HuntersBattle()
        {
            Enter("strada");
            _rig.Evening = false;
            var (opening, ending) = HuntTales.Words(State);
            yield return Battle(opening, ending);
            yield return Curtain(true);
        }

        private IEnumerator HuntersAfter()
        {
            yield return Curtain(true);
            Enter("strada");
            _rig.Hour = State.Hour;
            if (State.hunt.won && Hunt.Find(State.hunt.last) is { } last)
            {
                _rig.Evening = false;
                ClearFigures();
                AddFosco(new Spot(-0.4f, 1.4f), 0);
                Add(Cast.Ottavia, Cast.Ottavia, new Spot(-2.6f, 1.8f));
                if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(-2.8f, -0.6f));
                Add("eroe-" + last.Id, last.Voice, new Spot(1.7f, 1)).Figure.Left = true;
                Look(Shot.Scene, 0.3f, 1.2f, 0, true);
            }
            else
            {
                _rig.Evening = true;
                Sit(false, Journal.Party(State));
            }
            yield return Curtain(false);
            yield return Talk(() => HuntTales.After(State));
            yield return Curtain(true);
            _rig.Evening = false;
            State.GoTo(Trip.Hunted());
        }

        private IEnumerator Uprising()
        {
            yield return Curtain(true);
            var v = Villages.Find(State, State.upkeep.town);
            if (v != null)
            {
                EnterVillage(v);
                ClearFigures();
                _rig.SetLamp(false);
                // Attorno alla cisterna, dove c'è la culla.
                AddFosco(new Spot(-2.3f, -3), 0);
                Add(Cast.Ottavia, Cast.Ottavia, new Spot(-3.7f, -2.2f));
                if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(-3.4f, -3.9f));
                Add("capo", VillageTales.Boss(v.tale), new Spot(1.9f, -3)).Figure.Left = true;
                VillagePeople(5);
                Look(Shot.Scene, -0.3f, -3, 0, true);
            }
            yield return Curtain(false);
            yield return Talk(() => Upkeep.Scene(State), atOnce: true);
            yield return Curtain(true);
            State.GoTo(Trip.Parleyed());
        }
    }
}
#endif
