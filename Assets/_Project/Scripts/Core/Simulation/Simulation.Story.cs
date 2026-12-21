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

        /// <summary>I prescelti dei rivali (uno per Lord, nello stesso ordine di State.Rivals): senza classe, in altre regioni.</summary>
        public List<Hero> RivalCandidates { get; } = new List<Hero>();

        /// <summary>Il prescelto del primo rivale.</summary>
        public Hero RivalCandidate => RivalCandidates.FirstOrDefault();

        /// <summary>Il primo Lord rivale (quello presentato all'inizio).</summary>
        public Lord Rival => State.Rivals.FirstOrDefault();

        /// <summary>Crea il mondo del Racconto: il tuo Lord, i rivali (storyRivals), avventurieri sparsi e i candidati alla locanda di partenza.</summary>
        public static Simulation NewStory(int seed, INarrator narrator = null, WorldMap map = null)
        {
            // L'ordine dei rivali dipende dal seed, così una partita salvata li ritrova uguali.
            var all = new[] { LordCatalog.Divoratore, LordCatalog.ReDiCenere, LordCatalog.Custode };
            var first = (int)((uint)seed % (uint)all.Length);
            var count = System.Math.Max(1, System.Math.Min(all.Length, Balance.Current.storyRivals));
            var rivalIds = Enumerable.Range(0, count).Select(i => all[(first + i) % all.Length]);
            var state = new GameState(seed, LordCatalog.Tessitrice, new[] { LordCatalog.Tessitrice }.Concat(rivalIds).ToArray(), map) { Story = true };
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
            var taken = new HashSet<string>();
            foreach (var _ in State.Rivals)
            {
                // Ogni rivale parte in una regione diversa.
                var free = regions.Where(r => !taken.Contains(r.Id)).ToList();
                var rivalRegion = R.Pick(free.Count > 0 ? free : regions).Id;
                taken.Add(rivalRegion);
                var c = State.HeroFactory.Create(rivalRegion, used, HeroClass.Warlock);
                c.Race = State.Region(rivalRegion)?.Race ?? "";
                used.Add(c.Name);
                State.Heroes.Add(c);
                RivalCandidates.Add(c);
            }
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

            // Ogni rivale stringe il patto con il suo prescelto, lontano da te.
            var rivalPicks = new List<Hero>();
            var rivals = State.Rivals.ToList();
            for (var i = 0; i < rivals.Count; i++)
            {
                // Anche i loro prescelti sono senza classe e diventano warlock puri.
                var pick = i < RivalCandidates.Count && RivalCandidates[i].Alive ? RivalCandidates[i] : null;
                if (pick == null)
                {
                    var pool = State.Alive.Where(h => !h.IsWarlock && h.RegionId != StoryStartRegion).ToList();
                    pick = pool.Count > 0 ? R.Pick(pool) : null;
                }
                if (pick == null) continue;
                Bind(pick, rivals[i]);
                rivalPicks.Add(pick);
            }

            // Bind ha già aperto la prima scelta: i 3 pacchetti di livello 1 (il rivale ha già scelto il suo).
            var prayer = State.Altar.Open.FirstOrDefault(p => p.HeroId == chosen.Id && p.Type == PrayerType.Crescita);

            var idle = State.Alive.Where(h => h.PartyId == null && !h.IsHunter).ToList();
            StoryParty(chosen, idle);
            foreach (var pick in rivalPicks) StoryParty(pick, idle);
            return prayer;
        }

        /// <summary>Il warlock principale del giocatore: quello di livello più alto.</summary>
        public Hero PlayerWarlock => State.WarlocksOf(State.Player.Id).OrderByDescending(h => h.Level).FirstOrDefault();

        /// <summary>Una compagnia attorno a un warlock: prende compagni liberi, prima quelli nella sua stessa regione.</summary>
        private Party StoryParty(Hero leader, List<Hero> idle)
        {
            if (leader.PartyId != null || !leader.CanFight || leader.Hp < leader.MaxHp * 0.7f) return null;
            var companions = idle.Where(h => h != leader && h.PartyId == null && !h.IsWarlock && !h.IsCommoner && !h.IsHunter && !h.Dying && h.Hp >= h.MaxHp * 0.7f)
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
