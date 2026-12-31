using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Un fatto: cosa è successo, a chi, e da quale altro fatto viene.</summary>
    [Serializable]
    public sealed class Deed
    {
        public int id, day;
        public string kind, text;
        public List<int> cast = new List<int>();
        /// <summary>Il fatto che l'ha provocato; -1 = è nato da solo.</summary>
        public int cause = -1;
        /// <summary>Quanto conta, da 1 (chiacchiere) a 10 (un morto).</summary>
        public int weight;
        /// <summary>In paese non lo sa nessuno, tranne chi c'era.</summary>
        public bool hidden;
    }

    /// <summary>Qualcosa là fuori che fa male al paese finché qualcuno non se ne occupa.</summary>
    [Serializable]
    public sealed class Threat
    {
        public string the;
        public bool many;
        /// <summary>Per che livello è fatta: la media degli avventurieri che ci sono da queste parti.</summary>
        public int level;
        public int power, since, struck, deed;
        /// <summary>Chi li guida, se è uno che il paese ha cacciato. -1 = nessuno.</summary>
        public int leader = -1;
        public string V(string one, string more, string her = null) => many ? more : her != null && the.StartsWith("la ") ? her : one;
    }

    /// <summary>Un gruppo partito dal paese.</summary>
    [Serializable]
    public sealed class Trip
    {
        public List<int> who = new List<int>();
        public int back, deed, power;
        /// <summary>Va contro la minaccia; se no è un viaggio qualunque verso <see cref="goal"/>.</summary>
        public bool hunt;
        public string goal;
    }

    /// <summary>Un gruppo di avventurieri che gira il mondo per conto suo, senza nessun patrono. Passa, aiuta, riparte, e a volte torna.</summary>
    [Serializable]
    public sealed class Band
    {
        public string name;
        public List<int> who = new List<int>();
        /// <summary>È in paese; il giorno in cui riparte, o quello in cui torna.</summary>
        public bool here;
        public int until, deed;
    }

    /// <summary>Un evento enorme: due parti, un fatto da cui è cominciato, e il giorno del prossimo scontro.</summary>
    [Serializable]
    public sealed class Great
    {
        public bool on;
        public string kind = "";
        public List<int> ours = new List<int>(), theirs = new List<int>();
        public int deed, since, next, rounds, ended = -999;
    }

    /// <summary>
    /// Una città che vive: gli abitanti, quello che è successo, e cosa ognuno si porta dietro. Un giorno alla volta (<see cref="Pass"/>).
    /// Le regole dei fatti stanno in <see cref="Rules"/>. Solo campi semplici, così si salva con il resto della partita.
    /// </summary>
    [Serializable]
    public sealed class Town
    {
        public string name, race;
        public int seed, day, chief = -1;
        public List<Person> people = new List<Person>();
        public List<Deed> deeds = new List<Deed>();
        public List<Trip> trips = new List<Trip>();
        public List<Band> bands = new List<Band>();
        /// <summary>Cosa ha rotto l'ultimo attacco (vuoto = niente), quando sarà a posto, e quale fatto l'ha rotto.</summary>
        public string broken = "";
        public int brokenUntil, brokenBy;
        public Threat threat;
        /// <summary>C'è una minaccia (JsonUtility non sa salvare un null).</summary>
        public bool threatened;
        /// <summary>L'ultimo giorno in cui qualcuno è venuto a stare qui, e quanta gente c'era all'inizio.</summary>
        public int settledOn, size;
        /// <summary>Qualcosa beve sotto il paese (vedi <see cref="Life.Blight"/>).</summary>
        public Blight blight = new Blight();
        /// <summary>La storia che gira in paese (vedi <see cref="Life.Play"/>).</summary>
        public Play play = new Play();
        /// <summary>Quanto il paese si è fermato (vedi <see cref="Life.Still"/>).</summary>
        public Still still = new Still();

        // ---------------------------------------------------------------- quanto succede

        /// <summary>Sopra questo numero di fatti a testa negli ultimi <see cref="Window"/> giorni il paese rallenta: è il freno che evita il caos.</summary>
        public static double Busy = 0.62;
        public const int Window = 14;
        /// <summary>Quanto dura la calma dopo una tragedia, e quanto rallenta tutto.</summary>
        public const int Calm = 14;
        public const double Hush = 0.4;
        public int calmUntil;
        /// <summary>L'evento enorme in corso: una faida o una rivolta. Uno alla volta (vedi <see cref="Rules"/>, Rules.Great.cs).</summary>
        public Great great = new Great();
        public bool CanBeGreat => !great.on && day > calmUntil && day > great.ended + 150;
        [NonSerialized] private double _pace = 1;

        /// <summary>
        /// I fatti piccoli e vecchi restano, perché altri vengono da lì, ma nessuno si ricorda più le parole: i salvataggi restano leggeri.
        /// </summary>
        public void Forget(int days = 200)
        {
            foreach (var d in deeds)
            {
                if (d.day > day - days) return;
                if (d.weight < 7) d.text = "";
            }
        }

        /// <summary>I fatti dal più recente: chi cerca indietro si ferma presto, anche dopo cento anni.</summary>
        public IEnumerable<Deed> Latest()
        {
            for (var i = deeds.Count - 1; i >= 0; i--) yield return deeds[i];
        }

        public Person Get(int id) => id >= 0 && id < people.Count ? people[id] : null;
        public Person Chief => Get(chief) is { dead: false, gone: false } c ? c : null;
        /// <summary>È in paese, vivo.</summary>
        public bool Here(Person p) => p != null && !p.dead && !p.gone && p.awayUntil <= day;
        /// <summary>Può capitargli qualcosa oggi. Chi ha le maschere sotto casa non esce, e chi è fermo è fermo.</summary>
        public bool Free(Person p) => Here(p) && p.busyOn < day && p.id != play.hunted && !still.Holds(p.id);
        public IEnumerable<Person> Living => people.Where(p => !p.dead && !p.gone && !p.guest);
        public IEnumerable<Person> Around(Person a) => people.Where(p => p != a && p.Adult && Free(p));
        public IEnumerable<Person> Family(Person a) => a.bonds.Where(b => b.kin != Kin.None).Select(b => Get(b.who));

        /// <summary>Con quale Lord c'è una tregua qui (vuoto = nessuna), e da che giorno a che giorno; e se nel frattempo qualcuno ha fatto rumore lo stesso.</summary>
        public string quiet = "";
        public int quietFrom, quietTo;
        public bool loudQuiet;

        /// <summary>Oggi il suo piano è fermo.</summary>
        internal bool Quiet(string lord) => quiet == lord && day >= quietFrom && day <= quietTo && !loudQuiet;
        internal void Rest(string lord, int from, int to) => (quiet, quietFrom, quietTo, loudQuiet) = (lord, from, to, false);
        internal void Wake() => (quiet, loudQuiet) = ("", false);
        /// <summary>Riparte più avanti di dove si era fermato.</summary>
        internal void Hurry(string lord, int days)
        {
            if (lord == Rivals.Hunger && blight.since > 0) blight.since = Math.Max(1, blight.since - days);
            else if (lord == Rivals.Ash && play.since > 0) play.since = Math.Max(1, play.since - days);
            else if (lord == Rivals.Stone && still.since > 0) still.since = Math.Max(1, still.since - days);
        }

        /// <summary>Un giorno passa: la gente si incontra, gli strascichi maturano, succede quello che deve succedere.</summary>
        public void Pass()
        {
            day++;
            _pace = 0.25 * Math.Round(4 * Math.Max(0.15, Math.Min(1.25, 2 - Latest().TakeWhile(d => d.day > day - Window).Count() / (Busy * Math.Max(1, Living.Count()))))) * (day <= calmUntil && !great.on ? Hush : 1) * still.Pace(day);
            Rules.Morning(this);
            // Chi nasce o arriva oggi comincia domani.
            var count = people.Count;
            for (var i = 0; i < count; i++)
            {
                var p = people[i];
                foreach (var old in p.traces.Where(x => x.until <= day).ToList()) Cool(p, old);
                p.embers.RemoveAll(x => x.until + 120 <= day);
                if (p.dead) continue;
                if (still.Holds(p.id) || still.stopped && !p.gone) continue;
                if (p.gone) Rules.Outside(this, p);
                else if (p.awayUntil <= day) Rules.Live(this, p);
            }
        }

        // ---------------------------------------------------------------- strumenti delle regole

        public Fate Dice(Person p, int salt) => new Fate(seed, day, p?.id ?? -1, salt);
        /// <summary>Succede oggi? Il ritmo del paese rallenta tutto quando succede già tanto.</summary>
        public bool Now(Fate f, double perDay) => f.NextDouble() < perDay * _pace;

        [NonSerialized] private Dictionary<string, int> _said;

        /// <summary>Uno dei modi di dire la stessa cosa: li usa tutti prima di ripetersi.</summary>
        public string Say(Fate f, params string[] ways)
        {
            _said ??= new Dictionary<string, int>();
            // I nomi cambiano ogni volta: a riconoscere la frase bastano le altre parole.
            var key = string.Join(" ", ways[0].Split(' ').Where(w => w.Length > 0 && !char.IsUpper(w[0])));
            // Il dado si tira sempre: così una partita ricaricata continua uguale, anche se ha dimenticato cosa aveva già detto.
            var first = f.Range(0, ways.Length);
            var next = _said.TryGetValue(key, out var n) ? n + 1 : first;
            _said[key] = next;
            return ways[next % ways.Length];
        }

        /// <summary>Segna un fatto. Chi c'è dentro per oggi ha dato.</summary>
        public Deed Tell(string kind, int weight, int cause, string text, params Person[] cast)
        {
            var d = new Deed { id = deeds.Count, day = day, kind = kind, weight = weight, cause = cause, text = text, cast = cast.Where(p => p != null).Select(p => p.id).Distinct().ToList() };
            deeds.Add(d);
            foreach (var p in cast.Where(p => p != null)) (p.busyOn, p.lastDeed) = (day, d.id);
            return d;
        }

        public Deed Hide(string kind, int weight, int cause, string text, params Person[] cast)
        {
            var d = Tell(kind, weight, cause, text, cast);
            d.hidden = true;
            return d;
        }

        /// <summary>Uno strascico nuovo. Ce n'è uno solo per tipo e persona: il nuovo prende il posto del vecchio.</summary>
        public void Leave(Person who, Mark mark, Person about, Deed cause, int days = 70, int amount = 0, Person other = null)
        {
            if (who == null || who.dead || (!who.Adult && mark != Mark.Grief && mark != Mark.Wound)) return;
            who.traces.RemoveAll(t => t.mark == mark && t.about == (about?.id ?? -1));
            who.traces.Add(new Trace { mark = mark, about = about?.id ?? -1, other = other?.id ?? -1, amount = amount, cause = cause.id, since = day, until = day + days });
        }

        /// <summary>Uno strascico si spegne, ma sotto la cenere resta caldo per un po'.</summary>
        public void Cool(Person p, Trace tr)
        {
            p.traces.Remove(tr);
            if (tr.mark != Mark.Wrong && tr.mark != Mark.Vengeance && tr.mark != Mark.Love && tr.mark != Mark.Envy && tr.mark != Mark.Ambition && tr.mark != Mark.Spurned) return;
            p.embers.RemoveAll(x => x.mark == tr.mark && x.about == tr.about);
            tr.until = day;
            p.embers.Add(tr);
        }

        /// <summary>I due si vogliono più o meno bene.</summary>
        public void Warm(Person a, Person b, int by)
        {
            if (a == null || b == null || a == b) return;
            foreach (var (x, y) in new[] { (a, b), (b, a) })
            {
                var bond = x.With(y.id);
                if (bond == null) x.bonds.Add(bond = new Bond { who = y.id });
                bond.value = Dice0(bond.value + by);
            }
        }

        private static int Dice0(int v) => Util.Dice.Clamp(v, -10, 10);

        /// <summary>b diventa per a quello che dice <paramref name="kin"/>, e viceversa.</summary>
        public void Tie(Person a, Person b, Kin kin)
        {
            Warm(a, b, 0);
            a.With(b.id).kin = kin;
            b.With(a.id).kin = kin == Kin.Parent ? Kin.Child : kin == Kin.Child ? Kin.Parent : kin;
        }

        public void Pay(Person from, Person to, int coins)
        {
            coins = Math.Min(coins, from.money);
            from.money -= coins;
            if (to != null) to.money += coins;
        }

        public bool Check(Fate f, Person p, Person.Stat s, int dc) => f.D(20) + p.Mod(s) >= dc;

        /// <summary>Muore. I suoi ne portano il lutto e, se è colpa di qualcuno, lo sanno (o no: <paramref name="mystery"/>).</summary>
        public void Kill(Person p, Deed deed, Person killer = null, bool mystery = false)
        {
            if (p.dead) return;
            p.dead = true;
            p.traces.Clear();
            var kin = Family(p).Where(x => !x.dead && !x.gone).ToList();
            foreach (var x in people.Where(x => !x.dead && !x.gone && x != killer && (kin.Contains(x) || x.Feels(p) >= 7)))
            {
                Leave(x, Mark.Grief, p, deed, 80, 0, mystery ? null : killer);
                if (mystery && killer != null) Leave(x, Mark.Mystery, p, deed, 90, 0, killer);
            }
            var heir = kin.Where(x => x.Adult).OrderByDescending(x => x.KinOf(p) == Kin.Spouse).ThenByDescending(x => x.Feels(p)).FirstOrDefault();
            Pay(p, heir, p.money);
            Unpair(p);
            Orphans(p, true);
            if (chief == p.id) chief = -1;
            if (deed.weight >= 9) calmUntil = Math.Max(calmUntil, day + Calm);
        }

        /// <summary>Lascia il paese.</summary>
        public void Go(Person p, Deed deed)
        {
            p.gone = true;
            p.left = Math.Max(1, day);
            foreach (var x in Family(p).Where(x => Here(x))) Leave(x, Mark.Longing, p, deed, 120);
            p.traces.RemoveAll(t => t.mark != Mark.Exile);
            Orphans(p, false);
            // Se un giorno torna, quel posto non è più suo.
            if (chief == p.id) (chief, p.job) = (-1, "ex capo");
        }

        /// <summary>I figli piccoli rimasti senza genitori in paese: se è morto li tiene un parente, se c'è; se no crescono altrove, e da grandi possono tornare.</summary>
        private void Orphans(Person p, bool died)
        {
            foreach (var c in Family(p).Where(c => p.KinOf(c) == Kin.Child && !c.Adult && !c.dead && !c.gone && !c.bound).ToList())
            {
                if (Family(c).Any(x => x != p && !x.dead && !x.gone && x.Adult && (died || c.KinOf(x) == Kin.Parent))) continue;
                (c.gone, c.raised) = (true, Math.Max(1, day));
                c.traces.Clear();
            }
        }

        /// <summary>Un fidanzamento finisce, e il matrimonio di un morto anche: chi resta è libero.</summary>
        public void Unpair(Person p)
        {
            foreach (var b in p.bonds.Where(b => b.kin == Kin.Spouse || b.kin == Kin.Betrothed).ToList())
            {
                b.kin = Kin.None;
                var other = Get(b.who);
                if (other.With(p.id) is { } back) back.kin = Kin.None;
                other.traces.RemoveAll(t => t.mark == Mark.Betrothed && t.about == p.id);
            }
            p.traces.RemoveAll(t => t.mark == Mark.Betrothed);
        }

        /// <summary>Chi ha imparato qualcosa sale di livello. Vero se è salito.</summary>
        public bool Learn(Person p, int xp)
        {
            p.xp += xp;
            if (p.xp < p.level * 6 || p.level >= 20) return false;
            p.xp = 0;
            p.level++;
            return true;
        }
    }

    /// <summary>I tre Lord rivali, per nome breve.</summary>
    public static class Rivals
    {
        public const string Hunger = "divoratore", Ash = "cenere", Stone = "custode";
        public static readonly string[] All = { Hunger, Ash, Stone };
    }
}
