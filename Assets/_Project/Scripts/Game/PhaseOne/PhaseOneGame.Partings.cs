#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Gli addii e la gilda: la sera in cui un compagno se ne va per la sua strada, e il tavolo dove si sceglie chi viene dopo o si fa cambio per un
    /// lavoro. Regole e parole sono in <see cref="Partings"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>A cena, in locanda.</summary>
        private IEnumerator FarewellSupper()
        {
            yield return Curtain(true);
            Gather(true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Partings.Farewell(State, WorldMap));
            yield return Curtain(true);
            _rig.Evening = false;
            State.GoTo(Partings.Close(State, WorldMap));
        }

        /// <summary>Alla gilda: chi cerca è seduto, chi si offre sta in piedi.</summary>
        private IEnumerator GuildTable()
        {
            yield return Curtain(true);
            Gather(State.hiring.Length > 0);
            // Chi se n'è andato non è più a tavola: la sua sedia è quella vuota.
            if (State.hiring.Length > 0) Find(State.hiring).Figure.Visible = false;
            Strangers(Partings.Offered(State));
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Partings.AtTheGuild(State, WorldMap));
            yield return Curtain(true);
            _rig.Evening = false;
            State.GoTo(Partings.Settle(State));
            Board.Sync();
        }

        private static readonly Spot[] StrangersAt = { new Spot(-1.4f, 0.2f), new Spot(-2.7f, 0.9f) };

        /// <summary>Quelli della gilda, dall'altra parte del tavolo.</summary>
        private void Strangers(IReadOnlyList<string> who)
        {
            for (var i = 0; i < who.Count && i < StrangersAt.Length; i++) Add(who[i], who[i], StrangersAt[i]);
        }
    }
}
#endif
