using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using DrakeModsLibs.API;
using DrakeModsLibs.Sync;
using DrakeRenameit.Paper.Functionality;
using DrakeRenameit.Paper.Items;
using UnityEngine;

namespace DrakeRenameit;

public static class RenameitConfig
{
    /// <summary>Gameplay sections 01–10: every entry uses <see cref="BindSynced"/> and is covered by <see cref="LockSyncedConfig"/>. Section 11 is client-only.</summary>
    private const int ExpectedSyncedEntryCount = 81;

    internal static ManualLogSource? Log { get; set; }
    // Config file sections use numeric prefixes so Configuration Manager's alphabetical sort matches tab order.
    private const string SectionAdmin = "01 Admin";
    private const string SectionFeatures = "02 Features";
    private const string SectionExclusions = "03 Exclusions";
    private const string SectionCraftedBy = "04 CraftedBy";
    private const string SectionGeneral = "05 General";
    private const string SectionStacks = "06 Stacks";
    private const string SectionUnlockCost = "07 UnlockCost";
    private const string SectionLimits = "08 Limits";
    private const string SectionModifiers = "09 Modifiers";
    private const string SectionPaper = "10 Paper";
    private const string SectionUI = "11 UI-NotSynced";
    // Added in 1.4 after the client-only UI section, so no existing section moves.
    private const string SectionPieces = "12 Pieces";
    private const string SectionAnimals = "13 Animals";
    private const string DisplayAnimals = "Animals";
    private const string SectionBooks = "14 Books";
    private const string DisplayBooks = "Books";

    private const string DisplayAdmin = "Admin";
    private const string DisplayFeatures = "Features";
    private const string DisplayExclusions = "Exclusions";
    private const string DisplayCraftedBy = "Crafted by";
    private const string DisplayGeneral = "General";
    private const string DisplayStacks = "Stacks";
    private const string DisplayUnlockCost = "Unlock cost";
    private const string DisplayLimits = "Limits";
    private const string DisplayModifiers = "Modifiers";
    private const string DisplayUI = "UI-NotSynced";
    private const string DisplayPaper = "Paper";
    private const string DisplayPieces = "Pieces";

    private static readonly DrakeConfigSync _drakeConfigSync = DrakeConfigSync.Create(
        DrakeRenameit.ModName,
        DrakeRenameit.ModName,
        DrakeRenameit.Version);

    private static ConfigEntry<bool> _lockToOwner = default!;
    private static ConfigEntry<bool> _rewriteDescriptionsEnable = default!;
    private static ConfigEntry<bool> _RenameEnable = default!;
    private static ConfigEntry<bool> _nameClaimsOwner = default!;
    private static ConfigEntry<bool> _allowAdminOverride = default!;
    private static ConfigEntry<bool> _allowRenameUnownedItems = default!;
    private static ConfigEntry<int> _nameCharLimit = default!;
    private static ConfigEntry<int> _descCharLimit = default!;
    private static ConfigEntry<int> _craftedByCharLimit = default!;
    private static ConfigEntry<string> _vipList = default!;
    private static ConfigEntry<bool> _configLock = default!;
    private static ConfigEntry<string> _menuHintColor = default!;
    private static ConfigEntry<bool> _useToolkitUi = default!;
    private static ConfigEntry<bool> _showPreviewCard = default!;
    private static ConfigEntry<string> _quickSettingsKey = default!;
    private static ConfigEntry<string> _recentColors = default!;
    private static ConfigEntry<string> _quickNames = default!;
    private static ConfigEntry<bool> _quickNamesEnabled = default!;
    private static ConfigEntry<string> _hoverStyle = default!;
    private static ConfigEntry<bool> _hoverKeyHint = default!;
    private static ConfigEntry<bool> _hoverCrafter = default!;
    private static ConfigEntry<bool> _hoverDescription = default!;
    private static ConfigEntry<bool> _hoverBackdrop = default!;
    private static ConfigEntry<string> _hoverSize = default!;
    private static ConfigEntry<string> _hoverStrength = default!;
    private static ConfigEntry<string> _hoverPosition = default!;
    private static ConfigEntry<string> _excludedNames = default!;
    private static ConfigEntry<string> _excludedCategory = default!;
    private static ConfigEntry<string> _renameAllowlist = default!;
    private static ConfigEntry<bool> _excludeStacks = default!;
    private static ConfigEntry<bool> _vipOnlyOverride = default!;
    private static ConfigEntry<bool> _showDenialUi = default!;
    private static ConfigEntry<bool> _showReason = default!;
    private static ConfigEntry<bool> _separateStacks = default!;
    private static ConfigEntry<bool> _separateStacksHardLock = default!;
    private static ConfigEntry<bool> _craftedByLabelEnabled = default!;
    private static ConfigEntry<bool> _craftedByLabelCustomizable = default!;
    private static ConfigEntry<string> _craftedByAllowedLabels = default!;
    private static ConfigEntry<string> _menuOpenModifier = default!;
    private static ConfigEntry<bool> _logSpam = default!;
    private static ConfigEntry<string> _serverDefaultMenuOpenModifier = default!;
    private static ConfigEntry<bool> _unlockCostEnabled = default!;
    private static ConfigEntry<string> _unlockCost = default!;
    private static ConfigEntry<bool> _unlockCostFreeResources = default!;
    private static ConfigEntry<bool> _showItemStandItemNameWhenNoAccess = default!;
    private static ConfigEntry<bool> _durabilityModifierEnabled = default!;
    private static ConfigEntry<string> _durabilityUnbrokenLabel = default!;
    private static ConfigEntry<string> _durabilityBrokenLabel = default!;
    private static ConfigEntry<string> _durabilityTierModifiers = default!;
    private static ConfigEntry<bool> _paperEnabled = default!;
    private static ConfigEntry<string> _paperName = default!;
    private static ConfigEntry<string> _paperDescription = default!;
    private static ConfigEntry<string> _paperCost = default!;
    private static ConfigEntry<string> _paperCraftingStation = default!;
    private static ConfigEntry<float> _paperScale = default!;
    private static ConfigEntry<bool> _paperMeshLook = default!;
    private static ConfigEntry<string> _paperItemType = default!;
    private static ConfigEntry<int> _blankPaperStackSize = default!;
    private static ConfigEntry<int> _printedPaperStackSize = default!;
    private static ConfigEntry<string> _writtenPaperName = default!;
    private static ConfigEntry<string> _writtenPaperDescription = default!;
    private static ConfigEntry<string> _printedPaperName = default!;
    private static ConfigEntry<string> _printedPaperDescription = default!;
    private static ConfigEntry<bool> _writtenPaperIgnoresRestrictions = default!;
    private static ConfigEntry<bool> _publicRewriteEnabled = default!;
    private static ConfigEntry<bool> _pieceRenameEnabled = default!;
    private static ConfigEntry<bool> _pieceRenameAdminOnly = default!;
    private static ConfigEntry<string> _pieceExcludedNames = default!;
    private static ConfigEntry<string> _pieceExcludedCategory = default!;
    private static ConfigEntry<string> _pieceRenameAllowlist = default!;
    private static ConfigEntry<int> _pieceNameCharLimit = default!;
    private static ConfigEntry<bool> _pieceLockToBuilder = default!;
    private static ConfigEntry<bool> _pieceRequireWardAccess = default!;
    private static ConfigEntry<bool> _pieceSharedEnabled = default!;
    private static ConfigEntry<bool> _mapPinEditEnabled = default!;
    private static ConfigEntry<string> _mapPinEditKey = default!;
    private static ConfigEntry<bool> _animalRenameEnabled = default!;
    private static ConfigEntry<int> _animalNameCharLimit = default!;
    private static ConfigEntry<bool> _animalAllowColour = default!;
    private static ConfigEntry<string> _animalRenameAccess = default!;
    private static ConfigEntry<bool> _animalAllowLock = default!;
    private static ConfigEntry<bool> _paperUseReads = default!;
    private static ConfigEntry<bool> _booksEnabled = default!;
    private static ConfigEntry<string> _bookCost = default!;
    private static ConfigEntry<string> _bookCraftingStation = default!;
    private static ConfigEntry<bool> _shelfAllowNonBooks = default!;
    private static ConfigEntry<bool> _bookReskin = default!;
    private static ConfigEntry<bool> _bookTakeWardAccess = default!;
    private static ConfigEntry<string> _animalLabelStyle = default!;
    private static ConfigEntry<float> _animalLabelScale = default!;
    private static ConfigEntry<string> _pieceCrafterLine = default!;
    private static ConfigEntry<string> _pieceCrafterLineStyle = default!;
    private static ConfigEntry<bool> _showPieceCrafter = default!;
    private static ConfigEntry<bool> _paperPlaceEnabled = default!;
    private static ConfigEntry<bool> _paperTakePublicEnabled = default!;
    private static ConfigEntry<bool> _paperHoldToTake = default!;
    private static ConfigEntry<bool> _paperShowPageText = default!;
    private static ConfigEntry<bool> _paperWallRenameEnabled = default!;
    private static ConfigEntry<bool> _paperRecycleEnabled = default!;
    private static ConfigEntry<bool> _paperRecycleImmutableEnabled = default!;
    private static ConfigEntry<float> _paperDefaultFontSize = default!;
    private static ConfigEntry<bool> _paperDefaultLandscape = default!;
    private static ConfigEntry<bool> _verticalPaperPlaceable = default!;
    private static ConfigEntry<bool> _horizontalPaperPlaceable = default!;
    private static ConfigEntry<bool> _stackPaperPlaceable = default!;
    private static ConfigEntry<string> _blankPaperPlaceOrientation = default!;

