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
        private Act? _select;
        private MoveField _field;
        private List<Spot> _hover;

        private void Listen()
        {
            _view.ThreadClicked += () =>
            {
                State.taut = !State.taut;
                _view.SetThread(State.taut);
            };
            _view.SpeedClicked += () =>
            {
                State.doubleSpeed = !State.doubleSpeed;
                _view.SetSpeed(State.doubleSpeed);
            };
            _view.ViewClicked += () =>
            {
                if (_rig == null) return;
                _rig.FromAbove = !_rig.FromAbove;
                _view.SetView(_rig.FromAbove);
            };
            _view.Stage.RegisterCallback<PointerMoveEvent>(e => Hover(ToScreen(e.localPosition)));
            _view.Stage.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0) Click(ToScreen(e.localPosition));
                else if (e.button == 1 && _waiting) Select(null);
            });
        }

        private Vector2 ToScreen(Vector3 local)
        {
            var size = _view.Stage.contentRect.size;
            return new Vector2(local.x / Mathf.Max(1, size.x), local.y / Mathf.Max(1, size.y));
        }

        private IEnumerator FightScene()
        {
            ClearFigures();
            _rig.CloseUp = 0;
            _fight = State.OpenFight();
            _rig.SetLamp(_fight.S.lampUp);
            foreach (var f in _fight.S.fighters)
            {
                if (!f.Alive) continue;
                var s = Add(f.id, f.kind, f.name, f.mine, f.At, f.hp, f.maxHp);
                s.Figure.Left = !f.mine;
                s.Figure.Pull = f.pacted ? 0 : -1;
            }
            _view.ShowFight(true);
            if (_fight.Current == null) yield return Play(_fight.NextTurn());
            else ShowTurn();

            while (!_fight.S.over)
            {
                var a = _fight.Current;
                if (a.pacted && State.taut) yield return Command();
                // Il filo può essersi allentato a metà turno: il resto lo fa lui.
                if (!_fight.S.over && a.Alive && !(a.pacted && State.taut))
                {
                    if (!a.mine) _view.Voice($"Tocca a {a.name}.");
                    yield return Wait(0.45f);
                    yield return Play(_fight.AutoTurn());
                }
                if (!_fight.S.over) yield return Play(_fight.NextTurn());
            }

            var won = _fight.S.won;
            _view.Voice(won ? $"Vittoria in {_fight.S.round} giri." : "Fosco si disfa in fili. Il bozzolo lo sta già rifacendo.");
            yield return new WaitForSeconds(won ? 1.8f : 3f);
            _view.Voice("");
            _view.ShowFight(false);
            _rig.Focus = null;
            _fight = null;
            State.CloseFight();
        }

        // ---------------------------------------------------------------- comandi

        /// <summary>Aspetta e fa le mosse del giocatore finché finisce il turno o lascia andare il filo.</summary>
        private IEnumerator Command()
        {
            _endTurn = false;
            while (!_endTurn && State.taut && !_fight.S.over && _fight.Current.Alive)
            {
                _command = null;
                _waiting = true;
                _field = _fight.Field();
                Select(null);
                while (_command == null && !_endTurn && State.taut) yield return null;
                _waiting = false;
                _view.Bar();
                _rig.Marks.Clear();
                foreach (var s in _shown.Values) PhaseOneView.SetOdds(s.Sign, null, null);
                if (_command != null) yield return Play(_command());
            }
            _field = null;
            _hover = null;
        }

        private void Do(Func<List<FightEvent>> what)
        {
            if (_waiting) _command = what;
        }

        private void Select(Act? act)
        {
            _select = act;
            _hover = null;
            RefreshBar();
            RefreshOdds();
            DrawFloor();
            _view.Voice(act == Act.Deflagrazione && _fight.S.lampUp ? "Scegli un nemico, oppure il lampadario."
                : act != null ? "Scegli il bersaglio."
                : _fight.S.moveLeft > 0.3f ? "Clicca a terra per muoverti, o scegli un'azione." : "Scegli un'azione o finisci il turno.");
        }

        private void RefreshBar()
        {
            var a = _fight.Current;
            (string, string, bool, bool, Action) Item(Act act, string name, string info)
            {
                var no = _fight.WhyNot(act);
                return (name, no ?? $"{(Fight.IsBonus(act) ? "bonus" : "azione")} · {info}", no == null, _select == act, () =>
                {
                    if (!_waiting) return;
                    if (act == Act.Pozione) Do(() => _fight.Use(Act.Pozione));
                    else Select(_select == act ? (Act?)null : act);
                });
            }
            _view.Bar(
                Item(Act.Deflagrazione, "Deflagrazione", "1d10, da lontano"),
                Item(Act.Lama, "Lama", $"1d{a.damageDie}+{a.damageBonus}, da vicino"),
                Item(Act.Spinta, "Spinta", "sposta di 3 metri"),
                Item(Act.Pozione, "Pozione", $"cura 2d4+2, ne hai {a.potions}"),
                ("Fine turno", $"{Meters(_fight.S.moveLeft)} m rimasti", true, false, () => _endTurn = _waiting));
        }

        private static string Meters(float units) => (units * 1.5f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        private void RefreshOdds()
        {
            foreach (var s in _shown.Values) PhaseOneView.SetOdds(s.Sign, null, null);
            if (_select == null) return;
            foreach (var b in _fight.TargetsOf(_select.Value))
            {
                var odds = _fight.OddsFor(_fight.Current, b, _select.Value);
                PhaseOneView.SetOdds(_shown[b.id].Sign, odds.Percent + "%", odds.Why);
            }
        }

        private void Hover(Vector2 at)
        {
            if (!_waiting || _select != null || _field == null) return;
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
                Do(() => _fight.Use(act, id));
                return;
            }
            var lamp = _rig.Model.Arena.Lamp;
            if (act == Act.Deflagrazione && _fight.CanTargetLamp && (Far(_rig.LampAt) < radius * 1.2f || spot.HasValue && spot.Value.To(lamp.At) < lamp.R))
                Do(_fight.DropLamp);
        }

        /// <summary>I segni sul pavimento: dove si arriva, la strada, chi è a tiro.</summary>
        private void DrawFloor()
        {
            var m = _rig.Marks;
            m.Clear();
            if (_fight?.Current == null) return;
            var a = _fight.Current;
            var room = _rig.Model.Arena.Room;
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
            if (_select == Act.Lama || _select == Act.Spinta) m.Ring(a.x, a.d, Fight.Reach, gold);
            if (_select == Act.Deflagrazione && _fight.S.lampUp)
            {
                var lamp = _rig.Model.Arena.Lamp;
                m.Disc(lamp.At.X, lamp.At.D, lamp.R, new Color32(255, 160, 70, 50));
                m.Ring(lamp.At.X, lamp.At.D, lamp.R, new Color32(255, 180, 94, 255));
            }
            if (_select != Act.Spinta) return;
            foreach (var b in _fight.TargetsOf(Act.Spinta))
            {
                var (to, _) = _fight.PushEnd(a, b);
                m.Line(b.x, b.d, to.X, to.D, gold, 0.12f);
            }
        }

        // ---------------------------------------------------------------- eventi

        private void ShowTurn()
        {
            var a = _fight.Current;
            _view.Order(_fight.S.fighters.Where(f => f.Alive).Select(f => (Sprites[f.kind], f.mine, f == a)));
            if (a != null && _shown.TryGetValue(a.id, out var s)) _rig.Focus = s.Figure;
        }

        private IEnumerator Play(List<FightEvent> events)
        {
            foreach (var e in events)
            {
                var who = e.Who != null && _shown.TryGetValue(e.Who, out var w) ? w : null;
                var target = e.Target != null && _shown.TryGetValue(e.Target, out var t) ? t : null;
                foreach (var s in _shown.Values)
                    if (s.Figure.Pull >= 0) s.Figure.Pull = State.taut ? 1 : 0;
                switch (e.Kind)
                {
                    case FightEventKind.Turno:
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
                        yield return Bolt(who, target.Figure.Feet + (e.Hit ? new Vector3(0, 0.9f, -0.1f) : new Vector3(0.5f, 0.9f, 0.5f)));
                        _view.Voice(e.Text);
                        if (!e.Hit)
                        {
                            Rise(target, "Mancato", CalmColor);
                            yield return Wait(0.6f);
                        }
                        break;
                    case FightEventKind.Lampadario:
                        who.Figure.Face(_rig.Model.Arena.Lamp.At);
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
                            who.Figure.Sunk += v * Time.deltaTime * Pace;
                        }
                        Gone(who);
                        who.Figure.Visible = false;
                        break;
                    case FightEventKind.Danno:
                        who.Figure.Flash = 1;
                        _rig.Shake = Mathf.Min(0.25f, 0.05f + e.Amount * 0.015f);
                        _rig.Sparks(who.Figure.Feet + Vector3.up * 0.8f, new Color(1f, 0.2f, 0.1f));
                        Rise(who, "-" + e.Amount, HurtColor);
                        SetHp(who, e.Hp);
                        if (e.Hp > 0) yield return Wait(who.Figure.Once("hit") + 0.25f);
                        break;
                    case FightEventKind.Cade:
                        Gone(who);
                        yield return Wait(who.Figure.Once("death", 11) + 0.3f);
                        if (_fight.Find(e.Who).pacted)
                        {
                            // Fosco non lascia un corpo: si disfa.
                            _rig.Sparks(who.Figure.Feet + Vector3.up * 0.4f, Violet, 50);
                            who.Figure.Visible = false;
                        }
                        break;
                    case FightEventKind.Cura:
                        SetHp(who, e.Hp);
                        Rise(who, "+" + e.Amount, HealColor);
                        _rig.Sparks(who.Figure.Feet + Vector3.up, new Color(0.2f, 1f, 0.4f), 10);
                        _view.Voice(e.Text);
                        yield return Wait(0.7f);
                        break;
                    case FightEventKind.Bloccato:
                        Rise(who, "Bloccato", WebColor);
                        _view.Voice(e.Text);
                        yield return Wait(0.9f);
                        break;
                    case FightEventKind.Libero:
                        _view.Voice(e.Text);
                        yield return Wait(1.1f);
                        _rig.Place(who.Figure, e.Path[0]);
                        break;
                }
            }
        }

        private static void Gone(Shown s) => Ui.SetVisible(s.Sign.Root, false);

        private IEnumerator Slide(Shown s, Spot from, Spot to)
        {
            for (var k = 0f; k < 1;)
            {
                yield return null;
                k = Mathf.Min(1, k + Time.deltaTime * 4 * Pace);
                _rig.Place(s.Figure, from.Toward(to, k));
            }
        }

        private IEnumerator Bolt(Shown from, Vector3 to)
        {
            var start = from.Figure.Feet + Vector3.up;
            var length = Mathf.Max(0.1f, (to - start).magnitude);
            for (var d = 0f; d < length;)
            {
                yield return null;
                d += Time.deltaTime * 13 * Pace;
                _rig.SetBolt(Vector3.Lerp(start, to, d / length));
            }
            _rig.SetBolt(null);
            _rig.Sparks(to, Violet, 18);
        }
    }
}
#endif
