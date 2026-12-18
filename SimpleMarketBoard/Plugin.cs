#pragma warning disable CS8618

using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Game.Command;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Interface.Style;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using Miosuke.Configuration;
using Miosuke.Messages;
using Miosuke.UiHelper;
using Miosuke.UserActions;
using SimpleMarketBoard.API;
using SimpleMarketBoard.Assets;
using SimpleMarketBoard.Configuration;
using SimpleMarketBoard.Modules;
using SimpleMarketBoard.Windows;

namespace SimpleMarketBoard;

public sealed class SimpleMarketBoardPlugin : IDalamudPlugin
{
    public static string Name => "SimpleMarketBoard";
    public static string NameShort => "SMB";
    private const string CommandMain = "/smb";
    private const string CommandMainAlt = "/mb";

    internal static SimpleMarketBoardPlugin P;
    internal SimpleMarketBoardConfig Config;
    public DalamudLinkPayload? PluginPayload;
    public StyleModel PluginTheme { get; set; }
    public Data.UiFonts Fonts { get; }

    public HoveredItem HoveredItem { get; }
    public ItemNameLocaliser ItemNameLocaliser { get; }
    public PriceChecker PriceChecker { get; }
    public Universalis Universalis { get; }
    public PluginChangelog Changelog { get; }

    public ConfigWindow ConfigWindow { get; }
    public HelpWindow HelpWindow { get; }
    public MainWindow MainWindow { get; }
    public WindowSystem WindowSystem = new("SimpleMarketBoard");

    private readonly Shortcut windowShortcut = new();
    private readonly Shortcut worldUpdatedScrollShortcut = new();
    private bool searchHotkeyDown;
    private bool searchHotkeySuppressing;

    public bool IsInGame => Service.ClientState.IsLoggedIn && Service.PlayerState.IsLoaded;

    public SimpleMarketBoardPlugin(IDalamudPluginInterface pluginInterface)
    {
        Service.Init(pluginInterface);
        PluginPayload = Service.Chat.AddChatLinkHandler(1, OnPluginPayload);
        MiosukeHelper.Init(
            pluginInterface,
            this,
            $"[{NameShort}] ",
            PluginPayload);

        P = this;
        MigrateConfig(MioConfig.MainConfigFile);
        Config = MioConfig.Init<SimpleMarketBoardConfig>();
        Config.FavouriteTargets = MarketTargets.NormaliseFavourites(Config.FavouriteTargets);

        LoadTheme();
        Fonts = new Data.UiFonts(Config.BodyFontSize, Config.TitleFontSize, !string.IsNullOrEmpty(Config.ItemNameLanguage));

        var helpMessage = "main command entry:\n"
            + "└ /smb → open the main window (market data table).\n"
            + "└ /smb c|config → open the configuration window.\n"
            + "└ /smb help → open the help guide.\n"
            + "└ /smb changelog → open the changelog.";
        Service.Commands.AddHandler(CommandMain, new CommandInfo(OnCommandMain) { HelpMessage = helpMessage });
        Service.Commands.AddHandler(CommandMainAlt, new CommandInfo(OnCommandMain) { HelpMessage = "[ SAME AS ] → /smb" });

        Universalis = new Universalis();
        HoveredItem = new HoveredItem();
        ItemNameLocaliser = new ItemNameLocaliser(pluginInterface, Config.ItemNameLanguage);
        PriceChecker = new PriceChecker();
        Changelog = new PluginChangelog(
            ReadEmbeddedResource("SimpleMarketBoard.CHANGELOG.md"),
            new Version(1, 12, 0, 0),
            chatLinkCommandId: 2,
            onOpenChangelog: () => HelpWindow?.OpenChangelog());

        ConfigWindow = new ConfigWindow();
        HelpWindow = CreateHelpWindow();
        MainWindow = new MainWindow();
        WindowSystem.AddWindow(ConfigWindow);
        WindowSystem.AddWindow(HelpWindow);
        WindowSystem.AddWindow(MainWindow);
        MainWindow.UpdateWorld();

        Service.PluginInterface.UiBuilder.Draw += DrawUI;
        Service.PluginInterface.UiBuilder.OpenConfigUi += DrawConfigUI;
        Service.PluginInterface.UiBuilder.OpenMainUi += DrawMainUI;
        Service.ClientState.Login += OnLogin;
        Service.ClientState.TerritoryChanged += OnTerritoryChanged;
        Service.Framework.Update += OnFrameworkUpdate;
    }

