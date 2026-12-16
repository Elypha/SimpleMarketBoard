#pragma warning disable CS8618

using System.Text.Json.Serialization;

namespace SimpleMarketBoard.API;

public class MarketDataEntry
{
    [JsonPropertyName("hq")]
    public bool Hq { get; set; }

    [JsonPropertyName("pricePerUnit")]
    public long PricePerUnit { get; set; }

    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }

    [JsonPropertyName("buyerName")]
    public string BuyerName { get; set; }

    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }

    [JsonPropertyName("worldName")]
    public string WorldName { get; set; }

    [JsonPropertyName("worldID")]
    public ulong WorldID { get; set; }
}
