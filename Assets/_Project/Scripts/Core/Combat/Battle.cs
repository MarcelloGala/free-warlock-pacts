using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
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

    /// <summary>Un'azione di un turno: la UI la usa per animare, il log per raccontarla.</summary>
    public sealed class BattleAction
    {
        public string ActorId { get; }
        public IReadOnlyList<Hit> Hits { get; }
        public string Text { get; }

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
    /// Battaglia a turni d20, un'azione per passo, così si può guardare con calma.
    /// Gli eroi con un patto che finiscono a 0 PF restano "a terra" e possono pregare (Supplica).
    /// </summary>
    public sealed class Battle
    {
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
        /// <summary>Un eroe è morto (senza patto, o lasciato morire).</summary>
        public event Action<Hero, Combatant> HeroKilled;

        public Battle(IRandom random, IEnumerable<Combatant> party, IEnumerable<Combatant> foes, int danger)
        {
            _random = random;
            PartySide = party.ToList();
            FoeSide = foes.ToList();
            Danger = danger;

            // Iniziativa: d20, gli schermagliatori partono avvantaggiati.
            var rolls = PartySide.Concat(FoeSide)
                .Select(c => (c, roll: _random.D(20) + (c.IsHero && c.Hero.Class.Role == CombatRole.Skirmisher ? 3 : 0) + _random.NextDouble()))
                .OrderByDescending(x => x.roll)
                .Select(x => x.c);
            _order.AddRange(rolls);
        }

        public IEnumerable<Combatant> All => PartySide.Concat(FoeSide);
        public Combatant Find(string id) => All.FirstOrDefault(c => c.Id == id);
        public bool AnyDown => PartySide.Concat(FoeSide).Any(c => c.Down);

        private IReadOnlyList<Combatant> Allies(Combatant c) => c.Side == BattleSide.Party ? PartySide : FoeSide;
        private IReadOnlyList<Combatant> Enemies(Combatant c) => c.Side == BattleSide.Party ? FoeSide : PartySide;

        /// <summary>Esegue il turno del prossimo combattente in piedi.</summary>
        public BattleAction Step()
        {
            CheckOutcome();
            if (Outcome != BattleOutcome.Ongoing) return null;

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
                if (candidate.Standing)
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

            LastAction = actor.IsHero ? HeroAct(actor) : MonsterAct(actor);
            CheckOutcome();
            return LastAction;
        }

        /// <summary>Un eroe salvato da una Supplica torna in battaglia.</summary>
        public void Rejoin(Hero hero)
        {
            var c = Find(hero.Id);
            if (c != null && !_order.Contains(c)) _order.Add(c);
            CheckOutcome();
        }

        /// <summary>Un eroe fugge (Aiuto "Fuga nell'Ombra").</summary>
        public void Remove(Hero hero)
        {
            var c = Find(hero.Id);
            if (c != null) _order.Remove(c);
            if (_turn >= _order.Count) _turn = 0;
        }

        /// <summary>Danno immediato a tutti i nemici di una parte (Aiuto "Fiamma Improvvisa").</summary>
        public void Blast(BattleSide targetSide, int damage, string sourceId)
        {
            var hits = new List<Hit>();
            foreach (var t in (targetSide == BattleSide.Party ? PartySide : FoeSide).Where(t => t.Standing))
                hits.Add(ApplyDamage(null, t, damage, false));
            LastAction = new BattleAction(sourceId, hits, "Un'esplosione di fuoco investe i nemici.");
            CheckOutcome();
        }

        private void CheckOutcome()
        {
            if (Outcome != BattleOutcome.Ongoing) return;
            // Chi è a terra non combatte ma tiene aperta la battaglia finché la Supplica è in sospeso.
            var partyAlive = PartySide.Any(c => c.Standing);
            var foesAlive = FoeSide.Any(c => c.Standing);
            if (!foesAlive && !FoeSide.Any(c => c.Down)) Outcome = BattleOutcome.PartyWon;
            else if (!partyAlive && !PartySide.Any(c => c.Down)) Outcome = BattleOutcome.FoesWon;
        }

        /// <summary>Vero se nessuno può agire perché i rimasti sono tutti a terra in attesa di una risposta.</summary>
        public bool WaitingOnPleas =>
            Outcome == BattleOutcome.Ongoing && (!PartySide.Any(c => c.Standing) || !FoeSide.Any(c => c.Standing));

        /// <summary>Forza la fine (es. tutti i caduti lasciati morire).</summary>
        public void Recheck() => CheckOutcome();

        private BattleAction HeroAct(Combatant actor)
        {
            var hero = actor.Hero;
            var allies = Allies(actor).Where(a => a.Standing).ToList();
            var foes = Enemies(actor).Where(f => f.Standing).ToList();
            if (foes.Count == 0) return new BattleAction(actor.Id, new Hit[0], $"{actor.Name} si guarda intorno.");

            // Potere ad area del patto, una volta per scontro.
            if (hero.AreaDamage > 0 && !actor.UsedArea)
            {
                actor.UsedArea = true;
                var hits = foes.Select(f => ApplyDamage(actor, f, hero.AreaDamage + _random.D(6), false)).ToList();
                return new BattleAction(actor.Id, hits, $"{actor.Name} scatena il potere del patto su tutti i nemici.");
            }

            switch (hero.Class.Role)
            {
                case CombatRole.Healer:
                {
                    var weak = allies.Where(a => a.Hp < a.MaxHp * 0.4).OrderBy(a => (float)a.Hp / a.MaxHp).FirstOrDefault();
                    if (weak != null)
                    {
                        var healed = weak.Heal(_random.D(8) + hero.Level + (hero.IsWarlock ? 2 : 0));
                        return new BattleAction(actor.Id, new[] { new Hit(weak.Id, HitKind.Heal, healed) }, $"{actor.Name} cura {weak.Name} (+{healed}).");
                    }
                    break;
                }
                case CombatRole.Inspirer:
                {
                    if (!allies.Any(a => a.IsHero && a.Hero.InspiredTicks > 0))
                    {
                        var target = _random.Pick(allies.Where(a => a.IsHero).ToList());
                        target.Hero.InspiredTicks = 6;
                        return new BattleAction(actor.Id, new[] { new Hit(target.Id, HitKind.Buff, 0) }, $"{actor.Name} intona una canzone: {target.Name} è ispirato.");
                    }
                    break;
                }
                case CombatRole.Caster:
                {
                    var hits = foes.Select(f => AttackRoll(actor, f, half: true)).ToList();
                    return new BattleAction(actor.Id, hits, $"{actor.Name} scaglia una palla di fuoco.");
                }
            }

            var weakest = foes.OrderBy(f => f.Hp).First();
            var hit = AttackRoll(actor, weakest, half: false);
            return new BattleAction(actor.Id, new[] { hit }, Describe(actor, weakest, hit));
        }

        private BattleAction MonsterAct(Combatant actor)
        {
            var targets = Enemies(actor).Where(t => t.Standing).ToList();
            if (targets.Count == 0) return new BattleAction(actor.Id, new Hit[0], $"{actor.Name} ringhia.");
            var target = _random.Pick(targets);
            var hit = AttackRoll(actor, target, half: false);
            return new BattleAction(actor.Id, new[] { hit }, Describe(actor, target, hit));
        }

        private Hit AttackRoll(Combatant attacker, Combatant target, bool half)
        {
            var roll = _random.D(20);
            var crit = roll >= attacker.CritOn;
            if (roll == 1 || (!crit && roll + attacker.AttackBonus < target.ArmorClass))
                return new Hit(target.Id, HitKind.Miss, 0);

            var damage = _random.D(attacker.DamageDie) + attacker.DamageBonus;
            if (crit) damage *= 2;
            if (half) damage = (damage + 1) / 2;
            return ApplyDamage(attacker, target, Math.Max(1, damage), crit);
        }

        private Hit ApplyDamage(Combatant attacker, Combatant target, int damage, bool crit)
        {
            var dealt = target.TakeDamage(damage);
            if (target.Hp <= 0)
            {
                if (attacker?.IsHero == true) attacker.Hero.Kills++;
                if (target.IsHero)
                {
                    if (target.Hero.IsWarlock)
                    {
                        target.Hero.Dying = true;
                        HeroDowned?.Invoke(target.Hero, attacker);
                    }
                    else
                    {
                        target.Hero.Die();
                        HeroKilled?.Invoke(target.Hero, attacker);
                    }
                }
            }
            return new Hit(target.Id, crit ? HitKind.Crit : HitKind.Damage, dealt);
        }

        private static string Describe(Combatant a, Combatant t, Hit hit)
        {
            if (hit.Kind == HitKind.Miss) return $"{a.Name} manca {t.Name}.";
            var tail = t.Hp > 0 ? "" : t.Down ? $" {t.Name} è a terra!" : $" {t.Name} cade!";
            return $"{a.Name} colpisce {t.Name}{(hit.Kind == HitKind.Crit ? " con un critico" : "")}: {hit.Value} danni.{tail}";
        }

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
