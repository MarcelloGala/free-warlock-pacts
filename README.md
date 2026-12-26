# Free Warlock Pacts

Gestionale roguelike in Unity 6. Sei un antico Lord che concede **patti** a stravaganti avventurieri. Loro vivono, viaggiano e combattono da soli in un mondo che va avanti anno dopo anno; tu puoi solo **rispondere alle loro preghiere**, spendere Potere e dare ordini che li fanno diffidare di te. Altri 3 Lord fanno lo stesso, e vogliono il mondo per sé.

## Come provarlo

1. Unity Hub > Add > questa cartella, editor **Unity 6**.
2. Apri qualsiasi scena (anche quella vuota) e premi **Play**: il gioco si avvia da solo (`GameBootstrap`).
3. Al primo avvio Unity genera `ProjectSettings/`, i `.meta` e `Library/`: committa i primi due.

Non serve configurare scene, prefab o asset: la UI è costruita da codice (UI Toolkit) con il foglio di stile in `Resources/UI/FwpStyles.uss`.

## Fase 1 (il gioco nuovo)

"Nuova partita" apre la Fase 1: la demo HTML "Dal bozzolo alla prima notte" portata in Unity, con gli stessi luoghi, battute, regole e tempi, più i pezzi nuovi del tutorial. Serve URP (menu **FWP > Grafica > Configura URP**). Il gioco di prima non gira insieme alla Fase 1, ma si apre ancora dal pulsante piccolo "Gioco vecchio".

"Salta il tutorial" (nel titolo, o nel menu finché dura) comincia subito dopo il primo voto, con Fosco e Ottavia già in cammino verso il bosco di Dagna.

