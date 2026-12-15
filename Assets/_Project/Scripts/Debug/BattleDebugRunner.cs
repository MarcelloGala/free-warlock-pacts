using System.Linq;
using System.Text;
using FreeWarlockPacts.Core.Followers;
using FreeWarlockPacts.Core.Run;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Data;
using UnityEngine;

namespace FreeWarlockPacts.DebugTools
{
    /// <summary>
    /// Mettilo su un GameObject vuoto e premi Play: simula una run intera e la stampa in Console.
    /// Puoi anche lanciarlo dal menu contestuale del componente senza entrare in Play.
    /// </summary>
    public sealed class BattleDebugRunner : MonoBehaviour
    {
        [SerializeField] private int seed = 12345;
        [SerializeField, Range(1, 4)] private int partySize = 3;
        [SerializeField] private bool randomizeSeed;

        [Tooltip("Archetipi opzionali. Se vuoto usa quelli di default.")]
        [SerializeField] private FollowerArchetypeDefinition[] archetypes = new FollowerArchetypeDefinition[0];

        [Tooltip("Patti concessi a ogni membro del party, in ordine.")]
        [SerializeField] private PactDefinition[] pactsForEveryone = new PactDefinition[0];

        [SerializeField] private bool logEveryAttack;

        private void Start() => RunSimulation();

        [ContextMenu("Simula una run")]
        public void RunSimulation()
        {
            var actualSeed = randomizeSeed ? Random.Range(int.MinValue, int.MaxValue) : seed;
            var random = new SeededRandom(actualSeed);

            var archetypeList = archetypes.Where(a => a != null).Select(a => a.ToCore()).ToList();
            var generator = new FollowerGenerator(random, archetypeList.Count > 0 ? archetypeList : null);
            var party = generator.GenerateParty(partySize);

            foreach (var member in party.Members)
            foreach (var pact in pactsForEveryone.Where(p => p != null))
                member.GrantPact(pact.ToCore());

            var run = new RunState(party, random);
            run.PlayUntilDefeat();

            var sb = new StringBuilder();
            sb.AppendLine($"[Free Warlock Pacts] Run con seed {actualSeed}");
            foreach (var m in party.Members)
                sb.AppendLine($"  {m}  patti: {string.Join(", ", m.Pacts.Select(p => p.Name))}");
            sb.AppendLine($"Profondità raggiunta: {run.Depth}  |  Fede raccolta: {run.Faith}");
            Debug.Log(sb.ToString());

            if (!logEveryAttack) return;
            for (var i = 0; i < run.History.Count; i++)
                Debug.Log($"Scontro {i + 1}:\n{string.Join("\n", run.History[i].Log)}");
        }
    }
}
