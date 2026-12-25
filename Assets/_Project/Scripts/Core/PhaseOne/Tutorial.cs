using System;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Il tutorial va dal bozzolo al primo voto su dove andare. Chi lo salta comincia subito dopo, con il gruppo già in cammino verso il bosco.</summary>
    public static class Tutorial
    {
        private static readonly string[] ToTheRoad =
        {
            Steps.Buio, Steps.Risveglio, Steps.Patto, Steps.Soglia, Steps.Scontro, Steps.Rinascita, Steps.Vittoria, Steps.Partenza, Steps.Strada, Steps.ScontroStrada
        };
        private static readonly string[] ToTheVote = { Steps.Fuoco, Steps.VersoGormash, Steps.Arrivo, Steps.Gormash, Steps.Sera, Steps.Sogno, Steps.Colazione };

        /// <summary>Quello che valgono il goblin della cripta e lo scontro sulla strada.</summary>
        private const int RoadXp = 125;

        public static bool Running(PhaseOneState s) => ToTheRoad.Contains(s.step) || ToTheVote.Contains(s.step);

        /// <summary>
        /// Porta la partita al mattino dopo il voto, vinto dal bosco. Quello che il giocatore si era già guadagnato resta; quello che manca è una
        /// partita andata bene: due scontri vinti, un sogno gentile.
        /// </summary>
        public static void Skip(PhaseOneState s)
        {
            if (!Running(s)) return;
            if (ToTheRoad.Contains(s.step))
            {
                s.roadWon = true;
                s.ottaviaFell = false;
                s.bond++;
                s.xp = Math.Max(s.xp, RoadXp);
            }
            s.fighting = false;
            s.fight = new FightState();
            s.goblinHp = 0;
            s.power = Math.Max(s.power, 2);
            s.devotion = Math.Max(s.devotion, 1);
            s.forest = Dreams.Gentle;
            s.upset = false;
            Beast.Join(s);
            // Dalla rovina a Gormash sono cinque giorni, più quello passato in paese.
            s.day = Math.Max(s.day, 7);
            // Quello che succedeva in paese il primo giorno non l'ha visto nessuno: non è perso, non c'è stato.
            var town = new TownDay(s.town, s.dice);
            for (var i = 0; i < s.town.scenes.Count; i++)
                if (s.town.scenes[i] != (int)SceneStatus.Seen) s.town.scenes[i] = (int)SceneStatus.Never;
            s.town.mine = s.town.stopped = false;
            s.town.talk = "";
            s.Hour = TownDay.MorningHour;
            town.Morning();
            s.world.walked = 0;
            s.notes.Add("Il tutorial è stato saltato");
            s.GoTo(Steps.VersoBosco);
        }

        public static PhaseOneState After(int seed)
        {
            var s = PhaseOneState.New(seed);
            Skip(s);
            return s;
        }
    }
}
