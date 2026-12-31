using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il gruppo di Fosco quando la patrona guarda un altro warlock: fa tutto da solo, con le stesse regole di quando lo si guarda, ma senza schermo.
    /// Nei sogni e davanti alle scelte con un filo aspetta un poco, perché il giocatore possa tornare; poi decide da sé. Gli scontri sono in automatico.
    /// </summary>
    public sealed class Autopilot
    {
        private readonly WorldTrip _t;
        private readonly WorldMap _map;
        private PhaseOneState S => _t.S;

        public Autopilot(WorldTrip trip, WorldMap map)
        {
            _t = trip;
            _map = map;
        }

        /// <summary>Da quanti secondi veri aspetta che la patrona lo guardi.</summary>
        public float Waited { get; private set; }
        /// <summary>Quanto resta per tornare a guardarlo, da 1 a 0.</summary>
        public float Left => Calls ? 1 - Math.Min(1, Waited / Patience) : 0;
        /// <summary>Una supplica resta aperta più a lungo di un momento da vedere.</summary>
        private float Patience => Plea.Open(S) ? Plea.Patience : Bands.Patience;

        private static readonly string[] Fights = { Steps.Agguato, Steps.ScontroPaesino, Steps.ScontroLavoro, Steps.ScontroMura, Steps.ScontroTrono, Steps.ScontroCacciatori, Steps.ScontroPalazzo };

        /// <summary>Sa andare avanti da solo da questa tappa: tutto quello che succede nel mondo aperto, non il racconto.</summary>
        public static bool Knows(string step) => Alone.Contains(step);

        private static readonly HashSet<string> Alone = new HashSet<string>
        {
            Steps.Mondo, Steps.Cammino, Steps.VersoLavoro, Steps.DalLavoro, Steps.VotoMondo, Steps.SognoMondo, Steps.Agguato, Steps.Gufo, Steps.Riposo, Steps.RiposoLungo, Steps.SognoRiposo, Steps.SognoFogli, Steps.Bacheca,
            Steps.Lavoro, Steps.Bivio, Steps.AttesaLavoro, Steps.ScontroLavoro, Steps.DopoLavoro, Steps.RitornoLavoro, Steps.Incontro, Steps.Paesino, Steps.Vigilia, Steps.Assalto, Steps.ScontroPaesino, Steps.CullaPaesino, Steps.RitirataPaesino,
            Steps.VigiliaAltamura, Steps.Mura, Steps.ScontroMura, Steps.PiazzaAltamura, Steps.Trono, Steps.ScontroTrono, Steps.ReDeposto, Steps.RitirataAltamura, Steps.Addio, Steps.Gilda, Steps.Alleati, Steps.CentoAnni,
            Steps.Cacciatori, Steps.ScontroCacciatori, Steps.DopoCacciatori, Steps.Rivolta, Steps.VigiliaCitta, Steps.Palazzo, Steps.ScontroPalazzo, Steps.Corona, Steps.RitirataCitta
        };

        /// <summary>È in una scena che senza la patrona non va avanti: aspetta che lo si guardi.</summary>
        public bool Stuck => !Knows(S.step);

        /// <summary>Cosa sta facendo, in due parole.</summary>
        public static string Short(PhaseOneState s) => s.step switch
        {
            Steps.Mondo => "in città", Steps.Cammino => "in viaggio", Steps.VersoLavoro => "va a un lavoro", Steps.DalLavoro => "torna da un lavoro", Steps.Riposo => "riposa", Steps.RiposoLungo => "sta per dormire", Steps.Giro => "a spasso",
            Steps.Bacheca => "legge i fogli", Steps.VotoMondo => "vota la strada", Steps.Gufo => "guarda in alto", Steps.Addio => "saluta qualcuno", Steps.Gilda => "è alla gilda", Steps.Alleati => "ti chiede una cosa", Steps.Rivolta => "ti chiede una cosa", Steps.DopoCacciatori => "ti chiede una cosa", Steps.Cacciatori => "ha trovato gli eroi",
            _ => Plea.Open(s) ? "ti sta chiamando" : Timing.Waits(s.step) ? "sogna" : Fights.Contains(s.step) ? "combatte" : Knows(s.step) ? "è occupato" : "ti aspetta"
        };

        /// <summary>Un momento da vedere: un sogno, uno scontro, o una scelta in cui la patrona può dire la sua.</summary>
        public bool Calls => !S.spared && (Timing.Waits(S.step) || Fights.Contains(S.step) || S.step == Steps.Addio || S.step == Steps.Gilda || S.step == Steps.Alleati || S.step == Steps.Rivolta || S.step == Steps.DopoCacciatori && S.hunt.won || S.step == Steps.Bivio && Errands.Of(S) is { } job && Offers(() => job.Decide(S)));

        private bool Offers(Func<IReadOnlyList<Line>> script) => script().Skip(S.line).Any(l => l.Choices.Length > 0 && Timing.Offered(S, l).Length > 0);

        /// <summary>Porta il gruppo fino a quest'ora, o fino al primo momento da vedere.</summary>
        /// <param name="to">In ore dall'inizio della partita (<see cref="Clock.Now"/>).</param>
        /// <param name="seconds">I secondi veri passati.</param>
        public void Advance(float to, float seconds)
        {
            for (var guard = 0; guard < 300 && !Stuck; guard++)
            {
                // I momenti da vedere aspettano secondi veri, anche se l'altro gruppo è rimasto indietro con le ore.
                if (Calls)
                {
                    Waited += seconds;
                    seconds = 0;
                    if (Waited < Patience) return;
                }
                else if (Clock.Now(S) >= to) return;
                Waited = 0;
                Step(Math.Max(0.02f, Math.Min(0.5f, to - Clock.Now(S))));
            }
        }

        /// <summary>Un discorso fino in fondo, senza che la patrona dica niente.</summary>
        internal static void Hush(PhaseOneState s, Func<IReadOnlyList<Line>> script)
        {
            for (var l = script(); s.line < l.Count; l = script())
            {
                var line = l[s.line];
                if (line.Choices.Length > 0) s.Pick(line, Timing.Silence(line, s.dice), alone: true);
                else s.line++;
                Clock.Talk(s, 1);
            }
        }

        /// <summary>Lo scontro in corso, o quello che sta per cominciare, fino alla fine.</summary>
        internal static void Fought(PhaseOneState s)
        {
            // Lasciato a metà, dopo l'ultimo colpo: non c'è più niente da combattere.
            if (s.guest.Length > 0 && s.fight.over) return;
            // Persa, e nessuno ha pagato (o qualcuno sì): in tutti e due i casi è ora di chiudere.
            if (s.fighting && s.fight.over)
            {
                s.CloseFight();
                return;
            }
            var f = s.OpenFight();
            if (f.Current == null) f.NextTurn();
            for (var i = 0; i < 600 && !f.S.over; i++)
            {
                f.AutoTurn();
                if (!f.S.over) f.NextTurn();
            }
            // Non finisce mai: nessuno dei due riesce più a colpire. Vince chi ha più vita.
            if (!f.S.over) (f.S.over, f.S.won) = (true, f.Living.Where(x => x.mine).Sum(x => x.hp) >= f.Living.Where(x => !x.mine).Sum(x => x.hp));
            // Se la patrona può ancora pagare, si aspetta la sua risposta.
            if (Plea.WhyNot(s) != null) s.CloseFight();
        }

        private void Step(float hours)
        {
            var s = S;
            var job = Errands.Of(s);
            void Say(Func<IReadOnlyList<Line>> script) => Hush(s, script);
            switch (s.step)
            {
                case Steps.Mondo:
                    _t.Open();
                    if (_t.Stay(hours) is { } then) s.GoTo(then);
                    break;
                case Steps.Cammino:
                case Steps.VersoLavoro:
                case Steps.DalLavoro:
                    if (_t.Walk(0.5f) is { } next) s.GoTo(next);
                    break;
                case Steps.VotoMondo:
                    Say(_t.Morning);
                    s.GoTo(_t.Depart());
                    break;
                case Steps.SognoMondo:
                    Say(_t.Night);
                    s.GoTo(_t.EndNight());
                    break;
                case Steps.Agguato:
                case Steps.ScontroPaesino:
                case Steps.ScontroMura:
                case Steps.ScontroTrono:
                case Steps.ScontroPalazzo:
                case Steps.ScontroLavoro:
                case Steps.AttesaLavoro:
                    if (s.step == Steps.AttesaLavoro)
                    {
                        if (job.Dusk && s.line == 0) Clock.NotBefore(s, 18.8f);
                        Say(() => job.Before(s));
                    }
                    Fought(s);
                    break;
                case Steps.Gufo:
                    // Il gufo cerca la patrona, non loro: se non c'è, riparte.
                    s.world.ambushAt = -1;
                    s.GoTo(Steps.Cammino);
                    break;
                case Steps.Riposo:
                    Say(() => Rest.Talk(s));
                    s.GoTo(_t.Rested());
                    break;
                case Steps.RiposoLungo:
                    s.GoTo(Rest.FallAsleep(s));
                    break;
                case Steps.SognoRiposo:
                    Say(() => Rest.Dream(s));
                    Rest.WakeUp(s);
                    s.GoTo(s.afterRest);
                    break;
                case Steps.CentoAnni:
                    Say(() => Ages.Dream(s));
                    Ages.Wake(s, _map);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.SognoFogli:
                    if (s.line == 0 && s.picks.Count == 0)
                    {
                        Errands.Clear(s);
                        Quests.Refresh(s, _map);
                    }
                    Say(() => Errands.Night(s));
                    Rest.WakeUp(s);
                    s.sheetsDreamt = true;
                    s.GoTo(Steps.Bacheca);
                    break;
                case Steps.Bacheca:
                    if (s.line == 0)
                    {
                        Quests.Dawn(s);
                        Quests.Look(s, _map);
                    }
                    Say(() => Errands.Board(s));
                    s.sheetsDreamt = false;
                    if (s.errand != Errands.Leave)
                    {
                        s.GoTo(Joint.BeforeJob(s, _map));
                        break;
                    }
                    _t.Enough();
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.Addio:
                    Say(() => Partings.Farewell(s, _map));
                    s.GoTo(Partings.Close(s, _map));
                    break;
                case Steps.Gilda:
                    Say(() => Partings.AtTheGuild(s, _map));
                    s.GoTo(Partings.Settle(s));
                    break;
                case Steps.Alleati:
                    Say(() => Joint.Council(s, _map));
                    s.GoTo(Joint.Settle(s, _map));
                    break;
                case Steps.Lavoro:
                    Say(() => job.Approach(s));
                    s.GoTo(Steps.Bivio);
                    break;
                case Steps.Bivio:
                    Say(() => job.Decide(s));
                    s.GoTo(job.Peaceful(s) ? Steps.DopoLavoro : Steps.AttesaLavoro);
                    break;
                case Steps.DopoLavoro:
                    Say(() => job.After(s));
                    s.GoTo(Steps.DalLavoro);
                    break;
                case Steps.RitornoLavoro:
                    Say(() => job.Home(s));
                    job.Finish(s);
                    s.GoTo(Quests.EndOfDay(s));
                    break;
                case Steps.Incontro:
                    Say(() => Candidates.Meet(s));
                    Candidates.Met(s);
                    s.GoTo(Quests.EndOfDay(s));
                    break;
                case Steps.Paesino:
                    Say(() => VillageTales.Arrival(s));
                    VillageTales.Seen(s);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.Vigilia:
                    Say(() => VillageTales.Council(s));
                    s.GoTo(Steps.Assalto);
                    break;
                case Steps.Assalto:
                    Say(() => VillageTales.Assault(s));
                    Fought(s);
                    break;
                case Steps.CullaPaesino:
                    Say(() => VillageTales.Cradle(s));
                    Clock.Sleep(s);
                    Villages.Take(s);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.RitirataPaesino:
                    Say(() => VillageTales.Retreat(s));
                    Clock.Sleep(s);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.VigiliaAltamura:
                    Say(() => SiegeTales.Council(s));
                    s.GoTo(Steps.Mura);
                    break;
                case Steps.Mura:
                    if (s.line == 0) Siege.Dawn(s);
                    Say(() => SiegeTales.Walls(s));
                    Fought(s);
                    break;
                case Steps.PiazzaAltamura:
                    Say(() => SiegeTales.Square(s));
                    s.GoTo(Steps.Trono);
                    break;
                case Steps.Trono:
                    Say(() => SiegeTales.Hall(s));
                    Fought(s);
                    break;
                case Steps.ReDeposto:
                    Say(() => SiegeTales.Deposed(s));
                    Siege.Take(s);
                    Clock.Sleep(s);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.RitirataAltamura:
                    Say(() => SiegeTales.Retreat(s));
                    s.facts.Remove(SiegeTales.Fell);
                    Clock.Sleep(s);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.VigiliaCitta:
                    Say(() => CrownTales.Council(s));
                    s.GoTo(Steps.Palazzo);
                    break;
                case Steps.Palazzo:
                    Say(() => CrownTales.Palace(s));
                    Fought(s);
                    break;
                case Steps.Corona:
                    Say(() => CrownTales.Throne(s));
                    Clock.Sleep(s);
                    Crowns.Take(s);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.RitirataCitta:
                    Say(() => CrownTales.Retreat(s));
                    Clock.Sleep(s);
                    s.GoTo(Steps.Mondo);
                    break;
                case Steps.Cacciatori:
                    Say(() => HuntTales.Meet(s));
                    Fought(s);
                    break;
                case Steps.ScontroCacciatori:
                    Fought(s);
                    break;
                case Steps.DopoCacciatori:
                    Say(() => HuntTales.After(s));
                    s.GoTo(_t.Hunted());
                    break;
                case Steps.Rivolta:
                    Say(() => Upkeep.Scene(s));
                    s.GoTo(_t.Parleyed());
                    break;
                default: throw new InvalidOperationException("Da solo non so fare la tappa " + s.step);
            }
        }
    }
}
