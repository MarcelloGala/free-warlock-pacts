using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Esito di una risposta, per la UI.</summary>
    public sealed class AnswerResult
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public string Summary { get; set; }
        public int Cost { get; set; }
    }

    public sealed partial class Simulation
    {
        /// <summary>
        /// Crea una preghiera. Se il warlock è del giocatore va all'Altare, altrimenti il Lord IA risponde subito.
        /// Ritorna null se non c'è niente da chiedere.
        /// </summary>
        public Prayer CreatePrayer(Hero hero, PrayerType type, int level, string reason, string tempterLordId = null, string companionId = null,
            CardKind kind = CardKind.Invocazione, int choicesLeft = 0)
        {
            if (hero?.Pact == null || !hero.Alive) return null;
            var lord = State.Lord(hero.Pact.LordId);
            if (lord == null) return null;
            if (hero.Pact.Frayed && type != PrayerType.Supplica) return null;

            Card requested = null;
            var alternatives = new List<Card>();
            if (type != PrayerType.Tentazione && type != PrayerType.Ascensione && type != PrayerType.Intercessione)
            {
                (requested, alternatives) = PrayerRules.ChooseRequest(hero, type == PrayerType.Crescita ? kind : PrayerRules.KindFor(type, level), level, R);
                if (requested == null) return null;
            }

            var candle = Prayer.CandleFor(type);
            if (type == PrayerType.Supplica && lord.IsPlayer) candle *= 1 + State.Relics[Relic.Occhio];

            var prayer = new Prayer(State.NewId("pr"), type, hero.Id, lord.Id, State.Day, level, requested, alternatives,
                PrayerRules.ChoosePrices(R), candle)
            {
                TempterLordId = tempterLordId,
                CompanionId = companionId,
                Reason = reason,
                PartyId = hero.PartyId,
                ChoiceKind = kind,
                ChoicesLeft = choicesLeft
            };

            if (!lord.IsPlayer)
            {
                AiAnswer(lord, prayer);
                return prayer;
            }

            foreach (var dropped in State.Altar.Add(prayer)) Resolve(dropped, PrayerAnswer.Taci, expiredCandle: true);
            // Una candela spenta (per esempio una Tentazione ignorata) può avergli appena tolto il patto.
            if (hero.Pact == null || hero.Pact.LordId != lord.Id || !hero.Alive)
            {
                State.Altar.Remove(prayer);
                return null;
            }
            NarratePrayer(prayer, hero);
            if (type != PrayerType.Supplica && type != PrayerType.Crescita) Emit("preghiera", new[] { hero }, hero.RegionId, lord.Id, PrayerTitle(prayer));
            PrayerAdded?.Invoke(prayer);
            return prayer;
        }

        public static string PrayerTitle(Prayer p) => p.Type switch
        {
            PrayerType.Supplica => "Supplica",
            PrayerType.Sussurro => $"Sussurro: chiede {p.Requested?.Name}",
            PrayerType.Voto => $"Voto: chiede {p.Requested?.Name}",
            PrayerType.Rivelazione => $"Rivelazione: chiede {p.Requested?.Name}",
            PrayerType.Tentazione => "Tentazione",
            PrayerType.Ascensione => "Ascensione",
            PrayerType.Crescita => p.ForLevel <= 1 ? "Che warlock diventerà?" : $"Livello {p.ForLevel}: {WarlockCatalog.KindName(p.ChoiceKind)}",
            _ => "Intercessione"
        };

        /// <summary>Il pacchetto JSON della preghiera, come nel documento "La Preghiera".</summary>
        public Dictionary<string, object> PrayerPacket(Prayer p, Hero hero)
        {
            var packet = new Dictionary<string, object>
            {
                ["tipo"] = p.Type.ToString().ToLowerInvariant(),
                ["warlock"] = new Dictionary<string, object>
                {
                    ["nome"] = hero.Name,
                    ["livello"] = hero.Level,
                    ["classe"] = hero.Class.Name,
                    ["tratti"] = hero.Traits.Select(t => t.ToString().ToLowerInvariant()).ToList()
                },
                ["eventi_recenti"] = hero.Memories.Skip(Math.Max(0, hero.Memories.Count - 3)).Select(m => m.Text).Concat(p.Reason != null ? new[] { p.Reason } : new string[0]).ToList(),
                ["legame"] = new Dictionary<string, object> { ["devozione"] = hero.Pact.Devotion, ["diffidenza"] = hero.Pact.Distrust },
                ["tono"] = TraitInfo.PrayerTone(hero.Traits[0]),
                ["regole_fisse"] = FixedRules(hero),
                ["lunghezza_max"] = p.Type == PrayerType.Supplica ? 40 : 80
            };
            if (p.Requested != null)
                packet["richiesta"] = new Dictionary<string, object> { ["nome"] = p.Requested.Name, ["effetto"] = p.Requested.Description };
            if (p.Type == PrayerType.Crescita) packet["scelta"] = WarlockCatalog.KindName(p.ChoiceKind);
            if (p.TempterLordId != null) packet["tentatore"] = State.Lord(p.TempterLordId)?.Name;
            if (p.CompanionId != null) packet["compagno"] = State.Hero(p.CompanionId)?.Name;
            return packet;
        }

        private async void NarratePrayer(Prayer p, Hero hero)
        {
            var packet = PrayerPacket(p, hero);
            try
            {
                if (!Narrator.Generative)
                {
                    p.Text = await Narrator.NarratePrayerAsync(packet);
                    return;
                }
                p.Text = Templates.NarratePrayer(packet);
                if (State.Lord(p.LordId)?.IsPlayer != true) return;
                var involved = new[] { hero, State.Hero(p.CompanionId) }.Where(h => h != null).ToList();
                var text = Guard(await Narrator.NarratePrayerAsync(packet), p.Text, involved);
                if (text == null) return;
                p.Text = text;
                TextRevision++;
            }
            catch (Exception) { p.Text ??= Templates.NarratePrayer(packet); }
        }

        private async void NarrateSign(Hero hero, PrayerAnswer answer, Narration.TemplateNarrator fallback, Events.GameEvent into)
        {
            var packet = new Dictionary<string, object>
            {
                ["warlock"] = hero.Name,
                ["risposta"] = AnswerKey(answer),
                ["dono"] = into.Get("missione"),
                ["regole_fisse"] = FixedRules(hero)
            };
            try
            {
                if (!Narrator.Generative)
                {
                    into.Extra["segno"] = await Narrator.NarrateSignAsync(packet);
                    return;
                }
                into.Extra["segno"] = fallback.NarrateSign(packet);
                var text = Guard(await Narrator.NarrateSignAsync(packet), into.Get("segno"), new[] { hero });
                if (text == null) return;
                into.Extra["segno"] = text;
                TextRevision++;
            }
            catch (Exception) { if (!into.Extra.ContainsKey("segno")) into.Extra["segno"] = fallback.NarrateSign(packet); }
        }

        private static string AnswerKey(PrayerAnswer a) => a switch
        {
            PrayerAnswer.Concedi => "concedi",
            PrayerAnswer.ConcediColPrezzo => "concedi col prezzo",
            PrayerAnswer.Sostituisci => "sostituisci",
            PrayerAnswer.Rilancia => "rilancia",
            _ => "taci"
        };

        // ------------------------------------------------------------------ risposte

        /// <summary>Il giocatore risponde a una preghiera dell'Altare.</summary>
        public AnswerResult Answer(string prayerId, PrayerAnswer answer, int alternativeIndex = 0, int priceIndex = 0)
        {
            var prayer = State.Altar.Find(prayerId);
            if (prayer == null) return new AnswerResult { Error = "La candela si è già spenta." };
            if (!prayer.AllowedAnswers.Contains(answer)) return new AnswerResult { Error = "Risposta non possibile per questa preghiera." };
            var cost = PrayerRules.Cost(prayer, answer, alternativeIndex);
            if (State.Player.Power < cost) return new AnswerResult { Error = $"Servono {cost} Potere." };
            if (answer == PrayerAnswer.Sostituisci && prayer.Alternatives.Count == 0) return new AnswerResult { Error = "Non c'è niente con cui sostituire." };
            return Resolve(prayer, answer, alternativeIndex: alternativeIndex, priceIndex: priceIndex);
        }

        /// <summary>Giorni in cui i Lord del computer hanno salvato ogni warlock (si ricostruisce rigiocando il salvataggio).</summary>
        private readonly Dictionary<string, List<int>> _aiGraces = new Dictionary<string, List<int>>();

        private void AiAnswer(Lord lord, Prayer prayer)
        {
            var options = prayer.AllowedAnswers
                .Where(a => PrayerRules.Cost(prayer, a) <= lord.Power)
                .Where(a => a != PrayerAnswer.Sostituisci || prayer.Alternatives.Count > 0)
                .SelectMany(a => Enumerable.Repeat(a, Math.Max(1, lord.Personality.Weights.TryGetValue(a, out var w) ? w : 1)))
                .ToList();
            // Sceglie la carta che serve al suo obiettivo: quella con i tag del prossimo Sigillo, se c'è.
            var seal = lord.Seals.FirstOrDefault(x => !x.Completed);
            var cards = prayer.Choices;
            var useful = seal == null || seal.RequiredTags.Count == 0 ? -1
                : cards.Select((c, i) => (c, i)).Where(x => x.c != null && x.c.HasAnyTag(seal.RequiredTags)).Select(x => x.i).DefaultIfEmpty(-1).First();
            var pick = useful >= 0 ? useful : cards.Count > 1 ? R.Range(0, cards.Count) : 0;
            // Una supplica la ascolta se può, ma non all'infinito: al terzo salvataggio in 5 giorni lo lascia al suo destino.
            if (prayer.Type == PrayerType.Supplica)
            {
                if (!_aiGraces.TryGetValue(prayer.HeroId, out var days)) _aiGraces[prayer.HeroId] = days = new List<int>();
                days.RemoveAll(d => d < State.Day - 5);
                if (days.Count >= 3) options.Clear();
                else if (options.Any(a => a != PrayerAnswer.Taci))
                {
                    options.RemoveAll(a => a == PrayerAnswer.Taci);
                    days.Add(State.Day);
                }
            }
            var choice = options.Count > 0 ? R.Pick(options) : PrayerAnswer.Taci;
            // Una carta utile non la lascia cadere, se può pagarla.
            if (useful >= 0 && choice == PrayerAnswer.Taci && prayer.AllowedAnswers.Contains(PrayerAnswer.Concedi)
                && PrayerRules.Cost(prayer, PrayerAnswer.Concedi, pick) <= lord.Power) choice = PrayerAnswer.Concedi;
            Resolve(prayer, choice, alternativeIndex: pick, priceIndex: R.Range(0, 2));
        }

        /// <summary>Applica una risposta (o il silenzio di una candela spenta).</summary>
        public AnswerResult Resolve(Prayer prayer, PrayerAnswer answer, bool expiredCandle = false, int alternativeIndex = 0, int priceIndex = 0)
        {
            State.Altar.Remove(prayer);
            var hero = State.Hero(prayer.HeroId);
            var lord = State.Lord(prayer.LordId);
            var result = new AnswerResult { Ok = true };
            if (hero == null || !hero.Alive || lord == null || hero.Pact == null || hero.Pact.LordId != lord.Id)
                return new AnswerResult { Error = "Il warlock non c'è più." };

            var cost = expiredCandle ? 0 : PrayerRules.Cost(prayer, answer, alternativeIndex);
            if (!lord.Spend(cost, "preghiere")) { answer = PrayerAnswer.Taci; cost = 0; }
            result.Cost = cost;

            var bond = hero.Pact;
            var (dev, dis) = PrayerRules.BondDelta(prayer, answer, hero);
            string gift = null;

            switch (prayer.Type)
            {
                case PrayerType.Supplica:
                    gift = ResolvePlea(prayer, hero, answer, alternativeIndex);
                    break;
                case PrayerType.Tentazione:
                    gift = ResolveTemptation(prayer, hero, answer);
                    break;
                case PrayerType.Ascensione:
                    gift = ResolveAscension(hero, lord, answer);
                    break;
                case PrayerType.Intercessione:
                    gift = ResolveIntercession(prayer, hero, lord, answer);
                    break;
                default:
                    gift = ResolveGift(prayer, hero, answer, alternativeIndex, priceIndex);
                    break;
            }

            // Il warlock potrebbe essere morto, asceso o passato a un altro Lord.
            if (hero.Alive && hero.Pact == bond)
            {
                bond.AddDevotion(dev);
                bond.AddDistrust(dis);
                if (answer == PrayerAnswer.Rilancia) bond.AddCraving(1);
                if (answer != PrayerAnswer.Taci) bond.LastGiftDay = State.Day;
            }

            if (prayer.Type == PrayerType.Crescita)
            {
                // La prossima scelta dello stesso livello, poi si riprende a salire.
                var wasLocked = hero.LevelLocked;
                hero.LevelLocked = false;
                NextChoice(hero);
                if (wasLocked && !hero.LevelLocked && hero.Alive) GainXp(hero, 0);
            }
            else if (prayer.Blocking)
            {
                hero.LevelLocked = false;
                if (hero.Alive) GainXp(hero, 0);
            }

            result.Summary = gift ?? (answer == PrayerAnswer.Taci ? "silenzio" : "nessun effetto");
            if (lord.IsPlayer && prayer.Type != PrayerType.Supplica)
            {
                var e = Emit("risposta", new[] { hero }, hero.RegionId, lord.Id, result.Summary);
                NarrateSign(hero, answer, Templates, e);
            }
            return result;
        }

        /// <summary>Apre la prossima scelta di livello in coda (una alla volta, così le carte non si ripetono).</summary>
        private void NextChoice(Hero hero)
        {
            if (hero == null) return;
            if (hero.Pact == null || !hero.Alive)
            {
                hero.PendingChoices.Clear();
                return;
            }
            if (State.Altar.HasPending(hero.Id, PrayerType.Crescita))
            {
                hero.LevelLocked = true;
                return;
            }
            while (hero.PendingChoices.Count > 0 && hero.Pact != null)
            {
                var kind = hero.PendingChoices[0];
                hero.PendingChoices.RemoveAt(0);
                var reason = kind == CardKind.Pacchetto ? "ha appena stretto il patto" : $"è salito al livello {hero.Level}";
                var prayer = CreatePrayer(hero, PrayerType.Crescita, hero.Level, reason, kind: kind, choicesLeft: hero.PendingChoices.Count);
                if (prayer != null && State.Altar.Find(prayer.Id) != null)
                {
                    hero.LevelLocked = true;
                    return;
                }
            }
        }

        /// <summary>Aggiunge una carta al patto; un pacchetto aggiunge tutto quello che contiene.</summary>
        private static void Grant(Hero hero, Card card, bool empowered = false)
        {
            if (card == null) return;
            if (card.Bundle == null)
            {
                hero.Pact.Cards.Add(new OwnedCard(card, empowered));
                return;
            }
            foreach (var id in card.Bundle)
            {
                var inner = CardPool.Get(id);
                if (inner != null && !hero.Pact.Has(id)) hero.Pact.Cards.Add(new OwnedCard(inner));
            }
        }

        /// <summary>Il patrono è il Lord: ai livelli 3, 6, 10, 14 il suo dono arriva da solo.</summary>
        private void GrantPatronGift(Hero hero)
        {
            if (!WarlockCatalog.PatronGifts.TryGetValue(hero.Level, out var id) || hero.Pact.Has(id)) return;
            var card = CardPool.Get(id);
            if (card == null) return;
            hero.Pact.Cards.Add(new OwnedCard(card));
            Emit("patrono", new[] { hero }, hero.RegionId, hero.Pact.LordId, card.Name);
        }

        private string ResolveGift(Prayer prayer, Hero hero, PrayerAnswer answer, int alternativeIndex, int priceIndex)
        {
            var bond = hero.Pact;
            if (prayer.Type == PrayerType.Crescita)
            {
                // Taci: sceglie lui, la carta che voleva.
                var pick = answer == PrayerAnswer.Taci ? prayer.Requested : prayer.Choice(alternativeIndex);
                if (pick == null) return null;
                Grant(hero, pick);
                return answer == PrayerAnswer.Taci ? $"sceglie da solo: {pick.Name}" : $"{WarlockCatalog.KindName(prayer.ChoiceKind).ToLowerInvariant()}: {pick.Name}";
            }
            switch (answer)
            {
                case PrayerAnswer.Concedi:
                {
                    var card = prayer.Choice(alternativeIndex);
                    bond.Cards.Add(new OwnedCard(card));
                    return card == prayer.Requested ? $"riceve {card.Name}" : $"chiedeva {prayer.Requested.Name}, riceve {card.Name}";
                }
                case PrayerAnswer.ConcediColPrezzo:
                {
                    var price = prayer.PriceOptions.Count > 0 ? prayer.PriceOptions[Dice.Clamp(priceIndex, 0, prayer.PriceOptions.Count - 1)] : PactPrice.All[0];
                    bond.Cards.Add(new OwnedCard(prayer.Requested));
                    ApplyPrice(hero, price);
                    return $"riceve {prayer.Requested.Name}, al prezzo di: {price.Name.ToLowerInvariant()}";
                }
                case PrayerAnswer.Sostituisci:
                {
                    var alt = prayer.Alternatives[Dice.Clamp(alternativeIndex, 0, prayer.Alternatives.Count - 1)];
                    bond.Cards.Add(new OwnedCard(alt));
                    return $"chiedeva {prayer.Requested.Name}, riceve {alt.Name}";
                }
                case PrayerAnswer.Rilancia:
                {
                    var card = prayer.Choice(alternativeIndex);
                    bond.Cards.Add(new OwnedCard(card, empowered: true));
                    return $"riceve {card.Name} potenziata";
                }
                default:
                    return null;
            }
        }

        private void ApplyPrice(Hero hero, PactPrice price)
        {
            hero.Pact.Prices.Add(price);
            if (price.LosesMemory && hero.Memories.Count > 0) hero.Memories.RemoveAt(0);
            hero.Hp = Math.Min(hero.Hp, hero.MaxHp);
        }

        private string ResolvePlea(Prayer prayer, Hero hero, PrayerAnswer answer, int choice)
        {
            var party = State.Party(prayer.PartyId ?? hero.PartyId);
            var battle = party?.Battle;
            if (!hero.Dying) return null;

            if (answer == PrayerAnswer.Taci)
            {
                party?.AddLog($"{hero.Name} muore senza risposta.");
                Kill(hero, "abbandono");
                battle?.Recheck();
                DisbandIfLeaderless(party);
                return null;
            }

            hero.Dying = false;
            var help = prayer.Choice(choice)?.Id ?? "aiuto_rialzati";
            // Nello stesso scontro il Lord rialza un eroe al massimo maxGracesPerBattle volte: poi può solo farlo fuggire.
            var times = party != null && party.Graces.TryGetValue(hero.Id, out var g) ? g : 0;
            if (times >= Balance.Current.maxGracesPerBattle && help != "aiuto_fuga") help = "aiuto_fuga";
            if (party != null) party.Graces[hero.Id] = times + 1;
            string text;
            switch (help)
            {
                case "aiuto_fuga":
                    hero.Hp = 1;
                    battle?.Remove(hero);
                    if (party != null)
                    {
                        party.MemberIds.Remove(hero.Id);
                        hero.PartyId = null;
                    }
                    text = "svanisce nell'ombra e si salva";
                    party?.AddLog($"{hero.Name} svanisce nell'ombra!");
                    break;
                case "aiuto_fiamma":
                    hero.Hp = (int)Math.Ceiling(hero.MaxHp / 2f);
                    battle?.Rejoin(hero);
                    var side = battle?.Find(hero.Id)?.Side == BattleSide.Party ? BattleSide.Foes : BattleSide.Party;
                    battle?.Blast(side, R.D(6) + R.D(6) + hero.Level, hero.Id);
                    text = "si rialza in un'esplosione di fuoco";
                    party?.AddLog($"{hero.Name} si rialza tra le fiamme!");
                    break;
                default:
                    hero.Hp = (int)Math.Ceiling(hero.MaxHp / 2f);
                    hero.FuryTicks = 8;
                    battle?.Rejoin(hero);
                    text = "si rialza con una furia nuova";
                    party?.AddLog($"Una voce antica risponde: {hero.Name} si rialza!");
                    break;
            }
            Emit("grazia", new[] { hero }, hero.RegionId, hero.Pact.LordId, text);
            return text;
        }

        private string ResolveTemptation(Prayer prayer, Hero hero, PrayerAnswer answer)
        {
            if (answer != PrayerAnswer.Taci) return answer == PrayerAnswer.Concedi ? "resta, comprato col Potere" : "resta, per paura";
            if (!hero.Pact.ApostasyRisk) return "resta, ma ci pensa ancora";
            Apostasy(hero, State.Lord(prayer.TempterLordId));
            return "passa a un altro Lord";
        }

        /// <summary>Il warlock rinnega il suo Lord e, se c'è posto, passa al tentatore.</summary>
        public void Apostasy(Hero hero, Lord tempter)
        {
            var old = hero.Pact.LordId;
            hero.RenouncedLordId = old;
            State.Altar.RemoveAllFor(hero.Id);
            if (tempter != null && !tempter.InOblivion && State.WarlocksOf(tempter.Id).Count() < tempter.Grip)
            {
                hero.Pact = new PactBond(tempter.Id, State.Day, devotion: 4, distrust: 2);
                Emit("apostasia", new[] { hero }, hero.RegionId, tempter.Id);
            }
            else
            {
                hero.Pact = null;
                var e = Emit("apostasia", new[] { hero }, hero.RegionId, null);
                e.Extra["lord"] = "nessuno";
                // In Racconto la sua compagnia, rimasta senza warlock, si scioglie.
                var party = State.Party(hero.PartyId);
                if (State.Story && party != null && party.Mission == MissionType.Avventura && party.State != PartyState.Battaglia
                    && !State.Members(party).Any(h => h.IsWarlock)) Disband(party, "sciolta");
            }
        }

        private string ResolveAscension(Hero hero, Lord lord, PrayerAnswer answer)
        {
            switch (answer)
            {
                case PrayerAnswer.Concedi:
                    lord.BonusGrip++;
                    lord.Earn(Balance.Current.ascensionReward, "ascensione");
                    Emit("ascensione", new[] { hero }, hero.RegionId, lord.Id, "diventa un servitore eterno del suo Lord");
                    RemoveFromWorld(hero, "asceso");
                    return "diventa un servitore eterno (+1 Presa per sempre)";
                case PrayerAnswer.Rilancia:
                    hero.Pact = null;
                    hero.RenouncedLordId = null;
                    Emit("ascensione", new[] { hero }, hero.RegionId, lord.Id, "libero dal patto, diventa leggenda");
                    lord.Essence += 3;
                    return "libero dal patto (+3 Essenza)";
                default:
                    return null;
            }
        }

        private void RemoveFromWorld(Hero hero, string cause)
        {
            var party = State.Party(hero.PartyId);
            party?.MemberIds.Remove(hero.Id);
            party?.Battle?.Remove(hero);
            State.Altar.RemoveAllFor(hero.Id);
            hero.Die();
            State.Dead.Add(new DeadRecord { Name = hero.Name, Level = hero.Level, Day = State.Day, LordId = hero.Pact?.LordId, Cause = cause });
        }

        private string ResolveIntercession(Prayer prayer, Hero hero, Lord lord, PrayerAnswer answer)
        {
            if (answer != PrayerAnswer.Concedi) return null;
            var companion = State.Hero(prayer.CompanionId);
            if (companion == null || !companion.Alive || companion.IsWarlock) return "il compagno non c'è più";
            if (State.WarlocksOf(lord.Id).Count() >= lord.Grip)
            {
                lord.Earn(PrayerRules.Cost(prayer, answer), "rimborso_preghiere");
                return "non hai Presa libera: il patto non regge";
            }
            Bind(companion, lord);
            return $"{companion.Name} riceve il patto";
        }
    }
}
