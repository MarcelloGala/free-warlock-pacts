# Generatore di scontri (SRD)

## Bestiario
- 325 mostri SRD 5.1 (CC-BY-4.0, Wizards of the Coast), dati dal pacchetto npm `dnd5-srd`.
- Nomi tradotti in italiano (`tools/srd/nomi_it.py`), codice generato da `tools/srd/genera_mostri.py` in `Core/Combat/SrdMonsters.g.cs`.
- 260 ostili usati negli scontri; ogni mostro ha i luoghi dove vive (valle, cripta, porto, bosco, città, monti, palude, rovine).
- I mostri SRD tengono i loro PF, CA, attacchi e competenza da GS: niente scaling per pericolo.

## Budget (SRD 5.2, Dungeon Master)
- XP per personaggio a livello 1-20 per difficoltà Bassa/Moderata/Alta, moltiplicato per i membri del party.
- Livelli del gioco: Facile = Bassa, Media = Moderata, Difficile = Alta, Letale = Alta × 1,5.
- Costruzione: un capo (XP ≤ budget, GS ≤ livello max +3), poi gregari dello stesso tipo, max 6 nemici.

## Pool pesata
- Pesi base (balance.json `encounterWeights`): Facile 40%, Media 40%, Difficile 19%, Letale 1% (scelta utente).
- Ogni 25 punti di Minaccia della regione (+25 se un compagno è caduto) spostano il 20% del peso "facile" verso Difficile (90%) e Letale (10%). Tetto letale 4% (`encounterLethalMax`).

## Reliquie: scontri preimpostati
Guardiani fissi; il livello consigliato si ricava dagli XP dei guardiani (budget Alto, party da 4) +1.
- Porto: merrow, 2 sahuagin
- Cripte: ghast, 3 ghoul
- Bosco: megera verde, 2 alberi risvegliati, 2 ettercap
- Rovine: 2 spettri, 2 wight, mummia
- Picchi: gigante delle nuvole, gigante di pietra, 2 ogre
- Palude: idra, 3 uomini lucertola, megera verde

## Ritmo ritarato
- `sealDays` 12 → 20; soglie di Rinomanza ×1,3 = {0,45,130,260,470,780,1235}.
- Sim 3 anni (100 semi): Medio vince un'Era 14%, la perde 19%; tier 2 + 1 zona a d360, tier 4 + 5 zone a d1080.

## Limiti noti
- Solo 5 sprite di mostri: gli altri usano la sprite della famiglia tinta col colore del tipo.
- Crediti SRD CC-BY da aggiungere nella schermata titoli del gioco.
