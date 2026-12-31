using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>La conversazione: capire una frase, e rispondere. Niente di inventato: di quello che si scrive contano solo le cose che il personaggio conosce.</summary>
    public static partial class Sleepers
    {
        /// <summary>I pezzi di una frase.</summary>
        internal sealed class Reading
        {
            public List<Bubble> Names = new List<Bubble>();
            public DreamAct Act;
            public Bubble Toward, Where;
            /// <summary>Di chi si parla male, o bene: "Baldrin ride di te", "Murna pensa a te".</summary>
            public Bubble Against, Fond;
            public bool Offers, Right, Threat, Question, Hello, Yes, No, Empty;
            public string How, When, Text;
        }

        private static readonly Regex Bad = Words(@"ti (rub|derub|odi|tradi|ingann|ment|spi|sfrutt|disprezz)|\brid\w* di te|parla male|\bmente\b|ce l'ha con te|ti vuole (morta|morto|male|cacciare)|ti prende in giro");
        private static readonly Regex Good = Words(@"pensa a te|ti (ama|ammira|stima|cerca|sogna|vuole bene)|parla bene di te|gli piaci|le piaci|innamorat\w di te");
        private static readonly Regex Offering = Words(@"ti (do|dò|dar|far|rid|aiut|promett|regal|dir)|\bposso\b|\bavrai\b|\bsar(à|ai)\b|\bpotrai\b|in cambio|si accorgerà|diventerai|otterrai|restituir|\bfinirà\b");
        private static readonly Regex Threats = Words(@"ti (uccid|ammazz|brucer|distrugg|schiacc|perseguit)|ti far\w* (del )?male|pentira|morirai");
        private static readonly Regex Asking = Words(@"^(chi|cosa|che|come|dove|perch|quale|hai|sei|vuoi|parlami|dimmi)\b");
        private static readonly Regex Wishing1 = Words(@"vuoi|anima|desider|sogn|ti manca|ti serve|piacerebbe"), Fearing = Words(@"paura|\btem[ie]|spavent"), WhoAreYou = Words(@"chi sei|come stai|come ti chiami|sai chi");
        private static readonly Regex Hi = Words(@"^(ciao|salve|buona|ehi|ehilà)\b"), Agree = Words(@"^(sì|si|ok|va bene|certo|esatto|giusto)\b"), Deny = Words(@"^no\b");

        internal static Reading Read(Mind m, string text)
        {
            var s = Flat(text);
            var r = new Reading { Text = s, Empty = s.Length == 0 };
            var found = m.Knows.Select(b => (b, at: b.Word.Match(s))).Where(x => x.at.Success).OrderBy(x => x.at.Index).ToList();
            // Tra "Aurelia" e "Aurelia da Borgofosco" vale il nome più lungo.
            found.RemoveAll(x => found.Exists(y => y.b != x.b && y.at.Length > x.at.Length && y.at.Index <= x.at.Index && y.at.Index + y.at.Length >= x.at.Index + x.at.Length));
            r.Names = found.Select(x => x.b).ToList();
            // I nomi si coprono: dentro "Donaar" non c'è nessun dono.
            var bare = s.ToCharArray();
            foreach (var (_, at) in found)
                for (var i = at.Index; i < at.Index + at.Length; i++) bare[i] = '§';
            var q = new string(bare);
            var who = r.Names.Find(b => b.Kind == Bubble.Person);
            r.Against = who != null && Bad.IsMatch(q) ? who : null;
            r.Fond = r.Against == null && who != null && Good.IsMatch(q) ? who : null;
            r.Offers = Offering.IsMatch(s);
            r.Right = Longing(m).IsMatch(s) || r.Fond != null && r.Fond.Who == m.Loved || m.Loved != null && r.Offers && r.Names.Exists(b => b.Who == m.Loved) && s.Contains("accorg");
            r.Threat = Threats.IsMatch(q);
            // Una frase su qualcuno ("Tarsk ti ruba la farina") non è un ordine.
            if (r.Against == null && !r.Threat)
            {
                var acts = Acts.Select(a => (a, at: a.Word.Match(q))).Where(x => x.at.Success).OrderBy(x => x.at.Index).Select(x => (x.a, at: x.at.Index)).ToList();
                // "Vai e affrontalo": conta il secondo. Dopo "in cambio" c'è quello che si chiede: vale più di quello che si promette.
                if (acts.Exists(x => x.a.Id != "vai")) acts.RemoveAll(x => x.a.Id == "vai");
                if (acts.Count > 0)
                {
                    var trade = q.IndexOf("in cambio", StringComparison.Ordinal);
                    var hit = trade >= 0 && acts.Exists(x => x.at > trade) ? acts.First(x => x.at > trade) : acts[0];
                    r.Act = hit.a;
                    var after = found.Where(x => x.at.Index > hit.at).Select(x => x.b).ToList();
                    Bubble Fit(List<Bubble> l) => l.Find(b => b.Kind == Bubble.Person && r.Act.Fits(b)) ?? l.Find(r.Act.Fits);
                    r.Toward = Fit(after) ?? (trade < 0 ? Fit(r.Names) : null);
                    r.Where = (after.Count > 0 ? after : r.Names).Find(b => b != r.Toward && b.Kind != Bubble.Person);
                    if (r.Toward == null && r.Act.Id != "regala") r.Toward = after.FirstOrDefault();
                }
            }
            var talk = r.Against != null || r.Fond != null || s.Contains("?");
            r.How = talk ? null : Hows.Where(x => x.word.IsMatch(q)).Select(x => x.text).FirstOrDefault();
            r.When = talk ? null : Whens.Where(x => x.word.IsMatch(q)).Select(x => x.text).FirstOrDefault();
            r.Question = s.Contains("?") || r.Act == null && Asking.IsMatch(s);
            (r.Hello, r.Yes, r.No) = (Hi.IsMatch(s), Agree.IsMatch(s), Deny.IsMatch(s));
            return r;
        }

        /// <summary>Quanto deve essere convinto per fare quella cosa a quella persona. 99 = mai.</summary>
        internal static int Needs(Mind m, DreamAct act, Bubble to)
        {
            if (act == null || to == null) return 99;
            if (act.Id == "uccidi" && to.Heart > 0) return 99;
            var n = 2 + act.Evil + (act.Evil > 0 ? to.Heart : 0) - (to.Heart < 0 ? 1 : 0);
            if (act.Evil > 0)
            {
                if (m.P.Is(Trait.Mite) || m.P.Is(Trait.Devoto)) n++;
                if (m.P.Is(Trait.Iracondo) || m.P.Is(Trait.Vendicativo) || m.P.Is(Trait.Cinico)) n--;
            }
            return Math.Max(1, n);
        }

        /// <summary>Quello che pensano davvero: dire la verità su qualcuno è gratis, inventare costa Potere.</summary>
        private static bool Hates(Person who, Person him) => who.Feels(him) <= -4 || who.Has(Mark.Vengeance, him.id) != null || who.Has(Mark.Wrong, him.id) != null || him.traces.Exists(t => t.mark == Mark.Robbed && t.other == who.id);
        private static bool Likes(Person who, Person him) => who.Feels(him) >= 4 || who.Has(Mark.Love, him.id) != null;

        /// <summary>Quanto Potere costa dire questa frase: una bugia, o una minaccia.</summary>
        public static int CostOf(PhaseOneState s, SleepTalk k, string text)
        {
            var m = new Mind(s, k);
            var r = Read(m, text);
            bool New(string push) => !k.pushes.Contains(push);
            return Ending(m, r) is { Length: > 0 } end && end[0] == 'p' && k.finale != end || Rousing(m, r) && k.finale != Up || r.Threat && New("minaccia") || r.Against != null && !Hates(r.Against.Who, m.P) && New("m" + r.Against.Id) || r.Fond != null && !Likes(r.Fond.Who, m.P) && New("b" + r.Fond.Id) ? LieCost : 0;
        }

        /// <summary>La patrona dice una frase, e lui risponde (<see cref="SleepTalk.answer"/>). Falso se non succede niente: è vuota, o manca il Potere per una bugia.</summary>
        public static bool Speak(PhaseOneState s, SleepTalk k, string text)
        {
            text = (text ?? "").Trim();
            if (k.over || text.Length == 0) return false;
            if (text.Length > Longest) text = text.Substring(0, Longest);
            var cost = CostOf(s, k, text);
            if (cost > s.power) return false;
            s.power -= cost;
            var m = new Mind(s, k);
            k.said = text;
            var r = Read(m, text);
            var ending = Ending(m, r);
            // Se parla della storia risponde sulla storia; se no, quando comincia a fidarsi, si ricorda del finale che aveva sentito.
            var rouse = Rousing(m, r);
            var told = ending.Length > 0 || rouse ? "" : Answer(m, k, r);
            k.answer = (told + " " + (k.fear < Awake ? Retell(s, k, m, ending) ?? Rouse(s, k, m, rouse) : null)).Trim();
            if (k.fear >= Awake)
            {
                (k.over, k.ready) = (true, false);
                var t = Residents.Find(s, k.town);
                t.suspicion = Math.Min(Residents.Full, t.suspicion + 1);
            }
            return true;
        }

        private static readonly string[] Scared =
        {
            "Cosa? Non ho capito.", "Non capisco. Perché è così buio, qui?", "Quella voce non ha senso. Non mi piace questo sogno.", "Basta! Che cosa sei? Voglio svegliarmi!", "NO! VATTENE!"
        };

        private static string Answer(Mind m, SleepTalk k, Reading r)
        {
            var out1 = new List<string>();
            var understood = false;
            string offered = null;
            void Push(string what, int by)
            {
                if (k.pushes.Contains(what)) return;
                k.pushes.Add(what);
                k.trust += by;
            }
            var p = m.P;
            if (r.Threat)
            {
                understood = true;
                Push("minaccia", p.Is(Trait.Coraggioso) || p.Is(Trait.Orgoglioso) || p.Is(Trait.Iracondo) ? 0 : 1);
                out1.Add(m.Say("minaccia"));
            }
            if (r.Against != null)
            {
                understood = true;
                var sure = r.Against.Heart <= 0 || Hates(r.Against.Who, p);
                Push("m" + r.Against.Id, sure ? 2 : 1);
                out1.Add(m.Say(sure ? "crede" : "noncrede", r.Against));
            }
            if (r.Fond != null)
            {
                understood = true;
                if (r.Fond.Who == m.Loved)
                {
                    Push("offerta", 3);
                    k.price = true;
                }
                else Push("b" + r.Fond.Id, 1);
                out1.Add(m.Say("bello", r.Fond));
            }
            if (r.Offers && !r.Threat && r.Against == null && r.Fond == null)
            {
                if (r.Right)
                {
                    understood = true;
                    if (!k.price) out1.Add(offered = m.Say("offre"));
                    Push("offerta", 3);
                    k.price = true;
                }
                else if (r.Act == null) return m.Say("noOfferta");
            }
            if (r.Act != null && !r.Question)
            {
                understood = true;
                if (k.act != r.Act.Id)
                {
                    // Cambia la cosa da fare: quello che non ci sta più insieme cade.
                    if (k.toward.Length > 0 && (m.Get(k.toward) == null || !r.Act.Fits(m.Get(k.toward)))) k.toward = "";
                    k.where = "";
                    if (k.how.Length > 0 && !r.Act.Hows.Contains(k.how)) k.how = "";
                }
                k.act = r.Act.Id;
                if (r.Toward != null) k.toward = r.Toward.Id;
                if (r.Where != null) k.where = r.Where.Id;
            }
            if (r.How != null) (understood, k.how) = (true, r.How);
            if (r.When != null) (understood, k.when) = (true, r.When);
            if (r.Act == null && !r.Question && r.Against == null && r.Fond == null && !r.Offers && !r.Threat && r.Names.Count > 0)
            {
                // Solo un nome: se manca "a chi" è la risposta, altrimenti ne parla.
                understood = true;
                var b = r.Names[0];
                var a = ActOf(k.act);
                if (a != null && k.toward.Length == 0 && a.Fits(b)) k.toward = b.Id;
                else if (r.How == null && r.When == null) out1.Add(About(m, b));
            }
            if (!understood && r.Question)
            {
                if (Wishing1.IsMatch(r.Text) && r.Names.Count == 0) (understood, _) = (true, Told("ascolto", Yearning(m)));
                else if (Fearing.IsMatch(r.Text)) (understood, _) = (true, Told("timore", Dread(m)));
                else if (r.Names.Count > 0) (understood, _) = (true, Told(null, About(m, r.Names[0])));
                else if (WhoAreYou.IsMatch(r.Text)) (understood, _) = (true, Told(null, m.Say("tu")));
            }
            string Told(string push, string line)
            {
                if (push != null) Push(push, 1);
                out1.Add(line);
                return line;
            }
            if (!understood && (r.Hello || r.Yes || r.No)) (understood, _) = (true, Told(null, m.Say(r.Hello ? "ciao" : r.Yes ? "si" : "negato")));
            if (!understood)
            {
                // Il fiocco di Dagna: nel primo sogno in un paese nuovo la voce sembra una che conoscono.
                if (k.calm && k.fear == 1) k.calm = false;
                else k.fear++;
                return Scared[Math.Min(Awake, k.fear) - 1];
            }

            // Quello che manca lo chiede lui.
            var act = ActOf(k.act);
            var to = m.Get(k.toward);
            var was = k.ready;
            k.ready = false;
            var touches = r.Act != null || r.How != null || r.When != null || r.Offers || r.Against != null || r.Fond != null || r.Names.Count > 0 && !r.Question;
            if (act != null && to != null && !act.Fits(to))
            {
                k.toward = "";
                out1.Add($"{Cap(act.Doing)} {to.Text}? Questa non l’ho capita. {(act.On.IndexOf(Bubble.Person) >= 0 ? "A chi?" : "Che cosa?")}");
            }
            else if (act != null && to != null)
            {
                if (k.trust >= Needs(m, act, to))
                {
                    k.ready = true;
                    // Ha già deciso: non serve che dica "continua".
                    if (offered != null) out1.Remove(offered);
                    if (!was) out1.Add(m.Say("pronta"));
                    if (touches) out1.Add(k.when.Length == 0 ? "Quando?" : k.how.Length == 0 ? "E come lo faccio?" : was ? "Tutto chiaro. Svegliami e ci penso io." : "Svegliami e ci penso io.");
                }
                else if (touches) out1.Add(act.Id == "uccidi" && to.Heart > 0 ? m.Say("mai", to) : act.Evil > 0 && to.Heart > 0 ? m.Say("no", to) : m.Say("perche"));
            }
            else if (act != null) out1.Add($"Devo {act.Doing}. Sì, ma {(act.On.IndexOf(Bubble.Person) >= 0 ? act.Id == "parla" ? "con chi" : act.Id == "ruba" || act.Id == "regala" ? "a chi" : act.Id == "vai" ? "dove" : "chi" : "che cosa")}?");
            else if (touches && k.trust > 0) out1.Add(k.price ? "E io cosa dovrei fare?" : "E cosa dovrei farci?");
            return out1.Count > 0 ? string.Join(" ", out1) : m.Say("si");
        }

        // ---------------------------------------------------------------- la missione, a parole

        /// <summary>I fili della missione, da leggere accanto al dialogo: cosa, verso, come, quando, in cambio di. Vuoto = manca.</summary>
        public static List<(string what, string value, string missing)> Threads(PhaseOneState s, SleepTalk k)
        {
            var m = new Mind(s, k);
            var to = m.Get(k.toward);
            var with = m.Get(k.where);
            return new List<(string, string, string)>
            {
                ("Cosa", ActOf(k.act)?.Doing ?? "", "cosa deve fare"), ("Verso", (to?.Text ?? "") + (with != null ? (to != null ? ", " : "") + with.Text : ""), "a chi, o su che cosa"), ("Come", k.how, "di nascosto, davanti a tutti…"),
                ("Quando", k.when, "stanotte, all’alba…"), ("In cambio di", k.price ? Prize(m) : "", "quello che desidera")
            };
        }

        /// <summary>"derubare Baldrin", "parlare con Murna", "andare al pozzo".</summary>
        internal static string Phrase(Mind m, SleepTalk k)
        {
            var a = ActOf(k.act);
            Bubble to = m.Get(k.toward), with = m.Get(k.where);
            if (a == null) return "";
            if (to == null) return a.Doing;
            var thing = with != null && with.Kind == Bubble.Thing ? with.Text : null;
            return a.Id switch
            {
                "ruba" when to.Kind == Bubble.Person => thing != null ? $"rubare {thing} {To("a", to)}" : "derubare " + to.Text,
                "regala" => $"portare {thing ?? "un regalo"} {To("a", to)}",
                "parla" => "parlare con " + to.Text,
                "vai" => "andare " + Join("vai", to),
                _ => a.Doing + " " + to.Text
            };
        }
    }
}
