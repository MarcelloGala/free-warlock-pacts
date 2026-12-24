using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il primo sogno e la colazione dopo. Chiedere e consolare è gratis, spaventare costa 1 Potere, mentire 2.
    /// Gli effetti non si mostrano nel sogno: si vedono la mattina, da come si comporta e da cosa vota.
    /// </summary>
    public static class Dreams
    {
        public const string Gentle = "dolce", Fear = "paura", Lie = "bugia";
        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, Tale = "";

        /// <summary>Cosa sta sognando quando entri: dipende da com'è andata finora.</summary>
        private static Line[] Vision(PhaseOneState s)
        {
            if (s.deaths > 0)
                return new[]
                {
                    new Line(Tale, "Fosco sogna il bozzolo. È chiuso, e dentro c’è qualcuno che dorme."), new Line(Tale, "Bussa. Da dentro risponde la sua voce."),
                    new Line(F, "Quello sono io. Allora io chi sono?")
                };
            if (s.town.Happened("cane"))
                return new[]
                {
                    new Line(Tale, "Fosco sogna un cane che annusa una sedia vuota."), new Line(Tale, "Sulla sedia c’è lui. Il cane continua a cercare."),
                    new Line(F, "Sono qui. Sono proprio qui.")
                };
            if (s.town.Happened("gia-visto"))
                return new[]
                {
                    new Line(Tale, "Fosco sogna una taverna piena. Tutti brindano a un uomo con la sua faccia."), new Line(Tale, "Alza il bicchiere anche lui. Nessuno lo guarda."),
                    new Line(F, "Che bel mantello che ha. Vorrei essere lui.")
                };
            return new[]
            {
                new Line(Tale, "Fosco sogna un bosco. Ogni albero lo chiama per nome."), new Line(Tale, "Il nome è sempre lo stesso, ed è sbagliato."),
                new Line(F, "Non sono io quello. Vi state confondendo.")
            };
        }

        public static List<Line> Night(PhaseOneState s) => Dialogues.Chain(s, Vision(s), new[]
        {
            new Line(Tale, "Parlargli è gratis. Spaventarlo costa 1 Potere, mentirgli 2. Cosa hai ottenuto lo vedi domattina."),
            new Line(M, "Eccoti, piccolo mio. Dormi così bene che mi dispiace doverti tenere qui."),
            new Line(F, "Di nuovo tu. Speravo fosse la zuppa.",
                new Choice
                {
                    Text = "«Di cosa hai paura, stanotte?»", Kind = "Chiedi", Devotion = 1, Note = "Gli hai chiesto di cosa ha paura",
                    Then = s.deaths > 0
                        ? new[]
                        {
                            new Line(F, "Di essere morto. E che nessuno me lo dica per educazione."), new Line(M, "Sei più sveglio di quello di prima, tesoro. Lui non se n’è mai accorto."),
                            new Line(F, "Quello di prima?")
                        }
                        : new[]
                        {
                            new Line(F, "Che la gente si ricordi di me. O che non si ricordi. Non so quale sia peggio."), new Line(M, "Io mi ricordo di te, caro. Di ogni pezzo."),
                            new Line(F, "Pezzo?")
                        }
                },
                new Choice
                {
                    Text = "«Qui non ti tocca nessuno. A parte me.»", Kind = "Consola", Devotion = 1, Note = "Lo hai consolato",
                    Then = new[] { new Line(F, "Non so perché, ma un po’ mi tranquillizza."), new Line(F, "Un po’. Poi ci penso.") }
                },
                new Choice
                {
                    Text = "«Svegliati tardi domani, e non ti svegli più.»", Kind = "Spaventa", Cost = 1, Devotion = -2, Upset = true, Note = "Lo hai spaventato",
                    Then = new[] { new Line(Tale, "La tela trema. Fosco conta le zampe nel buio. Sono troppe."), new Line(F, "Mi alzo presto. Mi alzo adesso, se vuoi.") }
                })
        }, new[]
        {
            new Line(F, s.deaths > 0 ? "Ottavia mi guarda come si guarda una scala rotta." : "Ottavia russa nella stanza accanto. Combatte anche quando dorme.",
                new Choice
                {
                    Text = "«Raccontami di lei. Abbiamo tutta la notte.»", Kind = "Chiedi", Devotion = 1, Note = "Lo hai ascoltato parlare di Ottavia",
                    Then = new[]
                    {
                        new Line(F, s.bond > 0 ? "Mi ha dato metà del suo pane. Poi ha detto che era vecchio. Era fresco." : "Non si fida. E ha ragione, neanch’io mi fiderei di me."),
                        new Line(F, "Però è rimasta."), new Line(M, "Che cara. Teniamola, finché serve.")
                    }
                },
                new Choice
                {
                    Text = "«Tienitela stretta. Mi servi in compagnia, non in una fossa.»", Kind = "Consola", Bond = 1, Note = "Gli hai detto di tenersi stretta Ottavia",
                    Then = new[] { new Line(F, "Potrei offrirle la colazione."), new Line(F, "Potrei farmela prestare e poi offrirgliela.") }
                },
                new Choice
                {
                    Text = "«Povero caro. Lei ride di te, quando dormi.»", Kind = "Menti", Cost = 2, Bond = -2, Note = "Gli hai mentito su Ottavia",
                    Then = new[] { new Line(F, "Ride?"), new Line(Tale, "Non è vero. Lo sai solo tu."), new Line(F, "Io le avevo tenuto da parte la zuppa.") }
                })
        }, new[]
        {
            new Line(F, "Domani si vota. C’è un bosco dove la gente scompare, e c’è un carro di pentole."),
            new Line(F, "Io un’idea ce l’avrei.",
                new Choice
                {
                    Text = "«Vota quello che vuoi, caro.»", Kind = "Lascialo scegliere", Devotion = 1, Note = "Lo hai lasciato scegliere",
                    Then = new[] { new Line(F, "Davvero?"), new Line(M, "Davvero. Mi piace guardarti sbagliare da solo.") }
                },
                new Choice
                {
                    Text = "«C’è una ragazza sola, al buio. Tu sai com’è svegliarsi così.»", Kind = "Con dolcezza", Forest = Gentle, Note = "Gli hai chiesto con dolcezza di cercare Dagna",
                    Then = new[] { new Line(Tale, "Fosco guarda il bozzolo, in fondo al sogno. Ci mette un po’."), new Line(F, "Quando mi sono svegliato c’eri almeno tu.") }
                },
                new Choice
                {
                    Text = "«Il bosco, piccolo mio. O quelle gambe me le riprendo.»", Kind = "Spaventa", Cost = 1, Devotion = -2, Upset = true, Forest = Fear,
                    Note = "Lo hai minacciato per mandarlo nel bosco",
                    Then = new[]
                    {
                        new Line(Tale, "Fosco abbassa gli occhi. Le gambe ci sono ancora. Per ora."), new Line(F, "Il bosco. Mi piacciono i boschi. Mi sono sempre piaciuti.")
                    }
                },
                new Choice
                {
                    Text = "«Ho visto il carro, stanotte. Bruciava, e tu eri sotto.»", Kind = "Menti", Cost = 2, Forest = Lie, Note = "Gli hai mentito sul carro",
                    Then = new[]
                    {
                        new Line(F, "Sotto il carro?"), new Line(M, "Tra le pentole, tesoro. Facevi un rumore bellissimo."),
                        new Line(Tale, "Non hai visto niente. Lui domani guarderà il carro e farà un passo indietro.")
                    }
                })
        }, new[] { new Line(M, "Adesso svegliati, tesoro. Finché te lo permetto.") });

        /// <summary>Fosco vota il bosco? Con dolcezza solo se si fida di te; la paura e le bugie funzionano sempre.</summary>
        public static bool VotesForest(PhaseOneState s) => s.forest == Fear || s.forest == Lie || s.forest == Gentle && s.devotion >= 1;

        /// <summary>La colazione: come si sveglia, come tratta Ottavia, come vota.</summary>
        public static List<Line> Breakfast(PhaseOneState s)
        {
            var l = new List<Line>();
            void Add(params Line[] lines) => l.AddRange(lines);
            if (s.upset)
                Add(new Line(Tale, "Fosco è sveglio da prima del gallo. Il gallo lo guarda con rispetto."), new Line(O, "Hai una faccia. Chi ti ha picchiato?"), new Line(F, "Nessuno. Ho dormito."));
            else if (s.devotion >= 2)
                Add(new Line(Tale, "Fosco scende le scale fischiettando. Si ferma quando si accorge che la canzone non la conosce."), new Line(O, "Sei di buonumore. Mi preoccupa."));
            else
                Add(new Line(Tale, "Fosco scende le scale contando i gradini, come se dovesse mancarne uno."), new Line(O, "Dormito?"), new Line(F, "Direi di sì. Ero presente."));

            if (s.nightBond < 0)
                Add(new Line(Tale, "Fosco si siede un posto più in là del solito. La zuppa la mangia tutta lui."), new Line(O, "Ho fatto qualcosa?"),
                    new Line(F, "Non lo so. Hai riso, stanotte?"), new Line(O, "Io non rido mai."));
            else if (s.nightBond > 0)
                Add(new Line(F, "Ti ho preso la colazione."), new Line(O, "È il mio piatto. Me l’hai preso dal tavolo."), new Line(F, "Ma te l’ho portato."),
                    new Line(Tale, "Ottavia quasi sorride. Dura poco."));

            Add(new Line(O, "Votiamo. Io dico il bosco."));
            var forest = VotesForest(s);
            if (s.forest == Fear)
                Add(new Line(F, "Il bosco. Subito. Ho ancora le gambe, usiamole."), new Line(O, "Ieri volevi le pentole."), new Line(F, "Ieri ero giovane."));
            else if (s.forest == Lie)
                Add(new Line(F, "Il bosco. Quel carro non mi piace. Troppo infiammabile."), new Line(O, "Sono pentole."), new Line(F, "È così che cominciano."));
            else if (forest)
                Add(new Line(F, "Il bosco. C’è una ragazza là fuori, e nessuno dovrebbe svegliarsi da solo."), new Line(O, "Questa non me l’aspettavo da te."), new Line(F, "Nemmeno io."));
            else if (s.forest == Gentle)
                Add(new Line(F, "Ci ho pensato tutta la notte. Il bosco è la cosa giusta."), new Line(F, "Le pentole."), new Line(O, "Hai appena detto..."), new Line(F, "So cosa ho detto."));
            else
                Add(new Line(F, "Le pentole."), new Line(O, "C’è una ragazza scomparsa."), new Line(F, "E mi dispiace moltissimo. Le pentole."));

            if (forest) Add(new Line(Tale, "Due voti su due. Escono dalla locanda che il sole è appena sopra i tetti."));
            else
                Add(new Line(O, "Uno a uno. Moneta: testa il bosco, croce le pentole."), new Line(Tale, "La moneta gira, cade sul tavolo e resta in piedi. Un filo sottile la tiene ferma."),
                    new Line(Tale, "Lo vedi solo tu. Da che parte la fai cadere?",
                        new Choice
                        {
                            Text = "Falla cadere su testa: il bosco.", Note = "Hai fatto cadere la moneta sul bosco",
                            Then = new[] { new Line(O, "Testa. Il bosco."), new Line(F, "Era in piedi. L’hai vista anche tu, che era in piedi."), new Line(O, "Io ho visto testa.") }
                        },
                        new Choice
                        {
                            Text = "Falla cadere su croce: le pentole.", Fact = Dagna.Late, Note = "Hai fatto cadere la moneta sulle pentole, e Dagna ha aspettato un giorno",
                            Then = new[] { new Line(F, "Croce! Le pentole!"), new Line(O, "Un giorno solo. Domani il bosco, senza monete."), new Line(F, "Domani è lontanissimo.") }
                        }));
            return Dialogues.Chain(s, l.ToArray());
        }
    }
}
