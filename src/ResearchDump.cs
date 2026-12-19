using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace BiomeMenus
{
    // Debug aid for building the default tables: where each uncatalogued material comes from, and the build menu layout.
    internal static class ResearchDump
    {
        private static readonly Dictionary<string, HashSet<string>> sources = new Dictionary<string, HashSet<string>>();

        public static string Build()
        {
            var text = new StringBuilder();
            Plugin.Guard("Research: materials", () => text.Append(Materials()));
            Plugin.Guard("Research: build menu", () => text.Append(BuildMenuReport()));
            return text.ToString();
        }

        private static void Note(GameObject item, string source)
        {
            if (!item)
            {
                return;
            }
            if (!sources.TryGetValue(item.name, out HashSet<string> set))
            {
                sources[item.name] = set = new HashSet<string>();
            }
            set.Add(source);
        }

        private static void Scan(GameObject prefab, string source, int depth)
        {
            if (!prefab || depth > 3)
            {
                return;
            }
            foreach (Component component in prefab.GetComponentsInChildren<Component>(true))
            {
                if (!component)
                {
                    continue;
                }
                if (component is CharacterDrop characterDrop)
                {
                    foreach (CharacterDrop.Drop drop in characterDrop.m_drops)
                    {
                        Note(drop.m_prefab, source);
                    }
                }
                if (component is Pickable pickable)
                {
                    Note(pickable.m_itemPrefab, source);
                }
                foreach (FieldInfo field in component.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (field.FieldType == typeof(DropTable) && field.GetValue(component) is DropTable table)
                    {
                        foreach (DropTable.DropData drop in table.m_drops)
                        {
                            Note(drop.m_item, source);
                        }
                    }
                    else if (field.FieldType == typeof(GameObject) && field.Name.ToLower().Contains("log"))
                    {
                        Scan(field.GetValue(component) as GameObject, source, depth + 1);
                    }
                }
            }
        }

        private static string Materials()
        {
            sources.Clear();
            foreach (ZoneSystem.ZoneVegetation vegetation in ZoneSystem.instance.m_vegetation)
            {
                if (vegetation.m_enable && vegetation.m_prefab)
                {
                    Scan(vegetation.m_prefab, "veg:" + vegetation.m_biome, 0);
                }
            }
            SpawnSystem spawnSystem = ZoneSystem.instance.m_zoneCtrlPrefab.GetComponent<SpawnSystem>();
            foreach (SpawnSystemList list in spawnSystem.m_spawnLists)
            {
                foreach (SpawnSystem.SpawnData spawner in list.m_spawners)
                {
                    if (spawner.m_enabled && spawner.m_prefab)
                    {
                        Scan(spawner.m_prefab, "spawn:" + spawner.m_biome, 0);
                    }
                }
            }

            var uses = new Dictionary<string, int>();
            var names = new Dictionary<string, string>();
            int unknownRecipes = 0;
            int recipes = 0;
            foreach (Recipe recipe in ObjectDB.instance.m_recipes.Where(r => r && r.m_item && r.m_enabled))
            {
                recipes++;
                if (FoodCatalog.Get(recipe).Biome == Biome.Unknown)
                {
                    unknownRecipes++;
                }
                foreach (Piece.Requirement requirement in recipe.m_resources.Where(r => r.m_resItem && r.m_amount > 0))
                {
                    ItemDrop item = requirement.m_resItem;
                    if (FoodCatalog.BiomeOfItem(item.name) == Biome.Unknown)
                    {
                        uses[item.name] = uses.TryGetValue(item.name, out int count) ? count + 1 : 1;
                        names[item.name] = Localization.instance.Localize(item.m_itemData.m_shared.m_name);
                    }
                }
            }
            var text = new StringBuilder($"\n# materials with no biome: {uses.Count}; recipes with no biome: {unknownRecipes} of {recipes}\n# prefab | name | recipes using it | where it is found\n");
            foreach (KeyValuePair<string, int> use in uses.OrderBy(u => u.Key))
            {
                string found = sources.TryGetValue(use.Key, out HashSet<string> set) ? string.Join(" ", set.OrderBy(x => x)) : "-";
                text.AppendLine($"{use.Key} | {names[use.Key]} | {use.Value} | {found}");
            }
            text.AppendLine("\n# recipes with no biome: station | result | ingredients");
            foreach (Recipe recipe in ObjectDB.instance.m_recipes.Where(r => r && r.m_item && r.m_enabled && FoodCatalog.Get(r).Biome == Biome.Unknown))
            {
                text.AppendLine($"{(recipe.m_craftingStation ? recipe.m_craftingStation.m_name : "-")} | {recipe.m_item.name} | {string.Join(",", recipe.m_resources.Where(r => r.m_resItem).Select(r => r.m_resItem.name + "x" + r.m_amount))}");
            }
            text.AppendLine("\n# recipes per station and biome");
            foreach (var group in ObjectDB.instance.m_recipes.Where(r => r && r.m_item && r.m_enabled)
                         .GroupBy(r => r.m_craftingStation ? r.m_craftingStation.m_name : "-").OrderBy(g => g.Key))
            {
                text.AppendLine($"{group.Key} ({Localization.instance.Localize(group.Key)}): " + string.Join(" ", group.GroupBy(r => FoodCatalog.Get(r).Biome).OrderBy(g => g.Key).Select(g => $"{g.Key}={g.Count()}")));
            }
            return text.ToString();
        }

        private static string BuildMenuReport()
        {
            var text = new StringBuilder("\n# hammer crafting pieces: prefab | name | is station | extension of\n");
            GameObject hammer = ObjectDB.instance.GetItemPrefab("Hammer");
            PieceTable table = hammer.GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces;
            text.AppendLine($"categories: {string.Join(",", table.m_categories)} labels: {string.Join(",", table.m_categoryLabels)}");
            foreach (GameObject prefab in table.m_pieces)
            {
                Piece piece = prefab.GetComponent<Piece>();
                if (piece.m_category != Piece.PieceCategory.Crafting)
                {
                    continue;
                }
                CraftingStation station = prefab.GetComponent<CraftingStation>();
                StationExtension extension = prefab.GetComponent<StationExtension>();
                text.AppendLine($"{prefab.name} | {Localization.instance.Localize(piece.m_name)} | {(station ? station.m_name : "-")} | {(extension && extension.m_craftingStation ? extension.m_craftingStation.m_name : "-")} | enabled={piece.m_enabled} upgradeFlag={piece.m_isUpgrade}");
            }
            StationModel stations = BuildMenu.ModelFor(table);
            text.AppendLine($"\n# station model: filter buttons = {string.Join(", ", stations.Stations.Select(s => Localization.instance.Localize(s)))}");
            foreach (GameObject prefab in table.m_pieces)
            {
                Piece piece = prefab.GetComponent<Piece>();
                if (piece.m_category == Piece.PieceCategory.Crafting)
                {
                    string label = stations.TryGetUpgrade(piece, out string station, out int level) ? BuildMenu.UpgradeLabel(station, level) : "-";
                    text.AppendLine($"{prefab.name} | group '{stations.GroupOf(piece)}' | {label}");
                }
            }
            text.AppendLine("\n# filter test: pieces the game's crafting tag returns per station filter");
            var usage = new ByUsagePieceList("test");
            int craftingTag = System.Array.IndexOf((Piece.UsageTagFlags[])System.Enum.GetValues(typeof(Piece.UsageTagFlags)), Piece.UsageTagFlags.Crafting);
            table.m_availablePieces.Clear();
            foreach (GameObject prefab in table.m_pieces)
            {
                table.m_availablePieces.Add(prefab.GetComponent<Piece>());
            }
            var keys = new List<string> { null };
            keys.AddRange(stations.Stations);
            keys.Add(StationModel.Other);
            foreach (string key in keys)
            {
                BuildMenu.Filter = key;
                var found = new List<Piece>();
                usage.GetAvailablePiecesWithTag(craftingTag, table, found);
                text.AppendLine($"{(key == null ? "(all)" : key == "" ? "(other)" : Localization.instance.Localize(key))}: {found.Count} | {string.Join(", ", found.Select(p => p.name))}");
            }
            BuildMenu.Filter = null;
            table.m_availablePieces.Clear();

            text.AppendLine("\n# button texts per game language");
            string original = Localization.instance.GetSelectedLanguage();
            foreach (string language in new[] { "English", "Spanish", "German", "Swedish" })
            {
                Localization.instance.SetLanguage(language);
                var words = new List<string> { Texts.All };
                words.AddRange(ModConfig.RealBiomes.Select(Texts.BiomeName));
                words.AddRange(new[] { SortStat.Health, SortStat.Stamina, SortStat.Eitr }.Select(Texts.Sort));
                words.AddRange(new[] { Texts.BuildAll, Texts.BuildOther, BuildMenu.UpgradeLabel("$piece_forge", 3) });
                text.AppendLine($"{language}: {string.Join(" | ", words)}");
            }
            Localization.instance.SetLanguage(original);

            BuildUi ui = Hud.instance ? Hud.instance.m_buildUi : null;
            if (ui)
            {
                text.AppendLine("\n# build menu with the station bar");
                GameObject bar = BuildMenu.EnsureBar(ui, table);
                BuildMenu.SetBarVisible(true);
                DumpPatch.Walk(ui.transform, "", text, 0);
                var view = (RectTransform)HarmonyLib.AccessTools.Field(typeof(BuildUi), "m_pieceView").GetValue(ui);
                Canvas.ForceUpdateCanvases();
                text.AppendLine("\n# piece view and its parent chain, then the bar");
                DumpPatch.Walk(view.parent, "", text, 0);
                var corners = new Vector3[4];
                foreach (RectTransform r in new[] { (RectTransform)view.parent, view, (RectTransform)bar.transform })
                {
                    r.GetWorldCorners(corners);
                    text.AppendLine($"{r.name}: x {corners[0].x:F0}..{corners[2].x:F0} y {corners[0].y:F0}..{corners[2].y:F0}");
                }
                foreach (TMPro.TMP_Text label in bar.GetComponentsInChildren<TMPro.TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    text.AppendLine($"label {label.text} | size {label.fontSize} | preferred {label.preferredWidth} | rect {label.rectTransform.rect.width}");
                }
                BuildMenu.Reset();
                var prefab = HarmonyLib.AccessTools.Field(typeof(BuildUi), "m_pieceButtonPrefab").GetValue(ui) as GameObject;
                text.AppendLine("\n# piece button prefab");
                DumpPatch.Walk(prefab.transform, "", text, 0);
            }
            else
            {
                text.AppendLine("\n# no BuildUi in this process");
            }
            return text.ToString();
        }
    }
}
