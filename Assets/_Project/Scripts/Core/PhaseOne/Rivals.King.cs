using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Dove gira adesso la storia del Re di Cenere, e cosa ha già avuto. Il giocatore non vede niente di tutto questo.</summary>
    [Serializable]
    public sealed class AshKingState
    {
        /// <summary>La città in cui si recita (vuota = nessuna), e il giorno della partita in cui è cominciata.</summary>
        public string city = "";
        public int since;
        /// <summary>Il giorno in cui ne sceglie un'altra; 0 = il mondo non si è ancora aperto.</summary>
        public int next;
        /// <summary>L'ultimo passo di cui si è già parlato altrove, e una notizia che qui non è ancora arrivata.</summary>
        public int rumour;
        public string fallen = "", saved = "";
        /// <summary>Le città con un suo re, quelle in cui la storia è finita in un altro modo, e quelle con un re scelto dalla patrona.</summary>
        public List<string> taken = new List<string>(), lost = new List<string>(), hers = new List<string>();
        public int plays;
    }

    /// <summary>
    /// Il Re di Cenere, il secondo Lord rivale. Parte con il Divoratore, ma dalla grande città più lontana: ci fa girare una storia (<see cref="Play"/>)
    /// che finisce in una rivolta e incorona un suo re. Si ferma nei sogni di chi recita (Sleepers.Tale.cs). Nessuna schermata dice a che punto è, e il
    /// suo nome esce solo se un warlock incontra chi lavora per lui.
    /// </summary>
    public static class AshKing
    {
        public const string Known = "re-di-cenere-scoperto";
        /// <summary>Quanto dura la storia dove nessuno guarda, e quante volte su cento i ribelli vincono.</summary>
        public const int Lasts = 50, Wins = 65;
        private const string Hers = "altamura";

        private static AshKingState Of(PhaseOneState s) => s.ashKing;

        /// <summary>A che passo è la storia in questo luogo (vedi <see cref="Play"/>). Vale anche per una città che non si è mai vista.</summary>
        public static int StageAt(PhaseOneState s, string town)
        {
            if (town.Length == 0) return Play.None;
            if (Residents.Find(s, town) is { } t) return t.town.play.Stage(t.town.day);
            var d = Of(s);
            return d.taken.Contains(town) ? Play.Crowned : d.city == town ? Play.StageAfter(s.day - d.since) : Play.None;
        }

        /// <summary>Una città che è di un Lord rivale, o della patrona per colpa di uno di loro: l'altro non la tocca.</summary>
        internal static bool Has(PhaseOneState s, string city) => Of(s).city == city || Of(s).taken.Contains(city) || Of(s).hers.Contains(city);

        /// <summary>Quanti fili ha la patrona in questa città: uno, se il re ha il nome che ha scelto lei.</summary>
        public static int Threads(PhaseOneState s, string city) => Of(s).hers.Contains(city) ? 1 : 0;

        /// <summary>Il tempo passa anche per lui. Si può chiamare quante volte si vuole.</summary>
        public static void Tick(PhaseOneState s, WorldMap map)
        {
            if (!s.InWorld || map == null) return;
            var d = Of(s);
            if (d.next == 0) d.next = s.day + Devourer.Before;
            // Un re incoronato può ancora sognare un altro finale.
            foreach (var c in d.taken.Concat(d.hers).ToList())
                if (Residents.Find(s, c) is { } held && held.town.play.ended)
                {
                    d.taken.Remove(c);
                    d.hers.Remove(c);
                    d.lost.Add(c);
                    if (d.fallen == c) d.fallen = "";
                }
            if (d.city.Length == 0)
            {
                if (s.day < d.next || Ages.Waits(s, Ages.Ash) || Clashes.Covets(s, map, Rivals.Ash) || Choose(s, map) is not { } r) return;
                (d.city, d.since, d.rumour) = (r.Id, s.day, 0);
                if (Residents.Find(s, r.Id) is { } t) Afflict(s, t);
                return;
            }
            if (Residents.Find(s, d.city) is { } town)
            {
                var m = town.town.play;
                // Da qui decide la gente della città. Se il gruppo ci sta lavorando dentro, si aspetta che torni.
                if (m.On && !m.crowned && s.day - d.since >= Lasts - 15 && !s.quests.Any(q => q.id == s.errand && q.Open && q.lived && q.town == d.city)) Residents.Reach(s, town, s.day);
                if (m.crowned) Ends(s, m.hers ? d.hers : d.taken, true);
                else if (m.failed || m.ended) Ends(s, d.lost, false);
            }
            // Nessuno l'ha mai vista: si sa solo com'è andata.
            else if (s.day - d.since >= Lasts)
            {
                var won = new Fate(d.since, d.plays, d.city.Length, 91).Range(0, 100) < Wins;
                Ends(s, won ? d.taken : d.lost, won);
            }
        }

        private static void Ends(PhaseOneState s, List<string> where, bool crowned)
        {
            var d = Of(s);
            where.Add(d.city);
            if (crowned) d.fallen = d.city;
            else if (d.rumour >= Play.Lines) d.saved = d.city;
            (d.city, d.next) = ("", s.day + Devourer.Pause(++d.plays));
        }

        /// <summary>La città adesso è della patrona: la storia si interrompe a metà.</summary>
        internal static void Leave(PhaseOneState s, string city)
        {
            var d = Of(s);
            if (d.city != city) return;
            (d.city, d.next) = ("", s.day + Devourer.Pause(++d.plays));
            if (Residents.Find(s, city) is { } t) t.town.play = new Play();
        }

        /// <summary>La grande città più lontana da Gormash in cui non c'è ancora nessuno.</summary>
        private static Region Choose(PhaseOneState s, WorldMap map)
        {
            var home = map.Get(WorldTrip.Home);
            return map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != Hers && !Crowns.Taken(s, r.Id) && !Has(s, r.Id) && !Of(s).lost.Contains(r.Id) && !Devourer.Has(s, r.Id) && !Warden.Has(s, r.Id)).OrderByDescending(r => WorldMap.Distance(home, r)).ThenBy(r => r.Id, StringComparer.Ordinal).FirstOrDefault();
        }

        /// <summary>La gente di questa città comincia a recitare, dal giorno giusto anche se il gruppo ci arriva tardi.</summary>
        internal static void Afflict(PhaseOneState s, LivingTown t)
        {
            var d = Of(s);
            if (d.taken.Contains(t.id)) t.town.play = new Play { since = 1, crowned = true, told = Play.Crowned };
            else if (d.city == t.id) t.town.play = new Play { since = Math.Max(1, d.since - t.start) };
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
                return here ? null : $"{A(name)} c’è un re nuovo. Prima non c’era nemmeno un trono. Chi torna da là racconta com’è andata, e lo racconta in versi." + After(s);
            }
            if (d.saved.Length > 0)
            {
                var (name, here) = (map.Get(d.saved).Name, d.saved == town);
                d.saved = "";
                return here ? null : $"{A(name)} hanno smesso di recitare. Lavano i muri, e si vergognano un po’.";
            }
            var stage = StageAt(s, d.city);
            if (d.city.Length == 0 || stage <= d.rumour) return null;
            d.rumour = stage;
            if (d.city == town) return null;
            var city = A(map.Get(d.city).Name);
            return (stage switch
            {
                Play.Sign => $"{city} c’è lo stesso segno su tutti i muri. Un carrettiere l’ha disegnato sul tavolo, per farlo vedere. Poi non riusciva a smettere.",
                Play.Lines => $"{city} la gente parla come a teatro. Uno ha chiesto la strada, e gli hanno risposto in tre, uno alla volta, in rima.",
                Play.Fires => $"{city} bruciano le case, e nessuno corre. Dicono che è il terzo atto.",
                _ => $"{city} si sono ribellati. Tutti sapevano già dove mettersi."
            }) + After(s);
        }

        private static string A(string name) => (name[0] == 'A' ? "ad " : "a ") + name;
        private static string After(PhaseOneState s) => s.Has(Known) ? " Fosco non chiede chi l’ha scritta. Ormai lo sa." : "";

        /// <summary>Quello che i warlock hanno scoperto, per il diario; null finché non lo sanno.</summary>
        public static JournalEntry News(PhaseOneState s, WorldMap map = null)
        {
            if (!s.Has(Known)) return null;
            var l = new List<string> { "Un Lord come te. Scrive una storia, e la fa recitare a una città intera. All’ultimo atto la città brucia, e lui ci mette un re.", $"La storia non si cancella. Però di notte, a chi la recita, si può raccontare un altro finale: bastano {Rules.Endings} persone, una per notte." };
            if (map != null) l.AddRange(Of(s).hers.Select(c => $"{A(map.Get(c).Name)} il re ha il nome che hai scelto tu. È un filo in mano tua, su {Villages.Needed}."));
            return new JournalEntry("Il Re di Cenere", l.ToArray());
        }

        /// <summary>Hanno incontrato chi lavora per lui, e il nome adesso ce l'hanno.</summary>
        internal static void Settle(PhaseOneState s, Quest q, int end)
        {
            s.Remember(Known);
            var d = Of(s);
            if (end == 0 && d.city == q.town && Residents.Find(s, q.town) is { } t && t.town.play.revolt < 0) d.since = Math.Min(s.day, d.since + Rules.Stall);
        }
    }
}
