using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quante volte si può ancora fare (o si è già fatta) una cosa che torna solo dormendo.</summary>
    [Serializable]
    public sealed class Usage
    {
        public string what = "";
        public int count;
    }

    /// <summary>Una cosa che una classe impara a un certo livello: il nome e cosa fa, per il diario.</summary>
    public sealed class Feature
    {
        public int Level;
        public string Name, Text;
    }

    /// <summary>Un trucchetto o una magia dei compagni, e da che livello si impara.</summary>
    public sealed class ClassSpell
    {
        public Act Act;
        public string Name, Text;
        public int Level;
        public bool Cantrip;
        /// <summary>Il livello della magia in D&amp;D: serve alle cure di chi segue la Vita.</summary>
        public int Rank = 1;
    }

    /// <summary>Una delle otto classi dei compagni.</summary>
    public sealed class ClassInfo
    {
        public string Id, Name;
        /// <summary>Al livello 5 colpisce due volte.</summary>
        public bool Fighter;
        /// <summary>Quante magie sa e quante ne lancia: 0 nessuna, 1 come il paladino, 2 come il mago.</summary>
        public int Magic;
        public Feature[] Features = Array.Empty<Feature>();
        public ClassSpell[] Cantrips = Array.Empty<ClassSpell>(), Spells = Array.Empty<ClassSpell>();
    }

    /// <summary>
    /// Azioni e magie delle otto classi, livelli da 1 a 5: la scheda "Classi e magie" del GDD, presa dal SRD 5.2.1 e semplificata apposta. Il warlock non è
    /// qui (vedi <see cref="Spells"/>). Cosa fanno davvero nello scontro è in Fight.Classes.cs e Fight.ClassSpells.cs; quando le usano, in Fight.AutoClasses.cs.
    /// </summary>
    public static class Classes
    {
        public const string Barbarian = "barbaro", Fighter = "guerriero", Rogue = "ladro", Paladin = "paladino", Ranger = "ranger", Cleric = "chierico", Wizard = "mago", Bard = "bardo";

        /// <summary>Gli stili di combattimento, scelti secondo quello che hanno in mano.</summary>
        public const string Defending = "difesa", Archery = "arco", TwoHanded = "due mani", TwoWeapons = "due armi";

        /// <summary>I caratteri che spostano le scelte.</summary>
        public const string Timid = "pauroso", Bold = "coraggioso", Kind = "generoso";

        private static Feature F(int level, string name, string text) => new Feature { Level = level, Name = name, Text = text };
        private static ClassSpell C(Act act, string name, string text) => new ClassSpell { Act = act, Name = name, Text = text, Cantrip = true, Level = 1, Rank = 0 };
        private static ClassSpell M(Act act, string name, string text, int level = 1) => new ClassSpell { Act = act, Name = name, Text = text, Level = level, Rank = level >= 5 ? 3 : level >= 3 ? 2 : 1 };

        private static readonly ClassSpell Blessing = M(Act.Benedizione, "Benedizione", "Tre compagni tirano con +1d4.");
        private static readonly ClassSpell HealingWord = M(Act.ParolaGuaritrice, "Parola guaritrice", "Cura 2d4 da lontano, e rialza chi è a terra.");

        public static readonly ClassInfo[] All =
        {
            new ClassInfo
            {
                Id = Barbarian, Name = "Barbaro", Fighter = true,
                Features = new[]
                {
                    F(1, "Ira", "Due volte al giorno, tre dal livello 3: per lo scontro dimezza i danni delle armi e ne fa 2 in più."), F(1, "Difesa senza armatura", "Senza armatura si difende anche con la costituzione."),
                    F(2, "Attacco irruento", "Colpisce con vantaggio, e fino al prossimo turno anche chi lo attacca."), F(2, "Percezione del pericolo", "Evita meglio trappole e magie ad area."),
                    F(3, "Frenesia (Berserker)", "Durante l’Ira il primo colpo a segno con Attacco irruento fa 2d6 in più."), F(5, "Due colpi, passo veloce", "Attacca due volte, e si muove di 3 metri in più.")
                }
            },
            new ClassInfo
            {
                Id = Fighter, Name = "Guerriero", Fighter = true,
                Features = new[]
                {
                    F(1, "Stile di combattimento", "Difesa, arco o armi a due mani, secondo quello che porta."), F(1, "Recuperare energie", "Due volte al giorno si cura di 1d10 più il livello."),
                    F(2, "Azione impetuosa", "Una volta a scontro fa un’azione in più."), F(3, "Critico migliorato (Campione)", "Colpo critico con 19 e 20."),
                    F(5, "Due colpi", "Attacca due volte."), F(5, "Spostamento tattico", "Quando recupera energie si muove di metà del suo passo, e nessuno lo colpisce.")
                }
            },
            new ClassInfo
            {
                Id = Rogue, Name = "Ladro",
                Features = new[]
                {
                    F(1, "Mani esperte", "È due volte più bravo a nascondersi e a indagare, e in missione cerca un indizio in più."), F(1, "Attacco furtivo", "Una volta a turno fa 1d6 in più, se ha vantaggio o se un compagno è addosso al nemico. 2d6 dal livello 3, 3d6 dal 5."),
                    F(2, "Azione scaltra", "Con l’azione bonus scatta, si sgancia o si nasconde."), F(3, "Mira ferma", "Se non si muove, il prossimo colpo ha vantaggio."),
                    F(3, "Mani veloci (Furfante)", "Con l’azione bonus dà una pozione a un compagno."), F(5, "Colpo astuto", "Rinuncia a 1d6 di furtivo per avvelenare, far cadere o allontanarsi."),
                    F(5, "Schivata prodigiosa", "Dimezza i danni di un colpo, come reazione.")
                }
            },
            new ClassInfo
            {
                Id = Paladin, Name = "Paladino", Fighter = true, Magic = 1,
                Features = new[]
                {
                    F(1, "Imposizione delle mani", "Cura da una riserva di 5 punti per livello, al giorno. Con 5 punti toglie il veleno."), F(2, "Stile di combattimento", "Come il guerriero."),
                    F(2, "Punizione divina", "Dopo un colpo in mischia, 2d8 in più, 3d8 contro i non morti. La prima del giorno è gratis, le altre costano una carica."),
                    F(3, "Arma consacrata (Devozione)", "Una volta a scontro: da lì in poi colpisce meglio, con il carisma."), F(5, "Due colpi", "Attacca due volte.")
                },
                Spells = new[]
                {
                    Blessing, M(Act.ScudoFede, "Scudo della fede", "+2 alla Difesa di un compagno."), M(Act.Eroismo, "Eroismo", "Un compagno non si spaventa, e prende 3 punti vita temporanei a turno."),
                    M(Act.Comando, "Comando", "Un nemico che non resiste perde il turno, scappa, cade a terra o butta l’arma."), M(Act.Aiuto, "Aiuto", "5 punti vita in più a tre compagni.", 5)
                }
            },
            new ClassInfo
            {
                Id = Ranger, Name = "Ranger", Fighter = true, Magic = 1,
                Features = new[]
                {
                    F(1, "Marchio del cacciatore", "Marchia un nemico: 1d6 in più a ogni colpo. Se cade, il marchio passa a un altro. Gratis due volte al giorno."), F(2, "Stile di combattimento", "Arco, o due armi."),
                    F(2, "Esploratore esperto", "In viaggio la strada è più breve, e gli agguati sono meno."), F(3, "Sterminatore di colossi (Cacciatore)", "Una volta a turno 1d8 in più a chi è già ferito."),
                    F(5, "Due colpi", "Attacca due volte.")
                },
                Spells = new[]
                {
                    M(Act.ColpoIntrappolante, "Colpo intrappolante", "Dopo un colpo, i rovi bloccano il nemico e lo feriscono."), M(Act.Bacche, "Bacche benefiche", "Dieci bacche al giorno, da 1 punto vita: le dividono dopo lo scontro."),
                    M(Act.NubeNebbia, "Nube di nebbia", "Un’area dove nessuno vede niente."), M(Act.CrescitaSpine, "Crescita di spine", "Un’area che fa 2d4 ogni metro e mezzo a chi ci si muove.", 5),
                    M(Act.SenzaTracce, "Passare senza tracce", "Il gruppo arriva di sorpresa: i nemici cominciano dopo.", 5)
                }
            },
            new ClassInfo
            {
                Id = Cleric, Name = "Chierico", Magic = 2,
                Features = new[]
                {
                    F(1, "Ordine divino", "Protettore, con le armature pesanti, o Taumaturgo, con un trucchetto in più."), F(2, "Scintilla divina", "Due volte al giorno 1d8 di cura, o di danno, fino a 9 metri."),
                    F(2, "Scacciare i non morti", "Con la stessa riserva fa scappare i non morti vicini."), F(3, "Discepolo della vita (Vita)", "Le magie di cura guariscono di più."),
                    F(5, "Bruciare i non morti", "Quelli che scaccia subiscono anche 3d8.")
                },
                Cantrips = new[]
                {
                    C(Act.FiammaSacra, "Fiamma sacra", "1d8 da lontano, e i ripari non servono."), C(Act.SalvareMorenti, "Salvare i morenti", "Chi è a terra non peggiora più: nessun compagno muore delle sue ferite."),
                    C(Act.Guida, "Guida", "1d4 in più alla prossima prova di un compagno, fuori dallo scontro.")
                },
                Spells = new[]
                {
                    M(Act.CuraFerite, "Cura ferite", "Cura 2d8 a chi tocca."), HealingWord, Blessing, M(Act.DardoTracciante, "Dardo tracciante", "4d6 da lontano, e il prossimo colpo ha vantaggio."),
                    M(Act.Santuario, "Santuario", "Un compagno non viene attaccato finché non attacca."), M(Act.ArmaSpirituale, "Arma spirituale", "Un’arma che vola: 1d8 a ogni turno.", 3),
                    M(Act.BloccaPersone, "Blocca persone", "Una persona resta immobile.", 3), M(Act.GuardianiSpirituali, "Guardiani spirituali", "3d8 e passo dimezzato ai nemici entro 4,5 metri.", 5),
                    M(Act.Rinascita, "Rinascita", "Riporta in vita chi è appena morto, consumando una gemma.", 5)
                }
            },
            new ClassInfo
            {
                Id = Wizard, Name = "Mago", Magic = 2,
                Features = new[]
                {
                    F(1, "Recupero arcano", "Una volta al giorno riprende una carica durante lo scontro."), F(2, "Studioso", "In missione, dove ci sono libri e rovine, cerca un indizio in più."), F(3, "Trucchetto potente (Invocatore)", "I trucchetti fanno metà danno anche a chi resiste, o quando mancano."),
                    F(5, "Memorizzare", "Una volta per riposo cambia una magia prima dello scontro.")
                },
                Cantrips = new[]
                {
                    C(Act.DardoFuoco, "Dardo di fuoco", "1d10 da lontano. Incendia olio e tele."), C(Act.RaggioGelo, "Raggio di gelo", "1d8 da lontano, e rallenta di 3 metri."),
                    C(Act.StrettaFolgorante, "Stretta folgorante", "1d8 in mischia, e toglie la reazione.")
                },
                Spells = new[]
                {
                    M(Act.DardoIncantato, "Dardo incantato", "Tre dardi da 1d4+1 che non mancano mai."), M(Act.Scudo, "Scudo", "+5 alla Difesa fino al prossimo turno, anche contro il colpo che l’ha fatto scattare."),
                    M(Act.ManiBrucianti, "Mani brucianti", "3d6 a chi sta davanti."), M(Act.Sonno, "Sonno", "In un’area piccola i nemici perdono un turno, e poi forse si addormentano."),
                    M(Act.Unto, "Unto", "Un’area dove si scivola."), M(Act.RaggioRovente, "Raggio rovente", "Tre raggi da 2d6, anche su nemici diversi.", 3), M(Act.ImmagineSpeculare, "Immagine speculare", "Tre copie di sé.", 3),
                    M(Act.PallaFuoco, "Palla di fuoco", "8d6 in un’area grande, compagni compresi.", 5), M(Act.Controincantesimo, "Controincantesimo", "Interrompe la magia di un nemico, se non resiste.", 5)
                }
            },
            new ClassInfo
            {
                Id = Bard, Name = "Bardo", Magic = 2,
                Features = new[]
                {
                    F(1, "Ispirazione", "Tre volte al giorno: un compagno aggiunge 1d6 a un colpo fallito."), F(2, "Factotum", "Chi viaggia con lui ha +1 a ogni prova fuori dallo scontro."), F(3, "Parole taglienti (Sapienza)", "Come reazione, toglie un dado di Ispirazione al colpo di un nemico."),
                    F(5, "Fonte d’ispirazione", "L’Ispirazione torna dopo ogni riposo, e diventa 1d8.")
                },
                Cantrips = new[]
                {
                    C(Act.BeffaCrudele, "Beffa crudele", "1d6, e il prossimo colpo del nemico ha svantaggio."), C(Act.LuceSplendente, "Luce splendente", "1d8 da lontano, e il nemico non può nascondersi."),
                    C(Act.IllusioneMinore, "Illusione minore", "Un nemico si volta, e perde la reazione.")
                },
                Spells = new[]
                {
                    HealingWord, M(Act.SussurriDissonanti, "Sussurri dissonanti", "3d6, e il nemico scappa subito."), M(Act.Risata, "Risata incontenibile", "Un nemico cade a terra ridendo, e perde il turno."),
                    M(Act.Luminescenza, "Luminescenza", "I nemici in un’area si colpiscono con vantaggio."), M(Act.Charme, "Charme", "Una persona non attacca finché nessuno la ferisce."),
                    M(Act.Frantumare, "Frantumare", "3d8 in un’area.", 3), M(Act.Suggestione, "Suggestione", "Una persona se ne va a fare una cosa ragionevole che le viene chiesta.", 3),
                    M(Act.TramaIpnotica, "Trama ipnotica", "I nemici in un’area restano fermi finché nessuno li ferisce.", 5), M(Act.ParolaMassa, "Parola guaritrice di massa", "Cura 2d4 a tutti i compagni.", 5)
                }
            }
        };

        public static ClassInfo Find(string id) => Array.Find(All, c => c.Id == id);
        private static readonly Dictionary<Act, ClassSpell> ByAct = All.SelectMany(c => c.Cantrips.Concat(c.Spells)).GroupBy(s => s.Act).ToDictionary(g => g.Key, g => g.First());
        public static ClassSpell SpellOf(Act act) => ByAct.TryGetValue(act, out var s) ? s : null;

        // ---------------------------------------------------------------- chi è cosa

        /// <summary>Le scelte di chi ha un nome: il carattere, e le magie nell'ordine in cui le preferisce.</summary>
        private sealed class Person
        {
            public string Class, Temper = "";
            public Act[] Cantrips = Array.Empty<Act>(), Spells = Array.Empty<Act>();
            /// <summary>Un chierico Taumaturgo ha un trucchetto in più; il Protettore porta l'armatura pesante.</summary>
            public bool Thaumaturge;
        }

        private static readonly Dictionary<string, Person> People = new Dictionary<string, Person>
        {
            [Cast.Ottavia] = new Person { Class = Fighter, Temper = Bold },
            [Cast.Nello] = new Person
            {
                Class = Cleric, Temper = Kind, Thaumaturge = true, Cantrips = new[] { Act.FiammaSacra, Act.SalvareMorenti, Act.Guida },
                Spells = new[] { Act.ParolaGuaritrice, Act.Benedizione, Act.Santuario, Act.ArmaSpirituale, Act.GuardianiSpirituali }
            },
            ["brunilde"] = new Person { Class = Fighter, Temper = Bold },
            ["teofilo"] = new Person
            {
                Class = Cleric, Temper = Timid, Cantrips = new[] { Act.FiammaSacra, Act.Guida },
                Spells = new[] { Act.CuraFerite, Act.DardoTracciante, Act.ParolaGuaritrice, Act.BloccaPersone, Act.Rinascita }
            },
            ["zanna"] = new Person { Class = Barbarian, Temper = Bold },
            ["silvano"] = new Person { Class = Ranger, Temper = Timid, Spells = new[] { Act.ColpoIntrappolante, Act.SenzaTracce, Act.Bacche, Act.NubeNebbia } },
            ["ardesia"] = new Person
            {
                Class = Cleric, Temper = Bold, Cantrips = new[] { Act.FiammaSacra, Act.SalvareMorenti },
                Spells = new[] { Act.ParolaGuaritrice, Act.DardoTracciante, Act.Benedizione, Act.ArmaSpirituale, Act.GuardianiSpirituali }
            },
            ["baldo"] = new Person { Class = Fighter, Temper = Bold },
            ["ombretta"] = new Person { Class = Rogue },
            ["costanza"] = new Person { Class = Paladin, Temper = Kind, Spells = new[] { Act.Benedizione, Act.Aiuto, Act.Comando, Act.ScudoFede } },
            ["ermete"] = new Person
            {
                Class = Wizard, Temper = Timid, Cantrips = new[] { Act.DardoFuoco, Act.StrettaFolgorante },
                Spells = new[] { Act.DardoIncantato, Act.PallaFuoco, Act.Scudo, Act.Sonno, Act.RaggioRovente, Act.ManiBrucianti }
            },
            ["fiorello"] = new Person
            {
                Class = Bard, Cantrips = new[] { Act.BeffaCrudele, Act.LuceSplendente },
                Spells = new[] { Act.ParolaGuaritrice, Act.SussurriDissonanti, Act.TramaIpnotica, Act.Risata, Act.Frantumare, Act.Luminescenza }
            }
        };

        /// <summary>La classe di uno dei compagni; vuota se non ne ha una.</summary>
        public static string Of(string who) => People.TryGetValue(who ?? "", out var p) ? p.Class : "";

        internal static bool KnowsCantrip(string who, Act act) => People.TryGetValue(who ?? "", out var p) && p.Cantrips != null && p.Cantrips.Contains(act);

        // ---------------------------------------------------------------- i numeri

        private static readonly int[] Full = { 1, 2, 3, 3, 4 }, Half = { 1, 1, 2, 2, 3 }, KnownFull = { 2, 3, 4, 4, 5 }, KnownHalf = { 1, 2, 2, 3, 3 };
        private static int At(int[] table, int level) => table[Math.Max(1, Math.Min(table.Length, level)) - 1];

        public static int Charges(string cls, int level) => Find(cls)?.Magic switch { 2 => At(Full, level), 1 => At(Half, level), _ => 0 };
        public static int Known(string cls, int level) => Find(cls)?.Magic switch { 2 => At(KnownFull, level), 1 => At(KnownHalf, level), _ => 0 };

        /// <summary>Quante bacche in un cesto, e quante ne raccoglie al giorno.</summary>
        public const int Berries = 10;

        /// <summary>Le cose che tornano solo dormendo, e quante sono a quel livello.</summary>
        public static IEnumerable<(Act act, int count)> Daily(string cls, int level)
        {
            switch (cls)
            {
                case Barbarian:
                    yield return (Act.Ira, level >= 3 ? 3 : 2);
                    break;
                case Fighter:
                    yield return (Act.RecuperareEnergie, 2);
                    break;
                case Paladin:
                    yield return (Act.ImposizioneMani, 5 * level);
                    if (level >= 2) yield return (Act.Punizione, 1);
                    break;
                case Ranger:
                    yield return (Act.MarchioCacciatore, 2);
                    yield return (Act.Bacche, Berries);
                    break;
                case Cleric:
                    if (level >= 2) yield return (Act.ScintillaDivina, 2);
                    break;
                case Wizard:
                    yield return (Act.RecuperoArcano, 1);
                    if (level >= 5) yield return (Act.Memorizzare, 1);
                    break;
                case Bard:
                    yield return (Act.Ispirazione, 3);
                    break;
            }
        }

        /// <summary>Lo stesso, con quello che aggiunge ciò che ha addosso.</summary>
        private static IEnumerable<(Act act, int count)> Daily(Fighter f) => Daily(f.cls, f.level).Select(u => u.act == Act.Ira && f.Has(Items.Brawl) ? (u.act, u.count + 1) : u);

        /// <summary>Quelle che tornano anche con un riposo breve.</summary>
        private static bool Quick(string what, int level) => what == nameof(Act.Memorizzare) || what == nameof(Act.Ispirazione) && level >= 5;

        // ---------------------------------------------------------------- sulla scheda

        /// <summary>
        /// Mette sulla scheda la classe di <paramref name="who"/>: quello che sa fare a questo livello, le cariche, e quello che gli resta della giornata.
        /// La scheda deve essere già vestita. Chi non ha una classe resta com'è.
        /// </summary>
        public static Fighter Train(Fighter f, string who, int level, Kit kit)
        {
            if (!People.TryGetValue(who ?? "", out var p)) return f;
            return TrainAs(f, p.Class, level, kit, p.Temper, p.Cantrips, p.Spells, p.Thaumaturge);
        }

        /// <summary>Lo stesso per chiunque altro parta all'avventura: conta solo la classe.</summary>
        public static Fighter TrainAs(Fighter f, string cls, int level, Kit kit, string temper = "", IReadOnlyList<Act> cantrips = null, IReadOnlyList<Act> spells = null, bool thaumaturge = false)
        {
            var c = Find(cls) ?? throw new ArgumentException("Classe sconosciuta: " + cls);
            (f.cls, f.level, f.temper) = (cls, level, temper);
            f.prayers = 0;
            // La caratteristica con cui lancia: sale al livello 4.
            f.knack = level >= 4 ? 4 : 3;
            f.charges = Charges(cls, level);
            f.spells.Clear();
            if (c.Cantrips.Length > 0) f.spells.AddRange(Order(cantrips, c.Cantrips).Take(thaumaturge ? 3 : 2).Select(a => a.ToString()));
            f.spells.AddRange(Order(spells, c.Spells).Where(a => SpellOf(a).Level <= level).Take(Known(cls, level)).Select(a => a.ToString()));
            f.uses = Daily(f).Select(u => new Usage { what = u.act.ToString(), count = Math.Max(0, u.count - (kit?.spent.Find(x => x.what == u.act.ToString())?.count ?? 0)) }).ToList();

            var weapon = kit?.At(Slot.Arma);
            f.heavy = weapon != null && !weapon.Far && (weapon.TwoHanded || weapon.DieTwoHands > 0 && kit.At(Slot.Sinistra) == null);
            if (level >= (cls == Fighter ? 1 : 2) && (cls == Fighter || cls == Paladin || cls == Ranger))
            {
                f.style = f.archer ? Archery : cls == Ranger ? kit?.At(Slot.Sinistra) == null ? TwoWeapons : "" : f.heavy ? TwoHanded : Defending;
                if (f.style == Archery) f.toHit += 2;
                if (f.style == Defending && kit?.At(Slot.Corpo) != null) f.armor++;
            }
            if (level < 5) return f;
            if (c.Fighter) f.extraBlows++;
            if (cls == Barbarian) f.speed += 2;
            return f;
        }

        /// <summary>Prima quelle che preferisce, poi le altre della sua classe.</summary>
        private static IEnumerable<Act> Order(IReadOnlyList<Act> liked, ClassSpell[] all) => (liked ?? Array.Empty<Act>()).Concat(all.Select(s => s.Act)).Distinct();

        /// <summary>Lo scontro è finito: quello che ha usato della giornata resta usato.</summary>
        public static void Keep(Kit kit, Fighter f)
        {
            if (f.cls.Length == 0) return;
            kit.spent = Daily(f).Select(u => new Usage { what = u.act.ToString(), count = u.count - f.Left(u.act) }).Where(u => u.count > 0).ToList();
        }

        /// <summary>Un riposo breve: torna solo quello che torna subito.</summary>
        internal static void Nap(Kit kit, int level) => kit.spent.RemoveAll(u => Quick(u.what, level));

        // ---------------------------------------------------------------- fuori dallo scontro

        /// <summary>Con un ranger dal livello 2 la strada è più breve, e gli agguati sono meno.</summary>
        public static bool Guides(string cls, int level) => cls == Ranger && level >= 2;
        public const float GuidedPace = 1.15f, GuidedDanger = 0.6f;

        /// <summary>
        /// Dopo lo scontro il ranger divide le sue bacche, una alla volta, a chi sta peggio. Rende quanta vita riprende ognuno.
        /// </summary>
        /// <param name="missing">Quanta vita manca a ognuno.</param>
        internal static Dictionary<string, int> Share(Kit kit, IEnumerable<(string who, int missing)> missing)
        {
            var eaten = new Dictionary<string, int>();
            var hungry = missing.ToDictionary(m => m.who, m => m.missing);
            var used = kit.spent.Find(u => u.what == nameof(Act.Bacche));
            for (var left = Berries - (used?.count ?? 0); left > 0; left--)
            {
                var worst = hungry.Where(h => h.Value > 0).OrderByDescending(h => h.Value).Select(h => h.Key).FirstOrDefault();
                if (worst == null) break;
                hungry[worst]--;
                eaten[worst] = eaten.TryGetValue(worst, out var n) ? n + 1 : 1;
                if (used == null) kit.spent.Add(used = new Usage { what = nameof(Act.Bacche) });
                used.count++;
            }
            return eaten;
        }

        /// <summary>
        /// Quanta vita in più hanno i nemici, a ogni livello, se accanto a Fosco sono tutti compagni con una classe. Senza questo gli scontri scritti
        /// prima delle classi si vincerebbero quasi sempre: così restano difficili com'erano. Tarato giocandoli (vedi i test "AreFair").
        /// </summary>
        private static readonly float[] Matched = { 0.25f, 0.35f, 0.5f, 0.6f, 1.1f };

        private const int Sharper = 1;

        /// <summary>I nemici reggono di più, secondo quanti sanno il mestiere dall'altra parte. Fosco da solo li trova come prima.</summary>
        internal static void Match(IReadOnlyList<Fighter> all, IReadOnlyList<Fighter> foes)
        {
            var ours = all.Where(f => f.mine).ToList();
            var trained = ours.Where(f => f.cls.Length > 0).ToList();
            if (trained.Count == 0) return;
            var more = 1 + Matched[Math.Min(5, trained.Max(f => f.level)) - 1] * trained.Count / (ours.Count - 0.5f);
            foreach (var f in foes)
            {
                (f.maxHp, f.hp) = ((int)Math.Round(f.maxHp * more), Math.Max(1, (int)Math.Round(f.hp * more)));
                f.rage = (int)Math.Round(f.rage * more);
                if (trained[0].level < 5) continue;
                // Dal livello 5 la vita da sola non basta: gli scontri diventerebbero solo più lunghi.
                f.toHit += Sharper;
                f.damageBonus += Sharper;
            }
        }

        /// <summary>Quello che sa fare, per il diario.</summary>
        public static IEnumerable<string> About(Fighter f)
        {
            var c = Find(f.cls);
            if (c == null) yield break;
            foreach (var x in c.Features.Where(x => x.Level <= f.level)) yield return $"{x.Name}: {x.Text}";
            var known = f.spells.Select(id => Enum.TryParse(id, out Act a) ? SpellOf(a) : null).Where(s => s != null).ToList();
            foreach (var s in known) yield return $"{s.Name}{(s.Cantrip ? " (trucchetto)" : "")}: {s.Text}";
            if (f.charges > 0) yield return f.charges == 1 ? "Una carica per le magie, a scontro." : $"{f.charges} cariche per le magie, a scontro.";
        }
    }
}
