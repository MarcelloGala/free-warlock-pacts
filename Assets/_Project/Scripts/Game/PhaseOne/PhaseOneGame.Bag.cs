using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>L'inventario: che pagina è aperta, cosa si è toccato, e il bottino dopo uno scontro. Le regole stanno in <see cref="PhaseOneState"/>.</summary>
    public sealed partial class PhaseOneGame
    {
        private const string SpellTab = "tab:magie";
        private string _bagTab = "tab:" + Cast.Fosco, _held;

        private void ListenBag()
        {
            _view.BagAsked += () =>
            {
                if (!Playing) return;
                if (!BagParty.Any(w => _bagTab == "tab:" + w)) _bagTab = "tab:" + BagParty[0];
                _held = null;
                ShowBag();
            };
            _view.CellTapped += TapCell;
            _view.CellDropped += DropCell;
        }

#if FWP_URP
        /// <summary>Se si guarda il gruppo di un altro warlock, l'inventario mostra il loro. La partita vera è sempre quella di tutti.</summary>
        private PactedState OtherBand => Watched;
        private PhaseOneState BagGame => _main ?? State;
#else
        private PactedState OtherBand => null;
        private PhaseOneState BagGame => State;
#endif
        private List<string> BagParty => OtherBand is { } p ? Bands.Company(p) : Journal.Party(BagGame);

        private static (string Zone, int Index) Read(string cell)
        {
            var at = cell.IndexOf(':');
            return (cell.Substring(0, at), int.TryParse(cell.Substring(at + 1), out var n) ? n : -1);
        }

        private void TapCell(string cell, bool twice)
        {
            if (!Playing) return;
            var (zone, index) = Read(cell);
            if (zone == "tab")
            {
                _bagTab = cell;
                _held = null;
            }
            else if (twice && zone == "bag") Wear(index);
            else if (twice && zone == "worn" && _bagTab == "tab:" + Cast.Fosco) State.TakeOff((Slot)index);
            // Con qualcosa in mano, toccare una casella vuota ce lo posa.
            else if (_held != null && zone == "bag" && _held.StartsWith("bag:") && State.Bag[index].Empty)
            {
                State.Swap(Read(_held).Index, index);
                _held = cell;
            }
            else _held = _held == cell ? null : cell;
            ShowBag();
        }

        private void DropCell(string from, string to)
        {
            if (!Playing) return;
            var (source, a) = Read(from);
            var (target, b) = Read(to);
            _held = null;
            if (source == "bag" && target == "bag")
            {
                State.Swap(a, b);
                _held = to;
            }
            else if (source == "bag" && target == "worn") Wear(a);
            else if (source == "bag" && target == "tab" && to != SpellTab && to != "tab:" + Cast.Fosco) Hand(a, to.Substring(4));
            else if (source == "worn" && target == "bag")
            {
                if (State.Bag[b].Empty) State.TakeOff((Slot)a, b);
                else if (Items.Find(State.Bag[b].item)?.Slot == (Slot)a) Wear(b);
                else State.TakeOff((Slot)a);
            }
            else if (source == "spell" && target == "spell") State.SwapPowers(Powers, from.Substring(6), to.Substring(6));
            ShowBag();
        }

        private void Wear(int at)
        {
            var why = State.WhyNotWear(at);
            if (why != null) _view.Toast(why);
            else State.Wear(at);
        }

        private void Hand(int at, string who)
        {
            var why = State.WhyNotHand(at, who);
            var name = Items.Find(State.Bag[at].item)?.Name;
            if (why != null) _view.Toast(why);
            else _view.Toast(State.Hand(at, who) ? $"{Cast.Name(who)} prende «{name}» e se lo mette." : $"{Cast.Name(who)} prende «{name}», ma quello che usa gli sembra meglio.");
            _held = null;
        }

        /// <summary>I poteri di Fosco per nome, compresa la Deflagrazione.</summary>
        private IEnumerable<string> Powers => State.spells.Prepend(nameof(Act.Deflagrazione));

        private static string FrameOf(Item i) => i == null || i.Rarity <= Rarity.NonComune ? "casella" : i.Rarity <= Rarity.MoltoRaro ? "casella-rara" : "casella-leggendaria";

        private void ShowBag()
        {
            var s = BagGame;
            s.PackStory();
            var party = BagParty;
            var page = new PhaseOneView.BagPage { Coins = null };
            foreach (var w in party) page.Tabs.Add(("tab:" + w, Cast.Name(w), _bagTab == "tab:" + w));
            var other = OtherBand;
            if (other == null) page.Tabs.Add((SpellTab, "Magie", _bagTab == SpellTab));
            page.Xp = other != null ? $"Livello {other.level}" : s.LevelText;
            page.XpFraction = other != null ? 0 : s.LevelProgress;

            var who = _bagTab == SpellTab ? Cast.Fosco : _bagTab.Substring(4);
            var kit = s.KitOf(who);
            page.Who = who;
            page.Worn = kit.Worn.ToList();
            page.Coins = $"{kit.coins} " + (who == Cast.Fosco ? "di Fosco" : "di " + Cast.Name(who));
            page.WhoInfo = who == Cast.Fosco ? "Il tuo warlock" : other != null && who == other.who ? $"Il tuo warlock, livello {other.level}" : "Senza patto: si veste da sé";
            page.Sheet = ItemText.Sheet(other != null ? Bands.Party(other).Find(f => f.id == who) : who == Cast.Fosco ? s.Fosco() : who == Cast.Ottavia ? s.Ottavia() : s.Nello());
            if (_bagTab == SpellTab) SpellPage(page);
            else
            {
                for (var i = 0; i < Wardrobe.Slots; i++)
                {
                    var item = kit.At((Slot)i);
                    var id = "worn:" + i;
                    page.Body.Add(new PhaseOneView.Cell
                    {
                        Id = id, Icon = item?.Icon, Frame = item == null ? "posto" : FrameOf(item), Hint = Items.SlotNames[i], On = _held == id, Fixed = who != Cast.Fosco,
                        Mark = Mark(item), Rarity = item == null ? 0 : (int)item.Rarity
                    });
                }
                if (who == Cast.Fosco) BagPage(page, party);
                else CompanionPage(page, kit, who);
            }
            _view.ShowBag(page);
        }

        private static string Mark(Item i) => i == null || i.Rarity == Rarity.Comune ? null : char.ToUpperInvariant(Items.Name(i.Rarity)[0]) + Items.Name(i.Rarity).Substring(1);

        /// <summary>Una cosa, per la scheda del confronto; null = il posto è vuoto.</summary>
        private static PhaseOneView.Half HalfOf(string head, Item i, bool words = true) => i == null
            ? new PhaseOneView.Half { Head = head, Name = "Niente" }
            : new PhaseOneView.Half { Head = head, Icon = i.Icon, Name = i.Name, Kind = ItemText.Kind(i), Rarity = (int)i.Rarity, Words = words ? ItemText.Words(i) : new List<string>() };

        private static string HeadOf(Item i) => i.Slot == Slot.Arma || i.Slot == Slot.Sinistra ? "Ha in mano" : "Ha addosso";

        private void BagPage(PhaseOneView.BagPage page, List<string> party)
        {
            var s = State;
            var body = Wardrobe.BodyOf(s, Cast.Fosco);
            for (var i = 0; i < s.Bag.Count; i++)
            {
                var c = s.Bag[i];
                var item = c.Empty ? null : Items.Find(c.item);
                var weak = item != null && item.Wearable && !body.CanUse(item);
                page.Grid.Add(new PhaseOneView.Cell
                {
                    Id = "bag:" + i, Icon = item?.Icon, Frame = FrameOf(item), Badge = c.count > 1 ? c.count.ToString() : null, On = _held == "bag:" + i,
                    Mark = Mark(item), Rarity = item == null ? 0 : (int)item.Rarity, Dim = weak, Tag = weak ? "Non sa usarlo" : null, Tone = weak ? PhaseOneView.Weak : null
                });
            }
            page.Room = Bolas.EndlessInventory(s) ? "Zaino senza fondo" : $"{s.Bag.Count(x => x.Empty)} posti liberi su {s.Bag.Count}";
            page.Note = "Trascina per spostare, vestire o passare a un compagno. Due clic per scambiare o togliere.";
            if (_held == null)
            {
                Welcome(page);
                return;
            }
            var (zone, index) = Read(_held);
            var held = zone == "worn" ? s.KitOf(Cast.Fosco).At((Slot)index) : s.Bag[index].Empty ? null : Items.Find(s.Bag[index].item);
            if (held == null)
            {
                if (zone == "worn")
                {
                    page.Title = Items.SlotNames[index];
                    page.Lines.Add("Qui non ha niente.");
                }
                else Welcome(page);
                return;
            }
            Describe(page, held);
            page.Lines.AddRange(Keepsakes.About(s, held.Id));
            page.Warning = ItemText.Warning(s, held);
            if (zone == "worn")
            {
                page.Buttons.Add(("Togli", !s.fighting, true, () => Then(() =>
                {
                    if (!s.TakeOff((Slot)index)) _view.Toast("L’inventario è pieno.");
                    _held = null;
                })));
                return;
            }
            if (held.Wearable)
            {
                Compare(page, held, index);
                page.Buttons.Add((page.ActNote != null ? "Scambia" : "Indossa", s.WhyNotWear(index) == null, true, () => Then(() => Wear(index))));
                foreach (var w in party.Where(w => w != Cast.Fosco))
                    page.Buttons.Add(("Dai a " + Cast.Name(w), s.WhyNotHand(index, w) == null, false, () => Then(() => Hand(index, w))));
            }
            if (held.Id == Items.Potion)
            {
                page.Lines.Add($"Come tutti, Fosco ne tiene di scorta: {Market.PotionsWanted(s, Cast.Fosco)}. Quelle che mancano le compra al mercato, a {Market.PotionPrice} monete l’una.");
                foreach (var w in party)
                    page.Buttons.Add(($"La beve {Cast.Name(w)} ({Rest.Hp(s, w)}/{Rest.MaxHp(s, w)})", s.WhyNotDrink(w) == null, false, () => Then(() =>
                    {
                        _view.Toast($"{Cast.Name(w)} riprende {s.Drink(w)} punti vita.");
                        if (s.Count(Items.Potion) == 0) _held = null;
                    })));
            }
            if (held.Story || Keepsakes.Tells(s, held.Id))
            {
                page.Note = "Questa Fosco non la butta: ha una storia.";
                return;
            }
            page.Buttons.Add((_dropping == index ? "Sicuro? Butta" : "Butta via", !s.fighting, false, () =>
            {
                // Non si torna indietro: serve un secondo clic.
                var sure = _dropping == index;
                _dropping = sure ? -1 : index;
                if (sure)
                {
                    s.Drop(index);
                    _held = null;
                }
                ShowBag();
            }));
            if (_dropping != index) _dropping = -1;
        }

        /// <summary>Quello che ha addosso accanto a quello che si è scelto: cosa esce, cosa entra e cosa cambia.</summary>
        private void Compare(PhaseOneView.BagPage page, Item held, int at)
        {
            var kit = State.KitOf(Cast.Fosco);
            var then = ItemText.With(kit, held);
            page.Pair = new PhaseOneView.Pair
            {
                Now = HalfOf(HeadOf(held), kit.At(held.Slot)), Then = HalfOf("Al suo posto", held), Warning = page.Warning,
                Rows = ItemText.Rows(kit, then, Wardrobe.BodyOf(State, Cast.Fosco), held.Slot)
            };
            if (State.WhyNotWear(at) is { } why)
            {
                page.Pair.Warning = why;
                return;
            }
            var enters = page.Grid[at];
            (enters.Tag, enters.Tone, enters.Dim) = ("Entra", PhaseOneView.Good, false);
            var leaves = Enumerable.Range(0, Wardrobe.Slots).Where(i => kit[(Slot)i].Length > 0 && kit[(Slot)i] != then[(Slot)i]).ToList();
            // La stessa cosa due volte: si scambiano lo stesso.
            if (leaves.Count == 0 && kit[held.Slot].Length > 0) leaves.Add((int)held.Slot);
            foreach (var i in leaves) (page.Body[i].Tag, page.Body[i].Tone) = ("Esce", PhaseOneView.Bad);
            if (leaves.Count > 0) page.ActNote = string.Join(" e ", leaves.Select(i => $"«{kit.At((Slot)i).Name}»")) + (leaves.Count == 1 ? " torna nello zaino." : " tornano nello zaino.");
        }

        private int _dropping = -1;

        private void Then(Action what)
        {
            what();
            ShowBag();
        }

        private static void Describe(PhaseOneView.BagPage page, Item item)
        {
            page.Title = item.Name;
            page.Rarity = (int)item.Rarity;
            page.Kind = ItemText.Kind(item);
            page.Lines = ItemText.Lines(item);
            page.Quote = item.Quote.Length > 0 ? item.Quote : null;
        }

        private void Welcome(PhaseOneView.BagPage page)
        {
            var pieces = State.Fosco().setPieces;
            page.Title = "L’inventario di Fosco";
            if (pieces == 0)
            {
                page.Lines.Add("Tocca una casella per vedere cosa c’è dentro.");
                return;
            }
            page.Kind = $"Set della Tessitrice: {pieces} pezzi su {Items.All.Count(i => i.Set == Items.WeaverSet)}";
            foreach (var (n, text) in Items.WeaverBonus) page.Lines.Add($"{(pieces >= n ? "✓" : "·")} {n} pezzi: {text}");
        }

        private void CompanionPage(PhaseOneView.BagPage page, Kit kit, string who)
        {
            var spare = Market.Spare(BagGame, who);
            for (var i = 0; i < Math.Max(PhaseOneState.BagSize, spare.Count); i++)
            {
                var item = i < spare.Count ? Items.Find(spare[i]) : null;
                page.Grid.Add(new PhaseOneView.Cell { Id = "own:" + i, Icon = item?.Icon, Frame = item == null ? "casella-chiusa" : FrameOf(item), On = _held == "own:" + i, Fixed = true, Mark = Mark(item), Rarity = item == null ? 0 : (int)item.Rarity });
            }
            page.Note = "Sceglie sempre il meglio di quello che ha e che sa usare." + (OtherBand == null ? " Tu puoi solo passargli qualcosa dall’inventario di Fosco." : "");
            if (_held == null)
            {
                page.Title = "La roba di " + Cast.Name(who);
                page.Lines.Add("Sa usare: " + string.Join(", ", Wardrobe.BodyOf(BagGame, who).Knows.Select(Items.Name)) + ".");
                return;
            }
            var (zone, index) = Read(_held);
            var held = zone == "worn" ? kit.At((Slot)index) : index < spare.Count ? Items.Find(spare[index]) : null;
            if (held != null) Describe(page, held);
            if (held == null && zone == "worn") page.Title = Items.SlotNames[index];
            page.Quote = null;
        }

        private static readonly Dictionary<Habit, string> HabitLabels = new Dictionary<Habit, string> { [Habit.Always] = "Sempre", [Habit.StrongOnly] = "Solo coi forti", [Habit.Never] = "Mai" };

        private void SpellPage(PhaseOneView.BagPage page)
        {
            var s = State;
            var all = s.InOrder(Powers);
            foreach (var id in all)
                page.Grid.Add(new PhaseOneView.Cell { Id = "spell:" + id, Icon = Icons.Of(id), Frame = "casella-magia", On = _held == "spell:" + id });
            while (page.Grid.Count < PhaseOneState.BagSize) page.Grid.Add(new PhaseOneView.Cell { Id = "none:" + page.Grid.Count, Frame = "casella-chiusa", Fixed = true });
            page.Note = "Trascina una magia su un’altra per scambiarle: nello scontro la barra segue quest’ordine. Quelle nuove arrivano di notte, nel sogno.";
            page.Sheet = new List<(string, string)> { ("Magie per scontro", Spells.Charges(s.level).ToString()), ("Trucchetti", "senza limite") };
            var branch = Spells.BranchOf(s.branch);
            if (branch != null) page.Sheet.Add(("Strada", branch.Name));
            if (s.spells.Count == 0) page.Sheet.RemoveAt(0);
            var held = _held != null && _held.StartsWith("spell:") ? _held.Substring(6) : null;
            if (held == null)
            {
                page.Title = "Le magie di Fosco";
                page.Lines.Add(branch != null ? branch.Passive : "Tocca un’icona per sapere cosa fa.");
                return;
            }
            var spell = Spells.Find(held);
            if (spell == null)
            {
                page.Title = "Deflagrazione";
                page.Kind = "Il colpo del patto · azione, senza limite";
                page.Lines.Add("1d10 da lontano. Può far cadere anche quello che sta appeso.");
                return;
            }
            page.Title = spell.Name;
            page.Kind = spell.Cost;
            page.Lines.Add(spell.Text);
            if (spell.Cantrip) return;
            var now = Spells.HabitOf(s, spell.Act);
            page.Lines.Add("Quando Fosco fa da solo la usa:");
            foreach (var h in HabitLabels)
                page.Buttons.Add((h.Value, true, now == h.Key, () => Then(() => Spells.SetHabit(s, spell.Act, h.Key))));
        }

#if FWP_URP
        /// <summary>Mostra per un po' cosa si è guadagnato; il giocatore può chiudere prima.</summary>
        private IEnumerator ShowSpoils(Spoils spoils)
        {
            if (spoils == null) yield break;
            if (_away)
            {
                var coins = spoils.Coins.Sum(c => c.Coins);
                var told = $"Hanno vinto: +{spoils.Gained} esperienza{(coins > 0 ? $", +{coins} monete" : "")}{(spoils.Items.Count > 0 ? ", " + string.Join(", ", spoils.Items.Select(i => Items.Find(i).Name)) : "")}.";
                _view.Toast(told, Timing.Reading(told));
                yield break;
            }
            var done = false;
            PhaseOneView.Cell Found(string id, bool left)
            {
                var i = Items.Find(id);
                return new PhaseOneView.Cell { Icon = i.Icon, Frame = FrameOf(i), Hint = i.Name, Dim = left };
            }
            _view.ShowSpoils(
                spoils.Coins.Select(c => $"{Cast.Name(c.Who)} +{c.Coins}").ToList(),
                $"+{spoils.Gained} esperienza · {State.LevelText}", State.LevelProgress,
                spoils.Items.Select(i => Found(i, false)).Concat(spoils.Left.Select(i => Found(i, true))).ToList(),
                spoils.Left.Count > 0 ? "L’inventario è pieno: quello in ombra resta a terra." : null,
                () => _view.AskBag(), () => done = true);
            for (var left = Timing.Spoils; !done && !_away && left > 0; left -= Time.deltaTime) yield return null;
            _view.HideSpoils();
        }
#endif
    }

    /// <summary>L'icona di ogni azione e magia, in Resources/UI/Pixel/icone.</summary>
    public static class Icons
    {
        private static readonly Dictionary<string, string> ByAct = new Dictionary<string, string>
        {
            [nameof(Act.Deflagrazione)] = "deflagrazione", [nameof(Act.Spinta)] = "spinta", [nameof(Act.Pozione)] = "pozione", [nameof(Act.Rialza)] = "rialza", [nameof(Act.Strappo)] = "strappo",
            [nameof(Act.Ragnatela)] = "ragnatela", [nameof(Act.FiloCheTira)] = "filo-che-tira", [nameof(Act.MorsoAffamato)] = "morso-affamato", [nameof(Act.Ronzio)] = "ronzio",
            [nameof(Act.Seta)] = "seta-addosso", [nameof(Act.Voce)] = "voce-alle-spalle", [nameof(Act.Marchio)] = "marchio-della-preda", [nameof(Act.Bozzolo)] = "bozzolo-di-spine",
            [nameof(Act.OttoZampe)] = "otto-zampe", [nameof(Act.TreNodi)] = "tre-nodi", [nameof(Act.FiloVivo)] = "filo-vivo", [nameof(Act.PassoSogno)] = "passo-nel-sogno",
            [nameof(Act.ZampeRagno)] = "zampe-di-ragno", [nameof(Act.TelaOmbra)] = "tela-d-ombra", [nameof(Act.Strattone)] = "strattone", [nameof(Act.ColpisciLui)] = "colpisci-lui",
            [nameof(Act.CambioPosto)] = "cambio-di-posto", [nameof(Act.NodoDoppio)] = "nodo-doppio", [nameof(Act.InPosa)] = "in-posa", [nameof(Act.MorsoVedova)] = "morso-della-vedova",
            [nameof(Act.VelenoRitorno)] = "veleno-di-ritorno", [nameof(Act.LameSeta)] = "lame-di-seta", [nameof(Act.UltimaGoccia)] = "ultima-goccia", [nameof(Act.Nidiata)] = "nidiata",
            [nameof(Act.SanguePesante)] = "sangue-pesante", [nameof(Act.NinnaNanna)] = "ninna-nanna", [nameof(Act.GuardaDietro)] = "guarda-dietro", [nameof(Act.Doppi)] = "doppi-nel-buio",
            [nameof(Act.CosaStriscia)] = "cosa-che-striscia", [nameof(Act.FacciaAmica)] = "faccia-amica", [nameof(Act.NessunoRicorda)] = "nessuno-si-ricorda",
            [nameof(Act.TagliaFilo)] = "taglia-il-filo", [nameof(Act.Teatrino)] = "teatrino", [nameof(Act.BurattinoVuoto)] = "burattino-vuoto", [nameof(Act.BacioAmaro)] = "bacio-amaro",
            [nameof(Act.StessoIncubo)] = "stesso-incubo"
        };

        public const string EndTurn = "fine-turno";

        public static string Of(string act) => ByAct.TryGetValue(act, out var i) ? i : "patto";
        public static string Of(Act act) => Of(act.ToString());
    }
}
