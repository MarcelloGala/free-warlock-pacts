using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un lavoro leggero del secondo gruppo.</summary>
    public sealed class BandJob
    {
        /// <summary>Com'è chiamato in una frase, com'è andato, e il luogo dove si vede.</summary>
        public string Title, Done, Place;
        /// <summary>Cosa trovano arrivando, e cosa ne dice il compagno.</summary>
        public string Scene, Mate;
        /// <summary>L'abilità che serve per non dover combattere, e com'è quando va benissimo o malissimo.</summary>
        public Skill Skill;
        public string Smooth, Slip;
        public Arena Arena;
        public Func<List<Fighter>> Foes;
        public Spot[] At;
    }

    /// <summary>Com'è un warlock dopo Fosco quando lavora: cosa porta, cosa impara, come parla.</summary>
    public sealed class BandVoice
    {
        public bool Female;
        public string[] Wears;
        public Body Body;
        public string Branch;
        /// <summary>Le magie, nell'ordine in cui le impara.</summary>
        public Act[] Learns;
        public string[] Evenings, Asks, Opening, Ending, Dreams, Speaks;
        public string Liked, Hated, Plain, Begs, Obeys, Thanks, Alone;
    }

    /// <summary>I lavori e le parole del secondo gruppo. Le regole sono in <see cref="Bands"/>.</summary>
    public static class BandTales
    {
        private const string M = Cast.Tessitrice, Tale = "";

        private static readonly Spot[] Four = { new Spot(3.2f, 0.4f), new Spot(5.2f, -1.2f), new Spot(7.2f, 1.2f), new Spot(7.6f, -2.6f) };
        /// <summary>Nel bosco la veranda comincia più vicino: i nemici stanno sull'erba.</summary>
        private static readonly Spot[] Grass = { new Spot(4, 0.6f), new Spot(5.4f, 3.2f), new Spot(7.6f, 0.2f), new Spot(7.5f, 3.6f) };

        public static readonly BandJob[] Jobs =
        {
            new BandJob
            {
                Skill = Skill.AddestrareAnimali, Smooth = "Lasciano fuori una coscia di montone, e i lupi escono in fila. L’ultimo chiude la porta.", Slip = "La porta si chiude da dentro. Poi si sente il catenaccio. Nessuno sapeva che i lupi lo sapessero usare.",
                Title = "lupi in una capanna", Place = "bosco", Arena = Arena.Woods, At = Grass, Done = "Nella capanna adesso ci dormono di nuovo delle persone",
                Scene = "La capanna del boscaiolo è aperta. Dentro ci sono i lupi, e hanno apparecchiato.", Mate = "Il boscaiolo ha detto tre lupi. Non ha detto che si erano sistemati.",
                Foes = () => new List<Fighter> { Bestiary.Wolf("lupo1", "Lupo di casa", 12), Bestiary.Wolf("lupo2", "Lupa di casa", 12, "lupa"), Bestiary.Wolf("lupo3", "Lupo ospite", 9) }
            },
            new BandJob
            {
                Skill = Skill.Persuasione, Smooth = "L’esattore rilegge il cartello ad alta voce, si ferma al secondo errore, e si vergogna. Il tavolino se lo riportano a casa.", Slip = "Finisce che pagano loro. Anche il ritorno. Il resto non c’è.",
                Title = "un pedaggio che ieri non c’era", Place = "strada", Arena = Arena.Road, At = Four, Done = "La strada è di nuovo gratis, e nessuno ha ringraziato",
                Scene = "In mezzo alla strada c’è un tavolino, con sopra una cassetta e un cartello: «Pedaggio». La vernice è fresca.", Mate = "Il cartello ha due errori. Però il prezzo è chiarissimo.",
                Foes = () => new List<Fighter> { Bestiary.Bandit("bandito1", "Esattore del tavolino", 14), Bestiary.Bandit("bandito2", "Vice esattrice", 14, "bandita"), Bestiary.Archer("arciere1", "Ufficio reclami", 10) }
            },
            new BandJob
            {
                Skill = Skill.Inganno, Smooth = "Basta chiedere chi dei tre guida meglio. Vanno a farselo dire da qualcuno di imparziale, e il carro resta lì.", Slip = "I goblin smettono di litigare, salgono tutti e tre, e il carro parte. Guida quello che stava sotto.",
                Title = "goblin con un carro non loro", Place = "strada", Arena = Arena.Road, At = Four, Done = "Il carro è tornato al padrone, meno la frutta",
                Scene = "Il carro rubato è di traverso sulla strada. I goblin stanno litigando su chi guida.", Mate = "Se aspettiamo un altro po’ si battono da soli.",
                Foes = () => new List<Fighter> { Bestiary.Goblin("goblin1", "Goblin cocchiere", 12), Bestiary.Goblin("goblin2", "Goblin che voleva guidare", 12, "goblin-elmo"), Bestiary.Goblin("goblin3", "Goblin sotto il carro", 9, "goblin-storto") }
            },
            new BandJob
            {
                Skill = Skill.Religione, Smooth = "Dicono la formula giusta, quella lunga. Gli inquilini si guardano e tornano a sdraiarsi. Uno chiede scusa per il rumore.", Slip = "Da sotto la porta della cripta esce un foglio. È una disdetta, ed è intestata a loro.",
                Title = "rumori in una cripta affittata", Place = "cripta", Arena = Arena.Crypt, At = Four, Done = "La cripta è di nuovo silenziosa, e l’affitto è salito",
                Scene = "Il proprietario ha affittato la cripta come cantina. Gli inquilini di prima non hanno mai dato disdetta.", Mate = "Bussiamo? No, dico davvero. Mi sembra educato.",
                Foes = () => new List<Fighter> { Bestiary.Skeleton("scheletro1", "Inquilino", 12), Bestiary.Skeleton("scheletro2", "Inquilino del piano di sotto", 12), Bestiary.Skeleton("scheletro3", "Amministratore", 10) }
            },
            new BandJob
            {
                Skill = Skill.AddestrareAnimali, Smooth = "Un fischio solo, quello giusto. I lupi si siedono, restituiscono il cappello, e se ne vanno senza correre.", Slip = "Il gregge si sposta in un altro pascolo, con il pastore nel mezzo. Lui saluta con la mano.",
                Title = "un gregge che fa la guardia al pastore", Place = "pascoli", Arena = Arena.Pastures, At = Four, Done = "Il pastore è libero. Le pecore non si sono scusate",
                Scene = "Il pastore è seduto su un sasso e non può alzarsi. Attorno ha i lupi, e i lupi hanno il fischietto.", Mate = "Uno di loro ha il cappello del pastore. Gli sta bene.",
                Foes = () => new List<Fighter> { Bestiary.Wolf("lupo1", "Lupo col cappello", 14), Bestiary.Wolf("lupo2", "Lupa col fischietto", 11, "lupa"), Bestiary.Wolf("lupo3", "Lupo apprendista", 8) }
            },
            new BandJob
            {
                Skill = Skill.Intimidire, Smooth = "Gliela leggono loro, la ricevuta, piano, indicando le parole. Alla terza riga i tre si ricordano di un altro impegno.", Slip = "I tre prendono i soldi, e anche la ricevuta. Dicono che è per i loro archivi.",
                Title = "debiti riscossi due volte", Place = "strada", Arena = Arena.Road, At = Four, Done = "I debiti adesso si pagano una volta sola, come fanno tutti",
                Scene = "Tre uomini aspettano il mercante sulla via di casa. Lui ha già pagato ieri, e ha la ricevuta. Loro hanno i bastoni.", Mate = "La ricevuta è in regola. Peccato che nessuno di loro sappia leggere.",
                Foes = () => new List<Fighter> { Bestiary.Thug("bandito1", "Uomo dei conti", 14, "sgherro"), Bestiary.Thug("bandito2", "Uomo degli arrotondamenti", 13, "sgherro-2"), Bestiary.Archer("arciere1", "Quello degli interessi", 9, "balestriera") }
            }
        };

        private static readonly Training[] Light = { Training.Semplici, Training.Leggere };

        private static Body Of(int might, int aim, int dex, params Training[] more) => new Body { Might = might, Aim = aim, Dex = dex, Initiative = dex, Knows = Light.Concat(more).ToArray(), Pacted = true };

        private static readonly Dictionary<string, BandVoice> Voices = new Dictionary<string, BandVoice>
        {
            [Candidates.Isotta] = new BandVoice
            {
                Female = true, Wears = new[] { "bastone", Items.Padded }, Body = Of(1, 2, 2), Branch = Spells.Nightmare,
                Learns = new[] { Act.Voce, Act.TreNodi, Act.NinnaNanna, Act.PassoSogno, Act.GuardaDietro, Act.StessoIncubo, Act.Doppi },
                Evenings = new[] { "Sta riscrivendo il regolamento della gilda. Non gliel’ha chiesto nessuno.", "Legge a tavola, e tiene il segno con il coltello." },
                Asks = new[] { "Ho contato le uscite, i nemici e gli errori. Vince il terzo. Hai qualcosa da aggiungere?", "In teoria so già come va a finire. In pratica vorrei un secondo parere." },
                Opening = new[] { "Prendete appunti. Per voi è l’ultima lezione.", "Comincio dall’introduzione." }, Ending = new[] { "Come volevasi dimostrare.", "Domande? No? Bene." },
                Dreams = new[] { "Isotta sogna un’aula. I banchi sono pieni di ragni attentissimi, e uno alza una zampa.", "Isotta sogna una lettera senza errori. La rilegge, e ogni volta ne trova uno." },
                Speaks = new[] { "Oggi ha funzionato tutto tranne le persone. Cosa vuoi da me, stanotte?", "Ho tenuto un registro di quello che mi chiedi. È già lungo." },
                Liked = "Grazie. Una risposta chiara vale tre magie, e pesa meno.", Hated = "Annotato. Trentadue.", Plain = "Non è quello che avevo chiesto, ma la forma era corretta.",
                Begs = "Sta scrivendo il tuo nome per terra, e controlla anche le doppie", Obeys = "Va bene. Metodo discutibile, risultato rapido.", Thanks = "Curioso. Si sente nelle ossa, come una nota a margine.", Alone = "Nessuna obiezione. Procedo."
            },
            [Candidates.Grumo] = new BandVoice
            {
                Wears = new[] { "martello", Items.Shield, Items.ChainShirt }, Body = Of(3, 1, 0, Training.Guerra, Training.Medie, Training.Scudi), Branch = Spells.Puppeteer,
                Learns = new[] { Act.FiloCheTira, Act.Bozzolo, Act.CambioPosto, Act.Marchio, Act.Strattone, Act.Teatrino, Act.InPosa },
                Evenings = new[] { "Lucida lo scudo dalla parte che non si vede.", "È sull’attenti accanto al camino. Dice che è più comodo." },
                Asks = new[] { "Sono pronto. Mi manca solo l’ordine. Di solito c’è un ordine.", "Padrona? Signora? Ragno? Come devo chiamarti quando ho bisogno di sapere cosa fare?" },
                Opening = new[] { "In guardia. Lo dico sempre. Non serve mai.", "Per... per qualcuno!" }, Ending = new[] { "Fatto. Posso stare comodo?", "Vittoria. Aspetto istruzioni." },
                Dreams = new[] { "Grumo sogna un plotone. Sono tutti lui, e aspettano tutti che parli qualcun altro.", "Grumo sogna una porta da sorvegliare. Non c’è la casa, solo la porta." },
                Speaks = new[] { "Rapporto della giornata: abbiamo vinto, credo. Ho fatto bene?", "Non riuscivo a dormire. Nessuno mi aveva detto di farlo." },
                Liked = "Sì. Così lo capisco. Grazie, signora.", Hated = "Mi dici belle cose. Quando comincia la parte in cui mi tradisci?", Plain = "Ricevuto. Credo.",
                Begs = "Ha chiesto il permesso di morire, e sta aspettando la risposta", Obeys = "Agli ordini. Finalmente.", Thanks = "È leggero. I miei padroni di prima mi davano cose pesanti.", Alone = "Nessun ordine. Allora faccio come l’altra volta, e speriamo."
            },
            [Candidates.Pepita] = new BandVoice
            {
                Female = true, Wears = new[] { "stocco", "cuoio-borchiato" }, Body = Of(0, 3, 3, Training.Guerra), Branch = Spells.Puppeteer,
                Learns = new[] { Act.Ronzio, Act.TreNodi, Act.CambioPosto, Act.OttoZampe, Act.NodoDoppio, Act.Teatrino, Act.InPosa },
                Evenings = new[] { "Racconta la battaglia di oggi. I nemici sono già diventati nove.", "Canta. La sala è mezza piena, e lei guarda l’altra metà." },
                Asks = new[] { "Il pubblico è scarso ma armato. Qualche suggerimento per l’entrata?", "Dimmi una frase a effetto. Io ci metto il resto." },
                Opening = new[] { "Signore e signori, prego, morite in fondo!", "Questa la dedico a chi ha pagato." }, Ending = new[] { "Grazie, grazie. Il cappello è da questa parte.", "E il bis lo facciamo un’altra volta." },
                Dreams = new[] { "Pepita sogna un teatro. In platea c’è una sola spettatrice, e applaude con otto zampe.", "Pepita sogna una canzone nuova. Le parole le conosce solo il soffitto." },
                Speaks = new[] { "Com’ero oggi? Sinceramente. Anzi no.", "Di là russano tutti. Tu almeno ascolti." },
                Liked = "Questa me la segno. La dico domani, come se fosse mia.", Hated = "Un’altra critica anonima. L’indirizzo però questa volta lo so.", Plain = "Tiepido. Ho avuto pubblici peggiori.",
                Begs = "Sta improvvisando un finale, e non le viene", Obeys = "Entrata a sorpresa! È un classico, funziona sempre.", Thanks = "Oh. È come quando si accendono le luci.", Alone = "Silenzio in sala. Allora vado a braccio."
            },
            [Candidates.Corvino] = new BandVoice
            {
                Wears = new[] { "spada-corta", "cuoio-borchiato" }, Body = Of(1, 3, 3, Training.Guerra), Branch = Spells.Widow,
                Learns = new[] { Act.MorsoAffamato, Act.Marchio, Act.MorsoVedova, Act.FiloVivo, Act.VelenoRitorno, Act.BacioAmaro, Act.LameSeta },
                Evenings = new[] { "È seduto con le spalle al muro. Ha cambiato tre tavoli per trovarne uno giusto.", "Controlla la serratura della sua stanza, poi quella degli altri." },
                Asks = new[] { "Posso entrare da dietro, o da davanti facendo finta che sia dietro. Preferenze?", "Di solito a questo punto scappo. Dimmi tu." },
                Opening = new[] { "Fate finta che non ci sia. È più veloce.", "Non è niente di personale. Per me non lo è mai." }, Ending = new[] { "Le tasche le guardo io.", "Nessuno sulla lista. Peccato." },
                Dreams = new[] { "Corvino sogna una porta con dodici serrature. Dietro c’è una sedia, e qualcuno gliel’ha scaldata.", "Corvino sogna la sua lista. I nomi cancellati si sono riscritti da soli." },
                Speaks = new[] { "Sei entrata senza bussare. Dovrei insegnarti io, e invece.", "Dormo con un occhio aperto. Quale dei tuoi stai usando tu?" },
                Liked = "Non so dove si mette una cosa così. In tasca non entra.", Hated = "Le minacce le ho già sentite tutte. Quelle belle le collezionava mia madre.", Plain = "Va bene. Come vuoi.",
                Begs = "Dice che ne è già uscito altre volte. Le altre volte però stava in piedi", Obeys = "Di corsa, allora. I coltelli sono d’accordo.", Thanks = "Non ho chiesto niente. Però grazie. Non dirlo in giro.", Alone = "Nessuna preferenza. Il solito, allora."
            }
        };

        public static BandVoice Voice(string who) => Voices[who];
        internal static bool Speaks(string who) => Voices.ContainsKey(who);

        /// <summary>Arrivati sul posto: cosa si vede, e il warlock si rivolge alla patrona. Se non dice niente fa da solo.</summary>
        public static List<Line> Asks(PactedState p, PhaseOneState guest)
        {
            var v = Voice(p.who);
            var job = Jobs[p.band.job];
            return Dialogues.Chain(guest, new[]
            {
                new Line(Tale, job.Scene), new Line(p.band.mates[p.band.nights % p.band.mates.Count].id, job.Mate),
                new Line(p.who, v.Asks[p.band.wins % v.Asks.Length],
                    new Choice { Text = "«Non aspettare. Comincia tu, e fai in fretta.»", Kind = "Ordina", Cost = 1, Devotion = -1, Then = new[] { new Line(p.who, v.Obeys) } },
                    new Choice { Text = "«Tieni, un filo in più. Solo per oggi.»", Kind = $"Aiuta · {Checks.Odds(p, job.Skill, true)}", Cost = 1, Devotion = 1, Then = Tried(p, guest, true, v.Thanks) },
                    new Choice { Text = "«Fai come sai, tesoro. Io guardo.»", Kind = $"Lascialo fare · {Checks.Odds(p, job.Skill, false)}", Then = Tried(p, guest, false, v.Alone) })
            });
        }

        /// <summary>Cosa risponde, e poi com'è andata la prova (vedi <see cref="Bands.Check"/>).</summary>
        private static Line[] Tried(PactedState p, PhaseOneState guest, bool helped, string answer)
        {
            var l = new List<Line> { new Line(p.who, answer) };
            var job = Jobs[p.band.job];
            if (!(Bands.Check(guest, helped) is { } c)) return l.ToArray();
            l.Add(Checks.Told(c));
            l.Add(new Line(Tale, Bands.Smooth(c) ? job.Smooth : Bands.Slipped(c) ? job.Slip : c.Passed ? "Arrivano dalla parte giusta, e gli altri se ne accorgono tardi." : "Li hanno visti arrivare da lontano. Qualcuno ha anche salutato."));
            return l.ToArray();
        }

        /// <summary>Il sogno di ogni notte: si parla, e il modo giusto lo avvicina. Qui il tempo è fermo.</summary>
        public static List<Line> Dream(PactedState p, PhaseOneState guest)
        {
            var v = Voice(p.who);
            var c = Candidates.Find(p.who);
            var n = p.band.nights;
            Choice Say(Rite.Manner how, string kind, string text, int cost) => new Choice
            {
                Text = text, Kind = kind, Cost = cost, Devotion = how == c.Likes ? 1 : how == c.Hates ? -1 : 0, Then = new[] { new Line(p.who, how == c.Likes ? v.Liked : how == c.Hates ? v.Hated : v.Plain) }
            };
            return Dialogues.Chain(guest, new[]
            {
                new Line(Tale, v.Dreams[n % v.Dreams.Length]),
                new Line(p.who, v.Speaks[n % v.Speaks.Length],
                    Say(Rite.Manner.Gentle, "Con dolcezza", n % 2 == 0 ? "«Sei stato un tesoro. Riposa.»".Replace("stato", v.Female ? "stata" : "stato") : "«Sono qui, piccolo mio. Dormi.»".Replace("piccolo mio", v.Female ? "piccola mia" : "piccolo mio"), 0),
                    Say(Rite.Manner.Fear, "Spaventa", n % 2 == 0 ? "«Ho visto dove hai sbagliato. Non farmelo rivedere.»" : "«Il filo è mio. Posso anche riavvolgerlo.»", 1),
                    Say(Rite.Manner.Truth, "Di’ la verità", n % 2 == 0 ? "«Mi servi vivo, e domani mi servi di nuovo.»".Replace("vivo", v.Female ? "viva" : "vivo") : "«Hai lavorato bene. Non abbastanza, ma bene.»", 0))
            }, new[] { new Line(M, "È quasi mattina, caro. La gilda apre presto.".Replace("caro", v.Female ? "cara" : "caro")) });
        }

        /// <summary>Cosa dice prima dello scontro, e dopo averlo vinto.</summary>
        public static (string opening, string ending) Words(PactedState p)
        {
            var v = Voice(p.who);
            return (v.Opening[p.band.wins % v.Opening.Length], v.Ending[p.band.wins % v.Ending.Length]);
        }
    }
}
