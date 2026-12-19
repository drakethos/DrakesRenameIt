using System;
using System.Text;
using DrakeRenameit.ModText;
using DrakeRenameit.Paper.Items;
using RenameitPermission = global::DrakeRenameit.API.RenameitPermission;
using static DrakeRenameit.ModText.RenameItLocalization;

namespace DrakeRenameit.Permissions;

[Flags]
public enum RenameDenialReason
{
    None = 0,
    GlobalRenameDisabled = 1 << 0,
    GlobalDescDisabled = 1 << 1,
    NotOwner = 1 << 2,
    UncraftedResourceBlocked = 1 << 3,
    ExcludedByName = 1 << 4,
    ExcludedByCategory = 1 << 5,
    GlobalCraftedByDisabled = 1 << 6,
    UnlockCostRequired = 1 << 7,
    ExcludedStacks = 1 << 8
}

public enum RenamePermissionOperation
{
    RenameItemName,
    RewriteDescription,
    EditCraftedByLabel
}

public readonly struct RenamePermissionResult
{
    public readonly bool Allowed;
    public readonly RenameDenialReason Reasons;

    public RenamePermissionResult(bool allowed, RenameDenialReason reasons)
    {
        Allowed = allowed;
        Reasons = reasons;
    }
}

/// <summary>Single place for rename / description / crafted-by display permission checks, logging, and player-facing messages.</summary>
/// <remarks>
/// Evaluation order: Admin/VIP override → global feature toggles → LockToOwner (only if item has a crafter) →
/// RenameAllowlist → (excluded name, excluded category, exclude stacks, uncrafted/resource rule) → optional one-time unlock cost (stack flag).
/// </remarks>
public static class RenamePermissionManager
{
    private static int _ignoreUnlockRequirementDepth;

    /// <summary>While &gt; 0, unlock-cost gate is skipped (used to test whether any edit would be allowed if the stack were unlocked).</summary>
    internal static void BeginIgnoreUnlockRequirement() => _ignoreUnlockRequirementDepth++;

    internal static void EndIgnoreUnlockRequirement()
    {
        if (_ignoreUnlockRequirementDepth > 0)
            _ignoreUnlockRequirementDepth--;
    }

    /// <summary>
    /// Computes allow/deny without sending <see cref="MessageHud"/>. Use <paramref name="logDenied"/> true for
    /// player actions; false for tooltips to avoid duplicate log spam.
    /// </summary>
    public static RenamePermissionResult TryGetDenial(
        RenamePermissionOperation op,
        ItemDrop.ItemData? item,
        Player? local,
        bool logDenied = false)
    {
        if (local == null)
        {
            if (logDenied)
                LogDenied(op, item, RenameDenialReason.None, "No local player.");
            return new RenamePermissionResult(false, RenameDenialReason.None);
        }

        bool elevated = RenameitPermission.IsElevatedForOverrides(local);

        // 1. Admin / VIP override — skips everything below
        if (elevated)
        {
            LogAllowed(op, item, "Elevated (admin/VIP per config).");
            return new RenamePermissionResult(true, RenameDenialReason.None);
        }

        // 1b. Paper specials (before global feature toggles)
        if (op is RenamePermissionOperation.RenameItemName or RenamePermissionOperation.RewriteDescription)
        {
            if (PaperItem.IsBlankPaper(item))
            {
                LogAllowed(op, item, "Blank paper always allows name/desc.");
                return new RenamePermissionResult(true, RenameDenialReason.None);
            }

            if (item != null && PaperItem.IsWrittenPaper(item) && IsLocalOwner(item, local))
            {
                LogAllowed(op, item, "Written paper owner always allows name/desc.");
                return new RenamePermissionResult(true, RenameDenialReason.None);
            }
        }

        // 2. Global feature toggles (allowlist does not bypass)
        // Written bypass may skip feature-off / later exclusions.
        bool writtenBypass = PaperItem.IsWrittenPaper(item) && RenameitConfig.WrittenPaperIgnoresRestrictions
                             && op is RenamePermissionOperation.RenameItemName or RenamePermissionOperation.RewriteDescription;

        switch (op)
        {
            case RenamePermissionOperation.RenameItemName:
                if (!RenameitConfig.RenameEnabled && !writtenBypass)
                {
                    var r = RenameDenialReason.GlobalRenameDisabled;
                    if (logDenied)
                        LogDenied(op, item, r, "RenameEnabled is false and player is not elevated.");
                    return new RenamePermissionResult(false, r);
                }
                break;
            case RenamePermissionOperation.RewriteDescription:
                if (!RenameitConfig.RewriteDescriptionsEnabled && !writtenBypass)
                {
                    var r = RenameDenialReason.GlobalDescDisabled;
                    if (logDenied)
                        LogDenied(op, item, r, "RewriteDescriptionsEnabled is false and player is not elevated.");
                    return new RenamePermissionResult(false, r);
                }
                break;
            case RenamePermissionOperation.EditCraftedByLabel:
                if (!RenameitConfig.CraftedByLabelEnabled)
                {
                    var r = RenameDenialReason.GlobalCraftedByDisabled;
                    if (logDenied)
                        LogDenied(op, item, r, "CraftedByLabelEnabled is false and player is not elevated.");
                    return new RenamePermissionResult(false, r);
                }
                break;
        }

        return EvaluateItemRules(op, item, local, logDenied, writtenBypass);
    }

