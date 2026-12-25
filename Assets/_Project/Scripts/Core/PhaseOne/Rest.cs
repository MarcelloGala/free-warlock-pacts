using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quanta vita manca a qualcuno del gruppo.</summary>
    [Serializable]
    public sealed class Wound
    {
        public string who = "";
        public int lost;
    }

    /// <summary>
    /// Ferite e riposi. Le ferite restano finché non si riposano, e si riposano solo in un luogo di riposo, mai per strada: due riposi brevi, e il
    /// terzo è lungo. In quello lungo dormono fino al mattino, ed è l'unico momento in cui sognano. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Rest
    {
        /// <summary>Quanti riposi brevi prima di uno lungo, quante ore dura uno breve, e quanta parte della vita rende.</summary>
        public const int Shorts = 2;
        public const float Hours = 1, Healing = 0.25f;
        /// <summary>Se qualcuno ha meno di questa parte della sua vita non comincia nessuno scontro.</summary>
        public const float Fit = 0.5f;

        private static IEnumerable<string> Party(PhaseOneState s) => s.WithNello ? new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello } : new[] { Cast.Fosco, Cast.Ottavia };

        public static int MaxHp(PhaseOneState s, string who) => (who == Cast.Fosco ? s.Fosco() : who == Cast.Ottavia ? s.Ottavia() : s.Nello()).maxHp;

        /// <summary>La vita che ha adesso: nessuno va in giro a zero.</summary>
        public static int Hp(PhaseOneState s, string who) => Left(s, who, MaxHp(s, who));
        private static int Left(PhaseOneState s, string who, int max) => Math.Max(1, max - (s.wounds.Find(w => w.who == who)?.lost ?? 0));

        /// <summary>Possono ancora combattere.</summary>
        public static bool CanFight(PhaseOneState s) => !Needed(s) || Party(s).All(who => Hp(s, who) >= MaxHp(s, who) * Fit);
        /// <summary>Al primo luogo di riposo si fermano, e ci restano finché hanno ferite da curare.</summary>
        public static bool Needed(PhaseOneState s) => s.wounds.Count > 0;
        /// <summary>Il prossimo riposo è quello lungo.</summary>
        public static bool LongIsNext(PhaseOneState s) => s.naps >= Shorts;

        /// <summary>Un membro del gruppo entra in uno scontro con le ferite che ha.</summary>
        internal static void Carry(PhaseOneState s, IEnumerable<Fighter> fighters)
        {
            foreach (var f in fighters)
                if (f.mine && Party(s).Contains(f.id)) f.hp = Left(s, f.id, f.maxHp);
        }

        /// <summary>Lo scontro è finito: quello che hanno perso resta.</summary>
        internal static void Hurt(PhaseOneState s, IEnumerable<Fighter> fighters)
        {
            foreach (var f in fighters)
                if (f.mine && Party(s).Contains(f.id)) Set(s, f.id, Math.Min(f.maxHp - 1, f.maxHp - f.hp));
        }

        /// <summary>Qualcuno riprende un po' di vita, senza passare quella intera. Rende quanta.</summary>
        public static int Heal(PhaseOneState s, string who, int life)
        {
            int max = MaxHp(s, who), before = Hp(s, who), after = Math.Min(max, before + life);
            Set(s, who, max - after);
            return after - before;
        }

        private static void Set(PhaseOneState s, string who, int lost)
        {
            s.wounds.RemoveAll(w => w.who == who);
            if (lost > 0) s.wounds.Add(new Wound { who = who, lost = lost });
        }

        /// <summary>Hanno il corpo intero e i riposi da capo: dopo una notte di sonno, o dopo giorni passati lontano dai guai.</summary>
        public static void Mend(PhaseOneState s)
        {
            s.wounds.Clear();
            s.naps = 0;
        }

        /// <summary>Un corpo nuovo non ha ferite.</summary>
        internal static void Reborn(PhaseOneState s) => Set(s, Cast.Fosco, 0);

        /// <summary>
        /// Si fermano in un luogo di riposo. Rende la tappa che comincia: un riposo, se ne hanno bisogno, oppure subito <paramref name="next"/>.
        /// </summary>
        /// <param name="dream">Il sogno che fanno se il riposo è lungo.</param>
        public static string Stop(PhaseOneState s, string next, string dream = Steps.SognoRiposo)
        {
            if (!Needed(s)) return next;
            (s.afterRest, s.afterDream) = (next, dream);
            return LongIsNext(s) ? Steps.RiposoLungo : Steps.Riposo;
        }

        /// <summary>È passato un riposo breve.</summary>
        public static void Short(PhaseOneState s)
        {
            Clock.Pass(s, Hours);
            s.naps++;
            foreach (var who in Party(s))
            {
                var max = MaxHp(s, who);
                Set(s, who, max - Math.Min(max, Hp(s, who) + (int)Math.Ceiling(max * Healing)));
            }
        }

        /// <summary>Un riposo breve è finito, durante il racconto: se stanno ancora male ne fanno un altro, se no riprendono da dove erano.</summary>
        public static string Again(PhaseOneState s)
        {
            Short(s);
            return Stop(s, s.afterRest, s.afterDream);
        }

        /// <summary>
        /// Il riposo lungo: si addormentano. Rende il sogno che comincia: prima quello del livello, se è pronto, se no quello che toccava.
        /// </summary>
        public static string FallAsleep(PhaseOneState s) => s.Asleep(s.afterDream == Steps.SognoRiposo && s.LevelReady ? s.afterRest : s.afterDream);

        /// <summary>È mattina, dopo un riposo lungo.</summary>
        public static void WakeUp(PhaseOneState s)
        {
            Clock.Sleep(s);
            Mend(s);
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>Come stanno, per la mappa e per il diario.</summary>
        public static List<string> Report(PhaseOneState s)
        {
            var l = Party(s).Select(who => $"{Cast.Name(who)}: {Hp(s, who)} / {MaxHp(s, who)} punti vita.").ToList();
            l.Add(LongIsNext(s) ? "Il prossimo riposo è lungo: dormiranno, e potrai entrare nel sogno di Fosco."
                : Shorts - s.naps == 1 ? "Ancora un riposo breve, poi uno lungo." : $"Ancora {Shorts - s.naps} riposi brevi, poi uno lungo.");
            if (!CanFight(s)) l.Add("Sono ridotti male: evitano gli scontri e cercano un posto dove riposare.");
            return l;
        }

        private const string F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, M = Cast.Tessitrice, Tale = "";

        /// <summary>Le poche parole di un riposo breve, mentre si fasciano. Non ci sono scelte: si guarda.</summary>
        public static List<Line> Talk(PhaseOneState s)
        {
            var worst = Party(s).OrderBy(who => Hp(s, who) / (float)MaxHp(s, who)).First();
            var l = new List<Line>
            {
                new Line(Tale, s.naps == 0 ? "Si siedono prima ancora di chiedere da bere. Le bende finiscono sul tavolo, poi sulle persone."
                    : "Un’altra sosta. Le bende di prima vengono girate dall’altra parte.")
            };
            if (worst == F)
                l.AddRange(new[] { new Line(F, "Non è niente. È solo che è tanto niente, tutto insieme."), new Line(O, "Alza il braccio. L’altro. Quello che hai ancora voglia di alzare.") });
            else if (worst == O)
                l.AddRange(new[] { new Line(O, "Sto bene."), new Line(F, "Stai perdendo sangue nella zuppa."), new Line(O, "Era sciapa.") });
            else
                l.AddRange(new[] { new Line(N, "Curo gli altri tutto il giorno, e poi non so mai da che parte si comincia con me."), new Line(O, "Dal taglio, Nello. Si comincia dal taglio.") });
            l.Add(new Line(s.WithNello && worst != N ? N : O, s.naps + 1 >= Shorts ? "Alla prossima si dorme. Un letto, una notte intera." : "Un’ora. Poi si riparte."));
            return l;
        }

        /// <summary>
        /// Il sogno di un riposo lungo quando non c'è niente da decidere: si parla e basta. Prima si vede come sta, poi si può chiedere degli altri,
        /// consolarlo o spaventarlo.
        /// </summary>
        public static List<Line> Dream(PhaseOneState s)
        {
            var hard = s.bond + s.nello < 0;
            // Dal giorno, e non da come la pensa di te: quello cambia mentre gli parli, e il sogno già raccontato no.
            var opening = new Line(Tale, (s.day % 3) switch
            {
                0 => "Fosco sogna un letto. È dentro un letto vero, e ne sogna un altro, un po’ più largo.",
                1 => "Fosco sogna una stanza senza angoli. Li ha tolti lui, così non ci si può nascondere nessuno.",
                _ => "Fosco sogna le sue bende. Sono bianche, sottili, e continuano fino a un soffitto che non si vede."
            });
            var asked = new Line(F, "Oggi mi hanno ricucito. Tu di queste cose te ne intendi, vero?",
                new Choice
                {
                    Text = "«Dormi, tesoro. Ci penso io a guardare la porta.»", Kind = "Lascialo dormire", Devotion = 1,
                    Then = new[] { new Line(F, "È la cosa più gentile che mi hai detto. Ed è anche quella che mi fa più paura.") }
                },
                new Choice
                {
                    Text = "«Parlami di quelli che ti camminano accanto.»", Kind = "Chiedi",
                    Then = new[]
                    {
                        new Line(F, hard ? "Mi guardano quando credono che non guardi. Io guardo sempre, ormai." : "Ottavia ha diviso il pane in parti uguali. Poi mi ha dato la sua. Non ha detto niente, quindi non lo dico nemmeno io."),
                        new Line(M, hard ? "Allora tienili vicini, piccolo mio. Da vicino si vede meglio." : "Bene. Le cose che ti dispiacerebbe perdere sono fili anche quelle.")
                    }
                },
                new Choice
                {
                    Text = "«Questo corpo te l’ho prestato. Riportamelo intero.»", Kind = "Spaventa", Cost = 1, Devotion = -1, Note = "In sogno gli hai ricordato di chi è il suo corpo",
                    Then = new[] { new Line(Tale, "Fosco si controlla le mani, una alla volta, come chi deve restituire dei piatti."), new Line(F, "Un graffio conta?") }
                });
            return Dialogues.Chain(s, new[] { opening, new Line(M, "Eccoti, piccolo mio. Finalmente dormi."), asked }, new[] { new Line(M, "È quasi mattina, caro. Apri gli occhi piano: ti fa male da quella parte.") });
        }
    }
}
