#if FWP_URP
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Lo scontro a schermo: turni, comandi col mouse e animazioni degli eventi.</summary>
    public sealed partial class PhaseOneGame
    {
        private Fight _fight;
        /// <summary>Quello che il giocatore ha appena deciso; vuoto finché non sceglie.</summary>
        private Func<List<FightEvent>> _command;
        private bool _waiting, _endTurn;
        /// <summary>Il giocatore non ha scelto in tempo: il resto del turno lo fa Fosco.</summary>
        private bool _late;
        private Act? _select;
        private MoveField _field;
        private List<Spot> _hover;
        /// <summary>Il punto a terra sotto il mouse, per le magie che ne vogliono uno.</summary>
        private Spot? _aim;
        /// <summary>Chi è già preso dallo Strattone, mentre si sceglie dove mandarlo.</summary>
        private string _tugged;

        /// <summary>I consigli del primo scontro, uno per giro.</summary>
        private static readonly string[] Lessons =
        {
            "Tocca il pavimento viola per muovere Fosco. Poi scegli Deflagrazione, il potere che gli hai appena dato, e tocca il goblin.",
            "Nuovo: la Spinta è un’azione bonus, si fa oltre all’altra. Se il goblin è sul bordo della fossa, finisce di sotto.",
            "Nuovo: la Pozione. La Deflagrazione può colpire anche il lampadario, se qualcuno ci sta sotto.",
            "Ultima cosa: tocca «Filo teso» e Fosco combatte da solo. Lo riprendi quando vuoi."
        };

        private void ListenFight()
        {
            _view.ThreadClicked += () =>
            {
                // Mentre una mossa del giocatore è in corso il filo non si tocca.
                if (_fight?.Current != null && Held(_fight.Current) && State.taut && !_waiting) return;
                State.taut = !State.taut;
                _view.SetThread(State.taut);
                if (State.taut && _fight?.Current != null && Held(_fight.Current)) _view.Voice("Riprendi il filo: lo controlli dal prossimo turno.");
            };
            _view.HabitsClicked += ShowHabits;
            _view.ViewClicked += () =>
            {
                var above = _rig.View == Scene3D.Shot.Low;
                _rig.View = above ? Scene3D.Shot.High : Scene3D.Shot.Low;
                _view.SetView(above);
            };
        }

        private static readonly Dictionary<Habit, string> HabitNames = new Dictionary<Habit, string>
        {
            [Habit.Always] = "Sempre, quando conviene", [Habit.StrongOnly] = "Solo contro nemici forti", [Habit.Never] = "Mai"
        };

        private void ShowHabits()
        {
            var spells = State.spells.Select(Spells.Find).Where(s => s != null && !s.Cantrip);
            _view.ShowHabits(spells.Select(s => (s.Name, HabitNames[Spells.HabitOf(State, s.Act)], (Action)(() =>
            {
                Spells.SetHabit(State, s.Act, (Habit)(((int)Spells.HabitOf(State, s.Act) + 1) % HabitNames.Count));
                ShowHabits();
            }))), _view.HidePowers);
        }

        private void ForgetTurn()
        {
            if (_rig != null) ShowDrop(false);
            _fight = null;
            _command = null;
            _waiting = false;
            _select = null;
            _field = null;
            _hover = null;
            _tugged = null;
        }

        private void Deselect()
        {
            if (_waiting) Select(null);
        }

        /// <summary>Lo scontro in corso, dall'inizio o da dove era stato salvato, fino a che uno dei due gruppi resta in piedi.</summary>
        /// <param name="opening">Cosa dice Fosco prima del primo turno.</param>
        /// <param name="ending">Cosa dice se vince.</param>
        private IEnumerator Battle(string opening, string ending)
        {
            ClearFigures();
            var fight = State.OpenFight();
            // Fanno sempre da soli: il filo lo si prende entrando, o toccandolo. Lo si ha in mano solo dove si impara, e nei sogni.
            if (fight.Current == null || _away) State.taut = !OnTheirOwn;
            if (_away) _view.Toast("Combattono. Tocca il gruppo sulla mappa per prendere il filo.", 4);
            _rig.SetLamp(fight.S.lampUp);
            foreach (var f in fight.S.fighters)
            {
                if (!f.Alive && !Fight.CanRise(f) && !Fight.Remains(f)) continue;
                var s = Add(f.id, f.kind, f.At, f.name, f.mine, f.hp, f.maxHp);
                if (!f.Alive) s.Figure.Once("death", 1000);
                if (!f.Alive && !Fight.CanRise(f)) Gone(s);
                s.Figure.Left = !f.mine;
                s.Figure.Pull = Held(f) ? State.taut ? 1 : 0 : -1;
            }
            // Alle mura di Altamura Fosco non c'è: parla la capitana, e nessuno ha un filo.
            var voice = Find(Lead) ?? _shown.Values.FirstOrDefault(s => s.Kind == SiegeFight.Captain) ?? _shown.Values.First();
            _rig.Focus = voice.Figure;
            _rig.Pan = Vector2.zero;
            Look(Scene3D.Shot.Low, cut: Veil >= 1);
            _view.SetView(false);
            _view.Leader(Cast.Name(Lead));
            _view.SetThread(State.taut);
            _fight = fight;
            ShowFightBar();
            yield return Curtain(false);
            if (_fight.Current == null)
            {
                yield return Bubble(voice, opening, 2.2f);
                yield return Play(_fight.NextTurn());
            }
            else
            {
                ClearFloor();
                ShowTurn();
            }

            while (!_fight.S.over)
            {
                var a = _fight.Current;
                _late = false;
                if (Held(a) && State.taut) yield return Command();
                // Il filo può essersi allentato a metà turno, o il tempo può essere finito: il resto lo fa lui.
                if (!_fight.S.over && a.Alive && (_late || !(Held(a) && State.taut)))
                {
                    _view.Voice(_late ? $"{a.name} non aspetta: fa da solo." : $"Tocca a {a.name}.");
                    yield return Wait(0.45f);
                    yield return Play(_fight.AutoTurn());
                }
                if (!_fight.S.over) yield return Play(_fight.NextTurn());
            }

            if (_fight.S.won)
            {
                _view.Voice($"Vittoria in {_fight.S.round} giri.");
                yield return Bubble(voice, ending, 2.6f);
            }
            else yield return Wait(0.5f);
            _view.Voice(null);
            _view.ShowFight(false);
            _rig.Marks.Clear();
            foreach (var s in _shown.Values) s.Sign.ShowLife(false);
            _rig.Focus = null;
            ForgetTurn();
            yield return AwaitPlea();
            yield return ShowSpoils(State.CloseFight());
        }

        /// <summary>
        /// Fosco è a terra, e chiama: finché dura la linea il giocatore può pagare la supplica, dalla scena o dal ritratto sulla mappa. Se non ha
        /// abbastanza Potere non c'è niente da aspettare.
        /// </summary>
        private IEnumerator AwaitPlea()
        {
            if (!Plea.Open(State)) yield break;
            var cost = Plea.Cost(State);
            if (Plea.WhyNot(State) is { } why)
            {
                _view.Toast($"Fosco ti ha chiamato. Salvarlo costa {cost} di Potere. {why}", 4);
                yield return Wait(1);
                yield break;
            }
            bool? away = null;
            for (_pleaLeft = 1; _pleaLeft > 0 && Plea.Open(State); _pleaLeft -= Real / Plea.Patience)
            {
                if (away != _away)
                {
                    away = _away;
                    if (_away) _view.HideStart();
                    else _view.ShowStart($"Salva Fosco · {cost} Potere", () => SavePlea(), "Se non rispondi si disfa, e lo rifai alla rovina. Se paghi tornano tutti al sicuro, ma lui ti deve di più e gli resta un segno.", $"<b>{Cast.Name(Cast.Fosco)}</b>   Se mi senti, questo sarebbe il momento.");
                }
                if (!_away) _view.TimeLeft(_pleaLeft);
                yield return null;
            }
            _pleaLeft = -1;
            _view.TimeLeft(-1);
            _view.HideStart();
        }

        /// <summary>Quanto resta per rispondere a Fosco mentre lo si guarda, da 1 a 0; negativo = non chiama.</summary>
        private float _pleaLeft = -1;

        private void SavePlea()
        {
            if (Plea.Pay(_main) is not { } told) return;
            _game.SavePhaseOne();
            _view.Toast(told, Timing.Reading(told));
            if (_onMap) TellNews();
        }

        /// <summary>Ha il filo che il giocatore può prendere: gli altri warlock, venuti ad aiutare, si battono da soli.</summary>
        private static bool Held(Fighter f) => f.pacted && !f.guest;

        /// <summary>I comandi dello scontro, se lo si sta guardando.</summary>
        private void ShowFightBar()
        {
            if (_away) return;
            _view.SetThread(State.taut);
            _view.ShowFight(true, State.spells.Count > 0 && Lead == Cast.Fosco && Find(Lead) != null, Find(Lead) != null);
            if (_fight.Current != null) ShowTurn();
        }

        // ---------------------------------------------------------------- comandi

        /// <summary>Fa le mosse del giocatore finché finisce il turno, lascia andare il filo o non sceglie in tempo. Nei sogni il tempo non c'è.</summary>
        private IEnumerator Command()
        {
            _endTurn = false;
            _view.Advice(null);
            if (_fight.S.lessons && _fight.S.round <= Lessons.Length)
            {
                _view.Advice(Lessons[_fight.S.round - 1]);
                if (_fight.S.round == 1) StartCoroutine(Bubble(Find(Lead), "Perché le mie gambe si muovono da sole?", 2.2f));
            }
            else if (State.step == Steps.ScontroProva && _fight.S.round == 1)
                _view.Advice($"I poteri nuovi sono in basso. Le magie costano una carica: ne hai {_fight.Current.charges} per tutto lo scontro. Prova la Ragnatela sui lupi, prima che si muovano.");
            else if (State.step == Steps.ScontroRamo && _fight.S.round == 1)
                _view.Advice($"Prova {Spells.BranchOf(_fight.Current.branch)?.First.Name}. Con «Automatico», in alto, decidi quando Fosco usa le magie da solo.");
            else if (State.step == Steps.ScontroCripta && _fight.S.round == 1)
                _view.Advice("Sono ossa: il veleno non serve, le mazze sì. Finché Gorrok sta in piedi rialza gli altri.");
            else if (State.step == Steps.ScontroUltima && _fight.S.round == 1)
                _view.Advice("La Deflagrazione adesso è doppia: tocca due nemici, o due volte lo stesso.");
            else if (State.step == Steps.ScontroIngresso && _fight.S.round == 1)
                _view.Advice("Sono tre scontri di fila, e a ognuno si comincia riposati. Il fosso accanto alla porta è pieno di pali: con la Spinta ci si finisce dentro.");
            else if (State.step == Steps.ScontroSalone && _fight.S.round == 1)
                _view.Advice("Il capo non va ucciso: quando perde troppo si arrende. A metà vita butta lo scudo" + (_fight.S.reserves.Count > 0 ? " e chiama aiuto." : ". Rinforzi, grazie alla carovaniera, non ne ha."));
            var limit = _view.Advising ? Timing.MoveWithAdvice : Timing.Move;
            while (!_endTurn && !_late && State.taut && !_fight.S.over && _fight.Current.Alive)
            {
                _command = null;
                _waiting = true;
                _field = _fight.Field();
                Select(null);
                for (var left = limit; _command == null && !_endTurn && State.taut && !_late; left -= Real)
                {
                    _view.TimeLeft(Still ? -1 : left / limit);
                    yield return null;
                    _late = !Still && left <= 0;
                }
                _waiting = false;
                _view.TimeLeft(-1);
                _view.Bar();
                ClearFloor();
                foreach (var s in _shown.Values) PhaseOneView.SetOdds(s.Sign, null, null);
                if (_command != null) yield return Play(_command());
            }
            _field = null;
            _hover = null;
            _view.Advice(null);
        }

        private void Do(Func<List<FightEvent>> what)
        {
            if (_waiting) _command = what;
        }

        private void Select(Act? act)
        {
            _select = act;
            _hover = null;
            _aim = null;
            _tugged = null;
            RefreshBar();
            RefreshOdds();
            DrawFloor();
            _view.Voice(act == Act.Deflagrazione && _fight.S.bolts > 0 ? "Ne hai ancora una: scegli a chi va."
                : act == Act.Deflagrazione && _fight.S.lampUp ? $"Scegli un nemico, oppure {_fight.Arena.LampName}."
                : act == Act.Teatrino ? "Tocca a terra: i tre nemici più vicini a quel punto ci vanno incontro."
                : act == Act.BurattinoVuoto ? "Scegli il nemico caduto da appendere ai fili."
                : act == Act.PassoSogno ? "Tocca a terra dove vuoi ricomparire."
                : act == Act.NodoDoppio ? "Scegli il primo: il filo prende anche il nemico più vicino a lui."
                : act == Act.Strattone ? "Scegli chi vuoi spostare."
                : act == Act.Rialza ? "Tocca il compagno da rimettere in piedi."
                : act == Act.CambioPosto ? "Scegli con chi scambiarlo: un compagno o un nemico."
                : act != null && Fight.OnGround(act.Value) ? "Tocca a terra dove la vuoi."
                : act != null && Fight.TakesAll(act.Value) ? "Prende tutti quelli segnati. Tocca uno di loro per lanciarla."
                : act != null ? "Scegli il bersaglio."
                : _fight.S.moveLeft > 0.3f ? "Tocca a terra per muoverti, o scegli un'azione." : "Scegli un'azione o finisci il turno.");
        }

        private void RefreshBar()
        {
            var a = _fight.Current;
            var items = new List<PhaseOneView.Command>();
            void Offer(Act act, string name, string info, string icon = null, string badge = null, string cost = null, params string[] lines)
            {
                if (!_fight.Unlocked(act)) return;
                var no = _fight.WhyNot(act);
                items.Add(new PhaseOneView.Command
                {
                    Label = name, Cost = cost ?? (Fight.IsBonus(act) ? "Azione bonus" : "Azione"), Why = no, Lines = lines.Select(Named).ToArray(), Info = (act == Act.Deflagrazione && _fight.S.bolts > 0 ? "ancora un colpo · " : Fight.IsBonus(act) ? "azione bonus · " : "azione · ") + Named(info), Icon = icon ?? Icons.Of(act), Badge = badge,
                    Enabled = no == null, On = _select == act, Bonus = Fight.IsBonus(act), Spell = act == Act.Deflagrazione || Spells.Find(act) != null, Go = () =>
                    {
                        if (!_waiting) return;
                        if (Fight.OnSelf(act)) Do(() => _fight.Use(act));
                        else Select(_select == act ? (Act?)null : act);
                    }
                });
            }
            var weapon = State.KitOf(Lead).At(Slot.Arma);
            var icon = weapon?.Icon ?? Icons.Of(Act.Spinta);
            var name = weapon?.Name ?? "Pugni";
            // Dell'arma in mano si legge tutto, con i danni veri di Fosco al posto di quelli scritti sull'oggetto.
            string[] About(string blow) => (weapon == null ? new string[0] : ItemText.Lines(weapon).Skip(1)).Prepend(blow).ToArray();
            if (a.archer) Offer(Act.Tiro, name, a.DamageText + ", da lontano", icon, lines: About($"{a.DamageText} danni da lontano, +{a.toHit} a colpire."));
            else Offer(Act.Lama, name, a.DamageText + ", da vicino", icon, lines: About($"{a.DamageText} danni da vicino, +{a.toHit} a colpire."));
            if (a.nimble) Offer(Act.Rapida, "Secondo colpo", $"1d{a.damageDie}, da vicino", icon, "x2", lines: $"Un altro colpo con la stessa arma: 1d{a.damageDie} danni da vicino, senza altri bonus.");
            foreach (var id in State.InOrder(a.spells.Prepend(nameof(Act.Deflagrazione)).Concat(a.Scrolls.Select(x => x.ToString())).Distinct()))
            {
                var s = Spells.Find(id);
                if (s != null && !a.spells.Contains(id)) Offer(s.Act, s.Name, s.Info + " · da un oggetto", null, "1", s.Cost + " (da un oggetto, senza cariche)", s.Text);
                else if (s != null) Offer(s.Act, s.Name, s.Info + (s.Cantrip ? "" : $" · cariche rimaste {a.charges}"), null, s.Cantrip ? null : a.charges.ToString(), s.Cost + (s.Cantrip ? "" : $" (ne restano {a.charges})"), s.Text);
                else if (id == nameof(Act.Deflagrazione)) Offer(Act.Deflagrazione, "Deflagrazione", (a.art > 0 ? $"1d10+{a.art}" : "1d10") + (a.blasts > 1 && _fight.S.bolts == 0 ? $", {a.blasts} colpi" : ", da lontano"), null, a.blasts > 1 ? "x" + (_fight.S.bolts > 0 ? _fight.S.bolts : a.blasts) : null, "Azione, gratis",
                    $"Il colpo del patto: {(a.art > 0 ? $"1d10+{a.art}" : "1d10")} danni da lontano.", a.blasts > 1 ? $"Con una sola azione ne partono {a.blasts}, anche su bersagli diversi." : "Può far cadere anche quello che sta appeso.");
            }
            if (a.tied.Length > 0) Offer(Act.Strappo, "Strappo al filo", "1d8 sicuro", lines: "Tira il Filo vivo già legato al nemico: 1d8 danni, senza dover colpire.");
            Offer(Act.Spinta, "Spinta", "sposta di 3 metri", lines: "Spinge un nemico vicino di 3 metri. Verso una fossa è un’ottima idea.");
            if (_fight.Downed(a).Any()) Offer(Act.Rialza, "Rialza", "rimette in piedi un compagno", lines: "Rimette in piedi un compagno a terra, da vicino, con un quarto della vita.");
            Offer(Act.Pozione, "Pozione", "cura 2d4+2", null, a.potions > 0 ? a.potions.ToString() : null, lines: $"Fosco recupera 2d4+2 punti vita. Ne restano {a.potions}.");
            // Gli oggetti: quelli che ha, uno per tipo.
            foreach (var group in a.gadgets.Concat(a.supplies).GroupBy(x => x))
            {
                var thing = Items.Find(group.Key);
                if (thing?.Does is not { } does || Spells.Find(does) != null) continue;
                var once = thing.Wearable;
                Offer(does, thing.Name, once ? "una volta a scontro" : $"ne hai {group.Count()}", thing.Icon, once ? "1" : group.Count().ToString(), lines: once ? $"{thing.PerkName}: {thing.PerkText}" : thing.Use);
            }
            items.Add(new PhaseOneView.Command { Label = "Fine turno", Info = $"{Meters(_fight.S.moveLeft)} m rimasti", Lines = new[] { $"Tocca agli altri. {Cast.Name(Lead)} può ancora camminare per {Meters(_fight.S.moveLeft)} metri." }, Icon = Icons.EndTurn, Kind = false, Go = () => _endTurn = _waiting });
            _view.Bar(items.ToArray());
        }

        private static string Meters(float units) => (units * 1.5f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        private void RefreshOdds()
        {
            foreach (var s in _shown.Values) PhaseOneView.SetOdds(s.Sign, null, null);
            if (_select == null) return;
            foreach (var b in _fight.TargetsOf(_select.Value))
            {
                if (!b.Alive) continue;
                var odds = _fight.OddsFor(_fight.Current, b, _select.Value);
                PhaseOneView.SetOdds(_shown[b.id].Sign, odds.Percent + "%", odds.Why);
            }
        }

        private void Hover(Vector2 at)
        {
            if (!_waiting || _field == null) return;
            if (_select.HasValue && (Fight.OnGround(_select.Value) || _tugged != null))
            {
                _aim = _rig.Floor(at);
                DrawFloor();
                return;
            }
            if (_select != null) return;
            var spot = _rig.Floor(at);
            var path = spot.HasValue ? _field.PathTo(spot.Value) : null;
            if (path == null && _hover == null) return;
            _hover = path;
            DrawFloor();
        }

        private void Click(Vector2 at)
        {
            if (!_waiting || _command != null) return;
            var spot = _rig.Floor(at);
            if (_select == null)
            {
                if (spot == null || _fight.S.moveLeft <= 0.3f) return;
                var path = _field.PathTo(spot.Value);
                if (path == null || MoveField.Length(path) < 0.15f) return;
                var to = path[path.Count - 1];
                Do(() => _fight.Move(to));
                return;
            }

            var act = _select.Value;
            if (Fight.OnGround(act))
            {
                if (spot.HasValue && _fight.CanUseAt(act, spot.Value)) Do(() => _fight.UseAt(act, spot.Value));
                else _view.Voice(act == Act.PassoSogno ? "Lì non può ricomparire. Tocca un punto libero, entro 9 metri." : "Troppo lontano. Tocca un punto più vicino.");
                return;
            }
            if (_tugged != null)
            {
                var pulled = _tugged;
                if (spot.HasValue) Do(() => _fight.Tug(pulled, spot.Value));
                return;
            }
            var aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            float Far(Vector3 point)
            {
                var p = _rig.Project(point);
                return new Vector2((p.x - at.x) * aspect, (p.y - at.y) * 0.7f).magnitude;
            }
            const float radius = 0.085f;
            var target = _fight.TargetsOf(act).OrderBy(b => Far(_shown[b.id].Figure.Feet + Vector3.up * 0.7f)).FirstOrDefault();
            if (target != null && Far(_shown[target.id].Figure.Feet + Vector3.up * 0.7f) < radius)
            {
                var id = target.id;
                if (act == Act.Strattone)
                {
                    _tugged = id;
                    _view.Voice($"Dove mandi {target.name}? Tocca un punto a terra.");
                    DrawFloor();
                    return;
                }
                Do(() => _fight.Use(act, id));
                return;
            }
            var lamp = _rig.Arena.Lamp;
            if (act == Act.Deflagrazione && _fight.CanTargetLamp && (Far(_rig.LampAt) < radius * 1.2f || spot.HasValue && spot.Value.To(lamp.At) < lamp.R))
                Do(_fight.DropLamp);
        }

        /// <summary>I segni sul pavimento: dove si arriva, la strada, chi è a tiro.</summary>
        private void DrawFloor()
        {
            var m = _rig.Marks;
            ClearFloor();
            if (_fight?.Current == null) return;
            var a = _fight.Current;
            var room = _rig.Arena.Room;
            if (_select == null && _fight.S.moveLeft > 0.3f)
            {
                var area = new Color32(150, 105, 255, 52);
                var edge = new Color32(214, 185, 255, 240);
                const float c = MoveField.Cell;
                for (var j = 0; j < _field.Depth; j++)
                for (var i = 0; i < _field.Width; i++)
                    if (_field.Reaches(i, j)) m.Fill(room.X0 + i * c, room.D0 + j * c, room.X0 + (i + 1) * c, room.D0 + (j + 1) * c, area);
                for (var j = 0; j < _field.Depth; j++)
                for (var i = 0; i < _field.Width; i++)
                {
                    if (!_field.Reaches(i, j)) continue;
                    float x0 = room.X0 + i * c, x1 = x0 + c, d0 = room.D0 + j * c, d1 = d0 + c;
                    if (!_field.Reaches(i - 1, j)) m.Line(x0, d0, x0, d1, edge, 0.02f);
                    if (!_field.Reaches(i + 1, j)) m.Line(x1, d0, x1, d1, edge, 0.02f);
                    if (!_field.Reaches(i, j - 1)) m.Line(x0, d0, x1, d0, edge, 0.02f);
                    if (!_field.Reaches(i, j + 1)) m.Line(x0, d1, x1, d1, edge, 0.02f);
                }
                if (_hover != null)
                {
                    var road = new Color32(255, 242, 200, 255);
                    for (var i = 1; i < _hover.Count; i++) m.Line(_hover[i - 1].X, _hover[i - 1].D, _hover[i].X, _hover[i].D, road, 0.09f, 0.28f);
                    var end = _hover[_hover.Count - 1];
                    m.Ring(end.X, end.D, 0.33f, road);
                }
            }
            foreach (var b in _fight.FoesOf(a)) m.Ring(b.x, b.d, Fight.Reach, new Color32(255, 125, 105, 150));
            var gold = new Color32(255, 216, 144, 255);
            if (_select.HasValue && Fight.OnGround(_select.Value) && _aim.HasValue) DrawArea(_select.Value, _aim.Value, _fight.CanUseAt(_select.Value, _aim.Value) ? gold : new Color32(255, 125, 105, 200));
            if (_select == Act.Teatrino && _aim.HasValue)
                foreach (var b in _fight.Staged(a, _aim.Value))
                {
                    var end = _fight.StageEnd(b, _aim.Value);
                    m.Ring(b.x, b.d, 0.5f, gold);
                    m.Line(b.x, b.d, end.X, end.D, gold, 0.12f);
                }
            if (_select == Act.BurattinoVuoto)
                foreach (var b in _fight.TargetsOf(Act.BurattinoVuoto)) m.Ring(b.x, b.d, 0.6f, gold);
            if (_select == Act.StessoIncubo) m.Ring(a.x, a.d, Fight.ThreadLength, gold);
            if (_select == Act.PassoSogno || _select == Act.CambioPosto) m.Ring(a.x, a.d, Fight.LeapRange, gold);
            if (_tugged != null && _fight.Find(_tugged) is Fighter pulled)
            {
                m.Ring(pulled.x, pulled.d, Fight.TugLength, gold);
                if (!_aim.HasValue) return;
                var (end, _) = _fight.TugEnd(pulled, _aim.Value);
                m.Line(pulled.x, pulled.d, end.X, end.D, gold, 0.12f);
                m.Ring(end.X, end.D, 0.33f, gold);
                return;
            }
            if (_select.HasValue && Fight.TakesAll(_select.Value))
                foreach (var b in _fight.TargetsOf(_select.Value)) m.Ring(b.x, b.d, 0.5f, gold);
            if (_select == Act.Lama || _select == Act.Rapida || _select == Act.Rialza || _select == Act.Spinta || _select == Act.MorsoAffamato || _select == Act.OttoZampe || _select == Act.MorsoVedova || _select == Act.BacioAmaro) m.Ring(a.x, a.d, Fight.Reach, gold);
            if (_select == Act.Deflagrazione && _fight.S.lampUp)
            {
                var lamp = _rig.Arena.Lamp;
                m.Disc(lamp.At.X, lamp.At.D, lamp.R, new Color32(255, 160, 70, 50));
                m.Ring(lamp.At.X, lamp.At.D, lamp.R, new Color32(255, 180, 94, 255));
                ShowDrop(true);
            }
            if (_select != Act.Spinta && _select != Act.FiloCheTira) return;
            foreach (var b in _fight.TargetsOf(_select.Value))
            {
                var (to, _) = _select == Act.Spinta ? _fight.PushEnd(a, b) : _fight.PullEnd(a, b);
                m.Line(b.x, b.d, to.X, to.D, gold, 0.12f);
            }
        }

        /// <summary>Pulisce i segni e ridisegna quello che resta a terra: ragnatele, buio, lame.</summary>
        private void ClearFloor()
        {
            _rig.Marks.Clear();
            ShowDrop(false);
            if (_fight == null) return;
            foreach (var w in _fight.S.webs) DrawWeb(new Spot(w.x, w.d), new Color32(226, 214, 255, 190));
            foreach (var z in _fight.S.zones)
                if (Enum.TryParse(z.act, out Act act)) DrawArea(act, z.At, act switch
                {
                    Act.TelaOmbra => new Color32(120, 80, 190, 230), Act.NubeNebbia => new Color32(215, 225, 235, 200), Act.CrescitaSpine => new Color32(130, 190, 90, 230), Act.Unto => new Color32(200, 180, 90, 220),
                    _ => new Color32(255, 235, 245, 220)
                });
            foreach (var t in _fight.S.traps) DrawTrap(t.At, t.Radius, t.item == Items.Snare, new Color32(235, 225, 205, 230));
        }

        /// <summary>Triboli e tagliole: punte sparse, o un cerchio con i denti.</summary>
        private void DrawTrap(Spot at, float r, bool jaw, Color32 color)
        {
            var m = _rig.Marks;
            if (jaw) m.Ring(at.X, at.D, r * 0.7f, color);
            for (var i = 0; i < 10; i++)
            {
                var turn = i * (jaw ? 0.628f : 2.4f);
                var far = r * (jaw ? 0.7f : 0.25f + 0.075f * i);
                float x = at.X + Mathf.Cos(turn) * far, d = at.D + Mathf.Sin(turn) * far;
                if (jaw) m.Line(x, d, at.X + Mathf.Cos(turn) * r * 0.4f, at.D + Mathf.Sin(turn) * r * 0.4f, color, 0.04f);
                else
                {
                    m.Line(x - 0.07f, d - 0.05f, x + 0.07f, d + 0.05f, color, 0.03f);
                    m.Line(x + 0.05f, d - 0.07f, x - 0.05f, d + 0.07f, color, 0.03f);
                }
            }
        }

        /// <summary>Collega il cerchio arancione alla cosa appesa che ci cadrà dentro, con i tratteggi e una scritta.</summary>
        private void ShowDrop(bool on)
        {
            _rig.ShowDrop(on);
            _view.DropNote(on ? _rig.Arena.LampFalls + " qui" : null);
        }

        private void DrawArea(Act act, Spot at, Color32 color)
        {
            var m = _rig.Marks;
            switch (act)
            {
                case Act.Ragnatela:
                    DrawWeb(at, color);
                    break;
                case Act.PassoSogno:
                case Act.Teatrino:
                    m.Ring(at.X, at.D, 0.35f, color);
                    break;
                case Act.Triboli:
                    m.Ring(at.X, at.D, Fight.CaltropsRadius, color);
                    DrawTrap(at, Fight.CaltropsRadius, false, color);
                    break;
                case Act.TelaOmbra:
                    m.Disc(at.X, at.D, Fight.ShadowRadius, new Color32(8, 2, 20, 205));
                    m.Ring(at.X, at.D, Fight.ShadowRadius, color);
                    break;
                case Act.NubeNebbia:
                    for (var i = 0; i < 4; i++) m.Disc(at.X, at.D, Fight.RadiusOf(act) * (1 - i * 0.18f), new Color32(200, 212, 225, 60));
                    m.Ring(at.X, at.D, Fight.RadiusOf(act), color);
                    break;
                case Act.Unto:
                    m.Disc(at.X, at.D, Fight.RadiusOf(act), new Color32(70, 60, 20, 150));
                    m.Ring(at.X, at.D, Fight.RadiusOf(act), color);
                    break;
                case Act.CrescitaSpine:
                    // Spine sparse in tondo, ognuna girata a modo suo.
                    m.Ring(at.X, at.D, Fight.RadiusOf(act), color);
                    for (var i = 0; i < 30; i++)
                    {
                        float turn = i * 2.4f, far = Fight.RadiusOf(act) * Mathf.Sqrt((i + 0.5f) / 30), lean = i * 1.7f;
                        float x = at.X + Mathf.Cos(turn) * far, d = at.D + Mathf.Sin(turn) * far;
                        m.Line(x, d, x + Mathf.Cos(lean) * 0.22f, d + Mathf.Sin(lean) * 0.22f, color, 0.04f);
                    }
                    break;
                case Act.LameSeta:
                    // Fili tesi da bordo a bordo, tutti storti.
                    m.Ring(at.X, at.D, Fight.BladesRadius, color);
                    for (var i = 0; i < 9; i++)
                    {
                        float from = i * 0.7f, to = from + 2.2f + i % 3 * 0.45f;
                        const float r = Fight.BladesRadius;
                        m.Line(at.X + Mathf.Cos(from) * r, at.D + Mathf.Sin(from) * r, at.X + Mathf.Cos(to) * r, at.D + Mathf.Sin(to) * r, color, 0.03f);
                    }
                    break;
            }
        }

        private void DrawWeb(Spot at, Color32 color)
        {
            const int spokes = 9;
            const float r = Fight.WebRadius;
            Vector2 Point(int i, float far)
            {
                // Un poco storta: è tessuta in fretta.
                var turn = (i % spokes + Mathf.Sin(i % spokes * 2.4f) * 0.18f) * Mathf.PI * 2 / spokes;
                return new Vector2(at.X + Mathf.Cos(turn) * r * far, at.D + Mathf.Sin(turn) * r * far);
            }
            for (var i = 0; i < spokes; i++)
            {
                var end = Point(i, 1);
                _rig.Marks.Line(at.X, at.D, end.x, end.y, color, 0.02f);
                foreach (var ring in new[] { 0.3f, 0.55f, 0.78f, 0.98f })
                {
                    Vector2 a = Point(i, ring), b = Point(i + 1, ring), middle = Vector2.Lerp((a + b) / 2, new Vector2(at.X, at.D), 0.1f);
                    _rig.Marks.Line(a.x, a.y, middle.x, middle.y, color, 0.02f);
                    _rig.Marks.Line(middle.x, middle.y, b.x, b.y, color, 0.02f);
                }
            }
        }

        // ---------------------------------------------------------------- eventi

        private void ShowTurn()
        {
            var a = _fight.Current;
            _view.Order(_fight.S.fighters.Where(f => f.Alive).Select(f => (f.kind, f.mine, f == a)));
            if (a != null && _shown.TryGetValue(a.id, out var s)) _rig.Focus = s.Figure;
            ShowStates();
        }

        /// <summary>Gli stati sotto il nome, chi sta appeso in alto, chi quasi non si vede.</summary>
        private void ShowStates()
        {
            foreach (var f in _fight.S.fighters)
            {
                if (!_shown.TryGetValue(f.id, out var s)) continue;
                PhaseOneView.SetStates(s.Sign, string.Join(" · ", _fight.StatesOf(f)));
                if (!f.Alive) continue;
                s.Figure.Sunk = f.climbing > 0 ? -1.1f : 0;
                var (tint, _) = Portraits.Look(f.kind);
                s.Figure.Tint = f.hidden ? new Color(0.35f, 0.3f, 0.5f) : f.burning ? tint * new Color(1f, 0.65f, 0.4f) : f.poison > 0 ? tint * new Color(0.7f, 1f, 0.6f) : f.asleep > 0 ? tint * new Color(0.55f, 0.6f, 0.95f) : tint;
            }
        }

        private IEnumerator Play(List<FightEvent> events)
        {
            var bolt = false;
            foreach (var e in events)
            {
                var who = e.Who != null && _shown.TryGetValue(e.Who, out var w) ? w : null;
                var target = e.Target != null && _shown.TryGetValue(e.Target, out var t) ? t : null;
                foreach (var s in _shown.Values)
                    if (s.Figure.Pull >= 0) s.Figure.Pull = State.taut ? 1 : 0;
                switch (e.Kind)
                {
                    case FightEventKind.Turno:
                        ClearFloor();
                        ShowTurn();
                        break;
                    case FightEventKind.Cammina:
                        yield return Walk(who, e.Path);
                        break;
                    case FightEventKind.Battuta:
                        yield return Bubble(who, e.Text, 1f);
                        break;
                    case FightEventKind.Colpo:
                        who.Figure.Face(target.Figure.At);
                        who.Figure.Once("attack");
                        yield return Wait(0.32f);
                        _view.Voice(e.Text);
                        if (!e.Hit)
                        {
                            Rise(target, "Mancato", CalmColor);
                            yield return Wait(0.6f);
                        }
                        break;
                    case FightEventKind.Deflagrazione:
                        who.Figure.Face(target.Figure.At);
                        who.Figure.Once("cast", 12);
                        yield return Wait(0.42f);
                        bolt = e.Hit;
                        yield return Bolt(who, target.Figure.Feet + (e.Hit ? new Vector3(0, 0.9f, -0.1f) : new Vector3(0.5f, 0.9f, 0.5f)));
                        _view.Voice(e.Text);
                        if (!e.Hit)
                        {
                            Rise(target, "Mancato", CalmColor);
                            yield return Wait(0.6f);
                        }
                        break;
                    case FightEventKind.Tiro:
                        who.Figure.Face(target.Figure.At);
                        who.Figure.Once("attack");
                        yield return Wait(0.32f);
                        yield return Bolt(who, target.Figure.Feet + (e.Hit ? new Vector3(0, 0.9f, -0.1f) : new Vector3(0.5f, 0.9f, 0.5f)), true);
                        _view.Voice(e.Text);
                        if (!e.Hit)
                        {
                            Rise(target, "Mancato", CalmColor);
                            yield return Wait(0.6f);
                        }
                        break;
                    case FightEventKind.Magia:
                        yield return ShowSpell(e, who, target);
                        bolt = e.Hit;
                        break;
                    case FightEventKind.Ragnatela:
                        who.Figure.Face(e.Path[0]);
                        who.Figure.Once("cast", 12);
                        yield return Wait(0.42f);
                        var web = new Vector3(e.Path[0].X, _rig.Arena.Height(e.Path[0]) + 0.1f, -e.Path[0].D);
                        yield return Bolt(who, web);
                        ClearFloor();
                        _rig.Sparks(web, Pale, 24);
                        _view.Voice(e.Text);
                        yield return Wait(0.5f);
                        break;
                    case FightEventKind.Balza:
                        if (e.Text != null) _view.Voice(e.Text);
                        _rig.Sparks(who.Figure.Feet + Vector3.up * 0.8f, Violet, 20);
                        yield return Wait(0.15f);
                        _rig.Put(who.Figure, e.Path[0]);
                        _rig.Sparks(who.Figure.Feet + Vector3.up * 0.8f, Violet, 20);
                        yield return Wait(0.35f);
                        break;
                    case FightEventKind.Arriva:
                        var newcomer = _fight.Find(e.Who);
                        if (who != null)
                        {
                            _rig.Remove(who.Figure);
                            who.Sign.Root.RemoveFromHierarchy();
                        }
                        who = Add(newcomer.id, newcomer.kind, e.Path[0], newcomer.name, newcomer.mine, newcomer.hp, newcomer.maxHp);
                        who.Figure.Left = !newcomer.mine;
                        _rig.Sparks(who.Figure.Feet + Vector3.up * 0.5f, Violet, 30);
                        ShowTurn();
                        yield return Wait(0.7f);
                        break;
                    case FightEventKind.Trascina:
                        _view.Voice(e.Text);
                        yield return Slide(target, e.Path[0], e.Path[1]);
                        yield return Wait(0.3f);
                        break;
                    case FightEventKind.Stato:
                        Rise(who, e.Text, WebColor);
                        yield return Wait(0.5f);
                        break;
                    case FightEventKind.Lampadario:
                        who.Figure.Face(_rig.Arena.Lamp.At);
                        who.Figure.Once("cast", 12);
                        yield return Wait(0.42f);
                        yield return Bolt(who, _rig.LampAt);
                        _rig.DropLamp();
                        while (_rig.LampFalling) yield return null;
                        _view.Voice(e.Text);
                        break;
                    case FightEventKind.Spinta:
                        who.Figure.Face(target.Figure.At);
                        who.Figure.Once("attack");
                        yield return Wait(0.3f);
                        _view.Voice(e.Text);
                        if (e.Hit) yield return Slide(target, e.Path[0], e.Path[1]);
                        else Rise(target, "Resiste", CalmColor);
                        yield return Wait(0.4f);
                        break;
                    case FightEventKind.Precipita:
                        Rise(who, "Giù!", GoldColor);
                        for (var v = 2f; who.Figure.Sunk < 3.5f; v = 2 + who.Figure.Sunk * 3)
                        {
                            yield return null;
                            who.Figure.Sunk += v * Time.deltaTime;
                        }
                        Gone(who);
                        who.Figure.Visible = false;
                        break;
                    case FightEventKind.Danno:
                        who.Figure.Flash = 1;
                        _rig.Shake = Mathf.Min(0.25f, 0.05f + e.Amount * 0.015f);
                        _rig.Sparks(who.Figure.Feet + Vector3.up * 0.8f, Red);
                        Rise(who, "-" + e.Amount, bolt ? BoltHurtColor : HurtColor);
                        bolt = false;
                        SetHp(who, e.Hp);
                        if (e.Hp > 0) yield return Wait(who.Figure.Once("hit") + 0.25f);
                        break;
                    case FightEventKind.Cade:
                        var fallen = _fight.Find(e.Who);
                        // Chi si può rialzare tiene il nome sopra la testa: si deve vedere dov'è.
                        if (Fight.CanRise(fallen)) _view.Voice($"{fallen.name} è a terra. Da vicino, con un’azione, si può rialzare.");
                        else Gone(who);
                        if (!Held(fallen))
                        {
                            yield return Wait(who.Figure.Once("death", 11) + 0.3f);
                            break;
                        }
                        // Fosco non lascia un corpo: si disfa.
                        _view.Voice(Named("Fosco cade. E poi, piano, si disfa in fili."));
                        who.Figure.Pull = -1;
                        who.Figure.Once("death", 10);
                        yield return Wait(0.7f);
                        for (var i = 0; i < 4; i++)
                        {
                            _rig.Sparks(who.Figure.Feet + Vector3.up * (0.3f + i * 0.15f), Violet, 16);
                            yield return Wait(0.16f);
                        }
                        yield return Wait(0.6f);
                        who.Figure.Visible = false;
                        break;
                    case FightEventKind.Cura:
                        SetHp(who, e.Hp);
                        Rise(who, "+" + e.Amount, HealColor);
                        _rig.Sparks(who.Figure.Feet + Vector3.up, new Color(0.2f, 1f, 0.4f), 10);
                        _view.Voice(e.Text);
                        yield return Wait(0.7f);
                        break;
                    case FightEventKind.Rialza:
                        who.Figure.Face(e.Path[0]);
                        _view.Voice(e.Text);
                        _rig.Put(target.Figure, e.Path[0]);
                        yield return Wait(target.Figure.Once("death", 11, true) + 0.15f);
                        target.Figure.Play("idle");
                        Ui.SetVisible(target.Sign.Root, true);
                        SetHp(target, e.Hp);
                        Rise(target, "In piedi", HealColor);
                        _rig.Sparks(target.Figure.Feet + Vector3.up, new Color(0.2f, 1f, 0.4f), 14);
                        ShowTurn();
                        yield return Wait(0.6f);
                        break;
                    case FightEventKind.Bloccato:
                        Rise(who, "Bloccato", WebColor);
                        _view.Voice(e.Text);
                        yield return Wait(0.9f);
                        break;
                    case FightEventKind.Libero:
                        _view.Voice(e.Text);
                        yield return Wait(1.1f);
                        if (e.Path != null) _rig.Put(who.Figure, e.Path[0]);
                        break;
                }
            }
            ClearFloor();
            ShowStates();
        }

        /// <summary>Il gesto di una magia: da vicino morde, da lontano parte un filo, su se stesso si illumina.</summary>
        private IEnumerator ShowSpell(FightEvent e, Shown who, Shown target)
        {
            var near = e.Act == Act.MorsoAffamato || e.Act == Act.MorsoVedova || e.Act == Act.BacioAmaro || e.Act == Act.StrettaFolgorante || e.Act == Act.Punizione || e.Act == Act.CuraFerite || e.Act == Act.ImposizioneMani;
            var alone = target == who || e.Act == Act.OttoZampe;
            if (!alone) who.Figure.Face(target.Figure.At);
            who.Figure.Once(near ? "attack" : "cast", 12);
            yield return Wait(near ? 0.32f : 0.42f);
            var chest = Vector3.up * 0.8f;
            if (alone) _rig.Sparks(who.Figure.Feet + chest, Light(who), e.Act == Act.OttoZampe ? 36 : 18);
            else if (near && e.Hit) _rig.Sparks(target.Figure.Feet + chest, Light(who), 18);
            else if (!near) yield return Bolt(who, target.Figure.Feet + (e.Hit ? new Vector3(0, 0.9f, -0.1f) : new Vector3(0.5f, 0.9f, 0.5f)));
            _view.Voice(e.Text);
            if (!e.Hit) Rise(target, near ? "Mancato" : "Resiste", CalmColor);
            yield return Wait(e.Hit ? 0.25f : 0.6f);
        }

        /// <summary>Le magie dei compagni non vengono dalla patrona: hanno la luce d'oro, non viola.</summary>
        private Color Light(Shown who) => _shown.Where(p => p.Value == who).Any(p => _fight.Find(p.Key)?.cls.Length > 0) ? new Color(1f, 0.82f, 0.4f) : Violet;

        private static void Gone(Shown s) => Ui.SetVisible(s.Sign.Root, false);

        private IEnumerator Slide(Shown s, Spot from, Spot to)
        {
            for (var k = 0f; k < 1;)
            {
                yield return null;
                k = Mathf.Min(1, k + Time.deltaTime * 4);
                _rig.Put(s.Figure, from.Toward(to, k));
            }
        }

        /// <param name="arrow">Una freccia: più veloce, e senza la luce viola.</param>
        private IEnumerator Bolt(Shown from, Vector3 to, bool arrow = false)
        {
            var start = from.Figure.Feet + Vector3.up;
            var length = Mathf.Max(0.1f, (to - start).magnitude);
            for (var d = 0f; d < length;)
            {
                yield return null;
                d += Time.deltaTime * (arrow ? 20 : 13);
                _rig.SetBolt(Vector3.Lerp(start, to, d / length), arrow);
            }
            _rig.SetBolt(null);
            if (!arrow) _rig.Sparks(to, Light(from), 18);
        }
    }
}
#endif