1. **Cripta**: il risveglio dal bozzolo, il patto, il primo goblin (con le azioni che si sbloccano un giro alla volta).
2. **Strada**: l'incontro con Ottavia, due goblin e un lupo, la sera attorno al fuoco.
3. **Gormash**: il primo giorno visto dai tetti. Fosco e gli altri girano da soli, entrano nelle case e parlano con chi ci abita. Dove un filo vibra succede qualcosa: tocca chi parla (o E, se stai seguendo qualcuno) per partecipare. Quello che ti perdi lo raccontano la sera in locanda.
4. **Sogno**: tre scambi con Fosco, poi il voto della mattina. Se finisce pari decidono loro, per carattere e legami: il giocatore ha avuto la notte per provarci.
5. **La ricerca di Dagna**: la mattina, dopo il voto, si unisce Nello (combatte da solo e a volte le sue preghiere curano), così partono già in tre. Poi le tracce nel bosco, i lupi, la capanna, il ritorno al mulino. Tre finali, che dipendono da cosa sussurri a Fosco, da quanto si fida e da quanto piace a Ottavia. Dà il primo filo di Gormash, 2 Potere e 200 esperienza.
6. **Il sogno del livello 2**: i livelli vengono solo dall'esperienza (600, 1800, 3600, 6000: il ritmo è lungo apposta), che si prende vincendo gli scontri e finendo i lavori; al primo riposo lungo dopo averne abbastanza arriva il sogno di quel livello, uno per volta e sempre in ordine. In questo insegni a Fosco i poteri del livello 2 (la Ragnatela, più un trucchetto e una magia a scelta tra cinque e cinque) e li provi subito contro i lupi che si ricorda. È un sogno: non si perde niente, e si possono cambiare i poteri o rifare la prova quante volte si vuole.
7. **La bestia dei pascoli**: un pastore chiede aiuto, ma solo dopo almeno cinque lavori qualunque e quando si sentono pronti (vedi le missioni con un filo, sotto). Davanti alla tana Ottavia e Nello votano l'opposto e decide Fosco: uccidere l'orsa, curarla o aspettare chi l'ha ferita. Chi arriva in silenzio per curarla non combatte. Dà il secondo filo di Gormash, 2 Potere e 350 esperienza. L'orsa usa per ora il disegno del lupo, ingrandito e tinto.
8. **Il sogno del livello 3**: Fosco prende un ramo (Burattinaio sposta i nemici, Vedova avvelena, Incubo addormenta e spaventa), ognuno con un passivo e una prima magia, e due magie a scelta: una può essere quella che sapeva già. Poi la prova, nella cripta sognata, contro uno con la sua faccia. Anche qui si può cambiare o riprovare. La Nidiata della Vedova usa per ora il disegno dello sciame, tinto di viola.
9. **I lavoretti e la bacheca**: una giornata per rifare la borsa, in cui segui uno solo dei tre, poi i fogli della bacheca. I lavori grossi di Gormash (il carro rubato, le luci al santuario, il garzone sparito) non arrivano uno dietro l'altro: tra l'uno e l'altro ci sono sempre almeno tre **missioni generate** (vedi sotto). La notte prima puoi suggerire un foglio a Fosco in sogno; la mattina votano da soli. Ogni lavoro grosso ha tre finali, a volte senza combattere, e dà un filo di Gormash, 2 Potere e 300 esperienza. Nel sogno del livello 4 Fosco sceglie un dono (una caratteristica, gli scudi o le armi da guerra), un altro trucchetto e una magia in più, e i compagni diventano più forti.
10. **La missione del capo**: con tre fili il capo del paese li manda a chiamare. Vuole la reliquia nascosta nella rovina dove Fosco si è svegliato: si torna nella cripta, con il bozzolo e le guardie morte di Gorrok, che chiede la parola d'ordine e rimette in piedi i suoi. Trovata la reliquia votano se darla al capo, dargliela con un tuo filo annodato intorno o tenerla e portargli un sasso. Il capo li tradisce comunque, e la sera le sue guardie li aspettano sulla strada. Dà 5 Potere e 700 esperienza.
11. **La quinta notte**: il primo ordine, che Fosco non può rifiutare: portare la culla in casa del capo. Costa 4, 6 o 8 Potere secondo quanto è devoto; se è Obbligato obbedisce controvoglia e gli resta un segno (corruzione, e gli amici si allontanano). "Non stanotte" fa passare un giorno. È un pezzo di storia, separato dal sogno del livello 5: in quello la Deflagrazione diventa doppia e le magie a scelta sono quattro, comprese le più forti del ramo; la prova è contro un Gorrok sognato. Al consiglio si arriva solo a livello 5: se manca esperienza passano prima qualche giorno ad allenarsi.
12. **La conquista di Gormash**: la mattina del consiglio la patrona sceglie quando entrare (di notte o a cena c'è una guardia in meno, di giorno nessun aiuto ma 3 Potere in più). Poi tre scontri di fila: la porta, la piazza, la casa del capo. I fili contano: il disertore fa saltare la porta, il fabbro fa spezzare le armi delle guardie, la carovaniera toglie i rinforzi, il mugnaio le indebolisce, il bracconiere permette di ricattare il capo. Con tutti e cinque si entra di nascosto, senza combattere. Il capo non muore: a metà vita butta lo scudo e chiama aiuto, e quando perde troppo si arrende. Se va male passano due giorni, si spezza un filo (si può ricucire con 2 Potere e altri due giorni) e si riparte dallo scontro perso. Piantata la culla, il capo saluta tutti come se niente fosse: è la **fine del tutorial**. Da lì il nido rende 1 Potere al giorno
13. **Il mondo**: tra un capitolo e l'altro si cammina già sulla mappa vera, dall'uscita della rovina: tutto nebbia, e si scopre andando. Dalla schermata finale, "Continua nel mondo" lascia scegliere la strada a loro. La meta è sempre una città (capitale, città o porto; a Gormash si torna solo finché restano fili da prendere), e non cambia finché non ci arrivano, nemmeno se perdono un agguato: allora zoppicano a piedi fino al luogo più vicino, e ripartono da lì. Prendono la strada più conveniente, e votano di nuovo solo a un bivio: Fosco vuole la strada più sicura, Ottavia la più corta. Camminano di giorno e di notte. In ogni città restano almeno un giorno: vendono, comprano e guardano la bacheca. Quando dormono (un riposo lungo) entri nel sogno di Fosco e puoi suggerirgli una meta o una strada (gratis con dolcezza, 1 Potere per spaventarlo, 2 per mentirgli). In viaggio si seguono sulla mappa o da vicino in 3D, con qualche agguato. Da Gormash si può scendere in paese una volta al giorno. A 1x un giorno di strada dura un minuto; ci sono 2x e 4x, che valgono ovunque: camminate, fumetti, dialoghi e scontri, dalla mappa e dentro le scene. Solo il tempo per scegliere e per la mossa resta quello vero. Alle missioni si va e si torna a piedi, sempre sulla mappa: se arrivano presto aspettano fuori. La schermata è disposta come nel gioco vecchio: rivali, preghiere, reliquie, evocazioni, sigilli, opere e benedizioni si vedono con il lucchetto, perché la Fase 1 non li ha ancora.

   In combattimento un compagno a terra non è perso: chi gli sta accanto può spendere l'azione per rialzarlo, con un quarto della vita. Chi non ha un patto lo fa da solo. Non vale per chi finisce in una fossa, e se cade Fosco lo scontro è perso.

   L'**Inventario** (in alto a destra, o tasto I) è a griglia: Fosco si veste trascinando o con due clic, i compagni scelgono da soli il meglio che hanno e sanno usare, e gli si può solo passare qualcosa. La scheda **Magie** mette in ordine la barra dello scontro. Ogni scontro vinto lascia oggetti a caso, monete per ognuno ed esperienza.

   Il **Diario** (in alto a destra, in ogni scena) ha compagnia, patti, missioni e cronaca, e ferma la partita.

- **Orologio**: uno solo per tutto (`Clock.cs`). Battute, scontri, missioni e strada fanno passare il tempo; in viaggio non si accampano. A Gormash si scende all'ora che è: di sera restano meno scenette da sentire, e più tardi si arriva più è facile che restino anche il giorno dopo (dal 10% al 75%).
- **Riposi** (`Rest.cs`): le ferite di uno scontro restano. Si riposa solo nei luoghi, mai per strada. In città fanno solo riposi lunghi, fino alla mattina: la prima notte dopo l'arrivo o dopo un lavoro, anche se stanno bene. Nei luoghi di passaggio si fermano solo se qualcuno è ferito: due riposi brevi (un'ora), poi uno lungo. Tutti ridanno la vita intera. I sogni ci sono solo nei riposi lunghi. Se uno è sotto metà vita in viaggio non partono agguati.
- **Giornata in città** (`Habits.cs`, `Routine.cs`, `CityMap.cs`, `CityWalk.cs`, `CityRoom.cs`, `PhaseOneGame.Rounds.cs`): in ogni città ognuno fa il suo giro degli edifici fino alle 19, poi si ritrovano in locanda e la mattina dopo partono. Le abitudini sono 50, dieci a testa: vendere, comprare e cercare missioni per tutti, le altre a caso. Ogni edificio dice a quali abitudini serve (`Use`): il giro si calcola dalle ore che restano. Chi non fa le sue da 4 giorni vota per restare un giorno intero in più, una volta per città. Toccando qualcuno si vede la sua strada a terra e la lista con gli orari. Le regole sono le stesse per ogni gruppo, anche per quelli degli altri warlock: ognuno ha le sue monete, i suoi oggetti e le sue pozioni (`Market.cs`, `BandState.kits`). Ogni città ha la sua pianta, i suoi colori e la sua gente: una riga per città in `tools/luoghi/sorgente/piante.js`, da cui `node tools/luoghi/esporta.js <demo> citta` fa le scene e `CityMap.Plans.cs` (poi si rigenerano le mappe di dove si cammina con StandingTests). Negli edifici chiusi si entra, seguendo qualcuno o toccando il nome (`CityRoom.cs`): le stanze sono in `interni.js`, i colori di ogni gente in `RoomPaint.cs`. A Gormash il giro usa le case che ci sono già.
- **Mercato** (`Market.cs`): succede alla tappa giusta del giro. Prima le pozioni; poi, se avanzano i soldi, un pezzo più forte di uno che hanno addosso. Compra anche Fosco, che non cambia mai un pezzo raro. Le cose da indossare nella borsa le vende solo se sono comuni e peggiori delle sue. I compagni portano una pozione.
- **Pozioni**: sono oggetti veri dell'inventario, impilati fino a 20 per casella. Fosco comincia con una, le altre si trovano, si ricevono o si comprano al mercato (25 monete), dove ripristina da solo la scorta che vuole (`PotionsWanted`: cintura, zaino e fiaschetta la alzano). Bevuta una, è finita. Fuori dagli scontri si può farne bere una a chi è ferito, dall'inventario. In sogno non si consumano.
- **Voti pari**: li risolve `Votes.cs`. Di suo la spunta Ottavia; cede se è amica di Fosco, se lui insiste (paura o bugia nel sogno), se Nello sta con lui o se ha già scelto lei le ultime volte.
- **Pericolo dei luoghi**: facile, medio, difficile o impossibile, ognuno con il suo colore. Lo calcola `Danger.cs` confrontando il gruppo di adesso con i nemici che troverebbe per strada, che dipendono dalla meta; un test controlla che le parole corrispondano a quanti agguati si vincono davvero.
- **Scontro**: movimento libero, un'azione e un'azione bonus, probabilità di colpire in vista, reazioni, fossa, ragnatela, altezza e coperture. Clic a terra per muoversi, clic destro per annullare la scelta, trascina per spostare la vista. "Filo teso" = giochi tu Fosco, "Filo molle" = fa da solo (e con "Automatico", in alto, scegli per ogni magia se usarla sempre, solo contro nemici forti o mai). Chi non ha un patto gioca sempre da solo. I trucchetti sono gratis, le magie costano una carica (2 al livello 2, 3 dal livello 3, tornano dopo ogni scontro). La Ragnatela blocca ognuno una volta sola per scontro; testi e nomi in `Spells.cs`, effetti e scelte automatiche in `Fight.Spells.cs`.
- **Dialoghi**: clic, Spazio o Invio per andare avanti, 1-4 per scegliere, Esc per il menu.
- **Missioni con un filo**: `Silk.cs`. Non cominciano mai da sole. Quando livello ed equipaggiamento bastano il gruppo ne propone una; la sera Fosco chiede alla patrona se sono pronti (se il tempo scade decide lui) e la mattina vota quello che ha detto lei. Si va solo se sono tutti d'accordo, se no la ripropongono dopo quattro giorni (`AgainAfter`). Il capo lo propongono per ultimo, o quando il resto è stato rimandato. Quanti lavori ci sono in mezzo: `BeforeBeast` e `Between`.
- **Gormash da governare**: `City.cs`. Dopo la conquista si clicca Gormash sulla mappa (o "Opere" in basso): si sceglie un'opera e la si paga in Potere, gli abitanti ci lavorano per giorni, una alla volta. Costi, giorni ed effetti sono in `City.Works`. Con la stalla parte una carovana che cammina davvero sulla mappa fino alle quattro città più vicine; senza torre può essere derubata (`Robbery`). "Guarda il paese" mostra opere e cantieri dall'alto mentre il viaggio continua: le forme sono in `tools/luoghi/sorgente/citta.js`, una parte per opera e una per il suo cantiere (`<opera>-cantiere`).
- **Paesini da conquistare**: `Village.cs` (regole e numeri, in cima), `Village.Tales.cs` (le tre storie e i dialoghi), `PhaseOneGame.Village.cs` (scheda sulla mappa e scene). Dopo la conquista di Gormash i tre paesini piccoli più vicini si aprono sulla mappa. Il gruppo ci va da solo, ci resta e prende lavori generati dalla bacheca; chi viene aiutato, se il lavoro va bene, diventa un filo. Con abbastanza lavori e fili si clicca il paesino e si ordina di prenderlo: l'ordine si esegue sempre, costa di più se Fosco è Obbligato e lascia un segno se non voleva. Ogni filo toglie qualcosa allo scontro in piazzetta. Se perdono si può riprovare, ma il paesino se lo ricorda. La piazzetta è una sola (`tools/luoghi/sorgente/paesino.js`), con un pezzo diverso per ogni storia (`paesino0`, `paesino1`, `paesino2`). Test in `VillageTests`.
- **Ragni ricognitori**: `Scouts.cs` (regole e numeri, in cima). Nei nidi si depongono uova (2 Potere, due ragni per nido, un giorno per schiudersi) e i ragni si mandano ad ascoltare in una città vicina o in un paesino, dalla pagina «Nido» della scheda di Gormash. Tornano con una storia: nei paesini un filo, nelle città qualcuno a cui si potrebbe scrivere o un lavoro in più in bacheca, ad Altamura le voci sul re. Una volta su sei li schiacciano. Test in `PactTests`.
- **Secondo patto**: `Rite.cs` (rito, lettera, sogno, numeri in cima), `Candidates.cs` (i quattro candidati, scritti a mano), `PhaseOneGame.Pact.cs` e `PhaseOneView.Pact.cs` (scene e schermate). I candidati si incontrano in locanda dopo un lavoro generato di una città. Il rito costa 6 Potere, dura un giorno e intanto ferma le opere di Gormash, che poi ripartono da dov'erano. Finito il rito si sceglie a chi scrivere; la lettera viaggia sulla mappa e la notte in cui arriva si guarda chi la legge e si entra nel suo sogno. Se rifiuta, il Potere torna tutto indietro ma rito e lettera vanno rifatti. Chi firma comincia dalla sua città, con un gruppo suo (sotto). Test in `PactTests`, compresa una partita intera giocata da sola (`AWholeGame_GetsToTheSecondPact`, che stampa anche il Potere giorno per giorno).
- **Due gruppi insieme**: `Band.cs` (regole e numeri del secondo gruppo, in cima al file), `Band.Tales.cs` (lavori e battute), `Autopilot.cs` (Fosco quando non lo guardi), `PhaseOneGame.Band.cs` e `PhaseOneView.Band.cs` (scene e ritratti). Da quando i warlock sono due i loro ritratti stanno sempre a schermo: un clic e guardi l'altro. Chi non guardi va avanti da solo, scontri compresi; quando c'è qualcosa da vedere il suo ritratto trema per 14 secondi veri (`Patience`), poi decide da sé. Se lasci un warlock a metà di una scena, la finisce da solo. Il secondo prende due compagni alla gilda della sua città, fa due lavori e cambia città (uno dei compagni cambia con lui). Un lavoro rende 1 Potere. Se cade tutto il gruppo hai 24 ore, e mai meno di 30 secondi veri, per pagare la supplica: 1 Potere fino al livello 5, poi livello meno 3. Pagata: si salvano tutti, lui resta con un segno che lo rende più forte e con meno devozione. Non pagata: è morto davvero, e serve un altro rito. Le sue scene girano su una partita piccola (`Bands.Stage`), che alla fine riporta in quella vera solo Potere, devozione e ferite.
- **Missioni generate**: `Quest.cs` (bacheca, chi chiede, dove), `Story*.cs` (le storie), `Errands.cs` (sogno e voto). Una missione parte dalla verità, una di 16 (gente sparita, bestie, furti, luoghi che fanno paura), e ci mette sopra chi la chiede, il posto e una colpa quasi sempre sbagliata; ognuna ha tre finali, e quello che hanno scoperto per strada può evitare lo scontro. Ogni paese ha una bacheca di tre fogli, a Gormash come nelle altre città del mondo, con posti veri della mappa. Un foglio ignorato peggiora dopo 4 giorni e sparisce dopo 8, e chi l'aveva scritto se lo ricorda. Il voto pesa carattere, paga, pericolo per il gruppo di adesso, legame con chi chiede e il tuo sussurro. In un paese prendono da uno a tre lavori, secondo quanto è grande, poi ripartono. Per una storia nuova si eredita da `Story` e la si aggiunge a `Story.All`: `QuestTests` la prova da solo in ogni posto e con ogni finale, e con la variabile `FRASI=file` scrive tutte le frasi.
- **Livelli**: `PhaseOneState.Levels.cs`. Chi finisce una missione chiama `Learn(esperienza)`; chi chiude una giornata chiama `Sleep(tappa dopo)`, che ci mette in mezzo il sogno del livello se è pronto. Test in `LevelTests`.
- **Oggetti**: elenco in `Items.cs`, chi può mettersi cosa in `Wardrobe.cs`, borsa in `PhaseOneState.Bag.cs` (`Give`, `Take`, `Count`), bottino in `Loot.cs`, effetti in scontro in `Fight.Gear.cs`; test in `GearTests`.
- **Icone e cornici**: PixelLab con `tools/ui/genera_icone.py`, poi `tools/ui/pulisci_icone.py`. `PixelIcon` e `PixelFrame` le ingrandiscono solo di un numero intero di pixel dello schermo, così a schermo intero restano nette.
- **Salvataggi**: una fotografia dello stato, non un registro da rigiocare. Negli slot salva solo il giocatore, in qualsiasi momento (anche a metà scontro o dialogo). La partita in corso si ricorda a parte (`fwp_fase1_auto.json`): "Riprendi da dove eri".
- **Dove sta**: regole, tappe, battute e giornata in paese in `Scripts/Core/PhaseOne` (senza Unity, test in `PhaseOneTests`, `TownTests`, `DagnaTests`, `SpellTests`, `BeastTests`, `ErrandTests`, `RelicTests` e `WorldTripTests`); regia e schermate in `Scripts/Game/PhaseOne`, un file per capitolo; scena 3D in `PlaceRig` e `PlaceScene`.
- **Il mondo**: regole in `WorldTrip`, viaggi del racconto in `StoryRoad`, testi dei menu in `Journal`; `WorldBoard` mette il gruppo sulla `MapView` del gioco vecchio, la cui simulazione qui serve solo a disegnare e non avanza mai.
- **I luoghi** (`Resources/Luoghi/*.bytes`) nascono dal codice della demo HTML (il bosco è nuovo, scritto allo stesso modo): si cambia `tools/luoghi/sorgente` e si rifanno con `node tools/luoghi/esporta.js <cartella della demo HTML>`. L'aria e le luci stanno in `PlaceMood.cs`.
- **Gli interni**: ogni casa di Gormash si visita dentro. Le stanze si arredano in `tools/luoghi/sorgente/interni.js` (la locanda in `citta.js`); dove si cammina, cosa si tocca e chi ci abita sta in `TownRooms.cs`, le battute in `TownStories.Rooms`. Per un paese nuovo si aggiunge una funzione di là e una riga di qua.

