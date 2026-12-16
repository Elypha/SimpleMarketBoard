using System.Threading;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Interface.Textures;
using Lumina.Excel.Sheets;
using Miosuke.Messages;
using SimpleMarketBoard.API;
using SimpleMarketBoard.Assets;

namespace SimpleMarketBoard.Modules;

public sealed class PriceChecker : IDisposable
{
    public enum PriceToPrint : uint
    {
        UniversalisAverage = 0,
        SellingLow = 1,
        SoldLow = 2,
    }

    public readonly record struct QueryKey(uint ItemId, string Target, bool HqOnly)
    {
        public bool Equals(QueryKey other) =>
            ItemId == other.ItemId
            && HqOnly == other.HqOnly
            && MarketTargets.Same(Target, other.Target);

        public override int GetHashCode() =>
            HashCode.Combine(ItemId, StringComparer.OrdinalIgnoreCase.GetHashCode(Target), HqOnly);
    }

    public sealed class MarketSnapshot
    {
        public required QueryKey Key { get; init; }
        public required string Name { get; init; }
        public required uint IconId { get; init; }
        public required uint VendorPrice { get; init; }
        public required DateTimeOffset FetchedAt { get; init; }
        public required UniversalisResponse Response { get; init; }
        public required IReadOnlyList<MarketDataListing> Listings { get; init; }
        public required IReadOnlyList<MarketDataEntry> Entries { get; init; }
    }

    public sealed class HistoryEntry
    {
        public required uint ItemId { get; init; }
        public required string Name { get; set; }
        public required QueryKey LastViewedKey { get; set; }
    }

    public sealed class CurrentViewState
    {
        public uint ItemId { get; init; }
        public string Name { get; init; } = "";
        public uint IconId { get; init; }
        public ISharedImmediateTexture? Icon { get; init; }
        public QueryKey? ActiveKey { get; init; }
        public bool IsLoading { get; init; }
        public string ErrorMessage { get; init; } = "";
        public MarketSnapshot? Snapshot { get; init; }
        public bool HasItem => ItemId != 0;
    }

    private readonly Dictionary<QueryKey, MarketSnapshot> cache = [];
    private readonly List<HistoryEntry> history = [];
    private readonly CancellationTokenSource disposeCts = new();
    private readonly Lazy<HashSet<uint>> vendorItems = new(BuildVendorItems);
    private ulong viewGeneration;
    private int activeRequests;

    public CurrentViewState View { get; private set; } = new();
    public IReadOnlyList<HistoryEntry> History => history;
    public bool IsAnyLoading => activeRequests > 0;

    public void Dispose()
    {
        disposeCts.Cancel();
        disposeCts.Dispose();
    }

    // framework thread only
    public void CheckItem(uint itemId, bool forceRefresh = false)
    {
        var target = P.MainWindow.ActiveTarget;
        if (string.IsNullOrEmpty(target))
        {
            if (P.Config.EnableErrorNotification) Notice.Warning("No market target yet.");
            return;
        }

        var itemRow = Data.ItemSheet.GetRowOrDefault(itemId);
        if (itemRow is null)
        {
            if (P.Config.EnableErrorNotification) Notice.Warning($"Item [{itemId}] not found.");
            return;
        }

        var item = itemRow.Value;
        var name = item.Name.ToString();
        if (item.ItemSearchCategory.RowId == 0)
        {
            Notice.Warning($"{name} [{itemId}] is unmarketable.");
            return;
        }

        var key = new QueryKey(itemId, target, P.Config.UniversalisHqOnly);
        if (!forceRefresh && cache.TryGetValue(key, out var cached))
        {
            viewGeneration++;
            ShowSnapshot(cached, moveHistoryToTop: true);
            return;
        }

        viewGeneration++;
        var generation = viewGeneration;
        var vendorPrice = vendorItems.Value.Contains(itemId) ? item.PriceMid : 0u;
        var iconId = item.Icon;

        View = new CurrentViewState
        {
            ItemId = itemId,
            Name = name,
            IconId = iconId,
            Icon = Service.Texture.GetFromGameIcon(new GameIconLookup(iconId)),
            ActiveKey = key,
            IsLoading = true,
            ErrorMessage = "",
            Snapshot = null,
        };

        activeRequests++;
        _ = FetchAsync(key, name, iconId, vendorPrice, generation);
    }

