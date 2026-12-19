using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using ServerSync;

namespace BiomeMenus
{
    public enum Biome
    {
        Meadows,
        BlackForest,
        Swamp,
        Mountain,
        Plains,
        Mistlands,
        Ashlands,
        DeepNorth,
        Unknown,
    }

    public enum SortStat
    {
        Health,
        Stamina,
        Eitr,
    }

    internal sealed class ModConfig
    {
        public static readonly Biome[] RealBiomes =
        {
            Biome.Meadows, Biome.BlackForest, Biome.Swamp, Biome.Mountain,
            Biome.Plains, Biome.Mistlands, Biome.Ashlands, Biome.DeepNorth,
        };

        private static readonly Dictionary<Biome, string> DefaultIngredients = new Dictionary<Biome, string>
        {
            [Biome.Meadows] = "Raspberry,Mushroom,Honey,RawMeat,DeerMeat,NeckTail,FishRaw,Dandelion,Feathers,Coal,Fish1,Fish3,SpiceForests,Wood,Stone,Flint,LeatherScraps,DeerHide,Resin,HardAntler,TrophyDeer,FireworksRocket_White,Upgrader0Armor,Upgrader0Weapon",
            [Biome.BlackForest] = "Blueberries,MushroomYellow,Carrot,Thistle,GreydwarfEye,BjornMeat,Fish2,Fish5,FishingBait,TrophyFrostTroll,Copper,CopperOre,Tin,TinOre,Bronze,FineWood,RoundLog,TrollHide,BoneFragments,SurtlingCore,AmberPearl,AncientSeed,Ruby,YmirRemains,BjornHide,BjornPaw,TrophyBjorn,TrophyGreydwarfShaman,TrophySkeleton,Upgrader1Armor,Upgrader1Weapon",
            [Biome.Swamp] = "Turnip,Entrails,Bloodbag,Ooze,SerpentMeat,Fish6,Fish8,SpiceOceans,FragrantBundle,CuredSquirrelHamstring,FreshSeaweed,PungentPebbles,MushroomBzerker,TrophyAbomination,TrophySerpent,Iron,IronScrap,Chain,ElderBark,Guck,Root,WitheredBone,Chitin,SerpentScale,WrithanRoots,TrophyBlob,TrophyDraugrElite,TrophyLeech,TrophySurtling,Upgrader2Armor,Upgrader2Weapon,BlobVial,OozeMork,TrophyBlob_Morkhalla",
            [Biome.Mountain] = "Onion,WolfMeat,FreezeGland,Fish4_cave,SpiceMountains,PowderedDragonEgg,TrophyFenring,TrophyHatchling,Silver,SilverOre,Obsidian,Crystal,WolfFang,WolfPelt,WolfClaw,WolfHairBundle,TrophyWolf,TrophySGolem,TrophyCultist,Upgrader3Armor,Upgrader3Weapon",
            [Biome.Plains] = "Cloudberry,LoxMeat,Barley,BarleyFlour,Fish7,SpicePlains,TrophyGoblin,TrophyLox,BlackMetal,BlackMetalScrap,LinenThread,Flax,Needle,LoxPelt,Tar,UndeadBjornRibcage,TrophyGoblinBrute,TrophyBjornUndead,TrophyGrowth,Upgrader4Armor,Upgrader4Weapon",
            [Biome.Mistlands] = "MushroomJotunPuffs,MushroomMagecap,RoyalJelly,Sap,HareMeat,BugMeat,ChickenMeat,ChickenEgg,GiantBloodSack,Fish9,Fish12,ScaleHide,SpiceMistlands,Eitr,YggdrasilWood,BlackMarble,Carapace,Mandible,Bilebag,BlackCore,Wisp,ScytheHandle,DvergrKeyFragment,TrophyGjall,TrophySeeker,Upgrader5Armor,Upgrader5Weapon",
            [Biome.Ashlands] = "Vineberry,Fiddleheadfern,MushroomSmokePuff,AsksvinMeat,VoltureMeat,VoltureEgg,BoneMawSerpentMeat,Fish11,SpiceAshlands,TrophyCharredMelee,FlametalNew,FlametalOreNew,Blackwood,AskHide,AskBladder,BonemawSerpentTooth,CelestialFeather,CeramicPlate,CharredBone,GemstoneBlue,GemstoneGreen,GemstoneRed,Grausten,MorgenHeart,MorgenSinew,ProustitePowder,SulfurStone,MoltenCore,BellFragment,FaderEmber,DyrnwynBladeFragment,DyrnwynHiltFragment,DyrnwynTipFragment,TrophyFallenValkyrie,TrophyMorgen,Upgrader6Armor,Upgrader6Weapon",
            [Biome.DeepNorth] = "MooseMeat,SealBlubber,Kale,Oat,OatFlour,Lingonberry,Poteitr,Ice,Fish10,SpiceDeepNorth,Gold,Frostwood,BarkaBranch,ElakingHairBundle,Leatherstraps,MooseHide,MooseSinew,NornThread,OrbFrostFire,OrbThunderBlood,SealHide,TrophyJotunWitch,TrophyMoose,Upgrader7Armor,Upgrader7Weapon,MoldArmorGoldChest,MoldArmorGoldHelmet,MoldArmorGoldLegs,MoldArmorMageChest,MoldArmorMageHelmet,MoldArmorMageLegs,MoldArmormediumChest,MoldArmorMediumHelmet,MoldArmorMediumLegs,MoldAtgeir,MoldAxe,MoldAxe2H,MoldBow,MoldCrossbow,MoldFistweapon,MoldKeys,MoldKnife,MoldMace,MoldMace2H,MoldShieldBuckler,MoldShieldRound,MoldShieldTower,MoldSpear,MoldStafffrostorbs,MoldStaffOrbofAhri,MoldStaffspiritcaller,MoldStaffthunderblood,MoldSword,MoldSword2H",
        };

