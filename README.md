# Integration Inventory Chests

A small Stardew Valley mod that connects two chest mods. It makes the **Quick Stack** button of
[Convenient Inventory](https://www.nexusmods.com/stardewvalley/mods/10384) also follow the **chest categories** you set with
[Convenient Chests](https://www.nexusmods.com/stardewvalley/mods/2196).

Open your inventory near a room full of chests, click Quick Stack, and every item goes to the right chest, with Convenient
Inventory's usual animation of the item flying into that chest.

## Contents
- [How it works in game](#how-it-works-in-game)
- [Requirements and installation](#requirements-and-installation)
- [Configuration](#configuration)
- [Compatibility](#compatibility)
- [How it works inside](#how-it-works-inside)
- [For developers](#for-developers)
- [Credits and license](#credits-and-license)

## How it works in game
1. Open each chest and choose its categories in the Convenient Chests menu, as usual.
2. Stand near the chests, open your inventory (<kbd>E</kbd>) and click the Quick Stack button (the chest with an arrow).
3. Each item picks a chest in this order:
   1. **A nearby chest that already holds the same item**, at any quality, if it has room. For example, regular
      strawberries go to the chest that already has silver strawberries, even if a closer chest is set to "fruit".
   2. Otherwise, **a nearby chest whose categories accept the item**.
4. Items that match nothing stay in your inventory. Favorited items are never moved (Convenient Inventory rule).

### Stash a single item
To stash only one item and keep everything else:
1. In the inventory, pick the item up: left-click takes the whole stack, right-click takes one, <kbd>Shift</kbd> + right-click
   takes half.
2. Click the Quick Stack button with the item on the cursor, or drag the item and let go on the button.
3. Only that item goes to the chests, in the same order as above and with the same animation. If no chest takes it, it stays
   on the cursor.

Inside an open chest, Convenient Inventory's in-menu quick stack uses the categories of that chest.

The <kbd>Q</kbd> key belongs to Convenient Chests, not to this mod. It has no animation and does not use the order above.
To use a key instead of the button, turn on Convenient Inventory's own Quick Stack hotkey (`IsEnableQuickStackHotkey`,
default <kbd>K</kbd>).

## Requirements and installation
| Mod | Author | Needed | Link |
|---|---|---|---|
| [SMAPI](https://smapi.io/) 4.1.10 or later | Pathoschild | Required | [Nexus 2400](https://www.nexusmods.com/stardewvalley/mods/2400) |
| Convenient Inventory 1.6.1 or later | gaussfire | Required | [Nexus 10384](https://www.nexusmods.com/stardewvalley/mods/10384) |
| Convenient Chests 1.6.0 or later | aEnigma | Required | [Nexus 2196](https://www.nexusmods.com/stardewvalley/mods/2196) · [GitHub](https://github.com/aEnigmatic/ConvenientChests) |

Optional mods that the two required mods can use (not needed by this mod):

| Mod | Used by | Link |
|---|---|---|
| Generic Mod Config Menu | Convenient Chests and Convenient Inventory (in-game settings) | [Nexus 5098](https://www.nexusmods.com/stardewvalley/mods/5098) |
| Chests Anywhere | Convenient Inventory (global quick stack range) | [Nexus 518](https://www.nexusmods.com/stardewvalley/mods/518) |
| Wear More Rings | Convenient Inventory | [Nexus 3214](https://www.nexusmods.com/stardewvalley/mods/3214) |
| The Return of Custom Backpack Framework | Convenient Inventory | [Nexus 21588](https://www.nexusmods.com/stardewvalley/mods/21588) |

Install: unzip `IntegrationInventoryChests` into `Stardew Valley/Mods`, next to the two required mods, and start the game
through SMAPI. The SMAPI console shows `Linked Convenient Inventory ... to the chest categories of Convenient Chests`.

Tested with Stardew Valley 1.6, SMAPI 4.5.2, Convenient Inventory 1.6.1 and Convenient Chests 1.6.6, on Windows in single
player.

## Configuration
This mod has no settings of its own. It uses these settings of Convenient Inventory:

| Setting | What it does here |
|---|---|
| `IsEnableQuickStack` | Must be on (the button). |
| `IsQuickStackOverflowItems` | **Must be on.** Without it, Convenient Inventory only tops up stacks that already exist, so categories are ignored. |
| `QuickStackRange` | How far the chests can be (default 5 tiles). |

## Compatibility
- If the fork `SummerFleur.ConvenientChests` is installed instead of the original Convenient Chests, Convenient Inventory
  already talks to it, and this mod does nothing.
- Multiplayer was not tested. Convenient Chests itself cannot save categories as a farmhand.

## How it works inside
Convenient Inventory already supports chest categories, but it only turns that support on for the fork
`SummerFleur.ConvenientChests`. This mod puts an adapter in that same slot. The adapter answers "does this chest accept this
item?" with Convenient Chests' own category check, read by reflection, plus the "same item already here" rule above. Because
Convenient Inventory still does the moving, its animation, sound and range stay the same.

No code from either mod is included. Convenient Inventory's DLL is referenced only at build time to implement its public
`IConvenientChestAPI` interface.

## For developers
- .NET 6 SDK and [Pathoschild.Stardew.ModBuildConfig](https://www.nuget.org/packages/Pathoschild.Stardew.ModBuildConfig).
- The game and Convenient Inventory must be installed: the project reads
  `$(GamePath)/Mods/ConvenientInventory/ConvenientInventory.dll`.
- `dotnet build -c Release` copies the mod to `Mods/IntegrationInventoryChests` and makes the zip in `releases/`.

## Credits and license
- **Convenient Inventory** by gaussfire and **Convenient Chests** by aEnigma: this mod only connects them, and both are
  required.
- **SMAPI** and **ModBuildConfig** by Pathoschild.
- This mod: by appendriel, under the [MIT License](LICENSE).
