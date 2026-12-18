# Evocazioni, controllo delle zone e assedi

Stato: bozza (18/12/2026). L'idea è di Tosca; i numeri sono una prima proposta di Claude, da rivedere giocando.
Le Benedizioni sono diventate doni in stile roguelike (sezione 6).

## 1. Evocazioni: i mostri del nostro mondo

Le Evocazioni non chiamano più nuovi avventurieri: il Lord strappa mostri dal suo mondo e li manda a fare qualcosa.
Ogni mostro ha un costo in Potere e una **Forza**, un numero unico che dice quanto pesa in uno scontro.

| Mostro | Potere | Forza |
|---|---|---|
| Sciame di goblin | 6 | 8 |
| Branco di lupi | 8 | 11 |
| Ghoul affamati | 12 | 18 |
| Troll | 20 | 32 |
| Viverna | 30 | 50 |
| Negromante | 40 | 65 |
| Lich | 60 | 100 |

Un mostro si evoca sempre per un compito, con 4 usi:

1. **Agguato**: attacca un party in viaggio. Si combatte la solita battaglia a turni d20. Se il party vince, riprende la strada (e guadagna esperienza). Se perde, la missione salta.
2. **Guardia**: presidia una zona per 30 giorni. Qualunque party di un altro Lord che arriva lì (per un Sigillo, una reliquia, un assedio) deve prima battere i guardiani. Se la zona è tua, la Forza dei guardiani si somma alla sua difesa.
3. **Influenza**: semina terrore o culto in un luogo abitato per 20 giorni, e ogni giorno alza la tua Influenza lì. L'Influenza abbassa la difesa contro di te (fino a −50%). Quando arriva a 100 la zona si ribella e passa a te senza combattere. Senza presenza cala di 1 al giorno.
4. **Reclamare**: un luogo disabitato (rovine, dungeon, caverne) si prende con i soli mostri, se la loro Forza supera la difesa del luogo. Il mostro poi resta lì di guardia.

## 2. Controllo delle zone

Ogni luogo della mappa può avere un padrone: un Lord.

| Tipo | Guarnigione | Mura | Potere al giorno |
|---|---|---|---|
| Disabitato (rovine, dungeon, caverna) | 8 + Pericolo/2 | 0 | 1 |
| Villaggio, porto | 25 | 0 | 2 |
| Città | 60 | 1 | 4 |
| Castello | 70 | 2 | 3 |
| Capitale del regno | 140 | 3 | 8 |

- **Difesa** = Guarnigione × (1 + 0,25 × Mura) + Forza dei guardiani, meno lo sconto dell'Influenza dell'attaccante.
- Nei luoghi disabitati la guarnigione sono i mostri che ci vivono: più alto il Pericolo, più costa prenderli.
- Dopo una conquista la guarnigione riparte da un quarto e ricresce del 5% al giorno.
- Le zone tue rendono Potere ogni giorno e il loro Pericolo scende più in fretta.

## 3. Assedi (come nei Total War)

I luoghi abitati si prendono solo con un **assedio guidato da un tuo warlock**. Le evocazioni lo aiutano.

1. **Inizio**: ordini a un warlock di assediare un luogo. Lascia il party (+Diffidenza come per gli altri ordini) e ci va.
2. **Forza d'attacco** = Forza del warlock (6 × livello + 4 × doni del patto + 2 × marchi) + Forza dei mostri che evochi come rinforzi.
3. **Ogni giorno d'assedio**:
   - le provviste del luogo calano; finite le provviste, la guarnigione perde il 10% al giorno (logoramento);
   - gli assedianti costruiscono 1 macchina d'assedio (arieti, torri).
4. **Assalto**: lo decidi tu, ma con le mura servono tante macchine quante sono le mura. Senza mura puoi assaltare subito.
5. **Sortita**: se il difensore è molto più forte (1,5 volte), può uscire ad attaccarti per primo.
6. **Risoluzione automatica**: la probabilità di vittoria è A² / (A² + D²), con A = attacco e D = difesa. Le perdite sono proporzionali alla forza dell'avversario.
   - Se vinci: la zona è tua, il warlock guadagna esperienza e 2 di Stress, e i mostri sopravvissuti restano di guardia. Fai anche un saccheggio, pari a 5 giorni di rendita.
   - Se perdi: i mostri muoiono, il warlock torna ferito con 4 di Stress e l'assedio finisce.

Provviste iniziali: 2 + 2 × Mura (+3 per le capitali). Una capitale va quindi presa con pazienza o con un esercito enorme.

## 4. I Lord rivali

I rivali usano le stesse regole: reclamano rovine, mettono guardiani dove ti servono (Sigilli, reliquie), tendono agguati ai tuoi party, spargono Influenza e ogni tanto assediano un villaggio col loro warlock. Possono assediare anche le tue zone.

## 5. Reliquie come oggetti

