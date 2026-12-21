using System;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Come si presenta un ordine: quanto rischia di rifiutare e se il gruppo lo seguirà; poi com'è andata.</summary>
    public static class OrderUi
    {
        /// <summary>" · rifiuto 20% · gruppo 60%": da mettere sul pulsante dell'ordine.</summary>
        public static string Hint(Simulation sim, Hero hero, MissionType mission, int difficulty = -1)
        {
            var refuse = (int)Math.Round(sim.OrderRefusalChance(hero, mission, difficulty) * 100);
            var text = $" · rifiuto {refuse}%";
            if (sim.Companions(hero).Count > 0) text += $" · il gruppo lo segue {(int)Math.Round(sim.FollowChance(hero) * 100)}%";
            return text;
        }

        /// <summary>Esegue l'ordine e dice com'è andata: rifiuto, da solo o con tutto il gruppo.</summary>
        public static void Give(GameController game, Command command, Hero hero)
        {
            if (!game.Act(command)) return;
            var o = game.Sim.LastOrder;
            if (o == null) return;
            if (o.Refused) game.Toast($"{hero.FirstName} rifiuta: «{o.Line}»");
            else if (o.Followed) game.Toast($"{hero.FirstName} accetta, e il gruppo lo segue convinto.");
            else game.Toast($"{hero.FirstName} accetta: «{o.Line}» Parte da solo.");
        }
    }
}
