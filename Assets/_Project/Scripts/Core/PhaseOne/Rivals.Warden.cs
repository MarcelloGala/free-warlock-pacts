using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quale città sta fermando il Custode Immoto, e quali ha già. Il giocatore non vede niente di tutto questo.</summary>
    [Serializable]
    public sealed class WardenState
    {
        /// <summary>La città che rallenta (vuota = nessuna), e il giorno della partita in cui è cominciata.</summary>
        public string city = "";
        public int since;
        /// <summary>Il giorno in cui ne sceglie un'altra; 0 = il mondo non si è ancora aperto.</summary>
        public int next;
        /// <summary>L'ultimo passo di cui si è già parlato altrove, e una notizia che qui non è ancora arrivata.</summary>
        public int rumour;
        public string fallen = "", saved = "";
        /// <summary>Le città ferme, quelle che si sono svegliate, e quelle ferme in cui l'unico sveglio è della patrona.</summary>
        public List<string> taken = new List<string>(), lost = new List<string>(), hers = new List<string>();
        public int stops;
        /// <summary>Hanno fatto rumore, e la statua è arrivata da Fosco: la mattina non si muove.</summary>
        public bool stiff;
    }

    /// <summary>
    /// Il Custode Immoto, il terzo Lord rivale. Parte con gli altri due, dalla grande città più tranquilla, e la ferma (<see cref="Still"/>). È l'unico che si
    /// batte facendo danni: tre scossoni in dieci giorni, nati dai sogni o dalle missioni. Nessuna schermata dice a che punto è, e il suo nome esce solo
    /// se un warlock parla con chi gli tiene le statue.
    /// </summary>
    public static class Warden
    {
        public const string Known = "custode-scoperto";
        /// <summary>Quanto ci mette a fermare una città che nessuno scuote.</summary>
        public const int Lasts = 60;
        private const string Hers = "altamura", Shaken = "custode-scosso";

        private static WardenState Of(PhaseOneState s) => s.warden;

        /// <summary>A che passo è questo luogo (vedi <see cref="Still"/>). Vale anche per una città che non si è mai vista.</summary>
        public static int StageAt(PhaseOneState s, string town)
        {
            if (town.Length == 0) return Still.None;
            if (Residents.Find(s, town) is { } t) return t.town.still.Stage(s.day - t.start);
            var d = Of(s);
            return d.taken.Contains(town) ? Still.Stopped : d.city == town ? Math.Min(Still.Slow, Still.StageAfter(s.day - d.since)) : Still.None;
        }

        /// <summary>Una città che è sua, o della patrona per colpa sua: gli altri Lord la lasciano stare.</summary>
        internal static bool Has(PhaseOneState s, string city) => Of(s).city == city || Of(s).taken.Contains(city) || Of(s).hers.Contains(city);

        /// <summary>Quanti fili ha la patrona in questa città: uno, se l'unico sveglio è suo.</summary>
        public static int Threads(PhaseOneState s, string city) => Of(s).hers.Contains(city) ? 1 : 0;

        /// <summary>Il tempo passa anche per lui, più piano. Si può chiamare quante volte si vuole.</summary>
        public static void Tick(PhaseOneState s, WorldMap map)
        {
            if (!s.InWorld || map == null) return;
            var d = Of(s);
            if (d.next == 0) d.next = s.day + Devourer.Before;
            // Una città ferma si può ancora svegliare, o cambiare padrona.
            foreach (var c in d.taken.ToList())
                if (Residents.Find(s, c) is { } held && (held.town.still.cracked || held.town.still.hers))
                {
                    d.taken.Remove(c);
                    (held.town.still.hers ? d.hers : d.lost).Add(c);
                    if (d.fallen == c) d.fallen = "";
                }
            if (d.city.Length == 0)
            {
                if (s.day < d.next || Ages.Waits(s, Ages.Stone) || Clashes.Covets(s, map, Rivals.Stone) || Choose(s, map) is not { } r) return;
                (d.city, d.since, d.rumour) = (r.Id, s.day, 0);
                if (Residents.Find(s, r.Id) is { } t) Afflict(s, t);
                return;
            }
            if (Residents.Find(s, d.city) is { } town)
            {
                // Se il gruppo ci sta lavorando dentro, si aspetta che torni.
                if (s.day - d.since >= Lasts && !s.quests.Any(q => q.id == s.errand && q.Open && q.lived && q.town == d.city)) Residents.Reach(s, town, s.day);
                var m = town.town.still;
                if (m.cracked) Ends(s, d.lost, false);
                else if (m.stopped) Ends(s, m.hers ? d.hers : d.taken, true);
            }
            else if (s.day - d.since >= Lasts) Ends(s, d.taken, true);
        }

        private static void Ends(PhaseOneState s, List<string> where, bool stopped)
        {
            var d = Of(s);
            where.Add(d.city);
            if (stopped) d.fallen = d.city;
            else if (d.rumour >= Still.Habit) d.saved = d.city;
            (d.city, d.next) = ("", s.day + Devourer.Pause(++d.stops));
        }

        /// <summary>La città adesso è della patrona: le statue restano dove sono, e la gente si muove di nuovo.</summary>
        internal static void Leave(PhaseOneState s, string city)
        {
            var d = Of(s);
            if (d.city != city) return;
            (d.city, d.next) = ("", s.day + Devourer.Pause(++d.stops));
            if (Residents.Find(s, city) is { } t) t.town.still = new Still { heard = t.town.deeds.Count };
        }

        /// <summary>La grande città più tranquilla in cui non c'è ancora nessuno: dove succede poco, si fa prima.</summary>
        private static Region Choose(PhaseOneState s, WorldMap map) =>
            map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != Hers && !Crowns.Taken(s, r.Id) && !Has(s, r.Id) && !Of(s).lost.Contains(r.Id) && !Devourer.Has(s, r.Id) && !AshKing.Has(s, r.Id)).OrderBy(r => r.Threat).ThenBy(r => r.Id, StringComparer.Ordinal).FirstOrDefault();

        /// <summary>La gente di questa città comincia a rallentare, dal giorno giusto anche se il gruppo ci arriva tardi.</summary>
        internal static void Afflict(PhaseOneState s, LivingTown t)
        {
            var d = Of(s);
            // Ferma prima che qualcuno la vedesse: si ferma adesso, tutta insieme, con la gente che c'è.
            if (d.taken.Contains(t.id)) t.town.still = new Still { since = 1, early = 5 };
            else if (d.city == t.id) t.town.still = new Still { since = Math.Max(1, d.since - t.start) };
            t.town.still.heard = t.town.deeds.Count;
        }

        // ---------------------------------------------------------------- la statua davanti alla finestra di Fosco

        /// <summary>Hanno fatto rumore in una città che si sta fermando.</summary>
        internal static void Watch(PhaseOneState s, LivingTown t)
        {
            if (t.town.still.On && !t.town.still.stopped && s.world.at == t.id) Of(s).stiff = true;
        }

        public static bool Stiff(PhaseOneState s) => Of(s).stiff;
        internal static bool Moved(PhaseOneState s) => s.Has(Shaken);
        internal static void Loosen(PhaseOneState s)
        {
            Of(s).stiff = false;
            s.facts.Remove(Shaken);
        }

        /// <summary>La mattina Fosco è fermo, e Ottavia parla con chi di solito parla con lui.</summary>
        internal static List<Line> Morning(PhaseOneState s)
        {
            const string F = Cast.Fosco, O = Cast.Ottavia, Tale = "";
            return Dialogues.Chain(s, new[]
            {
                new Line(Tale, "La statua adesso è sotto la finestra della locanda. Fosco è in piedi in mezzo alla stanza, con uno stivale in mano, e non si muove."), new Line(O, "Fosco. Lo stivale va sul piede."), new Line(Tale, "Fosco respira. È già qualcosa."),
                new Line(O, "Va bene. Tu, quella che gli parla di notte. Se puoi muoverlo, fallo adesso.",
                    new Choice
                    {
                        Text = "«Muoviti, piccolo mio. Un piede, poi l’altro.»", Kind = "Tira il filo", Cost = 1, Fact = Shaken, Note = "Hai scosso Fosco dalla statua",
                        Then = new[] { new Line(Tale, "Un piede si alza. L’altro ci pensa, poi lo segue."), new Line(F, "Stavo per dire una cosa. Ieri."), new Line(O, "La dici per strada.") }
                    },
                    new Choice
                    {
                        Text = "«Lascialo lì. Gli dona.»", Kind = "Lascialo fermo",
                        Then = new[] { new Line(Tale, "Non succede niente. Ottavia posa la spada, si rimbocca le maniche, e gli dà uno schiaffo. Poi un altro, più preciso."), new Line(F, "Ahi. Che ore sono?"), new Line(O, "Sera. Mi fa male la mano. Si parte domani.") }
                    })
            });
        }

        // ---------------------------------------------------------------- le voci

        /// <summary>Cosa se ne dice stamattina lontano da lì: una voce per passo, e mai un colpevole. Null se non c'è niente di nuovo.</summary>
        internal static string Rumour(PhaseOneState s, WorldMap map, string town)
        {
            var d = Of(s);
            if (map == null) return null;
            if (d.fallen.Length > 0)
            {
                var (name, here) = (map.Get(d.fallen).Name, d.fallen == town);
                d.fallen = "";
                return here ? null : $"da {name} non arriva più nessuno. Un corriere è andato a vedere, ed è tornato di corsa. Dice che là non corre niente." + After(s);
            }
            if (d.saved.Length > 0)
            {
                var (name, here) = (map.Get(d.saved).Name, d.saved == town);
                d.saved = "";
                return here ? null : $"{A(name)} hanno litigato tutti con tutti, per due giorni. Chi torna da là dice che era ora.";
            }
            var stage = StageAt(s, d.city);
            if (d.city.Length == 0 || stage <= d.rumour) return null;
            d.rumour = stage;
            if (d.city == town) return null;
            var city = A(map.Get(d.city).Name);
            return (stage switch
            {
                Still.Statue => $"{city} c’è una statua nuova sulla strada. Nessuno sa chi l’ha pagata, e nessuno vuole chiederlo.",
                Still.Near => $"{city} la statua sulla strada non c’è più. Adesso è dentro le mura, e la porta è troppo bassa per farla passare.",
                Still.Habit => $"{city} fanno tutti le stesse cose ogni giorno. Un mercante ha venduto la stessa coperta alla stessa donna per una settimana.",
                _ => $"{city} la gente si ferma a metà strada. Non sono stanchi. Dicono che stanno benissimo, se si ha la pazienza di aspettare la fine della frase."
            }) + After(s);
        }

        private static string A(string name) => (name[0] == 'A' ? "ad " : "a ") + name;
        private static string After(PhaseOneState s) => s.Has(Known) ? " Fosco non chiede di chi è la statua. Ormai lo sa." : "";

        /// <summary>Quello che i warlock hanno scoperto, per il diario; null finché non lo sanno.</summary>
        public static JournalEntry News(PhaseOneState s, WorldMap map = null)
        {
            if (!s.Has(Known)) return null;
            var l = new List<string> { "Un Lord come te. Non vuole niente, e lo vuole per sempre. Mette una statua vicino a una città, e la città piano piano le somiglia.", $"Il rumore lo rovina. Se in una città che si sta fermando succedono {Rules.Shocks} guai in {Rules.Within} giorni, nati dai tuoi sogni o dai vostri lavori, la statua si spacca. Ma va a cercare chi li ha fatti." };
            if (map != null) l.AddRange(Of(s).hers.Select(c => $"{char.ToUpper(A(map.Get(c).Name)[0]) + A(map.Get(c).Name).Substring(1)} cammina una persona sola, e il filo lo tieni tu. È un filo su {Villages.Needed}."));
            return new JournalEntry("Il Custode Immoto", l.ToArray());
        }
    }
}
