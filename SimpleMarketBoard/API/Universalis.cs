using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using SimpleMarketBoard.Assets;

namespace SimpleMarketBoard.API;

public sealed class Universalis : IDisposable
{
    private const string Host = "https://universalis.app";
    private readonly HttpClient httpClient;

    public Universalis()
    {
        var version = typeof(Universalis).Assembly.GetName().Version?.ToString() ?? "1.0";
        httpClient = new HttpClient
        {
            // timeout is per request via CTS so we keep one client
            Timeout = Timeout.InfiniteTimeSpan,
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd($"SimpleMarketBoard/{version}");
    }

    public void Dispose()
    {
        httpClient.Dispose();
    }

    public async Task<UniversalisResponse> GetDataAsync(
        uint itemId,
        string target,
        bool hqOnly,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, P.Config.RequestTimeout)));

        try
        {
            var escapedTarget = Uri.EscapeDataString(target);
            var hq = hqOnly ? "&hq=1" : "";
            var url = $"{Host}/api/v2/{escapedTarget}/{itemId}?listings={P.Config.UniversalisListings}&entries={P.Config.UniversalisEntries}{hq}";

            Service.Log.Info($"[Universalis] Fetch: {url}");
            using var response = await httpClient.GetAsync(url, timeoutCts.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                Service.Log.Warning($"[Universalis] HTTP {(int)response.StatusCode} ({response.StatusCode}) for {itemId} [{target}]");
                var status = response.StatusCode switch
                {
                    HttpStatusCode.BadRequest or HttpStatusCode.NotFound => UniversalisResponseStatus.InvalidRequest,
                    HttpStatusCode.TooManyRequests => UniversalisResponseStatus.RateLimited,
                    _ => UniversalisResponseStatus.ServerError,
                };
                return new UniversalisResponse
                {
                    Status = status,
                    HttpStatus = response.StatusCode,
                };
            }

            var data = await response.Content.ReadFromJsonAsync<MarketDataCurrent>(cancellationToken: timeoutCts.Token).ConfigureAwait(false);
            if (data is null)
            {
                Service.Log.Warning($"[Universalis] Empty JSON payload for {itemId} [{target}]");
                return new UniversalisResponse { Status = UniversalisResponseStatus.InvalidData };
            }

            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var worldUpdatedData = new List<(string World, long Hours)>();
            if (data.WorldUploadTimes.Count > 0)
            {
                foreach (var entry in data.WorldUploadTimes.OrderByDescending(w => w.Value))
                {
                    if (!uint.TryParse(entry.Key, out var worldId)) continue;
                    var worldRow = Data.WorldSheet.GetRowOrDefault(worldId);
                    var worldName = worldRow?.Name.ToString() is { Length: > 0 } name ? name : entry.Key;
                    var hours = Math.Max(0, (nowMs - entry.Value) / 1000 / 3600);
                    worldUpdatedData.Add((worldName, hours));
                }
            }
            else
            {
                var hours = Math.Max(0, (nowMs - data.LastUploadTime) / 1000 / 3600);
                worldUpdatedData.Add((target, hours));
            }

            return new UniversalisResponse
            {
                Status = UniversalisResponseStatus.Success,
                ItemId = data.ItemId,
                IsCrossWorld = data.WorldUploadTimes.Count > 0,
                WorldOutOfDate = worldUpdatedData,
                UnitsForSale = data.UnitsForSale,
                AveragePrice = data.AveragePrice,
                AveragePriceNq = data.AveragePriceNq,
                AveragePriceHq = data.AveragePriceHq,
                Velocity = data.Velocity,
                VelocityNq = data.VelocityNq,
                VelocityHq = data.VelocityHq,
                Listings = data.Listings ?? [],
                Entries = data.Entries ?? [],
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Service.Log.Warning($"[Universalis] Request timed out for {itemId} [{target}]");
            return new UniversalisResponse { Status = UniversalisResponseStatus.Timeout };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            Service.Log.Warning($"[Universalis] Parse JSON failed for {itemId} [{target}]: {ex.Message}");
            return new UniversalisResponse
            {
                Status = UniversalisResponseStatus.InvalidData,
                ErrorDetail = ex.Message,
            };
        }
        catch (HttpRequestException ex)
        {
            Service.Log.Warning($"[Universalis] Network error for {itemId} [{target}]: {ex.Message}");
            return new UniversalisResponse
            {
                Status = UniversalisResponseStatus.NetworkError,
                ErrorDetail = ex.Message,
            };
        }
        catch (Exception ex)
        {
            Service.Log.Error(ex, $"[Universalis] Unknown error for {itemId} [{target}]");
            return new UniversalisResponse
            {
                Status = UniversalisResponseStatus.UnknownError,
                ErrorDetail = ex.Message,
            };
        }
    }
}
