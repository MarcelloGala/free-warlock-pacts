using System.Linq;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class CreditsTests
    {
        [Test]
        public void SrdNoticesAreInTheCredits()
        {
            var notices = Credits.All.Select(c => c.Notice).ToList();
            Assert.Contains(Credits.Srd51Notice, notices);
            Assert.Contains(Credits.Srd52Notice, notices);
            StringAssert.Contains("Creative Commons Attribution 4.0", Credits.Srd51Notice);
            StringAssert.Contains("Wizards of the Coast", Credits.Srd52Notice);
        }
    }
}
