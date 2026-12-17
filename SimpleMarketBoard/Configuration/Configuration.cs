using Dalamud.Game.ClientState.Keys;
using Dalamud.Game.Text;
using Miosuke.Configuration;
using SimpleMarketBoard.Modules;

namespace SimpleMarketBoard.Configuration;

public enum TargetScope
{
    Region = 0,
    DataCentre = 1,
    World = 2,
}

public class SimpleMarketBoardConfig : IMioConfig
{
    public static readonly SimpleMarketBoardConfig Defaults = new();

    public int Version = 3;

    // search
    public int HoverDelayMs = 0;
    public bool SearchHotkeyEnabled = true;
    public VirtualKey[] SearchHotkey = [VirtualKey.TAB];
    public bool SearchHotkeyLoose = true;
    public bool SearchHotkeyCanHide = true;
    public bool ShowWindowOnSearch = true;
    public bool AllowSearchInBackground = true;

    // data window
    public bool WindowHotkeyEnabled = false;
    public VirtualKey[] WindowHotkey = [VirtualKey.CONTROL, VirtualKey.X];
    public bool WindowHotkeyCanShow = true;
    public bool WindowHotkeyCanHide = true;
    public bool WorldUpdatedScrollHotkeyEnabled = false;
    public VirtualKey[] WorldUpdatedScrollHotkey = [];

    // language
    public string ItemNameLanguage = "";

    // markets
    public TargetScope DefaultTargetScope = TargetScope.Region;
    public string TargetOverride = "";
    public bool OverrideCurrentWorld = false;
    public string OverrideWorld = "";
    public List<string> FavouriteTargets = [];

    // notification
    public PriceChecker.PriceToPrint PriceToPrint = PriceChecker.PriceToPrint.SoldLow;
    public bool EnableChatLog = true;
    public XivChatType ChatLogChannel = XivChatType.Debug;
    public bool EnableToastLog = false;
    public bool EnableErrorNotification = true;

    // data
    public bool TotalIncludeTax = true;
    public bool MarkHigherThanVendor = true;
    public int MaxCacheItems = 30;
    public bool CleanCacheASAP = true;
    public int RequestTimeout = 20;
    public int UniversalisListings = 70;
    public int UniversalisEntries = 70;

    // ui & theme
    public bool EnableTheme = true;
    public string CustomTheme = "";
    public bool EnableRecentHistory = true;
    public bool NumbersAlignRight = true;

    // sizes (absolute logical px, scaled by GlobalScale)
    public float RightPanelWidth = 110f;
    public float TargetComboWidth = 130f;
    public float ButtonSize = 24f;
    public float BodyFontSize = 17f;
    public float TitleFontSize = 20f;

    // split ratios
    public float SellingTableRatio = 0.55f;
    public float WorldUpdatedRatio = 0.40f;

    // density & spacing offsets (logical px, default 0)
    public Vector2 PriceTableCellPaddingOffset = Vector2.Zero;
    public Vector2 WorldUpdatedCellPaddingOffset = Vector2.Zero;
    public float SectionSpacingOffset = 0f;
    public float NumberAlignOffset = 0f;

    // internal
    public bool FilterHq = false;
    public bool UniversalisHqOnly = false;

    public void Normalise()
    {
        if (!Enum.IsDefined(DefaultTargetScope)) DefaultTargetScope = TargetScope.Region;
        if (!Enum.IsDefined(PriceToPrint)) PriceToPrint = PriceChecker.PriceToPrint.SoldLow;

        TargetOverride = (TargetOverride ?? "").Trim();
        OverrideWorld = (OverrideWorld ?? "").Trim();
        ItemNameLanguage = ItemNameLocaliser.NormaliseLanguage(ItemNameLanguage);
        CustomTheme ??= "";
        FavouriteTargets ??= [];
        SearchHotkey ??= [];
        WindowHotkey ??= [];
        WorldUpdatedScrollHotkey ??= [];

        // lower bounds only, just enough to avoid crashes
        HoverDelayMs = Math.Max(0, HoverDelayMs);
        MaxCacheItems = Math.Max(1, MaxCacheItems);
        RequestTimeout = Math.Max(1, RequestTimeout);
        UniversalisListings = Math.Max(0, UniversalisListings);
        UniversalisEntries = Math.Max(0, UniversalisEntries);

        RightPanelWidth = Math.Max(20f, RightPanelWidth);
        TargetComboWidth = Math.Max(30f, TargetComboWidth);
        ButtonSize = Math.Max(12f, ButtonSize);
        BodyFontSize = Math.Max(6f, BodyFontSize);
        TitleFontSize = Math.Max(6f, TitleFontSize);

        SellingTableRatio = Math.Clamp(SellingTableRatio, 0.05f, 0.95f);
        WorldUpdatedRatio = Math.Clamp(WorldUpdatedRatio, 0.05f, 0.95f);
    }
}
