using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una voce dei menu: un titolo, le righe sotto, e se è fatta, in corso o ancora da scoprire.</summary>
    public sealed class JournalEntry
    {
        public enum Mark
        {
            Plain,
            Open,
            Done
        }

        public string Title;
        /// <summary>Di chi è il ritratto, o null.</summary>
        public string Who;
        public Mark State;
        public readonly List<string> Lines = new List<string>();

        public JournalEntry(string title, params string[] lines)
        {
            Title = title;
            Lines.AddRange(lines.Where(l => !string.IsNullOrEmpty(l)).Select(l => char.ToUpper(l[0]) + l.Substring(1)));
        }
    }

    /// <summary>Quello che si legge nei menu della partita: compagnia, patti, missioni e cronaca. Guarda lo stato e non lo cambia.</summary>
    public static class Journal
    {
        private static readonly string[] Alone =
        {
            Steps.Buio, Steps.Risveglio, Steps.Patto, Steps.Soglia, Steps.Scontro, Steps.Rinascita, Steps.Vittoria, Steps.Partenza, Steps.Strada
        };
        private static readonly string[] ToGormash = { Steps.ScontroStrada, Steps.Fuoco, Steps.VersoGormash, Steps.Arrivo };
        private static readonly string[] DagnaTalk = { Steps.Sera, Steps.Sogno, Steps.Colazione, Steps.Pentole };
        private static readonly string[] DagnaHunt = { Steps.VersoBosco, Steps.Bosco, Steps.ScontroBosco, Steps.Capanna, Steps.DalBosco, Steps.Ritorno };
        private static readonly string[] BeastHunt =
        {
            Steps.VersoPascoli, Steps.Pascoli, Steps.Tana, Steps.Attesa, Steps.ScontroPascoli, Steps.Cuccioli, Steps.DaiPascoli, Steps.RitornoPascoli
        };

        private static readonly string[] SmallJobs = { Steps.MattinaLavori, Steps.GiroLavori, Steps.SeraLavori };

        private static readonly string[] Siege =
        {
            Steps.Consiglio, Steps.Ingresso, Steps.ScontroIngresso, Steps.Piazza, Steps.ScontroPiazza, Steps.Salone, Steps.ScontroSalone, Steps.DiNascosto, Steps.Culla, Steps.Saluto, Steps.Ritirata
        };

        /// <summary>Chi viaggia adesso, Fosco per primo.</summary>
        public static List<string> Party(PhaseOneState s)
        {
            var all = new List<string> { Cast.Fosco };
            if (!Alone.Contains(s.step)) all.Add(Cast.Ottavia);
            if (s.WithNello || BeastHunt.Contains(s.step)) all.Add(Cast.Nello);
            return all;
        }

        /// <summary>Quello che sa di sé la Tessitrice.</summary>
        public static string Lord(PhaseOneState s) =>
            $"{(s.pacted.Count > 0 ? "I tuoi warlock" : "Un warlock")}: Fosco, livello {s.level}{string.Concat(Bands.Living(s).Select(p => $"; {Cast.Name(p.who)}, livello {p.level}"))}.\nVerso di te: {s.DevotionText}.\nFili di Gormash: {Conquest.Held(s)} su 5." + (s.deaths > 0 ? $"\nVolte che lo hai rifatto: {s.deaths}." : "") + (s.Has(Conquest.Planted) ? $"\nIl nido di Gormash rende {Nest.PerDay(s)} di Potere al giorno." : "") + (s.villages.Any(v => v.taken) ? $"\nPaesini presi: {s.villages.Count(v => v.taken)} su {s.villages.Count}. I loro nidi ne rendono {s.villages.Count(v => v.taken) * Villages.PerDay}." : "") + (s.siege.taken ? $"\n{PhaseOne.Siege.Kingdom(s)}: il nido sotto al trono ne rende {PhaseOne.Siege.PerDay}." : "");

        public static List<JournalEntry> Company(PhaseOneState s)
        {
            var all = new List<JournalEntry>();
            foreach (var who in Party(s))
            {
                var f = who == Cast.Fosco ? s.Fosco() : who == Cast.Ottavia ? s.Ottavia() : s.Nello();
                var e = new JournalEntry(Cast.Name(who))
                {
                    Who = who
                };
                e.Lines.Add(who == Cast.Fosco ? $"Viandante, il tuo warlock. Livello {s.level}." : (Guild.Find(Cast.Seated(who)) is { } hired ? char.ToUpper(hired.Trade[0]) + hired.Trade.Substring(1) : who == Cast.Ottavia ? "Guerriera" : "Chierico") + (who == Cast.Ottavia ? ". Senza patto: in battaglia decide lei." : ". Senza patto: in battaglia decide lui."));
                e.Lines.Add($"{Rest.Hp(s, who)} / {f.maxHp} punti vita, armatura {f.armor}.");
                e.Lines.Add($"Con {f.weapon}: +{f.toHit} a colpire, {f.DamageText} danni.");
                if (who == Cast.Fosco) e.Lines.Add(s.Count(Items.Potion) switch { 0 => "Le pozioni sono finite.", 1 => "Una pozione nella borsa.", var n => $"{n} pozioni nella borsa." });
                if (who == Cast.Fosco)
                {
                    e.Lines.Add("Verso di te: " + s.DevotionText + ".");
                    e.Lines.AddRange(Bolas.Pockets(s));
                }
                else
                {
                    e.Lines.Add("Con Fosco: " + (who == Cast.Ottavia ? s.BondText : s.NelloText) + ".");
                    e.Lines.AddRange(Partings.About(s, who));
                    e.Lines.AddRange(Classes.About(f));
                }
                e.Lines.Add(Checks.About(Partings.Holder(s, who), s.level));
                if (s.InWorld)
                {
                    e.Lines.Add("In città, oltre a vendere, comprare e cercare missioni: " + string.Join(", ", Habits.Of(s, who, s.day).mine.Select(id => Habits.Find(id).Name.ToLowerInvariant())) + ".");
                    if (s.life.plannedOn == s.day) e.Lines.AddRange(Routine.Lines(s.life, who, Clock.Now(s)));
                }
                all.Add(e);
            }
            if (s.gone.Count > 0) all.Add(new JournalEntry("Chi se n’è andato", Partings.Remembered(s).ToArray()));
            return all;
        }

        public static List<JournalEntry> Pacts(PhaseOneState s)
        {
            var pact = new JournalEntry("Il patto di Fosco", s.DevotionText + $" ({(s.devotion > 0 ? "+" : "")}{s.devotion}, da -10 a +10).",
                s.deaths == 0 ? "Non si è mai disfatto." : s.deaths == 1 ? "Si è disfatto una volta. Lo hai rifatto tu." : $"Si è disfatto {s.deaths} volte. Lo hai sempre rifatto tu.",
                "Nel sogno parlargli è gratis. Spaventarlo costa 1 Potere, mentirgli 2.") { Who = Cast.Fosco };
            var all = new List<JournalEntry> { pact, new JournalEntry("Deflagrazione", "Il colpo che gli hai dato con il patto. Si usa quanto si vuole." + (s.level >= 5 ? " Dal livello 5 sono due con una sola azione." : "")) };
            var branch = Spells.BranchOf(s.branch);
            var gift = Gifts.Find(s.gift);
            if (gift != null) all.Add(new JournalEntry(gift.Name, "Il dono del livello 4.", gift.Text));
            if (branch != null) all.Add(new JournalEntry(branch.Name, "La strada che ha preso al livello 3.", branch.Passive));
            if (s.corruption > 0) pact.Lines.Add("Segni degli ordini: " + Relic.Marks(s).ToLowerInvariant() + ".");
            if (s.spells.Count > 0) pact.Lines.Add($"Cariche per le magie: {Spells.Charges(s.level)} a scontro.");
            foreach (var p in s.spells.Select(Spells.Find).Where(p => p != null)) all.Add(new JournalEntry(p.Name, p.Cost + ".", p.Text));
            all.AddRange(s.pacted.Select(p => new JournalEntry("Il patto di " + Cast.Name(p.who), Rite.About(p).Split('\n').Append("Ha firmato il giorno " + p.signedOn + ".").Concat(p.dead ? new[] { "Nessuno ha risposto alla sua supplica." } : Bands.Report(p)).ToArray()) { Who = p.who }));
            return all;
        }

        /// <summary>Quanti lavori qualunque restano scritti nel diario.</summary>
        private const int Remembered = 8;

        public static List<JournalEntry> Quests(PhaseOneState s)
        {
            var all = new List<JournalEntry>();
            void Add(string title, JournalEntry.Mark mark, params string[] lines) => all.Add(new JournalEntry(title, lines) { State = mark });
            const JournalEntry.Mark open = JournalEntry.Mark.Open, done = JournalEntry.Mark.Done;

            var before = Alone.Contains(s.step) || ToGormash.Contains(s.step);
            Add("Arrivare a Gormash", before ? open : done, before ? "Il primo posto con un tetto è a sud, in fondo alla strada." : "Fosco è entrato in paese. Qualcuno l’ha perfino salutato.");
            if (SmallJobs.Contains(s.step)) Add("I lavoretti", open, "La borsa è vuota: ognuno dei tre ne prende uno.");
            else if (s.step == Steps.SognoFogli) Add("I fogli in bacheca", open, "Al risveglio votano quale prendere: in sogno puoi dire la tua a Fosco.");
            if (s.asked.Length > 0 && s.errand != s.asked && s.askedOn >= s.day - 1 && (s.step == Steps.SeraFilo || s.step == Steps.SognoFogli || s.step == Steps.Bacheca))
                Add(Silk.Title(s.asked), open, "La mattina votano, e ci vanno solo se sono tutti d’accordo. Fosco vota quello che gli hai detto tu.");
            if (s.Has(Relic.Finished))
            {
                Add(Relic.Title, done, Relic.Outcome(s));
                if (s.Has(Conquest.Planted)) Add("Il primo ordine", done, "La culla è in casa del capo. Batte piano, e non dorme mai.");
                else Add("Il primo ordine", open, s.Has(Relic.Ordered) ? "La culla in casa del capo di Gormash. Un ordine si esegue sempre: manca solo il giorno." : "La pietra è tua. Il capo non lo sa, e Fosco nemmeno.");
            }
            if (s.Has(Conquest.Finished)) Add(Conquest.Title, done, Conquest.Outcome(s));
            if (s.Has(Conquest.Finished))
            {
                var met = s.rite.seats.Where(x => x.met).ToList();
                if (s.pacted.Count > 0) Add("Il secondo patto", done, $"{string.Join(" e ", s.pacted.Select(p => Cast.Name(p.who)))}: firma in seta, inchiostro viola.");
                else
                    Add("Il secondo patto", open, new[]
                    {
                        s.rite.phase == Rite.Running ? "Il rito è in corso, e Gormash ricama nel sonno." : s.rite.phase == Rite.Choosing ? "Il rito è finito. Manca il nome sulla lettera: si sceglie nella scheda di Gormash." : s.rite.phase.Length > 0 ? $"La lettera per {Cast.Name(s.rite.chosen)} è partita."
                            : met.Count == 0 ? "Nelle città c’è gente che meriterebbe un filo. La si incontra facendo i lavori della bacheca, e i ragni sanno dove cercare." : "Con un rito, a Gormash, puoi scrivere a uno di loro."
                    }.Concat(met.Select(x => Candidates.Report(s, x))).ToArray());
            }
            foreach (var v in s.villages.Where(v => v.seen || v.taken)) Add(v.name, v.taken ? done : open, Villages.Report(s, v).ToArray());
            if (PhaseOne.Siege.Known(s)) Add("Altamura", s.siege.taken ? done : open, PhaseOne.Siege.Report(s).ToArray());
            foreach (var c in s.crowns.Where(c => c.taken || Crowns.Known(s, c.id))) Add(Crowns.Name(c.id), c.taken ? done : open, Crowns.Report(s, c.id).ToArray());
            if (!s.Has(Conquest.Finished) && Siege.Contains(s.step)) Add(Conquest.Title, open, new[] { Conquest.Task(s) }.Concat(s.threads.Where(t => !s.broken.Contains(t)).Select(Conquest.Effect)).ToArray());
            if (!s.Has(Relic.Finished) && s.errand == Relic.Name) Add(Relic.Title, open, Relic.Task(s));
            foreach (var e in Errands.All)
                if (s.threads.Contains(e.Id)) Add(e.Title, done, ThreadChecks.Told(s, e.Id).Prepend(e.Outcome(s)).ToArray());
                else if (s.errand == e.Id) Add(e.Title, open, e.Sheet);
            foreach (var q in s.quests.Where(q => q.id == s.errand && q.Open || q.done).Reverse().Take(Remembered))
            {
                var story = Story.Of(q);
                if (q.done) Add(story.Title, done, new[] { story.Outcome(s), q.failed ? "" : Keepsakes.Fate(q, story.End(s)) }.Concat(q.checks.Select(Checks.Short)).Where(x => x.Length > 0).ToArray());
                else Add(story.Title, open, story.Sheet);
            }
            if (s.threads.Contains(Beast.PoacherThread)) Add("La bestia dei pascoli", done, ThreadChecks.Told(s, Beast.PoacherThread).Prepend(Beast.Outcome(s)).ToArray());
            else if (s.step == Steps.Mattina || BeastHunt.Contains(s.step)) Add("La bestia dei pascoli", open, "Qualcosa scende di notte tra le pecore del pastore.");
            if (s.threads.Contains(Dagna.MillThread)) Add("La ricerca di Dagna", done, ThreadChecks.Told(s, Dagna.MillThread).Prepend(Dagna.Outcome(s)).ToArray());
            else if (DagnaTalk.Contains(s.step) || DagnaHunt.Contains(s.step))
                Add("La ricerca di Dagna", open, "La figlia del mugnaio non è tornata a casa.", DagnaHunt.Contains(s.step) ? "La cercano nel bosco di Gormash." : "Se andarci, lo decidono loro la mattina.");
            if (!before) Add("I fili di Gormash", s.threads.Count >= 5 || City.Open(s) ? done : open, City.Open(s) ? "Gormash è tua. I fili ormai li tengono loro." : $"{Conquest.Held(s)} su 5 in mano tua." + (s.broken.Count > 0 ? $" Spezzati: {s.broken.Count}." : ""), City.Open(s) ? "" : "Li portano solo certe missioni, e arrivano poco a poco. Con 3 si può pensare a prenderlo.");
            // Prima quello che c'è da fare.
            return all.OrderBy(e => e.State == done).ToList();
        }

        public static List<JournalEntry> Chronicle(PhaseOneState s)
        {
            var all = s.notes.AsEnumerable().Reverse().Select(n => new JournalEntry(null, n)).ToList();
            for (var i = 0; i < s.town.laterScenes.Count; i++)
                if (s.town.laterScenes[i] == (int)SceneStatus.Seen) all.Add(new JournalEntry(null, $"A Gormash hai visto: {TownStories.Later[i].Title}."));
            foreach (var scene in TownStories.Scenes)
            {
                var status = s.town.Status(scene.Id);
                if (status == SceneStatus.Seen) all.Add(new JournalEntry(null, $"A Gormash hai visto: {scene.Title}."));
                else if (status == SceneStatus.Missed) all.Add(new JournalEntry(null, $"A Gormash ti sei perso: {scene.Title}."));
            }
            if (all.Count == 0) all.Add(new JournalEntry(null, "Ancora niente da raccontare."));
            return all;
        }
    }
}
