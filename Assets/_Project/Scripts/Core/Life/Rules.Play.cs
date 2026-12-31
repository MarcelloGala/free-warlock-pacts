using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>
    /// Una storia che gira nel paese: prima un simbolo sui muri, poi gente che recita battute mai studiate, poi gli incendi, e una rivolta che
    /// incorona un re. Si ferma cambiandole il finale nei sogni di chi la recita. Chi la scriva qui non è detto: è in Core/PhaseOne/Rivals.King.cs.
    /// </summary>
    [Serializable]
    public sealed class Play
    {
        public const int None = 0, Sign = 1, Lines = 2, Fires = 3, Revolt = 4, Crowned = 5;
        /// <summary>Dopo quanti giorni comincia ogni passo: simbolo, battute, incendi, rivolta. La corona dipende da chi vince.</summary>
        private static readonly int[] From = { 0, 10, 22, 35 };

        /// <summary>Il giorno del paese in cui è cominciata; 0 = non c'è.</summary>
        public int since;
        /// <summary>L'ultimo passo raccontato, e l'ultimo fatto della catena.</summary>
        public int told, deed = -1;
        /// <summary>Chi recita, chi ha già sognato un altro finale, e chi hanno fatto tacere.</summary>
        public List<int> reciting = new List<int>(), changed = new List<int>(), mute = new List<int>();
        /// <summary>L'ultima notte (<c>Sleepers.NightOf</c>) in cui qualcuno ha cambiato la storia: una persona per notte.</summary>
        public int night = -1;
        /// <summary>Chi ha già qualcuno sotto casa, entro quando, e quale fatto l'ha detto. Chi è stato difeso una volta non lo toccano più.</summary>
        public int hunted = -1, due, threat = -1;
        public List<int> safe = new List<int>();
        /// <summary>Qualcuno lo sta proteggendo proprio adesso: chi lo cerca aspetta.</summary>
        public bool guarded;
        /// <summary>Il nome che la patrona ha messo al re (-1 = nessuno).</summary>
        public int heir = -1;
        /// <summary>Il fatto da cui è partita la rivolta; -1 = non ancora.</summary>
        public int revolt = -1;
        /// <summary>Com'è finita: un re incoronato, una rivolta persa, o un altro finale.</summary>
        public bool crowned, failed, ended;
        /// <summary>Il re incoronato è quello scelto dalla patrona.</summary>
        public bool hers;

        public static int StageAfter(int days) => From.Count(d => days >= d);
        public bool On => since > 0 && !failed && !ended;
        public int Stage(int day) => !On ? None : crowned ? Crowned : revolt >= 0 ? Revolt : Math.Min(Fires, StageAfter(day - since));
    }

    public static partial class Rules
    {
        private const string SignDeed = "simbolo", LinesDeed = "battute", FireDeed = "incendio", CrownDeed = "incoronato", MuteDeed = "zittito", HuntDeed = "maschere", ChangedDeed = "altro-finale", EndedDeed = "storia-finita", SafeDeed = "maschere-cacciate",
            HiddenDeed = "in-salvo";

        /// <summary>Quante persone devono sognare un altro finale, e quanti recitano al massimo.</summary>
        public const int Endings = 3, Reciting = 8;
        /// <summary>Quanti giorni ha chi è stato preso di mira; quanti se ne guadagnano mettendo in fuga chi lo cerca; quanti ne sta via chi si nasconde.</summary>
        public const int Hunt = 5, Stall = 10, Away = 12;

        public static bool OfTale(Deed d) => d.kind == SignDeed || d.kind == LinesDeed || d.kind == FireDeed || d.kind == CrownDeed || d.kind == MuteDeed || d.kind == HuntDeed || d.kind == ChangedDeed || d.kind == EndedDeed || d.kind == SafeDeed || d.kind == HiddenDeed;

        private static bool Dreams(Town t, Person p) => t.Here(p) && p.Adult && p.age >= 18 && !p.guest;

        /// <summary>Ogni mattina, finché la storia gira.</summary>
        private static void Recite(Town t, Fate f)
        {
            var m = t.play;
            if (!m.On || t.day < m.since) return;
            if (m.revolt >= 0 && !m.crowned && !(t.great.on && t.great.deed == m.revolt)) Settle(t);
            if (!m.On) return;
            if (m.changed.Count >= Endings)
            {
                Finale(t);
                return;
            }
            if (t.Quiet(Rivals.Ash) && m.revolt < 0)
            {
                m.since++;
                if (m.hunted >= 0) m.due++;
                return;
            }
            var stage = m.Stage(t.day);
            if (stage >= Play.Lines) Spread(t);
            Stalk(t);
            if (stage > m.told)
            {
                m.told = stage;
                if (stage < Play.Revolt) m.deed = Step(t, f, stage, m).id;
            }
            else if (stage < Play.Revolt && Play.StageAfter(t.day - m.since) >= Play.Revolt) Rise(t);
            else if (stage != Play.Revolt && f.Chance(stage == Play.Fires ? 0.25 : 0.12)) Small(t, f, stage, m);
        }

        /// <summary>Chi recita: tre subito, poi uno ogni pochi giorni. Prima chi il capo non lo sopporta.</summary>
        private static void Spread(Town t)
        {
            var m = t.play;
            m.reciting.RemoveAll(id => !(t.Get(id) is { dead: false, gone: false }));
            var many = Math.Min(Reciting, Endings + Math.Max(0, t.day - m.since - 10) / 5);
            var chief = t.Chief;
            foreach (var p in t.Living.Where(p => Dreams(t, p) && p != chief && !m.reciting.Contains(p.id) && !m.changed.Contains(p.id) && !m.mute.Contains(p.id)).OrderBy(p => chief == null ? 0 : p.Feels(chief)).ThenBy(p => new Fate(t.seed, 0, p.id, 81).Range(0, 1000)).Take(Math.Max(0, many - m.reciting.Count)).ToList())
                m.reciting.Add(p.id);
        }

        private static Person Voice(Town t, Fate f) => f.One(t.play.reciting.Select(t.Get).Where(t.Free).Select(p => (1.0, p)));

        private static Deed Step(Town t, Fate f, int stage, Play m)
        {
            var a = stage == Play.Sign ? Someone(t, f) : Voice(t, f);
            var who = a?.name ?? "Qualcuno";
            switch (stage)
            {
                case Play.Sign:
                    return t.Tell(SignDeed, 5, -1, t.Say(f, $"Su un muro di {t.name} è comparso un segno, fatto con la cenere. {who} l’ha lavato. La mattina dopo era sul muro di fronte, e un po’ più grande.", $"A {t.name} c’è lo stesso segno su undici porte. {who} dice che è una corona. Per gli altri è una mano. È la stessa cosa, a guardarla bene."), a);
                case Play.Lines:
                    return t.Tell(LinesDeed, 5, m.deed, $"In piazza, a {t.name}, {who} ha detto forte: «Il re non ha volto, e per questo vi somiglia». Poi si è scusat{a?.O ?? "o"}, e non sapeva di cosa. Altri due hanno risposto con la battuta dopo.", a);
                default:
                    Burn(a);
                    return t.Tell(FireDeed, 7, m.deed, $"A {t.name} ha preso fuoco una casa. Era quella di {who}, che guardava da fuori e muoveva le labbra. Nella storia, dicono, a questo punto c’è un incendio.", a);
            }
        }

        private static void Burn(Person p)
        {
            if (p != null) p.money /= 2;
        }

        private static void Small(Town t, Fate f, int stage, Play m)
        {
            var a = stage == Play.Sign ? Someone(t, f) : Voice(t, f);
            if (a == null) return;
            if (stage == Play.Sign) t.Tell(SignDeed, 3, m.deed, t.Say(f, $"{a.name} ha trovato il segno sul fondo della propria scodella. Ha mangiato lo stesso, ma piano.", $"{a.name} ha disegnato il segno nella polvere, senza pensarci. Poi si è guardat{a.O} il dito.", $"I bambini giocano a un gioco nuovo. Uno fa il re, e gli altri bruciano. {a.name} li ha mandati a casa."), a);
            else if (stage == Play.Lines) t.Tell(LinesDeed, 3, m.deed, t.Say(f, $"{a.name} ha recitato tre battute mentre comprava le cipolle. Il venditore ha fatto la parte del messaggero.", $"{a.name} parla nel sonno, e fa tutte le voci.", $"{a.name} non è mai stat{a.O} a teatro. Però ieri si è inchinat{a.O}, e qualcuno ha applaudito."), a);
            else if (stage == Play.Fires)
            {
                Burn(a);
                if (t.Chief is { } c) t.Warm(a, c, -1);
                var d = t.Tell(FireDeed, 5, m.deed, t.Say(f, $"È bruciato il fienile di {a.name}. Quando sono arrivati con i secchi, stava ripetendo la battuta del secondo atto.", $"{a.name} ha dato fuoco al proprio letto. Dice che era scritto così, ma non si ricorda dove.", $"Stanotte bruciava una bottega. Nessuno gridava. Aspettavano tutti il proprio turno di parlare, {a.name} per prim{a.O}."), a);
                if (f.Chance(0.3)) Hurt(t, a, d, 8);
            }
            else t.Tell(CrownDeed, 3, m.deed, t.Say(f, $"{a.name} applaude ogni volta che il re esce di casa. Applaudono tutti. Nessuno vuole smettere per prim{a.O}.", $"{a.name} ha chiesto quando finisce lo spettacolo. Gli hanno risposto con una battuta.".Replace("Gli hanno", a.E("Gli hanno", "Le hanno"))), a);
        }

        /// <summary>Il quarto atto: la rivolta, con chi recita da una parte e il capo dall'altra. Se c'è già un evento enorme, aspetta che finisca.</summary>
        private static void Rise(Town t)
        {
            var m = t.play;
            var chief = t.Chief;
            if (t.great.on || chief == null || !t.Here(chief)) return;
            var cast = m.reciting.Select(t.Get).Where(p => t.Here(p) && p != chief).OrderByDescending(p => p.Fight).ThenBy(p => p.id).ToList();
            var lead = t.Get(m.heir) is { } h && t.Here(h) && h != chief ? h : cast.FirstOrDefault();
            if (lead == null) return;
            var rebels = new[] { lead }.Concat(cast.Where(p => p != lead)).Concat(Haters(t, chief).Where(p => p != lead && !cast.Contains(p) && !m.changed.Contains(p.id))).Take(Reciting + 1).ToList();
            // Chi ha sognato un altro finale non recita, ma non si mette nemmeno in mezzo.
            var loyal = new[] { chief }.Concat(t.Living.Where(p => p.Adult && t.Here(p) && p != chief && !rebels.Contains(p) && !m.changed.Contains(p.id) && (p.job == "guardia" || p.Feels(chief) >= 5)).Take(6)).ToList();
            var d = t.Tell("rivolta", 10, m.deed, $"A {t.name} è cominciato il quarto atto. {lead.name} è salit{lead.O} su un tavolo con una corona di cenere in mano, e la piazza sapeva già tutte le battute. {chief.name} ha chiuso la porta di casa. Era scritto anche quello.", rebels.Concat(loyal).ToArray());
            Begin(t, "rivolta", rebels, loyal, d);
            (m.revolt, m.told, m.deed) = (d.id, Play.Revolt, d.id);
        }

        /// <summary>La rivolta non c'è più: o il capo è caduto, e c'è un re, o la storia si è fermata al quarto atto.</summary>
        private static void Settle(Town t)
        {
            var m = t.play;
            var g = t.great;
            Person lead = t.Get(g.ours[0]), was = t.Get(g.theirs[0]);
            var fell = t.deeds.Skip(m.revolt).Any(d => d.kind == "capo-caduto" && d.cause == m.revolt);
            // Il capo è morto alla barricata, o è scappato: il trono è vuoto, e chi l'ha voluto è ancora qui.
            if (!fell && (was.dead || was.gone) && t.Here(lead))
            {
                Crown(t, lead, was);
                fell = true;
            }
            if (!fell)
            {
                m.failed = true;
                m.reciting.Clear();
                t.Tell(EndedDeed, 6, m.revolt, $"A {t.name} hanno lavato i muri. Chi recitava si è fermato a metà di una battuta, e nessuno ha suggerito il resto.");
                return;
            }
            (m.crowned, m.told, m.hers) = (true, Play.Crowned, t.chief == m.heir);
            var king = t.Chief ?? lead;
            m.deed = t.Tell(CrownDeed, 10, m.revolt, $"{king.name} è re di {t.name}. La corona è di cenere, e tiene la forma. " + (m.hers ? "Quando gli hanno chiesto il nome, ha detto quello giusto, e si è toccato la nuca come se qualcosa tirasse.".Replace("gli hanno", king.E("gli hanno", "le hanno")).Replace("toccato", "toccat" + king.O) : "La gente si è inchinata tutta insieme, e poi si è guardata le ginocchia."), king).id;
        }

        // ---------------------------------------------------------------- un altro finale

        /// <summary>Stanotte può ancora cambiare la storia, se la recita.</summary>
        public static bool Recites(Town t, Person p) => t.play.On && t.play.reciting.Contains(p.id);

        /// <summary>Ha sognato un altro finale, e da domani lo racconta.</summary>
        public static Deed Rewrite(Town t, Person p, int night)
        {
            var m = t.play;
            m.night = night;
            m.reciting.Remove(p.id);
            m.changed.Add(p.id);
            var left = Endings - m.changed.Count;
            return t.Tell(ChangedDeed, 5, m.deed, $"{p.name} racconta la storia in un altro modo, a {t.name}. Finisce presto, e nessuno brucia. " + (left > 0 ? "Qualcuno si è fermato ad ascoltare, con la battuta vecchia ancora in bocca." : "E adesso la raccontano così anche gli altri."), p);
        }

        /// <summary>Il re della storia adesso ha un nome.</summary>
        internal static void Name(Town t, Person heir, int night) => (t.play.heir, t.play.night) = (heir.id, night);

        /// <summary>Tre persone bastano: la storia nuova è più corta, e gira più in fretta.</summary>
        private static void Finale(Town t)
        {
            var m = t.play;
            var king = m.crowned ? t.Chief : null;
            var d = t.Tell(EndedDeed, 9, m.deed, king != null ? $"A {t.name} qualcuno ha detto l’ultima battuta, quella nuova. {king.name} si è tolt{king.O} la corona, si è pulit{king.O} le mani dalla cenere, e ha chiesto chi comanda. Nessuno lo sapeva."
                : t.great.on && t.great.deed == m.revolt ? $"Alla barricata di {t.name} uno ha detto l’ultima battuta, quella nuova. Gli altri hanno guardato i tavoli, e li hanno riportati in locanda."
                : $"A {t.name} la storia è finita. Tutti si ricordano il finale, ed è una cosa piccola. I segni sui muri sono venuti via con la pioggia.", king);
            if (t.great.on && t.great.deed == m.revolt)
            {
                foreach (var a in t.great.ours.Select(t.Get)) foreach (var b in t.great.theirs.Select(t.Get)) t.Warm(a, b, 3);
                Close(t, d);
            }
            if (king != null)
            {
                king.job = "ex capo";
                t.chief = -1;
            }
            (m.ended, m.crowned, m.hers, m.hunted) = (true, false, false, -1);
            m.reciting.Clear();
        }

        // ---------------------------------------------------------------- chi viene a farli tacere

        /// <summary>A chi ha un altro finale prima o poi bussa qualcuno con una maschera. Uno alla volta.</summary>
        private static void Stalk(Town t)
        {
            var m = t.play;
            if (t.Get(m.hunted) is { } p)
            {
                if (!m.changed.Contains(p.id) || p.dead || p.gone) m.hunted = -1;
                else if (t.day >= m.due && !m.guarded && t.Here(p))
                {
                    m.hunted = -1;
                    m.changed.Remove(p.id);
                    m.mute.Add(p.id);
                    var d = t.Tell(MuteDeed, 7, m.threat, $"{p.name} non parla più. Non è ferit{p.O}: apre la bocca, e aspetta che qualcuno gli suggerisca. Il finale nuovo, a {t.name}, lo sapeva {p.Lui}.".Replace("gli suggerisca", p.E("gli suggerisca", "le suggerisca")), p);
                    Hurt(t, p, d, 20);
                }
                return;
            }
            var next = m.changed.Where(id => !m.safe.Contains(id)).Select(t.Get).FirstOrDefault(x => t.Here(x));
            if (next == null) return;
            (m.hunted, m.due) = (next.id, t.day + Hunt);
            m.threat = t.Tell(HuntDeed, 6, m.deed, $"Davanti alla casa di {next.name}, a {t.name}, ci sono tre persone con la maschera. Non fanno niente. Aspettano che {next.Lui} sbagli una battuta.", next).id;
        }
    }
}
