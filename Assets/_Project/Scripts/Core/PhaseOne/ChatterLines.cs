using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le chiacchiere già scritte dei fumetti, e chi sono quelli che parlano. Servono quando il narratore integrato è spento o non ha ancora finito,
    /// e gli danno il tono. Ogni battuta è "chi: cosa dice"; "uno" e "altro" sono passanti qualunque.
    /// </summary>
    public static class ChatterLines
    {
        /// <summary>Come si chiamano e com'è fatto chi parla, per il narratore.</summary>
        public static readonly IReadOnlyDictionary<string, (string name, string about)> Voices = new Dictionary<string, (string, string)>
        {
            [Cast.Fosco] = ("Fosco", "viandante pallido e mite, si è svegliato da poco e ricorda quasi niente. Prende tutto alla lettera, vorrebbe solo stare tranquillo"),
            [Cast.Ottavia] = ("Ottavia", "guerriera brusca e coraggiosa. Parla poco, si commuove di nascosto e lo nega"),
            [Cast.Nello] = ("Nello", "giovane chierico, gentile e ottimista. Prega un dio che non gli risponde mai"),
            ["nello"] = ("Ragazzo", "giovane chierico di passaggio, solo, che prega un dio che non gli risponde"),
            ["oste"] = ("Oste", "orco, oste di Gormash. Tirchio, ricorda le facce di tutti"),
            ["mercante"] = ("Mercante", "nano, vende pentole a chi le usa come elmi"),
            ["viandante"] = ("Viandante", "donna di passaggio che sa troppe storie"),
            ["fabbro"] = ("Fabbro", "orco, fa spade storte e ne è fiero"),
            ["erborista"] = ("Erborista", "vecchio orco, sa più di quello che dice"),
            ["capo"] = ("Capo", "orco, capo di Gormash. Dorme poco e conta tutto"),
            ["mugnaio"] = ("Mugnaio", "orco, padre di Dagna. Conta i passi e i sacchi"),
            ["guardia"] = ("Guardia", "orchessa di guardia alla porta del capo, annoiata"),
            ["ortolana"] = ("Ortolana", "orchessa, parla solo di cavoli e intende sempre altro"),
            ["musica"] = ("Musicante", "orchessa che suona in piazza canzoni senza finale"),
            ["cacciatore"] = ("Cacciatore", "orco, torna sempre a mani vuote e ha sempre una spiegazione"),
            ["p1"] = ("Boscaiolo", "orco di Gormash, pettegolo"),
            ["p2"] = ("Lavandaia", "orchessa di Gormash, sa i panni sporchi di tutti"),
            ["p3"] = ("Contadina", "orchessa di Gormash, pessimista")
        };

        public static readonly string[] Passersby = { "p1", "p2", "p3", "cacciatore", "musica" };
        public static bool IsAnyone(string role) => role == "uno" || role == "altro";

        private static readonly Func<PhaseOneState, bool> Alone = s => !Journal.Party(s).Contains(Cast.Ottavia);
        private static readonly Func<PhaseOneState, bool> Company = s => !Alone(s);
        private static readonly Func<PhaseOneState, bool> Friends = s => s.bond >= 3;
        private static readonly Func<PhaseOneState, bool> Sour = s => s.bond <= -3;
        private static readonly Func<PhaseOneState, bool> DagnaMissing = s => !s.threads.Contains(Dagna.MillThread);
        private static readonly Func<PhaseOneState, bool> DagnaFound = s => s.threads.Contains(Dagna.MillThread);
        private static readonly Func<PhaseOneState, bool> Bear = s => s.threads.Contains(Beast.PoacherThread);
        private static readonly Func<PhaseOneState, bool> Died = s => s.deaths > 0;

        public static readonly IReadOnlyList<Chat> All = new[]
        {
            // ------------------------------------------------ la cripta, e l'incontro sulla strada
            On("cripta", "fosco: C’è un’eco. No, sono io."),
            On("cripta", "fosco: Ho le mani. Le conto dopo."),
            On("cripta", "fosco: Che ore saranno? Che anno, anche."),
            On("cripta", "fosco: Qualcuno ha spazzato, qui. Tutto tranne gli angoli."),
            On("cripta", "fosco: Se resto fermo, forse non succede niente."),
            On("ritorno", "fosco: Me la ricordavo più grande."),
            On("ritorno", "nello: Qui sotto non cresce niente. Nemmeno la muffa."),
            On("ritorno", "ottavia: Una sola uscita. Prendo nota."),
            On("ritorno", "fosco: Quello è il mio angolo. Cioè, era."),
            On("ritorno", "nello: Ha dormito proprio qui?", "fosco: Benissimo. È il risveglio che lascia a desiderare."),
            On("ritorno", "ottavia: Chi accende le candele, qua dentro?", "fosco: Non gliel’ho mai chiesto."),
            On("incontro", "fosco: Forse non mi hanno visto."),
            On("incontro", "ottavia: Uno alla volta, vi ho detto!"),
            On("incontro", "ottavia: Quello col filo in testa è con voi?"),
            On("incontro", "fosco: Potrei tornare a dormire."),

            // ------------------------------------------------ in cammino, da solo
            On("strada", Alone, "fosco: Sinistra, destra. Mi ricordo ancora come si fa."),
            On("strada", Alone, "fosco: Il cielo è più alto di come l’avevo lasciato."),
            On("strada", Alone, "fosco: Nessuno. Benissimo. Nessuno va benissimo."),
            On("strada", Alone, "fosco: Quel sasso mi sembra di conoscerlo."),
            On("strada", Alone, "fosco: Se incontro qualcuno dico buongiorno. Poi improvviso."),
            On("strada", Alone, "fosco: Ho ancora del filo in una scarpa."),
            On("strada", Alone, "fosco: Avevo un cavallo, credo. O volevo averlo."),

            // ------------------------------------------------ in cammino, in compagnia
            On("strada", "ottavia: Hai le scarpe slacciate.", "fosco: Da quando?", "ottavia: Da ieri."),
            On("strada", "fosco: Quanto manca?", "ottavia: Meno di prima.", "fosco: Lo dici sempre."),
            On("strada", "fosco: Lì c’era un cartello.", "ottavia: C’era scritto di non passare.", "fosco: Ah."),
            On("strada", "ottavia: Se vedi qualcosa muoversi, dimmelo.", "fosco: Le foglie contano?"),
            On("strada", "fosco: Io porto l’acqua.", "ottavia: L’hai bevuta.", "fosco: La porto lo stesso."),
            On("strada", "ottavia: Cosa fischietti?", "fosco: Niente.", "ottavia: È da un’ora che non è niente."),
            On("strada", "fosco: Di qua il sentiero è più bello.", "ottavia: Di là è un sentiero."),
            On("strada", "ottavia: Mio padre diceva di guardare sempre dove metti i piedi.", "fosco: Era saggio.", "ottavia: È caduto in un pozzo."),
            On("strada", "fosco: Credo di aver visto un orso.", "ottavia: È un ceppo.", "fosco: Un ceppo molto calmo."),
            On("strada", "ottavia: Sei pallido.", "fosco: È il mio colore."),
            On("strada", "fosco: Tu hai un piano?", "ottavia: Cammino.", "fosco: E dopo?", "ottavia: Mi fermo."),
            On("strada", "ottavia: Smettila di salutare i corvi.", "fosco: Hanno cominciato loro."),
            On("strada", "ottavia: Chi guarda la mappa?", "fosco: Pensavo fosse una coperta."),
            On("strada", "fosco: Mi fanno male i piedi.", "ottavia: Vuol dire che ce li hai ancora."),
            On("strada", Friends, "ottavia: Tieni. Mezza mela.", "fosco: E l’altra metà?", "ottavia: Era l’altra metà."),
            On("strada", Friends, "fosco: Se cado in un pozzo, mi tiri su?", "ottavia: Dipende dal pozzo."),
            On("strada", Sour, "ottavia: Cammina davanti.", "fosco: Per farti strada?", "ottavia: Per vederti le mani."),
            On("strada", Sour, "fosco: Bella giornata.", "ottavia: Non cominciare."),
            On("strada", Died, "ottavia: Se succede di nuovo, avvisami prima.", "fosco: Lo scopro sempre all’ultimo."),
            On("strada", DagnaFound, "fosco: Secondo te Dagna sta bene?", "ottavia: Aveva buoni stivali."),
            On("strada", "ottavia: Riga dritta, passo corto."),
            On("strada", Company, "fosco: Quella nuvola ci segue. O noi seguiamo lei."),
            On("strada", "chierico: Ho pregato perché non piovesse.", "ottavia: Piove?", "chierico: Non ancora. Magari ci sta pensando."),
            On("strada", "chierico: Vi racconto una parabola?", "ottavia: No.", "chierico: È corta.", "ottavia: No."),
            On("strada", "fosco: Il tuo dio ha risposto?", "chierico: No. Però stamattina ho trovato una moneta.", "fosco: Era mia."),
            On("strada", "chierico: Una pecora mi ha guardato in modo strano.", "fosco: Le pecore guardano solo in quel modo."),
            On("strada", "chierico: Se vi perdete, seguite la mia voce.", "ottavia: È per non sentirla che ci perdiamo."),
            On("strada", Bear, "chierico: I cuccioli saranno già grandi.", "ottavia: Sono passati pochi giorni.", "chierico: Crescono in fretta, quando non li guardi."),
            On("strada", "chierico: Che pace. Si sente solo il vento."),

            // ------------------------------------------------ Gormash: gli abitanti
            On("paese", "uno: Hai visto lo straniero?", "altro: Quello pallido? Gli ho detto buonasera.", "uno: Era mattina."),
            On("paese", "uno: Il capo stanotte aveva la luce accesa.", "altro: Anche ieri.", "uno: Anche ieri l’altro."),
            On("paese", "uno: Mi devi due monete.", "altro: Te ne ho date tre.", "uno: Allora me ne devi due lo stesso."),
            On("paese", "uno: Bella giornata.", "altro: Aspetta."),
            On("paese", "uno: Come sta tua madre?", "altro: Ha ripreso a insultare i vicini.", "uno: Allora sta bene."),
            On("paese", "uno: Ho sognato una donna con molte braccia.", "altro: Braccia?", "uno: Era buio."),
            On("paese", "uno: Stasera c’è zuppa.", "altro: Di cosa?", "uno: Non l’ho chiesto."),
            On("paese", "uno: Hanno rubato una gallina.", "altro: Di chi?", "uno: Mia. Però prima era tua."),
            On("paese", "uno: Tu il bosco di notte lo senti?", "altro: Io di notte dormo.", "uno: Beato te."),
            On("paese", "uno: Quella spada quanto l’hai pagata?", "altro: Poco.", "uno: Si vede."),
            On("paese", DagnaMissing, "uno: Nessuna notizia della ragazza?", "altro: Il padre ha contato fino a sera."),
            On("paese", DagnaFound, "uno: Al mulino hanno ripreso a macinare.", "altro: Allora domani c’è il pane."),
            On("paese", Bear, "uno: Stanotte le pecore erano zitte.", "altro: È un buon segno?", "uno: Per le pecore sì."),
            On("paese", "uno: Dove l’ho messo, dove l’ho messo."),
            On("paese", "uno: Tre uova, due cipolle, e non devo parlare con mia sorella."),
            On("paese", "uno: Un giorno me ne vado da qui. Dopo cena."),
            On("paese", "uno: Chi ha spostato la piazza?"),
            On("paese", "musica: E l’eroe tornò a casa, la la... Poi non lo so."),
            On("paese", "musica: Questa l’ho scritta io. L’altra anche. Sono la stessa."),
            On("paese", "cacciatore: Era grande così. Poi si è girato, ed era un cespuglio."),
            On("paese", "cacciatore: Oggi niente. Però l’ho spaventato."),
            On("paese", "fabbro: Dritta, storta. Sono opinioni."),
            On("paese", "fabbro: Questa taglia. Non quello che vuoi tu, ma taglia."),
            On("paese", "uno: Mi si è piegata la zappa.", "fabbro: Adesso è una falce. Costa di più."),
            On("paese", "ottavia: È ancora storta.", "fabbro: E tu sei ancora qui."),
            On("paese", "erborista: Questa per dormire, questa per svegliarsi. O il contrario."),
            On("paese", "erborista: La luna è storta. Stanotte vendo bene."),
            On("paese", "uno: Mi fa male qui.", "erborista: Allora non toccarlo.", "uno: E adesso?", "erborista: Due monete."),
            On("paese", "guardia: Fermo. No, niente. Vai."),
            On("paese", "guardia: Quattro ore in piedi, e non è entrato nemmeno il vento."),
            On("paese", "capo: Quanti ne sono entrati, oggi?", "guardia: Due.", "capo: Contali di nuovo."),
            On("paese", "uno: Il capo c’è?", "guardia: Dipende da cosa vuoi.", "uno: Niente.", "guardia: Allora c’è."),
            On("paese", "capo: Uno, due... e quello dov’è finito?"),
            On("paese", "capo: Non ho sonno. Non ho mai sonno."),
            On("paese", DagnaMissing, "mugnaio: Quarantuno, quarantadue. Fin qui l’hanno vista."),
            On("paese", DagnaMissing, "uno: Mangia qualcosa.", "mugnaio: Dopo. Quando torna."),
            On("paese", DagnaFound, "mugnaio: Oggi non conto. Oggi no. Uno."),
            On("paese", "ortolana: Cresci. Non te lo dico due volte."),
            On("paese", "oste: Se non bevi, non occupare la sedia."),
            On("paese", "oste: Quel tavolo no. Quello ha già qualcuno."),
            On("paese", "mercante: Oste, questa zuppa si muove.", "oste: Vuol dire che è fresca."),
            On("paese", "mercante: Una pentola è per sempre. Un elmo, fino al primo colpo."),
            On("paese", "viandante: Ho già dormito in questa locanda. Vent’anni fa. L’oste non lo sa.", "oste: Lo so benissimo. Mi devi una candela."),
            On("paese", "viandante: Le storie vere non le compra nessuno."),
            On("paese", "nello: Signore, sono sempre io. Quello di ieri."),
            On("paese", "nello: Va bene, facciamo così: se mi senti, non fare niente."),
            On("paese", "uno: Con chi parli?", "nello: Con il mio dio.", "uno: E lui?", "nello: Ascolta. Credo."),

            // ------------------------------------------------ Gormash: il gruppo in giro
            On("paese", "ottavia: Qui tutti ci guardano.", "fosco: Io guardo per terra. Per terra non c’è nessuno."),
            On("paese", "ottavia: Non comprare niente.", "fosco: Non ho soldi.", "ottavia: Non comprare niente lo stesso."),
            On("paese", "fosco: Mi piace questo posto. Nessuno corre."),
            On("paese", "fosco: Quel cane mi fissa. No, fissa dietro di me."),
            On("paese", "ottavia: Dodici monete. Dodici."),
            On("paese", "uno: Sei nuovo?", "fosco: Non lo so. Spero di no."),
            On("paese", "uno: Belle zanne, straniera.", "ottavia: Non ho zanne.", "uno: Volevo essere gentile."),
            On("paese", "uno: Ti conosco?", "fosco: Se lo scopri, me lo dici?"),
            On("paese", "guardia: Tu. Hai qualcosa sulla testa.", "fosco: È un filo.", "guardia: Toglilo.", "fosco: Ci ho provato."),
            On("paese", "chierico: Buongiorno! Buongiorno. Buongiorno.", "uno: Che vuole?"),
            On("paese", "chierico: Qui sono tutti gentili.", "ottavia: Ti hanno rubato la borsa.", "chierico: Con gentilezza."),

            // ------------------------------------------------ la sera attorno al fuoco
            On("fuoco", "fosco: Il fuoco scalda?", "ottavia: Che domanda è?", "fosco: Così. Per sapere."),
            On("fuoco", "ottavia: Primo turno io.", "fosco: E il secondo?", "ottavia: Io."),
            On("fuoco", "fosco: Cosa si mangia?", "ottavia: Quello che resta.", "fosco: E cosa resta?", "ottavia: Tu."),
            On("fuoco", "ottavia: Parli nel sonno, lo sai?", "fosco: E cosa dico?", "ottavia: Sì. Dici sempre sì."),
            On("fuoco", "fosco: Quella stella si è mossa.", "ottavia: È una lucciola.", "fosco: Lassù?"),
            On("fuoco", "ottavia: Se russi ti giro.", "fosco: E se non respiro?", "ottavia: Ti giro lo stesso."),
            On("fuoco", "fosco: Ho cucito il buco nella coperta.", "ottavia: Era lo spazio per la testa."),
            On("fuoco", "ottavia: Mia nonna diceva che il fuoco ascolta.", "fosco: E risponde?", "ottavia: A lei sì. Poi il fienile."),
            On("fuoco", "fosco: Un ragno sul mio zaino.", "ottavia: Schiaccialo.", "fosco: Meglio di no."),
            On("fuoco", Friends, "ottavia: Prendi la coperta grande.", "fosco: E tu?", "ottavia: Io ho caldo.", "fosco: Stai tremando."),
            On("fuoco", Sour, "ottavia: Dormi da quella parte.", "fosco: C’è un fosso.", "ottavia: Lo so."),
            On("fuoco", "fosco: Un altro legno e poi dormo. L’ho detto anche prima."),
            On("fuoco", "ottavia: Lama asciutta, stivali vicini. Buonanotte."),
            On("fuoco", "chierico: Ringraziamo per la cena.", "ottavia: L’ho cucinata io.", "chierico: Infatti ho chiesto anche perdono."),
            On("fuoco", "chierico: Chi vuole cantare?", "ottavia: Nessuno.", "fosco: Io canto piano. Così piano che non si sente."),
            On("fuoco", "chierico: Prego anche per voi, stasera.", "fosco: Senza fare nomi, se puoi."),

            // ------------------------------------------------ al tavolo di una locanda
            On("tavola", "fosco: Questa zuppa mi guarda.", "ottavia: È una cipolla.", "fosco: Allora guarda male."),
            On("tavola", "ottavia: Paghi tu?", "fosco: Credevo pagassi tu.", "ottavia: Allora mangia piano."),
            On("tavola", "fosco: Il letto ha le pulci?", "ottavia: Sono comprese nel prezzo."),
            On("tavola", "ottavia: Quello laggiù ci ascolta.", "fosco: È un cappotto.", "ottavia: Chi c’è dentro?"),
            On("tavola", "fosco: Il pane è duro.", "ottavia: È il piatto."),
            On("tavola", "ottavia: Spalle al muro, sempre.", "fosco: Il muro è umido.", "ottavia: Meglio umido che morto."),
            On("tavola", "fosco: Qui fa caldo. Dicono."),
            On("tavola", "ottavia: Mai fidarsi di una locanda con le sedie comode."),
            On("tavola", "chierico: Ho lasciato la mancia.", "ottavia: Con quali soldi?", "chierico: Una benedizione."),
            On("tavola", "chierico: Scotta?", "fosco: Non saprei. Chiedi a Ottavia."),
            On("tavola", Friends, "ottavia: Prendi il mio pane.", "fosco: Non hai fame?", "ottavia: No. Mangia e zitto."),
            On("tavola", "uno: Quel tavolo è del capo.", "fosco: Adesso è occupato da una zuppa."),
            On("tavola", "oste: Se finite la legna, si paga.", "ottavia: E se finiamo la zuppa?", "oste: Si paga di più."),
            On("tavola", "oste: Uno, due... mancava un cucchiaio anche ieri."),

            // ------------------------------------------------ dentro il sogno
            On("sogno", "fosco: Se cammino piano, il pavimento non trema."),
            On("sogno", "fosco: Qui ci sono già stato. Però c’era meno soffitto."),
            On("sogno", "fosco: Un filo. Un altro filo. Meglio non tirarli."),
            On("sogno", "fosco: Lo so che ci sei. Respiri con tutte quelle gambe."),
            On("sogno", "fosco: È il mio sogno. Dovrei avere almeno una sedia."),
            On("sogno", "fosco: Mi pizzico. Niente. Non sentivo niente neanche prima."),
            On("sogno", "fosco: Ottavia non sogna mai. Dice che non ha tempo."),
            On("sogno", "fosco: Stanotte potevo sognare una zuppa. Una sola volta."),
            On("sogno", "fosco: Se chiudo gli occhi qui, dove vado?"),

            // ------------------------------------------------ fermi da qualche parte, prima di parlare
            On("sosta", "ottavia: Fermo.", "fosco: Sono fermo.", "ottavia: Più fermo."),
            On("sosta", "fosco: Hai sentito?", "ottavia: No.", "fosco: Nemmeno io. È questo che mi preoccupa."),
            On("sosta", "ottavia: Stai dietro di me.", "fosco: Ci sono già da un po’."),
            On("sosta", "fosco: Possiamo ancora tornare indietro.", "ottavia: Puoi sempre."),
            On("sosta", "fosco: Che bel silenzio. Speriamo che duri."),
            On("sosta", "ottavia: Qualcosa non mi torna."),
            On("sosta", "chierico: Dite che si può sussurrare?", "ottavia: Stai urlando."),
            On("sosta", "chierico: Ho un buon presentimento.", "fosco: Io ne ho uno normale.")
        };

        private static readonly HashSet<string> Written = new HashSet<string>(All.SelectMany(c => c.Lines).Select(l => l.Text));
        /// <summary>È una battuta di queste, copiata pari pari.</summary>
        public static bool IsWritten(string text) => Written.Contains(text);

        private static Chat On(string where, params string[] lines) => On(where, null, lines);

        private static Chat On(string where, Func<PhaseOneState, bool> when, params string[] lines) => new Chat
        {
            // Il nome viene dal testo: aggiungerne in mezzo non confonde i salvataggi.
            Id = Hash(where + lines[0]), Where = where, If = when,
            Lines = lines.Select(l => l.Split(new[] { ": " }, 2, StringSplitOptions.None)).Select(p => new Line(p[0], p[1])).ToArray()
        };

        private static string Hash(string text)
        {
            unchecked
            {
                var h = 2166136261u;
                foreach (var c in text) h = (h ^ c) * 16777619u;
                return h.ToString("x8");
            }
        }
    }
}
