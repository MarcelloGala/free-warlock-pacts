using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>
    /// Cosa può succedere. Ogni giorno, per ognuno: prima gli strascichi che si porta dietro (<see cref="Ripen"/>), che maturano e diventano un fatto nuovo
    /// scelto dal carattere; se nessuno matura, qualcosa può nascere da solo (Rules.Daily.cs). Quasi ogni fatto lascia uno o più strascichi, a lui o ad altri:
    /// la catena viene da lì. Per aggiungere un fatto si aggiunge una voce in una di queste liste.
    /// </summary>
    public static partial class Rules
    {
        private delegate void Act();

        /// <summary>Quanto è facile, ogni giorno, che uno strascico diventi un fatto, e dopo quanti giorni comincia a poterlo fare.</summary>
        private static (double perDay, int after) Speed(Mark m) => m switch
        {
            Mark.Wound => (0.12, 3), Mark.Mystery => (0.08, 2), Mark.Robbed => (0.10, 1), Mark.Vengeance => (0.05, 4), Mark.Wrong => (0.055, 2), Mark.Grief => (0.05, 6), Mark.Guilt => (0.05, 3),
            Mark.Secret => (0.07, 2), Mark.Debt => (0.035, 12), Mark.Love => (0.06, 5), Mark.Spurned => (0.06, 3), Mark.Thanks => (0.04, 5), Mark.Envy => (0.045, 5), Mark.Betrothed => (0.05, 20),
            Mark.Affair => (0.035, 8), Mark.Glory => (0.06, 3), Mark.Ambition => (0.05, 8), Mark.Restless => (0.10, 2), Mark.Greed => (0.10, 2), Mark.Remorse => (0.05, 4), Mark.Pupil => (0.03, 20),
            Mark.Vice => (0.045, 5), Mark.Longing => (0.025, 15), _ => (0, 0)
        };

        public static void Live(Town t, Person p)
        {
            if (t.day % 365 == p.birthday % 365) Birthday(t, p);
            if (p.dead || !t.Free(p)) return;
            Meet(t, p);
            if (t.day % 7 == 0 && p.Adult) p.money = Math.Max(0, p.money + Settlers.Pay(p) - 2 + t.Dice(p, 3).Range(-2, 3) + (p.Is(Trait.Avido) ? 1 : 0));
            foreach (var tr in p.traces.ToList())
            {
                var f = t.Dice(p, 100 + (int)tr.mark * 1000 + tr.about);
                if (tr.mark == Mark.Expecting)
                {
                    if (t.day >= tr.since + tr.amount && t.Free(p)) Birth(t, p, tr, f);
                    if (p.dead || !t.Free(p)) return;
                    continue;
                }
                var (perDay, after) = Speed(tr.mark);
                if (perDay <= 0 || t.day < tr.since + after || !t.Now(f, perDay)) continue;
                if (!p.Adult) continue;
                if (Ripen(t, p, tr, f)) return;
            }
            if (p.Adult && !p.guest) Spontaneous(t, p);
        }

        /// <summary>Si incontrano per strada, al lavoro, in locanda: piano piano diventano amici o si stancano l'uno dell'altro.</summary>
        private static void Meet(Town t, Person p)
        {
            var f = t.Dice(p, 2);
            if (!f.Chance(0.16)) return;
            var known = p.bonds.Where(b => t.Here(t.Get(b.who))).ToList();
            var other = known.Count > 0 && f.Chance(0.7) ? f.One(known.Select(b => (1.0, t.Get(b.who)))) : f.One(t.people.Select(x => (1.0, x)));
            if (other == p || !t.Here(other)) return;
            t.Warm(p, other, Math.Sign(Settlers.Fit(p, other) * 2 + f.Range(-3, 5)));
        }

        // ---------------------------------------------------------------- gli strascichi maturano

        /// <summary>Quanto un carattere spinge verso una scelta.</summary>
        private static double W(Person p, double basis, params (Trait t, double w)[] by) => Math.Max(0, basis + by.Where(x => p.Is(x.t)).Sum(x => x.w));

        private static bool Ripen(Town t, Person a, Trace tr, Fate f)
        {
            var b = t.Get(tr.about);
            // Lutto, attesa ed esilio parlano di chi non c'è; per gli altri serve averlo davanti.
            var absent = tr.mark == Mark.Grief || tr.mark == Mark.Mystery || tr.mark == Mark.Longing || tr.mark == Mark.Remorse;
            if (b != null && !absent)
            {
                if (b.dead || b.gone)
                {
                    if (tr.mark != Mark.Robbed) a.traces.Remove(tr);
                    if (tr.mark != Mark.Robbed) return false;
                }
                else if (!t.Free(b)) return false;
            }
            var options = Options(t, a, b, tr, f);
            var act = f.Heavy(options);
            if (act == null) return false;
            var before = t.deeds.Count;
            t.Cool(a, tr);
            act();
            return t.deeds.Count > before;
        }

        /// <summary>Un amico, uno qualunque che va bene, o null. A parità di tutto conta quanto si vogliono bene.</summary>
        private static Person Friend(Town t, Person a, Fate f, Func<Person, bool> fits = null, int least = 3) =>
            f.One(t.Around(a).Where(p => a.Feels(p) >= least && (fits == null || fits(p))).Select(p => ((double)a.Feels(p), p)));

        private static Person Anyone(Town t, Person a, Fate f, Func<Person, bool> fits = null, params Person[] not) =>
            f.One(t.Around(a).Where(p => !not.Contains(p) && (fits == null || fits(p))).Select(p => (1.0, p)));

        private static List<(double, Act)> Options(Town t, Person a, Person b, Trace tr, Fate f) => tr.mark switch
        {
            Mark.Grief => Grief(t, a, b, tr, f), Mark.Mystery => Mystery(t, a, b, tr, f), Mark.Longing => Longing(t, a, b, tr, f), Mark.Remorse => Remorse(t, a, b, tr, f), Mark.Vice => Vice(t, a, tr, f),
            Mark.Debt => Debt(t, a, b, tr, f), Mark.Greed => Greed(t, a, tr, f), Mark.Guilt => Guilt(t, a, b, tr, f), Mark.Robbed => Robbed(t, a, tr, f), Mark.Secret => Secret(t, a, b, tr, f),
            Mark.Wrong => Wrong(t, a, b, tr, f), Mark.Vengeance => Vengeance(t, a, b, tr, f), Mark.Envy => Envy(t, a, b, tr, f), Mark.Thanks => Thanks(t, a, b, tr, f), Mark.Glory => Glory(t, a, tr, f),
            Mark.Pupil => Pupil(t, a, b, tr, f), Mark.Ambition => Ambition(t, a, tr, f), Mark.Restless => Restless(t, a, tr, f), Mark.Wound => Wound(t, a, tr, f),
            Mark.Love => Love(t, a, b, tr, f), Mark.Spurned => Spurned(t, a, b, tr, f), Mark.Betrothed => Betrothed(t, a, b, tr, f), Mark.Affair => Affair(t, a, b, tr, f),
            _ => new List<(double, Act)>()
        };

        // ---------------------------------------------------------------- lutto, colpa, vizio

        private static List<(double, Act)> Grief(Town t, Person a, Person dead, Trace tr, Fate f)
        {
            var killer = t.Get(tr.other);
            var who = a.Calls(dead) ?? dead.name;
            var l = new List<(double, Act)>
            {
                (W(a, 1.5, (Trait.Cinico, 1), (Trait.Allegro, 2)), () => t.Tell("pace", 2, tr.cause, t.Say(f, $"{a.name} ha riso, a cena. Era la prima volta da quando è mort{dead.O} {dead.name}. Poi si è scusat{a.O}.", $"{a.name} è passat{a.O} davanti alla tomba di {dead.name} e ha raccontato le ultime notizie. Ci ha messo un’ora, saltando i pettegolezzi.", $"{a.name} ha detto il nome di {dead.name} senza abbassare la voce.", $"{a.name} ha regalato i vestiti di {dead.name}. Ne ha tenuto uno, e dice che è per gli stracci."), a)),
                (W(a, 1.2, (Trait.Pauroso, 1), (Trait.Allegro, -0.8)), () =>
                {
                    var d = t.Tell("vizio", 3, tr.cause, t.Say(f, $"Da quando {dead.name} non c’è più, {a.name} apre la locanda e la chiude. In mezzo beve.", $"{a.name} apparecchia ancora per {dead.name}. Poi beve per due."), a);
                    t.Leave(a, Mark.Vice, null, d, 90);
                })
            };
            if (killer != null && t.Here(killer))
                l.Add((W(a, 1.5, (Trait.Vendicativo, 7), (Trait.Iracondo, 4), (Trait.Coraggioso, 2), (Trait.Mite, -1.2), (Trait.Pauroso, -1)), () =>
                {
                    var d = t.Tell("giuramento", 6, tr.cause, t.Say(f, $"{a.name} ha giurato davanti alla tomba di {dead.name}. Il nome che ha detto è {killer.name}.", $"{a.name} ha affilato il coltello tutta la sera, guardando la porta di {killer.name}."), a, killer);
                    t.Warm(a, killer, -6);
                    t.Leave(a, Mark.Vengeance, killer, d, 120);
                }));
            if (t.threatened && t.threat.deed >= 0 && t.deeds[tr.cause].kind == "attacco")
                l.Add((W(a, 1, (Trait.Coraggioso, 5), (Trait.Vendicativo, 5), (Trait.Pauroso, -1)), () =>
                {
                    var d = t.Tell("giuramento", 5, tr.cause, $"{a.name} ha preso la vecchia arma di famiglia. Vuole andare a prendere {t.threat.the}, per {dead.name}.", a);
                    t.Leave(a, Mark.Restless, null, d, 60);
                }));
            if (Friend(t, a, f, null, 2) is { } c)
                l.Add((W(a, 2, (Trait.Mite, 1)) + a.Feels(c) * 0.2, () =>
                {
                    var d = t.Tell("conforto", 3, tr.cause, t.Say(f, $"{c.name} si è sedut{c.O} accanto {a.Ad} e non ha detto niente per un’ora. Ha aiutato.", $"{c.name} porta la zuppa {a.Ad} tutte le sere, da quando è mort{dead.O} {dead.name}.",
                        $"{c.name} ha raccontato {a.Ad} una cosa che {dead.name} aveva fatto da giovane. {a.name} non la sapeva, e ha voluto sentirla due volte.", $"{c.name} ha tagliato la legna {a.Ad}. Tanta. Adesso in casa di {a.name} non si passa più.",
                        $"{a.name} non apriva a nessuno. {c.name} è entrat{c.O} dalla finestra, e si è fatt{c.O} male. Hanno riso tutti e due, poi no.", $"{c.name} dorme sulla panca di {a.name}, “finché non smette di piovere”. Non piove da giorni."), c, a);
                    t.Warm(a, c, 3);
                    if (Settlers.Suits(a, c) && !a.Taken && !c.Taken && f.Chance(0.4)) t.Leave(a, Mark.Love, c, d);
                    else t.Leave(a, Mark.Thanks, c, d);
                }));
            if (!a.bound && dead.job.Length > 0 && a.KinOf(dead) != Kin.None && Settlers.Pay(dead) > Settlers.Pay(a) && dead.job != "capo del paese")
                l.Add((1.6, () =>
                {
                    var d = t.Tell("eredita", 3, tr.cause, $"{a.name} ha riaperto la bottega di {who}. Fa tutto come lo faceva {dead.name}, anche gli errori.", a);
                    a.job = Settlers.JobFor(dead.job, a);
                    a.desire = Desire.Famiglia;
                    if (Anyone(t, a, f, p => p.Is(Trait.Avido)) is { } rival) t.Leave(rival, Mark.Envy, a, d);
                }));
            l.Add((a.bound ? 0 : W(a, 0.5, (Trait.Curioso, 1), (Trait.Pauroso, 0.8)) + (a.desire == Desire.Partire ? 2 : 0), () => Leaves(t, a, tr.cause, $"{a.name} ha chiuso la porta di casa e ha dato la chiave a un vicino. Senza {dead.name}, dice, è solo una stanza.")));
            return l;
        }

        private static List<(double, Act)> Remorse(Town t, Person a, Person dead, Trace tr, Fate f)
        {
            if (!dead.dead)
            {
                // Quello a cui ha fatto male c'è ancora: può solo andare a dirglielo.
                if (!t.Free(dead)) return new List<(double, Act)>();
                return new List<(double, Act)>
                {
                    (2, () =>
                    {
                        var d = t.Tell("scuse", 4, tr.cause, t.Say(f, $"{a.name} ha bussato da {dead.name} e ha chiesto scusa alla porta, perché {dead.name} non apriva.", $"{a.name} ha aspettato {dead.name} fuori dal forno per chiedere scusa. Aveva preparato le parole, e le ha sbagliate tutte."), a, dead);
                        t.Warm(a, dead, dead.Is(Trait.Vendicativo) ? 1 : 5);
                        if (!dead.Is(Trait.Vendicativo) && !dead.Is(Trait.Orgoglioso)) dead.traces.RemoveAll(x => x.about == a.id && (x.mark == Mark.Wrong || x.mark == Mark.Vengeance));
                    }),
                    (1, () => { var d = t.Tell("vizio", 3, tr.cause, $"{a.name} attraversa la strada quando vede {dead.name}. A furia di attraversare è finit{a.O} in locanda.", a); t.Leave(a, Mark.Vice, null, d); })
                };
            }
            var l = new List<(double, Act)>
            {
                (W(a, 1, (Trait.Pauroso, 1)), () => { var d = t.Tell("vizio", 3, tr.cause, $"{a.name} racconta sempre la stessa storia, quella di {dead.name}. Ogni volta cambia il punto in cui avrebbe potuto salvarl{dead.O}. E beve.", a); t.Leave(a, Mark.Vice, null, d, 90); }),
                (W(a, 1, (Trait.Coraggioso, 2)), () => { var d = t.Tell("riscatto", 3, tr.cause, $"{a.name} si allena all’alba, da sol{a.O}. Dice che la prossima volta torneranno tutti.", a); if (t.Learn(a, 2)) t.Leave(a, Mark.Glory, null, d); else t.Leave(a, Mark.Restless, null, d); })
            };
            var kin = t.Family(dead).FirstOrDefault(p => t.Free(p) && p != a && p.Adult);
            if (kin != null)
            {
                l.Add((W(a, 1.5, (Trait.Generoso, 3), (Trait.Leale, 2), (Trait.Avido, -1)), () =>
                {
                    var d = t.Tell("aiuto", 4, tr.cause, $"{a.name} spacca la legna per {kin.name} tutte le mattine. Non ha detto perché. {kin.name} lo sa.", a, kin);
                    t.Warm(a, kin, 4);
                    t.Leave(kin, Mark.Thanks, a, d);
                }));
                l.Add((W(a, 0.8, (Trait.Leale, 2), (Trait.Devoto, 2), (Trait.Bugiardo, -0.8)), () =>
                {
                    var d = t.Tell("confessione", 5, tr.cause, $"{a.name} ha detto {kin.Ad} com’è mort{dead.O} davvero {dead.name}. Poteva stare zitt{a.O}.", a, kin);
                    if (kin.Is(Trait.Mite) || kin.Is(Trait.Leale) || f.Chance(0.4)) t.Leave(kin, Mark.Thanks, a, d);
                    else { t.Warm(a, kin, -6); t.Leave(kin, Mark.Vengeance, a, d, 90); }
                }));
            }
            return l;
        }

        private static List<(double, Act)> Vice(Town t, Person a, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>
            {
                (1, () => t.Tell("smette", 3, tr.cause, $"{a.name} ha versato la bottiglia nel lavandino. Poi ha pulito il lavandino. Poi tutta la casa.", a)),
                (a.bound ? 0 : 0.15, () =>
                {
                    var d = t.Tell("morte", 9, tr.cause, $"Hanno trovato {a.name} la mattina, vicino al pozzo. Aveva bevuto, e la notte era fredda.", a);
                    t.Kill(a, d);
                })
            };
            if (Anyone(t, a, f, p => p.money > 25) is { } rich)
                l.Add((1.8, () =>
                {
                    var sum = 12 + f.Range(0, 20);
                    var d = t.Tell("debito", 3, tr.cause, t.Say(f, $"{a.name} ha bevuto e giocato con i soldi di {rich.name}. Adesso gli deve {sum} monete.", $"{a.name} ha chiesto {sum} monete {rich.Ad}, “fino a domani”. Era l’altro ieri.").Replace("gli deve", rich.E("gli deve", "le deve")), a, rich);
                    a.money = 0;
                    t.Leave(a, Mark.Debt, rich, d, 100, sum);
                    t.Leave(a, Mark.Vice, null, d, 60);
                }));
            if (Anyone(t, a, f) is { } c)
                l.Add((W(a, 1, (Trait.Iracondo, 2)), () =>
                {
                    var d = t.Tell("lite", 3, tr.cause, t.Say(f, $"{a.name}, ubriac{a.O}, ha detto in faccia {c.Ad} quello che pensa di {c.Lui}. Tutta la locanda ha sentito, e qualcuno ha annuito.", $"{a.name} ha rovesciato un tavolo addosso {c.Ad}. Dice che il tavolo si è mosso."), a, c);
                    t.Warm(a, c, -4);
                    t.Leave(c, Mark.Wrong, a, d, 60, 1);
                }));
            if (Friend(t, a, f) is { } friend)
                l.Add((1.3 + (friend.Is(Trait.Leale) || friend.Is(Trait.Generoso) ? 1.5 : 0), () =>
                {
                    var d = t.Tell("conforto", 4, tr.cause, $"{friend.name} ha riportato a casa {a.name} a spalla, per la quinta sera. Stavolta gli ha nascosto gli stivali. {a.name} non beve da una settimana.".Replace("gli ha nascosto", a.E("gli ha nascosto", "le ha nascosto")), friend, a);
                    t.Warm(a, friend, 4);
                    t.Leave(a, Mark.Thanks, friend, d);
                }));
            return l;
        }

        private static List<(double, Act)> Longing(Town t, Person a, Person away, Trace tr, Fate f)
        {
            if (!away.gone || away.dead) return new List<(double, Act)>();
            return new List<(double, Act)>
            {
                (1.5, () => t.Tell("lettera", 2, tr.cause, t.Say(f, $"È arrivata una lettera di {away.name}. {a.name} l’ha letta tre volte, poi l’ha letta agli altri saltando un pezzo.", $"{away.name} ha scritto. Sta bene, dice. {a.name} non ci crede, ma ha appeso la lettera."), a)),
                (a.bound ? 0 : W(a, 0.8, (Trait.Coraggioso, 1.5), (Trait.Leale, 1.5), (Trait.Curioso, 1)), () =>
                {
                    var d = t.Tell("ricerca", 5, tr.cause, $"{a.name} è partit{a.O} a cercare {away.name}. Ha lasciato la zuppa sul fuoco, come se tornasse per cena.", a);
                    var back = f.Chance(away.Has(Mark.Exile) != null ? 0.2 : 0.4);
                    a.awayUntil = t.day + f.Range(12, 30);
                    if (!back) return;
                    away.gone = false;
                    away.awayUntil = a.awayUntil;
                    away.traces.Clear();
                    t.Leave(a, Mark.Thanks, away, d);
                    t.Leave(away, Mark.Thanks, a, d);
                }),
                (W(a, 0.6, (Trait.Pauroso, 1)), () => { var d = t.Tell("vizio", 3, tr.cause, $"{a.name} guarda la strada tutte le sere, dalla locanda. Il bicchiere è un pretesto. All’inizio.", a); t.Leave(a, Mark.Vice, null, d); })
            };
        }

        private static List<(double, Act)> Mystery(Town t, Person a, Person dead, Trace tr, Fate f)
        {
            var killer = t.Get(tr.other);
            var l = new List<(double, Act)> { (W(a, 0.8, (Trait.Pauroso, 1.5), (Trait.Cinico, 1)), () => t.Tell("resa", 3, tr.cause, t.Say(f, $"{a.name} ha smesso di chiedere chi ha ucciso {dead.name}. Adesso quando entra {a.Lui} la gente smette di parlare lo stesso.", $"{a.name} ha deciso che {dead.name} è cadut{dead.O}. L’ha deciso ad alta voce, più volte.", $"{a.name} aveva una lista di nomi, per {dead.name}. L’ha bruciata prima di arrivare in fondo."), a)) };
            if (killer == null) return l;
            if (!t.Free(killer)) return new List<(double, Act)>();
            l.Add((3, () =>
            {
                if (t.Check(f, a, Person.Stat.Mente, 13))
                {
                    var d = t.Tell("scoperta", 7, tr.cause, t.Say(f, $"{a.name} ha trovato il coltello che ha ucciso {dead.name}. Era in casa di {killer.name}, pulito troppo bene.", $"{a.name} ha chiesto a tutti dov’erano quella notte. {killer.name} ha risposto prima della domanda."), a, killer);
                    t.Warm(a, killer, -9);
                    if (a.Is(Trait.Vendicativo) || a.Is(Trait.Iracondo) || f.Chance(0.35)) t.Leave(a, Mark.Vengeance, killer, d, 120);
                    else Judge(t, a, killer, d, f, 100, $"la morte di {dead.name}");
                    return;
                }
                if (!(Suspect(t, a, killer, f) is { } wrong)) return;
                var e = t.Tell("accusa", 5, tr.cause, t.Say(f, $"{a.name} si è convint{a.O} che {dead.name} l’abbia uccis{dead.O} {wrong.name}. Non è stat{wrong.O} {wrong.Lui}. Lo sa solo chi è stato.", $"{a.name} ha puntato il dito su {wrong.name}, per la morte di {dead.name}. Il dito tremava, ed era quello sbagliato."), a, wrong);
                t.Warm(a, wrong, -7);
                t.Leave(a, Mark.Wrong, wrong, e, 90, 3);
                t.Leave(wrong, Mark.Wrong, a, e, 60, 2);
                if (killer.Is(Trait.Leale) || killer.Is(Trait.Devoto) || f.Chance(0.3)) t.Leave(killer, Mark.Remorse, dead, e);
            }));
            return l;
        }

        /// <summary>Con chi se la prende chi non sa: uno che già gli stava antipatico, mai un parente.</summary>
        private static Person Suspect(Town t, Person a, Person real, Fate f) => f.One(t.Around(a).Where(p => p != real && a.KinOf(p) == Kin.None).Select(p => (Math.Max(0.2, 3 - a.Feels(p)), p)));

        // ---------------------------------------------------------------- soldi, furti, segreti

        private static List<(double, Act)> Debt(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var sum = tr.amount;
            var l = new List<(double, Act)>();
            if (a.money >= sum)
            {
                l.Add((W(a, 6, (Trait.Leale, 3), (Trait.Bugiardo, -3)), () =>
                {
                    t.Pay(a, b, sum);
                    t.Warm(a, b, 2);
                    t.Tell("saldo", 2, tr.cause, t.Say(f, $"{a.name} ha ridato {b.Ad} le sue {sum} monete. {b.name} le ha contate due volte, la seconda per cortesia.", $"{a.name} ha saldato il debito con {b.name}. Si sono stretti la mano un po’ troppo a lungo."), a, b);
                }));
                return l;
            }
            l.Add((W(b, 0.4, (Trait.Generoso, 4), (Trait.Mite, 1.5), (Trait.Avido, -0.4)) + Math.Max(0, b.Feels(a)) * 0.15, () =>
            {
                var d = t.Tell("condono", 4, tr.cause, $"{b.name} ha strappato il foglio del debito di {a.name}. Ha detto che gli serviva la carta.".Replace("gli serviva", b.E("gli serviva", "le serviva")), b, a);
                t.Warm(a, b, 4);
                t.Leave(a, Mark.Thanks, b, d);
            }));
            l.Add((W(b, 1, (Trait.Avido, 3), (Trait.Iracondo, 1.5), (Trait.Generoso, -0.8)), () =>
            {
                var d = t.Tell("minaccia", 4, tr.cause, t.Say(f, $"{b.name} è passat{b.O} da {a.name} a ricordargli il debito. Ha rotto solo una sedia.", $"{b.name} ha detto {a.Ad} che le {sum} monete adesso sono {sum + 8}. {a.name} non sapeva che i debiti crescessero di notte.").Replace("ricordargli", a.E("ricordargli", "ricordarle")), b, a);
                t.Warm(a, b, -4);
                t.Leave(a, Mark.Debt, b, d, 80, sum + 8);
                t.Leave(a, Mark.Wrong, b, d, 60, 2);
            }));
            l.Add((W(b, 0.7, (Trait.Avido, 1.5)), () =>
            {
                var d = t.Tell("pignoramento", 5, tr.cause, t.Say(f, $"{b.name} si è pres{b.O} il letto di {a.name}, per il debito. Lo ha portato via con {a.name} che teneva la porta.", $"{b.name} si è pres{b.O} gli attrezzi di {a.name}, per il debito. {a.name} adesso lavora con le mani di un altro.").Replace("le mani di un altro", "gli attrezzi degli altri"), b, a);
                t.Warm(a, b, -7);
                t.Leave(a, Mark.Wrong, b, d, 100, 4);
                a.desire = Desire.Ricchezza;
            }));
            if (Rich(t, a, f, b) is { } rich)
                l.Add((W(a, 1, (Trait.Bugiardo, 2.5), (Trait.Leale, -0.8), (Trait.Devoto, -0.6)) + (a.cls == "ladro" ? 1.5 : 0), () => Steal(t, a, rich, tr.cause, f, $"Per pagare {b.name}, ")));
            l.Add((W(a, 1, (Trait.Coraggioso, 2.5), (Trait.Pauroso, -0.8)), () =>
            {
                var d = t.Tell("partenza-debito", 3, tr.cause, $"{a.name} deve {sum} monete {b.Ad} e non le ha. Ha chiesto in giro chi parte, e per dove, e se pagano prima.", a);
                t.Leave(a, Mark.Restless, null, d);
                t.Leave(a, Mark.Debt, b, d, 90, sum);
            }));
            l.Add((a.bound ? 0 : W(a, 0.35, (Trait.Pauroso, 1.2), (Trait.Bugiardo, 1)), () =>
            {
                var kin = t.Family(a).FirstOrDefault(p => t.Here(p) && p.Adult && p != b);
                var d = Leaves(t, a, tr.cause, $"{a.name} è sparit{a.O} di notte, con il debito di {sum} monete ancora da pagare. {b.name} ha trovato la porta aperta e la zuppa calda.", b);
                if (kin == null) return;
                t.Leave(kin, Mark.Debt, b, d, 100, sum);
                t.Leave(kin, Mark.Wrong, a, d, 60, 2);
            }));
            return l;
        }

        private static Person Rich(Town t, Person a, Fate f, params Person[] not) =>
            f.One(t.Around(a).Where(p => p.money >= 25 && !not.Contains(p) && a.KinOf(p) == Kin.None).Select(p => (p.money * (a.Feels(p) >= 5 ? 0.1 : 1), p)));

        private static List<(double, Act)> Greed(Town t, Person a, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>();
            if (Rich(t, a, f) is { } rich) l.Add((2, () => Steal(t, a, rich, tr.cause, f, "")));
            return l;
        }

        /// <summary>Ci prova: se riesce il derubato non sa chi è stato, se no lo prendono sul fatto.</summary>
        private static void Steal(Town t, Person a, Person b, int cause, Fate f, string why)
        {
            var thing = t.Say(f, "la cassetta delle monete", "l’anello buono", "due galline e il gallo", "il coltello d’argento", "la botte migliore", "gli stivali nuovi");
            var take = Math.Min(b.money, 15 + f.Range(0, 20));
            string Up(string s) => why.Length > 0 ? why + s : s;
            if (t.Check(f, a, Person.Stat.Destrezza, 10))
            {
                var d = t.Hide("furto", 4, cause, Up($"{a.name} è entrat{a.O} di notte in casa di {b.name} e ha preso {thing}."), a, b);
                t.Pay(b, a, take);
                t.Leave(b, Mark.Robbed, null, d, 80, take, a);
                t.Leave(a, Mark.Guilt, b, d, 90, take);
                if (Anyone(t, a, f, null, b) is { } c && f.Chance(0.4)) t.Leave(c, Mark.Secret, a, d, 80, take, b);
                return;
            }
            var e = t.Tell("colto", 5, cause, Up($"{a.name} ha provato a rubare {thing} {b.Ad}. {b.name} era svegli{b.O}. Anche il cane."), a, b);
            t.Warm(a, b, -6);
            Judge(t, b, a, e, f, take, "un furto");
        }

        private static List<(double, Act)> Guilt(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>
            {
                (W(a, 0.6, (Trait.Leale, 3), (Trait.Devoto, 3), (Trait.Mite, 1), (Trait.Bugiardo, -0.5)), () =>
                {
                    var d = t.Tell("confessione", 5, tr.cause, $"{a.name} ha confessato {b.Ad} di averl{b.O} derubat{b.O}. Ha riportato quasi tutto, e una torta.", a, b);
                    t.Pay(a, b, tr.amount);
                    b.traces.RemoveAll(x => x.mark == Mark.Robbed);
                    if (b.Is(Trait.Vendicativo) || b.Is(Trait.Iracondo) || f.Chance(0.35)) { t.Warm(a, b, -5); t.Leave(b, Mark.Wrong, a, d, 60, 2); }
                    else { t.Warm(a, b, 3); t.Leave(a, Mark.Thanks, b, d); }
                }),
                (W(a, 1, (Trait.Avido, 2.5), (Trait.Bugiardo, 1.5)), () =>
                {
                    if (Rich(t, a, f, b) is { } next) Steal(t, a, next, tr.cause, f, "Visto che la prima volta era andata bene, ");
                }),
                (W(a, 1, (Trait.Allegro, 1.5), (Trait.Orgoglioso, 1.5)), () =>
                {
                    var d = t.Tell("sospetto", 4, tr.cause, $"{a.name} ha offerto da bere a tutti, due sere di fila. {b.name} ha contato i giri, e poi le proprie monete.", a, b);
                    b.traces.RemoveAll(x => x.mark == Mark.Robbed);
                    t.Warm(a, b, -5);
                    t.Leave(b, Mark.Wrong, a, d, 80, 3);
                }),
                (W(a, 0.8, (Trait.Generoso, 2.5)), () =>
                {
                    t.Pay(a, b, tr.amount / 2);
                    t.Hide("riparazione", 3, tr.cause, $"{b.name} ha trovato delle monete sul davanzale. Sono metà di quelle rubate. {a.name} passava di lì per caso, molto in fretta.", a, b);
                })
            };
            return l;
        }

        private static List<(double, Act)> Robbed(Town t, Person a, Trace tr, Fate f)
        {
            var thief = t.Get(tr.other);
            var spite = t.deeds[tr.cause].kind == "dispetto";
            var l = new List<(double, Act)>
            {
                (W(a, 0.8, (Trait.Mite, 1.5), (Trait.Cinico, 1.5)), () => t.Tell("resa", 1, tr.cause, spite ? t.Say(f, $"{a.name} ha ripulito tutto e non ha chiesto a nessuno chi è stato. Ha solo comprato un cane.", $"{a.name} ha deciso che è stato il vento. Un vento con le mani.") : t.Say(f, $"{a.name} ha messo un chiavistello nuovo e ha smesso di pensare al furto. Quasi.", $"{a.name} dice che gli hanno rubato solo cose. Le conta ancora, prima di dormire.".Replace("gli hanno", a.E("gli hanno", "le hanno"))), a))
            };
            if (thief == null || !t.Free(thief)) return l;
            l.Add((3, () =>
            {
                if (t.Check(f, a, Person.Stat.Mente, 13))
                {
                    var d = t.Tell("scoperta", 5, tr.cause, spite
                        ? t.Say(f, $"{a.name} ha seguito le impronte fino alla porta di {thief.name}. Erano fresche, e un po’ soddisfatte.", $"{thief.name} ha chiesto {a.Ad} come andava con quel guaio. {a.name} non ne aveva parlato con nessuno.", $"Un bambino ha visto tutto, e l’ha venduto {a.Ad} per una mela: è stat{thief.O} {thief.name}.")
                        : t.Say(f, $"{a.name} ha visto la sua roba in casa di {thief.name}. {thief.name} ha detto che si somigliano tutte.", $"{a.name} ha seguito le impronte fino alla porta di {thief.name}. Le conosce, quelle scarpe: erano sue."), a, thief);
                    t.Warm(a, thief, -6);
                    t.Leave(a, Mark.Wrong, thief, d, 80, 3);
                    return;
                }
                if (!(Suspect(t, a, thief, f) is { } wrong)) return;
                var e = t.Tell("accusa", 4, tr.cause, spite ? t.Say(f, $"{a.name} ha urlato in faccia {wrong.Ad} per il danno di quella notte. {wrong.name} dormiva. {thief.name} no, e ha detto che certa gente non si vergogna.", $"{a.name} è sicur{a.O} che sia stat{wrong.O} {wrong.name}. {thief.name}, che lo sa meglio di tutti, ha annuito.") : t.Say(f, $"{a.name} ha accusato {wrong.name} del furto, in mezzo alla piazza. {thief.name}, che ha la roba sotto il letto, ha scosso la testa insieme agli altri.", $"{a.name} ha frugato nella borsa di {wrong.name} davanti a tutti. C’erano due cipolle. {thief.name} si è offert{thief.O} di aiutare a cercare."), a, wrong);
                e.cast.Add(thief.id);
                t.Warm(a, wrong, -5);
                t.Leave(wrong, Mark.Wrong, a, e, 80, 3);
                if (wrong.Is(Trait.Pauroso) is false && f.Chance(0.3)) t.Leave(a, Mark.Wrong, wrong, e, 40, 2);
            }));
            return l;
        }

        private static List<(double, Act)> Secret(Town t, Person a, Person c, Trace tr, Fate f)
        {
            var victim = t.Get(tr.other);
            var l = new List<(double, Act)>();
            var origin = t.deeds[tr.cause];
            while (origin.kind != "relazione" && origin.kind != "furto" && origin.cause >= 0) origin = t.deeds[origin.cause];
            var affair = origin.kind == "relazione";
            var what = affair ? $"con chi passa le notti {c.name}" : $"cosa ha rubato {c.name}";
            l.Add((W(a, 0.6, (Trait.Avido, 3), (Trait.Bugiardo, 2.5), (Trait.Leale, -0.5)), () =>
            {
                var sum = 10 + f.Range(0, 15);
                var d = t.Hide("ricatto", 5, tr.cause, $"{a.name} sa {what}, e gliel’ha detto. Il silenzio costa {sum} monete.", a, c);
                t.Warm(a, c, -6);
                if (c.money >= sum) t.Pay(c, a, sum);
                else t.Leave(c, Mark.Debt, a, d, 70, sum);
                if (c.Is(Trait.Vendicativo) || c.Is(Trait.Iracondo) || f.Chance(0.3)) t.Leave(c, Mark.Vengeance, a, d, 90);
                else { t.Leave(c, Mark.Wrong, a, d, 80, 3); t.Leave(a, Mark.Secret, c, d, 80, 0, victim); }
            }));
            l.Add((W(a, 0.8, (Trait.Leale, 1.5), (Trait.Mite, 1.5)) + Math.Max(0, a.Feels(c)) * 0.3, () =>
            {
                var d = t.Hide("silenzio", 3, tr.cause, $"{a.name} ha preso da parte {c.name}: “So tutto. Non lo dico. Ma smetti”.", a, c);
                t.Warm(a, c, 3);
                t.Leave(c, Mark.Thanks, a, d);
            }));
            if (victim != null && t.Free(victim) && victim != a)
                l.Add((W(a, 1, (Trait.Leale, 2), (Trait.Iracondo, 1), (Trait.Pauroso, -0.7)) + Math.Max(0, a.Feels(victim)) * 0.4 - Math.Max(0, a.Feels(c)) * 0.3, () =>
                {
                    var d = t.Tell("rivelazione", 5, tr.cause, $"{a.name} ha detto {victim.Ad} {what}. {victim.name} ha ringraziato, poi ha rotto un piatto.", a, victim, c);
                    victim.traces.RemoveAll(x => x.mark == Mark.Robbed);
                    if (affair) Betrayed(t, victim, c, d, f);
                    else { t.Warm(victim, c, -6); t.Leave(victim, Mark.Wrong, c, d, 80, 3); }
                    if (f.Chance(0.5)) t.Leave(c, Mark.Wrong, a, d, 80, 2);
                }));
            return l;
        }
    }
}
