using System.Globalization;
using Dalamud.Game.Text;
using Lumina.Excel.Sheets;
using Miosuke.Configuration;
using Miosuke.Messages;
using Miosuke.UiHelper;
using SimpleMarketBoard.Assets;
using SimpleMarketBoard.Modules;

namespace SimpleMarketBoard.Windows;

public sealed class MainWindow : Window, IDisposable
{
    private const string TargetPopupId = "smb_target_popup";

    private bool themePushed;
    private bool searchHistoryOpen = true;
    private bool pendingToggleWorldUpdatedScroll;
    private bool closeTargetPopup;
    private int selectedListing = -1;
    private int selectedHistory = -1;
    private uint selectedRowItemId;

    private string currentRegionName = "";
    private string currentDataCentreName = "";
    private string currentWorldName = "";
    private string defaultTarget = "";

    public string ActiveTarget => IsTargetOverridden ? P.Config.TargetOverride : defaultTarget;
    public string DefaultTarget => defaultTarget;
    public bool IsTargetOverridden => !string.IsNullOrEmpty(P.Config.TargetOverride);

    public MainWindow() : base(
        "SimpleMarketBoard",
        ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        Size = new Vector2(360, 460);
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

        // keep bundled font even without theme for cjk/symbol coverage
        P.Fonts.PromoteReady();
        P.Fonts.Body.Push();
    }

    public override void PostDraw()
    {
        P.Fonts.Body.Pop();
        if (themePushed)
        {
            P.PluginTheme.Pop();
            themePushed = false;
        }
    }

    public override void OnOpen()
    {
        UpdateWorld();
    }

    public override void OnClose()
    {
        P.PriceChecker.CleanHistory();
    }

    public void RequestToggleWorldUpdatedScroll()
    {
        pendingToggleWorldUpdatedScroll = true;
    }

    public void UpdateWorld()
    {
        var previousActive = ActiveTarget;
        var baseWorld = ResolveBaseWorld();

        if (baseWorld is { } world)
        {
            currentWorldName = MarketTargets.FromWorld(world);
            currentDataCentreName = MarketTargets.FromDataCentre(world);
            currentRegionName = MarketTargets.FromRegion(world);
            defaultTarget = MarketTargets.ResolveDefault(world, P.Config.DefaultTargetScope);
        }

        if (IsTargetOverridden && MarketTargets.RegionGroups.Count > 0)
        {
            var resolved = MarketTargets.Resolve(P.Config.TargetOverride);
            if (resolved is null)
            {
                var invalid = P.Config.TargetOverride;
                P.Config.TargetOverride = "";
                P.Config.Save();
                Notice.Warning($"Unknown target \"{invalid}\", reset to default scope.");
            }
            else if (!string.Equals(resolved, P.Config.TargetOverride, StringComparison.Ordinal))
            {
                P.Config.TargetOverride = resolved;
                P.Config.Save();
            }
        }

        if (!string.IsNullOrEmpty(previousActive) && !MarketTargets.Same(previousActive, ActiveTarget))
        {
            P.PriceChecker.OnQueryConditionChanged();
        }
    }

    public void SetTargetOverride(string target)
    {
        var trimmed = target.Trim();
        if (string.Equals(P.Config.TargetOverride, trimmed, StringComparison.Ordinal)) return;

        P.Config.TargetOverride = trimmed;
        P.Config.Save();
        P.PriceChecker.OnQueryConditionChanged();
    }

    public override void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var style = ImGui.GetStyle();
        var sectionGap = Math.Max(0f, style.ItemSpacing.Y + (P.Config.SectionSpacingOffset * scale));
        var rightPanelWidth = P.Config.RightPanelWidth * scale;
        var avail = ImGui.GetContentRegionAvail();
        var leftPanelWidth = Math.Max(40f * scale, avail.X - rightPanelWidth - sectionGap);
        var buttonSize = P.Config.ButtonSize * scale;
        var comboWidth = P.Config.TargetComboWidth * scale;

        var view = P.PriceChecker.View;
        if (view.ItemId != selectedRowItemId)
        {
            selectedRowItemId = view.ItemId;
            selectedListing = -1;
            selectedHistory = -1;
        }