## Cosa c'è nel gioco vecchio (milestone 2)

**Layout D**, come nel prototipo HTML:
- Finestra principale: **Mappa** (clic su una compagnia per seguirla, su una regione per la locanda; trascina e rotella), **Focus** isometrico sulla compagnia (viaggio, campo, battaglia in diagonale con nemici a sinistra e party a destra, battaglia a passi o automatica), **Locanda**, **Negozio**.
- Barra del negozio: Patti, Benedizioni, Reliquie, Evocazioni, Sigilli (il tuo Disegno).
- In alto a destra: Briefing delle compagnie, Cronaca degli eventi, stato dei Lord.
- In basso a destra: il tuo Lord, la Minaccia dei 4 Lord, l'**Altare** con le preghiere e le candele.
- Ritmo lento: 1 tick al secondo a 1x, un giorno = 12 tick. Il mondo si ferma quando osservi una compagnia, apri una preghiera, sei in locanda o nel negozio.

**La Preghiera** (documento `design/la-preghiera.md`):
- Sussurro (liv 2, 5, 7, 9, 12, 15, 18), Voto (3, 6, 10, 14), Rivelazione (11, 13, 15, 17), Supplica (in punto di morte), Tentazione (un rivale lo corteggia), Ascensione (20), Intercessione (Devozione 15+, prega per un compagno).
- Cosa chiede lo decide la simulazione: tag delle carte contro tratti e ricordi recenti.
- Ogni preghiera mostra 3 carte, tutte positive (stile roguelike): Concedi la carta scelta, Rilancia (versione potenziata, sale la Brama) o Taci. Niente Prezzi: il lato oscuro arriva solo dai rifiuti delle missioni. Ogni patto nuovo parte con una scelta di 3 doni.
- Devozione e Diffidenza da 0 a 20 con tutte le soglie del documento; candela spenta = Taci; Voto e Rivelazione bloccano il livello.

