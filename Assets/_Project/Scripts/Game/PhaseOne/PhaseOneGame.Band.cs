#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Due gruppi insieme. Si guarda un warlock alla volta: l'altro va avanti da solo (<see cref="Autopilot"/>, <see cref="Bands"/>), e il suo ritratto
    /// trema quando c'è qualcosa da vedere. Le scene del secondo si giocano su una partita piccola (<see cref="Bands.Stage"/>): quella vera resta di Fosco.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Ogni quanto va avanti chi non si guarda, in secondi.</summary>
        private const float BandEvery = 0.25f;
        private float _bandWait;
        private Autopilot _auto;

        /// <summary>Il warlock che si sta guardando; null = Fosco.</summary>
        private PactedState Watched => _main == null ? null : Bands.Find(_main, _main.follow);
        /// <summary>Chi guida il gruppo della scena in corso: Fosco, o l'altro warlock.</summary>
        private string Lead => State.guest.Length > 0 ? State.guest : Cast.Fosco;
        /// <summary>Le scritte degli scontri e delle magie parlano di Fosco: qui prendono il nome di chi combatte davvero.</summary>
        private string Named(string text) => State.guest.Length > 0 ? text.Replace(Cast.Name(Cast.Fosco), Cast.Name(State.guest)) : text;

        private Autopilot Auto => _auto ??= new Autopilot(Trip, WorldMap);

        private void ListenBand()
        {
            _view.FollowAsked += who =>
            {
                if (!Playing) return;
                if (who == _main.follow)
                {
                    if (_onMap && !_peeking) FrameParty();
                }
                else Watch(who);
            };
            _view.SaveAsked += who =>
            {
                if (Playing && who.Length == 0)
                {
                    SavePlea();
                    return;
                }
                if (!Playing || Bands.Find(_main, who) is not { } p || Bands.Save(_main, p) is not { } told) return;
                _game.SavePhaseOne();
                _view.Toast(told, Timing.Reading(told));
                if (_onMap) TellNews();
            };
        }

        /// <summary>Si passa a guardare un altro warlock. Quello che si lascia finisce da solo quello che stava facendo.</summary>
        private void Watch(string who)
        {
            if (Watched is { } left)
            {
                if (_guest != null) Hear(Bands.Settle(_main, left, WorldMap, _guest));
            }
            else
            {
                // A spasso per Gormash si può smettere quando si vuole (partite salvate quando era una tappa).
                if (_main.step == Steps.Giro) _main.GoTo(Steps.Mondo);
                if (!Autopilot.Knows(_main.step))
                {
                    _view.Toast("Fosco è nel mezzo di qualcosa che da solo non finirebbe. Aspetta che abbia fatto.", 4);
                    return;
                }
            }
            _guest = null;
            _main.follow = who;
            var news = _cityNews.ToArray();
            if (!Launch(_main, _map)) return;
            Hear(news);
        }

        private void Hear(IEnumerable<string> news)
        {
            foreach (var n in news) _cityNews.Enqueue(n.EndsWith(".") ? n : n + ".");
        }

        /// <summary>A ogni frame, in qualunque scena: chi non si guarda va avanti, e i ritratti dicono come sta.</summary>
        private void BandFrame()
        {
            // Con un warlock solo il ritratto serve quando chiama.
            if (!Bands.Living(_main).Any() && _pleaLeft < 0 || _main.step == Steps.Fine)
            {
                _view.Watching(null);
                return;
            }
            // Mentre si sogna è tutto fermo, anche per gli altri.
            if (!Still) _bandWait += Real;
            if (_bandWait >= BandEvery)
            {
                var seconds = _bandWait;
                _bandWait = 0;
                var seen = Watched;
                foreach (var p in Bands.Living(_main).ToList())
                    if (p != seen) Hear(Bands.Advance(_main, p, WorldMap, Clock.Now(_main), seconds));
                if (seen != null)
                {
                    if (seen.band.phase.Length > 0) Auto.Advance(seen.band.clock, seconds);
                    // La strada può essere cambiata adesso: la mappa la deve sapere prima di disegnarli.
                    Board.Sync();
                    Hear(Trip.News);
                    Trip.News.Clear();
                }
            }
            ShowWatch();
        }

        private void ShowWatch()
        {
            var seen = Watched;
            var begs = Plea.Open(_main) && (_pleaLeft >= 0 || seen != null);
            var chips = new List<PhaseOneView.WatchChip>
            {
                new PhaseOneView.WatchChip
                {
                    Who = Cast.Fosco, Follow = "", Name = Cast.Name(Cast.Fosco), On = seen == null, Doing = Autopilot.Short(_main), Calls = begs || seen != null && (Auto.Calls || Auto.Stuck), Left = seen == null ? _pleaLeft : Auto.Calls ? Auto.Left : -1,
                    Save = begs ? $"Salva Fosco · {Plea.Cost(_main)} Potere" : null, WhyNot = begs ? Plea.WhyNot(_main) : null
                }
            };
            foreach (var p in Bands.Living(_main))
            {
                var dying = p.band.phase == Bands.Plea;
                var cost = Bands.PleaCost(p);
                chips.Add(new PhaseOneView.WatchChip
                {
                    Who = p.who, Follow = p.who, Name = Cast.Name(p.who), On = p == seen, Doing = Bands.Short(p), Calls = dying || p != seen && Bands.Scene(p), Left = dying || p != seen && Bands.Scene(p) ? Bands.Left(p) : -1,
                    Save = dying ? $"Salva {Cast.Name(p.who)} · {cost} Potere" : null, WhyNot = dying ? Bands.WhyNot(_main, p) : null
                });
            }
            _view.Watching(chips);
        }

        // ---------------------------------------------------------------- guardare il secondo gruppo

        private IEnumerator Accompany(PactedState p)
        {
            if (!Bands.Scene(p)) return BandOnTheMap(p);
            return p.band.phase == Bands.Dream ? BandDream(p) : p.band.phase == Bands.Ask ? BandAsk(p) : p.band.phase == Bands.Fight ? BandFight(p) : BandTable(p);
        }

        /// <summary>La mappa come per Fosco, ma l'ora e la strada sono le loro.</summary>
        private IEnumerator BandOnTheMap(PactedState p)
        {
            yield return Curtain(true);
            OpenMap();
            _view.WorldButtons();
            string voice = null;
            yield return Curtain(false);
            while (Watched == p && !Bands.Scene(p))
            {
                yield return null;
                Hear(Bands.Advance(_main, p, WorldMap, p.band.clock + Step(0.1f) / Timing.IdleHour, Real, true));
                var now = Bands.Doing(p, WorldMap);
                if (now == voice) continue;
                voice = now;
                _view.WorldVoice(now, hint: HowToSee);
                TellNews();
            }
            yield return Curtain(true);
            CloseMap();
            if (p.dead) yield return Tell($"Nessuno ha risposto a {Cast.Name(p.who)}. Da qualche parte un filo si allenta, e poi non pesa più.");
        }

        /// <summary>Il momento è finito: quello che è successo conta davvero.</summary>
        private void Over(PactedState p)
        {
            Hear(Bands.Finish(_main, p, WorldMap, _guest));
            _guest = null;
            _game.SavePhaseOne();
        }

        private IEnumerator BandDream(PactedState p)
        {
            yield return Curtain(true);
            _guest = Bands.Stage(_main, p);
            Enter("sogno");
            _rig.Evening = false;
            ClearFigures();
            var dreamer = Add(p.who, p.who, new Spot(0, 0.6f));
            Look(Shot.Scene, 0, 0.4f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Bands.Script(p, _guest), p.who, c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
            }, atOnce: true);
            _rig.Sparks(dreamer.Figure.Feet + Vector3.up, Color.white, 40);
            dreamer.Figure.Flash = 1;
            yield return new WaitForSeconds(0.5f);
            yield return Curtain(true);
            Over(p);
        }

        /// <summary>Arrivati sul posto: di là ci sono i nemici, e il warlock chiede alla patrona. Se non risponde fa da solo.</summary>
        private IEnumerator BandAsk(PactedState p)
        {
            yield return Curtain(true);
            _guest = Bands.Stage(_main, p);
            Enter(Bands.PlaceOf(p));
            _rig.Evening = false;
            _rig.Hour = _guest.Hour;
            ClearFigures();
            _rig.SetLamp(true);
            foreach (var f in Bands.Party(p)) Add(f.id, f.kind, f.At);
            foreach (var f in Bands.Foes(p)) Add(f.id, f.kind, f.At).Figure.Left = true;
            Look(Shot.Above, 1.2f, -0.5f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Bands.Script(p, _guest), p.who, atOnce: true);
            Over(p);
        }

        /// <summary>In locanda: qualcuno se ne va, oppure alla gilda si sceglie chi prende il suo posto.</summary>
        private IEnumerator BandTable(PactedState p)
        {
            yield return Curtain(true);
            _guest = Bands.Stage(_main, p);
            Enter(InnOf(WorldMap.Get(p.city)));
            _rig.Evening = false;
            _rig.Hour = _guest.Hour;
            Sit(true, Bands.Company(p));
            Strangers(p.band.offered);
            yield return Curtain(false);
            yield return Talk(() => Bands.Script(p, _guest), p.who, atOnce: true);
            yield return Curtain(true);
            Over(p);
        }

        private IEnumerator BandFight(PactedState p)
        {
            _guest = Bands.Stage(_main, p);
            Enter(Bands.PlaceOf(p));
            _rig.Evening = false;
            _rig.Hour = _guest.Hour;
            var (opening, ending) = p.band.hunted ? HuntTales.Words(_main) : BandTales.Words(p);
            yield return Battle(opening, ending);
            yield return Curtain(true);
            Over(p);
        }
    }
}
#endif
