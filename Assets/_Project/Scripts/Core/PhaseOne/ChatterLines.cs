using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le chiacchiere già scritte dei fumetti, e chi sono quelli che parlano. Servono quando il narratore integrato è spento o non ha ancora finito,
    /// e gli danno il tono. Ogni battuta è "chi: cosa dice"; "uno" e "altro" sono gente qualunque del paese, e {uno} e {altro} il nome con cui si chiamano.
    /// Chi è in compagnia parla di una cosa sola per almeno <see cref="Chatter.MinLines"/> battute, e la chiama per nome.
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
            ["p3"] = ("Contadina", "orchessa di Gormash, pessimista"),
            [Candidates.Isotta] = ("Isotta", "maga senza cattedra, precisa e permalosa. Corregge tutti, anche i cartelli"),
            [Candidates.Grumo] = ("Grumo", "ex paladino enorme e ubbidiente. Senza un ordine non sa cosa fare"),
            [Candidates.Pepita] = ("Pepita", "barda quasi famosa. Vive di applausi e ingigantisce tutto"),
            [Candidates.Corvino] = ("Corvino", "ladro diffidente e asciutto. Sta sempre con le spalle al muro"),
            ["brunilde"] = ("Brunilde", "guerriera, allergica ai cavalli"),
            ["teofilo"] = ("Teofilo", "chierico di un dio che non risponde"),
            ["zanna"] = ("Zanna", "barbara, molto educata a tavola"),
            ["silvano"] = ("Silvano", "ranger che si perde"),
            ["ardesia"] = ("Ardesia", "chierica, e lo fa pesare"),
            ["baldo"] = ("Baldo", "guerriero alto un metro, dice lui"),
            ["ombretta"] = ("Ombretta", "cacciatrice di taglie, quasi mai della taglia giusta"),
            ["costanza"] = ("Costanza", "paladina, puntuale anche nei duelli"),
            ["ermete"] = ("Ermete", "mago fuori corso da trent’anni"),
            ["fiorello"] = ("Fiorello", "bardo, con una ballata per ogni fuga")
        };

        public static readonly string[] Passersby = { "p1", "p2", "p3", "cacciatore", "musica", "fabbro", "erborista", "ortolana", "brunilde", "teofilo", "zanna", "silvano", "ardesia", "baldo", "ombretta", "costanza", "ermete", "fiorello" };
        public static bool IsAnyone(string role) => role == "uno" || role == "altro";

        private static readonly Func<PhaseOneState, bool> Alone = s => !Journal.Party(s).Contains(Cast.Ottavia);
        private static readonly Func<PhaseOneState, bool> Company = s => !Alone(s);
        private static readonly Func<PhaseOneState, bool> Friends = s => s.bond >= 3;
        private static readonly Func<PhaseOneState, bool> Sour = s => s.bond <= -3;
        private static readonly Func<PhaseOneState, bool> DagnaMissing = s => !s.threads.Contains(Dagna.MillThread);
        private static readonly Func<PhaseOneState, bool> DagnaFound = s => s.threads.Contains(Dagna.MillThread);
        private static readonly Func<PhaseOneState, bool> Bear = s => s.threads.Contains(Beast.PoacherThread);
        private static readonly Func<PhaseOneState, bool> Died = s => s.deaths > 0;
        /// <summary>Sono in una città affamata, a questo passo o tra questi due (vedi <see cref="Devourer"/>).</summary>
        private static Func<PhaseOneState, bool> Starved(int from, int to) => s => s.InWorld && Devourer.StageAt(s, s.world.at) is var x && x >= from && x <= to;
        /// <summary>Sono in una città che recita (vedi <see cref="AshKing"/>).</summary>
        private static Func<PhaseOneState, bool> Staged(int from, int to) => s => s.InWorld && AshKing.StageAt(s, s.world.at) is var x && x >= from && x <= to;
        /// <summary>Sono in una città che si sta fermando (vedi <see cref="Warden"/>).</summary>
        private static Func<PhaseOneState, bool> Slowed(int from, int to) => s => s.InWorld && Warden.StageAt(s, s.world.at) is var x && x >= from && x <= to;

        public static readonly IReadOnlyList<Chat> All = new[]
        {
            // ------------------------------------------------ chi è solo borbotta, e chi ha qualcosa da dire ne parla con qualcuno
            On("cripta", "fosco: C’è un’eco. No, sono io."),
            On("cripta", "fosco: Ho le mani. Le conto dopo."),
            On("cripta", "fosco: Che ore saranno? Che anno, anche."),
            On("cripta", "fosco: Qualcuno ha spazzato, qui. Tutto tranne gli angoli."),
            On("cripta", "fosco: Se resto fermo, forse non succede niente."),
            On("ritorno", "fosco: Me la ricordavo più grande."),
            On("ritorno", "nello: Qui sotto non cresce niente. Nemmeno la muffa."),
            On("ritorno", "ottavia: Una sola uscita. Prendo nota."),
            On("ritorno", "fosco: Quello è il mio angolo. Cioè, era."),
            On("incontro", "fosco: Forse non mi hanno visto."),
            On("incontro", "ottavia: Uno alla volta, vi ho detto!"),
            On("incontro", "ottavia: Quello col filo in testa è con voi?"),
            On("incontro", "fosco: Potrei tornare a dormire."),
            On("strada", Alone, "fosco: Sinistra, destra. Mi ricordo ancora come si fa."),
            On("strada", Alone, "fosco: Il cielo è più alto di come l’avevo lasciato."),
            On("strada", Alone, "fosco: Nessuno. Benissimo. Nessuno va benissimo."),
            On("strada", Alone, "fosco: Quel sasso mi sembra di conoscerlo."),
            On("strada", Alone, "fosco: Se incontro qualcuno dico buongiorno. Poi improvviso."),
            On("strada", Alone, "fosco: Ho ancora del filo in una scarpa."),
            On("strada", Alone, "fosco: Avevo un cavallo, credo. O volevo averlo."),
            On("strada", "ottavia: Riga dritta, passo corto."),
            On("strada", Company, "fosco: Quella nuvola ci segue. O noi seguiamo lei."),
            On("strada", "chierico: Che pace. Si sente solo il vento."),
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
            On("paese", "erborista: Questa per dormire, questa per svegliarsi. O il contrario."),
            On("paese", "erborista: La luna è storta. Stanotte vendo bene."),
            On("paese", "guardia: Fermo. No, niente. Vai."),
            On("paese", "guardia: Quattro ore in piedi, e non è entrato nemmeno il vento."),
            On("paese", "capo: Uno, due... e quello dov’è finito?"),
            On("paese", "capo: Non ho sonno. Non ho mai sonno."),
            On("paese", DagnaMissing, "mugnaio: Quarantuno, quarantadue. Fin qui l’hanno vista."),
            On("paese", DagnaFound, "mugnaio: Oggi non conto. Oggi no. Uno."),
            On("paese", "ortolana: Cresci. Non te lo dico due volte."),
            On("paese", "oste: Se non bevi, non occupare la sedia."),
            On("paese", "oste: Quel tavolo no. Quello ha già qualcuno."),
            On("paese", "mercante: Una pentola è per sempre. Un elmo, fino al primo colpo."),
            On("paese", "viandante: Le storie vere non le compra nessuno."),
            On("paese", "nello: Signore, sono sempre io. Quello di ieri."),
            On("paese", "nello: Va bene, facciamo così: se mi senti, non fare niente."),
            On("paese", "fosco: Mi piace questo posto. Nessuno corre."),
            On("paese", "fosco: Quel cane mi fissa. No, fissa dietro di me."),
            On("paese", "ottavia: Dodici monete. Dodici."),
            On("fuoco", "fosco: Un altro legno e poi dormo. L’ho detto anche prima."),
            On("fuoco", "ottavia: Lama asciutta, stivali vicini. Buonanotte."),
            On("tavola", "fosco: Qui fa caldo. Dicono."),
            On("tavola", "ottavia: Mai fidarsi di una locanda con le sedie comode."),
            On("tavola", "oste: Uno, due... mancava un cucchiaio anche ieri."),
            On("sogno", "fosco: Se cammino piano, il pavimento non trema."),
            On("sogno", "fosco: Qui ci sono già stato. Però c’era meno soffitto."),
            On("sogno", "fosco: Un filo. Un altro filo. Meglio non tirarli."),
            On("sogno", "fosco: Lo so che ci sei. Respiri con tutte quelle gambe."),
            On("sogno", "fosco: È il mio sogno. Dovrei avere almeno una sedia."),
            On("sogno", "fosco: Mi pizzico. Niente. Non sentivo niente neanche prima."),
            On("sogno", "fosco: Ottavia non sogna mai. Dice che non ha tempo."),
            On("sogno", "fosco: Stanotte potevo sognare una zuppa. Una sola volta."),
            On("sogno", "fosco: Se chiudo gli occhi qui, dove vado?"),
            On("sosta", "fosco: Che bel silenzio. Speriamo che duri."),
            On("sosta", "ottavia: Qualcosa non mi torna."),

            // ------------------------------------------------ di nuovo nella cripta
            Talk("ritorno", null, "Le candele", "ottavia: Fosco, spiegami le candele. Chi le accende, qua sotto?", "fosco: Non gliel’ho mai chiesto, Ottavia.", "ottavia: A chi?", "fosco: Alle candele.",
                "ottavia: Le candele non si accendono da sole.", "fosco: Neanch’io. Eppure una mattina mi sono svegliato.", "ottavia: Va bene. Le candele le spengo io, quando usciamo."),
            Talk("ritorno", null, "Il letto di Fosco", "chierico: Fosco, ma tu hai dormito proprio qui? Su questa pietra?", "fosco: Benissimo, Nello. È il risveglio che lascia a desiderare.", "chierico: E quanto hai dormito?",
                "fosco: Quando mi sono sdraiato, quella colonna era in piedi.", "ottavia: Nello, non toccare la colonna.", "chierico: Non la tocco, Ottavia. La benedico da qui.", "fosco: Ecco, il mio cuscino era quel sasso. Lo riconosco."),

            // ------------------------------------------------ in cammino, in compagnia
            Talk("strada", null, "Le scarpe di Fosco", "ottavia: Fosco, le scarpe. Le hai slacciate.", "fosco: Da quando, Ottavia?", "ottavia: Da ieri.", "fosco: E perché non me l’hai detto ieri?", "ottavia: Volevo vedere se te ne accorgevi.",
                "fosco: Me ne sono accorto. Pensavo fossero scarpe così.", "ottavia: Le scarpe così non esistono.", "fosco: Allora le lego. Come si fa?"),
            Talk("strada", null, "Quanto manca", "fosco: Ottavia, quanto manca?", "ottavia: Meno di prima, Fosco.", "fosco: Anche prima mancava meno di prima.", "ottavia: Funziona così, una strada.", "fosco: E se torniamo indietro, manca di più?",
                "ottavia: Se torniamo indietro ti lascio lì.", "fosco: Lì dove?", "ottavia: Dove smetti di chiedere quanto manca."),
            Talk("strada", null, "Il cartello", "fosco: Ottavia, quel cartello al bivio. L’hai letto?", "ottavia: Diceva di non passare.", "fosco: E noi siamo passati.", "ottavia: Il cartello era vecchio, Fosco.", "fosco: Quindi adesso si può?",
                "ottavia: Quindi chi l’ha scritto è morto.", "fosco: Di vecchiaia?", "ottavia: Era un cartello di pericolo, Fosco. Fai tu."),
            Talk("strada", null, "La borraccia", "ottavia: Fosco, la borraccia. Dov’è l’acqua?", "fosco: La porto io, Ottavia. Come avevamo detto.", "ottavia: La borraccia è vuota.", "fosco: L’acqua la porto dentro.",
                "ottavia: L’hai bevuta tutta.", "fosco: Così pesa uguale, ma non sbatte.", "ottavia: La prossima borraccia la porto io.", "fosco: Allora io porto il tappo."),
            Talk("strada", null, "Il padre di Ottavia", "ottavia: Mio padre diceva di guardare sempre dove metti i piedi, Fosco.", "fosco: Tuo padre era un uomo saggio, Ottavia.", "ottavia: Mio padre è caduto in un pozzo.",
                "fosco: Guardava i piedi?", "ottavia: Li guardava benissimo. Il pozzo era davanti.", "fosco: E poi l’avete tirato su?", "ottavia: Lui sì. Il secchio è ancora lì.", "fosco: Mi dispiace per il secchio."),
            Talk("strada", null, "L’orso", "fosco: Ottavia, credo di aver visto un orso.", "ottavia: Dove, Fosco?", "fosco: Là, vicino alla betulla. L’orso ci guarda.", "ottavia: Quello è un ceppo.", "fosco: Un ceppo molto calmo.",
                "ottavia: I ceppi sono tutti calmi.", "fosco: Anche gli orsi, prima.", "ottavia: Fosco, saluta il ceppo e cammina."),
            Talk("strada", null, "La mappa", "ottavia: Fosco, la mappa ce l’hai tu?", "fosco: Quale mappa, Ottavia?", "ottavia: Quella grande, piegata in quattro.", "fosco: Pensavo fosse una coperta.", "ottavia: Ci hai dormito sotto?",
                "fosco: Sopra. Adesso i monti sono un po’ più bassi.", "ottavia: E il fiume?", "fosco: Il fiume è zuppa. Quello è colpa mia."),
            Talk("strada", null, "I corvi", "ottavia: Fosco, smettila di salutare i corvi.", "fosco: Hanno cominciato loro, Ottavia.", "ottavia: I corvi non salutano. I corvi aspettano.", "fosco: Che cosa aspettano?", "ottavia: Che qualcuno di noi due si sdrai.",
                "fosco: Allora sono educati. Aspettano il loro turno.", "ottavia: Il corvo grosso guarda te.", "fosco: Lo so. Lo chiamo Piero."),
            Talk("strada", null, "Il cavallo", "fosco: Ottavia, tu hai mai avuto un cavallo?", "ottavia: Uno, Fosco. Si chiamava Tuono.", "fosco: Era veloce, Tuono?", "ottavia: No. Aveva paura dei tuoni.", "fosco: E perché chiamarlo Tuono?",
                "ottavia: Per farlo abituare.", "fosco: Si è abituato?", "ottavia: Appena lo chiamavi, scappava."),
            Talk("strada", null, "La nuvola", "fosco: Ottavia, quella nuvola ci segue.", "ottavia: Le nuvole vanno dove va il vento, Fosco.", "fosco: E il vento dove va?", "ottavia: Dove andiamo noi, oggi.", "fosco: Allora ci segue.",
                "ottavia: Se piove, ti do ragione.", "fosco: Mi è appena caduta una goccia sul naso.", "ottavia: Non vale. Una goccia non è pioggia."),
            Talk("strada", Friends, "Mezza mela", "ottavia: Tieni, Fosco. Mezza mela.", "fosco: E l’altra metà della mela, Ottavia?", "ottavia: Era l’altra metà.", "fosco: Quindi l’hai già mangiata.", "ottavia: No. L’ho data al corvo.",
                "fosco: Al corvo grosso? A Piero?", "ottavia: Non cominciare, Fosco.", "fosco: Allora ti piace, Piero."),
            Talk("strada", Sour, "Chi va davanti", "ottavia: Cammina davanti, Fosco.", "fosco: Per farti strada, Ottavia?", "ottavia: Per vederti le mani.", "fosco: Le mie mani non fanno niente.", "ottavia: L’altra sera hanno fatto.",
                "fosco: L’altra sera ero distratto.", "ottavia: Ecco. Vai davanti e resta attento.", "fosco: Così però non vedo le tue, di mani."),
            Talk("strada", Died, "Quando Fosco muore", "ottavia: Fosco, quella cosa che fai, di morire. Se succede di nuovo, avvisami prima.", "fosco: Lo scopro sempre all’ultimo, Ottavia.", "ottavia: Fa male?",
                "fosco: Morire no. Dopo ho sempre freddo ai piedi.", "ottavia: Posso portarti delle calze.", "fosco: Calze di lana?", "ottavia: Di lana. Ma le calze le tengo io, così devi tornare a prenderle."),
            Talk("strada", DagnaFound, "Dagna", "fosco: Ottavia, secondo te Dagna sta bene?", "ottavia: Dagna aveva buoni stivali, Fosco.", "fosco: E suo padre, il mugnaio?", "ottavia: Il mugnaio ha buoni sacchi.",
                "fosco: Non mi sembra la stessa cosa.", "ottavia: Dagna sa camminare da sola. Il mugnaio deve ancora imparare.", "fosco: A camminare?", "ottavia: A non contarle i passi."),
            Talk("strada", null, "La pioggia", "chierico: Ottavia, ho pregato perché non piovesse.", "ottavia: E adesso piove, Nello?", "chierico: Non ancora. Magari il mio dio ci sta pensando.", "fosco: Nello, il tuo dio di solito quanto ci mette?",
                "chierico: Per la grandine, tre anni.", "ottavia: E poi l’ha fermata?", "chierico: No. Però in tre anni la grandine è finita da sola.", "fosco: Allora funziona."),
            Talk("strada", null, "La parabola di Nello", "chierico: Vi racconto una parabola? Parla di un pescatore.", "ottavia: No, Nello.", "chierico: È corta, Ottavia.", "ottavia: Anche la mia pazienza.", "fosco: Il pescatore prende dei pesci, Nello?",
                "chierico: No. È questo il bello, Fosco. Non ne prende.", "fosco: E poi il pescatore cosa mangia?", "chierico: A questo la parabola non arriva."),
            Talk("strada", null, "La moneta", "fosco: Nello, il tuo dio ti ha poi risposto?", "chierico: No, Fosco. Però stamattina mi ha fatto trovare una moneta.", "fosco: Dov’era, la moneta?", "chierico: Vicino al tuo zaino.",
                "ottavia: Nello, la moneta era di Fosco.", "chierico: Allora il mio dio lavora con quello che trova.", "fosco: La moneta puoi tenerla. Però digli che era mia."),
            Talk("strada", null, "La pecora", "chierico: Fosco, prima una pecora mi ha guardato in modo strano.", "fosco: Le pecore guardano solo in quel modo, Nello.", "chierico: Questa pecora sembrava delusa.", "ottavia: Le hai parlato?",
                "chierico: Le ho chiesto se credeva in qualcosa.", "ottavia: E la pecora?", "chierico: Ha continuato a mangiare, Ottavia.", "fosco: Allora nell’erba ci crede."),
            Talk("strada", null, "La voce di Nello", "chierico: Ottavia, se vi perdete nel bosco seguite la mia voce.", "ottavia: Nello, è per non sentirla che ci perdiamo.", "chierico: Potrei cantare. Una voce che canta si sente meglio.",
                "fosco: Anche i lupi la sentono meglio?", "chierico: Ai lupi piacciono gli inni, Fosco. Si avvicinano sempre.", "ottavia: Niente inni, Nello.", "chierico: Allora fischio."),
            Talk("strada", Bear, "I cuccioli dell’orsa", "chierico: Ottavia, i cuccioli dell’orsa saranno già grandi.", "ottavia: Sono passati pochi giorni, Nello.", "chierico: I cuccioli crescono in fretta, quando non li guardi.", "fosco: L’orsa si ricorderà di noi?",
                "ottavia: Spero di no, Fosco.", "chierico: Io le ho lasciato una benedizione.", "ottavia: L’orsa avrebbe preferito un prosciutto."),

            // ------------------------------------------------ Gormash: gli abitanti
            Talk("paese", null, "Il forestiero pallido", "uno: Ehi, {altro}, l’hai visto il forestiero? Quello pallido.", "altro: Fosco, si chiama. Gli ho detto buonasera.", "uno: E Fosco cosa ha risposto?", "altro: Che era mattina.", "uno: Ed era mattina?",
                "altro: Sì, {uno}. Ma io glielo avevo detto con gentilezza.", "uno: Questi forestieri. Vogliono avere ragione anche sulle ore."),
            Talk("paese", null, "La luce del capo", "uno: Senti, {altro}, la luce in casa del capo. Stanotte era accesa.", "altro: Anche ieri notte.", "uno: Il capo non dorme più.", "altro: Mia zia dice che il capo conta i tetti.",
                "uno: I tetti sono sempre quelli.", "altro: È questo che non lo fa dormire, {uno}.", "uno: E se un tetto manca?", "altro: Allora almeno il capo ha trovato qualcosa."),
            Talk("paese", null, "Le due monete", "uno: Ti ricordi, {altro}? Le due monete. Me le devi da un mese.", "altro: Te ne ho date tre, di monete.", "uno: Quelle erano per la gallina.", "altro: La gallina era morta.", "uno: Quando te l’ho venduta era solo stanca.",
                "altro: Allora le due monete tienile tu, {uno}, e io mi tengo la gallina.", "uno: Ma se la gallina è morta!", "altro: Appunto. Così siamo pari."),
            Talk("paese", null, "La madre malata", "altro: Come sta tua madre, {uno}? Era malata.", "uno: Mia madre ha ripreso a insultare i vicini.", "altro: Allora sta meglio.", "uno: Ieri ha tirato una scarpa al fabbro.", "altro: E l’ha preso?",
                "uno: Sulla fronte. Il fabbro si è congratulato.", "altro: Portale i miei saluti, a tua madre.", "uno: Glieli porto, {altro}. Tu però passa dall’altra strada."),
            Talk("paese", null, "Il sogno delle braccia", "uno: Stanotte ho fatto un sogno, {altro}. C’era una donna con molte braccia.", "altro: Quante braccia aveva, la donna del sogno?", "uno: Era buio. Dopo la sesta ho smesso.",
                "altro: Anche mio cognato l’ha sognata.", "uno: E a tuo cognato cosa ha detto?", "altro: Di dormire tranquillo.", "uno: Anche a me. È per questo che non ho più dormito.", "altro: Io stasera resto in piedi, {uno}."),
            Talk("paese", null, "La zuppa dell’oste", "uno: {altro+}, stasera in locanda c’è la zuppa dell’oste.", "altro: Zuppa di cosa?", "uno: All’oste non l’ho chiesto.", "altro: L’ultima volta nella zuppa c’era un bottone.", "uno: Era il mio bottone.",
                "altro: E te l’ha ridato?", "uno: Me l’ha messo in conto, {altro}.", "altro: L’oste è un uomo onesto. Il pane te lo conta una volta sola."),
            Talk("paese", null, "La gallina rubata", "uno: Hai saputo, {altro}? Hanno rubato una gallina.", "altro: La gallina di chi?", "uno: La mia. Però prima era tua.", "altro: Quella bianca, che sparì a primavera?", "uno: Mi era entrata in casa da sola.",
                "altro: E la porta chi l’aveva aperta?", "uno: La gallina bianca era molto sveglia, {altro}.", "altro: Allora non l’hanno rubata, {uno}. È tornata da me."),
            Talk("paese", null, "Il bosco di notte", "uno: Il bosco di notte, {altro}. Tu lo senti?", "altro: Io di notte dormo, {uno}.", "uno: Il bosco scricchiola. Come se qualcuno camminasse.", "altro: Saranno i lupi.", "uno: I lupi non bussano.",
                "altro: Il bosco ha bussato?", "uno: Due volte.", "altro: E tu non hai aperto?", "uno: Ho detto che non ero in casa."),
            Talk("paese", null, "Il mercante di pentole", "uno: {altro+}, il mercante ti ha venduto qualcosa?", "altro: Una pentola. Il mercante dice che è anche un elmo.", "uno: A me ha venduto un elmo. Dice che è anche una pentola.",
                "altro: E tu cosa ci fai, {uno}?", "uno: Per adesso i fagioli.", "altro: Anch’io ho cucinato con la pentola del mercante. La zuppa sapeva di testa.", "uno: Allora te l’ha venduta usata."),
            Talk("paese", DagnaMissing, "La figlia del mugnaio", "uno: Nessuna notizia di Dagna, {altro}?", "altro: Dagna non è tornata. Il mugnaio ha contato fino a sera.", "uno: Che cosa conta, il mugnaio?", "altro: I passi di Dagna, dalla porta al bosco.",
                "uno: E a quanti si ferma?", "altro: A quarantadue. Dopo ci sono gli alberi.", "uno: Povero mugnaio.", "altro: Povera Dagna, {uno}. Quarantadue passi li contava anche prima."),
            Talk("paese", DagnaFound, "Il mulino", "uno: Lo senti, {altro}? Il mulino gira di nuovo.", "altro: Allora domani c’è il pane.", "uno: Il mugnaio stamattina mi ha salutato.", "altro: Il mugnaio? Per nome?", "uno: Per numero. Ma sorrideva.",
                "altro: È per via di Dagna.", "uno: Che numero sei, {altro}?", "altro: Il numero undici. La settimana scorsa ero il tredici."),
            Talk("paese", Bear, "Le pecore zitte", "uno: Stanotte le pecore erano zitte, {altro}.", "altro: È un buon segno, le pecore zitte?", "uno: Per le pecore sì.", "altro: Il pastore dice che l’orsa non scende più.", "uno: L’orsa l’hanno convinta i forestieri.",
                "altro: E come si convince un’orsa?", "uno: Il chierico, Nello, dice che basta ascoltarla.", "altro: Mia suocera l’ho ascoltata vent’anni, {uno}. È ancora qui."),
            Talk("paese", null, "La zappa storta", "uno: Fabbro, la zappa che mi hai fatto. Si è piegata.", "fabbro: Quella non è più una zappa, {uno}. È una falce.", "uno: Io la falce ce l’ho già.", "fabbro: Una falce dritta?", "uno: Dritta, sì.",
                "fabbro: Allora portamela, che te la piego.", "uno: E la zappa, fabbro?", "fabbro: La zappa costa di più, adesso che è una falce."),
            Talk("paese", null, "Il mal di schiena", "uno: Erborista, la schiena. Mi fa male qui.", "erborista: Allora la schiena non toccarla lì, {uno}.", "uno: E se mi fa male anche quando non la tocco?", "erborista: Prendi questa radice, la sera.",
                "uno: La radice si mangia?", "erborista: Si mette sotto il letto. Ti chini a cercarla, e la schiena si sblocca.", "uno: E se non si sblocca, erborista?", "erborista: Allora dormi per terra, vicino alla radice. Due monete."),
            Talk("paese", null, "Quanti sono entrati", "capo: Guardia, quanti forestieri sono entrati oggi?", "guardia: Due, capo.", "capo: Ieri i forestieri erano due.", "guardia: Sono sempre gli stessi due.", "capo: E allora perché li conti come entrati oggi?",
                "guardia: Perché li ho visti oggi, capo.", "capo: Contali di nuovo, guardia. Piano.", "guardia: Uno. E quell’altro."),
            Talk("paese", null, "Vedere il capo", "uno: Guardia, il capo è in casa?", "guardia: Dipende da cosa vuoi dal capo, {uno}.", "uno: Dal capo niente. Volevo salutarlo.", "guardia: Allora c’è.", "uno: E se volevo un favore?", "guardia: Allora il capo era uscito.",
                "uno: E se adesso entro e gli chiedo il favore?", "guardia: Allora esco io, {uno}, e tu resti con lui."),
            Talk("paese", DagnaMissing, "La cena del mugnaio", "uno: Mugnaio, ti ho portato del pane. Mangia qualcosa.", "mugnaio: Dopo, {uno}. Quando torna Dagna.", "uno: Dagna potrebbe tardare.", "mugnaio: Dagna sono tre notti che tarda.",
                "uno: Almeno il pane tienilo per lei.", "mugnaio: Il pane di Dagna è già sul tavolo. Tre pezzi.", "uno: Allora questo è il tuo.", "mugnaio: Il mio lo mangio quando sono quattro, {uno}."),
            Talk("paese", null, "Il conto del tavolo", "mercante: Oste, questa zuppa si muove.", "oste: Vuol dire che è fresca, mercante.", "mercante: Mi ha spostato il cucchiaio.", "oste: Allora il cucchiaio lo metto in conto alla zuppa.",
                "mercante: Facciamo che ti do una pentola nuova, oste, e il conto lo strappi.", "oste: L’ultima tua pentola aveva i buchi per gli occhi.", "mercante: Era un modello per zuppe curiose.", "oste: Il conto resta, mercante. La zuppa anche."),
            Talk("paese", null, "Vent’anni fa", "viandante: Oste, in questa locanda ho già dormito. Vent’anni fa.", "oste: Lo so benissimo, viandante. Mi devi una candela.", "viandante: Te la ricordi, la candela?", "oste: Era di quelle buone. L’hai finita leggendo.",
                "viandante: Leggevo una storia che non finiva.", "oste: E adesso è finita?", "viandante: La storia no. La candela sì.", "oste: Allora sono due monete, viandante. In vent’anni è cresciuta."),
            Talk("paese", null, "Il ragazzo che prega", "uno: Ragazzo, con chi parli?", "nello: Con il mio dio.", "uno: E il tuo dio cosa dice?", "nello: Ascolta. Credo.", "uno: Anche mio marito faceva così. Poi ho scoperto che dormiva.",
                "nello: E come l’ha svegliato?", "uno: Con un secchio d’acqua, ragazzo.", "nello: Il mio dio sta molto in alto. Mi servirebbe una scala."),
            Talk("paese", null, "I cavoli", "uno: Ortolana, i cavoli quest’anno come vengono?", "ortolana: I cavoli vengono piano, {uno}. Come certi mariti.", "uno: E quel cavolo grosso, là in fondo?", "ortolana: Quello non si vende. Quello ascolta.",
                "uno: Il cavolo?", "ortolana: Gli ho raccontato della guardia e del panettiere. Non l’ha detto a nessuno.", "uno: Quale panettiere, ortolana?", "ortolana: Vedi? Il cavolo non l’avrebbe chiesto."),
            Talk("paese", null, "Il cervo del cacciatore", "ortolana: Cacciatore, e il cervo di cui parlavi?", "cacciatore: Il cervo c’era, ortolana. Grande così.", "ortolana: Ieri il cervo era più piccolo.", "cacciatore: È cresciuto. Mangia i tuoi cavoli.",
                "ortolana: E perché non l’hai preso?", "cacciatore: Il cervo mi ha guardato. Aveva gli occhi di mio cognato.", "ortolana: Tuo cognato l’ultima volta era un cinghiale.", "cacciatore: Siamo una famiglia grande, ortolana."),
            Talk("paese", null, "La canzone senza finale", "musica: {altro+}, ti canto una canzone? Parla di un eroe.", "altro: E l’eroe alla fine torna a casa?", "musica: La fine non l’ho ancora scritta.", "altro: La canzone di ieri aveva una fine?",
                "musica: La canzone di ieri era questa.", "altro: Allora l’eroe è fuori da due giorni.", "musica: Da sei anni, a dire il vero.", "altro: Musicante, fallo tornare. Avrà una moglie anche lui."),

            // ------------------------------------------------ Gormash: il gruppo in giro
            Talk("paese", null, "Quelli che guardano", "ottavia: Fosco, qui a Gormash ci guardano tutti.", "fosco: Io guardo per terra, Ottavia. Per terra non c’è nessuno.", "ottavia: La lavandaia ti fissa la testa.", "fosco: È per il filo.",
                "ottavia: Potresti metterti un cappello.", "fosco: Il filo passa anche dal cappello. Ho provato.", "ottavia: Allora guarda male la lavandaia.", "fosco: Così?", "ottavia: No, Fosco. Così sembra che ti scappi."),
            Talk("paese", null, "Le dodici monete", "ottavia: Fosco, abbiamo dodici monete. Non comprare niente.", "fosco: Il mercante ha una pentola con i manici, Ottavia.", "ottavia: Tutte le pentole hanno i manici.",
                "fosco: Questa ne ha tre.", "ottavia: E a cosa serve il terzo manico?", "fosco: È quello che mi chiedo. Per saperlo bisogna comprarla.", "ottavia: Dodici monete, Fosco. Restano dodici."),
            Talk("paese", null, "Il cane di Gormash", "fosco: Ottavia, quel cane mi fissa.", "ottavia: I cani fissano chi ha da mangiare, Fosco.", "fosco: Io non ho niente.", "ottavia: In tasca hai il pane di ieri.", "fosco: Il cane come fa a saperlo?",
                "ottavia: Lo so io, lo sa il cane, lo sa tutta Gormash.", "fosco: Allora glielo do.", "ottavia: Dagliene metà. L’altra metà è la nostra cena."),
            Talk("paese", null, "Da dove viene Fosco", "uno: Ehi, tu, pallido. Come ti chiami?", "fosco: Fosco. Almeno credo.", "uno: E da dove vieni, Fosco?", "fosco: Da una rovina. Da sotto.", "uno: E ci vivevi, nella rovina?",
                "fosco: Vivere è una parola grossa.", "uno: Qui a Gormash chi viene da sotto paga doppio.", "fosco: Il doppio di niente va bene, {uno}."),
            Talk("paese", null, "Le zanne di Ottavia", "uno: Belle zanne, straniera. Tu sei Ottavia, vero?", "ottavia: Ottavia sì. Zanne non ne ho.", "uno: Volevo essere gentile, Ottavia.", "ottavia: Allora di’ che ti piace la spada.",
                "uno: La spada è storta.", "ottavia: L’ha fatta il fabbro di qui.", "uno: Allora belle zanne, Ottavia.", "ottavia: Grazie, {uno}."),
            Talk("paese", null, "Il filo sulla testa", "guardia: Tu, Fosco. Hai un filo sulla testa.", "fosco: Lo so, guardia.", "guardia: Il filo toglilo. Davanti alla porta del capo si sta in ordine.", "fosco: Ho provato a tirarlo. Tira anche lui.",
                "guardia: Come sarebbe, tira anche lui?", "fosco: Se tiro il filo, mi si alza un braccio.", "guardia: Quale braccio?", "fosco: Dipende dal giorno.", "guardia: Vai, Fosco. Io il filo non l’ho visto."),
            Talk("paese", null, "La spada di Ottavia", "ottavia: Fabbro, la spada è ancora storta.", "fabbro: E tu, Ottavia, sei ancora viva.", "ottavia: Questo non c’entra con la spada.", "fabbro: C’entra eccome. Con una spada dritta chi ti affronta capisce dove vai.",
                "ottavia: E con questa?", "fabbro: Con questa non lo sai nemmeno tu.", "ottavia: Raddrizzala, fabbro.", "fabbro: Raddrizzarla costa due monete. Storta è compresa nel prezzo."),
            Talk("paese", null, "La borsa di Nello", "chierico: Ottavia, qui a Gormash sono tutti gentili.", "ottavia: Nello, ti hanno rubato la borsa.", "chierico: Con gentilezza, però. Mi hanno chiesto se pesava.", "ottavia: E tu cosa hai detto?",
                "chierico: Che la borsa pesava un po’.", "ottavia: Cosa c’era dentro, Nello?", "chierico: Solo il libro delle preghiere, Ottavia.", "ottavia: Allora domani la borsa te la riportano."),
            Talk("paese", null, "Il saluto di Nello", "chierico: Buongiorno! Io sono Nello.", "uno: E cosa vendi, Nello?", "chierico: Niente. Saluto.", "uno: E quanto costa, il saluto?", "chierico: Niente nemmeno quello.",
                "uno: L’ultimo che non voleva niente si è preso la mia capra.", "chierico: Io la capra gliela benedico, se vuole.", "uno: La capra lasciala stare, Nello. Buongiorno."),

            // ------------------------------------------------ la sera attorno al fuoco
            Talk("fuoco", null, "I turni di guardia", "ottavia: Fosco, i turni di guardia. Il primo lo faccio io.", "fosco: E il secondo turno, Ottavia?", "ottavia: Il secondo anche.", "fosco: Così però non dormi.", "ottavia: L’altra notte il turno era tuo.",
                "fosco: E non è successo niente.", "ottavia: Un tasso si è mangiato gli stivali.", "fosco: Il tasso l’ho visto. Pensavo fosse con noi."),
            Talk("fuoco", null, "La cena", "fosco: Ottavia, che c’è per cena?", "ottavia: Per cena c’è quello che resta, Fosco.", "fosco: E cosa resta?", "ottavia: Una cipolla.", "fosco: Una cipolla intera?", "ottavia: Era intera ieri.",
                "fosco: Allora facciamo zuppa di cipolla.", "ottavia: Facciamo acqua calda, Fosco. La cipolla la teniamo per domani."),
            Talk("fuoco", null, "Fosco parla nel sonno", "ottavia: Fosco, tu parli nel sonno. Lo sai?", "fosco: E nel sonno cosa dico, Ottavia?", "ottavia: Dici sempre sì.", "fosco: Sì a che cosa?", "ottavia: Questo non lo dici.", "fosco: Magari qualcuno mi chiede se ho freddo.",
                "ottavia: Ieri notte hai detto sì undici volte.", "fosco: Allora avevo molto freddo."),
            Talk("fuoco", null, "La nonna di Ottavia", "ottavia: Mia nonna diceva che il fuoco ascolta, Fosco.", "fosco: E a tua nonna il fuoco rispondeva?", "ottavia: Una volta sì. Poi abbiamo ricostruito il fienile.", "fosco: Che cosa gli aveva chiesto, tua nonna?",
                "ottavia: Se aveva fame.", "fosco: Allora a questo fuoco non chiediamo niente.", "ottavia: Ecco. Mettici un legno e stai zitto, Fosco."),
            Talk("fuoco", null, "Il ragno sullo zaino", "ottavia: Fosco, hai un ragno sullo zaino.", "fosco: Lo so, Ottavia. È lì da stamattina.", "ottavia: Il ragno schiaccialo.", "fosco: Meglio di no.", "ottavia: Hai paura di un ragno?",
                "fosco: Di quel ragno no. Dei parenti.", "ottavia: Allora lo sposto io.", "fosco: Chiedi permesso, prima."),
            Talk("fuoco", null, "La coperta", "fosco: Ottavia, ho cucito il buco della tua coperta.", "ottavia: Quale buco, Fosco?", "fosco: Quello grande, nel mezzo.", "ottavia: Quello era per la testa.", "fosco: La coperta aveva un buco per la testa?",
                "ottavia: Si chiama mantello.", "fosco: Adesso si chiama coperta.", "ottavia: Dammi le forbici, Fosco."),
            Talk("fuoco", Friends, "La coperta grande", "ottavia: Prendi tu la coperta grande, Fosco.", "fosco: E tu, Ottavia?", "ottavia: Io ho caldo.", "fosco: Stai tremando.", "ottavia: Tremo di caldo.", "fosco: La coperta grande basta per due.",
                "ottavia: Per due stretti.", "fosco: Io sto fermo. Lo sai che sto fermissimo.", "ottavia: E va bene. Ma la coperta la tengo io."),
            Talk("fuoco", Sour, "Dove dorme Fosco", "ottavia: Fosco, tu dormi da quella parte.", "fosco: Da quella parte c’è un fosso, Ottavia.", "ottavia: Lo so che c’è il fosso.", "fosco: Nel fosso c’è l’acqua.", "ottavia: Così non russi.",
                "fosco: Se dormo nel fosso, domani sono bagnato.", "ottavia: E io domani sono riposata.", "fosco: Allora dormo sull’orlo. A metà."),
            Talk("fuoco", null, "La preghiera della cena", "chierico: Prima della cena una preghiera. Ringraziamo chi l’ha preparata.", "ottavia: La cena l’ho cucinata io, Nello.", "chierico: Infatti, Ottavia, ho chiesto anche perdono.",
                "fosco: Io la cena la trovo buona. È calda da un lato.", "ottavia: Fosco, quello è il lato del piatto.", "chierico: Il mio dio non si è ancora lamentato.", "ottavia: Il tuo dio non ha assaggiato, Nello."),
            Talk("fuoco", null, "Una canzone", "chierico: Fosco, Ottavia, chi vuole cantare una canzone?", "ottavia: Nessuno, Nello.", "fosco: Io canto, ma piano. Così piano che non si sente.", "chierico: Canta pure, Fosco.", "fosco: Ho già finito.",
                "chierico: E di cosa parlava, la canzone?", "fosco: Di uno che dormiva.", "ottavia: Ecco, Nello. Facciamo come nella canzone."),
            Talk("fuoco", null, "Le preghiere di Nello", "chierico: Fosco, stasera nelle preghiere metto anche te.", "fosco: Grazie, Nello. Senza fare il nome, se puoi.", "chierico: E perché senza nome?", "fosco: Non vorrei che qualcuno mi venisse a cercare.",
                "ottavia: Nello, metti il mio. Io non mi nascondo.", "chierico: Il tuo nome lo metto sempre, Ottavia. In fondo.", "ottavia: Perché in fondo?", "chierico: Perché quando ci arrivo sono già spaventato."),

            // ------------------------------------------------ al tavolo di una locanda
            Talk("tavola", null, "La zuppa che guarda", "fosco: Ottavia, la mia zuppa mi guarda.", "ottavia: È una cipolla, Fosco.", "fosco: Allora la cipolla guarda male.", "ottavia: Girala.", "fosco: Adesso la cipolla guarda te.",
                "ottavia: A me non dà fastidio.", "fosco: Avete lo stesso sguardo, tu e la cipolla.", "ottavia: Mangiala, Fosco. Prima che lo faccia lei."),
            Talk("tavola", null, "Il conto", "ottavia: Fosco, il conto lo paghi tu?", "fosco: Credevo pagassi tu, Ottavia.", "ottavia: Io ho pagato il conto dell’altra volta.", "fosco: L’altra volta siamo usciti dalla finestra.",
                "ottavia: La finestra l’ho pagata.", "fosco: Allora stavolta il conto lo pago io. Con cosa?", "ottavia: Ecco. Mangia piano, che ci penso."),
            Talk("tavola", null, "Il cappotto", "ottavia: Fosco, quello laggiù ci ascolta.", "fosco: Quello laggiù è un cappotto, Ottavia.", "ottavia: E dentro il cappotto chi c’è?", "fosco: Un attaccapanni.", "ottavia: Non mi fido degli attaccapanni.",
                "fosco: Vuoi che vada a parlare col cappotto?", "ottavia: No. Se si muove, me ne occupo io.", "fosco: Allora io gli tengo il posto."),
            Talk("tavola", null, "Il letto", "fosco: Ottavia, il letto della locanda ha le pulci?", "ottavia: Le pulci sono comprese nel prezzo, Fosco.", "fosco: E senza pulci quanto costa?", "ottavia: Senza pulci costa come il fienile.",
                "fosco: Nel fienile però ci sono i topi.", "ottavia: I topi mangiano le pulci.", "fosco: Davvero?", "ottavia: No. Ma tu di notte dormi meglio, se lo credi."),
            Talk("tavola", null, "Spalle al muro", "ottavia: Fosco, siediti qui. Al tavolo si sta con le spalle al muro.", "fosco: Il muro è umido, Ottavia.", "ottavia: Meglio umido che morto.", "fosco: Il muro?", "ottavia: Tu, Fosco.",
                "fosco: E se arrivano dal muro?", "ottavia: Nessuno arriva da un muro.", "fosco: Io una volta sono arrivato da un pavimento."),
            // I segni del Divoratore: chi sia stato non lo dicono, perché non lo sanno.
            Talk("tavola", Starved(Blight.Fruit, Blight.Beasts), "La mela grande", "ottavia: Fosco, quella mela è più grande del piatto.", "fosco: È più grande anche del tavolo, Ottavia.", "ottavia: L’hai assaggiata, la mela?", "fosco: Sa di quando si lecca un chiodo.",
                "ottavia: Tu lecchi i chiodi?", "fosco: Per sapere di cosa sa la mela.", "ottavia: L’oste ha detto che le mele le regala.", "fosco: Quando un oste regala qualcosa, io la mela la lascio lì."),
            Talk("tavola", Starved(Blight.Beasts, Blight.Wells), "Il gatto della locanda", "fosco: Ottavia, il gatto ha una zampa di troppo.", "ottavia: Le hai contate bene, Fosco?", "fosco: Il gatto si è fermato apposta.", "ottavia: Magari è nato così.",
                "fosco: Ne sono nati sei, di gatti. Tutti così.", "ottavia: E cosa fanno?", "fosco: Guardano il pozzo.", "ottavia: Stanotte la porta la chiudo con la sedia, gatto o non gatto."),
            Talk("tavola", Starved(Blight.Wells, Blight.Wells), "L’acqua di qui", "ottavia: Fosco, non bere quell’acqua.", "fosco: È pulita, Ottavia.", "ottavia: Di che colore è?", "fosco: È... non lo so. Non ce l’ho, la parola.",
                "ottavia: Nemmeno io. L’acqua di solito una parola ce l’ha.", "fosco: E allora cosa bevo?", "ottavia: Niente acqua. Oggi il vino lo offro io.", "fosco: Adesso sì che ho paura."),
            Talk("tavola", Starved(Blight.Hunger, Blight.Hunger), "Una fetta di pane", "fosco: Ottavia, il pane l’hanno tagliato così sottile che ci vedo te.", "ottavia: Mangialo piano, Fosco. Ci guardano.", "fosco: Chi ci guarda?", "ottavia: Tutti. Guardano il pane.",
                "fosco: Potrei darne metà a quel bambino.", "ottavia: L’ho già data io, la mia metà.", "fosco: Allora il pane è finito.", "ottavia: Sì. Fai finta di masticare."),
            Talk("tavola", Starved(Blight.Lost, Blight.Lost), "Il pane caldo", "fosco: Ottavia, qui il pane è sempre caldo.", "ottavia: E il forno è spento, Fosco. Ho guardato.", "fosco: Allora chi lo porta, il pane?", "ottavia: Nessuno lo sa. Sorridono e ne prendono ancora.",
                "fosco: Sono tutti così contenti.", "ottavia: Sono contenti tutti allo stesso modo.", "fosco: Io stasera non ho fame, Ottavia.", "ottavia: Bravo. Nemmeno io."),
            // E quelli del Re di Cenere: anche qui, nessuno dice chi è stato.
            Talk("tavola", Staged(Play.Sign, Play.Lines), "Il segno sul tavolo", "fosco: Ottavia, sul nostro tavolo c’è il segno dei muri.", "ottavia: Il segno prima non c’era, Fosco. Prima di te.", "fosco: Io ho solo appoggiato la zuppa.", "ottavia: Hai cenere sul dito.",
                "fosco: Il dito è mio. La cenere no.", "ottavia: Pulisci tutto, prima che lo veda l’oste.", "fosco: L’oste ne sta facendo uno uguale sul bancone.", "ottavia: Allora mangia, e guarda la zuppa."),
            Talk("tavola", Staged(Play.Lines, Play.Fires), "La parte dell’oste", "ottavia: Fosco, perché l’oste ti ha chiamato messaggero?", "fosco: Ho detto buonasera, Ottavia. Era la battuta del messaggero.", "ottavia: E lui cosa ha risposto?", "fosco: Che il re non ha volto. Poi ha chiesto se volevo il pane.",
                "ottavia: E il pane, l’hai preso?", "fosco: Non so se nella storia lo prendo.", "ottavia: Lo prendi. Lo dico io.", "fosco: Sei brava. Dovresti scriverle tu, le storie."),
            Talk("tavola", Staged(Play.Fires, Play.Revolt), "Odore di fumo", "fosco: Ottavia, senti odore di fumo?", "ottavia: Sento fumo da tre giorni, Fosco. Il secchio è sotto il tavolo.", "fosco: Il secchio è vuoto.", "ottavia: Era pieno. L’hanno portato via.",
                "fosco: Per spegnere il fuoco?", "ottavia: No. Dicevano che nel terzo atto i secchi non ci sono.", "fosco: E noi in che atto siamo?", "ottavia: In quello dove si dorme vestiti."),
            Talk("tavola", Staged(Play.Crowned, Play.Crowned), "L’applauso", "ottavia: Fosco, smetti di applaudire.", "fosco: Applaudono tutti, Ottavia. È passato il re.", "ottavia: Il re è passato un’ora fa.", "fosco: E nessuno ha ancora smesso.",
                "ottavia: Appunto. Chi smette per primo lo guardano.", "fosco: Mi fanno male le mani.", "ottavia: Tieni il boccale. Con il boccale in mano non si applaude.", "fosco: Sei un genio, Ottavia. Tienine uno anche tu."),
            // E quelli del Custode Immoto.
            Talk("tavola", Slowed(Still.Statue, Still.Near), "La statua alla finestra", "fosco: Ottavia, la statua ci guarda.", "ottavia: Le statue non guardano, Fosco. Hanno solo gli occhi aperti.", "fosco: Ieri la statua era vicino alla fontana.", "ottavia: E oggi dov’è?",
                "fosco: Vicino alla finestra. La nostra.", "ottavia: Magari hanno spostato la fontana.", "fosco: La fontana è rimasta là.", "ottavia: Chiudi la tenda. E mangia dando le spalle al muro."),
            Talk("tavola", Slowed(Still.Habit, Still.Slow), "La stessa zuppa", "ottavia: Fosco, l’oste ci ha già portato la zuppa?", "fosco: Tre volte, Ottavia. La stessa zuppa.", "ottavia: E noi le altre due le abbiamo mangiate?", "fosco: Io sì. Mi sembrava scortese.",
                "ottavia: Adesso l’oste sta tornando.", "fosco: Con la zuppa?", "ottavia: Con la zuppa. Sorridi, e fai cadere un cucchiaio. Forte."),
            Talk("tavola", Slowed(Still.Stopped, Still.Stopped), "Il conto fermo", "fosco: Ottavia, l’oste è fermo con la mano tesa.", "ottavia: Vuole il conto, Fosco.", "fosco: Da ieri?", "ottavia: Il conto è sempre quello.",
                "fosco: Glielo metto in mano?", "ottavia: Mettiglielo. E non toccargli le dita.", "fosco: Le dita sono fredde.", "ottavia: Ti avevo detto di non toccarle."),
            Talk("tavola", Friends, "Il pane di Ottavia", "ottavia: Fosco, prendi il mio pane.", "fosco: Non hai fame, Ottavia?", "ottavia: No. Il pane mangialo tu.", "fosco: Hai lo stomaco che parla.", "ottavia: Il mio stomaco parla da solo.",
                "fosco: Ha detto pane.", "ottavia: Il mio stomaco dice sempre pane, Fosco.", "fosco: Allora facciamo metà. Così sta zitto."),
            Talk("tavola", null, "La mancia di Nello", "chierico: Ottavia, all’oste ho lasciato la mancia.", "ottavia: Con quali soldi, Nello?", "chierico: Una benedizione. Bella grande.", "fosco: E l’oste cosa ha detto?",
                "chierico: Mi ha chiesto se poteva cambiarla.", "ottavia: E tu gliel’hai cambiata?", "chierico: Con due benedizioni piccole, Ottavia.", "fosco: L’oste ci ha guadagnato."),
            Talk("tavola", null, "Il cucchiaio che scotta", "chierico: Fosco, la zuppa scotta?", "fosco: Non saprei, Nello. Chiedilo a Ottavia.", "chierico: Ma la stai mangiando tu, la zuppa.", "fosco: Io il caldo lo sento poco. Lo sento dopo, di solito il giorno dopo.",
                "ottavia: Nello, la zuppa scotta. Fosco ha il cucchiaio che fuma.", "chierico: Allora aspetto.", "fosco: Bravo, Nello. Io intanto ho finito."),
            Talk("tavola", null, "La legna dell’oste", "oste: Ottavia, se finite la legna, la legna si paga.", "ottavia: E se finiamo la zuppa, oste?", "oste: La zuppa si paga di più.", "ottavia: E se stiamo al freddo e a digiuno?",
                "oste: Allora pagate solo la sedia.", "ottavia: Possiamo stare in piedi.", "oste: In piedi mi consumate il pavimento, Ottavia.", "ottavia: Un altro legno, oste. E la zuppa."),
            Talk("tavola", null, "Il cucchiaio scomparso", "oste: Fosco, manca un cucchiaio. Ieri era sul tuo tavolo.", "fosco: Il cucchiaio di legno, oste?", "oste: Quello col manico rosso.", "fosco: Non l’ho rubato. L’ho piantato.",
                "oste: Hai piantato un cucchiaio?", "fosco: Era di legno. Pensavo che gli mancasse la terra.", "oste: E dove l’hai piantato, Fosco?", "fosco: Nell’orto dell’ortolana. Lo innaffia lei."),
            Talk("tavola", null, "Il tavolo del capo", "uno: Ehi, Fosco. Quel tavolo è del capo.", "fosco: Adesso sul tavolo c’è una zuppa.", "uno: Il capo si siede lì tutte le sere.", "fosco: E stasera il capo viene?", "uno: Il capo non viene mai. Ma il tavolo è suo.",
                "fosco: Allora lo tengo caldo per lui.", "uno: Glielo dico, che sei stato tu a scaldarlo.", "fosco: Grazie, {uno}. Digli anche che traballa."),

            // ------------------------------------------------ fermi da qualche parte, prima di parlare
            Talk("sosta", null, "Stare fermi", "ottavia: Fosco, stai fermo.", "fosco: Sono fermo, Ottavia.", "ottavia: Più fermo.", "fosco: Più di così smetto di respirare.", "ottavia: L’altra volta l’hai fatto davvero.", "fosco: Per quanto?",
                "ottavia: Per un quarto d’ora. Mi sono seduta su di te.", "fosco: Ecco cos’era quel peso."),
            Talk("sosta", null, "Il rumore", "fosco: Ottavia, l’hai sentito quel rumore?", "ottavia: No, Fosco. Nessun rumore.", "fosco: Nemmeno io. È questo che mi preoccupa.", "ottavia: Ti preoccupa un rumore che non c’è?", "fosco: Prima c’erano gli uccelli.",
                "ottavia: Gli uccelli sono andati a dormire.", "fosco: A quest’ora?", "ottavia: Fosco, adesso preoccupi anche me."),
            Talk("sosta", null, "Tornare indietro", "fosco: Ottavia, possiamo ancora tornare indietro.", "ottavia: Indietro puoi tornarci sempre, Fosco.", "fosco: Tu ci sei mai tornata?", "ottavia: Una volta, per una pentola.", "fosco: E la pentola c’era ancora?",
                "ottavia: La pentola sì. La casa no.", "fosco: Allora andiamo avanti.", "ottavia: Ecco. Avanti almeno non lo sappiamo."),
            Talk("sosta", null, "Chi va per primo", "ottavia: Fosco, tu stai dietro di me.", "fosco: Dietro di te ci sono già da un po’, Ottavia.", "ottavia: Più vicino. Così se mi giro ti trovo.", "fosco: E se ti giri con la spada?", "ottavia: Allora ti trovo due volte.",
                "fosco: Facciamo che tossisco, ogni tanto.", "ottavia: Uno che tossisce lo trovano anche gli altri.", "fosco: Allora sto dietro e basta."),
            Talk("sosta", null, "Sussurrare", "chierico: Ottavia, dite che qui si può sussurrare?", "ottavia: Nello, stai urlando.", "chierico: Questo è il mio sussurro da chiesa.", "fosco: Le chiese di Nello dovevano essere grandi.",
                "chierico: Era una sola, Fosco. Ma c’era molto vento.", "ottavia: Qui non c’è vento, Nello. Parla con le mani.", "chierico: Con le mani so dire solo amen."),
            Talk("sosta", null, "Il presentimento di Nello", "chierico: Fosco, ho un buon presentimento.", "fosco: Io ne ho uno normale, Nello.", "ottavia: L’ultimo buon presentimento di Nello era un ponte.", "chierico: Il ponte era quasi buono, Ottavia.",
                "ottavia: Era quasi un ponte.", "fosco: Io dal ponte sono caduto bene.", "chierico: Vedi, Ottavia? Il presentimento era per Fosco."),

            // ------------------------------------------------ in giro per una città o un paesino, tra quello che resta di una rovina, e chi gira con un altro warlock
            Talk("piazza", null, "La statua",
                "fosco: Ottavia, chi è quello di pietra?", "ottavia: Il fondatore, credo. Lo mettono sempre in mezzo.", "fosco: Gli manca una mano.", "ottavia: L’avrà persa in guerra.", "fosco: La statua è andata in guerra?", "ottavia: Fosco, la mano. Quella vera.", "fosco: Allora sono stati precisi."),
            Talk("piazza", null, "Quanto costa il pane",
                "ottavia: Tre monete per una pagnotta. Tre.", "fosco: È una pagnotta grande, Ottavia.", "ottavia: È una pagnotta con il buco. Il buco me l’hanno fatto pagare.", "fosco: Il buco però non pesa. Si porta bene.", "ottavia: Domani tratto io.", "fosco: Hai trattato tu anche oggi.", "ottavia: Allora domani tratto con la spada, Fosco."),
            Talk("piazza", null, "Da che parte si esce",
                "fosco: Ottavia, siamo entrati da lì o da là?", "ottavia: Da là. Mi segno sempre da dove si esce, Fosco.", "fosco: In ogni paese?", "ottavia: In ogni stanza.", "fosco: Anche quando si mangia?", "ottavia: Soprattutto quando si mangia.", "fosco: Adesso lo faccio anch’io. Ecco. Ho perso la porta."),
            Talk("piazza", null, "Qualcuno li guarda",
                "fosco: Ottavia, ci guardano tutti.", "ottavia: Guardano la spada, Fosco. È normale.", "fosco: Quella signora guarda me.", "ottavia: Sei bianco come un lenzuolo steso.", "fosco: Devo dirle qualcosa?", "ottavia: Dille buongiorno. Se risponde, sei vivo.", "fosco: Ha risposto. Ha detto poverino."),
            Talk("piazza", null, "Il cane del posto",
                "fosco: Questo cane ci segue da un’ora.", "ottavia: Non dargli niente, Fosco.", "fosco: Non gli ho dato niente. Gli ho solo parlato.", "ottavia: E cosa gli hai detto?", "fosco: Dove andiamo dopo. Mi sembrava giusto.", "ottavia: Allora adesso lo sa mezza città.", "fosco: Ottavia, è un cane.", "ottavia: Appunto. Ha tempo."),
            Talk("piazza", null, "Restare a vivere qui",
                "fosco: Tu vivresti in un posto così, Ottavia?", "ottavia: Due giorni sì. Poi mi conoscono.", "fosco: E farsi conoscere è brutto?", "ottavia: Dopo ti salutano. Dopo ancora ti chiedono come stai.", "fosco: A me piacerebbe, che me lo chiedessero.", "ottavia: Come stai, Fosco?", "fosco: Non lo so. Fammici abitare due giorni."),
            Talk("piazza", null, "La questua di Nello",
                "chierico: Fosco, ho chiesto un’offerta per il mio dio.", "fosco: E quanto ti hanno dato, Nello?", "chierico: Un consiglio. E un ravanello.", "ottavia: Il ravanello tienilo, Nello. Il consiglio qual era?", "chierico: Di cambiare dio.", "fosco: E il tuo dio cosa ne dice?", "chierico: Come al solito, Fosco. Ma con il ravanello sembrava più vicino."),
            Talk("piazza", null, "Le botteghe chiuse",
                "ottavia: Chiuso. Anche questa. Ma quando lavorano?", "chierico: Ottavia, c’è scritto che torna subito.", "ottavia: C’è scritto da anni, Nello. Ci è cresciuto il muschio.", "fosco: Aspettiamo?", "chierico: Fosco, il muschio ci mette molto.", "ottavia: Uno di noi aspetta e gli altri mangiano.", "fosco: Allora aspetto io. Il muschio è di compagnia."),
            Talk("rovina", null, "Di chi era questo posto",
                "fosco: Ottavia, chi ci abitava qui?", "ottavia: Gente che non è scappata in tempo.", "fosco: Magari sono usciti un momento.", "ottavia: Fosco, il tetto è per terra.", "fosco: Magari sono usciti prima del tetto.", "ottavia: Non toccare niente.", "fosco: Ho già toccato. Era un muro. Adesso è due muri."),
            Talk("rovina", null, "La scritta",
                "fosco: Qui c’è scritto qualcosa.", "ottavia: Leggi, Fosco. Piano.", "fosco: Non en-tra-te.", "ottavia: Lo leggi adesso che siamo dentro?", "fosco: Era girata verso l’interno, Ottavia.", "ottavia: Allora non era per noi.", "fosco: Allora era per chi stava qui. E non è uscito."),
            Talk("rovina", null, "I passi",
                "ottavia: Fermo. Quanti siamo, Fosco?", "fosco: Noi. Perché, Ottavia?", "ottavia: Ho contato un passo in più.", "fosco: Forse ne ho fatto uno doppio.", "ottavia: Tu eri fermo.", "fosco: Allora era un’eco in ritardo.", "ottavia: Resta vicino. E se ne senti un altro, non salutarlo."),
            Talk("rovina", null, "Accendere una candela",
                "chierico: Accenderei una candela per chi è morto qui.", "ottavia: Una sola, Nello? Guarda quanti sono.", "chierico: Fosco, me ne tieni un’altra?", "fosco: Le mie mani la spengono, Nello. Sono fredde.", "chierico: Allora tienila con il pensiero.", "ottavia: Se qualcosa si muove, io la spengo con la spada.", "chierico: Ottavia, è una candela, non un nemico.", "ottavia: Per ora."),
            Talk("rovina", null, "Cose da portare via",
                "ottavia: Niente. Hanno già preso tutto.", "fosco: Hanno lasciato un chiodo, Ottavia.", "ottavia: Un chiodo storto.", "fosco: Storto si appende da solo.", "ottavia: Fosco, a cosa vorresti appenderlo?", "fosco: Non ho ancora un muro. Comincio dal chiodo.", "ottavia: Tienilo. Ma se è maledetto, è tuo."),
            Talk("banda", null, "La nota spese",
                "isotta: {uno+}, hai scritto «cose varie». Quali cose?", "uno: Varie, Isotta.", "isotta: Varie non è una risposta. È una fuga.", "uno: Una corda. Due mele. Un pugno.", "isotta: Hai pagato un pugno?", "uno: Il pugno era gratis. Ho pagato il naso.", "isotta: Allora si scrive naso, {uno+}. Con una esse sola."),
            Talk("banda", null, "La lezione di Isotta",
                "isotta: Oggi vi spiego perché ieri abbiamo quasi perso.", "uno: Isotta, abbiamo vinto.", "isotta: Per caso. È diverso, e ha un’altra formula.", "uno: E la formula serve?", "isotta: Serve a sapere chi ringraziare, {uno+}.", "uno: E chi ringraziamo?", "isotta: Il caso. Ma non davanti a lui, o si monta la testa."),
            Talk("banda", null, "Grumo e la panchina",
                "grumo: {uno+}, posso sedermi?", "uno: Grumo, è una panchina. Siediti.", "grumo: È un ordine?", "uno: È una panchina.", "grumo: Senza ordine resto in piedi. Sono abituato.", "uno: Va bene. Grumo, siediti. È un ordine.", "grumo: Grazie. Adesso è molto comoda."),
            Talk("banda", null, "Grumo e lo scudo",
                "uno: Grumo, perché lucidi lo scudo da dietro?", "grumo: Perché quella parte la vedo io, {uno+}.", "uno: E davanti?", "grumo: Davanti lo vedono i nemici. Loro non restano molto.", "uno: È quasi bello, detto da te.", "grumo: Controllo di avere ancora la borsa.", "uno: Era un complimento, Grumo.", "grumo: Appunto."),
            Talk("banda", null, "La ballata di Pepita",
                "pepita: {uno+}, nella ballata di ieri i nemici erano nove.", "uno: Erano tre, Pepita.", "pepita: Tre non fa rima con niente di eroico.", "uno: E io cosa faccio, nella ballata?", "pepita: Tu arrivi alla fine, con la luce alle spalle.", "uno: Ero a terra, Pepita.", "pepita: Una luce molto bassa."),
            Talk("banda", null, "Il pubblico",
                "pepita: Hanno applaudito. Li ho sentiti.", "uno: Pepita, stavano battendo i tappeti.", "pepita: A tempo, {uno+}. I tappeti non vanno a tempo da soli.", "uno: Uno ti ha tirato una mela.", "pepita: Era matura. Quelle acerbe le tirano ai cattivi artisti.", "uno: E chi l’ha tirata?", "pepita: Via del Pozzo, la porta verde. Per ringraziare, Pepita non dimentica."),
            Talk("banda", null, "Il posto di Corvino",
                "uno: Corvino, vieni qui al sole.", "corvino: Al sole mi vedono.", "uno: È una piazza. Non ci guarda nessuno.", "corvino: {uno+}, chi guarda davvero sembra sempre nessuno.", "uno: E quello con il cappello?", "corvino: Cappello nuovo, scarpe vecchie. È qui da prima di noi.", "uno: Corvino, vende rape.", "corvino: Vende tre rape da stamattina."),
            Talk("banda", null, "Cosa manca dalle tasche",
                "uno: Corvino, ho perso il coltello.", "corvino: Terza tasca, a sinistra.", "uno: È la mia terza tasca?", "corvino: La mia, {uno+}. Ero preoccupato che te lo rubassero.", "uno: E la borsa?", "corvino: Anche quella è al sicuro.", "uno: Corvino.", "corvino: Va bene. Ma qui la sicurezza non interessa a nessuno."),
            Talk("banda", null, "Dopo il lavoro",
                "uno: {altro+}, tu cosa fai con la tua parte?", "altro: Pago quello che devo, {uno+}.", "uno: E poi?", "altro: E poi devo ancora.", "uno: Allora ne prendiamo un altro, di lavoro.", "altro: Uno in cui non si corre.", "uno: Alla gilda dicono sempre che non si corre.", "altro: Lo dicono da seduti."),
            Talk("banda", null, "Il capo",
                "uno: Secondo te sa cosa sta facendo, {altro+}?", "altro: Chi, chi ci comanda? No.", "uno: Però parla da solo, la notte.", "altro: Non parla da solo, {uno+}. Aspetta le risposte.", "uno: E gliele danno?", "altro: Ieri ha detto grazie. Al soffitto.", "uno: Io dormo dall’altra parte.")
        };

        private static readonly HashSet<string> Written = new HashSet<string>(All.SelectMany(c => c.Lines).Select(l => l.Text));
        /// <summary>È una battuta di queste, copiata pari pari.</summary>
        public static bool IsWritten(string text) => Written.Contains(text);

        /// <summary>Uno che borbotta da solo.</summary>
        private static Chat On(string where, params string[] lines) => On(where, null, lines);

        /// <summary>Un discorso tra due o tre: <paramref name="topic"/> è quello di cui parlano, e si legge sopra la prima battuta.</summary>
        private static Chat Talk(string where, Func<PhaseOneState, bool> when, string topic, params string[] lines)
        {
            var chat = On(where, when, lines);
            chat.Topic = topic;
            return chat;
        }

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
