using System;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Quello che il gruppo fa senza che nessuno lo guardi. Le missioni cominciano e finiscono da sole, scontri e scelte compresi: dalla mappa si
    /// gestisce, e si va a vedere solo se si vuole, cliccando il luogo in cui sono. Restano scene da guardare per forza i sogni, dove il tempo aspetta, e il
    /// risveglio nella cripta.
    /// </summary>
    public static class Away
    {
        private static readonly string[] Watched =
        {
            Steps.Buio, Steps.Risveglio, Steps.Patto, Steps.Soglia, Steps.Scontro, Steps.Rinascita, Steps.Vittoria,
            Steps.Fine
        };

        /// <summary>In questa tappa sono sulla mappa: in cammino, o fermi in un posto del mondo.</summary>
        public static bool OnMap(string step) =>
            step == Steps.Mondo || step == Steps.Cammino || step == Steps.VersoLavoro || step == Steps.DalLavoro || StoryRoad.For(step) != null;

        /// <summary>Questa scena va avanti anche se il giocatore resta sulla mappa.</summary>
        public static bool Goes(string step) => !OnMap(step) && !Timing.Waits(step) && !Watched.Contains(step);

        /// <summary>Cosa stanno facendo, in una riga, per chi li segue dalla mappa.</summary>
        public static string Doing(PhaseOneState s)
        {
            if (s.fighting) return $"Stanno combattendo{(s.fight.round > 0 ? ", giro " + s.fight.round : "")}. Se la cavano da soli, ma puoi andare a prendere il filo.";
            switch (s.step)
            {
                case Steps.Strada: return "Sulla strada per Gormash c’è qualcuno. Più di uno.";
                case Steps.Fuoco: return "Il primo fuoco insieme. Si studiano.";
                case Steps.Arrivo: return "Sono alla porta di Gormash.";
                case Steps.Gormash:
                case Steps.Giro: return "Girano per Gormash, ognuno per i fatti suoi.";
                case Steps.Lettera: return "Lontano da loro, qualcuno ha in mano la tua lettera.";
                case Steps.Sera: return "Sono in locanda, a cena.";
                case Steps.Colazione: return "Fanno colazione, e guardano quanto resta in tasca.";
                case Steps.Pentole: return "Una giornata di pentole. Il bosco può aspettare.";
                case Steps.Bosco: return "Cercano le tracce di Dagna nel bosco.";
                case Steps.Capanna: return "Nel bosco c’è una capanna. Qualcuno ha aperto la porta.";
                case Steps.Ritorno: return "Sono davanti al mulino, a raccontare com’è andata.";
                case Steps.Mattina: return "In locanda è arrivato un pastore, e non per bere.";
                case Steps.Pascoli:
                case Steps.Tana:
                case Steps.Attesa: return "Seguono le orme ai pascoli alti. Sono orme grandi.";
                case Steps.Cuccioli: return "Sono davanti alla tana, a decidere cosa farne.";
                case Steps.RitornoPascoli: return "Sono alla porta del capo, a raccontare com’è andata.";
                case Steps.MattinaLavori:
                case Steps.GiroLavori:
                case Steps.SeraLavori: return "Lavoretti: ognuno per conto suo, e la sera si contano le monete.";
                case Steps.Bacheca: return "Leggono i fogli in bacheca.";
                case Steps.Lavoro: return Job(s) + "Sono arrivati, e guardano per terra.";
                case Steps.Bivio: return Job(s) + "Hanno trovato quello che cercavano. Adesso decidono cosa farne.";
                case Steps.AttesaLavoro: return Job(s) + "Sta arrivando qualcuno.";
                case Steps.DopoLavoro: return Job(s) + "Il peggio è passato.";
                case Steps.RitornoLavoro: return Job(s) + "Raccontano com’è andata a chi li ha mandati.";
                case Steps.DalCapo:
                case Steps.Tradimento: return "Sono in casa del capo.";
                case Steps.Cripta:
                case Steps.Reliquia: return "Sono sotto la rovina, dove Fosco si è svegliato.";
                case Steps.Scorta: return "Escono dal paese, e non sono soli.";
                case Steps.Consiglio: return "Parlano piano attorno al fuoco. Parlano di Gormash.";
                case Steps.Ingresso:
                case Steps.Piazza:
                case Steps.Salone:
                case Steps.DiNascosto: return "Stanno prendendo Gormash.";
                case Steps.Culla: return "Gormash è presa. Fosco ha in mano la culla.";
                case Steps.Saluto: return "Gormash si sveglia, e saluta.";
                case Steps.Ritirata:
                case Steps.RitirataPaesino: return "È andata male. Si leccano le ferite attorno a un fuoco.";
                case Steps.VotoMondo: return "Votano dove andare.";
                case Steps.Gufo: return "C’è un gufo sull’albero, e ha qualcosa da vendere.";
                case Steps.Riposo: return "Si fermano due ore a fasciarsi.";
                case Steps.RiposoLungo:
                case Steps.SeraFilo:
                case Steps.FuocoScorta: return "Passano la sera insieme. Tra poco dormono.";
                case Steps.Paesino: return "Sono arrivati in un paesino, e tutti li guardano.";
                case Steps.Vigilia:
                case Steps.Assalto: return "Hanno un ordine, e lo stanno eseguendo.";
                case Steps.VigiliaAltamura: return "È la notte prima. Altamura dorme, loro no.";
                case Steps.Mura: return "Il bosco sotto Altamura si è alzato in piedi.";
                case Steps.PiazzaAltamura: return "I soldati sono in piazza. In mezzo c’è Fosco.";
                case Steps.Trono: return "Sono nella sala del trono, davanti al re.";
                case Steps.ReDeposto: return "Il re di Altamura è in ginocchio, e dice la verità.";
                case Steps.RitirataAltamura: return "È andata male. Altamura inchioda la porta nuova.";
                case Steps.VigiliaCitta: return "Guardano un palazzo, e contano le finestre.";
                case Steps.Palazzo: return "Sono nel palazzo. Qualcuno ha chiamato le guardie.";
                case Steps.Corona: return "Il palazzo è vostro. C’è da decidere chi si siede.";
                case Steps.RitirataCitta: return "È andata male. Nel vicolo dietro al palazzo fa freddo.";
                case Steps.CullaPaesino: return "Il paesino è preso. Scendono nella cisterna.";
                case Steps.Addio: return "Sono a tavola, e nessuno tocca la zuppa. Qualcuno ha una cosa da dire.";
                case Steps.Gilda: return "Sono alla gilda. C’è una sedia vuota, e chi vorrebbe sedersi.";
                case Steps.Alleati: return "Parlano di un altro gruppo, e guardano tutti Fosco.";
                case Steps.Cacciatori: return "Sulla strada c’è qualcuno con un’armatura troppo lucida.";
                case Steps.DopoCacciatori: return "Gli eroi hanno finito. O sono finiti.";
                case Steps.Rivolta: return "Sono davanti a un pozzo chiuso con delle assi, e la gente ha i forconi.";
                case Steps.Incontro: return "Al tavolo accanto c’è qualcuno di strano.";
                default: return "Stanno parlando.";
            }
        }

        /// <summary>
        /// Il luogo in cui si vede quello che succede adesso: dove sono fermi, o la città in cui si legge la lettera. Null se sono per strada: lì si
        /// tocca il gruppo.
        /// </summary>
        public static Region Where(WorldTrip trip)
        {
            var s = trip.S;
            if (s.step == Steps.Lettera && s.rite.route.Count > 0) return trip.Map.Get(s.rite.route[s.rite.route.Count - 1]);
            if (trip.Walking && !trip.Waiting) return null;
            var (x, y, _) = trip.Position();
            var near = trip.Map.Regions.OrderBy(r => Distance(r, x, y)).FirstOrDefault();
            return near != null && Distance(near, x, y) < Close ? near : null;
        }

        /// <summary>Fino a che distanza dal suo centro si è ancora in un luogo, in unità di mappa.</summary>
        private const float Close = 1;

        private static float Distance(Region r, float x, float y) => (float)Math.Sqrt((r.X - x) * (r.X - x) + (r.Y - y) * (r.Y - y));

        private static string Job(PhaseOneState s) => Errands.Of(s) is { } e && e.Title.Length > 0 ? $"«{e.Title}». " : "";
    }
}
