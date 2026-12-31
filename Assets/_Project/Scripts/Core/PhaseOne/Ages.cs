using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quante volte ha già vinto qualcun altro, chi, e di chi si è già detto che è vicino.</summary>
    [Serializable]
    public sealed class AgeState
    {
        public int count;
        /// <summary>L'ultimo che ha vinto (<see cref="Ages.All"/>), e in che giorno.</summary>
        public string winner = "";
        public int day;
        public List<string> warned = new List<string>();
        /// <summary>Quante volte ha vinto la patrona, e fino a che giorno ha chiesto di aspettare.</summary>
        public int won, later;
    }

    /// <summary>
    /// Come si perde, e come si vince. Dopo Altamura, se un Lord rivale arriva a cinque grandi città la patrona cade: passano cento anni, e si ricomincia nello stesso mondo dal
    /// solo nido di Gormash. Fosco c'è ancora, perché è fatto di fili, ma dimentica metà di quello che sapeva. Se a cinque ci arriva la
    /// patrona i cento anni passano quando vuole lei, e qualcuno si ricorda ancora il suo nome. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Ages
    {
        /// <summary>Quante grandi città ci vogliono, quanti anni passano, e quanto Potere resta.</summary>
        public const int Cities = 5, Years = 100, Left = 5;
        /// <summary>Quanti giorni dopo la caduta di Altamura un rivale che ne ha già quattro può cominciare la quinta.</summary>
        public const int Grace = 30;
        /// <summary>Quanto Potere resta al massimo dopo una vittoria, e dopo quanti giorni lo si chiede di nuovo a chi ha detto di aspettare.</summary>
        public const int Kept = 15, Wait = 30;
        /// <summary>La patrona ha vinto; e ha scelto di lasciar passare gli anni.</summary>
        public const string Us = "tessitrice", Now = "cento-anni-adesso";

        /// <summary>I tre Lord rivali.</summary>
        public const string Hunger = Rivals.Hunger, Ash = Rivals.Ash, Stone = Rivals.Stone;
        public static readonly string[] All = Rivals.All;
        internal static string Capital(string who) => char.ToUpper(Name(who)[0]) + Name(who).Substring(1);

        private const string F = Cast.Fosco, O = Cast.Ottavia, M = Cast.Tessitrice, Tale = "";

        private static List<string> Taken(PhaseOneState s, string who) => who == Hunger ? s.devourer.taken : who == Ash ? s.ashKing.taken : s.warden.taken;
        public static bool Known(PhaseOneState s, string who) => s.Has(who == Hunger ? Devourer.Known : who == Ash ? AshKing.Known : Warden.Known);
        public static string Name(string who) => who == Hunger ? "il Divoratore" : who == Ash ? "il Re di Cenere" : "il Custode Immoto";

        /// <summary>Quante città ha già. Quelle passate alla patrona non contano.</summary>
        public static int Held(PhaseOneState s, string who) => Taken(s, who).Count;

        /// <summary>Finché Altamura non è caduta nessuno può vincere: a quattro si fermano, e aspettano di vedere come va.</summary>
        internal static bool Waits(PhaseOneState s, string who) => Held(s, who) >= Cities - 1 && (!s.siege.taken || s.day < s.siege.day + Grace);

        /// <summary>Chi ha vinto, se qualcuno ha vinto; se no null.</summary>
        public static string Winner(PhaseOneState s) => s.InWorld && s.siege.taken && s.guest.Length == 0 ? All.FirstOrDefault(who => Held(s, who) >= Cities) : null;

        /// <summary>Cinque grandi città sono della patrona. Se nel frattempo ci arriva un rivale, vince lui.</summary>
        public static bool Triumph(PhaseOneState s) => s.InWorld && s.guest.Length == 0 && Crowns.Held(s) >= Cities && Winner(s) == null;

        /// <summary>È finita, e stanotte Fosco lo sogna. Non a metà di un lavoro o di una strada: chi è in viaggio prima arriva.</summary>
        internal static bool Tonight(PhaseOneState s) => s.afterRest == Steps.Mondo && (Winner(s) != null || Triumph(s) && s.day >= s.age.later);

        /// <summary>Quattro città hanno lo stesso guaio, e qualcuno lo nota: è l'unico avviso. Null se non c'è niente da dire.</summary>
        internal static string Rumour(PhaseOneState s)
        {
            if (!s.siege.taken) return null;
            s.age.warned.RemoveAll(w => Held(s, w) < Cities - 1);
            var who = All.FirstOrDefault(w => Held(s, w) == Cities - 1 && !s.age.warned.Contains(w));
            if (who == null) return null;
            s.age.warned.Add(who);
            return who switch
            {
                Hunger => "un mercante ha contato le città che mangiano lo stesso pane. Sono quattro. Ha detto che ne manca una, e poi non ha saputo spiegare a cosa.",
                Ash => "quattro città hanno un re nuovo, e i quattro re non si conoscono. Però firmano tutti con la stessa mano. Sul tavolo c’è una quinta corona.",
                _ => "i carrettieri hanno cancellato quattro città dal giro: chi ci entra resta. Sulla mappa ne hanno segnata una quinta, a matita."
            } + (Known(s, who) ? $" Fosco ha detto un nome, {Name(who)}, e nessuno gli ha chiesto di ripeterlo." : "");
        }

        /// <summary>L'ultimo sogno prima dei cento anni.</summary>
        public static List<Line> Dream(PhaseOneState s)
        {
            if (Triumph(s)) return Glory(s);
            var who = Winner(s) ?? Hunger;
            var opening = new List<Line>
            {
                new Line(Tale, who switch
                {
                    Hunger => "Fosco sogna una tavola lunga cinque città. Mangiano tutti, e nessuno alza la testa.",
                    Ash => "Fosco sogna un teatro. In prima fila ci sono cinque re con la stessa corona, e applaudono prima della fine.",
                    _ => "Fosco sogna cinque piazze piene di gente. Non si muove nessuno. Anche i piccioni sono fermi, a mezz’aria."
                }),
                new Line(M, "Resta qui, piccolo mio. Fuori è appena finita."),
                new Line(F, Known(s, who) ? $"È stato lui. {Capital(who)}." : "Chi è stato?"),
                new Line(M, Known(s, who) ? "Cinque città. Io ne avevo una, e le stavo ancora cambiando le tende." : "Un parente. Non ci parliamo."),
                new Line(Tale, "I fili si spezzano uno alla volta, dal più lontano. Altamura fa un rumore piccolo. L’ultimo è quello di Gormash, e tiene."),
                new Line(F, $"{Cast.Name(O)} mi aspetta per colazione. Quanto devo dormire?",
                    new Choice { Text = "«Cento anni, caro. Ti tengo la mano io.»", Kind = "Digli la verità", Devotion = 1, Then = new[] { new Line(F, "Quale mano?"), new Line(Tale, "Fosco le conta. Sono più di quante ricordava, e sono tutte gentili.") } },
                    new Choice { Text = "«Cinque minuti, tesoro.»", Kind = "Menti", Devotion = -1, Then = new[] { new Line(F, "Cinque minuti. Va bene."), new Line(Tale, "Si gira dall’altra parte. È l’ultima volta che si fida di un numero.") } },
                    new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(F, "Ho capito. Metto via gli stivali.") } })
            };
            return Dialogues.Chain(s, opening.ToArray(), new[]
            {
                new Line(Tale, "Passano cento anni. Fosco li passa nel bozzolo, sotto Gormash, e ne sente uno su tre."),
                new Line(Tale, "Fuori muore chi doveva morire, e nasce chi ne porta il nome."),
                new Line(M, "Buongiorno, piccolo mio. È rimasto un nido solo. Il resto lo abbiamo già fatto una volta.")
            });
        }

        /// <summary>Il sogno di chi ha vinto. Se nessuno decide si aspetta: cento anni non si fanno passare per sbaglio.</summary>
        private static List<Line> Glory(PhaseOneState s)
        {
            var opening = new[]
            {
                new Line(Tale, "Fosco sogna cinque troni in cerchio. Sono tutti occupati, e da ognuno sale un filo. In alto si toccano."),
                new Line(M, "Cinque, piccolo mio. Adesso è tutta una tela sola."), new Line(F, "Abbiamo vinto?"), new Line(M, "Ho vinto. Tu hai portato le borse. Molto bene, devo dire."),
                new Line(F, "E adesso?"), new Line(M, "Adesso le uova hanno bisogno di silenzio. Cento anni, più o meno. Fuori se ne dimenticheranno quasi tutti."),
                new Line(F, $"{Cast.Name(O)} non li ha, cento anni.",
                    new Choice { Text = "«Allora è ora di dormire, caro. Chiudi gli occhi.»", Kind = $"Passano {Years} anni", Fact = Now, Then = new[] { new Line(F, "Posso salutarla?"), new Line(M, "L’hai già fatto. Stasera, quando le hai passato il pane.") } },
                    new Choice { Text = "«Ancora un po’. Mi piace guardarvi.»", Kind = $"Tra {Wait} giorni te lo chiede di nuovo", Devotion = 1, Then = new[] { new Line(F, "Allora domani colazione."), new Line(M, "Domani colazione.") } },
                    new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(F, "Va bene. Mi giro dall’altra parte.") } })
            };
            return Dialogues.Chain(s, opening, s.Has(Now)
                ? new[]
                {
                    new Line(Tale, "Passano cento anni. I cinque sovrani muoiono contenti, e nessuno dei loro nipoti sa più a chi obbediva."),
                    new Line(M, "Buongiorno, piccolo mio. Il mondo si è scordato di noi. Quasi tutto."), new Line(F, "Quasi?"), new Line(M, "In cinque città, la sera, qualcuno lascia ancora una finestra aperta.")
                }
                : new[] { new Line(Tale, "I cinque fili restano tesi. Fuori è ancora la stessa notte.") });
        }

        /// <summary>Il sogno è finito: passano i cento anni, o la patrona ha chiesto di aspettare.</summary>
        public static void Wake(PhaseOneState s, WorldMap map)
        {
            if (Winner(s) != null || s.Has(Now))
            {
                Pass(s, map);
                return;
            }
            Rest.WakeUp(s);
            s.age.later = s.day + Wait;
        }

        /// <summary>
        /// Passano i cento anni. I giorni della partita vanno avanti di uno solo: tutto quello che conta i giorni resta buono, e il paese è già quello di dopo.
        /// </summary>
        public static void Pass(PhaseOneState s, WorldMap map)
        {
            var who = Winner(s) ?? (Triumph(s) ? Us : null);
            if (who == null) return;
            var mine = who == Us;
            var old = mine ? s.crowns.Where(c => c.taken).Select(c => c.id).ToList() : new List<string>();
            s.facts.Remove(Now);
            Rest.WakeUp(s);
            (s.age.winner, s.age.day) = (who, s.day);
            if (mine) s.age.won++;
            else s.age.count++;
            s.age.later = 0;
            s.age.warned.Clear();
            s.notes.Add(mine ? "Cinque grandi città sono state tue. Sono passati cento anni, e quasi nessuno se lo ricorda" : $"{(Known(s, who) ? Capital(who) : "Qualcuno")} ha preso la quinta città. Sono passati cento anni, e Fosco li ha dormiti");
            Forget(s);

            // Un nido solo, quello di Gormash. Il regno, i paesini, i soldati e le opere sono nei libri di storia, scritti male.
            s.power = Math.Min(s.power, mine ? Kept : Left);
            s.nestDay = s.day;
            s.city = new CityState();
            s.villages.Clear();
            s.army.Clear();
            s.siege = new SiegeState();
            s.crowns.Clear();
            s.brood = new BroodState();
            s.rite = new RiteState();
            s.joint = new JointState();
            // Gli eroi hanno smesso di cercarlo quando sono morti di vecchiaia, e chi doveva una paga anche.
            s.hunt = new HuntState();
            s.upkeep = new UpkeepState { day = s.day };
            s.facts.RemoveAll(Siege.All.Select(x => x.Fact).Concat(Siege.Passed).Contains);
            s.follow = "";
            // Dove ha regnato la patrona qualcuno se lo ricorda, senza sapere cosa: è un filo in meno da trovare.
            foreach (var id in old) s.crowns.Add(new CrownState { id = id, threads = { Crowns.Memory } });
            if (mine) s.Remember(Siege.All[0].Fact);
            Pacts(s);

            // I lavori appesi non li ha più letti nessuno.
            s.errand = s.asked = s.boardTown = "";
            s.boardDay = 0;
            s.quests.Clear();
            s.regards.Clear();
            s.plots.Clear();
            s.sleepers.Clear();
            s.postponed.Clear();
            s.world = new WorldState { at = WorldTrip.Home, visited = s.world.visited, speed = s.world.speed, looked = s.world.looked, trips = s.world.trips, ambushes = s.world.ambushes };
            s.life = new TownLife();

            // Chi ha vinto si è seduto, e i regni di chi si siede durano poco: gli resta la prima città. Poi ricominciano tutti insieme.
            var seat = mine ? null : Taken(s, who)[0];
            (s.devourer, s.ashKing, s.warden) = (new DevourerState(), new AshKingState(), new WardenState());
            if (seat != null) Taken(s, who).Add(seat);
            s.truces.Clear();
            s.clash = new ClashState();

            Partings.Heirs(s);
            Residents.Later(s, map);
            WorldTrip.Restart(s, map);
        }

        /// <summary>Fosco dimentica metà dei livelli, arrotondando in suo favore: la strada che ha preso resta, le magie più nuove no.</summary>
        private static void Forget(PhaseOneState s)
        {
            if (s.level < 5) return;
            var branch = Spells.BranchOf(s.branch);
            s.gift = "";
            var kept = Spells.Choices(branch).Select(c => c.Act).OrderByDescending(a => s.spells.Contains(a.ToString())).Take(Spells.Chosen).ToArray();
            Spells.Specialize(s, s.branch, kept);
            s.never.RemoveAll(x => !s.spells.Contains(x));
            s.strongOnly.RemoveAll(x => !s.spells.Contains(x));
            s.Unlearn(3);
        }

        /// <summary>Un patto vale finché vive chi l'ha firmato: per questo la razza conta già il giorno della firma.</summary>
        private static void Pacts(PhaseOneState s)
        {
            foreach (var p in s.pacted.ToList())
            {
                var c = Candidates.Find(p.who);
                if (p.dead || c == null || !Settlers.Outlives(c.Race, c.Age, Years))
                {
                    if (!p.dead) s.notes.Add($"{Cast.True(p.who)} non c’è più da un pezzo. Il patto l’hanno trovato in un cassetto, e nessuno sapeva leggerlo");
                    s.pacted.Remove(p);
                    continue;
                }
                p.level = Math.Max(1, (p.level + 1) / 2);
                (p.lied, p.findsOut) = (false, 0);
                // Il gruppo di prima è morto di vecchiaia: ne cerca uno nuovo alla gilda.
                p.band = new BandState();
                s.notes.Add($"{Cast.True(p.who)} ha {c.Age + Years} anni, e dice di averne sessanta. Il patto è ancora valido");
            }
        }

        /// <summary>Quello che resta scritto, per il diario; null se non è mai successo.</summary>
        public static JournalEntry News(PhaseOneState s)
        {
            var (lost, won) = (s.age.count, s.age.won);
            if (lost + won == 0) return Triumph(s) ? new JournalEntry("Cinque grandi città", "Hai vinto.", "Quando vuoi puoi lasciar passare cento anni. Te lo chiede un sogno, ogni tanto.") : null;
            var l = new List<string>();
            if (won > 0) l.Add(won == 1 ? "Una volta hai vinto tu." : $"Hai vinto {won} volte.");
            if (lost > 0) l.Add(lost == 1 ? "Una volta ha vinto un altro." : $"Ha vinto un altro {lost} volte.");
            l.Add($"Sono passati {(lost + won == 1 ? "cento" : ((lost + won) * Years).ToString())} anni.");
            if (s.age.winner != Us && s.age.winner.Length > 0 && Known(s, s.age.winner)) l.Add($"L’ultima volta è stato {Name(s.age.winner)}.");
            l.Add("Chi arriva prima a cinque grandi città, vince. Vale per tutti.");
            return new JournalEntry("Cento anni", l.ToArray());
        }
    }
}