Le sfide delle reliquie **si richiedono da ovunque**:
- si apre la schermata dei party, che elenca i party in giro e i tuoi warlock da soli;
- puoi mandare solo quelli su cui hai abbastanza **influenza**: 15 + 5 × Pericolo (una reliquia di pericolo 6 ne vuole 45);
- l'influenza su un party è il legame con il tuo warlock (40 + 2 × Devozione + 4 × Dominio − Diffidenza), oppure la tua Influenza nel luogo dove si trova (60 se il luogo è tuo);
- i party con un warlock di un altro Lord non prendono ordini da te;
- paghi Potere anche se rifiutano;
- il tuo warlock può rifiutare e ricevere un marchio, mentre un party senza patto può solo dire di no;
- chi accetta molla quello che stava facendo e parte.

Il premio è un **oggetto**, di 3 tipi:

| Tipo | Cosa fai | Effetto |
|---|---|---|
| Da indossare | la porta addosso il warlock che l'ha presa | + attacco, + Potere al giorno, + tributo (potenzia il patto) |
| Da riportare | il warlock la porta in un luogo tuo o dove hai almeno 30 di Influenza | un potere permanente del Lord (Altare delle offerte, Occhio insonne) |
| Da custodire | il warlock la porta in una rovina tua | + Potere al giorno finché la rovina è tua. Chi prende la rovina prende la reliquia |

Le reliquie del mondo sono 6:
- la Campana annegata (da riportare);
- il Calice delle offerte (da custodire);
- la Lingua del profeta (da indossare);
- l'Altare spezzato (da riportare);
- l'Occhio del gigante (da indossare);
- il Cuore di palude (da custodire).

Se chi porta una reliquia muore o perde il patto, la reliquia torna nel suo luogo e la sfida si riapre. I rivali puntano per prime le rovine dove sono custodite reliquie altrui.

## 6. Benedizioni in stile roguelike

Le vecchie benedizioni a pagamento (cura, furia, scudo, calma) non ci sono più. Al loro posto ci sono i **doni**:
- dopo ogni Sigillo compiuto o luogo conquistato peschi 3 carte a caso e ne tieni 1, per sempre;
- le carte sono passivi del Lord e non escono più se le hai già;
- la scheda Benedizioni si illumina quando c'è una scelta in sospeso;
- anche i rivali pescano, e scelgono a caso.

| Dono | Effetto |
|---|---|
| Fame di anime | +1 Potere al giorno per warlock |
| Decima | tributo delle vittorie +25% |
| Stendardo oscuro | +1 Potere al giorno per zona |
| Mura d'ombra | difesa delle tue zone +25% |
| Ariete d'ossa | 2 macchine d'assedio al giorno |
| Carestia | chi assedi ha 2 giorni di provviste in meno |
| Richiamo profondo | evocazioni -20% |
| Carne del mondo | mostri +25% Forza |
| Guardiani eterni | guardie per il doppio dei giorni |
| Mille sussurri | Influenza +50% più veloce |
| Mano sul cuore | -1 Diffidenza ai warlock ogni 10 giorni |
| Pelle di pietra | warlock +1 per colpire |
| Sangue freddo | Stress -1 in più al giorno |
| Occhio del sovrano | reliquie: -3 Potere e -10% rifiuto |

## 7. Patti in stile roguelike

Le preghiere dei warlock sono un draft:
- ogni preghiera mostra 3 carte, tutte positive; la prima è quella che chiede, le altre due sono alternative;
- Concedi gli dà la carta scelta;
- Rilancia gli dà la carta scelta potenziata (costa il triplo e sale la Brama);
- Taci non dà niente.

Sono spariti Concedi col Prezzo, i Prezzi e Sostituisci. Anche la Supplica fa scegliere tra 3 aiuti. Ogni patto nuovo, tuo o dei rivali, parte subito con la scelta del Dono del Patto.

Il lato negativo del patto arriva **solo dalle missioni rifiutate**: Dominio, marchi di corruzione, giudizio.

## 8. Da decidere più avanti
- I numeri di questa pagina, dopo averli provati.
- Se gli assedi vanno mostrati come battaglia vera e propria invece che risolti in automatico.

## 9. Il rivale si fa sentire (trame)

- **Rancore** (0-100) di ogni Lord rivale verso di te: +1 ogni 3 giorni, +4 quando prendi una zona libera, +15 se la togli a lui, +10 per un tuo Sigillo, +8 per una tua reliquia, +10 se vinci un Incrocio contro di lui.
- Dal giorno 8, ogni giorno il rivale può **tramare** (5% + Rancore/600), una trama alla volta e mai mentre un suo cacciatore è in giro.
- La trama è **annunciata** nella Cronaca e nel Briefing 2-5 giorni prima, con un consiglio su come reagire.
- Tipi:
  - **Agguato**: mostri evocati sulla tua compagnia in viaggio.
  - **Assedio**: una tua zona. Le rovine le prende con i mostri, i luoghi abitati con un assedio guidato dal suo warlock.
  - **Furto**: una tua reliquia. Se la porta un warlock, lo fa intercettare; se è custodita, prende la rovina.
  - **Caccia** (Rancore 20+): il suo warlock va ad aspettare il tuo dove è diretto. Quando si incontrano nasce un **Incrocio**, che puoi aprire e guardare dall'alto.
- Se il bersaglio non è pronto la trama aspetta fino a 4 giorni, poi cade. Un cacciatore rinuncia dopo 20 giorni.
- **Incroci e reliquie**: chi muore in un Incrocio lascia le reliquie al warlock avversario ancora in piedi. Vale anche quando sei tu a vincere.
