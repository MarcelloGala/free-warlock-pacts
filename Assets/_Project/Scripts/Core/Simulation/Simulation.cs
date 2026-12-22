using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Events;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Narration;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>
    /// Il motore del mondo. Un <see cref="Tick"/> al secondo a velocità 1x: i party viaggiano, combattono,
    /// salgono di livello e pregano. Il giocatore interviene solo tramite i metodi "Lord" (preghiere, negozio, ordini).
    /// </summary>
    public sealed partial class Simulation
    {
        public const float TravelSpeed = 3.5f; // mappa 1600 di larghezza: attraversarla tutta richiede ~40 giorni
        public const float FocusTravelSpeed = 6f;
        public const int MaxHeroesInWorld = 22;

        public GameState State { get; }
        /// <summary>Tick eseguiti (a mondo non in pausa). Serve a rigiocare i comandi salvati nello stesso istante.</summary>
        public long Steps { get; set; }
        public INarrator Narrator { get; set; }
        private IRandom R => State.Random;

        /// <summary>Notifica la UI quando arriva un evento o una preghiera.</summary>
        public event Action<GameEvent> EventAdded;
        public event Action<Prayer> PrayerAdded;

        public static readonly string[] AdventureKinds =
        {
            "ripulire una cripta", "cacciare una bestia", "scortare una carovana", "recuperare una reliquia",
            "spezzare una maledizione", "liberare dei prigionieri"
        };

        public Simulation(GameState state, INarrator narrator = null)
        {
            State = state;
            // Il narratore ha un suo dado: la prosa non deve mai cambiare la simulazione (i salvataggi la rigiocano).
            Narrator = narrator ?? new TemplateNarrator(new SeededRandom(state.Day + 7919));
        }

        /// <summary>Crea un mondo nuovo: avventurieri, warlock iniziali per ogni Lord, minacce casuali.</summary>
        public static Simulation NewGame(int seed, INarrator narrator = null, WorldMap map = null)
        {
            var state = new GameState(seed, map: map);
            var sim = new Simulation(state, narrator);
            sim.Populate();
            return sim;
        }

        private void Populate()
        {
            foreach (var r in State.Map.Regions) r.Threat = 15 + R.D(25);
            CreateRelicQuests();
            var regions = State.Map.Places.ToList();
            for (var i = 0; i < 12; i++) SpawnHero(R.Pick(regions).Id, silent: true);
            CreateNotables();

            // Ogni Lord parte con 2 warlock. Il giocatore con 15 Potere, i rivali con 20.
            foreach (var lord in State.Lords)
            {
                lord.Power = lord.IsPlayer ? 15 : 20;
                foreach (var h in State.Alive.Where(h => !h.IsWarlock).Take(2).ToList())
                    Bind(h, lord, silent: true);
            }
        }

        // ------------------------------------------------------------------ tick

        /// <summary>Avanza di un tick. In focus si muove solo la compagnia osservata.</summary>
        public void Tick()
        {
            if (State.Paused) return;
            Steps++;

            if (State.FocusPartyId != null)
            {
                var focused = State.Party(State.FocusPartyId);
                if (focused == null)
                {
                    State.FocusPartyId = null;
                    return;
                }
                if (focused.State == PartyState.Battaglia && !State.AutoBattle) return; // a passi: aspetta "Avanti"
                StepParty(focused, focus: true);
                DisbandIfLeaderless(focused);
                UpdateDiscovery();
                return;
            }

            if (State.Calendar.Advance()) NewDay();

            foreach (var h in State.Alive) h.TickBuffs();
            foreach (var expired in State.Altar.Burn()) Resolve(expired, PrayerAnswer.Taci, expiredCandle: true);
            foreach (var p in State.Parties.ToList()) StepParty(p, focus: false);
            // Una battaglia appena finita può lasciare una compagnia del Racconto senza warlock (fuga, morte).
            foreach (var p in State.Parties.ToList()) DisbandIfLeaderless(p);
            UpdateDiscovery();
        }

        /// <summary>In focus: un'azione di battaglia (pulsante "Avanti").</summary>
        public void StepFocusedBattle()
        {
            var p = State.Party(State.FocusPartyId);
            if (p?.Battle == null || p.Battle.WaitingOnPleas) return;
            BattleStep(p);
        }

        public void Focus(string partyId)
        {
            State.FocusPartyId = State.Party(partyId) != null ? partyId : null;
        }

        public void Unfocus() => State.FocusPartyId = null;

        // ------------------------------------------------------------------ giorno

        private void NewDay()
        {
            var day = State.Day;

            // Tributo quotidiano: ogni warlock vivo rende 1 al suo Lord; le regioni dominate 2.
            var b = Balance.Current;
            foreach (var h in State.Alive.Where(h => h.IsWarlock && !h.IsHunter && !h.Pact.Frayed))
                State.Lord(h.Pact.LordId)?.Earn(b.tributePerWarlock, "tributo_giornaliero");
            State.Player.Earn(State.Relics[Relic.Altare] * b.altarPerLevel, "negozio_reliquie");
            foreach (var lord in State.Rivals.Where(l => !l.InOblivion)) lord.Earn(b.rivalBaseIncome, "rendita_rivale");


            // Nuovi arrivi.
            var population = State.Alive.Count(h => !h.IsHunter);
            if (population < 14 || (population < MaxHeroesInWorld && R.Chance(0.3)))
                SpawnHero(R.Pick(State.Map.Places.ToList()).Id);

            // Chi riposa guarisce: del tutto con un letto (paesi e soste), un quarto all'addiaccio.
            foreach (var h in State.Alive.Where(h => h.PartyId == null && !h.Dying))
                h.Hp = State.Region(h.RegionId)?.CanRestHere == true ? h.MaxHp : Math.Min(h.MaxHp, h.Hp + (int)Math.Ceiling(h.MaxHp / 4f));
            // E in paese ricompra le pozioni, poche al giorno.
            foreach (var h in State.Alive.Where(h => h.PartyId == null && !h.Dying && SellsPotions(State.Region(h.RegionId))))
                h.RestockPotions(b.potionRestock);

            // Le cacce non durano per sempre.
            foreach (var hunt in State.Parties.Where(p => p.Mission == MissionType.Cacciatori && p.State != PartyState.Battaglia && p.State != PartyState.Fermo && day - p.StartDay > 20).ToList())
                Disband(hunt, "caccia fallita");

            // La strada insegna: chi è in missione per un Lord impara qualcosa ogni giorno.
            if (b.xpPerDayOnMission > 0)
                foreach (var h in State.Alive.Where(h => h.IsWarlock && !h.IsHunter && h.PartyId != null).ToList())
                    if (State.Party(h.PartyId)?.State != PartyState.Finita) GainXp(h, b.xpPerDayOnMission);

            FormParty();
            RelicDay();
            NotablesDay();
            EscortsDay();
            CampfireDay(day);
            WorldReacts(day);
            ConquestDay();
            ItemsDay();
            BoonDay();
            DriftThreat();
            BondUpkeep(day);
            SealProgress();
            LordsAct(day);
            RivalryDay(day);
            CheckCrossings(day);
            CheckOblivion(day);
            CheckRitual(day);
            FrayCheck();
        }

        private void DriftThreat()
        {
            foreach (var r in State.Map.Regions)
            {
                // Il pericolo sale piano (circa +1 ogni 3 giorni), più in fretta col passare degli anni.
                var drift = (R.Chance(0.3 + Math.Min(0.4, State.Day / 2000.0)) ? 1 : 0) - (r.OwnerLordId != null && R.Chance(0.5) ? 1 : 0);
                r.Threat = Dice.Clamp(r.Threat + drift, 0, 100);
                if (!r.Fallen && r.Threat >= 100)
                {
                    r.Fallen = true;
                    Emit("caduta", null, r.Id);
                }
            }
        }

        private void BondUpkeep(int day)
        {
            foreach (var h in State.Alive.Where(h => h.IsWarlock && !h.IsHunter))
            {
                var bond = h.Pact;
                // La Devozione cala se non riceve nulla per molto tempo: ti dimentica.
                if (day - bond.LastGiftDay >= 10 && (day - bond.LastGiftDay) % 10 == 0) bond.AddDevotion(-1);
                foreach (var price in bond.Prices.Where(p => p.DistrustDrift > 0))
                    if (day % 10 == 0) bond.AddDistrust(price.DistrustDrift);

                // Devozione 15+: ogni tanto prega per un compagno senza patto.
                if (bond.MayPrayForCompanion && h.PartyId != null && R.Chance(0.03))
                {
                    var p = State.Party(h.PartyId);
                    var companion = p == null ? null : State.Members(p).FirstOrDefault(m => !m.IsWarlock && m.RenouncedLordId != bond.LordId);
                    if (companion != null) CreatePrayer(h, PrayerType.Intercessione, h.Level, $"prega per {companion.Name}", companionId: companion.Id);
                }
            }
        }

        // ------------------------------------------------------------------ eroi

        public Hero SpawnHero(string regionId, bool silent = false)
        {
            var used = new HashSet<string>(State.Heroes.Select(h => h.Name));
            var hero = State.HeroFactory.Create(regionId, used);
            hero.Race = State.Region(regionId)?.Race ?? "";
            State.Heroes.Add(hero);
            if (!silent) Emit("arrivo", new[] { hero }, regionId);
            return hero;
        }

        /// <summary>Stringe un patto tra un eroe e un Lord (senza costi: i costi li gestisce chi chiama).</summary>
        public void Bind(Hero hero, Lord lord, bool silent = false)
        {
            hero.Pact = new PactBond(lord.Id, State.Day, starter: false);
            hero.Pact.LastGiftDay = State.Day;
            if (!silent) Emit("offerta", new[] { hero }, hero.RegionId, lord.Id);
            // Ogni patto nuovo parte dal pacchetto di livello 1: 3 carte, se ne sceglie una.
            hero.LevelLocked = false;
            hero.PendingChoices.Clear();
            hero.PendingChoices.AddRange(WarlockCatalog.LevelChoices(1));
            NextChoice(hero);
        }

        private void Kill(Hero hero, string cause, string enemy = null)
        {
            if (!hero.Alive) return;
            var lordId = hero.Pact?.LordId;
            hero.Die();
            DropItems(hero);
            State.Dead.Add(new DeadRecord { Name = hero.Name, Level = hero.Level, Day = State.Day, LordId = lordId, Cause = cause });
            State.Altar.RemoveAllFor(hero.Id);
            State.Heroes.Remove(hero);
            BondAfterDeath(hero);
            var e = Emit(cause == "abbandono" ? "abbandono" : "morte", new[] { hero }, hero.RegionId, lordId);
            e.Extra["nemico"] = enemy ?? "il destino";

            // Lasciar morire un warlock spaventa gli altri warlock dello stesso Lord.
            if (cause == "abbandono" && lordId != null)
            {
                var k = lordId == State.Player.Id && State.Relics[Relic.Sussurro] > 0 ? 1 : 2;
                foreach (var other in State.WarlocksOf(lordId)) other.Pact.AddDistrust(k);
            }
            if (lordId != null && State.Lord(lordId) is Lord l && l.ClashWinsAlive > 0 && hero.Kills > 0)
                l.ClashWinsAlive = Math.Max(0, l.ClashWinsAlive - 1);
        }

        /// <summary>Uccide un eroe (per i test e il debug).</summary>
        public void KillHero(Hero hero, string cause = "morte") => Kill(hero, cause);

        /// <summary>Dà esperienza a un eroe (per i test e il debug); le salite di livello aprono le scelte.</summary>
        public void GiveXp(Hero hero, int amount) => GainXp(hero, amount);

        private void GainXp(Hero hero, int amount)
        {
            hero.Xp += amount;
            while (hero.TryLevelUp())
            {
                Emit("livello", new[] { hero }, hero.RegionId, hero.Pact?.LordId);
                if (!hero.IsWarlock || hero.IsHunter || hero.Pact.Frayed) continue;
                GrantPatronGift(hero);
                // Ogni scelta D&D del livello diventa una preghiera gratuita con 3 carte, una alla volta.
                hero.PendingChoices.AddRange(WarlockCatalog.LevelChoices(hero.Level));
                if (hero.Level == PrayerRules.AscensionLevel)
                {
                    var prayer = CreatePrayer(hero, PrayerType.Ascensione, hero.Level, $"è salito al livello {hero.Level}");
                    if (prayer != null && State.Altar.Find(prayer.Id) != null) hero.LevelLocked = true;
                }
                NextChoice(hero);
                if (hero.LevelLocked) break;
            }
        }

        // ------------------------------------------------------------------ eventi

        public GameEvent Emit(string type, IEnumerable<Hero> heroes, string regionId = null, string lordId = null, string detail = null)
        {
            var e = new GameEvent(State.NextEventId(), State.Day, type, heroes, Facts)
            {
                RegionId = regionId,
                RegionName = State.Region(regionId)?.Name,
                LordId = lordId
            };
            if (lordId != null) e.Extra["lord"] = State.Lord(lordId)?.Name;
            if (detail != null) e.Extra["missione"] = detail;
            e.Tone = TemplateNarrator.Tones.TryGetValue(type, out var tone) ? tone : EventTone.Normal;

            // Diffidenza 5+: un warlock del giocatore nasconde parte di ciò che fa.
            var hiders = (heroes ?? Enumerable.Empty<Hero>()).Where(h => h?.Pact != null && h.Pact.LordId == State.Player.Id && h.Pact.HidesEvents);
            if (hiders.Any() && type != "supplica" && type != "preghiera" && R.Chance(0.5)) e.Hidden = true;

            State.Events.Add(e);
            if (State.Events.Count > 200) State.Events.RemoveAt(0);
            NarrateInto(e);
            EventAdded?.Invoke(e);
            return e;
        }

        /// <summary>Cresce ogni volta che il narratore integrato riscrive un testo già mostrato: la UI si aggiorna.</summary>
        public int TextRevision { get; private set; }

        /// <summary>Template con un caso suo, così narrare non tocca il caso della simulazione (i salvataggi restano uguali).</summary>
        private TemplateNarrator _templates;
        private TemplateNarrator Templates => _templates ??= new TemplateNarrator(new SeededRandom(0x5eed));

        private async void NarrateInto(GameEvent e)
        {
            try
            {
                if (!Narrator.Generative)
                {
                    e.Text = await Narrator.NarrateEventAsync(e);
                    return;
                }
                // Subito il template, poi la prosa del modello per quello che riguarda te.
                e.Text = Templates.NarrateEvent(e);
                if (e.Hidden || !WorthNarrating(e)) return;
                var draft = e.Text;
                var text = Guard(await Narrator.NarrateEventAsync(e), draft, e.HeroIds.Select(State.Hero).Where(h => h != null).ToList());
                if (text == null) return;
                e.Text = text;
                TextRevision++;
            }
            catch (Exception)
            {
                e.Text ??= new TemplateNarrator(new SeededRandom(e.Id)).NarrateEvent(e);
            }
        }

        private static readonly HashSet<string> AlwaysNarrated = new HashSet<string> { "complotto", "furto", "incrocio", "scontro", "era", "oblio" };

        /// <summary>Il modello è lento: scrive solo gli eventi del giocatore e quelli che lo toccano.</summary>
        private bool WorthNarrating(GameEvent e) => e.LordId == State.Player.Id || AlwaysNarrated.Contains(e.Type);

        public Dictionary<string, object> Facts(Hero h)
        {
            var facts = new Dictionary<string, object>
            {
                ["nome"] = h.Name,
                ["classe"] = h.Class.Name,
                ["stranezza"] = h.Quirk,
                ["livello"] = h.Level,
                ["pf"] = $"{Math.Max(0, h.Hp)}/{h.MaxHp}",
                ["tratti"] = h.Traits.Select(t => t.ToString().ToLowerInvariant()).ToList(),
                ["indole"] = Attitudes.Label(h.Attitude).ToLowerInvariant(),
                ["scopo"] = h.Ambition,
                ["stress"] = h.Stress
            };
            if (h.Pact != null && h.Pact.Marks.Count > 0) facts["marchi"] = h.Pact.Marks.Select(m => m.Name.ToLowerInvariant()).ToList();
            if (h.Pact != null) facts["patto"] = State.Lord(h.Pact.LordId)?.Name;
            facts["regole_fisse"] = FixedRules(h);
            return facts;
        }

        /// <summary>
        /// La scheda fissa di un personaggio: come si comporta col Lord, decisa dal gioco e valida per tutti.
        /// Le stesse regole guidano la simulazione (rifiuti, reazioni alle risposte) e vanno sempre al narratore.
        /// </summary>
        public List<string> FixedRules(Hero h)
        {
            var rules = new List<string> { $"indole {Attitudes.Label(h.Attitude).ToLowerInvariant()}: {Attitudes.Hint(h.Attitude)}" };
            if (h.Traits.Contains(Trait.Fanatico)) rules.Add("fanatico: adora il suo Lord e ne parla come di un dio");
            if (h.Traits.Contains(Trait.Codardo)) rules.Add("codardo: ha paura e lo fa vedere");
            if (h.Pact == null) return rules;
            if (h.Pact.Dominion >= 6) rules.Add("il patto lo costringe a obbedire agli ordini del Lord, che lo voglia o no");
            else if (h.Pact.ObeysWithoutDistrust) rules.Add("obbedisce al Lord senza discutere");
            if (h.Pact.Distrust >= 10) rules.Add("non si fida più del suo Lord");
            if (h.Pact.Marks.Count > 0) rules.Add("porta i marchi della punizione del Lord sul corpo");
            return rules;
        }

        private static readonly (PowerAttitude attitude, string word)[] AttitudeWords =
        {
            (PowerAttitude.Affamato, "affamato di potere"),
            (PowerAttitude.Calcolatore, "calcolatore"),
            (PowerAttitude.Tormentato, "tormentato")
        };

        /// <summary>
        /// Controllo sul testo del modello: se nomina persone che non c'entrano, contraddice l'indole di chi è
        /// in scena o va fuori misura, si tiene il testo del gioco (null).
        /// </summary>
        public string Guard(string text, string draft, IReadOnlyCollection<Hero> involved)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (text.Length > System.Math.Max(400, (draft?.Length ?? 0) * 4)) return null;
            var allowed = new HashSet<string>(involved.Select(h => h.FirstName));
            foreach (var other in State.Heroes)
            {
                var first = other.FirstName;
                if (first.Length < 4 || allowed.Contains(first)) continue;
                if (System.Text.RegularExpressions.Regex.IsMatch(text, $@"\b{System.Text.RegularExpressions.Regex.Escape(first)}\b")) return null;
            }
            var lower = text.ToLowerInvariant();
            foreach (var h in involved)
                foreach (var (attitude, word) in AttitudeWords)
                    if (h.Attitude != attitude && lower.Contains(word) && involved.All(x => x.Attitude != attitude)) return null;
            return text;
        }

        /// <summary>Testi scritti una volta dal narratore integrato (il gioco li salva a parte).</summary>
        public TextCache Texts { get; } = new TextCache();

        /// <summary>
        /// Una riga di colore per qualcosa a schermo. Ritorna quella già scritta, oppure null e la chiede al modello
        /// (con precedenza su tutto il resto); quando arriva, la UI si aggiorna. Le regole e i numeri restano del gioco.
        /// </summary>
        public string Describe(string key, string what, string name, Dictionary<string, object> facts, Hero about = null)
        {
            var done = Texts.Get(key);
            if (done != null || !Narrator.Generative || !Texts.TryAsk(key)) return done;
            var packet = new Dictionary<string, object> { ["cosa"] = what, ["nome"] = name };
            if (facts != null) foreach (var kv in facts) packet[kv.Key] = kv.Value;
            if (about != null) packet["personaggio"] = Facts(about);
            DescribeLater(key, packet, about);
            return null;
        }

        private async void DescribeLater(string key, Dictionary<string, object> packet, Hero about)
        {
            try
            {
                var text = Guard(await Narrator.DescribeAsync(packet), null, about != null ? new[] { about } : new Hero[0]);
                if (text == null)
                {
                    Texts.Forget(key); // si riprova la prossima volta che è a schermo
                    return;
                }
                Texts.Set(key, text);
                TextRevision++;
            }
            catch (Exception) { Texts.Forget(key); }
        }

        public static int Danger(GameState s, Region r, IEnumerable<Hero> party)
        {
            var levels = party.Select(h => h.Level).DefaultIfEmpty(1).ToList();
            var avg = (int)Math.Round(levels.Average());
            return Dice.Clamp(avg - 1 + r.Threat / 30 + (r.Fallen ? 2 : 0) + s.Random.Range(-1, 2), 1, 14);
        }
    }
}
