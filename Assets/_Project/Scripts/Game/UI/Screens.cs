using FreeWarlockPacts.Game.Narration;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Le schermate a tutto schermo sopra il gioco: titolo con i 3 slot, scelta del primo patto
    /// (carte dei candidati + anteprima grande) e introduzione a pagine.
    /// </summary>
    public sealed class Screens
    {
        private readonly VisualElement _root;
        private readonly GameController _game;
        private readonly List<SpriteElement> _sprites = new List<SpriteElement>();

        private int _selectedSlot;
        private bool _confirmOverwrite;
        private int _confirmDelete = -1;
        private int _candidate;
        private int _introPage;

        public Screens(VisualElement parent, GameController game)
        {
            _game = game;
            _root = Ui.El("screen", parent);
            Hide();
        }

        public void Hide()
        {
            _root.Clear();
            _sprites.Clear();
            Ui.SetVisible(_root, false);
        }

        public void Animate()
        {
            foreach (var s in _sprites) s.Animate();
        }

        private VisualElement Begin(string classes)
        {
            _root.Clear();
            _sprites.Clear();
            _root.ClearClassList();
            Ui.AddClasses(_root, "screen " + classes);
            Ui.SetVisible(_root, true);
            return _root;
        }

        private SpriteElement Portrait(Hero h, string classes, VisualElement parent, string anim = "idle")
        {
            var sprite = new SpriteElement();
            Ui.AddClasses(sprite, "portrait " + classes);
            var key = SpriteLibrary.KeyFor(h);
            sprite.Set(key, anim, SpriteLibrary.FacesRight(key), SpriteLibrary.TintFor(h), Ui.Hex(h.Class.ColorHex));
            parent.Add(sprite);
            _sprites.Add(sprite);
            return sprite;
        }

        // ================================================================ titolo

        public void ShowTitle()
        {
            var recent = SaveSlots.MostRecent();
            _selectedSlot = recent >= 0 ? recent : 0;
            _confirmOverwrite = false;
            BuildTitle();
        }

        private const string NoScene = "La Fase 1 è in 3D e qui la scena non parte: serve il pacchetto Universal RP (vedi Console).";

        private void BuildTitle() => BuildTitle(null);

        private void BuildTitle(string warning)
        {
            var root = Begin("title-screen");
            var left = Ui.El("title-left", root);
            Ui.Text("FREE WARLOCK PACTS", "title-logo", left);
            Ui.Text("Sei un'entità antica. Loro sono i tuoi patti.", "title-tagline", left);

            var menu = Ui.El("title-menu", left);
            var slots = Enumerable.Range(0, SaveSlots.Count).Select(SaveSlots.Load).ToArray();
            var selected = slots[_selectedSlot];

            Ui.Btn("Nuova partita", () =>
            {
                if (!_game.NewPhaseOne()) BuildTitle(NoScene);
            }, "title-btn btn--pri", menu);
            Ui.Btn("Salta il tutorial", () =>
            {
                if (!_game.NewPhaseOneAfterTutorial()) BuildTitle(NoScene);
            }, "title-btn", menu);
            var auto = SaveSlots.Load(SaveSlots.Auto);
            if (auto != null && auto.Playable)
                Ui.Btn("Riprendi da dove eri", () =>
                {
                    if (!_game.Continue(SaveSlots.Auto)) BuildTitle(NoScene);
                }, "title-btn", menu);
            if (warning != null) Ui.Text(warning, "wrap blood", menu);

            void OldGame()
            {
                if (selected != null && !_confirmOverwrite)
                {
                    _confirmOverwrite = true;
                    BuildTitle();
                    return;
                }
                _game.NewGame(_selectedSlot);
            }

            var compatible = selected != null && selected.Playable;
            var cont = Ui.Btn($"Carica lo slot {_selectedSlot + 1}", () =>
            {
                if (!_game.Continue(_selectedSlot)) BuildTitle(selected.IsPhaseOne ? NoScene : null);
            }, "title-btn", menu);
            cont.SetEnabled(compatible);
            Ui.Btn("Opzioni", BuildOptions, "title-btn", menu);
            Ui.Btn("Crediti", BuildCredits, "title-btn", menu);
            Ui.Btn("Esci", () => _game.QuitGame(), "title-btn", menu);
            Ui.Btn(_confirmOverwrite ? $"Sicuro? Sovrascrivi lo slot {_selectedSlot + 1}" : $"Gioco vecchio (nello slot {_selectedSlot + 1})", OldGame,
                "btn--small" + (_confirmOverwrite ? " btn--bad" : ""), menu);

            var right = Ui.El("title-right", root);
            Ui.Text("Slot di salvataggio", "panel-title", right);
            var actionRows = new Dictionary<int, VisualElement>();
            for (var i = 0; i < SaveSlots.Count; i++)
            {
                var index = i;
                var data = slots[i];
                var card = new Button(() =>
                {
                    _selectedSlot = index;
                    _confirmOverwrite = false;
                    _confirmDelete = -1;
                    BuildTitle();
                }) { text = "" };
                Ui.AddClasses(card, "btn slot" + (i == _selectedSlot ? " slot--on" : ""));
                Ui.Text($"Slot {i + 1}", "slot-num", card);
                if (data == null)
                {
                    Ui.Text("vuoto", "slot-empty", card);
                }
                else
                {
                    Ui.Text(data.lordName, "slot-lord", card);
                    var who = string.IsNullOrEmpty(data.heroClass) ? data.heroName : $"{data.heroName} · {data.heroClass} liv. {data.heroLevel}";
                    Ui.Text(who, "slot-line", card);
                    Ui.Text((data.IsPhaseOne ? "Fase 1" : $"Gioco vecchio, era {data.era}") + $", giorno {data.day} · salvato il {data.savedAt}", "k", card);
                    if (!data.Playable) Ui.Text("Versione precedente del gioco: non si può continuare.", "k blood", card);
                    // Le azioni stanno fuori dal pulsante dello slot, così un clic non seleziona anche lo slot.
                    var actions = Ui.El("row slot-actions");
                    actionRows[index] = actions;
                    if (_confirmDelete == index)
                    {
                        Ui.Text("Eliminare questo salvataggio? Non si torna indietro.", "k blood", actions);
                        Ui.Btn("Sì, elimina", () =>
                        {
                            SaveSlots.Delete(index);
                            FreeWarlockPacts.Game.Narration.TextCacheStore.Delete(index);
                            _confirmDelete = -1;
                            _confirmOverwrite = false;
                            BuildTitle();
                        }, "btn--bad btn--small", actions);
                        Ui.Btn("Annulla", () => { _confirmDelete = -1; BuildTitle(); }, "btn--small", actions);
                    }
                    else
                    {
                        Ui.Btn("Elimina", () => { _confirmDelete = index; BuildTitle(); }, "btn--bad btn--small", actions);
                    }
                }
                right.Add(card);
                if (actionRows.TryGetValue(index, out var row)) right.Add(row);
            }
            Ui.Text("Negli slot salvi tu, quando vuoi. La partita in corso si ricorda da sola a ogni scena e quando esci: la ritrovi con \"Riprendi da dove eri\".", "k", right);
        }

        private void BuildOptions()
        {
            var root = Begin("title-screen");
            var box = Ui.El("panel options", root);
            Ui.Text("Opzioni", "modal-title", box);

            Ui.Text("Narratore", "panel-title", box);
            Ui.Text("Template: frasi già scritte, istantanee. Integrato: un piccolo modello dentro il gioco riscrive le cose che ti riguardano (preghiere, i tuoi warlock, i complotti scoperti). Gira sul tuo PC, offline; il testo arriva qualche secondo dopo.", "k wrap", box);
            var row = Ui.El("row", box);
            Ui.Btn("Template", () => { _game.OptUseLlm = false; BuildOptions(); }, !_game.OptUseLlm ? "btn--on" : null, row);
            Ui.Btn("Integrato", () => { _game.OptUseLlm = true; BuildOptions(); }, _game.OptUseLlm ? "btn--on" : null, row);
            Ui.Text("Stato: " + _game.Narrator.Local.StatusText, "k", box);

            var models = LocalNarrator.AvailableModels();
            if (models.Count > 1)
            {
                Ui.Text("Modello", "panel-title", box);
                var mrow = Ui.El("row-wrap", box);
                foreach (var m in models)
                {
                    var name = m;
                    Ui.Btn(m.Replace(".gguf", ""), () => { _game.OptModel = name; BuildOptions(); }, _game.Narrator.Local.ModelFile == m ? "btn--on" : null, mrow);
                }
            }

            Ui.Text("Velocità iniziale", "panel-title", box);
            var speed = Ui.El("row", box);
            foreach (var v in new[] { 1, 2, 4 })
            {
                var value = v;
                Ui.Btn(v + "x", () => { _game.OptSpeed = value; BuildOptions(); }, _game.OptSpeed == v ? "btn--on" : null, speed);
            }

            Ui.Text("Scene di viaggio", "panel-title", box);
            Ui.Text("Alta: 3D con ombre morbide, sfocatura e aloni. Bassa: 3D più leggero, se il PC fatica. 2D: il disegno piatto di prima.", "k wrap", box);
            var scenes = Ui.El("row", box);
            foreach (var (label, q) in new[] { ("Alta", SceneQuality.Alta), ("Bassa", SceneQuality.Bassa), ("2D", SceneQuality.Piatta) })
            {
                var value = q;
                Ui.Btn(label, () => { _game.OptScenes = value; BuildOptions(); }, _game.OptScenes == q ? "btn--on" : null, scenes);
            }

            Ui.Text("Cartella dei salvataggi", "panel-title", box);
            Ui.Text(Application.persistentDataPath, "k", box);

            var bottom = Ui.El("row", box);
            bottom.style.marginTop = 14;
            Ui.Btn("Indietro", BuildTitle, "btn--pri", bottom);
        }

        private void BuildCredits()
        {
            var root = Begin("title-screen");
            var scroll = new ScrollView();
            scroll.AddToClassList("panel");
            scroll.AddToClassList("options");
            root.Add(scroll);
            Ui.Text("Crediti", "modal-title", scroll);
            Ui.Text("Free Warlock Pacts", "panel-title", scroll);
            foreach (var c in FreeWarlockPacts.Core.Util.Credits.All)
            {
                Ui.Text(c.Title, "panel-title", scroll);
                Ui.Text(c.What, "k wrap", scroll);
                Ui.Text(c.Notice, "k wrap", scroll);
            }
            Ui.Text(FreeWarlockPacts.Core.Util.Credits.Disclaimer, "k wrap", scroll);

            var bottom = Ui.El("row", scroll);
            bottom.style.marginTop = 14;
            Ui.Btn("Indietro", BuildTitle, "btn--pri", bottom);
        }

        // ================================================================ scelta del primo patto

        public void ShowSelect()
        {
            _candidate = 0;
            BuildSelect();
        }

        private void BuildSelect()
        {
            var sim = _game.Sim;
            var candidates = sim.Candidates;
            var root = Begin("select-screen");

            var head = Ui.El("select-head", root);
            Ui.Text("Scegli il tuo primo patto", "select-title", head);
            Ui.Text($"Locanda di {sim.State.Region(Simulation.StoryStartRegion)?.Name}. Quattro sconosciuti senza mestiere d'armi bevono, litigano, contano le monete. Nessuno di loro sa ancora che lo stai guardando: chi sceglierai diventerà un warlock, e solo quello.", "select-sub", head);

            var body = Ui.El("select-body", root);

            // Le carte dei candidati, in griglia.
            var grid = Ui.El("select-grid", body);
            for (var i = 0; i < candidates.Count; i++)
            {
                var index = i;
                var h = candidates[i];
                var card = new Button(() => { _candidate = index; BuildSelect(); }) { text = "" };
                Ui.AddClasses(card, "btn hero-pick" + (i == _candidate ? " hero-pick--on" : ""));
                card.style.borderTopColor = Ui.Hex(h.Class.ColorHex);
                var frame = Ui.El("hero-pick-frame", card);
                Portrait(h, "portrait--card", frame);
                Ui.Text(h.FirstName, "hero-pick-name", card);
                Ui.Text(h.ClassName, "hero-pick-class", card).style.color = Ui.Hex(h.Class.ColorHex);
                Ui.Text(Attitudes.Label(h.Attitude), "hero-pick-class gold", card);
                grid.Add(card);
            }

            // Anteprima grande del candidato scelto.
            var chosen = candidates[_candidate];
            var preview = Ui.El("select-preview", body);
            preview.style.borderLeftColor = Ui.Hex(chosen.Class.ColorHex);
            var stage = Ui.El("preview-stage", preview);
            Portrait(chosen, "portrait--big", stage);
            var info = Ui.El("preview-info", preview);
            Ui.Text(chosen.Name, "preview-name", info);
            Ui.Text($"{(string.IsNullOrEmpty(chosen.Race) || chosen.Race == "nessuna" ? "" : chosen.Race + " · ")}{chosen.ClassName} · livello {chosen.Level}", "preview-class", info).style.color = Ui.Hex(chosen.Class.ColorHex);
            Ui.Text($"«{HeroFactory.QuirkLine(chosen)}»", "preview-quote", info);
            Ui.Text($"Dicono che {chosen.Quirk}.", "wrap", info);
            var att = Ui.Text($"{Attitudes.Label(chosen.Attitude)}: {Attitudes.Hint(chosen.Attitude)}", "wrap gold", info);
            att.style.marginTop = 4;
            Ui.Text($"Vuole {chosen.Ambition}.", "wrap", info);
            Ui.Text("Tratti: " + string.Join(", ", chosen.Traits.Select(t => t.ToString().ToLowerInvariant())), "k", info);

            var stats = Ui.El("row-wrap", info);
            stats.style.marginTop = 8;
            Stat(stats, "PF", chosen.MaxHp.ToString());
            Stat(stats, "CA", chosen.ArmorClass.ToString());
            Stat(stats, "Colpire", "+" + chosen.AttackBonus);
            Stat(stats, "Ruolo", chosen.IsCommoner ? "nessuno" : RoleName(chosen.Class.Role));

            Ui.Text(chosen.IsCommoner
                ? "Non ha una classe: con il patto diventa un warlock puro. Deflagrazione Occulta e Maledizione, tutto il resto glielo darai tu."
                : RoleHint(chosen.Class.Role), "k", info).style.marginTop = 6;

            var foot = Ui.El("select-foot", root);
            Ui.Btn("Indietro", () => { _game.QuitToTitle(); }, null, foot);
            Ui.El("spacer", foot);
            Ui.Btn($"Stringi il patto con {chosen.FirstName}", () => _game.ChooseCandidate(_candidate), "btn--gold select-go", foot);
        }

        private static void Stat(VisualElement parent, string name, string value)
        {
            var box = Ui.El("statbox", parent);
            Ui.Text(value, "statbox-value", box);
            Ui.Text(name, "statbox-name", box);
        }

        private static string RoleName(CombatRole role) => role switch
        {
            CombatRole.Fighter => "prima linea",
            CombatRole.Skirmisher => "colpi rapidi",
            CombatRole.Healer => "cura",
            CombatRole.Caster => "magia ad area",
            CombatRole.Inspirer => "ispira",
            _ => role.ToString()
        };

        private static string RoleHint(CombatRole role) => role switch
        {
            CombatRole.Fighter => "Resiste a lungo: muore di rado, quindi prega di rado per essere salvato.",
            CombatRole.Skirmisher => "Fa male ma è fragile: aspettati suppliche quando le cose vanno storte.",
            CombatRole.Healer => "Tiene in piedi la compagnia: i compagni sopravvivono più spesso.",
            CombatRole.Caster => "Colpisce tutti i nemici insieme, ma ha pochissimi PF.",
            CombatRole.Inspirer => "Rende più forti gli altri.",
            _ => ""
        };

        // ================================================================ introduzione

        public void ShowIntro()
        {
            _introPage = 0;
            BuildIntro();
        }

        private void BuildIntro()
        {
            var s = _game.S;
            var sim = _game.Sim;
            var lord = s.Player;
            var hero = sim.PlayerWarlock;
            var rival = sim.Rival;
            var rivalHero = rival == null ? null : s.WarlocksOf(rival.Id).FirstOrDefault();
            var myParty = hero == null ? null : s.Party(hero.PartyId);
            var rivalParty = rivalHero == null ? null : s.Party(rivalHero.PartyId);

            var root = Begin("intro-screen");
            var box = Ui.El("intro-box", root);
            var pages = 4;

            switch (_introPage)
            {
                case 0:
                {
                    var head = Ui.El("row", box);
                    var orb = Ui.El("lord-orb-big", head);
                    orb.style.backgroundColor = Ui.Hex(lord.ColorHex);
                    var col = Ui.El("grow", head);
                    Ui.Text("Il tuo Lord", "intro-kicker", col);
                    Ui.Text(lord.Name, "intro-title", col).style.color = Ui.Hex(lord.ColorHex);
                    Ui.Text(lord.Impulse, "k", col);
                    Ui.Text("Prima degli dèi c'eri tu. Hai dormito per ere sotto il mondo, e il mondo si è dimenticato di te. Ora ti sei svegliata, e hai fame di qualcosa che solo i mortali possono darti: la loro fede.", "intro-text", box);
                    Ui.Text("Il tuo Disegno: " + lord.DesignText, "intro-text gold", box);
                    Ui.Text("Non puoi camminare tra i mortali. Puoi solo stringere patti: dai potere a un avventuriero, lui viaggia, combatte e prega. Tu ascolti, e decidi cosa rispondere.", "intro-text", box);
                    break;
                }
                case 1:
                {
                    if (hero == null) break;
                    var row = Ui.El("row", box);
                    var stage = Ui.El("intro-portrait", row);
                    Portrait(hero, "portrait--big", stage);
                    var col = Ui.El("grow", row);
                    Ui.Text("Il tuo primo patto", "intro-kicker", col);
                    Ui.Text(hero.Name, "intro-title", col);
                    Ui.Text($"{hero.ClassName} · {hero.Quirk}", "k", col);
                    Ui.Text($"«{HeroFactory.QuirkLine(hero)}»", "preview-quote", col);
                    Ui.Text($"{Attitudes.Label(hero.Attitude)}. Vuole {hero.Ambition}. Il tuo potere è un mezzo per arrivarci.", "intro-text gold", box);
                    Ui.Text($"Stanotte {hero.FirstName} ha sognato una voce che non era la sua. Al risveglio aveva un marchio sul polso e una certezza: qualcuno ora guarda ogni suo passo, e può cambiarne il destino.", "intro-text", box);
                    if (myParty != null)
                        Ui.Text($"Con {Names(s, myParty, hero)} parte verso {s.Region(myParty.TargetRegionId)?.Name}: {myParty.MissionText}. Seguirai la compagnia passo passo.", "intro-text", box);
                    break;
                }
                case 2:
                {
                    var head = Ui.El("row", box);
                    var orb = Ui.El("lord-orb-big", head);
                    if (rival != null) orb.style.backgroundColor = Ui.Hex(rival.ColorHex);
                    var col = Ui.El("grow", head);
                    Ui.Text("Non sei sola", "intro-kicker", col);
                    Ui.Text(rival?.Name ?? "Nessun rivale", "intro-title", col).style.color = rival != null ? Ui.Hex(rival.ColorHex) : Ui.Dim;
                    if (rival != null) Ui.Text(rival.Impulse, "k", col);
                    if (rival != null)
                    {
                        Ui.Text("Un altro Lord si è svegliato insieme a te. Ha il suo Disegno: " + rival.DesignText, "intro-text", box);
                        var others = s.Rivals.Where(l => l != rival).Select(l => l.Name).ToList();
                        if (others.Count > 0) Ui.Text($"E non è il solo: si sono svegliati anche {string.Join(" e ", others)}. Ognuno ha il suo prescelto e il suo Disegno.", "intro-text", box);
                        if (rivalHero != null)
                        {
                            var row = Ui.El("row", box);
                            var stage = Ui.El("intro-portrait intro-portrait--small", row);
                            Portrait(rivalHero, "portrait--card", stage);
                            Ui.Text($"Ha scelto {rivalHero.Name}, {rivalHero.ClassName.ToLowerInvariant()}, a {s.Region(rivalHero.RegionId)?.Name}." +
                                    (rivalParty != null ? $" La sua compagnia ({Names(s, rivalParty, rivalHero)}) va verso {s.Region(rivalParty.TargetRegionId)?.Name}." : ""), "intro-text grow", row);
                        }
                        Ui.Text("Quella compagnia non la controlli: la vedi sulla mappa, e prima o poi le vostre strade si incroceranno.", "intro-text", box);
                    }
                    break;
                }
                default:
                {
                    Ui.Text("Come si gioca", "intro-kicker", box);
                    Ui.Text("Che warlock diventerà", "intro-title", box);
                    Ui.Text($"{hero?.FirstName ?? "Il tuo warlock"} ti sta già chiamando. Sulla mappa compaiono 3 carte: 3 pacchetti di livello 1 (2 trucchetti, 2 incantesimi, 1 invocazione). Ne scegli uno.", "intro-text", box);
                    var list = Ui.El("intro-list", box);
                    Ui.Text("A ogni salita di livello torna a pregarti: ogni scelta di D&D (trucchetto, incantesimo, invocazione, talento, arcano) arriva come 3 carte, una scelta alla volta. È gratis. Se lasci scegliere a lui, prende quella che voleva.", "intro-text", list);
                    Ui.Text("Tu sei il suo patrono: ai livelli 3, 6, 10 e 14 i tuoi doni arrivano da soli.", "intro-text", list);
                    Ui.Text("Le altre preghiere (suppliche, tentazioni...) ti mostrano 3 doni, tutti buoni: la prima carta è quella che chiede.", "intro-text", list);
                    Ui.Text("Concedi: gli dai la carta che scegli. Costa Potere, fa salire la Devozione.", "intro-text", list);
                    Ui.Text("Rilancia: la carta scelta, potenziata. Costa di più e la sua Brama cresce.", "intro-text", list);
                    Ui.Text("Taci: non rispondi. È gratis, ma la Diffidenza sale.", "intro-text", list);
                    Ui.Text("Il Potere arriva dai tuoi warlock: più sono vivi, devoti e forti, più ne hai.", "k", box);
                    Ui.Text("Poi ci sono le reliquie: sfide sparse per la mappa, ognuna con il livello consigliato. Puoi richiederle da dove vuoi a un party su cui hai abbastanza influenza. Può dire di no. A quel punto decidi tu: punirlo con un marchio (corna, un occhio nero...) che lo rende più forte e più tuo, o perdonarlo.", "k wrap", box);
                    break;
                }
            }

            var foot = Ui.El("intro-foot", box);
            for (var i = 0; i < pages; i++) Ui.El("dot" + (i == _introPage ? " dot--on" : ""), foot);
            Ui.El("spacer", foot);
            if (_introPage > 0) Ui.Btn("Indietro", () => { _introPage--; BuildIntro(); }, null, foot);
            if (_introPage < pages - 1)
            {
                Ui.Btn("Salta", () => _game.OpenFirstPrayer(), null, foot);
                Ui.Btn("Avanti", () => { _introPage++; BuildIntro(); }, "btn--pri", foot);
            }
            else Ui.Btn("Scegli il pacchetto", () => _game.OpenFirstPrayer(), "btn--gold", foot);
        }

        private static string Names(GameState s, Party p, Hero except) =>
            string.Join(", ", s.Members(p).Where(h => h != except).Select(h => $"{h.FirstName} ({h.ClassName.ToLowerInvariant()})").DefaultIfEmpty("nessuno"));
    }
}
