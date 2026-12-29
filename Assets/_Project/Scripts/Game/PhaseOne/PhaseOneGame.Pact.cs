#if FWP_URP
using System.Collections;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// I ragni ricognitori e il secondo patto: le pagine della scheda di Gormash, la scelta di a chi scrivere, l'incontro in locanda, la sera della
    /// lettera e il sogno. Le regole sono in <see cref="Scouts"/> e <see cref="Rite"/>, le parole in <see cref="Candidates"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        private string _cityPage = PhaseOneView.WorksPage;
        /// <summary>Il ragno che si sta per mandare da qualche parte.</summary>
        private string _scout;

        private void ListenPact()
        {
            _view.CityPageAsked += page =>
            {
                _cityPage = page;
                ShowCity();
            };
            _view.SummonsAsked += () =>
            {
                var closing = _cityOpen && _cityPage == PhaseOneView.NestPage;
                _cityPage = PhaseOneView.NestPage;
                OpenCity(!closing);
            };
            _view.EggAsked += nest =>
            {
                if (Playing && Scouts.Lay(State, nest)) Paid();
            };
            _view.ScoutPicked += name =>
            {
                _scout = _scout == name ? null : name;
                ShowCity();
            };
            _view.ScoutSent += to =>
            {
                if (!Playing || !Scouts.Send(State, Trip.Map, _scout, to)) return;
                _scout = null;
                Paid();
            };
            _view.RiteAsked += () =>
            {
                if (Playing && Rite.Begin(State)) Paid();
            };
            _view.LetterAsked += ShowLetters;
            _view.LetterSent += who =>
            {
                if (!Playing || !Rite.Choose(State, WorldMap, who)) return;
                _view.HideLetters();
                Paid();
            };
        }

        /// <summary>Il giocatore ha appena deciso qualcosa a Gormash: si salva e si riscrive.</summary>
        private void Paid()
        {
            _game.SavePhaseOne();
            Board.Sync();
            ShowCity();
            TellNews();
        }

        // ---------------------------------------------------------------- la scheda

        private void ShowNests()
        {
            var s = State;
            var from = Scouts.Find(s, _scout)?.nest ?? WorldTrip.Home;
            _view.ShowNests("Gormash", City.Summary(s), Scouts.Cost, Scouts.Nests(s).Select(nest => new PhaseOneView.NestRow
            {
                Id = nest, Name = "Nido di " + Trip.Map.Get(nest).Name, WhyNot = Scouts.WhyNot(s, nest), Soldiers = Army.Report(s, nest), SoldierWhyNot = Army.WhyNot(s, nest),
                Scouts = Scouts.Of(s, nest).Select(x => new PhaseOneView.ScoutRow { Name = x.name, Doing = Scouts.Doing(s, Trip.Map, x), Story = x.story, Ready = x.phase == Scouts.Ready, Picked = x.phase == Scouts.Ready && x.name == _scout }).ToList()
            }).ToList(), Scouts.Targets(s, Trip.Map).Select(r => (r.Id, $"{r.Name} · {Scouts.Journey(Trip.Map, from, r.Id)}")).ToList(), !Army.Open(s) ? null : new PhaseOneView.ArmyRow
            {
                Cost = Army.Cost, RamCost = Army.RamCost, Ram = Army.RamReport(s), RamWhyNot = Army.WhyNotRam(s), Escorted = Army.Escorted(s), CanEscort = City.Has(s, City.Stable) && Army.Fit(s) > 0,
                Marching = s.siege.phase.Length > 0 ? Siege.Doing(s, Trip.Map) : null
            });
        }

        private void ShowRite()
        {
            var s = State;
            _view.ShowRite("Gormash", City.Summary(s), Rite.Cost, Rite.Status(s, Trip.Map), Rite.WhyNot(s), s.rite.phase == Rite.Choosing,
                s.rite.seats.Where(x => x.met).Select(x => Candidates.Report(s, x)).ToList());
        }

        private void ShowLetters() => _view.ShowLetters(Rite.Met(State).Select(x =>
        {
            var c = Candidates.Find(x.who);
            return new PhaseOneView.LetterCard
            {
                Id = c.Id, Name = Cast.Name(c.Id), Trade = c.Trade, Where = $"Incontro a {x.cityName}, giorno {x.day}." + (x.refused > 0 ? " Ha già detto di no, e se lo ricorda." : ""),
                Manners = c.Manners, Skill = c.Skill, Wish = x.asked ? $"Vuole {c.Wish}." : "Cosa vuole non lo sai."
            };
        }).ToList());

        /// <summary>Il rito è appena finito: la scelta si apre da sola, una volta.</summary>
        private void RiteFrame(string before)
        {
            if (before == Rite.Running && State.rite.phase == Rite.Choosing) ShowLetters();
        }

        // ---------------------------------------------------------------- le scene

        /// <summary>Se è la notte della lettera si lascia la mappa e si va a guardare. Rende la tappa, o null.</summary>
        private string LetterCalls() => Rite.Calls(State, WorldMap);

        /// <summary>Tornati dal lavoro, uno sconosciuto al tavolo accanto.</summary>
        private IEnumerator Encounter()
        {
            yield return Curtain(true);
            var who = State.rite.passing;
            Gather(true);
            Add(who, who, new Spot(-1.4f, 0.2f));
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Candidates.Meet(State));
            Candidates.Met(State);
            yield return Curtain(true);
            _rig.Evening = false;
            EndDay();
        }

        /// <summary>Lontano dal gruppo: la lettera arriva, e chi l'ha letta si addormenta.</summary>
        private IEnumerator LetterNight()
        {
            yield return Curtain(true);
            var who = State.rite.chosen;
            var town = WorldMap.Get(State.rite.route[State.rite.route.Count - 1]);
            var city = town.Name;
            if (State.line == 0) yield return Tell(Rite.ReadLate(State, WorldMap) ? $"La lettera è rimasta chiusa un giorno intero. Poi, di notte, a {city}." : $"Quella stessa notte, a {city}.");
            Enter(InnOf(town));
            _rig.Evening = true;
            _rig.Hour = 22;
            ClearFigures();
            var reader = Add(who, who, new Spot(0.35f, -0.5f));
            reader.Figure.Play("sit");
            var carter = Add(Cast.Carter, Cast.Carter, new Spot(-1.6f, 0.2f));
            LookAtTalk(new Spot(0.2f, -0.6f), new Vector3(-0.4f, 3.9f, 9.2f), true);
            yield return Curtain(false);
            _eachFrame = _ =>
            {
                // Consegnata la lettera se ne va: resta solo chi legge.
                if (State.line > 1 && carter.Figure.Visible) carter.Figure.Visible = false;
            };
            yield return Talk(() => Rite.Evening(State), who, atOnce: true);
            _eachFrame = null;
            yield return Curtain(true);
            _rig.Evening = false;
            State.GoTo(Steps.SognoPatto);
        }

        private IEnumerator PactDream()
        {
            yield return Curtain(true);
            var who = State.rite.chosen;
            Enter("sogno");
            ClearFigures();
            var dreamer = Add(who, who, new Spot(0, 0.6f));
            Look(Shot.Scene, 0, 0.4f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Rite.Dream(State), who, c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
            }, atOnce: true);
            var signed = Rite.Signs(State);
            _rig.Sparks(dreamer.Figure.Feet + Vector3.up, signed ? Violet : Color.white, 60);
            dreamer.Figure.Flash = 1;
            dreamer.Figure.Pull = signed ? 1 : 0;
            yield return new WaitForSeconds(signed ? 1.4f : 0.6f);
            yield return Curtain(true);
            var epilogue = Rite.Epilogue(State);
            State.GoTo(Rite.Close(State));
            _game.SavePhaseOne();
            yield return Tell(epilogue);
        }
    }
}
#endif
