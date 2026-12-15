using FreeWarlockPacts.Core.Followers;
using UnityEngine;

namespace FreeWarlockPacts.Data
{
    /// <summary>Asset di un archetipo di avventuriero (Guerriero, Ladro, ...).</summary>
    [CreateAssetMenu(menuName = "Free Warlock Pacts/Archetipo", fileName = "NuovoArchetipo")]
    public sealed class FollowerArchetypeDefinition : ScriptableObject
    {
        public string archetypeName = "Avventuriero";
        [Min(1)] public int maxHp = 30;
        [Min(0)] public int attack = 6;
        [Min(0)] public int defense = 3;
        [Min(0)] public int speed = 5;

        public FollowerGenerator.Archetype ToCore() =>
            new FollowerGenerator.Archetype(archetypeName, new Stats(maxHp, attack, defense, speed));
    }
}
