#pragma warning disable CS8618

using System.Text.Json.Serialization;

namespace SimpleMarketBoard.API;

public class MarketDataListing
{
    [JsonPropertyName("lastReviewTime")]
    public long LastReviewTime { get; set; }

    [JsonPropertyName("pricePerUnit")]
    public long PricePerUnit { get; set; }

    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }

    // cross-world listings only
    [JsonPropertyName("worldName")]
    public string WorldName { get; set; }

    [JsonPropertyName("worldID")]
    public ulong WorldID { get; set; }

    [JsonPropertyName("hq")]
    public bool Hq { get; set; }

    [JsonPropertyName("isCrafted")]
    public bool IsCrafted { get; set; }

    [JsonPropertyName("materia")]
    public IList<object> Materia { get; set; } = [];

    [JsonPropertyName("onMannequin")]
    public bool OnMannequin { get; set; }

    [JsonPropertyName("retainerName")]
    public string RetainerName { get; set; }

    [JsonPropertyName("tax")]
    public long Tax { get; set; }
}
