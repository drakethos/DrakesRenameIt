using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using DrakeModsLibs.API;
using DrakeRenameit.Paper.Functionality;
using DrakeRenameit.Paper.Items;
using DrakeRenameit.Paper.Pieces;
using DrakeRenameit.Permissions;
using HarmonyLib;
using UnityEngine;
using RenameitPermission = global::DrakeRenameit.API.RenameitPermission;

namespace DrakeRenameit.Testing;

/// <summary>
/// DrakesTestLab finds methods marked with an attribute named <c>TestHookAttribute</c> by name.
/// No reference to DrakesTestLab: without it installed these methods are never called.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class TestHookAttribute : Attribute
{
    public TestHookAttribute(string name) => Name = name;
    public string Name { get; }
}

/// <summary>
/// Test hooks for automated RenameIt tests. They pick an inventory stack and run the same permission checks and
/// apply code the menus use, so tests cover the rules without clicking through the UI.
/// Item args: <c>prefab</c> (e.g. AxeStone), optional <c>index</c> (nth stack of it, 0 = first) or
/// <c>match</c> (the display name contains this).
/// </summary>
internal static class RenameItTestHooks
{
    // ---------- helpers

    static Player P => Player.m_localPlayer ?? throw new InvalidOperationException("no local player");

    static string S(Dictionary<string, object?> a, string key, string fallback = "") =>
        a.TryGetValue(key, out var v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) ?? fallback : fallback;

    static int I(Dictionary<string, object?> a, string key, int fallback = 0) =>
        a.TryGetValue(key, out var v) && v != null ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    static float F(Dictionary<string, object?> a, string key, float fallback = 0f) =>
        a.TryGetValue(key, out var v) && v != null ? Convert.ToSingle(v, CultureInfo.InvariantCulture) : fallback;

    static bool B(Dictionary<string, object?> a, string key, bool fallback = false)
    {
        if (!a.TryGetValue(key, out var v) || v == null)
            return fallback;
        if (v is bool b)
            return b;
        var s = Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
        return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s.Equals("on", StringComparison.OrdinalIgnoreCase);
    }

    static string PrefabOf(ItemDrop.ItemData item) =>
        item.m_dropPrefab != null ? item.m_dropPrefab.name : item.m_shared?.m_name ?? "";

