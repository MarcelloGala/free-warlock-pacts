using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una tregua con un Lord rivale, o l'attesa della prossima. Ce n'è una per Lord.</summary>
    [Serializable]
    public sealed class Truce
    {
        /// <summary>Con chi (<see cref="Rivals"/>), e su quale città; il nome serve per parlarne.</summary>
        public string who = "", city = "", name = "";
        public bool on;
        /// <summary>Quando è cominciata, quando dovrebbe finire, il giorno in cui lui la rompe, e fin dove il suo tempo è già stato fermato.</summary>
        public int since, until, breaks, last;
        /// <summary>Da quando può tornare a proporla.</summary>
        public int next;
        /// <summary>Una rottura di cui in giro non si è ancora parlato.</summary>
        public bool told = true;
    }

    /// <summary>
    /// Le tregue. Quando un warlock ha scoperto un Lord rivale, ogni tanto il suo aiutante viene a sedersi nel sogno di Fosco e propone una tregua a tempo sulla
    /// città che ha in mano: finché dura lì non succede più niente, e lui non va avanti nemmeno altrove. Nessuna arriva mai alla fine: o la rompe la patrona,
    /// andando a disturbarlo mentre non se l'aspetta, o la rompe lui, in un giorno che non dice. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Truces
    {
        /// <summary>Quanto Potere costa, quanti giorni dovrebbe durare, e tra quali giorni lui la rompe.</summary>
        public const int Cost = 2, Lasts = 60, Soonest = 20, Latest = 50;
        /// <summary>Quanti giorni avanti si ritrova chi la rompe per primo, se è lui; o se si vendica.</summary>
        public const int Leap = 7;
        /// <summary>Dopo quanti giorni la ripropone: se gli hai detto di no, se l'ha rotta lui, se l'hai rotta tu.</summary>
        public const int Refused = 30, HisFault = 60, YourFault = 180;
        /// <summary>Finché dura i suoi non aspettano nessuno: chi va a disturbarli li trova con le scarpe slacciate.</summary>
        internal const float Unready = 0.8f;

        private const string M = Cast.Tessitrice, Tale = "";

        private static Truce Of(PhaseOneState s, string who)
        {
            var t = s.truces.Find(x => x.who == who);
            if (t == null) s.truces.Add(t = new Truce { who = who });
            return t;
        }

        /// <summary>C'è una tregua su questa città.</summary>
        public static bool On(PhaseOneState s, string city) => s.truces.Any(t => t.on && t.city == city);

        internal static (string city, int since) Now(PhaseOneState s, string who) => who == Rivals.Hunger ? (s.devourer.city, s.devourer.since) : who == Rivals.Ash ? (s.ashKing.city, s.ashKing.since) : (s.warden.city, s.warden.since);

        /// <summary>Come si chiama la città che ha in mano, per chi non ha la mappa davanti; vuoto se non ne ha.</summary>
        internal static string Place(PhaseOneState s, string who) => s.truces.Find(t => t.who == who) is { } t && t.city == Now(s, who).city ? t.name : "";

        /// <summary>Lascia la città che stava prendendo, e fino a quel giorno non ne sceglie altre.</summary>
        internal static void Leave(PhaseOneState s, string who, int next)
        {
            if (who == Rivals.Hunger) (s.devourer.city, s.devourer.next) = ("", next);
            else if (who == Rivals.Ash) (s.ashKing.city, s.ashKing.next) = ("", next);
            else (s.warden.city, s.warden.next) = ("", next);
        }

        /// <summary>Comincia da oggi in questa città.</summary>
        internal static void Settle(PhaseOneState s, string who, string city)
        {
            if (who == Rivals.Hunger) (s.devourer.city, s.devourer.since, s.devourer.rumour) = (city, s.day, 0);
            else if (who == Rivals.Ash) (s.ashKing.city, s.ashKing.since, s.ashKing.rumour) = (city, s.day, 0);
            else (s.warden.city, s.warden.since, s.warden.rumour) = (city, s.day, 0);
            if (!(Residents.Find(s, city) is { } t)) return;
            if (who == Rivals.Hunger) Devourer.Afflict(s, t);
            else if (who == Rivals.Ash) AshKing.Afflict(s, t);
            else Warden.Afflict(s, t);
        }

        internal static void Shift(PhaseOneState s, string who, int days)
        {
            if (who == Rivals.Hunger) s.devourer.since += days;
            else if (who == Rivals.Ash) s.ashKing.since += days;
            else s.warden.since += days;
        }

        /// <summary>La città in cui questo Lord sta lavorando adesso; vuota se riposa.</summary>
        internal static string Working(PhaseOneState s, string who) => Now(s, who).city;

        /// <summary>Il suo piano va avanti di qualche giorno in un colpo solo.</summary>
        internal static void Push(PhaseOneState s, string who, int days)
        {
            if (Residents.Find(s, Working(s, who)) is { } town)
            {
                Residents.Reach(s, town, s.day);
                town.town.Hurry(who, days);
            }
            Shift(s, who, -days);
        }

        /// <summary>Passano i giorni: finché dura il suo tempo è fermo. Va chiamata prima che si muovano loro.</summary>
        internal static void Tick(PhaseOneState s, WorldMap map)
        {
            if (!s.InWorld || map == null) return;
            foreach (var who in Rivals.All)
            {
                var t = Of(s, who);
                var city = Now(s, who).city;
                if (!t.on)
                {
                    // Il nome serve a chi la propone.
                    (t.city, t.name) = (city, city.Length > 0 ? map.Get(city).Name : "");
                    continue;
                }
                var town = Residents.Find(s, t.city);
                var noise = town != null && town.town.loudQuiet;
                var upTo = Math.Min(s.day, t.breaks);
                if (city == t.city && upTo > t.last) Shift(s, who, upTo - t.last);
                t.last = Math.Max(t.last, upTo);
                if (city != t.city || noise) End(s, t, false);
                else if (s.day >= t.breaks) End(s, t, true);
            }
        }

        /// <summary>È finita, e qualcuno l'ha rotta. Se il suo piano è ancora in piedi riparte con un passo più lungo.</summary>
        private static void End(PhaseOneState s, Truce t, bool his)
        {
            t.on = false;
            t.next = s.day + (his ? HisFault : YourFault);
            var going = Now(s, t.who).city == t.city;
            if (Residents.Find(s, t.city) is { } town)
            {
                Residents.Reach(s, town, s.day);
                town.town.Wake();
                if (going) town.town.Hurry(t.who, Leap);
            }
            if (going) Shift(s, t.who, -Leap);
            t.told = !his;
            if (his) Weigh(s, t, 1 / Unready);
            s.notes.Add(his ? $"La tregua su {t.name} è finita prima. L’ha rotta {Ages.Name(t.who)}" : $"Hai rotto la tregua su {t.name}. {Ages.Capital(t.who)} non se l’aspettava, e se lo ricorderà");
        }

        /// <summary>I fogli già appesi contro di lui diventano più facili, o tornano com'erano.</summary>
        private static void Weigh(PhaseOneState s, Truce t, float by)
        {
            foreach (var q in s.quests.Where(q => q.Open && q.town == t.city && Residents.Lord(q.story) == t.who)) q.force *= by;
        }

        /// <summary>I warlock della patrona hanno appena rovinato i piani di uno di loro in questa città: se c'era una tregua, non c'è più.</summary>
        public static void Break(PhaseOneState s, string who, string city)
        {
            var t = Of(s, who);
            if (!t.on || t.city != city) return;
            var upTo = Math.Min(s.day, t.breaks);
            if (upTo > t.last) Shift(s, who, upTo - t.last);
            t.last = upTo;
            End(s, t, false);
        }

        /// <summary>La gente di quella città sta tranquilla, da domani al giorno in cui lui si stufa. Vale anche se la si vede per la prima volta adesso.</summary>
        internal static void Hush(PhaseOneState s, LivingTown town)
        {
            if (s.truces.Find(t => t.on && t.city == town.id) is { } x) town.town.Rest(x.who, s.day - town.start + 1, x.breaks - town.start);
        }

        // ---------------------------------------------------------------- nel sogno

        /// <summary>Chi stanotte viene a proporre una tregua; null se nessuno. Non si tratta quando la città sta già cadendo.</summary>
        public static string Offers(PhaseOneState s)
        {
            if (!s.InWorld || s.guest.Length > 0 || s.truces.Any(t => t.on) || s.clash.holder.Length > 0) return null;
            return Rivals.All.FirstOrDefault(who =>
            {
                var t = s.truces.Find(x => x.who == who);
                return t != null && Ages.Known(s, who) && Place(s, who).Length > 0 && s.day >= t.next && Early(s, who);
            });
        }

        /// <summary>Ha una città in mano, e non sta ancora cadendo.</summary>
        internal static bool Early(PhaseOneState s, string who)
        {
            var (city, since) = Now(s, who);
            return city.Length > 0 && s.day - since < (who == Rivals.Stone ? Warden.Lasts - 10 : 32) && !Late(s, who, city);
        }

        private static bool Late(PhaseOneState s, string who, string city) => Residents.Find(s, city)?.town is { } t && (who == Rivals.Ash ? t.play.revolt >= 0 || t.play.crowned || !t.play.On : who == Rivals.Stone ? t.still.stopped : t.blight.lost);

        internal static string Envoy(string who) => who == Rivals.Hunger ? LifeWell.W : who == Rivals.Ash ? LifeLines.W : LifeStone.W;

        /// <summary>L'aiutante si siede, propone, e aspetta la risposta della patrona.</summary>
        internal static List<Line> Talk(PhaseOneState s, string who)
        {
            var (w, name) = (Envoy(who), Of(s, who).name);
            var opening = who == Rivals.Hunger
                ? new[]
                {
                    new Line(Tale, "Fosco sogna una cucina. C’è qualcuno che non ha invitato, con un cesto in braccio, e sta già assaggiando."), new Line(w, "Non sono qui per lui. Sono qui per chi lo tiene in piedi."), new Line(M, "Abbassa la voce. Dorme."),
                    new Line(w, $"A {name} il pozzo può aspettare. Due mesi, e voi girate al largo. Il mio signore mantiene sempre la parola, quando non ha fame.")
                }
                : who == Rivals.Ash
                ? new[]
                {
                    new Line(Tale, "Fosco sogna un palco vuoto. Dalla buca spunta una testa, che muove le labbra un attimo prima di lui."), new Line(w, "Signora. So già cosa risponderà, ma per correttezza glielo chiedo."), new Line(M, "Allora chiedi piano. Dorme."),
                    new Line(w, $"Un intervallo, a {name}. Due mesi senza una battuta, e voi non toccate il copione. Dopo un intervallo tornano quasi tutti.")
                }
                : new[]
                {
                    new Line(Tale, "Fosco sogna una stanza molto pulita. Un nano gli sta passando uno straccio sulla spalla."), new Line(w, "Questo si muove troppo. Non è un rimprovero, è una misura."), new Line(M, "È mio. E dorme."),
                    new Line(w, $"La statua di {name} può stare ferma due mesi. Ferma davvero, intendo. Voi in cambio non fate rumore. Lui non ha fretta. Non sa cosa sia.")
                };
            var ask = new Line(w, "Cosa riferisco?",
                new Choice { Text = "«Due mesi. Poi contiamo le posate.»", Kind = "Accetta la tregua", Cost = Cost, Then = new[] { new Line(w, "Una firma qui. Va bene anche una zampa."), new Line(M, "Mente. Ma anch’io, quindi siamo pari.") } },
                new Choice { Text = $"«Digli che {name} ha già una padrona.»", Kind = "Rifiuta", Then = new[] { new Line(w, "Lo riferisco. Di solito lo prende male, e tocca sempre a me dirglielo.") } },
                Clashes.Target(s, who) is { } other
                    ? new Choice
                    {
                        Text = $"«Chiedigli se sa cosa fa {Ages.Name(other)}, {Clashes.A(Place(s, other))}.»", Kind = "Mettili uno contro l’altro", Cost = Clashes.Cost,
                        Then = new[] { new Line(w, "A me non lo dicono mai, dove sono gli altri."), new Line(M, "Non dire che te l’ho detto io."), new Line(w, "Dirò che l’ho sognato. È anche vero.") }
                    }
                    : new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(w, "Silenzio. Lo riferisco parola per parola.") } });
            return Dialogues.Chain(s, opening.Append(ask).ToArray(), new[] { new Line(Tale, "Quando Fosco apre gli occhi la sedia è vuota. È ancora calda.") });
        }

        /// <summary>Il sogno è finito: se la patrona ha detto di sì, da domani è tregua. Da chiamare prima di cambiare tappa.</summary>
        internal static void Settle(PhaseOneState s)
        {
            if (s.step != Steps.SognoRiposo || s.picks.Count == 0 || Offers(s) is not { } who) return;
            var t = Of(s, who);
            if (s.picks[0] != 0)
            {
                t.next = s.day + Refused;
                if (s.picks[0] == 2) Clashes.Push(s, who);
                return;
            }
            (t.on, t.since, t.last, t.until, t.breaks) = (true, s.day, s.day, s.day + Lasts, s.day + s.dice.Range(Soonest, Latest + 1));
            if (Residents.Find(s, t.city) is { } town) Hush(s, town);
            Weigh(s, t, Unready);
            s.notes.Add($"Tregua con {Ages.Name(who)} su {t.name}, per due mesi. L’ha chiesta lui");
        }

        // ---------------------------------------------------------------- dopo

        /// <summary>Se l'ha rotta lui, in giro si vede dai fatti; chi ha firmato capisce. Null se non c'è niente di nuovo.</summary>
        internal static string Rumour(PhaseOneState s)
        {
            var t = s.truces.Find(x => !x.told);
            if (t == null) return null;
            t.told = true;
            return t.who switch
            {
                Rivals.Hunger => $"a {t.name} per qualche settimana si è mangiato bene. Poi una mattina i secchi sono tornati su vuoti, tutti insieme. Fosco dice che due mesi, a casa sua, durano di più.",
                Rivals.Ash => $"a {t.name} l’intervallo è finito. Nessuno ha suonato la campanella, e tutti hanno ripreso dalla battuta giusta. Fosco ha contato i giorni, e non tornano.",
                _ => $"a {t.name} la statua ha ripreso a camminare. Nessuno l’ha vista partire, però ha del terreno da recuperare. Fosco dice che aveva dato la sua parola, e che era di pietra anche quella."
            };
        }

        /// <summary>La tregua in corso, per il diario; null se non ce n'è.</summary>
        public static JournalEntry News(PhaseOneState s) => s.truces.Find(t => t.on) is { } t
            ? new JournalEntry("Una tregua", $"Con {Ages.Name(t.who)}, su {t.name}. Dal giorno {t.since} al giorno {t.until}, se qualcuno ci crede.", "Finché dura lì non succede niente. Se i tuoi vanno a disturbarlo, l’hai rotta tu: lo trovano impreparato, e poi per molto tempo non tratta più.") : null;
    }
}
