using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.Followers
{
    /// <summary>Gruppo di avventurieri che parte insieme. Può mescolare seguaci con e senza patti.</summary>
    public sealed class Party
    {
        public const int MaxSize = 4;

        private readonly List<Follower> _members;

        public IReadOnlyList<Follower> Members => _members;

        public Party(IEnumerable<Follower> members)
        {
            _members = (members ?? throw new ArgumentNullException(nameof(members))).ToList();
            if (_members.Count == 0) throw new ArgumentException("Un party non può essere vuoto.", nameof(members));
            if (_members.Count > MaxSize) throw new ArgumentException($"Un party ha al massimo {MaxSize} membri.", nameof(members));
        }

        public int TotalTribute => _members.Sum(m => m.TributePerVictory);
    }
}
