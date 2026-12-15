# Free Warlock Pacts

Gestionale roguelike in Unity 6. Sei un'antica entità che concede **patti** a stravaganti avventurieri: loro combattono da soli in scontri a turni generati a caso, tu controlli solo i patti e raccogli la **Fede** che ti rendono.

## Stato attuale (milestone 1)

- Scheletro del progetto Unity 6 (`Assets/_Project`, assembly definition separati).
- Modello dati: `Pact` (Dono / Prezzo / Tributo / Clausola, 5 scuole), `Follower`, `Stats`, `StatModifier`, `Party`.
- Auto-battle a turni (`BattleSimulator`): ordine per Velocità, bersagli casuali, critici, limite di round.
- Scontri casuali che scalano con la profondità (`EncounterGenerator`).
- Loop di run minimale (`RunState`): scontri sempre più duri finché il party cade; ogni vittoria rende Fede.
- ScriptableObject per creare patti e archetipi dall'editor.
- 15 test NUnit sulla logica.

Senza patti un party casuale di 3 arriva in media a profondità ~4 (su 500 seed). I numeri sono provvisori.

## Struttura

```
Assets/_Project/
  Scripts/Core/    logica pura C#, nessuna dipendenza da UnityEngine
  Scripts/Data/    ScriptableObject (PactDefinition, FollowerArchetypeDefinition)
  Scripts/Debug/   BattleDebugRunner: simula una run e la stampa in Console
  Tests/EditMode/  test NUnit (Test Runner di Unity)
tools/CoreTests/   progetto dotnet per eseguire gli stessi test fuori da Unity
```

## Come aprirlo

1. Unity Hub > Add > seleziona questa cartella, con un editor Unity 6 (LTS).
2. Al primo avvio Unity genera `ProjectSettings/`, `.meta` e `Library/`. Committa `ProjectSettings/` e i `.meta` (non `Library/`).
3. Crea un GameObject vuoto, aggiungi `BattleDebugRunner`, premi Play: in Console vedi la run.
4. Per creare un patto: tasto destro in Project > Create > Free Warlock Pacts > Patto, poi trascinalo in `Pacts For Everyone` del runner.

## Test

- In Unity: Window > General > Test Runner > EditMode > Run All.
- Da terminale (serve .NET 8 SDK): `dotnet test tools/CoreTests`.
