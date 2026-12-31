using System;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// L'orologio della partita, uno solo per mappa, missioni, dialoghi e paese: <see cref="PhaseOneState.Hour"/> è l'ora, <see cref="PhaseOneState.day"/>
    /// il giorno. Il tempo va solo avanti: chi fa qualcosa dice quanto dura, e chi aspetta un momento preciso arriva alla prossima volta che è quell'ora.
    /// </summary>
    public static class Clock
    {
        /// <summary>Quanto costa uno scontro, e una battuta di dialogo (due minuti).</summary>
        public const float Fight = 0.5f, Line = 1 / 30f;

        private static readonly string[] Dreaming =
        {
            Steps.Sogno, Steps.Notte, Steps.Poteri, Steps.Prova, Steps.ScontroProva, Steps.DopoProva, Steps.TerzaNotte, Steps.Ramo, Steps.ProvaRamo, Steps.ScontroRamo, Steps.DopoRamo,
            Steps.SognoFogli, Steps.QuartaNotte, Steps.Crescita, Steps.DopoCrescita, Steps.QuintaNotte, Steps.SognoQuinto, Steps.UltimaCrescita, Steps.DopoUltima, Steps.ProvaUltima, Steps.ScontroUltima, Steps.SognoMondo, Steps.SognoRiposo, Steps.SognoPatto, Steps.SognoBanda, Steps.CentoAnni
        };

        /// <summary>La tappa si svolge in un sogno.</summary>
        public static bool Dreams(string step) => Dreaming.Contains(step);

        /// <summary>Passano delle ore.</summary>
        public static void Pass(PhaseOneState s, float hours)
        {
            s.Hour += Math.Max(0, hours);
            while (s.Hour >= 24)
            {
                s.Hour -= 24;
                s.day++;
            }
        }

        /// <summary>Si arriva alla prossima volta che sono le <paramref name="hour"/>; se lo sono già non passa niente.</summary>
        public static void Until(PhaseOneState s, float hour)
        {
            if (s.Hour >= hour && s.Hour - hour < 0.01f) return;
            if (s.Hour > hour) s.day++;
            s.Hour = hour;
        }

        /// <summary>Quello che succede dopo non comincia prima di quest'ora: se è già passata non si aspetta domani.</summary>
        public static void NotBefore(PhaseOneState s, float hour) => s.Hour = Math.Max(s.Hour, hour);

        /// <summary>Si dorme fino alla colazione del giorno dopo.</summary>
        public static void Sleep(PhaseOneState s)
        {
            // Dopo mezzanotte il giorno è già cambiato.
            if (s.Hour > 5) s.day++;
            s.Hour = TownDay.MorningHour;
        }

        /// <summary>Si sono dette delle battute. In sogno il tempo non passa, e i discorsi del paese durano quanto dura la giornata.</summary>
        public static void Talk(PhaseOneState s, int lines)
        {
            if (s.step != Steps.Gormash && s.step != Steps.Giro && s.step != Steps.Mondo && !Dreams(s.step)) Pass(s, lines * Line);
        }

        /// <summary>Le ore passate dall'inizio della partita: per contare quanto è durato qualcosa.</summary>
        public static float Now(PhaseOneState s) => s.day * 24 + s.Hour;

        /// <summary>Il momento della giornata, per cominciare una frase.</summary>
        public static string Moment(float hour) => hour < 5 || hour >= 21.5f ? "Di notte" : hour < 12 ? "La mattina" : hour < 18 ? "Il pomeriggio" : "La sera";

        public static string Text(float hour)
        {
            var h = (int)hour;
            var part = hour < 5 || hour >= 21.5f ? "Notte" : hour >= 19 ? "Sera" : hour < 12 ? "Mattina" : hour < 14 ? "Mezzogiorno" : hour < 17.4f ? "Pomeriggio" : "Tramonto";
            return $"{part}, {h}:{(int)((hour - h) * 6) * 10:00}";
        }

        /// <summary>Quanto è buio fuori: 0 di giorno, 1 di notte.</summary>
        public static float Dark(float hour) => Math.Max(0, Math.Min(1, hour < 12 ? (7.5f - hour) / 2 : (hour - 17.5f) / 2.5f));
    }
}