    public void OpenHistory(uint itemId)
    {
        var entry = history.FirstOrDefault(h => h.ItemId == itemId);
        if (entry is null) return;
        if (!cache.TryGetValue(entry.LastViewedKey, out var snapshot)) return;

        viewGeneration++;
        ShowSnapshot(snapshot, moveHistoryToTop: false);
    }

    public void OnQueryConditionChanged()
    {
        if (!View.HasItem) return;

        var target = P.MainWindow.ActiveTarget;
        if (string.IsNullOrEmpty(target)) return;

        var key = new QueryKey(View.ItemId, target, P.Config.UniversalisHqOnly);
        if (View.ActiveKey == key && (View.IsLoading || View.Snapshot is not null)) return;

        CheckItem(View.ItemId, forceRefresh: false);
    }

    public void RefreshCurrent()
    {
        if (!View.HasItem) return;
        CheckItem(View.ItemId, forceRefresh: true);
    }

    public void RemoveItem(uint itemId)
    {
        history.RemoveAll(h => h.ItemId == itemId);
        foreach (var key in cache.Keys.Where(k => k.ItemId == itemId).ToList())
        {
            cache.Remove(key);
        }
    }

    public void ClearHistory()
    {
        history.Clear();
        cache.Clear();
    }

    public void CleanHistory(bool force = false)
    {
        var max = Math.Max(1, P.Config.MaxCacheItems);
        if (history.Count <= max) return;
        if (!force && !P.Config.CleanCacheASAP && P.MainWindow.IsOpen) return;

        var removed = history.GetRange(max, history.Count - max);
        history.RemoveRange(max, history.Count - max);
        foreach (var entry in removed)
        {
            foreach (var key in cache.Keys.Where(k => k.ItemId == entry.ItemId).ToList())
            {
                cache.Remove(key);
            }
        }
    }

