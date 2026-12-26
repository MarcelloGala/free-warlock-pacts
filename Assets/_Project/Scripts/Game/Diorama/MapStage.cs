using System.Collections.Generic;
using FreeWarlockPacts.Core.World;
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Chi si muove o si ferma sulla mappa: dov'è, chi c'è con lui e, se è legato alla patrona, di che colore è il suo filo.</summary>
    public sealed class MapUnit
    {
        public string Id;
        /// <summary>I luoghi della sua strada; sta tra <see cref="Segment"/> e il successivo, a <see cref="Part"/> (0-1) del cammino.</summary>
        public IReadOnlyList<string> Path;
        public int Segment;
        public float Part;
        public bool Walking;
        /// <summary>Il punto di riposo lungo la strada in cui è fermo (vedi <see cref="Halt"/>); null = nessuno.</summary>
        public string Halt;
        /// <summary>I disegni di chi c'è (vedi SpriteLibrary) e la loro tinta, dal primo della fila.</summary>
        public readonly List<(string key, Color tint)> Figures = new List<(string, Color)>();
        /// <summary>Il colore del filo, oltre 1 perché brilla; null = nessun filo.</summary>
        public Color? Thread;
    }

    /// <summary>
    /// La mappa in 3D come la vede <see cref="UI.MapView"/>: da vicino il plastico, da lontano la Tela. Le posizioni sul mondo sono in unità del
    /// plastico (vedi <see cref="MapLand"/>), quelle sullo schermo vanno da 0 a 1 da sinistra e dall'alto.
    /// </summary>
    public interface IMapStage
    {
        /// <summary>La terra è pronta e si può mostrare.</summary>
        bool Ready { get; }
        /// <summary>Non si è potuta costruire: va mostrata la mappa disegnata.</summary>
        bool Failed { get; }
        MapLand Land { get; }
        /// <summary>Quanto si vedono più grandi del vero le case, a questa distanza.</summary>
        float TownGrow { get; }
        RenderTexture Output { get; }
        /// <summary>Dove si vuole guardare e da quanto lontano: ci arriva scivolando.</summary>
        MapLand.Point Center { get; set; }
        float Distance { get; set; }
        /// <summary>La distanza a cui si vede tutto il mondo.</summary>
        float Farthest { get; }
        /// <summary>La distanza di adesso, e quanto si è già nella Tela (0-1).</summary>
        float Now { get; }
        float Web { get; }
        /// <summary>Mostra i colori dei regni.</summary>
        bool Realms { get; set; }
        /// <summary>L'ora, da cui dipende la luce.</summary>
        float Hour { get; set; }
        void Tick(int width, int height, bool high, IReadOnlyCollection<string> known, IReadOnlyCollection<string> owned, IReadOnlyList<MapUnit> units);
        /// <summary>Un punto sullo schermo; z meno di zero = alle spalle di chi guarda.</summary>
        Vector3 Project(float x, float y, float d);
        /// <summary>Dov'è adesso chi guida un gruppo; null se non è sulla mappa.</summary>
        Vector3? WhereIs(string unit);
        /// <summary>Il punto del terreno sotto un punto dello schermo.</summary>
        MapLand.Point? Ground(Vector2 screen);
        /// <summary>Unità del plastico per ogni altezza di schermo, al centro.</summary>
        float ViewHeight { get; }
        /// <summary>Lo stesso, da un'altra distanza.</summary>
        float ViewHeightAt(float distance);
        /// <summary>Va subito dove deve, senza scivolare.</summary>
        void Cut();
    }
}