    public static RenamePermissionResult Evaluate(
        RenamePermissionOperation op,
        ItemDrop.ItemData? item,
        Player? local,
        bool showErrorToPlayer)
    {
        var result = TryGetDenial(op, item, local, logDenied: showErrorToPlayer);

        if (!result.Allowed && showErrorToPlayer && local != null &&
            ShouldShowDenialMessageToPlayer(result.Reasons))
            ValheimHudMessage.Show(local, MessageHud.MessageType.Center, FormatDenialForPlayer(op, result.Reasons));

        return result;
    }

    /// <summary>3–5: owner lock, then allowlist, then exclusions / uncrafted rule.</summary>
    private static RenamePermissionResult EvaluateItemRules(
        RenamePermissionOperation op,
        ItemDrop.ItemData? item,
        Player local,
        bool logDenied,
        bool writtenBypass = false)
    {
        if (item?.m_shared == null)
        {
            if (logDenied)
                LogDenied(op, item, RenameDenialReason.None, "Item or shared data null.");
            return new RenamePermissionResult(false, RenameDenialReason.None);
        }

        // 3. Lock to owner — only when the stack has an assigned crafter (crafted or claimed via NameClaimsOwner).
        // Public rewrite bypasses owner lock for name/desc only.
        bool publicOk = op is RenamePermissionOperation.RenameItemName or RenamePermissionOperation.RewriteDescription
                        && RenameitConfig.PublicRewriteEnabled
                        && HasPublicRewriteFlag(item);
        if (RenameitConfig.LockToOwner && !PassesOwnerLock(item, local) && !publicOk)
        {
            var r = RenameDenialReason.NotOwner;
            if (logDenied)
                LogDenied(op, item, r,
                    $"Owner lock: crafterID={item.m_crafterID} crafterName={item.m_crafterName} local={local.GetPlayerID()}.");
            return new RenamePermissionResult(false, r);
        }

        // 4. Allowlist — skips tier 5
        if (RenameExclusionRules.MatchesRenameAllowlist(item))
        {
            LogAllowed(op, item, "On RenameAllowlist; skipping exclusions / resource rule.");
            return new RenamePermissionResult(true, RenameDenialReason.None);
        }

        // 5. Same tier: name, category, uncrafted/resource (written bypass skips)
        if (!writtenBypass)
        {
            if (RenameExclusionRules.MatchesExcludedName(item))
            {
                var r = RenameDenialReason.ExcludedByName;
                if (logDenied)
                    LogDenied(op, item, r, $"Excluded by name. Item={item.m_shared.m_name}");
                return new RenamePermissionResult(false, r);
            }

            if (RenameExclusionRules.MatchesExcludedCategory(item))
            {
                var r = RenameDenialReason.ExcludedByCategory;
                if (logDenied)
                    LogDenied(op, item, r, $"Excluded by category. Item={item.m_shared.m_name}");
                return new RenamePermissionResult(false, r);
            }

            if (RenameExclusionRules.MatchesExcludeStacks(item))
            {
                var r = RenameDenialReason.ExcludedStacks;
                if (logDenied)
                    LogDenied(op, item, r, $"ExcludeStacks: m_maxStackSize={item.m_shared.m_maxStackSize} Item={item.m_shared.m_name}");
                return new RenamePermissionResult(false, r);
            }
        }
        else
        {
            LogAllowed(op, item, "WrittenPaperIgnoresRestrictions: skipped exclusions/ExcludeStacks.");
        }

        if (!RenameitConfig.AllowRenameUnownedItems && IsUnownedResourceStack(item))
        {
            var r = RenameDenialReason.UncraftedResourceBlocked;
            if (logDenied)
                LogDenied(op, item, r, "Unowned item blocked (AllowRenameUnownedItems false).");
            return new RenamePermissionResult(false, r);
        }

        if (_ignoreUnlockRequirementDepth == 0 &&
            RenameUnlockCost.UnlockCostApplies() &&
            !DrakeRenameit.IsRenameUnlocked(item) &&
            !PaperItem.IsWrittenPaper(item) &&
            !PaperItem.IsBlankPaper(item))
        {
            var r = RenameDenialReason.UnlockCostRequired;
            if (logDenied)
                LogDenied(op, item, r, "Stack not unlocked for editing (UnlockCost).");
            return new RenamePermissionResult(false, r);
        }

        LogAllowed(op, item, publicOk ? "Item rules passed (PublicRewrite)." : "Item rules passed.");
        return new RenamePermissionResult(true, RenameDenialReason.None);
    }

