using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le azioni delle classi dei compagni dentro lo scontro: chi colpisce, chi para, e gli stati che si lasciano addosso (vedi <see cref="Classes"/>).</summary>
    public sealed partial class Fight
    {
        private const int ShieldSpell = 5, Rage = 2;

        private static int Skilled(Fighter a, int one, int three, int five) => a.level >= 5 ? five : a.level >= 3 ? three : one;
        private static int Training(Fighter a) => a.level >= 5 ? 3 : 2;
        private static int SpellHit(Fighter a) => Training(a) + a.knack;
        /// <summary>Quanto è difficile resistere alle sue magie.</summary>
        private static int SaveDc(Fighter a) => 8 + Training(a) + a.knack;
        private static bool Is(Fighter a, string cls, int level = 1) => a.cls == cls && a.level >= level;

        private int Dices(int count, int faces)
        {
            var sum = 0;
            for (var i = 0; i < count; i++) sum += Dice.Die(faces);
            return sum;
        }

        private static bool Spends(Fighter a, Act act, int count = 1)
        {
            var u = a.uses.Find(x => x.what == act.ToString());
            if (u == null || u.count < count) return false;
            u.count -= count;
            return true;
        }

        private static void Once(Fighter a, Act act) => a.once.Add(act.ToString());
        private static void Now(Fighter a, Act act) => a.now.Add(act.ToString());

        // ---------------------------------------------------------------- resistere

        /// <summary>Quanto è probabile che non resista.</summary>
        private static double Yields(Fighter b, int hard, bool area = false)
        {
            var p = (hard - 1 - b.will) / 20.0;
            if (b.knots > 0) p += Hindrance / 20;
            if (b.blessed > 0) p -= Hindrance / 20;
            if (b.dazed) p = 1 - (1 - p) * (1 - p);
            if (area && Dodges(b)) p *= p;
            return Math.Max(0.05, Math.Min(0.95, p));
        }

        private bool Holds(Fighter b, int hard, bool area = false)
        {
            var p = Yields(b, hard, area);
            b.dazed = false;
            return Dice.NextDouble() >= p;
        }

        /// <summary>Il barbaro si accorge prima di quello che sta per cadergli in testa.</summary>
        private static bool Dodges(Fighter f) => Is(f, Classes.Barbarian, 2) && f.still <= 0 && f.asleep <= 0;

        // ---------------------------------------------------------------- colpire

        /// <summary>Vantaggi e svantaggi che vengono da classi e magie dei compagni.</summary>
        private void ClassEdge(Fighter a, Fighter b, bool magic, bool far, ref int edge, List<string> why)
        {
            if (!magic && !far && a.DidNow(Act.AttaccoIrruento)) { edge++; why.Add("irruento"); }
            if (!magic && Traceless(a)) { edge++; why.Add("senza impronte"); }
            if (b.DidNow(Act.AttaccoIrruento)) { edge++; why.Add("scoperto"); }
            if (a.DidNow(Act.MiraFerma)) { edge++; why.Add("mira ferma"); }
            if (b.lit) { edge++; why.Add("tracciato"); }
            if (b.glow > 0) { edge++; why.Add("luminoso"); }
            if (b.Held) { edge++; why.Add("immobile"); }
            if (InFog(a.At) || InFog(b.At)) { edge--; why.Add("nebbia"); }
        }

        /// <summary>
        /// Tira per colpire. L'Ispirazione può salvare un colpo fallito, le Parole taglienti e lo Scudo possono fermarne uno buono.
        /// </summary>
        /// <param name="critical">Un 20 sul dado: vale solo per chi ha una classe.</param>
        private bool Lands(Fighter a, Fighter b, Act act, out bool critical)
        {
            var roll = Dice.NextDouble();
            var hit = roll < Weigh(a, b, act, 0, out var edge).Chance;
            critical = false;
            if (a.cls.Length > 0 && hit)
            {
                var lucky = Is(a, Classes.Fighter, 3) ? 0.1 : 0.05;
                critical = roll < (edge > 0 ? 1 - (1 - lucky) * (1 - lucky) : edge < 0 ? lucky * lucky : lucky);
                if (critical) return true;
            }
            if (!hit && a.inspired > 0)
            {
                hit = roll < Weigh(a, b, act, Dice.Die(a.inspired), out _).Chance;
                a.inspired = 0;
                Mark(a, hit ? "Ispirazione!" : "Ispirazione sprecata");
            }
            if (!hit) return false;
            var minus = 0;
            var bard = S.fighters.Find(f => Is(f, Classes.Bard, 3) && f.Alive && f.mine == b.mine && f.reaction && !f.Absent && f.Left(Act.Ispirazione) > 0 && f.At.To(a.At) <= BoltRange);
            if (bard != null && roll >= Weigh(a, b, act, -Inspiration(bard), out _).Chance)
            {
                bard.reaction = false;
                Spends(bard, Act.Ispirazione);
                minus = Dice.Die(Inspiration(bard));
                Announce(bard, a, Act.ParoleTaglienti, true, $"{bard.name} fa un commento sulla mira di {a.name}. È cattivo, ed è giusto.");
                if (roll >= Weigh(a, b, act, -minus, out _).Chance) return false;
            }
            if (!b.Knows(Act.Scudo) || !b.reaction || b.Absent || b.charges <= 0 || b.DidNow(Act.Scudo) || roll < Weigh(a, b, act, -minus - ShieldSpell, out _).Chance) return true;
            b.reaction = false;
            b.charges--;
            Now(b, Act.Scudo);
            Announce(b, b, Act.Scudo, true, $"{b.name} alza una mano. L’aria davanti diventa dura.");
            Mark(b, "Scudo");
            return false;
        }

        private static int Inspiration(Fighter bard) => (bard.level >= 5 ? 8 : 6) + (bard.Has(Items.Verse) ? 2 : 0);

        /// <summary>I danni in più che vengono dalla classe, quando un colpo d'arma va a segno.</summary>
        private int Skill(Fighter a, Fighter b, bool near, bool critical, ref string how)
        {
            if (a.cls.Length == 0) return 0;
            var more = 0;
            var twice = critical ? 2 : 1;
            if (near && a.Did(Act.Ira)) more += Rage;
            if (a.prey == b.id) more += Dices(twice, 6);
            if (Is(a, Classes.Barbarian, 3) && a.Did(Act.Ira) && a.DidNow(Act.AttaccoIrruento) && !a.DidNow(Act.Frenesia))
            {
                Now(a, Act.Frenesia);
                more += Dices(2 * twice, 6);
                how += ", con furia";
            }
            if (Is(a, Classes.Ranger, 3) && b.hp < b.maxHp && !a.DidNow(Act.Colossi))
            {
                Now(a, Act.Colossi);
                more += Dices(twice, 8);
                how += ", sulla ferita";
            }
            if (!Sneaks(a, b, near)) return more;
            Now(a, Act.Furtivo);
            Once(a, Act.Furtivo);
            var dice = Skilled(a, 1, 2, 3);
            how += ", di nascosto";
            if (Trick(a, b)) dice--;
            return more + Dices(dice * twice, 6);
        }

        /// <summary>L'attacco furtivo: una volta a turno, con vantaggio, o se qualcuno dei suoi è addosso al nemico.</summary>
        private bool Sneaks(Fighter a, Fighter b, bool near)
        {
            if (a.cls != Classes.Rogue || a.DidNow(Act.Furtivo)) return false;
            Weigh(a, b, near ? Act.Lama : Act.Tiro, 0, out var edge);
            return edge > 0 || edge == 0 && Living.Any(f => f != a && f.mine == a.mine && !f.Absent && f.At.To(b.At) <= Reach + 0.1f);
        }

        /// <summary>Il Colpo astuto: vale la pena solo se il nemico resta in piedi. Vero se ci ha speso un dado.</summary>
        private bool Trick(Fighter a, Fighter b)
        {
            if (a.level < 5 || b.hp < 20) return false;
            if (!b.bones && b.poison <= 0)
            {
                if (Holds(b, SaveDc(a))) Mark(b, "Resiste al veleno");
                else Poison(b);
                return true;
            }
            if (b.prone || b.weight > 2) return false;
            if (Holds(b, SaveDc(a))) Mark(b, "Resta in piedi");
            else
            {
                b.prone = true;
                Mark(b, "A terra");
            }
            return true;
        }

        /// <summary>L'Ira e la Schivata prodigiosa: metà dei danni di un'arma.</summary>
        private int Soften(Fighter a, Fighter b, int damage)
        {
            if (b.Did(Act.Ira)) damage /= 2;
            if (!Is(b, Classes.Rogue, 5) || !b.reaction || b.Absent || damage < HardBlow + 1) return Math.Max(1, damage);
            b.reaction = false;
            Mark(b, "Schivata prodigiosa");
            return Math.Max(1, damage / 2);
        }

        /// <summary>Quello che segue un colpo d'arma a segno, nel proprio turno: la Punizione del paladino, i rovi e la seconda arma del ranger.</summary>
        private void FollowUp(Fighter a, Fighter b, bool second)
        {
            if (a.cls.Length == 0) return;
            if (!b.Alive && a.prey == b.id && FoesOf(a).Where(f => !Spared(f)).OrderBy(f => a.At.To(f.At)).FirstOrDefault() is { } next)
            {
                a.prey = next.id;
                Mark(next, "Preda");
            }
            if (a != Current) return;
            if (a.cls == Classes.Ranger && a.style == Classes.TwoWeapons && !second) a.nimble = true;
            if (!b.Alive || !S.bonus) return;
            if (Is(a, Classes.Paladin, 2) && a.At.To(b.At) <= Reach + 0.1f && !Spared(b))
            {
                var free = a.Left(Act.Punizione) > 0;
                // La carica si spende solo se il nemico è ancora in forze.
                if (!free && (a.charges <= 0 || b.hp < 7)) return;
                if (free) Spends(a, Act.Punizione);
                else a.charges--;
                S.bonus = false;
                Announce(a, b, Act.Punizione, true, $"L’arma di {a.name} si accende. Per {b.name} è una cattiva notizia, detta forte.");
                Hurt(b, Dices(b.bones ? 3 : 2, 8));
            }
            else if (a.Knows(Act.ColpoIntrappolante) && a.charges > 0 && !b.stuck && b.still <= 0 && b.hp > 8)
            {
                S.bonus = false;
                a.charges--;
                var held = !Holds(b, SaveDc(a));
                Announce(a, b, Act.ColpoIntrappolante, held, held ? $"Dalla ferita escono dei rovi, e tengono {b.name}." : $"I rovi crescono attorno a {b.name}, che li strappa via.");
                if (!held) return;
                b.stuck = b.briars = true;
                Mark(b, "Bloccato");
            }
        }

        // ---------------------------------------------------------------- stati

        /// <summary>Ferma qualcuno: per quanto, e per colpa di quale magia.</summary>
        private void Still(Fighter b, Act by, int turns, int hard, string mark)
        {
            (b.still, b.stillBy, b.stillHard) = (turns, by.ToString(), hard);
            Mark(b, mark);
        }

        /// <summary>Passa il turno fermo, e poi prova a liberarsi.</summary>
        private void KeepStill(Fighter a)
        {
            a.still--;
            Enum.TryParse(a.stillBy, out Act by);
            Tell(FightEventKind.Libero, a).Text = by switch
            {
                Act.BloccaPersone => $"{a.name} non riesce a muovere un dito.", Act.Risata => $"{a.name} ride ancora. Non lo trova divertente.", Act.Sonno => $"{a.name} chiude gli occhi solo un momento.",
                Act.TramaIpnotica => $"{a.name} guarda i colori, e perde il turno.", _ => $"{a.name} fa come gli hanno detto, e perde il turno."
            };
            if (by == Act.Sonno)
            {
                a.still = 0;
                if (Holds(a, a.stillHard)) Mark(a, "Si riscuote");
                else
                {
                    a.asleep = SleepTurns;
                    Mark(a, "Dorme");
                }
            }
            else if (a.still > 0 && (by == Act.BloccaPersone || by == Act.Risata) && Holds(a, a.stillHard))
            {
                a.still = 0;
                Mark(a, "Si libera");
            }
        }

        /// <summary>Ferito: c'è chi si riscuote.</summary>
        private void Shake(Fighter b)
        {
            if (b.still <= 0 || b.stillBy != nameof(Act.TramaIpnotica) && (b.stillBy != nameof(Act.Risata) || !Holds(b, b.stillHard))) return;
            b.still = 0;
            Mark(b, "Si riscuote");
        }

        /// <summary>Gli stati che si consumano alla fine del turno di chi li ha.</summary>
        private static void Wane(Fighter a)
        {
            if (a.blessed > 0) a.blessed--;
            if (a.faith > 0) a.faith--;
            if (a.hero > 0) a.hero--;
            if (a.glow > 0) a.glow--;
            if (a.haven > 0) a.haven--;
            if (a.wards > 0) a.wards--;
            if (a.spirit > 0) a.spirit--;
            if (a.unarmed > 0) a.unarmed--;
        }

        /// <summary>Quello che succede all'inizio del turno per colpa (o per merito) dei compagni.</summary>
        private void SufferClasses(Fighter a)
        {
            if (a.hero > 0)
            {
                a.temp = Math.Max(a.temp, 3);
                a.scared = 0;
            }
            if (a.stuck && a.briars)
            {
                Mark(a, "Rovi");
                Hurt(a, Dice.Die(6));
            }
            a.briars = false;
            foreach (var w in FoesOf(a).Where(f => f.wards > 0 && f.At.To(a.At) <= WardReach).ToList())
            {
                if (!a.Alive || S.over) return;
                S.moveLeft /= 2;
                Mark(a, "Guardiani");
                var pain = Dices(3, 8);
                Hurt(a, Holds(a, SaveDc(w)) ? pain / 2 : pain);
            }
            if (!a.Alive || S.over || !(Patch(a, Act.Unto, a.At) is { } z) || a.prone || Holds(a, z.hard, true)) return;
            a.prone = true;
            Mark(a, "Scivola");
        }

        private static IEnumerable<string> ClassStates(Fighter f)
        {
            string Turns(string name, int n) => n > 1 ? $"{name} {n}" : name;
            if (f.temp > 0) yield return "temporanei " + f.temp;
            if (f.Did(Act.Ira)) yield return "in Ira";
            if (f.DidNow(Act.AttaccoIrruento)) yield return "irruento";
            if (f.DidNow(Act.Scudo)) yield return "scudo";
            if (f.inspired > 0) yield return "ispirato";
            if (f.blessed > 0) yield return Turns("benedetto", f.blessed);
            if (f.faith > 0) yield return Turns("scudo della fede", f.faith);
            if (f.hero > 0) yield return Turns("eroico", f.hero);
            if (f.haven > 0) yield return Turns("al sicuro", f.haven);
            if (f.wards > 0) yield return Turns("guardiani", f.wards);
            if (f.spirit > 0) yield return Turns("arma spirituale", f.spirit);
            if (f.glow > 0) yield return Turns("luminoso", f.glow);
            if (f.lit) yield return "tracciato";
            if (f.unarmed > 0) yield return "disarmato";
            if (f.still > 0) yield return Turns(f.stillBy == nameof(Act.BloccaPersone) ? "immobile" : f.stillBy == nameof(Act.Risata) ? "ride" : f.stillBy == nameof(Act.TramaIpnotica) ? "incantato" : f.stillBy == nameof(Act.Sonno) ? "assonnato" : "obbedisce", f.still);
        }

        // ---------------------------------------------------------------- terreno

        private const float WardReach = 3;

        public static float RadiusOf(Act act) => act switch
        {
            Act.TelaOmbra => ShadowRadius, Act.NubeNebbia => 2.4f, Act.CrescitaSpine => 2.2f, Act.Unto => 1.4f, Act.PallaFuoco => 3, Act.Frantumare => 2, Act.Luminescenza => 2, Act.TramaIpnotica => 2.2f, Act.Sonno => 1.5f, _ => BladesRadius
        };

        private bool InFog(Spot p) => S.zones.Count > 0 && InZone(Act.NubeNebbia, p);

        /// <summary>Spine o unto messi da chi non sta dalla sua parte.</summary>
        private static bool Rough(Zone z, Fighter f) => z.mine != f.mine && !f.Has(Items.Trail) && (z.act == nameof(Act.CrescitaSpine) || z.act == nameof(Act.Unto));
        private bool InRough(Fighter f, Spot p) => S.zones.Any(z => Rough(z, f) && z.At.To(p) < z.Radius);
        private Zone Patch(Fighter f, Act act, Spot p) => S.zones.Count == 0 || f.Has(Items.Trail) ? null : S.zones.Find(z => z.act == act.ToString() && z.mine != f.mine && z.At.To(p) < z.Radius);

        /// <summary>Un passo su spine o unto. Vero se è ora di fermarsi a vedere cosa succede.</summary>
        /// <param name="thorny">La strada fatta tra le spine dall'ultima ferita.</param>
        private bool Underfoot(Fighter a, Spot before, ref float thorny)
        {
            if (S.zones.Count == 0) return false;
            if (Patch(a, Act.CrescitaSpine, a.At) != null) thorny += before.To(a.At);
            return thorny >= 1 || Patch(a, Act.Unto, a.At) != null && Patch(a, Act.Unto, before) == null;
        }

        /// <summary>Le spine feriscono, sull'unto si scivola. Vero se non può andare avanti.</summary>
        private bool Stumbles(Fighter a, float thorny)
        {
            if (thorny >= 1)
            {
                Mark(a, "Spine");
                Hurt(a, Dices(2, 4));
                if (!a.Alive || S.over) return true;
            }
            if (!(Patch(a, Act.Unto, a.At) is { } z) || a.prone || Holds(a, z.hard, true)) return false;
            a.prone = true;
            S.moveLeft = 0;
            Mark(a, "Scivola");
            return true;
        }

        // ---------------------------------------------------------------- prima di cominciare

        /// <summary>Il ranger che fa passare tutti senza tracce, se ce n'è uno: la carica se ne va prima di cominciare.</summary>
        private static Fighter Unseen(List<Fighter> all)
        {
            var a = all.Find(f => f.Alive && f.Knows(Act.SenzaTracce) && f.charges > 0);
            if (a == null) return null;
            a.charges--;
            Once(a, Act.SenzaTracce);
            return a;
        }

        /// <summary>Chi è colto di sorpresa tira l'iniziativa con svantaggio.</summary>
        private static int Roll20(SavedDice dice, bool surprised) => surprised ? Math.Min(dice.Die(20), dice.Die(20)) : dice.Die(20);

        /// <summary>Lo si racconta al primo turno.</summary>
        private void Approach()
        {
            if (S.fighters.Find(f => f.Did(Act.SenzaTracce)) is { } a) Announce(a, a, Act.SenzaTracce, true, $"{a.name} li ha portati fin qui senza spezzare un ramo. Una volta tanto era la strada giusta.");
        }

        /// <summary>Il mago, prima di cominciare, cambia una magia con quella che serve contro questi nemici.</summary>
        private static void Memorize(Fighter a, List<Fighter> all)
        {
            if (!Is(a, Classes.Wizard, 5) || a.Left(Act.Memorizzare) <= 0) return;
            var foes = all.Where(f => f.mine != a.mine).ToList();
            var want = foes.Any(f => f.calls > 0 || f.stone > 0) ? Act.Controincantesimo : foes.Count >= 3 ? Act.PallaFuoco : Act.RaggioRovente;
            if (a.Knows(want)) return;
            // Il sonno sulle ossa non serve; se no lascia quella più debole.
            var leaves = new[] { Act.Sonno, Act.Unto, Act.ManiBrucianti, Act.ImmagineSpeculare, Act.DardoIncantato }.Cast<Act?>().FirstOrDefault(x => a.Knows(x.Value));
            if (leaves == null) return;
            Spends(a, Act.Memorizzare);
            a.spells[a.spells.IndexOf(leaves.ToString())] = want.ToString();
        }

        /// <summary>Il Controincantesimo del mago, se il nemico non resiste.</summary>
        private bool Counter(Fighter caster)
        {
            var b = Living.FirstOrDefault(f => f.mine != caster.mine && f.Knows(Act.Controincantesimo) && f.reaction && f.charges > 0 && !f.Absent && f.At.To(caster.At) <= BoltRange);
            if (b == null) return false;
            b.reaction = false;
            b.charges--;
            var stops = !Holds(caster, SaveDc(b));
            Announce(b, caster, Act.Controincantesimo, stops, stops ? $"{b.name} finisce la formula di {caster.name}, sbagliandola apposta." : $"{b.name} prova a interrompere {caster.name}, che parla più forte.");
            if (stops) Mark(caster, "Interrotto");
            return stops;
        }
    }
}
