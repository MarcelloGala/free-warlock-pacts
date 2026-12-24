using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un pezzo di strada del racconto, camminato sulla mappa del mondo tra un capitolo e l'altro.</summary>
    public sealed class StoryLeg
    {
        /// <summary>La tappa in cui si cammina, e quella che comincia all'arrivo.</summary>
        public string Step, Next;
        /// <summary>I due luoghi della strada, e il tratto che si fa (0 = al primo, 1 = al secondo).</summary>
        public string A, B;
        public float From, To = 1;
        /// <summary>Se arrivano prima di quest'ora aspettano fuori; 0 = entrano quando arrivano.</summary>
        public float Arrive;
        public string Title, Text;
    }

    public static class StoryRoad
    {
        /// <summary>A che punto tra la rovina e Gormash Fosco incontra Ottavia.</summary>
        private const float Meeting = 0.54f;

        public static readonly StoryLeg[] Legs =
        {
            new StoryLeg
            {
                Step = Steps.Partenza, Next = Steps.Strada, A = WorldTrip.Ruin, B = WorldTrip.Home, To = Meeting, Title = "Fuori dalla rovina",
                Text = "Fosco esce dalla rovina. Il resto del mondo è ancora nebbia."
            },
            new StoryLeg
            {
                Step = Steps.VersoGormash, Next = Steps.Arrivo, A = WorldTrip.Ruin, B = WorldTrip.Home, From = Meeting, Arrive = TownDay.Start, Title = "Verso Gormash",
                Text = "Il primo viaggio in due."
            },
            // Il bosco e i pascoli non sono luoghi della mappa: si va un pezzo verso sud, e un pezzo verso i monti.
            new StoryLeg
            {
                Step = Steps.VersoBosco, Next = Steps.Bosco, A = WorldTrip.Home, B = "urthar", To = 0.45f, Title = "Verso il bosco di Gormash",
                Text = "Il mugnaio li guarda partire dalla porta. Conta i loro passi finché li vede."
            },
            new StoryLeg
            {
                Step = Steps.VersoPascoli, Next = Steps.Pascoli, A = WorldTrip.Home, B = "accampamento_del_crocevia_2", To = 0.5f, Title = "Verso i pascoli alti",
                Text = "Salgono in tre. Nello saluta tutte le pecore. Nessuna risponde, e lui dice che è abituato."
            },
            new StoryLeg
            {
                Step = Steps.VersoCarro, Next = Steps.Lavoro, A = WorldTrip.Home, B = WorldTrip.Ruin, To = 0.4f, Title = "Verso il carro rubato",
                Text = "La stessa strada dell’andata, al contrario. Fosco riconosce un sasso. Dice che è cresciuto."
            },
            new StoryLeg
            {
                Step = Steps.VersoTana, Next = Steps.Lavoro, A = WorldTrip.Home, B = "accampamento_del_crocevia_2", To = 0.5f, Title = "Di nuovo ai pascoli alti",
                Text = "Risalgono verso la tana. Nello saluta le pecore. Questa volta una risponde."
            },
            new StoryLeg
            {
                Step = Steps.VersoRovina, Next = Steps.Cripta, A = WorldTrip.Home, B = WorldTrip.Ruin, Title = "Verso i Resti di Gorrok",
                Text = "Fosco cammina davanti, ed è la prima volta. A ogni bivio sa già da che parte andare, e non gli piace."
            },
            new StoryLeg
            {
                Step = Steps.VersoCapo, Next = Steps.Tradimento, A = WorldTrip.Ruin, B = WorldTrip.Home, Title = "Verso la casa del capo",
                Text = "Lo zaino batte piano contro la schiena di Fosco. Lui cerca di camminare a tempo, così non si sente."
            }
        };

        /// <summary>La strada da fare in questa tappa, o null.</summary>
        public static StoryLeg For(string step) => Legs.FirstOrDefault(l => l.Step == step);
    }
}
