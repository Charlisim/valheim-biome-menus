# Valheim Biome Menus

[Español](README.es.md)

A BepInEx mod for Valheim that sorts and filters the crafting menus by biome, and adds a per-station filter to the build menu. It changes the interface only. It never touches recipes, items or game logic.

The mod is optional on both sides. Players without it can join a server that has it, and you can use it on a server that does not.

Tested with Valheim 1.0.32 and BepInExPack Valheim 5.4.23.

<p>
  <img src="docs/images/cauldron.webp" width="32%" alt="The cauldron filtered to Plains, with the stats line under each food">
  <img src="docs/images/prep-table.webp" width="32%" alt="Food preparation table: every recipe, ordered by biome and then by health">
  <img src="docs/images/mead-ketill.webp" width="32%" alt="Mead ketill filtered to Plains">
</p>

The cauldron filtered to Plains, with the stats line under each food. Food preparation table: every recipe, ordered by biome and then by health. Mead ketill filtered to Plains.

![Build menu: one button per station and the level each upgrade gives](docs/images/build-menu.webp)

Build menu: one button per station and the level each upgrade gives.

Screenshots are from version 1.1.1, with the game in Spanish. Since 1.2.0 the button texts use the game's own names in its language.

## Features

**Crafting menu, every station**

- A row of filter buttons above the recipe list: Show All, Meadows, Black Forest, Swamp, Mountain, Plains, Mistlands, Ashlands, Deep North.
- Recipes are ordered by biome, in progression order.
- The biome of a recipe is the biome of its most advanced ingredient.

**Cooking stations**

- A button cycles the order inside each biome: health, stamina or eitr.
- Each food shows health, stamina, eitr and duration on a second line.

**Build menu**

- In the build menu, the **Crafting** category gets a row of buttons above the pieces, one per station: Workbench, Cauldron, Forge, Artisan table, Black forge, Galdr table, and Other.
- Each station upgrade shows the level it gives, on its icon and next to its name.

Typing in the search box clears the tag, so the bar hides while you search. The bar is clicked with the mouse; a gamepad cannot reach it.

Valheim has no fixed level per upgrade. Every upgrade adds one level to its station. The number shown is the position of the upgrade in the game's own menu order, plus one. It is not the level of the station you are standing next to.

## Install

### With a mod manager

In r2modman or Thunderstore Mod Manager, open Settings, choose **Import local mod**, and select the `BiomeMenus-x.y.z.zip` file from the [releases page](../../releases).

### By hand

1. Install [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).
2. Copy `BiomeMenus.dll` to `BepInEx/plugins/` in your Valheim folder.
3. Start the game.

### Start the game with BepInEx from Steam

Mod managers do this for you. For a manual install it depends on the system:

- **Windows.** Nothing to set up. Start Valheim from Steam as usual and BepInEx loads with it.
- **Linux and Steam Deck.** The native version of the game needs a launch option:
  1. Make the launcher that comes with BepInExPack executable. In the Valheim folder, run `chmod u+x start_game_bepinex.sh`.
  2. In Steam, right-click Valheim and open **Properties**.
  3. Under **General**, set **Launch Options** to `./start_game_bepinex.sh %command%`.
  4. Start the game from Steam.

  Type that line in Steam, not in a terminal: `%command%` only means something to Steam.

  `start_game_bepinex.sh` is not part of this mod or of this repository, and plain Valheim does not include it. It comes with BepInExPack Valheim and sits in the root of the Valheim folder once BepInEx is installed, next to the `BepInEx` folder. If it is missing, BepInEx is not installed there yet.

To check that it worked, open `BepInEx/LogOutput.log` in the Valheim folder after starting the game. It should contain a line with `Loading [BiomeMenus`.

To play without mods again, clear the launch option on Linux, or remove the mod from `BepInEx/plugins/`.

### On a dedicated server (optional)

Copy the same `BiomeMenus.dll` to `BepInEx/plugins/` on the server and restart it. The server then sends its biome tables to every client that has the mod, so all players see the same biomes. Clients without the mod are not kicked and notice nothing.

Without the mod on the server, each client uses its own config file.

### Consoles and crossplay

Xbox and other console players cannot install mods. They can still join a server that runs this mod and play normally.

## Configuration

The file is `BepInEx/config/com.foodmod.biomefoodmenu.cfg`. The game creates it on first start.

| Section | What it holds | Synced from the server |
| --- | --- | --- |
| `1 - Server` | `LockConfiguration`: only admins can change synced values. | Yes |
| `2 - Materials by biome` | One list of prefab names per biome. | Yes |
| `3 - Recipe settings` | `ForcedBiome` forces a biome for a recipe, for example `BoarJerky:BlackForest`. `AllStations` turns the menu on at every station. `ExtraStations` and `ExcludedStations` add or remove stations. | Yes |
| `4 - Interface` | Columns, sizes, default sort, the build menu options, and optional custom button texts. | No |
| `5 - Debug` | `DumpData` writes a report of every recipe and its computed biome. | No |

An ingredient that is itself cooked, smelted or crafted inherits the biome of its own ingredients, so only raw materials need to be listed.

Config files from versions up to 1.1.1 used Spanish section and key names. They are converted on first start and keep their values.

### Language

Button texts follow the game's language. Biome, stat and station names come from the game's own translations, so they work in every language the game supports. The words "Sort" and "lvl" are translated for English, Spanish, French, German, Italian and Portuguese, and stay in English elsewhere.

To use your own texts, fill `FilterLabels`, `SortLabels` or `BuildLabels` in section `4 - Interface`.

### Modded content

Recipes from other mods appear under the first filter button, which shows everything. To give them a biome, add their materials to the lists in section 2. Set `DumpData = true` and start the game once to get `BepInEx/config/BiomeMenus.research.txt`, which lists every material that has no biome yet.

## Compatibility

- The mod patches `InventoryGui.UpdateRecipeList`, `ByUsagePieceList.GetAvailablePiecesWithTag`, `BuildUi.UpdatePieceButtons`, `BuildUiPieceButton.Setup` and `Hud.SetupPieceInfo`. Mods that rebuild the crafting or build menus may conflict.
- If a patch fails, the mod logs the error and leaves the vanilla menu as it was.
- ServerSync runs in optional mode with no minimum version, so a version mismatch between client and server never blocks a connection.

## Build from source

You need the .NET SDK 8 or later and a Valheim install that has BepInEx.

```bash
dotnet build -c Release -p:GamePath=/path/to/steamapps/common/Valheim
```

The result is `build/BiomeMenus.dll`, with ServerSync merged in. Instead of passing `GamePath` every time, copy `Environment.props.example` to `Environment.props` and edit the path, or set the `VALHEIM_INSTALL` environment variable.

To build the release zip:

```bash
scripts/package.sh
```

## How it works

`InventoryGui.UpdateRecipeList` creates one element per recipe and then sorts the list. A prefix removes the recipes the active filter hides. A postfix reorders the elements by biome and moves them into place.

In the build menu, `ByUsagePieceList.GetAvailablePiecesWithTag` returns the pieces of the selected category. A postfix removes from the crafting category the pieces that do not belong to the selected station. Only stations that have upgrades get a button. Everything else goes under **Other**.

## Credits

- [ServerSync](https://github.com/blaxxun-boop/ServerSync) by blaxxun, for the config sync.
- [BepInEx](https://github.com/BepInEx/BepInEx) and [HarmonyX](https://github.com/BepInEx/HarmonyX).

This project is not affiliated with Iron Gate Studio or Coffee Stain Publishing.

## License

[MIT](LICENSE). Third-party notices are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
