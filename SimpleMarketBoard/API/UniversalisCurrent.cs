#pragma warning disable CS8618

using System.Text.Json.Serialization;

namespace SimpleMarketBoard.API;

public class MarketDataCurrent
{
    [JsonPropertyName("itemID")]
    public ulong ItemId { get; set; }

    [JsonPropertyName("lastUploadTime")]
    public long LastUploadTime { get; set; }

    [JsonPropertyName("listings")]
    public IList<MarketDataListing> Listings { get; set; } = [];

    [JsonPropertyName("recentHistory")]
    public IList<MarketDataEntry> Entries { get; set; } = [];

    [JsonPropertyName("dcName")]
    public string DcName { get; set; }

    [JsonPropertyName("regularSaleVelocity")]
    public double Velocity { get; set; }

    [JsonPropertyName("nqSaleVelocity")]
    public double VelocityNq { get; set; }

    [JsonPropertyName("hqSaleVelocity")]
    public double VelocityHq { get; set; }

    [JsonPropertyName("averagePrice")]
    public double AveragePrice { get; set; }

    [JsonPropertyName("averagePriceNQ")]
    public double AveragePriceNq { get; set; }

    [JsonPropertyName("averagePriceHQ")]
    public double AveragePriceHq { get; set; }

    [JsonPropertyName("stackSizeHistogram")]
    public Dictionary<string, long> StackSizeHistogram { get; set; } = [];

    [JsonPropertyName("stackSizeHistogramNQ")]
    public Dictionary<string, long> StackSizeHistogramNq { get; set; } = [];

    [JsonPropertyName("stackSizeHistogramHQ")]
    public Dictionary<string, long> StackSizeHistogramHq { get; set; } = [];

    [JsonPropertyName("worldName")]
    public string WorldName { get; set; }

    // cross-world queries only
    [JsonPropertyName("worldUploadTimes")]
    public Dictionary<string, long> WorldUploadTimes { get; set; } = [];

    [JsonPropertyName("unitsForSale")]
    public long UnitsForSale { get; set; }
}