        // Defaults shipped in 1.0.0, kept so an untouched config picks up the new tables.
        private static readonly Dictionary<Biome, string> LegacyIngredients = new Dictionary<Biome, string>
        {
            [Biome.Meadows] = "Raspberry,Mushroom,Honey,RawMeat,DeerMeat,NeckTail,FishRaw,Dandelion,Feathers,Coal,Fish1,Fish3,SpiceForests",
            [Biome.BlackForest] = "Blueberries,MushroomYellow,Carrot,Thistle,GreydwarfEye,BjornMeat,Fish2,Fish5,FishingBait,TrophyFrostTroll",
            [Biome.Swamp] = "Turnip,Entrails,Bloodbag,Ooze,SerpentMeat,Fish6,Fish8,SpiceOceans,FragrantBundle,CuredSquirrelHamstring,FreshSeaweed,PungentPebbles,MushroomBzerker,TrophyAbomination,TrophySerpent",
            [Biome.Mountain] = "Onion,WolfMeat,FreezeGland,Fish4_cave,SpiceMountains,PowderedDragonEgg,TrophyFenring,TrophyHatchling",
            [Biome.Plains] = "Cloudberry,LoxMeat,Barley,BarleyFlour,Fish7,SpicePlains,TrophyGoblin,TrophyLox",
            [Biome.Mistlands] = "MushroomJotunPuffs,MushroomMagecap,RoyalJelly,Sap,HareMeat,BugMeat,ChickenMeat,ChickenEgg,GiantBloodSack,Fish9,Fish12,ScaleHide,SpiceMistlands",
            [Biome.Ashlands] = "Vineberry,Fiddleheadfern,MushroomSmokePuff,AsksvinMeat,VoltureMeat,VoltureEgg,BoneMawSerpentMeat,Fish11,SpiceAshlands,TrophyCharredMelee",
            [Biome.DeepNorth] = "MooseMeat,SealBlubber,Kale,Oat,OatFlour,Lingonberry,Poteitr,Ice,Fish10,SpiceDeepNorth",
        };

        private readonly ConfigSync sync = new ConfigSync(Plugin.ModGuid)
        {
            DisplayName = Plugin.ModName,
            CurrentVersion = Plugin.ModVersion,
            // No MinimumRequiredVersion and ModRequired off: nobody is ever kicked, with or without the mod.
            ModRequired = false,
        };

        private readonly ConfigFile file;

