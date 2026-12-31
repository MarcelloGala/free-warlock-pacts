using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>La caccia in corso: chi l'ha chiamata, chi cercano, e a che punto sono. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class HuntState
    {
        /// <summary>Uno dei nomi in <see cref="Hunt"/>; vuoto = nessuno ha chiamato nessuno.</summary>
        public string phase = "";
        /// <summary>Il paese che li ha chiamati, il warlock che cercano, e dove sono gli eroi quando stanno fermi.</summary>
        public string town = "", prey = "", at = "";
        /// <summary>La strada di adesso; da quando fanno quello che fanno, e fino a quando, in ore dall'inizio della partita (<see cref="Clock.Now"/>).</summary>
        public List<string> route = new List<string>();
        public float since, until;
        /// <summary>Il giorno in cui si sono messi a cercarlo, e quello prima del quale nessun paese ne chiama altri.</summary>
        public int started, quiet;
        /// <summary>Chi c'è (<see cref="Hunter.Id"/>), quante volte sono già tornati, e se nel paese se ne parla.</summary>
        public List<string> party = new List<string>();
        public int returns;
        public bool rumour;
        /// <summary>Il warlock chiamato in aiuto; e quando arrivano i soldati mandati a proteggere la preda.</summary>
        public string ally = "";
        public float guardsAt;
        /// <summary>Com'è andato l'ultimo scontro: chi è morto, chi è scappato, chi è rimasto a terra davanti a Fosco.</summary>
        public bool won;
        public List<string> fell = new List<string>(), ran = new List<string>();
        public string last = "";
        /// <summary>I morti di tutte le cacce, e chi ha accettato un patto.</summary>
        public List<string> dead = new List<string>();
        public List<SwornHunter> sworn = new List<SwornHunter>();
    }

    /// <summary>Un eroe battuto che ha accettato un patto: resta nel paese che lo aveva chiamato, e racconta che è tutto a posto.</summary>
    [Serializable]
    public sealed class SwornHunter
    {
        public string id = "", town = "";
    }

    /// <summary>Un eroe che si può chiamare. Il disegno è uno di quelli degli avventurieri che ci sono già.</summary>
    public sealed class Hunter
    {
        public string Id, Name, Class, Race;
        public bool Female;
        /// <summary>Come si presenta, come torna se è scappato, cosa dice quando è a terra, e cosa risponde a un patto.</summary>
        public string Hello, Again, Beaten, Signs;

        /// <summary>Faccia e nome, come per gli abitanti (vedi <see cref="Residents.Voice"/>).</summary>
        public string Voice => $"{Residents.Prefix}avv-{Class}-{Race}-{(Female ? "f" : "m")}:{Name}";
        public string O => Female ? "a" : "o";
    }

    /// <summary>
    /// Gli eroi. Quando in un paese il Sospetto è pieno la gente scrive a qualcuno di bravo: arrivano dopo giorni, fanno domande, poi camminano davvero
    /// sulla mappa dietro al warlock di quel posto. La patrona può mandargli i suoi soldati o un altro warlock. Se gli eroi perdono qualcuno muore, gli altri
    /// scappano e tornano più forti; se vincono credono che sia finita, e il paese smette di parlarne. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Hunt
    {
        /// <summary>Le fasi: la lettera è partita, fanno domande in paese, lo cercano, sono dove è lui, si combatte, sono scappati e torneranno.</summary>
        public const string Called = "chiamati", Asking = "domande", March = "caccia", Gate = "alla-porta", Duel = "scontro", Away = "scappati";

        /// <summary>In quanti arrivano, e in quanti almeno tornano.</summary>
        public const int Party = 4, Again = 3;
        /// <summary>Quante ore ci mettono ad arrivare, almeno, e quante ne passano a fare domande.</summary>
        public const float Answer = 120, Questions = 72;
        /// <summary>Quanti giorni lo cercano prima di stancarsi, dopo quanti chi è scappato torna, e quante volte al massimo.</summary>
        public const int Patience = 40, Grudge = 30, Returns = 2;
        /// <summary>Quanti giorni di pace dopo una caccia finita.</summary>
        public const int Peace = 30;
        /// <summary>Il Sospetto del paese dopo che gli eroi hanno perso, e dopo che hanno vinto.</summary>
        public const int AfterFear = 6, AfterRelief = 2;
        /// <summary>Quante volte su cento muore chi cade, oltre al primo che non si salva mai.</summary>
        private const int Mortal = 40;
        /// <summary>Quanta vita hanno rispetto alle schede qui sotto, e quanta in più ogni volta che tornano.</summary>
        public const float Tough = 0.44f, Angrier = 0.15f;
        /// <summary>Quelli che vanno con dei ribelli lo fanno gratis: a che livello, e con quanta vita rispetto alle schede.</summary>
        private const int Willing = 3;
        private const float Eager = 0.8f;
        /// <summary>Quanti soldati si possono mandare, quanto costa chiamare un altro warlock, e quanto offrire un patto.</summary>
        public const int Guards = 3, Summons = 2, Pact = 4;
        /// <summary>Quanto sale il Sospetto se in paese vedono una creatura.</summary>
        public const int Seen = 2;
        /// <summary>A che distanza ci si vede per strada, in unità di mappa.</summary>
        private const float Sight = 4;
        /// <summary>Di giorno, tra queste ore, si presentano alla porta.</summary>
        private const float From = 7, To = 20;

        private static Hunter H(string id, string name, string cls, string race, bool female, string hello, string again, string beaten, string signs) =>
            new Hunter { Id = id, Name = name, Class = cls, Race = race, Female = female, Hello = hello, Again = again, Beaten = beaten, Signs = signs };

        public static readonly Hunter[] All =
        {
            H("aldobrando", "Aldobrando", Classes.Paladin, "umani", false, "In nome della luce, arrenditi. Se vuoi pensarci, ti do il tempo di un salmo. È corto.", "Ho perso un salmo e due amici. Il salmo lo so a memoria.",
                "Avevo preparato anche il discorso per quando si vince.", "Giuro. Mi hanno insegnato a farlo bene, e adesso non so più a chi lo facevo."),
            H("ginevra", "Ginevra", Classes.Paladin, "elfi", true, "Ho ucciso undici come te. Tenevo il conto su un ramo, ma è finito il ramo.", "Ho preso un ramo più lungo. Il primo segno è tuo.",
                "Dodici. Pazienza. Era un bel ramo.", "Ho trecento anni davanti. Era ora che qualcuno mi dicesse cosa farne."),
            H("torvaldo", "Torvaldo", Classes.Fighter, "nani", false, "Pagano a testa. Tu ne hai una sola, quindi facciamo in fretta.", "La volta scorsa non mi hanno pagato. Questa la faccio gratis.",
                "Non dire alla gilda quanto ci ho messo a cadere.", "Paga fissa? Dove si firma?"),
            H("mirta", "Mirta", Classes.Fighter, "umani", true, "Siamo venuti per il mostro. Sei tu? Mi aspettavo qualcosa di più alto.", "Adesso so quanto sei alto. Ho portato una spada della misura.",
                "Mia madre voleva che facessi la sarta.", "Fili, hai detto? Da me volevano proprio questo. Mia madre sarà contenta."),
            H("sbrega", "Sbrega", Classes.Barbarian, "orchi", true, "Mi hanno spiegato il piano due volte. Io comincio.", "Questa volta il piano l’ho fatto io. È uguale, ma più forte.",
                "Il piano non diceva niente di questo.", "Nel nuovo piano ci sei tu? Allora va bene."),
            H("orso-pio", "Pio", Classes.Barbarian, "umani", false, "Scusate il disturbo. Adesso urlo.", "Scusate, di nuovo. Urlo più forte, questa volta.",
                "Mi scuso per il sangue. È quasi tutto mio.", "Se si può essere gentili anche da voi, accetto. Grazie. Scusate."),
            H("lisandro", "Lisandro", Classes.Ranger, "elfi", false, "Lasci impronte come una mandria. È stato quasi offensivo.", "Ho seguito le tue impronte anche in sogno. Lì andavano su per i muri.",
                "Strano. Per terra ci sono solo le mie, di impronte.", "Ti ho seguito per tutta la contea. Tanto vale continuare."),
            H("fulvia", "Fulvia", Classes.Ranger, "tiefling", true, "Fermo lì. La prima freccia è di cortesia, le altre no.", "Ho finito la cortesia. Mi restano le frecce.",
                "Potevo scegliere la caccia al cinghiale.", "Con il cinghiale nessuno mi ha mai offerto niente."),
            H("ottone", "Ottone", Classes.Cleric, "nani", false, "Ho già benedetto la fossa. Ti conviene usarla, che poi scade.", "La fossa è scaduta. Ne ho benedetta una più larga.",
                "Il mio dio sta guardando da un’altra parte. Lo fa spesso.", "Il mio non mi rispondeva da anni. Tu almeno parli."),
            H("serafina", "Serafina", Classes.Cleric, "halfling", true, "Dopo ti curo, promesso. È il dopo che non ti piacerà.", "Ho curato tutti quelli che hai ferito. Ci ho messo un mese, e ho pensato a te ogni giorno.",
                "Curo tutti io, qui. E adesso, scusate, chi cura me?", "Va bene. Però il segno me lo fai dove non si vede, che ho i pazienti."),
            H("anselmo", "Anselmo", Classes.Wizard, "umani", false, "Creatura del buio, ho letto tutto su di te. Tranne l’ultimo capitolo.", "Ho letto l’ultimo capitolo. L’ho anche corretto.",
                "Interessante. Doloroso, ma interessante.", "Accetto, ma voglio poter prendere appunti."),
            H("clelia", "Clelia", Classes.Bard, "gnomi", true, "Ho già scritto la ballata. Nella terza strofa muori, quindi per favore collabora.", "La ballata è piaciuta così poco che sono tornata a cambiare il finale.",
                "Fermi tutti. Come fa rima, «sconfitta»?", "Una ballata su chi ha perso e poi è rimasto. Questa non l’ha ancora scritta nessuno.")
        };

        public static Hunter Find(string id) => Array.Find(All, h => h.Id == id);
        internal static List<Hunter> Here(PhaseOneState s) => s.hunt.party.Select(Find).Where(h => h != null).ToList();
        /// <summary>Stanno cercando qualcuno, e si vedono sulla mappa.</summary>
        public static bool Hunting(PhaseOneState s) => s.hunt.phase == March || s.hunt.phase == Gate;
        /// <summary>Chi cercano, per nome.</summary>
        public static string Prey(PhaseOneState s) => Cast.Name(s.hunt.prey);

        // ---------------------------------------------------------------- il tempo passa

        /// <summary>La caccia all'ora di adesso.</summary>
        internal static void Tick(PhaseOneState s, WorldMap map, List<string> told)
        {
            var h = s.hunt;
            var now = Clock.Now(s);
            if (h.phase.Length == 0)
            {
                if (s.day >= h.quiet && s.towns.Find(t => t.suspicion >= Residents.Full) is { } t1) Call(s, map, t1.id);
                return;
            }
            if (h.phase == Duel)
            {
                // Lo scontro lo chiude chi lo combatte. Se non c'è nessuno a combatterlo, si riparte a cercare.
                if (Fighting(s)) return;
                Set(h, Gate, now, now);
            }
            if (h.phase == Called && now >= h.until) Set(h, Asking, h.until, h.until + Questions);
            if ((h.phase == Asking || h.phase == Away) && now >= h.until) Depart(s, map, told);
            if (!Hunting(s)) return;
            if (s.day - h.started > Patience)
            {
                told.Add($"Gli eroi chiamati da {map.Get(h.town).Name} si sono stancati di cercare {Prey(s)}. Al paese hanno detto che era una volpe");
                Over(s, AfterFear);
                return;
            }
            // Se quello che cercavano è morto, resta l'altro.
            if (h.prey != Cast.Fosco && Bands.Find(s, h.prey) == null) h.prey = Cast.Fosco;
            if (h.phase == March && now < h.until) return;
            if (h.phase == March)
            {
                h.at = h.route.Count > 0 ? h.route[h.route.Count - 1] : h.at;
                h.route.Clear();
            }
            if (!There(s))
            {
                Follow(s, map, now);
                return;
            }
            if (h.phase != Gate)
            {
                Set(h, Gate, now, now);
                told.Add($"Gli eroi sono a {map.Get(h.at).Name}, e chiedono di {Prey(s)}. È lì");
            }
            if (Bands.Find(s, h.prey) is { } p && Bands.Challenge(p)) h.phase = Duel;
        }

        private static void Set(HuntState h, string phase, float since, float until) => (h.phase, h.since, h.until) = (phase, since, until);

        /// <summary>C'è davvero uno scontro, o una scena, che porta avanti la sfida.</summary>
        private static bool Fighting(PhaseOneState s) => s.hunt.prey == Cast.Fosco ? s.step == Steps.Cacciatori || s.step == Steps.ScontroCacciatori || s.step == Steps.DopoCacciatori : Bands.Find(s, s.hunt.prey)?.band.hunted == true;

        /// <summary>Il paese ha scritto a qualcuno di bravo.</summary>
        private static void Call(PhaseOneState s, WorldMap map, string town)
        {
            var h = s.hunt;
            h.party.Clear();
            h.returns = 0;
            h.rumour = false;
            (h.town, h.at) = (town, town);
            Recruit(s, Party);
            var now = Clock.Now(s);
            var from = City.Targets(map).Select(r => r.Id).Where(id => id != town).Select(id => map.Path(id, town)).Where(way => way.Count > 1).Select(map.PathLength).DefaultIfEmpty(0).Min();
            Set(h, Called, now, now + Math.Max(Answer, from / WorldTrip.UnitsPerHour + 24));
        }

        /// <summary>Riempie il gruppo: chi picchia, chi tira e chi cura, uno per volta. I morti e chi ha un patto non tornano, finché c'è altri.</summary>
        private static void Recruit(PhaseOneState s, int count)
        {
            var h = s.hunt;
            while (h.party.Count < count)
            {
                List<Hunter> Free() => All.Where(x => !h.party.Contains(x.Id) && !h.dead.Contains(x.Id) && h.sworn.All(o => o.id != x.Id)).ToList();
                var free = Free();
                // Prima o poi finiscono tutti: allora arrivano i fratelli, che si chiamano uguale.
                if (free.Count == 0)
                {
                    h.dead.Clear();
                    free = Free();
                    if (free.Count == 0) return;
                }
                var fresh = free.Where(x => Here(s).All(o => Role(o) != Role(x))).ToList();
                if (fresh.Count > 0) free = fresh;
                h.party.Add(free[s.dice.Range(0, free.Count)].Id);
            }
        }

        private static int Role(Hunter x) => x.Class == Classes.Ranger ? 1 : x.Class == Classes.Cleric ? 2 : x.Class == Classes.Wizard || x.Class == Classes.Bard ? 3 : 0;

        /// <summary>Sanno chi cercare: di solito è Fosco, ma se in quel paese adesso c'è un altro warlock è lui.</summary>
        private static string Suspect(PhaseOneState s, string town) => Bands.Living(s).FirstOrDefault(p => p.city == town && s.world.at != town)?.who ?? Cast.Fosco;

        private static void Depart(PhaseOneState s, WorldMap map, List<string> told)
        {
            var h = s.hunt;
            var back = h.phase == Away;
            if (back) Recruit(s, Again);
            else h.prey = Suspect(s, h.town);
            if (h.prey != Cast.Fosco && Bands.Find(s, h.prey) == null) h.prey = Cast.Fosco;
            h.started = s.day;
            h.at = h.town;
            var town = map.Get(h.town).Name;
            told.Add(back ? $"Gli eroi scappati sono tornati a {town}, e non sono venuti a riprendere le loro cose. Cercano {Prey(s)}" : $"Da {town} sono partiti degli eroi, di quelli bravi. Hanno un ritratto di {Prey(s)}, e somiglia abbastanza");
            Follow(s, map, Clock.Now(s));
        }

        /// <summary>Dove dicono che sia adesso: gli eroi vanno lì, e a volte arrivano quando è già ripartito.</summary>
        private static string Heard(PhaseOneState s)
        {
            var w = s.world;
            if (s.hunt.prey == Cast.Fosco) return w.target.Length > 0 ? w.target : w.at;
            var p = Bands.Find(s, s.hunt.prey);
            return p.band.phase == Bands.Travel && p.band.route.Count > 0 ? p.band.route[p.band.route.Count - 1] : p.city;
        }

        /// <summary>È nello stesso posto degli eroi, e non in cammino.</summary>
        private static bool There(PhaseOneState s) =>
            s.hunt.prey == Cast.Fosco ? s.world.target.Length == 0 && s.world.fork.Length == 0 && s.world.at == s.hunt.at : Bands.Find(s, s.hunt.prey) is { } p && p.city == s.hunt.at && p.band.phase != Bands.Travel;

        private static void Follow(PhaseOneState s, WorldMap map, float now)
        {
            var h = s.hunt;
            var way = map.Path(h.at, Heard(s));
            // Sta arrivando proprio qui: lo aspettano.
            if (way.Count < 2)
            {
                h.route.Clear();
                Set(h, March, now, now + 3);
                return;
            }
            h.route = way;
            Set(h, March, now, now + map.PathLength(way) / WorldTrip.UnitsPerHour);
        }

        // ---------------------------------------------------------------- la sfida

        /// <summary>
        /// Gli eroi hanno trovato Fosco: per strada, o dove è fermo. Se è vero la sfida comincia adesso, e chi chiama passa a <see cref="Steps.Cacciatori"/>.
        /// Aspettano che sia in piedi: contro uno che si regge al muro non c'è gusto, e il paese non pagherebbe.
        /// </summary>
        internal static bool Strike(PhaseOneState s, WorldMap map)
        {
            var h = s.hunt;
            if (h.prey != Cast.Fosco || !Hunting(s) || s.siege.phase.Length > 0 || s.joint.phase == Joint.Here || s.leaving.Length > 0 || s.hiring.Length > 0 || !Rest.CanFight(s)) return false;
            var w = s.world;
            var road = s.step == Steps.Cammino && w.target.Length > 0;
            if (road)
            {
                if (h.route.Count < 2) return false;
                var (ax, ay, _) = Position(s, map);
                var (bx, by, _) = WorldTrip.Along(map, w.route, w.walked);
                if ((ax - bx) * (ax - bx) + (ay - by) * (ay - by) > Sight * Sight) return false;
            }
            else if (h.phase != Gate || !There(s) || s.Hour < From || s.Hour >= To) return false;
            h.phase = Duel;
            return true;
        }

        private static readonly Spot[] HuntersAt = { new Spot(3.2f, 0.4f), new Spot(7.6f, 0.6f), new Spot(5.7f, -3), new Spot(3.4f, -2.6f) };
        private static readonly Spot[] GuardsAt = { new Spot(-3.2f, -0.6f), new Spot(-5.4f, 3), new Spot(-7.2f, 2.8f) };

        private static Fighter Make(Hunter x, int level)
        {
            var f = new Fighter { id = "eroe-" + x.Id, kind = x.Voice, name = x.Name, speed = 6, initiative = 2, will = 2, weight = 1 };
            switch (Role(x))
            {
                case 0:
                    (f.maxHp, f.armor, f.toHit, f.damageDie, f.damageBonus, f.weapon) = (30, 16, 6, 8, 3, x.Class == Classes.Barbarian ? "l’ascia" : "la spada");
                    if (x.Class == Classes.Barbarian) f.armor = 14;
                    break;
                case 1:
                    (f.maxHp, f.armor, f.toHit, f.damageDie, f.damageBonus, f.weapon, f.archer) = (24, 14, 6, 8, 3, "il coltello", true);
                    break;
                case 2:
                    (f.maxHp, f.armor, f.toHit, f.damageDie, f.damageBonus, f.weapon) = (26, 15, 5, 6, 2, "la mazza");
                    break;
                default:
                    (f.maxHp, f.armor, f.toHit, f.damageDie, f.damageBonus, f.weapon) = (20, 12, 4, 6, 2, "il bastone");
                    break;
            }
            Classes.TrainAs(f, x.Class, Math.Max(1, Math.Min(5, level)), null, Classes.Bold);
            // Una palla di fuoco in mezzo a tre persone finirebbe la storia prima che cominci.
            f.spells.Remove(nameof(Act.PallaFuoco));
            return f;
        }

        /// <summary>Gli eroi pronti a combattere, al livello di chi cercano.</summary>
        public static List<Fighter> Foes(PhaseOneState s)
        {
            var h = s.hunt;
            var level = Bands.Find(s, h.prey)?.level ?? s.level;
            var here = Here(s);
            // In meno, ma più arrabbiati: chi torna vale di più.
            var tough = Tough * (1 + Angrier * h.returns) * (float)Math.Sqrt(Party / (float)Math.Max(1, here.Count));
            return here.Select((x, i) =>
            {
                var f = Make(x, level);
                f.hp = f.maxHp = Math.Max(1, (int)Math.Round(f.maxHp * tough * (level < 5 ? 0.55f + 0.09f * level : 1)));
                f.toHit += h.returns;
                return PhaseOneState.Put(f, HuntersAt[i % HuntersAt.Length]);
            }).ToList();
        }

        /// <summary>Chi si mette in mezzo: i soldati arrivati, e l'altro warlock con i suoi.</summary>
        public static List<Fighter> Beside(PhaseOneState s)
        {
            var all = Enumerable.Range(1, Arrived(s)).Select(i => PhaseOneState.Put(SiegeFight.Trooper(i), GuardsAt[i - 1])).ToList();
            if (!(Ally(s) is { } p)) return all;
            var at = new[] { new Spot(-3.6f, 1.8f), new Spot(-7.4f, 0.4f), new Spot(-5.6f, -0.8f) };
            foreach (var f in Bands.Party(p))
            {
                f.guest = true;
                all.Add(PhaseOneState.Put(f, at[Math.Min(at.Length - 1, all.Count(x => x.guest))]));
            }
            return all;
        }

        public static List<Fighter> Fighters(PhaseOneState s) => Ambush.Party(s).Concat(Beside(s)).Concat(Foes(s)).ToList();

        /// <summary>Quelli che vanno con i ribelli (vedi <see cref="Upkeep"/>): chi è libero, e non sta già cercando qualcuno.</summary>
        internal static List<Fighter> Volunteers(PhaseOneState s, int count) =>
            All.Where(x => !s.hunt.dead.Contains(x.Id) && !s.hunt.party.Contains(x.Id) && s.hunt.sworn.All(o => o.id != x.Id)).OrderBy(_ => s.dice.NextDouble()).Take(count).Select(x =>
            {
                var f = Make(x, Math.Min(Willing, s.level));
                f.hp = f.maxHp = (int)Math.Round(f.maxHp * Eager);
                return f;
            }).ToList();

        // ---------------------------------------------------------------- la difesa

        /// <summary>I soldati già accanto alla preda.</summary>
        public static int Arrived(PhaseOneState s) => Clock.Now(s) >= s.hunt.guardsAt ? Sent(s) : 0;
        private static int Sent(PhaseOneState s) => Math.Min(Guards, s.army.Count(t => t.phase == Army.Guard));

        /// <summary>L'altro warlock è arrivato, ed è accanto a Fosco; null se no.</summary>
        public static PactedState Ally(PhaseOneState s) => s.hunt.prey == Cast.Fosco && s.hunt.ally.Length > 0 && Bands.Find(s, s.hunt.ally) is { } p && p.band.phase == Bands.Together && (p.city == s.world.at || p.city == s.world.target) ? p : null;

        /// <summary>Questo warlock deve correre da Fosco: non prende altro.</summary>
        internal static bool Summoned(PhaseOneState s, PactedState p) => s.hunt.ally == p.who && s.hunt.prey == Cast.Fosco && (Hunting(s) || s.hunt.phase == Duel);

        /// <summary>Perché adesso non si possono mandare i soldati; null se si può.</summary>
        public static string WhyNotGuards(PhaseOneState s) => !Hunting(s) ? "Non c’è nessuno da fermare." : Sent(s) > 0 ? "I soldati sono già partiti." : Army.Fit(s) == 0 ? "Non hai soldati pronti." : null;

        /// <summary>I soldati lasciano i nidi e vanno a camminare a distanza dalla preda. Falso se non si può.</summary>
        public static bool SendGuards(PhaseOneState s, WorldMap map)
        {
            if (WhyNotGuards(s) != null) return false;
            var to = Heard(s);
            float Hours(string from) => from == to ? 0 : map.PathLength(map.Path(from, to)) / WorldTrip.UnitsPerHour;
            var go = s.army.Where(t => !t.ram && t.phase == Army.Ready).OrderBy(t => Hours(t.nest)).Take(Guards).ToList();
            foreach (var t in go) t.phase = Army.Guard;
            s.hunt.guardsAt = Clock.Now(s) + go.Max(t => Hours(t.nest));
            s.notes.Add($"Hai mandato {(go.Count == 1 ? "un soldato" : go.Count + " soldati")} a proteggere {Prey(s)}");
            return true;
        }

        /// <summary>Il warlock che si può chiamare in aiuto a Fosco; null se nessuno è libero.</summary>
        public static PactedState Helper(PhaseOneState s) => s.hunt.prey != Cast.Fosco ? null : Bands.Living(s).FirstOrDefault(p => Joint.Free(p) && !Joint.Called(s, p));

        /// <summary>Perché adesso non si può chiamarlo; null se si può.</summary>
        public static string WhyNotAlly(PhaseOneState s) => !Hunting(s) ? "Non c’è nessuno da fermare." : s.hunt.ally.Length > 0 ? $"{Cast.Name(s.hunt.ally)} è già in cammino." : Helper(s) == null ? "Nessun altro warlock è libero." : s.power < Summons ? City.Short(Summons - s.power) : null;

        /// <summary>Un ordine: l'altro warlock lascia quello che fa e va da Fosco. Falso se non si può.</summary>
        public static bool Summon(PhaseOneState s)
        {
            if (WhyNotAlly(s) != null) return false;
            var p = Helper(s);
            s.power -= Summons;
            s.hunt.ally = p.who;
            // È un ordine: chi non lo voleva ubbidisce, e se lo ricorda.
            if (p.devotion <= -2) p.devotion = Math.Max(-10, p.devotion - 1);
            s.notes.Add($"Hai mandato {Cast.Name(p.who)} da Fosco, contro gli eroi" + (p.devotion <= -2 ? ". Non ha detto di no, ma si è sentito" : ""));
            return true;
        }

        /// <summary>L'altro warlock si è svegliato, o è arrivato: va dove dicono che sia Fosco.</summary>
        internal static void Rush(PhaseOneState s, PactedState p, WorldMap map, List<string> told)
        {
            var to = Heard(s);
            var way = p.city == to ? new List<string>() : map.Path(p.city, to);
            if (way.Count < 2)
            {
                if (p.band.phase != Bands.Together) told.Add($"{Cast.Name(p.who)} e i suoi sono a {p.cityName}, per Fosco");
                Bands.Go(p.band, Bands.Together, 1);
                return;
            }
            p.band.route = way;
            told.Add($"{Cast.Name(p.who)} e i suoi vanno a {map.Get(to).Name}. Qualcuno cerca Fosco, e loro cercano quel qualcuno");
            Bands.Go(p.band, Bands.Travel, map.PathLength(way) / WorldTrip.UnitsPerHour);
        }

        // ---------------------------------------------------------------- com'è andata

        /// <summary>Lo scontro è finito. Se l'ha perso Fosco, o se nessuno può chiedere alla patrona, si decide tutto qui; se no manca la sorte dell'ultimo.</summary>
        internal static void Close(PhaseOneState s, FightState fight, bool won)
        {
            var h = s.hunt;
            var lost = fight.fighters.Count(f => f.mine && f.kind == SiegeFight.Soldier && !f.Alive);
            foreach (var t in s.army.Where(t => t.phase == Army.Guard).Take(lost).ToList()) s.army.Remove(t);
            if (Ally(s) is { } p) Bands.Back(p, fight);
            h.won = won;
            h.fell.Clear();
            h.ran.Clear();
            h.last = "";
            var town = Residents.Find(s, h.town);
            if (!won)
            {
                s.notes.Add($"Gli eroi hanno battuto {Prey(s)}, e hanno detto a tutti che è finita. A tutti va benissimo così");
                if (town != null) town.suspicion = Math.Min(town.suspicion, AfterRelief);
                Over(s, AfterRelief);
                return;
            }
            var left = Here(s).Select(x => x.Id).OrderBy(_ => s.dice.NextDouble()).ToList();
            if (h.prey == Cast.Fosco)
            {
                h.last = left[0];
                left.RemoveAt(0);
            }
            foreach (var id in left) (h.fell.Count == 0 || s.dice.Range(0, 100) < Mortal ? h.fell : h.ran).Add(id);
            h.dead.AddRange(h.fell);
            if (h.last.Length == 0) Scatter(s);
        }

        /// <summary>Le scelte su chi è rimasto a terra, nell'ordine in cui Fosco le propone (vedi <see cref="HuntTales.After"/>).</summary>
        public const int Free = 0, Finish = 1, Sign = 2;

        /// <summary>La patrona ha detto cosa fare dell'ultimo, o l'ha deciso Fosco: lo lascia andare.</summary>
        internal static void Settle(PhaseOneState s)
        {
            var h = s.hunt;
            if (h.phase != Duel || h.last.Length == 0) return;
            var x = Find(h.last);
            var pick = s.picks.Count > 0 ? s.picks[0] : Free;
            if (pick == Finish)
            {
                h.fell.Add(x.Id);
                h.dead.Add(x.Id);
                s.notes.Add($"Hai fatto uccidere {x.Name}, che era già a terra");
            }
            else if (pick == Sign)
            {
                h.sworn.Add(new SwornHunter { id = x.Id, town = h.town });
                s.notes.Add($"{x.Name} era venut{x.O} per ucciderti un warlock. Adesso ha un patto, e resta in paese a dire che è tutto a posto");
            }
            else h.ran.Add(x.Id);
            Scatter(s);
        }

        /// <summary>Chi è scappato torna, se non è già tornato troppe volte.</summary>
        private static void Scatter(PhaseOneState s)
        {
            var h = s.hunt;
            var names = h.ran.Select(id => Find(id).Name).ToList();
            var after = h.ran.Count > 0 && h.returns < Returns;
            s.notes.Add($"Gli eroi hanno perso contro {Prey(s)}. " + (h.fell.Count > 0 ? "Morti: " + string.Join(", ", h.fell.Select(id => Find(id).Name)) + ". " : "") + (names.Count == 0 ? "Non è scappato nessuno" : (names.Count == 1 ? "È scappato " + names[0] : "Sono scappati " + string.Join(" e ", names)).Replace("È scappato", Find(h.ran[0]).Female ? "È scappata" : "È scappato")));
            if (!after)
            {
                Over(s, AfterFear);
                return;
            }
            if (Residents.Find(s, h.town) is { } t) t.suspicion = Math.Min(t.suspicion, AfterFear);
            h.party = h.ran.ToList();
            h.returns++;
            h.route.Clear();
            Home(s);
            Set(h, Away, Clock.Now(s), Clock.Now(s) + Grudge * 24);
        }

        /// <summary>La caccia è finita, e per un po' nessuno ne chiama un'altra.</summary>
        private static void Over(PhaseOneState s, int suspicion)
        {
            var h = s.hunt;
            if (Residents.Find(s, h.town) is { } t) t.suspicion = Math.Min(t.suspicion, suspicion);
            h.phase = "";
            h.party.Clear();
            h.route.Clear();
            h.quiet = s.day + Peace;
            Home(s);
        }

        /// <summary>Chi era venuto ad aiutare torna alla sua vita.</summary>
        private static void Home(PhaseOneState s)
        {
            foreach (var t in s.army.Where(t => t.phase == Army.Guard)) t.phase = Army.Ready;
            s.hunt.ally = "";
        }

        // ---------------------------------------------------------------- chi ha un patto

        /// <summary>In questo paese c'è un eroe che copre le tracce: il Sospetto cala prima.</summary>
        public static bool Covered(PhaseOneState s, string town) => s.hunt.sworn.Any(x => x.town == town);

        /// <summary>In un paese dove si è già arrivati hanno visto una creatura.</summary>
        internal static void Spotted(PhaseOneState s, string town)
        {
            if (Residents.Find(s, town) is { } t) t.suspicion = Math.Min(Residents.Full, t.suspicion + Seen);
        }

        // ---------------------------------------------------------------- sulla mappa, e a parole

        public static List<string> Route(PhaseOneState s) => s.hunt.route.Count > 1 ? s.hunt.route.ToList() : new List<string> { s.hunt.at };
        public static bool Still(PhaseOneState s) => s.hunt.route.Count < 2;
        public static (float x, float y, int stop) Position(PhaseOneState s, WorldMap map)
        {
            var h = s.hunt;
            if (h.route.Count < 2) return (map.Get(h.at).X, map.Get(h.at).Y, 0);
            return WorldTrip.Along(map, h.route, Math.Min(map.PathLength(h.route), Math.Max(0, Clock.Now(s) - h.since) * WorldTrip.UnitsPerHour));
        }

        /// <summary>Cosa si dice in giro nel paese che li ha chiamati, una volta sola; null se niente.</summary>
        internal static string Rumour(PhaseOneState s, string town)
        {
            var h = s.hunt;
            if (h.rumour || h.town != town || h.phase != Called && h.phase != Asking) return null;
            h.rumour = true;
            return h.phase == Called ? "In paese hanno fatto una colletta. Nessuno vuole dire per cosa, ma la lettera è partita con il corriere buono."
                : $"In locanda ci sono {h.party.Count} forestieri con delle armi molto pulite. Fanno domande gentili, e scrivono le risposte.";
        }

        /// <summary>Cosa fanno, e chi sono: per la scheda sulla mappa.</summary>
        public static string Doing(PhaseOneState s, WorldMap map)
        {
            var h = s.hunt;
            var where = h.route.Count > 1 ? $"Cercano {Prey(s)}. Vanno a {map.Get(h.route[h.route.Count - 1]).Name}, e arrivano tra {City.Span(h.until - Clock.Now(s))}." : $"Sono a {map.Get(h.at).Name}, e aspettano {Prey(s)}.";
            var who = string.Join("\n", Here(s).Select(x => $"{x.Name}, {Classes.Find(x.Class).Name.ToLowerInvariant()}."));
            var odds = h.prey == Cast.Fosco ? $"\nPer Fosco: {Danger.Text(Odds(s))}." : "";
            return where + "\n" + who + odds + Defence(s);
        }

        /// <summary>
        /// Quanto è dura per Fosco, con chi ha accanto. I conti degli agguati (vita e colpi) non sanno che gli eroi hanno un mestiere, e contano troppo chi
        /// dà una mano: qui si addolciscono. Tarato sugli scontri giocati (vedi HuntTests): da solo ne vince 40 su 100, con i soldati 60, con un altro warlock 85.
        /// </summary>
        public static Danger.Grade Odds(PhaseOneState s) => Danger.Graded((float)Math.Sqrt(Danger.Ratio(s, Foes(s), true, Beside(s))) / Trained);
        private const float Trained = 1.68f;

        private static string Defence(PhaseOneState s)
        {
            var h = s.hunt;
            var text = "";
            var sent = Sent(s);
            if (sent > 0) text += "\n" + (Arrived(s) > 0 ? $"{(sent == 1 ? "Un soldato segue" : sent + " soldati seguono")} {Prey(s)} da lontano." : $"{(sent == 1 ? "Un soldato arriva" : sent + " soldati arrivano")} da {Prey(s)} tra {City.Span(h.guardsAt - Clock.Now(s))}.");
            if (h.ally.Length > 0) text += "\n" + (Ally(s) != null ? $"{Cast.Name(h.ally)} è con Fosco." : $"{Cast.Name(h.ally)} sta andando da Fosco.");
            return text;
        }

        /// <summary>Per il diario; null finché non si sa niente.</summary>
        public static JournalEntry News(PhaseOneState s, WorldMap map)
        {
            var h = s.hunt;
            if (Hunting(s)) return new JournalEntry("Gli eroi", Doing(s, map).Split('\n'));
            var lines = new List<string>();
            if (h.phase == Away) lines.Add($"{string.Join(" e ", Here(s).Select(x => x.Name))}: scappati. Di solito chi scappa torna, e porta qualcuno.");
            lines.AddRange(h.sworn.Select(x => $"{Find(x.id).Name} ha un patto, e vive a {map.Get(x.town).Name}. Lì il Sospetto cala prima."));
            return lines.Count == 0 ? null : new JournalEntry("Gli eroi", lines.ToArray());
        }
    }
}
