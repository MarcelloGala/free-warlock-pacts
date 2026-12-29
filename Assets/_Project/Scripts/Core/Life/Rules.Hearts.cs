using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Amori, matrimoni, figli e tradimenti.</summary>
    public static partial class Rules
    {
        /// <summary>a si innamora di b. Per ora non lo sa nessuno, nemmeno b.</summary>
        private static void Smitten(Town t, Person a, Person b, int cause, Fate f)
        {
            var d = t.Tell("amore", 3, cause, t.Say(f, $"{a.name} ha cominciato a passare davanti alla porta di {b.name}. Non è sulla strada di niente.", $"{a.name} ha riso a una battuta di {b.name}. {b.name} non aveva fatto una battuta.", $"{a.name} ha comprato un pettine. In paese dicono che c’entra {b.name}.", $"{a.name} ha imparato il nome del cane di {b.name}. Si comincia così.", $"{b.name} ha starnutito e {a.name} ha detto “salute” in tre lingue.", $"{a.name} ha chiesto a tutti se {b.name} ha chiesto di {a.Lui}. Nessuno ha avuto cuore."), a, b);
            t.Leave(a, Mark.Love, b, d, 90);
        }

        private static List<(double, Act)> Love(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>();
            if (a.KinOf(b) != Kin.None) return l;
            if (b.Taken || a.Taken)
            {
                l.Add((W(a, 1.2, (Trait.Leale, 1.5), (Trait.Mite, 1)), () =>
                {
                    var d = t.Tell("rinuncia", 3, tr.cause, t.Say(f, $"{a.name} ha scritto {b.Ad} una lettera lunghissima. Poi ci ha acceso il fuoco.", $"{a.name} si è mess{a.O} in testa di dimenticare {b.name}. Ci pensa tutti i giorni, a dimenticare."), a);
                    t.Leave(a, Mark.Spurned, b, d);
                }));
                var spouses = new[] { Mate(t, a), Mate(t, b) }.Where(x => x != null).ToList();
                l.Add((Settlers.Suits(a, b) ? W(a, 0.8, (Trait.Bugiardo, 1.5), (Trait.Coraggioso, 1), (Trait.Leale, -0.6)) * (b.Is(Trait.Leale) ? 0.4 : 1) + Math.Max(0, b.Feels(a)) * 0.1 : 0, () =>
                {
                    var d = t.Hide("relazione", 6, tr.cause, $"{a.name} e {b.name} si vedono di nascosto. " + (spouses.Count > 0 ? $"{spouses[0].name} crede alla storia del turno di notte." : "Si vergognano poco."), a, b);
                    t.Warm(a, b, 5);
                    t.Leave(a, Mark.Affair, b, d, 160);
                    if (Anyone(t, a, f, p => !spouses.Contains(p), b) is { } c && f.Chance(0.5)) t.Leave(c, Mark.Secret, spouses.Contains(Mate(t, a)) ? a : b, d, 90, 0, spouses.FirstOrDefault());
                }));
                return l;
            }
            l.Add((W(a, 2, (Trait.Coraggioso, 1.5), (Trait.Pauroso, -1)), () =>
            {
                if (Settlers.Suits(a, b) && f.D(20) + b.Feels(a) + Settlers.Fit(a, b) >= 11)
                {
                    var d = t.Tell("fidanzamento", 5, tr.cause, t.Say(f, $"{a.name} si è dichiarat{a.O} {b.Ad}. {b.name} ha detto “finalmente”.", $"{a.name} e {b.name} si sono baciati dietro al forno. Adesso lo sanno anche i cavoli."), a, b);
                    t.Tie(a, b, Kin.Betrothed);
                    t.Warm(a, b, 5);
                    t.Leave(a, Mark.Betrothed, b, d, 200);
                    // Chi amava uno dei due lo viene a sapere così.
                    foreach (var c in t.people.Where(c => t.Here(c) && c != a && c != b))
                        foreach (var lost in new[] { a, b })
                            if (c.Has(Mark.Love, lost.id) is { } old) { c.traces.Remove(old); t.Leave(c, Mark.Spurned, lost, d, 70, 0, lost == a ? b : a); }
                    return;
                }
                var e = t.Tell("rifiuto", 4, tr.cause, t.Say(f, $"{a.name} si è dichiarat{a.O} {b.Ad}. {b.name} ha risposto “grazie”.", $"{b.name} ha detto {a.Ad} che gli vuole bene. Proprio con quelle parole, purtroppo.").Replace("gli vuole", a.E("gli vuole", "le vuole")), a, b);
                t.Leave(a, Mark.Spurned, b, e);
            }));
            l.Add((W(a, 0.4, (Trait.Pauroso, 2), (Trait.Mite, 1)), () =>
            {
                var d = t.Tell("occasione", 2, tr.cause, t.Say(f, $"{a.name} aveva preparato un discorso per {b.name}. Ha parlato del tempo.", $"{a.name} ha portato dei fiori {b.Ad}, e all’ultimo ha detto che erano per la capra."), a, b);
                t.Leave(a, Mark.Love, b, d, 60);
            }));
            return l;
        }

        private static Person Mate(Town t, Person p) => p.bonds.Where(b => b.kin == Kin.Spouse || b.kin == Kin.Betrothed).Select(b => t.Get(b.who)).FirstOrDefault(x => !x.dead && !x.gone);

        private static List<(double, Act)> Spurned(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var rival = t.Get(tr.other);
            var l = new List<(double, Act)>
            {
                (W(a, 1, (Trait.Coraggioso, 2), (Trait.Curioso, 1)), () => { var d = t.Tell("voglia", 3, tr.cause, $"{a.name} dice che {b.name} non c’entra. Vuole solo andare lontano, e per tanto tempo.", a); t.Leave(a, Mark.Restless, null, d); }),
                (W(a, 1, (Trait.Allegro, 2), (Trait.Mite, 1)), () => { t.Tell("pace", 2, tr.cause, $"{a.name} e {b.name} hanno di nuovo mangiato allo stesso tavolo. {a.name} ha preso anche il dolce.", a, b); t.Warm(a, b, 2); }),
                (W(a, 0.6, (Trait.Vendicativo, 2.5), (Trait.Bugiardo, 1.5)), () => Slander(t, a, b, tr.cause, f)),
                (0.6, () => { var d = t.Tell("vizio", 3, tr.cause, $"{a.name} ha scritto una canzone su {b.name}. La canta solo dopo il quarto bicchiere, quindi tutte le sere.", a); t.Leave(a, Mark.Vice, null, d); })
            };
            if (rival != null && t.Free(rival))
                l.Add((W(a, 1, (Trait.Iracondo, 2), (Trait.Vendicativo, 2)), () =>
                {
                    var d = t.Tell("gelosia", 4, tr.cause, $"{a.name} vede {rival.name} con {b.name} tutti i giorni. {t.name} è troppo piccola per tre.", a, rival);
                    t.Warm(a, rival, -5);
                    t.Leave(a, Mark.Wrong, rival, d, 80, 3);
                }));
            if (Friend(t, a, f, p => !p.Taken && Settlers.Suits(a, p) && p != b, 2) is { } c) l.Add((1, () => Smitten(t, c, a, tr.cause, f)));
            return l;
        }

        private static List<(double, Act)> Betrothed(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>();
            var foe = new[] { a, b }.SelectMany(x => t.Family(x).Where(p => t.Free(p) && p != a && p != b && p.Feels(x == a ? b : a) <= -3)).FirstOrDefault();
            if (foe != null)
            {
                var (own, other) = foe.KinOf(a) != Kin.None ? (a, b) : (b, a);
                l.Add((2.5, () =>
                {
                    var d = t.Tell("divieto", 6, tr.cause, $"{foe.name} ha detto che {own.name} sposerà {other.name} solo passando sul suo cadavere. {own.name} ha chiesto se era un’offerta.", foe, a, b);
                    t.Warm(own, foe, -5);
                    if (!a.bound && !b.bound && f.Chance(0.45))
                    {
                        var e = t.Tell("fuga", 6, d.id, $"{a.name} e {b.name} sono scappati insieme. Hanno lasciato un biglietto, e {foe.name} l’ha letto in piedi.", a, b);
                        a.awayUntil = b.awayUntil = t.day + f.Range(15, 40);
                        t.Tie(a, b, Kin.Spouse);
                        t.Leave(foe, Mark.Wrong, other, e, 100, 3);
                        MaybeBaby(t, a, b, e, f);
                        return;
                    }
                    t.Leave(other, Mark.Wrong, foe, d, 80, 3);
                    t.Leave(a, Mark.Betrothed, b, d, 160);
                }));
            }
            l.Add((3, () =>
            {
                var d = t.Tell("matrimonio", 7, tr.cause, t.Say(f, $"{a.name} e {b.name} si sono sposati. Ha piovuto dentro il vino, e nessuno se n’è accorto.", $"{a.name} e {b.name} si sono sposati. Ha ballato anche chi non sa ballare, soprattutto quello.", $"{a.name} e {b.name} si sono sposati. Il discorso più bello l’ha fatto qualcuno che poi è caduto dal tavolo.").Replace("sposati", a.female && b.female ? "sposate" : "sposati"), a, b);
                t.Tie(a, b, Kin.Spouse);
                t.Warm(a, b, 3);
                MaybeBaby(t, a, b, d, f);
                Feast(t, d, f, a, b);
            }));
            l.Add((W(a, 0.15, (Trait.Pauroso, 0.7), (Trait.Curioso, 0.3)), () =>
            {
                var d = t.Tell("altare", 6, tr.cause, $"{a.name} non si è presentat{a.O} al matrimonio. {b.name} ha aspettato fino a sera, poi ha mangiato la torta da sol{b.O}.", a, b);
                t.Unpair(a);
                t.Warm(a, b, -8);
                t.Leave(b, Mark.Wrong, a, d, 100, 4);
                if (f.Chance(0.5)) t.Leave(a, Mark.Restless, null, d);
            }));
            return l;
        }

        /// <summary>Quando c'è una festa ci sono tutti: chi si odia si trova vicino, e chi si piace anche.</summary>
        private static void Feast(Town t, Deed d, Fate f, params Person[] hosts)
        {
            var guests = t.people.Where(p => t.Free(p) && p.Adult && !hosts.Contains(p)).ToList();
            f.Shuffle(guests);
            foreach (var a in guests)
                foreach (var b in guests)
                {
                    if (a == b || !t.Free(a) || !t.Free(b)) continue;
                    if (a.Feels(b) <= -5 && f.Chance(0.3)) { Brawl(t, a, b, d.id, f, false); return; }
                    if (a.id < b.id && a.Feels(b) >= 2 && !a.Taken && !b.Taken && Settlers.Suits(a, b) && f.Chance(0.2)) { Smitten(t, a, b, d.id, f); return; }
                }
        }

        private static void MaybeBaby(Town t, Person a, Person b, Deed d, Fate f)
        {
            if (a.female == b.female || !f.Chance(0.55)) return;
            var mother = a.female ? a : b;
            if (mother.Old || mother.Has(Mark.Expecting) != null) return;
            t.Leave(mother, Mark.Expecting, mother == a ? b : a, d, 400, f.Range(240, 285));
        }

        private static void Birth(Town t, Person mother, Trace tr, Fate f)
        {
            mother.traces.Remove(tr);
            var father = t.Get(tr.about);
            var girl = f.Chance(0.5);
            var race = f.Chance(0.5) ? mother.race : father.race;
            var baby = Settlers.Make(t, f, race, girl, 0);
            // A volte prende il nome di qualcuno che manca.
            var husband = Mate(t, mother);
            var secret = husband != null && husband != father;
            var known = secret ? husband : father;
            var hard = f.Chance(0.07) && !mother.bound;
            var d = t.Tell("nascita", hard ? 9 : 6, tr.cause, hard
                ? $"È nat{baby.O} {baby.name}. {mother.name} l’ha tenut{baby.O} in braccio una volta sola, poi è morta."
                : t.Say(f, $"È nat{baby.O} {baby.name}, {baby.E("figlio", "figlia")} di {mother.name}. Ha urlato fino all’alba, e il paese con {baby.Lui}.", $"{mother.name} ha avuto {baby.E("un bambino", "una bambina")}, {baby.name}. Somiglia a tutti, dicono tutti."), mother, known.dead || known.gone ? null : known, baby);
            if (!hard && known.dead) d.text += $" {known.name} non l’ha conosciut{baby.O}.";
            t.Tie(baby, mother, Kin.Parent);
            t.Warm(baby, mother, 8);
            t.Tie(baby, known, Kin.Parent);
            baby.line = Math.Min(mother.line, known.line);
            t.Warm(baby, known, 8);
            foreach (var s in t.people.Where(x => x != baby && x.KinOf(mother) == Kin.Parent).ToList()) t.Tie(baby, s, Kin.Sibling);
            if (hard) { t.Kill(mother, d); return; }
            foreach (var p in new[] { mother, known }) if (t.Here(p) && p.desire == Desire.Famiglia) Fulfil(t, p, d, f);
            if (secret && t.Here(father) && Anyone(t, mother, f, null, husband, father) is { } c)
            {
                d.text += $" Qualcuno ha guardato gli occhi del{baby.E(" bambino", "la bambina")}, e poi {father.name}.";
                t.Leave(c, Mark.Secret, mother, t.deeds[father.Has(Mark.Affair, mother.id)?.cause ?? mother.Has(Mark.Affair, father.id)?.cause ?? tr.cause], 90, 0, husband);
            }
        }

        private static List<(double, Act)> Affair(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>
            {
                (1, () => { var d = t.Hide("fine-relazione", 4, tr.cause, $"{a.name} ha detto {b.Ad} che è finita. {b.name} ha detto che non era mai cominciata.", a, b); t.Warm(a, b, -4); t.Leave(b, Mark.Spurned, a, d); })
            };
            var betrayed = new[] { a, b }.Select(x => (x, mate: Mate(t, x))).FirstOrDefault(p => p.mate != null && t.Free(p.mate));
            if (betrayed.mate != null)
                l.Add((2, () =>
                {
                    var (cheat, mate) = betrayed;
                    var lover = cheat == a ? b : a;
                    var d = t.Tell("scoperti", 7, tr.cause, $"{mate.name} è tornat{mate.O} a casa prima. {a.name} e {b.name} hanno detto che cercavano il gatto. Non c’è un gatto.", mate, a, b);
                    t.Warm(mate, lover, -8);
                    Betrayed(t, mate, cheat, d, f);
                    if (mate.Is(Trait.Vendicativo) || mate.Is(Trait.Iracondo)) t.Leave(mate, Mark.Vengeance, lover, d, 100);
                    else t.Leave(mate, Mark.Wrong, lover, d, 90, 4);
                }));
            l.Add((a.bound || b.bound ? 0 : 0.7, () =>
            {
                var d = t.Tell("fuga", 7, tr.cause, $"{a.name} e {b.name} se ne sono andati insieme, con un carro e una sola coperta. Chi è rimasto ha capito tutto in una volta.", a, b);
                foreach (var (x, y) in new[] { (a, b), (b, a) })
                {
                    if (Mate(t, x) is { } mate) { t.Unpair(x); if (t.Here(mate)) { t.Warm(mate, x, -10); t.Leave(mate, Mark.Grief, x, d, 60, 0); } }
                    t.Go(x, d);
                }
            }));
            if (a.female != b.female) l.Add((1, () => { var d = t.Hide("incinta", 6, tr.cause, $"{(a.female ? a : b).name} aspetta un figlio. Di {(a.female ? b : a).name}, e ha già fatto i conti due volte.", a, b); var m = a.female ? a : b; if (m.Has(Mark.Expecting) == null && !m.Old) t.Leave(m, Mark.Expecting, m == a ? b : a, d, 400, 240); t.Leave(a, Mark.Affair, b, d, 160); }));
            return l;
        }

        /// <summary>Uno scopre di essere stato tradito.</summary>
        private static void Betrayed(Town t, Person mate, Person cheat, Deed d, Fate f)
        {
            t.Warm(mate, cheat, -9);
            if (mate.Is(Trait.Mite) || mate.Is(Trait.Devoto) || f.Chance(0.3)) { t.Leave(mate, Mark.Wrong, cheat, d, 60, 2); return; }
            t.Unpair(cheat);
            t.Leave(mate, Mark.Wrong, cheat, d, 100, 5);
            t.Leave(cheat, Mark.Remorse, mate, d);
        }
    }
}