        public readonly Dictionary<Biome, ConfigEntry<string>> Ingredients = new Dictionary<Biome, ConfigEntry<string>>();
        public readonly ConfigEntry<string> FoodOverrides;
        public readonly ConfigEntry<bool> AllStations;
        public readonly ConfigEntry<bool> AutoDetectStations;
        public readonly ConfigEntry<string> ExtraStations;
        public readonly ConfigEntry<string> ExcludedStations;

        public readonly ConfigEntry<bool> Enabled;
        public readonly ConfigEntry<SortStat> DefaultSort;
        public readonly ConfigEntry<bool> ShowStats;
        public readonly ConfigEntry<string> FilterLabels;
        public readonly ConfigEntry<string> SortLabels;
        public readonly ConfigEntry<int> Columns;
        public readonly ConfigEntry<float> RowHeight;
        public readonly ConfigEntry<float> StatsFontSize;
        public readonly ConfigEntry<float> StatsLineHeight;
        public readonly ConfigEntry<bool> BuildFilter;
        public readonly ConfigEntry<bool> UpgradeLevels;
        public readonly ConfigEntry<string> BuildLabels;
        public readonly ConfigEntry<bool> DumpData;

        public event Action Changed;

        public ModConfig(ConfigFile file)
        {
            this.file = file;
            file.SaveOnConfigSet = false;

            ConfigEntry<bool> locked = file.Bind(Server, "LockConfiguration", true,
                "When on, the server's biome tables override those of clients that have the mod, and only admins can change them.");
            Adopt(locked, "1 - Servidor", "BloquearConfiguracion");
            sync.AddLockingConfigEntry(locked);

            foreach (Biome biome in RealBiomes)
            {
                string key = $"{(int)biome + 1} {biome}";
                Ingredients[biome] = Bind(Materials, key, DefaultIngredients[biome],
                    "Prefab names of the ingredients and materials of this biome, separated by commas. " +
                    "The biome of a recipe is the biome of its most advanced ingredient. [Synced with the server]", true,
                    "2 - Ingredientes por bioma", key);
                Migrate(Ingredients[biome], LegacyIngredients[biome]);
            }

            FoodOverrides = Bind(Recipes, "ForcedBiome", "",
                "Exceptions to the ingredient rule, as Prefab:Biome pairs separated by commas. Example: SerpentStew:Swamp,Sausages:BlackForest. " +
                "Valid biomes: Meadows, BlackForest, Swamp, Mountain, Plains, Mistlands, Ashlands, DeepNorth. [Synced with the server]", true,
                OldRecipes, "BiomaForzado");
            AllStations = Bind(Recipes, "AllStations", true,
                "Show the biome menu at every crafting station and when crafting by hand. When off, only at cooking stations. [Synced with the server]", true,
                OldRecipes, "TodasLasEstaciones");
            AutoDetectStations = Bind(Recipes, "DetectCookingStations", true,
                "With AllStations off, treat any station that has at least one food recipe as a cooking station. [Synced with the server]", true,
                OldRecipes, "DetectarEstaciones");
            ExtraStations = Bind(Recipes, "ExtraStations", "",
                "With AllStations off, more stations that get the biome menu, by internal name (for example $piece_meadcauldron), separated by commas. [Synced with the server]", true,
                OldRecipes, "EstacionesExtra");
            ExcludedStations = Bind(Recipes, "ExcludedStations", "",
                "Stations that never get the biome menu, by internal name (for example $piece_meadcauldron), separated by commas. [Synced with the server]", true,
                OldRecipes, "EstacionesExcluidas");

            Enabled = Bind(Interface, "Enabled", true, "Turns the whole mod on or off on this client.", false, OldInterface, "Activado");
            DefaultSort = Bind(Interface, "DefaultSort", SortStat.Health, "Stat that orders food inside each biome when the game starts.", false, OldInterface, "OrdenInicial");
            ShowStats = Bind(Interface, "ShowStats", true, "Show health, stamina, eitr and duration on a second line under each food recipe.", false, OldInterface, "MostrarEstadisticas");
            Columns = Bind(Interface, "Columns", 2, "Columns of the button grid (9 filters and the sort button). The recipe list is 187 px wide.", false, OldInterface, "Columnas");
            RowHeight = Bind(Interface, "RowHeight", 20f, "Height in pixels of each row of buttons.", false, OldInterface, "AltoFila");
            StatsFontSize = Bind(Interface, "StatsFontSize", 12f, "Font size of the stats line of each recipe.", false, OldInterface, "TamanoTextoEstadisticas");
            StatsLineHeight = Bind(Interface, "StatsLineHeight", 14f, "Pixels each food recipe grows to fit the stats line.", false, OldInterface, "AltoLineaEstadisticas");
            BuildFilter = Bind(Interface, "BuildStationFilter", true,
                "In the build menu, show a filter per station (workbench, forge, cauldron...) in the crafting category.", false, OldInterface, "FiltroEstacionesConstruccion");
            UpgradeLevels = Bind(Interface, "UpgradeLevels", true,
                "In the build menu, mark each station upgrade with the level it gives, following the game's own order.", false, OldInterface, "NivelDeMejoras");

            const string automatic = " Leave empty to follow the game's language.";
            FilterLabels = Bind(Interface, "FilterLabels", "",
                "Custom text for the 9 filter buttons, separated by commas, in this order: all, then the 8 biomes." + automatic, false);
            SortLabels = Bind(Interface, "SortLabels", "",
                "Custom text for the sort button, separated by commas: health, stamina, eitr." + automatic, false);
            BuildLabels = Bind(Interface, "BuildLabels", "",
                "Custom text for the build menu filter, separated by commas: all, other pieces, level abbreviation." + automatic, false);
            // The Spanish label lists of earlier versions were defaults, not choices: drop them so the language is followed.
            foreach (string key in new[] { "EtiquetasFiltro", "EtiquetasOrden", "EtiquetasConstruccion" })
            {
                Orphans()?.Remove(new ConfigDefinition(OldInterface, key));
            }

            DumpData = Bind("5 - Debug", "DumpData", false,
                "On world load, write BepInEx/config/BiomeMenus.dump.txt and BiomeMenus.research.txt with every recipe, its ingredients (prefab names) and the computed biome.", false,
                "5 - Depuracion", "VolcarDatos");

            file.Save();
            file.SaveOnConfigSet = true;
        }