**Lord rivali e obiettivo finale** (`design/lord-rivali-obiettivo-finale.md`):
- 4 Lord (Divoratore, Tessitrice di Sogni, Re di Cenere, Custode Immoto) con nemesi; tu sei la Tessitrice, gli altri 3 sono IA.
- Disegno a 5 Sigilli (quest in città, da fare forzando un warlock o con un patto locale), Rito Finale, Ere, Cicatrici, Oblio, mondo persistente.
- Minaccia con bilanciamento dinamico: Osservato (tentazioni), Ostacolato (Cacciatori della nemesi), Braccato (Patto tra Lord).
- Presa: tetto dei patti che cresce col Potere guadagnato, i Sigilli e gli scontri vinti.
- Incrocio: due compagnie di Lord diversi si fermano a fissarsi; lo apri e lo guardi, o si risolve da solo dopo un mese di gioco.

**Narratore**: la simulazione decide i fatti e li passa come JSON; il testo lo scrivono i template (sempre disponibili) e il **narratore integrato** (un modello locale dentro il gioco, vedi sotto) lo riscrive per le cose che ti riguardano.

Contenuti di regole: solo **SRD 5.1/5.2 (CC-BY 4.0)**, nomi tradotti e rinominati.

## Avvio: titolo, slot e Racconto (gioco vecchio)

