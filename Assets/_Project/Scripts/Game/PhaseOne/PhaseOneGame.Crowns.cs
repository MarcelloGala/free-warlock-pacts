#if FWP_URP
using System.Collections;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Le grandi città dopo Altamura: la scheda sulla mappa con i fili e l'ordine, la vigilia, la sala del trono, e chi ci si siede. Per ora il palazzo è
    /// lo stesso dappertutto. Le regole sono in <see cref="Crowns"/>, le parole in <see cref="CrownTales"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Questa città ha una scheda con i fili e l'ordine.</summary>
        private bool IsCrown(string id) => Crowns.Known(State, id);

        private void ShowCrown(string id)
        {
            var here = !Trip.Walking && Trip.Stop?.Id == id;
            var taken = Crowns.Taken(State, id);
            var why = Crowns.WhyNot(State, id);
            var price = Crowns.Price(State, id);
            var text = (here ? "Sono qui." : Trip.About(id) + (Trip.W.ideas.Contains(id) ? $". {Capital(Trip.WhoWants(id))}." : ".")) + "\n" + string.Join("\n", Crowns.Report(State, id));
            // Quello che manca, se non sono i fili, qui non è scritto da nessuna parte.
            if (why != null && !taken && State.world.order != id && Crowns.Fili(State, id) >= Crowns.Needed) text += "\n" + why;
            var now = text + price;
            if (now == _villageShown) return;
            _villageShown = now;
            var order = taken || State.world.order == id ? default : (label: price == 0 ? "Ordina di riprovarci" : $"Ordina di prenderla · {price} Potere", on: why == null, strong: true, go: (System.Action)(() => OrderCrown(id)));
            _view.PlaceCard(Crowns.Name(id), text, order, here || taken ? ("Guarda la città", true, false, () => EnterPlace(WorldMap.Get(id))) : default);
        }

        private void OrderCrown(string id)
        {
            if (!Playing || !Crowns.Order(State, id)) return;
            _game.SavePhaseOne();
            var name = Crowns.Name(id);
            _view.Toast(Crowns.Find(State, id).forced ? $"Fosco si ferma. «{name}. Tutta?» Le gambe hanno già risposto per lui." : $"Fosco si ferma. «{name}. Tutta?» Poi ci pensa. «Va bene. Tutta.»", 6);
            TellNews();
            ShowVillage();
        }

        // ---------------------------------------------------------------- le scene

        private IEnumerator CrownCouncil()
        {
            yield return Curtain(true);
            Gather(Clock.Dark(State.Hour) > 0.5f);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => CrownTales.Council(State));
            _rig.Evening = false;
            yield return Curtain(true);
            State.GoTo(Steps.Palazzo);
        }

        private IEnumerator CrownPalace()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, Crowns.StartHour(State));
            Enter("trono");
            ClearFigures();
            _rig.SetLamp(true);
            foreach (var f in CrownFight.Party(State))
                if (f.pacted) AddFosco(f.At, 0);
                else Add(f.id, f.kind, f.At);
            foreach (var f in CrownFight.Foes(State)) Add(f.id, f.kind, f.At).Figure.Left = f.x >= 0;
            Look(Shot.Above, 0, 0, 0, true);
            yield return Curtain(false);
            yield return Talk(() => CrownTales.Palace(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator CrownBattle()
        {
            Enter("trono");
            var (opening, ending) = CrownTales.Words(State);
            yield return Battle(opening, ending);
            yield return Curtain(true);
        }

        /// <summary>Chi comandava si arrende, sotto al trono nasce il nido, e si decide chi ci si siede.</summary>
        private IEnumerator CrownThrone()
        {
            yield return Curtain(true);
            var c = Crowns.Ordered(State);
            Enter("trono");
            ClearFigures();
            _rig.SetLamp(false);
            Add(c.ruler, c.ruler, new Spot(1, -1.2f)).Figure.Left = true;
            AddFosco(new Spot(-0.9f, -0.7f), 0);
            Add(Cast.Ottavia, Cast.Ottavia, new Spot(-2.2f, -0.2f));
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(-1.7f, 0.9f));
            Look(Shot.Scene, 0.2f, -0.4f, 0, true);
            yield return Curtain(false);
            var grown = false;
            _eachFrame = _ =>
            {
                if (grown || CrownTales.Throne(State).Take(State.line + 1).All(l => l.Who != Cast.Tessitrice)) return;
                grown = true;
                _rig.Shake = 0.3f;
                _rig.Sparks(new Vector3(0, 0.8f, 3.6f), Violet, 60);
            };
            yield return Talk(() => CrownTales.Throne(State), atOnce: true);
            _eachFrame = null;
            yield return Curtain(true);
            Clock.Sleep(State);
            var gain = Crowns.Take(State);
            _game.SavePhaseOne();
            var held = Crowns.Held(State);
            yield return Tell(CrownTales.Morning(c), $"{Crowns.Name(c.id)} è tua. A te tornano {gain} di Potere, e il nido sotto al trono ne rende {Crowns.PerDay(c)} ogni giorno. "
                + (held < Ages.Cities ? $"Grandi città: {held} su {Ages.Cities}." : "Sono cinque. Hai vinto, e per adesso lo sai solo tu."));
            State.GoTo(Steps.Mondo);
        }

        private IEnumerator CrownRetreat()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, 20.5f);
            Enter("strada");
            _rig.Evening = true;
            Sit(false, Journal.Party(State));
            yield return Curtain(false);
            yield return Talk(() => CrownTales.Retreat(State));
            yield return Curtain(true);
            _rig.Evening = false;
            Clock.Sleep(State);
            State.GoTo(Steps.Mondo);
        }
    }
}
#endif