        private const string Server = "1 - Server";
        private const string Materials = "2 - Materials by biome";
        private const string Recipes = "3 - Recipe settings";
        private const string Interface = "4 - Interface";
        private const string OldRecipes = "3 - Ajustes de recetas";
        private const string OldInterface = "4 - Interfaz";

        private ConfigEntry<T> Bind<T>(string section, string key, T value, string description, bool synced, string oldSection = null, string oldKey = null)
        {
            ConfigEntry<T> entry = file.Bind(section, key, value, description);
            if (oldSection != null)
            {
                Adopt(entry, oldSection, oldKey);
            }
            sync.AddConfigEntry(entry).SynchronizedConfig = synced;
            entry.SettingChanged += (_, __) => Changed?.Invoke();
            return entry;
        }

        // Entries BepInEx read from the file but nobody bound: where the Spanish keys of versions up to 1.1.1 end up.
        private Dictionary<ConfigDefinition, string> Orphans()
        {
            return AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")?.GetValue(file) as Dictionary<ConfigDefinition, string>;
        }

        private void Adopt(ConfigEntryBase entry, string oldSection, string oldKey)
        {
            Dictionary<ConfigDefinition, string> orphans = Orphans();
            var old = new ConfigDefinition(oldSection, oldKey);
            if (orphans != null && orphans.TryGetValue(old, out string value))
            {
                entry.SetSerializedValue(value);
                orphans.Remove(old);
            }
        }

        private static void Migrate(ConfigEntry<string> entry, string shippedBefore)
        {
            if (entry.Value == shippedBefore)
            {
                entry.Value = (string)entry.DefaultValue;
            }
        }

        public static IEnumerable<string> SplitList(string value)
        {
            foreach (string part in (value ?? "").Split(','))
            {
                string trimmed = part.Trim();
                if (trimmed.Length > 0)
                {
                    yield return trimmed;
                }
            }
        }
    }
}