    public void Dispose()
    {
        Service.PluginInterface.UiBuilder.Draw -= DrawUI;
        Service.PluginInterface.UiBuilder.OpenConfigUi -= DrawConfigUI;
        Service.PluginInterface.UiBuilder.OpenMainUi -= DrawMainUI;
        Service.ClientState.Login -= OnLogin;
        Service.ClientState.TerritoryChanged -= OnTerritoryChanged;
        Service.Framework.Update -= OnFrameworkUpdate;

        WindowSystem.RemoveAllWindows();
        Service.Commands.RemoveHandler(CommandMain);
        Service.Commands.RemoveHandler(CommandMainAlt);

        Changelog.Dispose();
        HoveredItem.Dispose();
        ItemNameLocaliser.Dispose();
        PriceChecker.Dispose();
        Universalis.Dispose();
        ConfigWindow.Dispose();
        HelpWindow.Dispose();
        MainWindow.Dispose();
        Fonts.Dispose();

        MiosukeHelper.Dispose();
    }

    public void LoadTheme()
    {
        if (string.IsNullOrWhiteSpace(Config.CustomTheme))
        {
            PluginTheme = Data.DefaultTheme;
            return;
        }

        try
        {
            PluginTheme = StyleModel.Deserialize(Config.CustomTheme)
                ?? throw new ArgumentException("Custom theme failed to deserialize.");
        }
        catch (Exception e)
        {
            Config.CustomTheme = "";
            Config.Save();
            PluginTheme = Data.DefaultTheme;
            Notice.Error($"Your custom theme is invalid and has been reset: {e.Message}");
        }
    }

    public void DrawUI() => WindowSystem.Draw();
    public void DrawMainUI() => MainWindow.Toggle();
    public void DrawConfigUI() => ConfigWindow.Toggle();

    public IDisposable? PushTheme()
    {
        if (!Config.EnableTheme) return null;

        var theme = PluginTheme;
        theme.Push();
        return new ThemeScope(theme);
    }

    private sealed class ThemeScope(StyleModel theme) : IDisposable
    {
        public void Dispose() => theme.Pop();
    }

