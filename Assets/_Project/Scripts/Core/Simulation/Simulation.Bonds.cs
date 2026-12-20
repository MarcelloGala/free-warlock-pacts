using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>
    /// Il legame tra due personaggi: simpatia da -10 (rivali) a +10 (amici), un debito di vita
    /// (chi deve a chi) e l'amore. Cresce con gli eventi, con i bivacchi e con i sussurri del Lord.
    /// </summary>
    public sealed class Bond
    {
        public string A { get; set; }
        public string B { get; set; }
        public int Affinity { get; set; }
        /// <summary>Chi deve la vita all'altro (null = nessun debito).</summary>
        public string DebtorId { get; set; }
        public bool DebtSpoken { get; set; }
        public bool Lovers { get; set; }

        public bool Has(string heroId) => A == heroId || B == heroId;
        public string Other(string heroId) => A == heroId ? B : A;
    }

    public sealed partial class Simulation
    {
        public const int BondMax = 10;

        public Bond FindBond(string a, string b) =>
            a == null || b == null || a == b ? null : State.Bonds.FirstOrDefault(x => (x.A == a && x.B == b) || (x.A == b && x.B == a));

        private Bond BondOf(Hero a, Hero b)
        {
            var bond = FindBond(a.Id, b.Id);
            if (bond != null) return bond;
            bond = new Bond { A = a.Id, B = b.Id };
            State.Bonds.Add(bond);
            return bond;
        }

        public int Affinity(Hero a, Hero b) => a == null || b == null ? 0 : FindBond(a.Id, b.Id)?.Affinity ?? 0;

        private void AddAffinity(Hero a, Hero b, int delta)
        {
            if (a == null || b == null || a == b || delta == 0) return;
            var bond = BondOf(a, b);
            bond.Affinity = Math.Max(-BondMax, Math.Min(BondMax, bond.Affinity + delta));
        }

        /// <summary>I legami di un personaggio con i vivi, dal più forte (in un senso o nell'altro).</summary>
        public IEnumerable<(Hero other, Bond bond)> BondsOf(Hero h) =>
            State.Bonds.Where(b => b.Has(h.Id))
                .Select(b => (other: State.Hero(b.Other(h.Id)), bond: b))
                .Where(x => x.other != null && x.other.Alive && (x.bond.Lovers || x.bond.DebtorId != null || Math.Abs(x.bond.Affinity) >= 3))
                .OrderByDescending(x => x.bond.Lovers ? 99 : Math.Abs(x.bond.Affinity));

        /// <summary>Come si chiama il legame, visto da <paramref name="h"/>.</summary>
        public static string BondLabel(Bond b, Hero h)
        {
            var parts = new List<string>();
            if (b.Lovers) parts.Add("innamorati");
            else if (b.Affinity >= 6) parts.Add("amici fidati");
            else if (b.Affinity >= 3) parts.Add("si stimano");
            else if (b.Affinity <= -6) parts.Add("rivali");
            else if (b.Affinity <= -3) parts.Add("non si sopportano");
            if (b.DebtorId != null) parts.Add(b.DebtorId == h.Id ? "gli deve la vita" : "gli ha salvato la vita");
            return parts.Count == 0 ? "conoscenti" : string.Join(", ", parts);
        }

        // ------------------------------------------------------------------ eventi che legano

        /// <summary>Vincere insieme avvicina; chi è finito a terra deve la vita a chi l'ha tirato fuori.</summary>
        private void BondAfterWin(Party p, IList<Hero> wereDown)
        {
            var standing = State.Standing(p).ToList();
            for (var i = 0; i < standing.Count; i++)
                for (var j = i + 1; j < standing.Count; j++)
                    AddAffinity(standing[i], standing[j], 1);
            foreach (var down in wereDown)
            {
                var saviour = standing.Where(h => h != down).OrderByDescending(h => h.Level).ThenBy(h => h.Id).FirstOrDefault();
                if (saviour == null) continue;
                var bond = BondOf(down, saviour);
                if (bond.DebtorId == null)
                {
                    bond.DebtorId = down.Id;
                    bond.DebtSpoken = false;
                }
                AddAffinity(down, saviour, 2);
            }
        }

        /// <summary>Chi muore lascia un vuoto: gli amici soffrono, chi lo amava di più.</summary>
        private void BondAfterDeath(Hero dead)
        {
            foreach (var bond in State.Bonds.Where(b => b.Has(dead.Id)).ToList())
            {
                var other = State.Hero(bond.Other(dead.Id));
                if (other == null || !other.Alive) continue;
                if (bond.Lovers)
                {
                    other.AddStress(6);
                    other.Remember(new Memory(State.Day, $"ha visto morire {dead.FirstName}, che amava", Tag.Morte, Tag.Vendetta));
                }
                else if (bond.Affinity >= 3)
                {
                    other.AddStress(3);
                    other.Remember(new Memory(State.Day, $"ha visto morire {dead.FirstName}", Tag.Morte));
                }
            }
            State.Bonds.RemoveAll(b => b.Has(dead.Id));
        }

        /// <summary>Seguire il warlock in un ordine difficile avvicina; lasciarlo solo allontana.</summary>
        private void BondAfterOrder(Hero hero, IEnumerable<Hero> companions, bool followed)
        {
            foreach (var c in companions) AddAffinity(hero, c, followed ? 1 : -1);
        }

        /// <summary>Quanto i legami spingono i compagni a seguire il warlock: amicizia, amore, debiti.</summary>
        private double BondFollowBonus(Hero hero)
        {
            var companions = Companions(hero);
            if (companions.Count == 0) return 0;
            var b = Balance.Current;
            var avg = companions.Average(c => (double)Affinity(hero, c));
            var debt = companions.Any(c => FindBond(hero.Id, c.Id)?.DebtorId == c.Id) ? b.bondFollowDebt : 0;
            var love = companions.Any(c => FindBond(hero.Id, c.Id)?.Lovers == true) ? b.bondFollowDebt : 0;
            return avg * b.bondFollowPerPoint + debt + love;
        }

        // ------------------------------------------------------------------ il secondo patto nasce dal party

        /// <summary>
        /// Un compagno vicino a un tuo warlock (stesso party, legame forte) chiede o accetta il patto più volentieri:
        /// costa meno. Vale per tutti i Lord.
        /// </summary>
        public bool IsCompanionCandidate(Lord lord, Hero h)
        {
            if (lord == null || h == null || h.IsWarlock || h.IsHunter || !h.Alive || h.PartyId == null) return false;
            var party = State.Party(h.PartyId);
            if (party == null) return false;
            return State.Members(party).Any(w => w.IsWarlock && !w.IsHunter && w.Pact.LordId == lord.Id
                                                 && Affinity(w, h) >= Balance.Current.bondPactThreshold);
        }
    }
}
