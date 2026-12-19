using System.Collections.Generic;
using System.Linq;

namespace BiomeMenus
{
    // Button texts in the game's language. Names the game already translates come from its own
    // localization; the few words it lacks come from the table below, English when the language is missing.
    internal static class Texts
    {
        private static readonly Dictionary<string, string[]> Own = new Dictionary<string, string[]>
        {
            // sort button format, level abbreviation
            ["English"] = new[] { "Sort: {0}", "lvl" },
            ["Spanish"] = new[] { "Orden: {0}", "nv." },
            ["French"] = new[] { "Tri : {0}", "niv." },
            ["German"] = new[] { "Sortierung: {0}", "St." },
            ["Italian"] = new[] { "Ordine: {0}", "liv." },
            ["Portuguese_European"] = new[] { "Ordem: {0}", "nv." },
            ["Portuguese_Brazilian"] = new[] { "Ordem: {0}", "nv." },
        };

        private static readonly Dictionary<Biome, string> EnglishBiomes = new Dictionary<Biome, string>
        {
            [Biome.Meadows] = "Meadows",
            [Biome.BlackForest] = "Black Forest",
            [Biome.Swamp] = "Swamp",
            [Biome.Mountain] = "Mountain",
            [Biome.Plains] = "Plains",
            [Biome.Mistlands] = "Mistlands",
            [Biome.Ashlands] = "Ashlands",
            [Biome.DeepNorth] = "Deep North",
        };

        public static string All => Pick(Plugin.Cfg.FilterLabels, 0, FromGame("$hud_all", "All"));

        public static string BiomeName(Biome biome)
        {
            return Pick(Plugin.Cfg.FilterLabels, (int)biome + 1, FromGame("$biome_" + biome.ToString().ToLowerInvariant(), EnglishBiomes[biome]));
        }

        public static string Sort(SortStat stat)
        {
            string name = FromGame("$item_food_" + stat.ToString().ToLowerInvariant(), stat.ToString());
            return Pick(Plugin.Cfg.SortLabels, (int)stat, string.Format(OwnText(0), name));
        }

        public static string BuildAll => Pick(Plugin.Cfg.BuildLabels, 0, FromGame("$hud_all", "All"));

        public static string BuildOther => Pick(Plugin.Cfg.BuildLabels, 1, FromGame("$tag_misc", "Other"));

        public static string Level => Pick(Plugin.Cfg.BuildLabels, 2, OwnText(1));

        private static string OwnText(int index)
        {
            string language = Localization.instance.GetSelectedLanguage();
            return (Own.TryGetValue(language, out string[] texts) ? texts : Own["English"])[index];
        }

        // The game answers "[token]" for a token it does not know.
        private static string FromGame(string token, string fallback)
        {
            string text = Localization.instance.Localize(token);
            return string.IsNullOrEmpty(text) || text.StartsWith("[") || text.StartsWith("$") ? fallback : text;
        }

        private static string Pick(BepInEx.Configuration.ConfigEntry<string> overrides, int index, string automatic)
        {
            string[] custom = ModConfig.SplitList(overrides.Value).ToArray();
            return index < custom.Length ? custom[index] : automatic;
        }
    }
}
