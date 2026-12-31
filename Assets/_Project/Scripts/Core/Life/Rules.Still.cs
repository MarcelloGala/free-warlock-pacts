using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>
    /// Il paese rallenta. Prima una statua che nessuno ha messo, ogni giorno un po' più vicina; poi la gente ripete gli stessi gesti, poi si ferma.
    /// Si sveglia solo a forza di danni. Chi lo voglia fermo qui non è detto: è in Core/PhaseOne/Rivals.Warden.cs.
    /// </summary>
    [Serializable]
    public sealed class Still
    {
        public const int None = 0, Statue = 1, Near = 2, Habit = 3, Slow = 4, Stopped = 5;
        /// <summary>Dopo quanti giorni comincia ogni passo: statua, più vicina, gesti, lentezza, fermi.</summary>
        private static readonly int[] From = { 0, 12, 26, 42, 60 };
        /// <summary>Quanto succede ancora in paese, a ogni passo.</summary>
        private static readonly double[] Paces = { 1, 1, 0.9, 0.6, 0.3, 0 };

        /// <summary>Il giorno del paese in cui è cominciata; 0 = non c'è.</summary>
        public int since;
        /// <summary>L'ultimo passo raccontato, e l'ultimo fatto della catena.</summary>
        public int told, deed = -1;
        /// <summary>I fatti nati da un sogno o da una missione, quelli che fanno rumore da soli, e fino a dove si è già ascoltato.</summary>
        public List<int> seeds = new List<int>(), loud = new List<int>();
        public int heard;
        /// <summary>I giorni degli ultimi scossoni.</summary>
        public List<int> shocks = new List<int>();
        /// <summary>Chi non si muove più.</summary>
        public List<int> stone = new List<int>();
        /// <summary>Chi hanno già portato via una volta: la statua non lo tocca più.</summary>
        public List<int> safe = new List<int>();
        /// <summary>Giorni di vantaggio: si è fermato tutto prima che qualcuno lo vedesse.</summary>
        public int early;
        /// <summary>Chi ha fatto rumore, e il giorno in cui la statua gli arriva davanti.</summary>
        public int noisy = -1, due;
        /// <summary>Chi resta sveglio per conto della patrona, e chi è rimasto sveglio per caso (-1 = nessuno).</summary>
        public int awake = -1, witness = -1;
        /// <summary>Qualcuno sta lavorando proprio attorno alla statua: si aspetta.</summary>
        public bool guarded;
        /// <summary>Com'è finita: tutti fermi, e a chi ubbidisce l'unico sveglio; oppure la statua si è rotta.</summary>
        public bool stopped, hers, cracked;

        public static int StageAfter(int days) => From.Count(d => days >= d);
        public bool On => since > 0 && !cracked;
        public int Stage(int day) => !On ? None : stopped ? Stopped : Math.Max(told, Math.Min(Slow, StageAfter(day - since + early)));
        public double Pace(int day) => Paces[Stage(day)];
        public bool Holds(int id) => stone.Contains(id);
    }

    public static partial class Rules
    {
        private const string StatueDeed = "statua", HabitDeed = "gesti", FrozenDeed = "fermo", StoppedDeed = "tutti-fermi", ShockDeed = "scossone", CrackDeed = "statua-rotta", LooseDeed = "sciolto";

        /// <summary>Quanti scossoni servono, in quanti giorni; e dopo quanti giorni la statua arriva da chi li ha fatti.</summary>
        public const int Shocks = 3, Within = 10, Reaches = 3;

        public static bool OfStill(Deed d) => d.kind == StatueDeed || d.kind == HabitDeed || d.kind == FrozenDeed || d.kind == StoppedDeed || d.kind == ShockDeed || d.kind == CrackDeed || d.kind == LooseDeed;

        /// <summary>Questo fatto viene dalla patrona, da un sogno o da una missione: quello che ne nasce può svegliare il paese.</summary>
        /// <param name="loud">Fa rumore da solo, anche se in paese non sanno chi è stato.</param>
        internal static void Plant(Town t, Deed d, bool loud)
        {
            if (!t.still.On || t.still.hers) return;
            t.still.seeds.Add(d.id);
            if (loud) t.still.loud.Add(d.id);
        }

        /// <summary>Ogni mattina, finché il paese rallenta.</summary>
        private static void Stiffen(Town t, Fate f)
        {
            var m = t.still;
            if (!m.On || t.day < m.since || m.guarded) return;
            var last = m.shocks.LastOrDefault();
            if (!m.hers) Listen(t);
            if (t.still != m) return;
            if (m.stopped)
            {
                // Chi torna da un viaggio posa la borsa, e poi non la riprende.
                m.stone.AddRange(t.people.Where(p => t.Here(p) && p.id != m.witness && !m.safe.Contains(p.id) && !m.Holds(p.id)).Select(p => p.id));
                return;
            }
            if (t.Quiet(Rivals.Stone))
            {
                m.since++;
                if (m.due > 0) m.due++;
                // Avevano promesso di non fare rumore.
                if (m.shocks.LastOrDefault() != last) t.loudQuiet = true;
                return;
            }
            Arrive(t);
            var stage = Still.StageAfter(t.day - m.since + m.early);
            if (stage >= Still.Stopped) Stop(t);
            else if (stage > m.told)
            {
                m.told = stage;
                m.deed = Step(t, f, stage, m).id;
            }
            else if (stage >= Still.Habit && f.Chance(stage == Still.Slow ? 0.45 : 0.15)) Freeze(t, Someone(t, f, p => Holdable(t, p)), m.deed);
            else if (f.Chance(0.12)) Small(t, f, stage, m);
        }

        private static bool Holdable(Town t, Person p) => t.Here(p) && p.Adult && !p.guest && !p.bound && p.id != t.still.awake && !t.still.Holds(p.id) && !t.still.safe.Contains(p.id);

        /// <summary>Cosa si è rotto da ieri: conta solo quello che viene dalla patrona, e un giorno solo per volta.</summary>
        private static void Listen(Town t)
        {
            var m = t.still;
            var fresh = t.deeds.Skip(m.heard).ToList();
            m.heard = t.deeds.Count;
            foreach (var d in fresh)
            {
                if (m.shocks.Contains(d.day) || !(m.loud.Contains(d.id) || !OfStill(d) && d.weight >= 4 && Bad.Contains(d.kind) && Planted(t, d))) continue;
                m.shocks.Add(d.day);
                m.shocks.RemoveAll(x => x <= d.day - Within);
                if (m.shocks.Count >= Shocks)
                {
                    Crack(t, d.id);
                    return;
                }
                // La statua va da chi ha fatto più rumore. Uno alla volta: è di pietra.
                var who = m.stopped || m.noisy >= 0 ? null : d.cast.Select(t.Get).FirstOrDefault(p => Holdable(t, p));
                if (who != null) (m.noisy, m.due) = (who.id, t.day + Reaches);
                t.Tell(ShockDeed, 5, d.id, m.shocks.Count == 1
                    ? $"A {t.name} qualcosa si è mosso. La statua ha una crepa sottile, e la gente ha alzato la testa per un momento." + (who != null ? $" La mattina la statua guardava la casa di {who.name}." : "")
                    : $"A {t.name} c’è rumore, finalmente. La crepa della statua si è allargata, e ne basta un altro." + (who != null ? $" La mattina la statua guardava la casa di {who.name}." : ""));
            }
            m.heard = t.deeds.Count;
        }

        /// <summary>Se tornando indietro di causa in causa si arriva a un'idea della patrona.</summary>
        private static bool Planted(Town t, Deed d)
        {
            for (var x = d; x != null; x = x.cause >= 0 ? t.deeds[x.cause] : null)
                if (t.still.seeds.Contains(x.id)) return true;
            return false;
        }

        /// <summary>La statua è davanti alla porta di chi ha fatto rumore.</summary>
        private static void Arrive(Town t)
        {
            var m = t.still;
            if (m.noisy < 0 || t.day < m.due) return;
            var p = t.Get(m.noisy);
            m.noisy = -1;
            if (Holdable(t, p)) Freeze(t, p, m.deed);
        }

        private static void Freeze(Town t, Person p, int root)
        {
            if (p == null) return;
            var f = t.Dice(p, 83);
            t.still.stone.Add(p.id);
            t.Tell(FrozenDeed, 5, root, t.Say(f, $"{p.name} si è fermat{p.O} con la mano sulla maniglia, a {t.name}. Respira. Per il resto non c’è altro da dire.", $"{p.name} stava attraversando la piazza di {t.name}, e poi non più. Gli girano attorno con i carri.".Replace("Gli girano", p.E("Gli girano", "Le girano")), $"A {t.name} hanno trovato {p.name} in piedi in cucina, con il cucchiaio a metà strada. La zuppa era fredda da ieri."), p);
        }

        private static Deed Step(Town t, Fate f, int stage, Still m)
        {
            var a = Someone(t, f);
            var who = a?.name ?? "Qualcuno";
            return stage switch
            {
                Still.Statue => t.Tell(StatueDeed, 5, -1, $"Sulla strada di {t.name} c’è una statua che nessuno ha messo. È un uomo molto alto, con la testa un po’ piegata. {who} dice che sembra stia ascoltando.", a),
                Still.Near => t.Tell(StatueDeed, 5, m.deed, $"La statua adesso è dentro le mura di {t.name}. Nessuno l’ha vista muoversi, e nessuno l’ha portata. {who} ha misurato i passi due sere di fila: ne mancava uno.", a),
                Still.Habit => t.Tell(HabitDeed, 6, m.deed, $"A {t.name} fanno tutti le stesse cose, alla stessa ora. {who} ha spazzato la porta di casa undici volte, e ogni volta ha salutato la stessa persona, che non c’era.", a),
                _ => t.Tell(HabitDeed, 7, m.deed, $"La statua è in mezzo alla piazza di {t.name}. La gente parla piano, cammina piano, e a volte si dimentica di finire. {who} ha cominciato una frase ieri.", a)
            };
        }

        private static void Small(Town t, Fate f, int stage, Still m)
        {
            var a = Someone(t, f);
            if (a == null) return;
            if (stage <= Still.Near) t.Tell(StatueDeed, 3, m.deed, t.Say(f, $"{a.name} ha appeso il cappello alla statua. La mattina dopo il cappello era sulla porta di casa sua.", $"I piccioni di {t.name} non si posano sulla statua. {a.name} ci ha provato con il pane, e il pane è rimasto lì.", $"{a.name} ha salutato la statua per sbaglio. Poi è tornat{a.O} indietro a scusarsi, sempre per sbaglio."), a);
            else t.Tell(HabitDeed, 3, m.deed, t.Say(f, $"{a.name} ha comprato lo stesso pesce per il quarto giorno. È proprio lo stesso.", $"{a.name} ha riso alla stessa battuta di ieri, nello stesso punto. Nessuno l’aveva detta.", $"{a.name} dice che sta bene, e che non è mai stat{a.O} così tranquill{a.O}. Lo dice ogni mezz’ora."), a);
        }

        /// <summary>L'ultimo giorno. Resta sveglio chi ha un filo della patrona, o uno solo, per caso.</summary>
        private static void Stop(Town t)
        {
            var m = t.still;
            (m.stopped, m.told, m.noisy) = (true, Still.Stopped, -1);
            var hers = t.Get(m.awake);
            m.hers = t.Here(hers);
            if (!m.hers) m.awake = -1;
            var last = m.hers ? hers : t.people.Where(p => Holdable(t, p)).OrderByDescending(p => p.Is(Trait.Iracondo)).ThenByDescending(p => p.Is(Trait.Curioso)).ThenBy(p => p.id).FirstOrDefault();
            // Se si erano già fermati tutti, uno ha il singhiozzo.
            if (last == null) last = m.stone.Select(t.Get).FirstOrDefault(t.Here);
            m.witness = last?.id ?? -1;
            m.stone = t.people.Where(p => !p.dead && !p.gone && p != last && t.Here(p)).Select(p => p.id).ToList();
            t.great.on = false;
            m.deed = t.Tell(StoppedDeed, 10, m.deed, $"{t.name} si è fermata. Il fumo sta dritto sopra i camini, e la campana è a metà del colpo. " + (last == null ? "Non c’è nessuno a raccontarlo." : m.hers ? $"Cammina solo {last.name}, e ogni tanto si tocca la nuca, dove c’è un filo." : $"Cammina solo {last.name}, che ha il singhiozzo e non sa a chi dirlo."), last).id;
        }

        /// <summary>Troppo rumore: la statua si spacca, e si muovono tutti insieme.</summary>
        private static void Crack(Town t, int cause)
        {
            var m = t.still;
            var held = m.stone.Count(id => !t.Get(id).dead);
            t.still = new Still { since = m.since, cracked = true };
            t.calmUntil = t.day + Town.Calm;
            t.Tell(CrackDeed, 9, cause, $"La statua di {t.name} si è spaccata in due, dall’alto in basso. Dentro era vuota. " + (held > 0 ? "Chi era fermo ha finito la frase, e poi hanno litigato tutti per due ore, con molta gioia." : "La gente ha litigato per i pezzi fino a sera, e nessuno li voleva davvero."));
        }

        /// <summary>Si può ancora tenere sveglio qualcuno: non ce n'è già uno, e il paese non è fermo.</summary>
        public static bool Wakeable(Town t, Person p) => t.still.On && !t.still.stopped && t.still.Stage(t.day) >= Still.Near && t.still.awake < 0 && !t.still.Holds(p.id);

        /// <summary>Quando si fermeranno tutti, questo resterà in piedi.</summary>
        internal static Deed KeepAwake(Town t, Person p)
        {
            t.still.awake = p.id;
            if (t.still.noisy == p.id) t.still.noisy = -1;
            return t.Hide("sussurro", 5, t.still.deed, $"{p.name} non riesce più a stare ferm{p.O}. Dice che è come avere un filo dietro la nuca, e qualcuno che ogni tanto lo tira.", p);
        }
    }
}
