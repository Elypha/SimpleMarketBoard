using System.Net;
using System.Text.Json.Serialization;

namespace SimpleMarketBoard.API;

public enum UniversalisResponseStatus
{
    Success = 0,
    InvalidRequest = 1,
    RateLimited = 2,
    ServerError = 3,
    Timeout = 4,
    NetworkError = 5,
    InvalidData = 6,
    UnknownError = 99,
}

public class UniversalisResponse
{
    public UniversalisResponseStatus Status { get; set; }
    public HttpStatusCode? HttpStatus { get; set; }
    public string ErrorDetail { get; set; } = "";

    [JsonPropertyName("itemID")]
    public ulong ItemId { get; set; }

    public bool IsCrossWorld { get; set; }
    public List<(string World, long Hours)> WorldOutOfDate { get; set; } = [];

    [JsonPropertyName("unitsForSale")]
    public long UnitsForSale { get; set; }

    [JsonPropertyName("averagePrice")]
    public double AveragePrice { get; set; }

    [JsonPropertyName("averagePriceNQ")]
    public double AveragePriceNq { get; set; }

    [JsonPropertyName("averagePriceHQ")]
    public double AveragePriceHq { get; set; }

    [JsonPropertyName("velocity")]
    public double Velocity { get; set; }

    [JsonPropertyName("velocityNQ")]
    public double VelocityNq { get; set; }

    [JsonPropertyName("velocityHQ")]
    public double VelocityHq { get; set; }

    [JsonPropertyName("listings")]
    public IList<MarketDataListing> Listings { get; set; } = [];

    [JsonPropertyName("entries")]
    public IList<MarketDataEntry> Entries { get; set; } = [];
}
