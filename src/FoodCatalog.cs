using System;
using System.Collections.Generic;
using UnityEngine;

namespace BiomeFoodMenu
{
    internal readonly struct RecipeInfo
    {
        public readonly Biome Biome;
        // Shared data of the edible result (the cooked item for oven recipes), or null when the recipe is not food.
        public readonly ItemDrop.ItemData.SharedData Food;

        public RecipeInfo(Biome biome, ItemDrop.ItemData.SharedData food)
        {
            Biome = biome;
            Food = food;
        }

        public float Stat(SortStat stat)
        {
            if (Food == null)
            {
                return -1f;
            }
            switch (stat)
            {
                case SortStat.Stamina: return Food.m_foodStamina;
                case SortStat.Eitr: return Food.m_foodEitr;
                default: return Food.m_food;
            }
        }
    }

    internal static class FoodCatalog
    {
        private const int MaxDepth = 5;

        private static ObjectDB indexedDb;
        private static int indexedRecipeCount;
        private static readonly Dictionary<string, Biome> ingredientBiome = new Dictionary<string, Biome>();
        private static readonly Dictionary<string, Biome> forcedBiome = new Dictionary<string, Biome>();
        private static readonly Dictionary<string, Recipe> recipeByProduct = new Dictionary<string, Recipe>();
        private static readonly Dictionary<string, ItemDrop> cooksInto = new Dictionary<string, ItemDrop>();
        private static readonly Dictionary<string, ItemDrop> cookedFrom = new Dictionary<string, ItemDrop>();
        private static readonly Dictionary<Recipe, RecipeInfo> infoCache = new Dictionary<Recipe, RecipeInfo>();
        private static readonly HashSet<string> foodStations = new HashSet<string>();
        private static readonly HashSet<string> excludedStations = new HashSet<string>();
        private static readonly HashSet<string> cookingStations = new HashSet<string>();

        public static void Invalidate()
        {
            indexedDb = null;
        }

        public static RecipeInfo Get(Recipe recipe)
        {
            EnsureIndex();
            if (!infoCache.TryGetValue(recipe, out RecipeInfo info))
            {
                info = new RecipeInfo(BiomeOfRecipe(recipe, 0), FoodOf(recipe.m_item));
                infoCache[recipe] = info;
            }
            return info;
        }

        // Whether the biome menu applies at this station; null is crafting by hand.
        public static bool IsMenuStation(CraftingStation station)
        {
            EnsureIndex();
            if (!station)
            {
                return Plugin.Cfg.AllStations.Value;
            }
            string prefab = Utils.GetPrefabName(station.gameObject);
            if (excludedStations.Contains(station.m_name) || excludedStations.Contains(prefab))
            {
                return false;
            }
            return Plugin.Cfg.AllStations.Value || foodStations.Contains(station.m_name) || foodStations.Contains(prefab);
        }

        public static bool HasFoodRecipes(CraftingStation station)
        {
            EnsureIndex();
            return station && cookingStations.Contains(station.m_name);
        }

        public static Biome BiomeOfItem(string prefabName)
        {
            EnsureIndex();
            return BiomeOfItem(prefabName, 0);
        }

        public static IEnumerable<KeyValuePair<string, ItemDrop>> Conversions()
        {
            EnsureIndex();
            return cooksInto;
        }

