using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Una benedizione del Lord: un passivo permanente, scelto tra 3 carte dopo un Sigillo o una conquista.</summary>
    public sealed class Boon
    {
        public string Id { get; }
        public string Name { get; }
        public string Text { get; }

        public Boon(string id, string name, string text)
        {
            Id = id;
            Name = name;
            Text = text;
        }

        public const string Fame = "fame";
        public const string Decima = "decima";
        public const string Stendardo = "stendardo";
        public const string Mura = "mura";
        public const string Ariete = "ariete";
        public const string Carestia = "carestia";
        public const string Richiamo = "richiamo";
        public const string Carne = "carne";
        public const string Eterni = "eterni";
        public const string Sussurri = "sussurri";
        public const string Mano = "mano";
        public const string Pietra = "pietra";
        public const string Sangue = "sangue";
        public const string Occhio = "occhio";

        public static readonly IReadOnlyList<Boon> All = new[]
        {
            new Boon(Fame, "Fame di anime", "Ogni warlock ti rende 1 Potere in più al giorno."),
            new Boon(Decima, "Decima", "Il tributo delle vittorie sale del 25%."),
            new Boon(Stendardo, "Stendardo oscuro", "Ogni 3 zone che controlli rendono 1 Potere in più al giorno."),
            new Boon(Mura, "Mura d'ombra", "Le tue zone hanno il 25% di difesa in più."),
            new Boon(Ariete, "Ariete d'ossa", "Nei tuoi assedi si costruiscono 2 macchine al giorno invece di 1."),
            new Boon(Carestia, "Carestia", "I luoghi che assedi partono con 2 giorni di provviste in meno."),
            new Boon(Richiamo, "Richiamo profondo", "Le evocazioni costano il 20% in meno."),
            new Boon(Carne, "Carne del mondo", "I mostri che evochi hanno il 25% di Forza in più."),
            new Boon(Eterni, "Guardiani eterni", "I tuoi mostri di guardia restano il doppio dei giorni."),
            new Boon(Sussurri, "Mille sussurri", "La tua Influenza cresce del 50% più in fretta."),
            new Boon(Mano, "Mano sul cuore", "Ogni 10 giorni la Diffidenza dei tuoi warlock scende di 1."),
            new Boon(Pietra, "Pelle di pietra", "I tuoi warlock hanno +1 ai tiri per colpire."),
            new Boon(Sangue, "Sangue freddo", "Lo Stress dei tuoi warlock cala di 1 in più al giorno."),
            new Boon(Occhio, "Occhio del sovrano", "Imporre una reliquia costa 3 Potere in meno e il rischio di rifiuto cala del 10%."),
        };

        public static Boon Get(string id) => All.FirstOrDefault(b => b.Id == id);
    }

    /// <summary>Tre carte tra cui sceglierne una.</summary>
    public sealed class BoonOffer
    {
        public string Id { get; set; }
        public string LordId { get; set; }
        public string Reason { get; set; }
        public List<string> Options { get; } = new List<string>();
    }

    public sealed partial class Simulation
    {
        public bool Has(string lordId, string boonId) => State.Lord(lordId)?.Boons.Contains(boonId) == true;

        /// <summary>Dopo un Sigillo o una conquista: 3 carte a caso tra quelle che il Lord non ha. L'IA sceglie subito.</summary>
        private void OfferBoons(Lord lord, string reason)
        {
            if (lord == null) return;
            var pending = State.BoonOffers.Where(o => o.LordId == lord.Id).SelectMany(o => o.Options);
            var pool = Boon.All.Select(b => b.Id).Where(id => !lord.Boons.Contains(id) && !pending.Contains(id)).ToList();
            if (pool.Count == 0) return;
            R.Shuffle(pool);
            var offer = new BoonOffer { Id = State.NewId("bo"), LordId = lord.Id, Reason = reason };
            offer.Options.AddRange(pool.Take(3));
            if (lord.IsPlayer) State.BoonOffers.Add(offer);
            else lord.Boons.Add(R.Pick(offer.Options));
        }

        public string ChooseBoon(string offerId, int index)
        {
            var offer = State.BoonOffers.FirstOrDefault(o => o.Id == offerId);
            if (offer == null) return "Questa scelta non c'è più.";
            if (index < 0 || index >= offer.Options.Count) return "Carta non valida.";
            var lord = State.Lord(offer.LordId);
            lord.Boons.Add(offer.Options[index]);
            State.BoonOffers.Remove(offer);
            RefreshItemBonuses();
            Emit("benedizione_lord", null, null, lord.Id, Boon.Get(offer.Options[index]).Name);
            return null;
        }

        public int SummonCost(string lordId, SummonKind kind) =>
            Has(lordId, Boon.Richiamo) ? (int)Math.Ceiling(kind.Cost * 0.8) : kind.Cost;

        private void BoonDay()
        {
            var day = State.Day;
            foreach (var lord in State.Lords.Where(l => !l.InOblivion))
            {
                var warlocks = State.WarlocksOf(lord.Id).ToList();
                if (Has(lord.Id, Boon.Fame)) lord.Earn(warlocks.Count, "benedizioni");
                if (Has(lord.Id, Boon.Stendardo)) lord.Earn(State.Map.Regions.Count(r => r.OwnerLordId == lord.Id) / Math.Max(1, Balance.Current.stendardoZonesPerPower), "benedizioni");
                if (Has(lord.Id, Boon.Mano) && day % 10 == 0) foreach (var h in warlocks) h.Pact.AddDistrust(-1);
                if (Has(lord.Id, Boon.Sangue)) foreach (var h in warlocks) h.AddStress(-1);
            }
            RefreshItemBonuses();
        }
    }
}
