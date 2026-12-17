using Dalamud.Game.Text;
using Dalamud.Interface.Components;
using Miosuke.Configuration;
using Miosuke.Messages;
using Miosuke.UiHelper;
using SimpleMarketBoard.Configuration;
using SimpleMarketBoard.Modules;

namespace SimpleMarketBoard.Windows;

public sealed class ConfigWindow : Window, IDisposable
{
    private readonly AlignedSettingsLayout settingsLayout = new();
    private readonly HotkeyEditor searchHotkeyEditor = new();
    private readonly HotkeyEditor windowHotkeyEditor = new();
    private readonly HotkeyEditor scrollHotkeyEditor = new();

    private bool themePushed;
    private string overrideWorldInput = "";
    private string newFavouriteInput = "";
    private string customThemeInput = "";
    private float bodyFontSizeInput;
    private float titleFontSizeInput;

    public bool IsEditingHotkey { get; private set; }

    public ConfigWindow() : base("SimpleMarketBoard Configuration")
    {
        Size = new Vector2(520, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public void Dispose()
    {
    }

    public override void PreDraw()
    {
        themePushed = P.Config.EnableTheme;
        if (themePushed)
        {
            P.PluginTheme.Push();
        }

        P.Fonts.ConfigBody.Push();
    }

    public override void PostDraw()
    {
        P.Fonts.ConfigBody.Pop();
        if (themePushed)
        {
            P.PluginTheme.Pop();
            themePushed = false;
        }
    }

    public override void OnOpen()
    {
        overrideWorldInput = P.Config.OverrideWorld;
        customThemeInput = P.Config.CustomTheme;
        bodyFontSizeInput = P.Config.BodyFontSize;
        titleFontSizeInput = P.Config.TitleFontSize;
    }

    public override void OnClose()
    {
        P.Config.Save();
    }

    public override void Draw()
    {
        IsEditingHotkey = false;

#if DEBUG
        if (ImGui.SmallButton("Open config folder"))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = MioConfig.ConfigDirectory,
                UseShellExecute = true,
            });
        }

        ImGui.Separator();
#endif

        using var tabBar = ImRaii.TabBar("smb_config_tabs");
        if (!tabBar) return;

        using (var tab = ImRaii.TabItem("General"))
        {
            if (tab) DrawGeneralTab();
        }

        using (var tab = ImRaii.TabItem("Markets"))
        {
            if (tab) DrawMarketsTab();
        }

        using (var tab = ImRaii.TabItem("Data"))
        {
            if (tab) DrawDataTab();
        }

        using (var tab = ImRaii.TabItem("UI"))
        {
            if (tab) DrawUiTab();
        }

