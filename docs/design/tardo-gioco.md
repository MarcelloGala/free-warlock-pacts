# Tardo gioco: Sigilli, Opere, corte, coalizioni

Scelte del 2026-12-20 (proposte 1, 2, 3, 6 della pagina sul tardo gioco). Numeri in `Resources/balance.json`, sono bozze.

## 1. Sigilli che non ti bloccano
- Il prezzo di un Sigillo dipende dal grado di Rinomanza (`sealCostByTier` 25/30/40/55/75/100/130), non dai Sigilli già compiuti.
- Cadere nell'Oblio (nessun warlock e Potere sotto il prezzo di un patto) costa l'ultimo Sigillo compiuto, non tutto il Disegno. Vale per tutti i Lord.

## 2. Opere del Lord (dal grado 3, una ogni 30 giorni)
| Opera | Costo | Effetto |
|---|---|---|
| Eclissi | 150 | Per 10 giorni la difesa di un luogo contro di te vale la metà |
| Sogno collettivo | 200 | +25 Influenza in ogni luogo abitato di un regno |
| Profezia | 120 | Svela tutte le trame dei rivali in corso |
| Carestia | 250 | Per 20 giorni le zone di un rivale rendono la metà |

## 3. Corte dei notabili (un favore ogni 30 giorni per notabile)
- Signore, 20: +30 Forza al tuo assedio nel suo regno.
- Mercante, gratis: +3 attrezzatura d'assedio, ma niente rendita per 15 giorni.
- Vescovo, 40: crociata contro un rivale nel suo regno: le sue zone perdono metà guarnigione, lui perde 30 Influenza.

## 6. Il mondo reagisce
- Da 6 zone i regni si coalizzano contro il Lord: ogni 20 giorni una crociata (Forza 40 + 12 per zona) sulla zona più debole.
- Respinta: guarnigione -30% e +8 Rinomanza. Persa: la zona torna libera.
- Sotto coalizione l'influenza cresce la metà. Sotto le 5 zone la coalizione si scioglie.

Le IA usano Opere e favori con le stesse regole (`AiLateGame`). Interfaccia: scheda "Opere" del negozio.
