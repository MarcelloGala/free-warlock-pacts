using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una missione con un filo rimandata, e quando.</summary>
    [Serializable]
    public sealed class Postponed
    {
        public string id = "";
        public int day;
    }

    /// <summary>
    /// Le missioni con un filo non cominciano mai da sole. Quando il gruppo è pronto, per livello ed equipaggiamento, ne propone una; la sera Fosco chiede
    /// alla patrona se lo sono davvero, e la mattina vota quello che ha detto lei. Si va solo se sono tutti d'accordo, se no se ne riparla dopo qualche giorno.
    /// </summary>
    public static class Silk
    {
        private const string F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, M = Cast.Tessitrice, Tale = "";

        /// <summary>Quanti lavori qualunque fanno prima della bestia dei pascoli, e poi tra un filo e il successivo.</summary>
        public const int BeforeBeast = 5, Between = 3;
        /// <summary>Dopo quanti giorni ripropongono una missione rimandata.</summary>
        public const int AgainAfter = 4;
        /// <summary>Con meno monete di così, Ottavia vuole prima un lavoro che paga.</summary>
        private const int Poor = 10;

        private const string Yes = "filo-si", NotYet = "filo-non-ancora", Own = "filo-decide-lui", Against = "filo-contro-", Doubted = "filo-dubbio-";

        // ---------------------------------------------------------------- quando

        /// <summary>Quanto devono essere forti, rispetto a chi li aspetta: poco sotto il pericolo medio.</summary>
        private const float Fit = 0.75f;

        /// <summary>Il livello che serve per il prossimo filo, contando quelli già in mano; per il capo ci vuole il 4.</summary>
        private static int LevelFor(PhaseOneState s, string id) => id == Relic.Name || s.threads.Count > 3 ? 4 : s.threads.Count > 1 ? 3 : 2;

        private static List<Fighter> Foes(PhaseOneState s, string id) =>
            id == Beast.PoacherThread ? PastureFight.Foes(s) : id == Relic.Name ? RelicFight.Dead(s) : Find(id).Others(s).Where(f => !f.mine).ToList();

        /// <summary>Livello ed equipaggiamento bastano. Al livello 5 di più non possono fare.</summary>
        public static bool Ready(PhaseOneState s, string id) => s.level >= PhaseOneState.MaxLevel || s.level >= LevelFor(s, id) && Danger.Ratio(s, Foes(s, id)) >= Fit;

        /// <summary>Le missioni con un filo che si potrebbero fare adesso: prima la bestia, poi quelle di Gormash, e per ultimo il capo.</summary>
        private static List<string> Open(PhaseOneState s)
        {
            if (s.InWorld || !s.threads.Contains(Dagna.MillThread) || s.Has(Relic.Finished)) return new List<string>();
            if (!s.threads.Contains(Beast.PoacherThread)) return new List<string> { Beast.PoacherThread };
            return Errands.All.Select(e => e.Id).Where(id => !s.threads.Contains(id)).ToList();
        }

        /// <summary>La giornata è finita: se sono pronti per una missione con un filo, stasera ne parlano.</summary>
        public static bool Propose(PhaseOneState s)
        {
            if (s.step == Steps.SeraFilo) return false;
            s.asked = "";
            if (s.sinceSilk < (s.threads.Contains(Beast.PoacherThread) ? Between : BeforeBeast)) return false;
            bool Waits(string id) => s.postponed.Any(p => p.id == id && s.day - p.day < AgainAfter);
            var open = Open(s);
            var all = open.Where(id => !Waits(id) && Ready(s, id)).ToList();
            // Il capo chiude il racconto di Gormash: lo propongono solo se non c'è altro, o se il resto è stato rimandato.
            if (open.All(Waits) && !s.InWorld && s.threads.Count >= Relic.Threads && !s.Has(Relic.Finished) && !Waits(Relic.Name) && Ready(s, Relic.Name)) all.Add(Relic.Name);
            if (all.Count == 0) return false;
            s.asked = all[s.dice.Range(0, all.Count)];
            s.askedOn = s.day;
            s.facts.RemoveAll(f => f == Yes || f == NotYet || f == Own || f.StartsWith(Against, StringComparison.Ordinal));
            return true;
        }

        private static Errand Find(string id) => Array.Find(Errands.All, e => e.Id == id);
        private static bool Again(PhaseOneState s) => s.postponed.Any(p => p.id == s.asked);

        public static string Title(string id) => id == Beast.PoacherThread ? "La bestia dei pascoli" : id == Relic.Name ? Relic.Title : Find(id).Title;
        private static string Sheet(string id) => id == Beast.PoacherThread ? "Qualcosa ammazza le pecore di notte, e non le mangia. Il pastore cerca gente che non scappi."
            : id == Relic.Name ? "È piccolo, con una testa di toro. «Il capo vuole vedere i tre stranieri»." : Find(id).Sheet;

        // ---------------------------------------------------------------- la sera

        /// <summary>La sera ne parlano a tavola, poi Fosco resta solo e lo chiede alla patrona.</summary>
        public static List<Line> Evening(PhaseOneState s)
        {
            var id = s.asked;
            var l = new List<Line>
            {
                new Line(Tale, Again(s) ? $"Ottavia rimette sul tavolo un foglio che conoscono già: «{Title(id)}»." : $"La sera, in locanda, Ottavia mette un foglio sul tavolo: «{Title(id)}». {Sheet(id)}"),
                new Line(O, Again(s) ? "Questo è ancora lì. E noi stiamo meglio dell’altra volta." : Hers(id))
            };
            if (s.WithNello) l.Add(new Line(N, Again(s) ? "Sono passato a guardarlo tutti i giorni. Per compagnia." : His(id)));
            if (id == Relic.Name && Errands.All.Any(e => !s.threads.Contains(e.Id))) l.Add(new Line(O, "Dopo il capo, però, degli altri fogli non ci occupiamo più."));
            l.Add(new Line(O, "Quando siamo arrivati, no. Adesso abbiamo le mani e la roba giusta. Domani si vota: o tutti, o niente."));
            l.Add(new Line(Tale, "Più tardi Fosco resta solo vicino al camino, e parla piano a una ragnatela."));
            l.Add(new Line(F, s.devotion < -1 ? "Domani il mio voto è il tuo. Come sempre. Siamo pronti, sì o no?" : "Loro dicono che siamo pronti. Domani voto quello che dici tu. Siamo pronti?",
                new Choice
                {
                    Text = "«Sì, tesoro. Siete pronti.»", Kind = "Sono pronti", Fact = Yes, Note = $"Hai detto che erano pronti per «{Title(id)}»",
                    Then = new[] { new Line(F, "Speravo in un’altra risposta. Va bene. Domani dico sì.") }
                },
                new Choice
                {
                    Text = "«Non ancora, caro. Ogni cosa a suo tempo.»", Kind = "Non ancora", Fact = NotYet, Note = $"Hai fatto rimandare «{Title(id)}»",
                    Then = new[] { new Line(F, "Domani dico no. È la prima volta che la prudenza non è un’idea mia.") }
                },
                // Da svegli non si offre: è quello che succede quando scade il tempo.
                new Choice
                {
                    Text = "«Decidi tu, piccolo mio.»", Kind = "Lascialo decidere", Fact = Own,
                    Then = new[] { new Line(Tale, "La ragnatela non si muove."), new Line(F, "Ho capito. Decido io. Non è mai un buon segno.") }
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        private static string Hers(string id) => id == Beast.PoacherThread ? "Paga in monete, e in formaggio. Una bestia sola, e noi no."
            : id == Relic.Name ? "Il capo. Chi comanda paga meglio di chi obbedisce."
            : id == StolenCart.Name ? "I mercanti pagano, e pagano subito." : id == ShrineLights.Name ? "L’erborista non è una che si spaventa. Se scrive, c’è qualcosa." : "Il fabbro è orgoglioso. Se chiede aiuto, paga bene.";

        private static string His(string id) => id == Beast.PoacherThread ? "Oggi il pastore contava le pecore ad alta voce. Ogni volta si fermava prima."
            : id == Relic.Name ? "Se uno così chiede aiuto, deve sentirsi molto solo."
            : id == StolenCart.Name ? "Sul foglio c’è scritto due volte il carico, e una volta il carrettiere." : id == ShrineLights.Name ? "Se in quel santuario c’è qualcuno, è solo da molto tempo." : "Avrà quindici anni. Le monete non si perdono nei boschi.";

        // ---------------------------------------------------------------- la mattina

        /// <summary>I voti, contati una volta sola: se non sono tutti d'accordo la missione è rimandata.</summary>
        internal static void Count(PhaseOneState s)
        {
            var id = s.asked;
            if (!Voting(s)) return;
            var first = !s.Has(Doubted + id);
            var easy = Danger.Of(s, Foes(s, id)) == Danger.Grade.Easy;
            // Da solo Fosco dice sì solo se è facile, o se è la seconda volta che ne parlano.
            if (s.Has(NotYet) || !s.Has(Yes) && !easy && !Again(s)) s.Remember(Against + F);
            // I compagni si tirano indietro una volta sola: poi mantengono la parola.
            if (first && id != Relic.Name && s.KitOf(O).coins < Poor && (Find(id)?.Pay ?? 1) <= 1) s.Remember(Against + O);
            if (first && s.WithNello && s.nello < 0 && !easy) s.Remember(Against + N);
            if (s.Has(Against + O) || s.Has(Against + N)) s.Remember(Doubted + id);
            if (Agreed(s)) s.errand = id;
            else
            {
                s.postponed.RemoveAll(p => p.id == id);
                s.postponed.Add(new Postponed { id = id, day = s.day });
            }
        }

        /// <summary>Stamattina si vota prima di tutto una missione con un filo.</summary>
        internal static bool Voting(PhaseOneState s) => !s.InWorld && s.asked.Length > 0;

        private static bool Agreed(PhaseOneState s) => !s.facts.Any(f => f.StartsWith(Against, StringComparison.Ordinal));

        /// <summary>Come va il voto. Il giocatore ha già detto la sua la sera.</summary>
        internal static IEnumerable<Line> Vote(PhaseOneState s)
        {
            var all = s.WithNello ? 3 : 2;
            var no = s.facts.Count(f => f.StartsWith(Against, StringComparison.Ordinal));
            yield return new Line(Tale, $"La mattina, davanti alla bacheca, prima di tutto si vota «{Title(s.asked)}». {(all == 3 ? "Serve il sì di tutti e tre." : "Serve il sì di tutti e due.")}");
            yield return s.Has(Against + O) ? new Line(O, "Io dico no. Ho contato le monete, e ho finito subito. Prima un lavoro che paga.") : new Line(O, "Io dico sì. L’ho proposto io.");
            if (s.WithNello) yield return s.Has(Against + N) ? new Line(N, "Io no. Scusate. Con Fosco davanti non mi sento ancora sicuro. Nemmeno dietro.") : new Line(N, "Sì. Ho già piegato le bende.");
            yield return s.Has(Yes) ? new Line(F, "Sì. L’ho detto io. Più o meno.") : s.Has(NotYet) ? new Line(F, "No. Non siamo pronti. Non chiedetemi chi l’ha detto.")
                : s.Has(Against + F) ? new Line(F, "Io dico no. Stavolta è proprio farina mia.") : new Line(F, "Sì. Mi sono sentito dirlo, e non mi sono fermato.");
            if (no == 0)
            {
                yield return new Line(O, all == 3 ? "Tre su tre. Prendete le vostre cose." : "Due su due. Prendi le tue cose.");
                yield return new Line(Tale, s.asked == Relic.Name ? "Ottavia stacca il foglio con la testa di toro. Il chiodo resta lì." : $"Staccano il foglio «{Title(s.asked)}».");
                yield break;
            }
            yield return new Line(O, no == all ? "Tutti contrari. Almeno siamo d’accordo." : "Non siamo tutti d’accordo, quindi non si va. Ne riparliamo tra qualche giorno.");
        }
    }
}
