using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>L'esercito nella pagina dei nidi, e il riquadro in cui si dà un nome al regno.</summary>
    public sealed partial class PhaseOneView
    {
        /// <summary>L'esercito, come si legge sotto ai nidi. Null = non c'è ancora il covo.</summary>
        public sealed class ArmyRow
        {
            public int Cost, RamCost;
            /// <summary>Com'è messo l'ariete, o null se non c'è; e perché non si può deporre (null = si può).</summary>
            public string Ram, RamWhyNot;
            /// <summary>Un soldato è già con la carovana; ce n'è uno da mandarci.</summary>
            public bool Escorted, CanEscort;
            /// <summary>L'esercito è in giro: dove, e cosa fa.</summary>
            public string Marching;
        }

        /// <summary>Deporre un soldato in un nido; deporre l'ariete; mandare o richiamare la scorta; aprire la scheda di Altamura.</summary>
        public event Action<string> SoldierAsked;
        public event Action RamAsked, EscortAsked, SiegeAsked;
        /// <summary>Scritto il nome del regno.</summary>
        public event Action<string> KingdomNamed;

        private VisualElement _naming;
        private TextField _name;

        private void ShowSoldiers(NestRow n, int cost, VisualElement row)
        {
            var line = Ui.El("f1-card-top", row);
            Portraits.Whole(new PixelCrop("f1-scout-face", line), SiegeFight.Soldier);
            Ui.Text("<b>Fanteria</b>  " + n.Soldiers, "f1-card-text f1-scout-doing", line);
            if (n.SoldierWhyNot == null) Small($"Deponi un soldato · {cost} Potere", "soldato-" + n.Id, () => SoldierAsked?.Invoke(n.Id), line, "btn--gold");
            else Ui.Text(n.SoldierWhyNot, "f1-small", line);
        }

        private void ShowArmy(ArmyRow a, VisualElement page)
        {
            var row = Ui.El("f1-work", page);
            var head = Ui.El("f1-card-top", row);
            Ui.Text("L’ariete", "f1-btn-name f1-gold", head);
            if (a.RamWhyNot == null) Small($"Deponi l’uovo grande · {a.RamCost} Potere", "ariete", () => RamAsked?.Invoke(), head, "btn--gold");
            else if (a.Ram == null) Ui.Text(a.RamWhyNot, "f1-small", head);
            Ui.Text(a.Ram ?? "Uno solo, enorme. Serve per le porte che non si aprono con le buone.", "f1-card-text", row);
            row = Ui.El("f1-work", page);
            Ui.Text(a.Marching ?? "I soldati fanno la guardia ai nidi, o accompagnano la carovana. Per attaccare serve un ordine: quello per Altamura si dà dalla sua scheda.", "f1-card-text", row);
            var buttons = Ui.El("f1-row", row);
            if (a.Escorted || a.CanEscort) Small(a.Escorted ? "Richiama la scorta" : "Manda un soldato con la carovana", "scorta", () => EscortAsked?.Invoke(), buttons);
            Small("Altamura", "altamura", () => SiegeAsked?.Invoke(), buttons);
        }

        // ---------------------------------------------------------------- il nome del regno

        private void BuildNaming() => _naming = Ui.El("f1-fill f1-veil f1-center", Root);

        /// <summary>Si sta scrivendo: i tasti sono lettere, non comandi.</summary>
        public bool Naming => On(_naming);

        /// <summary>Come si chiama il regno. Sotto il tempo va avanti: si può chiudere, e farlo dopo dalla scheda di Altamura.</summary>
        public void ShowNaming(string now, IReadOnlyList<string> ideas, int longest)
        {
            _naming.Clear();
            var box = Ui.El("f1-panel f1-naming", _naming);
            Ui.Text("Come si chiama il tuo regno?", "f1-title", box);
            Ui.Text("Altamura, Gormash e i paesini, da stamattina, sono una cosa sola. La gente pensa che sia di Fosco. Il nome lo scegli tu.", "f1-always", box);
            _name = new TextField { value = string.IsNullOrEmpty(now) ? ideas[0] : now, maxLength = longest, name = "nome-regno" };
            _name.AddToClassList("f1-name-field");
            box.Add(_name);
            var row = Ui.El("f1-row f1-goals", box);
            foreach (var idea in ideas)
            {
                var pick = Ui.Btn(idea, () => _name.value = idea, "f1-btn", row);
                pick.name = "idea-" + idea;
                pick.focusable = false;
            }
            var end = Ui.El("f1-row f1-goals", box);
            var ok = Ui.Btn("Si chiama così", GiveName, "f1-btn f1-strong", end);
            ok.name = "nome-dato";
            ok.focusable = false;
            Ui.Btn("Ci penso ancora", HideNaming, "f1-btn", end).focusable = false;
            Ui.SetVisible(_naming, true);
            _held.Clear();
            _name.Focus();
        }

        private void GiveName() => KingdomNamed?.Invoke(_name.value);

        public void HideNaming()
        {
            Ui.SetVisible(_naming, false);
            // Il campo non deve tenersi i tasti: adesso servono alla mappa.
            _name?.Blur();
            _held.Clear();
        }
    }
}
