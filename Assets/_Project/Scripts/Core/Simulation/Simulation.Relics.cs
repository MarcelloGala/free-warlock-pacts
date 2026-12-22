using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Una reliquia da conquistare: una sfida in un luogo preciso. Chi la vince per primo la prende.</summary>
    public sealed class RelicQuest
    {
        public string Id { get; }
        public string Name { get; }
        public string Flavor { get; }
        public string RegionId { get; }
        /// <summary>Pericolo della sfida (come il Pericolo delle avventure, 1-14).</summary>
        public int Difficulty { get; private set; }
        /// <summary>L'oggetto che si conquista.</summary>
        public RelicItem Item { get; }
        public bool Completed { get; set; }
        public string CompletedByLordId { get; set; }
        /// <summary>Reliquia scomparsa: giorno in cui la sfida riapre.</summary>
        public int ReturnDay { get; set; }
        /// <summary>I guardiani della reliquia: uno scontro fisso (id dei mostri SRD), più duro quanto più vale la reliquia.</summary>
        public IReadOnlyList<string> Guardians { get; private set; } = Array.Empty<string>();
        public int GuardiansXp => Guardians.Select(Combat.MonsterTemplate.ById).Where(m => m != null).Sum(m => m.Xp);

        /// <summary>Una reliquia difesa da guardiani fissi: il Pericolo viene da quanto valgono (livello consigliato + 1).</summary>
        public RelicQuest(string id, string name, string flavor, string regionId, RelicItem item, params string[] guardians)
            : this(id, name, flavor, regionId, 1, item)
        {
            Guardians = guardians;
            Difficulty = Combat.Encounters.RecommendedLevel(GuardiansXp) + 1;
        }

        public RelicQuest(string id, string name, string flavor, string regionId, int difficulty, RelicItem item)
        {
            Id = id;
            Name = name;
            Flavor = flavor;
            RegionId = regionId;
            Difficulty = difficulty;
            Item = item;
            item.QuestId = id;
            item.Name = name;
        }
    }

    /// <summary>Un warlock ha rifiutato un ordine: il Lord decide se punirlo (e con quale marchio) o perdonarlo.</summary>
    public sealed class Judgment
    {
        public string Id { get; set; }
        public string HeroId { get; set; }
        public string LordId { get; set; }
        public string QuestId { get; set; }
        /// <summary>Cosa gli era stato chiesto.</summary>
        public string What { get; set; }
        public string Line { get; set; }
        public List<CorruptionMark> Options { get; } = new List<CorruptionMark>();
    }

    /// <summary>Esito di una sfida imposta.</summary>
    public sealed class ForceResult
    {
        public string Error { get; set; }
        public bool Refused { get; set; }
        public string Line { get; set; }
        public Judgment Judgment { get; set; }
    }

    public sealed partial class Simulation
    {
        /// <summary>Il livello che la compagnia dovrebbe avere per una sfida di questo Pericolo.</summary>
        public static int RecommendedLevel(int danger) => Math.Max(1, danger - 1);

        /// <summary>Le reliquie del mondo: sfide sparse sulla mappa, dalle facili alle mortali.</summary>
        private void CreateRelicQuests()
        {
            State.RelicQuests.AddRange(new[]
            {
                new RelicQuest("rq1", "La campana annegata", "Nel porto suona una campana che nessuno vede. Chi la tira fuori dall'acqua non dorme più.", "porto",
                    RelicItem.Deliver("ri1", Relic.Occhio), "merrow", "sahuagin", "sahuagin"),
                new RelicQuest("rq2", "Il calice delle offerte", "Un calice d'oro in fondo alle cripte. Si riempie da solo, di cosa non si sa.", "cripte",
                    RelicItem.Guard("ri2", 4), "ghast", "ghoul", "ghoul", "ghoul"),
                new RelicQuest("rq3", "La lingua del profeta", "Un santone del bosco è morto da cento anni ma continua a parlare. Gli serve una lingua nuova.", "bosco",
                    RelicItem.Wear("ri3", attack: 2, power: 1, tribute: 0.25f), "green-hag", "awakened-tree", "awakened-tree", "ettercap", "ettercap"),
                new RelicQuest("rq4", "L'altare spezzato", "Metà di un altare antico, tra le rovine. L'altra metà sei tu.", "rovine",
                    RelicItem.Deliver("ri4", Relic.Altare), "wraith", "wraith", "wight", "wight", "mummy"),
                new RelicQuest("rq5", "L'occhio del gigante", "Lassù tra i picchi c'è un occhio grande come una porta. Ti guarda.", "picchi",
                    RelicItem.Wear("ri5", attack: 3, power: 2, tribute: 0.5f), "cloud-giant", "stone-giant", "ogre", "ogre"),
                new RelicQuest("rq6", "Il cuore di palude", "Batte ancora, sotto il fango di Brago. Chi lo custodisce non ha più fame di niente.", "palude",
                    RelicItem.Guard("ri6", 6), "hydra", "lizardfolk", "lizardfolk", "lizardfolk", "green-hag"),
            });
        }

        public int ForceCost(RelicQuest q, Hero hero) => Math.Max(Balance.Current.forceMin, Balance.Current.forceBase + q.Difficulty * Balance.Current.forcePerDifficulty - (hero?.Pact?.Dominion ?? 0) - (hero?.Pact != null && Has(hero.Pact.LordId, Boon.Occhio) ? 3 : 0));

        /// <summary>Probabilità che rifiuti la sfida (0..1). Mostrata al giocatore prima di imporla.</summary>
        public double RefusalChance(Hero hero, RelicQuest q) => OrderRefusalChance(hero, MissionType.Reliquia, q.Difficulty);

        /// <summary>Perché non si può imporre adesso (null = si può).</summary>
        public string CanForce(Hero hero, RelicQuest q, Lord lord)
        {
            if (q == null || q.Completed) return "Questa reliquia è già stata presa.";
            if (hero == null || !hero.Alive || hero.Pact?.LordId != lord.Id) return "Non è un tuo warlock.";
            if (!hero.CanFight) return $"{hero.FirstName} non è in condizione di combattere.";
            if (hero.RegionId != q.RegionId) return $"{hero.FirstName} non è a {State.Region(q.RegionId)?.Name}.";
            var party = State.Party(hero.PartyId);
            if (party != null && (party.State == PartyState.Battaglia || party.State == PartyState.Fermo || party.Mission == MissionType.Reliquia))
                return "Adesso è nel mezzo di qualcos'altro.";
            if (State.Parties.Any(p => p.RelicQuestId == q.Id)) return "Qualcuno ci sta già provando.";
            return null;
        }

        /// <summary>
        /// Il Lord impone la sfida della reliquia al suo warlock (paga Potere). Lui può accettare (sale lo Stress)
        /// o rifiutare: il Potere è speso comunque, sale il Dominio e arriva un giudizio (punire o perdonare).
        /// </summary>
        public ForceResult ForceRelic(string questId, string heroId, Lord lord = null)
        {
            lord ??= State.Player;
            var q = State.RelicQuest(questId);
            var hero = State.Hero(heroId);
            var why = CanForce(hero, q, lord);
            if (why != null) return new ForceResult { Error = why };
            var cost = ForceCost(q, hero);
            if (!lord.Spend(cost, "reliquia_imposta")) return new ForceResult { Error = $"Servono {cost} Potere." };

            if (R.Chance(RefusalChance(hero, q))) return Refuse(hero, q, lord);

            var accept = R.Pick(AcceptLines[hero.Attitude]);
            hero.AddStress(1 + q.Difficulty / 3);
            StartRelicMission(hero, q, lord);
            var ok = Emit("sfida", new[] { hero }, hero.RegionId, lord.Id, q.Name);
            ok.Extra["battuta"] = accept;
            return new ForceResult { Line = accept };
        }

        /// <summary>Il warlock rifiuta la reliquia: come ogni ordine rifiutato, Dominio e giudizio.</summary>
        private ForceResult Refuse(Hero hero, RelicQuest q, Lord lord)
        {
            var o = RefuseOrder(hero, lord, q.Name, q.Id);
            return new ForceResult { Refused = true, Line = o.Line, Judgment = o.Judgment };
        }

        private void StartRelicMission(Hero hero, RelicQuest q, Lord lord)
        {
            var party = State.Party(hero.PartyId);
            if (party != null && Companions(hero).Count > 0 && !R.Chance(FollowChance(hero)))
            {
                // Il gruppo non si convince: lui parte da solo.
                party.MemberIds.Remove(hero.Id);
                hero.PartyId = null;
                party.AddLog(R.Pick(AloneLines[hero.Attitude]));
                if (!State.Members(party).Any()) Disband(party, "sciolta");
                party = null;
            }
            var convinced = party != null && Companions(hero).Count > 0;
            if (party == null)
            {
                // Da solo, o con chi c'è in locanda.
                var locals = State.Alive.Where(h => h != hero && h.RegionId == q.RegionId && h.PartyId == null && !h.IsWarlock && !h.IsCommoner && !h.IsHunter && h.CanFight).Take(2).ToList();
                var members = new List<Hero> { hero };
                members.AddRange(locals);
                party = CreateParty(members, q.RegionId, MissionType.Reliquia, $"conquistare {q.Name}", lord.Id);
            }
            else
            {
                // La compagnia lascia perdere quello che stava facendo.
                party.AddLog($"{hero.FirstName} si ferma: «Cambio di programma.» Gli altri si guardano.");
                party.Mission = MissionType.Reliquia;
                party.MissionText = $"conquistare {q.Name}";
                party.LordId = lord.Id;
                party.TargetRegionId = q.RegionId;
                party.Path = new List<string> { q.RegionId };
                party.Segment = 0;
                party.EncountersDone = 0;
            }
            if (convinced) Convince(party, hero);
            party.RelicQuestId = q.Id;
            party.EncountersTotal = 1;
            party.Danger = q.Difficulty;
            party.ExpectedEnemy = MonsterTemplate.ById(q.Guardians.FirstOrDefault() ?? "")?.Name ?? MonsterTemplate.All[MonsterTemplate.TierFor(q.Difficulty)].Name;
            party.State = PartyState.Pausa;
            party.Wait = 3;
            party.AddLog($"Sfida della reliquia: {q.Name}. Pericolo {q.Difficulty}, livello consigliato {RecommendedLevel(q.Difficulty)}.");
        }

        /// <summary>Il giudizio su un rifiuto: un marchio (indice tra le opzioni) o -1 per perdonare.</summary>
        public string Judge(string judgmentId, int option)
        {
            var j = State.Judgment(judgmentId);
            if (j == null) return "Questo giudizio è già stato dato.";
            return Judge(j, option);
        }

        private string Judge(Judgment j, int option)
        {
            State.Judgments.Remove(j);
            var hero = State.Hero(j.HeroId);
            if (hero?.Pact == null || !hero.Alive) return null;
            var bond = hero.Pact;
            var a = hero.Attitude;

            if (option < 0 || option >= j.Options.Count)
            {
                // Perdono. Chi ama il potere lo prende per debolezza.
                bond.AddDominion(-1);
                if (a == PowerAttitude.Affamato) bond.AddCraving(2);
                else bond.AddDevotion(a == PowerAttitude.Tormentato ? 3 : 2);
                hero.AddStress(-2);
                Emit("perdono", new[] { hero }, hero.RegionId, j.LordId);
                return null;
            }

            var mark = j.Options[option];
            bond.Marks.Add(mark);
            bond.AddDominion(1);
            switch (a)
            {
                case PowerAttitude.Affamato:
                    bond.AddDevotion(2);
                    hero.AddStress(-1);
                    break;
                case PowerAttitude.Devoto:
                    bond.AddDevotion(1);
                    hero.AddStress(2);
                    break;
                case PowerAttitude.Calcolatore:
                    bond.AddDistrust(2);
                    hero.AddStress(1);
                    break;
                default:
                    // Il rapporto contorto: più lo punisci, più è tuo, e più ti odia.
                    bond.AddDominion(1);
                    bond.AddDistrust(3);
                    hero.AddStress(3);
                    break;
            }
            hero.Remember(new Memory(State.Day, $"punito con {mark.Name.ToLowerInvariant()}", Tag.Lord, Tag.Vendetta));
            var e = Emit("marchio", new[] { hero }, hero.RegionId, j.LordId, mark.Name);
            e.Extra["marchio"] = mark.Description;
            return null;
        }

        private void RelicWon(Party p, IEnumerable<Hero> standing)
        {
            var q = State.RelicQuest(p.RelicQuestId);
            if (q == null || q.Completed) return;
            q.Completed = true;
            q.CompletedByLordId = p.LordId;
            if (State.Lord(p.LordId)?.IsPlayer == true) GrudgeAgainstPlayer(8);
            foreach (var h in standing.Where(h => h.IsWarlock)) h.AddStress(-2);
            Emit("reliquia", standing, q.RegionId, p.LordId, q.Name);
            var holder = standing.Where(h => h.IsWarlock && h.Pact.LordId == p.LordId).OrderByDescending(h => h.Level).FirstOrDefault();
            if (holder != null) TakeItem(q.Item, holder);
            else if (State.Lord(p.LordId) is Lord owner) ItemWithoutHolder(q.Item, owner);
        }

        /// <summary>Ogni giorno: lo Stress scende a riposo; il Lord rivale a volte impone una sfida al suo.</summary>
        private void RelicDay()
        {
            foreach (var h in State.Alive.Where(h => h.PartyId == null)) h.AddStress(-1);

            foreach (var lord in State.Rivals.Where(l => !l.InOblivion))
            {
                foreach (var hero in State.WarlocksOf(lord.Id).ToList())
                {
                    var q = State.RelicQuests.FirstOrDefault(x => !x.Completed && x.RegionId == hero.RegionId);
                    if (q == null || CanForce(hero, q, lord) != null || lord.Power < ForceCost(q, hero) + 10 || !R.Chance(0.25)) continue;
                    ForceRelic(q.Id, hero.Id, lord);
                }
            }
        }

        // Battute: il tono è quello di un ufficio caotico, più che di un'epica.
        private static readonly Dictionary<PowerAttitude, string[]> RefuseLines = new Dictionary<PowerAttitude, string[]>
        {
            [PowerAttitude.Affamato] = new[] { "Adesso no. Dopo. Forse. Prometto.", "Mi pagherai il doppio, la prossima volta." },
            [PowerAttitude.Devoto] = new[] { "Perdonami. Non oggi. Non ce la faccio.", "Ho pregato tutta la notte... e la risposta è no. Scusa." },
            [PowerAttitude.Calcolatore] = new[] { "Non mi conviene. Rileggi il contratto.", "Che ci guadagno io? Appunto.", "Ho altri piani per oggi. Piani miei." },
            [PowerAttitude.Tormentato] = new[] { "No. Non sono il tuo cane.", "Ho già pagato abbastanza. Trovati qualcun altro.", "Me ne pentirò. Ma no." },
        };

        private static readonly Dictionary<PowerAttitude, string[]> AcceptLines = new Dictionary<PowerAttitude, string[]>
        {
            [PowerAttitude.Affamato] = new[] { "Finalmente qualcosa di divertente!", "Una reliquia? Me la mangio." },
            [PowerAttitude.Devoto] = new[] { "Come desideri. Sempre.", "La tua volontà è la mia." },
            [PowerAttitude.Calcolatore] = new[] { "Va bene. Ma me lo segno.", "Affare fatto. Ricordatelo quando chiederò io." },
            [PowerAttitude.Tormentato] = new[] { "...Va bene. Ma lo faccio per loro, non per te.", "Ogni volta un pezzo in meno di me. Andiamo." },
        };
    }
}