    private async Task FetchAsync(QueryKey key, string name, uint iconId, uint vendorPrice, ulong generation)
    {
        UniversalisResponse response;
        try
        {
            response = await P.Universalis.GetDataAsync(key.ItemId, key.Target, key.HqOnly, disposeCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (disposeCts.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            Service.Log.Error(ex, $"[PriceChecker] Fetch failed for {key.ItemId} [{key.Target}]");
            response = new UniversalisResponse
            {
                Status = UniversalisResponseStatus.UnknownError,
                ErrorDetail = ex.Message,
            };
        }

        try
        {
            await Service.Framework.RunOnTick(() =>
            {
                if (disposeCts.IsCancellationRequested) return;
                CompleteFetch(key, name, iconId, vendorPrice, generation, response);
            }, cancellationToken: disposeCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (disposeCts.IsCancellationRequested)
        {
        }
    }

    private void CompleteFetch(
        QueryKey key,
        string name,
        uint iconId,
        uint vendorPrice,
        ulong generation,
        UniversalisResponse response)
    {
        activeRequests = Math.Max(0, activeRequests - 1);
        var isLatest = generation == viewGeneration;

        if (response.Status == UniversalisResponseStatus.Success)
        {
            var snapshot = new MarketSnapshot
            {
                Key = key,
                Name = name,
                IconId = iconId,
                VendorPrice = vendorPrice,
                FetchedAt = DateTimeOffset.UtcNow,
                Response = response,
                Listings = response.Listings.OrderBy(l => l.PricePerUnit).ToList(),
                Entries = response.Entries.OrderByDescending(e => e.Timestamp).ToList(),
            };

            cache[key] = snapshot;
            UpsertHistory(snapshot, moveToTop: isLatest);

            if (isLatest)
            {
                View = BuildSnapshotView(snapshot);
            }

            if (P.Config.EnableChatLog) SendChatMessage(snapshot);
            if (P.Config.EnableToastLog) SendToast(snapshot);
            return;
        }

        var shortError = FormatShortError(response);
        if (P.Config.EnableErrorNotification)
        {
            Notice.Warning($"{shortError} for {name} [{key.ItemId}] [{key.Target}].");
        }

        if (isLatest)
        {
            View = new CurrentViewState
            {
                ItemId = key.ItemId,
                Name = name,
                IconId = iconId,
                Icon = Service.Texture.GetFromGameIcon(new GameIconLookup(iconId)),
                ActiveKey = key,
                IsLoading = false,
                ErrorMessage = shortError,
                Snapshot = null,
            };
        }
    }

    private void ShowSnapshot(MarketSnapshot snapshot, bool moveHistoryToTop)
    {
        if (moveHistoryToTop)
        {
            UpsertHistory(snapshot, moveToTop: true);
        }

        View = BuildSnapshotView(snapshot);
    }

    private static CurrentViewState BuildSnapshotView(MarketSnapshot snapshot) => new()
    {
        ItemId = snapshot.Key.ItemId,
        Name = snapshot.Name,
        IconId = snapshot.IconId,
        Icon = Service.Texture.GetFromGameIcon(new GameIconLookup(snapshot.IconId)),
        ActiveKey = snapshot.Key,
        IsLoading = false,
        ErrorMessage = "",
        Snapshot = snapshot,
    };

    private void UpsertHistory(MarketSnapshot snapshot, bool moveToTop)
    {
        var index = history.FindIndex(h => h.ItemId == snapshot.Key.ItemId);
        if (index >= 0)
        {
            var entry = history[index];
            entry.Name = snapshot.Name;
            entry.LastViewedKey = snapshot.Key;
            if (moveToTop && index != 0)
            {
                history.RemoveAt(index);
                history.Insert(0, entry);
            }
        }
        else
        {
            var entry = new HistoryEntry
            {
                ItemId = snapshot.Key.ItemId,
                Name = snapshot.Name,
                LastViewedKey = snapshot.Key,
            };
            // late reply goes below the current item
            var insertAt = moveToTop || history.Count == 0 ? 0 : 1;
            history.Insert(insertAt, entry);
        }

        CleanHistory();
    }

    private static string FormatShortError(UniversalisResponse response) => response.Status switch
    {
        UniversalisResponseStatus.InvalidRequest => $"Invalid request ({(int?)response.HttpStatus})",
        UniversalisResponseStatus.RateLimited => "Rate limited (429)",
        UniversalisResponseStatus.ServerError => response.HttpStatus is { } code
            ? $"API server error ({(int)code})"
            : "API server error",
        UniversalisResponseStatus.Timeout => "Request timed out",
        UniversalisResponseStatus.NetworkError => "Network error",
        UniversalisResponseStatus.InvalidData => "Invalid data received",
        _ => "Unknown error",
    };

    private static string FormatPrintedPrice(MarketSnapshot snapshot)
    {
        double? price = P.Config.PriceToPrint switch
        {
            PriceToPrint.SellingLow => snapshot.Listings.Count > 0 ? snapshot.Listings[0].PricePerUnit : null,
            PriceToPrint.SoldLow => snapshot.Entries.Count > 0 ? snapshot.Entries.Min(e => e.PricePerUnit) : null,
            _ => snapshot.Response.AveragePrice,
        };
        return price is double value ? $"{value:N0} {(char)SeIconChar.Gil}" : "N/A";
    }

    private static void SendChatMessage(MarketSnapshot snapshot)
    {
        var priceText = FormatPrintedPrice(snapshot);
        Chat.PluginMessage(
            P.Config.ChatLogChannel,
            $"[{NameShort}]",
            [
                new TextPayload($" [{snapshot.Key.Target}]"),
                new UIForegroundPayload(39),
                new ItemPayload(snapshot.Key.ItemId),
                new TextPayload($"{(char)SeIconChar.LinkMarker} {snapshot.Name}"),
                RawPayload.LinkTerminator,
                new TextPayload($": {priceText}"),
                new UIForegroundPayload(0),
            ],
            P.PluginPayload);
    }

    private static void SendToast(MarketSnapshot snapshot)
    {
        var priceText = FormatPrintedPrice(snapshot);
        Toast.Normal(
            $"[{snapshot.Key.Target}] {snapshot.Name}: {priceText}",
            Dalamud.Game.Gui.Toast.ToastPosition.Bottom);
    }

    private static HashSet<uint> BuildVendorItems()
    {
        var set = new HashSet<uint>();
        var sheet = Service.Data.GetSubrowExcelSheet<GilShopItem>();
        if (sheet is null) return set;

        foreach (var row in sheet.Flatten())
        {
            if (row.Item.RowId != 0) set.Add(row.Item.RowId);
        }

        return set;
    }
}