        using (var tab = ImRaii.TabItem("Help"))
        {
            if (tab) DrawHelpTab();
        }
    }

    private void DrawGeneralTab()
    {
        var cfg = P.Config;
        var def = SimpleMarketBoardConfig.Defaults;

        using var layout = settingsLayout.Begin("general");

        ImGui.TextColored(Ui.ColourCyan, "Search");
        using (var table = layout.BeginTable("general_search"))
        {
            if (table)
            {
                layout.BeginRow("Search hotkey", Ui.ColourWhiteDim);
                DrawShortcutRow(
                    "##search_hk_en",
                    ref cfg.SearchHotkeyEnabled,
                    searchHotkeyEditor,
                    "SearchHotkey",
                    ref cfg.SearchHotkey,
                    "Enable: hover an item and press the hotkey.\nDisable: hover an item to search automatically.");

                BeginChildRow(layout, "Loose match", cfg.SearchHotkeyEnabled, last: false);
                using (ImRaii.Disabled(!cfg.SearchHotkeyEnabled))
                {
                    if (SettingsControls.DefaultedCheckbox("##search_hk_loose", ref cfg.SearchHotkeyLoose, def.SearchHotkeyLoose).ValueChanged)
                    {
                        cfg.Save();
                    }
                }

                Help("Works even when other keys (like W) are held.");

                BeginChildRow(layout, "Hide window if not hovering", cfg.SearchHotkeyEnabled, last: true);
                using (ImRaii.Disabled(!cfg.SearchHotkeyEnabled))
                {
                    if (SettingsControls.DefaultedCheckbox("##search_hk_hide", ref cfg.SearchHotkeyCanHide, def.SearchHotkeyCanHide).ValueChanged)
                    {
                        cfg.Save();
                    }
                }

                Help("Hide the main window when you press the hotkey without hovering an item.");

                layout.BeginRow("Hover delay (ms)", cfg.SearchHotkeyEnabled ? Ui.ColourWhite4 : Ui.ColourWhiteDim);
                using (ImRaii.Disabled(cfg.SearchHotkeyEnabled))
                {
                    if (SettingsControls.DefaultedInputInt("##hover_delay", ref cfg.HoverDelayMs, def.HoverDelayMs, 140f).ValueChanged)
                    {
                        cfg.HoverDelayMs = Math.Max(0, cfg.HoverDelayMs);
                        cfg.Save();
                    }
                }

                Help("Only used when the search hotkey is off.");

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Show window on search",
                    "##show_on_search",
                    ref cfg.ShowWindowOnSearch,
                    def.ShowWindowOnSearch,
                    onChanged: () => cfg.Save());
                Help("Open the main window when a search starts.");

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Allow search in background",
                    "##bg_search",
                    ref cfg.AllowSearchInBackground,
                    def.AllowSearchInBackground,
                    onChanged: () => cfg.Save());
                Help("Allow searching while the main window is closed.");
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Ui.ColourCyan, "Window & hotkeys");
        using (var table = layout.BeginTable("general_window"))
        {
            if (table)
            {
                layout.BeginRow("Toggle window hotkey", Ui.ColourWhiteDim);
                DrawShortcutRow(
                    "##win_hk_en",
                    ref cfg.WindowHotkeyEnabled,
                    windowHotkeyEditor,
                    "WindowHotkey",
                    ref cfg.WindowHotkey,
                    "Show or hide the main window. Ignored while typing in chat or another plugin.");

                BeginChildRow(layout, "Can show window", cfg.WindowHotkeyEnabled, last: false);
                using (ImRaii.Disabled(!cfg.WindowHotkeyEnabled))
                {
                    if (SettingsControls.DefaultedCheckbox("##win_hk_show", ref cfg.WindowHotkeyCanShow, def.WindowHotkeyCanShow).ValueChanged)
                    {
                        cfg.Save();
                    }
                }

                BeginChildRow(layout, "Can hide window", cfg.WindowHotkeyEnabled, last: true);
                using (ImRaii.Disabled(!cfg.WindowHotkeyEnabled))
                {
                    if (SettingsControls.DefaultedCheckbox("##win_hk_hide", ref cfg.WindowHotkeyCanHide, def.WindowHotkeyCanHide).ValueChanged)
                    {
                        cfg.Save();
                    }
                }

                layout.BeginRow("Scroll world updated list", Ui.ColourWhiteDim);
                DrawShortcutRow(
                    "##scroll_hk_en",
                    ref cfg.WorldUpdatedScrollHotkeyEnabled,
                    scrollHotkeyEditor,
                    "WorldUpdatedScrollHotkey",
                    ref cfg.WorldUpdatedScrollHotkey,
                    "Jump between the top (newest) and bottom (oldest) of the world updated list while the main window is open.");
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Ui.ColourCyan, "Language");
        using (var table = layout.BeginTable("general_language"))
        {
            if (table)
            {
                layout.BeginRow("Item names", Ui.ColourWhiteDim);
                var modified = !string.Equals(cfg.ItemNameLanguage, def.ItemNameLanguage, StringComparison.Ordinal);
                var nextLanguage = cfg.ItemNameLanguage;
                var changed = false;

                ImGui.SetNextItemWidth(180f);
                using (SettingsControls.PushManagedControlBackground())
                using (ImRaii.PushColor(ImGuiCol.Border, SettingsControls.ModifiedInputBorderColour, modified))
                using (ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 1f, modified))
                using (var combo = ImRaii.Combo("##item_name_lang", ItemNameLocaliser.DisplayName(cfg.ItemNameLanguage)))
                {
                    if (combo)
                    {
                        foreach (var (code, label) in ItemNameLocaliser.SupportedLanguages)
                        {
                            if (ImGui.Selectable(label, string.Equals(code, cfg.ItemNameLanguage, StringComparison.Ordinal)))
                            {
                                nextLanguage = code;
                                changed = true;
                            }
                        }
                    }
                }

                if (modified && ImGui.IsItemHovered())
                {
                    ImGui.SetTooltip("Default: Off");
                }

                using (var popup = ImRaii.ContextPopupItem("##item_name_lang_reset"))
                {
                    if (popup)
                    {
                        using (ImRaii.Disabled(!modified))
                        {
                            if (ImGui.MenuItem("Reset to default"))
                            {
                                nextLanguage = def.ItemNameLanguage;
                                changed = true;
                            }
                        }
                    }
                }

                if (changed && !string.Equals(nextLanguage, cfg.ItemNameLanguage, StringComparison.Ordinal))
                {
                    cfg.ItemNameLanguage = nextLanguage;
                    cfg.Save();
                    P.ItemNameLocaliser.SetLanguage(cfg.ItemNameLanguage);
                    P.Fonts.Apply(cfg.BodyFontSize, cfg.TitleFontSize, P.ItemNameLocaliser.IsEnabled);
                }

                Help("Replace item names in the title and search history via BilingualTooltips. Hover to see the original name. Picking a language may open BilingualTooltips' Resources tab if its resource package is missing or outdated.");

                if (P.ItemNameLocaliser.IsEnabled)
                {
                    using var statusColour = ImRaii.PushColor(ImGuiCol.Text, P.ItemNameLocaliser.IsReady ? Ui.ColourWhite3 : Ui.ColourHq);
                    ImGui.TextWrapped($"Status: {P.ItemNameLocaliser.StatusText}");
                }
            }
        }
    }

    private void DrawMarketsTab()
    {
        var cfg = P.Config;

        using var layout = settingsLayout.Begin("markets");

        ImGui.TextColored(Ui.ColourCyan, "Default scope");
        using (var table = layout.BeginTable("markets_default"))
        {
            if (table)
            {
                layout.BeginRow("Default scope", Ui.ColourWhiteDim);
                ImGui.SetNextItemWidth(160f);
                if (ImGui.BeginCombo("##default_scope", cfg.DefaultTargetScope.ToString()))
                {
                    foreach (var scope in Enum.GetValues<TargetScope>())
                    {
                        if (ImGui.Selectable(scope.ToString(), scope == cfg.DefaultTargetScope))
                        {
                            cfg.DefaultTargetScope = scope;
                            cfg.Save();
                            P.MainWindow.UpdateWorld();
                        }
                    }

                    ImGui.EndCombo();
                }

                Help("Used when no target is locked. Picking a target from the target menu locks it until you click Reset.");

                layout.BeginRow("Override current world", Ui.ColourWhiteDim);
                if (ImGui.Checkbox("##override_world_en", ref cfg.OverrideCurrentWorld))
                {
                    ApplyOverrideWorld(cfg.OverrideCurrentWorld);
                }

                ImGui.SameLine();
                ImGui.SetNextItemWidth(140f);
                ImGui.InputText("##override_world_input", ref overrideWorldInput, 32);
                ImGui.SameLine();
                if (ImGui.Button("Apply##override_world"))
                {
                    ApplyOverrideWorld(cfg.OverrideCurrentWorld);
                }

                Help("The menu and default scope follow your current world. Enable this to use a fixed world instead.");
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Ui.ColourCyan, "Favourites");
        Help("Shown at the top of the target menu. You can also RClick any entry in the menu to add or remove it.");

        for (var i = 0; i < cfg.FavouriteTargets.Count; i++)
        {
            using var id = ImRaii.PushId($"fav_{i}");
            ImGui.TextUnformatted(cfg.FavouriteTargets[i]);
            ImGui.SameLine();
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                if (ImGui.SmallButton($"{FontAwesomeIcon.Trash.ToIconString()}##del"))
                {
                    cfg.FavouriteTargets.RemoveAt(i--);
                    cfg.Save();
                }
            }
        }

        ImGui.SetNextItemWidth(180f);
        ImGui.InputTextWithHint("##fav_new", "Region, DC, or world", ref newFavouriteInput, 40);
        ImGui.SameLine();
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            if (ImGui.Button($"{FontAwesomeIcon.Plus.ToIconString()}##fav_add"))
            {
                var resolved = MarketTargets.Resolve(newFavouriteInput);
                if (resolved is null)
                {
                    Notice.Error($"Target cannot be determined from name: {newFavouriteInput}");
                }
                else
                {
                    if (cfg.FavouriteTargets.All(x => !MarketTargets.Same(x, resolved)))
                    {
                        cfg.FavouriteTargets.Add(resolved);
                        cfg.Save();
                    }

                    newFavouriteInput = "";
                }
            }
        }
    }

    private void DrawDataTab()
    {
        var cfg = P.Config;
        var def = SimpleMarketBoardConfig.Defaults;

        using var layout = settingsLayout.Begin("data");

        ImGui.TextColored(Ui.ColourCyan, "Prices & cache");
        using (var table = layout.BeginTable("data_pricing"))
        {
            if (table)
            {
                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Include tax in total",
                    "##include_tax",
                    ref cfg.TotalIncludeTax,
                    def.TotalIncludeTax,
                    onChanged: () => cfg.Save());

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Red if higher than vendor",
                    "##mark_vendor",
                    ref cfg.MarkHigherThanVendor,
                    def.MarkHigherThanVendor,
                    onChanged: () => cfg.Save());

                if (SettingsRows.DefaultedInputInt(layout, "Max cached items", "##max_cache", ref cfg.MaxCacheItems, def.MaxCacheItems, 140f).ValueChanged)
                {
                    cfg.MaxCacheItems = Math.Max(1, cfg.MaxCacheItems);
                    cfg.Save();
                    P.PriceChecker.CleanHistory();
                }

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Clean cache ASAP",
                    "##clean_asap",
                    ref cfg.CleanCacheASAP,
                    def.CleanCacheASAP,
                    onChanged: () => cfg.Save());
                Help("Trim old entries right away instead of waiting until the window closes.");
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Ui.ColourCyan, "Universalis");
        using (var table = layout.BeginTable("data_universalis"))
        {
            if (table)
            {
                if (SettingsRows.DefaultedInputInt(layout, "Request timeout (s)", "##req_timeout", ref cfg.RequestTimeout, def.RequestTimeout, 140f).ValueChanged)
                {
                    cfg.RequestTimeout = Math.Max(1, cfg.RequestTimeout);
                    cfg.Save();
                }

                if (SettingsRows.DefaultedInputInt(layout, "Selling records", "##req_listings", ref cfg.UniversalisListings, def.UniversalisListings, 140f).ValueChanged)
                {
                    cfg.UniversalisListings = Math.Max(0, cfg.UniversalisListings);
                    cfg.Save();
                }

                if (SettingsRows.DefaultedInputInt(layout, "Sold records", "##req_entries", ref cfg.UniversalisEntries, def.UniversalisEntries, 140f).ValueChanged)
                {
                    cfg.UniversalisEntries = Math.Max(0, cfg.UniversalisEntries);
                    cfg.Save();
                }
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Ui.ColourCyan, "Notifications");
        using (var table = layout.BeginTable("data_notifications"))
        {
            if (table)
            {
                layout.BeginRow("Price to print", Ui.ColourWhiteDim);
                ImGui.SetNextItemWidth(180f);
                if (ImGui.BeginCombo("##price_to_print", cfg.PriceToPrint.ToString()))
                {
                    foreach (var mode in Enum.GetValues<PriceChecker.PriceToPrint>())
                    {
                        if (ImGui.Selectable(mode.ToString(), mode == cfg.PriceToPrint))
                        {
                            cfg.PriceToPrint = mode;
                            cfg.Save();
                        }
                    }

                    ImGui.EndCombo();
                }

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Print to chat log",
                    "##chat_log",
                    ref cfg.EnableChatLog,
                    def.EnableChatLog,
                    onChanged: () => cfg.Save());

                BeginChildRow(layout, "Channel", cfg.EnableChatLog, last: true);
                using (ImRaii.Disabled(!cfg.EnableChatLog))
                {
                    ImGui.SetNextItemWidth(180f);
                    if (ImGui.BeginCombo("##chat_channel", cfg.ChatLogChannel.ToString()))
                    {
                        foreach (var channel in Enum.GetValues<XivChatType>())
                        {
                            if (ImGui.Selectable(channel.ToString(), channel == cfg.ChatLogChannel))
                            {
                                cfg.ChatLogChannel = channel;
                                cfg.Save();
                            }
                        }

                        ImGui.EndCombo();
                    }
                }

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Print to toast",
                    "##toast_log",
                    ref cfg.EnableToastLog,
                    def.EnableToastLog,
                    onChanged: () => cfg.Save());

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Show error notifications",
                    "##error_notif",
                    ref cfg.EnableErrorNotification,
                    def.EnableErrorNotification,
                    onChanged: () => cfg.Save());
                Help("Errors also show in the main window for the active search.");
            }
        }
    }

    private void DrawUiTab()
    {
        var cfg = P.Config;
        var def = SimpleMarketBoardConfig.Defaults;

        using var layout = settingsLayout.Begin("ui");

        ImGui.TextColored(Ui.ColourCyan, "Theme & display");
        using (var table = layout.BeginTable("ui_theme"))
        {
            if (table)
            {
                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Use plugin theme",
                    "##enable_theme",
                    ref cfg.EnableTheme,
                    def.EnableTheme,
                    onChanged: () => cfg.Save());
                Help("The bundled font stays on either way so CJK and symbols still render.");

                layout.BeginRow("Custom theme", Ui.ColourWhiteDim);
                using (ImRaii.Disabled(!cfg.EnableTheme))
                {
                    ImGui.SetNextItemWidth(200f);
                    ImGui.InputTextWithHint("##custom_theme", "Empty = bundled", ref customThemeInput, 4096);
                    ImGui.SameLine();
                    if (ImGui.Button("Apply##custom_theme"))
                    {
                        cfg.CustomTheme = customThemeInput.Trim();
                        cfg.Save();
                        P.LoadTheme();
                        customThemeInput = cfg.CustomTheme;
                    }
                }

                Help("Export from Dalamud Settings > Look & Feel > Open Style Editor > Copy style to clipboard.");

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Show sold records table",
                    "##show_sold",
                    ref cfg.EnableRecentHistory,
                    def.EnableRecentHistory,
                    onChanged: () => cfg.Save());

                SettingsRows.DefaultedCheckbox(
                    layout,
                    "Right-align numbers",
                    "##align_right",
                    ref cfg.NumbersAlignRight,
                    def.NumbersAlignRight,
                    onChanged: () => cfg.Save());
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Ui.ColourCyan, "Sizes & ratios (logical px)");
        using (var table = layout.BeginTable("ui_sizes"))
        {
            if (table)
            {
                if (SettingsRows.DefaultedInputFloat(layout, "Right panel width", "##right_w", ref cfg.RightPanelWidth, def.RightPanelWidth, 140f).ValueChanged)
                {
                    cfg.RightPanelWidth = Math.Max(20f, cfg.RightPanelWidth);
                    cfg.Save();
                }

                if (SettingsRows.DefaultedInputFloat(layout, "Target menu width", "##combo_w", ref cfg.TargetComboWidth, def.TargetComboWidth, 140f).ValueChanged)
                {
                    cfg.TargetComboWidth = Math.Max(30f, cfg.TargetComboWidth);
                    cfg.Save();
                }

                if (SettingsRows.DefaultedInputFloat(layout, "Button size", "##btn_size", ref cfg.ButtonSize, def.ButtonSize, 140f).ValueChanged)
                {
                    cfg.ButtonSize = Math.Max(12f, cfg.ButtonSize);
                    cfg.Save();
                }

                var bodyRes = SettingsRows.DefaultedInputFloat(layout, "Body font size", "##body_font", ref bodyFontSizeInput, def.BodyFontSize, 140f, managed: true);
                if (bodyRes.DeactivatedAfterEdit || bodyRes.Reset)
                {
                    bodyFontSizeInput = Math.Max(6f, bodyFontSizeInput);
                    cfg.BodyFontSize = bodyFontSizeInput;
                    cfg.Save();
                    P.Fonts.Apply(cfg.BodyFontSize, cfg.TitleFontSize, P.ItemNameLocaliser.IsEnabled);
                }

                Help("Main window only. Press Enter or click outside to apply.");

                var titleRes = SettingsRows.DefaultedInputFloat(layout, "Title font size", "##title_font", ref titleFontSizeInput, def.TitleFontSize, 140f, managed: true);
                if (titleRes.DeactivatedAfterEdit || titleRes.Reset)
                {
                    titleFontSizeInput = Math.Max(6f, titleFontSizeInput);
                    cfg.TitleFontSize = titleFontSizeInput;
                    cfg.Save();
                    P.Fonts.Apply(cfg.BodyFontSize, cfg.TitleFontSize, P.ItemNameLocaliser.IsEnabled);
                }

                Help("Main window item title. Press Enter or click outside to apply.");

                if (SettingsRows.DefaultedInputFloat(layout, "Selling table ratio", "##sell_ratio", ref cfg.SellingTableRatio, def.SellingTableRatio, 140f).ValueChanged)
                {
                    cfg.SellingTableRatio = Math.Clamp(cfg.SellingTableRatio, 0.05f, 0.95f);
                    cfg.Save();
                }

                if (SettingsRows.DefaultedInputFloat(layout, "World updated ratio", "##world_ratio", ref cfg.WorldUpdatedRatio, def.WorldUpdatedRatio, 140f).ValueChanged)
                {
                    cfg.WorldUpdatedRatio = Math.Clamp(cfg.WorldUpdatedRatio, 0.05f, 0.95f);
                    cfg.Save();
                }
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Ui.ColourCyan, "Density offsets (logical px, default 0)");
        using (var table = layout.BeginTable("ui_offsets"))
        {
            if (table)
            {
                SettingsRows.DefaultedInputVector2(
                    layout,
                    "Price table cell padding",
                    "##price_pad",
                    ref cfg.PriceTableCellPaddingOffset,
                    def.PriceTableCellPaddingOffset,
                    180f,
                    onChanged: () => cfg.Save());

                SettingsRows.DefaultedInputVector2(
                    layout,
                    "World updated cell padding",
                    "##world_pad",
                    ref cfg.WorldUpdatedCellPaddingOffset,
                    def.WorldUpdatedCellPaddingOffset,
                    180f,
                    onChanged: () => cfg.Save());

                SettingsRows.DefaultedInputFloat(
                    layout,
                    "Section spacing",
                    "##section_gap",
                    ref cfg.SectionSpacingOffset,
                    def.SectionSpacingOffset,
                    140f,
                    onChanged: () => cfg.Save());

                SettingsRows.DefaultedInputFloat(
                    layout,
                    "Number align offset",
                    "##num_offset",
                    ref cfg.NumberAlignOffset,
                    def.NumberAlignOffset,
                    140f,
                    onChanged: () => cfg.Save());
            }
        }

        ImGui.Spacing();
        using var hintColour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourWhite3);
        ImGui.TextWrapped("Drag column borders in the main window to resize them (saved by ImGui). RClick a changed field to reset it to default.");
    }

    private static void DrawHelpTab()
    {
        ImGui.TextUnformatted("Questions or bug reports:");
        ImGui.Spacing();

        ImGui.TextUnformatted("Discord (Official Dalamud Server):");
        ImGui.SameLine();
        Ui.TextUrlWithInlineActionButtons("https://discord.com/invite/holdshift");
        ImGui.Indent();
        ImGui.TextUnformatted("plugin-help-forum > Simple Market Board");
        ImGui.Unindent();

        ImGui.Spacing();
        ImGui.TextUnformatted("GitHub Issues:");
        ImGui.Indent();
        Ui.TextUrlWithInlineActionButtons("https://github.com/Elypha/SimpleMarketBoard/issues");
        ImGui.Unindent();

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextColored(Ui.ColourCyan, "Quick reference");
        ImGui.BulletText("Item icon: LClick to copy name, Ctrl+LClick to search from clipboard (name or ID).");
        ImGui.BulletText("HQ button: LClick for local HQ filter (orange), Ctrl+LClick for HQ-only request (blue).");
        ImGui.BulletText("Target menu: LClick a region or DC to pick it, hover to see worlds, RClick to favourite.");
        ImGui.BulletText("Reset button: reset to default scope.");
        ImGui.BulletText("Search history: LClick an item to open its last result without fetching again.");
        ImGui.BulletText("Bin button: LClick to remove the current item from search history, Ctrl+LClick to clear search history and cache.");
    }

    private void DrawShortcutRow(
        string checkboxId,
        ref bool enabled,
        HotkeyEditor editor,
        string editorId,
        ref Dalamud.Game.ClientState.Keys.VirtualKey[] hotkey,
        string help)
    {
        var changed = false;
        using (SettingsControls.PushManagedControlBackground())
        {
            changed |= ImGui.Checkbox(checkboxId, ref enabled);
        }

        ImGui.SameLine();
        using (ImRaii.Disabled(!enabled))
        using (SettingsControls.PushManagedControlBackground())
        {
            var result = editor.Draw(editorId, ref hotkey, 160f);
            changed |= result.Changed;
            if (result.IsEditing) IsEditingHotkey = true;
        }

        Help(help);
        if (changed) P.Config.Save();
    }

    private void ApplyOverrideWorld(bool enabled)
    {
        if (!enabled)
        {
            P.Config.OverrideCurrentWorld = false;
            P.Config.Save();
            P.MainWindow.UpdateWorld();
            return;
        }

        if (!MarketTargets.TryResolveWorld(overrideWorldInput, out var world))
        {
            P.Config.OverrideCurrentWorld = false;
            P.Config.Save();
            P.MainWindow.UpdateWorld();
            Notice.Error($"World cannot be determined from name: {overrideWorldInput}");
            return;
        }

        P.Config.OverrideCurrentWorld = true;
        P.Config.OverrideWorld = MarketTargets.FromWorld(world);
        overrideWorldInput = P.Config.OverrideWorld;
        P.Config.Save();
        P.MainWindow.UpdateWorld();
    }

    private static void BeginChildRow(AlignedSettingsLayout.Scope layout, string label, bool enabled, bool last)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        SettingsControls.DrawGroupedChildLabel(layout, label, enabled, last);
        ImGui.TableNextColumn();
    }

    private static void Help(string text)
    {
        ImGui.SameLine();
        ImGuiComponents.HelpMarker(text);
    }
}
