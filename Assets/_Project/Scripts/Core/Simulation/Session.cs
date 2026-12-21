using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Narration;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Come è nata la partita. Con questo e i comandi si ricostruisce tutto.</summary>
    [Serializable]
    public sealed class SessionSetup
    {
        public const string ModeStory = "racconto";
        public const string ModeSandbox = "sandbox";

        public int seed;
        public string mode = ModeStory;
        /// <summary>Racconto: indice del candidato scelto per il primo patto (-1 = non ancora scelto).</summary>
        public int candidate = -1;
        /// <summary>Quale mappa: "" = mappa di prova a 10 luoghi, "mondo" = mappa del mondo (Resources/Map).</summary>
        public string world = "";
    }

    /// <summary>Un'azione del giocatore, con il tick in cui è avvenuta. Campi pubblici: si salva con JsonUtility.</summary>
    [Serializable]
    public sealed class Command
    {
        public long step;
        public string kind;
        public string a;
        public string b;
        public int i;
        public int j;
        public int k;

        public static Command Focus(string partyId) => new Command { kind = "focus", a = partyId };
        public static Command Unfocus() => new Command { kind = "unfocus" };
        public static Command BattleStep() => new Command { kind = "step" };
        public static Command AutoBattle(bool on) => new Command { kind = "auto", i = on ? 1 : 0 };
        public static Command Answer(string prayerId, PrayerAnswer answer, int alternative, int price) =>
            new Command { kind = "answer", a = prayerId, i = (int)answer, j = alternative, k = price };
        public static Command Offer(string heroId) => new Command { kind = "offer", a = heroId };
        public static Command Revoke(string heroId) => new Command { kind = "revoke", a = heroId };
        public static Command Bless(string heroId, Blessing blessing) => new Command { kind = "bless", a = heroId, i = (int)blessing };
        public static Command Relic(Relic relic) => new Command { kind = "relic", i = (int)relic };
        /// <summary>Evoca un mostro (indice in SummonKind.All) per un compito; a = party, regione o assedio.</summary>
        public static Command Summon(int kind, SummonTask task, string target) => new Command { kind = "summon", i = kind, j = (int)task, a = target };
        public static Command Claim(string regionId, int kind) => new Command { kind = "claim", a = regionId, i = kind };
        public static Command Siege(string heroId, string regionId) => new Command { kind = "siege", a = heroId, b = regionId };
        public static Command Assault(string siegeId) => new Command { kind = "assault", a = siegeId };
        public static Command Lift(string siegeId) => new Command { kind = "lift", a = siegeId };
        public static Command ChooseBoon(string offerId, int index) => new Command { kind = "boon", a = offerId, i = index };
        public static Command SendItem(string itemId, string regionId) => new Command { kind = "item", a = itemId, b = regionId };
        public static Command Investigate(string heroId, string regionId) => new Command { kind = "investigate", a = heroId, b = regionId };
        public static Command Seal(string heroId, string sealId) => new Command { kind = "seal", a = heroId, b = sealId };
        public static Command Local(string regionId) => new Command { kind = "local", a = regionId };
        public static Command OpenCrossing(string crossingId) => new Command { kind = "crossing", a = crossingId };
        public static Command Force(string questId, string heroId) => new Command { kind = "force", a = questId, b = heroId };
        /// <summary>Giudizio su un rifiuto: indice del marchio, o -1 per perdonare.</summary>
        public static Command Fortify(string regionId) => new Command { kind = "fortify", a = regionId };
        public static Command PactNotable(string notableId) => new Command { kind = "notable", a = notableId };
        public static Command Ward() => new Command { kind = "ward" };
        /// <summary>Assolda una scorta (indice in SummonKind.All) per un warlock.</summary>
        public static Command Escort(string heroId, int kind) => new Command { kind = "escort", a = heroId, i = kind };
        /// <summary>Sussurro del Lord a un bivacco (indice tra le opzioni).</summary>
        public static Command Whisper(string campfireId, int option) => new Command { kind = "whisper", a = campfireId, i = option };
        /// <summary>Un'Opera del Lord: target è una regione (Eclissi, Sogno), un Lord (Carestia) o niente (Profezia).</summary>
        public static Command Work(WorkKind kind, string target) => new Command { kind = "work", i = (int)kind, a = target };
        /// <summary>Un favore da un tuo notabile: target è un assedio (signore, mercante) o un Lord (vescovo).</summary>
        public static Command Favor(string notableId, string target) => new Command { kind = "favor", a = notableId, b = target };
        public static Command Dismiss(string summonId) => new Command { kind = "dismiss", a = summonId };
        public static Command Judge(string judgmentId, int option) => new Command { kind = "judge", a = judgmentId, i = option };
    }

    /// <summary>
    /// Una partita: setup + simulazione + registro dei comandi. Il salvataggio è il registro:
    /// rigiocando gli stessi comandi negli stessi tick la simulazione (deterministica) torna identica.
    /// </summary>
    public sealed class Session
    {
        public SessionSetup Setup { get; }
        public Simulation Sim { get; }
        public List<Command> Log { get; } = new List<Command>();
        public AnswerResult LastAnswer { get; private set; }
        public ForceResult LastForce { get; private set; }
        public SiegeResult LastSiege { get; private set; }
        /// <summary>La prima preghiera del Racconto, appena stretto il patto.</summary>
        public Prayer FirstPrayer { get; private set; }

        private Session(SessionSetup setup, Simulation sim)
        {
            Setup = setup;
            Sim = sim;
        }

        public bool Started => Setup.mode != SessionSetup.ModeStory || Setup.candidate >= 0;

        /// <summary>Nuova partita. In Racconto la scelta del primo patto arriva dopo, con <see cref="ChooseCandidate"/>.</summary>
        public static Session Create(SessionSetup setup, INarrator narrator = null, WorldMap map = null)
        {
            var sim = setup.mode == SessionSetup.ModeSandbox ? Simulation.NewGame(setup.seed, narrator, map) : Simulation.NewStory(setup.seed, narrator, map);
            var session = new Session(setup, sim);
            if (setup.mode == SessionSetup.ModeStory && setup.candidate >= 0) session.FirstPrayer = sim.BeginStory(setup.candidate);
            return session;
        }

        public Prayer ChooseCandidate(int index)
        {
            if (Started) return null;
            Setup.candidate = index;
            FirstPrayer = Sim.BeginStory(index);
            return FirstPrayer;
        }

        /// <summary>Esegue un comando del giocatore e lo registra. Ritorna un errore da mostrare, o null.</summary>
        public string Do(Command c)
        {
            c.step = Sim.Steps;
            var error = Apply(c);
            Log.Add(c);
            return error;
        }

        private string Apply(Command c)
        {
            switch (c.kind)
            {
                case "focus": Sim.Focus(c.a); return null;
                case "unfocus": Sim.Unfocus(); return null;
                case "step": Sim.StepFocusedBattle(); return null;
                case "auto": Sim.State.AutoBattle = c.i != 0; return null;
                case "answer":
                    LastAnswer = Sim.Answer(c.a, (PrayerAnswer)c.i, c.j, c.k);
                    return LastAnswer.Ok ? null : LastAnswer.Error;
                case "offer": return Sim.OfferPact(c.a);
                case "revoke": return Sim.Revoke(c.a);
                case "bless": return Sim.Bless(c.a, (Blessing)c.i);
                case "relic": return Sim.BuyRelic((Relic)c.i);
                case "summon": return Sim.SummonMonster(Sim.State.Player.Id, c.i, (SummonTask)c.j, c.a);
                case "claim": return Sim.Claim(Sim.State.Player.Id, c.a, c.i);
                case "whisper": return Sim.WhisperAt(c.a, c.i);
                case "work": return Sim.DoWork(Sim.State.Player.Id, (WorkKind)c.i, c.a);
                case "favor": return Sim.AskFavor(Sim.State.Player.Id, c.a, c.b);
                case "escort": return Sim.HireEscort(Sim.State.Player.Id, c.a, c.i);
                case "dismiss": return Sim.DismissEscort(Sim.State.Player.Id, c.a);
                case "siege": return Sim.StartSiege(Sim.State.Player.Id, c.a, c.b);
                case "assault":
                {
                    var err = Sim.Assault(Sim.State.Player.Id, c.a, out var res);
                    LastSiege = res;
                    return err;
                }
                case "lift": return Sim.LiftSiege(Sim.State.Player.Id, c.a);
                case "item": return Sim.SendItem(c.a, c.b);
                case "boon": return Sim.ChooseBoon(c.a, c.i);
                case "seal": return Sim.OrderToSeal(c.a, c.b);
                case "investigate": return Sim.OrderInvestigate(c.a, c.b);
                case "local": Sim.LocalCandidates(c.a); return null;
                case "crossing": return Sim.OpenCrossing(c.a) ? null : "Lo scontro non si può aprire.";
                case "force":
                    LastForce = Sim.RequestRelic(c.a, c.b);
                    return LastForce.Error;
                case "fortify": return Sim.Fortify(Sim.State.Player.Id, c.a);
                case "notable": return Sim.PactNotable(Sim.State.Player.Id, c.a);
                case "ward": return Sim.WardRitual(Sim.State.Player.Id);
                case "judge": return Sim.Judge(c.a, c.i);
                default: return "Comando sconosciuto: " + c.kind;
            }
        }

        /// <summary>Ricostruisce una partita salvata: rigioca i comandi ai loro tick, poi avanza fino a <paramref name="steps"/>.</summary>
        public static Session Restore(SessionSetup setup, IEnumerable<Command> log, long steps, INarrator narrator = null, WorldMap map = null)
        {
            var session = Create(setup, narrator, map);
            var sim = session.Sim;
            sim.State.Paused = false;
            foreach (var c in log)
            {
                while (sim.Steps < c.step) sim.Tick();
                session.Apply(c);
                session.Log.Add(c);
            }
            while (sim.Steps < steps) sim.Tick();
            // Si riparte dalla mappa: lo sfocus è un comando registrato, così le rigiocate future restano allineate.
            if (sim.State.FocusPartyId != null) session.Do(Command.Unfocus());
            return session;
        }
    }
}
