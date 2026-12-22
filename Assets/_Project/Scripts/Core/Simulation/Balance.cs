using System;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>
    /// Tutti i numeri del bilanciamento in un posto solo. Il gioco li legge da Resources/balance.json all'avvio
    /// (se c'è), il simulatore di bilanciamento da un file a scelta; senza file valgono questi valori.
    /// Campi pubblici e tipi semplici, così JsonUtility di Unity e System.Text.Json li leggono uguali.
    /// Gli array per zona seguono l'ordine: disabitato, villaggio, città, castello, capitale.
    /// </summary>
    [Serializable]
    public sealed class Balance
    {
        /// <summary>I numeri in uso. Si cambiano prima di creare la partita.</summary>
        public static Balance Current = new Balance();

        // ---------------------------------------------------------------- Potere: entrate
        public int tributePerWarlock = 1;
        public int rivalBaseIncome = 1;
        /// <summary>Tributo di vittoria: (1 + carte / tributeCardsDivisor) × pericolo / tributeDangerDivisor.</summary>
        public float tributeCardsDivisor = 3f;
        public float tributeDangerDivisor = 4f;
        public float devotionTributeBonus = 1.25f;
        public int devotionTributeThreshold = 5;
        public int[] zoneIncome = { 1, 2, 3, 3, 6 };
        public int pillageDays = 5;
        public int sealReward = 20;
        /// <summary>Giorni di presenza per compiere un Sigillo.</summary>
        public int sealDays = 20;
        public int relicReward = 25;
        /// <summary>Giorni prima che la sfida di una reliquia scomparsa con un Cacciatore torni disponibile.</summary>
        public int relicReturnDays = 20;
        public int altarPerLevel = 2;
        public int ascensionReward = 50;
        public int revokeRefund = 3;

        // ---------------------------------------------------------------- Potere: uscite
        public int offerBase = 10;
        public int offerPerLevel = 2;
        /// <summary>Ogni warlock che hai già rende il patto successivo più caro.</summary>
        public int offerPerOwned = 15;
        /// <summary>Presa di partenza nel Racconto (poi cresce con il Potere guadagnato e i Sigilli).</summary>
        public int storyGripBase = 1;
        /// <summary>Quanti Lord rivali nel Racconto (1-3).</summary>
        public int storyRivals = 3;

        // ---------------------------------------------------------------- Rinomanza (gradi del Lord)
        /// <summary>Rinomanza per raggiungere ogni grado (0..6).</summary>
        public int[] renownTiers = { 0, 45, 130, 260, 470, 780, 1235 };
        /// <summary>Warlock massimi per grado (Presa).</summary>
        public int[] tierWarlocks = { 1, 2, 3, 4, 5, 7, 9 };
        /// <summary>Zone massime per grado.</summary>
        public int[] tierZones = { 0, 0, 1, 3, 6, 10, 15 };
        /// <summary>Grado minimo per prendere un luogo, per tipo: disabitato, villaggio, città, castello, capitale.
        /// Prima si gioca con le compagnie (come in Bannerlord), poi si conquista il mondo.</summary>
        public int[] tierForCategory = { 2, 3, 4, 4, 5 };
        /// <summary>Grado minimo per celebrare il Rito Finale.</summary>
        public int ritualMinTier = 4;
        /// <summary>Le Cicatrici tolgono al massimo questi posti di Presa, così un Lord caduto può sempre risalire.</summary>
        public int scarGripPenalty = 1;
        /// <summary>Notabili massimi per grado.</summary>
        public int[] tierNotables = { 1, 2, 3, 5, 7, 9, 12 };
        /// <summary>Grado minimo per tipo di notabile: signore, vescovo, mercante.</summary>
        public int[] tierForNotable = { 2, 1, 0 };
        public int renownSeal = 25;
        /// <summary>Conquista per tipo di luogo: disabitato, villaggio, città, castello, capitale.</summary>
        public int[] renownConquest = { 3, 6, 12, 12, 25 };
        public int renownClash = 12;
        public int renownRelic = 10;
        /// <summary>Vittoria di una compagnia con un tuo warlock: Pericolo diviso questo.</summary>
        public int renownVictoryDivisor = 2;
        public int renownEra = 60;

        // ---------------------------------------------------------------- avamposti e Rito
        /// <summary>Potenziare un avamposto: prezzo per tipo di luogo (disabitato, villaggio, città, castello, capitale) × livello da raggiungere.</summary>
        public int[] outpostCost = { 25, 35, 60, 60, 100 };
        public int outpostMaxLevel = 3;
        /// <summary>Guarnigione in più per livello (0.3 = +30%).</summary>
        public float outpostGarrison = 0.3f;
        /// <summary>Mantenimento al giorno per ogni livello di avamposto.</summary>
        public int outpostUpkeep = 2;
        /// <summary>Potere per far partire il Rito Finale con 5 Sigilli.</summary>
        public int ritualCost = 300;
        /// <summary>Respingere una compagnia di Cacciatori durante il Rito: prezzo base, cresce di questo ogni volta.</summary>
        public int ritualWardCost = 40;
        public int ritualWardStep = 20;

        // ---------------------------------------------------------------- notabili (signori, vescovi, mercanti)
        /// <summary>Patto con un notabile, per tipo: signore, vescovo, mercante (capitale +50%).</summary>
        public int[] notableCost = { 45, 40, 30 };
        /// <summary>Ogni notabile che hai già rende caro il successivo.</summary>
        public int notablePerOwned = 10;
        /// <summary>Mantenimento al giorno per tipo: signore, vescovo, mercante (il mercante si ripaga da solo).</summary>
        public int[] notableUpkeep = { 1, 1, 0 };
        public int merchantIncome = 1;
        public int merchantInfluence = 1;
        public int bishopInfluence = 4;
        public int notableLordInfluence = 1;
        /// <summary>Il signore col patto: +/- questa quota sulla difesa del suo luogo.</summary>
        public float notableLordDefense = 0.5f;
        public int pleaCost = 5;
        /// <summary>Quante volte nello stesso scontro una supplica può rialzare un eroe (poi solo la fuga).</summary>
        public int maxGracesPerBattle = 2;
        public int temptationCost = 8;
        public int intercessionCost = 10;
        /// <summary>Prezzo delle carte nelle preghiere per rarità: comune, raro, epico, leggendario.</summary>
        public int[] cardPrice = { 6, 10, 16, 26 };
        public int raiseMultiplier = 3;
        public int forceBase = 5;
        public int forcePerDifficulty = 2;
        public int forceMin = 3;
        /// <summary>Evocazioni, nell'ordine: goblin, lupi, ghoul, troll, viverna, negromante, lich.</summary>
        public int[] summonCost = { 6, 8, 12, 20, 30, 40, 60 };
        public int[] summonStrength = { 8, 11, 18, 32, 50, 65, 100 };

        // ---------------------------------------------------------------- livelli
        /// <summary>Esperienza per salire: xpPerLevel × livello attuale.</summary>
        public int xpPerLevel = 8;
        /// <summary>Esperienza per battaglia vinta: base + Pericolo × questo.</summary>
        public int xpVictoryBase = 2;
        public int xpVictoryPerDanger = 2;
        /// <summary>Esperienza al warlock che compie un Sigillo.</summary>
        public int xpSeal = 15;
        /// <summary>Esperienza al giorno per i warlock in viaggio o in missione (strada, fatica, scoperte).</summary>
        public int xpPerDayOnMission = 2;

        // ---------------------------------------------------------------- rischio e corruzione
        /// <summary>Rifiuto di base per indole: affamato, devoto, calcolatore, tormentato.</summary>
        public double[] baseRefusal = { 0.05, 0.03, 0.15, 0.30 };
        /// <summary>Quanto pesa cosa gli chiedi, per personalità (affamato, devoto, calcolatore, tormentato).</summary>
        public double[] refuseSeal = { 0, -0.03, 0.10, 0.15 };
        public double[] refuseRelic = { -0.05, 0, -0.05, 0.10 };
        public double[] refuseSiege = { -0.05, 0, 0, 0.25 };
        public double[] refuseIntercept = { 0, 0, 0.05, 0.20 };
        public double[] refuseInvestigate = { -0.05, -0.05, -0.05, -0.10 };
        /// <summary>Cosa sta facendo: in avventura con i suoi, o già in un'altra tua missione.</summary>
        public double refuseOnAdventure = 0.15;
        public double refuseOnYourMission = 0.25;
        /// <summary>La missione è sopra il suo livello consigliato.</summary>
        public double refuseUnderLevel = 0.15;
        /// <summary>Probabilità che il gruppo lo segua, per personalità, più questo per ogni punto di modificatore di Carisma.</summary>
        public double[] followChance = { 0.35, 0.25, 0.50, 0.60 };
        public double followPerCharisma = 0.05;
        /// <summary>Bonus a colpire e alla CA del gruppo convinto, per personalità del warlock che lo guida.</summary>
        public int[] convincedBonus = { 1, 1, 1, 2 };
        public double refusalPerStress = 0.025;
        public double refusalPerDistrust = 0.02;
        public double refusalPerDevotion = 0.02;
        public double refusalPerDominion = 0.04;
        public int stressBreakdown = 18;

        // ---------------------------------------------------------------- conquista
        public int[] garrison = { 8, 25, 60, 70, 140 };
        public int[] walls = { 0, 0, 1, 2, 3 };
        /// <summary>Quante zone si tengono senza spese; ognuna in più costa zoneUpkeep Potere al giorno.</summary>
        public int zonesFree = 2;
        public int zoneUpkeep = 1;
        /// <summary>Ogni tante zone in più il mantenimento di quella dopo sale di 1 (0 = fisso).</summary>
        public int zoneUpkeepStep = 2;
        /// <summary>Giorni di fila senza pagare il mantenimento prima che la zona più debole si ribelli.</summary>
        public int zoneUnpaidRevolt = 5;
        /// <summary>Difesa in più di ogni luogo da prendere, per ogni zona che l'attaccante possiede già.</summary>
        public int defensePerOwnedZone = 15;
        /// <summary>Benedizione Stendardo: +1 Potere al giorno ogni N zone.</summary>
        public int stendardoZonesPerPower = 3;

        // ---------------------------------------------------------------- rivale
        public double rivalSchemeChance = 0.25;
        public int rivalSchemesBase = 2;
        public int rivalSchemesPowerStep = 200;
        public int rivalSchemesMax = 4;
        /// <summary>Quando il rivale ha più di questo Potere, lo spende in guardiani sulle sue zone.</summary>
        public int rivalGuardAbove = 150;

        // Legami e bivacchi.
        /// <summary>Giorni minimi tra un bivacco e l'altro: nascono solo dopo momenti importanti, e non sempre.</summary>
        public int campfireMinGap = 6;
        /// <summary>Probabilità che un momento importante diventi un bivacco.</summary>
        public float campfireChance = 0.6f;
        /// <summary>Un viaggio è lungo da questi giorni in su.</summary>
        public int campfireLongTrip = 4;
        /// <summary>Una battaglia è importante se il Pericolo supera di tanto il livello medio della compagnia.</summary>
        public int campfireBattleDanger = 2;
        /// <summary>Dopo quanti giorni un bivacco senza risposta si chiude col silenzio.</summary>
        public int campfireExpireDays = 2;
        /// <summary>Probabilità in più di essere seguito negli ordini, per punto di legame medio coi compagni.</summary>
        public float bondFollowPerPoint = 0.03f;
        /// <summary>In più se tra i compagni c'è chi gli deve la vita (e altrettanto per chi lo ama).</summary>
        public float bondFollowDebt = 0.15f;
        /// <summary>Legame minimo perché un compagno diventi candidato al patto.</summary>
        public int bondPactThreshold = 5;
        /// <summary>Sconto sul patto per un compagno con un legame forte con un tuo warlock.</summary>
        public float companionPactDiscount = 0.5f;

        // Scorte: mostri evocati che seguono un warlock (come le truppe di Bannerlord).
        /// <summary>Mantenimento al giorno per tipo di mostro (stesso ordine di SummonKind.All).</summary>
        public int[] escortUpkeep = { 1, 1, 1, 2, 2, 3, 4 };
        /// <summary>Quante scorte può avere ogni warlock, per grado di Rinomanza.</summary>
        public int[] tierEscorts = { 1, 1, 2, 2, 3, 4, 5 };
        /// <summary>Le IA assoldano scorte solo con il Potere oltre questa riserva...</summary>
        public int escortReserve = 120;
        /// <summary>...e finché il mantenimento delle scorte resta sotto questa quota della rendita media.</summary>
        public float escortIncomeShare = 0.75f;

        /// <summary>Pesi della pool degli scontri d'avventura: facile, medio, difficile, letale (la minaccia del luogo li sposta in alto).</summary>
        public double[] encounterWeights = { 0.40, 0.40, 0.19, 0.01 };
        /// <summary>Quota massima di scontri letali anche nelle regioni più minacciose.</summary>
        public double encounterLethalMax = 0.04;
        /// <summary>Riposo breve tra uno scontro e l'altro della stessa avventura: quota dei PF massimi recuperata.</summary>
        public double shortRestHeal = 0.25;
        /// <summary>Riposo lungo in viaggio: quanto dura (giorni) e sotto che frazione di PF qualcuno deve essere per fermarsi.</summary>
        public double longRestDays = 0.5;
        public double longRestBelow = 0.75;

        // Pozioni di guarigione (SRD 5.2): 2d4+2, 4d4+4, 8d4+8, 10d4+20.
        /// <summary>Da che livello si porta ogni tipo: guarigione, maggiore, superiore, suprema.</summary>
        public int[] potionLevels = { 1, 5, 11, 17 };
        /// <summary>Quante se ne portano al massimo, nella stessa fascia di livello.</summary>
        public int[] potionCap = { 1, 2, 3, 4 };
        /// <summary>Si beve sotto questa frazione di PF.</summary>
        public double potionDrinkBelow = 0.4;
        /// <summary>Pozioni ricomprate per ogni giorno (o sosta) in un luogo abitato.</summary>
        public int potionRestock = 1;
        /// <summary>Probabilità di trovarne una dopo uno scontro vinto.</summary>
        public double potionLoot = 0.15;

        // Tardo gioco: Opere del Lord, favori dei notabili, coalizioni dei regni.
        /// <summary>Prezzo di un Sigillo per grado di Rinomanza (non più per Sigilli già compiuti).</summary>
        public int[] sealCostByTier = { 25, 30, 40, 55, 75, 100, 130 };
        /// <summary>Opere, nell'ordine: Eclissi, Sogno, Profezia, Carestia.</summary>
        public int[] workCost = { 150, 200, 120, 250 };
        public int workMinTier = 3;
        /// <summary>Giorni tra un'Opera e la successiva dello stesso Lord.</summary>
        public int workCooldown = 30;
        public int eclipseDays = 10;
        /// <summary>Quota di difesa persa sotto Eclissi.</summary>
        public float eclipseDefense = 0.5f;
        public int dreamInfluence = 25;
        public int famineDays = 20;
        /// <summary>Rendita delle zone sotto Carestia.</summary>
        public float famineFactor = 0.5f;
        /// <summary>Favori per tipo di notabile: signore, vescovo, mercante.</summary>
        public int[] favorCost = { 20, 40, 0 };
        public int favorCooldown = 30;
        public int favorLevy = 30;
        public int favorFinance = 3;
        public int favorMerchantPause = 15;
        public int favorCrusadeInfluence = 30;
        /// <summary>Zone da cui i regni si coalizzano contro un Lord.</summary>
        public int coalitionZones = 6;
        /// <summary>Giorni tra una crociata e l'altra.</summary>
        public int coalitionEvery = 20;
        public int coalitionBase = 40;
        public int coalitionPerZone = 12;
        /// <summary>Sotto coalizione l'influenza del Lord cresce di questa quota.</summary>
        public float coalitionInfluence = 0.5f;
        public int renownCrusadeRepelled = 8;

        public static int At(int[] values, int index) =>
            values == null || values.Length == 0 ? 0 : values[Math.Max(0, Math.Min(values.Length - 1, index))];
        public static double At(double[] values, int index) =>
            values == null || values.Length == 0 ? 0 : values[Math.Max(0, Math.Min(values.Length - 1, index))];
    }
}
