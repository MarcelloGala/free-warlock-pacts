using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Narration;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>
    /// Modalità Racconto (la fetta verticale): il tuo Lord e i tuoi warlock (la Presa cresce col Lord), un Lord rivale con i suoi.
    /// Si parte scegliendo il primo patto tra pochi candidati nella stessa locanda.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string StoryStartRegion = "valcorna";
        public const int StoryCandidates = 4;

        /// <summary>Gli avventurieri tra cui scegliere il primo patto (stessi a ogni rigiocata dello stesso seed).</summary>
        public List<Hero> Candidates { get; } = new List<Hero>();

        /// <summary>Il prescelto del rivale: anche lui senza classe, in un'altra regione.</summary>
        public Hero RivalCandidate { get; private set; }

        /// <summary>Il Lord rivale della partita.</summary>
        public Lord Rival => State.Rivals.FirstOrDefault();

        /// <summary>Crea il mondo del Racconto: 2 Lord, avventurieri sparsi e i candidati alla locanda di partenza.</summary>
        public static Simulation NewStory(int seed, INarrator narrator = null, WorldMap map = null)
        {
            // Il rivale dipende dal seed, così una partita salvata lo ritrova uguale.
            var rivals = new[] { LordCatalog.Divoratore, LordCatalog.ReDiCenere, LordCatalog.Custode };
            var rivalId = rivals[(int)((uint)seed % (uint)rivals.Length)];
            var state = new GameState(seed, LordCatalog.Tessitrice, new[] { LordCatalog.Tessitrice, rivalId }, map) { Story = true };
            var sim = new Simulation(state, narrator);
            sim.PopulateStory();
            return sim;
        }

        private void PopulateStory()
        {
            foreach (var r in State.Map.Regions) r.Threat = 10 + R.D(20);
            State.Region(StoryStartRegion).Threat = 10;
            CreateRelicQuests();
            foreach (var lord in State.Lords)
            {
                lord.GripBase = Balance.Current.storyGripBase;
                lord.Power = lord.IsPlayer ? 15 : 20;
            }

            var used = new HashSet<string>();
            // I candidati sono persone senza classe: con il patto diventano warlock puri.
            for (var i = 0; i < StoryCandidates; i++)
            {
                var hero = State.HeroFactory.Create(StoryStartRegion, used, HeroClass.Warlock);
                hero.Race = State.Region(StoryStartRegion)?.Race ?? "";
                used.Add(hero.Name);
                State.Heroes.Add(hero);
                Candidates.Add(hero);
            }
            var regions = State.Map.Regions.Where(r => r.Id != StoryStartRegion).ToList();
            var rivalRegion = R.Pick(regions).Id;
            RivalCandidate = State.HeroFactory.Create(rivalRegion, used, HeroClass.Warlock);
            RivalCandidate.Race = State.Region(rivalRegion)?.Race ?? "";
            used.Add(RivalCandidate.Name);
            State.Heroes.Add(RivalCandidate);
            for (var i = 0; i < 10; i++) SpawnHero(R.Pick(regions).Id, silent: true);
            // Un paio di compagni possibili anche nella locanda di partenza.
            for (var i = 0; i < 2; i++) SpawnHero(StoryStartRegion, silent: true);
            CreateNotables();
        }

        /// <summary>
        /// Il primo patto: lega il candidato scelto, il rivale sceglie il suo, arriva la prima preghiera
        /// e partono le due compagnie. Ritorna la preghiera da mostrare.
        /// </summary>
        public Prayer BeginStory(int candidateIndex)
        {
            var player = State.Player;
            var chosen = Candidates[System.Math.Max(0, System.Math.Min(Candidates.Count - 1, candidateIndex))];
            Bind(chosen, player);

            // Il rivale stringe il patto con il suo prescelto, lontano da te.
            var rival = Rival;
            Hero rivalPick = null;
            if (rival != null)
            {
                // Anche il suo prescelto è senza classe e diventa un warlock puro.
                if (RivalCandidate != null && RivalCandidate.Alive) rivalPick = RivalCandidate;
                else
                {
                    var pool = State.Alive.Where(h => !h.IsWarlock && h.RegionId != StoryStartRegion).ToList();
                    rivalPick = pool.Count > 0 ? R.Pick(pool) : null;
                }
                if (rivalPick != null) Bind(rivalPick, rival);
            }

            // Bind ha già aperto la prima scelta: i 3 pacchetti di livello 1 (il rivale ha già scelto il suo).
            var prayer = State.Altar.Open.FirstOrDefault(p => p.HeroId == chosen.Id && p.Type == PrayerType.Crescita);

            var idle = State.Alive.Where(h => h.PartyId == null && !h.IsHunter).ToList();
            StoryParty(chosen, idle);
            if (rivalPick != null) StoryParty(rivalPick, idle);
            return prayer;
        }

        /// <summary>Il warlock principale del giocatore: quello di livello più alto.</summary>
        public Hero PlayerWarlock => State.WarlocksOf(State.Player.Id).OrderByDescending(h => h.Level).FirstOrDefault();

        /// <summary>Una compagnia attorno a un warlock: prende compagni liberi, prima quelli nella sua stessa regione.</summary>
        private Party StoryParty(Hero leader, List<Hero> idle)
        {
            if (leader.PartyId != null || !leader.CanFight) return null;
            var companions = idle.Where(h => h != leader && h.PartyId == null && !h.IsWarlock && !h.IsCommoner && !h.IsHunter && !h.Dying)
                .OrderBy(h => h.RegionId == leader.RegionId ? 0 : 1).ThenBy(_ => R.NextDouble())
                .Take(1 + R.Range(0, 2)).ToList();
            var members = new List<Hero> { leader };
            members.AddRange(companions);

            // Prima avventura vicina e facile; poi le regioni più minacciate attirano di più.
            var options = State.Map.Regions.Where(r => r.Id != leader.RegionId).ToList();
            var target = State.Day <= 1
                ? options.OrderBy(r => State.Map.Path(leader.RegionId, r.Id).Count).ThenBy(r => r.Threat).First()
                : R.Pick(options.SelectMany(r => Enumerable.Repeat(r, 1 + r.Threat / 15)).ToList());

            var p = CreateParty(members, target.Id, MissionType.Avventura, R.Pick(AdventureKinds));
            var e = Emit("partenza", members, target.Id, leader.Pact?.LordId, p.MissionText);
            e.Extra["nemico"] = p.ExpectedEnemy.ToLowerInvariant();
            e.Extra["pericolo"] = p.Danger;
            foreach (var h in companions) idle.Remove(h);
            idle.Remove(leader);
            return p;
        }
    }
}
