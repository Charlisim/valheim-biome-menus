# Changelog

## 1.2.0

- Button texts follow the game's language. Biome, stat and station names come from the game's own translations.
- Config sections, keys and descriptions are now in English. Existing config files are converted on first start and keep their values.
- `FilterLabels`, `SortLabels` and `BuildLabels` are empty by default and only override the automatic texts.
- Servers should update together with clients: a 1.2.0 client does not read the synced tables of a 1.1.x server, and uses its local ones instead.

## 1.1.1

- The station filter and the upgrade levels now work in the game's current build menu. In 1.1.0 they targeted the old piece selection window, which the game no longer opens.
- Renamed from BiomeFoodMenu to Biome Menus. The file is now `BiomeMenus.dll`; delete `BiomeFoodMenu.dll` when updating. The config file keeps its name.

## 1.1.0

- Biome filters and biome ordering now apply to every crafting station and to crafting by hand, not only to cooking stations. New synced option `TodasLasEstaciones`.
- The sort button shows only at stations that have food recipes.
- The material table covers the materials of every vanilla recipe. Tables still at their 1.0.0 defaults are replaced on first start.
- Build menu: a filter per station in the crafting category, and station upgrades show the level they give.
- The Black Forest button reads "Bosque Negro" instead of "Selva Negra".
- Multi-word button labels stay on one line.

## 1.0.0

- Biome filters, ordering by biome and by health, stamina or eitr, and a stats line per food at cooking stations.
- Ingredient table in the config, synced from the server with ServerSync. The mod is optional on both sides.
