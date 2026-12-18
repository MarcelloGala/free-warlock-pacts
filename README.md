# Free Warlock Pacts

Gestionale roguelike in Unity 6. Sei un antico Lord che concede **patti** a stravaganti avventurieri. Loro vivono, viaggiano e combattono da soli in un mondo che va avanti anno dopo anno; tu puoi solo **rispondere alle loro preghiere**, spendere Potere e dare ordini che li fanno diffidare di te. Altri 3 Lord fanno lo stesso, e vogliono il mondo per sé.

## Come provarlo

1. Unity Hub > Add > questa cartella, editor **Unity 6**.
2. Apri qualsiasi scena (anche quella vuota) e premi **Play**: il gioco si avvia da solo (`GameBootstrap`).
3. Al primo avvio Unity genera `ProjectSettings/`, i `.meta` e `Library/`: committa i primi due.

Non serve configurare scene, prefab o asset: la UI è costruita da codice (UI Toolkit) con il foglio di stile in `Resources/UI/FwpStyles.uss`.

## Cosa c'è (milestone 2)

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

**Narratore**: la simulazione decide i fatti e li passa come JSON; il testo lo scrivono i template (sempre disponibili) o un **LLM locale** via Ollama (pulsante "Narratore" in alto). Se Ollama non risponde si torna ai template da soli.

Contenuti di regole: solo **SRD 5.1/5.2 (CC-BY 4.0)**, nomi tradotti e rinominati.

## Avvio: titolo, slot e Racconto

- **Schermata titolo**: Nuova partita, Continua, Opzioni, Esci e 3 slot di salvataggio (`fwp_slotN.json` in `Application.persistentDataPath`, il percorso è in Opzioni).
- **Salvataggi**: il file non contiene il mondo ma il seed e i comandi del giocatore con il tick in cui sono avvenuti. Al caricamento la simulazione (deterministica) li rigioca. Si salva da solo ogni giorno di gioco, con "Salva ed esci" e alla chiusura.
- **Racconto** (la modalità di default): scegli il primo patto tra 4 avventurieri alla locanda di Valcorna, introduzione a pagine (il tuo Lord, il tuo warlock, il Lord rivale), poi la prima preghiera (il Dono del Patto). Poi segui solo il tuo warlock: c'è un solo Lord rivale con un solo warlock e partono solo le compagnie guidate da un warlock.
- **Opzioni**: narratore template o Ollama, modello Ollama, velocità iniziale (salvate in PlayerPrefs).

## LLM locale (facoltativo)

1. Installa [Ollama](https://ollama.com) e scarica un modello: `ollama pull llama3.1:8b`.
2. Lascia Ollama aperto (ascolta su `127.0.0.1:11434`).
3. In gioco premi "Narratore: template" per passare a "LLM locale". Il modello si cambia sul componente `GameController`.
4. Se in Console vedi "Insecure connection not allowed": Project Settings > Player > Other Settings > **Allow downloads over HTTP** = Always allowed.

## Struttura

```
Assets/_Project/
  Scripts/Core/        simulazione in C# puro, niente Unity: mondo, eroi, battaglia, preghiere, Lord, eventi, narratore a template
  Scripts/Game/        Unity: avvio, GameController, UI Toolkit (layout D), narratore Ollama
  Resources/UI/        foglio di stile e tema
  Resources/Sprites/   sprite pixel art (strisce di frame, indice in sprites_index.json)
  Editor/              importer degli sprite + menu "FWP > Genera animazioni sprite"
  Tests/EditMode/      test NUnit della simulazione
tools/CoreTests/       gli stessi test fuori da Unity: dotnet test tools/CoreTests
tools/fwp_sprites.py   generatore degli sprite
```

## Test

- In Unity: Window > General > Test Runner > EditMode > Run All.
- Da terminale (.NET 8): `dotnet test tools/CoreTests`.

## Numeri

Tutti i valori (costi, soglie, velocità, pericolo) sono provvisori e vanno tarati giocando.
