using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Scritto da tools/luoghi/esporta.js a partire da piante.js: non si tocca a mano.</summary>
    public static partial class CityMap
    {
        private static readonly Dictionary<string, Plan> Plans = new Dictionary<string, Plan>
        {
            ["lanvento"] = new Plan("umani", new Spot(-18, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["gilda"] = new Spot(-13.7f, -6.5f),
                ["biblioteca"] = new Spot(-7.95f, -6.5f),
                ["tempio"] = new Spot(0.9f, -6.45f),
                ["armaiolo"] = new Spot(8.95f, -6.35f),
                ["bisca"] = new Spot(17.3f, -6.6f),
                ["cortile"] = new Spot(-17.1f, -0.35f),
                ["teatro"] = new Spot(-8, -0.2f),
                ["terme"] = new Spot(-2.1f, 0),
                ["mercato"] = new Spot(15.8f, -1),
                ["giardino"] = new Spot(-12.9f, 6.75f),
                ["osteria"] = new Spot(-1.3f, 7.45f),
                ["speziale"] = new Spot(14.55f, 7.2f)
            }),
            ["altamura"] = new Plan("umani", new Spot(-19.9f, 2.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["teatro"] = new Spot(-16.8f, -6.45f),
                ["bisca"] = new Spot(-10.25f, -6.45f),
                ["tempio"] = new Spot(-1.8f, -6.4f),
                ["biblioteca"] = new Spot(8.6f, -6.55f),
                ["terme"] = new Spot(15, -6.45f),
                ["cortile"] = new Spot(-17.1f, -0.15f),
                ["speziale"] = new Spot(-9.75f, 0.6f),
                ["gilda"] = new Spot(0.35f, 0.1f),
                ["osteria"] = new Spot(12.6f, 0.75f),
                ["giardino"] = new Spot(-13.95f, 6.75f),
                ["armaiolo"] = new Spot(-3.7f, 7.35f),
                ["mercato"] = new Spot(15.5f, 5.9f)
            }),
            ["porto"] = new Plan("umani", new Spot(-16.3f, 8.6f), -20.4f, 16.6f, new Dictionary<string, Spot>
            {
                ["gilda"] = new Spot(-14.15f, -6.4f),
                ["tempio"] = new Spot(-6.3f, -6.35f),
                ["speziale"] = new Spot(3.5f, -6.55f),
                ["biblioteca"] = new Spot(11.5f, -6.45f),
                ["teatro"] = new Spot(-10.85f, -0.05f),
                ["bisca"] = new Spot(-4.35f, 0.2f),
                ["terme"] = new Spot(1.3f, -0.4f),
                ["osteria"] = new Spot(11.85f, -0.6f),
                ["cortile"] = new Spot(-17.35f, 6.4f),
                ["armaiolo"] = new Spot(-10.85f, 7.35f),
                ["mercato"] = new Spot(0.55f, 5.45f),
                ["giardino"] = new Spot(9.95f, 6.75f)
            }),
            ["porto_valvento"] = new Plan("umani", new Spot(-9.1f, 8.6f), -16.6f, 20.4f, new Dictionary<string, Spot>
            {
                ["gilda"] = new Spot(-11.45f, -6.5f),
                ["tempio"] = new Spot(-3.75f, -6.5f),
                ["terme"] = new Spot(4.8f, -6.55f),
                ["teatro"] = new Spot(15.45f, -6.55f),
                ["osteria"] = new Spot(-12.75f, 0.85f),
                ["biblioteca"] = new Spot(-3.35f, 0.7f),
                ["speziale"] = new Spot(10.85f, 0.2f),
                ["bisca"] = new Spot(16.6f, 0.7f),
                ["armaiolo"] = new Spot(-14.5f, 7.45f),
                ["cortile"] = new Spot(-4.8f, 6.15f),
                ["mercato"] = new Spot(4.35f, 5.95f),
                ["giardino"] = new Spot(13.8f, 6.45f)
            }),
            ["barrak"] = new Plan("nani", new Spot(-12.4f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["biblioteca"] = new Spot(-16.75f, -6.6f),
                ["tempio"] = new Spot(-7.75f, -6.45f),
                ["terme"] = new Spot(0.45f, -6.55f),
                ["teatro"] = new Spot(10.4f, -6.45f),
                ["bisca"] = new Spot(17.45f, -6.5f),
                ["gilda"] = new Spot(-11.3f, 0.35f),
                ["cortile"] = new Spot(-5, 0.55f),
                ["giardino"] = new Spot(10.25f, 0.4f),
                ["armaiolo"] = new Spot(-17.65f, 7.35f),
                ["osteria"] = new Spot(-6, 7.5f),
                ["mercato"] = new Spot(7.8f, 5.8f),
                ["speziale"] = new Spot(18.2f, 7.5f)
            }),
            ["gromrak"] = new Plan("nani", new Spot(5.3f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["tempio"] = new Spot(-16.3f, -6.35f),
                ["bisca"] = new Spot(-8, -6.4f),
                ["gilda"] = new Spot(1.1f, -6.35f),
                ["terme"] = new Spot(6.7f, -6.35f),
                ["teatro"] = new Spot(16.95f, -6.55f),
                ["speziale"] = new Spot(-17.95f, 0.45f),
                ["biblioteca"] = new Spot(-10.05f, -0.15f),
                ["armaiolo"] = new Spot(7.3f, 0.9f),
                ["cortile"] = new Spot(16.85f, 0.4f),
                ["giardino"] = new Spot(-16.45f, 6.55f),
                ["mercato"] = new Spot(-4.1f, 6),
                ["osteria"] = new Spot(12.2f, 7.35f)
            }),
            ["valcorna"] = new Plan("nani", new Spot(19.9f, 1.5f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["terme"] = new Spot(-18.85f, -6.5f),
                ["tempio"] = new Spot(-7.85f, -6.45f),
                ["bisca"] = new Spot(0.55f, -6.35f),
                ["osteria"] = new Spot(9.1f, -6.55f),
                ["speziale"] = new Spot(18.15f, -6.4f),
                ["mercato"] = new Spot(-15.5f, -1.55f),
                ["teatro"] = new Spot(0.75f, -0.4f),
                ["gilda"] = new Spot(10.2f, 0.4f),
                ["biblioteca"] = new Spot(16.3f, 0.85f),
                ["cortile"] = new Spot(-14.95f, 6.6f),
                ["armaiolo"] = new Spot(-1.15f, 6.9f),
                ["giardino"] = new Spot(13.6f, 6.55f)
            }),
            ["morezar"] = new Plan("tiefling", new Spot(17.3f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["tempio"] = new Spot(-16.25f, -6.4f),
                ["biblioteca"] = new Spot(-6.25f, -6.4f),
                ["terme"] = new Spot(-0.3f, -6.5f),
                ["gilda"] = new Spot(11.1f, -6.35f),
                ["teatro"] = new Spot(17.05f, -6.55f),
                ["bisca"] = new Spot(-18.1f, 0.15f),
                ["mercato"] = new Spot(-8.5f, -1.35f),
                ["armaiolo"] = new Spot(0, 0.5f),
                ["cortile"] = new Spot(10.35f, -0.1f),
                ["osteria"] = new Spot(-16, 7.45f),
                ["giardino"] = new Spot(0.7f, 6.65f),
                ["speziale"] = new Spot(10.95f, 7.15f)
            }),
            ["neroth"] = new Plan("tiefling", new Spot(-19.9f, 2.8f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["biblioteca"] = new Spot(-16.9f, -6.45f),
                ["tempio"] = new Spot(-8.05f, -6.3f),
                ["gilda"] = new Spot(3.15f, -6.45f),
                ["speziale"] = new Spot(10.05f, -6.4f),
                ["armaiolo"] = new Spot(15.25f, -6.35f),
                ["teatro"] = new Spot(-16.35f, -0.35f),
                ["bisca"] = new Spot(-9.75f, 0.15f),
                ["giardino"] = new Spot(-2.15f, -0.65f),
                ["terme"] = new Spot(14.7f, -0.1f),
                ["osteria"] = new Spot(-14.7f, 7.45f),
                ["mercato"] = new Spot(-2.55f, 5.2f),
                ["cortile"] = new Spot(16.35f, 5.95f)
            }),
            ["maloth"] = new Plan("tiefling", new Spot(19.9f, 2), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["terme"] = new Spot(-18.85f, -6.55f),
                ["armaiolo"] = new Spot(-10.7f, -6.35f),
                ["tempio"] = new Spot(-0.1f, -6.45f),
                ["gilda"] = new Spot(11.2f, -6.55f),
                ["biblioteca"] = new Spot(17.05f, -6.6f),
                ["cortile"] = new Spot(-9.8f, 0.25f),
                ["giardino"] = new Spot(-1.75f, -0.5f),
                ["bisca"] = new Spot(8.65f, -0.6f),
                ["teatro"] = new Spot(17.05f, -0.4f),
                ["osteria"] = new Spot(-6.45f, 7.05f),
                ["speziale"] = new Spot(3, 7.05f),
                ["mercato"] = new Spot(13.3f, 5.25f)
            }),
            ["malakos"] = new Plan("tiefling", new Spot(10.5f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["terme"] = new Spot(-19.15f, -6.45f),
                ["biblioteca"] = new Spot(-9.2f, -6.5f),
                ["tempio"] = new Spot(-0.35f, -6.4f),
                ["gilda"] = new Spot(11.05f, -6.45f),
                ["armaiolo"] = new Spot(15.15f, -6.6f),
                ["mercato"] = new Spot(-15.9f, -1.45f),
                ["giardino"] = new Spot(-6.3f, -0.55f),
                ["teatro"] = new Spot(4.85f, -0.65f),
                ["speziale"] = new Spot(12, 0.1f),
                ["bisca"] = new Spot(-11.75f, 7.6f),
                ["osteria"] = new Spot(2.1f, 7.2f),
                ["cortile"] = new Spot(12.25f, 6.75f)
            }),
            ["portosalso"] = new Plan("tiefling", new Spot(13.7f, 8.6f), -20.4f, 16.6f, new Dictionary<string, Spot>
            {
                ["tempio"] = new Spot(-15.25f, -6.5f),
                ["gilda"] = new Spot(-3.75f, -6.45f),
                ["armaiolo"] = new Spot(0.15f, -6.5f),
                ["biblioteca"] = new Spot(12.4f, -6.4f),
                ["bisca"] = new Spot(-18.6f, 0.65f),
                ["terme"] = new Spot(-13.05f, -0.35f),
                ["teatro"] = new Spot(-3.1f, -0.25f),
                ["mercato"] = new Spot(5.9f, -2.6f),
                ["osteria"] = new Spot(-16, 7.5f),
                ["giardino"] = new Spot(-6.4f, 6.7f),
                ["speziale"] = new Spot(5.3f, 7.1f),
                ["cortile"] = new Spot(13.5f, 6.75f)
            }),
            ["rhessk"] = new Plan("dragonidi", new Spot(-16.3f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["teatro"] = new Spot(-16.95f, -6.4f),
                ["bisca"] = new Spot(-9.85f, -6.3f),
                ["biblioteca"] = new Spot(-2.2f, -6.3f),
                ["tempio"] = new Spot(7.25f, -6.45f),
                ["gilda"] = new Spot(19.2f, -6.5f),
                ["speziale"] = new Spot(-17.2f, 0.25f),
                ["osteria"] = new Spot(-8.4f, 0.45f),
                ["terme"] = new Spot(5.05f, -0.05f),
                ["cortile"] = new Spot(15.7f, -0.4f),
                ["armaiolo"] = new Spot(-15, 7.1f),
                ["mercato"] = new Spot(3.65f, 5.8f),
                ["giardino"] = new Spot(13.55f, 6.9f)
            }),
            ["fizlina"] = new Plan("gnomi", new Spot(15.4f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["tempio"] = new Spot(-16.1f, -6.5f),
                ["biblioteca"] = new Spot(-5.9f, -6.45f),
                ["bisca"] = new Spot(1.15f, -6.45f),
                ["speziale"] = new Spot(10, -6.35f),
                ["teatro"] = new Spot(16.9f, -6.3f),
                ["terme"] = new Spot(-19.2f, 0.5f),
                ["osteria"] = new Spot(-8.75f, -0.35f),
                ["gilda"] = new Spot(2.1f, 0.9f),
                ["cortile"] = new Spot(16.85f, 0.6f),
                ["mercato"] = new Spot(-14.7f, 5.95f),
                ["giardino"] = new Spot(-4.95f, 6.4f),
                ["armaiolo"] = new Spot(15.05f, 6.95f)
            }),
            ["ficodolce"] = new Plan("halfling", new Spot(13.3f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["tempio"] = new Spot(-16.25f, -6.45f),
                ["speziale"] = new Spot(-6.6f, -6.35f),
                ["terme"] = new Spot(-0.2f, -6.55f),
                ["gilda"] = new Spot(11.65f, -6.3f),
                ["bisca"] = new Spot(16.75f, -6.55f),
                ["biblioteca"] = new Spot(-7.2f, 0.9f),
                ["teatro"] = new Spot(1.95f, 0.9f),
                ["giardino"] = new Spot(12.85f, -0.05f),
                ["cortile"] = new Spot(-15.9f, 6.8f),
                ["osteria"] = new Spot(-7.6f, 7.5f),
                ["mercato"] = new Spot(6.6f, 5.9f),
                ["armaiolo"] = new Spot(15.1f, 7.25f)
            }),
            ["zuggul"] = new Plan("orchi", new Spot(13.9f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["biblioteca"] = new Spot(-17.1f, -6.6f),
                ["osteria"] = new Spot(-8.45f, -6.45f),
                ["tempio"] = new Spot(1.75f, -6.4f),
                ["gilda"] = new Spot(13.1f, -6.5f),
                ["bisca"] = new Spot(17.3f, -6.6f),
                ["teatro"] = new Spot(-16.8f, 0.4f),
                ["cortile"] = new Spot(-2.5f, 0.5f),
                ["terme"] = new Spot(3.45f, -0.3f),
                ["giardino"] = new Spot(13.65f, -0.65f),
                ["mercato"] = new Spot(-10.95f, 6),
                ["armaiolo"] = new Spot(0.45f, 7.05f),
                ["speziale"] = new Spot(9.45f, 7.25f)
            }),
            ["gorthar"] = new Plan("orchi", new Spot(-19.9f, 2.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["speziale"] = new Spot(-17.25f, -6.3f),
                ["osteria"] = new Spot(-9.55f, -6.55f),
                ["gilda"] = new Spot(1.55f, -6.35f),
                ["tempio"] = new Spot(9.05f, -6.5f),
                ["bisca"] = new Spot(17.5f, -6.5f),
                ["teatro"] = new Spot(-16.45f, 0),
                ["armaiolo"] = new Spot(-2.35f, -0.2f),
                ["biblioteca"] = new Spot(7.5f, -0.4f),
                ["terme"] = new Spot(14.15f, 0.05f),
                ["cortile"] = new Spot(-15.45f, 6.15f),
                ["giardino"] = new Spot(-1.2f, 6.25f),
                ["mercato"] = new Spot(14.95f, 5.25f)
            }),
            ["porto_grashrok"] = new Plan("orchi", new Spot(5.8f, 8.6f), -16.6f, 20.4f, new Dictionary<string, Spot>
            {
                ["tempio"] = new Spot(-12.45f, -6.3f),
                ["gilda"] = new Spot(0.55f, -6.45f),
                ["bisca"] = new Spot(6.55f, -6.45f),
                ["biblioteca"] = new Spot(16.75f, -6.35f),
                ["speziale"] = new Spot(-14.1f, 0.45f),
                ["teatro"] = new Spot(-7.15f, -0.25f),
                ["terme"] = new Spot(-1.15f, -0.3f),
                ["osteria"] = new Spot(9.35f, 0.8f),
                ["mercato"] = new Spot(-11.65f, 5.9f),
                ["giardino"] = new Spot(-2.35f, 6.7f),
                ["armaiolo"] = new Spot(7.1f, 7.55f),
                ["cortile"] = new Spot(17.05f, 6.45f)
            }),
            ["erionde"] = new Plan("elfi", new Spot(10.1f, 8.6f), -20.4f, 20.4f, new Dictionary<string, Spot>
            {
                ["osteria"] = new Spot(-15.6f, -6.55f),
                ["armaiolo"] = new Spot(-5.1f, -6.5f),
                ["speziale"] = new Spot(7.2f, -6.4f),
                ["tempio"] = new Spot(15.15f, -6.45f),
                ["gilda"] = new Spot(-15.2f, 0.85f),
                ["biblioteca"] = new Spot(-9.45f, 0.45f),
                ["terme"] = new Spot(-3.55f, 0.35f),
                ["teatro"] = new Spot(14.45f, 0.6f),
                ["giardino"] = new Spot(-16.75f, 6.9f),
                ["mercato"] = new Spot(-4.1f, 5.65f),
                ["cortile"] = new Spot(8.95f, 6.85f),
                ["bisca"] = new Spot(16, 7.6f)
            })
        };
    }
}
