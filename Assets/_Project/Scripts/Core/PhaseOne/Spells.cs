using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un trucchetto (gratis) o una magia (costa una carica) della Tessitrice: come si chiama e cosa fa, per le scritte.</summary>
    public sealed class Spell
    {
        public Act Act;
        public string Name;
        /// <summary>Gratis, si usa quanto si vuole.</summary>
        public bool Cantrip;
        public bool Bonus;
        /// <summary>Due parole per il bottone dello scontro, e la spiegazione per quando si sceglie.</summary>
        public string Info, Text;

        public string Cost => (Bonus ? "Azione bonus" : "Azione") + (Cantrip ? ", gratis" : ", 1 carica");
    }

    /// <summary>
    /// I poteri che Fosco può imparare fino al livello 2, dalla lista approvata ("Ricompense per livello"). La Deflagrazione ce l'ha sempre
    /// e non sta qui; la Ragnatela arriva al livello 2 per tutti, il resto si sceglie di notte, nel sogno.
    /// </summary>
    public static class Spells
    {
        public static readonly Spell Web = new Spell
        {
            Act = Act.Ragnatela, Name = "Ragnatela", Info = "blocca chi c’è dentro",
            Text = "Copre un pezzo di terreno e blocca chi c’è dentro, amici compresi. Resta a terra. Fosco ci cammina."
        };

        public static readonly Spell[] Cantrips =
        {
            new Spell { Act = Act.FiloCheTira, Name = "Filo che tira", Cantrip = true, Info = "1d6 e trascina qui", Text = "1d6 da lontano, e trascina il nemico di 3 metri verso Fosco. Se in mezzo c’è una fossa, peggio per lui." },
            new Spell { Act = Act.MorsoAffamato, Name = "Morso affamato", Cantrip = true, Info = "1d8, 1d12 se è ferito", Text = "1d8 da vicino, che diventa 1d12 se il nemico è già ferito." },
            new Spell { Act = Act.Ronzio, Name = "Ronzio in testa", Cantrip = true, Info = "1d6 e lo confonde", Text = "1d6 da lontano, se non resiste. E resisterà peggio alla prossima magia." },
            new Spell { Act = Act.Seta, Name = "Seta addosso", Cantrip = true, Bonus = true, Info = "ti colpiscono meno", Text = "Fino al prossimo turno chi attacca Fosco tira con -1d4." },
            new Spell { Act = Act.Voce, Name = "Voce alle spalle", Cantrip = true, Bonus = true, Info = "gli toglie la reazione", Text = "Un nemico si volta a guardare, se non resiste. Fosco può allontanarsi da lui senza prendere un colpo." }
        };

        public static readonly Spell[] Common =
        {
            new Spell { Act = Act.Marchio, Name = "Marchio della preda", Bonus = true, Info = "+1d6 a ogni tuo colpo", Text = "Il nemico marchiato subisce 1d6 in più da ogni colpo di Fosco. Se muore, il marchio passa a un altro." },
            new Spell { Act = Act.Bozzolo, Name = "Bozzolo di spine", Bonus = true, Info = "+5 vita, e punge", Text = "5 punti vita in più. Finché durano, chi colpisce Fosco da vicino subisce 5 danni." },
            new Spell { Act = Act.OttoZampe, Name = "Otto zampe", Info = "2d6 a chi hai addosso", Text = "2d6 a tutti i nemici addosso (la metà se resistono), e perdono la reazione. Poi si può scappare." },
            new Spell { Act = Act.TreNodi, Name = "Tre nodi", Info = "ne indebolisce 3", Text = "I 3 nemici più vicini, se non resistono, tirano con -1d4 per colpire e per resistere. Dura 3 turni." },
            new Spell { Act = Act.FiloVivo, Name = "Filo vivo", Info = "2d8, poi 1d8 a turno", Text = "2d8 da lontano, e un filo resta legato al nemico: dal turno dopo, 1d8 sicuro con l’azione bonus. Si spezza oltre i 9 metri." }
        };

        public static IEnumerable<Spell> All => Cantrips.Concat(Common).Prepend(Web);
        public static Spell Find(Act act) => All.FirstOrDefault(s => s.Act == act);
        public static Spell Find(string id) => All.FirstOrDefault(s => s.Act.ToString() == id);

        /// <summary>Cariche per scontro a un dato livello.</summary>
        public static int Charges(int level) => level < 2 ? 0 : level < 3 ? 2 : level < 5 ? 3 : 4;

        /// <summary>Insegna a Fosco i poteri del livello 2 al posto di quelli che aveva.</summary>
        public static void Learn(PhaseOneState s, Act cantrip, Act spell)
        {
            if (!Cantrips.Any(c => c.Act == cantrip) || !Common.Any(c => c.Act == spell)) throw new ArgumentException($"{cantrip} e {spell} non si possono imparare insieme");
            s.spells.Clear();
            s.spells.AddRange(new[] { Web.Act, cantrip, spell }.Select(a => a.ToString()));
        }
    }
}
