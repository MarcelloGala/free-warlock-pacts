using System.Collections.Generic;
using FreeWarlockPacts.Core.Events;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class JsonTests
    {
        [Test]
        public void SerializesNestedValuesAndEscapes()
        {
            var json = Json.Serialize(new Dictionary<string, object>
            {
                ["nome"] = "Odile \"la Brasca\"",
                ["livello"] = 5,
                ["tratti"] = new List<string> { "vanitoso", "vendicativo" },
                ["legame"] = new Dictionary<string, object> { ["devozione"] = 6 }
            });
            Assert.AreEqual("{\"nome\":\"Odile \\\"la Brasca\\\"\",\"livello\":5,\"tratti\":[\"vanitoso\",\"vendicativo\"],\"legame\":{\"devozione\":6}}", json);
        }

        [Test]
        public void ExtractsOllamaResponse()
        {
            var body = "{\"model\":\"x\",\"response\":\"Mio Signore,\\nascoltami.\",\"done\":true}";
            Assert.AreEqual("Mio Signore,\nascoltami.", Json.ExtractString(body, "response"));
        }
    }
}
