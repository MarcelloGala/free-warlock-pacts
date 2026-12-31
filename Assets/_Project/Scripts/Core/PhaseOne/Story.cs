using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quello che si vede da fuori. Ogni fatto ha le sue verità possibili, una per <see cref="Story"/>.</summary>
    public enum Fact
    {
        Missing,
        Beast,
        Stolen,
        Haunted,
        /// <summary>Solo tra gli abitanti veri (<see cref="LifeStory"/>): sangue, e debiti.</summary>
        Blood,
        Owed,
        /// <summary>E un pozzo da cui beve qualcun altro.</summary>
        Thirst,
        /// <summary>E una battuta sbagliata.</summary>
        Stage,
        /// <summary>E una statua di troppo.</summary>
        Stone
    }

    /// <summary>
    /// Una verità del generatore: un lavoro come quelli scritti a mano (<see cref="Errand"/>), ma con chi chiede, il luogo, la colpa e i nemici
    /// presi dalla sua <see cref="Quest"/>. Chi la scrive mette le parole di una traccia, un bivio e tre finali; il resto è uguale per tutte.
    /// </summary>
    public abstract partial class Story : Errand
    {
        /// <summary>Un finale: come si suggerisce, cosa costa e cosa lascia.</summary>
        protected sealed class Close
        {
            /// <summary>La frase con cui la patrona lo suggerisce. Se costa Potere è un'imposizione, e riesce sempre.</summary>
            public string Text, Kind = "Con dolcezza", Note;
            public int Cost, Devotion;
            /// <summary>Cosa dicono decidendo, cosa si dice tornando da chi ha pagato, e come si ricorda.</summary>
            public Line[] Vote = Array.Empty<Line>(), Home = Array.Empty<Line>();
            public string Outcome = "";
            /// <summary>Come cambiano i rapporti con Fosco, e quello con chi ha chiesto.</summary>
            public int Bond, Nello, Regard;
            /// <summary>Quanto pagano rispetto al solito, e quanto Potere torna alla patrona.</summary>
            public float Pay = 1;
            public int Power = 1;
            /// <summary>Si risolve sempre a parole; oppure solo se hanno capito la verità dalle tracce, o se la prova va benissimo.</summary>
            public bool Peace, PeaceIfKnown;
            /// <summary>Chi hanno trovato torna in paese con loro; oppure se n'è già andato quando lo scontro finisce.</summary>
            public bool Returns, Leaves;
            /// <summary>L'abilità con cui ci si prova (vedi <see cref="Checks"/>).</summary>
            public Skill Skill;
        }

        /// <summary>Un modo di seguire le tracce.</summary>
        protected sealed class Clue
        {
            public string Text, Note;
            /// <summary>L'abilità con cui ci si prova.</summary>
            public Skill Skill;
            public Line[] Then = Array.Empty<Line>();
        }

        /// <summary>Come sono messi i luoghi: dove si trova chi si cerca, e dove arrivano i nemici.</summary>
        private sealed class Site
        {
            public Arena Arena;
            public Spot Found, Fosco = new Spot(-5, 0.6f), Ottavia = new Spot(-2.6f, 1.2f), Nello = new Spot(-4.4f, 2.7f);
            public Spot[] Foes;
        }

        private static readonly Dictionary<string, Site> Sites = new Dictionary<string, Site>
        {
            ["strada"] = new Site { Arena = Arena.Road, Found = new Spot(1.2f, 0.9f), Foes = new[] { new Spot(4.8f, 0.4f), new Spot(5.4f, -2.6f), new Spot(7.4f, 0.4f), new Spot(8, -3.6f) } },
            ["bosco"] = new Site
            {
                Arena = Arena.Woods, Found = new Spot(5.4f, -3.6f), Fosco = new Spot(-5.2f, 0.4f), Ottavia = new Spot(-3, 0.8f), Nello = new Spot(-4.3f, -0.6f),
                Foes = new[] { new Spot(4, 0.6f), new Spot(5.4f, 3.2f), new Spot(7.6f, 0.2f), new Spot(7.8f, 2.6f) }
            },
            ["pascoli"] = new Site { Arena = Arena.Pastures, Found = new Spot(5.6f, -2.9f), Foes = new[] { new Spot(5.2f, 0.6f), new Spot(6.6f, 2.4f), new Spot(8, -1.4f), new Spot(3.4f, 1.8f) } },
            ["santuario"] = new Site { Arena = Arena.Shrine, Found = new Spot(5.9f, -2.7f), Foes = new[] { new Spot(-0.2f, 3.4f), new Spot(2.6f, 3.6f), new Spot(6.4f, 3.4f), new Spot(4.6f, 4.2f) } }
        };

        /// <summary>Tutte le verità, senza una missione dentro: servono solo a scegliere.</summary>
        public static readonly Story[] All =
        {
            new Runaway(), new Broken(), new Kidnapped(), new Asleep(), new Mother(), new Hungry(), new Tamed(), new Nightmare(),
            new Famine(), new Debtor(), new Fake(), new Grudge(), new Hidden(), new Undead(), new Smugglers(), new SameDream()
        };

        public static Story Of(Quest q)
        {
            var t = (Story)(Array.Find(All, x => x.Truth == q.story) ?? LifeStory.Find(q.story)).MemberwiseClone();
            t.Q = q;
            t.Who = q.lived ? LifeStory.FolkOf(q) : Folk.Find(q.giver);
            return t;
        }

        protected Quest Q { get; private set; }
        /// <summary>Chi chiede aiuto.</summary>
        protected Folk Who { get; private set; }
        /// <summary>Chi chiede, come nome di chi parla.</summary>
        protected string G => Q.giver;

        public abstract string Truth { get; }
        public abstract Fact Fact { get; }
        public abstract string[] Places { get; }
        /// <summary>Con chi se la prende la gente (vedi <see cref="Blamed"/>).</summary>
        public abstract string[] Blames { get; }
        /// <summary>I guai che ha fatto la patrona senza volerlo arrivano solo quando il suo filo è lungo.</summary>
        protected virtual bool HerFault => false;
        public bool Fits(PhaseOneState s) => !HerFault || s.Has(Conquest.Finished);

        /// <summary>Se può capitare a questa persona.</summary>
        public virtual bool Suits(Folk f) => true;

        /// <summary>Quello che si trova scritto sul foglio: la versione di chi paga.</summary>
        protected abstract string Notice { get; }
        /// <summary>Cosa aggiungono sul foglio se passano i giorni.</summary>
        protected abstract string Worse { get; }
        /// <summary>Cosa si dice quando nessuno ci è andato, e ormai è tardi.</summary>
        public abstract string TooLate { get; }

        protected abstract Line[] Traces { get; }
        protected abstract Clue[] Clues { get; }
        protected abstract Line[] Meeting(PhaseOneState s);
        /// <summary>L'ultima battuta prima di decidere.</summary>
        protected abstract Line Question { get; }
        protected abstract Close[] Closes(PhaseOneState s);
        protected abstract Line[] Trouble(PhaseOneState s);
        protected abstract Line[] Afterwards(PhaseOneState s);
        /// <summary>Chi c'è da combattere quando la forza è 1.</summary>
        protected abstract List<Fighter> Foes();
        protected abstract (string opening, string ending) FightWords { get; }

        // ---------------------------------------------------------------- parole

        /// <summary>A chi dà la colpa la gente: «ai goblin».</summary>
        protected string Blamed => Q.blame switch
        {
            "orsa" => "all’orsa che qualcuno ha rimesso in piedi", "goblin" => "ai goblin", "lupi" => "ai lupi", "banditi" => "ai banditi", "stranieri" => "a gente di fuori", "spiriti" => "a uno spirito",
            "morti" => "ai morti, che lì non stanno fermi", _ => "a una strega"
        };
        protected string Up(string text) => char.ToUpper(text[0]) + text.Substring(1);

        private static string PlaceName(string place) => place == "bosco" ? "nel bosco" : place == "pascoli" ? "ai pascoli" : place == "santuario" ? "al santuario vecchio" : "lungo la strada";
        /// <summary>Dov'è, con un luogo vero della mappa se c'è.</summary>
        protected string Where => PlaceName(Q.place) + (Q.towardName.Length > 0 ? $", verso {TheTown(Q.towardName)}" : "");

        /// <summary>Lo stesso posto in testa a una frase, chiuso dalla virgola quando serve.</summary>
        protected string AtWhere => Up(Where) + (Q.towardName.Length > 0 ? "," : "");

        /// <summary>Il nome di un posto della mappa con l'articolo, se il nome comincia con una parola comune: "l’Accampamento del Guado", ma "Urthar".</summary>
        internal static string TheTown(string name)
        {
            var space = name.IndexOf(' ');
            switch (space < 0 ? "" : name.Substring(0, space))
            {
                case "Accampamento": case "Antro": return "l’" + name;
                case "Capanna": case "Locanda": case "Grotta": case "Cripta": case "Tomba": case "Valle": case "Palude": return "la " + name;
                case "Rovine": case "Caverne": case "Cripte": case "Segrete": return "le " + name;
                case "Resti": case "Picchi": return "i " + name;
                case "Bosco": case "Forte": return "il " + name;
                default: return name;
            }
        }

        // Chi è sparito.
        protected string Kin => Who.Kin;
        protected string KinId => Who.KinFem ? "ragazza" : "ragazzo";
        protected string Ko => Who.KinFem ? "a" : "o";
        protected string Klo => Who.KinFem ? "la" : "lo";
        // Cosa è stato rubato.
        protected string Thing => Who.Thing;
        protected string To => Who.ThingFem ? "a" : "o";
        protected string Tlo => Who.ThingFem ? "la" : "lo";

        // ---------------------------------------------------------------- quello che è uguale per tutte

        public sealed override string Id => Q.id;
        public sealed override string Sheet => $"{Notice}{(Q.lived && Keepsakes.IsStake(Q) ? $" In ballo c’è {Keepsakes.NameOf(Q)}." : "")}{(Q.worse > 0 ? " " + Worse : "")}{(Q.big ? " Sotto, più in grande: «Un gruppo solo non basta»." : "")}";
        public sealed override string Giver => Q.giver;
        public sealed override string Door => Who.Door;
        public sealed override string Place => Q.place;
        public sealed override Arena Arena => Here.Arena;
        public sealed override bool ByNight => Q.place == "santuario";
        public override int Heart => Fact == Fact.Missing ? 2 : Fact == Fact.Beast ? 1 : 0;
        public override int Fear => Fact == Fact.Haunted ? 1 : 0;
        public override int Pay => Q.big ? 3 : Math.Min(3, (Fact == Fact.Stolen ? 2 : 1) + (Q.giver == "mercante" || Q.giver == Cast.Trader || Q.giver == "oste" ? 1 : 0) + Q.worse);

        private Site Here => Sites[Q.place];
        public sealed override Spot FoscoAt => Here.Fosco;
        public sealed override Spot OttaviaAt => Here.Ottavia;
        public sealed override Spot NelloAt => Here.Nello;
        public sealed override Spot FoundAt => Here.Found;
        public sealed override (Spot, Spot, Spot) Around => Q.place == "pascoli" ? (new Spot(1.5f, 0.5f), new Spot(-1, 1.6f), new Spot(2.7f, 0.9f)) : base.Around;

        public sealed override (string, string) Words(PhaseOneState s) => FightWords;
        /// <summary>Cosa si legge mentre camminano sulla mappa.</summary>
        public override string OnTheWay(PhaseOneState s) => $"Li ha mandati {Who.The}. Dice che è {Where}.";

        // Seguire le tracce in tre modi, se la prova riesce: piano (li colgono di sorpresa), con attenzione (capiscono la verità), facendo rumore (uno scappa).
        private string Quiet => Id + "-piano";
        private string Truly => Id + "-capito";
        private string Noise => Id + "-rumore";
        protected bool Knows(PhaseOneState s) => s.Has(Truly) || Keepsakes.Carries(s, Items.Insight);
        protected bool Loud(PhaseOneState s) => s.Has(Noise);
        protected bool Crept(PhaseOneState s) => s.Has(Quiet);

        public sealed override List<Line> Approach(PhaseOneState s)
        {
            var traces = Traces;
            var last = traces[traces.Length - 1];
            var ways = Clues.Select((c, i) => new Choice { Text = c.Text, Kind = Odds(s, "Sussurro", c.Skill, false), Note = c.Note, Then = Heard(s, Tracked(i)) }).ToArray();
            return Dialogues.Chain(s, Joint.Arriving(s).Concat(Heard(s, traces.Take(traces.Length - 1).ToArray())).Append(Theirs(new Line(last.Who, last.Text, ways))).ToArray());
        }

        public sealed override List<Line> Decide(PhaseOneState s)
        {
            var choices = new List<Choice> { new Choice { Text = "«Scegli tu, tesoro. Io guardo.»", Kind = "Lascialo scegliere", Devotion = 1, Fact = SaidOwn, Note = $"Per «{Title}» hai lasciato scegliere Fosco", Then = Vote(s) } };
            var closes = Closes(s);
            for (var i = 0; i < closes.Length; i++)
                choices.Add(new Choice { Text = closes[i].Text, Kind = closes[i].Cost > 0 ? closes[i].Kind + " · riesce sempre" : Odds(s, closes[i].Kind, closes[i].Skill, Knows(s)), Cost = closes[i].Cost, Devotion = closes[i].Devotion, Fact = closes[i].Cost > 0 ? Forced(i) : Said(i), Note = closes[i].Note, Then = Vote(s) });
            return Dialogues.Chain(s, Heard(s, Meeting(s)).Append(Theirs(new Line(Question.Who == N && !s.WithNello ? O : Question.Who, Question.Text, choices.ToArray()))).ToArray());
        }

        /// <summary>In un lavoro qualunque decidono loro; se il foglio è appeso a un filo, la patrona può dire la sua.</summary>
        private Line Theirs(Line l) => Q.meets.Length > 0 ? l : l.OnTheirOwn();

        private Line[] Vote(PhaseOneState s)
        {
            var end = End(s);
            if (end < 0) return Array.Empty<Line>();
            var said = Heard(s, new[] { Before(s, end) }.Concat(Closes(s)[end].Vote).Concat(Turned(s)));
            return Ignored(s) ? said.Prepend(new Line(F, "C’è chi mi dice di fare in un altro modo. Oggi no.")).ToArray() : said;
        }

        /// <summary>Cosa dice Fosco prima di decidere, se lo sapeva già; null = niente.</summary>
        protected virtual Line Before(PhaseOneState s, int end) => null;
        /// <summary>Cosa resta in paese, a lavoro finito.</summary>
        protected virtual void Ripple(PhaseOneState s, int end) { }

        /// <summary>Quando Nello non viaggia ancora con loro le sue battute non ci sono.</summary>
        private static Line[] Heard(PhaseOneState s, IEnumerable<Line> lines) => lines.Where(l => l != null && (l.Who != N || s.WithNello)).ToArray();

        protected override void Settled(PhaseOneState s, int end)
        {
            var c = Closes(s)[end];
            s.bond += c.Bond;
            if (s.WithNello) s.nello += c.Nello;
            Turned(s, end);
        }

        private Close Now(PhaseOneState s) => End(s) < 0 ? null : Closes(s)[End(s)];

        public sealed override bool Peaceful(PhaseOneState s) => Now(s) is { } c && (Slipped || !Botched && (c.Peace || c.PeaceIfKnown && (Knows(s) || Turn is { } t && t.Margin >= Checks.Wide)));
        public sealed override bool Returns(PhaseOneState s) => !Failed(s) && (Now(s)?.Returns ?? false);
        public sealed override bool Stays(PhaseOneState s) => !Failed(s) && !(Now(s)?.Leaves ?? false);
        public sealed override string Outcome(PhaseOneState s) => Failed(s) ? Shame : Now(s)?.Outcome ?? "";

        public sealed override Line[] Before(PhaseOneState s) => Heard(s, Q.big ? Trouble(s).Append(new Line("", "E dietro ne spuntano altrettanti. Il foglio lo diceva.")).Append(new Line(O, "Ecco, adesso i numeri tornano.")).ToArray() : Trouble(s));

        public sealed override List<Line> After(PhaseOneState s)
        {
            var l = new List<Line>();
            if (Plea.Spared(s, Lost)) l.AddRange(Plea.Told(s, "lo stesso posto, senza nessuno contro"));
            else if (s.Has(Lost)) l.AddRange(new[] { new Line("", "Fosco torna due giorni dopo, con le gambe nuove. Gli altri hanno tenuto duro senza di lui."), new Line(O, "Se ne sono andati loro. Tu però te ne sei andato prima.") });
            l.AddRange(Failed(s) ? Gone() : Afterwards(s));
            if (!Failed(s)) l.AddRange(Joint.After(s));
            return Dialogues.Chain(s, Heard(s, l));
        }

        protected sealed override IEnumerable<Line> Ending(PhaseOneState s) => Heard(s, Failed(s) ? Emptyhanded() : Now(s).Home);

        /// <summary>Il ritorno: niente filo, ma le monete si contano sul tavolo.</summary>
        public sealed override List<Line> Home(PhaseOneState s)
        {
            var l = Ending(s).ToList();
            var coins = Coins(s);
            l.Add(coins == 0 ? new Line(O, "Niente monete. Lo segno, così lo so di chi è la colpa.")
                : new Line(O, $"{coins} monete a testa. {(Partings.Coins(s) is { Length: > 0 } own ? own : $"Le ho contate due volte, la seconda guardando {Who.The}.")}"));
            if (!Failed(s) && Keepsakes.Told(Q, End(s)) is { } kept) l.Add(kept);
            l.AddRange(Joint.Home(s, Q));
            l.AddRange(Partings.Hint(s));
            l.AddRange(Partings.Returning(s));
            return l;
        }

        /// <summary>Quante monete vengono a testa.</summary>
        public int Coins(PhaseOneState s) => Q.done || Failed(s) ? 0 : Joint.Share(s, Q, (int)Math.Round(Pay * (3 + 2 * s.level) * Now(s).Pay));

        /// <summary>Quanta esperienza vale un lavoro fatto, scontro a parte: poca, perché ne arrivano tanti.</summary>
        public static int Worth(int level) => level <= 1 ? 40 : level == 2 ? 60 : level == 3 ? 80 : level == 4 ? 100 : 120;

        /// <summary>Finito: monete, esperienza e Potere, e in paese se ne ricordano.</summary>
        public sealed override void Finish(PhaseOneState s)
        {
            if (Q.done) return;
            var c = Now(s);
            var coins = Coins(s);
            Q.failed = Failed(s);
            foreach (var who in s.WithNello ? new[] { F, O, N } : new[] { F, O }) s.KitOf(who).coins += coins;
            var more = Joint.Finish(s, Q, coins);
            var worth = Q.big ? (int)(Worth(s.level) * Joint.BigXp) : Worth(s.level);
            if (Q.failed)
            {
                // Si impara anche sbagliando, ma la metà. Il guaio va avanti per conto suo.
                s.Learn(worth / 2);
                Quests.Like(s, Q.town, Q.giver, -1);
            }
            else
            {
                s.power += c.Power + more;
                s.Learn(worth);
                Quests.Like(s, Q.town, Q.giver, c.Regard);
                Villages.Bind(s, Q.town, Q.giver, c.Regard);
                Crowns.Bind(s, Q.town, Q.giver, c.Regard);
                Siege.Learn(s, Q.town, c.Regard);
                Ripple(s, End(s));
                Keepsakes.Settle(s, Q, End(s));
            }
            Q.done = true;
            s.rite.passing = Q.meets;
            s.sinceSilk++;
            Partings.Hinted(s);
            Partings.Back(s);
            if (s.InWorld) s.world.jobs++;
            // Di come ci sono arrivati non importa più a nessuno; di com'è finita sì.
            s.facts.RemoveAll(f => f == Quiet || f == Truly || f == Noise || f == Alarm || f == SaidOwn);
        }

        /// <summary>Quanto Potere rende il finale scelto.</summary>
        public int PowerFor(PhaseOneState s) => Failed(s) ? 0 : Now(s)?.Power ?? 0;

        // ---------------------------------------------------------------- nemici

        public sealed override List<Fighter> Others(PhaseOneState s) => Band((Crept(s) ? 0.85f : s.Has(Alarm) ? 1.1f : 1) * (Turn is { Passed: true } ? Ready : 1), Loud(s));
        /// <summary>Se la prova del bivio è riuscita, quando arrivano i nemici sono già al posto giusto.</summary>
        private const float Ready = 0.9f;

        /// <summary>I nemici al loro posto. Con il rumore giusto uno scappa.</summary>
        private List<Fighter> Band(float vigor, bool oneLess = false)
        {
            var foes = Foes();
            if (Q.big) foes.AddRange(More(foes.Count));
            if (oneLess && foes.Count > 2) foes.RemoveAt(foes.Count - 1);
            var skill = (int)Math.Round(Math.Min(4, Q.force - 1));
            for (var i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                f.hp = f.maxHp = Math.Max(4, (int)Math.Round(f.hp * Q.force * vigor));
                f.toHit += skill;
                f.damageBonus += skill;
                f.MoveTo(i < Here.Foes.Length ? Here.Foes[i] : Arena.Stand(new Spot(Here.Foes[i % Here.Foes.Length].X - 1.9f, Here.Foes[i % Here.Foes.Length].D + 1.6f), foes.Take(i).Select(x => x.At)));
            }
            return foes;
        }

        /// <summary>In un lavoro grosso sono il doppio: gli stessi, con un altro nome.</summary>
        private List<Fighter> More(int count)
        {
            var more = Foes().Take(8 - count).ToList();
            foreach (var f in more) (f.id, f.name) = (f.id + "-bis", f.name + " bis");
            return more;
        }

        /// <summary>I nemici che si aspettano, prima di aver seguito le tracce.</summary>
        internal List<Fighter> Enemies() => Band(1);

        /// <summary>Il pericolo per il gruppo di adesso, come si legge sul foglio.</summary>
        public override Danger.Grade Grade(PhaseOneState s) => Danger.Of(s, Band(1), Joint.Beside(s, Q));

        /// <summary>Quanto devono essere forti i nemici perché il gruppo di adesso lo sia <paramref name="target"/> volte di più.</summary>
        internal float ForceFor(PhaseOneState s, float target)
        {
            float low = 0.2f, high = 6;
            var beside = Joint.Beside(s, Q);
            for (var i = 0; i < 18; i++)
            {
                Q.force = (low + high) / 2;
                if (Danger.Ratio(s, Band(1), false, beside) > target) low = Q.force;
                else high = Q.force;
            }
            return Q.force;
        }

        protected static List<Fighter> Pack(string one = "Lupo", string other = "Lupa") => new List<Fighter> { Bestiary.Wolf("lupo1", one, 12), Bestiary.Wolf("lupo2", other, 12, "lupa"), Bestiary.Wolf("lupo3", one + " magro", 9) };
        protected static List<Fighter> Gang(string one, string other) => new List<Fighter> { Bestiary.Thug("bandito1", one, 16, "sgherro"), Bestiary.Thug("bandito2", other, 16, "sgherro-2"), Bestiary.Archer("arciere1", "Balestriere", 11) };
        protected static List<Fighter> Goblins() => new List<Fighter> { Bestiary.Goblin("goblin1", "Goblin", 12), Bestiary.Goblin("goblin2", "Goblin con la pentola", 12, "goblin-elmo"), Bestiary.Goblin("goblin3", "Goblin piccolo", 9, "goblin-storto"), Bestiary.Wolf("lupo1", "Lupo sellato", 10) };
        protected static List<Fighter> Bones() => new List<Fighter> { Bestiary.Skeleton("scheletro1", "Guardia morta", 13), Bestiary.Skeleton("scheletro2", "Guardia morta da più tempo", 13), Bestiary.Skeleton("scheletro3", "Guardia senza testa", 10) };
    }
}
