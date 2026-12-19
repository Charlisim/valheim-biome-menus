using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

[assembly: AssemblyTitle(BiomeFoodMenu.Plugin.ModName)]
[assembly: AssemblyVersion(BiomeFoodMenu.Plugin.ModVersion)]

namespace BiomeFoodMenu
{
    [BepInPlugin(ModGuid, ModName, ModVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string ModGuid = "com.foodmod.biomefoodmenu";
        public const string ModName = "BiomeFoodMenu";
        public const string ModVersion = "1.1.0";

        internal static ManualLogSource Log;
        internal static ModConfig Cfg;

        private void Awake()
        {
            Log = Logger;
            Cfg = new ModConfig(Config);
            Cfg.Changed += () =>
            {
                FoodCatalog.Invalidate();
                FilterBar.Reset();
                BuildMenu.Reset();
            };

            // Only our own patch classes: the merged ServerSync types patch themselves.
            var harmony = new Harmony(ModGuid);
            harmony.PatchAll(typeof(RecipeListPatch));
            harmony.PatchAll(typeof(BuildMenu));
            harmony.PatchAll(typeof(DumpPatch));
            Log.LogInfo($"{ModName} {ModVersion} loaded (optional mod, UI only).");
        }

        internal static void Guard(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.LogError($"{what} failed, vanilla menu left untouched: {e}");
            }
        }
    }
}