    internal const string BlankPlaceVerticalOnly = "Vertical Only";
    internal const string BlankPlaceHorizontalOnly = "Horizontal Only";
    internal const string BlankPlaceBoth = "Both";

    public static bool LockToOwner => _lockToOwner.Value;
    public static int DescCharLimit => _descCharLimit.Value;
    public static bool NameClaimsOwner => _nameClaimsOwner.Value;
    public static bool RewriteDescriptionsEnabled => _rewriteDescriptionsEnable.Value;
    public static bool RenameEnabled => _RenameEnable.Value;
    public static bool CraftedByLabelEnabled => _craftedByLabelEnabled.Value;
    /// <summary>When true, any player who may open the crafted-by editor can pick a tooltip line label from <see cref="CraftedByAllowedLabels"/>. When false, the picker is disabled for non-elevated players (admins/VIPs still can).</summary>
    public static bool CraftedByLabelCustomizable => _craftedByLabelCustomizable.Value;
    /// <summary>Comma- or semicolon-separated tooltip prefixes (text before “: name”). The first entry is the default (vanilla localized line); additional entries are stored on the item when chosen.</summary>
    public static string CraftedByAllowedLabels => _craftedByAllowedLabels.Value;
    /// <summary>When true, stacks with no crafter/owner may be edited (picked up, spawned, loot, raw resources).</summary>
    public static bool AllowRenameUnownedItems => _allowRenameUnownedItems.Value;
    public static bool AllowAdminOverride => _allowAdminOverride.Value;
    public static int NameCharLimit => _nameCharLimit.Value;
    public static int CraftedByCharLimit => _craftedByCharLimit.Value;
    public static string VipList => _vipList.Value;

    /// <summary>Server/host only: replace synced <see cref="VipList"/> and push to clients via ServerSync.</summary>
    internal static void SetSyncedVipList(string commaSeparatedEntries)
    {
        if (_vipList == null)
            return;

        _vipList.Value = commaSeparatedEntries ?? "";
    }

    /// <summary>When true, only Valheim server admins can edit synced config (including <see cref="VipList"/>). Keep enabled on public servers.</summary>
    public static bool LockSyncedConfig => _configLock.Value;
    public static string MenuHintColor => _menuHintColor.Value;

    /// <summary>Use the new UI Toolkit Item Workshop panel for the Rename tab instead of the wood popups. Per-client.</summary>
    public static bool UseToolkitUi => _useToolkitUi.Value;

    // ---- World hover text (what you see looking at an item on the ground or on a stand). All per-client.

    /// <summary>"Vanilla" (untouched), "Minimal" (name + quiet key hint) or "Detailed" (adds description and crafter).</summary>
    public static string HoverStyle
    {
        get => PickHover(_hoverStyle.Value, "Vanilla", "Minimal", "Detailed");
        set => _hoverStyle.Value = value;
    }

    public static bool HoverKeyHint { get => _hoverKeyHint.Value; set => _hoverKeyHint.Value = value; }
    public static bool HoverCrafter { get => _hoverCrafter.Value; set => _hoverCrafter.Value = value; }
    public static bool HoverDescription { get => _hoverDescription.Value; set => _hoverDescription.Value = value; }
    /// <summary>A light see-through dark box behind the hover text.</summary>
    public static bool HoverBackdrop { get => _hoverBackdrop.Value; set => _hoverBackdrop.Value = value; }

    /// <summary>"S", "M" or "L".</summary>
    public static string HoverSize
    {
        get => PickHover(_hoverSize.Value, "M", "S", "L");
        set => _hoverSize.Value = value;
    }

    /// <summary>"Light", "Normal" or "Bold": how strong (opaque) the text is.</summary>
    public static string HoverStrength
    {
        get => PickHover(_hoverStrength.Value, "Normal", "Light", "Bold");
        set => _hoverStrength.Value = value;
    }

    /// <summary>"Under" the crosshair or "Beside" it.</summary>
    public static string HoverPosition
    {
        get => PickHover(_hoverPosition.Value, "Under", "Beside");
        set => _hoverPosition.Value = value;
    }

    /// <summary>Case-insensitive match against the allowed values; the first allowed value when it doesn't match (a mistyped config).</summary>
    static string PickHover(string? value, params string[] allowed)
    {
        foreach (var option in allowed)
            if (string.Equals(option, value?.Trim(), StringComparison.OrdinalIgnoreCase))
                return option;
        return allowed[0];
    }

    /// <summary>
    /// Shortcut that opens Quick Settings when you are not looking at an item: modifiers held, then the last key pressed
    /// (<c>Shift+F1</c>). Empty turns it off. Per-client; the Quick Settings menu has a Change button.
    /// </summary>
    public static string QuickSettingsKey
    {
        get => _quickSettingsKey.Value ?? "";
        set => _quickSettingsKey.Value = value;
    }

    /// <summary>Colours picked with the colour picker, newest first, comma separated (<c>#rrggbb</c>). Per-client.</summary>
    public static string RecentColors
    {
        get => _recentColors.Value ?? "";
        set => _recentColors.Value = value;
    }

    /// <summary>Names you saved before, offered as suggestions under the Name fields (see <c>NameLibrary</c>). Per-client.</summary>
    public static string QuickNames
    {
        get => _quickNames.Value ?? "";
        set => _quickNames.Value = value;
    }

    /// <summary>Suggest your earlier names as you type in a Name field, and remember the ones you save. Per-client.</summary>
    public static bool QuickNamesEnabled => _quickNamesEnabled.Value;

    /// <summary>Show the floating item preview beside the Workshop window. Per-client; the window's cog menu flips it.</summary>
    public static bool ShowPreviewCard
    {
        get => _showPreviewCard.Value;
        set => _showPreviewCard.Value = value;
    }
    public static string ExcludedNames => _excludedNames.Value;
    public static string ExcludedCategory => _excludedCategory.Value;
    /// <summary>Comma-separated internal item ids (<c>m_shared.m_name</c>) that may always be renamed.</summary>
    public static string RenameAllowlist => _renameAllowlist.Value;
    /// <summary>When true, non-elevated players cannot rename, edit description, or crafted-by for items with vanilla stack limits &gt; 1 (<c>m_maxStackSize &gt; 1</c>). Overrides by admins/VIPs apply when <see cref="AllowAdminOverride"/> is on. Separate from <see cref="SeparateStacks"/> / <see cref="SeparateStacksHardLock"/>.</summary>
    public static bool ExcludeStacks => _excludeStacks.Value;
    public static bool VipOnlyOverride => _vipOnlyOverride.Value;
    /// <summary>
    /// When true, access denials (not owner, excluded, feature off, etc.) show red menu hints, tooltip lines, and center messages.
    /// Does not affect unlock-cost prompts, inventory placement errors, or validation messages.
    /// </summary>
    public static bool ShowDenialUi => _showDenialUi.Value;
    public static bool ShowReason => _showReason.Value;
    public static bool SeparateStacks => _separateStacks.Value;

    /// <summary>
    /// When <see cref="SeparateStacks"/> is on: if true, mismatched Drake identities never merge (pickup or drag).
    /// If false, auto pickup still keeps stacks separate, but you can drag-merge mismatched stacks in one step (no dialog).
    /// </summary>
    public static bool SeparateStacksHardLock => _separateStacksHardLock.Value;

    /// <summary>Server-synced default for menu keys when the local <c>MenuOpenModifier</c> entry is empty (modpack compatibility).</summary>
    public static string ServerDefaultMenuOpenModifier => _serverDefaultMenuOpenModifier.Value;

    /// <summary>
    /// Keys held + right-click open the Drake action menu. Uses the local UI entry when set; otherwise <see cref="ServerDefaultMenuOpenModifier"/>.
    /// Examples: Shift, Ctrl, Alt, Shift+Alt, F1. Use None for right-click only.
    /// </summary>
    public static string MenuOpenModifier =>
        string.IsNullOrWhiteSpace(_menuOpenModifier.Value)
            ? _serverDefaultMenuOpenModifier.Value
            : _menuOpenModifier.Value;

    /// <summary>Per-client verbose BepInEx logging (permission traces, localization load details). Not server-synced.</summary>
    public static bool LogSpam => _logSpam != null && _logSpam.Value;

    internal static void VerboseDebug(string message)
    {
        if (LogSpam)
            Log?.LogDebug(message);
    }

    internal static void VerboseInfo(string message)
    {
        if (LogSpam)
            Log?.LogInfo(message);
    }

    internal static void VerboseWarning(string message)
    {
        if (LogSpam)
            Log?.LogWarning(message);
    }

    /// <summary>When true (and <see cref="UnlockCost"/> parses to at least one item), a stack must be unlocked once before rename/description/crafted-by edits. Admins/VIPs still bypass when <see cref="AllowAdminOverride"/> applies.</summary>
    public static bool UnlockCostEnabled => _unlockCostEnabled.Value;

