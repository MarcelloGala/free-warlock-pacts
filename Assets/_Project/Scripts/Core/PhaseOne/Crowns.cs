using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una grande città oltre Altamura: chi ci deve qualcosa, e se è già della patrona. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class CrownState
    {
        public string id = "";
        /// <summary>I fili in mano alla patrona: un mestiere (<see cref="Folk.Id"/>), un abitante (<see cref="Residents.Voice"/>), un altro warlock o un ricordo. E l'ultimo che si è strappato.</summary>
        public List<string> threads = new List<string>();
        public string torn = "";
        /// <summary>Chi comanda, come voce: lo si decide quando parte l'ordine. Dopo la conquista è il sovrano ai suoi ordini.</summary>
        public string ruler = "";
        /// <summary>Quello che comanda è il re incoronato nella storia del Re di Cenere, con il nome scelto dalla patrona.</summary>
        public bool named;
        /// <summary>Sul trono c'è qualcuno di nuovo, messo dalla patrona.</summary>
        public bool fresh;
        /// <summary>L'ordine è già pagato: se va male, riprovarci non costa altro. E Fosco ha ubbidito controvoglia.</summary>
        public bool paid, forced;
        public int failed;
        public bool taken;
        /// <summary>Il giorno in cui è stata presa, e l'ultimo in cui il suo nido ha reso.</summary>
        public int day, nestDay;
    }

    /// <summary>
    /// Le grandi città dopo Altamura. Si prendono da dentro, come i paesini: chi il gruppo aiuta resta legato a un filo, e con tre fili la patrona può dare
    /// l'ordine. Il filo lasciato da un Lord rivale conta come gli altri, e nel palazzo aiuta più degli altri. Dopo lo scontro si decide chi si siede sul
    /// trono. A cinque città, Altamura compresa, la patrona ha vinto (<see cref="Ages"/>). I numeri da ritoccare sono tutti qui e in <see cref="CrownFight"/>.
    /// </summary>
    public static class Crowns
    {
        /// <summary>Quanti fili servono per l'ordine, e quanti lavori prendono al massimo in una sosta finché non bastano.</summary>
        public const int Needed = Villages.Needed, Jobs = Villages.Jobs;
        /// <summary>L'ordine costa di più a ogni grande città già presa, dopo Altamura.</summary>
        private const int Dearer = 4;
        /// <summary>Quanto Potere torna quando è presa, e quanto in più se sono entrati dal portone.</summary>
        public const int Reward = 5, Watched = 3;
        /// <summary>Quanto rende al giorno il nido, se comanda ancora chi c'era, o se comanda chi hai scelto tu; e quanto Sospetto costa cambiarlo.</summary>
        public const int Old = 2, New = 3, Gossip = 3;

        /// <summary>I fili che non sono di un abitante: quello di un altro warlock comincia così, e quello rimasto da prima dei cento anni è questo.</summary>
        internal const string Guest = "warlock:", Memory = "ricordo";

        // ---------------------------------------------------------------- quali sono

        /// <summary>È una delle grandi città che si prendono così: tutte tranne Altamura.</summary>
        public static bool Is(string id) => CrownTales.Rulers.Any(r => r.City == id);
        public static string Name(string id) => CrownTales.Of(id).CityName;

        public static CrownState Find(PhaseOneState s, string id) => s.crowns.Find(c => c.id == id);
        /// <summary>Com'è messa questa città: se non ci hanno ancora fatto niente è una pagina bianca, che non si salva.</summary>
        public static CrownState Look(PhaseOneState s, string id) => Find(s, id) ?? new CrownState { id = id };

        private static CrownState Open(PhaseOneState s, string id)
        {
            var c = Find(s, id);
            if (c == null) s.crowns.Add(c = new CrownState { id = id });
            return c;
        }

        public static bool Taken(PhaseOneState s, string id) => Find(s, id) is { taken: true };
        /// <summary>Quante grandi città ha la patrona, Altamura compresa.</summary>
        public static int Held(PhaseOneState s) => (s.siege.taken ? 1 : 0) + s.crowns.Count(c => c.taken);
        /// <summary>La sua scheda sulla mappa parla di fili e di ordini: da quando Altamura è caduta, o da quando lì qualcuno è già legato.</summary>
        public static bool Known(PhaseOneState s, string id) => Is(id) && City.Open(s) && (s.siege.taken || Fili(s, id) > 0);
        /// <summary>Lì c'è ancora qualcuno da conoscere.</summary>
        public static bool Unsettled(PhaseOneState s, string id) => Is(id) && s.siege.taken && !Taken(s, id) && Fili(s, id) < Needed;

        // ---------------------------------------------------------------- i fili

        /// <summary>Di quale Lord rivale è il filo che la patrona ha qui; null se non ce n'è.</summary>
        public static string Rival(PhaseOneState s, string id) => Devourer.Threads(s, id) > 0 ? Rivals.Hunger : AshKing.Threads(s, id) > 0 ? Rivals.Ash : Warden.Threads(s, id) > 0 ? Rivals.Stone : null;

        /// <summary>Quanti fili ci sono qui, con quello preso a un rivale.</summary>
        public static int Fili(PhaseOneState s, string id) => Look(s, id).threads.Count + (Rival(s, id) != null ? 1 : 0);

        /// <summary>Un lavoro è finito: se chi l'ha chiesto non ha niente da ridire, da oggi gli deve qualcosa.</summary>
        internal static void Bind(PhaseOneState s, string town, string giver, int regard)
        {
            if (regard >= 0) Tie(s, town, giver, $"A {(Is(town) ? Name(town) : "")} {Who(giver)} vi deve un favore. È un filo, e lo tieni tu");
        }

        /// <summary>Un altro warlock ha fatto un buon lavoro qui: uno dei fili può essere suo.</summary>
        internal static void Vouch(PhaseOneState s, PactedState p)
        {
            if (Is(p.city) && !Look(s, p.city).threads.Any(t => t.StartsWith(Guest, StringComparison.Ordinal))) Tie(s, p.city, Guest + p.who, $"A {Name(p.city)} qualcuno deve un favore a {Cast.True(p.who)}. È un filo, e lo tieni tu");
        }

        private static void Tie(PhaseOneState s, string town, string thread, string note)
        {
            if (!Is(town) || !City.Open(s) || Taken(s, town) || Fili(s, town) >= Needed || Look(s, town).threads.Contains(thread)) return;
            Open(s, town).threads.Add(thread);
            s.notes.Add(note);
        }

        /// <summary>Chi è legato a questo filo, in mezzo a una frase.</summary>
        internal static string Who(string thread) => thread == Memory ? "qualcuno che si ricorda di te" : thread.StartsWith(Guest, StringComparison.Ordinal) ? Cast.True(thread.Substring(Guest.Length)) : Residents.NameOf(thread) ?? Folk.Find(thread).The;

        private static bool Person(string thread) => thread != Memory && !thread.StartsWith(Guest, StringComparison.Ordinal);

        /// <summary>In che modo aiuta nel palazzo.</summary>
        internal static Villages.Help HelpOf(string thread) => thread == Memory ? Villages.Help.Sleepy : thread.StartsWith(Guest, StringComparison.Ordinal) ? Villages.Help.Fewer
            : Residents.NameOf(thread) is { } name ? (Villages.Help)(name.Sum(c => c) % 4) : Villages.HelpOf(thread);

        internal static int Helping(CrownState c, Villages.Help help) => c.threads.Count(t => HelpOf(t) == help);

        // ---------------------------------------------------------------- l'ordine

        public static int Price(PhaseOneState s, string id) => Look(s, id).paid ? 0 : Relic.PriceNow(s) + Dearer * s.crowns.Count(c => c.taken);

        /// <summary>L'ordine è partito, e non è ancora finita.</summary>
        public static CrownState Ordered(PhaseOneState s) => Is(s.world.order) ? Open(s, s.world.order) : null;

        /// <summary>Questa città è già di un Lord rivale.</summary>
        private static bool Lost(PhaseOneState s, string id) => s.devourer.taken.Contains(id) || s.ashKing.taken.Contains(id) || s.warden.taken.Contains(id);

        /// <summary>Perché adesso non si può ordinare di prenderla; null se si può.</summary>
        public static string WhyNot(PhaseOneState s, string id)
        {
            if (!Is(id)) return "Non è una grande città.";
            if (Taken(s, id)) return "È già tua.";
            if (s.world.order == id) return "L’ordine è dato.";
            if (!s.siege.taken) return "Prima Altamura.";
            if (s.world.order.Length > 0) return "Prima finiscono con l’ordine di adesso.";
            if (Lost(s, id)) return "Qui comanda già qualcuno come te. Prima va liberata.";
            var fili = Fili(s, id);
            if (fili < Needed) return $"Fili in mano tua: {fili} su {Needed}.";
            var price = Price(s, id);
            return s.power < price ? City.Short(price - s.power) : null;
        }

        /// <summary>Il giocatore dà l'ordine. Falso se non si può.</summary>
        public static bool Order(PhaseOneState s, string id)
        {
            if (WhyNot(s, id) != null) return false;
            var c = Open(s, id);
            if (!c.paid)
            {
                c.forced = Relic.Unwillingly(s);
                s.power -= Price(s, id);
                c.paid = true;
                if (c.forced) Relic.Mark(s);
            }
            // Dove la storia del Re di Cenere è finita come volevi tu, sul trono c'è chi hai scelto.
            var king = Rival(s, id) == Rivals.Ash && Residents.Find(s, id) is { } t && t.town.Chief is { } chief ? Residents.Voice(id, chief) : null;
            (c.ruler, c.named) = (king ?? CrownTales.Of(id).Voice, king != null);
            s.world.order = id;
            s.notes.Add($"Hai dato l’ordine di prendere {Name(id)}" + (c.forced ? ". Fosco ha ubbidito controvoglia, e gli è rimasto un segno" : ""));
            return true;
        }

        // ---------------------------------------------------------------- com'è andata

        /// <summary>Da dove entrano: dalle cucine una guardia dorme, dal portone li vedono tutti. E chi resta sul trono.</summary>
        public const string ByKitchen = "citta-cucine", ByDoor = "citta-portone", Kept = "citta-tenuto", Crowned = "citta-nuovo";
        private static readonly string[] Passing = { ByKitchen, ByDoor, Kept, Crowned };

        public static float StartHour(PhaseOneState s) => s.Has(ByDoor) ? 11 : 23;

        /// <summary>Lo scontro è finito. Se è andata male l'ordine cade, resta pagato, e un filo si strappa.</summary>
        internal static void Close(PhaseOneState s, bool won)
        {
            var c = Ordered(s);
            if (won || c == null) return;
            c.failed++;
            c.torn = c.threads.Count > 0 ? c.threads[c.threads.Count - 1] : "";
            c.threads.Remove(c.torn);
            if (!s.spared) s.day += 2;
            Plea.Fell(s, CrownTales.Fell);
            s.world.order = "";
            s.world.jobs = 0;
            s.facts.RemoveAll(Passing.Contains);
            s.notes.Add($"L’ordine di prendere {Name(c.id)} è finito male" + (c.torn.Length > 0 ? ", e si è strappato un filo" : ""));
        }

        /// <summary>Chi può salire sul trono al posto di chi c'era: il primo che gli deve qualcosa. Null se non c'è nessuno che viva lì.</summary>
        public static string Heir(CrownState c) => c.threads.Find(Person);

        /// <summary>Quanto Potere torna adesso che è presa.</summary>
        public static int Gain(PhaseOneState s) => Reward + (s.Has(ByDoor) ? Watched : 0);
        public static int PerDay(CrownState c) => c.fresh ? New : Old;
        /// <summary>Quanto rendono in un giorno tutte insieme.</summary>
        public static int Yield(PhaseOneState s) => s.crowns.Where(c => c.taken).Sum(PerDay);

        /// <summary>Il nido è sotto al trono: la città è della patrona. Rende quanto Potere è tornato.</summary>
        public static int Take(PhaseOneState s)
        {
            var c = Ordered(s);
            if (c == null) return 0;
            var gain = Gain(s);
            s.power += gain;
            (c.taken, c.day, c.nestDay) = (true, s.day, s.day);
            if (s.Has(Crowned) && Heir(c) is { } heir)
            {
                (c.fresh, c.ruler) = (true, heir);
                Keepsakes.Suspect(s, c.id, Gossip);
            }
            // Chi ci stava lavorando va a cercarsi un'altra città.
            Devourer.Leave(s, c.id);
            AshKing.Leave(s, c.id);
            Warden.Leave(s, c.id);
            s.world.order = "";
            s.facts.RemoveAll(Passing.Contains);
            s.notes.Add($"{Name(c.id)} è tua, la {CrownTales.Count(Held(s))} grande città. {(c.fresh ? "Sul trono hai messo " + Who(c.ruler) : "Sul trono c’è ancora chi c’era")}");
            return gain;
        }

        /// <summary>I nidi delle grandi città rendono come gli altri, ogni giorno.</summary>
        internal static void Collect(PhaseOneState s)
        {
            foreach (var c in s.crowns.Where(c => c.taken && c.nestDay < s.day))
            {
                s.power += (s.day - c.nestDay) * PerDay(c);
                c.nestDay = s.day;
            }
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>Come va con questa città, per la sua scheda sulla mappa e per il diario.</summary>
        public static List<string> Report(PhaseOneState s, string id)
        {
            var c = Look(s, id);
            var l = new List<string>();
            if (c.taken)
            {
                l.Add($"È tua, e la {(c.fresh ? "governa chi hai scelto tu" : "governa ancora chi c’era")}. Il nido sotto al trono rende {PerDay(c)} di Potere al giorno.");
                l.Add(CrownTales.Since(c));
                return l;
            }
            var fili = Fili(s, id);
            l.Add(Rival(s, id) == Rivals.Ash ? "Comanda un re uscito da una storia. Il nome l’hai scelto tu." : CrownTales.Of(id).Who);
            l.Add($"Fili in mano tua: {fili} su {Needed}." + (fili < Needed ? " Un filo è qualcuno di qui che ci deve un favore." : ""));
            if (Rival(s, id) is { } lord) l.Add(CrownTales.Gift(lord));
            l.AddRange(c.threads.Select(CrownTales.Effect));
            if (s.world.order == id) l.Add("L’ordine è dato: la prenderanno.");
            else if (c.paid) l.Add("L’ordine lo hai già pagato: ridarlo non costa niente.");
            return l;
        }
    }

    /// <summary>Lo scontro nella sala del trono di una grande città: chi comanda, le sue guardie, e cosa cambiano i fili.</summary>
    public static class CrownFight
    {
        private static readonly Spot[] PartyAt = { new Spot(-0.8f, 2.4f), new Spot(1.4f, 2.4f), new Spot(-2.2f, 3.2f) };
        public static readonly Spot RulerAt = new Spot(0, -2.2f);
        private static readonly Spot[] GuardsAt = { new Spot(-1.8f, -0.6f), new Spot(1.8f, -0.6f), new Spot(-3.6f, -1.6f), new Spot(3.6f, -1.6f) };
        /// <summary>La vita di tutti, e quanto cresce per ogni grande città già presa dopo Altamura: chi resta si prepara.</summary>
        private const int RulerHp = 70, GuardHp = 33;
        private const float Warier = 0.05f;
        /// <summary>Quanti turni dorme una guardia, e quanti ce ne mette a muoversi chi il Custode aveva fermato.</summary>
        private const int Nap = 3, Stiff = 6;

        public static List<Fighter> Party(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), PartyAt[0]), PhaseOneState.Put(s.Ottavia(), PartyAt[1]) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), PartyAt[2]));
            return all;
        }

        private static Fighter Ruler(CrownState c, string rival)
        {
            var f = Bestiary.Guard(c.ruler, Cast.True(c.ruler), RulerHp, c.ruler);
            f.weapon = c.named ? "la spada di scena" : CrownTales.Of(c.id).Weapon;
            f.damageDie = 10;
            f.damageBonus = 4;
            f.toHit = 7;
            f.armor = 15;
            f.weight = 3;
            f.will = 2;
            f.yields = 10;
            // Il re con il nome scelto da te sa già come va a finire.
            if (rival == Rivals.Ash) f.yields = RulerHp / 2;
            return f;
        }

        public static List<Fighter> Foes(PhaseOneState s)
        {
            var c = Crowns.Ordered(s);
            var rival = Crowns.Rival(s, c.id);
            var race = CrownTales.Of(c.id).Race;
            var guards = new List<Fighter>
            {
                Bestiary.Guard("guardia1", "Guardia del portone", GuardHp, $"avv-guerriero-{race}-m"), Bestiary.Guard("guardia2", "Guardia che voleva fare altro", GuardHp, $"avv-guerriero-{race}-f"),
                Bestiary.Archer("guardia3", "Arciera della galleria", GuardHp - 12, $"avv-ranger-{race}-f"), Bestiary.Guard("guardia4", "Guardia di riserva", GuardHp - 6, $"avv-barbaro-{race}-m")
            };
            guards[0].weapon = guards[1].weapon = guards[3].weapon = "la spada";
            // Chi è stato mandato via: ma due restano sempre.
            for (var gone = Crowns.Helping(c, Villages.Help.Fewer) + (rival == Rivals.Ash || rival == Rivals.Stone ? 1 : 0); gone > 0 && guards.Count > 2; gone--) guards.RemoveAt(guards.Count - 1);
            for (var i = 0; i < guards.Count; i++) PhaseOneState.Put(guards[i], GuardsAt[i]);
            foreach (var g in guards.Take(Crowns.Helping(c, Villages.Help.Sleepy) + (s.Has(Crowns.ByKitchen) ? 1 : 0))) g.asleep = Nap;
            if (rival == Rivals.Stone) guards[guards.Count - 1].asleep = Stiff;
            var weak = Crowns.Helping(c, Villages.Help.Weak) + (rival == Rivals.Hunger ? 3 : 0);
            var blunt = Crowns.Helping(c, Villages.Help.Blunt) > 0;
            foreach (var g in guards)
            {
                g.hp = g.maxHp = (int)Math.Round(g.maxHp * Math.Pow(0.87, weak));
                g.toHit -= weak;
                g.brittle = blunt && !g.archer;
            }
            var tough = 1 + Warier * s.crowns.Count(o => o.taken);
            var all = guards.Prepend(PhaseOneState.Put(Ruler(c, rival), RulerAt)).ToList();
            foreach (var f in all) f.hp = f.maxHp = (int)Math.Round(f.maxHp * tough);
            return all;
        }
    }
}
