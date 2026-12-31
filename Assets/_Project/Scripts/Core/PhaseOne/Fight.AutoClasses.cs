using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>I compagni con una classe decidono da soli: prima le azioni bonus che servono, poi la magia o il colpo che vale di più.</summary>
    public sealed partial class Fight
    {
        /// <summary>Quello che dicono, secondo la classe. Ottavia e Nello hanno le loro.</summary>
        private static readonly Dictionary<string, string[]> Trade = new Dictionary<string, string[]>
        {
            [Classes.Barbarian] = new[] { "Oggi si torna a casa stanchi.", "Chi vuole cominciare?", "Tenetemi il mantello." },
            [Classes.Fighter] = new[] { "Uno alla volta. O tutti, fa lo stesso.", "Schiena dritta.", "Questo lo prendo io." },
            [Classes.Rogue] = new[] { "Guarda da un’altra parte.", "Non sono mai stato qui.", "Bella borsa." },
            [Classes.Paladin] = new[] { "Vi do tempo per pentirvi. Finito.", "Senza rancore.", "Dietro di me." },
            [Classes.Ranger] = new[] { "Zitti. Così li spaventate.", "Zoppica a sinistra.", "L’avevo visto da un’ora." },
            [Classes.Cleric] = new[] { "Chi ha bisogno alzi la mano.", "Ho pregato. Adesso vediamo.", "Non toccatevi la ferita." },
            [Classes.Wizard] = new[] { "State indietro. Più indietro.", "In teoria funziona.", "Questa l’ho letta ieri." },
            [Classes.Bard] = new[] { "Questa finisce in una ballata.", "Un momento, manca la rima.", "Signori, un po’ di silenzio." }
        };

        private void Skilled(Fighter a)
        {
            if (S.bonus && a.potions > 0 && a.hp < a.maxHp * Hurting)
            {
                S.bonus = false;
                Drink(a);
            }
            if (Dice.NextDouble() < 0.35) Say(a, Pick(a.kind == PhaseOne.Cast.Nello ? Kind : a.kind == PhaseOne.Cast.Ottavia ? Brave : Trade[a.cls]));
            if (a.cls == Classes.Wizard && a.charges == 0 && Spends(a, Act.RecuperoArcano))
            {
                a.charges++;
                Mark(a, "Recupero arcano");
            }
            Before(a);
            if (S.over || !a.Alive) return;
            // Il barbaro si butta: tanto con l'Ira addosso fa meno male.
            if (Is(a, Classes.Barbarian, 2) && a.Did(Act.Ira) && (a.temper != Classes.Timid || a.hp > a.maxHp * 0.6f)) Now(a, Act.AttaccoIrruento);
            Deed(a, false);
            if (S.over || !a.Alive) return;
            if (Is(a, Classes.Fighter, 2) && !a.Did(Act.AzioneImpetuosa) && !S.action && InReach(a) is { } more && (Strong(a, more) || FoesOf(a).Count() > 1 || S.round > 1))
            {
                Once(a, Act.AzioneImpetuosa);
                Mark(a, "Azione impetuosa");
                S.action = true;
                Deed(a, true);
            }
            if (S.over || !a.Alive) return;
            After(a);
        }

        /// <summary>Il nemico che può colpire da dove si trova.</summary>
        private Fighter InReach(Fighter a) => FoesOf(a).Where(b => !b.Overlooked && !Spared(b) && a.At.To(b.At) <= (a.archer ? BoltRange : Reach + 0.05f)).OrderByDescending(b => b.hp).FirstOrDefault();

        /// <summary>Chi sta volentieri lontano dalla mischia.</summary>
        private static bool Soft(Fighter a) => a.cls == Classes.Wizard || a.cls == Classes.Bard || a.cls == Classes.Cleric && a.temper == Classes.Timid;

        /// <summary>Una persona: capisce le parole, e ci casca.</summary>
        private static bool Person(Fighter b) => !b.beast && !b.bones;

        // ---------------------------------------------------------------- azioni bonus

        /// <summary>Sotto quanta vita un amico va aiutato: chi è generoso si muove prima, chi ha paura pensa a sé.</summary>
        private static bool Hurts(Fighter a, Fighter f, float under) => f.hp < f.maxHp * (under + (a.temper == Classes.Kind && f != a || a.temper == Classes.Timid && f == a ? 0.12f : 0));

        /// <summary>Chi ha più bisogno: prima chi è a terra, poi chi porta il patto, poi chi sta peggio.</summary>
        private Fighter Needy(Fighter a, float range, float under) => S.fighters.Where(f => f.mine == a.mine && f.id != Brood && (f.Alive ? Hurts(a, f, under) : a.mine && f != a && CanRise(f)) && a.At.To(f.At) <= range)
            .OrderBy(f => f.Alive).ThenBy(f => f.hp / (float)f.maxHp - (f.pacted ? 0.15f : 0)).FirstOrDefault();

        /// <summary>Lancia una magia con l'azione bonus.</summary>
        private void Quickly(Fighter a, Fighter b, Act act)
        {
            S.bonus = false;
            CastClass(a, b, act);
        }

        private bool Ready(Fighter a, Act act) => a.Knows(act) && (a.charges > 0 || Classes.SpellOf(act)?.Cantrip == true);

        private void Before(Fighter a)
        {
            if (!S.bonus) return;
            var foes = FoesOf(a).Where(f => !Spared(f)).ToList();
            if (foes.Count == 0) return;
            var near = foes.Min(f => f.At.To(a.At));
            var worthy = foes.Sum(f => f.hp) > 10;
            switch (a.cls)
            {
                case Classes.Barbarian:
                    if (a.Did(Act.Ira) || !worthy || near > a.speed + Reach || !Spends(a, Act.Ira)) return;
                    S.bonus = false;
                    Once(a, Act.Ira);
                    Announce(a, a, Act.Ira, true, $"{a.name} smette di ragionare. Si vede che gli costava fatica.");
                    Mark(a, "Ira");
                    return;
                case Classes.Fighter:
                    if (!Hurts(a, a, 0.5f) && !Shaken(a) || !Spends(a, Act.RecuperareEnergie)) return;
                    S.bonus = false;
                    Steady(a);
                    Heal(a, Dice.Die(10) + a.level, n => $"{a.name} riprende fiato: +{n}.");
                    if (a.level < 5) return;
                    Now(a, Act.Sgancio);
                    S.moveLeft += a.speed / 2;
                    return;
                case Classes.Rogue:
                    Sly(a, foes);
                    return;
                case Classes.Paladin:
                    if (LayHands(a)) return;
                    if (!worthy || S.round > 2 || a.level >= 2 && a.charges < 2 || !Ready(a, Act.ScudoFede)) return;
                    var front = Living.Where(f => f.mine == a.mine && f.faith <= 0 && f.id != Brood && a.At.To(f.At) <= BoltRange).OrderByDescending(f => foes.Count(b => b.At.To(f.At) < 3) + (f.pacted ? 0.5 : 0)).FirstOrDefault();
                    if (front != null) Quickly(a, front, Act.ScudoFede);
                    return;
                case Classes.Ranger:
                    if (FoesOf(a).Any(f => f.id == a.prey) || !worthy) return;
                    var prey = foes.Where(f => a.At.To(f.At) <= BoltRange).OrderBy(f => a.At.To(f.At) - Math.Min(f.hp, 30) * 0.1f).FirstOrDefault();
                    if (prey == null || !Spends(a, Act.MarchioCacciatore)) return;
                    S.bonus = false;
                    a.prey = prey.id;
                    Announce(a, prey, Act.MarchioCacciatore, true, $"{a.name} ha deciso: tocca a {prey.name}.");
                    Mark(prey, "Preda");
                    return;
                case Classes.Cleric:
                case Classes.Bard:
                    if (Soothe(a)) return;
                    if (a.cls == Classes.Bard)
                    {
                        // Le ultime Ispirazioni, dal livello 3, le tiene per le Parole taglienti.
                        var friend = Living.Where(f => f.mine == a.mine && f != a && f.inspired <= 0 && f.id != Brood && !f.Absent && a.At.To(f.At) <= BoltRange).OrderByDescending(Threat).FirstOrDefault();
                        if (friend == null || !worthy || a.Left(Act.Ispirazione) <= (a.level >= 3 ? 1 : 0) || !Spends(a, Act.Ispirazione)) return;
                        S.bonus = false;
                        friend.inspired = Inspiration(a);
                        Announce(a, friend, Act.Ispirazione, true, $"{a.name} canta due versi su {friend.name}. Sono quasi veri.");
                        Mark(friend, "Ispirazione");
                        return;
                    }
                    var target = foes.Where(f => a.At.To(f.At) <= BoltRange).OrderBy(f => f.hp).ThenBy(f => a.At.To(f.At)).FirstOrDefault();
                    if (target == null) return;
                    if (a.spirit > 0)
                    {
                        S.bonus = false;
                        Reveal(a);
                        Spirit(a, target);
                    }
                    else if (a.charges >= 2 && Ready(a, Act.ArmaSpirituale) && foes.Sum(f => f.hp) > 16) Quickly(a, target, Act.ArmaSpirituale);
                    return;
            }
        }

        /// <summary>Le cure dette a voce, e il Santuario. Vero se ha speso così l'azione bonus.</summary>
        private bool Soothe(Fighter a)
        {
            if (a.charges <= 0) return false;
            var many = S.fighters.Count(f => f.mine == a.mine && f.id != Brood && a.At.To(f.At) <= BoltRange && (f.Alive ? f.hp < f.maxHp * 0.6f : CanRise(f)));
            if (many >= 2 && Ready(a, Act.ParolaMassa))
            {
                Quickly(a, a, Act.ParolaMassa);
                return true;
            }
            var needy = Needy(a, BoltRange, 0.4f);
            if (needy == null) return false;
            if (Ready(a, Act.ParolaGuaritrice)) Quickly(a, needy, Act.ParolaGuaritrice);
            else if (needy.Alive && needy.haven <= 0 && Crowded(needy) && Ready(a, Act.Santuario)) Quickly(a, needy, Act.Santuario);
            else return false;
            return true;
        }

        /// <summary>L'Imposizione delle mani: a sé, o a chi raggiunge. Vero se l'ha usata.</summary>
        private bool LayHands(Fighter a)
        {
            var pool = a.Left(Act.ImposizioneMani);
            if (pool <= 0) return false;
            var needy = Needy(a, Reach + S.moveLeft, 0.4f);
            if (needy == null)
            {
                // Il veleno si toglie con 5 punti.
                if (pool < 5) return false;
                needy = Living.FirstOrDefault(f => f.mine == a.mine && f.poison > 1 && a.At.To(f.At) <= Reach);
                if (needy == null) return false;
                Spends(a, Act.ImposizioneMani, 5);
                S.bonus = false;
                needy.poison = 0;
                Announce(a, needy, Act.ImposizioneMani, true, $"{a.name} posa una mano su {needy.name}. Il veleno cambia idea.");
                return true;
            }
            if (!Approaches(a, needy)) return false;
            var life = Laid(a, pool, needy.maxHp - needy.hp, out var spent);
            Spends(a, Act.ImposizioneMani, spent);
            S.bonus = false;
            Announce(a, needy, Act.ImposizioneMani, true, $"{a.name} posa una mano su {(needy == a ? "di sé" : needy.name)}. È calda.");
            if (needy.Alive) Heal(needy, life, n => $"{needy.name}: +{n}.");
            else Raise(a, needy, life);
            return true;
        }

        /// <summary>Va accanto a un amico, se ci arriva. Vero se adesso può toccarlo.</summary>
        private bool Approaches(Fighter a, Fighter b)
        {
            if (a == b || a.At.To(b.At) <= Reach) return true;
            if (S.moveLeft <= 0) return false;
            var field = Field(a, S.moveLeft, true);
            var to = field.Best((p, cost) => -Math.Max(0, p.To(b.At) - Reach + 0.15f) * 10 - cost * 0.1f);
            if (to.To(b.At) > Reach || !(field.PathTo(to) is { } path)) return false;
            S.moveLeft = Math.Max(0, S.moveLeft - MoveField.Length(path));
            Walk(a, path);
            return !S.over && a.Alive && !a.stuck && a.At.To(b.At) <= Reach + 0.05f;
        }

        /// <summary>L'azione bonus del ladro, prima di colpire.</summary>
        private void Sly(Fighter a, List<Fighter> foes)
        {
            if (a.level >= 3 && a.potions > 0 && Living.Where(f => f.mine == a.mine && f != a && f.id != Brood && f.hp < f.maxHp * 0.35f && a.At.To(f.At) <= Reach).OrderBy(f => f.hp).FirstOrDefault() is { } friend)
            {
                S.bonus = false;
                a.potions--;
                Announce(a, friend, Act.ManiVeloci, true, $"{a.name} infila una pozione in mano a {friend.name}. Era sua, probabilmente.");
                Heal(friend, Dice.Die(4) + Dice.Die(4) + 2, n => $"{friend.name}: +{n}.");
                return;
            }
            if (a.level < 2) return;
            var closest = foes.OrderBy(f => a.At.To(f.At)).First();
            if (a.archer)
            {
                if (Crowded(a))
                {
                    S.bonus = false;
                    Now(a, Act.Sgancio);
                    Mark(a, "Si sgancia");
                }
                else if (a.level >= 3 && a.At.To(closest.At) <= BoltRange && !Arena.Covered(a.At, closest.At, Peek))
                {
                    S.bonus = false;
                    S.moveLeft = 0;
                    Now(a, Act.MiraFerma);
                    Mark(a, "Mira ferma");
                }
                else Hide(a);
                return;
            }
            if (a.At.To(closest.At) <= a.speed + Reach - 0.2f) return;
            S.bonus = false;
            S.moveLeft += a.speed;
            Mark(a, "Scatto");
        }

        private void Hide(Fighter a)
        {
            if (a.hidden) return;
            S.bonus = false;
            var ok = Dice.NextDouble() < 0.7;
            a.hidden = ok;
            Mark(a, ok ? "Si nasconde" : "Si nasconde male");
        }

        /// <summary>Quello che avanza alla fine del turno.</summary>
        private void After(Fighter a)
        {
            // Il ladro da mischia colpisce e se ne va; se è arrivato fin lì correndo non può.
            if (S.bonus && Is(a, Classes.Rogue, 2) && !a.archer && S.fighters.Any(f => f.Alive && f != a && f.mine == a.mine) && Crowded(a))
            {
                S.bonus = false;
                Now(a, Act.Sgancio);
                Mark(a, "Si sgancia");
                Retreat(a);
            }
            else if (S.bonus && S.moveLeft > 0 && a.cls == Classes.Paladin) LayHands(a);
            else if (S.bonus && (a.cls == Classes.Cleric || a.cls == Classes.Bard)) Soothe(a);
        }

        /// <summary>Se ne va lontano da tutti, con metà del passo se ha già camminato.</summary>
        private void Retreat(Fighter a)
        {
            var foes = FoesOf(a).Where(f => !f.Absent).Select(f => f.At).ToList();
            if (foes.Count == 0 || a.stuck) return;
            var field = Field(a, Math.Max(S.moveLeft, a.speed / 2), true);
            var path = field.PathTo(field.Best((p, cost) => Math.Min(4, foes.Min(f => f.To(p))) * 3 - cost * 0.2f));
            S.moveLeft = 0;
            if (path != null) Walk(a, path);
        }

        // ---------------------------------------------------------------- l'azione

        /// <summary>L'azione: una magia, se vale più di un colpo.</summary>
        /// <param name="plain">Solo colpi, niente magie (Azione impetuosa).</param>
        private void Deed(Fighter a, bool plain)
        {
            if (a.mine && !plain && !Soft(a) && !a.archer && AutoRaise(a, false)) return;
            if (S.over || !a.Alive || !S.action) return;
            var magic = !plain && a.spells.Count > 0;
            if (magic && Soft(a)) Stand(a);
            if (S.over || !a.Alive || a.stuck) return;
            var (vote, go) = magic ? BestSpell(a) : (0, null);
            if (go != null && vote > Weapon(a))
            {
                S.action = false;
                go();
                if (S.over || !a.Alive || a.stuck) return;
                // Dopo la magia chi non teme la mischia va avanti; gli altri si scansano, se possono.
                if (!Soft(a) && !a.archer) Brawl(a);
                else if (Soft(a) && Crowded(a) && S.moveLeft > 0 && FoesOf(a).All(f => !f.reaction || f.Absent || f.At.To(a.At) > Reach + 0.1f)) Retreat(a);
                return;
            }
            if (Soft(a) && AutoRaise(a, true) || S.over || !a.Alive) return;
            if (Is(a, Classes.Paladin, 3) && !a.Did(Act.ArmaConsacrata))
            {
                Once(a, Act.ArmaConsacrata);
                Mark(a, "Arma consacrata");
            }
            if (a.archer && !Crowded(a) && Archer(a)) return;
            // Chi tira da lontano e può sganciarsi lo fa prima di tirare.
            if (a.archer && a.DidNow(Act.Sgancio))
            {
                Retreat(a);
                if (!S.over && a.Alive && !Crowded(a) && Archer(a)) return;
            }
            if (!S.over && a.Alive) Brawl(a);
        }

        /// <summary>Quanto vale il colpo d'arma di questo turno, più o meno.</summary>
        private double Weapon(Fighter a)
        {
            var average = Math.Max(1, a.damageDice) * (a.damageDie + 1) / 2.0 + a.damageBonus + (a.Did(Act.Ira) ? Rage : 0) + (a.cls == Classes.Paladin && a.level >= 2 && S.bonus && a.Left(Act.Punizione) > 0 ? 6 : 0);
            var reach = a.archer ? BoltRange : Reach + S.moveLeft;
            return FoesOf(a).Where(b => !b.Overlooked && !Spared(b) && a.At.To(b.At) <= reach)
                .Select(b => OddsFor(a, b, a.archer ? Act.Tiro : Act.Lama).Chance * (Math.Min(average + (a.prey == b.id ? 3.5 : 0), b.hp) + (average >= b.hp ? 3 : 0)) * (1 + a.extraBlows * 0.9)).DefaultIfEmpty(0).Max();
        }

        /// <summary>Chi lancia da lontano si sistema: a tiro, ma non addosso, e possibilmente dietro qualcosa.</summary>
        private void Stand(Fighter a)
        {
            var foes = FoesOf(a).Where(f => !f.Absent).ToList();
            if (foes.Count == 0 || S.moveLeft <= 0) return;
            // Con un nemico addosso che può rispondere, prima la magia; se mai si scansa dopo.
            if (foes.Any(f => f.reaction && !f.stuck && f.At.To(a.At) <= Reach) && (a.hp < a.maxHp * 0.5f || Ready(a, Act.StrettaFolgorante))) return;
            var target = foes.OrderBy(f => a.At.To(f.At)).First();
            var down = Downed(a).FirstOrDefault();
            float Worth(Spot p, float cost)
            {
                var near = foes.Min(f => f.At.To(p));
                return -Math.Max(0, p.To(target.At) - BoltRange + 0.5f) * 10 - Math.Max(0, 4.5f - near) * 2 - (Arena.Covered(p, target.At) ? 3 : 0) - (InBlades(p) || InFog(p) ? 6 : 0) - cost * 0.25f
                    - (down == null ? 0 : Math.Max(0, p.To(down.At) - BoltRange) * 5);
            }
            var field = Field(a, S.moveLeft, true);
            var to = field.Best(Worth);
            var path = field.PathTo(to);
            if (path == null || to.To(a.At) < 0.4f || Worth(to, MoveField.Length(path)) <= Worth(a.At, 0) + 0.5f) return;
            S.moveLeft = Math.Max(0, S.moveLeft - MoveField.Length(path));
            Walk(a, path);
        }

        /// <summary>La magia migliore da qui, e quanto vale: danni probabili, turni tolti ai nemici, vita ridata, meno il valore della carica.</summary>
        private (double vote, Action go) BestSpell(Fighter a)
        {
            double best = 0;
            Action go = null;
            var hard = SaveDc(a);
            var foes = FoesOf(a).Where(f => f.At.To(a.At) <= BoltRange && (!InShadow(f.At) || InShadow(a.At))).ToList();
            var awake = FoesOf(a).Count(f => !Spared(f));
            var allies = Living.Where(f => f.mine == a.mine && f != a).ToList();
            // Una carica tenuta da parte, se sa curare e c'è ancora da combattere.
            var keeps = a.charges == 1 && awake > 1 && (a.Knows(Act.ParolaGuaritrice) || a.Knows(Act.CuraFerite));
            var worth = ChargeWorth + (keeps ? 4 : 0);
            var dice = Dice1(a);

            void Consider(Act act, double vote, Action what)
            {
                if (Classes.SpellOf(act)?.Cantrip == false) vote -= worth;
                if (vote <= best) return;
                best = vote;
                go = what;
            }
            double Kill(Fighter b, double average) => awake > 0 && Spared(b) ? 0 : Math.Min(average, b.hp) + (average >= b.hp ? 3 : 0);
            double Stop(Fighter b) => b.stuck || b.Absent || b.hp <= 5 ? 0 : Math.Max(3, Threat(b));
            void Each(Act act, Func<Fighter, double> vote)
            {
                if (!Ready(a, act)) return;
                foreach (var b in foes.Where(b => !NearOnly(act) || a.At.To(b.At) <= Reach)) Consider(act, vote(b), () => CastClass(a, b, act));
            }
            void Throws(Act act, double average, Func<Fighter, double> more = null) => Each(act, b =>
            {
                var p = OddsFor(a, b, act).Chance;
                return p * (Kill(b, average) + (more?.Invoke(b) ?? 0)) + (Potent(a, act) ? (1 - p) * Kill(b, average / 2) * 0.8 : 0);
            });
            // Su chi si arrende a metà, o quando è l'ultimo rimasto, le parole gentili non chiudono la faccenda.
            void Charms(Act act, double turns, bool people) => Each(act, b => people && !Person(b) || b.yields > 0 && act == Act.Charme || awake < 2 && act != Act.BloccaPersone && act != Act.Risata ? 0 : Yields(b, hard) * Stop(b) * turns);

            Throws(Act.DardoFuoco, 5.5 * dice);
            Throws(Act.RaggioGelo, 4.5 * dice, b => b.slowed ? 0 : 1);
            Throws(Act.StrettaFolgorante, 4.5 * dice, _ => 2);
            Throws(Act.LuceSplendente, 4.5 * dice);
            Throws(Act.DardoTracciante, 14, _ => 2);
            Throws(Act.RaggioRovente, 7, b => (b.hp > 7 ? Kill(b, 14) * 0.95 : 6));
            Each(Act.DardoIncantato, b => Kill(b, 10.5));
            Each(Act.FiammaSacra, b => Yields(b, hard) * Kill(b, 4.5 * dice));
            Each(Act.BeffaCrudele, b => Yields(b, hard) * (Kill(b, 3.5 * dice) + (b.sapped ? 0 : Threat(b) * 0.35)));
            Each(Act.IllusioneMinore, b => b.reaction && a.At.To(b.At) <= Reach ? Yields(b, hard) * 1.5 : 0.1);
            Each(Act.SussurriDissonanti, b => Yields(b, hard) * (Kill(b, 10.5) + Stop(b) * 0.6) + (1 - Yields(b, hard)) * Kill(b, 5));
            Charms(Act.Risata, 1.9, false);
            Charms(Act.Comando, 1.1, true);
            Charms(Act.Charme, 2.2, true);
            Charms(Act.Suggestione, 2.6, true);
            Charms(Act.BloccaPersone, 2 + allies.Count * 0.4, true);

            // ---- a terra
            var spots = foes.Select(f => f.At).Concat(foes.SelectMany(one => foes.Where(two => one != two && one.At.To(two.At) < 6).Select(two => one.At.Toward(two.At, one.At.To(two.At) / 2)))).ToList();
            void EachSpot(Act act, Func<List<Fighter>, Spot, double> vote)
            {
                if (!Ready(a, act)) return;
                var r = RadiusOf(act);
                foreach (var at in spots.Where(at => a.At.To(at) <= BoltRange && Arena.Room.Has(at))) Consider(act, vote(Living.Where(f => f != a && f.At.To(at) < r).ToList(), at), () => CastClassAt(a, act, at));
            }
            double Burst(List<Fighter> hit, double average) => hit.Any(f => f.mine == a.mine) ? 0 : hit.Sum(f => (Yields(f, hard, true) * 0.5 + 0.5) * Kill(f, average) - (awake > 0 && Spared(f) ? 6 : 0));
            EachSpot(Act.PallaFuoco, (hit, _) => Burst(hit, 28));
            EachSpot(Act.Frantumare, (hit, _) => Burst(hit, 13.5));
            if (Ready(a, Act.ManiBrucianti))
                foreach (var at in foes.Where(f => f.At.To(a.At) <= ConeLength).Select(f => f.At)) Consider(Act.ManiBrucianti, Burst(InCone(a, at).ToList(), 10.5), () => CastClassAt(a, Act.ManiBrucianti, at));
            EachSpot(Act.Luminescenza, (hit, _) => allies.Count * hit.Where(f => f.mine != a.mine && f.glow <= 0 && !Spared(f) && f.hp > 8).Sum(f => Yields(f, hard, true) * 2.5));
            EachSpot(Act.Sonno, (hit, _) => hit.Where(f => f.mine != a.mine && !f.bones && !Spared(f)).Sum(f => Yields(f, hard, true) * Stop(f) * 1.9));
            EachSpot(Act.TramaIpnotica, (hit, _) => awake < 2 ? 0 : hit.Where(f => f.mine != a.mine && !Spared(f)).Sum(f => Yields(f, hard, true) * Stop(f) * 2.4));
            EachSpot(Act.Unto, (hit, at) => S.zones.Any(z => z.act == nameof(Act.Unto)) ? 0 : hit.Where(f => f.mine != a.mine && !Spared(f) && !f.prone).Sum(f => Yields(f, hard, true) * (2 + allies.Count)));
            // La nebbia serve solo contro chi tira da lontano; le spine, prima che i nemici arrivino addosso a qualcuno.
            EachSpot(Act.NubeNebbia, (hit, _) => S.zones.Any(z => z.act == nameof(Act.NubeNebbia)) || a.archer && hit.Count < 2 ? 0 : hit.Where(f => f.mine != a.mine && f.archer && !Spared(f)).Sum(f => Threat(f) * 1.1));
            EachSpot(Act.CrescitaSpine, (hit, _) => S.zones.Any(z => z.act == nameof(Act.CrescitaSpine)) || hit.Any(f => f.mine == a.mine) ? 0
                : hit.Where(f => !f.archer && !Spared(f) && allies.All(x => x.At.To(f.At) > 2.5f)).Sum(f => Math.Min(f.hp, 7.0)));

            // ---- per i suoi
            if (S.round <= 2 && awake > 0)
            {
                if (Ready(a, Act.Benedizione)) Consider(Act.Benedizione, 2.8 * Math.Min(3, Blessable(a).Count()), () => CastClass(a, a, Act.Benedizione));
                if (Ready(a, Act.Aiuto) && !a.Did(Act.Aiuto) && !S.fighters.Any(f => f.mine == a.mine && f.Did(Act.Aiuto)))
                    Consider(Act.Aiuto, 3.5 * Math.Min(3, Living.Count(f => f.mine == a.mine && a.At.To(f.At) <= Near)), () =>
                    {
                        Once(a, Act.Aiuto);
                        CastClass(a, a, Act.Aiuto);
                    });
                if (Ready(a, Act.Eroismo) && Living.Where(f => f.mine == a.mine && f.hero <= 0 && f.id != Brood && a.At.To(f.At) <= Reach).OrderByDescending(f => f.scared).ThenByDescending(f => f.pacted).FirstOrDefault() is { } brave)
                    Consider(Act.Eroismo, 6 + brave.scared * 3, () => CastClass(a, brave, Act.Eroismo));
            }
            if (Ready(a, Act.GuardianiSpirituali) && a.wards <= 0) Consider(Act.GuardianiSpirituali, foes.Where(f => !Spared(f) && f.At.To(a.At) <= WardReach + 1.5f).Sum(f => Kill(f, 13) * 1.1), () => CastClass(a, a, Act.GuardianiSpirituali));
            if (Ready(a, Act.ImmagineSpeculare) && a.copies <= 0) Consider(Act.ImmagineSpeculare, foes.Where(f => f.At.To(a.At) < 3).Sum(Threat) * 1.3, () => CastClass(a, a, Act.ImmagineSpeculare));
            double Relief(Fighter f, double life) => !f.Alive ? 14 : Hurts(a, f, 0.5f) ? Math.Min(f.maxHp - f.hp, life) * (f.pacted ? 1.3 : 1) : 0;
            if (Ready(a, Act.CuraFerite) && Needy(a, Reach + S.moveLeft, 0.5f) is { } sick)
                // Le cure valgono la carica che costano anche quando è l'ultima.
                Consider(Act.CuraFerite, Relief(sick, 9 + a.knack + (a.level >= 3 ? 3 : 0)) + (keeps ? 4 : 0), () =>
                {
                    if (Approaches(a, sick)) CastClass(a, sick, Act.CuraFerite);
                });
            if (Is(a, Classes.Cleric, 2) && a.Left(Act.ScintillaDivina) > 0)
            {
                var dead = FoesOf(a).Where(f => f.bones && !f.Absent && f.fleeing <= 0 && a.At.To(f.At) <= Near).ToList();
                if (dead.Count > 1 || dead.Any(f => Strong(a, f))) Consider(Act.ScacciareNonMorti, dead.Sum(f => Yields(f, hard) * (Threat(f) * 1.6 + (a.level >= 5 ? Kill(f, 13.5) : 0))), () => Turn(a));
                if (Needy(a, Near, 0.45f) is { } weak) Consider(Act.ScintillaDivina, Relief(weak, 4.5 + a.knack), () => Spark(a, weak));
                foreach (var b in foes.Where(f => f.At.To(a.At) <= Near)) Consider(Act.ScintillaDivina, Yields(b, hard) * Kill(b, 4.5 + a.knack) - 1.5, () => Spark(a, b));
            }
            return (best, go);
        }

        /// <summary>Un nemico che dorme si può svegliare solo se il primo colpo, che è critico, probabilmente lo chiude.</summary>
        private static bool Finishes(Fighter a, Fighter f) =>
            f.asleep > 0 && (a.cls == Classes.Barbarian || a.cls == Classes.Fighter) && Math.Max(1, a.damageDice) * (a.damageDie + 1) + a.damageBonus + (a.Did(Act.Ira) ? Rage : 0) >= f.hp;
    }
}