    /// <summary>Comma- or semicolon-separated list: <c>ItemPrefabName:amount</c> (e.g. <c>Coins:4</c>, <c>Coal:10</c>) or <c>$item_token:amount</c>. Resolved via the game ObjectDB when running.</summary>
    public static string UnlockCost => _unlockCost.Value;

    /// <summary>When true, resource items (<c>ItemType.Material</c>: Wood, Coal, Stone, ores...) never need the unlock cost. Paper is always exempt regardless of this setting.</summary>
    public static bool UnlockCostFreeResources => _unlockCostFreeResources.Value;

    /// <summary>
    /// When true, item stands in warded/private areas keep the "no access" line, but also show the stand's item name on the hover label.
    /// This is purely a display/label convenience and does not change permissions.
    /// </summary>
    public static bool ShowItemStandItemNameWhenNoAccess => _showItemStandItemNameWhenNoAccess.Value;

    /// <summary>When true, a durability tier label is prepended to item display names (inventory, hover, HUD) for items with max durability &gt; 0.</summary>
    public static bool DurabilityModifierEnabled => _durabilityModifierEnabled.Value;

    /// <summary>Label at full durability (~100%). May include rich-text color tags.</summary>
    public static string DurabilityUnbrokenLabel => _durabilityUnbrokenLabel.Value;

    /// <summary>Label only when the item is at 0 durability (broken in-game, unusable until repaired). Not used for merely worn items.</summary>
    public static string DurabilityBrokenLabel => _durabilityBrokenLabel.Value;

    /// <summary>
    /// In-between wear tiers only: <c>{Rusty,0.2},{Tarnished,0.6}</c> — fraction 0–1 or percent &gt; 1. When current/max is at or below a threshold, the first matching tier (lowest threshold first) wins.
    /// Durability above the highest tier but below full gets no extra label.
    /// </summary>
    public static string DurabilityTierModifiers => _durabilityTierModifiers.Value;

    /// <summary>When true, the Piece of Paper recipe is craftable (prefab is always registered for clients).</summary>
    public static bool PaperEnabled => _paperEnabled.Value;

    /// <summary>Default display name for blank Piece of Paper (server-synced; feeds localization token).</summary>
    public static string PaperName => _paperName.Value;

    /// <summary>Default description for blank Piece of Paper (server-synced; feeds localization token).</summary>
    public static string PaperDescription => _paperDescription.Value;

    /// <summary>
    /// True while a paper text setting is empty or still its shipped default: then each language uses its own translation.
    /// A server that sets its own text gets that text in every language. which = name, desc, writtenName, writtenDesc, printedName, printedDesc.
    /// </summary>
    internal static bool PaperTextIsDefault(string which)
    {
        var entry = which switch
        {
            "name" => _paperName,
            "desc" => _paperDescription,
            "writtenName" => _writtenPaperName,
            "writtenDesc" => _writtenPaperDescription,
            "printedName" => _printedPaperName,
            "printedDesc" => _printedPaperDescription,
            _ => null
        };
        if (entry == null)
            return true;
        var value = entry.Value?.Trim() ?? "";
        return value.Length == 0 || string.Equals(value, (entry.DefaultValue as string)?.Trim(), StringComparison.Ordinal);
    }

    /// <summary>Comma- or semicolon-separated <c>PrefabName:amount</c> recipe cost for Piece of Paper (same format as <see cref="UnlockCost"/>).</summary>
    public static string PaperCost => _paperCost.Value;

    /// <summary>Crafting station prefab name for Piece of Paper. Empty = craft anywhere (inventory).</summary>
    public static string PaperCraftingStation => _paperCraftingStation.Value;

    /// <summary>
    /// World/visual size multiplier for paper sheets (1 = US Letter meters). Applied when items/pieces register.
    /// </summary>
    public static float PaperScale => Math.Max(0.25f, Math.Min(5f, _paperScale.Value));

    /// <summary>Low-poly 3D sheet (Valheim look) instead of the flat sprite. Applied when items/pieces register.</summary>
    public static bool PaperMeshLook => _paperMeshLook.Value;
    /// <summary>Use on a Written or Printed Page reads it (a one-page reader with Edit and Place). Off: Use places it, as before. Per-client.</summary>
    public static bool PaperUseReads => _paperUseReads.Value;

    /// <summary>Vanilla <see cref="ItemDrop.ItemData.ItemType"/> for Piece of Paper (<c>Material</c> or <c>Misc</c>).</summary>
    public static string PaperItemType => _paperItemType.Value;

    /// <summary>Max stack size for blank Piece of Paper (Written Page is always 1).</summary>
    public static int BlankPaperStackSize => Math.Max(1, _blankPaperStackSize.Value);

    /// <summary>Max stack size for Printed Page copies (default 50).</summary>
    public static int PrintedPaperStackSize =>
        Math.Max(1, Math.Min(100, _printedPaperStackSize?.Value ?? 50));

    /// <summary>Default display name for Written Page.</summary>
    public static string WrittenPaperName => _writtenPaperName.Value;

    /// <summary>Default description for Written Page.</summary>
    public static string WrittenPaperDescription => _writtenPaperDescription.Value;

    /// <summary>Default display name for Printed Page.</summary>
    public static string PrintedPaperName =>
        _printedPaperName?.Value ?? "Printed Page";

    /// <summary>Default description for Printed Page.</summary>
    public static string PrintedPaperDescription =>
        _printedPaperDescription?.Value ?? "A printed copy of a written page.";

        /// <summary>When true, Written Page name/desc ignore feature-off / exclusions / ExcludeStacks (ownership + Shared still apply).</summary>
    public static bool WrittenPaperIgnoresRestrictions => _writtenPaperIgnoresRestrictions.Value;

    /// <summary>When true, items with <c>Drake_PublicRewrite</c> allow non-owners to edit name/description.</summary>
    public static bool PublicRewriteEnabled => _publicRewriteEnabled.Value;

    // --- 14 Books ---

    /// <summary>Books (item, reader, hammer piece, shelves). Off hides every book recipe, piece and window. Applied when items register.</summary>
    public static bool BooksEnabled => _booksEnabled.Value;
    /// <summary>Recipe for one book: PrefabName:amount list, same format as PaperCost.</summary>
    public static string BookCost => _bookCost.Value;
    public static string BookCraftingStation => _bookCraftingStation.Value;
    /// <summary>Whether any shelf on the server may hold things other than books (each shelf's owner still has to allow it).</summary>
    public static bool ShelfAllowNonBooks => _shelfAllowNonBooks.Value;
    /// <summary>Whether ReskinIt may restyle books (icon, model, tint). Off by default: a book's look is its cover. Applied at start-up.</summary>
    public static bool BookReskin => _bookReskin.Value;
    /// <summary>Hold Use on a placed book takes it for the placer, and also for anyone the ward there lets in (on by default).</summary>
    public static bool BookTakeWardAccess => _bookTakeWardAccess.Value;

    // --- 12 Pieces (rename placed pieces, 1.4) ---

    /// <summary>Shift+Use on a placed piece (chest, station, door, …) gives it a custom hover name. Off also hides existing names.</summary>
    public static bool PieceRenameEnabled => _pieceRenameEnabled.Value;
    /// <summary>Only admins/VIP (with AllowAdminOverride) may rename pieces.</summary>
    public static bool PieceRenameAdminOnly => _pieceRenameAdminOnly.Value;
    /// <summary>Pieces that cannot be renamed: prefab name, <c>$piece_</c> token or the name players see.</summary>
    public static string PieceExcludedNames => _pieceExcludedNames.Value;
    /// <summary>Piece categories that cannot be renamed: build-menu categories or Chest, Door, Bed, Station, Smelter, Cooking, Portal, Ward, Seat.</summary>
    public static string PieceExcludedCategory => _pieceExcludedCategory.Value;
    /// <summary>Pieces that may be renamed even when PieceExcludedNames / PieceExcludedCategory match.</summary>
    public static string PieceRenameAllowlist => _pieceRenameAllowlist.Value;
    public static int PieceNameCharLimit => Math.Max(1, _pieceNameCharLimit.Value);
    /// <summary>Only the builder may rename (or anyone, on a piece the builder marked Shared). Off: anyone allowed by the ward rule.</summary>
    public static bool PieceLockToBuilder => _pieceLockToBuilder.Value;
    /// <summary>Renaming needs access in the wards covering the piece.</summary>
    public static bool PieceRequireWardAccess => _pieceRequireWardAccess.Value;
    /// <summary>Builders may mark a piece Shared so others can rename it.</summary>
    public static bool PieceSharedEnabled => _pieceSharedEnabled.Value;

    /// <summary>Modifier + click on a map pin opens the pin editor (name with colours, tint, icon, remove). Per-client.</summary>
    public static bool MapPinEditEnabled => _mapPinEditEnabled.Value;

    /// <summary>The key held while clicking a pin to edit it: Shift (default), Ctrl, Alt or None (a plain click). Per-client.</summary>
    public static string MapPinEditKey
    {
        get
        {
            var key = (_mapPinEditKey.Value ?? "Shift").Trim();
            return key.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ? "Ctrl"
                : key.Equals("Alt", StringComparison.OrdinalIgnoreCase) ? "Alt"
                : key.Equals("None", StringComparison.OrdinalIgnoreCase) ? "None"
                : "Shift";
        }
    }

