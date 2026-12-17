using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;

namespace SimpleMarketBoard.Modules;

public sealed class ItemNameLocaliser : IDisposable
{
    private const string Prefix = "BilingualTooltips.";
    private const string Sheet = "Item";
    private const string Field = "Name";

    public static readonly (string Code, string Label)[] SupportedLanguages =
    [
        ("", "Off"),
        ("ja", "Japanese"),
        ("en", "English"),
        ("de", "German"),
        ("fr", "French"),
        ("zh-Hans", "Chinese (Simplified)"),
        ("zh-Hant", "Chinese (Traditional)"),
        ("ko", "Korean"),
    ];

    private readonly string consumer;
    private readonly ICallGateSubscriber<object?> initialized;
    private readonly ICallGateSubscriber<object?> disposed;
    private readonly ICallGateSubscriber<string[], string[], object?> gameTextChanged;
    private readonly ICallGateSubscriber<string, string, string[], object?> requestGameText;
    private readonly ICallGateSubscriber<string, object?> releaseGameText;
    private readonly ICallGateSubscriber<string, string, string, string> getGameTextState;
    private readonly ICallGateSubscriber<string, uint, string, string, string?> getGameText;

    private readonly Dictionary<uint, string?> cache = [];
    private string language = "";
    private string state = "";
    private bool hasRequested;

    public bool IsEnabled => !string.IsNullOrEmpty(language);
    public bool IsReady => string.Equals(state, "Ready", StringComparison.Ordinal);

    public string StatusText => state switch
    {
        "" => "BilingualTooltips is not loaded",
        "Ready" => "Ready",
        "Loading" => "Loading...",
        "Unavailable" => "Unavailable - install or update the resource package in BilingualTooltips",
        _ => state,
    };

    public ItemNameLocaliser(IDalamudPluginInterface pluginInterface, string initialLanguage)
    {
        consumer = pluginInterface.InternalName;

        // exact generic types so dalamud skips json conversion
        initialized = pluginInterface.GetIpcSubscriber<object?>(Prefix + "Initialized");
        disposed = pluginInterface.GetIpcSubscriber<object?>(Prefix + "Disposed");
        gameTextChanged = pluginInterface.GetIpcSubscriber<string[], string[], object?>(Prefix + "GameTextChanged");
        requestGameText = pluginInterface.GetIpcSubscriber<string, string, string[], object?>(Prefix + "RequestGameText");
        releaseGameText = pluginInterface.GetIpcSubscriber<string, object?>(Prefix + "ReleaseGameText");
        getGameTextState = pluginInterface.GetIpcSubscriber<string, string, string, string>(Prefix + "GetGameTextState");
        getGameText = pluginInterface.GetIpcSubscriber<string, uint, string, string, string?>(Prefix + "GetGameText");

        initialized.Subscribe(OnInitialized);
        disposed.Subscribe(OnDisposed);
        gameTextChanged.Subscribe(OnGameTextChanged);

        language = NormaliseLanguage(initialLanguage);
        if (IsEnabled)
        {
            Service.Framework.RunOnTick(Connect);
        }
    }

    public void Dispose()
    {
        initialized.Unsubscribe(OnInitialized);
        disposed.Unsubscribe(OnDisposed);
        gameTextChanged.Unsubscribe(OnGameTextChanged);
        Release();
        cache.Clear();
    }

    public static string NormaliseLanguage(string? code)
    {
        var trimmed = code?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return "";

        foreach (var (supported, _) in SupportedLanguages)
        {
            if (supported.Length > 0 && string.Equals(supported, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return supported;
            }
        }

        return "";
    }

    public static string DisplayName(string? code)
    {
        var normalised = NormaliseLanguage(code);
        foreach (var (supported, label) in SupportedLanguages)
        {
            if (string.Equals(supported, normalised, StringComparison.Ordinal))
            {
                return label;
            }
        }

        return "Off";
    }

    public void SetLanguage(string newLanguage)
    {
        var normalised = NormaliseLanguage(newLanguage);
        if (string.Equals(language, normalised, StringComparison.Ordinal)) return;

        language = normalised;
        cache.Clear();
        state = "";

        if (!IsEnabled)
        {
            Release();
            return;
        }

        Connect();
    }

    public bool TryGet(uint itemId, string fallback, out string display, out string? original)
    {
        if (itemId == 0 || !IsEnabled || !IsReady)
        {
            display = fallback;
            original = null;
            return false;
        }

        if (!cache.TryGetValue(itemId, out var localised))
        {
            try
            {
                var raw = getGameText.InvokeFunc(Sheet, itemId, Field, language);
                localised = string.IsNullOrEmpty(raw) ? null : raw;
                cache[itemId] = localised;
            }
            catch (IpcError)
            {
                state = "";
                cache.Clear();
                localised = null;
            }
        }

        if (localised is null || string.Equals(localised, fallback, StringComparison.Ordinal))
        {
            display = fallback;
            original = null;
            return false;
        }

        display = localised;
        original = fallback;
        return true;
    }

    private void Connect()
    {
        if (!IsEnabled) return;

        try
        {
            requestGameText.InvokeAction(consumer, Sheet, [language]);
            hasRequested = true;
            RefreshState();
        }
        catch (IpcError)
        {
            state = "";
            cache.Clear();
        }
    }

    private void Release()
    {
        if (!hasRequested) return;
        hasRequested = false;

        try
        {
            releaseGameText.InvokeAction(consumer);
        }
        catch (IpcError)
        {
        }
    }

    private void RefreshState()
    {
        state = getGameTextState.InvokeFunc(Sheet, Field, language) ?? "";
        if (!IsReady)
        {
            cache.Clear();
        }
    }

    // don't throw out of ipc handlers, it cuts off subscribers after us
    private void OnInitialized()
    {
        if (!IsEnabled) return;

        try
        {
            Connect();
        }
        catch (Exception ex)
        {
            Service.Log.Warning(ex, "[ItemNameLocaliser] Failed to reconnect to BilingualTooltips");
        }
    }

    private void OnDisposed()
    {
        hasRequested = false;
        state = "";
        cache.Clear();
    }

    private void OnGameTextChanged(string[] sheets, string[] languages)
    {
        if (!IsEnabled || sheets is null || languages is null) return;
        if (!Array.Exists(sheets, s => string.Equals(s, Sheet, StringComparison.Ordinal))) return;
        if (!Array.Exists(languages, l => string.Equals(l, language, StringComparison.Ordinal))) return;

        try
        {
            cache.Clear();
            RefreshState();
        }
        catch (IpcError)
        {
            state = "";
            cache.Clear();
        }
        catch (Exception ex)
        {
            Service.Log.Warning(ex, "[ItemNameLocaliser] Failed to refresh state after update");
        }
    }
}
