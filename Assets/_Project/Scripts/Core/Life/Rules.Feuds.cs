using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Torti, scontri, vendette, giustizia, invidie e chi vuole comandare.</summary>
    public static partial class Rules
    {
        private static List<(double, Act)> Wrong(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var hot = tr.amount;
            var l = new List<(double, Act)>
            {
                (W(a, 0.8, (Trait.Mite, 3), (Trait.Devoto, 1), (Trait.Allegro, 1), (Trait.Vendicativo, -0.8)) + Math.Max(0, a.Feels(b)) * 0.3, () =>
                {
                    t.Warm(a, b, 4);
                    t.Tell("perdono", 3, tr.cause, t.Say(f, $"{a.name} ha salutato {b.name} per primo, come se niente fosse. {b.name} non ci ha dormito.".Replace("per primo", a.E("per primo", "per prima")), $"{a.name} e {b.name} si sono trovati alla stessa tavola, e nessuno dei due si è alzato. È andata così.", $"{a.name} ha detto {b.Ad} che è acqua passata. Era fango, ma va bene.", $"{a.name} ha dimenticato perché ce l’aveva con {b.name}. Ci ha pensato tutto il giorno, poi ha lasciato perdere.", $"{b.name} è inciampat{b.O}, e {a.name} l’ha pres{b.O} al volo. Dopo era tardi per odiarsi ancora.").Replace("nessuno dei due si è alzato", a.female && b.female ? "nessuna delle due si è alzata" : "nessuno dei due si è alzato").Replace("si sono trovati", a.female && b.female ? "si sono trovate" : "si sono trovati"), a, b);
                }),
                (W(a, 0.7, (Trait.Iracondo, 3.5), (Trait.Coraggioso, 1.5), (Trait.Orgoglioso, 1), (Trait.Pauroso, -0.6), (Trait.Mite, -0.6)), () =>
                    Brawl(t, a, b, tr.cause, f, false)),
                (W(a, 0.4 + hot * 0.15, (Trait.Vendicativo, 2.5), (Trait.Bugiardo, 1.5), (Trait.Leale, -0.4)), () => Sabotage(t, a, b, tr.cause, f)),
                (W(a, 0.6, (Trait.Bugiardo, 2.5), (Trait.Cinico, 1)), () => Slander(t, a, b, tr.cause, f))
            };
            if (hot >= 2 && t.Chief is { } chief && chief != a && chief != b && t.Free(chief))
                l.Add((W(a, 1, (Trait.Leale, 1.5), (Trait.Pauroso, 0.5)), () =>
                {
                    var d = t.Tell("denuncia", 3, tr.cause, t.Say(f, $"{a.name} è andat{a.O} dal capo a parlare di {b.name}. {chief.name} ha ascoltato tutto, tranne la parte lunga.", $"{a.name} ha denunciato {b.name}. {chief.name} ha chiesto due volte come si scrive.", $"{a.name} vuole giustizia contro {b.name}. {chief.name} ha guardato fuori, in caso passasse da sola."), a, b);
                    Judge(t, a, b, d, f, 10 + hot * 5, "un torto");
                }));
            if (hot >= 3)
                l.Add((W(a, 0, (Trait.Vendicativo, 3), (Trait.Iracondo, 1)), () =>
                {
                    var d = t.Hide("rancore", 4, tr.cause, t.Say(f, $"{a.name} ha smesso di parlare di {b.name}. Chi {a.Lo} conosce si è preoccupato.", $"{a.name} sorride quando sente il nome di {b.name}. Prima urlava, ed era meglio."), a, b);
                    t.Leave(a, Mark.Vengeance, b, d, 120);
                }));
            if (Friend(t, a, f, p => p != b && p.Feels(b) >= 2, 2) is { } c)
                l.Add((1 + (c.Is(Trait.Generoso) || c.Is(Trait.Allegro) || c.Is(Trait.Mite) ? 1.5 : 0), () =>
                {
                    if (t.Check(f, c, Person.Stat.Cuore, 9))
                    {
                        var d = t.Tell("pacieri", 3, tr.cause, t.Say(f, $"{c.name} ha invitato a cena {a.name} e {b.name} senza dirlo a nessuno dei due. Al dolce ridevano.", $"{c.name} ha chiuso {a.name} e {b.name} nella stessa cantina e ha perso la chiave. L’ha ritrovata quando non urlavano più.", $"{c.name} ha detto {a.Ad} che {b.name} era pentit{b.O}, e {b.Ad} la stessa cosa. Non era vero, ma dopo sì.", $"{c.name} ha fatto stringere la mano {a.Ad} e {b.name}. Ha dovuto muoverle {c.Lui}."), c, a, b);
                        t.Warm(a, b, 6);
                        t.Leave(a, Mark.Thanks, c, d);
                    }
                    else
                    {
                        var d = t.Tell("pacieri", 3, tr.cause, t.Say(f, $"{c.name} ha provato a mettere pace tra {a.name} e {b.name}. Adesso ce l’hanno tutti e due con {c.Lui}.", $"{c.name} ha spiegato {a.Ad} le ragioni di {b.name}. {a.name} adesso le conosce, e le odia una per una."), c, a, b);
                        t.Warm(a, c, -3);
                        t.Warm(b, c, -3);
                        t.Leave(b, Mark.Wrong, a, d, 60, 2);
                    }
                }));
            if (t.Family(a).FirstOrDefault(p => t.Free(p) && p.Adult && p != b && p.KinOf(b) == Kin.None && (p.Is(Trait.Iracondo) || p.Is(Trait.Leale) || p.Is(Trait.Vendicativo))) is { } kin)
                l.Add((1.2, () =>
                {
                    var d = t.Tell("famiglia", 4, tr.cause, t.Say(f, $"{kin.name} ha saputo cosa ha fatto {b.name} {a.Ad}. In quella famiglia i conti si fanno insieme.", $"{a.name} non voleva dirlo in casa. L’ha detto il cane, o qualcuno per lui, e adesso anche {kin.name} ce l’ha con {b.name}."), kin, a, b);
                    t.Warm(kin, b, -5);
                    t.Leave(kin, Mark.Wrong, b, d, 80, hot + 1);
                }));
            if (Sides(t, a, b) is { } sides && t.CanBeGreat && Steps(t, tr.cause) >= 5) l.Add((1.5, () => StartFeud(t, a, b, sides, tr.cause, f)));
            return l;
        }

        /// <summary>Si picchiano, o si ammazzano. Chi perde resta ferito; con le armi può morire.</summary>
        private static void Brawl(Town t, Person a, Person b, int cause, Fate f, bool deadly)
        {
            var win = f.D(12) + a.Fight >= f.D(12) + b.Fight;
            var (w, l) = win ? (a, b) : (b, a);
            if (deadly && !l.bound && f.Chance(0.3))
            {
                var d = t.Tell("duello-morte", 10, cause, t.Say(f, $"{a.name} ha sfidato {b.name} dietro al mulino, all’alba. È tornat{w.O} indietro solo {w.name}.", $"{a.name} e {b.name} hanno finito il discorso con le lame. {l.name} è mort{l.O} prima che arrivasse qualcuno a dividerli."), a, b);
                t.Kill(l, d, w);
                AfterKilling(t, w, l, d, f);
                return;
            }
            var e = t.Tell(deadly ? "duello" : "rissa", deadly ? 6 : 4, cause, deadly
                ? $"{a.name} ha sfidato {b.name} con le armi. {w.name} ha vinto, e si è fermat{w.O} un momento prima."
                : t.Say(f, $"{a.name} ha aspettato {b.name} fuori dalla locanda. Si sono rotolati nel fango fino al pozzo. {w.name} ne è uscit{w.O} per prim{w.O}.", $"{a.name} ha chiesto {b.Ad} di ripeterlo. {b.name} l’ha ripetuto. Ha vinto {w.name}, dopo due panche.", $"{a.name} e {b.name} si sono presi a testate. {w.name} ha la testa più dura, e lo racconta come un complimento.", $"Sono volati un secchio, una gallina e {l.name}, in quest’ordine. Aveva cominciato {a.name}, ha finito {w.name}.", $"{a.name} e {b.name} si sono presi a pugni davanti alla locanda. Ha vinto {w.name}. L’oste ha fatto pagare le sedie a tutti e due.", $"{a.name} ha tirato un pugno {b.Ad}. {w.name} è rimast{w.O} in piedi, {l.name} ha perso un dente."), a, b);
            if (a.female && b.female) e.text = e.text.Replace("si sono presi", "si sono prese").Replace("Si sono rotolati", "Si sono rotolate").Replace("tutti e due", "tutte e due");
            t.Warm(a, b, -2);
            Hurt(t, l, e, deadly ? 20 : 8);
            if (l.Is(Trait.Mite) || w.Is(Trait.Leale) && f.Chance(0.5)) t.Warm(a, b, 5);
            else if (f.Chance(0.55)) t.Leave(l, Mark.Wrong, w, e, 70, deadly ? 3 : 2);
            if (deadly || f.Chance(0.25)) t.Leave(w, Mark.Glory, null, e, 40);
        }

        private static void Hurt(Town t, Person p, Deed d, int days)
        {
            p.hurtUntil = t.day + days;
            t.Leave(p, Mark.Wound, null, d, days + 15);
        }

        /// <summary>Uno ha ucciso, e si sa: di solito tocca al capo.</summary>
        private static void AfterKilling(Town t, Person killer, Person dead, Deed d, Fate f)
        {
            if (f.Chance(0.5)) t.Leave(killer, Mark.Remorse, dead, d);
            if (t.Chief is { } c && c != killer && t.Here(c) && t.Family(dead).FirstOrDefault(p => t.Here(p) && p.Adult) is { } kin) Judge(t, kin, killer, d, f, 100, $"la morte di {dead.name}");
        }

        private static void Sabotage(Town t, Person a, Person b, int cause, Fate f)
        {
            var how = t.Say(f, $"ha liberato le bestie di {b.name}", $"ha versato il sale nell’orto di {b.name}", $"ha tagliato la fune del carro di {b.name}", $"ha dato fuoco alla legnaia di {b.name}", $"ha buttato un pesce morto nel pozzo di {b.name}", $"ha segato tre gambe su quattro alle sedie di {b.name}");
            if (t.Check(f, a, Person.Stat.Destrezza, 9))
            {
                var d = t.Hide("dispetto", 4, cause, $"{a.name} {how}. " + t.Say(f, "Di notte, e con molta calma.", "Poi è andat" + a.O + " a dormire, e ha dormito benissimo.", "Ha anche richiuso il cancello."), a, b);
                var lost = 8 + f.Range(0, 12);
                b.money = Math.Max(0, b.money - lost);
                t.Leave(b, Mark.Robbed, null, d, 60, lost, a);
                if (how.Contains("carro") && f.Chance(0.6)) { Hurt(t, b, d, 15); d.text += $" Il carro si è rovesciato con {b.name} sopra."; }
                if (b.money < 5 && Anyone(t, b, f, p => p.money > 40, a) is { } lender) t.Leave(b, Mark.Debt, lender, d, 100, 20);
                return;
            }
            var e = t.Tell("dispetto-scoperto", 4, cause, $"{a.name} {how}. " + t.Say(f, $"{b.name} stava guardando dalla finestra.", "Ci ha lasciato il cappello, con il nome dentro.", $"Poi l’ha raccontato in locanda. {b.name} era al tavolo dietro."), a, b);
            t.Warm(a, b, -5);
            t.Leave(b, Mark.Wrong, a, e, 80, 3);
        }

        private static void Slander(Town t, Person a, Person b, int cause, Fate f)
        {
            var tale = t.Say(f, $"che {b.name} annacqua tutto, anche l’acqua", $"che {b.name} di notte parla con i morti, e che i morti non rispondono", $"che {b.name} ha un’altra famiglia a due giorni di strada", $"che {b.name} conta le monete degli altri", $"che {b.name} ha venduto lo stesso maiale a tre persone", $"che {b.name} piange quando sente le campane", $"che la zuppa di {b.name} la fa il cane");
            var d = t.Tell("maldicenza", 3, cause, $"{a.name} racconta in giro {tale}. " + t.Say(f, "Non è vero, ma suona bene.", "A sera lo sapevano tutti, con due dettagli in più.", "L’ha detto piano, a voce alta."), a, b);
            foreach (var p in t.people.Where(p => t.Here(p) && p != a && p != b && p.With(b.id) != null && p.KinOf(b) == Kin.None).Take(6)) t.Warm(p, b, -1);
            if (f.Chance(0.6)) t.Leave(b, Mark.Wrong, a, d, 70, 2);
            // Una voce così, a volte, la crede proprio chi non dovrebbe.
            var mate = t.people.FirstOrDefault(p => t.Here(p) && p.KinOf(b) == Kin.Spouse);
            if (tale.Contains("famiglia") && mate != null) { t.Warm(mate, b, -5); t.Leave(mate, Mark.Wrong, b, d, 60, 3); d.cast.Add(mate.id); }
        }

        private static List<(double, Act)> Vengeance(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>
            {
                (W(a, 1, (Trait.Coraggioso, 2), (Trait.Orgoglioso, 1.5), (Trait.Leale, 1), (Trait.Pauroso, -1)), () => Brawl(t, a, b, tr.cause, f, true)),
                (W(a, 0.8, (Trait.Mite, 2), (Trait.Devoto, 1.5), (Trait.Pauroso, 1)) + Math.Max(0, a.Feels(b)) * 0.3, () =>
                {
                    var d = t.Tell("rinuncia", 5, tr.cause, t.Say(f, $"{a.name} aveva il coltello in mano e {b.name} di schiena. Ha rimesso via il coltello. {b.name} non lo saprà mai.", $"{a.name} ha aspettato {b.name} sul sentiero per tutta la notte. All’alba {b.name} è passat{b.O}, cantando. {a.name} l’ha lasciat{b.O} passare."), a, b);
                    if (f.Chance(0.4)) t.Leave(a, Mark.Restless, null, d);
                }),
                (W(a, 0.7, (Trait.Vendicativo, 2), (Trait.Bugiardo, 2), (Trait.Leale, -0.6)) + (a.cls == "ladro" || a.cls == "mago" ? 1 : 0), () =>
                {
                    if (!b.bound && f.D(20) + a.Fight >= 13 + b.Fight)
                    {
                        var d = t.Hide("omicidio", 10, tr.cause, t.Say(f, $"{b.name} è stat{b.O} trovat{b.O} nel fosso. Il paese dice che è caduto. {a.name} dice la stessa cosa, ma prima degli altri.".Replace("è caduto", "è cadut" + b.O), $"Nella zuppa di {b.name} c’era qualcosa. L’ha messo {a.name}, e poi ha aiutato a cercare un medico."), a, b);
                        t.Kill(b, d, a, true);
                        if (f.Chance(0.5) || a.Is(Trait.Leale) || a.Is(Trait.Devoto)) t.Leave(a, Mark.Remorse, b, d);
                        return;
                    }
                    var e = t.Tell("agguato", 7, tr.cause, $"{a.name} ha aspettato {b.name} al buio. {b.name} se l’è cavata, e ha visto chi era.", a, b);
                    Hurt(t, b, e, 15);
                    t.Warm(a, b, -8);
                    if (b.Is(Trait.Vendicativo) || b.Is(Trait.Iracondo)) t.Leave(b, Mark.Vengeance, a, e, 100);
                    else Judge(t, b, a, e, f, 60, "un agguato");
                })
            };
            if (b.Is(Trait.Leale) || b.Is(Trait.Mite) || b.Is(Trait.Pauroso))
                l.Add((1.2, () =>
                {
                    var d = t.Tell("scuse", 5, tr.cause, $"{b.name} è andat{b.O} da {a.name} da sol{b.O}, senza armi, a chiedere perdono. Ci ha messo tutta la mattina.", b, a);
                    if (a.Is(Trait.Vendicativo) && f.Chance(0.6)) { t.Leave(a, Mark.Vengeance, b, d, 60); return; }
                    t.Warm(a, b, 8);
                    t.Leave(b, Mark.Thanks, a, d);
                }));
            return l;
        }

        /// <summary>Il capo decide. Se non c'è un capo, o non è in paese, resta il torto. Chi è scontento della sentenza se lo ricorda.</summary>
        private static void Judge(Town t, Person victim, Person guilty, Deed d, Fate f, int sum, string what)
        {
            var c = t.Chief;
            if (c == null || !t.Here(c) || c == guilty || c == victim)
            {
                t.Leave(victim, Mark.Wrong, guilty, d, 90, sum >= 60 ? 4 : 3);
                return;
            }
            var soft = c.Feels(guilty) - c.Feels(victim) + (c.Is(Trait.Avido) && guilty.money > 60 ? 4 : 0) + (c.Is(Trait.Mite) ? 2 : 0) + f.Range(-4, 5);
            if (soft >= 6)
            {
                var e = t.Tell("sentenza", 5, d.id, t.Say(f, $"{c.name} ha giudicato {what} e ha dato ragione {guilty.Ad}. {victim.name} ha guardato i due stringersi la mano come vecchi amici. Lo sono.", $"{c.name} ha ascoltato {victim.name} fino in fondo, poi ha assolto {guilty.name}. La sera i due hanno cenato insieme.", $"Secondo {c.name}, {guilty.name} non ha fatto niente, e {victim.name} dovrebbe ringraziare."), c, guilty, victim);
                t.Warm(victim, c, -6);
                t.Leave(victim, Mark.Wrong, guilty, e, 90, 4);
                if (victim.Is(Trait.Coraggioso) || victim.Is(Trait.Orgoglioso) || victim.desire == Desire.Comando) t.Leave(victim, Mark.Ambition, null, e, 120);
                else t.Leave(victim, Mark.Wrong, c, e, 90, 3);
                return;
            }
            if (sum >= 60 && !guilty.bound)
            {
                var e = t.Tell("bando", 8, d.id, t.Say(f, $"{c.name} ha bandito {guilty.name} per {what}. Gli hanno dato un pane e un’ora di vantaggio.", $"{guilty.name} deve lasciare {t.name}: {what} non si paga in monete. È uscit{guilty.O} dalla porta senza voltarsi.").Replace("Gli hanno dato", guilty.E("Gli hanno dato", "Le hanno dato")), c, guilty, victim);
                t.Go(guilty, e);
                t.Leave(guilty, Mark.Exile, c, e, 999, 0, victim);
                foreach (var p in t.Family(guilty).Where(p => t.Here(p) && p.Adult && p != victim && f.Chance(0.4))) t.Leave(p, Mark.Wrong, c, e, 90, 3);
                return;
            }
            var fine = Math.Max(10, sum);
            var paid = Math.Min(fine, guilty.money);
            var g = t.Tell("sentenza", 4, d.id, $"{c.name} ha giudicato {what}: {guilty.name} deve {fine} monete {victim.Ad}. " + (paid >= fine ? $"{guilty.name} le ha pagate, una per volta, guardandol{victim.O} negli occhi." : $"{guilty.name} non le ha."), c, guilty, victim);
            t.Pay(guilty, victim, paid);
            if (paid < fine) t.Leave(guilty, Mark.Debt, victim, g, 100, fine - paid);
            if (guilty.Is(Trait.Vendicativo) || guilty.Is(Trait.Orgoglioso) || f.Chance(0.25)) t.Leave(guilty, Mark.Wrong, f.Chance(0.5) ? victim : c, g, 80, 2);
        }

        // ---------------------------------------------------------------- invidia, gratitudine, gloria, allievi

        private static List<(double, Act)> Envy(Town t, Person a, Person b, Trace tr, Fate f) => new List<(double, Act)>
        {
            (W(a, 0.6, (Trait.Vendicativo, 2), (Trait.Avido, 1)), () => Sabotage(t, a, b, tr.cause, f)),
            (W(a, 0.8, (Trait.Bugiardo, 2.5)), () => Slander(t, a, b, tr.cause, f)),
            (W(a, 1, (Trait.Orgoglioso, 2), (Trait.Coraggioso, 2)), () =>
            {
                var d = t.Tell("emulazione", 3, tr.cause, t.Say(f, $"{a.name} non sopporta più di sentir parlare di {b.name}. Ha deciso che adesso parleranno di {a.Lui}.", $"{a.name} si allena di nascosto, e sa benissimo contro chi: {b.name}."), a, b);
                t.Leave(a, Mark.Restless, null, d);
            }),
            (W(a, 0.8, (Trait.Leale, 1.5), (Trait.Allegro, 1.5), (Trait.Curioso, 1)), () =>
            {
                var d = t.Tell("allievo", 3, tr.cause, $"{a.name} ha ingoiato l’orgoglio e ha chiesto {b.Ad} di insegnargli. {b.name} ha detto di sì, dopo averl{a.O} fatt{a.O} aspettare.".Replace("insegnargli", a.E("insegnargli", "insegnarle")), a, b);
                t.Warm(a, b, 3);
                t.Leave(a, Mark.Pupil, b, d, 120);
            })
        };

        private static List<(double, Act)> Thanks(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>
            {
                (1.2, () => { t.Warm(a, b, 3); t.Tell("dono", 2, tr.cause, t.Say(f, $"{a.name} ha portato {b.Ad} una crostata. È bruciata, ma l’ha fatta {a.Lui}.", $"{a.name} ha riparato il tetto di {b.name} senza dirglielo. {b.name} l’ha scoperto perché non piove più in cucina.", $"{a.name} ha chiamato {b.name} “amico mio” davanti a tutti. {b.name} si è guardato intorno.", $"{a.name} ha lasciato una gallina {b.Ad}, con un nastro. La gallina non era d’accordo.", $"{a.name} ha intagliato un cucchiaio per {b.name}. Ci somiglia, se uno lo sa.", $"{a.name} ha offerto da bere {b.Ad} e poi ha fatto finta di trovare la moneta per terra.", $"{b.name} ha trovato la strada spalata fino alla porta. {a.name} aveva le mani blu e ha detto che passava.").Replace("amico mio", b.E("amico mio", "amica mia")).Replace("si è guardato", "si è guardat" + b.O), a, b); })
            };
            if (b.Has(Mark.Debt) is { } debt && a.money >= debt.amount && t.Free(t.Get(debt.about)) && debt.about != a.id)
                l.Add((3, () =>
                {
                    var c = t.Get(debt.about);
                    t.Pay(a, c, debt.amount);
                    b.traces.Remove(debt);
                    var d = t.Tell("aiuto", 4, tr.cause, $"{a.name} ha pagato il debito di {b.name} con {c.name}. Ha detto che erano monete che gli pesavano in tasca.".Replace("gli pesavano", a.E("gli pesavano", "le pesavano")), a, b, c);
                    t.Warm(a, b, 5);
                    t.Leave(b, Mark.Thanks, a, d);
                }));
            var foe = t.people.FirstOrDefault(p => t.Free(p) && p != a && (p.Has(Mark.Wrong, b.id) ?? p.Has(Mark.Vengeance, b.id)) != null && a.KinOf(p) == Kin.None);
            if (foe != null)
                l.Add((W(a, 1.5, (Trait.Coraggioso, 2), (Trait.Leale, 2), (Trait.Pauroso, -1)), () =>
                {
                    var d = t.Tell("difesa", 4, tr.cause, t.Say(f, $"{foe.name} cercava {b.name}. Ha trovato {a.name} sulla porta, con le braccia conserte.", $"{foe.name} ha detto due parole su {b.name}. {a.name} si è alzat{a.O} alla prima."), a, b, foe);
                    t.Warm(a, b, 3);
                    t.Warm(a, foe, -5);
                    foe.traces.RemoveAll(x => x.about == b.id && x.mark == Mark.Wrong);
                    t.Leave(foe, Mark.Wrong, a, d, 80, 3);
                }));
            if (Settlers.Suits(a, b) && !a.Taken) l.Add((b.Taken ? 0.4 : 1.4, () => Smitten(t, a, b, tr.cause, f)));
            if (b.level > a.level) l.Add((W(a, 0.6, (Trait.Curioso, 1.5)), () =>
            {
                var d = t.Tell("allievo", 3, tr.cause, t.Say(f, $"{b.name} insegna {a.Ad} quello che sa. Comincia sempre con “guarda, non toccare”.", $"{a.name} si presenta da {b.name} ogni mattina, a imparare. {b.name} ha provato a cambiare casa."), a, b);
                t.Leave(a, Mark.Pupil, b, d, 120);
            }));
            return l;
        }

        private static List<(double, Act)> Glory(Town t, Person a, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>();
            if (Anyone(t, a, f, p => !p.Taken && !a.Taken && Settlers.Suits(p, a)) is { } fan) l.Add((1.5, () => Smitten(t, fan, a, tr.cause, f)));
            if (Anyone(t, a, f, p => p.Is(Trait.Orgoglioso) || p.Is(Trait.Avido) || p.Is(Trait.Vendicativo)) is { } rival)
                l.Add((2, () =>
                {
                    var d = t.Tell("invidia", 3, tr.cause, t.Say(f, $"In paese si parla solo di {a.name}. {rival.name} ha contato quante volte.", $"{rival.name} ha brindato {a.Ad} insieme a tutti. Il bicchiere non l’ha bevuto.", $"{rival.name} dice che quello che ha fatto {a.name} lo sapeva fare anche sua nonna. Sua nonna era un tipo.", $"{rival.name} ha chiesto a cosa serve, poi, quello che ha fatto {a.name}. Non gli ha risposto nessuno.").Replace("Non gli ha", rival.E("Non gli ha", "Non le ha")), rival, a);
                    t.Warm(rival, a, -4);
                    t.Leave(rival, Mark.Envy, a, d, 80);
                }));
            if (Anyone(t, a, f, p => p.level < a.level && p.level < 3) is { } young)
                l.Add((1.2, () =>
                {
                    var d = t.Tell("allievo", 3, tr.cause, t.Say(f, $"{young.name} segue {a.name} dappertutto e cammina come {a.Lui}. {a.name} ha finito per insegnargli qualcosa.", $"{young.name} ha chiesto {a.Ad} come si fa. {a.name} ha detto che non si può spiegare, e poi l’ha spiegato fino a notte.").Replace("insegnargli", young.E("insegnargli", "insegnarle")), young, a);
                    t.Warm(young, a, 4);
                    t.Leave(young, Mark.Pupil, a, d, 120);
                }));
            if (t.Chief is { } c && c != a && t.Free(c))
            {
                l.Add((0.9, () =>
                {
                    var d = t.Tell("timore", 4, tr.cause, t.Say(f, $"{c.name} ha sentito come applaudono {a.name}. Ha chiesto a due guardie di seguirl{a.O}, “per la sua sicurezza”.", $"{c.name} ha invitato {a.name} a cena e ha fatto solo domande. {a.name} ha capito a metà del pollo.", $"{c.name} ha contato quanti salutano {a.name} per strada, e quanti salutano chi comanda."), c, a);
                    t.Warm(c, a, -5);
                    t.Leave(a, Mark.Ambition, null, d, 100);
                }));
                l.Add((W(a, 0.3, (Trait.Orgoglioso, 1.5)) + (a.desire == Desire.Comando ? 3 : 0), () =>
                {
                    var d = t.Tell("ambizione", 4, tr.cause, t.Say(f, $"{a.name} si è sedut{a.O} al posto del capo, in locanda. Per scherzo. Ci è rimast{a.O} tutta la sera.", $"Hanno chiesto un parere {a.Ad}, invece che al capo. {a.name} l’ha dato, e poi ne ha dati altri quattro."), a, c);
                    t.Leave(a, Mark.Ambition, null, d, 120);
                }));
            }
            l.Add((W(a, 0.8, (Trait.Coraggioso, 1.5)), () => { var d = t.Tell("voglia", 2, tr.cause, t.Say(f, $"{a.name} non riesce più a stare fermo. Chiede ai viandanti cosa c’è oltre la collina.", $"{a.name} ha disfatto lo zaino e l’ha rifatto subito, per prova.").Replace("stare fermo", "stare ferm" + a.O), a); t.Leave(a, Mark.Restless, null, d); }));
            return l;
        }

        private static List<(double, Act)> Pupil(Town t, Person a, Person b, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>
            {
                (2, () =>
                {
                    var up = t.Learn(a, a.level * 3);
                    var said = up ? $"{a.name} è più forte di prima (livello {a.level})." : "";
                    var d = t.Tell("lezione", up ? 4 : 2, tr.cause, (t.Say(f, $"{b.name} ha detto {a.Ad}: “Adesso sai fare quello che so fare io”. Non è vero, ma ci hanno creduto tutti e due.", $"{b.name} ha fatto ripetere {a.Ad} la stessa mossa cento volte. Alla centunesima ha guardato altrove, che da {b.Lui} è un applauso.", $"{a.name} ha battuto {b.name}, una volta sola. {b.name} dice che scivolava.") + " " + said).Trim(), b, a);
                    t.Warm(a, b, 3);
                    if (a.level > b.level) t.Leave(b, Mark.Envy, a, d);
                    else t.Leave(a, Mark.Restless, null, d);
                })
            };
            if (a.Is(Trait.Bugiardo) || a.Is(Trait.Avido))
                l.Add((2, () =>
                {
                    var d = t.Tell("tradimento", 5, tr.cause, $"{a.name} ha imparato tutto da {b.name}, poi ha aperto bottega di fronte. Stessi prezzi, meno un soldo.", a, b);
                    if (!a.bound && b.job != "capo del paese") a.job = Settlers.JobFor(b.job, a);
                    t.Warm(a, b, -8);
                    t.Leave(b, Mark.Wrong, a, d, 100, 4);
                }));
            return l;
        }

        // ---------------------------------------------------------------- comandare

        private static List<(double, Act)> Ambition(Town t, Person a, Trace tr, Fate f)
        {
            var c = t.Chief;
            if (c == null || c == a || c.bound || !t.Free(c)) return new List<(double, Act)>();
            var l = new List<(double, Act)>
            {
                (W(a, 1.5, (Trait.Coraggioso, 1), (Trait.Orgoglioso, 1.5), (Trait.Pauroso, -1)) + (a.desire == Desire.Comando ? 2 : 0), () =>
                {
                    double Side(Person x) => t.Living.Where(p => p.Adult && p != a && p != c).Sum(p => p.Feels(x) > 0 ? 1 + p.Feels(x) * 0.15 : 0);
                    var (mine, his) = (Side(a) + a.level + f.D(8), Side(c) + c.level + 4 + f.D(8));
                    if (mine > his)
                    {
                        var d = t.Tell("nuovo-capo", 9, tr.cause, $"{a.name} ha chiesto in piazza chi stava con {a.Lui}. Si sono alzati in tanti, e {c.name} ha contato fino in fondo. Adesso comanda {a.name}.", a, c);
                        Crown(t, a, c);
                        t.Leave(c, Mark.Wrong, a, d, 120, 5);
                        if (c.Is(Trait.Vendicativo) || c.Is(Trait.Iracondo)) t.Leave(c, Mark.Vengeance, a, d, 120);
                        if (Anyone(t, a, f, p => p.Is(Trait.Orgoglioso), c) is { } next) t.Leave(next, Mark.Envy, a, d, 90);
                        t.Leave(a, Mark.Glory, null, d, 50);
                        return;
                    }
                    if (t.CanBeGreat && Haters(t, c).Count >= 5) { StartRevolt(t, a, c, tr.cause, f); return; }
                    var e = t.Tell("sfida-persa", 6, tr.cause, t.Say(f, $"{a.name} ha sfidato {c.name} davanti a tutti. Si è alzato in piedi solo il cane. {c.name} ha riso, poi ha smesso.", $"{a.name} ha chiesto in piazza chi {a.Lo} voleva come capo. Hanno alzato la mano in due, e uno si stava grattando.", $"{a.name} ha fatto un discorso contro {c.name}. Era un bel discorso. Hanno applaudito, e sono andati a casa."), a, c);
                    t.Warm(a, c, -6);
                    if (c.Is(Trait.Generoso) || c.Is(Trait.Mite)) t.Leave(a, Mark.Restless, null, e);
                    else if (f.Chance(0.35))
                    {
                        var g = t.Tell("bando", 7, e.id, $"Il giorno dopo {c.name} ha bandito {a.name} da {t.name}. Motivo ufficiale: rumore.", c, a);
                        t.Go(a, g);
                        t.Leave(a, Mark.Exile, c, g, 999, 0, c);
                    }
                    else t.Leave(a, Mark.Wrong, c, e, 100, 4);
                }),
                (W(a, 0.5, (Trait.Avido, 1), (Trait.Bugiardo, 1.5)), () =>
                {
                    var d = t.Tell("accordo", 4, tr.cause, $"{a.name} voleva il posto di {c.name}. {c.name} gli ha offerto una borsa di monete e un titolo inutile. {a.name} ha accettato tutti e due.".Replace("gli ha offerto", a.E("gli ha offerto", "le ha offerto")), a, c);
                    t.Pay(c, a, 40);
                    t.Warm(a, c, 3);
                    if (Friend(t, a, f, p => p.Is(Trait.Leale) || p.Is(Trait.Iracondo)) is { } fool) t.Leave(fool, Mark.Wrong, a, d, 80, 3);
                })
            };
            if (Friend(t, a, f, p => p != c && (p.Is(Trait.Bugiardo) || p.Feels(c) >= 4), 1) is { } spy)
                l.Add((1.2, () =>
                {
                    var d = t.Tell("spiata", 6, tr.cause, t.Say(f, $"{a.name} ha confidato {spy.Ad} che vuole il posto del capo. {spy.name} l’ha detto {c.Ad} prima di cena.", $"{a.name} cercava alleati contro {c.name} e ha cominciato da {spy.name}. {spy.name} ha ascoltato bene, e ha ripetuto tutto a chi non doveva."), spy, a, c);
                    t.Warm(a, spy, -8);
                    t.Warm(a, c, -5);
                    t.Leave(a, Mark.Wrong, spy, d, 100, 4);
                    t.Leave(c, Mark.Thanks, spy, d);
                    if (c.Is(Trait.Vendicativo) || c.Is(Trait.Bugiardo) || c.Is(Trait.Iracondo)) t.Leave(c, Mark.Vengeance, a, d, 90);
                }));
            return l;
        }

        private static void Crown(Town t, Person a, Person old)
        {
            if (old != null && !old.dead) old.job = "ex capo";
            t.chief = a.id;
            a.job = "capo del paese";
        }
    }
}
