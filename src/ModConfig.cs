using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ServerSync;

namespace BiomeFoodMenu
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

            sync.AddLockingConfigEntry(file.Bind("1 - Servidor", "BloquearConfiguracion", true,
                "Si está activo, la tabla de biomas del servidor manda sobre la de los clientes con el mod y solo los administradores pueden cambiarla."));

            foreach (Biome biome in RealBiomes)
            {
                Ingredients[biome] = Bind("2 - Ingredientes por bioma", $"{(int)biome + 1} {biome}", DefaultIngredients[biome],
                    "Nombres de prefab de los ingredientes y materiales de este bioma, separados por comas. " +
                    "El bioma de una receta es el de su ingrediente más avanzado. [Sincronizado con el servidor]", true);
                Migrate(Ingredients[biome], LegacyIngredients[biome]);
            }

            FoodOverrides = Bind("3 - Ajustes de recetas", "BiomaForzado", "",
                "Excepciones a la regla de ingredientes, como Prefab:Bioma separados por comas. Ejemplo: SerpentStew:Swamp,Sausages:BlackForest. " +
                "Biomas válidos: Meadows, BlackForest, Swamp, Mountain, Plains, Mistlands, Ashlands, DeepNorth. [Sincronizado con el servidor]", true);
            AllStations = Bind("3 - Ajustes de recetas", "TodasLasEstaciones", true,
                "Activar el menú por biomas en todas las estaciones de crafteo y en el crafteo a mano. Si se desactiva, solo en las estaciones de cocina. [Sincronizado con el servidor]", true);
            AutoDetectStations = Bind("3 - Ajustes de recetas", "DetectarEstaciones", true,
                "Con TodasLasEstaciones desactivado, tratar como estación de cocina cualquier estación que tenga al menos una receta de comida. [Sincronizado con el servidor]", true);
            ExtraStations = Bind("3 - Ajustes de recetas", "EstacionesExtra", "",
                "Estaciones adicionales donde activar el menú por biomas, por nombre interno (por ejemplo $piece_meadcauldron), separadas por comas. [Sincronizado con el servidor]", true);

            ExcludedStations = Bind("3 - Ajustes de recetas", "EstacionesExcluidas", "",
                "Estaciones donde no activar el menú por biomas aunque tengan recetas de comida, por nombre interno (por ejemplo $piece_meadcauldron), separadas por comas. [Sincronizado con el servidor]", true);

            Enabled = Bind("4 - Interfaz", "Activado", true, "Activa o desactiva el menú por biomas en este cliente.", false);
            DefaultSort = Bind("4 - Interfaz", "OrdenInicial", SortStat.Health, "Estadística por la que se ordena dentro de cada bioma al abrir el juego.", false);
            ShowStats = Bind("4 - Interfaz", "MostrarEstadisticas", true, "Muestra vida, aguante, eitr y duración en una segunda línea bajo cada receta de comida.", false);
            FilterLabels = Bind("4 - Interfaz", "EtiquetasFiltro", "Todo,Pradera,Bosque Negro,Pantano,Montaña,Llanuras,Brumosas,Cenizas,Norte Profundo",
                "Texto de los 9 botones de filtro, en este orden: todo y los 8 biomas.", false);
            Migrate(FilterLabels, "Todo,Pradera,Selva Negra,Pantano,Montaña,Llanuras,Brumosas,Cenizas,Norte Profundo");
            SortLabels = Bind("4 - Interfaz", "EtiquetasOrden", "Orden: Vida,Orden: Aguante,Orden: Eitr",
                "Texto del botón de orden para vida, aguante y eitr.", false);
            Columns = Bind("4 - Interfaz", "Columnas", 2, "Columnas de la rejilla de botones (9 filtros y el botón de orden). La lista de recetas mide 187 px de ancho.", false);
            RowHeight = Bind("4 - Interfaz", "AltoFila", 20f, "Alto en píxeles de cada fila de botones.", false);
            StatsFontSize = Bind("4 - Interfaz", "TamanoTextoEstadisticas", 12f, "Tamaño del texto de estadísticas de cada receta.", false);
            StatsLineHeight = Bind("4 - Interfaz", "AltoLineaEstadisticas", 14f, "Píxeles que crece cada receta de comida para alojar la línea de estadísticas.", false);

            BuildFilter = Bind("4 - Interfaz", "FiltroEstacionesConstruccion", true,
                "En el menú de construcción, pestaña de fabricación, muestra un filtro por estación (banco de trabajo, forja, caldero...).", false);
            UpgradeLevels = Bind("4 - Interfaz", "NivelDeMejoras", true,
                "En el menú de construcción, marca cada mejora de estación con el nivel que da según el orden del juego.", false);
            BuildLabels = Bind("4 - Interfaz", "EtiquetasConstruccion", "Todo,Otros,nv.",
                "Textos del filtro de construcción: todo, resto de piezas y abreviatura de nivel.", false);

            DumpData = Bind("5 - Depuracion", "VolcarDatos", false,
                "Al cargar un mundo escribe BepInEx/config/BiomeFoodMenu.dump.txt con todas las recetas, sus ingredientes (nombres de prefab) y el bioma calculado.", false);

            file.Save();
            file.SaveOnConfigSet = true;
        }

        private ConfigEntry<T> Bind<T>(string section, string key, T value, string description, bool synced)
        {
            ConfigEntry<T> entry = file.Bind(section, key, value, description);
            sync.AddConfigEntry(entry).SynchronizedConfig = synced;
            entry.SettingChanged += (_, __) => Changed?.Invoke();
            return entry;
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
