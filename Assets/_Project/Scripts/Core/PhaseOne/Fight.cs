using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Lo stato completo di uno scontro. Solo campi semplici, per salvarlo in qualunque momento.</summary>
    [Serializable]
    public sealed class FightState
    {
        /// <summary>In ordine di turno.</summary>
        public List<Fighter> fighters = new List<Fighter>();
        public int turn = -1;
        public int round;
        public bool lampUp = true;
        public float moveLeft;
        public bool action, bonus;
        /// <summary>Le Deflagrazioni che restano dell'azione già spesa.</summary>
        public int bolts;
        public bool over, won;
        /// <summary>È il primo scontro: le azioni si sbloccano una alla volta, un giro dopo l'altro.</summary>
        public bool lessons;
        /// <summary>Le ragnatele tessute qui, oltre a quella che c'era già.</summary>
        public List<WebPatch> webs = new List<WebPatch>();
        /// <summary>Le zone che dopo un po' svaniscono.</summary>
        public List<Zone> zones = new List<Zone>();
        /// <summary>Triboli e tagliole.</summary>
        public List<Trap> traps = new List<Trap>();
        /// <summary>I due legati dal Nodo doppio, e per quanti turni di Fosco.</summary>
        public string knotOne = "", knotTwo = "";
        public int knotTurns;
        /// <summary>Chi aspetta fuori, e arriva quando il capo è a metà.</summary>
        public List<Fighter> reserves = new List<Fighter>();
    }

    public enum Act
    {
        Deflagrazione,
        Lama,
        Spinta,
        Pozione,
        // I poteri del livello 2 (vedi Spells). Si salvano per nome: aggiungerne non rompe niente.
        Ragnatela,
        FiloCheTira,
        MorsoAffamato,
        Ronzio,
        Seta,
        Voce,
        Marchio,
        Bozzolo,
        OttoZampe,
        TreNodi,
        FiloVivo,
        /// <summary>Il seguito del Filo vivo, dal turno dopo.</summary>
        Strappo,
        // I poteri del livello 3.
        PassoSogno,
        ZampeRagno,
        TelaOmbra,
        Strattone,
        ColpisciLui,
        CambioPosto,
        NodoDoppio,
        InPosa,
        MorsoVedova,
        VelenoRitorno,
        LameSeta,
        UltimaGoccia,
        Nidiata,
        SanguePesante,
        NinnaNanna,
        GuardaDietro,
        Doppi,
        CosaStriscia,
        FacciaAmica,
        NessunoRicorda,
        // I poteri del livello 5.
        TagliaFilo,
        Teatrino,
        BurattinoVuoto,
        BacioAmaro,
        StessoIncubo,
        /// <summary>La magia di chi comanda i morti: ne rimette in piedi uno.</summary>
        Richiamo,
        /// <summary>La pietra della Tessitrice, in mano a chi non dovrebbe averla.</summary>
        Pietra,
        /// <summary>Una freccia: la tirano solo i nemici che stanno lontani.</summary>
        Tiro,
        /// <summary>Rimette in piedi un compagno a terra, da vicino.</summary>
        Rialza,
        /// <summary>Il secondo colpo di un'arma rapida.</summary>
        Rapida,
        // Le azioni delle classi dei compagni (vedi Classes).
        Ira, AttaccoIrruento, Frenesia,
        RecuperareEnergie, AzioneImpetuosa,
        Furtivo, Scatto, Sgancio, Nascondersi, MiraFerma, ManiVeloci, SchivataProdigiosa,
        ImposizioneMani, Punizione, ArmaConsacrata,
        MarchioCacciatore, Colossi,
        ScintillaDivina, ScacciareNonMorti,
        RecuperoArcano, Memorizzare,
        Ispirazione, ParoleTaglienti,
        // I loro trucchetti e le loro magie.
        Benedizione, ScudoFede, Eroismo, Comando, Aiuto,
        ColpoIntrappolante, Bacche, NubeNebbia, CrescitaSpine, SenzaTracce,
        FiammaSacra, SalvareMorenti, Guida, CuraFerite, ParolaGuaritrice, DardoTracciante, Santuario, ArmaSpirituale, BloccaPersone, GuardianiSpirituali, Rinascita,
        DardoFuoco, RaggioGelo, StrettaFolgorante, DardoIncantato, Scudo, ManiBrucianti, Sonno, Unto, RaggioRovente, ImmagineSpeculare, PallaFuoco, Controincantesimo,
        BeffaCrudele, LuceSplendente, IllusioneMinore, SussurriDissonanti, Risata, Luminescenza, Charme, Frantumare, Suggestione, TramaIpnotica, ParolaMassa,
        // Quello che si fa con un oggetto (vedi Fight.Items).
        PozioneMaggiore,
        Antitossina,
        Fuoco,
        Olio,
        AcquaSanta,
        Triboli,
        Dardi,
        Ariete,
        Campanaccio,
        Ruota,
        CandelaBenedetta
    }

    public enum FightEventKind
    {
        Turno,
        /// <summary>Cammina lungo <see cref="FightEvent.Path"/>.</summary>
        Cammina,
        /// <summary>Colpo da vicino; <see cref="FightEvent.Hit"/> dice se è andato a segno.</summary>
        Colpo,
        Deflagrazione,
        /// <summary>Una freccia da lontano; <see cref="FightEvent.Hit"/> dice se è andata a segno.</summary>
        Tiro,
        Lampadario,
        /// <summary>Spinta riuscita se <see cref="FightEvent.Hit"/>: il bersaglio finisce in fondo a <see cref="FightEvent.Path"/>.</summary>
        Spinta,
        /// <summary>Il bersaglio della spinta è finito nella fossa.</summary>
        Precipita,
        Danno,
        Cade,
        Cura,
        /// <summary>Un compagno a terra torna in piedi, nel punto di <see cref="FightEvent.Path"/>.</summary>
        Rialza,
        Bloccato,
        Libero,
        Battuta,
        /// <summary>Un trucchetto o una magia: quale, lo dice <see cref="FightEvent.Act"/>.</summary>
        Magia,
        /// <summary>Una ragnatela nuova a terra, nel punto di <see cref="FightEvent.Path"/>.</summary>
        Ragnatela,
        /// <summary>Il bersaglio viene tirato lungo <see cref="FightEvent.Path"/>.</summary>
        Trascina,
        /// <summary>Uno stato che comincia o finisce: <see cref="FightEvent.Text"/> sale sopra la testa.</summary>
        Stato,
        /// <summary>Sparisce e ricompare nel punto di <see cref="FightEvent.Path"/>.</summary>
        Balza,
        /// <summary>Qualcuno di nuovo entra nello scontro, nel punto di <see cref="FightEvent.Path"/>.</summary>
        Arriva,
        Fine
    }

    /// <summary>Una cosa successa nello scontro, nell'ordine in cui va mostrata.</summary>
    public sealed class FightEvent
    {
        public FightEventKind Kind;
        public Act Act;
        public string Who;
        public string Target;
        public bool Hit;
        public int Amount;
        /// <summary>I punti vita del bersaglio dopo l'evento.</summary>
        public int Hp;
        public List<Spot> Path;
        public string Text;
    }

    /// <summary>Probabilità di colpire, con i motivi da scrivere sopra il bersaglio.</summary>
    public readonly struct Odds
    {
        public readonly double Chance;
        public readonly string Why;

        public Odds(double chance, string why)
        {
            Chance = chance;
            Why = why;
        }

        public int Percent => (int)Math.Round(Chance * 100);
    }

    /// <summary>
    /// Le regole del combattimento nuovo: turni, movimento libero, un'azione e un'azione bonus, reazioni e ambiente.
    /// Decide tutto subito e racconta cosa è successo con una lista di <see cref="FightEvent"/>: la scena la mostra con calma.
    /// </summary>
    public sealed partial class Fight
    {
        /// <summary>Fin dove arriva un colpo da vicino.</summary>
        public const float Reach = 1.35f;
        public const float BoltRange = 10f;
        public const int BoltToHit = 5;
        private const float PushLength = 2f;
        /// <summary>Un arciere si sporge dal riparo che ha a questa distanza, e chi gli tira invece ci sbatte contro.</summary>
        private const float Peek = 0.6f;
        private const int MaxRounds = 40;

        public FightState S { get; }
        public Arena Arena { get; }
        public SavedDice Dice { get; }

        private List<FightEvent> _events = new List<FightEvent>();

        public Fight(FightState state, Arena arena, SavedDice dice)
        {
            S = state;
            Arena = arena;
            Dice = dice;
        }

        /// <summary>Nuovo scontro. <paramref name="first"/> comincia sempre; gli altri tirano l'iniziativa.</summary>
        public static Fight Start(Arena arena, SavedDice dice, IEnumerable<Fighter> fighters, string first = null)
        {
            var all = fighters.ToList();
            var tracker = Unseen(all);
            // Le bestie lasciano la prima mossa a chi porta il dono di una di loro.
            var peace = all.Any(f => f.Has(Items.BeastPeace));
            var order = all.Select(f => (f, roll: f.id == first ? 99 : Roll20(dice, tracker != null && f.mine != tracker.mine) + f.initiative - (peace && f.beast ? 30 : 0))).OrderByDescending(o => o.roll).Select(o => o.f).ToList();
            foreach (var f in order) f.reaction = true;
            foreach (var f in order) Memorize(f, order);
            var fight = new Fight(new FightState { fighters = order }, arena, dice);
            fight.Prepare();
            return fight;
        }

        // ---------------------------------------------------------------- chi c'è

        public Fighter Current => S.turn >= 0 && S.turn < S.fighters.Count ? S.fighters[S.turn] : null;
        public Fighter Find(string id) => S.fighters.Find(f => f.id == id);
        public IEnumerable<Fighter> Living => S.fighters.Where(f => f.Alive);
        public IEnumerable<Fighter> FoesOf(Fighter a) => S.fighters.Where(f => f.Alive && f.mine != a.mine);
        private bool Crowded(Fighter a) => FoesOf(a).Any(f => !f.Absent && f.At.To(a.At) < Reach + 0.1f);

        // ---------------------------------------------------------------- turni

        /// <summary>Passa al prossimo che può muoversi. Chi è bloccato si libera e perde il turno.</summary>
        public List<FightEvent> NextTurn() => Collect(() =>
        {
            for (var guard = 0; guard < S.fighters.Count * 3 && !S.over; guard++)
            {
                Rouse();
                if (S.turn < 0)
                {
                    S.round = 1;
                    Approach();
                }
                else
                {
                    Tire(Current);
                    Unhook(Current);
                    if (S.over) return;
                }
                S.turn++;
                if (S.turn >= S.fighters.Count)
                {
                    S.turn = 0;
                    if (++S.round > MaxRounds) End(false);
                }
                var a = Current;
                if (S.over || !a.Alive) continue;
                a.reaction = true;
                a.silk = a.tiedNow = a.fed = false;
                a.now.Clear();
                if (a.pacted) Fade(a);
                S.moveLeft = a.speed;
                S.action = S.bonus = true;
                a.loose = false;
                S.bolts = 0;
                Tell(FightEventKind.Turno, a);
                Suffer(a);
                if (S.over || !a.Alive || Loses(a)) continue;
                StandUp(a);
                Warm(a);
                if (!a.stuck) return;
                a.stuck = false;
                // La tela si attacca ai piedi: anche dopo cammina peggio.
                if (Weaver(a, Items.WeaverBonus[1].Pieces) != null) a.slowed = true;
                // Uscendo dalla ragnatela si ritrova sul bordo più vicino.
                var free = Field(a, 3).Best((p, cost) => (InWeb(p) ? -9 : 0) - cost);
                a.MoveTo(free);
                var e = Tell(FightEventKind.Libero, a);
                e.Path = new List<Spot> { free };
                e.Text = a.pinned ? $"{a.name} si libera i piedi, e perde il turno." : $"{a.name} strappa la ragnatela e perde il turno.";
                a.pinned = false;
            }
        });

        /// <param name="wary">Gira attorno alle ragnatele tessute nello scontro: chi le ha viste nascere non ci entra da solo.</param>
        private MoveField Field(Fighter a, float reach, bool wary = false) =>
            new MoveField(Arena, a.At, Living.Where(f => f != a).Select(f => f.At), reach, wary ? Shunned(a) : null);

        /// <summary>Dove può arrivare chi è di turno.</summary>
        public MoveField Field() => Field(Current, S.moveLeft);

        // ---------------------------------------------------------------- probabilità

        public Odds OddsFor(Fighter a, Fighter b, Act act) => Weigh(a, b, act, 0, out _);

        /// <param name="tilt">Quanto si aggiunge al dado (o si toglie).</param>
        /// <param name="edge">Vantaggi meno svantaggi.</param>
        private Odds Weigh(Fighter a, Fighter b, Act act, double tilt, out int edge)
        {
            edge = 0;
            if (act == Act.Spinta) return new Odds(Math.Max(0.1, Math.Min(0.9, 0.6 - b.weight * 0.1)), PushEnd(a, b).falls ? "finisce di sotto" : "indietro");
            if (act == Act.CambioPosto && b.mine == a.mine) return new Odds(1, "");
            if (Resisted(act)) return ResistOdds(b, act);
            if (act == Act.Dardi || act == Act.Olio) return new Odds(1, "");
            if (act == Act.Marchio || act == Act.Strappo || act == Act.Rialza) return new Odds(1, "");
            if (act == Act.NodoDoppio || act == Act.UltimaGoccia || act == Act.CambioPosto || act == Act.BurattinoVuoto) return new Odds(1, "");
            var magic = act != Act.Lama && act != Act.Tiro && act != Act.Rapida;
            var far = act == Act.Tiro || magic && !NearOnly(act);
            var hinder = 0f;
            var why = new List<string>();
            if (a.climbing > 0 || Arena.Height(a.At) >= Arena.Height(b.At) + 0.4f) { edge++; why.Add("dall'alto"); }
            if (b.stuck) { edge++; why.Add("nella tela"); }
            if (b.asleep > 0) { edge++; why.Add("dorme"); }
            if (b.posed) { edge++; why.Add("in posa"); }
            if (a.hidden) { edge++; why.Add("non se l'aspetta"); }
            if (a.scared > 0) { edge--; why.Add("spaventato"); }
            if (a.sapped) { edge--; why.Add("fiaccato"); }
            if (a.clumsy && !magic) { edge--; why.Add("armatura scomoda"); }
            if (a.Has(Items.Loner) && !magic && Lonely(b)) { hinder -= 1; why.Add("da solo"); }
            if (b.vexedBy == a.id) { edge++; why.Add("incalzato"); }
            if (b.prone) { edge += far ? -1 : 1; why.Add("a terra"); }
            if (b.Has(Items.SpiderStep) && InWeb(b.At)) { edge--; why.Add("protetto dalla tela"); }
            if (!far && b.climbing > 0) { edge--; why.Add("appeso in alto"); }
            if (a.mine && InShadow(a.At) && !InShadow(b.At)) { edge++; why.Add("dal buio"); }
            if (!a.pacted && InShadow(b.At)) { edge--; why.Add("al buio"); }
            if (far && Crowded(a)) { edge--; why.Add("nemico addosso"); }
            if (far && a.climbing <= 0 && Arena.Covered(a.At, b.At, act == Act.Tiro ? Peek : 0)) { edge--; why.Add("al riparo"); }
            ClassEdge(a, b, magic, far, ref edge, why);
            if (a.knots > 0) { hinder += Hindrance; why.Add("annodato"); }
            if (b.silk) { hinder += Hindrance; why.Add("seta"); }
            Charm(a, b, magic, ref edge, ref hinder, why);
            var p = Math.Max(0.05, Math.Min(0.95, (21 + (magic ? a.cls.Length > 0 ? SpellHit(a) : BoltToHit + a.art + (act == Act.Deflagrazione ? a.boltHit : 0) : a.toHit + (a.Did(Act.ArmaConsacrata) ? a.knack : 0)) + (a.blessed > 0 ? Hindrance : 0) + tilt - DefenseOf(b) - hinder) / 20.0));
            // Vantaggio e svantaggio di D&D: due dadi, si tiene il migliore o il peggiore.
            if (edge > 0) p = 1 - (1 - p) * (1 - p);
            else if (edge < 0) p *= p;
            return new Odds(p, string.Join(", ", why));
        }

        public IEnumerable<Fighter> TargetsOf(Act act)
        {
            var a = Current;
            if (a == null || OnSelf(act) || OnGround(act)) return Enumerable.Empty<Fighter>();
            if (WithItem(act)) return ItemTargets(a, act);
            if (act == Act.Rialza) return Downed(a).Where(b => a.At.To(b.At) <= Reach);
            if (act == Act.TreNodi) return Knotted(a);
            if (act == Act.Strappo) return FoesOf(a).Where(b => b.id == a.tied);
            if (act == Act.BurattinoVuoto) return Husks(a).Where(b => a.At.To(b.At) <= BoltRange);
            if (act == Act.StessoIncubo) return FoesOf(a).Where(b => a.At.To(b.At) <= ThreadLength);
            if (act == Act.CambioPosto) return Living.Where(b => b != a && a.At.To(b.At) <= LeapRange);
            if (act == Act.NodoDoppio && FoesOf(a).Count(b => a.At.To(b.At) <= BoltRange) < 2) return Enumerable.Empty<Fighter>();
            return FoesOf(a).Where(b => (act != Act.UltimaGoccia || b.poison > 0) && (act != Act.InPosa && act != Act.FacciaAmica || !b.beast) && a.At.To(b.At) <= (act == Act.Lama || act == Act.Rapida ? a.Arm : NearOnly(act) ? Reach : BoltRange));
        }

        public bool CanTargetLamp => S.lampUp && (S.action || S.bolts > 0) && Current != null && Current.pacted && !Current.clumsy;

        public static bool IsBonus(Act act) => act == Act.Spinta || act == Act.Pozione || act == Act.Strappo || act == Act.Rapida || ItemBonus(act) || Spells.Find(act)?.Bonus == true;

        /// <summary>Nel primo scontro si comincia con la Deflagrazione; le altre arrivano nei giri dopo.</summary>
        public bool Unlocked(Act act) => !S.lessons || S.round >= (act == Act.Deflagrazione ? 1 : act == Act.Pozione ? 3 : 2);

        /// <summary>Perché adesso non si può fare, o null se si può.</summary>
        public string WhyNot(Act act)
        {
            var a = Current;
            if (a == null || S.over) return "scontro finito";
            var more = act == Act.Deflagrazione && S.bolts > 0;
            if (IsBonus(act) ? !S.bonus : !S.action && !more) return IsBonus(act) ? "bonus già usato" : "azione già usata";
            if (act == Act.Deflagrazione && !a.pacted) return "serve un patto";
            if (a.clumsy && (act == Act.Deflagrazione || Spells.Find(act) != null)) return "armatura troppo scomoda";
            if (act == Act.Rapida && !a.nimble) return "dopo un colpo a segno";
            if (act == Act.Pozione) return a.potions <= 0 ? "finita" : a.hp >= a.maxHp ? "sei sano" : null;
            if (WithItem(act)) return WhyNotItem(a, act);
            if (act == Act.Deflagrazione && S.lampUp) return null;
            if (act == Act.Strappo && a.tied.Length > 0 && a.tiedNow) return "dal prossimo turno";
            var spell = Spells.Find(act);
            if (spell != null)
            {
                if (!a.Knows(act)) return "non la conosce";
                if (spell.Reaction) return a.charges > 0 ? "scatta da solo" : "cariche finite";
                if (!spell.Cantrip && a.charges <= 0 && a.Holding(act) == null) return "cariche finite";
                if (act == Act.Seta || OnGround(act)) return null;
                if (act == Act.ZampeRagno) return a.climbing > 0 ? "già appeso" : null;
                if (act == Act.Doppi) return a.copies > 0 ? "ci sono già" : null;
                if (act == Act.NessunoRicorda) return a.hidden ? "già dimenticato" : null;
                if (act == Act.Nidiata) return Living.Any(f => f.id == Brood) ? "c'è già" : null;
                if (act == Act.Bozzolo) return a.shell > 0 ? "già chiuso" : null;
            }
            return TargetsOf(act).Any() ? null : act == Act.BurattinoVuoto ? "nessun caduto" : "nessuno vicino";
        }

        /// <summary>Dove finisce chi viene spinto, e se cade nella fossa.</summary>
        public (Spot at, bool falls) PushEnd(Fighter a, Fighter b) => SlideEnd(b, a.At, -1, PushLength);

        /// <param name="way">1 = verso <paramref name="from"/>, -1 = via da lì.</param>
        private (Spot at, bool falls) SlideEnd(Fighter b, Spot from, int way, float length)
        {
            var (at, falls, _, _) = Slide(b, from, way, length);
            return (at, falls);
        }

        /// <summary>Come sopra, ma dice anche se ha sbattuto, e contro chi (null = un muro).</summary>
        private (Spot at, bool falls, bool bumps, Fighter into) Slide(Fighter b, Spot from, int way, float length)
        {
            var bumps = false;
            Fighter into = null;
            var l = Math.Max(0.01f, from.To(b.At)) * way;
            float dx = (from.X - b.x) / l, dd = (from.D - b.d) / l;
            var at = b.At;
            for (var i = 1; i <= (int)(length * 10); i++)
            {
                var q = new Spot(b.x + dx * i * 0.1f, b.d + dd * i * 0.1f);
                if (Arena.InPit(q)) return (new Spot(q.X + dx * 0.4f, q.D + dd * 0.4f), true, false, null);
                var edge = Arena.Pit.Has(q, 0.2f);
                into = Living.FirstOrDefault(o => o != b && o.At.To(q) < 0.6f && o.At.To(q) < o.At.To(b.At));
                bumps = into != null || !edge && Arena.Blocked(q);
                if (bumps) break;
                at = q;
            }
            return (Arena.Blocked(at) ? b.At : at, false, bumps, into);
        }

        // ---------------------------------------------------------------- mosse di chi è di turno

        public List<FightEvent> Move(Spot to) => Collect(() =>
        {
            var path = Field().PathTo(to);
            if (path == null) return;
            S.moveLeft = Math.Max(0, S.moveLeft - MoveField.Length(path));
            Walk(Current, path);
        });

        public List<FightEvent> Use(Act act, string targetId = null) => Collect(() =>
        {
            var a = Current;
            var b = targetId == null ? null : Find(targetId);
            if (OnGround(act) || act == Act.Strattone || WhyNot(act) != null || !OnSelf(act) && (b == null || !TargetsOf(act).Contains(b))) return;
            if (IsBonus(act)) S.bonus = false;
            else if (act == Act.Deflagrazione) SpendBolt(a);
            else S.action = false;
            switch (act)
            {
                case Act.Deflagrazione: Bolt(a, b); break;
                case Act.Lama: Strike(a, b); break;
                case Act.Rapida: Again(a, b); break;
                case Act.Tiro: Shoot(a, b); break;
                case Act.Spinta: Push(a, b); break;
                case Act.Pozione: Drink(a); break;
                case Act.Rialza: Raise(a, b); break;
                default:
                    if (WithItem(act)) UseItem(a, b, act);
                    else Cast(a, b, act);
                    break;
            }
        });

        /// <summary>Una Deflagrazione: la prima spende l'azione, le altre vengono con quella.</summary>
        private void SpendBolt(Fighter a)
        {
            if (S.bolts > 0)
            {
                S.bolts--;
                return;
            }
            S.action = false;
            S.bolts = a.blasts - 1;
        }

        /// <summary>La Deflagrazione contro la catena: il lampadario cade su chi c'è sotto, amici compresi.</summary>
        public List<FightEvent> DropLamp() => Collect(() =>
        {
            if (!CanTargetLamp) return;
            SpendBolt(Current);
            LampFalls();
        });

        private void LampFalls()
        {
            S.lampUp = false;
            var under = Living.Where(f => f.At.To(Arena.Lamp.At) < Arena.Lamp.R).ToList();
            Tell(FightEventKind.Lampadario, Current).Text = under.Count > 0
                ? $"{Arena.LampFalls} su {string.Join(" e ", under.Select(f => f.name))}."
                : $"{Arena.LampFalls} {Arena.LampMisses}.";
            foreach (var f in under)
                if (!S.over) Hurt(f, Dodges(f) ? (Dice.Die(6) + Dice.Die(6)) / 2 : Dice.Die(6) + Dice.Die(6));
        }

        // ---------------------------------------------------------------- effetti

        private void Walk(Fighter a, List<Spot> path)
        {
            var shown = new List<Spot> { path[0] };
            var thorny = 0f;
            for (var i = 1; i < path.Count; i++)
            {
                Spot from = path[i - 1], to = path[i];
                var n = Math.Max(1, (int)Math.Ceiling(from.To(to) / 0.08f));
                for (var k = 1; k <= n; k++)
                {
                    var before = a.At;
                    a.MoveTo(from.Toward(to, k / (float)n));
                    foreach (var foe in a.hidden || a.climbing > 0 || a.DidNow(Act.Sgancio) ? new List<Fighter>() : FoesOf(a).ToList())
                    {
                        if (!foe.reaction || foe.stuck || foe.Absent || before.To(foe.At) >= Reach || a.At.To(foe.At) < Reach) continue;
                        foe.reaction = false;
                        shown.Add(a.At);
                        Tell(FightEventKind.Cammina, a).Path = shown;
                        shown = new List<Spot> { a.At };
                        Strike(foe, a, $"{a.name} si allontana e {foe.name} ne approfitta. ");
                        if (!a.Alive || S.over) return;
                    }
                    if (Underfoot(a, before, ref thorny))
                    {
                        shown.Add(a.At);
                        Tell(FightEventKind.Cammina, a).Path = shown;
                        shown = new List<Spot> { a.At };
                        if (Stumbles(a, thorny)) return;
                        if (thorny >= 1) thorny = 0;
                    }
                    if (Treads(a) is { } trap)
                    {
                        shown.Add(a.At);
                        Tell(FightEventKind.Cammina, a).Path = shown;
                        S.moveLeft = 0;
                        Spring(a, trap);
                        return;
                    }
                    // La tela è della patrona: chi ha un patto ci passa.
                    // Girando un angolo si sfiora l'ostacolo: ci si impiglia un passo più in là, non dentro.
                    if (!Snares(a, a.At) || Arena.Blocked(a.At)) continue;
                    shown.Add(a.At);
                    Tell(FightEventKind.Cammina, a).Path = shown;
                    Catch(a);
                    S.moveLeft = 0;
                    return;
                }
                shown.Add(to);
            }
            if (shown.Count > 1) Tell(FightEventKind.Cammina, a).Path = shown;
        }

        private void Catch(Fighter a)
        {
            a.stuck = a.wary = true;
            if (InWoven(a.At)) a.snared = true;
            Tell(FightEventKind.Bloccato, a).Text = $"{a.name} resta impigliato nella ragnatela!";
            Recharge(a);
        }

        /// <param name="second">Il colpo in più di un'arma rapida: senza bonus ai danni, e non ne chiama un altro.</param>
        private void Strike(Fighter a, Fighter b, string before = "", bool second = false)
        {
            var hit = Lands(a, b, Act.Lama, out var critical);
            critical = hit && (critical || b.asleep > 0 || b.posed || b.Held);
            var damage = Roll(a) + (second ? 0 : a.damageBonus) + Marked(a, b);
            if (critical) damage += Roll(a);
            if (hit) damage += Edge(a, b);
            if (a.weak > 0) damage = (damage + 1) / 2;
            var cracks = hit && b.bones && a.weapon.StartsWith("la mazza", StringComparison.Ordinal);
            if (cracks) damage += Dice.Die(6);
            if (hit) damage += Bitter(a, b);
            var how = "";
            if (hit) damage = Soften(a, b, damage + Skill(a, b, true, critical, ref how));
            Spend(a, b);
            a.missed = !hit;
            Reveal(a);
            if (hit && Decoy(a, b, before)) return;
            var e = Tell(FightEventKind.Colpo, a, b);
            e.Hit = hit;
            e.Text = before + (hit ? $"{a.name} colpisce {b.name} con {a.weapon}: {damage} danni{(critical ? ", in pieno" : "")}{(cracks ? ", e qualcosa si spezza" : "")}{how}." : $"{a.name} manca {b.name}.");
            if (!hit)
            {
                // Con le armi grandi anche un colpo mancato fa male.
                if (MasteryOf(a) != Mastery.Sfiorare || a.damageBonus <= 0 || a.weak > 0) return;
                Mark(b, "Sfiorato");
                Hurt(b, a.damageBonus);
                return;
            }
            var spines = b.shell > 0;
            Hurt(b, damage);
            Snap(a);
            if (a.venom && b.Alive && !S.over) Poison(b);
            if (spines && !S.over)
            {
                Mark(b, "Spine");
                Hurt(a, Thorns);
            }
            Retort(b, a, damage);
            AfterHit(a, b, second);
        }

        private void Bolt(Fighter a, Fighter b)
        {
            var hit = Lands(a, b, Act.Deflagrazione, out _);
            var damage = Dice.Die(10) + a.art + BoltEdge(a) + Marked(a, b) + (hit ? Bitter(a, b) : 0);
            Reveal(a);
            var e = Tell(FightEventKind.Deflagrazione, a, b);
            e.Hit = hit;
            e.Text = hit ? $"La Deflagrazione prende {b.name}: {damage} danni." : "La Deflagrazione va fuori bersaglio.";
            if (!hit) return;
            Hurt(b, damage);
            AfterBolt(a, b);
        }

        private void Shoot(Fighter a, Fighter b)
        {
            var hit = Lands(a, b, Act.Tiro, out var critical);
            var damage = Roll(a) + a.damageBonus + (a.pacted ? Marked(a, b) : 0);
            if (critical) damage += Roll(a);
            if (a.weak > 0) damage = (damage + 1) / 2;
            if (hit) damage += Edge(a, b);
            var how = "";
            if (hit) damage = Soften(a, b, damage + Skill(a, b, false, critical, ref how));
            Spend(a, b);
            a.missed = !hit;
            Reveal(a);
            // Le copie ingannano anche da lontano.
            var copy = hit && b.copies > 0 && Dice.Range(0, b.copies + 1) != 0;
            var e = Tell(FightEventKind.Tiro, a, b);
            e.Hit = hit && !copy;
            e.Text = copy ? $"{a.name} colpisce {b.name}. Quello sbagliato." : hit ? $"Il tiro di {a.name} prende {b.name}: {damage} danni{(critical ? ", in pieno" : "")}{how}." : $"Il tiro di {a.name} manca {b.name}.";
            if (copy)
            {
                b.copies--;
                Mark(b, "Copia rotta");
            }
            else if (hit)
            {
                Hurt(b, damage);
                AfterHit(a, b, false);
            }
        }

        private void Push(Fighter a, Fighter b)
        {
            var ok = Dice.NextDouble() < OddsFor(a, b, Act.Spinta).Chance;
            var e = Tell(FightEventKind.Spinta, a, b);
            Reveal(a);
            e.Hit = ok;
            if (!ok)
            {
                e.Text = $"{b.name} pianta i piedi e resiste.";
                return;
            }
            var (at, falls) = PushEnd(a, b);
            e.Text = falls ? $"{b.name} precipita giù!" : $"{b.name} viene spinto indietro.";
            Shove(b, at, falls, e);
        }

        private void Drink(Fighter a)
        {
            a.potions--;
            Heal(a, Dice.Die(4) + Dice.Die(4) + 2, n => $"{a.name} beve una pozione: +{n}.");
        }

        private void Heal(Fighter a, int amount, Func<int, string> text)
        {
            var n = Math.Min(a.maxHp - a.hp, amount + (a.Has(Items.Mended) ? MendedMore : 0));
            a.hp += n;
            var e = Tell(FightEventKind.Cura, a, a);
            e.Amount = n;
            e.Hp = a.hp;
            e.Text = text(n);
        }

        /// <param name="shared">Arriva già dal Nodo doppio: non torna indietro.</param>
        private void Hurt(Fighter b, int amount, bool shared = false)
        {
            if (!b.Alive) return;
            var other = shared ? null : KnottedTo(b);
            var kept = Math.Min(b.shell, amount);
            b.shell -= kept;
            amount -= kept;
            if (kept > 0) Mark(b, "-" + kept + " spine");
            var spare = Math.Min(b.temp, amount);
            b.temp -= spare;
            amount -= spare;
            if (spare > 0) Mark(b, "-" + spare + " temporanei");
            amount = amount > 0 ? Endure(b, amount) : 0;
            if (amount <= 0) return;
            b.hp = Math.Max(b.yields > 0 ? 1 : 0, b.hp - amount);
            var e = Tell(FightEventKind.Danno, b, b);
            e.Amount = amount;
            e.Hp = b.hp;
            if (b.yields > 0 && b.hp <= b.yields && !S.over)
            {
                Mark(b, "Si arrende");
                End(true);
            }
            if (b.Alive) Stir(b);
            else
            {
                Tell(FightEventKind.Cade, b);
                Fallen(b);
            }
            if (other == null || !other.Alive || S.over || amount < 2) return;
            Mark(other, "Nodo");
            Hurt(other, amount / 2, true);
        }

        private void CheckEnd()
        {
            if (S.over) return;
            // Senza Fosco non si va avanti: caduto lui, lo scontro è perso anche se i compagni sono in piedi.
            if (!S.fighters.Any(f => f.Alive && f.mine) || S.fighters.Any(f => f.pacted && !f.guest && !f.Alive)) End(false);
            else if (!S.fighters.Any(f => f.Alive && !f.mine && !f.charmed)) End(true);
        }

        private void End(bool won)
        {
            S.over = true;
            S.won = won;
            Tell(FightEventKind.Fine, null).Hit = won;
        }

        private FightEvent Tell(FightEventKind kind, Fighter who, Fighter target = null)
        {
            var e = new FightEvent { Kind = kind, Who = who?.id, Target = target?.id };
            _events.Add(e);
            return e;
        }

        private void Say(Fighter who, string text) => Tell(FightEventKind.Battuta, who).Text = text;

        /// <summary>Fa succedere una cosa sola, e la racconta: per le prove.</summary>
        public List<FightEvent> Do(Action what) => Collect(what);

        private List<FightEvent> Collect(Action what)
        {
            _events = new List<FightEvent>();
            if (S.over) return _events;
            what();
            if (!S.over) CheckThreads();
            return _events;
        }
    }
}
