using System;
using FreeWarlockPacts.Core.Followers;
using UnityEngine;

namespace FreeWarlockPacts.Data
{
    /// <summary>Versione serializzabile da Inspector di <see cref="StatModifier"/>.</summary>
    [Serializable]
    public struct StatModifierData
    {
        public StatType stat;
        public int flat;
        [Tooltip("0.2 = +20%, -0.1 = -10%")]
        public float percent;

        public StatModifier ToCore() => new StatModifier(stat, flat, percent);
    }
}