- **Schermata titolo**: Nuova partita, Continua, Opzioni, Esci e 3 slot di salvataggio (`fwp_slotN.json` in `Application.persistentDataPath`, il percorso è in Opzioni).
- **Salvataggi**: il file non contiene il mondo ma il seed e i comandi del giocatore con il tick in cui sono avvenuti. Al caricamento la simulazione (deterministica) li rigioca. Si salva da solo ogni giorno di gioco, con "Salva ed esci" e alla chiusura.
- **Racconto** (la modalità di default): scegli il primo patto tra 4 avventurieri alla locanda di Valcorna, introduzione a pagine (il tuo Lord, il tuo warlock, il Lord rivale), poi la prima preghiera (il Dono del Patto). Poi segui solo il tuo warlock: c'è un solo Lord rivale con un solo warlock e partono solo le compagnie guidate da un warlock.
- **Opzioni**: narratore template o integrato (con lo stato del modello), velocità iniziale (salvate in PlayerPrefs).

## Narratore integrato

Il testo lo scrivono subito i template; un piccolo modello linguistico che gira **dentro il gioco** (pacchetto [LLM for Unity](https://github.com/undreamai/LLMUnity), llama.cpp, Apache 2.0) riscrive poi le cose che ti riguardano: preghiere, eventi dei tuoi warlock, complotti scoperti. Il giocatore non installa niente: il modello è un file `.gguf` in `Assets/StreamingAssets`, che Unity copia nella build. Offline, nessuna API esterna. Se il modello non c'è o è lento si resta sui template.

1. Il pacchetto `ai.undream.llm` è nel manifest: Unity lo scarica da solo all'apertura (serve Git installato). Al primo avvio scarica anche la libreria nativa (LlamaLib).
2. Menu **FWP > Narratore > Scarica modello consigliato** (Qwen 3.5 4B, ~2,7 GB; licenza Apache 2.0). C'è anche il 2B, più leggero.
3. Play: in Opzioni il narratore è su **Integrato**; in alto il pulsante mostra lo stato ("si sveglia…", "integrato", "scrive…").

Dove scrive e con che regole:
- **A schermo prima di tutto**: coda con precedenze (ciò che stai guardando → preghiere → cronaca e segni).
- **Righe di colore** per carte, reliquie, missioni, evocazioni e ritratti degli eroi: scritte una volta e salvate (`fwp_narratore_comune.json` per carte ed evocazioni, `fwp_slotN_narratore.json` per il resto). Regole e numeri restano quelli del gioco.
- **Scheda fissa**: ogni personaggio porta al narratore le sue `regole_fisse` (indole, fanatismo, obbedienza imposta dal patto, diffidenza, marchi), le stesse che usa la simulazione. Se il testo del modello nomina persone fuori scena o contraddice l'indole, si tiene quello del gioco.

Il file del modello non va su git (è in `.gitignore`). Controllo di compilazione con la libreria: `git clone -b v3.0.3 https://github.com/undreamai/LLMUnity.git /tmp/LLMUnity && dotnet build tools/UnityCompileCheckLlm`.

## Scena di viaggio in 3D

Il gruppo in cammino si vede in un piccolo paesaggio 3D con gli sprite in pixel art (sole, ombre, acqua, sfocatura). Usa il pacchetto URP, che è nel manifest: alla prima apertura Unity lo scarica e `Editor/UrpSetup.cs` crea le sue impostazioni in `Assets/_Project/Rendering/` e passa il progetto allo spazio colore Linear. Se non parte da solo: menu **FWP > Grafica > Configura URP**. Nelle opzioni del gioco, **Scena di viaggio**: Alta, Bassa (senza sfocatura e aloni) o 2D (la scena di prima, usata anche se URP manca).

Il terreno lo genera `Core/World/Diorama.cs`, luci e nebbia per bioma sono in `DioramaMood.cs`, la parte Unity è in `Scripts/Game/Diorama/` e gli shader in `Resources/Diorama/`. `tools/UnityCompileCheck/UrpStubs.cs` contiene solo firme finte di URP per il controllo di compilazione fuori da Unity.

## Struttura

```
Assets/_Project/
  Scripts/Core/        simulazione in C# puro, niente Unity: mondo, eroi, battaglia, preghiere, Lord, eventi, narratore a template
  Scripts/Game/        Unity: avvio, GameController, UI Toolkit (layout D), narratore integrato
  Resources/UI/        foglio di stile e tema
  Resources/Sprites/   sprite pixel art (strisce di frame, indice in sprites_index.json)
  Editor/              importer degli sprite + menu "FWP > Genera animazioni sprite"
  Tests/EditMode/      test NUnit della simulazione
tools/CoreTests/       gli stessi test fuori da Unity: dotnet test tools/CoreTests
tools/Core/            la logica Core come assembly a parte, per far fallire i test su ciò che Unity non lascerebbe vedere
tools/fwp_sprites.py   generatore degli sprite
```

## Test

- In Unity: Window > General > Test Runner > EditMode > Run All.
- Da terminale (.NET 8): `dotnet test tools/CoreTests`.

## Numeri

Tutti i valori (costi, soglie, velocità, pericolo) sono provvisori e vanno tarati giocando.
