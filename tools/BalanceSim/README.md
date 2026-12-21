# Simulatore di bilanciamento

Gioca da solo centinaia di partite (senza Unity) con 3 giocatori finti e scrive i numeri in CSV.

## Uso

```
dotnet run -c Release --project tools/BalanceSim -- --seeds 200 --days 365
python3 tools/balance_report.py bilanciamento/
```

- `bilanciamento/giorni.csv`: ogni 5 giorni, per te e per il rivale: Potere, entrate e uscite per voce (`in_*`, `out_*`), livello, stress, Devozione, Diffidenza, Dominio, marchi, zone, Sigilli, trame, morti.
- `bilanciamento/partite.csv`: una riga per partita (primo Sigillo, prima conquista, primo marchio, Ere vinte/perse...).
- `bilanciamento/balance_usato.json`: i numeri usati.
- `rapporto.md` e `curve.png` (dallo script Python, serve matplotlib): confronto con le curve obiettivo.

Opzioni: `--seeds`, `--days`, `--every`, `--out`, `--styles Passivo,Medio,Aggressivo`, `--mode racconto|sandbox`,
`--balance file.json` (prova numeri diversi senza toccare il gioco), `--world`.
`FWP_TRACE=1` stampa lo stato del tuo warlock ogni 5 giorni.

## I giocatori finti

- **Passivo**: risponde solo alle salite di livello, alle Suppliche e all'Ascensione; non conquista, non impone missioni.
- **Medio**: concede i doni se ha il doppio del costo, manda il warlock ai Sigilli, prende rovine (da 60 Potere),
  assedia villaggi (da 200), impone reliquie ogni 10 giorni se il livello basta, apre gli Incroci.
- **Aggressivo**: come il medio ma spende appena può, assedia anche città, impone reliquie ogni 5 giorni, punisce sempre.

## I numeri

Tutti i numeri sono in `Assets/_Project/Resources/balance.json` (classe `Core/Simulation/Balance.cs`).
Se manca un campo vale il default del codice. Attenzione: i salvataggi sono seme + comandi rigiocati,
quindi cambiare `balance.json` cambia anche come si ricaricano le partite salvate prima.