    static List<ItemDrop.ItemData> Stacks(string prefab) =>
        P.GetInventory().GetAllItems()
            .Where(i => i?.m_shared != null &&
                        (PrefabOf(i).Equals(prefab, StringComparison.OrdinalIgnoreCase) ||
                         i.m_shared.m_name.Equals(prefab, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(i => i.m_gridPos.y).ThenBy(i => i.m_gridPos.x)
            .ToList();

    static string Shown(ItemDrop.ItemData item) => DrakeRenameit.GetDisplayNameForUi(item, true) ?? "";

    /// <summary>The stack a hook acts on: prefab + index, or prefab + match (display name contains).</summary>
    static ItemDrop.ItemData Item(Dictionary<string, object?> a)
    {
        var prefab = S(a, "prefab", S(a, "item"));
        var match = S(a, "match");
        var all = prefab.Length > 0 ? Stacks(prefab) : P.GetInventory().GetAllItems().ToList();
        if (match.Length > 0)
            all = all.Where(i => Shown(i).IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        var index = I(a, "index");
        if (all.Count <= index)
            throw new InvalidOperationException($"no inventory stack for prefab '{prefab}' match '{match}' index {index} (have {all.Count})");
        return all[index];
    }

    static RenamePermissionOperation Op(string op) => op.Trim().ToLowerInvariant() switch
    {
        "name" or "rename" => RenamePermissionOperation.RenameItemName,
        "desc" or "description" => RenamePermissionOperation.RewriteDescription,
        "craftedby" or "crafter" or "crafted" => RenamePermissionOperation.EditCraftedByLabel,
        _ => throw new InvalidOperationException($"op must be name, desc or craftedBy (got '{op}')")
    };

    static bool Can(RenamePermissionOperation op, ItemDrop.ItemData item, bool showError) => op switch
    {
        RenamePermissionOperation.RenameItemName => DrakeRenameit.CanChangeName(item, showError),
        RenamePermissionOperation.RewriteDescription => DrakeRenameit.CanChangeDesc(item, showError),
        _ => DrakeRenameit.CanChangeCraftedByLabel(item, showError)
    };

    /// <summary>The menus cap typed text at the configured limit; tests get the same cap.</summary>
    static string Cap(RenamePermissionOperation op, string text)
    {
        var max = op switch
        {
            RenamePermissionOperation.RenameItemName => RenameitConfig.NameCharLimit,
            RenamePermissionOperation.RewriteDescription => RenameitConfig.DescCharLimit,
            _ => RenameitConfig.CraftedByCharLimit
        };
        return max > 0 && text.Length > max ? text.Substring(0, max) : text;
    }

    static string Loc(string s) => Localization.instance != null ? Localization.instance.Localize(s) : s;

    // ---------- permissions

    /// <summary>May the current player edit it? op = name | desc | craftedBy (the same gate the menus use).</summary>
    [TestHook("renameit.can")]
    static bool CanEdit(Dictionary<string, object?> args) => Can(Op(S(args, "op", "name")), Item(args), false);

    /// <summary>Why not: None, NotOwner, ExcludedByName, ExcludedByCategory, ExcludedStacks, UncraftedResourceBlocked, UnlockCostRequired, Global...Disabled.</summary>
    [TestHook("renameit.denial")]
    static string Denial(Dictionary<string, object?> args) =>
        RenamePermissionManager.TryGetDenial(Op(S(args, "op", "name")), Item(args), P).Reasons.ToString();

    /// <summary>The message a player sees when the menu will not open ("" when ShowDenialUi is off).</summary>
    [TestHook("renameit.blockedMessage")]
    static string BlockedMessage(Dictionary<string, object?> args) => Loc(DrakeRenameit.GetMenuBlockedReason(Item(args)));

    /// <summary>Would modifier + right-click open the action menu for this stack?</summary>
    [TestHook("renameit.menuOpens")]
    static bool MenuOpens(Dictionary<string, object?> args) => DrakeRenameit.AnyInventoryActionAvailable(Item(args));

    /// <summary>The inventory tooltip text RenameIt adds to (hint line, lock emoji, denial line), localized.</summary>
    [TestHook("renameit.tooltip")]
    static string Tooltip(Dictionary<string, object?> args)
    {
        var item = Item(args);
        foreach (var m in typeof(ItemDrop.ItemData).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (m.Name != "GetTooltip")
                continue;
            var ps = m.GetParameters();
            if (ps.Length == 0 || ps[0].ParameterType != typeof(ItemDrop.ItemData))
                continue;
            var call = new object?[ps.Length];
            call[0] = item;
            for (var i = 1; i < ps.Length; i++)
            {
                var t = ps[i].ParameterType;
                call[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue
                    : ps[i].Name.IndexOf("quality", StringComparison.OrdinalIgnoreCase) >= 0 ? item.m_quality
                    : t == typeof(int) ? (object)-1 : t == typeof(float) ? 1f : t == typeof(bool) ? false : null;
            }

            return Loc(m.Invoke(null, call) as string ?? "") + "\n" + DrakeRenameit.GetMenuTooltipLockSuffix(item);
        }

        throw new InvalidOperationException("ItemData.GetTooltip not found");
    }

    /// <summary>Is the Item Workshop window (or the Paper tab) open?</summary>
    [TestHook("renameit.windowOpen")]
    static bool WindowOpen() =>
        global::DrakeRenameit.UI.Toolkit.WorkshopPanel.IsOpen || PaperWallSession.IsActive;

    /// <summary>Close every RenameIt window (Workshop, tab host, wood popups) without saving.</summary>
    [TestHook("renameit.closeWindows")]
    static bool CloseWindows()
    {
        global::DrakeRenameit.UI.Toolkit.WorkshopPanel.HideFromHost();
        global::DrakeRenameit.UI.Toolkit.PieceWorkshopPanel.Hide();
        global::DrakeRenameit.UI.Toolkit.AnimalWorkshopPanel.Hide();
        global::DrakeRenameit.UI.Toolkit.PinEditorPanel.Hide();
        DrakeModsLibs.UI.DrakeTabHost.Close();
        global::DrakeRenameit.UI.UIPanels.CloseAllRenameEditingUi();
        if (PaperWallSession.IsActive)
            PaperWallSession.End();
        return true;
    }

    [TestHook("renameit.elevated")]
    static bool Elevated() => RenameitPermission.IsElevatedForOverrides(P);

    /// <summary>Is the local player on the mod VIP list that counts (ignores AllowAdminOverride)? Remote clients trust only what the host pushed.</summary>
    [TestHook("renameit.isModVip")]
    static bool IsModVip() => RenameitPermission.IsModVip(P);

    /// <summary>The VipList value this client sees (synced from the server, or the local cfg when not connected).</summary>
    [TestHook("renameit.vipList")]
    static string VipListValue() => RenameitConfig.VipList;

    // ---------- editing (same apply code as the menus)

    /// <summary>
    /// Edit as the current player. op = name | desc | craftedBy, text ("" resets that field), label (crafted-by line label).
    /// Returns false (and shows the denial message, like the menu) when not allowed. Blank paper turns into a Written Page.
    /// </summary>
    [TestHook("renameit.edit")]
    static bool Edit(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var op = Op(S(args, "op", "name"));
        var text = Cap(op, S(args, "text"));
        if (!Can(op, item, showError: true))
            return false;

        if (PaperItem.IsBlankPaper(item) && op != RenamePermissionOperation.EditCraftedByLabel)
        {
            if (text.Trim().Length == 0)
                return false;
            var written = PaperWriteConverter.PeelBlankToWritten(item,
                op == RenamePermissionOperation.RenameItemName ? text : null,
                op == RenamePermissionOperation.RewriteDescription ? text : null, P);
            return written != null;
        }

        DrakeRenameit.CurrentItem = item;
        try
        {
            switch (op)
            {
                case RenamePermissionOperation.RenameItemName:
                    DrakeRenameit.RenameItem(text);
                    break;
                case RenamePermissionOperation.RewriteDescription:
                    DrakeRenameit.RewriteItemDesc(text);
                    break;
                default:
                    if (item.m_crafterID == 0L && string.IsNullOrEmpty(item.m_crafterName))
                    {
                        item.m_crafterID = P.GetPlayerID();
                        item.m_crafterName = P.GetPlayerName();
                    }

                    CustomizeLibsAPI.SetCraftedByDisplay(item, text);
                    var label = S(args, "lineLabel");
                    if (label.Length > 0 && (RenameitConfig.CraftedByLabelCustomizable || RenameitPermission.IsElevatedForOverrides(P)))
                    {
                        var allowed = RenameitConfig.GetCraftedByAllowedLabelsList();
                        if (!allowed.Skip(1).Contains(label))
                            return false;
                        CustomizeLibsAPI.SetCraftedByLineLabel(item, label);
                    }

                    break;
            }
        }
        finally
        {
            DrakeRenameit.CurrentItem = null;
        }

        return true;
    }

    /// <summary>Reset: op = all (the Reset All button) or name / desc / craftedBy.</summary>
    [TestHook("renameit.reset")]
    static bool Reset(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var op = S(args, "op", "all").ToLowerInvariant();
        if (op == "all")
        {
            if (!DrakeRenameit.CanResetAnyCustomization(item))
                return false;
            DrakeRenameit.ResetAllCustomizations(item);
            return true;
        }

        var o = Op(op);
        if (o != RenamePermissionOperation.EditCraftedByLabel && !Can(o, item, true))
            return false;
        switch (o)
        {
            case RenamePermissionOperation.RenameItemName: DrakeRenameit.resetName(item); break;
            case RenamePermissionOperation.RewriteDescription: DrakeRenameit.resetDesc(item); break;
            default: CustomizeLibsAPI.ClearCraftedByOverrides(item); break;
        }

        return true;
    }

    /// <summary>Name as shown in the inventory (with durability label, localized).</summary>
    [TestHook("renameit.name")]
    static string Name(Dictionary<string, object?> args) => Shown(Item(args));

    [TestHook("renameit.desc")]
    static string Desc(Dictionary<string, object?> args) => Loc(DrakeRenameit.getPropperDesc(Item(args)));

    /// <summary>Crafted-by line as shown: "Label: name".</summary>
    [TestHook("renameit.craftedBy")]
    static string CraftedBy(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var label = item.m_customData != null && item.m_customData.TryGetValue(DrakeRenameit.DrakeCraftedByLineLabel, out var l) && l.Length > 0
            ? l
            : Loc("$item_crafter");
        return label + ": " + DrakeRenameit.getCraftedByDisplay(item);
    }

    /// <summary>The real crafter (owner) name, or "" when unowned.</summary>
    [TestHook("renameit.owner")]
    static string Owner(Dictionary<string, object?> args) => Item(args).m_crafterName ?? "";

    /// <summary>Make a stack someone else's (owner = name, id optional) or unowned (owner = "").</summary>
    [TestHook("renameit.setOwner")]
    static bool SetOwner(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var owner = S(args, "owner");
        if (owner.Equals("me", StringComparison.OrdinalIgnoreCase) || owner.Equals(P.GetPlayerName(), StringComparison.OrdinalIgnoreCase))
        {
            item.m_crafterName = P.GetPlayerName();
            item.m_crafterID = P.GetPlayerID();
            return true;
        }

        item.m_crafterName = owner;
        item.m_crafterID = owner.Length == 0 ? 0L : I(args, "id", 300000 + Math.Abs(owner.GetStableHashCode() % 100000));
        return true;
    }

    [TestHook("renameit.quality")]
    static int Quality(Dictionary<string, object?> args) => Item(args).m_quality;

    /// <summary>Custom data value on the stack (e.g. Drake_Rename), "" when missing.</summary>
    [TestHook("renameit.data")]
    static string Data(Dictionary<string, object?> args)
    {
        var item = Item(args);
        return item.m_customData != null && item.m_customData.TryGetValue(S(args, "key"), out var v) ? v : "";
    }

    /// <summary>Set (or with value "" remove) a custom data key on the stack, e.g. a tag like Drake_NoRename.</summary>
    [TestHook("renameit.setData")]
    static bool SetData(Dictionary<string, object?> args)
    {
        var item = Item(args);
        item.m_customData ??= new Dictionary<string, string>();
        var key = S(args, "key");
        var value = S(args, "value");
        if (value.Length == 0)
            item.m_customData.Remove(key);
        else
            item.m_customData[key] = value;
        return true;
    }

    // ---------- unlock cost

    [TestHook("renameit.unlock")]
    static bool Unlock(Dictionary<string, object?> args) => DrakeRenameit.TryPayRenameUnlock(Item(args));

    [TestHook("renameit.isUnlocked")]
    static bool IsUnlocked(Dictionary<string, object?> args) => DrakeRenameit.IsRenameUnlocked(Item(args));

    [TestHook("renameit.showsUnlock")]
    static bool ShowsUnlock(Dictionary<string, object?> args) => DrakeRenameit.ShowUnlockButton(Item(args));

    // ---------- shared (public rewrite)

    /// <summary>Turn Shared on/off as the current player; false when they may not.</summary>
    [TestHook("renameit.share")]
    static bool Share(Dictionary<string, object?> args)
    {
        var item = Item(args);
        if (!RenamePermissionManager.CanTogglePublicRewriteFlag(item, P))
            return false;
        RenamePermissionManager.SetPublicRewriteFlag(item, B(args, "on", true));
        return true;
    }

    [TestHook("renameit.isShared")]
    static bool IsShared(Dictionary<string, object?> args) => RenamePermissionManager.HasPublicRewriteFlag(Item(args));

    // ---------- stacks

    [TestHook("renameit.stackCount")]
    static int StackCount(Dictionary<string, object?> args) => Stacks(S(args, "prefab")).Count;

    /// <summary>Amounts of each stack, in inventory order, e.g. "5,5".</summary>
    [TestHook("renameit.stackSizes")]
    static string StackSizes(Dictionary<string, object?> args) =>
        string.Join(",", Stacks(S(args, "prefab")).Select(i => i.m_stack));

    /// <summary>Split <c>amount</c> off a stack into a free slot (like shift-dragging).</summary>
    [TestHook("renameit.split")]
    static bool Split(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var amount = I(args, "amount", item.m_stack / 2);
        if (amount <= 0 || amount >= item.m_stack)
            return false;
        var inv = P.GetInventory();
        // a truly empty cell (AddItem onto an occupied cell would merge right back)
        var free = new Vector2i(-1, -1);
        for (var y = 0; y < inv.GetHeight() && free.x < 0; y++)
        for (var x = 0; x < inv.GetWidth(); x++)
        {
            if (inv.GetItemAt(x, y) != null)
                continue;
            free = new Vector2i(x, y);
            break;
        }

        if (free.x < 0)
            return false;
        var clone = item.Clone();
        clone.m_stack = amount;
        item.m_stack -= amount;
        clone.m_gridPos = free;
        // straight into the grid like the split dialog: AddItem would stack it back onto the source first
        inv.GetAllItems().Add(clone);
        // Changed(bool success = false, bool cheatedStateChanged = false) on 1.0; pass defaults for whatever it takes
        var changed = AccessTools.Method(typeof(Inventory), "Changed");
        if (changed != null)
            changed.Invoke(inv, changed.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray());
        return true;
    }

    /// <summary>Drag stack <c>from</c> onto stack <c>to</c> (indexes of the same prefab). True when they merged.</summary>
    [TestHook("renameit.dragMerge")]
    static bool DragMerge(Dictionary<string, object?> args)
    {
        var prefab = S(args, "prefab");
        var stacks = Stacks(prefab);
        var from = I(args, "from", 1);
        var to = I(args, "to", 0);
        if (stacks.Count <= Math.Max(from, to))
            throw new InvalidOperationException($"need at least {Math.Max(from, to) + 1} stacks of {prefab}");
        var src = stacks[from];
        var dst = stacks[to];
        var inv = P.GetInventory();
        var before = stacks.Count;
        var move = AccessTools.Method(typeof(Inventory), "MoveItemToThis",
            new[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int) });
        if (move == null)
            throw new InvalidOperationException("Inventory.MoveItemToThis not found");
        move.Invoke(inv, new object[] { inv, src, src.m_stack, dst.m_gridPos.x, dst.m_gridPos.y });
        return Stacks(prefab).Count < before;
    }

    /// <summary>Drop every stack of the prefab on the ground and pick them all up again (the auto-pickup merge path).</summary>
    [TestHook("renameit.dropAndPickup")]
    static int DropAndPickup(Dictionary<string, object?> args)
    {
        var prefab = S(args, "prefab");
        var player = P;
        var inv = player.GetInventory();
        var drops = new List<ItemDrop>();
        foreach (var item in Stacks(prefab))
        {
            inv.RemoveItem(item);
            var pos = player.transform.position + player.transform.forward * 1.2f + Vector3.up * 0.3f;
            var drop = ItemDrop.DropItem(item, item.m_stack, pos, Quaternion.identity);
            if (drop != null)
                drops.Add(drop);
        }

        var pickup = typeof(Humanoid).GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(m => m.Name == "Pickup" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType == typeof(GameObject))
                     ?? throw new InvalidOperationException("Humanoid.Pickup not found");
        foreach (var drop in drops)
        {
            var ps = pickup.GetParameters();
            var call = new object[ps.Length];
            call[0] = drop.gameObject;
            for (var i = 1; i < ps.Length; i++)
                call[i] = ps[i].ParameterType == typeof(bool) ? false : (ps[i].HasDefaultValue ? ps[i].DefaultValue! : null!);
            pickup.Invoke(player, call);
        }

        return Stacks(prefab).Count;
    }

    // ---------- durability, upgrade

    /// <summary>Set durability to a fraction of max (0 = broken, 1 = pristine).</summary>
    [TestHook("renameit.durability")]
    static bool Durability(Dictionary<string, object?> args)
    {
        var item = Item(args);
        if (!item.m_shared.m_useDurability)
            return false;
        item.m_durability = item.GetMaxDurability() * Mathf.Clamp01(F(args, "fraction", 1f));
        return true;
    }

    /// <summary>Upgrade the stack one level through the game's own crafting code (no materials or station needed).</summary>
    [TestHook("renameit.upgrade")]
    static bool Upgrade(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var gui = InventoryGui.instance ?? throw new InvalidOperationException("no InventoryGui");
        var recipe = ObjectDB.instance.GetRecipe(item) ?? throw new InvalidOperationException("no recipe for that item");
        if (item.m_quality >= item.m_shared.m_maxQuality)
            return false;

        var before = item.m_quality;
        var noCost = AccessTools.Field(typeof(Player), "m_noPlacementCost");
        var oldNoCost = noCost?.GetValue(P);
        AccessTools.Field(typeof(InventoryGui), "m_craftRecipe")?.SetValue(gui, recipe);
        AccessTools.Field(typeof(InventoryGui), "m_craftUpgradeItem")?.SetValue(gui, item);
        try
        {
            noCost?.SetValue(P, true);
            AccessTools.Method(typeof(InventoryGui), "DoCrafting")?.Invoke(gui, new object[] { P });
        }
        finally
        {
            noCost?.SetValue(P, oldNoCost);
            AccessTools.Field(typeof(InventoryGui), "m_craftUpgradeItem")?.SetValue(gui, null);
        }

        return P.GetInventory().GetAllItems().Any(i => i.m_shared.m_name == item.m_shared.m_name && i.m_quality > before);
    }

    // ---------- item stands

    static ItemStand Stand(Dictionary<string, object?> args, GameObject? target)
    {
        var stand = target != null ? target.GetComponentInChildren<ItemStand>() : null;
        if (stand == null)
        {
            var best = float.MaxValue;
            foreach (var s in UnityEngine.Object.FindObjectsOfType<ItemStand>())
            {
                var d = Vector3.Distance(s.transform.position, P.transform.position);
                if (d < best)
                {
                    best = d;
                    stand = s;
                }
            }
        }

        return stand ?? throw new InvalidOperationException("no item stand nearby");
    }

    /// <summary>Put the stack on an item stand (target = tagged stand, else the nearest).</summary>
    [TestHook("renameit.standPut")]
    static bool StandPut(Dictionary<string, object?> args, GameObject? target = null)
    {
        var stand = Stand(args, target);
        return stand.UseItem(P, Item(args));
    }

    /// <summary>Take the item off the stand into the inventory (as if pressing E and picking it up).</summary>
    [TestHook("renameit.standTake")]
    static bool StandTake(Dictionary<string, object?> args, GameObject? target = null)
    {
        var stand = Stand(args, target);
        var before = new HashSet<ItemDrop>(UnityEngine.Object.FindObjectsOfType<ItemDrop>());
        // vanilla only takes from a stand on hold-E (and silently refuses without ward access)
        if (!stand.Interact(P, true, false))
            return false;

        foreach (var drop in UnityEngine.Object.FindObjectsOfType<ItemDrop>())
        {
            if (before.Contains(drop) || Vector3.Distance(drop.transform.position, stand.transform.position) > 4f)
                continue;
            return P.Pickup(drop.gameObject, false, false);
        }

        return false;
    }

    /// <summary>The stand's hover text (what a player looking at it sees), localized.</summary>
    [TestHook("renameit.standHover")]
    static string StandHover(Dictionary<string, object?> args, GameObject? target = null) => Loc(Stand(args, target).GetHoverText() ?? "");

    // ---------- placed pieces (1.4 piece rename)

    /// <summary>
    /// The piece on the tagged target, else the nearest piece with a nameable hover. Does not check the config, so tests
    /// can also look at pieces while renaming is off or the piece is excluded (see renameit.pieceNameable).
    /// </summary>
    static Piece NameablePiece(GameObject? target)
    {
        if (target != null)
        {
            var own = target.GetComponentInParent<Piece>() ?? target.GetComponentInChildren<Piece>();
            if (own == null || Pieces.PieceRename.FirstNameableHover(own) == null)
                throw new InvalidOperationException($"{target.name} has no hover name a custom name could replace");
            return own;
        }
        Piece? best = null;
        var bestDist = float.MaxValue;
        foreach (var piece in UnityEngine.Object.FindObjectsOfType<Piece>())
        {
            if (Pieces.PieceRename.FirstNameableHover(piece) == null)
                continue;
            var d = Vector3.Distance(piece.transform.position, P.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = piece;
            }
        }
        return best ?? throw new InvalidOperationException("no nameable piece nearby");
    }

    /// <summary>Would looking at this piece offer piece renaming at all (feature on, a hover RenameIt handles)?</summary>
    [TestHook("renameit.pieceNameable")]
    static bool PieceNameable(Dictionary<string, object?> args, GameObject? target = null)
    {
        var piece = target != null ? target.GetComponentInParent<Piece>() ?? target.GetComponentInChildren<Piece>() : NameablePiece(null);
        if (piece == null)
            throw new InvalidOperationException("no piece on that target");
        return Pieces.PieceRename.FirstNameableHover(piece) is Component h && Pieces.PieceRename.NameablePiece(h.gameObject) == piece;
    }

    static readonly System.Reflection.FieldInfo? ShieldGhostField = HarmonyLib.AccessTools.Field(typeof(ShieldGenerator), "m_isPlacementGhost");

    /// <summary>
    /// Sweeps buildable prefabs (comma separated): spawns each briefly with me as the builder and reports which can be named.
    /// (A shield generator's placement-ghost flag is set before it goes; see the finally block.)
    /// Returns "ok=N;missing=[..];notNameable=[..];denied=[..];badName=[..]". notNameable = no hover RenameIt handles (fires, stands, signs),
    /// denied = the rules refuse the builder, badName = the new name did not become the display name.
    /// </summary>
    [TestHook("renameit.pieceSweep")]
    static string PieceSweep(Dictionary<string, object?> args)
    {
        var names = S(args, "prefabs").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(n => n.Trim()).Where(n => n.Length > 0).ToList();
        var missing = new List<string>();
        var notNameable = new List<string>();
        var denied = new List<string>();
        var badName = new List<string>();
        var ok = 0;
        foreach (var n in names)
        {
            var prefab = ZNetScene.instance.GetPrefab(n);
            if (prefab == null || prefab.GetComponent<Piece>() == null)
            {
                missing.Add(n);
                continue;
            }

            var go = UnityEngine.Object.Instantiate(prefab, P.transform.position + P.transform.forward * 3f, Quaternion.identity);
            try
            {
                var piece = go.GetComponent<Piece>();
                AccessTools.Field(typeof(Piece), "m_creator")?.SetValue(piece, P.GetPlayerID());
                if (Pieces.PieceRename.FirstNameableHover(piece) is not Component hover || Pieces.PieceRename.NameablePiece(hover.gameObject) != piece)
                {
                    notNameable.Add(n);
                    continue;
                }

                if (!Pieces.PieceRename.CanRename(piece, P, false))
                {
                    denied.Add(n + "{enabled=" + RenameitConfig.PieceRenameEnabled + ",adminOnly=" + RenameitConfig.PieceRenameAdminOnly
                               + ",excluded=" + Pieces.PieceRename.IsExcluded(piece) + ",built=" + Pieces.PieceRename.IsPlayerBuilt(piece)
                               + ",builder=" + Pieces.PieceRename.IsBuilder(piece, P) + ",creator=" + piece.GetCreator() + ",me=" + P.GetPlayerID() + "}");
                    continue;
                }

                Pieces.PieceRename.SetCustomName(piece, "Sweep Name");
                if (Pieces.PieceRename.DisplayName(piece) != "Sweep Name")
                    badName.Add(n);
                else
                    ok++;
            }
            catch (Exception ex)
            {
                badName.Add(n + "(" + ex.GetType().Name + ")");
            }
            finally
            {
                // A shield generator removed in the frame it was made never ran Start, and its OnDestroy then throws on the dome
                // effect it never set up. The game skips that cleanup for placement ghosts, which is all this brief copy is.
                foreach (var shield in go.GetComponentsInChildren<ShieldGenerator>(true))
                    ShieldGhostField?.SetValue(shield, true);
                ZNetScene.instance.Destroy(go);
            }
        }

        return $"ok={ok};missing=[{string.Join(",", missing)}];notNameable=[{string.Join(",", notNameable)}];denied=[{string.Join(",", denied)}];badName=[{string.Join(",", badName)}]";
    }

    /// <summary>Opens the inventory window (the equipment mods draw their slots when it is open).</summary>
    [TestHook("renameit.openInventory")]
    static bool OpenInventory(Dictionary<string, object?> args)
    {
        var gui = InventoryGui.instance ?? throw new InvalidOperationException("no InventoryGui");
        if (!InventoryGui.IsVisible())
            gui.Show(null);
        return InventoryGui.IsVisible();
    }

    /// <summary>
    /// What the open inventory's tooltips call this item: scans every active UITooltip topic. "result=custom-only" is what
    /// we want (the renamed name, never the vanilla one); "vanilla-present" is the equipment-slot bug; "none" means the UI
    /// does not use UITooltip topics for it (screenshot / manual check).
    /// </summary>
    [TestHook("renameit.slotTooltips")]
    static string SlotTooltips(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var custom = Shown(item);
        var vanilla = Localization.instance.Localize(item.m_shared.m_name);
        int c = 0, v = 0;
        var where = new List<string>();
        foreach (var t in Resources.FindObjectsOfTypeAll<UITooltip>())
        {
            if (t == null || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.m_topic))
                continue;
            var topic = Localization.instance.Localize(t.m_topic);
            var kind = topic.Equals(custom, StringComparison.OrdinalIgnoreCase) ? "custom" : topic.Equals(vanilla, StringComparison.OrdinalIgnoreCase) ? "vanilla" : null;
            if (kind == null)
                continue;
            if (kind == "custom") c++; else v++;
            if (where.Count < 6)
            {
                var path = t.name;
                for (var tr = t.transform.parent; tr != null && path.Length < 90; tr = tr.parent)
                    path = tr.name + "/" + path;
                where.Add(kind + "@" + path);
            }
        }

        var result = v > 0 ? "vanilla-present" : c > 0 ? "custom-only" : "none";
        return $"result={result};custom={c};vanilla={v};name={custom};at=[{string.Join(" | ", where)}]";
    }

    static Vector2? _slotHoverPoint;
    static float _slotHoverUntil;
    static SlotHoverHold? _slotHoverHold;

    /// <summary>Keeps the virtual mouse on the slot. The inventory tooltip follows the Input System mouse, and one write is not enough.</summary>
    sealed class SlotHoverHold : MonoBehaviour
    {
        void LateUpdate()
        {
            if (!_slotHoverPoint.HasValue || Time.realtimeSinceStartup > _slotHoverUntil)
            {
                enabled = false;
                return;
            }

            TrySetMouse(_slotHoverPoint.Value);
        }
    }

    /// <summary>
    /// Hovers the slot that shows this item. Parks the virtual mouse on the icon (the same way a player resting there does)
    /// so the game opens its tooltip. Read it with renameit.shownTooltip.
    /// </summary>
    [TestHook("renameit.hoverSlot")]
    static string HoverSlot(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var icon = item.GetIcon();
        UnityEngine.UI.Image? hit = null;
        var path = "";
        foreach (var img in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Image>())
        {
            if (img == null || img.sprite == null || img.sprite != icon || !img.gameObject.activeInHierarchy || img.canvas == null)
                continue;
            if (img.canvasRenderer != null && img.canvasRenderer.cull)
                continue;
            if (img.color.a <= 0.01f)
                continue;
            hit = img;
            path = img.name;
            for (var tr = img.transform.parent; tr != null && path.Length < 80; tr = tr.parent)
                path = tr.name + "/" + path;
            // The inventory grid is the slot these tests read. A second copy (hotbar) is only a fallback.
            if (path.IndexOf("PlayerGrid", StringComparison.OrdinalIgnoreCase) >= 0)
                break;
        }

        if (hit == null)
            return "hovered=0;at=[]";

        var rt = hit.rectTransform;
        var canvas = rt.GetComponentInParent<Canvas>();
        var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var point = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        _slotHoverPoint = point;
        _slotHoverUntil = Time.realtimeSinceStartup + 3f;
        if (_slotHoverHold == null)
        {
            var go = new GameObject("RenameItSlotHover");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _slotHoverHold = go.AddComponent<SlotHoverHold>();
        }

        _slotHoverHold.enabled = true;
        var parked = TrySetMouse(point);
        var es = UnityEngine.EventSystems.EventSystem.current;
        var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = point };
        UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hit.gameObject, ped, UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
        return $"hovered=1;mouse={(parked ? "parked" : "pointer-only")};at=[{path}]";
    }

    /// <summary>Writes a screen position into the Input System mouse. False when that mouse is not there.</summary>
    static bool TrySetMouse(Vector2 screenPos)
    {
        try
        {
            var mouseType = AccessTools.TypeByName("UnityEngine.InputSystem.Mouse");
            var stateType = AccessTools.TypeByName("UnityEngine.InputSystem.LowLevel.InputState");
            if (mouseType == null || stateType == null)
                return false;
            var mouse = mouseType.GetProperty("current", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (mouse == null)
                return false;
            var control = AccessTools.Property(mouseType, "position")?.GetValue(mouse)
                          ?? AccessTools.Property(mouseType.BaseType, "position")?.GetValue(mouse);
            if (control == null)
                return false;
            var change = stateType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "Change" && m.IsGenericMethodDefinition && m.GetParameters().Length == 4
                                     && m.GetParameters()[1].ParameterType.IsGenericParameter);
            if (change == null)
                return false;
            var ps = change.GetParameters();
            change.MakeGenericMethod(typeof(Vector2)).Invoke(null, new object?[]
            {
                control, screenPos, Enum.ToObject(ps[2].ParameterType, 0), Activator.CreateInstance(ps[3].ParameterType)
            });
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>The tooltip the game is showing right now, texts joined by " | " (rich text stripped); "" when none.</summary>
    [TestHook("renameit.shownTooltip")]
    static string ShownTooltip(Dictionary<string, object?> args)
    {
        var go = AccessTools.Field(typeof(UITooltip), "m_tooltip")?.GetValue(null) as GameObject;
        if (go == null || !go.activeInHierarchy)
            return "";
        var texts = go.GetComponentsInChildren<TMPro.TMP_Text>(false).Select(t => t.text).Where(t => !string.IsNullOrWhiteSpace(t)).Take(3);
        return System.Text.RegularExpressions.Regex.Replace(string.Join(" | ", texts), "<[^>]+>", "").Replace('\n', ' ').Trim();
    }

    /// <summary>
    /// Description and Crafted-by in the tooltips the open inventory has already filled in: how many show the custom description
    /// (descCustom), still show the vanilla one (descVanilla), and show the custom Crafted-by text (craftedCustom).
    /// descVanilla must be 0 once the item has a custom description.
    /// </summary>
    [TestHook("renameit.slotTexts")]
    static string SlotTexts(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var loc = Localization.instance;
        var customDesc = loc.Localize(CustomizeLibsAPI.GetProperDescription(item, item.m_shared.m_description) ?? "");
        var vanillaDesc = loc.Localize(item.m_shared.m_description ?? "");
        var crafted = CustomizeLibsAPI.GetCraftedByDisplay(item) ?? "";
        int dc = 0, dv = 0, cc = 0;
        foreach (var t in Resources.FindObjectsOfTypeAll<UITooltip>())
        {
            if (t == null || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.m_text))
                continue;
            var text = loc.Localize(t.m_text);
            if (customDesc.Length > 0 && text.IndexOf(customDesc, StringComparison.Ordinal) >= 0) dc++;
            if (vanillaDesc.Length > 0 && vanillaDesc != customDesc && text.IndexOf(vanillaDesc, StringComparison.Ordinal) >= 0) dv++;
            if (crafted.Length > 0 && text.IndexOf(crafted, StringComparison.Ordinal) >= 0) cc++;
        }

        return $"descCustom={dc};descVanilla={dv};craftedCustom={cc};desc={customDesc};crafted={crafted}";
    }

    /// <summary>The categories PieceExcludedCategory matches for this piece, comma separated.</summary>
    [TestHook("renameit.pieceCategories")]
    static string PieceCategories(Dictionary<string, object?> args, GameObject? target = null) =>
        string.Join(",", Pieces.PieceRename.CategoriesOf(NameablePiece(target)));

    [TestHook("renameit.pieceCan")]
    static bool PieceCan(Dictionary<string, object?> args, GameObject? target = null) =>
        Pieces.PieceRename.CanRename(NameablePiece(target), P, flash: false);

    /// <summary>Renames like Save in the prompt (same permission check); text "" restores the normal name.</summary>
    [TestHook("renameit.pieceRename")]
    static bool PieceRenameHook(Dictionary<string, object?> args, GameObject? target = null)
    {
        var piece = NameablePiece(target);
        if (!Pieces.PieceRename.CanRename(piece, P, flash: false))
            return false;
        Pieces.PieceRename.SetCustomName(piece, S(args, "text"));
        return true;
    }

    /// <summary>Turns Shared on/off like the switch (builder or admin only); false when not allowed.</summary>
    [TestHook("renameit.pieceShare")]
    static bool PieceShare(Dictionary<string, object?> args, GameObject? target = null)
    {
        var piece = NameablePiece(target);
        if (!Pieces.PieceRename.CanChangeShared(piece, P))
            return false;
        Pieces.PieceRename.SetShared(piece, B(args, "on", true));
        return true;
    }

    [TestHook("renameit.pieceIsShared")]
    static bool PieceIsShared(Dictionary<string, object?> args, GameObject? target = null) =>
        Pieces.PieceRename.IsShared(NameablePiece(target));

    /// <summary>True while the standalone piece workshop is open (not the Name tab inside the Lock menu).</summary>
    [TestHook("renameit.pieceWindow")]
    static bool PieceWindow() => global::DrakeRenameit.UI.Toolkit.PieceWorkshopPanel.IsOpen;

    /// <summary>The next piece workshop open receives one E, the character a held Use key types into the name.</summary>
    [TestHook("renameit.armPieceOpeningKey")]
    static bool ArmPieceOpeningKey()
    {
        global::DrakeRenameit.UI.Toolkit.PieceWorkshopPanel.ArmOpeningKey();
        return true;
    }

    /// <summary>The name in the open piece workshop. Fails when it is not the piece's own name (a stray E from Shift+E).</summary>
    [TestHook("renameit.pieceWindowName")]
    static string PieceWindowName()
    {
        if (!global::DrakeRenameit.UI.Toolkit.PieceWorkshopPanel.IsOpen)
            throw new InvalidOperationException("piece workshop is not open");
        var plain = global::DrakeRenameit.UI.Toolkit.PieceWorkshopPanel.OpenPlainName;
        var expected = global::DrakeRenameit.UI.Toolkit.PieceWorkshopPanel.OpenDefaultName;
        if (!string.Equals(plain, expected, StringComparison.Ordinal))
            throw new InvalidOperationException($"workshop name is '{plain}', the default is '{expected}'");
        return plain;
    }

    /// <summary>Opens the piece editor as Shift+Use would (when allowed); true when the Workshop window is showing.</summary>
    [TestHook("renameit.pieceOpen")]
    static bool PieceOpen(Dictionary<string, object?> args, GameObject? target = null)
    {
        var piece = NameablePiece(target);
        if (!Pieces.PieceRename.CanRename(piece, P, flash: false))
            return false;
        Pieces.PieceRename.OpenEditor(piece);
        return global::DrakeRenameit.UI.Toolkit.PieceWorkshopPanel.IsOpen;
    }

    // ---------- animals

    static Tameable Animal(GameObject? target)
    {
        var own = target != null ? target.GetComponentInParent<Tameable>() ?? target.GetComponentInChildren<Tameable>() : null;
        if (own != null)
            return own;
        Tameable? best = null;
        var bestDist = float.MaxValue;
        foreach (var t in UnityEngine.Object.FindObjectsOfType<Tameable>())
        {
            var d = Vector3.Distance(t.transform.position, P.transform.position);
            if (d < bestDist)
            {
                best = t;
                bestDist = d;
            }
        }

        return best ?? throw new InvalidOperationException("no tameable animal nearby");
    }

    /// <summary>Tames the tagged creature (the suite's spawn step has no tamed option).</summary>
    [TestHook("renameit.animalTame")]
    static bool AnimalTame(Dictionary<string, object?> args, GameObject? target = null)
    {
        var character = (target != null ? target.GetComponentInParent<Character>() : null) ?? throw new InvalidOperationException("no creature tagged");
        character.SetTamed(true);
        return true;
    }

    [TestHook("renameit.animalCan")]
    static bool AnimalCan(Dictionary<string, object?> args, GameObject? target = null) =>
        Animals.AnimalRename.CanRename(Animal(target), P, flash: false);

    /// <summary>Saves a name the way the window does (policy applied, namer remembered); false when the player may not. The write reaches the animal a frame later.</summary>
    [TestHook("renameit.animalSet")]
    static bool AnimalSet(Dictionary<string, object?> args, GameObject? target = null)
    {
        var animal = Animal(target);
        if (!Animals.AnimalRename.CanRename(animal, P, flash: false))
            return false;
        Animals.AnimalRename.SetName(animal, S(args, "text"), args.ContainsKey("locked") ? B(args, "locked") : null);
        return true;
    }

    [TestHook("renameit.animalName")]
    static string AnimalName(Dictionary<string, object?> args, GameObject? target = null) =>
        Animals.AnimalRename.GetCustomName(Animal(target));

    /// <summary>What the name label and vanilla messages use for the animal.</summary>
    [TestHook("renameit.animalHoverName")]
    static string AnimalHoverName(Dictionary<string, object?> args, GameObject? target = null) =>
        Animal(target).GetHoverName();

    [TestHook("renameit.animalSanitize")]
    static string AnimalSanitize(Dictionary<string, object?> args, GameObject? target = null) =>
        Animals.AnimalRename.Sanitize(S(args, "text"));

    [TestHook("renameit.animalLocked")]
    static bool AnimalLocked(Dictionary<string, object?> args, GameObject? target = null) =>
        Animals.AnimalRename.IsLocked(Animal(target));

    [TestHook("renameit.animalLock")]
    static bool AnimalLock(Dictionary<string, object?> args, GameObject? target = null)
    {
        var animal = Animal(target);
        if (!Animals.AnimalRename.CanChangeLock(animal, P))
            return false;
        Animals.AnimalRename.SetLocked(animal, B(args, "on", true));
        return true;
    }

    [TestHook("renameit.animalOpen")]
    static bool AnimalOpen(Dictionary<string, object?> args, GameObject? target = null)
    {
        var animal = Animal(target);
        if (!Animals.AnimalRename.CanRename(animal, P, flash: false))
            return false;
        Animals.AnimalRename.OpenEditor(animal);
        return global::DrakeRenameit.UI.Toolkit.AnimalWorkshopPanel.IsOpen;
    }

    /// <summary>What the creature's name label (the one over its head) reads: Character.GetHoverName.</summary>
    [TestHook("renameit.creatureHoverName")]
    static string CreatureHoverName(Dictionary<string, object?> args, GameObject? target = null) =>
        (target != null ? target.GetComponentInParent<Character>() : null)?.GetHoverName() ?? "";

    // ---------- map pins

    static Minimap.PinData? _testPin;

    /// <summary>Adds a pin of ours to the map 50 m east of the player (the game's own AddPin, saved like a placed pin).</summary>
    [TestHook("renameit.pinAdd")]
    static bool PinAdd(Dictionary<string, object?> args, GameObject? target = null)
    {
        var map = Minimap.instance ?? throw new InvalidOperationException("no minimap");
        var pos = P.transform.position + Vector3.right * 50f;
        var method = typeof(Minimap).GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .First(m => m.Name == "AddPin" && m.GetParameters().Length >= 6);
        var parameters = method.GetParameters();
        var values = new object?[parameters.Length];
        values[0] = pos;
        values[1] = Minimap.PinType.Icon3;
        values[2] = S(args, "text", "Test pin");
        values[3] = true;
        values[4] = false;
        values[5] = 0L;
        for (var i = 6; i < values.Length; i++)
            values[i] = parameters[i].ParameterType.IsValueType ? Activator.CreateInstance(parameters[i].ParameterType) : null;
        _testPin = method.Invoke(map, values) as Minimap.PinData;
        return _testPin != null;
    }

    static Minimap.PinData TestPin => _testPin ?? throw new InvalidOperationException("add a pin first (renameit.pinAdd)");

    [TestHook("renameit.pinEdit")]
    static bool PinEditHook(Dictionary<string, object?> args, GameObject? target = null)
    {
        var type = Enum.TryParse<Minimap.PinType>(S(args, "type", "Icon3"), out var t) ? t : Minimap.PinType.Icon3;
        global::DrakeRenameit.Map.PinEdit.Apply(TestPin, S(args, "text"), S(args, "colour"), type, B(args, "checked"));
        return true;
    }

    /// <summary>name | styled name | colour | icon | crossed off, as the pin is now.</summary>
    [TestHook("renameit.pinInfo")]
    static string PinInfo(Dictionary<string, object?> args, GameObject? target = null)
    {
        var pin = TestPin;
        return pin.m_name + "|" + global::DrakeRenameit.Map.PinEdit.DisplayName(pin) + "|" + global::DrakeRenameit.Map.PinEdit.Colour(pin) + "|" + pin.m_type + "|" + pin.m_checked;
    }

    /// <summary>What is saved on the character for this world's pins.</summary>
    [TestHook("renameit.pinStored")]
    static string PinStored(Dictionary<string, object?> args, GameObject? target = null)
    {
        var data = P.m_customData;
        var key = "DrakePins_" + ZNet.instance.GetWorldName();
        return data != null && data.TryGetValue(key, out var text) ? text : "";
    }

    [TestHook("renameit.pinOpen")]
    static bool PinOpen(Dictionary<string, object?> args, GameObject? target = null)
    {
        global::DrakeRenameit.UI.Toolkit.PinEditorPanel.Show(TestPin);
        return global::DrakeRenameit.UI.Toolkit.PinEditorPanel.IsOpen;
    }

    [TestHook("renameit.pinRemove")]
    static bool PinRemove(Dictionary<string, object?> args, GameObject? target = null)
    {
        global::DrakeRenameit.Map.PinEdit.Remove(TestPin);
        _testPin = null;
        return true;
    }

    /// <summary>Replaces the saved quick names (<c>text</c>, kind:name entries joined by ||); empty clears them.</summary>
    [TestHook("renameit.quickNamesSet")]
    static bool QuickNamesSet(Dictionary<string, object?> args, GameObject? target = null)
    {
        RenameitConfig.QuickNames = S(args, "text");
        return true;
    }

    /// <summary>What the suggestion drop-down would offer for <c>typed</c> in a <c>kind</c> field, joined by ' | '.</summary>
    [TestHook("renameit.quickNamesSuggest")]
    static string QuickNamesSuggest(Dictionary<string, object?> args, GameObject? target = null) =>
        string.Join(" | ", global::DrakeRenameit.NameLibrary.Suggest(S(args, "kind", "pieces"), S(args, "typed")).Select(s => s.Text));

    /// <summary>Saves a name the way the windows do after Save.</summary>
    [TestHook("renameit.quickNamesAdd")]
    static string QuickNamesAdd(Dictionary<string, object?> args, GameObject? target = null)
    {
        global::DrakeRenameit.NameLibrary.Add(S(args, "kind", "pieces"), S(args, "text"));
        return RenameitConfig.QuickNames;
    }

    /// <summary>First line of the hover (the title) as the HUD shows it: the custom name only, never the old one above or below.</summary>
    [TestHook("renameit.pieceHoverTitle")]
    static string PieceHoverTitle(Dictionary<string, object?> args, GameObject? target = null)
    {
        var text = PieceHover(args, target);
        var nl = text.IndexOf('\n');
        return nl >= 0 ? text.Substring(0, nl) : text;
    }

    /// <summary>Clears the piece's builder, which is how pieces the world generated (dungeon chests and doors) look.</summary>
    [TestHook("renameit.pieceWorldBuilt")]
    static bool PieceWorldBuilt(Dictionary<string, object?> args, GameObject? target = null)
    {
        var piece = NameablePiece(target);
        // Piece.SetCreator took a PlatformUserID in 1.0; write what it writes (field + ZDO "creator") directly.
        AccessTools.Field(typeof(Piece), "m_creator")?.SetValue(piece, 0L);
        var nview = piece.GetComponent<ZNetView>();
        if (nview != null && nview.IsValid())
        {
            nview.ClaimOwnership();
            nview.GetZDO().Set("creator".GetStableHashCode(), 0L);
        }
        return !Pieces.PieceRename.IsPlayerBuilt(piece);
    }

    [TestHook("renameit.pieceName")]
    static string PieceName(Dictionary<string, object?> args, GameObject? target = null) =>
        Pieces.PieceRename.GetCustomName(NameablePiece(target));

    /// <summary>Hover text as the HUD shows it to the current player (custom name + Rename hint when allowed).</summary>
    [TestHook("renameit.pieceHover")]
    static string PieceHover(Dictionary<string, object?> args, GameObject? target = null)
    {
        var piece = NameablePiece(target);
        if (piece == null)
            return "";
        var part = Pieces.PieceRename.FirstNameableHover(piece);
        var vanilla = (part as Hoverable)?.GetHoverText() ?? "";
        if (part == null)
            return Loc(vanilla);
        // Same split as Hud.UpdateCrosshair: a claimed piece (LockSmith's private chest) is not renamable,
        // but a name already stored on it still replaces the title. No Rename hint in that case.
        var nameable = Pieces.PieceRename.NameablePiece(part.gameObject) == piece;
        if (!nameable && Pieces.PieceRename.GetCustomName(piece).Length == 0)
            return Loc(vanilla);
        return Loc(Pieces.PieceRename.ApplyToHoverText(piece, vanilla, P, part as Hoverable, offerRename: nameable));
    }
    /// <summary>
    /// Like standHover, but an exception thrown inside GetHoverText (by any mod's patch) is caught and returned as
    /// "threw: Type: message". The exception still passes through every finalizer on the method first, so ModGuard's
    /// attribution runs exactly as in game; this only stops it failing the test step.
    /// </summary>
    [TestHook("renameit.standHoverCatch")]
    static string StandHoverCatch(Dictionary<string, object?> args, GameObject? target = null)
    {
        try
        {
            return Loc(Stand(args, target).GetHoverText() ?? "");
        }
        catch (Exception ex)
        {
            return $"threw: {ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// Put the stack on the stand through a container-style stand mod (ZenItemStands: the stand carries a
    /// StandInventory, and moving an item into it attaches the item). Reflection only, so RenameIt has no reference
    /// to that mod. Returns false when no such component is on the stand.
    /// </summary>
    [TestHook("renameit.standPutContainer")]
    static bool StandPutContainer(Dictionary<string, object?> args, GameObject? target = null)
    {
        var stand = Stand(args, target);
        Component? standInv = null;
        foreach (var c in stand.GetComponents<Component>())
        {
            for (var t = c?.GetType(); t != null; t = t.BaseType)
                if (t.FullName == "ZenItemStands.StandInventory") { standInv = c; break; }
            if (standInv != null) break;
        }

        if (standInv == null)
            return false;
        var inv = AccessTools.Property(standInv.GetType(), "Inventory")?.GetValue(standInv) as Inventory;
        if (inv == null)
            return false;
        var item = Item(args);
        inv.MoveItemToThis(P.GetInventory(), item);
        return inv.NrOfItems() > 0 && stand.HaveAttachment();
    }

    // ---------- foreign gate (another mod's skipping prefix, e.g. VRPCore's PreventInteractions)

    static Harmony? _foreignGate;

    /// <summary>
    /// on=true installs a first-priority prefix that returns false on ItemStand.UseItem and Sign.Interact — the same
    /// shape as a progression/ward gate from another mod. on=false removes it. Returns whether the gate is now on.
    /// </summary>
    [TestHook("renameit.foreignGate")]
    static bool ForeignGate(Dictionary<string, object?> args)
    {
        var on = !args.TryGetValue("on", out var v) || v is not bool b || b;
        if (on && _foreignGate == null)
        {
            _foreignGate = new Harmony("renameit.tests.foreigngate");
            var block = new HarmonyMethod(AccessTools.Method(typeof(RenameItTestHooks), nameof(ForeignGateBlock))) { priority = Priority.First };
            _foreignGate.Patch(AccessTools.Method(typeof(ItemStand), nameof(ItemStand.UseItem)), prefix: block);
            _foreignGate.Patch(AccessTools.Method(typeof(Sign), nameof(Sign.Interact)), prefix: block);
        }
        else if (!on && _foreignGate != null)
        {
            _foreignGate.UnpatchSelf();
            _foreignGate = null;
        }

        return _foreignGate != null;
    }

    static bool ForeignGateBlock() => false;


    // ---------- paper

    [TestHook("renameit.isWritten")]
    static bool IsWritten(Dictionary<string, object?> args) => PaperItem.IsWrittenPaper(Item(args));

    [TestHook("renameit.isPrinted")]
    static bool IsPrinted(Dictionary<string, object?> args) => PaperItem.IsPrintedPaper(Item(args));

    [TestHook("renameit.isCopy")]
    static bool IsCopy(Dictionary<string, object?> args) => PaperCopyMark.IsCopy(Item(args));

    /// <summary>copies = N separate copies; immutable = true makes one Printed stack of N instead. Uses blank paper.</summary>
    [TestHook("renameit.copy")]
    static bool Copy(Dictionary<string, object?> args)
    {
        var source = Item(args);
        var n = I(args, "copies", 1);
        string err;
        var ok = B(args, "immutable")
            ? PaperCopyService.TryPrintStack(source, n, P, out err)
            : PaperCopyService.TryCopyPages(source, n, P, out err);
        if (!ok)
            RenameitConfig.Log?.LogInfo($"[TestHook] copy refused: {Loc(err)}");
        return ok;
    }

    [TestHook("renameit.canRecycle")]
    static bool CanRecycle(Dictionary<string, object?> args) => PaperRecycleService.CanRecycle(Item(args), P);

    [TestHook("renameit.recycle")]
    static bool Recycle(Dictionary<string, object?> args)
    {
        var ok = PaperRecycleService.TryRecycleToBlank(Item(args), P, out var err);
        if (!ok)
            RenameitConfig.Log?.LogInfo($"[TestHook] recycle refused: {Loc(err)}");
        return ok;
    }

    /// <summary>The paper recipe as "enabled=True station=... cost=Wood:1,Coal:1".</summary>
    [TestHook("renameit.paperRecipe")]
    static string PaperRecipe()
    {
        foreach (var r in ObjectDB.instance.m_recipes)
        {
            if (r == null || r.m_item == null || r.m_item.name != PaperItem.PrefabName)
                continue;
            var cost = string.Join(",", r.m_resources.Where(x => x?.m_resItem != null).Select(x => x.m_resItem.name + ":" + x.m_amount));
            var station = r.m_craftingStation != null ? r.m_craftingStation.name : "";
            return $"enabled={r.m_enabled} station={station} cost={cost}";
        }

        return "missing";
    }

    /// <summary>Max stack size of an item prefab (e.g. Drakes_PieceOfPaper).</summary>
    [TestHook("renameit.maxStack")]
    static int MaxStack(Dictionary<string, object?> args)
    {
        var go = ObjectDB.instance.GetItemPrefab(S(args, "prefab")) ?? throw new InvalidOperationException("unknown prefab");
        return go.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize;
    }

    /// <summary>Item type of an item prefab (Material, Misc...).</summary>
    [TestHook("renameit.itemType")]
    static string ItemType(Dictionary<string, object?> args)
    {
        var go = ObjectDB.instance.GetItemPrefab(S(args, "prefab")) ?? throw new InvalidOperationException("unknown prefab");
        return go.GetComponent<ItemDrop>().m_itemData.m_shared.m_itemType.ToString();
    }

    /// <summary>Is the hammer piece placeable (Drakes_PaperBlank_Upright, Drakes_PaperBlank_Laying, Drakes_PaperStack)?</summary>
    [TestHook("renameit.pieceEnabled")]
    static bool PieceEnabled(Dictionary<string, object?> args)
    {
        var go = ZNetScene.instance.GetPrefab(S(args, "prefab")) ?? throw new InvalidOperationException("unknown piece prefab");
        var piece = go.GetComponent<Piece>() ?? throw new InvalidOperationException("not a piece");
        return piece.m_enabled;
    }

    // ---------- pinned pages

    static PaperWrittenVessel Page()
    {
        PaperWrittenVessel? best = null;
        var bestDist = 30f;
        foreach (var v in UnityEngine.Object.FindObjectsOfType<PaperWrittenVessel>())
        {
            if (v == null || PaperWrittenPlace.IsPlacementGhost(v.gameObject))
                continue;
            var d = Vector3.Distance(v.transform.position, P.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = v;
            }
        }

        return best ?? throw new InvalidOperationException("no pinned page within 30 m");
    }

    /// <summary>
    /// Pin a Written Page from the inventory flat on the ground <c>dz</c> metres in front (through the real place-mode code).
    /// Set BlankPaperPlaceOrientation to "Horizontal Only" first so it lies flat.
    /// </summary>
    [TestHook("renameit.pin")]
    static bool Pin(Dictionary<string, object?> args)
    {
        var item = Item(args);
        var player = P;
        PaperWrittenPlace.BeginPlace(item);
        var table = item.m_shared?.m_buildPieces;
        var piece = table != null ? table.GetSelectedPiece() : null;
        if (piece == null)
            throw new InvalidOperationException("place mode did not start (is it a Written Page on the hotbar, and PaperPlaceEnabled on?)");

        Vector3 pos;
        Quaternion rot;
        if (B(args, "wall"))
        {
            // onto the wall in front of the camera, like aiming the placement ghost at it (orientation: Vertical Only)
            var cam = GameCamera.instance != null ? GameCamera.instance.transform : player.transform;
            var mask = LayerMask.GetMask("piece", "piece_nonsolid", "Default", "static_solid", "terrain");
            if (!Physics.Raycast(cam.position, cam.forward, out var hit, 8f, mask))
                throw new InvalidOperationException("no wall in front of the camera (use lookAt on a wall first)");
            pos = hit.point + hit.normal * 0.01f;
            rot = Quaternion.LookRotation(-hit.normal, Vector3.up);
        }
        else
        {
            pos = player.transform.position + player.transform.forward * F(args, "dz", 2f);
            if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(pos, out var ground))
                pos.y = ground + 0.02f;
            rot = Quaternion.Euler(0f, player.transform.eulerAngles.y + 180f, 0f);
        }

        var place = typeof(Player).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .FirstOrDefault(m => m.Name == "PlacePiece" && m.GetParameters().Length >= 3 && m.GetParameters()[0].ParameterType == typeof(Piece))
                    ?? throw new InvalidOperationException("Player.PlacePiece not found");
        var ps = place.GetParameters();
        var call = new object[ps.Length];
        call[0] = piece;
        call[1] = pos;
        call[2] = rot;
        for (var i = 3; i < ps.Length; i++)
            call[i] = ps[i].ParameterType == typeof(bool) ? false : (ps[i].HasDefaultValue ? ps[i].DefaultValue! : null!);
        var result = place.Invoke(player, call);
        return result is not bool b || b;
    }

    /// <summary>The text actually visible on the pinned page (cut where the page overflows), e.g. to check landscape + big font.</summary>
    [TestHook("renameit.pageVisibleText")]
    static string PageVisibleText()
    {
        var widget = PaperNotePageText.FindPageWidget(Page().gameObject) ?? throw new InvalidOperationException("the page shows no text");
        widget.ForceMeshUpdate();
        var parsed = widget.GetParsedText() ?? "";
        var cut = widget.isTextOverflowing && widget.firstOverflowCharacterIndex >= 0 && widget.firstOverflowCharacterIndex < parsed.Length
            ? parsed.Substring(0, widget.firstOverflowCharacterIndex)
            : parsed;
        return cut.Replace("\n", " / ");
    }

    /// <summary>Remove every pinned page within 40 m (the world keeps pages between tests after a relog).</summary>
    [TestHook("renameit.clearPages")]
    static int ClearPages()
    {
        var removed = 0;
        foreach (var v in UnityEngine.Object.FindObjectsOfType<PaperWrittenVessel>())
        {
            if (v == null || PaperWrittenPlace.IsPlacementGhost(v.gameObject) || Vector3.Distance(v.transform.position, P.transform.position) > 40f)
                continue;
            var nv = v.GetComponent<ZNetView>();
            if (nv != null && nv.IsValid())
            {
                if (!nv.IsOwner())
                    nv.ClaimOwnership();
                nv.Destroy();
            }
            else
            {
                UnityEngine.Object.Destroy(v.gameObject);
            }

            removed++;
        }

        return removed;
    }

    static readonly FieldInfo? SignWidgetField = AccessTools.Field(typeof(Sign), "m_textWidget");

    /// <summary>
    /// Which glyphs a text widget really draws. source "page" = the pinned page's widget (its own text); source "sign" = the Sign
    /// the target points at, with the given text put on its widget the way Sign.UpdateText does. One entry per drawn character:
    /// U+codepoint@font that supplied it (a fallback font counts), or NONE when TMP drew the missing-glyph box / nothing.
    /// </summary>
    [TestHook("renameit.glyphProbe")]
    static string GlyphProbe(Dictionary<string, object?> args, GameObject? target = null)
    {
        TMPro.TMP_Text widget;
        if (S(args, "source") == "sign")
        {
            var sign = target != null ? target.GetComponentInChildren<Sign>(true) : UnityEngine.Object.FindObjectOfType<Sign>();
            widget = (SignWidgetField?.GetValue(sign) as TMPro.TMP_Text) ?? throw new InvalidOperationException("no sign text widget");
            widget.text = S(args, "text");
        }
        else
        {
            widget = PaperNotePageText.FindPageWidget(Page().gameObject) ?? throw new InvalidOperationException("the page shows no text");
        }

        widget.ForceMeshUpdate(ignoreActiveState: true);
        var info = widget.textInfo;
        var parts = new List<string>();
        for (var i = 0; i < info.characterCount; i++)
        {
            var c = info.characterInfo[i];
            if (c.character == (char)10 || c.character == ' ')
                continue;
            var el = c.textElement;
            var cp = el != null ? (int)el.unicode : c.character;
            var font = el != null && el.textAsset != null ? el.textAsset.name : "NONE";
            var ok = el != null && c.isVisible && el.unicode != 0x25A1 && el.unicode != 0;
            parts.Add($"U+{cp:X}@{(ok ? font : "NONE")}");
        }

        var main = widget.font;
        return $"font={(main != null ? main.name : "NULL")};fallbacks={(main != null && main.fallbackFontAssetTable != null ? main.fallbackFontAssetTable.Count : -1)}"
               + $";globalFallbacks={(TMPro.TMP_Settings.fallbackFontAssets != null ? TMPro.TMP_Settings.fallbackFontAssets.Count : -1)}"
               + $";rich={widget.richText};n={info.characterCount};glyphs=[{string.Join(",", parts)}]";
    }

    /// <summary>
    /// Can the UI Toolkit editors (Averia body font, made from the legacy font) draw these code points, with and without fallbacks?
    /// Also lists the sign font's TMP fallbacks and their source fonts (what a UI Toolkit fallback could be built from).
    /// </summary>
    [TestHook("renameit.uiGlyphs")]
    static string UiGlyphs(Dictionary<string, object?> args, GameObject? target = null)
    {
        var text = S(args, "text");
        var asset = DrakeModsLibs.UI.Toolkit.UkFonts.Body?.fontAsset;
        var parts = new List<string>();
        for (var i = 0; i < text.Length; i++)
        {
            int cp = char.ConvertToUtf32(text, i);
            if (char.IsHighSurrogate(text[i]))
                i++;
            if (cp == ' ' || cp == 0xFE0F)
                continue;
            parts.Add($"U+{cp:X}:{(asset != null && asset.HasCharacter((uint)cp, true, true) ? "yes" : "NO")}");
        }

        var sign = target != null ? target.GetComponentInChildren<Sign>(true) : UnityEngine.Object.FindObjectOfType<Sign>();
        var tmp = (SignWidgetField?.GetValue(sign) as TMPro.TMP_Text)?.font;
        var fb = tmp != null && tmp.fallbackFontAssetTable != null
            ? string.Join(",", tmp.fallbackFontAssetTable.Select(f => f.name + "<" + (f.sourceFontFile != null ? f.sourceFontFile.name : "no-source") + ">"))
            : "none";
        return $"uiFont={(asset != null ? asset.name : "NULL")};uiFallbacks={(asset != null && asset.fallbackFontAssetTable != null ? asset.fallbackFontAssetTable.Count : -1)};glyphs=[{string.Join(",", parts)}];tmpFallbacks=[{fb}]";
    }

    /// <summary>Visible length and a Truncate of the text, as code points (does a cut split an emoji's surrogate pair?).</summary>
    [TestHook("renameit.richLength")]
    static string RichLength(Dictionary<string, object?> args)
    {
        var text = S(args, "text");
        var max = I(args, "max", 3);
        var cut = DrakeModsLibs.UI.Toolkit.RichText.Truncate(text, max, 512);
        var cps = string.Join(" ", cut.Select(ch => ((int)ch).ToString("X4")));
        var lone = false;
        for (var i = 0; i < cut.Length; i++)
        {
            if (char.IsHighSurrogate(cut[i]) && (i + 1 >= cut.Length || !char.IsLowSurrogate(cut[i + 1]))) lone = true;
            if (char.IsLowSurrogate(cut[i]) && (i == 0 || !char.IsHighSurrogate(cut[i - 1]))) lone = true;
        }

        return $"visible={DrakeModsLibs.UI.Toolkit.RichText.VisibleLength(text)};utf16={text.Length};cut={cps};brokenPair={lone}";
    }

    [TestHook("renameit.pageHover")]
    static string PageHover() => Loc(Page().GetHoverText() ?? "");

    /// <summary>Take the nearest pinned page (hold = true is hold-E).</summary>
    [TestHook("renameit.pageTake")]
    static bool PageTake(Dictionary<string, object?> args)
    {
        var page = Page();
        // count sheets, not stacks: a taken print joins its stack
        int Sheets() => P.GetInventory().GetAllItems().Where(PaperItem.IsWrittenLike).Sum(i => i.m_stack);
        var before = Sheets();
        page.Interact(P, B(args, "hold", true), false);
        return Sheets() > before;
    }

    /// <summary>The nearest pinned page as an item (name / desc / owner / flags), for the read hooks below.</summary>
    static ItemDrop.ItemData PageItem() => Page().BuildItemFromZdoPublic() ?? throw new InvalidOperationException("page has no item data");

    [TestHook("renameit.pageName")]
    static string PageName() => Shown(PageItem());

    [TestHook("renameit.pageDesc")]
    static string PageDesc() => Loc(DrakeRenameit.getPropperDesc(PageItem()));

    /// <summary>May the current player open the wall editor for the nearest page (ward permit, creator or override)?</summary>
    [TestHook("renameit.pageMayEdit")]
    static bool PageMayEdit() =>
        AccessTools.Method(typeof(PaperWrittenVessel), "LocalMayEditWallPaper")?.Invoke(Page(), null) is true;

    /// <summary>Edit the pinned page in place (Shift+E editor) as the current player: op, text. False when not allowed.</summary>
    [TestHook("renameit.pageEdit")]
    static bool PageEdit(Dictionary<string, object?> args)
    {
        var page = Page();
        if (!PageMayEdit())
            return false;
        var item = page.BuildItemFromZdoPublic();
        if (item == null)
            return false;
        PaperWallSession.Begin(page, item);
        try
        {
            var op = Op(S(args, "op", "name"));
            if (!Can(op, item, true))
                return false;
            var text = Cap(op, S(args, "text"));
            if (op == RenamePermissionOperation.RenameItemName)
                DrakeRenameit.RenameItem(text);
            else if (op == RenamePermissionOperation.RewriteDescription)
                DrakeRenameit.RewriteItemDesc(text);
            else
                CustomizeLibsAPI.SetCraftedByDisplay(item, text);
            PaperWallSession.FlushCurrentItemToVessel();
            return true;
        }
        finally
        {
            PaperWallSession.End();
        }
    }

    /// <summary>Shared (others may rewrite) on the pinned page, as the current player. False when they may not change it.</summary>
    [TestHook("renameit.pageShare")]
    static bool PageShare(Dictionary<string, object?> args)
    {
        var page = Page();
        var item = page.BuildItemFromZdoPublic();
        if (item == null || !RenamePermissionManager.CanTogglePublicRewriteFlag(item, P))
            return false;
        RenamePermissionManager.SetPublicRewriteFlag(item, B(args, "on", true));
        page.ApplyCustomizationFromItem(item);
        return true;
    }

    [TestHook("renameit.pageIsShared")]
    static bool PageIsShared() => RenamePermissionManager.HasPublicRewriteFlag(PageItem());

    /// <summary>Make public (anyone may take it off the wall), as the current player. False when they may not.</summary>
    [TestHook("renameit.pageTakePublic")]
    static bool PageTakePublic(Dictionary<string, object?> args)
    {
        var page = Page();
        if (!page.LocalMayToggleTakePublicPublic())
            return false;
        page.RequestSetTakePublic(B(args, "on", true));
        return true;
    }

    [TestHook("renameit.pageIsTakePublic")]
    static bool PageIsTakePublic() => Page().ReadTakePublicPublic();

    /// <summary>Copy the pinned page into the inventory (Paper tab on the wall): copies, immutable.</summary>
    [TestHook("renameit.pageCopy")]
    static bool PageCopy(Dictionary<string, object?> args)
    {
        var item = PageItem();
        var n = I(args, "copies", 1);
        string err;
        var ok = B(args, "immutable")
            ? PaperCopyService.TryPrintStack(item, n, P, out err)
            : PaperCopyService.TryCopyPages(item, n, P, out err);
        if (!ok)
            RenameitConfig.Log?.LogInfo($"[TestHook] page copy refused: {Loc(err)}");
        return ok;
    }

    /// <summary>Page style on the wall: font (level 1-7), landscape.</summary>
    [TestHook("renameit.pageStyle")]
    static string PageStyle(Dictionary<string, object?> args)
    {
        var page = Page();
        if (args.ContainsKey("font") || args.ContainsKey("landscape"))
        {
            var size = args.ContainsKey("font") ? PaperFontScale.LevelToSize(I(args, "font", 3)) : page.ReadFontSize();
            page.ApplyPaperStyle(size, args.ContainsKey("landscape") ? B(args, "landscape") : page.ReadLandscape());
        }

        return $"font={page.ReadFontSize().ToString("0.###", CultureInfo.InvariantCulture)} landscape={page.ReadLandscape()}";
    }
}
