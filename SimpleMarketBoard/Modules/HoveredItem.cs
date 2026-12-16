using System.Threading;

namespace SimpleMarketBoard.Modules;

public sealed class HoveredItem : IDisposable
{
    private CancellationTokenSource? delayCts;
    private bool disposed;

    public uint HoverItemId { get; private set; }

    public HoveredItem()
    {
        Service.GameGui.HoveredItemChanged += OnHoveredItemChanged;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Service.GameGui.HoveredItemChanged -= OnHoveredItemChanged;
        CancelPending();
    }

    public void TriggerSearch(uint itemId, bool useHoverDelay)
    {
        CancelPending();
        if (itemId == 0 || disposed) return;

        if (!useHoverDelay || P.Config.HoverDelayMs <= 0)
        {
            ExecuteSearch(itemId);
            return;
        }

        delayCts = new CancellationTokenSource();
        _ = DelayedSearchAsync(itemId, P.Config.HoverDelayMs, delayCts.Token);
    }

    private void OnHoveredItemChanged(object? sender, ulong thisItemId)
    {
        HoverItemId = (uint)(thisItemId % 1000000);
        CancelPending();

        if (HoverItemId == 0) return;
        if (P.Config.SearchHotkeyEnabled) return;
        if (!P.Config.AllowSearchInBackground && !P.MainWindow.IsOpen) return;

        TriggerSearch(HoverItemId, useHoverDelay: true);
    }

    private async Task DelayedSearchAsync(uint itemId, int delayMs, CancellationToken token)
    {
        try
        {
            await Task.Delay(delayMs, token).ConfigureAwait(false);
            await Service.Framework.RunOnTick(() =>
            {
                if (token.IsCancellationRequested || disposed) return;
                ExecuteSearch(itemId);
            }, cancellationToken: token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static void ExecuteSearch(uint itemId)
    {
        if (P.Config.ShowWindowOnSearch && !P.MainWindow.IsOpen)
        {
            P.MainWindow.IsOpen = true;
            P.MainWindow.UpdateWorld();
        }

        P.PriceChecker.CheckItem(itemId);
    }

    private void CancelPending()
    {
        if (delayCts is null) return;
        delayCts.Cancel();
        delayCts.Dispose();
        delayCts = null;
    }
}