    internal static bool HasPublicRewriteFlag(ItemDrop.ItemData? item)
    {
        if (item?.m_customData == null)
            return false;
        if (!item.m_customData.TryGetValue(DrakeModsLibs.Data.DrakeCustomDataKeys.PublicRewrite, out var v))
            return false;
        return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Only the original creator, or an admin/VIP override, may flip Public.
    /// A public flag does not grant this — editors can rewrite, not republish.
    /// </summary>
    internal static bool CanChangePublicFlag(ItemDrop.ItemData? item, Player? local)
    {
        if (item == null)
            return false;
        return CanChangePublicFlag(item.m_crafterID, item.m_crafterName, local);
    }

    /// <summary>Same gate for a placed page, which stores the creator on the piece ZDO.</summary>
    internal static bool CanChangePublicFlag(long crafterId, string? crafterName, Player? local)
    {
        if (local == null)
            return false;
        if (RenameitPermission.IsElevatedForOverrides(local))
            return true;
        if (crafterId != 0L)
            return crafterId == local.GetPlayerID();
        if (!string.IsNullOrEmpty(crafterName))
            return crafterName.Equals(local.GetPlayerName(), StringComparison.OrdinalIgnoreCase);
        return false;
    }

    internal static void SetPublicRewriteFlag(ItemDrop.ItemData item, bool enabled)
    {
        item.m_customData ??= new System.Collections.Generic.Dictionary<string, string>();
        if (enabled)
            item.m_customData[DrakeModsLibs.Data.DrakeCustomDataKeys.PublicRewrite] = "1";
        else
            item.m_customData.Remove(DrakeModsLibs.Data.DrakeCustomDataKeys.PublicRewrite);
    }

    /// <summary>
    /// Public rewrite lets non-owners edit name/description only. It does not let them toggle the flag.
    /// Admin/VIP override does not apply here — only the recorded owner can swap it.
    /// Fail closed when no owner is stored (multiplayer clients often see an empty crafter).
    /// </summary>
    internal static bool CanTogglePublicRewriteFlag(ItemDrop.ItemData? item, Player? local)
    {
        if (!RenameitConfig.PublicRewriteEnabled || item == null || local == null)
            return false;
        return IsLocalOwner(item, local);
    }

    private static bool IsLocalOwner(ItemDrop.ItemData item, Player local)
    {
        if (item.m_crafterID != 0L)
            return item.m_crafterID == local.GetPlayerID();
        if (!string.IsNullOrEmpty(item.m_crafterName))
            return item.m_crafterName.Equals(local.GetPlayerName(), StringComparison.OrdinalIgnoreCase);
        return false;
    }

    private static bool IsUnownedResourceStack(ItemDrop.ItemData item) =>
        item.m_crafterID == 0L && string.IsNullOrEmpty(item.m_crafterName);

    private static bool PassesOwnerLock(ItemDrop.ItemData item, Player local)
    {
        if (item.m_crafterID != 0L)
            return item.m_crafterID == local.GetPlayerID();
        if (!string.IsNullOrEmpty(item.m_crafterName))
            return item.m_crafterName.Equals(local.GetPlayerName(), StringComparison.OrdinalIgnoreCase);
        return true;
    }

    private static void LogAllowed(RenamePermissionOperation op, ItemDrop.ItemData? item, string detail)
    {
        if (!RenameitConfig.LogSpam)
            return;
        string id = item?.m_shared?.m_name ?? "?";
        RenameitConfig.VerboseDebug($"[Permission] ALLOW {op} item={id} — {detail}");
    }

    private static void LogDenied(
        RenamePermissionOperation op,
        ItemDrop.ItemData? item,
        RenameDenialReason reasons,
        string detail)
    {
        if (!RenameitConfig.LogSpam)
            return;
        string id = item?.m_shared?.m_name ?? "?";
        RenameitConfig.VerboseInfo($"[Permission] DENY {op} item={id} reasons={reasons} — {detail}");
    }

    /// <summary>Rule-based access denial (owner, exclusions, feature off, etc.). Does not include the unlock-cost gate.</summary>
    public static bool HasAccessDenial(RenameDenialReason reasons)
    {
        const RenameDenialReason access =
            RenameDenialReason.GlobalRenameDisabled |
            RenameDenialReason.GlobalDescDisabled |
            RenameDenialReason.NotOwner |
            RenameDenialReason.UncraftedResourceBlocked |
            RenameDenialReason.ExcludedByName |
            RenameDenialReason.ExcludedByCategory |
            RenameDenialReason.GlobalCraftedByDisabled |
            RenameDenialReason.ExcludedStacks;
        return (reasons & access) != 0;
    }

    /// <summary>Whether <see cref="FormatDenialForPlayer"/> may be shown (access vs. unlock-cost gate).</summary>
    internal static bool ShouldShowDenialMessageToPlayer(RenameDenialReason reasons)
    {
        if ((reasons & RenameDenialReason.UnlockCostRequired) != 0)
            return true;
        return RenameitConfig.ShowDenialUi && HasAccessDenial(reasons);
    }

    /// <summary>Player-facing denial text (respects ShowReason). Use for MessageHud and tooltips.</summary>
    public static string FormatDenialForPlayer(RenamePermissionOperation op, RenameDenialReason reasons)
    {
        if (!RenameitConfig.ShowReason)
        {
            if ((reasons & RenameDenialReason.GlobalRenameDisabled) != 0)
                return T(LKeys.DenialRenameDisabled);
            if ((reasons & RenameDenialReason.GlobalDescDisabled) != 0)
                return T(LKeys.DenialDescDisabled);
            if ((reasons & RenameDenialReason.GlobalCraftedByDisabled) != 0)
                return T(LKeys.DenialCraftedByDisabled);
            if ((reasons & RenameDenialReason.UnlockCostRequired) != 0)
            {
                if (Player.m_localPlayer != null &&
                    RenameUnlockCost.UnlockCostApplies() &&
                    !RenameUnlockCost.CanPlayerAfford(Player.m_localPlayer))
                    return T(LKeys.DenialNotEnoughUnlock);
                return T(LKeys.DenialUnlockFirst);
            }

            return GenericDeniedLine(op);
        }

        if ((reasons & RenameDenialReason.GlobalRenameDisabled) != 0)
            return T(LKeys.DenialRenameDisabledConfig);
        if ((reasons & RenameDenialReason.GlobalDescDisabled) != 0)
            return T(LKeys.DenialDescDisabledConfig);
        if ((reasons & RenameDenialReason.GlobalCraftedByDisabled) != 0)
            return T(LKeys.DenialCraftedByDisabledConfig);
        if ((reasons & RenameDenialReason.UnlockCostRequired) != 0)
        {
            if (Player.m_localPlayer != null &&
                RenameUnlockCost.UnlockCostApplies() &&
                !RenameUnlockCost.CanPlayerAfford(Player.m_localPlayer))
                return T(LKeys.DenialNotEnoughUnlockInventory);
            return T(LKeys.DenialPayUnlockFirst);
        }

        var parts = new StringBuilder();
        if ((reasons & RenameDenialReason.ExcludedByName) != 0)
            parts.Append(T(LKeys.DenialExcludedName));
        if ((reasons & RenameDenialReason.ExcludedByCategory) != 0)
            parts.Append(T(LKeys.DenialExcludedCategory));
        if ((reasons & RenameDenialReason.ExcludedStacks) != 0)
            parts.Append(T(LKeys.DenialExcludedStacks));
        if ((reasons & RenameDenialReason.UncraftedResourceBlocked) != 0)
            parts.Append(T(LKeys.DenialUncrafted));
        if ((reasons & RenameDenialReason.NotOwner) != 0)
            parts.Append(T(LKeys.DenialNotOwner));

        if (parts.Length > 0)
            return parts.ToString().Trim();

        return GenericDeniedLine(op);
    }

    private static string GenericDeniedLine(RenamePermissionOperation op) =>
        op switch
        {
            RenamePermissionOperation.RenameItemName => T(LKeys.DenialCannotRename),
            RenamePermissionOperation.RewriteDescription => T(LKeys.DenialCannotDesc),
            RenamePermissionOperation.EditCraftedByLabel => T(LKeys.DenialCannotCraftedBy),
            _ => T(LKeys.DenialActionNotAllowed)
        };

    public static string BuildPlayerMessage(RenamePermissionOperation op, RenameDenialReason reasons) =>
        FormatDenialForPlayer(op, reasons);

    /// <summary>Short line for tooltips when action is blocked (no duplicate logging).</summary>
    public static string GetTooltipDisabledHint(RenamePermissionOperation op, ItemDrop.ItemData? item)
    {
        var res = TryGetDenial(op, item, Player.m_localPlayer, logDenied: false);
        if (res.Allowed)
            return "";

        if ((res.Reasons & RenameDenialReason.UnlockCostRequired) != 0)
            return FormatUnlockCostHint(op, res.Reasons);

        if (!RenameitConfig.ShowDenialUi || !HasAccessDenial(res.Reasons))
            return "";

        if (!RenameitConfig.ShowReason)
        {
            return op switch
            {
                RenamePermissionOperation.RenameItemName => T(LKeys.TooltipCannotRename),
                RenamePermissionOperation.RewriteDescription => T(LKeys.TooltipCannotDesc),
                RenamePermissionOperation.EditCraftedByLabel => T(LKeys.TooltipCannotCraftedBy),
                _ => T(LKeys.TooltipNotAllowed)
            };
        }

        return FormatDenialForPlayer(op, res.Reasons);
    }

    static string FormatUnlockCostHint(RenamePermissionOperation op, RenameDenialReason reasons)
    {
        if (!RenameitConfig.ShowReason)
        {
            if (Player.m_localPlayer != null &&
                RenameUnlockCost.UnlockCostApplies() &&
                !RenameUnlockCost.CanPlayerAfford(Player.m_localPlayer))
                return T(LKeys.TooltipNotEnoughResourcesUnlock);
            return T(LKeys.DenialUnlockFirst);
        }

        return FormatDenialForPlayer(op, reasons);
    }
}
