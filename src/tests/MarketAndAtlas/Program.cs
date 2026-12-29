using System.Globalization;
using POE2Radar.Core.Game;
using POE2Radar.Overlay;
using POE2Radar.Overlay.Pricing;
using Entry = POE2Radar.Core.Game.Poe2CurrencyExchange.StockEntry;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
static void Check(bool pass, string message)
{
    if (!pass) throw new InvalidOperationException(message);
}

// Steam 27464856, I Want Exalted / I Have Chaos. Unpriced remainder excluded.
var offers = ExchangeGuide.Ladder([
    new Entry(164, 1, 164), new Entry(324, 1, 2592), new Entry(163, 1, 652),
    new Entry(160, 1, 37920), new Entry(157, 1, 15700), new Entry(0, 0, 419371)
], false, 8);
Check(offers.Count == 5 && offers[1].CumStock == 2756, "Cumulative want stock");
Check(ExchangeGuide.Summary(offers, []) == "Best 324:1", "One-sided market");
Check(ExchangeGuide.Fill(offers, 1) == "Spend 1 → get 324", "Chaos to Exalted");
Check(ExchangeGuide.Fill(offers, 9) == "Spend 9 → get 2,756", "Depth across two tiers");
Check(ExchangeGuide.Fill(offers, 0) == "", "Blank quantity");
var expensive = ExchangeGuide.Ladder([new Entry(1, 487, 3)], false, 8);
Check(ExchangeGuide.Rate(expensive[0]) == "1:487", "Small rates retain exact units");
Check(ExchangeGuide.Fill(expensive, 1000) == "Spend 974 → get 2  ·  26 left", "Whole lots");
Check(ExchangeGuide.Fill(expensive, 486).StartsWith("No whole lot"), "Insufficient payment");
Check(ExchangeGuide.Fill(expensive, 2000) == "Spend 1,461 → get 3  ·  539 left", "Stock cap");
foreach (var suffix in new[] { "Ezomyte", "Maraketh", "Karui", "EzomytePvP", "MarakethPvP",
                              "KaruiPvP", "Vampire", "Vampire_Arena", "Unclaimed" })
    Check(Poe2Atlas.Classify("Conquerors_Castle_" + suffix) == "Castle", suffix);
foreach (var code in new[] { "MapStronghold", "MapFortress", "Conquerors_EstateSiege", "ChayulaLeague_Tower" })
    Check(Poe2Atlas.Classify(code) != "Castle", code);
Check(Poe2Atlas.Classify("MapUberBoss_JadeCitadel") == "Citadel", "Jade Isles");

var priceCache = Path.Combine(Path.GetTempPath(), $"poe2radar-pricebook-{Guid.NewGuid():N}.json");
try
{
    File.WriteAllText(priceCache, """
        {
          "Version": 1,
          "League": "Test",
          "FetchedUtc": "2026-01-01T00:00:00Z",
          "ExPerDivine": 230,
          "ExPerChaos": 23,
          "ByArt": {},
          "ByName": {
            "Greater Chaos Orb": { "Name": "Greater Chaos Orb", "Exalted": 5, "Quantity": 10, "Category": "Currency" }
          }
        }
        """);
    var prices = new PriceBook(priceCache);
    Check(prices.TryByName("Chaos Orb ชั้นสูง") is { Exalted: 5, Name: "Greater Chaos Orb" },
        "Thai price-name translation");
    Check(prices.TryByName("Greater Chaos Orb") is { Exalted: 5 }, "English price-name lookup");
    Check(prices.TryByName("Unmapped Thai item") is null, "Unknown price-name lookup");
    Check(prices.Format(0.5) == "0.5 ex", "Exalted display below Chaos threshold");
    Check(prices.Format(10) == "10 ex", "Exalted display below Chaos threshold");
    Check(prices.Format(23) == "1 chaos", "Chaos display at its Exalted threshold");
    Check(prices.Format(115) == "5 chaos", "Chaos display between Exalted and Divine");
    Check(prices.Format(230) == "1 div", "Divine display at its threshold");
}
finally
{
    if (File.Exists(priceCache)) File.Delete(priceCache);
}
Console.WriteLine("Exchange, Atlas, and PriceBook regression checks passed.");
