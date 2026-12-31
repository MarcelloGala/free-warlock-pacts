using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Un oggetto rimasto al gruppo dopo una missione: di chi era, come ha cambiato mano, e chi lo sa. Finché la storia è fresca la gente del suo
    /// paese lo riconosce; poi resta una cosa qualunque.
    /// </summary>
    [Serializable]
    public sealed class Keepsake
    {
        /// <summary>Preso e basta, avuto in dono, o portato via a qualcuno.</summary>
        public const int Found = 0, Gift = 1, Taken = 2;

        public string item = "", owner = "", how = "";
        /// <summary>Il luogo in cui è cominciata, il suo nome, e chi aveva chiesto aiuto.</summary>
        public string town = "", townName = "", giver = "";
        /// <summary>L'abitante di cui era, se è uno vero; -1 = nessuno.</summary>
        public int ownerId = -1;
        public int kind;
        /// <summary>Il giorno in cui l'hanno avuto, e l'ultimo in cui qualcuno se n'è ricordato.</summary>
        public int day, fresh;
        /// <summary>In paese l'hanno già riconosciuto; la storia non se la ricorda più nessuno.</summary>
        public bool seen, faded;
    }

    /// <summary>
    /// Gli oggetti delle missioni. Ogni verità del generatore ne ha uno: un indizio, che dice com'è andata prima di decidere, o la posta, cioè la
    /// cosa per cui si litiga. Il finale lo fa cambiare di mano, e a volte ne resta un ricordo al gruppo. Quelli delle missioni con un filo invece
    /// fanno qualcosa: uno per missione, secondo il finale.
    /// </summary>
    public static class Keepsakes
    {
        // Numeri nostri, da ritoccare giocando.
        /// <summary>Dopo quanti giorni senza che nessuno la nomini una storia si perde, e quante se ne ricorda un paese.</summary>
        public const int Memory = 60, PerTown = 5;
        /// <summary>Quanti giorni passano prima che qualcuno lo noti, e quanto è facile, ogni sera in paese.</summary>
        public const int Notice = 2;
        private const double Reaction = 0.5;
        /// <summary>Quanto sale il Sospetto per una cosa portata via, vista addosso a loro o sul banco di una bottega.</summary>
        public const int Recognised = 1, Displayed = 2;
        /// <summary>Dopo quanti giorni Fosco vende una cosa portata via, e a quanto; e quanto vale quando non ha più una storia.</summary>
        public const int Hot = 10, HotPrice = 12, PlainPrice = 3;

        private const string Prefix = "ricordo-", Envelope = Prefix + "busta";

        /// <summary>Quello che resta al gruppo con un finale.</summary>
        private sealed class Keep
        {
            public string Item, Owner, How;
            public int Kind;
        }

        private sealed class Row
        {
            /// <summary>Con l'articolo; se è null è la cosa di chi chiede aiuto.</summary>
            public string Name;
            public bool Stake;
            /// <summary>Dove va a finire, con ognuno dei tre finali.</summary>
            public string[] Ends;
            public Keep[] Keeps = new Keep[3];
        }

        private static Row R(string name, bool stake, string a, string b, string c, params (int End, string Item, int Kind, string Owner, string How)[] keeps)
        {
            var r = new Row { Name = name, Stake = stake, Ends = new[] { a, b, c } };
            foreach (var k in keeps) r.Keeps[k.End] = new Keep { Item = Prefix + k.Item, Kind = k.Kind, Owner = k.Owner, How = k.How };
            return r;
        }

        private const int Found = Keepsake.Found, Gift = Keepsake.Gift, Taken = Keepsake.Taken;

        // {chi}, {di}, {cosa}: chi ha chiesto aiuto, e la cosa che gli mancava.
        private static readonly Dictionary<string, Row> Rows = new Dictionary<string, Row>
        {
            ["cuccioli"] = R("un’asse graffiata dal basso", false, "L’asse è rimasta lì. La pelliccia no.", "L’asse è finita nel recinto nuovo.", "L’asse è ancora lì, e nessuno la tocca.",
                (0, "pelliccia", Taken, "di una lupa con quattro cuccioli", "L’hanno presa loro, come diceva il foglio."),
                (1, "dente", Gift, "di un cucciolo di lupo", "L’ha lasciato lui vicino al recinto nuovo. Nello dice che è un regalo."),
                (2, "dente-filo", Gift, "di un cucciolo di lupo", "Era sulla porta una mattina, legato con un filo. Il nodo non l’ha fatto un lupo.")),
            ["fame-bestia"] = R("una trappola con un marchio", false, "La trappola è tornata {di}.", "La trappola non prende più lepri: l’ha presa il gruppo.", "La trappola è nel bosco, aperta. Aspetta anche lei.",
                (1, "trappola", Taken, "{di}", "L’hanno portata via perché la smettesse. Il marchio si legge ancora.")),
            ["aizzata"] = R("una ciotola al peperoncino", false, "La ciotola l’hanno mostrata in piazza. L’ha assaggiata lui.", "La ciotola l’ha tenuta il domatore. A Fosco è rimasta la prima busta.", "La ciotola è vuota. Del domatore è rimasto il cappello.",
                (1, "busta", Taken, "del domatore gentile", "Ne arriva una al mese, con dentro la loro parte. Sulla busta non c’è scritto niente."),
                (2, "cappello", Taken, "del domatore gentile", "Lo portava un lupo. L’ha posato ai piedi di Fosco ed è tornato a prenderne un altro.")),
            ["incubo"] = R("la balestra di un cacciatore", false, "Il cacciatore l’ha regalata a chi ha fatto dormire il lupo.", "La balestra è tornata al cacciatore. L’incubo è in un’ampolla.", "La balestra marcisce nel bosco, e il cacciatore pure la cerca.",
                (0, "balestra", Gift, "di un cacciatore che non vuole più cacciare", "L’ha regalata a loro. Ha detto che la notte tira da sola."),
                (1, "ampolla", Found, "di un lupo che non riusciva a svegliarsi", "Dentro c’è un incubo intero. Nessuno sa che esiste.")),
            ["nascondiglio"] = R("una catena con il lucchetto", false, "La catena è tornata al signore del nord, con lei attaccata.", "La catena è in fondo al pozzo. Lei è arrivata al mare.", "La catena non serve più: il signore ha firmato.",
                (1, "fazzoletto", Gift, "di una donna che tossiva sotto un lenzuolo", "L’ha spedito dal mare, pulito. In paese qualcuno sa chi l’ha fatta scappare."),
                (2, "foglio", Taken, "di un signore del nord", "C’è la sua firma sotto una riga che non si ricorda di aver letto.")),
            ["non-morto"] = R("il registro delle visite", true, "Il registro è in paese, firmato. Novant’anni di turni, nessuna assenza.", "Il registro è spezzato in due, come l’elmo di chi lo teneva.", "Il registro lo tiene ancora il custode. Adesso i nomi li manda a te.",
                (1, "elmo-custode", Taken, "del custode del santuario", "Si è rotto con lui. In paese dicono che era meglio prima, e guardano l’elmo.")),
            ["contrabbando"] = R("una cassa di sale senza bollo", true, "La cassa è dal signore, e il sale costa il doppio.", "Metà della cassa è del gruppo, con il fischio per chiamarli.", "Ogni notte lasciano una cassa per te, accanto alla candela.",
                (1, "fischio", Gift, "dei fantasmi con l’orario", "Glielo hanno insegnato loro. Chi compra sale di notte lo riconosce.")),
            ["sogno-di-tutti"] = R("una chiave che non apre niente", false, "La chiave si è spezzata chiudendo la porta.", "La chiave la tiene il paese. Il giovedì serve.", "La chiave la tieni tu, e in tasca ce l’ha Fosco.",
                (2, "chiave", Found, "di una porta che c’è solo nei sogni", "L’hai tenuta tu. La mattina ce l’aveva in tasca lui.")),
            ["scappato"] = R("mezza lettera bruciata", false, "La lettera è tornata a casa con chi l’aveva scritta.", "La lettera l’ha ripresa chi se n’è andato. Questa volta la spedisce intera.", "La lettera l’ha tenuta Fosco. A casa {di} non sanno che esiste.",
                (2, "lettera", Taken, "di chi è scappato da casa {di}", "L’hanno trovata nella cenere e non l’hanno detto. Se {chi} la vede, fa domande.")),
            ["ferito"] = R("un anello legato a un nastro", true, "L’anello è stato consegnato, con la verità su un albero.", "L’anello è stato venduto, e il segreto con lui.", "L’anello l’ha trovato chi doveva trovarlo."),
            ["rapito"] = R("una lettera di riscatto violetta", false, "La lettera è appesa in bacheca, accanto a un nome.", "La lettera è bruciata. Il riscatto no.", "La lettera la tieni tu, e chi l’ha scritta lo sa.",
                (2, "riscatto", Taken, "di un uomo con le dita violette", "La prova è tua. Chi l’ha scritta fa tutto quello che sogna.")),
            ["bozzolo"] = R("una ciocca di seta", false, "La seta è diventata una benda. Tiene benissimo.", "La seta è rimasta nel bozzolo, con chi ci dorme.", "La seta l’ha tenuta Fosco, come portafortuna.",
                (0, "benda", Gift, "di un bozzolo aperto", "Nello l’ha arrotolata per bene. {chi} dice che non ha mai visto una benda così."),
                (2, "ciocca", Found, "di un bozzolo aperto da dentro", "Fosco se l’è trovata in mano svegliandosi.")),
            ["furto-fame"] = R(null, true, "È tornato tutto a casa {di}.", "È tornato tutto a casa {di}. Meno un cucchiaio.", "È rimasto tutto a tre bambini, che adesso hanno caldo."),
            ["furto-debito"] = R("i foglietti del ladro", false, "I foglietti sono stati restituiti con la roba.", "I foglietti sono in bacheca, con i conti accanto.", "I foglietti li tieni tu. Il debito è tuo.",
                (2, "foglietti", Taken, "di un ladro molto educato", "C’è scritto «lo restituisco», tante volte. In paese quella scrittura la conoscono.")),
            ["furto-finto"] = R(null, true, "L’hanno mostrato in piazza: non era mai uscito di casa.", "È ancora nascosto, e {chi} paga perché ci resti.", "È esposto in casa {di}, e chi passa ride insieme a lui."),
            ["furto-vendetta"] = R(null, true, "È di nuovo al suo posto.", "Sta in una bottega con due nomi sull’insegna.", "È spezzato in due: metà per casa, e nessuna metà serve."),
            [Trouble.Theft] = R("la roba di chi è stato derubato", true, "La roba è tornata a chi era.", "La roba è ricomparsa sulla porta.", "La roba l’ha tenuta chi l’aveva presa. Prima o poi qualcuno la riconosce."),
            [Trouble.Missing] = R("una gavetta lasciata lungo la strada", false, "La gavetta è tornata a casa, con la mano che la teneva.", "La gavetta ha continuato il viaggio.", "La gavetta è tornata a casa da sola. Non è lo stesso."),
            [Trouble.Threat] = R("il segno di chi attacca di notte", false, "Il segno l’hanno portato via loro.", "Il segno se lo sono ripresi andandosene.", "Il segno è inciso su una porta del paese. Da dentro.",
                (0, "segno", Gift, "di chi attaccava di notte", "L’hanno preso dopo averli battuti. In paese lo guardano volentieri, adesso che è girato.")),
            [Trouble.Blood] = R("un’arma già affilata", false, "L’arma è dal capo, con il nome di chi la aspettava.", "L’arma adesso taglia il pane.", "L’arma è rimasta a chi la voleva usare."),
            [Trouble.Murder] = R("l’arma del delitto", false, "L’arma l’ha vista tutto il paese.", "L’arma l’ha consegnata chi l’aveva usata.", "L’arma l’hanno trovata nella casa sbagliata."),
            [Trouble.Debt] = R("il pegno del debito", true, "Il pegno è tornato indietro quando sono arrivate le monete.", "Il pegno resta appeso finché non è pagato tutto.", "Il pegno l’hai comprato tu, insieme al debito.",
                (2, "pegno", Taken, "di chi aveva un debito in paese", "Era la garanzia. Chi l’ha dato via lo riconosce da lontano.")),
            [Trouble.Well] = R("un secchio tirato su asciutto", false, "Il secchio adesso torna su pieno.", "Il secchio torna su pieno, per ora.", "Il secchio torna su vuoto, e un po’ morso."),
            [Trouble.Bread] = R("una pagnotta che non fa molliche", false, "La pagnotta è finita nel fuoco. Ci ha messo tutta la notte.", "La pagnotta l’hanno sepolta fuori le mura, sotto un sasso.", "La pagnotta era la prima di tante. Adesso le porti tu."),
            [Trouble.Lines] = R("un copione senza l’ultima pagina", false, "L’ultima pagina adesso c’è, scritta da chi l’ha sognata.", "Il copione è nascosto con chi lo sapeva a memoria.", "L’ultima pagina l’hai scritta tu, e c’è un nome."),
            [Trouble.Stone] = R("una scheggia di pietra tiepida", false, "La scheggia è tornata tra le altre, sotto il martello.", "La scheggia è in un cassetto chiuso. Si sente quando il cassetto è aperto.", "La scheggia è cucita dietro una nuca. Non fa male.")
        };

        /// <summary>I ricordi come oggetti. Le icone sono quelle che ci sono già.</summary>
        internal static IEnumerable<Item> Things()
        {
            Item T(string id, string name, string icon, string quote) => new Item { Id = Prefix + id, Name = name, Icon = icon, Quote = quote, Use = "Un ricordo di una missione." };
            return new[]
            {
                T("pelliccia", "Pelliccia della lupa", "pelle-lupo", "Tiene caldo. È quello il problema."),
                T("dente", "Dente da latte", "zanna", "Piccolissimo. Mi ha morso lo stesso."),
                T("dente-filo", "Dente da latte con un filo", "zanna", "Il filo non è mio. Non del tutto."),
                T("trappola", "Trappola marchiata", "zanna", "Chiusa. Ho controllato con il dito di Ottavia."),
                T("busta", "Busta senza mittente", "lettera", "Non dovrei essere contento quando arriva."),
                T("cappello", "Cappello del domatore", "cappuccio-velato", "Sa ancora di peperoncino."),
                T("balestra", "Balestra che sogna", "balestra-leggera", "Non la carico. Ci pensa lei."),
                T("ampolla", "Incubo in ampolla", "globo", "Se la scuoti urla. Non la scuotere."),
                T("fazzoletto", "Fazzoletto pulito", "seta-ragno", "È la cosa più pulita che ho."),
                T("foglio", "Foglio firmato", "pergamena", "Ha una firma bellissima. Si vede che non leggeva."),
                T("elmo-custode", "Elmo del custode", "elmo", "Dentro c’è ancora il turno di domani."),
                T("fischio", "Fischio dei contrabbandieri", "campanella", "Tre corti e uno lungo. O il contrario. Meglio non provare."),
                T("chiave", "Chiave che non apre niente", "chiave", "La mattina è sempre in un’altra tasca."),
                T("lettera", "Mezza lettera", "lettera", "Manca la parte dove si capisce."),
                T("riscatto", "Lettera di riscatto", "lettera", "Bella calligrafia. Pessime intenzioni."),
                T("benda", "Benda di seta", "seta-ragno", "Nello la usa solo per le cose importanti. Io non lo sono ancora stato."),
                T("ciocca", "Ciocca di seta", "seta-ragno", "Porta fortuna. Non dice a chi."),
                T("foglietti", "Foglietti del ladro", "pergamena", "Scrive meglio di me. Ruba anche meglio."),
                T("segno", "Segno degli assalitori", "pietra-segno", "L’ho girato verso il muro."),
                T("pegno", "Pegno di un debito", "borsello", "Non è mio. È questo il punto, mi dicono.")
            };
        }

        // ---------------------------------------------------------------- la missione

        private static Row Of(Quest q) => q != null && Rows.TryGetValue(q.story, out var r) ? r : null;

        private static string Fill(string text, Quest q)
        {
            var who = q.lived ? LifeStory.FolkOf(q) : Folk.Find(q.giver);
            return text.Replace("{chi}", who.The).Replace("{di}", who.Of_);
        }

        /// <summary>L'oggetto della missione, con l'articolo.</summary>
        public static string NameOf(Quest q) => Of(q) is not { } r ? "" : r.Name ?? Folk.Find(q.giver).Thing;
        /// <summary>È la cosa per cui si litiga: allora sta scritta sul foglio.</summary>
        public static bool IsStake(Quest q) => Of(q)?.Stake == true;

        /// <summary>Quando capiscono com'è andata, l'indizio passa in mano a loro.</summary>
        internal static Line Clue(Quest q) => Of(q) is { Stake: false } ? new Line("", $"Adesso hanno in mano una prova: {NameOf(q)}.") : null;

        /// <summary>Dove è finito, in una frase.</summary>
        public static string Fate(Quest q, int end) => end < 0 || Of(q) is not { } r ? "" : Fill(r.Ends[end], q);

        /// <summary>Il ricordo che resta al gruppo, raccontato tornando; null se non resta niente.</summary>
        internal static Line Told(Quest q, int end) => end >= 0 && Of(q)?.Keeps[end] is { } k ? new Line("", $"Al gruppo resta un ricordo: {Items.Find(k.Item).Name.ToLowerInvariant()}.") : null;

        /// <summary>La missione è finita: se qualcosa resta a loro, Fosco se lo tiene anche con l'inventario pieno.</summary>
        internal static void Settle(PhaseOneState s, Quest q, int end)
        {
            if (end < 0 || !(Of(q)?.Keeps[end] is { } k)) return;
            Force(s, k.Item);
            s.keepsakes.Add(new Keepsake
            {
                item = k.Item, kind = k.Kind, owner = Fill(k.Owner, q), how = Fill(k.How, q), town = q.town, townName = TownName(s, q.town), giver = q.giver, ownerId = q.lived ? q.asks.id : -1, day = s.day, fresh = s.day
            });
        }

        private static string TownName(PhaseOneState s, string town) => town == WorldTrip.Home ? "Gormash" : Residents.Find(s, town)?.town.name ?? "";

        /// <summary>Entra comunque: se non c'è posto, si fa una fila di caselle in più.</summary>
        private static void Force(PhaseOneState s, string item)
        {
            if (!s.Give(item)) s.bag.Add(new Stack { item = item, count = 1 });
        }

        // ---------------------------------------------------------------- le missioni con un filo

        /// <summary>Il pezzo che lascia una missione con un filo, secondo com'è finita; vuoto se non è ancora finita.</summary>
        internal static string PrizeOf(PhaseOneState s, string thread)
        {
            if (thread == Dagna.MillThread) return Dagna.Result(s) == Dagna.Ending.Back ? Items.MillLantern : Dagna.Result(s) == Dagna.Ending.Free ? Items.Lockpicks : Items.Ribbon;
            if (thread == Beast.PoacherThread) return Beast.Result(s) == Beast.Ending.Kill ? Items.BearCloak : Beast.Result(s) == Beast.Ending.Heal ? Items.GiftClaw : Items.Cowbell;
            return Array.Find(Errands.All, x => x.Id == thread) is { } e && e.End(s) >= 0 ? e.Prize(s) : "";
        }

        internal static Line PrizeLine(PhaseOneState s, string thread) => Items.Find(PrizeOf(s, thread)) is { } i ? new Line("", $"Fosco torna con una cosa in più: {i.Name.ToLowerInvariant()}.") : null;

        internal static void Award(PhaseOneState s, string thread)
        {
            var item = PrizeOf(s, thread);
            if (item.Length == 0 || s.found.Contains(item)) return;
            s.found.Add(item);
            Force(s, item);
            s.notes.Add($"Da quella storia resta una cosa: {Items.Find(item).Name.ToLowerInvariant()}");
        }

        // ---------------------------------------------------------------- la gente

        /// <summary>Quelli con una storia ancora viva.</summary>
        public static IEnumerable<Keepsake> Alive(PhaseOneState s) => s.keepsakes.Where(k => !k.faded);
        /// <summary>Questo oggetto ha ancora qualcosa da raccontare: non si butta.</summary>
        public static bool Tells(PhaseOneState s, string item) => Alive(s).Any(k => k.item == item);

        /// <summary>Quello che si legge toccandolo: di chi era, come ha cambiato mano, e chi lo sa.</summary>
        public static List<string> About(PhaseOneState s, string item)
        {
            var l = new List<string>();
            var mine = s.keepsakes.Where(k => k.item == item).ToList();
            foreach (var k in mine.Where(k => !k.faded))
            {
                l.Add($"Era {k.owner}.");
                l.Add(k.how);
                var where = k.townName.Length > 0 ? "A " + k.townName : "Nel suo paese";
                l.Add(k.kind == Found ? "Chi non c’era non può saperlo." : k.seen ? $"{where} l’hanno già riconosciuto." : $"{where} qualcuno può riconoscerlo.");
            }
            if (l.Count == 0 && mine.Count > 0) l.Add("Di chi fosse non se lo ricorda più nessuno. Adesso è solo una cosa.");
            return l;
        }

        /// <summary>
        /// La sera, in paese: le storie vecchie si perdono, e se il gruppo ha con sé una cosa di qui qualcuno può riconoscerla. Una portata via fa
        /// salire il Sospetto, un regalo fa ben volere.
        /// </summary>
        internal static void Evening(PhaseOneState s, string town)
        {
            Pay(s);
            foreach (var k in Alive(s).Where(k => s.day - k.fresh >= Memory).ToList()) k.faded = true;
            foreach (var g in Alive(s).GroupBy(k => k.town).ToList())
                foreach (var k in g.OrderByDescending(k => k.fresh).Skip(PerTown).ToList()) k.faded = true;
            foreach (var k in Alive(s).Where(k => k.town == town && !k.seen && k.kind != Found && s.day - k.day >= Notice).ToList())
            {
                // Dadi a parte, come per il mercato: chi guarda le tasche di Fosco non cambia il resto della storia.
                var dice = new SavedDice { state = s.dice.state ^ 0x2545F4914F6CDD1DL ^ s.day * 131L ^ k.item.Aggregate(7L, (n, c) => n * 31 + c) };
                if (dice.NextDouble() >= Reaction) continue;
                var who = Heir(s, k, town);
                k.seen = true;
                if (who == null) continue;
                k.fresh = s.day;
                var name = Items.Find(k.item).Name.ToLowerInvariant();
                if (k.kind == Gift)
                {
                    Quests.Like(s, town, k.giver, 1);
                    Say(s, town, $"{who} ha visto addosso a Fosco {Quoted(name)}, e ha raccontato a tutti da dove viene. Lo raccontava bene.");
                }
                else
                {
                    Suspect(s, town, Recognised);
                    Say(s, town, $"{who} ha riconosciuto una cosa in mano a Fosco: {name}. Non ha detto niente. Lo ha detto agli altri.");
                }
            }
        }

        private static string Quoted(string name) => $"«{name}»";

        /// <summary>Chi lo riconosce: il padrone, se non c'è più uno di famiglia, o nessuno.</summary>
        private static string Heir(PhaseOneState s, Keepsake k, string town)
        {
            if (k.ownerId < 0) return "Qualcuno in paese";
            var t = Residents.Find(s, town)?.town;
            var p = t?.Get(k.ownerId);
            if (p == null) return null;
            if (t.Here(p)) return p.name;
            var kin = t.people.FirstOrDefault(x => t.Here(x) && x.Adult && x.KinOf(p) != Kin.None);
            return kin == null ? null : $"{kin.name}, che è di famiglia,";
        }

        internal static void Suspect(PhaseOneState s, string town, int by)
        {
            if (Residents.Find(s, town) is { } t) t.suspicion = Math.Min(Residents.Full, t.suspicion + by);
        }

        private static void Say(PhaseOneState s, string town, string text)
        {
            s.notes.Add(text.TrimEnd('.'));
            Residents.Find(s, town)?.news.Add(text);
        }

        /// <summary>La busta del domatore, una volta al mese.</summary>
        private static void Pay(PhaseOneState s)
        {
            foreach (var k in s.keepsakes.Where(k => k.item == Envelope && s.day - k.day >= 30))
            {
                k.day += 30;
                k.fresh = s.day;
                s.KitOf(Cast.Fosco).coins += HotPrice;
                s.notes.Add($"È arrivata la busta del mese: {HotPrice} monete, e nessun saluto");
            }
        }

        // ---------------------------------------------------------------- venderli

        /// <summary>
        /// Quanto ne ricava Fosco al mercato, o 0 se se lo tiene. Le cose senza più storia le vende; quelle portate via, dopo un po’, pure: se lo fa
        /// nel paese da cui vengono è come averle mostrate a tutti.
        /// </summary>
        internal static int Sell(PhaseOneState s, string item, List<string> told)
        {
            var k = s.keepsakes.Find(x => x.item == item && (x.faded || x.kind == Taken && item != Envelope && s.day - x.day >= Hot));
            if (k == null) return 0;
            s.keepsakes.Remove(k);
            if (k.faded) return PlainPrice;
            if (k.town != Quests.Town(s)) return HotPrice;
            Suspect(s, k.town, Displayed);
            var name = Items.Find(item).Name.ToLowerInvariant();
            told.Add($"Fosco ha venduto {Quoted(name)} proprio nel paese da cui viene. Sul banco l’hanno riconosciuto tutti");
            return HotPrice;
        }

        /// <summary>Buttata la casella, le sue storie non ci sono più.</summary>
        internal static void Forget(PhaseOneState s, string item) => s.keepsakes.RemoveAll(k => k.item == item);

        // ---------------------------------------------------------------- quello che portano

        /// <summary>Qualcuno del gruppo di Fosco ha con sé questo potere: addosso, o nell'inventario se è una cosa che non si indossa.</summary>
        public static bool Carries(PhaseOneState s, string perk) =>
            s.bag.Any(x => !x.Empty && Items.Find(x.item) is { Wearable: false } i && i.Perk == perk) || Journal.Party(s).Any(w => s.KitOf(w).Worn.Any(i => i.Perk == perk));
    }
}
