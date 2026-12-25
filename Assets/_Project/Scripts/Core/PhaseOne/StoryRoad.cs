using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un pezzo di strada del racconto, camminato sulla mappa del mondo tra un capitolo e l'altro.</summary>
    public sealed class StoryLeg
    {
        /// <summary>La tappa in cui si cammina, e quella che comincia all'arrivo.</summary>
        public string Step, Next;
        /// <summary>I due luoghi della strada, e il tratto che si fa (0 = al primo, 1 = al secondo). Al ritorno si va dal secondo verso il primo.</summary>
        public string A, B;
        public float From, To = 1;
        /// <summary>Se arrivano prima di quest'ora aspettano fuori; 0 = entrano quando arrivano.</summary>
        public float Arrive;
        public string Title, Text;
        /// <summary>Quello che si legge mentre aspettano fuori.</summary>
        public string Waiting;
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
                Step = Steps.DalBosco, Next = Steps.Ritorno, A = WorldTrip.Home, B = "urthar", From = 0.45f, To = 0, Arrive = TownDay.MillHour, Title = "Ritorno al mulino",
                Text = "La stessa strada, al contrario. Fosco dice che al ritorno è più corta. Ottavia dice che è lunga uguale.",
                Waiting = "Si vede già il mulino. Fosco chiede una sosta. Vuole pensare bene a cosa dire."
            },
            new StoryLeg
            {
                Step = Steps.VersoPascoli, Next = Steps.Pascoli, A = WorldTrip.Home, B = "accampamento_del_crocevia_2", To = 0.5f, Title = "Verso i pascoli alti",
                Text = "Salgono in tre. Nello saluta tutte le pecore. Nessuna risponde, e lui dice che è abituato."
            },
            new StoryLeg
            {
                Step = Steps.DaiPascoli, Next = Steps.RitornoPascoli, A = WorldTrip.Home, B = "accampamento_del_crocevia_2", From = 0.5f, To = 0, Arrive = TownDay.ChiefHour, Title = "Giù dai pascoli",
                Text = "Scendono piano. Nello si volta a ogni curva, per vedere se i pascoli sono ancora lì.",
                Waiting = "Il capo riceve solo nel pomeriggio. Si siedono fuori dal paese, sullo stesso sasso."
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
                Step = Steps.VersoCapo, Next = Steps.Tradimento, A = WorldTrip.Ruin, B = WorldTrip.Home, Arrive = TownDay.HomeHour, Title = "Verso la casa del capo",
                Text = "Lo zaino batte piano contro la schiena di Fosco. Lui cerca di camminare a tempo, così non si sente.",
                Waiting = "Il capo ha detto di passare verso sera. Fosco tiene lo zaino in braccio, come un gatto."
            }
        };

        /// <summary>La strada da fare in questa tappa, o null.</summary>
        public static StoryLeg For(string step) => Legs.FirstOrDefault(l => l.Step == step);
    }
}