    private static string ReadEmbeddedResource(string name)
    {
        using var reader = new StreamReader(typeof(SimpleMarketBoardPlugin).Assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }

    private static readonly HelpInterfaceCuesText InterfaceCuesText = new(
        ModifiedDescription: "A light blue outline means you've changed a setting from its default. RClick it to reset.");

    private static readonly HelpCommand[] GuideCommands =
    [
        new("/smb, /mb", "Toggle the main window"),
        new("/smb c, /smb config", "Toggle settings"),
        new("/smb help", "Open this guide"),
        new("/smb changelog", "Open the changelog"),
    ];

    private static readonly string[] SupportIntro =
    [
        "Feedback and bug reports are welcome.",
    ];

    private static readonly HelpSupportLink[] SupportLinks =
    [
        new(
            "Discord",
            "https://discord.com/invite/holdshift",
            "The official Dalamud Discord server. Use plugin-help-forum > Simple Market Board, or PM @elypha."),
        new(
            "GitHub Issues",
            "https://github.com/Elypha/SimpleMarketBoard/issues",
            "Report a bug, request a feature, or check existing issues."),
    ];

    private HelpWindow CreateHelpWindow()
    {
        var guide = new GuideView(ReadEmbeddedResource("SimpleMarketBoard.GUIDE.md"));
        guide.AddSection("Commands and shortcuts", () => HelpWindow.DrawCommandsSection(
            GuideCommands,
            "Configure hotkeys under General. They stay out of the way when typing in game chat or other plugins.",
            [
                new HelpShortcut("Search", Config.SearchHotkeyEnabled, Config.SearchHotkey),
                new HelpShortcut("Window", Config.WindowHotkeyEnabled, Config.WindowHotkey),
                new HelpShortcut("World updated scroll", Config.WorldUpdatedScrollHotkeyEnabled, Config.WorldUpdatedScrollHotkey),
            ]));
        guide.AddSection("Interface cues", () => HelpWindow.DrawInterfaceCuesSection(InterfaceCuesText));

        return new HelpWindow(
            "SimpleMarketBoard Help",
            Fonts.ConfigBody,
            [new HelpGuide("en", "English", guide)],
            Changelog,
            onOpenConfig: () =>
            {
                ConfigWindow.IsOpen = true;
                ConfigWindow.BringToFront();
            },
            drawSupport: () => HelpWindow.DrawSupportSection(SupportIntro, SupportLinks),
            pushTheme: PushTheme);
    }

    private void OnPluginPayload(uint id, SeString text)
    {
        if (string.Equals(text.TextValue.Trim(), $"[{NameShort}]", StringComparison.OrdinalIgnoreCase))
        {
            MainWindow.Toggle();
        }
    }

    private void OnCommandMain(string command, string args)
    {
        switch (args.Trim())
        {
            case "c" or "config":
                ConfigWindow.Toggle();
                break;
            case "help":
                HelpWindow.OpenGuide();
                break;
            case "changelog":
                HelpWindow.OpenChangelog();
                break;
#if DEBUG
            case "changelog preview":
                Changelog.PreviewAnnouncement();
                break;
#endif
            default:
                MainWindow.Toggle();
                break;
        }
    }

    private void OnLogin() => MainWindow.UpdateWorld();
    private void OnTerritoryChanged(uint territoryId) => MainWindow.UpdateWorld();

    private void OnFrameworkUpdate(IFramework framework)
    {
        Changelog.TryAnnounce();
        var editingHotkey = ConfigWindow.IsEditingHotkey;

        windowShortcut.Update(
            Config.WindowHotkeyEnabled && Config.WindowHotkey.Length > 0 && !editingHotkey,
            Config.WindowHotkey,
            WindowSystem,
            () =>
            {
                if (Config.WindowHotkeyCanShow && !MainWindow.IsOpen)
                {
                    MainWindow.IsOpen = true;
                }
                else if (Config.WindowHotkeyCanHide && MainWindow.IsOpen)
                {
                    MainWindow.IsOpen = false;
                }
            },
            strict: true);

        worldUpdatedScrollShortcut.Update(
            Config.WorldUpdatedScrollHotkeyEnabled
            && Config.WorldUpdatedScrollHotkey.Length > 0
            && MainWindow.IsOpen
            && !editingHotkey,
            Config.WorldUpdatedScrollHotkey,
            WindowSystem,
            () => MainWindow.RequestToggleWorldUpdatedScroll(),
            strict: true);

        UpdateSearchHotkey(editingHotkey);
    }

    // don't eat Tab when there's nothing to search or hide
    private void UpdateSearchHotkey(bool editingHotkey)
    {
        var keys = Config.SearchHotkey;
        if (!Config.SearchHotkeyEnabled || keys.Length == 0 || editingHotkey)
        {
            searchHotkeyDown = false;
            searchHotkeySuppressing = false;
            return;
        }

        if (!AreKeysHeld(keys))
        {
            searchHotkeyDown = false;
            searchHotkeySuppressing = false;
            return;
        }

        if (!searchHotkeyDown)
        {
            searchHotkeyDown = true;
            searchHotkeySuppressing = false;

            if (CanAcceptShortcutInput(keys, strict: !Config.SearchHotkeyLoose) && TryTriggerSearchHotkey())
            {
                searchHotkeySuppressing = true;
            }
        }

        if (searchHotkeySuppressing)
        {
            SuppressGameInput(keys);
        }
    }

    private bool TryTriggerSearchHotkey()
    {
        var hoverId = HoveredItem.HoverItemId;
        if (MainWindow.IsOpen)
        {
            if (hoverId != 0)
            {
                HoveredItem.TriggerSearch(hoverId, useHoverDelay: false);
                return true;
            }

            if (Config.SearchHotkeyCanHide)
            {
                MainWindow.IsOpen = false;
                return true;
            }

            return false;
        }

        if (Config.AllowSearchInBackground && hoverId != 0)
        {
            HoveredItem.TriggerSearch(hoverId, useHoverDelay: false);
            return true;
        }

        return false;
    }

    private bool CanAcceptShortcutInput(VirtualKey[] keys, bool strict) =>
        (!strict || !IsOtherKeyHeld(keys))
        && Dalamud.Utility.Util.ApplicationIsActivated()
        && (!ImGui.GetIO().WantTextInput || MainWindow.IsFocused)
        && !IsGameTextInputActive();

    private static unsafe bool IsGameTextInputActive()
    {
        var module = RaptureAtkModule.Instance();
        return module != null && module->IsTextInputActive();
    }

    private static bool AreKeysHeld(VirtualKey[] keys) => keys.All(IsKeyDown);

    private static bool IsOtherKeyHeld(VirtualKey[] keys) =>
        Service.KeyState.GetValidVirtualKeys().Any(key => !keys.Contains(key) && IsKeyDown(key));

    private static bool IsKeyDown(VirtualKey key) => (GetAsyncKeyState((int)key) & 0x8000) != 0;

    private static void SuppressGameInput(VirtualKey[] keys)
    {
        foreach (var key in keys)
        {
            if (key is VirtualKey.CONTROL or VirtualKey.MENU or VirtualKey.SHIFT) continue;
            Service.KeyState[key] = false;
        }
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    private static void MigrateConfig(string path)
    {
        if (!File.Exists(path)) return;

        try
        {
            if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject config) return;
            var version = config["Version"]?.GetValue<int>() ?? 1;
            var originalVersion = version;

            if (version == 1)
            {
                static string FixTarget(JsonNode? node)
                {
                    var value = node?.GetValue<string>().Trim() ?? "";
                    return string.Equals(value, "North America", StringComparison.OrdinalIgnoreCase)
                        ? "North-America"
                        : value;
                }

                if (config.Remove("selectedWorld", out var oldSelectedTarget)
                    && string.IsNullOrWhiteSpace(config["SelectedTarget"]?.GetValue<string>()))
                {
                    config["SelectedTarget"] = FixTarget(oldSelectedTarget);
                }

                if (config.Remove("AdditionalWorlds", out var oldAdditionalTargets)
                    && oldAdditionalTargets is JsonArray oldArray)
                {
                    config["AdditionalTargets"] = new JsonArray(oldArray
                        .Select(x => JsonValue.Create(FixTarget(x)))
                        .ToArray<JsonNode?>());
                }

                version = 2;
                config["Version"] = version;
            }

            if (version == 2)
            {
                config.Remove("SelectedTarget");
                config["DefaultTargetScope"] = (int)TargetScope.Region;
                config["TargetOverride"] = "";

                RenameField(config, "OverridePlayerHomeWorld", "OverrideCurrentWorld");
                RenameField(config, "PlayerHomeWorld", "OverrideWorld");
                RenameField(config, "AdditionalTargets", "FavouriteTargets");
                RenameField(config, "WorldComboWidth", "TargetComboWidth");
                RenameField(config, "rightColWidth", "RightPanelWidth");
                RenameField(config, "priceToPrint", "PriceToPrint");

                var searchHotkeyEnabled = config["SearchHotkeyEnabled"]?.GetValue<bool>() ?? true;
                var hadHotkeyBg = config.Remove("HotkeyBackgroundSearchEnabled", out var hotkeyBg);
                var hadHoverBg = config.Remove("HoverBackgroundSearchEnabled", out var hoverBg);
                if (hadHotkeyBg || hadHoverBg)
                {
                    var chosen = searchHotkeyEnabled ? hotkeyBg ?? hoverBg : hoverBg ?? hotkeyBg;
                    config["AllowSearchInBackground"] = chosen?.GetValue<bool>() ?? true;
                }

                if (config.Remove("ButtonSizeOffset", out var oldButtonSize)
                    && oldButtonSize is JsonArray { Count: > 0 } buttonArray
                    && buttonArray[0]?.GetValue<float>() is > 0f and var size)
                {
                    config["ButtonSize"] = size;
                }

                config.Remove("sellingColWidthOffset");
                config.Remove("soldColWidthOffset");
                config.Remove("WorldUpdateColWidthOffset");
                config.Remove("WorldUpdateColPaddingOffset");
                config.Remove("tableRowHeightOffset");
                config.Remove("soldTableOffset");
                config.Remove("spaceBetweenTables");
                config.Remove("NumbersAlignRightOffset");

                version = 3;
                config["Version"] = version;
            }

            if (version == originalVersion) return;

            File.WriteAllText(path, config.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            Service.Log.Info($"Migrated config from v{originalVersion} to v{version} in {path}");
        }
        catch (Exception ex)
        {
            Service.Log.Warning($"Failed to migrate config in {path}: {ex.Message}");
        }
    }

    private static void RenameField(JsonObject config, string oldName, string newName)
    {
        if (config.Remove(oldName, out var value) && !config.ContainsKey(newName))
        {
            config[newName] = value;
        }
    }
}
