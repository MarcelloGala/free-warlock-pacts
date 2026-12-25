using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Simulation
{
    public enum PartyState
    {
        Viaggio,
        Pausa,
        Battaglia,
        /// <summary>Fermo in un Incrocio: aspetta che il Lord apra lo scontro.</summary>
        Fermo,
        /// <summary>Sul luogo di un Sigillo o del Rito: resta lì finché non finisce.</summary>
        Presidio,
        Finita
    }

    public enum MissionType
    {
        Avventura,
        Sigillo,
        Cacciatori,
        Intercetta,
        Rito,
        /// <summary>Una sfida imposta dal Lord per conquistare una reliquia.</summary>
        Reliquia,
        /// <summary>Un warlock va ad assediare un luogo abitato.</summary>
        Assedio,
        /// <summary>Un warlock porta una reliquia a un luogo del suo Lord.</summary>
        Consegna,
        /// <summary>Un warlock va a indagare in un luogo: può scoprire i complotti dei rivali.</summary>
        Indagine
    }

    /// <summary>Scontro fuori missione: un agguato di mostri evocati o i guardiani di una zona.</summary>
    public enum SpecialFight
    {
        Nessuno,
        Agguato,
        Guardia
    }

    /// <summary>Una compagnia in viaggio verso una missione.</summary>
    public sealed class Party
    {
        public string Id { get; }
        /// <summary>Il nome da scrivere sulla mappa; null = i nomi di chi ne fa parte.</summary>
        public string Label { get; set; }
        public List<string> MemberIds { get; } = new List<string>();
        public string TargetRegionId { get; set; }
        public List<string> Path { get; set; } = new List<string>();
        public int Segment { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public PartyState State { get; set; } = PartyState.Viaggio;
        public MissionType Mission { get; set; }
        public string MissionText { get; set; }
        /// <summary>Il Lord che la manda (Cacciatori, Sigillo, Intercetta, Rito). Null per le avventure libere.</summary>
        public string LordId { get; set; }
        /// <summary>Missione Reliquia: quale.</summary>
        public string RelicQuestId { get; set; }
        public string SealId { get; set; }
        public SpecialFight Special { get; set; }
        public PartyState ResumeState { get; set; }
        public List<string> SpecialSummonIds { get; } = new List<string>();
        /// <summary>Missione Consegna: quale reliquia porta.</summary>
        public string ItemId { get; set; }
        public string TargetHeroId { get; set; }
        /// <summary>Quante volte il Lord ha rialzato ogni eroe nello scontro in corso (si azzera a ogni scontro).</summary>
        public Dictionary<string, int> Graces { get; } = new Dictionary<string, int>();
        public string TargetPartyId { get; set; }
        public string CrossingId { get; set; }

        public int Danger { get; set; }
        /// <summary>Quanto era duro l'ultimo scontro pescato.</summary>
        public Combat.EncounterDifficulty Difficulty { get; set; }
        public string ExpectedEnemy { get; set; }
        public int EncountersDone { get; set; }
        public int EncountersTotal { get; set; }
        public int Wait { get; set; }
        /// <summary>In viaggio ma fermi a riposare (tick che mancano) e dove.</summary>
        public int RestTicks { get; set; }
        public string RestingAt { get; set; }
        public long LocalTick { get; set; }

        public Combat.Battle Battle { get; set; }
        /// <summary>Lo scontro in corso è contro un'altra compagnia (Incrocio).</summary>
        public string OpponentPartyId { get; set; }

        public List<string> Log { get; } = new List<string>();
        public (string heroId, string text, long until)? Talk { get; set; }
        /// <summary>Un momento importante appena vissuto: alla prima sosta può nascere un bivacco.</summary>
        public string CampfireReason { get; set; }
        /// <summary>Tick di viaggio dall'ultima sosta (per i viaggi lunghi).</summary>
        public int TripTicks { get; set; }
        public string Outcome { get; set; }
        public int StartDay { get; set; }

        public Party(string id) => Id = id;

        public void AddLog(string line)
        {
            Log.Add(line);
            if (Log.Count > 40) Log.RemoveAt(0);
        }

        public string NextStopId => Segment + 1 < Path.Count ? Path[Segment + 1] : null;
    }

    /// <summary>Due compagnie di Lord diversi si fronteggiano. Aspetta al massimo un mese di gioco.</summary>
    public sealed class Crossing
    {
        public const int MaxWaitDays = 30;

        public string Id { get; }
        public string PartyAId { get; }
        public string PartyBId { get; }
        public string LordAId { get; }
        public string LordBId { get; }
        public string RegionId { get; }
        public int StartDay { get; }
        public bool Opened { get; set; }
        public bool Resolved { get; set; }

        public Crossing(string id, string partyA, string partyB, string lordA, string lordB, string regionId, int day)
        {
            Id = id;
            PartyAId = partyA;
            PartyBId = partyB;
            LordAId = lordA;
            LordBId = lordB;
            RegionId = regionId;
            StartDay = day;
        }

        public bool Involves(string lordId) => LordAId == lordId || LordBId == lordId;
    }
}
