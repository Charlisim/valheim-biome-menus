# Valheim Biome Menus

[Español](README.es.md)

A BepInEx mod for Valheim that sorts and filters the crafting menus by biome, and adds a per-station filter to the build menu. It changes the interface only. It never touches recipes, items or game logic.

The mod is optional on both sides. Players without it can join a server that has it, and you can use it on a server that does not.

Tested with Valheim 1.0.32 and BepInExPack Valheim 5.4.23.

## Features

**Crafting menu, every station**

- A row of filter buttons above the recipe list: All, Meadows, Black Forest, Swamp, Mountain, Plains, Mistlands, Ashlands, Deep North.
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

### On a dedicated server (optional)

Copy the same `BiomeMenus.dll` to `BepInEx/plugins/` on the server and restart it. The server then sends its biome tables to every client that has the mod, so all players see the same biomes. Clients without the mod are not kicked and notice nothing.

Without the mod on the server, each client uses its own config file.

### Consoles and crossplay

Xbox and other console players cannot install mods. They can still join a server that runs this mod and play normally.

## Configuration

The file is `BepInEx/config/com.foodmod.biomefoodmenu.cfg`. The game creates it on first start. Section and key names are in Spanish.

| Section | What it holds | Synced from the server |
| --- | --- | --- |
| `1 - Servidor` | `BloquearConfiguracion`: only admins can change synced values. | Yes |
| `2 - Ingredientes por bioma` | One list of prefab names per biome. | Yes |
| `3 - Ajustes de recetas` | `BiomaForzado` forces a biome for a recipe, for example `BoarJerky:BlackForest`. `TodasLasEstaciones` turns the menu on at every station. `EstacionesExtra` and `EstacionesExcluidas` add or remove stations. | Yes |
| `4 - Interfaz` | Button labels, columns, sizes, default order, and the build menu options. | No |
| `5 - Depuracion` | `VolcarDatos` writes a report of every recipe and its computed biome. | No |

An ingredient that is itself cooked, smelted or crafted inherits the biome of its own ingredients, so only raw materials need to be listed.

### English labels

The default button labels are Spanish. To switch to English, set these in section `4 - Interfaz`:

```ini
EtiquetasFiltro = All,Meadows,Black Forest,Swamp,Mountain,Plains,Mistlands,Ashlands,Deep North
EtiquetasOrden = Sort: Health,Sort: Stamina,Sort: Eitr
EtiquetasConstruccion = All,Other,lvl
```

Station names in the build menu come from the game and follow its language.

### Modded content

Recipes from other mods appear under **All**. To give them a biome, add their materials to the lists in section 2. Set `VolcarDatos = true` and start the game once to get `BepInEx/config/BiomeMenus.research.txt`, which lists every material that has no biome yet.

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
