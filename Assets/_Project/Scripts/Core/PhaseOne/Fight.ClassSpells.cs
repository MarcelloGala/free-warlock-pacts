using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le magie dei compagni: cosa fa ognuna quando parte. Chi le lancia ha già scelto (vedi Fight.AutoClasses.cs).</summary>
    public sealed partial class Fight
    {
        /// <summary>Fin dove arrivano le magie corte: 9 metri.</summary>
        private const float Near = 6;
        private const int Lasting = 3;

        /// <summary>Quello che dura "3 turni": chi se lo mette addosso nel suo turno ne consuma uno subito.</summary>
        private static int Lasts(Fighter a, Fighter b) => a == b ? Lasting + 1 : Lasting;

        private static string NameOf(Act act) => Classes.SpellOf(act)?.Name ?? act.ToString();

        /// <summary>Quanti dadi tira un trucchetto.</summary>
        private static int Dice1(Fighter a) => a.level >= 5 ? 2 : 1;

        /// <summary>Lancia una magia su qualcuno: spende la carica e fa quello che deve. L'azione l'ha già spesa chi chiama.</summary>
        public void CastClass(Fighter a, Fighter b, Act act)
        {
            var spell = Classes.SpellOf(act);
            if (spell != null && !spell.Cantrip) a.charges--;
            // Un aiuto non rompe il Santuario di chi lo dà; un attacco sì.
            if (b.mine != a.mine) Reveal(a);
            switch (act)
            {
                case Act.DardoFuoco:
                    if (Zap(a, b, act, Dice1(a), 10)) Kindle(b);
                    break;
                case Act.RaggioGelo:
                    if (!Zap(a, b, act, Dice1(a), 8) || !b.Alive || b.slowed) break;
                    b.slowed = true;
                    Mark(b, "Rallentato");
                    break;
                case Act.StrettaFolgorante:
                    if (!Zap(a, b, act, Dice1(a), 8) || !b.Alive) break;
                    b.reaction = false;
                    Mark(b, "Niente reazione");
                    break;
                case Act.LuceSplendente:
                    if (!Zap(a, b, act, Dice1(a), 8) || !b.Alive) break;
                    b.hidden = false;
                    Mark(b, "In piena luce");
                    break;
                case Act.DardoTracciante:
                    if (!Zap(a, b, act, 4, 6) || !b.Alive) break;
                    b.lit = true;
                    Mark(b, "Tracciato");
                    break;
                case Act.FiammaSacra:
                    Sear(a, b, act, Dices(Dice1(a), 8), 0, $"Una fiamma scende su {b.name}. Dall’alto, dove non c’è niente.");
                    break;
                case Act.BeffaCrudele:
                    if (!Sear(a, b, act, Dices(Dice1(a), 6), 0, $"{a.name} dice a {b.name} una cosa su sua madre. In rima.") || !b.Alive) break;
                    b.sapped = true;
                    Mark(b, "Offeso");
                    break;
                case Act.IllusioneMinore:
                    if (!Tricked(a, b, act, $"{b.name} si volta verso un rumore che non c’è.")) break;
                    b.reaction = false;
                    Mark(b, "Distratto");
                    break;
                case Act.DardoIncantato:
                    Announce(a, b, act, true, $"Tre dardi escono dalle dita di {a.name}. Non devono nemmeno mirare.");
                    for (var i = 0; i < 3 && !S.over; i++)
                    {
                        // Quelli che avanzano cercano qualcun altro.
                        var to = b.Alive ? b : FoesOf(a).Where(f => a.At.To(f.At) <= BoltRange && !Spared(f)).OrderBy(f => f.hp).FirstOrDefault();
                        if (to == null) break;
                        Hurt(to, Dice.Die(4) + 1);
                    }
                    break;
                case Act.RaggioRovente:
                    for (var i = 0; i < 3 && !S.over && a.Alive; i++)
                    {
                        var to = b.Alive ? b : FoesOf(a).Where(f => a.At.To(f.At) <= BoltRange && !Spared(f)).OrderBy(f => f.hp).FirstOrDefault();
                        if (to == null) break;
                        if (Zap(a, to, act, 2, 6)) Kindle(to);
                    }
                    break;
                case Act.ImmagineSpeculare:
                    a.copies = 3;
                    Announce(a, a, act, true, $"Adesso ci sono quattro {a.name}, e nessuno dei quattro vuole stare davanti.");
                    Mark(a, "3 copie");
                    break;
                case Act.SussurriDissonanti:
                    var hears = Sear(a, b, act, Dices(3, 6), 2, $"{b.name} sente una canzone sola, nella testa, e non ha un finale.");
                    if (hears && b.Alive && !S.over) Bolts(b);
                    break;
                case Act.Risata:
                    if (!Tricked(a, b, act, $"{b.name} capisce la battuta. Cade a terra, e non riesce a smettere.")) break;
                    b.prone = true;
                    Still(b, act, Lasting, SaveDc(a), "Ride");
                    break;
                case Act.Charme:
                    if (!Tricked(a, b, act, $"{b.name} abbassa l’arma. {a.name} ha proprio una bella voce.")) break;
                    b.charmed = true;
                    Mark(b, "Incantato");
                    CheckEnd();
                    break;
                case Act.Suggestione:
                    if (!Tricked(a, b, act, $"«Hai lasciato qualcosa sul fuoco.» {b.name} ci pensa, e va a controllare.")) break;
                    b.fleeing = Lasting;
                    Mark(b, "Se ne va");
                    break;
                case Act.BloccaPersone:
                    if (Tricked(a, b, act, $"{b.name} resta fermo con il piede alzato.")) Still(b, act, Lasting, SaveDc(a), "Immobile");
                    break;
                case Act.Comando:
                    Order(a, b);
                    break;
                case Act.CuraFerite:
                    Mend(a, b, act, Cure(a, 2, 8, FirstCure(a)));
                    break;
                case Act.ParolaGuaritrice:
                    Mend(a, b, act, Cure(a, 2, 4, FirstCure(a)));
                    break;
                case Act.ParolaMassa:
                    Announce(a, a, act, true, $"{a.name} dice una parola sola, e la sentono tutti dove fa male.");
                    var full = FirstCure(a);
                    foreach (var f in S.fighters.Where(f => f.mine == a.mine && (f.Alive || CanRise(f)) && f.hp < f.maxHp && a.At.To(f.At) <= BoltRange).OrderBy(f => f.hp).Take(6).ToList()) Mend(a, f, act, Cure(a, 2, 4, full), true);
                    break;
                case Act.Benedizione:
                    Announce(a, a, act, true, $"{a.name} benedice tutti. Qualcuno, da qualche parte, prende nota.");
                    foreach (var f in Blessable(a).Take(3).ToList())
                    {
                        f.blessed = Lasts(a, f);
                        Mark(f, "Benedizione");
                    }
                    break;
                case Act.Aiuto:
                    Announce(a, a, act, true, $"{a.name} dice due parole di coraggio. Funzionano, e stupiscono tutti.");
                    foreach (var f in Living.Where(f => f.mine == a.mine && a.At.To(f.At) <= Near).OrderBy(f => f.maxHp).Take(3).ToList())
                    {
                        f.maxHp += 5;
                        Heal(f, 5, n => $"{f.name} ha {n} punti vita in più.");
                    }
                    break;
                case Act.ScudoFede:
                    b.faith = Lasts(a, b);
                    Announce(a, b, act, true, $"Una luce sottile si mette davanti a {b.name}.");
                    Mark(b, "+2 Difesa");
                    break;
                case Act.Eroismo:
                    b.hero = Lasts(a, b);
                    b.temp = Math.Max(b.temp, 3);
                    b.scared = 0;
                    Announce(a, b, act, true, $"{b.name} si sente un eroe. Passerà.");
                    Mark(b, "Eroismo");
                    break;
                case Act.Santuario:
                    b.haven = Lasts(a, b);
                    Announce(a, b, act, true, $"Nessuno se la sente più di colpire {b.name}.");
                    Mark(b, "Santuario");
                    break;
                case Act.ArmaSpirituale:
                    a.spirit = Lasting + 1;
                    Announce(a, b, act, true, $"Un’arma di luce si alza da sola accanto a {a.name}.");
                    Spirit(a, b);
                    break;
                case Act.GuardianiSpirituali:
                    a.wards = Lasting + 1;
                    Announce(a, a, act, true, $"Attorno a {a.name} girano delle figure. Una sbadiglia, poi vede i nemici.");
                    Mark(a, "Guardiani");
                    break;
                default: throw new ArgumentException($"{act} non si lancia su qualcuno");
            }
        }

        /// <summary>Una magia dei compagni che prende un pezzo di terreno.</summary>
        public void CastClassAt(Fighter a, Act act, Spot at)
        {
            a.charges--;
            Reveal(a);
            var e = Tell(FightEventKind.Ragnatela, a);
            e.Act = act;
            e.Path = new List<Spot> { at };
            var r = RadiusOf(act);
            switch (act)
            {
                case Act.NubeNebbia:
                case Act.CrescitaSpine:
                case Act.Unto:
                    e.Text = act == Act.NubeNebbia ? "La nebbia sale da terra. Dentro non si vede niente, nemmeno i propri piedi." : act == Act.Unto ? "Il pavimento diventa lucido. È unto, e nessuno vuole sapere di cosa." : "Il terreno si riempie di spine. Da fuori sembra un prato.";
                    S.zones.Add(new Zone { act = act.ToString(), x = at.X, d = at.D, turns = ZoneTurns, mine = a.mine, hard = SaveDc(a) });
                    if (act != Act.Unto) break;
                    foreach (var f in FoesOf(a).Where(f => f.At.To(at) < r && !f.prone).ToList())
                    {
                        if (Holds(f, SaveDc(a), true)) continue;
                        f.prone = true;
                        Mark(f, "Scivola");
                    }
                    break;
                case Act.PallaFuoco:
                    e.Text = "Un puntino di luce arriva piano. Poi arriva tutto il resto.";
                    Blast(a, Living.Where(f => f != a && f.At.To(at) < r), Dices(8, 6));
                    S.zones.RemoveAll(z => z.act == nameof(Act.Unto) && z.At.To(at) < r);
                    S.webs.RemoveAll(w => at.To(new Spot(w.x, w.d)) < r);
                    break;
                case Act.Frantumare:
                    e.Text = $"{a.name} tiene una nota troppo a lungo, e qualcosa si rompe.";
                    Blast(a, Living.Where(f => f != a && f.At.To(at) < r), Dices(3, 8));
                    break;
                case Act.ManiBrucianti:
                    e.Text = $"{a.name} apre le mani, e si pente subito dopo. I nemici prima.";
                    Blast(a, InCone(a, at), Dices(3, 6));
                    break;
                case Act.Luminescenza:
                    e.Text = "Tutto brilla di viola. Chi era nascosto adesso è solo imbarazzato.";
                    foreach (var f in FoesOf(a).Where(f => f.At.To(at) < r).ToList())
                    {
                        var shines = !Holds(f, SaveDc(a), true);
                        if (shines) (f.glow, f.hidden) = (Lasting, false);
                        Mark(f, shines ? "Luminoso" : "Resiste");
                    }
                    break;
                case Act.Sonno:
                case Act.TramaIpnotica:
                    e.Text = act == Act.Sonno ? "Cade una sabbia sottile. Qualcuno sbadiglia, e contagia gli altri." : "Dei colori si annodano nell’aria. È difficile guardare altro.";
                    foreach (var f in FoesOf(a).Where(f => f.At.To(at) < r && !f.Absent).ToList())
                        if (f.bones && act == Act.Sonno || Holds(f, SaveDc(a), true)) Mark(f, "Resiste");
                        else Still(f, act, act == Act.Sonno ? 1 : Lasting, SaveDc(a), act == Act.Sonno ? "Ha sonno" : "Incantato");
                    break;
                default: throw new ArgumentException($"{act} non si lancia a terra");
            }
        }

        // ---------------------------------------------------------------- i pezzi

        /// <summary>Una magia che è un colpo. Vero se va a segno.</summary>
        private bool Zap(Fighter a, Fighter b, Act act, int dice, int faces)
        {
            var hit = Lands(a, b, act, out var critical);
            Spend(a, b);
            var near = NearOnly(act) && (b.asleep > 0 || b.posed || b.Held);
            var damage = Dices(dice * (hit && (critical || near) ? 2 : 1), faces);
            // Trucchetto potente: anche mancando, qualcosa arriva.
            var grazes = !hit && Potent(a, act);
            var name = NameOf(act);
            Announce(a, b, act, hit, hit ? $"{name} prende {b.name}: {damage} danni{(critical ? ", in pieno" : "")}." : grazes ? $"{name} sfiora {b.name}: {damage / 2} danni." : $"{name} manca {b.name}.");
            if (hit) Hurt(b, damage);
            else if (grazes && damage > 1) Hurt(b, damage / 2);
            return hit;
        }

        private static bool Potent(Fighter a, Act act) => Is(a, Classes.Wizard, 3) && Classes.SpellOf(act)?.Cantrip == true;

        /// <summary>Una magia da cui ci si difende resistendo. Vero se non resiste.</summary>
        /// <param name="half">2 = chi resiste prende metà danni; 0 = niente.</param>
        private bool Sear(Fighter a, Fighter b, Act act, int damage, int half, string text)
        {
            var takes = !Holds(b, SaveDc(a));
            Announce(a, b, act, takes, takes ? text : $"{b.name} resiste a {NameOf(act)}.");
            if (takes) Hurt(b, damage);
            else if (half > 0 && damage >= half) Hurt(b, damage / half);
            return takes;
        }

        private bool Tricked(Fighter a, Fighter b, Act act, string text)
        {
            var takes = !Holds(b, SaveDc(a));
            Announce(a, b, act, takes, takes ? text : $"{b.name} non ci casca.");
            return takes;
        }

        private void Blast(Fighter a, IEnumerable<Fighter> all, int damage)
        {
            foreach (var f in all.ToList())
            {
                if (S.over) return;
                Hurt(f, Holds(f, SaveDc(a), true) ? damage / 2 : damage);
            }
        }

        /// <summary>Chi sta davanti, entro 4,5 metri, se le mani puntano verso <paramref name="at"/>. Compagni compresi.</summary>
        private IEnumerable<Fighter> InCone(Fighter a, Spot at)
        {
            var l = Math.Max(0.01f, a.At.To(at));
            return Living.Where(f => f != a && f.At.To(a.At) <= ConeLength && ((f.x - a.x) * (at.X - a.x) + (f.d - a.d) * (at.D - a.d)) / (l * Math.Max(0.01f, f.At.To(a.At))) > 0.8f);
        }

        private const float ConeLength = 3;

        /// <summary>Il fuoco incendia l'olio e le tele che ha sotto i piedi chi è stato colpito.</summary>
        private void Kindle(Fighter b)
        {
            var at = b.At;
            var burns = S.webs.RemoveAll(w => at.To(new Spot(w.x, w.d)) < WebRadius) + S.zones.RemoveAll(z => z.act == nameof(Act.Unto) && z.At.To(at) < z.Radius) + (b.oiled ? 1 : 0);
            b.oiled = false;
            if (burns == 0 || S.over) return;
            Mark(b, "Prende fuoco");
            b.stuck = false;
            Hurt(b, Dice.Die(6));
        }

        /// <summary>Scappa subito, con la strada che ha: chi gli è accanto ne approfitta.</summary>
        private void Bolts(Fighter b)
        {
            if (b.stuck || b.Absent) return;
            var foes = FoesOf(b).Select(f => f.At).ToList();
            var left = S.moveLeft;
            var field = Field(b, b.speed);
            if (foes.Count > 0 && field.PathTo(field.Best((p, _) => foes.Min(f => f.To(p)))) is { } path) Walk(b, path);
            S.moveLeft = left;
        }

        /// <summary>Una parola sola: quale, dipende da chi ha davanti.</summary>
        private void Order(Fighter a, Fighter b)
        {
            var beside = S.fighters.Any(f => f.Alive && f.mine == a.mine && f.At.To(b.At) <= Reach + 0.1f);
            var hurts = S.fighters.Any(f => f.Alive && f.mine == a.mine && f.hp < f.maxHp * 0.4f && f.At.To(b.At) <= Reach + 0.5f);
            var word = hurts ? "Via" : !b.beast && b.damageDie >= 8 && b.unarmed <= 0 ? "Getta" : beside ? "Giù" : "Fermo";
            if (!Tricked(a, b, Act.Comando, $"«{word}!» {b.name} obbedisce prima di chiedersi perché.")) return;
            switch (word)
            {
                case "Via":
                    b.fleeing = 1;
                    Mark(b, "Scappa");
                    return;
                case "Getta":
                    b.unarmed = 2;
                    Mark(b, "Butta l’arma");
                    break;
                case "Giù":
                    b.prone = true;
                    break;
            }
            Still(b, Act.Comando, 1, SaveDc(a), word == "Giù" ? "A terra" : "Obbedisce");
        }

        /// <summary>Una cura: se è a terra lo rimette anche in piedi.</summary>
        /// <param name="quiet">Fa parte di una cura per tutti, già annunciata.</param>
        private void Mend(Fighter a, Fighter b, Act act, int life, bool quiet = false)
        {
            // Discepolo della vita.
            if (Is(a, Classes.Cleric, 3) && Classes.SpellOf(act) is { } s) life += 2 + s.Rank;
            if (!quiet) Announce(a, b, act, true, $"{a.name} dice piano una parola. {b.name} smette di sanguinare.");
            if (!b.Alive) Raise(a, b, life);
            else Heal(b, life, n => $"{b.name}: +{n}.");
        }

        private IEnumerable<Fighter> Blessable(Fighter a) => Living.Where(f => f.mine == a.mine && f.blessed <= 0 && f.id != Brood && a.At.To(f.At) <= Near).OrderByDescending(f => f.pacted).ThenByDescending(f => f.extraBlows);

        /// <summary>Il colpo dell'arma spirituale.</summary>
        private void Spirit(Fighter a, Fighter b)
        {
            var hit = Lands(a, b, Act.ArmaSpirituale, out var critical);
            Spend(a, b);
            var damage = Dices(critical ? 2 : 1, 8) + a.knack;
            Announce(a, b, Act.ArmaSpirituale, hit, hit ? $"L’arma spirituale colpisce {b.name}: {damage} danni." : $"L’arma spirituale manca {b.name}, e torna indietro senza scusarsi.");
            if (hit) Hurt(b, damage);
        }

        /// <summary>I non morti vicini scappano; dal livello 5 bruciano anche.</summary>
        private void Turn(Fighter a)
        {
            Spends(a, Act.ScintillaDivina);
            Announce(a, a, Act.ScacciareNonMorti, true, $"{a.name} alza il simbolo. I morti si ricordano di essere morti.");
            foreach (var b in FoesOf(a).Where(f => f.bones && a.At.To(f.At) <= Near).ToList())
            {
                if (S.over) return;
                if (Holds(b, SaveDc(a)))
                {
                    Mark(b, "Resiste");
                    continue;
                }
                b.fleeing = Lasting;
                Mark(b, "Scappa");
                if (a.level >= 5) Hurt(b, Dices(3, 8));
            }
        }

        /// <summary>La Scintilla divina: cura uno dei suoi, o ferisce un nemico.</summary>
        private void Spark(Fighter a, Fighter b)
        {
            Spends(a, Act.ScintillaDivina);
            var n = Cure(a, 1, 8, b.mine == a.mine && FirstCure(a));
            if (b.mine == a.mine)
            {
                Announce(a, b, Act.ScintillaDivina, true, $"Una scintilla passa da {a.name} a {b.name}.");
                if (b.Alive) Heal(b, n, x => $"{b.name}: +{x}.");
                else Raise(a, b, n);
                return;
            }
            Reveal(a);
            Sear(a, b, Act.ScintillaDivina, n, 2, $"Una scintilla passa da {a.name} a {b.name}, e non è gentile.");
        }
    }
}
