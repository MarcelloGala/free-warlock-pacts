#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Altamura: la sua scheda sulla mappa con quello che manca e l'ordine, il nome del regno, e le scene dell'assedio. Le regole sono in
    /// <see cref="Siege"/> e <see cref="Army"/>, le parole in <see cref="SiegeTales"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Altamura è appena stata presa: tornati sulla mappa si chiede come si chiama il regno, una volta. Poi c'è il bottone nella scheda.</summary>
        private bool _nameless;

        private void ListenSiege()
        {
            _view.SoldierAsked += nest =>
            {
                if (Playing && Army.Lay(State, nest)) Paid();
            };
            _view.RamAsked += () =>
            {
                if (Playing && Army.LayRam(State)) Paid();
            };
            _view.EscortAsked += () =>
            {
                if (!Playing) return;
                // Va il primo che c'è, da qualunque nido.
                if (Scouts.Nests(State).Any(nest => Army.Assign(State, nest))) Paid();
            };
            _view.SiegeAsked += () => OpenVillage(Scouts.Altamura);
            _view.KingdomNamed += name =>
            {
                if (!Playing || !Siege.Name(State, name)) return;
                _view.HideNaming();
                _game.SavePhaseOne();
                _view.Toast($"Il regno si chiama {State.siege.kingdom}. Ad Altamura lo sanno già, e credono di averlo scelto loro.", 6);
                _villageShown = null;
                ShowVillage();
                TellNews();
            };
        }

        // ---------------------------------------------------------------- la scheda

        private void ShowAltamura()
        {
            var why = Siege.WhyNot(State);
            var price = Siege.Price(State);
            var about = Trip.W.at == Scouts.Altamura && !Trip.Walking ? "Sono qui." : Trip.About(Scouts.Altamura) + ".";
            var text = about + "\n" + string.Join("\n", Siege.Report(State, Trip.Map));
            // Quello che manca è già scritto sopra: qui solo se manca il Potere.
            var now = text + why + price + State.siege.kingdom;
            if (now == _villageShown) return;
            _villageShown = now;
            var taken = State.siege.taken;
            _view.PlaceCard("Altamura", text,
                taken ? (State.siege.kingdom.Length > 0 ? "Cambia nome al regno" : "Dai un nome al regno", true, State.siege.kingdom.Length == 0, AskName)
                : State.siege.phase.Length > 0 ? default : (price == 0 ? "Ordina di riprovarci" : $"Ordina l’assedio · {price} Potere", why == null, true, OrderSiege),
                ("Guarda la città", true, false, () => EnterPlace(WorldMap.Get(Scouts.Altamura))));
        }

        private void OrderSiege()
        {
            if (!Playing || !Siege.Order(State, Trip.Map)) return;
            _game.SavePhaseOne();
            Board.Sync();
            _view.Toast(State.siege.forced ? "Sotto Gormash si alzano tutti insieme. Fosco, molto lontano da lì, dice di no, e intanto si allaccia gli stivali." : "Sotto Gormash si alzano tutti insieme. Nel paese cade un piatto, uno solo, e nessuno ci fa caso.", 6);
            TellNews();
            ShowVillage();
        }

        private void AskName() => _view.ShowNaming(State.siege.kingdom, Siege.Ideas, Siege.NameLength);

        /// <summary>Sulla mappa, più volte al secondo: se il regno è appena nato si chiede il nome.</summary>
        private void KingdomFrame()
        {
            if (!_nameless || _peeking || _away || !State.siege.taken) return;
            _nameless = false;
            if (State.siege.kingdom.Length == 0) AskName();
        }

        // ---------------------------------------------------------------- le scene

        private IEnumerator SiegeCouncil()
        {
            yield return Curtain(true);
            Gather(true);
            var other = Bands.Living(State).FirstOrDefault(p => p.band.phase == Bands.Siege);
            if (other != null) Add(other.who, other.who, new Spot(-1.4f, 0.2f));
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => SiegeTales.Council(State));
            yield return Curtain(true);
            _rig.Evening = false;
            State.GoTo(Steps.Mura);
        }

        /// <param name="broken">La porta è già a terra.</param>
        private void EnterWalls(bool broken)
        {
            Enter("mura");
            _rig.Evening = false;
            _rig.Hour = State.Hour;
            _rig.ShowProp("portone", !broken);
            _rig.ShowProp("breccia", broken);
        }

        /// <summary>L'esercito esce dal bosco, le guardie parlano, e l'ariete apre la porta. Nessun warlock in vista: nessuno deve collegare le due cose.</summary>
        private IEnumerator AtTheWalls()
        {
            yield return Curtain(true);
            if (State.line == 0) Siege.Dawn(State);
            EnterWalls(false);
            ClearFigures();
            _rig.SetLamp(true);
            var column = SiegeFight.Column(State);
            foreach (var f in column) Add(f.id, f.kind, new Spot(f.x, Mathf.Min(4.4f, f.d + 0.8f)));
            // Le guardie davanti alla porta, ma non in mezzo: ci passa l'ariete. Chi parla si chiama come nelle battute.
            var walls = SiegeFight.OnTheWalls(State);
            string Voice(int i) => i == 0 ? SiegeFight.Captain : i == 1 ? SiegeFight.Guard : walls[i].id;
            var before = new[] { new Spot(-2.7f, -3.9f), new Spot(-3.6f, -3.3f), new Spot(3, -3.9f) };
            for (var i = 0; i < walls.Count; i++) Add(Voice(i), walls[i].kind, i < before.Length ? before[i] : walls[i].At).Figure.Left = walls[i].x > 0;
            Look(Shot.Above, 0, -0.6f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => SiegeTales.Walls(State), atOnce: true);
            var ram = Find(SiegeFight.Ram);
            if (ram != null)
            {
                Spot from = ram.Figure.At, gate = new Spot(0, -4.4f);
                yield return Charge(ram, from, new Spot(from.X, from.D + 0.5f), 1.2f);
                yield return Charge(ram, ram.Figure.At, gate, 9);
                _rig.Shake = 0.6f;
                _rig.ShowProp("portone", false);
                _rig.ShowProp("breccia", true);
                for (var i = -1; i <= 1; i++) _rig.Sparks(new Vector3(i * 1.2f, 1.5f, 5.5f), new Color(0.85f, 0.65f, 0.4f), 40);
                _view.Toast(SiegeTales.Breaks, 5);
                for (var i = 0; i < before.Length; i++) StartCoroutine(Walk(Find(Voice(i)), walls[i].At));
                yield return Wait(0.8f);
                yield return Charge(ram, gate, from, 2.5f);
            }
            yield return Wait(0.6f);
            State.OpenFight();
        }

        /// <summary>L'ariete va dritto dove vuole andare: a scansarsi sono gli altri.</summary>
        private IEnumerator Charge(Shown s, Spot from, Spot to, float speed)
        {
            var length = Mathf.Max(0.01f, from.To(to));
            for (var gone = 0f; gone < length;)
            {
                yield return null;
                gone = Mathf.Min(length, gone + Time.deltaTime * speed);
                _rig.Put(s.Figure, from.Toward(to, gone / length));
            }
            s.To = to;
        }

        private IEnumerator WallsBattle()
        {
            EnterWalls(true);
            var (opening, ending) = SiegeTales.WallWords(State);
            yield return Battle(opening, ending);
            yield return Curtain(true);
        }

        /// <summary>La gente scappa in piazza, i soldati arrivano, e Fosco li ferma.</summary>
        private IEnumerator InAltamura()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Pass(State, 0.5f);
            Enter(CityMap.SceneOf(Scouts.Altamura));
            _rig.Evening = false;
            _rig.Hour = State.Hour;
            ClearFigures();
            // Lo spiazzo davanti alla statua, dalla parte di chi guarda.
            var middle = new Spot(8, 5.8f);
            Spot At(float x, float d) => new Spot(middle.X + x, middle.D + d);
            AddFosco(At(-0.6f, 0.2f), 0);
            Add(Cast.Ottavia, Cast.Ottavia, At(-2, 0.9f));
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, At(-1.4f, 1.9f));
            Add(Cast.Citizen, Cast.Citizen, At(-3.6f, 0.2f));
            Add(Cast.OldCitizen, Cast.OldCitizen, At(-3.2f, 1.8f));
            for (var i = 0; i < 4; i++) Add("abitante" + i, i % 2 == 0 ? Cast.Citizen : Cast.OldCitizen, At(-4.6f - i * 0.6f, i % 2 * 1.6f - 0.2f)).Figure.Shuffle();
            // Se si è già scelto cosa farne, qui non ci sono più.
            var soldiers = new List<Shown>();
            if (!State.Has(Siege.Struck) && !State.Has(Siege.Spared))
                for (var i = 0; i < Mathf.Min(6, State.army.Count(t => t.phase == Army.Column && !t.ram)); i++)
                {
                    var s = Add(SiegeFight.Soldier + i, SiegeFight.Soldier, At((State.line == 0 ? 7 : 2.2f) + i / 2 * 1.1f, i % 2 * 1.5f - 0.3f));
                    s.Figure.Left = true;
                    soldiers.Add(s);
                }
            Look(Shot.Above, middle.X, middle.D, 0, true);
            yield return Curtain(false);
            if (State.line == 0)
                for (var i = 0; i < soldiers.Count; i++) StartCoroutine(Walk(soldiers[i], At(2.2f + i / 2 * 1.1f, i % 2 * 1.5f - 0.3f)));
            yield return Talk(() => SiegeTales.Square(State), picked: c =>
            {
                if (c.Fact != Siege.Struck && c.Fact != Siege.Spared) return;
                var fosco = Find(Cast.Fosco);
                fosco.Figure.Left = false;
                fosco.Figure.Once(c.Fact == Siege.Struck ? "attack" : "cast", 12);
                for (var i = 0; i < soldiers.Count; i++)
                    if (c.Fact == Siege.Struck && i < Siege.Sacrifice)
                    {
                        soldiers[i].Figure.Flash = 1;
                        soldiers[i].Figure.Once("death", 11);
                    }
                    else StartCoroutine(Leave(soldiers[i], At(9.5f + i * 0.6f, i % 2 * 1.5f - 0.3f)));
                soldiers.Clear();
            }, atOnce: true);
            yield return Curtain(true);
            State.GoTo(Steps.Trono);
        }

        private IEnumerator Leave(Shown s, Spot to)
        {
            yield return Walk(s, to);
            s.Figure.Visible = false;
        }

        private IEnumerator ThroneRoom()
        {
            yield return Curtain(true);
            Enter("trono");
            ClearFigures();
            _rig.SetLamp(true);
            foreach (var f in SiegeFight.Party(State))
                if (f.id == Cast.Fosco) AddFosco(f.At, 0);
                else Add(f.id, f.kind, f.At);
            foreach (var f in SiegeFight.InTheHall(State)) Add(f.id, f.kind, f.At).Figure.Left = f.x > 0;
            Look(Shot.Above, 0, 0, 0, true);
            yield return Curtain(false);
            yield return Talk(() => SiegeTales.Hall(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator ThroneBattle()
        {
            Enter("trono");
            var (opening, ending) = SiegeTales.HallWords(State);
            yield return Battle(opening, ending);
            yield return Curtain(true);
        }

        /// <summary>Il re dice la verità, e lo portano via. Poi Altamura è della patrona.</summary>
        private IEnumerator KingDown()
        {
            yield return Curtain(true);
            Enter("trono");
            ClearFigures();
            _rig.SetLamp(false);
            Add(Cast.King, Cast.King, new Spot(1, -1.2f)).Figure.Left = true;
            AddFosco(new Spot(-0.9f, -0.7f), 0);
            Add(Cast.Ottavia, Cast.Ottavia, new Spot(-2.2f, -0.2f));
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(-1.7f, 0.9f));
            Add(Cast.Citizen, Cast.Citizen, new Spot(2.4f, 0.7f)).Figure.Left = true;
            Add(Cast.OldCitizen, Cast.OldCitizen, new Spot(3.6f, 1.4f)).Figure.Left = true;
            var other = Bands.Living(State).FirstOrDefault(p => p.band.phase == Bands.Siege);
            if (other != null) Add(other.who, other.who, new Spot(-3.4f, 0.6f));
            Look(Shot.Scene, 0.2f, -0.4f, 0, true);
            yield return Curtain(false);
            var grown = false;
            _eachFrame = _ =>
            {
                // Appena la Tessitrice parla del trono, sotto c'è già il nido.
                if (grown || SiegeTales.Deposed(State).Take(State.line + 1).All(l => l.Who != Cast.Tessitrice)) return;
                grown = true;
                _rig.Shake = 0.3f;
                _rig.Sparks(new Vector3(0, 0.8f, 3.6f), Violet, 60);
            };
            yield return Talk(() => SiegeTales.Deposed(State), atOnce: true);
            _eachFrame = null;
            yield return Curtain(true);
            Clock.Sleep(State);
            var gain = Siege.Take(State);
            _nameless = true;
            _game.SavePhaseOne();
            yield return Tell(SiegeTales.Morning(State), $"Altamura è tua, e nessuno lo sa. A te tornano {gain} di Potere, e il nido sotto al trono ne rende {Siege.PerDay} ogni giorno. Con Gormash e i paesini fa un regno, e gli manca solo il nome.");
            State.GoTo(Steps.Mondo);
        }

        private IEnumerator SiegeRetreat()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, 20.5f);
            // Perse le mura sono ancora in città, a fare festa con gli altri. Perso il palazzo, no.
            if (!State.Has(SiegeTales.Fell)) Gather(true);
            else
            {
                Enter("strada");
                _rig.Evening = true;
                Sit(false, Journal.Party(State));
            }
            yield return Curtain(false);
            yield return Talk(() => SiegeTales.Retreat(State));
            yield return Curtain(true);
            _rig.Evening = false;
            State.facts.Remove(SiegeTales.Fell);
            Clock.Sleep(State);
            State.GoTo(Steps.Mondo);
        }
    }
}
#endif