        using (var leftChild = ImRaii.Child("col_left", new Vector2(leftPanelWidth, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            if (leftChild)
            {
                DrawHeader(view, scale, buttonSize, comboWidth, style.ItemSpacing);
                ImGui.Dummy(new Vector2(0, sectionGap));
                DrawLeftBody(view, scale, sectionGap);
            }
        }

        ImGui.SameLine(0, sectionGap);

        using (var rightChild = ImRaii.Child("col_right", new Vector2(rightPanelWidth, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            if (rightChild)
            {
                DrawRightPanel(view, scale, buttonSize, sectionGap);
            }
        }
    }

    private void DrawHeader(PriceChecker.CurrentViewState view, float scale, float buttonSize, float comboWidth, Vector2 spacing)
    {
        var iconSize = 40f * scale;
        var headerStartY = ImGui.GetCursorPosY();
        var topLeft = ImGui.GetCursorPos();

        DrawItemIcon(view, iconSize);

        var rightStartX = topLeft.X + iconSize + (4f * scale) + spacing.X;
        ImGui.SetCursorPos(new Vector2(rightStartX, headerStartY));
        DrawItemTitle(view, out var titleHeight);

        var gap = Math.Max(2f * scale, spacing.X * 0.5f);
        var toolbarWidth = (buttonSize * 3f) + comboWidth + (gap * 3f);
        var toolbarX = Math.Max(rightStartX, ImGui.GetWindowContentRegionMax().X - toolbarWidth);
        var iconHeight = iconSize + 4f;
        var toolbarY = headerStartY + Math.Max(titleHeight + (2f * scale), iconHeight - buttonSize);
        ImGui.SetCursorPos(new Vector2(toolbarX, toolbarY));

        DrawRefreshButton(view.HasItem, buttonSize);
        ImGui.SameLine(0, gap);
        DrawHqFilterButton(buttonSize);
        ImGui.SameLine(0, gap);
        DrawTargetSelector(comboWidth, buttonSize, scale);
        ImGui.SameLine(0, gap);
        DrawResetTargetButton(buttonSize);

        ImGui.SetCursorPos(new Vector2(topLeft.X, Math.Max(headerStartY + iconHeight, toolbarY + buttonSize)));
    }

    private void DrawItemIcon(PriceChecker.CurrentViewState view, float iconSize)
    {
        if (view.HasItem && view.Icon is not null)
        {
            if (ImGui.ImageButton(view.Icon.GetWrapOrEmpty().Handle, new Vector2(iconSize, iconSize), Vector2.Zero, Vector2.One, 2))
            {
                if (ImGui.GetIO().KeyCtrl)
                {
                    SearchFromClipboard();
                }
                else
                {
                    ImGui.SetClipboardText(view.Name);
                }
            }
        }
        else
        {
            using var iconFont = ImRaii.PushFont(UiBuilder.IconFont);
            using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourWhite3);
            if (ImGui.Button($"{(char)FontAwesomeIcon.Search}##empty_icon", new Vector2(iconSize + 4f, iconSize + 4f)) && ImGui.GetIO().KeyCtrl)
            {
                SearchFromClipboard();
            }
        }

        using var popup = ImRaii.ContextPopupItem("item_icon_context");
        if (!popup) return;

        using (ImRaii.Disabled(!view.HasItem))
        {
            if (ImGui.MenuItem("Copy name (LClick)"))
            {
                ImGui.SetClipboardText(view.Name);
            }

            if (ImGui.MenuItem("Copy ID"))
            {
                ImGui.SetClipboardText(view.ItemId.ToString(CultureInfo.InvariantCulture));
            }
        }

        if (ImGui.MenuItem("Search from clipboard (Ctrl+LClick)"))
        {
            SearchFromClipboard();
        }
    }

    private static void DrawItemTitle(PriceChecker.CurrentViewState view, out float titleHeight)
    {
        string? originalName = null;
        using (P.Fonts.Title.Push())
        {
            titleHeight = ImGui.GetTextLineHeight();
            if (view.HasItem)
            {
                P.ItemNameLocaliser.TryGet(view.ItemId, view.Name, out var displayName, out originalName);
                ImGui.TextUnformatted(displayName);
            }
            else
            {
                ImGui.TextUnformatted("(/ω＼)");
            }
        }

        if (originalName is not null && ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(originalName);
        }

        if (view.IsLoading || P.PriceChecker.IsAnyLoading)
        {
            ImGui.SameLine();
            using var iconFont = ImRaii.PushFont(UiBuilder.IconFont);
            using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourHq);
            ImGui.TextUnformatted($"{(char)FontAwesomeIcon.Spinner}");
        }
    }

    private static void DrawRefreshButton(bool enabled, float size)
    {
        using var disabled = ImRaii.Disabled(!enabled);
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            if (ImGui.Button($"{(char)FontAwesomeIcon.Repeat}##refresh", new Vector2(size, size)))
            {
                P.PriceChecker.RefreshCurrent();
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ImGui.SetTooltip("Refresh (skip cache)");
        }
    }

    private static void DrawHqFilterButton(float size)
    {
        var iconColour = P.Config.UniversalisHqOnly ? Ui.ColourBlue
            : P.Config.FilterHq ? Ui.ColourHq
            : Ui.ColourWhite;

        using (ImRaii.PushFont(UiBuilder.IconFont))
        using (ImRaii.PushColor(ImGuiCol.Text, iconColour))
        {
            if (ImGui.Button($"{(char)FontAwesomeIcon.Splotch}##hq_filter", new Vector2(size, size)))
            {
                if (ImGui.GetIO().KeyCtrl)
                {
                    P.Config.UniversalisHqOnly = !P.Config.UniversalisHqOnly;
                    P.Config.Save();
                    P.PriceChecker.OnQueryConditionChanged();
                }
                else
                {
                    P.Config.FilterHq = !P.Config.FilterHq;
                    P.Config.Save();
                }
            }
        }

        if (ImGui.IsItemHovered())
        {
            var mode = P.Config.UniversalisHqOnly ? "HQ filter: HQ-only request"
                : P.Config.FilterHq ? "HQ filter: local"
                : "HQ filter: off";
            ImGui.SetTooltip($"{mode}\nLClick: local HQ filter (orange)\nCtrl+LClick: HQ-only request (blue)");
        }
    }

    private void DrawTargetSelector(float width, float height, float scale)
    {
        var label = string.IsNullOrEmpty(ActiveTarget) ? "..." : ActiveTarget;
        using (ImRaii.PushStyle(ImGuiStyleVar.ButtonTextAlign, new Vector2(0f, 0.5f)))
        using (ImRaii.PushColor(ImGuiCol.Text, Ui.ColourHq, IsTargetOverridden))
        {
            if (ImGui.Button($"{label}###target_selector", new Vector2(width, height)))
            {
                ImGui.OpenPopup(TargetPopupId);
            }
        }

        var rectMin = ImGui.GetItemRectMin();
        var rectMax = ImGui.GetItemRectMax();
        var arrowSize = 4f * scale;
        var centre = new Vector2(rectMax.X - (10f * scale), (rectMin.Y + rectMax.Y) * 0.5f);
        var arrowColour = ImGui.GetColorU32(ImGuiCol.Text);
        ImGui.GetWindowDrawList().AddTriangleFilled(
            new Vector2(centre.X - arrowSize, centre.Y - (arrowSize * 0.5f)),
            new Vector2(centre.X + arrowSize, centre.Y - (arrowSize * 0.5f)),
            new Vector2(centre.X, centre.Y + (arrowSize * 0.6f)),
            arrowColour);

        if (ImGui.IsItemHovered())
        {
            var defaultText = FormatDefaultScopeTarget();
            var status = IsTargetOverridden ? " (locked)" : "";
            ImGui.SetTooltip($"Target: {label}{status}\nDefault scope: {defaultText}\nLClick a region or DC to pick it, RClick to favourite");
        }

        ImGui.SetNextWindowPos(new Vector2(rectMin.X, rectMax.Y));
        DrawTargetPopup();
    }

    private void DrawResetTargetButton(float size)
    {
        using var disabled = ImRaii.Disabled(!IsTargetOverridden);
        using (ImRaii.PushFont(UiBuilder.IconFont))
        using (ImRaii.PushColor(ImGuiCol.Text, Ui.ColourHq, IsTargetOverridden))
        {
            if (ImGui.Button($"{(char)FontAwesomeIcon.Undo}##reset_target", new Vector2(size, size)))
            {
                SetTargetOverride("");
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ImGui.SetTooltip($"Reset to default scope ({FormatDefaultScopeTarget()})");
        }
    }

    private string FormatDefaultScopeTarget() =>
        string.IsNullOrEmpty(defaultTarget) ? P.Config.DefaultTargetScope.ToString() : defaultTarget;

    private void DrawTargetPopup()
    {
        using var popup = ImRaii.Popup(TargetPopupId);
        if (!popup) return;

        var favourites = P.Config.FavouriteTargets;
        if (favourites.Count > 0)
        {
            foreach (var fav in favourites.ToList())
            {
                DrawTargetLeaf(fav, "fav", prefix: "* ", textColour: IsSelectedTarget(fav) ? Ui.ColourHq : null);
            }

            ImGui.Separator();
        }

        if (!string.IsNullOrEmpty(currentRegionName))
        {
            DrawTargetLeaf(currentRegionName, "cur_reg", tag: "Region");
            DrawTargetLeaf(currentDataCentreName, "cur_dc", tag: "DC");
            DrawTargetLeaf(currentWorldName, "cur_world", tag: "Current", textColour: Ui.ColourHq);
            ImGui.Separator();
        }

        var regions = MarketTargets.RegionGroups;
        var currentRegion = regions.FirstOrDefault(r => MarketTargets.Same(r.Name, currentRegionName));
        if (currentRegion is not null)
        {
            foreach (var dc in currentRegion.DataCentres)
            {
                DrawDataCentreMenu(dc, "cur");
            }

            ImGui.Separator();
        }

        foreach (var region in regions)
        {
            if (currentRegion is not null && region.RegionId == currentRegion.RegionId) continue;

            DrawParentMenu(region.Name, $"{region.Name}##reg_{region.RegionId}", () =>
            {
                foreach (var dc in region.DataCentres)
                {
                    DrawDataCentreMenu(dc, $"r{region.RegionId}");
                }
            });
        }

        if (closeTargetPopup)
        {
            closeTargetPopup = false;
            ImGui.CloseCurrentPopup();
        }
    }

    private void DrawDataCentreMenu(MarketTargets.DataCentreGroup dc, string scopeId)
    {
        DrawParentMenu(dc.Name, $"{dc.Name}##dc_{scopeId}_{dc.Name}", () =>
        {
            foreach (var world in dc.Worlds)
            {
                var isCurrent = MarketTargets.Same(world, currentWorldName);
                DrawTargetLeaf(world, $"w_{scopeId}_{dc.Name}", textColour: isCurrent ? Ui.ColourHq : null);
            }
        });
    }

    // BeginMenu moves into the submenu when open, so track the header rect here
    private void DrawParentMenu(string target, string label, System.Action drawChildren)
    {
        var min = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var spacingY = ImGui.GetStyle().ItemSpacing.Y;

        using (var menu = ImRaii.Menu(label))
        {
            if (menu) drawChildren();
        }

        var max = new Vector2(min.X + width, Math.Max(min.Y + 1f, ImGui.GetCursorScreenPos().Y - spacingY));
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, max))
        {
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                SetTargetOverride(target);
                closeTargetPopup = true;
            }
            else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            {
                ToggleFavourite(target);
            }
        }
    }

    private void DrawTargetLeaf(string target, string scopeId, string prefix = "", string? tag = null, Vector4? textColour = null)
    {
        var isSelected = IsSelectedTarget(target);
        var isFav = IsFavourite(target);
        var effectivePrefix = prefix.Length > 0 ? prefix : isFav ? "* " : "";
        var label = tag is null ? $"{effectivePrefix}{target}" : $"{effectivePrefix}{target}  ";

        using (ImRaii.PushColor(ImGuiCol.Text, textColour ?? default, textColour.HasValue))
        {
            if (ImGui.Selectable($"{label}##{scopeId}_{target}", isSelected, ImGuiSelectableFlags.DontClosePopups))
            {
                SetTargetOverride(target);
                closeTargetPopup = true;
            }
        }

        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            ToggleFavourite(target);
        }

        if (tag is not null)
        {
            var tagWidth = ImGui.CalcTextSize(tag).X;
            ImGui.SameLine();
            var rightX = ImGui.GetWindowContentRegionMax().X - tagWidth;
            if (rightX > ImGui.GetCursorPosX())
            {
                ImGui.SetCursorPosX(rightX);
            }

            using var tagColour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourWhite3);
            ImGui.TextUnformatted(tag);
        }
    }

    private void DrawLeftBody(PriceChecker.CurrentViewState view, float scale, float sectionGap)
    {
        if (!view.HasItem)
        {
            using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourWhite3);
            ImGui.TextWrapped(P.Config.SearchHotkeyEnabled
                ? "Hover an item and press the search hotkey."
                : "Hover an item to search.");
            return;
        }

        if (view.IsLoading)
        {
            using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourWhite3);
            ImGui.TextUnformatted($"Loading ({view.ActiveKey?.Target})...");
            return;
        }

        if (!string.IsNullOrEmpty(view.ErrorMessage))
        {
            using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourCrimson);
            ImGui.TextWrapped(view.ErrorMessage);
            return;
        }

        if (view.Snapshot is not { } snapshot) return;

        var targetMismatch = !MarketTargets.Same(snapshot.Key.Target, ActiveTarget);
        var hqMismatch = snapshot.Key.HqOnly != P.Config.UniversalisHqOnly;
        if (targetMismatch || hqMismatch)
        {
            using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourWhite3);
            var shown = $"{snapshot.Key.Target}{(snapshot.Key.HqOnly ? " (HQ)" : "")}";
            var current = $"{ActiveTarget}{(P.Config.UniversalisHqOnly ? " (HQ)" : "")}";
            ImGui.TextWrapped($"From {shown}, refresh for {current}");
        }

        var availY = ImGui.GetContentRegionAvail().Y;
        if (P.Config.EnableRecentHistory)
        {
            var sellingHeight = Math.Max(20f * scale, (availY - sectionGap) * P.Config.SellingTableRatio);
            DrawListingTable(snapshot, sellingHeight, scale);
            ImGui.Dummy(new Vector2(0, sectionGap));
            DrawHistoryTable(snapshot, Math.Max(20f * scale, ImGui.GetContentRegionAvail().Y), scale);
        }
        else
        {
            DrawListingTable(snapshot, Math.Max(20f * scale, availY), scale);
        }
    }

    private void DrawListingTable(PriceChecker.MarketSnapshot snapshot, float height, float scale)
    {
        using var cellPad = PushTableCellPadding(P.Config.PriceTableCellPaddingOffset, scale);
        const ImGuiTableFlags flags = ImGuiTableFlags.Resizable
            | ImGuiTableFlags.ScrollY
            | ImGuiTableFlags.BordersInnerH
            | ImGuiTableFlags.RowBg
            | ImGuiTableFlags.SizingFixedFit;

        using var table = ImRaii.Table("smb_listings", 4, flags, new Vector2(0, height));
        if (!table) return;

        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Selling", ImGuiTableColumnFlags.WidthFixed, 68f * scale);
        ImGui.TableSetupColumn("Q", ImGuiTableColumnFlags.WidthFixed, 34f * scale);
        ImGui.TableSetupColumn("Total", ImGuiTableColumnFlags.WidthFixed, 76f * scale);
        ImGui.TableSetupColumn("World", ImGuiTableColumnFlags.WidthStretch);

        var alignRight = P.Config.NumbersAlignRight;
        var alignOffset = P.Config.NumberAlignOffset * scale;

        ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
        DrawHeaderCell("Selling", alignRight, alignOffset);
        DrawHeaderCell("Q", alignRight, alignOffset);
        DrawHeaderCell("Total", alignRight, alignOffset);
        DrawHeaderCell("World", false, 0f);

        var listings = snapshot.Listings;
        var filterHq = P.Config.FilterHq;
        var markVendor = P.Config.MarkHigherThanVendor && snapshot.VendorPrice > 0;
        var includeTax = P.Config.TotalIncludeTax;
        var isCrossWorld = snapshot.Response.IsCrossWorld;

        for (var i = 0; i < listings.Count; i++)
        {
            var listing = listings[i];
            if (filterHq && !listing.Hq) continue;

            ImGui.TableNextRow();
            var rowColour = markVendor && listing.PricePerUnit >= snapshot.VendorPrice
                ? Ui.ColourCrimson
                : listing.Hq ? Ui.ColourHq : (Vector4?)null;

            ImGui.TableNextColumn();
            var priceText = listing.PricePerUnit.ToString("N0", CultureInfo.InvariantCulture);
            if (alignRight) AlignRight(priceText, alignOffset);
            using (ImRaii.PushColor(ImGuiCol.Text, rowColour ?? default, rowColour.HasValue))
            {
                if (ImGui.Selectable($"{priceText}##l{i}", selectedListing == i, ImGuiSelectableFlags.SpanAllColumns))
                {
                    selectedListing = i;
                }
            }

            DrawTextCell(listing.Quantity.ToString("N0", CultureInfo.InvariantCulture), alignRight, alignOffset, rowColour);

            var totalPrice = includeTax
                ? ((double)listing.PricePerUnit * listing.Quantity) + listing.Tax
                : (double)listing.PricePerUnit * listing.Quantity;
            DrawTextCell(totalPrice.ToString("N0", CultureInfo.InvariantCulture), alignRight, alignOffset, rowColour);

            DrawTextCell(isCrossWorld ? listing.WorldName : snapshot.Key.Target, false, 0f, null);
        }
    }

    private void DrawHistoryTable(PriceChecker.MarketSnapshot snapshot, float height, float scale)
    {
        using var cellPad = PushTableCellPadding(P.Config.PriceTableCellPaddingOffset, scale);
        const ImGuiTableFlags flags = ImGuiTableFlags.Resizable
            | ImGuiTableFlags.ScrollY
            | ImGuiTableFlags.BordersInnerH
            | ImGuiTableFlags.RowBg
            | ImGuiTableFlags.SizingFixedFit;

        using var table = ImRaii.Table("smb_history", 4, flags, new Vector2(0, height));
        if (!table) return;

        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Sold", ImGuiTableColumnFlags.WidthFixed, 68f * scale);
        ImGui.TableSetupColumn("Q", ImGuiTableColumnFlags.WidthFixed, 34f * scale);
        ImGui.TableSetupColumn("Date", ImGuiTableColumnFlags.WidthFixed, 76f * scale);
        ImGui.TableSetupColumn("World", ImGuiTableColumnFlags.WidthStretch);

        var alignRight = P.Config.NumbersAlignRight;
        var alignOffset = P.Config.NumberAlignOffset * scale;

        ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
        DrawHeaderCell("Sold", alignRight, alignOffset);
        DrawHeaderCell("Q", alignRight, alignOffset);
        DrawHeaderCell("Date", false, 0f);
        DrawHeaderCell("World", false, 0f);

        var entries = snapshot.Entries;
        var filterHq = P.Config.FilterHq;
        var isCrossWorld = snapshot.Response.IsCrossWorld;

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (filterHq && !entry.Hq) continue;

            ImGui.TableNextRow();
            var rowColour = entry.Hq ? Ui.ColourHq : (Vector4?)null;

            ImGui.TableNextColumn();
            var priceText = entry.PricePerUnit.ToString("N0", CultureInfo.InvariantCulture);
            if (alignRight) AlignRight(priceText, alignOffset);
            using (ImRaii.PushColor(ImGuiCol.Text, rowColour ?? default, rowColour.HasValue))
            {
                if (ImGui.Selectable($"{priceText}##h{i}", selectedHistory == i, ImGuiSelectableFlags.SpanAllColumns))
                {
                    selectedHistory = i;
                }
            }

            DrawTextCell(entry.Quantity.ToString("N0", CultureInfo.InvariantCulture), alignRight, alignOffset, rowColour);
            DrawTextCell(DateTimeOffset.FromUnixTimeSeconds(entry.Timestamp).LocalDateTime.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture), false, 0f, rowColour);
            DrawTextCell(isCrossWorld ? entry.WorldName : snapshot.Key.Target, false, 0f, rowColour);
        }
    }

    private void DrawRightPanel(PriceChecker.CurrentViewState view, float scale, float buttonSize, float sectionGap)
    {
        var gap = Math.Max(2f * scale, ImGui.GetStyle().ItemSpacing.X * 0.5f);

        DrawHistoryToggleButton(buttonSize);
        ImGui.SameLine(0, gap);
        DrawBinButton(view, buttonSize);
        ImGui.SameLine(0, gap);
        DrawConfigButton(buttonSize);

        ImGui.Dummy(new Vector2(0, sectionGap));

        var availY = ImGui.GetContentRegionAvail().Y;
        var velocityBandHeight = ImGui.GetTextLineHeight() + (sectionGap * 2f) + (4f * scale);
        var listsHeight = Math.Max(0f, availY - velocityBandHeight);

        if (searchHistoryOpen)
        {
            var worldHeight = listsHeight * P.Config.WorldUpdatedRatio;
            var historyHeight = Math.Max(16f * scale, listsHeight - worldHeight - sectionGap);

            using (var histChild = ImRaii.Child("col_right_history", new Vector2(0, historyHeight), false, ImGuiWindowFlags.HorizontalScrollbar))
            {
                if (histChild)
                {
                    DrawSearchHistory(view);
                }
            }

            ImGui.Dummy(new Vector2(0, sectionGap));
        }

        ImGui.Separator();
        DrawVelocity(view);
        ImGui.Separator();

        DrawWorldUpdatedTable(view, Math.Max(16f * scale, ImGui.GetContentRegionAvail().Y), scale);
    }

    private void DrawHistoryToggleButton(float size)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        using (ImRaii.PushColor(ImGuiCol.Text, searchHistoryOpen ? Ui.ColourHq : Ui.ColourWhite))
        {
            if (ImGui.Button($"{(char)FontAwesomeIcon.List}##toggle_history", new Vector2(size, size)))
            {
                searchHistoryOpen = !searchHistoryOpen;
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Show or hide search history");
        }
    }

    private static void DrawBinButton(PriceChecker.CurrentViewState view, float size)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            if (ImGui.Button($"{(char)FontAwesomeIcon.Trash}##bin", new Vector2(size, size)))
            {
                if (ImGui.GetIO().KeyCtrl)
                {
                    P.PriceChecker.ClearHistory();
                }
                else if (view.HasItem)
                {
                    P.PriceChecker.RemoveItem(view.ItemId);
                }
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("LClick: remove current item from search history\nCtrl+LClick: clear search history and cache");
        }
    }

    private static void DrawConfigButton(float size)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            if (ImGui.Button($"{(char)FontAwesomeIcon.Cog}##config", new Vector2(size, size)))
            {
                P.DrawConfigUI();
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Open settings");
        }
    }

    private static void DrawSearchHistory(PriceChecker.CurrentViewState view)
    {
        foreach (var entry in P.PriceChecker.History)
        {
            var isSelected = view.HasItem && view.ItemId == entry.ItemId;
            P.ItemNameLocaliser.TryGet(entry.ItemId, entry.Name, out var displayName, out var originalName);
            if (ImGui.Selectable($"{displayName}##hist_{entry.ItemId}", isSelected))
            {
                P.PriceChecker.OpenHistory(entry.ItemId);
            }

            if (originalName is not null && ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(originalName);
            }
        }
    }

    private static void DrawVelocity(PriceChecker.CurrentViewState view)
    {
        if (view.Snapshot is not { } snapshot)
        {
            using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourWhite3);
            ImGui.TextUnformatted("-");
            return;
        }

        var response = snapshot.Response;
        ImGui.TextUnformatted(((int)response.Velocity).ToString(CultureInfo.InvariantCulture));
        if (ImGui.IsItemHovered())
        {
            var fetched = snapshot.FetchedAt.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            ImGui.SetTooltip(
                $"Velocity: {response.Velocity:0.##}/day\n"
                + $"NQ: {response.VelocityNq:0.##}, HQ: {response.VelocityHq:0.##}\n"
                + $"For sale: {response.UnitsForSale:N0}\n"
                + $"Average: {response.AveragePrice:N0} {(char)SeIconChar.Gil}\n"
                + $"Fetched: {fetched} ({snapshot.Key.Target})");
        }
    }

    private void DrawWorldUpdatedTable(PriceChecker.CurrentViewState view, float height, float scale)
    {
        using var cellPad = PushTableCellPadding(P.Config.WorldUpdatedCellPaddingOffset, scale);
        const ImGuiTableFlags flags = ImGuiTableFlags.Resizable
            | ImGuiTableFlags.ScrollY
            | ImGuiTableFlags.BordersInnerH
            | ImGuiTableFlags.SizingFixedFit;

        using var table = ImRaii.Table("smb_world_updated", 2, flags, new Vector2(0, height));
        if (!table)
        {
            pendingToggleWorldUpdatedScroll = false;
            return;
        }

        if (pendingToggleWorldUpdatedScroll)
        {
            pendingToggleWorldUpdatedScroll = false;
            var maxScroll = ImGui.GetScrollMaxY();
            if (maxScroll > 0f)
            {
                ImGui.SetScrollY(ImGui.GetScrollY() >= maxScroll - 1f ? 0f : maxScroll);
            }
        }

        var hoursColWidth = ImGui.CalcTextSize("999").X + (8f * scale);
        ImGui.TableSetupColumn("Age", ImGuiTableColumnFlags.WidthFixed, hoursColWidth);
        ImGui.TableSetupColumn("World", ImGuiTableColumnFlags.WidthStretch);

        if (view.Snapshot is not { } snapshot) return;

        var alignOffset = P.Config.NumberAlignOffset * scale;
        foreach (var (world, hours) in snapshot.Response.WorldOutOfDate)
        {
            ImGui.TableNextRow();
            var ageText = hours >= 24 ? $"{hours / 24}d" : hours.ToString(CultureInfo.InvariantCulture);
            DrawTextCell(ageText, alignRight: true, alignOffset, null);
            DrawTextCell(world, alignRight: false, 0f, null);
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip($"{world}: {hours}h ago");
            }
        }
    }

    private static void DrawHeaderCell(string label, bool alignRight, float alignOffset)
    {
        ImGui.TableNextColumn();
        if (alignRight) AlignRight(label, alignOffset);
        using var colour = ImRaii.PushColor(ImGuiCol.Text, Ui.ColourCyan);
        ImGui.TextUnformatted(label);
    }

    private static void DrawTextCell(string text, bool alignRight, float alignOffset, Vector4? colour)
    {
        ImGui.TableNextColumn();
        if (alignRight) AlignRight(text, alignOffset);
        using var col = ImRaii.PushColor(ImGuiCol.Text, colour ?? default, colour.HasValue);
        ImGui.TextUnformatted(text);
    }

    private static void AlignRight(string text, float offsetPx)
    {
        var width = ImGui.CalcTextSize(text).X;
        var startX = ImGui.GetCursorPosX();
        var targetX = startX + ImGui.GetColumnWidth() - width + offsetPx;
        if (targetX > startX)
        {
            ImGui.SetCursorPosX(targetX);
        }
    }

    private static ImRaii.StyleDisposable PushTableCellPadding(Vector2 offset, float scale)
    {
        var basePad = ImGui.GetStyle().CellPadding;
        var pad = new Vector2(
            Math.Max(0f, basePad.X + (offset.X * scale)),
            Math.Max(0f, basePad.Y + (offset.Y * scale)));
        return ImRaii.PushStyle(ImGuiStyleVar.CellPadding, pad);
    }

    private static World? ResolveBaseWorld()
    {
        if (P.Config.OverrideCurrentWorld && MarketTargets.TryResolveWorld(P.Config.OverrideWorld, out var overrideWorld))
        {
            return overrideWorld;
        }

        if (P.IsInGame)
        {
            return Service.PlayerState.CurrentWorld.Value;
        }

        return null;
    }

    private bool IsSelectedTarget(string target) => MarketTargets.Same(target, ActiveTarget);

    private static bool IsFavourite(string target) =>
        P.Config.FavouriteTargets.Any(x => MarketTargets.Same(x, target));

    private static void ToggleFavourite(string target)
    {
        var index = P.Config.FavouriteTargets.FindIndex(x => MarketTargets.Same(x, target));
        if (index >= 0)
        {
            P.Config.FavouriteTargets.RemoveAt(index);
        }
        else
        {
            P.Config.FavouriteTargets.Add(MarketTargets.Resolve(target) ?? target);
        }

        P.Config.Save();
    }

    private static void SearchFromClipboard()
    {
        var raw = ImGui.GetClipboardText() ?? "";
        var trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            Notice.Warning("Clipboard is empty.");
            return;
        }

        if (uint.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedId))
        {
            var row = Data.ItemSheet.GetRowOrDefault(parsedId);
            if (row is { RowId: > 0 } && !row.Value.Name.IsEmpty)
            {
                P.PriceChecker.CheckItem(parsedId);
            }
            else
            {
                Notice.Warning($"Item [{parsedId}] not found.");
            }

            return;
        }

        uint matchedId = 0;
        var matchCount = 0;
        foreach (var item in Data.ItemSheet)
        {
            if (item.Name.IsEmpty) continue;
            if (!string.Equals(item.Name.ToString(), trimmed, StringComparison.OrdinalIgnoreCase)) continue;

            matchedId = item.RowId;
            matchCount++;
            if (matchCount > 1) break;
        }

        if (matchCount == 1)
        {
            P.PriceChecker.CheckItem(matchedId);
        }
        else if (matchCount == 0)
        {
            Notice.Warning($"No item found for \"{trimmed}\".");
        }
        else
        {
            Notice.Warning($"Multiple items named \"{trimmed}\", try copying the item ID.");
        }
    }
}
