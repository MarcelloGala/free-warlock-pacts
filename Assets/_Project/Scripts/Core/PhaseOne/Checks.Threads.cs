using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le prove delle cinque missioni con un filo, quelle scritte a mano. Le tracce: se riesce il consiglio della patrona serve davvero (e chi ha capito qualcosa ha
    /// vantaggio al bivio), se va benissimo arrivano anche alle spalle di chi si mette in mezzo, e lo scontro è più corto; se fallisce è come se non avesse detto niente. Il bivio: fallito di poco si combatte
    /// anche dove si poteva parlare, contro gente più pronta, e chi vince rimedia; fallito di tanto, o perdendo lo scontro, la missione è riuscita a metà. Il filo si prende
    /// comunque, perché senza fili il gioco non va avanti: cambia quanto si impara, e la patrona non guadagna Potere. Quello che impone lei con il Potere riesce sempre.
    /// </summary>
    internal static class ThreadChecks
    {
        private const string F = Cast.Fosco, O = Cast.Ottavia, Tale = "";
        /// <summary>La prima missione è la più facile.</summary>
        private const int First = 2;
        /// <summary>La vita dei nemici quando gli arrivano alle spalle, e quando il bivio è andato male.</summary>
        private const float Behind = 0.9f, Alert = 1.1f;

        private sealed class Sheet
        {
            /// <summary>Un'abilità per ogni modo di seguire le tracce, e una per ogni finale.</summary>
            public Skill[] Traces, Endings;
            /// <summary>Come va male ogni modo di seguire le tracce.</summary>
            public Line[][] Missed;
            /// <summary>Il bivio andato male, e cosa se ne dice tornando.</summary>
            public string Slip, Shame;
        }

        private static readonly Dictionary<string, Sheet> Sheets = new Dictionary<string, Sheet>
        {
            [Dagna.MillThread] = new Sheet
            {
                Traces = new[] { Skill.Persuasione, Skill.Furtivita, Skill.Percezione }, Endings = new[] { Skill.Persuasione, Skill.Intuizione, Skill.Inganno },
                Missed = new[]
                {
                    new[] { new Line(Tale, "Fosco chiama. Esce un verso a metà tra un nome e un colpo di tosse."), new Line(O, "Se mi chiami così non rispondo nemmeno io."), new Line(Tale, "I lupi invece rispondono.") },
                    new[] { new Line(Tale, "Fosco cammina così piano che perde l’equilibrio. Cade su un cespuglio, e nel cespuglio c’era una lepre."), new Line(O, "La lepre l’ha presa meglio di te.") },
                    new[] { new Line(F, "Dopo di te. Per cavalleria."), new Line(Tale, "Ottavia va avanti, guarda, e torna indietro."), new Line(O, "Alberi."), new Line(F, "Solo alberi?"), new Line(O, "Tanti.") }
                },
                Slip = "Detta così non convince nessuno, nemmeno chi l’ha detta. Dagna annuisce lo stesso, come si annuisce a un cane che parla.",
                Shame = "Fosco racconta tutto nell’ordine sbagliato, e due volte la parte sbagliata. Il mugnaio ringrazia, ma guarda Ottavia."
            },
            [Beast.PoacherThread] = new Sheet
            {
                Traces = new[] { Skill.Indagare, Skill.AddestrareAnimali, Skill.Atletica }, Endings = new[] { Skill.Atletica, Skill.Medicina, Skill.Sopravvivenza },
                Missed = new[]
                {
                    new[] { new Line(F, "È mezza freccia. L’altra metà non c’è."), new Line(O, "Questo lo vedevo anch’io."), new Line(Tale, "Sull’asta c’era un segno. Adesso c’è il pollice di Fosco, che era sporco di fango.") },
                    new[] { new Line(F, "Nello, vai avanti tu. Piano."), new Line(Tale, "Nello va avanti piano. Poi vede una pecora, e la saluta."), new Line(Tale, "Dalla tana arriva un ringhio lungo, di quelli che non aspettano risposta.") },
                    new[] { new Line(F, "Io vado lassù. Per la vista."), new Line(Tale, "Sale fino a metà. L’altra metà la fa scendendo, tutta insieme."), new Line(O, "Vieni qui dietro, che da basso ci muori uguale.") }
                },
                Slip = "Qualcuno trattiene il fiato, qualcuno fa un passo di troppo, e l’orsa sceglie proprio quel momento per guardarli.",
                Shame = "In piazza la raccontano già in un altro modo, e in quel modo Fosco inciampa."
            },
            [StolenCart.Name] = new Sheet
            {
                Traces = new[] { Skill.Furtivita, Skill.Indagare, Skill.Intimidire }, Endings = new[] { Skill.Persuasione, Skill.Inganno, Skill.Intimidire },
                Missed = new[]
                {
                    new[] { new Line(F, "Andiamo piano."), new Line(Tale, "Vanno così piano che il solco finisce, ne comincia un altro, e nessuno se ne accorge."), new Line(O, "Questo è il nostro. Stiamo seguendo noi.") },
                    new[] { new Line(Tale, "Sotto il sedile c’è un’altra tavola, e sotto la tavola una vespa."), new Line(F, "Non c’è niente. C’era una vespa. Adesso è nella mia manica.") },
                    new[] { new Line(F, "C’è nessuno? Siamo... quanti siamo?"), new Line(O, "Pochi, se continui così."), new Line(Tale, "Nel folto non si muove niente. Fosco dice che è un buon segno. Non dice per chi.") }
                },
                Slip = "Il piano era semplice. Poi Fosco lo spiega, e diventa il piano di Fosco.",
                Shame = "La carovaniera ha già sentito una versione diversa, e in quella Fosco fa una figura peggiore."
            },
            [ShrineLights.Name] = new Sheet
            {
                Traces = new[] { Skill.Persuasione, Skill.Furtivita, Skill.Religione }, Endings = new[] { Skill.Medicina, Skill.Intimidire, Skill.Inganno },
                Missed = new[]
                {
                    new[] { new Line(F, "Metto qui il mio formaggio. Era un buon formaggio."), new Line(Tale, "Arriva un topo. Lo guarda, lo prende, e non dice niente a nessuno.") },
                    new[] { new Line(F, "Spegniamo. Conosco la strada."), new Line(Tale, "Conosce anche la colonna, adesso. Con la fronte."), new Line(O, "Riaccendi.") },
                    new[] { new Line(F, "Nello, di’ una delle tue. Una lunga."), new Line(Tale, "A metà della preghiera Nello si dimentica una parola, e ricomincia da capo. Tre volte."), new Line(O, "Se era uno spettro, adesso dorme.") }
                },
                Slip = "Una panca di pietra cade senza che nessuno la tocchi. Il rumore rotola giù per la collina, e si prende tutto il tempo che gli serve.",
                Shame = "L’erborista guarda i loro stivali, poi il pavimento pulito, poi di nuovo gli stivali. Il grazie arriva, ma corto."
            },
            [MissingBoy.Name] = new Sheet
            {
                Traces = new[] { Skill.Inganno, Skill.Intuizione, Skill.Furtivita }, Endings = new[] { Skill.Persuasione, Skill.Intimidire, Skill.RapiditaDiMano },
                Missed = new[]
                {
                    new[] { new Line(F, "Il mantice non si... tira! Cioè, tiralo!"), new Line(Tale, "Dalla tana, una voce: «Il fabbro non ha mai sbagliato una parolaccia in vita sua». Poi più niente.") },
                    new[] { new Line(F, "Quanti soldi abbiamo, tutti insieme?"), new Line(O, "Abbastanza."), new Line(F, "Abbastanza per cosa?"), new Line(O, "Per non parlarne ad alta voce in cima a una montagna.") },
                    new[] { new Line(F, "Stiamo bassi. È la mia altezza preferita."), new Line(Tale, "Il masso che ha scelto è grande la metà di lui. Una pecora si mette a guardare fisso il pezzo che avanza.") }
                },
                Slip = "Il ragazzo capisce una cosa, Ottavia un’altra, e Fosco nessuna delle due. Ci vuole un po’ per rimettere insieme tutti e tre.",
                Shame = "Il fabbro ha sentito com’è andata lassù. L’ha sentito da tre persone, e nessuna delle tre parlava bene di Fosco."
            }
        };

        private static string Key(string id, string what) => id + "/" + what;
        private static Check Find(PhaseOneState s, string id, string what) => s.checks.Find(c => c.what == Key(id, what));
        private static int Target(PhaseOneState s, string id) => Checks.Level(s.level) - (id == Dagna.MillThread ? First : 0);
        /// <summary>Hanno seguito bene le tracce, o qualcuno ha addosso qualcosa che capisce per lui.</summary>
        private static bool Wise(PhaseOneState s, string id) => Find(s, id, Checks.Traces) is { Passed: true } || Keepsakes.Carries(s, Items.Insight);

        // ---------------------------------------------------------------- i tiri

        /// <summary>Hanno scelto come seguire le tracce: se va male, quello che si guadagnava non c'è.</summary>
        internal static void Track(PhaseOneState s, string id, int way, string fact)
        {
            if (!Sheets.TryGetValue(id, out var sheet) || Find(s, id, Checks.Traces) != null) return;
            var c = Checks.Roll(s, s.checks, Key(id, Checks.Traces), sheet.Traces[way], Target(s, id), false);
            if (!c.Passed && !string.IsNullOrEmpty(fact)) s.facts.Remove(fact);
        }

        /// <summary>Il finale è deciso: se non l'ha imposto la patrona, bisogna riuscirci.</summary>
        internal static void Turn(PhaseOneState s, string id, int end, bool forced)
        {
            if (forced || !Sheets.TryGetValue(id, out var sheet) || Find(s, id, Checks.Turning) != null) return;
            Checks.Roll(s, s.checks, Key(id, Checks.Turning), sheet.Endings[end], Target(s, id), Wise(s, id));
        }

        // ---------------------------------------------------------------- cosa ne viene

        /// <summary>Il bivio è andato male: quello che si poteva risolvere a parole si combatte.</summary>
        internal static bool Botched(PhaseOneState s, string id) => Find(s, id, Checks.Turning) is { Passed: false };

        /// <summary>La missione è riuscita a metà.</summary>
        /// <param name="lost">Hanno perso lo scontro, o non ce n'è stato uno per rimediare.</param>
        internal static bool Failed(PhaseOneState s, string id, bool lost) => Find(s, id, Checks.Turning) is { Passed: false } c && (lost || c.Margin <= -Checks.Wide);

        /// <summary>I nemici sono più o meno pronti, secondo com'è andata.</summary>
        internal static void Match(PhaseOneState s, string id, List<Fighter> all)
        {
            var by = (Find(s, id, Checks.Traces) is { } c && c.Margin >= Checks.Wide ? Behind : 1) * (Botched(s, id) ? Alert : 1);
            if (by == 1) return;
            foreach (var f in all.Where(f => !f.mine)) (f.maxHp, f.hp) = ((int)System.Math.Ceiling(f.maxHp * by), (int)System.Math.Ceiling(f.hp * by));
        }

        /// <summary>Quello che si guadagna alla fine: intero, o la metà e senza Potere.</summary>
        internal static void Pay(PhaseOneState s, int power, int xp, bool failed)
        {
            if (!failed) s.power += power;
            s.Learn(failed ? xp / 2 : xp);
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>«Sussurro · Furtività, 65%».</summary>
        internal static string Sniff(PhaseOneState s, string id, int way, string kind = "Sussurro") => Odds(s, id, kind, Sheets[id].Traces[way], false);
        internal static string Try(PhaseOneState s, string id, int end, string kind) => Odds(s, id, kind, Sheets[id].Endings[end], Wise(s, id));
        private static string Odds(PhaseOneState s, string id, string kind, Skill skill, bool edge) => $"{kind} · {Checks.Name(skill)}, {Checks.Chance(s, Target(s, id), skill, edge)}%";

        /// <summary>Com'è andata con le tracce, dopo aver scelto.</summary>
        internal static Line[] After(PhaseOneState s, string id, int way, params Line[] well)
        {
            if (!(Find(s, id, Checks.Traces) is { } c)) return well;
            var l = new List<Line> { Checks.Told(c) };
            l.AddRange(c.Passed ? well : Sheets[id].Missed[way]);
            if (c.Margin >= Checks.Wide) l.Add(new Line(Tale, "Guardando bene trovano anche un sentiero che gira dietro. Se qualcuno li aspetta, li aspetta dalla parte sbagliata."));
            return l.ToArray();
        }

        /// <summary>Quello che si dicono al bivio, e poi com'è andata.</summary>
        internal static Line[] Turned(PhaseOneState s, string id, Line[] vote)
        {
            if (vote.Length == 0 || !(Find(s, id, Checks.Turning) is { } c)) return vote;
            var l = vote.Append(Checks.Told(c)).ToList();
            if (!c.Passed) l.Add(new Line(Tale, Sheets[id].Slip));
            return l.ToArray();
        }

        /// <summary>Cosa si aggiunge al ritorno, se è riuscita a metà; null se no.</summary>
        internal static Line Shame(string id, bool failed) => failed ? new Line(Tale, Sheets[id].Shame) : null;

        /// <summary>Le prove di questa missione, per il diario.</summary>
        internal static IEnumerable<string> Told(PhaseOneState s, string id) => s.checks.Where(c => c.what.StartsWith(id + "/", System.StringComparison.Ordinal)).Select(Checks.Short);
    }
}
