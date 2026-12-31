using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>
    /// Qualcosa beve sotto il paese. Prima la terra dà troppo, poi male, poi niente; alla fine il paese dice di sì a chi porta da mangiare.
    /// Chi sia non è scritto da nessuna parte: qui ci sono solo i danni (il resto è in Core/PhaseOne/Rivals.cs).
    /// </summary>
    [Serializable]
    public sealed class Blight
    {
        public const int None = 0, Fruit = 1, Beasts = 2, Wells = 3, Hunger = 4, Lost = 5;
        /// <summary>Dopo quanti giorni comincia ogni passo: frutta, bestie, pozzi, fame, resa.</summary>
        private static readonly int[] From = { 0, 8, 18, 28, 42 };

        /// <summary>Il giorno del paese in cui è cominciata; 0 = non c'è.</summary>
        public int since;
        /// <summary>L'ultimo passo già raccontato, e l'ultimo fatto della catena.</summary>
        public int told, deed = -1;
        /// <summary>Il paese si è arreso a chi gli portava da mangiare. Finché nessuno arriva con il pane (yields) resta fermo alla fame.</summary>
        public bool lost, yields;
        /// <summary>Il giorno in cui si è arreso, e chi quel pane non l'ha mai mangiato (-1 = nessuno se n'è accorto).</summary>
        public int ended, awake = -1;
        /// <summary>Il pane adesso lo porta un warlock della patrona: il paese ubbidisce a lei.</summary>
        public bool hers;
        /// <summary>È la seconda volta che beve qui.</summary>
        public bool again;
        /// <summary>Liberi, ma con i granai vuoti: fino a questo giorno si ha ancora fame.</summary>
        public int lean;

        /// <summary>A che passo si è, dopo questi giorni.</summary>
        public static int StageAfter(int days) => From.Count(d => days >= d);
        public int Stage(int day) => lost ? Lost : since == 0 ? None : Math.Min(StageAfter(day - since), yields ? Lost : Hunger);
    }

    public static partial class Rules
    {
        private const string FruitDeed = "frutta", BeastDeed = "bestie", WellDeed = "pozzi", HungerDeed = "fame", LostDeed = "arresa", FastDeed = "digiuno", FreedDeed = "pane-fermato", GoodBreadDeed = "pane-buono", GrainDeed = "grano", ShutDeed = "pozzo-chiuso", ClearDeed = "acqua-buona";

        /// <summary>Quanti giorni si guadagnano con una sorgente buona.</summary>
        public const int Relief = 14;
        /// <summary>Dopo quanti giorni dalla resa qualcuno si accorge di non aver mangiato, e quanti giorni di fame restano a una città liberata.</summary>
        public const int Wakes = 5, Lean = 10;

        /// <summary>È un fatto della fame: tra le voci del paese viene prima degli altri.</summary>
        public static bool OfBlight(Deed d) => d.kind == FruitDeed || d.kind == BeastDeed || d.kind == WellDeed || d.kind == HungerDeed || d.kind == LostDeed || d.kind == FastDeed || d.kind == FreedDeed || d.kind == GoodBreadDeed || d.kind == GrainDeed || d.kind == ShutDeed || d.kind == ClearDeed;

        /// <summary>Ogni mattina, finché qualcosa beve là sotto.</summary>
        private static void Starve(Town t, Fate f)
        {
            var m = t.blight;
            if (m.lost) Fed(t, f);
            else if (m.lean > 0) Recover(t, f);
            if (m.since == 0 || m.lost || t.day < m.since) return;
            if (t.Quiet(Rivals.Hunger))
            {
                m.since++;
                return;
            }
            var stage = m.Stage(t.day);
            if (stage > m.told)
            {
                m.told = stage;
                m.deed = Step(t, f, stage).id;
            }
            else if (f.Chance(stage == Blight.Hunger ? 0.25 : 0.12)) Small(t, f, stage);
        }

        /// <summary>Il paese si è arreso e mangia. Dopo qualche giorno c'è chi si guarda attorno, ed è l'unica persona ancora sveglia.</summary>
        private static void Fed(Town t, Fate f)
        {
            var m = t.blight;
            if (m.hers)
            {
                if (f.Chance(0.12) && Someone(t, f) is { } p)
                    t.Tell(LostDeed, 3, m.deed, t.Say(f, $"{p.name} ha detto grazie alla pagnotta prima di mangiarla. La pagnotta era grigia, e sottile come un foglio.", $"A {t.name} hanno sognato tutti la stessa mano che taglia il pane. {p.name} dice che aveva troppe dita, e che era gentile."), p);
                return;
            }
            if (t.day < m.ended + Wakes || t.Get(m.awake) is { } now && Asks(t, now)) return;
            var a = Someone(t, f, p => p != t.Chief && !p.guest);
            m.awake = a?.id ?? -1;
            if (a == null) return;
            m.deed = t.Tell(FastDeed, 5, m.deed, t.Say(f, $"{a.name} non ha mai mangiato il pane dei muli bianchi. Dice che non fa briciole. A {t.name} nessuno gli ha risposto: masticavano.".Replace("gli ha", a.E("gli ha", "le ha")), $"{a.name} ha tenuto da parte una pagnotta per vedere quando sarebbe diventata dura. È ancora calda, e {a.Lui} non dorme più nella stessa stanza."), a).id;
        }

        /// <summary>Senza quel pane si ha fame davvero, per un po'. Poi arriva il grano.</summary>
        private static void Recover(Town t, Fate f)
        {
            var m = t.blight;
            if (t.day >= m.lean)
            {
                m.lean = 0;
                t.Tell(GrainDeed, 5, m.deed, $"A {t.name} sono arrivati i primi carri di grano. Il pane è venuto duro, e bruciato da una parte. Hanno litigato per le briciole, ed è stata una bella serata.");
            }
            else if (f.Chance(0.25) && Someone(t, f) is { } a) Starving(t, a, f, m.deed);
        }

        private static Person Someone(Town t, Fate f, Func<Person, bool> fits = null) => f.One(t.Living.Where(p => p.Adult && t.Free(p) && (fits == null || fits(p))).Select(p => (1.0, p)));

        /// <summary>Comincia un passo nuovo: lo sanno tutti.</summary>
        private static Deed Step(Town t, Fate f, int stage)
        {
            var a = Someone(t, f);
            var who = a?.name ?? "Qualcuno";
            switch (stage)
            {
                case Blight.Fruit when t.blight.again:
                    return t.Tell(FruitDeed, 6, t.blight.deed, $"A {t.name} le mele sono di nuovo grandi come teste. Stavolta non ha applaudito nessuno. {who} le ha seppellite, e la mattina erano tornate su.", a);
                case Blight.Fruit:
                    return t.Tell(FruitDeed, 5, t.blight.deed, t.Say(f, $"A {t.name} le mele sono grandi come teste. {who} ne ha portata una in piazza con la carriola, e tutti hanno applaudito. Dentro è amara.", $"Gli orti di {t.name} non hanno mai dato tanto. Una zucca ha sfondato uno steccato. Chi l’ha assaggiata ha detto che è bellissima, e basta."), a);
                case Blight.Beasts:
                    return t.Tell(BeastDeed, 5, t.blight.deed, t.Say(f, $"A {t.name} è nato un vitello con troppe ginocchia. Cammina benissimo. {who} ha chiuso la stalla e non fa entrare nessuno.", $"Le galline di {t.name} hanno smesso di fare le uova e hanno cominciato a fissare il pozzo. Una ha i denti. {who} li ha contati."), a);
                case Blight.Wells:
                    return t.Tell(WellDeed, 6, t.blight.deed, t.Say(f, $"A {t.name} nessuno beve più dal pozzo. L’acqua è limpida, e ha un colore che nessuno sa dire. {who} ci ha inchiodato sopra due assi.", $"A {t.name} i secchi tornano su vuoti, e bagnati di qualcosa che non è acqua. {who} giura che dal fondo si sente deglutire."), a);
                case Blight.Hunger:
                    foreach (var p in t.Living.Where(p => p.Adult)) p.money = p.money * 2 / 3;
                    return t.Tell(HungerDeed, 7, t.blight.deed, t.Say(f, $"A {t.name} è finito il grano. Nei campi le spighe sono alte due metri, e dentro c’è polvere grigia.", $"A {t.name} hanno pesato il pane in piazza, davanti a tutti. Poi hanno pesato chi lo pesava."), a);
                default:
                    (t.blight.lost, t.blight.ended) = (true, t.day);
                    var chief = t.Chief;
                    var d = t.Tell(LostDeed, 10, t.blight.deed, $"A {t.name} è arrivata una carovana con i muli bianchi, piena di pane caldo. Nessuno ha chiesto da chi veniva. Prima di mangiare c’era da dire una parola sola, e " + (chief != null ? $"{chief.name} l’ha detta per tutti." : "l’hanno detta tutti."), chief);
                    foreach (var p in t.Living) p.traces.RemoveAll(x => x.mark == Mark.Restless || x.mark == Mark.Ambition);
                    return d;
            }
        }

        /// <summary>I danni di tutti i giorni: piccoli all'inizio, poi la fame mette le mani addosso alla gente.</summary>
        private static void Small(Town t, Fate f, int stage)
        {
            var root = t.blight.deed;
            var a = Someone(t, f);
            if (a == null) return;
            if (stage == Blight.Fruit) t.Tell(FruitDeed, 3, root, t.Say(f, $"{a.name} ha segato una carota in quattro per farla passare dalla porta.", $"{a.name} ha vinto la gara delle rape senza partecipare. La rapa è arrivata da sola, rotolando.", $"{a.name} ha dato una pera ai maiali. I maiali gliel’hanno riportata."), a);
            else if (stage == Blight.Beasts) t.Tell(BeastDeed, 3, root, t.Say(f, $"Il cane di {a.name} dorme in piedi, girato verso il pozzo. Da tre notti.", $"{a.name} ha trovato una lepre lunga come un braccio. Non scappava. Aspettava che si spostasse {a.Lui}.", $"Le capre di {a.name} brucano sempre lo stesso punto. Lì l’erba non c’è più da giorni."), a);
            else if (stage == Blight.Wells) t.Tell(WellDeed, 3, root, t.Say(f, $"{a.name} va a prendere l’acqua a mezza giornata di strada, con quattro secchi. Ne riporta tre, e non dice niente del quarto.", $"{a.name} ha bevuto dal pozzo per scommessa. Adesso dice che non ha più sete, e lo dice spesso.", $"Di notte qualcuno sposta le assi dal pozzo. La mattina {a.name} le rimette, dalla stessa parte."), a);
            else Starving(t, a, f, root);
        }

        private static void Starving(Town t, Person a, Fate f, int root)
        {
            var roll = f.D(20);
            if (roll <= 7 && Rich(t, a, f) is { } rich) Steal(t, a, rich, root, f, "Per fame, ");
            else if (roll <= 11 && !a.bound && a.id != t.chief && a.Has(Mark.Expecting) == null)
                Leaves(t, a, root, t.Say(f, $"{a.name} è partit{a.O} da {t.name} con la pentola in spalla. Vuota, ma è una bella pentola.", $"{a.name} ha chiuso casa e ha lasciato la chiave nella porta. A {t.name} non c’è più niente da rubare."));
            else if (roll <= 14)
            {
                var d = t.Tell(HungerDeed, 5, root, $"{a.name} è cadut{a.O} per strada, a {t.name}. Non mangiava da quattro giorni, e continuava a dire che aveva già mangiato.", a);
                Hurt(t, a, d, 10);
            }
            else if (Anyone(t, a, f) is { } b)
            {
                var d = t.Tell("rissa", 4, root, t.Say(f, $"{a.name} e {b.name} si sono presi a pugni per una pagnotta. L’ha mangiata il cane di un terzo.", $"{a.name} dice che {b.name} nasconde della farina. {b.name} dice la stessa cosa di {a.name}. Hanno ragione tutti e due."), a, b);
                t.Warm(a, b, -4);
                t.Leave(b, Mark.Wrong, a, d, 60, 2);
            }
        }

        /// <summary>Il pozzo è tappato: la fame finisce, e in paese si ricomincia da quello che c'è.</summary>
        internal static void Quench(Town t) => t.blight = new Blight();

        /// <summary>La città si è svegliata, e si accorge di quanto tempo è che non mangia.</summary>
        private static void Wake(Town t, Deed d) => t.blight = new Blight { deed = d.id, lean = t.day + Lean };
    }
}