    /// <summary>Tamed animals get the rename window (Shift+Use) instead of vanilla's 10-character box.</summary>
    public static bool AnimalRenameEnabled => _animalRenameEnabled.Value;

    /// <summary>Max visible characters in an animal name (colour tags not counted). Vanilla allows 10.</summary>
    public static int AnimalNameCharLimit => Math.Max(1, _animalNameCharLimit.Value);

    /// <summary>When false, colour and style tags in animal names are stripped (by the window and by the animal's owner).</summary>
    public static bool AnimalAllowColour => _animalAllowColour.Value;

    /// <summary>Who may rename an animal: Anyone (vanilla), Namer (only whoever named it first, once named) or Admin.</summary>
    public static string AnimalRenameAccess => _animalRenameAccess.Value ?? "Anyone";

    /// <summary>The player who named an animal may lock its name so nobody else can change it.</summary>
    public static bool AnimalAllowLock => _animalAllowLock.Value;

    /// <summary>"Improved" draws animal name labels bigger with the name's colours; "Vanilla" leaves the label alone. Per-client.</summary>
    public static string AnimalLabelStyle => _animalLabelStyle.Value ?? "Improved";

    /// <summary>Size of the Improved animal label compared with vanilla (1 = same). Per-client.</summary>
    public static float AnimalLabelScale => Mathf.Clamp(_animalLabelScale.Value, 0.5f, 3f);

    /// <summary>Server setting for the builder line on renamed pieces: Off, On (player may turn it off) or Forced.</summary>
    public static string PieceCrafterLine => _pieceCrafterLine.Value ?? "On";

    /// <summary>"Crafted by" or "Built by".</summary>
    public static string PieceCrafterLineStyle =>
        string.Equals(_pieceCrafterLineStyle.Value, "Built by", StringComparison.OrdinalIgnoreCase) ? "Built by" : "Crafted by";

    /// <summary>This player's choice when the server says On. Per-client.</summary>
    public static bool ShowPieceCrafter
    {
        get => _showPieceCrafter.Value;
        set => _showPieceCrafter.Value = value;
    }

    /// <summary>True when the builder line should show for this player.</summary>
    public static bool PieceCrafterLineShown
    {
        get
        {
            var mode = PieceCrafterLine;
            if (string.Equals(mode, "Forced", StringComparison.OrdinalIgnoreCase))
                return true;
            return string.Equals(mode, "On", StringComparison.OrdinalIgnoreCase) && _showPieceCrafter.Value;
        }
    }

    /// <summary>When true, Blank/Written paper can open place-mode and pin notes in the world.</summary>
    public static bool PaperPlaceEnabled => _paperPlaceEnabled.Value;

    /// <summary>
    /// When true, a ward-permitted player can Shift+Use a pinned Written Page so anyone may take it.
    /// Placement and hammer-remove still require ward access. Default on.
    /// </summary>
    public static bool PaperTakePublicEnabled => _paperTakePublicEnabled.Value;

    /// <summary>
    /// When true, pinned Written Pages require hold-Use to take (same as vanilla item stands).
    /// Tap does nothing; Shift+Use edit / Make public unchanged. Default on.
    /// </summary>
    public static bool PaperHoldToTake =>
        _paperHoldToTake == null || _paperHoldToTake.Value;

    /// <summary>
    /// Spike: when true, pinned Written Page pieces show the custom description as wrapping
    /// ink on blank parchment. Inventory / floor drops keep scribbles. Default on this branch.
    /// </summary>
    public static bool PaperShowPageText => _paperShowPageText != null && _paperShowPageText.Value;

    /// <summary>
    /// When true, Shift+Use on a pinned Written Page opens Rename|Paper tabs instead of
    /// Make public. Make public lives on the Paper tab. Default on this branch.
    /// </summary>
    public static bool PaperWallRenameEnabled =>
        _paperWallRenameEnabled != null && _paperWallRenameEnabled.Value;

    /// <summary>
    /// When true, Paper tab can recycle an owned/Shared Written Page back to blank (free, with confirm).
    /// Printed / immutable copies need <see cref="PaperRecycleImmutableEnabled"/>. Default on.
    /// </summary>
    public static bool PaperRecycleEnabled =>
        _paperRecycleEnabled == null || _paperRecycleEnabled.Value;

    /// <summary>
    /// When true (and <see cref="PaperRecycleEnabled"/>), Printed / immutable copy stacks can be recycled.
    /// Default false — recycling prints was deliberately off.
    /// </summary>
    public static bool PaperRecycleImmutableEnabled =>
        _paperRecycleImmutableEnabled != null && _paperRecycleImmutableEnabled.Value;

    /// <summary>Default on-page ink size as a page-height fraction (levels 1–7). Legacy absolute values migrate.</summary>
    public static float PaperDefaultFontSize
    {
        get
        {
            var v = _paperDefaultFontSize != null ? _paperDefaultFontSize.Value : PaperFontScale.LevelToSize(3);
            return PaperFontScale.NormalizeStored(v);
        }
    }

    /// <summary>Default landscape text layout when a note has no ZDO override.</summary>
    public static bool PaperDefaultLandscape =>
        _paperDefaultLandscape != null && _paperDefaultLandscape.Value;

    /// <summary>Hammer piece: blank sheet upright on a wall. Default on. Prefab still exists for written notes if off.</summary>
    public static bool VerticalPaperPlaceable => _verticalPaperPlaceable.Value;

    /// <summary>Hammer piece: blank sheet laid flat. Default on.</summary>
    public static bool HorizontalPaperPlaceable => _horizontalPaperPlaceable.Value;

    /// <summary>Hammer piece: blank paper stack. Default on.</summary>
    public static bool StackPaperPlaceable => _stackPaperPlaceable.Value;

    /// <summary>Hotbar place for blank Piece of Paper: vertical only, horizontal only, or both (toggle).</summary>
    public static string BlankPaperPlaceOrientation =>
        NormalizeBlankPlaceOrientation(_blankPaperPlaceOrientation?.Value);

    public static bool BlankPaperPlaceVertical =>
        BlankPaperPlaceOrientation is BlankPlaceVerticalOnly or BlankPlaceBoth;

    public static bool BlankPaperPlaceHorizontal =>
        BlankPaperPlaceOrientation is BlankPlaceHorizontalOnly or BlankPlaceBoth;

    /// <summary>Raised when a hammer paper piece placeable flag changes (including server sync).</summary>
    internal static event Action? HammerPaperPlaceableChanged;

    /// <summary>Wall/flat toggle (tooltip and Use-again) only when both orientations are allowed.</summary>
    public static bool BlankPaperPlaceCanToggle =>
        BlankPaperPlaceOrientation == BlankPlaceBoth;

    internal static string NormalizeBlankPlaceOrientation(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return BlankPlaceBoth;

        var t = raw!.Trim();
        if (t.Equals(BlankPlaceVerticalOnly, StringComparison.OrdinalIgnoreCase) ||
            t.Equals("VerticalOnly", StringComparison.OrdinalIgnoreCase) ||
            t.Equals("Vertical", StringComparison.OrdinalIgnoreCase))
            return BlankPlaceVerticalOnly;

        if (t.Equals(BlankPlaceHorizontalOnly, StringComparison.OrdinalIgnoreCase) ||
            t.Equals("HorizontalOnly", StringComparison.OrdinalIgnoreCase) ||
            t.Equals("Horizontal", StringComparison.OrdinalIgnoreCase))
            return BlankPlaceHorizontalOnly;

        return BlankPlaceBoth;
    }

    /// <summary>Parsed <see cref="CraftedByAllowedLabels"/>; first entry is always the “use game default line” option in the UI.</summary>
    public static List<string> GetCraftedByAllowedLabelsList()
    {
        var raw = _craftedByAllowedLabels.Value;
        if (string.IsNullOrWhiteSpace(raw))
            return new List<string> { "Crafted By", "Belongs To", "Return to" };

        var parts = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToList();
        if (parts.Count == 0)
            return new List<string> { "Crafted By", "Belongs To", "Return to" };

        var deduped = new List<string>();
        foreach (var p in parts)
        {
            if (deduped.Exists(x => string.Equals(x, p, StringComparison.Ordinal)))
                continue;
            deduped.Add(p);
        }

        return deduped;
    }

