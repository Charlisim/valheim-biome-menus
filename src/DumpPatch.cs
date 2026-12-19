using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace BiomeFoodMenu
{
    // Debug aid: lists every station recipe with the prefab names the biome table needs.
    [HarmonyPatch(typeof(Game), "Start")]
    internal static class DumpPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            if (!Plugin.Cfg.DumpData.Value)
            {
                return;
            }
            Plugin.Guard("Data dump", () =>
            {
                string path = Path.Combine(Paths.ConfigPath, "BiomeFoodMenu.dump.txt");
                File.WriteAllText(path, Recipes() + Gui());
                File.WriteAllText(Path.Combine(Paths.ConfigPath, "BiomeFoodMenu.research.txt"), ResearchDump.Build());
                Plugin.Log.LogInfo($"Data dump written to {path}");
            });
        }

        private static string Name(ItemDrop item)
        {
            return $"{item.name} ({Localization.instance.Localize(item.m_itemData.m_shared.m_name)})";
        }

        private static string Recipes()
        {
            var text = new StringBuilder("# station | biome | result | stats | ingredients ('?' marks one missing from the biome table)\n");
            var unknown = new SortedSet<string>();
            foreach (Recipe recipe in ObjectDB.instance.m_recipes.Where(r => r && r.m_item && r.m_enabled && r.m_craftingStation)
                         .OrderBy(r => r.m_craftingStation.m_name))
            {
                if (!FoodCatalog.HasFoodRecipes(recipe.m_craftingStation))
                {
                    continue;
                }
                RecipeInfo info = FoodCatalog.Get(recipe);
                var ingredients = new List<string>();
                foreach (Piece.Requirement requirement in recipe.m_resources.Where(r => r.m_resItem && r.m_amount > 0))
                {
                    bool known = FoodCatalog.BiomeOfItem(requirement.m_resItem.name) != Biome.Unknown;
                    if (!known)
                    {
                        unknown.Add(Name(requirement.m_resItem));
                    }
                    ingredients.Add((known ? "" : "?") + Name(requirement.m_resItem));
                }
                text.AppendLine(string.Join(" | ", recipe.m_craftingStation.m_name, info.Biome.ToString(), Name(recipe.m_item),
                    info.Food != null ? RecipeListPatch.StatsText(info.Food) : "-", string.Join(", ", ingredients)));
            }
            text.AppendLine("\n# ingredients with no biome");
            foreach (string name in unknown)
            {
                text.AppendLine(name);
            }
            text.AppendLine("\n# cooking conversions: from -> to (biome of from)");
            foreach (KeyValuePair<string, ItemDrop> conversion in FoodCatalog.Conversions().OrderBy(c => c.Key))
            {
                text.AppendLine($"{conversion.Key} -> {conversion.Value.name} ({FoodCatalog.BiomeOfItem(conversion.Key)})");
            }
            return text.ToString();
        }

        private static string Gui()
        {
            InventoryGui gui = InventoryGui.instance;
            if (!gui)
            {
                return "\n# no InventoryGui in this process\n";
            }
            var text = new StringBuilder("\n# crafting panel hierarchy: path | anchorMin | anchorMax | offsetMin | offsetMax | rect size | components\n");
            Walk(gui.m_crafting, "", text, 0);
            text.AppendLine("\n# recipe element prefab");
            Walk(gui.m_recipeElementPrefab.transform, "", text, 0);

            // Builds the real bar and a decorated element so the layout can be checked without a player.
            text.AppendLine("\n# self-test: recipe list with the filter bar shown and one food element");
            Recipe food = ObjectDB.instance.m_recipes.FirstOrDefault(r => r && r.m_item && r.m_enabled && FoodCatalog.Get(r).Food != null);
            FilterBar.SetVisible(gui, true, true);
            GameObject element = Object.Instantiate(gui.m_recipeElementPrefab, gui.m_recipeListRoot);
            element.SetActive(true);
            float extra = RecipeListPatch.AddStats(element, FoodCatalog.Get(food).Food);
            text.AppendLine($"stats line added {extra} px, text: {RecipeListPatch.StatsText(FoodCatalog.Get(food).Food)}");
            Walk(gui.m_recipeEnsureVisible.transform.parent, "", text, 0);
            text.AppendLine("# button labels: text | font | size | wrapping | lines | preferred width | rect width");
            foreach (TMPro.TMP_Text label in gui.m_recipeEnsureVisible.transform.parent.Find("BiomeFoodMenu_bar").GetComponentsInChildren<TMPro.TMP_Text>())
            {
                label.ForceMeshUpdate();
                text.AppendLine($"{label.text} | {(label.font ? label.font.name : "none")} | {label.fontSize} | {label.textWrappingMode} | {label.textInfo.lineCount} | {label.preferredWidth} | {label.rectTransform.rect.width}");
            }
            Object.Destroy(element);
            text.Append(SortTest(gui));
            FilterBar.SetVisible(gui, false, false);
            FilterBar.Reset();
            text.AppendLine("# after reset");
            Walk(gui.m_recipeEnsureVisible.transform.parent, "", text, 1);
            return text.ToString();
        }

        // Feeds every food-station recipe through the game's own AddRecipeToList and the mod's reordering.
        private static string SortTest(InventoryGui gui)
        {
            var text = new StringBuilder("# sort test: runs the real reordering for each stat\n");
            var add = AccessTools.Method(typeof(InventoryGui), "AddRecipeToList");
            var listField = AccessTools.Field(typeof(InventoryGui), "m_availableRecipes");
            var pairRecipe = AccessTools.Property(AccessTools.Inner(typeof(InventoryGui), "RecipeDataPair"), "Recipe");
            var pairElement = AccessTools.Property(AccessTools.Inner(typeof(InventoryGui), "RecipeDataPair"), "InterfaceElement");
            SortStat saved = FilterBar.Sort;
            foreach (SortStat stat in new[] { SortStat.Health, SortStat.Stamina, SortStat.Eitr })
            {
                var list = (System.Collections.IList)listField.GetValue(gui);
                foreach (Recipe recipe in ObjectDB.instance.m_recipes.Where(r => r && r.m_item && r.m_enabled && r.m_craftingStation && r.m_craftingStation.m_name == "$piece_cauldron"))
                {
                    add.Invoke(gui, new object[] { null, recipe, null, true });
                }
                FilterBar.Sort = stat;
                RecipeListPatch.Reorder(gui);

                bool ordered = true;
                RecipeInfo previous = default;
                float previousY = 1f;
                var line = new StringBuilder();
                for (int i = 0; i < list.Count; i++)
                {
                    RecipeInfo info = FoodCatalog.Get((Recipe)pairRecipe.GetValue(list[i]));
                    float y = ((RectTransform)((GameObject)pairElement.GetValue(list[i])).transform).anchoredPosition.y;
                    if (i > 0 && (info.Biome < previous.Biome || (info.Biome == previous.Biome && info.Stat(stat) > previous.Stat(stat)) || y >= previousY))
                    {
                        ordered = false;
                    }
                    line.Append($"{info.Biome}:{info.Stat(stat)}@{y} ");
                    previous = info;
                    previousY = y;
                }
                text.AppendLine($"{stat}: {list.Count} recipes, {(ordered ? "ORDERED" : "NOT ORDERED")} | {line}");
                foreach (object pair in list)
                {
                    Object.Destroy((GameObject)pairElement.GetValue(pair));
                }
                list.Clear();
            }
            FilterBar.Sort = saved;
            return text.ToString();
        }

        internal static void Walk(Transform node, string indent, StringBuilder text, int depth)
        {
            string components = string.Join(",", node.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
            if (node is RectTransform rect)
            {
                text.AppendLine($"{indent}{node.name} | {rect.anchorMin} | {rect.anchorMax} | {rect.offsetMin} | {rect.offsetMax} | {rect.rect.size} | pivot {rect.pivot} | {components}");
            }
            else
            {
                text.AppendLine($"{indent}{node.name} | {components}");
            }
            if (depth < 4)
            {
                foreach (Transform child in node)
                {
                    Walk(child, indent + "  ", text, depth + 1);
                }
            }
        }
    }
}
