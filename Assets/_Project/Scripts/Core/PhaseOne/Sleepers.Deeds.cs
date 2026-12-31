using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Da sveglio. Quello che ha detto di sì nel sonno diventa un'azione vera, qualche giorno dopo: può andare storta, e da lì cresce da sola come gli altri piani (<see cref="Plots"/>).</summary>
    public static partial class Sleepers
    {
        /// <summary>Perché stanotte non lo si può svegliare e mandare a farlo; null = si può.</summary>
        public static string WhyNot(PhaseOneState s, SleepTalk k)
        {
            if (!k.ready || k.when.Length == 0 || k.how.Length == 0) return "Manca ancora un filo.";
            var here = s.plots.Where(p => p.dreamt && p.town == k.town && !p.over).ToList();
            if (here.Exists(p => p.day == k.night)) return "Stanotte hai già messo qualcuno al lavoro. Ti aspetterà.";
            return here.Count >= Hands ? "Troppi piani insieme, qui. Lascia che ne finisca uno." : null;
        }

        /// <summary>Si sveglia convinto che l'idea sia sua. Falso se non si può ancora.</summary>
        public static bool Send(PhaseOneState s, SleepTalk k)
        {
            if (k.over || WhyNot(s, k) != null) return false;
            var m = new Mind(s, k);
            var a = ActOf(k.act);
            Bubble to = m.Get(k.toward), with = m.Get(k.where);
            var risk = a.Risk + Hows.First(h => h.text == k.how).risk - (k.trust > Needs(m, a, to) ? 8 : 0);
            s.plots.Add(new Plot
            {
                dreamt = true, town = k.town, dreamer = k.who, title = m.P.name + ", " + Phrase(m, k), act = a.Id, target = to.Who?.id ?? -1, the = to.Who == null ? to.Text : with != null && with.Kind == Bubble.Thing ? with.Text : "",
                risk = Math.Max(8, Math.Min(75, risk)), price = k.price, loved = m.Loved?.id ?? -1, wants = m.Wants, aim = a.Kind ? 1 : LifeStory.Dark, day = k.night, due = k.night + Whens.First(w => w.text == k.when).days
            });
            k.over = true;
            // La prossima volta si ricomincia da capo, ma non da zero: si fida un po'.
            (k.act, k.toward, k.where, k.how, k.when, k.price, k.ready) = ("", "", "", "", "", false, false);
            k.pushes.Remove("offerta");
            k.trust = 1;
            return true;
        }

        /// <summary>Si esce senza svegliarlo: domani notte si riprende da qui.</summary>
        public static void Leave(SleepTalk k)
        {
            k.over |= k.fear >= Awake;
        }

        /// <summary>È il giorno: lo fa. Falso se non ne è nato niente, e il piano finisce qui.</summary>
        internal static void Begin(PhaseOneState s, LivingTown t, Plot p)
        {
            var town = t.town;
            Person a = town.Get(p.dreamer), b = town.Get(p.target);
            var name = a.name;
            p.begun = true;
            if (!town.Here(a) || p.target >= 0 && !town.Here(b))
            {
                (p.over, p.told) = (true, town.Here(a) ? $"{b.name} non c’è più, e {name} è rimast{a.O} con la mano sulla maniglia." : $"{name} non c’è più. Il sogno è rimasto senza nessuno.");
                s.notes.Add($"Il piano «{p.title}» si è fermato. {p.told}");
                return;
            }
            var well = s.dice.Range(0, 100) >= p.risk;
            var d = Rules.Obey(town, a, p.act, b, p.the, well);
            t.told = Math.Max(t.told, d.id);
            p.deed = d.id;
            Rules.Plant(town, d, false);
            if (!well)
            {
                (p.over, p.result, p.told) = (true, -1, d.text);
                var lost = Math.Min(1, s.power);
                s.power -= lost;
                t.suspicion = Math.Min(Residents.Full, t.suspicion + (ActOf(p.act).Evil > 0 ? 2 : 1));
                s.notes.Add($"{name} ti ha ascoltato, ma è andata storta. {d.text} {(lost > 0 ? "Perdi 1 di Potere, e a" : "A")} {town.name} qualcuno fa domande");
                return;
            }
            if (p.price) Rules.Grant(town, a, p.wants, town.Get(p.loved), d);
            p.due = s.day + s.dice.Range(Plots.Soonest, Plots.Latest + 1);
            s.notes.Add($"{name} si è svegliat{a.O} con un’idea che credeva sua. {d.text}");
        }

        /// <summary>I piani nati nei sogni di questo luogo, dal più recente: quelli che aspettano, quelli che crescono, e com'è finito l'ultimo.</summary>
        public static List<string> Report(PhaseOneState s, string town)
        {
            var l = new List<string>();
            foreach (var p in s.plots.Where(p => p.dreamt && p.town == town && !p.over)) l.Add($"{p.title}: {(p.begun ? "fatto. Adesso cresce da solo." : "non l’ha ancora fatto.")}");
            if (s.plots.FindLast(p => p.dreamt && p.town == town && p.over) is { } last) l.Add($"{last.title}: {(last.result > 0 ? "ha preso" : last.result < 0 ? "è andata storta" : "non ne è nato niente")}. {last.told}");
            return l;
        }
    }
}
