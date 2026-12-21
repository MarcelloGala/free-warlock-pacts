# Mappa su misura

La mappa del mondo è ora fatta di **dati**. Il gioco ne ricava l'immagine; non è più un'immagine fissa.

## Dati (world.json)
- `grid`: 480×335 celle. Ci sono quattro livelli in RLE con l'alfabeto di `WorldGrid.Alphabet`:
  - **altezza**: va da 0 a 63. Sotto `levels.sea` c'è acqua; da `hill` ci sono le colline e da `mountain` le montagne.
  - **bioma**: è l'indice in `biomes`.
  - **regno**: 0 vuol dire terre selvagge; gli altri valori seguono l'ordine di `kingdoms`.
  - **fiume**: dice se nella cella c'è un fiume.
- `biomes`: per ogni bioma ci sono colore, alberi e `habitat`, cioè il tipo di luogo usato per scegliere i mostri.
- `sites`, `roads` e `kingdoms` sono come prima.

## Province
`WorldGrid.ComputeProvinces` assegna ogni cella di terra al luogo più vicino "a piedi":
- il passo dritto costa 2, quello in diagonale 3;
- colline, montagne e fiumi costano di più;
- il mare non si attraversa.

Ogni regione riceve `Biome`, cioè il bioma più diffuso nella sua provincia, e `Habitat`:
- villaggi e porti prendono i mostri del paesaggio intorno;
- una provincia montuosa per almeno un terzo usa i mostri di Monti;
- città, cripte, rovine e grotte tengono i propri mostri.

## Disegno
`TerrainPainter` disegna il terreno, la vista dei regni e la maschera degli alberi. L'editor usa lo stesso algoritmo in JavaScript e i due danno pixel identici, verificati sulla mappa attuale.

`ProvinceOverlay` (nella UI) aggiunge sopra il terreno due cose:
- i confini delle province, colorati con il Lord che le possiede;
- la nebbia di guerra.

## Nebbia di guerra
- `GameState.Visited` contiene i luoghi dove sono stati i warlock o le compagnie del giocatore, più i luoghi che possiede.
- `GameState.Discovered` contiene quelli visitati più i loro vicini lungo le strade.
- Tutto il resto è coperto: terreno, icone, strade, alberi e compagnie degli altri.
- La nebbia è solo grafica e non cambia la simulazione.

## Editor
`tools/mappa/editor/editor.html` è il sorgente. `costruisci.py` crea `editor-mappa.html`, che contiene world.json e le icone.

Si può fare:
- dipingere biomi, rilievi e mare, fiumi e regni (con pennello o secchiello);
- aggiungere, spostare e modificare i luoghi;
- collegare le strade (diventano rotte via mare da sole quando attraversano il mare);
- generare un terreno casuale;
- annullare e ripetere.

Il pulsante Salva produce `world.json`, da mettere in `Assets/_Project/Resources/Map/`.

Attenzione: un salvataggio rigioca i comandi sulla mappa attuale. Se la mappa cambia, i salvataggi vecchi possono andare in modo diverso.
