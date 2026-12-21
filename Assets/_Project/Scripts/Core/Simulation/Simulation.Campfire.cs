using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Di cosa si parla attorno al fuoco.</summary>
    public enum CampfireTopic
    {
        Lutto,
        Marchio,
        Debito,
        Lite,
        Confidenza,
        Patto,
        Paura
    }

    /// <summary>Cosa può sussurrare il Lord nella testa del suo warlock.</summary>
    public enum WhisperKind
    {
        Silenzio,
        Sostieni,
        Dividi,
        Consola,
        Avvicina,
        OffriPatto,
        Respingi
    }

    public sealed class CampfireLine
    {
        public string HeroId { get; set; }
        public string Text { get; set; }
    }

    public sealed class Whisper
    {
        public WhisperKind Kind { get; set; }
        /// <summary>Le parole del Lord (o l'azione).</summary>
        public string Text { get; set; }
        /// <summary>Cosa cambia, detto in chiaro.</summary>
        public string Effect { get; set; }
    }

    /// <summary>
    /// Un bivacco: il party si ferma, i compagni parlano di quello che è successo davvero,
    /// e il Lord può sussurrare al suo warlock. Le scelte muovono legami, Devozione e Diffidenza.
    /// </summary>
    public sealed class Campfire
    {
        public string Id { get; set; }
        public string PartyId { get; set; }
        public string WarlockId { get; set; }
        /// <summary>Il compagno al centro della scena.</summary>
        public string OtherId { get; set; }
        public CampfireTopic Topic { get; set; }
        public string About { get; set; }
        /// <summary>Cosa ha portato al bivacco: battaglia, missione, sconfitta, viaggio.</summary>
        public string Reason { get; set; }
        public int Day { get; set; }
        public List<CampfireLine> Lines { get; } = new List<CampfireLine>();
        public List<Whisper> Options { get; } = new List<Whisper>();
    }

    public sealed partial class Simulation
    {
        public Campfire OpenCampfire => State.Campfires.FirstOrDefault();

        /// <summary>Chi non risponde in tempo sceglie il silenzio (conta solo fuori da Unity, dove il bivacco ferma il mondo).</summary>
        private void CampfireDay(int day)
        {
            foreach (var old in State.Campfires.Where(c => day - c.Day >= Balance.Current.campfireExpireDays).ToList()) ApplyWhisper(old, WhisperKind.Silenzio);
        }

        /// <summary>
        /// Dopo un momento importante (battaglia dura, missione finita, viaggio lungo) un tuo party può fermarsi
        /// attorno al fuoco. Succede di rado: non due volte di fila e non sempre.
        /// </summary>
        private void TryCampfire(Party p, string reason)
        {
            var b = Balance.Current;
            var player = State.Player;
            if (State.Campfires.Count > 0 || p.OpponentPartyId != null) return;
            if (State.LastCampfireDay > 0 && State.Day - State.LastCampfireDay < b.campfireMinGap) return;
            if (!State.Members(p).Any(h => h.IsWarlock && !h.IsHunter && h.Pact.LordId == player.Id && h.CanFight)) return;
            if (State.Standing(p).Count(h => !h.IsHunter) < 2) return;
            if (!R.Chance(b.campfireChance)) return;
            var fire = BuildCampfire(p);
            if (fire == null) return;
            fire.Reason = reason;
            State.LastCampfireDay = Math.Max(1, State.Day);
            State.Campfires.Add(fire);
            State.CampfiresHeld++;
            p.AddLog("Si accampano per la notte. Il fuoco scoppietta, qualcuno ha voglia di parlare.");
        }

        public static string CampfireIntro(string reason) => reason switch
        {
            "battaglia" => "Dopo la battaglia nessuno ha sonno.",
            "missione" => "La missione è finita. Prima di separarsi, un'ultima sera attorno al fuoco.",
            "sconfitta" => "Sono vivi, ed è già qualcosa. Il fuoco è piccolo, i silenzi lunghi.",
            "viaggio" => "Giorni di strada alle spalle. Finalmente ci si ferma.",
            _ => "Il fuoco scoppietta."
        };

        private Campfire BuildCampfire(Party p)
        {
            var player = State.Player;
            var members = State.Standing(p).Where(h => !h.IsHunter).ToList();
            var w = members.Where(h => h.IsWarlock && !h.IsHunter && h.Pact.LordId == player.Id).OrderBy(h => h.Pact.SignedOnDay).ThenBy(h => h.Id).FirstOrDefault();
            var others = members.Where(h => h != w).ToList();
            if (w == null || others.Count == 0) return null;
            var fire = new Campfire { Id = State.NewId("fuoco"), PartyId = p.Id, WarlockId = w.Id, Day = State.Day };

            // L'argomento: quello che è successo davvero, dal più pesante.
            var grief = members.SelectMany(h => h.Memories.Where(m => State.Day - m.Day <= 6 && m.Text.StartsWith("ha visto morire")).Select(m => (h, m))).FirstOrDefault();
            var marked = w.Pact.Marks.Count > State.TopicsSeen.Count(t => t == "marchio:" + w.Id);
            var debt = others.Select(o => (o, bond: FindBond(w.Id, o.Id))).FirstOrDefault(x => x.bond?.DebtorId != null && !x.bond.DebtSpoken);
            var rival = others.Concat(new[] { w }).SelectMany(a => others.Where(o => o != a).Select(o => (a, o))).Where(x => Affinity(x.a, x.o) <= -4)
                .OrderBy(x => Affinity(x.a, x.o)).FirstOrDefault();
            var candidate = others.Where(o => !o.IsWarlock && o.RenouncedLordId != player.Id && IsCompanionCandidate(player, o) && FreeGrip(player) > 0)
                .OrderByDescending(o => Affinity(w, o)).FirstOrDefault();
            var close = others.Where(o => Affinity(w, o) >= 5 && FindBond(w.Id, o.Id)?.Lovers != true && !HasLover(w) && !HasLover(o))
                .OrderByDescending(o => Affinity(w, o)).FirstOrDefault();

            if (grief.h != null)
            {
                fire.Topic = CampfireTopic.Lutto;
                fire.About = grief.m.Text.Replace("ha visto morire ", "").Replace(", che amava", "");
                fire.OtherId = (grief.h == w ? others[0] : grief.h).Id;
            }
            else if (marked)
            {
                fire.Topic = CampfireTopic.Marchio;
                fire.About = w.Pact.Marks.Last().Name.ToLowerInvariant();
                fire.OtherId = others.OrderByDescending(o => Math.Abs(Affinity(w, o))).ThenBy(o => o.Id).First().Id;
                State.TopicsSeen.Add("marchio:" + w.Id);
            }
            else if (candidate != null)
            {
                fire.Topic = CampfireTopic.Patto;
                fire.OtherId = candidate.Id;
            }
            else if (debt.o != null)
            {
                fire.Topic = CampfireTopic.Debito;
                fire.OtherId = debt.o.Id;
                debt.bond.DebtSpoken = true;
            }
            else if (rival.a != null)
            {
                fire.Topic = CampfireTopic.Lite;
                fire.OtherId = rival.o.Id;
                fire.About = rival.a.Id; // l'altro litigante
            }
            else if (close != null && R.Chance(0.5))
            {
                fire.Topic = CampfireTopic.Confidenza;
                fire.OtherId = close.Id;
            }
            else
            {
                fire.Topic = CampfireTopic.Paura;
                fire.OtherId = R.Pick(others).Id;
                fire.About = w.Memories.LastOrDefault()?.Text;
            }

            WriteLines(fire, w, State.Hero(fire.OtherId), others);
            WriteWhispers(fire, w, State.Hero(fire.OtherId));
            return fire;
        }

        // ------------------------------------------------------------------ battute

        private void Say(Campfire f, Hero h, string text) => f.Lines.Add(new CampfireLine { HeroId = h.Id, Text = text });

        private void WriteLines(Campfire f, Hero w, Hero o, List<Hero> others)
        {
            var lord = State.Lord(w.Pact.LordId);
            var third = others.FirstOrDefault(x => x != o);
            switch (f.Topic)
            {
                case CampfireTopic.Lutto:
                    Say(f, o, R.Pick(new[] { $"Ho ancora la sua voce in testa. {f.About} rideva sempre al momento sbagliato.", $"Qualcuno dovrebbe dire due parole per {f.About}. Io non ci riesco." }));
                    Say(f, w, R.Pick(new[] { $"Se il mio Lord avesse voluto, {f.About} sarebbe qui.", "Non guardatemi così. Non decido io chi si salva." }));
                    if (third != null) Say(f, third, R.Pick(new[] { "Brindiamo con l'acqua, è tutto quello che abbiamo.", "Domani si riparte. È l'unico modo che conosco per non pensarci." }));
                    Say(f, o, R.Pick(new[] { "Dimmi solo una cosa: lui sente quando moriamo? Il tuo padrone, intendo.", "Prometti che se tocca a me, almeno lo chiedi." }));
                    break;
                case CampfireTopic.Marchio:
                    Say(f, o, R.Pick(new[] { $"Quella cosa che hai... {f.About}. Fa male?", $"Non fingere che non si veda. Da quando hai {f.About} dormi con un occhio aperto." }));
                    Say(f, w, MarkLine(w.Attitude));
                    if (third != null) Say(f, third, R.Pick(new[] { "Io dico solo che in battaglia è utile. Il resto non è affar mio.", "Se ti chiede di nuovo qualcosa, magari pensaci due volte prima di dire no." }));
                    Say(f, o, R.Pick(new[] { "Se un giorno vuoi parlarne, io ci sono. Anche se mi fai paura.", "Va bene. Ma la prossima volta che rifiuti, avvisaci prima." }));
                    break;
                case CampfireTopic.Patto:
                    Say(f, o, R.Pick(new[] { "Ti ho visto, sai? Quando le tue mani si accendono. Com'è?", "Io mi rompo la schiena per ogni colpo. Tu schiocchi le dita. Non è giusto." }));
                    Say(f, w, R.Pick(new[] { $"Ha un prezzo. {lord.Name} non regala niente.", "È come avere qualcuno sempre alle spalle. A volte è un conforto, a volte no." }));
                    Say(f, o, R.Pick(new[] { "Pagherei. Davvero. Dimmi solo a chi devo chiedere.", "Se lui mi volesse... diresti una parola per me?" }));
                    if (third != null) Say(f, third, R.Pick(new[] { "Ecco, ci mancava. Due così in compagnia.", "Io non voglio sapere niente. Vado a fare la guardia." }));
                    break;
                case CampfireTopic.Debito:
                {
                    var bond = FindBond(w.Id, o.Id);
                    var (debtor, creditor) = bond.DebtorId == o.Id ? (o, w) : (w, o);
                    Say(f, debtor, R.Pick(new[] { $"{creditor.FirstName}. L'altro giorno... se non c'eri tu, ero carne per i corvi.", $"Non sono bravo con queste cose. Ti devo la vita, {creditor.FirstName}. Ecco, l'ho detto." }));
                    Say(f, creditor, R.Pick(new[] { "Avresti fatto lo stesso. Forse. Diciamo di sì.", "Segnatelo. Un giorno passo a riscuotere." }));
                    if (third != null) Say(f, third, R.Pick(new[] { "Che scena commovente. Qualcuno salvi anche me dalla cena.", "Bene, ora siete pari con il resto del mondo. Dormiamo?" }));
                    break;
                }
                case CampfireTopic.Lite:
                {
                    var a = State.Hero(f.About) ?? w;
                    Say(f, a, R.Pick(new[] { $"Ripetilo, {o.FirstName}. Ripeti quello che hai detto oggi.", $"Ogni volta che {o.FirstName} apre bocca, perdiamo tempo." }));
                    Say(f, o, R.Pick(new[] { "L'ho detto e lo ridico: senza di me sareste già morti.", "Io almeno non scappo quando le cose si mettono male." }));
                    if (a != w) Say(f, w, R.Pick(new[] { "Basta. Tutti e due. Domani ci serve gente con le mani libere, non al collo dell'altro.", "Se volete ammazzarvi, aspettate almeno la fine della missione." }));
                    else if (third != null) Say(f, third, "Io scommetto su chi dei due se ne va per primo.");
                    break;
                }
                case CampfireTopic.Confidenza:
                    Say(f, o, R.Pick(new[] { "Posso chiederti una cosa stupida? Prima del patto, chi eri?", "Non te l'ho mai detto, ma mi piace viaggiare con te. Anche se parli nel sonno." }));
                    Say(f, w, R.Pick(new[] { $"Uno che voleva {w.Ambition}. Lo voglio ancora, credo.", "Nessuno di importante. Ora almeno qualcuno mi ascolta. Due qualcuno, contando te." }));
                    Say(f, o, R.Pick(new[] { "Allora siamo in due a non essere nessuno. Mi va bene.", "Quando sarà tutto finito, se sarà mai finito, offro io da bere." }));
                    break;
                default:
                    Say(f, o, R.Pick(new[] { "Lui ti parla anche adesso? Il tuo Lord, dico.", "A volte mi chiedo se ti fidi più di noi o di quella voce." }));
                    Say(f, w, R.Pick(new[] { "Parla quando vuole. Adesso, per esempio, ascolta.", $"Voglio {w.Ambition}. Lui è la strada più corta." }));
                    if (third != null) Say(f, third, R.Pick(new[] { "Io voglio solo arrivare vivo alla prossima locanda.", "Non parlate di lui di notte. Porta male." }));
                    break;
            }
        }

        // ------------------------------------------------------------------ sussurri

        private void WriteWhispers(Campfire f, Hero w, Hero o)
        {
            var player = State.Player;
            var silence = new Whisper { Kind = WhisperKind.Silenzio, Text = "Resta in silenzio.", Effect = SilenceEffect(w.Attitude) };
            switch (f.Topic)
            {
                case CampfireTopic.Patto:
                {
                    var cost = OfferCost(o, player);
                    f.Options.Add(new Whisper { Kind = WhisperKind.OffriPatto, Text = $"«Portamelo.» Offri il patto a {o.FirstName}.", Effect = $"{o.FirstName} diventa un tuo warlock per {cost} Potere (sconto del legame). Legame +2." });
                    f.Options.Add(new Whisper { Kind = WhisperKind.Respingi, Text = $"«Non è degno di me.»", Effect = $"{w.FirstName}: Devozione +1. Legame con {o.FirstName} -2." });
                    break;
                }
                case CampfireTopic.Lutto:
                case CampfireTopic.Marchio:
                    f.Options.Add(new Whisper { Kind = WhisperKind.Consola, Text = f.Topic == CampfireTopic.Lutto ? "«Il dolore ti rende più forte. Ti rende mio.»" : "«Il marchio è un dono. Portalo con orgoglio.»", Effect = ConsoleEffect(w.Attitude) });
                    f.Options.Add(new Whisper { Kind = WhisperKind.Sostieni, Text = $"«Ascolta {o.FirstName}. Ti vuole bene.»", Effect = $"Legame con {o.FirstName} +2, Stress -1." });
                    break;
                case CampfireTopic.Lite:
                    f.Options.Add(new Whisper { Kind = WhisperKind.Sostieni, Text = $"«Fate pace. Mi servite interi.»", Effect = "Il legame tra i due litiganti +3." });
                    f.Options.Add(new Whisper { Kind = WhisperKind.Dividi, Text = $"«Lascia che {o.FirstName} se ne vada.»", Effect = $"{o.FirstName} rischia di lasciare il party. Dominio +1." });
                    break;
                case CampfireTopic.Confidenza:
                    f.Options.Add(new Whisper { Kind = WhisperKind.Avvicina, Text = $"«Non lasciartelo scappare.»", Effect = $"Possono innamorarsi: legame +3, Stress -2 a entrambi. Se uno muore, l'altro ne soffrirà molto." });
                    f.Options.Add(new Whisper { Kind = WhisperKind.Dividi, Text = $"«{o.FirstName} ti userà e poi ti lascerà.»", Effect = $"Legame con {o.FirstName} -3. Dominio +1." + (w.Attitude == PowerAttitude.Calcolatore || w.Attitude == PowerAttitude.Tormentato ? " Diffidenza +1." : "") });
                    break;
                default:
                    f.Options.Add(new Whisper { Kind = WhisperKind.Sostieni, Text = $"«Fidati di {o.FirstName}.»", Effect = $"Legame con {o.FirstName} +2, Devozione +1." });
                    f.Options.Add(new Whisper { Kind = WhisperKind.Dividi, Text = $"«{o.FirstName} ti userà e poi ti lascerà.»", Effect = $"Legame con {o.FirstName} -3. Dominio +1." + (w.Attitude == PowerAttitude.Calcolatore || w.Attitude == PowerAttitude.Tormentato ? " Diffidenza +1." : "") });
                    break;
            }
            f.Options.Add(silence);
        }

        private bool HasLover(Hero h) => State.Bonds.Any(b => b.Lovers && b.Has(h.Id));

        private string MarkLine(PowerAttitude a) => a switch
        {
            PowerAttitude.Affamato => R.Pick(new[] { "Fa male. Mi piace. Ne voglio ancora.", "È la prova che lui mi guarda. Voi chi vi guarda?" }),
            PowerAttitude.Devoto => R.Pick(new[] { "Me lo sono meritato. Ho detto no al mio Lord.", "È giusto così. La prossima volta obbedisco." }),
            PowerAttitude.Calcolatore => R.Pick(new[] { "È un costo. L'ho messo in conto.", "Diciamo che ora so quanto costa un no." }),
            _ => R.Pick(new[] { "Ogni mattina lo guardo e mi chiedo cosa sto diventando.", "Non toccarlo. Non parlarne. Per favore." }),
        };

        private static string SilenceEffect(PowerAttitude a) =>
            a == PowerAttitude.Devoto || a == PowerAttitude.Affamato ? "Si sente ignorato: Devozione -1." : "Apprezza di essere lasciato in pace: Diffidenza -1.";

        private static string ConsoleEffect(PowerAttitude a) => a switch
        {
            PowerAttitude.Tormentato => "Non è quello che voleva sentire: Diffidenza +2, Stress +1.",
            PowerAttitude.Calcolatore => "Lo prende come un investimento: Stress -2.",
            _ => "Devozione +2, Stress -2.",
        };

        /// <summary>Il Lord sussurra (o tace). option = indice in Options.</summary>
        public string WhisperAt(string campfireId, int option)
        {
            var f = State.Campfires.FirstOrDefault(c => c.Id == campfireId);
            if (f == null) return "Il fuoco è già spento.";
            if (option < 0 || option >= f.Options.Count) return "Scelta non valida.";
            var kind = f.Options[option].Kind;
            if (kind == WhisperKind.OffriPatto)
            {
                var o = State.Hero(f.OtherId);
                var cost = o == null ? 0 : OfferCost(o, State.Player);
                if (o == null || !o.Alive || o.IsWarlock) return "Non è più possibile.";
                if (FreeGrip(State.Player) <= 0) return "La tua Presa è piena.";
                if (State.Player.Power < cost) return $"Servono {cost} Potere.";
            }
            ApplyWhisper(f, kind);
            return null;
        }

        private void ApplyWhisper(Campfire f, WhisperKind kind)
        {
            State.Campfires.Remove(f);
            var w = State.Hero(f.WarlockId);
            var o = State.Hero(f.OtherId);
            var party = State.Party(f.PartyId);
            if (w == null || !w.Alive || w.Pact == null) return;
            var pact = w.Pact;
            string log = null;
            switch (kind)
            {
                case WhisperKind.Silenzio:
                    if (w.Attitude == PowerAttitude.Devoto || w.Attitude == PowerAttitude.Affamato) pact.AddDevotion(-1);
                    else pact.AddDistrust(-1);
                    break;
                case WhisperKind.Sostieni:
                    if (f.Topic == CampfireTopic.Lite)
                    {
                        AddAffinity(State.Hero(f.About) ?? w, o, 3);
                        log = "Alla fine si stringono la mano. Più o meno.";
                    }
                    else
                    {
                        AddAffinity(w, o, 2);
                        if (f.Topic == CampfireTopic.Lutto || f.Topic == CampfireTopic.Marchio) w.AddStress(-1);
                        else pact.AddDevotion(1);
                    }
                    break;
                case WhisperKind.Dividi:
                    pact.AddDominion(1);
                    if (f.Topic == CampfireTopic.Lite)
                    {
                        if (o != null && party != null && !o.IsWarlock && party.MemberIds.Contains(o.Id) && R.Chance(0.6))
                        {
                            party.MemberIds.Remove(o.Id);
                            o.PartyId = null;
                            log = $"All'alba {o.FirstName} non c'è più. Ha preso la sua parte di provviste, e qualcosa in più.";
                            Emit("abbandona", new[] { o, w }, w.RegionId, pact.LordId);
                        }
                        else
                        {
                            AddAffinity(State.Hero(f.About) ?? w, o, -3);
                            log = $"{o?.FirstName} resta, ma non parla più con nessuno.";
                        }
                    }
                    else
                    {
                        AddAffinity(w, o, -3);
                        if (w.Attitude == PowerAttitude.Calcolatore || w.Attitude == PowerAttitude.Tormentato) pact.AddDistrust(1);
                    }
                    break;
                case WhisperKind.Consola:
                    if (w.Attitude == PowerAttitude.Tormentato) { pact.AddDistrust(2); w.AddStress(1); }
                    else if (w.Attitude == PowerAttitude.Calcolatore) w.AddStress(-2);
                    else { pact.AddDevotion(2); w.AddStress(-2); }
                    break;
                case WhisperKind.Avvicina:
                    if (o != null)
                    {
                        var bond = BondOf(w, o);
                        bond.Lovers = true;
                        AddAffinity(w, o, 3);
                        w.AddStress(-2);
                        o.AddStress(-2);
                        log = $"Più tardi, {w.FirstName} e {o.FirstName} restano soli vicino al fuoco.";
                        Emit("amore", new[] { w, o }, w.RegionId, pact.LordId);
                    }
                    break;
                case WhisperKind.OffriPatto:
                    if (o != null && !o.IsWarlock && State.Player.Spend(OfferCost(o, State.Player), "patti"))
                    {
                        AddAffinity(w, o, 2);
                        pact.AddDevotion(1);
                        Bind(o, State.Player);
                        log = $"{o.FirstName} si inginocchia davanti al fuoco. Le fiamme, per un attimo, diventano nere.";
                    }
                    break;
                case WhisperKind.Respingi:
                    pact.AddDevotion(1);
                    AddAffinity(w, o, -2);
                    break;
            }
            if (log != null) party?.AddLog(log);
        }
    }
}