    public static void Bind(ConfigFile config)
    {
        // --- Admin ---
        _allowAdminOverride = _drakeConfigSync.BindSynced(config, 
            SectionAdmin, DisplayAdmin,
            "AllowAdminOverride",
            true,
            "If enabled, Valheim server admins and VIP list / API users may bypass ownership, exclusions, and most per-item blocks (still respects Features toggles unless elevated logic applies). Does NOT grant Valheim admin commands.");

        _configLock = _drakeConfigSync.BindSynced(config, 
            SectionAdmin, DisplayAdmin,
            "LockSyncedConfig",
            true,
            "When true, only Valheim server admins can change synced gameplay settings (sections 01–09 and 11 Paper). Clients cannot push config edits to the server. UI section (10) stays per-client. Strongly recommended for public servers.");
        _drakeConfigSync.AddLockingConfigEntry(_configLock);

        _vipList = _drakeConfigSync.BindSynced(config, 
            SectionAdmin, DisplayAdmin,
            "VipList",
            "",
            "Comma- or semicolon-separated character names and/or platform user IDs (Steam ID / GetPlayerID — same as adminlist.txt IDs). Server-synced cfg only. VIP list API results are kept in memory separately and are not written here. Grants mod bypass only, not Valheim admin.");

        _vipOnlyOverride = _drakeConfigSync.BindSynced(config, 
            SectionAdmin, DisplayAdmin,
            "VipOnlyOverride",
            false,
            "If true (and AdminOverride is on), only VIP list / AddVIP API users are treated as elevated for bypassing rules—Valheim server admin is NOT. Useful for testing VIP behavior locally. If false, Valheim admin OR VIP is elevated.");

        // --- Features (rename / description / crafted-by toggles) ---
        _RenameEnable = _drakeConfigSync.BindSynced(config, 
            SectionFeatures, DisplayFeatures,
            "RenameEnabled",
            true,
            "If enabled, players may edit item display names (subject to all other rules). Turn off to freeze names on new edits while leaving descriptions/crafted-by alone.");

        _rewriteDescriptionsEnable = _drakeConfigSync.BindSynced(config, 
            SectionFeatures, DisplayFeatures,
            "RewriteDescriptionsEnabled",
            true,
            "If enabled, players may edit item descriptions. Turn off to pre-place lore text and block further description changes.");

        _craftedByLabelEnabled = _drakeConfigSync.BindSynced(config, 
            SectionFeatures, DisplayFeatures,
            "CraftedByLabelEnabled",
            true,
            "If true, players may set a display-only override for the crafted-by line (real crafter id/name unchanged).");

        _publicRewriteEnabled = _drakeConfigSync.BindSynced(config,
            SectionFeatures, DisplayFeatures,
            "PublicRewriteEnabled",
            true,
            "If true, items flagged Shared (Drake_PublicRewrite) allow non-owners to edit name and description. Crafted-by is never opened by this flag. Default on.");

        // --- Exclusions ---
        _excludedNames = _drakeConfigSync.BindSynced(config, 
            SectionExclusions, DisplayExclusions,
            "ExcludedNames",
            "",
            "Comma-separated entries: Jotunn Token ($item_...) OR Item spawn name (AxeStone) OR English display name. Admins/VIP ignore when AdminOverride is on. See ExcludedCategory and RenameAllowlist.");

        _excludedCategory = _drakeConfigSync.BindSynced(config, 
            SectionExclusions, DisplayExclusions,
            "ExcludedCategory",
            "",
            "Comma-separated category tokens (non-elevated players). Examples: Swords,Armor,Material,Bows. Reference file: BepInEx/config/<mod GUID>/ExcludedCategoryReference.txt on first run or version change.");

        _renameAllowlist = _drakeConfigSync.BindSynced(config, 
            SectionExclusions, DisplayExclusions,
            "RenameAllowlist",
            "",
            "Comma-separated entries (same format as ExcludedNames). When RenameEnabled / RewriteDescriptionsEnabled are ON, these items bypass ExcludedNames, ExcludedCategory, ExcludeStacks, and the unowned (AllowRenameUnownedItems) rule. Does NOT bypass global Features toggles when those are off. Does not bypass LockToOwner.");

        // --- Crafted by labels ---
        _craftedByLabelCustomizable = _drakeConfigSync.BindSynced(config, 
            SectionCraftedBy, DisplayCraftedBy,
            "LabelCustomizable",
            true,
            "If true, players who can edit crafted-by may choose a tooltip line label from AllowedLabels. If false, the label picker is greyed out for normal players (default line only) while admins/VIPs can still change it.");

        _craftedByAllowedLabels = _drakeConfigSync.BindSynced(config, 
            SectionCraftedBy, DisplayCraftedBy,
            "AllowedLabels",
            "Crafted By, Belongs To, Return to",
            "Comma- or semicolon-separated labels shown before the crafter name (e.g. “Belongs To: Name”). The first entry is the default (vanilla localized crafted-by line when that option is selected).");

        // --- General (ownership & behavior) ---
        _lockToOwner = _drakeConfigSync.BindSynced(config, 
            SectionGeneral, DisplayGeneral,
            "LockToOwner",
            true,
            "If true, only the crafter/owner can rename the item, edit its description, or crafted-by display. Items with no crafter (unowned stacks) are not locked until someone claims them (NameClaimsOwner) or the item is crafted.");

        _nameClaimsOwner = _drakeConfigSync.BindSynced(config, 
            SectionGeneral, DisplayGeneral,
            "NameClaimsOwner",
            true,
            "If true, renaming an unowned item assigns ownership to the renamer. Used with LockToOwner: the first successful rename on an unclaimed stack makes you the owner.");

        _allowRenameUnownedItems = _drakeConfigSync.BindSynced(config, 
            SectionGeneral, DisplayGeneral,
            "AllowRenameUnownedItems",
            true,
            "If true, unowned items may be renamed or given a description/crafted-by display. Unowned means no crafter id and no crafter name — e.g. picked up from the world, spawned (console/admin), loot drops, and uncrafted resource stacks. When false, those stacks are blocked unless on RenameAllowlist. Not the same as ExcludedCategory Material (that blocks by item type even when crafted). When false, NameClaimsOwner cannot claim those stacks.");

        _showDenialUi = _drakeConfigSync.BindSynced(config, 
            SectionGeneral, DisplayGeneral,
            "ShowDenialUi",
            true,
            "If true, access denials (not your item, excluded, rename disabled, etc.) show a red strikethrough menu hint, denial lines in tooltips, and a center message when modifier+right-click cannot open the menu. If false, those access cues are hidden. Unlock-cost, not-in-inventory, and empty-field errors are unchanged. Server-synced.");

        _showReason = _drakeConfigSync.BindSynced(config, 
            SectionGeneral, DisplayGeneral,
            "ShowReason",
            false,
            "If true, denial text (when ShowDenialUi is on) uses specific reasons (ownership, exclusion, unowned, etc.). If false, generic messages only. Has no effect when ShowDenialUi is off. Server-synced.");

        _showItemStandItemNameWhenNoAccess = _drakeConfigSync.BindSynced(config, 
            SectionGeneral, DisplayGeneral,
            "ShowItemStandItemNameWhenNoAccess",
            true,
            "If true, item stands inside warded/private areas still show 'no access' but also append the stand's current item name to the hover label (display only; permissions unchanged).");

        _serverDefaultMenuOpenModifier = _drakeConfigSync.BindSynced(config, 
            SectionGeneral, DisplayGeneral,
            "ServerDefaultMenuOpenModifier",
            "Shift",
            "Default keys for opening the Renameit menu when a player's local MenuOpenModifier (section 11 UI-NotSynced) is empty. Set on the server/modpack for compatibility (e.g. None if another mod uses Shift). Non-empty local MenuOpenModifier always overrides on that client.");

        // --- Stacks (merge rules, stackable edit block) ---
        _separateStacks = _drakeConfigSync.BindSynced(config, 
            SectionStacks, DisplayStacks,
            "SeparateStacks",
            true,
            "If true, stacks only combine when Drake custom name, description, and crafted-by display match (same identity). Renamed or customized stacks no longer absorb mismatched pickups automatically.");

        _separateStacksHardLock = _drakeConfigSync.BindSynced(config, 
            SectionStacks, DisplayStacks,
            "SeparateStacksHardLock",
            false,
            "Only applies when SeparateStacks is on. If true, mismatched stacks never merge — including manual drags. If false, auto pickup still will not combine mismatched stacks, but you can drag one stack onto another to merge immediately (target stack keeps its custom data).");

        _excludeStacks = _drakeConfigSync.BindSynced(config, 
            SectionStacks, DisplayStacks,
            "ExcludeStacks",
            false,
            "When true, non-elevated players cannot rename, change descriptions, or edit crafted-by on stackable vanilla items (m_maxStackSize > 1). Admins/VIPs override when AllowAdminOverride is on. Items on RenameAllowlist bypass this. Does not change SeparateStacks merge behavior.");

        // --- Unlock cost (per-stack pay gate) ---
        _unlockCostEnabled = _drakeConfigSync.BindSynced(config, 
            SectionUnlockCost, DisplayUnlockCost,
            "UnlockCostEnabled",
            false,
            "If true, each item stack must be unlocked once (pay UnlockCost from your inventory) before rename, description, or crafted-by edits apply. Invalid/empty UnlockCost is ignored. Elevated players skip the cost when AdminOverride applies. DevCommands nocost (Player.NoCostCheat) also skips the material cost.");

        _unlockCost = _drakeConfigSync.BindSynced(config, 
            SectionUnlockCost, DisplayUnlockCost,
            "UnlockCost",
            "Coins:5",
            "Comma or semicolon separated: PrefabName:amount (e.g. Coins:4, Coal:10) or $item_token:amount. Uses player inventory. Paid once per stack via the Unlock button in the action menu. Skipped when DevCommands nocost is on.");

        _unlockCostFreeResources = _drakeConfigSync.BindSynced(config, 
            SectionUnlockCost, DisplayUnlockCost,
            "UnlockCostFreeResources",
            true,
            "If true, resource items (Wood, Coal, Stone, ores and other crafting materials) need no unlock cost and can be renamed right away. Only applies when UnlockCostEnabled is on. Paper never has an unlock cost, whatever this is set to.");

        // --- Limits ---
        _nameCharLimit = _drakeConfigSync.BindSynced(config, 
            SectionLimits, DisplayLimits,
            "NameCharacterLimit",
            50,
            "Max characters for rename text (count <color=> tag codes toward the limit).");

        _craftedByCharLimit = _drakeConfigSync.BindSynced(config, 
            SectionLimits, DisplayLimits,
            "CraftedByCharLimit",
            50,
            "Max characters for crafted-by display name (count rich-text tags toward the limit).");

        _descCharLimit = _drakeConfigSync.BindSynced(config, 
            SectionLimits, DisplayLimits,
            "DescriptionCharacterLimit",
            1000,
            "Max characters for item description (count rich-text tags toward the limit).");

        // --- Modifiers (durability display) ---
        _durabilityModifierEnabled = _drakeConfigSync.BindSynced(config, 
            SectionModifiers, DisplayModifiers,
            "DurabilityModifierEnabled",
            false,
            "If true, prepends a durability wear label (Pristine / tiers / Broken) in front of the item name everywhere Drake builds display names — only for forge-repair gear and tools (m_useDurability), not spoilage timers. Does not change stored rename text.");

        _durabilityUnbrokenLabel = _drakeConfigSync.BindSynced(config, 
            SectionModifiers, DisplayModifiers,
            "DurabilityUnbrokenLabel",
            "Pristine",
            "Prepended at full durability (100%). Empty = no label when pristine. Rich-text color tags allowed.");

        _durabilityBrokenLabel = _drakeConfigSync.BindSynced(config, 
            SectionModifiers, DisplayModifiers,
            "DurabilityBrokenLabel",
            "<#f00>Broken</color>",
            "Prepended only when durability is 0 (item is broken in-game and must be repaired). Not used for worn but usable gear. Empty = no label when broken.");

        _durabilityTierModifiers = _drakeConfigSync.BindSynced(config, 
            SectionModifiers, DisplayModifiers,
            "DurabilityTierModifiers",
            "{<#c50>Rusty</color>,0.4},{<#888>Worn</color>,0.6},{<#aaa>Tarnished</color>,0.8}",
            "Wear bands between broken and pristine: {Name,fraction} or {Name,percent}. Each applies when current/max is at or below that value; lowest matching band wins. Supports <color> tags; terminate with </color> unless you add a high threshold near 1.");

        // --- UI (client-only; never registered with ServerSync) ---
        _menuHintColor = _drakeConfigSync.BindClientOnly(config, 
            SectionUI, DisplayUI,
            "MenuHintColor",
            "yellow",
            "Color for the inventory tooltip hint (Modifier + Right Click). Unity color names or hex (#fff / #ffffff). Per-client only.");

        _useToolkitUi = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "UseToolkitUi",
            true,
            "Use the new Item Workshop panel (UI Toolkit) for the Rename tab. Turn off to get the old wood popups back. Per-client; applies the next time the menu opens.");

