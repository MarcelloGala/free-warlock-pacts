using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Heroes
{
    /// <summary>Genera avventurieri stravaganti. Nomi e stranezze dal prototipo D.</summary>
    public sealed class HeroFactory
    {
        public static readonly string[] Names =
        {
            "Ottavia", "Bertoldo", "Ildegarda", "Fosco", "Mirta", "Tancredi", "Zelinda", "Guidobaldo", "Aurelia", "Cosimo",
            "Brunilde", "Ermes", "Nives", "Lapo", "Ginevra", "Sigismondo", "Violante", "Teodoro", "Rosmunda", "Pippo",
            "Clotilde", "Anselmo", "Elvira", "Gualtiero", "Odile", "Melchiorre", "Fiordaliso", "Arduino"
        };

        public static readonly string[] Epithets =
        {
            "dalle Sette Dita", "senza Ombra", "di Nessun Luogo", "Mezzaluna", "Mani di Cenere", "da Borgofosco",
            "Tre Inverni", "Occhiodoro", "dei Corvi", "Senzaluna", "Ventofreddo", "della Cometa", "Spinagrigia",
            "dal Ponte Rotto", "Brasca", "Sorriso Storto"
        };

        public static readonly string[] Quirks =
        {
            "colleziona denti di drago", "parla solo in rima", "ha il terrore delle galline", "crede di essere un re in esilio",
            "porta sempre un ombrello", "ruba cucchiai d'argento", "ride ai funerali", "scrive lettere a sua madre ogni sera",
            "dorme in piedi come i cavalli", "dà un nome a ogni spada", "non si toglie mai l'elmo",
            "sostiene di aver ucciso un dio minore", "conta tutto ciò che vede", "odia la musica dei bardi",
            "tratta il suo mulo come un principe"
        };

        /// <summary>Battuta tipica legata alla stranezza, stesso indice di <see cref="Quirks"/>.</summary>
        public static readonly string[] QuirkLines =
        {
            "Se laggiù c'è un drago, il dente più grosso è mio.", "Il sentiero è lungo e il sole è già alto, se arriva un nemico gli faccio un bel salto.",
            "Avete sentito? Un chiocciare. Io torno indietro.", "Quando riavrò il mio trono vi farò tutti baroni. Forse.",
            "Ridete pure. Quando pioveranno frecce, chi sarà all'asciutto?", "Qualcuno ha visto il mio cucchiaio? No, intendo quello nuovo.",
            "Se moriamo, prometto di non ridere. Troppo.", "Cara mamma, oggi abbiamo camminato. Tanto. Ti voglio bene.",
            "Non sto dormendo. Sto meditando. In piedi.", "Vi presento Gertrude. Gertrude, saluta.",
            "No, l'elmo non me lo tolgo. Nemmeno per mangiare.", "Ve l'ho già raccontato del dio minore? Era alto così.",
            "Quarantasette alberi. Quarantotto.", "Se quel bardo attacca un'altra ballata, lo lancio nel fiume.",
            "Sua Altezza il mulo ha sete. Ci fermiamo."
        };

        private readonly IRandom _random;
        private int _nextId;

        public HeroFactory(IRandom random, int firstId = 1)
        {
            _random = random;
            _nextId = firstId;
        }

        public int NextId => _nextId;

        public Hero Create(string regionId, ISet<string> usedNames = null, HeroClass heroClass = null)
        {
            string name;
            var attempts = 0;
            do
            {
                name = _random.Pick(Names) + " " + _random.Pick(Epithets);
            } while (usedNames != null && usedNames.Contains(name) && ++attempts < 20);

            var traits = Enumerable.Range(0, 6).Select(i => (Trait)i).ToList();
            _random.Shuffle(traits);

            var hero = new Hero("h" + _nextId++, name, heroClass ?? _random.Pick(HeroClass.All), _random.Pick(Quirks),
                traits.Take(2).ToList(), regionId)
            {
                Attitude = (PowerAttitude)_random.Range(0, 4),
                Ambition = _random.Pick(Attitudes.Ambitions)
            };
            hero.RestockPotions(Combat.PotionRules.Cap(hero.Level));
            return hero;
        }

        public static string QuirkLine(Hero hero)
        {
            var i = System.Array.IndexOf(Quirks, hero.Quirk);
            return i >= 0 ? QuirkLines[i] : "...";
        }
    }
}
