<img width="256" height="256" alt="DrakesRenameItLegacy icon" src="icon.png" />

# DrakesRenameItLegacy

Rename items, rewrite descriptions, and update the **Crafted by** line (display only). Craftable / placeable paper notes included. Good for roleplay or labeling gear.

**Standalone mono mod — no DrakeModsLibs, no dependency on or shared UI with any other Drakes mod.** Everything the mod needs (its own naming/tag engine, Paper's asset loading, the Item Workshop UI) is built into this one DLL. This is the deliberately minimal, maximally-isolated line: no piece renaming, no world-hover text, no Quick Settings cogwheel, none of the newer experimental features — just Rename + Paper, hardened against the kind of cross-mod interaction that's hard to debug without access to the original bug report. If you hit a compatibility issue with the main **DrakesRenameIt**, try this build instead; if it's clean here, the cause was Libs or a cross-mod hook, not the core rename/paper logic.

### Plays safely with other mods (1.0.1)

RenameIt Legacy assumes it is not alone in your mod list:

- **One broken hook doesn't take the mod down.** Each group of patches loads on its own. If a game update or another mod breaks one, only that feature switches off, and the log says which one and which other mods touch the same code.
- **Errors name the mod that caused them.** If something goes wrong in code RenameIt hooks, the log says whether the error came from RenameIt Legacy or from another mod (by name, GUID and version). RenameIt's own failures fall back to the normal game behaviour instead of breaking it.
- **Respects other mods' blocks.** When a ward, roleplay or progression mod (for example VRPCore) stops a player using an item stand or a sign, RenameIt goes along with it: no phantom names on stands, and no picking up notes through RenameIt.
- **A problem report, only when there is a problem.** If a patch cannot be applied or an error involves RenameIt, it writes `BepInEx/DrakeMods-compat-report.txt` with the error, your plugin list and the game methods shared with other mods. No file means nothing went wrong.
- **A quiet log.** A normal launch prints a few Info lines. Warnings mean something actually failed.

**Reporting a problem:** send `BepInEx/LogOutput.log` (and `BepInEx/DrakeMods-compat-report.txt` if it exists) to the Hexium page's Threads tab or a GitHub issue. Together they show which mods touch what.

### Piece of Paper (1.1)

Craft blank **Piece of Paper** from the inventory craft list (default recipe **1 Wood + 1 Coal**; override with **PaperCost**). Blanks stack (default **50**). Open the Drake menu and set a **name** and/or **description** — that **uses one sheet** and creates a **Written Page** (always stack size 1) with your text.

**Written Page** can be pinned in the world from the hotbar (**Use**), or built as hammer furniture (**Blank Paper** wall / flat, **Paper Stack**). Description ink shows on the parchment (portrait or **landscape**). With **PaperWallRenameEnabled** (default on), **Shift+Use** opens **Rename | Paper** on the wall — edit text and Paper options without picking the page up; **Make public**, font size, landscape, immutable stacks, and **Make Copy** live on the Paper tab. Otherwise Shift+Use still toggles take-public when that feature is on. Synced config section **10 Paper** covers enable, names, recipe, station, item type, stack size, place orientation, take-public, wall rename, page text, and hammer pieces. **ExcludedCategory** alias **`Paper`** targets blank and written paper.

### No shared tabs with other Drakes mods

Legacy's tab host is its own private copy, not the shared **DrakeModsLibs** instance — so unlike **DrakesRenameIt**, it does not merge into a combined **Lock | Rename** strip with **LockSmith** or any other DrakeMods tab, even if both are installed. Inventory **modifier + right-click** always opens RenameIt's own Rename/Paper tabs directly.

### Works with equipment and slot mods

Mods that draw their own equipment slots can write an item's *vanilla* name into their tooltip, so a renamed item would show its old name there. RenameIt carries small **compat modules** that fix this, and they only load when the other mod is installed.

| Mod | Status |
|---|---|
| **ExtraSlots** (shudnal) | Supported through a compat module: renamed items show their name, description and *Crafted by* in the equipment, food, ammo, quick and misc slots. |
| **AzuExtendedPlayerInventory** (Azumatt) | Works as is: name, description and *Crafted by* show in its equipment slots and hotbar. |
| **InventorySlots** (sighsorry) | Works as is: name, description and *Crafted by* show in its slots. |
| **SeneaL UI** | Supported through a compat module for the name, description and *Crafted by* lines. |
| **ZenItemStands** (ZenDragon) | Works: a renamed item placed on a stand through its container keeps its name on the stand (1.0.2). |
| **Backpacks** (Smoothbrain) | Works as is. It does not draw item names of its own. |

Each mod is checked by an automated test that fills every slot type with a renamed, described item and reads what the tooltip shows.

We look after the most downloaded mods first, and any mod a running server depends on. If yours is smaller, it is not a judgement on it: we just cannot keep up with every mod, so we would love your help. Making your own module is short, and there is a step-by-step guide: **[Making RenameIt work with another mod](docs/COMPATIBILITY.md)**.

### How to use

Hold your configured keys (**ServerDefaultMenuOpenModifier** on the server, or your own **MenuOpenModifier** override in `UI-NotSynced` — **Shift**, **Ctrl**, **Alt**, combos like **Shift+Alt**, **F1**, or **None** for right-click only) and **right-click** an inventory item to get the rename action menu. Leave local **MenuOpenModifier** empty to follow the server default; set it only when you want a personal override. Choose an action; only available options are clickable.

**Okay** confirms your change; **Reset** restores the original localized string; **Cancel** closes without saving. **Reset all** asks for confirmation before clearing every Drake customization on that stack. When **Unlock cost** is enabled, use **Unlock** once per stack (from your inventory) before edits apply — stacks you already customized are grandfathered in automatically.
It always appears with the current name including localization. If you would like to maintain
localization with an additional name, simply leave the $string intact and add around it.
<p>Its placeable. Designed to be renamed. Text shows here!</p>
<img width="339" height="320" alt="Placeable paper with description ink on the page" src="https://raw.githubusercontent.com/wiki/drakethos/DrakesRenameIt/paper-placed.png" />

<p>Even can be landscape</p>
<img width="164" height="167" alt="Landscape paper note on a wall" src="https://raw.githubusercontent.com/wiki/drakethos/DrakesRenameIt/paper-landscape.png" />

<p>Make copies easily</p>
<img width="355" height="338" alt="Copied paper notes pinned side by side" src="https://raw.githubusercontent.com/wiki/drakethos/DrakesRenameIt/paper-copies.png" />

<p>Shift + E on the wall: Rename | Paper. Anyone can rewrite when Shared is on.</p>
<img width="479" height="465" alt="Rename tab on a pinned paper note" src="https://raw.githubusercontent.com/wiki/drakethos/DrakesRenameIt/paper-rename-tab.png" />

<p>Paper tab: make public, landscape text, font size, immutable stacks, and make copies.</p>
<img width="446" height="515" alt="Paper tab with public, landscape, font, copies" src="https://raw.githubusercontent.com/wiki/drakethos/DrakesRenameIt/paper-tab.png" />

<p>Hold E to take. Shift + E to edit.</p>
<img width="422" height="287" alt="Pinned paper hover: take item or edit" src="https://raw.githubusercontent.com/wiki/drakethos/DrakesRenameIt/paper-hover.png" />

<p>Rename anything:</p>
<img width="262" height="137" alt="image" src="https://github.com/user-attachments/assets/0d1634b0-5fff-4518-9bea-3d72f6c19b7d" />

<p>Lock others from changing your names:</p>
<img width="286" height="276" alt="image" src="https://github.com/user-attachments/assets/ec1a8644-b4fa-4534-9bac-30a112d8006d" />

<p>Easy to use Shift + Right click in inventory: You can recolor and even keep localized strings.</p>
<img width="415" height="233" alt="image" src="https://github.com/user-attachments/assets/cf645932-288c-4406-8b3f-de5635bc0bbb" />

<p>Start your own rock collection:</p>
<img width="274" height="137"  alt="image" src="https://github.com/user-attachments/assets/e0fb0e16-db7b-4988-aae3-8343061c395a" />

<p>Edit descriptions!</p>
<img width="264" height="260" alt="image" src="https://github.com/user-attachments/assets/a33411d4-4e0d-49c2-977a-f19fe03eb83a" />

<p>Works on item stands: edit them with font styles</p>
<img width="284" height="149" alt="image" src="https://github.com/user-attachments/assets/aa1b75d4-475d-4772-b18c-0abeb1283d9f" />

<p>Now with customizable "crafted by" names and messages</p>
<img width="249" height="246" alt="image" src="https://github.com/user-attachments/assets/ce1e72e2-0a43-4d77-a9aa-5ea849534628" />

<p>New simplified single modifier. Right click menu to access 3 editible items, with fast reset.</p>
<img width="302" height="271" alt="image" src="https://github.com/user-attachments/assets/d9b2f38c-ae50-40a9-ae05-6f290c60980d" />

<p>Configurable cost mode: set in game prices to make renaming more meaningful.</p>
<img width="346" height="254" alt="image" src="https://github.com/user-attachments/assets/16d5c388-92a7-45bb-87df-fddc64b2d45e" />

<p>Configurable list of alternates to "Crafted By" to update</p>
<img width="348" height="239" alt="image" src="https://github.com/user-attachments/assets/3de2900f-3fe3-499e-b650-3e9774e6eb51" />

<p>Configurable flag warded item stands. Great for showing things off in a shop setting. Able to add price tags on them, etc.</p>
<img width="331" height="247" alt="image" src="https://github.com/user-attachments/assets/6ab2dee8-37cb-45de-80e5-1c69f1e2b93b" />

### Features with rename:
- Fully supports the same sign codes like `<color=blue>`, `<b>bold</b>`, etc. — see official Valheim sign documentation for the full list.
  - You can resize using `<size=...>`. Values over ~200 are not recommended; layout can break.
- Supports localization strings (`$item_...` tokens); leave tokens intact and wrap extra text around them to keep localization.
- Rename, description, and **Crafted by** (display name + optional **tooltip line** prefix such as “Belongs To”) on that item instance only — internal prefab ids are unchanged for other mods.
- Fully supports multiplayer; every client needs the mod.
- **ServerDefaultMenuOpenModifier** (server-synced) with optional per-client **MenuOpenModifier** override, plus **MenuHintColor**.
- Toggle rename, descriptions, and crafted-by independently; **ShowDenialUi** / **ShowReason** control blocked-item feedback.
- **AllowAdminOverride** + **VipList** / API VIPs bypass ownership and exclusions; **VipOnlyOverride** can require VIP list only (ignore Valheim server admin).
- **Unlock cost** — optional per-stack payment before edits; tooltip shows lock / pen icons; admins and VIPs skip when override applies.
- **Separate stacks** — customized stacks only merge when name, description, and crafted-by data match; optional hard lock blocks manual drag-merges too.
- **ExcludeStacks** — block non-elevated edits on vanilla stackable items (`m_maxStackSize > 1`), separate from merge rules.
- **Durability modifiers** — optional wear labels prepended to display names (Pristine / tiers / Broken).
- **Piece of Paper / Written Page** — craftable blanks that peel into written notes; ink on pinned pages (portrait or landscape); hotbar place + hammer décor; wall **Shift+Use** **Rename | Paper**; make copies; optional public take; config under **10 Paper**.
- **Shared rewrite** — optional per-stack flag so non-owners may rewrite name/description (`PublicRewriteEnabled`). The menu label is **Shared**; Paper **Make public** is a separate take-from-wall setting.
- Exclusions by item name, category, and **RenameAllowlist** bypasses; reference file generated for category tokens.
- Unified action menu (rename, description, crafted by) with fast reset; **Cancel** and **Reset all** confirmation.
- Item stands: custom names on hover; **ShowItemStandItemNameWhenNoAccess** shows the stand item name even in warded “no access” areas.
- Soft ward stacks (**courtesy**): **WardIsLove**, **ProtectiveWards**, and **Arcane Ward** load optionally so paper take / stand names behave under those packs. Prefer one ward stack. Take-public paper stays removable under ProtectiveWards / Arcane. These bridges are **not** actively tracked against every ward update — if something breaks, please [open an issue](https://github.com/drakethos/DrakesRenameIt/issues) with logs (I may look into it when I can). You’re also welcome to contribute a fix via pull request, or SoftDependency your own bridge. Legacy has no LockSmith integration, so its ward API is not probed here.
- Centralized localization (`Assets/Localization/*.json`); English and Spanish included.
- API hooks for other mods (`RenameEvents`: name, description, crafted-by display changes).
- Tooltip rich-text safety (unclosed tags auto-closed); crafted-by display can get default orange coloring when unstyled.
#### What this Mod doesn't do:
  - <s>your taxes
  - change every single item that exists
  - actually change the name of the item behind the scenes
  - give you up
  - let you down!</s>
  - (It does add craftable **Piece of Paper** / **Written Page** for rename RP and world notes.)
### Configurations:

Settings live in `BepInEx/config/com.drakesworkshop.renameitlegacy.cfg`. Sections are numbered in the file so Configuration Manager sorts in tab order. **Sections 01–09 and 10 Paper are server-synced and enforced** (via **ServerSync**, embedded directly in this mod — no separate dependency needed) when **LockSyncedConfig** is true (default): clients receive the host’s values and cannot push gameplay changes unless they are on the Valheim server **adminlist**. **Section 11 UI-NotSynced** (`MenuHintColor`, `MenuOpenModifier`, `LogSpam`, `PaperFeatureEnabled`) is per-client only.

#### Features (server-synced)

- **RenameEnabled** — When on, players may edit display names from the action menu (subject to all other rules). Turn off to block new renames while keeping descriptions or crafted-by.
- **RewriteDescriptionsEnabled** — When on, descriptions may be edited from the menu. Can be used without rename, or turned off if you only want custom names.
- **CraftedByLabelEnabled** — When on, players may set a **display-only** override for the crafted-by line in tooltips (name and optional line prefix). Real crafter id/name used by the game (ownership, locks) is unchanged.
- **PublicRewriteEnabled** — When on (default), the item menu can flag a stack so non-owners may rewrite its name and description (`Drake_PublicRewrite`). Crafted-by stays owner-only. Useful for shared notes and shop labels.

#### Admin (server-synced)

- **AllowAdminOverride** — When on, “elevated” players (see below) bypass **LockToOwner**, exclusions, unowned-resource blocks, unlock cost, and most per-item rules. Elevated players can still edit when feature toggles are off for everyone else.
- **LockSyncedConfig** — When **true** (default), only Valheim **server admins** can change server-synced settings in-game (including **VipList**). Clients cannot push config edits to the host. Keep this on for public servers.
- **VipList** — Comma- or semicolon-separated **character names** and/or **platform user IDs** (Steam ID / `GetPlayerID()`, same format as `adminlist.txt`). Server-synced; edit on the **server** cfg when locked. Grants **mod** bypass only — **not** Valheim admin (ghost, kick, etc.).
- **VipOnlyOverride** — When **true** (and **AllowAdminOverride** is on), **only** VIP list / API VIPs count as elevated; Valheim’s server admin flag is **ignored** for bypassing rules. When **false**, either Valheim admin **or** VIP counts as elevated.

#### Exclusions (server-synced)

- **ExcludedNames** — Comma-separated items that **cannot** be renamed or have descriptions/crafted-by changed (for non-elevated players). Each entry can be a [Jotunn item list](https://valheim-modding.github.io/Jotunn/data/objects/item-list.html) **Item** (spawn name, e.g. `AxeStone`), **Token** (`$item_...`), or **English Name** column. Elevated users ignore this when **AllowAdminOverride** is on.
- **ExcludedCategory** — Comma-separated category tokens, e.g. `Swords`, `Armor`, `Material`, `Bows`, `Paper` (Piece of Paper vessel), or `Skills.SkillType` / `ItemType` enum names. Alias words like `armor`, `weapons`, `melee`, `paper` also work. Reference file: **`BepInEx/config/com.drakesworkshop.renameitlegacy/ExcludedCategoryReference.txt`** on first run or version change.
- **RenameAllowlist** — Same entry format as **ExcludedNames**. For normal players, items on this list **skip** excluded-by-name, excluded-by-category, **ExcludeStacks**, and the unowned-resource check, but still require the relevant **Features** toggles to be on and still obey **LockToOwner** if another player owns the item.

#### Crafted by (server-synced)

- **LabelCustomizable** — When on, players who may open the crafted-by editor can pick a **tooltip line** prefix from **AllowedLabels**. When off, the picker is greyed for normal players; elevated players can still change it.
- **AllowedLabels** — Comma- or semicolon-separated prefixes shown before the crafter name (e.g. `Belongs To: Name`). The **first** entry is the default row (uses the game’s localized crafted-by line when selected). Further entries are stored on the item when chosen.

#### General (server-synced)

- **LockToOwner** — When on, only the crafter / owner can rename or change description/crafted-by. Stacks with **no** crafter yet are not locked until claimed or crafted.
- **NameClaimsOwner** — When on, successfully applying a new name or description on an **unowned** stack sets you as crafter so **LockToOwner** can protect it. Requires **AllowRenameUnownedItems** or **RenameAllowlist** for raw resources.
- **AllowRenameUnownedItems** — When on, unowned stacks (no crafter id and no crafter name — picked up resources, loot, etc.) may be edited. When off, blocked **unless** on **RenameAllowlist**. Separate from **ExcludedCategory** `Material`, which blocks by item type even when crafted.
- **ShowDenialUi** — When on, access denials show a red menu hint, tooltip denial lines, and a center message on failed modifier+right-click. When off, those cues are hidden (silent). Unlock-cost, not-in-inventory, and validation errors are unchanged.
- **ShowReason** — When on (and **ShowDenialUi** is on), denial text explains **why** (ownership, exclusion, etc.). When off, generic messages only. No effect when **ShowDenialUi** is off. Denials are still logged to BepInEx for admins.
- **ShowItemStandItemNameWhenNoAccess** — When on, item stands in warded/private areas still show “no access” but also append the stand’s current item name on the hover label (display only; permissions unchanged).
- **ServerDefaultMenuOpenModifier** — Default keys for opening the Rename menu when a player’s local **MenuOpenModifier** is empty. Set on the host for modpack compatibility (e.g. `None` if another mod uses Shift). Examples: `Shift`, `Ctrl`, `Alt`, `Shift+Alt`, `F1`. Combine with `+`, `,`, or `&`. Use `None` for right-click only.

#### Stacks (server-synced)

- **SeparateStacks** — When on, stacks only merge when Drake identity matches (custom name, description, crafted-by display, and crafted-by line label). Auto pickup will not combine mismatched customized stacks.
- **SeparateStacksHardLock** — Only when **SeparateStacks** is on. When **true**, mismatched stacks never merge, including manual drags. When **false**, auto pickup still separates mismatches, but you can drag-merge in one step (target keeps its custom data).
- **ExcludeStacks** — When **true**, non-elevated players cannot rename, edit descriptions, or crafted-by on vanilla stackable items (`m_maxStackSize > 1`). **RenameAllowlist** and elevated override bypass this. Independent of **SeparateStacks** merge behavior.

#### Unlock cost (server-synced)

- **UnlockCostEnabled** — When on (and **UnlockCost** parses to at least one item), each stack must be unlocked once before rename/description/crafted-by edits. Pay from inventory via **Unlock** in the action menu. Elevated players skip when **AllowAdminOverride** applies. Stacks already customized before unlock existed are grandfathered (unlock flag written once).
- **UnlockCost** — Comma- or semicolon-separated `PrefabName:amount` (e.g. `Coins:5`, `Coal:10`) or `$item_token:amount`. Invalid or empty cost is ignored.
- **UnlockCostFreeResources** — Off by default, so resources pay the unlock cost like other items. When on, resource items (Wood, Coal, Stone, ores, and other crafting materials) skip it. Paper never has an unlock cost, regardless of this setting.

#### Limits (server-synced)

- **NameCharacterLimit** — Max length for custom names (rich-text tag codes count toward the limit).
- **CraftedByCharLimit** — Max length for crafted-by display names (rich-text tags count).
- **DescriptionCharacterLimit** — Max length for custom descriptions.

#### Modifiers (server-synced)

- **DurabilityModifierEnabled** — When on, prepends a wear label to display names for items with forge durability (`m_useDurability`), not spoilage timers. Does not change stored rename text.
- **DurabilityUnbrokenLabel** — Label at full durability (~100%). Rich-text allowed; empty = no label when pristine.
- **DurabilityBrokenLabel** — Label only at **0** durability (broken in-game). Not used for merely worn gear.
- **DurabilityTierModifiers** — In-between wear bands: `{Name,fraction}` or `{Name,percent}` (e.g. `{Rusty,0.4},{Worn,0.6}`). Lowest matching threshold wins; gap above highest tier but below full gets no extra label. Skips items with no durability (`m_maxDurability` 0).

#### Paper (server-synced, section 10)

- **PaperEnabled** — When on, players can craft **Piece of Paper**. Prefabs stay registered for multiplayer; this only toggles craftability.
- **PaperName** / **PaperDescription** — Defaults for blank paper (before writing).
- **WrittenPaperName** / **WrittenPaperDescription** — Defaults for **Written Page** when no custom text is set.
- **PaperCost** — Recipe as `PrefabName:amount` list (default `Wood:1,Coal:1`). Same format as **UnlockCost**. Applied at registration.
- **PaperCraftingStation** — Station prefab (e.g. `piece_workbench`). Empty = craft anywhere from the inventory craft list.
- **PaperScale** — World size multiplier for sheets and hammer décor (default `1.5`). Restart menu/world to re-apply.
- **PaperItemType** — Vanilla category: `Material` (default) or `Misc`. **ExcludedCategory** alias **`Paper`** targets blank and written paper.
- **BlankPaperStackSize** — Max stack for blank Piece of Paper (default 50). Written Page is always stack size 1.
- **WrittenPaperIgnoresRestrictions** — When on, Written Page name/description ignore feature-off / exclusion / ExcludeStacks for normal players; ownership and public-rewrite rules still apply.
- **PaperPlaceEnabled** — When on, **Written Page** hotbar **Use** opens place mode (vertical/horizontal). Blank paper **Use** opens rename / write instead.
- **BlankPaperPlaceOrientation** — Vertical Only, Horizontal Only, or Both (default). Only **Both** shows the switch tooltip and lets **Use** toggle wall/flat.
- **PaperTakePublicEnabled** — When on, the creator (or elevated override) inside an allowed ward can **Shift+Use** a pinned Written Page so anyone can take it; Shift+Use again makes it private. Placement and hammer-remove stay warded.
- **VerticalPaperPlaceable** / **HorizontalPaperPlaceable** / **StackPaperPlaceable** — Hammer furniture pieces (each default on).

#### UI-NotSynced (client only, section 11)

- **MenuOpenModifier** — Optional per-client override for menu keys. Leave empty to use **ServerDefaultMenuOpenModifier** from the server. When set, always applies on this machine. Same key syntax as the server default.
- **MenuHintColor** — Tooltip hint color for the menu shortcut (Unity color name or `#rrggbb`).
- **LogSpam** — Verbose BepInEx traces on this client only (leave off unless debugging).

#### Permission order (how rules stack)

**Admin/VIP override** (and unlock-cost skip when elevated) → **Features toggles** (rename, description, crafted-by) → **LockToOwner** (once an owner exists) → **RenameAllowlist** → **excluded names**, **excluded category**, **ExcludeStacks**, and **AllowRenameUnownedItems** for raw resources → **unlock cost** (if enabled) for the stack.

### Known Issues:
- **Equipment and slot mods.** A mod that draws its own equipment-slot or inventory UI may show an item's old name until a small compatibility module exists for it. ExtraSlots is covered (see *Works with equipment and slot mods*). If you find one that does not work, please drop us a line with the mod's name and version: a thread on the Hexium page or a GitHub issue is perfect. Thank you!
- **How we choose which mods to support.** There are a lot of mods out there and we cannot keep up with all of them, so we start with the most downloaded ones and with any mod a running server relies on and needs support for. If a mod is below that, it is nothing personal, we simply cannot promise it. You are very welcome to write your own module and send a pull request: [Making RenameIt work with another mod](docs/COMPATIBILITY.md) shows how.
- Otherwise none known, but please report anything you find! Include `BepInEx/LogOutput.log`, plus `BepInEx/DrakeMods-compat-report.txt` if it exists (see *Plays safely with other mods*).

#### Wishlist for future
- If there is high demand: renamable pieces that have hover names.
- **Reskin** (custom item visuals) is something we want to look into when priorities allow — no timeline promised.
- Legacy intentionally does not take on new customization scope beyond Rename + Paper; the full-featured line is **DrakesRenameIt**.

#### API Docs:
Types live in namespace `DrakeRenameit.API`.

**Events** (`RenameEvents`):

```csharp
using DrakeRenameit.API;

RenameEvents.OnItemNameChanged += (player, item, oldName, newName) => { /* ... */ };
RenameEvents.OnItemDescriptionChanged += (player, item, oldDesc, newDesc) => { /* ... */ };
RenameEvents.OnCraftedByDisplayChanged += (player, item, itemPrefabName, oldDisplay, newDisplay) => { /* ... */ };
```

**VIP / elevated checks** (`RenameitPermission`) — requires **AllowAdminOverride** on the server for bypass rules to apply. Use the player’s **character name** or **`GetPlayerID().ToString()`** (same values as **VipList** in config):

```csharp
using DrakeRenameit.API;

// At mod startup or when your mod grants perks:
RenameitPermission.AddVIP("SomePlayerName");
RenameitPermission.AddVIP(Player.m_localPlayer.GetPlayerID().ToString());

// Or bulk from your own list:
RenameitPermission.AddVIP(new List<string> { "Alice", "76561198000000000" });

RenameitPermission.RemoveVIP("SomePlayerName");

foreach (string vip in RenameitPermission.GetVIPs())
    Logger.LogInfo($"VIP: {vip}");

if (RenameitPermission.IsElevatedForOverrides(Player.m_localPlayer))
    Logger.LogInfo("Local player bypasses ownership/exclusions (VIP or Valheim admin, per config).");
```

Contact me:
- Want to drop a line tell me how I'm doing.
  -Report a bug (THATS NOT IN THE KNOWN ISSUES ALREADY),
  or a request for new features.
- I cannot guarantee the request will be met but if there's a high enough demand and the ask isn't too difficult I may take it into consideration.
  Email: Drakethos@gmail.com
  Discord: Drakethos
- discord server: https://discord.gg/cQegN9fB6r

- buy me a coffee ☕
https://paypal.me/Drakethos?country.x=US&locale.x=en_US

Credits:
Used Cursor AI assitance to complete desired features
Big shout out and thanks to nchnc for the intense testing of this mod!