        _showPreviewCard = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "ShowPreviewCard",
            true,
            "Show a floating preview of your item beside the Workshop window while you edit. Per-client; also in the window's cog menu.");

        _hoverStyle = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverStyle",
            "Minimal",
            "World hover text style (what you see looking at an item on the ground or on a stand): Vanilla = untouched, Minimal = name and a quiet key hint, Detailed = adds description and crafter. Per-client.");

        _hoverKeyHint = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverKeyHint",
            true,
            "Show the key hint (Pick up [E]) in Minimal and Detailed hover text. Per-client.");

        _hoverCrafter = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverCrafter",
            true,
            "Show who crafted the item in Detailed hover text. Per-client.");

        _hoverDescription = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverDescription",
            true,
            "Show the item description in Detailed hover text. Per-client.");

        _hoverBackdrop = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverBackdrop",
            false,
            "Put a light see-through dark box behind the hover text. Per-client.");

        _hoverSize = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverSize",
            "M",
            "Hover text size: S, M or L. Per-client.");

        _hoverStrength = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverStrength",
            "Normal",
            "Hover text strength: Light, Normal or Bold (how opaque the text is). Per-client.");

        _hoverPosition = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "HoverPosition",
            "Under",
            "Where the hover text sits: Under the crosshair, or Beside it. Per-client.");

        _quickSettingsKey = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "QuickSettingsKey",
            "Shift+F1",
            "Shortcut that opens Quick Settings (preview card, hover text). Modifiers held, then the last key pressed, e.g. Shift+F1 or Ctrl+Shift+F8. Ignored while a menu or text field has focus, and while you are looking at an item or stand (and, for W/A/S/D shortcuts, while you are moving). Leave empty to turn it off. Per-client; also changeable from the Quick Settings menu.");
        // Older defaults fought typing (Shift+S → "Sheep") or were awkward (Alt+F7).
        if (_quickSettingsKey.Value == "Alt+F7" || _quickSettingsKey.Value == "Shift+S")
            _quickSettingsKey.Value = "Shift+F1";

        _recentColors = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "RecentColors",
            "",
            "Colours you picked with the rich text colour picker, newest first (the item window remembers them for you). Per-client.");

        _showPieceCrafter = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "ShowPieceCrafter",
            true,
            "Show who built a renamed piece (boats, carts, furniture) in its hover text. Only matters when the server's PieceCrafterLine is On; Off hides it, Forced ignores this. Per-client.");

        _quickNames = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "QuickNames",
            "",
            "Names you saved before, newest first, as kind:name entries separated by ||. Edit or clear freely. Per-client.");
        _quickNamesEnabled = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "QuickNamesEnabled",
            true,
            "Suggest your earlier names in a drop-down as you type in a Name field, and remember the names you save. Per-client.");

        _menuOpenModifier = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "MenuOpenModifier",
            "",
            "Optional per-client override for menu keys. Leave empty to use ServerDefaultMenuOpenModifier from the server. When set, always wins on this machine. Examples: Shift, Ctrl, Alt, Shift+Alt, F1, None. Combine with + , or &.");

        _logSpam = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "LogSpam",
            false,
            "If true, writes verbose BepInEx logs on this client (permission allow/deny traces, localization load details, unlock-cost parse notes). Does not sync to the server. Leave off unless debugging.");

        // --- Paper (craftable rename vessel) ---
        _paperEnabled = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperEnabled",
            true,
            "If true, players can craft the Piece of Paper item (blank rename vessel). The prefab is always registered so clients stay in sync; this only toggles craftability.");

        _paperName = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperName",
            "Piece of Paper",
            "Default display name for newly crafted / unrenamed Piece of Paper. Server-synced. Updates the localization token used by the item.");

        _paperDescription = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperDescription",
            "A blank piece of paper you can write on. Renaming or rewriting the description uses one sheet and creates a Written Page.",
            "Default description for blank Piece of Paper. Server-synced.");

        _paperCost = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperCost",
            "Wood:1,Coal:1",
            "Comma or semicolon separated recipe ingredients: PrefabName:amount (e.g. Wood:1,Coal:1). Same format as UnlockCost. Applied when the item is registered (menu/world load).");

        _paperCraftingStation = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperCraftingStation",
            "",
            "Crafting station prefab for Piece of Paper (e.g. piece_workbench). Leave empty to craft anywhere from the inventory craft list.");

        _paperScale = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperScale",
            1.5f,
            "World size multiplier for blank/written paper sheets and hammer décor (1 = US Letter ~8.5×11 inches in meters). Default 1.5 (50% larger). Applied when items/pieces register; restart world/menu to re-apply.");

        // Looks only: each player can pick their own, so it is per-client (a synced entry would also trip the sync count).
        _paperMeshLook = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "PaperMeshLook",
            true,
            "Draw paper as a low-poly 3D sheet with a little thickness (Valheim style) instead of a flat image. Per-client; applied when items/pieces register, so restart the world/menu to re-apply.");

        _paperItemType = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperItemType",
            "Material",
            "Vanilla item category for Piece of Paper / Written Page: Material or Misc. Applied when the item is registered. ExcludedCategory can also use alias 'Paper' to target these items.",
            new AcceptableValueList<string>("Material", "Misc"));

        _blankPaperStackSize = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "BlankPaperStackSize",
            50,
            "Max stack size for blank Piece of Paper. Written Page is always stack size 1. Applied when items are registered.");

        _printedPaperStackSize = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PrintedPaperStackSize",
            50,
            "Max stack size for Printed Page (immutable copies). Applied when the item is registered. Default 50.");

        _writtenPaperName = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "WrittenPaperName",
            "Written Page",
            "Default display name for Written Page (before a custom name). Server-synced.");

        _writtenPaperDescription = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "WrittenPaperDescription",
            "A page with writing on it.",
            "Default description for Written Page when no custom description is set. Server-synced.");

        _printedPaperName = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PrintedPaperName",
            "Printed Page",
            "Default display name for Printed Page (stackable copies). Server-synced.");

        _printedPaperDescription = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PrintedPaperDescription",
            "A printed copy of a written page. Stackable; text is locked unless you have override.",
            "Default description for Printed Page when no custom description is set. Server-synced.");

        _writtenPaperIgnoresRestrictions = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "WrittenPaperIgnoresRestrictions",
            false,
            "If true, Written Page name/description ignore RenameEnabled/RewriteDescriptions off, exclusions, and ExcludeStacks for non-elevated players. Ownership and Shared rewrite rules still apply. Owner always may edit written pages regardless.");

        _paperPlaceEnabled = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperPlaceEnabled",
            true,
            "If true, Written Page in the hotbar can open place-mode to pin parchment in the world (vertical/horizontal). Blank paper Use opens rename instead.");

        _paperTakePublicEnabled = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperTakePublicEnabled",
            true,
            "If true, the page's creator or an admin override (inside a ward that already allows them) can use Make public (Paper tab, or Shift+Use when wall-rename is off) so anyone may take it off the wall. Other players cannot flip this. Visitors still cannot place a new page or hammer-remove it. Default on.");

        _paperHoldToTake = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperHoldToTake",
            true,
            "If true, pinned Written Pages require hold-Use to take — same as vanilla item stands ($ui_hold). Prevents accidental grabs. Shift+Use edit / Make public unchanged. If false, a tap takes immediately. Default on.");

        _paperShowPageText = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperShowPageText",
            true,
            "Spike: if true, placed Written Page pieces show the custom description as readable wrapping text on blank parchment (no sign textbox; [E] still takes). Written items on the floor keep the scribble texture. Toggle may need a menu/world reload for prefab albedo. Default on.");

        _paperWallRenameEnabled = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperWallRenameEnabled",
            true,
            "If true, Shift+Use on a pinned Written Page opens the Rename|Paper menu (edit name/desc and page options without picking up). Make public moves to the Paper tab. If false, Shift+Use stays the Make public toggle. Default on.");

        _paperRecycleEnabled = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperRecycleEnabled",
            true,
            "If true, the Paper tab shows Recycle for Written Pages you own (or Shared / admin). Turns the page back into a blank Piece of Paper for free after confirm — wipes name, description, tags, and style. Printed / immutable copies also need PaperRecycleImmutableEnabled. Default on.");

        _paperRecycleImmutableEnabled = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperRecycleImmutableEnabled",
            false,
            "If true (and PaperRecycleEnabled), Recycle is also available on Printed / immutable copy stacks (returns one blank per sheet). Default off — prints were deliberately non-recyclable.");

        _paperDefaultFontSize = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperDefaultFontSize",
            PaperFontScale.LevelToSize(3),
            "Default on-page ink size (TMP canvas units) when a note has no per-page override. UI levels 1–7 map ~0.055–0.28. Level 7 is the practical maximum.");

        _paperDefaultLandscape = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "PaperDefaultLandscape",
            false,
            "Default text layout for notes with no per-page override. False = portrait (like wall pages); true = landscape lines.");

        _verticalPaperPlaceable = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "VerticalPaperPlaceable",
            true,
            "If true, the hammer furniture piece Blank Paper (wall) can be placed. Default on.");

        _horizontalPaperPlaceable = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "HorizontalPaperPlaceable",
            true,
            "If true, the hammer furniture piece Blank Paper (flat / table) can be placed. Default on.");

        _stackPaperPlaceable = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "StackPaperPlaceable",
            true,
            "If true, the hammer furniture piece Paper Stack can be placed. Default on.");

        _blankPaperPlaceOrientation = _drakeConfigSync.BindSynced(config,
            SectionPaper, DisplayPaper,
            "BlankPaperPlaceOrientation",
            BlankPlaceBoth,
            "How Written Page places from the hotbar (Use). Vertical Only or Horizontal Only: tooltip is just Use to place, and Use does not switch orientation. Both (default): Use again switches wall / flat, and the tooltip says so. Blank paper is not placeable from Use.",
            new AcceptableValueList<string>(BlankPlaceVerticalOnly, BlankPlaceHorizontalOnly, BlankPlaceBoth));

        // --- Pieces (rename placed pieces) ---
        _pieceRenameEnabled = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceRenameEnabled",
            true,
            "If true, pieces that show a name on hover (chests, stations, smelters, doors, beds, portals, ...) can be given a custom name with Shift+Use. Off: nobody can, and names already given are hidden (not deleted). Fireplaces, item stands and signs are skipped (vanilla uses Shift+Use on them). Pieces the world generated (dungeon chests, crypt doors) only admins/VIP can rename. Default on.");

        _pieceRenameAdminOnly = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceRenameAdminOnly",
            false,
            "If true, only admins/VIP (needs AllowAdminOverride) can rename pieces. Everyone still sees the names.");

        _pieceExcludedNames = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceExcludedNames",
            "",
            "Comma-separated pieces that cannot be renamed: prefab name (portal_wood), token ($piece_chestwood) or the English name players see (Chest). Admins/VIP ignore this when AdminOverride is on. Every piece and category: BepInEx/config/com.drakemods.renameit/ExcludedCategoryReference.txt (the piece list fills in after you join a world).");

        _pieceExcludedCategory = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceExcludedCategory",
            "",
            "Comma-separated piece categories that cannot be renamed. What a piece does: Chest, Door, Bed, Station, Smelter, Cooking, Portal, Ward, Seat. Or its build-menu category: Misc, Crafting, Furniture, BuildingWorkbench, BuildingStonecutter, ... Admins/VIP ignore this when AdminOverride is on. Every piece and category: BepInEx/config/com.drakemods.renameit/ExcludedCategoryReference.txt (the piece list fills in after you join a world).");

        _pieceRenameAllowlist = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceRenameAllowlist",
            "",
            "Comma-separated pieces (same format as PieceExcludedNames) that can be renamed even when PieceExcludedNames or PieceExcludedCategory match them. Does not bypass the other rules.");

        _pieceNameCharLimit = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceNameCharacterLimit",
            50,
            "Max visible characters in a piece name (formatting codes not counted).");

        _pieceLockToBuilder = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceLockToBuilder",
            true,
            "If true, only the player who built a piece can rename it (others can when the builder marks it Shared). If false, anyone the ward rule allows can rename it.");

        _pieceRequireWardAccess = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceRequireWardAccess",
            true,
            "If true, renaming a piece needs access in the wards covering it (the builder included). If false, wards are ignored.");

        _pieceSharedEnabled = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceSharedEnabled",
            true,
            "If true, a builder can switch a piece to Shared in its rename window so other players (with ward access) can rename it too. Off: the switch is hidden and Shared pieces act as not shared.");

        _animalRenameEnabled = _drakeConfigSync.BindSynced(config,
            SectionAnimals, DisplayAnimals,
            "AnimalRenameEnabled",
            true,
            "Tamed animals open the rename window on Shift+Use (name with colours, saved-name suggestions, lock) instead of vanilla's 10-character box. Off: vanilla behaviour.");

        _animalNameCharLimit = _drakeConfigSync.BindSynced(config,
            SectionAnimals, DisplayAnimals,
            "AnimalNameCharacterLimit",
            30,
            "Max visible characters in an animal's name (colour codes not counted). Vanilla allows 10. Enforced by the animal's owner too.");

        _animalAllowColour = _drakeConfigSync.BindSynced(config,
            SectionAnimals, DisplayAnimals,
            "AnimalAllowColour",
            true,
            "Allow colours and bold in animal names. Off: tags are stripped.");

        _animalRenameAccess = _drakeConfigSync.BindSynced(config,
            SectionAnimals, DisplayAnimals,
            "AnimalRenameAccess",
            "Anyone",
            "Who may rename a tamed animal: Anyone (vanilla), Namer (once an animal has a name only the player who first named it, plus admins/VIP) or Admin (only admins/VIP).");

        _animalAllowLock = _drakeConfigSync.BindSynced(config,
            SectionAnimals, DisplayAnimals,
            "AnimalAllowLock",
            true,
            "The player who named an animal may lock the name so nobody else (except admins/VIP) can change it.");

        _mapPinEditEnabled = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "MapPinEditEnabled",
            true,
            "Click a map pin while holding MapPinEditKey to edit it after placing: rename with colours, tint the pin, change its icon, cross it off or remove it. Per-client; pin colours and styled names are kept on your character.");

        _mapPinEditKey = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "MapPinEditKey",
            "Shift",
            "Key held while clicking a pin to edit it: Shift, Ctrl, Alt or None (a plain click; then crossing a pin off needs another way). Per-client.");

        _animalLabelStyle = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "AnimalLabelStyle",
            "Improved",
            "Name label above tamed animals: Improved = bigger, keeps the name's colours; Vanilla = untouched. Per-client.");

        _animalLabelScale = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "AnimalLabelScale",
            1.35f,
            "Size of the Improved animal label compared with vanilla (1 = same, 0.5 to 3). Per-client.");

        _pieceCrafterLine = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceCrafterLine",
            "On",
            "Show who built a renamed piece as its own hover line (\"Crafted by: Bjorn\"), handy for boats and carts. Off = never. On = shown unless the player turns it off (client setting ShowPieceCrafter). Forced = always shown.");

        _pieceCrafterLineStyle = _drakeConfigSync.BindSynced(config,
            SectionPieces, DisplayPieces,
            "PieceCrafterLineStyle",
            "Crafted by",
            "Wording of the builder line: \"Crafted by\" or \"Built by\".");

        void RaiseHammerPlaceableChanged(object sender, EventArgs e) =>
            HammerPaperPlaceableChanged?.Invoke();
        _verticalPaperPlaceable.SettingChanged += RaiseHammerPlaceableChanged;
        _horizontalPaperPlaceable.SettingChanged += RaiseHammerPlaceableChanged;
        _stackPaperPlaceable.SettingChanged += RaiseHammerPlaceableChanged;

        _paperName.SettingChanged += (_, __) => PaperItem.ApplyLocalizationFromConfig();
        _paperDescription.SettingChanged += (_, __) => PaperItem.ApplyLocalizationFromConfig();
        _writtenPaperName.SettingChanged += (_, __) => PaperItem.ApplyLocalizationFromConfig();
        _writtenPaperDescription.SettingChanged += (_, __) => PaperItem.ApplyLocalizationFromConfig();
        _printedPaperName.SettingChanged += (_, __) => PaperItem.ApplyLocalizationFromConfig();
        _printedPaperDescription.SettingChanged += (_, __) => PaperItem.ApplyLocalizationFromConfig();

        // Libs keeps its own copy; push live toggles and server-synced values (ServerSync sets the entry, so this fires).
        _showItemStandItemNameWhenNoAccess.SettingChanged += (_, __) =>
            CustomizeLibsAPI.SetShowItemStandItemNameWhenNoAccess(_showItemStandItemNameWhenNoAccess.Value);
        _drakeConfigSync.SourceOfTruthChanged += _ =>
            CustomizeLibsAPI.SetShowItemStandItemNameWhenNoAccess(_showItemStandItemNameWhenNoAccess.Value);

        // Durability labels are applied live; stands used to bake "Pristine …" into ZDO and only updated on enable.
        void RefreshStandLabelsOnDurabilityConfigChange(object sender, EventArgs e) =>
            CustomizeLibsAPI.RefreshItemStandDisplayNames();
        _durabilityModifierEnabled.SettingChanged += RefreshStandLabelsOnDurabilityConfigChange;
        _durabilityUnbrokenLabel.SettingChanged += RefreshStandLabelsOnDurabilityConfigChange;
        _durabilityBrokenLabel.SettingChanged += RefreshStandLabelsOnDurabilityConfigChange;
        _durabilityTierModifiers.SettingChanged += RefreshStandLabelsOnDurabilityConfigChange;

        _paperUseReads = _drakeConfigSync.BindClientOnly(config,
            SectionUI, DisplayUI,
            "PaperUseReads",
            true,
            "Use on a Written or Printed Page (right-click, or its hotbar key) opens it to read, with Edit and Place buttons, the same way a book opens. Off: Use places the page, as before. Per-client.");

        _booksEnabled = _drakeConfigSync.BindSynced(config,
            SectionBooks, DisplayBooks,
            "BooksEnabled",
            true,
            "Books: craftable book item you read with Use, a hammer piece to place them, and shelves. Off hides all of it. Applied when items register (restart the world/menu).");

        _bookCost = _drakeConfigSync.BindSynced(config,
            SectionBooks, DisplayBooks,
            "BookCost",
            "Drakes_PieceOfPaper:8,LeatherScraps:2",
            "Recipe for one book: PrefabName:amount, comma or semicolon separated (same format as PaperCost). Applied when the item registers.");

        _bookCraftingStation = _drakeConfigSync.BindSynced(config,
            SectionBooks, DisplayBooks,
            "BookCraftingStation",
            "piece_workbench",
            "Crafting station prefab for books (e.g. piece_workbench). Leave empty to craft anywhere from the inventory craft list.");

        _shelfAllowNonBooks = _drakeConfigSync.BindSynced(config,
            SectionBooks, DisplayBooks,
            "ShelfAllowNonBooks",
            true,
            "Whether bookcases may hold things other than books (knick-knacks on display rows). Off: every shelf is books only. When on, each shelf's owner still chooses per shelf (default off).");

        _bookReskin = _drakeConfigSync.BindSynced(config,
            SectionBooks, DisplayBooks,
            "BookReskin",
            false,
            "Whether ReskinIt's Reskin tab works on books (icon, model and tint). Off by default: a book's look comes from its cover colour and pattern in the Book tab. Admins and VIPs keep their usual override. Applied at start-up.");

        _bookTakeWardAccess = _drakeConfigSync.BindSynced(config,
            SectionBooks, DisplayBooks,
            "BookTakeWardAccess",
            true,
            "Hold Use on a placed book picks it up, like a page. The person who placed it always can, and so can anyone its owner allows (Allow take). On: also anyone with access to the ward the book stands in. Off: only those two.");

        MigrateLegacyConfigSections(config);

        global::DrakeRenameit.API.RenameitPermission.WireVipListSync(_vipList, _drakeConfigSync);
        _drakeConfigSync.FinalizeBinding(Log, ExpectedSyncedEntryCount, () => LockSyncedConfig);
    }

    /// <summary>Copies values from pre-reorder section names so existing cfg files keep working.</summary>
    private static void MigrateLegacyConfigSections(ConfigFile config)
    {
        MigrateSectionKeys(config, "Admin", SectionAdmin,
            "AllowAdminOverride", "LockSyncedConfig", "VipList", "VipOnlyOverride");
        MigrateSectionKeys(config, "Features", SectionFeatures,
            "RenameEnabled", "RewriteDescriptionsEnabled", "CraftedByLabelEnabled", "PublicRewriteEnabled");
        MigrateSectionKeys(config, "Exclusions", SectionExclusions,
            "ExcludedNames", "ExcludedCategory", "RenameAllowlist");
        MigrateSectionKeys(config, "CraftedBy", SectionCraftedBy,
            "LabelCustomizable", "AllowedLabels");
        MigrateSectionKeys(config, "General", SectionGeneral,
            "LockToOwner", "NameClaimsOwner", "AllowRenameUnownedItems", "ShowDenialUi", "ShowReason", "ShowItemStandItemNameWhenNoAccess",
            "ServerDefaultMenuOpenModifier");

        MigrateHideDisabledDenialUiToShowDenialUi(config);
        MigrateSectionKeys(config, "Stacks", SectionStacks,
            "SeparateStacks", "SeparateStacksHardLock", "ExcludeStacks");
        MigrateSectionKeys(config, "UnlockCost", SectionUnlockCost,
            "UnlockCostEnabled", "UnlockCost");
        MigrateSectionKeys(config, "Limits", SectionLimits,
            "NameCharacterLimit", "CraftedByCharLimit", "DescriptionCharacterLimit");
        MigrateSectionKeys(config, "Modifiers", SectionModifiers,
            "DurabilityModifierEnabled", "DurabilityUnbrokenLabel", "DurabilityBrokenLabel", "DurabilityTierModifiers");
        MigrateSectionKeys(config, "UI-NotSynced", SectionUI,
            "MenuHintColor", "MenuOpenModifier", "LogSpam");
        // Paper was 11 and client UI was 10 — swap so Paper is the last synced section.
        MigrateSectionKeys(config, "11 Paper", SectionPaper,
            "PaperEnabled", "PaperName", "PaperDescription", "PaperCost", "PaperCraftingStation",
            "PaperScale", "PaperItemType", "BlankPaperStackSize", "WrittenPaperName", "WrittenPaperDescription",
            "WrittenPaperIgnoresRestrictions", "PaperPlaceEnabled", "PaperTakePublicEnabled",
            "VerticalPaperPlaceable", "HorizontalPaperPlaceable", "StackPaperPlaceable",
            "BlankPaperPlaceOrientation");
        MigrateSectionKeys(config, "10 UI-NotSynced", SectionUI,
            "MenuHintColor", "MenuOpenModifier", "LogSpam");

        // Unlock cost keys used to live under Stacks.
        MigrateSectionKeys(config, "Stacks", SectionUnlockCost, "UnlockCostEnabled", "UnlockCost");
    }

    private static void MigrateSectionKeys(ConfigFile config, string legacySection, string newSection, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (TryMigrate<bool>(config, legacySection, key, newSection)) continue;
            if (TryMigrate<int>(config, legacySection, key, newSection)) continue;
            TryMigrate<string>(config, legacySection, key, newSection);
        }
    }

    private static bool TryMigrate<T>(ConfigFile config, string legacySection, string key, string newSection)
    {
        if (!config.TryGetEntry(legacySection, key, out ConfigEntry<T> legacy))
            return false;
        if (!config.TryGetEntry(newSection, key, out ConfigEntry<T> target))
            return false;
        target.Value = legacy.Value;
        return true;
    }

    /// <summary>Renamed <c>HideDisabledDenialUi</c> → <c>ShowDenialUi</c> (inverted).</summary>
    private static void MigrateHideDisabledDenialUiToShowDenialUi(ConfigFile config)
    {
        foreach (var section in new[] { SectionGeneral, "General" })
        {
            if (!config.TryGetEntry(section, "HideDisabledDenialUi", out ConfigEntry<bool> legacy))
                continue;
            if (!config.TryGetEntry(SectionGeneral, "ShowDenialUi", out ConfigEntry<bool> target))
                return;
            target.Value = !legacy.Value;
            return;
        }
    }
}
