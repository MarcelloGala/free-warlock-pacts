using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Combat
{
    public enum HitKind
    {
        Miss,
        Damage,
        Crit,
        Heal,
        Buff
    }

    public readonly struct Hit
    {
        public readonly string TargetId;
        public readonly HitKind Kind;
        public readonly int Value;

        public Hit(string targetId, HitKind kind, int value)
        {
            TargetId = targetId;
            Kind = kind;
            Value = value;
        }
    }

    /// <summary>Che cosa ha fatto un combattente nel suo turno, per l'animazione.</summary>
    public enum ActionKind
    {
        Mischia,
        Distanza,
        Incantesimo,
        Area,
        Cura,
        Speciale,
        Attesa
    }

    /// <summary>Un turno completo: spostamenti, colpi e la cronaca con i tiri di dado.</summary>
    public sealed class BattleAction
    {
        public string ActorId { get; }
        public IReadOnlyList<Hit> Hits { get; }
        public string Text { get; }
        public ActionKind Kind { get; set; } = ActionKind.Mischia;
        /// <summary>Caselle attraversate da chi si muove (in ordine).</summary>
        public List<(string id, int x, int y)> Moves { get; } = new List<(string, int, int)>();
        /// <summary>Le righe della cronaca, una per tiro.</summary>
        public List<string> Lines { get; } = new List<string>();

        public BattleAction(string actorId, IReadOnlyList<Hit> hits, string text)
        {
            ActorId = actorId;
            Hits = hits;
            Text = text;
        }
    }

    public enum BattleOutcome
    {
        Ongoing,
        PartyWon,
        FoesWon
    }

    /// <summary>
    /// Battaglia a turni con le regole di D&D 5e (SRD): iniziativa, griglia 8x8 con movimento e attacchi di opportunità,
    /// tiri per colpire contro CA, vantaggio e svantaggio, tiri salvezza, incantesimi con slot, privilegi di classe,
    /// condizioni e tiri contro la morte. Un turno per passo, così si può guardare con calma.
    /// Gli eroi con un patto che finiscono a 0 PF restano "a terra" e possono pregare (Supplica).
    /// </summary>
    public sealed class Battle
    {
        public const int Size = 8;

        private readonly IRandom _random;
        private readonly List<Combatant> _order = new List<Combatant>();
        private int _turn;

        public IReadOnlyList<Combatant> PartySide { get; }
        public IReadOnlyList<Combatant> FoeSide { get; }
        public int Round { get; private set; } = 1;
        public BattleAction LastAction { get; private set; }
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;
        public int Danger { get; }

        /// <summary>Un eroe col patto è appena finito a terra: il simulatore apre la Supplica.</summary>
        public event Action<Hero, Combatant> HeroDowned;
        /// <summary>Un eroe è morto (tre tiri contro la morte falliti, danno massiccio, o lasciato morire).</summary>
        public event Action<Hero, Combatant> HeroKilled;

        // Cronaca e spostamenti del turno in corso.
        private List<Hit> _hits;
        private BattleAction _current;

        public Battle(IRandom random, IEnumerable<Combatant> party, IEnumerable<Combatant> foes, int danger)
        {
            _random = random;
            PartySide = party.ToList();
            FoeSide = foes.ToList();
            Danger = danger;

            Deploy(PartySide, near: true);
            Deploy(FoeSide, near: false);

            // Iniziativa: d20 + Destrezza (i mostri usano il loro bonus).
            var rolls = PartySide.Concat(FoeSide)
                .Select(c => (c, roll: _random.D(20) + Initiative(c) + _random.NextDouble()))
                .OrderByDescending(x => x.roll)
                .Select(x => x.c);
            _order.AddRange(rolls);
        }

        private static int Initiative(Combatant c) => c.IsHero ? c.Hero.Mod(Ability.Des) : c.Monster.SaveBonus / 2;

        /// <summary>Schieramento: il party nell'angolo in basso a destra, i nemici in alto a sinistra. Mischia davanti.</summary>
        private void Deploy(IReadOnlyList<Combatant> side, bool near)
        {
            var cells = new List<(int x, int y)>();
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Size; y++)
                    if (near ? x + y >= 10 && x >= 4 && y >= 4 : x + y <= 4 && x <= 3 && y <= 3)
                        cells.Add((x, y));
            // Davanti = più vicino al centro.
            cells = cells.OrderBy(c => Math.Abs(c.x + c.y - (Size - 1))).ThenBy(c => Math.Abs(c.x - c.y)).ToList();
            var ordered = side.OrderBy(c => c.IsRanged || (c.IsHero && (c.Hero.Kit.Caster == CasterKind.Pieno || c.Hero.Kit.Caster == CasterKind.Patto) && c.Hero.Class.Name != "Chierico") ? 1 : 0).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                var cell = cells[Math.Min(i, cells.Count - 1)];
                ordered[i].X = cell.x;
                ordered[i].Y = cell.y;
            }
        }

        public IEnumerable<Combatant> All => PartySide.Concat(FoeSide);
        public Combatant Find(string id) => All.FirstOrDefault(c => c.Id == id);
        public bool AnyDown => All.Any(c => c.Down);

        /// <summary>I prossimi a muovere, in ordine di iniziativa (per la barra dei turni della UI).</summary>
        public List<Combatant> Upcoming(int count)
        {
            var list = new List<Combatant>();
            if (_order.Count == 0) return list;
            for (var i = 0; i < _order.Count * 2 && list.Count < count; i++)
            {
                var c = _order[(_turn + i) % _order.Count];
                if ((c.Standing || (c.Unconscious && !c.Has(Condition.Stabile))) && !list.Contains(c)) list.Add(c);
            }
            return list;
        }

        private IReadOnlyList<Combatant> Allies(Combatant c) => c.Side == BattleSide.Party ? PartySide : FoeSide;
        private IReadOnlyList<Combatant> Enemies(Combatant c) => c.Side == BattleSide.Party ? FoeSide : PartySide;
        private List<Combatant> StandingEnemies(Combatant c) => Enemies(c).Where(e => e.Standing).ToList();

        public static int Dist(Combatant a, Combatant b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        private static int Dist(int x1, int y1, int x2, int y2) => Math.Max(Math.Abs(x1 - x2), Math.Abs(y1 - y2));
        private bool Occupied(int x, int y, Combatant except) => All.Any(c => c != except && c.X == x && c.Y == y && (c.Standing || c.Down || c.Unconscious));

        // ------------------------------------------------------------------ turni

        /// <summary>Esegue il turno del prossimo combattente che può agire (o tirare contro la morte).</summary>
        public BattleAction Step()
        {
            CheckOutcome();
            if (Outcome != BattleOutcome.Ongoing) return null;

            // Nessuno più in campo (tutti fuggiti con Fuga nell'Ombra): lo scontro finisce senza vincitori in campo.
            if (_order.Count == 0)
            {
                Outcome = BattleOutcome.FoesWon;
                return null;
            }
            if (_turn >= _order.Count) _turn = 0;

            Combatant actor = null;
            for (var guard = 0; guard < _order.Count + 1; guard++)
            {
                var candidate = _order[_turn];
                _turn++;
                if (_turn >= _order.Count)
                {
                    _turn = 0;
                    Round++;
                }
                if (candidate.Standing || (candidate.Unconscious && !candidate.Has(Condition.Stabile)))
                {
                    actor = candidate;
                    break;
                }
            }
            if (actor == null)
            {
                CheckOutcome();
                return null;
            }

            Begin(actor.Id);
            StartTurn(actor);
            if (actor.Unconscious) DeathSave(actor);
            else if (actor.Has(Condition.Paralizzato))
            {
                Say($"{actor.Name} è paralizzato e non può muoversi.");
                _current.Kind = ActionKind.Attesa;
            }
            else if (actor.IsHero) HeroTurn(actor);
            else MonsterTurn(actor);
            EndTurn(actor);

            LastAction = Finish();
            CheckOutcome();
            return LastAction;
        }

        private void Begin(string actorId)
        {
            _hits = new List<Hit>();
            _current = new BattleAction(actorId, _hits, "");
        }

        private BattleAction Finish()
        {
            var text = string.Join(" ", _current.Lines);
            var a = new BattleAction(_current.ActorId, _hits, text) { Kind = _current.Kind };
            a.Moves.AddRange(_current.Moves);
            a.Lines.AddRange(_current.Lines);
            return a;
        }

        private void Say(string line) => _current.Lines.Add(line);

        private void StartTurn(Combatant c)
        {
            c.ReactionUsed = false;
            c.Disengaged = false;
            c.SneakUsed = false;
            c.Reckless = false;
            if (c.Has(Condition.Paralizzato) && Round > c.ParalyzedUntilRound) c.Conditions &= ~Condition.Paralizzato;
            if (c.Has(Condition.Avvelenato) && Round > c.PoisonedUntilRound) c.Conditions &= ~Condition.Avvelenato;
            if (!c.IsHero && c.Monster.Regeneration > 0 && c.Standing && c.Hp < c.MaxHp)
            {
                var healed = c.Heal(c.Monster.Regeneration);
                if (healed > 0) Say($"{c.Name} si rigenera (+{healed}).");
            }
            if (!c.IsHero && c.Monster.Has(MonsterTrait.Soffio) && !c.BreathReady && _random.D(6) >= 5) c.BreathReady = true;
        }

        private void EndTurn(Combatant c)
        {
            if (c.RageRounds > 0) c.RageRounds--;
        }

        private void DeathSave(Combatant c)
        {
            _current.Kind = ActionKind.Attesa;
            var roll = _random.D(20);
            if (roll == 20)
            {
                c.Heal(1);
                Say($"{c.Name} tira contro la morte: 20! Si rialza con 1 PF.");
                return;
            }
            if (roll >= 10) c.DeathSuccesses++;
            else c.DeathFailures += roll == 1 ? 2 : 1;
            Say($"{c.Name} tira contro la morte: {roll} ({c.DeathSuccesses} successi, {c.DeathFailures} fallimenti).");
            if (c.DeathFailures >= 3) Die(c, null);
            else if (c.DeathSuccesses >= 3)
            {
                c.Conditions |= Condition.Stabile;
                Say($"{c.Name} è stabile.");
            }
        }

        private void Die(Combatant c, Combatant by)
        {
            if (!c.IsHero || !c.Hero.Alive) return;
            c.Hero.Die();
            Say($"{c.Name} muore.");
            HeroKilled?.Invoke(c.Hero, by);
        }

        // ------------------------------------------------------------------ eroi

        private void HeroTurn(Combatant c)
        {
            var hero = c.Hero;
            var cls = hero.Class.Name;
            var foes = StandingEnemies(c);
            if (foes.Count == 0)
            {
                Say($"{c.Name} si guarda intorno.");
                _current.Kind = ActionKind.Attesa;
                return;
            }
            var move = c.Speed;
            if (c.Has(Condition.Prono))
            {
                c.Conditions &= ~Condition.Prono;
                move /= 2;
                Say($"{c.Name} si rialza.");
            }
            var bonusUsed = false;

            // Azioni bonus che vengono prima.
            if (cls == "Barbara" && !c.Raging)
            {
                c.RageRounds = 10;
                bonusUsed = true;
                Say($"{c.Name} entra in furia!");
            }
            if (cls == "Guerriero" && !c.UsedSecondWind && c.Hp < c.MaxHp / 2)
            {
                c.UsedSecondWind = true;
                bonusUsed = true;
                var healed = c.Heal(_random.D(10) + hero.Level);
                _hits.Add(new Hit(c.Id, HitKind.Heal, healed));
                Say($"{c.Name} usa Recuperare Energie (+{healed} PF).");
            }
            var hurt = WoundedAlly(c);
            if (!bonusUsed && hurt != null && c.Slots > 0 && (cls == "Chierico" || cls == "Bardo"))
            {
                bonusUsed = true;
                HealingWord(c, hurt);
                hurt = WoundedAlly(c);
            }
            // Pozioni (SRD 5.2): azione bonus per berla, o per darla a chi è a terra a un passo da lui.
            if (!bonusUsed && hero.PotionCount > 0 && c.Hp <= c.MaxHp * Simulation.Balance.Current.potionDrinkBelow)
            {
                bonusUsed = true;
                UsePotion(c, c);
            }
            if (!bonusUsed && hero.PotionCount > 0)
            {
                var fallen = Allies(c).Where(a => (a.Unconscious || a.Down) && Dist(c, a) - 1 <= move).OrderBy(a => Dist(c, a)).FirstOrDefault();
                if (fallen != null)
                {
                    MoveToward(c, fallen, 1, ref move);
                    if (!c.Standing) return;
                    if (Dist(c, fallen) <= 1)
                    {
                        bonusUsed = true;
                        UsePotion(c, fallen);
                    }
                }
            }
            if (bonusUsed) hurt = WoundedAlly(c);
            if (!bonusUsed && cls == "Ranger" && c.Slots > 0 && (c.MarkedTargetId == null || Find(c.MarkedTargetId)?.Standing != true))
            {
                bonusUsed = true;
                c.Slots--;
                var mark = Nearest(c, foes);
                c.MarkedTargetId = mark.Id;
                Say($"{c.Name} lancia Marchio del Cacciatore su {mark.Name}.");
            }
            if (!bonusUsed && c.Knows("maledizione") && c.Slots > 0 && (c.MarkedTargetId == null || Find(c.MarkedTargetId)?.Standing != true))
            {
                bonusUsed = true;
                c.Slots--;
                var cursed = foes.OrderByDescending(f => f.Hp).First();
                c.MarkedTargetId = cursed.Id;
                _hits.Add(new Hit(cursed.Id, HitKind.Buff, 0));
                Say($"{c.Name} lancia Maledizione su {cursed.Name}: +1d6 a ogni colpo.");
            }
            if (!bonusUsed && cls == "Bardo" && c.Inspirations > 0)
            {
                var ally = Allies(c).Where(a => a != c && a.Standing && a.InspirationDie == 0).OrderByDescending(a => a.Level).FirstOrDefault();
                if (ally != null)
                {
                    bonusUsed = true;
                    c.Inspirations--;
                    ally.InspirationDie = hero.Level >= 5 ? 8 : 6;
                    _hits.Add(new Hit(ally.Id, HitKind.Buff, 0));
                    Say($"{c.Name} dà un dado d'Ispirazione Bardica a {ally.Name}.");
                }
            }

            // Potere ad area del patto, una volta per scontro, se i nemici sono almeno due.
            if (hero.AreaDamage > 0 && !c.UsedArea && foes.Count >= 2)
            {
                c.UsedArea = true;
                _current.Kind = ActionKind.Area;
                Say($"{c.Name} scatena il potere del patto (CD {c.SpellDc}, Destrezza).");
                foreach (var f in foes) SaveForHalf(c, f, hero.AreaDamage + _random.D(6) + _random.D(6), Ability.Des, c.SpellDc, "potere del patto");
                return;
            }

            // Curatori: chi è svenuto o a terra prima di tutto.
            if (hurt != null && cls == "Chierico" && c.Slots > 0)
            {
                MoveToward(c, hurt, 1, ref move);
                if (Dist(c, hurt) <= 1)
                {
                    c.Slots--;
                    var slot = Math.Min(c.MaxSlotLevel, 1 + hero.Level / 6);
                    var healed = hurt.Heal(Roll(slot, 8) + c.SpellMod);
                    _hits.Add(new Hit(hurt.Id, HitKind.Heal, healed));
                    _current.Kind = ActionKind.Cura;
                    Say($"{c.Name} lancia Cura Ferite su {hurt.Name} (+{healed} PF).");
                    return;
                }
            }
            if (cls == "Paladina" && c.LayOnHands > 0 && hurt != null && (hurt.Unconscious || hurt.Down))
            {
                MoveToward(c, hurt, 1, ref move);
                if (Dist(c, hurt) <= 1)
                {
                    var amount = Math.Min(c.LayOnHands, Math.Max(1, hurt.MaxHp / 2));
                    c.LayOnHands -= amount;
                    var healed = hurt.Heal(amount);
                    _hits.Add(new Hit(hurt.Id, HitKind.Heal, healed));
                    _current.Kind = ActionKind.Cura;
                    Say($"{c.Name} impone le mani su {hurt.Name} (+{healed} PF).");
                    return;
                }
            }

            switch (cls)
            {
                case "Maga":
                    WizardTurn(c, foes, ref move);
                    return;
                case "Chierico":
                    if (!AnyAdjacentFoe(c) || hero.IsWarlock)
                    {
                        CantripOrBlast(c, foes, ref move, "Fiamma Sacra");
                        return;
                    }
                    break;
                case "Bardo":
                    CantripOrBlast(c, foes, ref move, "Beffa Crudele");
                    return;
                case "Ranger":
                    RangedWeaponTurn(c, foes, ref move);
                    return;
                case "Warlock":
                    // Warlock puro: usa quello che ha scelto salendo di livello.
                    if (hero.IsWarlock)
                    {
                        PactTurn(c, foes, ref move, bonusUsed);
                        return;
                    }
                    break;
            }

            MeleeTurn(c, foes, ref move, bonusUsed);
        }

        private Combatant WoundedAlly(Combatant c) =>
            Allies(c).Where(a => a.Unconscious || a.Down || (a.Standing && a.Hp < a.MaxHp * 0.3))
                .OrderBy(a => a.Unconscious || a.Down ? 0 : 1).ThenBy(a => (float)a.Hp / a.MaxHp).FirstOrDefault();

        private void HealingWord(Combatant c, Combatant target)
        {
            c.Slots--;
            var slot = Math.Min(c.MaxSlotLevel, 1 + c.Level / 6);
            var healed = target.Heal(Roll(slot, 4) + c.SpellMod);
            _hits.Add(new Hit(target.Id, HitKind.Heal, healed));
            _current.Kind = ActionKind.Cura;
            Say($"{c.Name} pronuncia una Parola Guaritrice su {target.Name} (+{healed} PF).");
        }

        private void UsePotion(Combatant c, Combatant target)
        {
            var kind = c.Hero.TakePotion(target.MaxHp - Math.Max(0, target.Hp));
            if (kind == null) return;
            var healed = target.Heal(Roll(PotionRules.Dice(kind.Value), 4) + PotionRules.Plus(kind.Value));
            _hits.Add(new Hit(target.Id, HitKind.Heal, healed));
            var name = PotionRules.Name(kind.Value);
            Say(target == c ? $"{c.Name} beve una {name} (+{healed} PF)." : $"{c.Name} fa bere una {name} a {target.Name} (+{healed} PF).");
        }

        private void MeleeTurn(Combatant c, List<Combatant> foes, ref int move, bool bonusUsed)
        {
            var hero = c.Hero;
            var cls = hero.Class.Name;
            // La ladra cerca un bersaglio con un alleato accanto (attacco furtivo); gli altri il più vicino, poi il più debole.
            var target = cls == "Ladra"
                ? foes.OrderBy(f => AllyAdjacentTo(c, f) ? 0 : 1).ThenBy(f => Dist(c, f)).ThenBy(f => f.Hp).First()
                : foes.OrderBy(f => Dist(c, f)).ThenBy(f => f.Hp).First();

            var reachable = Dist(c, target) - 1 <= move;
            if (!reachable && hero.IsWarlock && HasAttackCantrip(c))
            {
                // Troppo lontano: il patto parla per lui.
                EldritchBlast(c, target);
                return;
            }
            MoveToward(c, target, 1, ref move);
            if (!c.Standing) return;
            if (Dist(c, target) > 1)
            {
                Say($"{c.Name} avanza verso {target.Name}.");
                _current.Kind = ActionKind.Attesa;
                return;
            }

            var attacks = 1 + (hero.Level >= 5 && cls != "Ladra" ? 1 : 0) + (cls == "Guerriero" && hero.Level >= 11 ? 1 : 0);
            if (cls == "Guerriero" && hero.Level >= 2 && !c.UsedActionSurge && (target.Hp > 15 || c.Hp < c.MaxHp / 2))
            {
                c.UsedActionSurge = true;
                attacks *= 2;
                Say($"{c.Name} usa Azione Impetuosa!");
            }
            if (cls == "Barbara") c.Reckless = true;
            _current.Kind = ActionKind.Mischia;

            for (var i = 0; i < attacks; i++)
            {
                if (!target.Standing)
                {
                    target = StandingEnemies(c).Where(f => Dist(c, f) <= 1).OrderBy(f => f.Hp).FirstOrDefault();
                    if (target == null) break;
                }
                WeaponAttack(c, target, hero.WeaponName, ranged: false);
            }

            // Azione Scaltra: la ladra si disimpegna e arretra.
            if (cls == "Ladra" && hero.Level >= 2 && !bonusUsed && move > 0 && c.Standing)
            {
                c.Disengaged = true;
                Say($"{c.Name} si disimpegna con un'Azione Scaltra.");
                MoveAway(c, ref move);
            }
        }

        private void RangedWeaponTurn(Combatant c, List<Combatant> foes, ref int move)
        {
            if (AnyAdjacentFoe(c)) MoveAway(c, ref move);
            if (!c.Standing) return;
            var target = c.MarkedTargetId != null && Find(c.MarkedTargetId)?.Standing == true ? Find(c.MarkedTargetId) : foes.OrderBy(f => f.Hp).First();
            if (c.Hero.IsWarlock && ExpectedBlast(c) > ExpectedWeapon(c) * (c.Hero.Level >= 5 ? 2 : 1))
            {
                EldritchBlast(c, target);
                return;
            }
            _current.Kind = ActionKind.Distanza;
            var attacks = 1 + (c.Hero.Level >= 5 ? 1 : 0);
            for (var i = 0; i < attacks; i++)
            {
                if (!target.Standing)
                {
                    var next = StandingEnemies(c);
                    if (next.Count == 0) break;
                    target = next.OrderBy(f => f.Hp).First();
                }
                WeaponAttack(c, target, c.Hero.WeaponName, ranged: true);
            }
        }

        private void WizardTurn(Combatant c, List<Combatant> foes, ref int move)
        {
            if (AnyAdjacentFoe(c)) MoveAway(c, ref move);
            if (!c.Standing) return;
            var hero = c.Hero;
            var cluster = foes.OrderByDescending(f => foes.Count(o => Dist(f, o) <= 2)).First();
            var inCluster = foes.Where(o => Dist(cluster, o) <= 2).ToList();

            if (c.Slots > 0 && c.MaxSlotLevel >= 3 && inCluster.Count >= 2)
            {
                c.Slots--;
                _current.Kind = ActionKind.Area;
                var dice = 8 + Math.Max(0, Math.Min(c.MaxSlotLevel, 5) - 3);
                Say($"{c.Name} lancia Palla di Fuoco su {cluster.Name} (CD {c.SpellDc}, Destrezza).");
                var damage = Roll(dice, 6);
                foreach (var f in inCluster) SaveForHalf(c, f, damage, Ability.Des, c.SpellDc, "palla di fuoco");
                return;
            }
            var close = foes.Where(o => Dist(cluster, o) <= 1).ToList();
            if (c.Slots > 0 && close.Count >= 2)
            {
                c.Slots--;
                _current.Kind = ActionKind.Area;
                Say($"{c.Name} lancia Mani Brucianti (CD {c.SpellDc}, Destrezza).");
                var damage = Roll(3 + Math.Min(2, c.MaxSlotLevel - 1), 6);
                foreach (var f in close) SaveForHalf(c, f, damage, Ability.Des, c.SpellDc, "mani brucianti");
                return;
            }
            var weak = foes.OrderBy(f => f.Hp).First();
            if (c.Slots > 1 && weak.Hp <= 10)
            {
                c.Slots--;
                _current.Kind = ActionKind.Incantesimo;
                var darts = 3 + Math.Max(0, Math.Min(c.MaxSlotLevel, 3) - 1);
                Say($"{c.Name} lancia Dardo Incantato: {darts} dardi, colpiscono sempre.");
                for (var i = 0; i < darts; i++)
                {
                    var t = StandingEnemies(c).OrderBy(f => f.Hp).FirstOrDefault();
                    if (t == null) break;
                    Damage(c, t, _random.D(4) + 1, false, "dardo");
                }
                return;
            }
            if (hero.IsWarlock && ExpectedBlast(c) >= DndRules.CantripDice(hero.Level) * 5.5)
            {
                EldritchBlast(c, weak);
                return;
            }
            _current.Kind = ActionKind.Incantesimo;
            SpellAttack(c, weak, "Dardo di Fuoco", DndRules.CantripDice(hero.Level), 10, 0);
        }

        private void CantripOrBlast(Combatant c, List<Combatant> foes, ref int move, string cantrip)
        {
            if (AnyAdjacentFoe(c)) MoveAway(c, ref move);
            if (!c.Standing) return;
            var target = foes.OrderByDescending(f => f.IsHero ? f.Level : f.MaxHp).First();
            if (c.Hero.IsWarlock && HasAttackCantrip(c))
            {
                var marked = c.MarkedTargetId != null ? Find(c.MarkedTargetId) : null;
                EldritchBlast(c, marked?.Standing == true ? marked : foes.OrderBy(f => f.Hp).First());
                return;
            }
            _current.Kind = ActionKind.Incantesimo;
            var dice = DndRules.CantripDice(c.Hero.Level);
            if (cantrip == "Beffa Crudele")
            {
                Say($"{c.Name} lancia Beffa Crudele a {target.Name} (CD {c.SpellDc}, Saggezza).");
                if (!Save(target, Ability.Sag, c.SpellDc))
                {
                    Damage(c, target, Roll(dice, 4), false, "beffa");
                    target.Conditions |= Condition.Beffato;
                }
            }
            else
            {
                Say($"{c.Name} lancia Fiamma Sacra su {target.Name} (CD {c.SpellDc}, Destrezza).");
                if (!Save(target, Ability.Des, c.SpellDc)) Damage(c, target, Roll(dice, 8), false, "fiamma sacra");
            }
        }

        private double ExpectedBlast(Combatant c)
        {
            if (c.Knows("deflagrazione_occulta")) return DndRules.CantripDice(c.Level) * (5.5 + (c.Knows("esplosione_agonizzante") ? c.PactMod : 0));
            var best = c.PactSpells(SpellUse.Attacco).Where(k => k.SpellLevel == 0).Select(k => (k.Spell.Die + 1) / 2.0).DefaultIfEmpty(0).Max();
            return DndRules.CantripDice(c.Level) * best;
        }

        private static bool HasAttackCantrip(Combatant c) => c.PactSpells(SpellUse.Attacco).Any(k => k.SpellLevel == 0);

        /// <summary>
        /// Turno di un warlock puro: maledizione già lanciata come azione bonus, poi difesa se è in pericolo,
        /// incantesimi ad area sui gruppi, controllo sul nemico più grosso, un incantesimo forte sui duri,
        /// altrimenti trucchetto (o l'arma del patto).
        /// </summary>
        private void PactTurn(Combatant c, List<Combatant> foes, ref int move, bool bonusUsed)
        {
            var hero = c.Hero;
            var slot = Math.Max(1, c.MaxSlotLevel);
            Card Best(SpellUse use) => c.PactSpells(use).Where(k => k.SpellLevel >= 1 && k.SpellLevel <= slot).OrderByDescending(k => k.SpellLevel).FirstOrDefault();

            if (c.Slots > 0 && !c.UsedWard && c.Hp < c.MaxHp * 0.6)
            {
                var ward = Best(SpellUse.Difesa);
                if (ward != null)
                {
                    c.Slots--;
                    c.UsedWard = true;
                    _current.Kind = ActionKind.Incantesimo;
                    if (ward.Id == "armatura_agathys")
                    {
                        c.TempHp = 5 * slot;
                        Say($"{c.Name} lancia {ward.Name}: un velo di gelo da {c.TempHp} punti ferita.");
                    }
                    else
                    {
                        c.WardArmor = 2;
                        Say($"{c.Name} lancia {ward.Name}: è più difficile da colpire (CA +2).");
                    }
                    _hits.Add(new Hit(c.Id, HitKind.Buff, 0));
                    return;
                }
            }

            if (c.Slots > 0)
            {
                var cluster = foes.OrderByDescending(f => foes.Count(o => Dist(f, o) <= 1)).First();
                var inCluster = foes.Where(o => Dist(cluster, o) <= 1).ToList();
                var area = Best(SpellUse.Area);
                if (area != null && inCluster.Count >= 2)
                {
                    c.Slots--;
                    _current.Kind = ActionKind.Area;
                    var dice = area.Spell.Dice + area.Spell.UpDice * (slot - area.SpellLevel);
                    Say($"{c.Name} lancia {area.Name} su {cluster.Name} (CD {c.PactDc}, {DndRules.AbilityName(area.Spell.Save)}).");
                    var damage = Roll(dice, area.Spell.Die);
                    foreach (var f in inCluster) SaveForHalf(c, f, damage, area.Spell.Save, c.PactDc, area.Name.ToLowerInvariant());
                    return;
                }

                var control = Best(SpellUse.Controllo);
                var big = foes.Where(f => !f.Has(Condition.Paralizzato)).OrderByDescending(f => f.Hp).FirstOrDefault();
                if (control != null && big != null && foes.Count >= 2 && big.Hp > ExpectedBlast(c) * 2)
                {
                    c.Slots--;
                    _current.Kind = ActionKind.Incantesimo;
                    Say($"{c.Name} lancia {control.Name} su {big.Name} (CD {c.PactDc}, {DndRules.AbilityName(control.Spell.Save)}).");
                    if (!Save(big, control.Spell.Save, c.PactDc))
                    {
                        if (control.Id == "raggio_indebolimento" || control.Id == "paura")
                        {
                            big.Conditions |= Condition.Avvelenato;
                            big.PoisonedUntilRound = Round + 2;
                            Say($"{big.Name} trema: i suoi colpi vanno a vuoto.");
                        }
                        else
                        {
                            big.Conditions |= Condition.Paralizzato;
                            big.ParalyzedUntilRound = Round + 1;
                            Say($"{big.Name} resta bloccato!");
                        }
                        _hits.Add(new Hit(big.Id, HitKind.Buff, 0));
                    }
                    return;
                }

                var strong = foes.OrderByDescending(f => f.Hp).First();
                var nuke = c.PactSpells(SpellUse.Salvezza).Concat(c.PactSpells(SpellUse.Attacco))
                    .Where(k => k.SpellLevel >= 1 && k.SpellLevel <= slot).OrderByDescending(k => k.SpellLevel).FirstOrDefault();
                if (nuke != null && strong.Hp > ExpectedBlast(c) * 1.5)
                {
                    c.Slots--;
                    var dice = nuke.Spell.Dice + nuke.Spell.UpDice * (slot - nuke.SpellLevel);
                    _current.Kind = ActionKind.Incantesimo;
                    if (nuke.Spell.Use == SpellUse.Salvezza)
                    {
                        Say($"{c.Name} lancia {nuke.Name} su {strong.Name} (CD {c.PactDc}, {DndRules.AbilityName(nuke.Spell.Save)}).");
                        SaveForHalf(c, strong, Roll(dice, nuke.Spell.Die), nuke.Spell.Save, c.PactDc, nuke.Name.ToLowerInvariant());
                    }
                    else
                    {
                        var before = strong.Hp;
                        SpellAttack(c, strong, nuke.Name, dice, nuke.Spell.Die, 0, usePact: true);
                        if (nuke.Id == "tocco_vampirico" && strong.Hp < before)
                        {
                            var healed = c.Heal((before - Math.Max(0, strong.Hp)) / 2);
                            if (healed > 0) _hits.Add(new Hit(c.Id, HitKind.Heal, healed));
                        }
                    }
                    return;
                }
            }

            if (hero.PactBlade || !HasAttackCantrip(c))
            {
                MeleeTurn(c, foes, ref move, bonusUsed);
                return;
            }
            CantripOrBlast(c, foes, ref move, "");
        }
        private double ExpectedWeapon(Combatant c) => (c.Hero.WeaponDie + 1) / 2.0 + c.DamageBonus;

        /// <summary>Deflagrazione Occulta: il trucchetto di ogni warlock. Un raggio per dado di trucchetto, 1d10 + modificatore.</summary>
        private void EldritchBlast(Combatant c, Combatant target)
        {
            _current.Kind = ActionKind.Incantesimo;
            if (!c.Knows("deflagrazione_occulta"))
            {
                // Senza Deflagrazione: il miglior trucchetto d'attacco che ha scelto.
                var cantrip = c.PactSpells(SpellUse.Attacco).Where(k => k.SpellLevel == 0).OrderByDescending(k => k.Spell.Die).FirstOrDefault();
                if (cantrip == null) return;
                SpellAttack(c, target, cantrip.Name, DndRules.CantripDice(c.Level), cantrip.Spell.Die, 0, usePact: true);
                return;
            }
            var agonizing = c.Knows("esplosione_agonizzante") ? c.PactMod : 0;
            var beams = DndRules.CantripDice(c.Level);
            for (var i = 0; i < beams; i++)
            {
                if (!target.Standing)
                {
                    var next = StandingEnemies(c);
                    if (next.Count == 0) return;
                    target = next.OrderBy(f => f.Hp).First();
                }
                SpellAttack(c, target, "Deflagrazione Occulta", 1, 10, agonizing, usePact: true);
            }
        }

        // ------------------------------------------------------------------ mostri

        private void MonsterTurn(Combatant c)
        {
            var m = c.Monster;
            var foes = StandingEnemies(c);
            if (foes.Count == 0)
            {
                Say($"{c.Name} ringhia.");
                _current.Kind = ActionKind.Attesa;
                return;
            }
            var move = c.Speed;
            if (c.Has(Condition.Prono))
            {
                c.Conditions &= ~Condition.Prono;
                move /= 2;
            }

            // Soffio e incantesimi ad area sul gruppo più fitto.
            var cluster = foes.OrderByDescending(f => foes.Count(o => Dist(f, o) <= 2)).First();
            var inCluster = foes.Where(o => Dist(cluster, o) <= 2).ToList();
            if ((m.Has(MonsterTrait.Soffio) && c.BreathReady) || (m.Has(MonsterTrait.Incantatore) && !c.UsedArea && inCluster.Count >= 2))
            {
                if (m.Has(MonsterTrait.Soffio)) c.BreathReady = false;
                else c.UsedArea = true;
                _current.Kind = ActionKind.Area;
                var (dice, die, dc, name) = m.Area;
                Say($"{c.Name} usa {name} (CD {dc}, Destrezza)!");
                var damage = Roll(dice, die);
                foreach (var f in inCluster) SaveForHalf(c, f, damage, Ability.Des, dc, name);
                return;
            }

            var melee = m.Attacks.Where(a => !a.Ranged).ToList();
            var ranged = m.Attacks.FirstOrDefault(a => a.Ranged);
            var target = PickMonsterTarget(c, foes);

            if (melee.Count == 0 || (ranged != null && Dist(c, target) - 1 > move))
            {
                // Incantatori e arcieri: restano lontani.
                if (AnyAdjacentFoe(c) && melee.Count == 0) MoveAway(c, ref move);
                if (!c.Standing || ranged == null) return;
                _current.Kind = ActionKind.Distanza;
                for (var i = 0; i < Math.Max(1, m.Multiattack); i++)
                {
                    if (!target.Standing)
                    {
                        var next = StandingEnemies(c);
                        if (next.Count == 0) return;
                        target = next.First();
                    }
                    MonsterAttack(c, target, ranged);
                }
                return;
            }

            MoveToward(c, target, 1, ref move);
            if (!c.Standing) return;
            if (Dist(c, target) > 1)
            {
                var adjacent = foes.FirstOrDefault(f => f.Standing && Dist(c, f) <= 1);
                if (adjacent == null)
                {
                    Say($"{c.Name} avanza verso {target.Name}.");
                    _current.Kind = ActionKind.Attesa;
                    return;
                }
                target = adjacent;
            }
            _current.Kind = ActionKind.Mischia;
            for (var i = 0; i < m.Multiattack; i++)
            {
                if (!target.Standing)
                {
                    target = StandingEnemies(c).FirstOrDefault(f => Dist(c, f) <= 1);
                    if (target == null) break;
                }
                MonsterAttack(c, target, melee[i % melee.Count]);
            }

            // Fuga agile (goblin): si disimpegna e arretra.
            if (m.Has(MonsterTrait.Agile) && move > 0 && c.Standing)
            {
                c.Disengaged = true;
                MoveAway(c, ref move);
            }
        }

        private Combatant PickMonsterTarget(Combatant c, List<Combatant> foes)
        {
            if (c.Monster.Has(MonsterTrait.Branco))
            {
                var pack = foes.Where(f => AllyAdjacentTo(c, f)).OrderBy(f => Dist(c, f)).FirstOrDefault();
                if (pack != null) return pack;
            }
            return foes.OrderBy(f => Dist(c, f)).ThenBy(f => f.ArmorClass).First();
        }

        private void MonsterAttack(Combatant c, Combatant target, MonsterAttack a)
        {
            var hit = Attack(c, target, a.Name, a.Bonus + c.DamageBonus / 2, a.Dice, a.Die, a.Plus + c.DamageBonus, a.Ranged, allowSneak: false);
            if (!hit || !target.Standing || a.Rider == AttackRider.Nessuno) return;
            switch (a.Rider)
            {
                case AttackRider.Prono:
                    if (!Save(target, Ability.For, a.RiderDc))
                    {
                        target.Conditions |= Condition.Prono;
                        Say($"{target.Name} finisce a terra, prono.");
                    }
                    break;
                case AttackRider.Paralisi:
                    if (!Save(target, Ability.Cos, a.RiderDc))
                    {
                        target.Conditions |= Condition.Paralizzato;
                        target.ParalyzedUntilRound = Round + 1;
                        Say($"{target.Name} è paralizzato!");
                    }
                    break;
                case AttackRider.Veleno:
                    if (!Save(target, Ability.Cos, a.RiderDc))
                    {
                        target.Conditions |= Condition.Avvelenato;
                        target.PoisonedUntilRound = Round + 2;
                        Damage(c, target, Roll(3, 6), false, "veleno");
                        Say($"{target.Name} è avvelenato.");
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ attacchi e tiri

        private bool WeaponAttack(Combatant c, Combatant target, string weapon, bool ranged)
        {
            var hero = c.Hero;
            var plus = c.DamageBonus + (c.Raging && !ranged ? 2 : 0);
            return Attack(c, target, weapon, c.AttackBonus, 1, hero.WeaponDie, plus, ranged, allowSneak: hero.Class.Name == "Ladra");
        }

        /// <summary>Tiro per colpire D&D: d20 (vantaggio/svantaggio) + bonus contro CA. 20 naturale = critico, dadi raddoppiati.</summary>
        private bool Attack(Combatant c, Combatant target, string what, int bonus, int dice, int die, int plus, bool ranged, bool allowSneak)
        {
            var (adv, dis) = Advantage(c, target, ranged);
            var r1 = _random.D(20);
            var r2 = _random.D(20);
            var nat = adv && !dis ? Math.Max(r1, r2) : dis && !adv ? Math.Min(r1, r2) : r1;
            var extra = 0;
            if (c.InspirationDie > 0)
            {
                extra = _random.D(c.InspirationDie);
                c.InspirationDie = 0;
            }
            if (c.Has(Condition.Beffato)) c.Conditions &= ~Condition.Beffato;
            var total = nat + bonus + extra;
            var crit = nat >= c.CritOn || (target.Has(Condition.Paralizzato) && !ranged && Dist(c, target) <= 1 && total >= target.ArmorClass);
            var rollText = adv && !dis ? $"{r1}/{r2} con vantaggio" : dis && !adv ? $"{r1}/{r2} con svantaggio" : $"{nat}";
            var head = $"{c.Name} → {target.Name}, {what}: {rollText}{(bonus >= 0 ? "+" : "")}{bonus}{(extra > 0 ? "+" + extra : "")} = {total} contro CA {target.ArmorClass}";

            if (nat == 1 || (!crit && total < target.ArmorClass))
            {
                Say(head + ", mancato.");
                _hits.Add(new Hit(target.Id, HitKind.Miss, 0));
                if (c.IsHero) _current.Kind = ranged ? ActionKind.Distanza : ActionKind.Mischia;
                return false;
            }

            var damage = Roll(crit ? dice * 2 : dice, die) + plus;
            // Marchio del Cacciatore, attacco furtivo, punizione divina.
            if (c.MarkedTargetId == target.Id) damage += Roll(crit ? 2 : 1, 6);
            if (allowSneak && !c.SneakUsed && (adv && !dis || AllyAdjacentTo(c, target)))
            {
                c.SneakUsed = true;
                var sneak = (c.Level + 1) / 2;
                damage += Roll(crit ? sneak * 2 : sneak, 6);
                head += $", attacco furtivo {sneak}d6";
            }
            if (c.IsHero && c.Hero.Class.Name == "Paladina" && !ranged && c.Slots > 0 && (crit || target.Hp > damage))
            {
                c.Slots--;
                var smite = Math.Min(5, 1 + Math.Max(1, c.MaxSlotLevel));
                damage += Roll(crit ? smite * 2 : smite, 8);
                head += $", Punizione Divina {smite}d8";
            }
            Say(head + (crit ? ", CRITICO!" : ", colpito!"));
            Damage(c, target, Math.Max(1, damage), crit, what);
            return true;
        }

        private void SpellAttack(Combatant c, Combatant target, string spell, int dice, int die, int plus, bool usePact = false)
        {
            var bonus = usePact ? c.Proficiency + c.PactMod + (c.IsHero ? c.Hero.ItemAttack + c.Hero.Effect.Attack : 0) : c.SpellAttack;
            Attack(c, target, spell, bonus, dice, die, plus, ranged: true, allowSneak: false);
            _current.Kind = ActionKind.Incantesimo;
        }

        private (bool adv, bool dis) Advantage(Combatant c, Combatant target, bool ranged)
        {
            var adv = c.Reckless || target.Reckless || target.Has(Condition.Paralizzato) || (!ranged && target.Has(Condition.Prono))
                      || (!c.IsHero && c.Monster.Has(MonsterTrait.Branco) && AllyAdjacentTo(c, target));
            var dis = c.Has(Condition.Avvelenato) || c.Has(Condition.Beffato) || c.Has(Condition.Prono)
                      || (ranged && target.Has(Condition.Prono)) || (ranged && AnyAdjacentFoe(c));
            return (adv, dis);
        }

        private bool Save(Combatant target, Ability a, int dc)
        {
            if (target.Has(Condition.Paralizzato) && (a == Ability.For || a == Ability.Des))
            {
                Say($"{target.Name} è paralizzato: fallisce il tiro salvezza.");
                return false;
            }
            var roll = _random.D(20);
            var total = roll + target.SaveBonus(a);
            var ok = total >= dc;
            Say($"{target.Name}, tiro salvezza su {DndRules.AbilityName(a)}: {roll}{(target.SaveBonus(a) >= 0 ? "+" : "")}{target.SaveBonus(a)} = {total}, {(ok ? "riuscito" : "fallito")}.");
            return ok;
        }

        private void SaveForHalf(Combatant c, Combatant target, int damage, Ability a, int dc, string what)
        {
            if (!target.Standing) return;
            var ok = Save(target, a, dc);
            Damage(c, target, ok ? damage / 2 : damage, false, what);
        }

        private int Roll(int dice, int die)
        {
            var sum = 0;
            for (var i = 0; i < dice; i++) sum += _random.D(die);
            return sum;
        }

        // ------------------------------------------------------------------ danni

        private void Damage(Combatant attacker, Combatant target, int damage, bool crit, string what)
        {
            var hit = ApplyDamage(attacker, target, damage, crit);
            Say(target.Standing ? $"{hit.Value} danni a {target.Name}." : $"{hit.Value} danni: {target.Name} {(target.Down ? "è a terra e invoca il suo Lord!" : target.Unconscious ? "sviene." : "cade!")}");
        }

        private Hit ApplyDamage(Combatant attacker, Combatant target, int damage, bool crit)
        {
            // Colpire chi è svenuto: un fallimento contro la morte (due se critico).
            if (target.Unconscious)
            {
                target.DeathFailures += crit ? 2 : 1;
                target.Conditions &= ~Condition.Stabile;
                if (target.DeathFailures >= 3) Die(target, attacker);
                var miss = new Hit(target.Id, crit ? HitKind.Crit : HitKind.Damage, 0);
                _hits.Add(miss);
                return miss;
            }

            var before = target.Hp;
            var dealt = target.TakeDamage(damage);
            if (target.Hp <= 0 && before > 0)
            {
                if (attacker?.IsHero == true) attacker.Hero.Kills++;
                if (target.IsHero)
                {
                    var overflow = (target.Raging ? (damage + 1) / 2 : damage) - before;
                    if (target.Hero.IsWarlock)
                    {
                        target.Hero.Dying = true;
                        HeroDowned?.Invoke(target.Hero, attacker);
                    }
                    else if (overflow >= target.MaxHp)
                    {
                        // Danno massiccio: morte istantanea.
                        Die(target, attacker);
                    }
                    else
                    {
                        target.Conditions |= Condition.Svenuto;
                        target.DeathSuccesses = 0;
                        target.DeathFailures = 0;
                    }
                }
            }
            var h = new Hit(target.Id, crit ? HitKind.Crit : HitKind.Damage, dealt);
            _hits.Add(h);
            return h;
        }

        // ------------------------------------------------------------------ movimento

        private bool AnyAdjacentFoe(Combatant c) => Enemies(c).Any(e => e.Standing && Dist(c, e) <= 1);
        private bool AllyAdjacentTo(Combatant c, Combatant target) => Allies(c).Any(a => a != c && a.Standing && Dist(a, target) <= 1);
        private static Combatant Nearest(Combatant c, List<Combatant> list) => list.OrderBy(o => Dist(c, o)).First();

        private void MoveToward(Combatant c, Combatant target, int stopAt, ref int move)
        {
            while (move > 0 && Dist(c, target) > stopAt && c.Standing)
            {
                var best = BestStep(c, (x, y) => Dist(x, y, target.X, target.Y));
                if (best == null || Dist(best.Value.x, best.Value.y, target.X, target.Y) >= Dist(c, target)) break;
                StepTo(c, best.Value.x, best.Value.y);
                move--;
            }
        }

        private void MoveAway(Combatant c, ref int move)
        {
            var steps = Math.Min(move, 3);
            for (var i = 0; i < steps && c.Standing; i++)
            {
                var enemies = Enemies(c).Where(e => e.Standing).ToList();
                if (enemies.Count == 0) return;
                int Score(int x, int y) => -enemies.Min(e => Dist(x, y, e.X, e.Y));
                var best = BestStep(c, Score);
                if (best == null || Score(best.Value.x, best.Value.y) >= Score(c.X, c.Y)) break;
                StepTo(c, best.Value.x, best.Value.y);
                move--;
            }
        }

        /// <summary>La casella vicina libera con il punteggio più basso.</summary>
        private (int x, int y)? BestStep(Combatant c, Func<int, int, int> score)
        {
            (int x, int y)? best = null;
            var bestScore = int.MaxValue;
            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int x = c.X + dx, y = c.Y + dy;
                    if (x < 0 || y < 0 || x >= Size || y >= Size || Occupied(x, y, c)) continue;
                    // A parità, preferisci i passi dritti (più naturali da vedere).
                    var s = score(x, y) * 10 + (dx != 0 && dy != 0 ? 1 : 0);
                    if (s < bestScore)
                    {
                        bestScore = s;
                        best = (x, y);
                    }
                }
            return best;
        }

        /// <summary>Un passo: chi esce dalla portata di un nemico subisce un attacco di opportunità (se non si è disimpegnato).</summary>
        private void StepTo(Combatant c, int x, int y)
        {
            if (!c.Disengaged)
            {
                foreach (var e in Enemies(c).Where(e => e.Standing && !e.ReactionUsed && !e.Has(Condition.Paralizzato) && Dist(e, c) <= 1 && Dist(e.X, e.Y, x, y) > 1).ToList())
                {
                    e.ReactionUsed = true;
                    Say($"{e.Name} coglie l'occasione: attacco di opportunità!");
                    if (e.IsHero) WeaponAttack(e, c, e.Hero.WeaponName, ranged: false);
                    else
                    {
                        var melee = e.Monster.Attacks.FirstOrDefault(a => !a.Ranged);
                        if (melee != null) MonsterAttack(e, c, melee);
                    }
                    if (!c.Standing) return;
                }
            }
            c.X = x;
            c.Y = y;
            _current.Moves.Add((c.Id, x, y));
        }

        // ------------------------------------------------------------------ fuori dal turno

        /// <summary>Un eroe salvato da una Supplica torna in battaglia.</summary>
        public void Rejoin(Hero hero)
        {
            var c = Find(hero.Id);
            if (c != null)
            {
                c.Fled = false;
                c.Conditions &= ~(Condition.Svenuto | Condition.Stabile);
                if (!_order.Contains(c)) _order.Add(c);
            }
            CheckOutcome();
        }

        /// <summary>Un eroe fugge (Aiuto "Fuga nell'Ombra").</summary>
        public void Remove(Hero hero)
        {
            var c = Find(hero.Id);
            if (c != null)
            {
                // Prima restava nello scontro con 1 PF fuori dai turni: i nemici lo rimettevano a terra all'infinito.
                c.Fled = true;
                _order.Remove(c);
            }
            if (_turn >= _order.Count) _turn = 0;
            CheckOutcome();
        }

        /// <summary>Danno immediato a tutti i nemici di una parte (Aiuto "Fiamma Improvvisa").</summary>
        public void Blast(BattleSide targetSide, int damage, string sourceId)
        {
            Begin(sourceId);
            _current.Kind = ActionKind.Area;
            Say("Un'esplosione di fuoco investe i nemici.");
            foreach (var t in (targetSide == BattleSide.Party ? PartySide : FoeSide).Where(t => t.Standing).ToList())
                Damage(Find(sourceId), t, damage, false, "fiamma");
            LastAction = Finish();
            CheckOutcome();
        }

        private void CheckOutcome()
        {
            if (Outcome != BattleOutcome.Ongoing) return;
            // Chi è a terra col patto non combatte ma tiene aperta la battaglia finché la Supplica è in sospeso.
            var partyAlive = PartySide.Any(c => c.Standing);
            var foesAlive = FoeSide.Any(c => c.Standing);
            if (!foesAlive && !FoeSide.Any(c => c.Down)) Outcome = BattleOutcome.PartyWon;
            else if (!partyAlive && !PartySide.Any(c => c.Down)) Outcome = BattleOutcome.FoesWon;
            if (Outcome == BattleOutcome.Ongoing) return;

            // A battaglia finita chi è svenuto viene stabilizzato e rimesso in piedi a fatica.
            foreach (var c in All.Where(c => c.Unconscious))
            {
                c.Hero.Hp = 1;
                c.Conditions = Condition.Nessuna;
            }
        }

        /// <summary>Vero se nessuno può agire perché i rimasti sono tutti a terra in attesa di una risposta.</summary>
        public bool WaitingOnPleas =>
            Outcome == BattleOutcome.Ongoing && (!PartySide.Any(c => c.Standing) || !FoeSide.Any(c => c.Standing));

        /// <summary>Forza la fine (es. tutti i caduti lasciati morire).</summary>
        public void Recheck() => CheckOutcome();

        public static List<Combatant> GenerateMonsters(IRandom random, int danger)
        {
            var tier = MonsterTemplate.TierFor(danger);
            var count = 1 + random.Range(0, Math.Min(3, 1 + danger / 3));
            var list = new List<Combatant>();
            for (var i = 0; i < count; i++)
            {
                var t = MonsterTemplate.All[Math.Max(0, tier - (i > 0 ? random.D(2) - 1 : 0))];
                var name = count > 1 ? $"{t.Name} {(char)('A' + i)}" : t.Name;
                list.Add(Combatant.ForMonster("m" + i, name, t, danger));
            }
            return list;
        }
    }
}
