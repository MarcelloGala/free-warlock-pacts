# Bivacchi, legami e il secondo patto

Obiettivo (deciso da Tosca, 2026-12-20): il primo anno fa affezionare il giocatore a UN party, attraverso i dialoghi.
Più avanti il gioco si allarga a tanti party e tanti warlock, e i nuovi warlock nascono dai compagni conosciuti.

## Legami (Core/Simulation/Simulation.Bonds.cs)
- Ogni coppia di personaggi ha una simpatia da -10 (rivali) a +10 (amici), un debito di vita (chi deve a chi) e l'amore.
- Salgono: vittorie insieme (+1 a coppia), chi finisce a terra deve la vita al compagno più forte (+2, debito), seguire il warlock in un ordine (+1); lasciarlo solo -1.
- Effetti: probabilità di seguire il warlock negli ordini +3% per punto di simpatia media; +15% se un compagno gli deve la vita, +15% se lo ama.
- Morte: chi lo amava Stress +6 e un ricordo di vendetta; un amico Stress +3.

## Bivacchi (Simulation.Campfire.cs, Game/UI/CampfireDialog.cs)
- Solo dopo un momento importante: battaglia dura (qualcuno a terra o morto, agguato, guardiani, scontro tra compagnie, nemico forte), missione finita (anche sconfitta), viaggio di 4+ giorni. Non più di uno ogni 6 giorni e solo nel 60% dei casi.
- Argomento, dal più pesante: lutto, marchio nuovo, compagno che chiede il patto, debito di vita, lite, confidenza, paura del Lord.
- 3-5 battute scritte dal gioco; il narratore integrato può riscriverle (stesso senso, regole fisse dei personaggi).
- Il mondo si ferma finché la scena è aperta. Senza risposta in 2 giorni (solo fuori da Unity) vale il silenzio.

## Il sussurro del Lord
- Sostieni (legame +2), Dividi (legame -3, Dominio +1; in una lite il compagno può andarsene), Consola (dipende dall'indole),
  Avvicina (diventano innamorati), Offri il patto / Respingi, Silenzio (Devoti e Affamati: Devozione -1; gli altri: Diffidenza -1).
- Ogni opzione mostra in chiaro cosa cambia.

## Il secondo patto
- Un compagno con legame >= 5 con un tuo warlock (stesso party) è "candidato": il patto costa il 50% in meno.
- Al bivacco ti chiede il patto; le IA dei rivali preferiscono anche loro i compagni legati.

Numeri: bozze di Claude in balance.json.