        private static void EnsureIndex()
        {
            ObjectDB db = ObjectDB.instance;
            if (!db || (db == indexedDb && db.m_recipes.Count == indexedRecipeCount))
            {
                return;
            }
            indexedDb = db;
            indexedRecipeCount = db.m_recipes.Count;
            ingredientBiome.Clear();
            forcedBiome.Clear();
            recipeByProduct.Clear();
            cooksInto.Clear();
            cookedFrom.Clear();
            infoCache.Clear();
            foodStations.Clear();
            excludedStations.Clear();
            cookingStations.Clear();

            ModConfig cfg = Plugin.Cfg;
            foreach (Biome biome in ModConfig.RealBiomes)
            {
                foreach (string prefab in ModConfig.SplitList(cfg.Ingredients[biome].Value))
                {
                    ingredientBiome[prefab] = biome;
                }
            }
            foreach (string pair in ModConfig.SplitList(cfg.FoodOverrides.Value))
            {
                string[] parts = pair.Split(':');
                if (parts.Length == 2 && Enum.TryParse(parts[1].Trim(), true, out Biome biome) && biome != Biome.Unknown)
                {
                    forcedBiome[parts[0].Trim()] = biome;
                }
                else
                {
                    Plugin.Log.LogWarning($"BiomaForzado: entrada no válida '{pair}', se ignora.");
                }
            }

            foreach (Recipe recipe in db.m_recipes)
            {
                if (recipe && recipe.m_item && recipe.m_enabled && !recipeByProduct.ContainsKey(recipe.m_item.name))
                {
                    recipeByProduct[recipe.m_item.name] = recipe;
                }
            }
            if (ZNetScene.instance)
            {
                foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
                {
                    if (!prefab)
                    {
                        continue;
                    }
                    Smelter smelter = prefab.GetComponent<Smelter>();
                    if (smelter)
                    {
                        foreach (Smelter.ItemConversion conversion in smelter.m_conversion)
                        {
                            if (conversion.m_from && conversion.m_to && !cookedFrom.ContainsKey(conversion.m_to.name))
                            {
                                cookedFrom[conversion.m_to.name] = conversion.m_from;
                            }
                        }
                    }
                    CookingStation cooker = prefab.GetComponent<CookingStation>();
                    if (!cooker)
                    {
                        continue;
                    }
                    foreach (CookingStation.ItemConversion conversion in cooker.m_conversion)
                    {
                        if (conversion.m_from && conversion.m_to)
                        {
                            cooksInto[conversion.m_from.name] = conversion.m_to;
                            cookedFrom[conversion.m_to.name] = conversion.m_from;
                        }
                    }
                }
            }

            foreach (string station in ModConfig.SplitList(cfg.ExtraStations.Value))
            {
                foodStations.Add(station);
            }
            foreach (string station in ModConfig.SplitList(cfg.ExcludedStations.Value))
            {
                excludedStations.Add(station);
            }
            foreach (Recipe recipe in db.m_recipes)
            {
                if (recipe && recipe.m_item && recipe.m_enabled && recipe.m_craftingStation && FoodOf(recipe.m_item) != null)
                {
                    cookingStations.Add(recipe.m_craftingStation.m_name);
                }
            }
            if (cfg.AutoDetectStations.Value)
            {
                foodStations.UnionWith(cookingStations);
            }
        }

        private static bool IsFood(ItemDrop.ItemData.SharedData shared)
        {
            return shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable
                && (shared.m_food > 0f || shared.m_foodStamina > 0f || shared.m_foodEitr > 0f);
        }

        private const string FeastMaterialSuffix = "_Material";

        // Prep-table recipes produce an uncooked item whose stats live on what the oven turns it into,
        // and feast recipes produce a "<Feast>_Material" build item whose stats live on the "<Feast>" item.
        private static ItemDrop.ItemData.SharedData FoodOf(ItemDrop item)
        {
            for (int step = 0; step < 3 && item; step++)
            {
                if (IsFood(item.m_itemData.m_shared))
                {
                    return item.m_itemData.m_shared;
                }
                if (cooksInto.TryGetValue(item.name, out ItemDrop cooked))
                {
                    item = cooked;
                }
                else if (item.name.EndsWith(FeastMaterialSuffix))
                {
                    GameObject feast = indexedDb.GetItemPrefab(item.name.Substring(0, item.name.Length - FeastMaterialSuffix.Length));
                    item = feast ? feast.GetComponent<ItemDrop>() : null;
                }
                else
                {
                    break;
                }
            }
            return null;
        }

        private static Biome BiomeOfRecipe(Recipe recipe, int depth)
        {
            if (forcedBiome.TryGetValue(recipe.m_item.name, out Biome forced))
            {
                return forced;
            }
            if (cooksInto.TryGetValue(recipe.m_item.name, out ItemDrop cooked) && forcedBiome.TryGetValue(cooked.name, out forced))
            {
                return forced;
            }
            if (ingredientBiome.TryGetValue(recipe.m_item.name, out Biome listed))
            {
                return listed;
            }
            Biome best = Biome.Unknown;
            foreach (Piece.Requirement requirement in recipe.m_resources)
            {
                if (!requirement.m_resItem || requirement.m_amount <= 0)
                {
                    continue;
                }
                Biome biome = BiomeOfItem(requirement.m_resItem.name, depth);
                if (biome != Biome.Unknown && (best == Biome.Unknown || biome > best))
                {
                    best = biome;
                }
            }
            return best;
        }

        private static Biome BiomeOfItem(string prefabName, int depth)
        {
            if (forcedBiome.TryGetValue(prefabName, out Biome biome) || ingredientBiome.TryGetValue(prefabName, out biome))
            {
                return biome;
            }
            if (depth >= MaxDepth)
            {
                return Biome.Unknown;
            }
            if (recipeByProduct.TryGetValue(prefabName, out Recipe recipe))
            {
                return BiomeOfRecipe(recipe, depth + 1);
            }
            if (cookedFrom.TryGetValue(prefabName, out ItemDrop raw))
            {
                return BiomeOfItem(raw.name, depth + 1);
            }
            return Biome.Unknown;
        }
    }
}
