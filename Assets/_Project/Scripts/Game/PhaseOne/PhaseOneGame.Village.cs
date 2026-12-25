#if FWP_URP
using System.Collections;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// I paesini: la scheda sulla mappa con i fili e l'ordine, la prima volta che ci arrivano, la vigilia, lo scontro in piazzetta e la culla nella
    /// cisterna. Le regole sono in <see cref="Villages"/>, le parole in <see cref="VillageTales"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Il paesino di cui è aperta la scheda, o null; e quello che si guarda dall'alto (null = Gormash).</summary>
        private string _villageOpen;
        private VillageState _peeked;
        /// <summary>Quello che c'è scritto adesso nella scheda: si rifà solo se cambia.</summary>
        private string _villageShown;

        private static readonly Spot[] PeopleAt = { new Spot(-3.4f, -4.6f), new Spot(2.6f, -4.4f), new Spot(1.4f, 4), new Spot(4.4f, 3.4f), new Spot(8, 3.2f) };
        private static readonly string[] PeopleLook = { "p2", "p1", "p3", "p1", "p2" };

        // ---------------------------------------------------------------- la scheda

        private void OpenVillage(string id)
        {
            _villageOpen = id;
            _villageShown = null;
            if (id == null) return;
            OpenCity(false);
            ShowVillage();
        }

        /// <summary>La scheda del paesino, se è aperta: com'è messo, l'ordine, e il paese da guardare se ci sono o se è già tuo.</summary>
        private void ShowVillage()
        {
            if (_villageOpen == null || !_onMap || _peeking || !(Villages.Find(State, _villageOpen) is { } v)) return;
            var here = !Trip.Walking && Trip.Stop?.Id == v.id;
            var why = Villages.WhyNot(State, v);
            var price = Villages.Price(State, v);
            var text = (here ? "Sono qui." : Trip.About(v.id) + (Trip.W.ideas.Contains(v.id) ? $". {Capital(Trip.WhoWants(v.id))}." : ".")) + "\n" + string.Join("\n", Villages.Report(State, v));
            var now = text + why + price + here;
            if (now == _villageShown) return;
            _villageShown = now;
            var order = v.taken || State.world.order == v.id ? default : (label: price == 0 ? "Ordina di riprovarci" : $"Ordina di prenderlo · {price} Potere", on: why == null, strong: true, go: (System.Action)(() => GiveOrder(v.id)));
            _view.PlaceCard(v.name, text, order, here || v.taken ? ("Guarda il paese", true, false, () => Peek(true, v)) : default);
        }

        private static string Capital(string t) => char.ToUpper(t[0]) + t.Substring(1);

        private void GiveOrder(string id)
        {
            if (!Playing || !Villages.Order(State, id)) return;
            var v = Villages.Find(State, id);
            _game.SavePhaseOne();
            _view.Toast(v.forced ? $"Fosco si ferma. «{v.name}. Sì. Ho detto sì.» Non l’ha detto con la bocca." : $"Fosco si ferma. «{v.name}. Va bene. Non era una domanda.»", 6);
            TellNews();
            ShowVillage();
        }

        // ---------------------------------------------------------------- le scene

        /// <summary>La piazzetta, con le cose di questo paesino e la sua culla se c'è già.</summary>
        private void EnterVillage(VillageState v)
        {
            Enter("paesino");
            _rig.Evening = false;
            for (var i = 0; i < VillageTales.Count; i++) _rig.ShowProp("paesino" + i, i == v.tale);
            _rig.ShowProp("culla", v.taken);
            _rig.Hour = State.Hour;
        }

        /// <summary>Chi ci abita. Di notte sono in casa.</summary>
        private void VillagePeople(int count)
        {
            if (Clock.Dark(State.Hour) > 0.6f) return;
            for (var i = 0; i < count; i++)
            {
                var f = Add("abitante" + i, PeopleLook[i], PeopleAt[i]).Figure;
                f.Left = PeopleAt[i].X > 0;
                f.Shuffle();
            }
        }

        private IEnumerator VillageArrival()
        {
            yield return Curtain(true);
            var v = Villages.Here(State);
            EnterVillage(v);
            ClearFigures();
            var fresh = State.line == 0;
            Spot foscoAt = new Spot(-4.7f, 1.1f), ottaviaAt = new Spot(-6, 2), nelloAt = new Spot(-5.3f, -0.2f);
            Spot From(Spot to) => fresh ? new Spot(to.X - 4, to.D * 0.5f + 0.9f) : to;
            var fosco = AddFosco(From(foscoAt), 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, From(ottaviaAt));
            var nello = State.WithNello ? Add(Cast.Nello, Cast.Nello, From(nelloAt)) : null;
            Add("capo", VillageTales.Boss(v.tale), new Spot(-2.5f, 0.9f)).Figure.Left = true;
            VillagePeople(4);
            Look(Shot.Above, -2.5f, 0, 0, true);
            yield return Curtain(false);
            if (fresh)
            {
                StartCoroutine(Walk(ottavia, ottaviaAt));
                if (nello != null) StartCoroutine(Walk(nello, nelloAt));
                yield return Walk(fosco, foscoAt);
            }
            Look(Shot.Scene, -3.7f, 0.9f);
            yield return Talk(() => VillageTales.Arrival(State));
            VillageTales.Seen(State);
            yield return Curtain(true);
            State.GoTo(Steps.Mondo);
        }

        private IEnumerator VillageCouncil()
        {
            yield return Curtain(true);
            Gather(Clock.Dark(State.Hour) > 0.5f);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => VillageTales.Council(State));
            _rig.Evening = false;
            yield return Curtain(true);
            State.GoTo(Steps.Assalto);
        }

        private IEnumerator VillageAssault()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, Villages.StartHour(State));
            EnterVillage(Villages.Ordered(State));
            ClearFigures();
            _rig.SetLamp(true);
            foreach (var f in VillageFight.Party(State))
                if (f.pacted) AddFosco(f.At, 0);
                else Add(f.id, f.kind, f.At);
            foreach (var f in VillageFight.Foes(State)) Add(f.id, f.kind, f.At).Figure.Left = true;
            Look(Shot.Above, 0.6f, 0, 0, true);
            yield return Curtain(false);
            yield return Talk(() => VillageTales.Assault(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator VillageBattle()
        {
            EnterVillage(Villages.Ordered(State));
            var (opening, ending) = VillageTales.Words(State);
            yield return Battle(opening, ending);
            yield return Curtain(true);
        }

        private IEnumerator VillageCradle()
        {
            yield return Curtain(true);
            var v = Villages.Ordered(State);
            EnterVillage(v);
            ClearFigures();
            _rig.SetLamp(false);
            AddFosco(new Spot(-2.3f, -3), 0);
            Add(Cast.Ottavia, Cast.Ottavia, new Spot(-3.7f, -2.2f));
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(-3.4f, -3.9f));
            Add("capo", VillageTales.Boss(v.tale), new Spot(1.9f, -3)).Figure.Left = true;
            Look(Shot.Scene, -0.3f, -3, 0, true);
            yield return Curtain(false);
            var grown = false;
            _eachFrame = _ =>
            {
                if (grown || VillageTales.Cradle(State).Take(State.line + 1).All(l => l.Who != Cast.Tessitrice)) return;
                grown = true;
                _rig.ShowProp("culla", true);
                _rig.Shake = 0.3f;
                _rig.Sparks(new Vector3(-0.3f, 0.6f, 3.2f), Violet, 50);
            };
            yield return Talk(() => VillageTales.Cradle(State), atOnce: true);
            _eachFrame = null;
            yield return Curtain(true);
            Clock.Sleep(State);
            var gain = Villages.Take(State);
            _game.SavePhaseOne();
            yield return Tell(VillageTales.Morning(v), $"{v.name} è tuo. A te tornano {gain} di Potere, e il nido nella cisterna ne rende {Villages.PerDay} ogni giorno.");
            State.GoTo(Steps.Mondo);
        }

        private IEnumerator VillageRetreat()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, 20.5f);
            Enter("strada");
            _rig.Evening = true;
            ClearFigures();
            var at = RoadFight.CampAt;
            AddFosco(new Spot(at.X - 1.75f, at.D + 0.35f), 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, new Spot(at.X + 1.75f, at.D + 0.35f));
            ottavia.Figure.Left = true;
            ottavia.Figure.Play("sit");
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(at.X + 3, at.D + 0.9f)).Figure.Left = true;
            Look(Shot.Scene, at.X, at.D, 0, true);
            yield return Curtain(false);
            yield return Talk(() => VillageTales.Retreat(State));
            yield return Curtain(true);
            _rig.Evening = false;
            Clock.Sleep(State);
            State.GoTo(Steps.Mondo);
        }

        // ---------------------------------------------------------------- dall'alto

        /// <summary>Il paesino dall'alto: chi ci abita, e il gruppo se è lì.</summary>
        private void PeekVillage(VillageState v)
        {
            EnterVillage(v);
            _rig.SetLamp(true);
            VillagePeople(PeopleAt.Length);
            if (Trip.Stop?.Id == v.id && !Trip.Walking && Clock.Dark(State.Hour) <= 0.6f)
            {
                AddFosco(new Spot(-0.4f, 1.4f), 0);
                Add(Cast.Ottavia, Cast.Ottavia, new Spot(1.2f, 1.9f)).Figure.Left = true;
                if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(-2.6f, 1.8f));
            }
        }
    }
}
#endif
