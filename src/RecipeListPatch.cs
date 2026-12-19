using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BiomeFoodMenu
{
    // InventoryGui.UpdateRecipeList builds one UI element per recipe and then sorts m_availableRecipes itself,
    // so filtering happens before it runs and biome ordering after.
    [HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
    internal static class RecipeListPatch
    {
        private const string StatsObjectName = "BiomeFoodMenu_stats";

        private static readonly FieldInfo AvailableRecipes = AccessTools.Field(typeof(InventoryGui), "m_availableRecipes");
        private static readonly Type PairType = AccessTools.Inner(typeof(InventoryGui), "RecipeDataPair");
        private static readonly PropertyInfo PairRecipe = AccessTools.Property(PairType, "Recipe");
        private static readonly PropertyInfo PairElement = AccessTools.Property(PairType, "InterfaceElement");

        private static bool active;

        private sealed class Row
        {
            public object Pair;
            public GameObject Element;
            public RecipeInfo Info;
            public int Original;
        }

        [HarmonyPrefix]
        private static void Prefix(InventoryGui __instance, List<Recipe> recipes)
        {
            active = false;
            Plugin.Guard("Recipe filter", () =>
            {
                Player player = Player.m_localPlayer;
                CraftingStation station = player ? player.GetCurrentCraftingStation() : null;
                bool foodMenu = Plugin.Cfg.Enabled.Value && player && __instance.InCraftTab() && FoodCatalog.IsMenuStation(station);
                FilterBar.SetVisible(__instance, foodMenu, FoodCatalog.HasFoodRecipes(station));
                if (!foodMenu)
                {
                    return;
                }
                if (FilterBar.Filter.HasValue)
                {
                    Biome wanted = FilterBar.Filter.Value;
                    recipes.RemoveAll(recipe => FoodCatalog.Get(recipe).Biome != wanted);
                }
                active = true;
            });
        }

        [HarmonyPostfix]
        private static void Postfix(InventoryGui __instance)
        {
            if (active)
            {
                Plugin.Guard("Recipe ordering", () => Reorder(__instance));
            }
        }

        internal static void Reorder(InventoryGui __instance)
        {
            {
                IList pairs = (IList)AvailableRecipes.GetValue(__instance);
                var rows = new List<Row>(pairs.Count);
                foreach (object pair in pairs)
                {
                    rows.Add(new Row
                    {
                        Pair = pair,
                        Element = (GameObject)PairElement.GetValue(pair),
                        Info = FoodCatalog.Get((Recipe)PairRecipe.GetValue(pair)),
                        Original = rows.Count,
                    });
                }

                SortStat stat = FilterBar.Sort;
                rows.Sort((a, b) =>
                {
                    int order = a.Info.Biome.CompareTo(b.Info.Biome);
                    if (order == 0)
                    {
                        order = b.Info.Stat(stat).CompareTo(a.Info.Stat(stat));
                    }
                    return order != 0 ? order : a.Original.CompareTo(b.Original);
                });

                pairs.Clear();
                float spacing = __instance.m_recipeListSpace;
                float used = 0f;
                foreach (Row row in rows)
                {
                    pairs.Add(row.Pair);
                    float extra = Plugin.Cfg.ShowStats.Value && row.Info.Food != null ? AddStats(row.Element, row.Info.Food) : 0f;
                    var rect = (RectTransform)row.Element.transform;
                    // Growing the element moves its top edge unless the pivot sits on it.
                    rect.anchoredPosition = new Vector2(0f, -used - extra * (1f - rect.pivot.y));
                    used += spacing + extra;
                }

                // The game sized the content for the full-height list; the filter bar made the viewport shorter.
                float viewport = ((RectTransform)__instance.m_recipeListRoot.parent).rect.height;
                __instance.m_recipeListRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewport, used));
            }
        }

        internal static string StatsText(ItemDrop.ItemData.SharedData food)
        {
            var text = new StringBuilder();
            text.Append("<color=#ff8080>").Append(Mathf.RoundToInt(food.m_food)).Append("</color>");
            text.Append(" <color=#ffff80>").Append(Mathf.RoundToInt(food.m_foodStamina)).Append("</color>");
            if (food.m_foodEitr > 0f)
            {
                text.Append(" <color=#9090ff>").Append(Mathf.RoundToInt(food.m_foodEitr)).Append("</color>");
            }
            text.Append(" <color=orange>").Append(Mathf.RoundToInt(food.m_foodBurnTime / 60f)).Append("m</color>");
            return text.ToString();
        }

        // Makes the element taller and writes the stats on the new line under the name. Returns the added height.
        internal static float AddStats(GameObject element, ItemDrop.ItemData.SharedData food)
        {
            Transform nameTransform = element.transform.Find("name");
            if (!nameTransform || !nameTransform.GetComponent<TMP_Text>())
            {
                return 0f;
            }
            float extra = Mathf.Max(8f, Plugin.Cfg.StatsLineHeight.Value);
            var elementRect = (RectTransform)element.transform;
            elementRect.sizeDelta += new Vector2(0f, extra);

            var nameRect = (RectTransform)nameTransform;
            float nameLeft = nameRect.offsetMin.x;
            nameRect.anchoredPosition += new Vector2(0f, extra / 2f);

            GameObject clone = UnityEngine.Object.Instantiate(nameTransform.gameObject, element.transform);
            clone.name = StatsObjectName;
            var statsRect = (RectTransform)clone.transform;
            statsRect.anchorMin = new Vector2(0f, 0f);
            statsRect.anchorMax = new Vector2(1f, 0f);
            statsRect.pivot = new Vector2(0f, 0f);
            statsRect.offsetMin = new Vector2(nameLeft, 1f);
            statsRect.offsetMax = new Vector2(0f, 1f + extra);

            TMP_Text stats = clone.GetComponent<TMP_Text>();
            stats.richText = true;
            stats.enableAutoSizing = false;
            stats.fontSize = Plugin.Cfg.StatsFontSize.Value;
            stats.textWrappingMode = TextWrappingModes.NoWrap;
            stats.overflowMode = TextOverflowModes.Overflow;
            stats.alignment = TextAlignmentOptions.MidlineLeft;
            stats.color = Color.white;
            stats.raycastTarget = false;
            stats.text = StatsText(food);
            return extra;
        }
    }
}
