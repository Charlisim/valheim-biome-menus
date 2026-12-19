using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BiomeFoodMenu
{
    // What the crafting tab of a build tool contains, grouped by the station each piece belongs to.
    internal sealed class StationModel
    {
        public const string Other = "";

        // Keyed by prefab name: the HUD also asks about placed pieces and ghosts, which are clones of the prefabs.
        private static string Key(Piece piece)
        {
            return Utils.GetPrefabName(piece.gameObject);
        }

        // Stations that have at least one upgrade piece, in menu order. Only these get a filter button.
        public readonly List<string> Stations = new List<string>();
        private readonly Dictionary<string, string> group = new Dictionary<string, string>();
        private readonly Dictionary<string, KeyValuePair<string, int>> upgrade = new Dictionary<string, KeyValuePair<string, int>>();

        public StationModel(PieceTable table)
        {
            var stationOf = new Dictionary<string, string>();
            var upgrades = new Dictionary<string, int>();
            var order = new List<string>();
            foreach (GameObject prefab in table.m_pieces)
            {
                Piece piece = prefab ? prefab.GetComponent<Piece>() : null;
                if (!piece || piece.m_category != Piece.PieceCategory.Crafting)
                {
                    continue;
                }
                CraftingStation station = prefab.GetComponent<CraftingStation>();
                StationExtension extension = prefab.GetComponent<StationExtension>();
                if (station)
                {
                    stationOf[prefab.name] = station.m_name;
                    order.Add(station.m_name);
                }
                else if (extension && extension.m_craftingStation)
                {
                    string name = extension.m_craftingStation.m_name;
                    stationOf[prefab.name] = name;
                    // A station is level 1 on its own and every upgrade adds one, so the n-th upgrade in menu order gives level n + 1.
                    upgrades[name] = upgrades.TryGetValue(name, out int count) ? count + 1 : 1;
                    upgrade[prefab.name] = new KeyValuePair<string, int>(name, upgrades[name] + 1);
                }
            }
            Stations.AddRange(order.Where(upgrades.ContainsKey).Distinct());
            foreach (KeyValuePair<string, string> pair in stationOf)
            {
                group[pair.Key] = upgrades.ContainsKey(pair.Value) ? pair.Value : Other;
            }
        }

        public string GroupOf(Piece piece)
        {
            return group.TryGetValue(Key(piece), out string name) ? name : Other;
        }

        public bool TryGetUpgrade(Piece piece, out string station, out int level)
        {
            bool found = upgrade.TryGetValue(Key(piece), out KeyValuePair<string, int> pair);
            station = pair.Key;
            level = pair.Value;
            return found;
        }
    }

    internal static class BuildMenu
    {
        private const string LevelObjectName = "BiomeFoodMenu_level";

        private static readonly FieldInfo ByCategory = AccessTools.Field(typeof(PieceTable), "m_availablePiecesByCategory");
        private static readonly FieldInfo PlayerTable = AccessTools.Field(typeof(Player), "m_buildPieces");
        private static readonly MethodInfo RefreshPieces = AccessTools.Method(typeof(Player), "UpdateAvailablePiecesList");
        private static readonly FieldInfo PieceIcons = AccessTools.Field(typeof(Hud), "m_pieceIcons");
        private static readonly FieldInfo IconObject = AccessTools.Field(AccessTools.Inner(typeof(Hud), "PieceIconData"), "m_go");

        // null shows everything; otherwise a station name or StationModel.Other.
        public static string Filter { get; private set; }

        private static PieceTable modelTable;
        private static int modelPieces;
        private static StationModel model;

        private static GameObject bar;
        private static PieceTable barTable;
        private static readonly List<KeyValuePair<string, Image>> buttons = new List<KeyValuePair<string, Image>>();
        private static readonly Dictionary<GameObject, TMP_Text> levelTexts = new Dictionary<GameObject, TMP_Text>();

        public static StationModel ModelFor(PieceTable table)
        {
            if (table != modelTable || table.m_pieces.Count != modelPieces)
            {
                modelTable = table;
                modelPieces = table.m_pieces.Count;
                model = new StationModel(table);
            }
            return model;
        }

        public static void Reset()
        {
            if (bar)
            {
                Object.Destroy(bar);
            }
            bar = null;
            modelTable = null;
        }

        private static bool FilterEnabled()
        {
            return Plugin.Cfg.Enabled.Value && Plugin.Cfg.BuildFilter.Value;
        }

        private static string Label(int index, string fallback)
        {
            string[] labels = ModConfig.SplitList(Plugin.Cfg.BuildLabels.Value).ToArray();
            return index < labels.Length ? labels[index] : fallback;
        }

        public static void ApplyFilter(PieceTable table)
        {
            if (Filter == null || !FilterEnabled())
            {
                return;
            }
            StationModel stations = ModelFor(table);
            if (stations.Stations.Count == 0)
            {
                return;
            }
            var lists = (List<List<Piece>>)ByCategory.GetValue(table);
            lists[(int)Piece.PieceCategory.Crafting].RemoveAll(piece => stations.GroupOf(piece) != Filter);
        }

        public static GameObject EnsureBar(Hud hud, PieceTable table)
        {
            if (bar && barTable == table)
            {
                return bar;
            }
            Reset();
            barTable = table;
            buttons.Clear();
            StationModel stations = ModelFor(table);

            var window = (RectTransform)hud.m_pieceSelectionWindow.transform;
            bar = new GameObject("BiomeFoodMenu_stations", typeof(RectTransform));
            bar.layer = window.gameObject.layer;
            var rect = (RectTransform)bar.transform;
            rect.SetParent(window, false);
            // The 6 rows of 64 px icons leave a free strip at the bottom of the 416 px piece list.
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.offsetMin = new Vector2(17.3f, 18f);
            rect.offsetMax = new Vector2(-17.7f, 44f);

            TMP_Text template = hud.m_pieceCategoryTabs.Length > 0 ? hud.m_pieceCategoryTabs[0].GetComponentInChildren<TMP_Text>(true) : null;
            var entries = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>(null, Label(0, "Todo")) };
            entries.AddRange(stations.Stations.Select(name => new KeyValuePair<string, string>(name, Localization.instance.Localize(name))));
            entries.Add(new KeyValuePair<string, string>(StationModel.Other, Label(1, "Otros")));
            for (int i = 0; i < entries.Count; i++)
            {
                string key = entries[i].Key;
                Image background = Ui.MakeButton(rect, template, entries[i].Value, Color.white,
                    new Vector2(i / (float)entries.Count, 0f), new Vector2((i + 1f) / entries.Count, 1f), out _, () => SetFilter(key));
                buttons.Add(new KeyValuePair<string, Image>(key, background));
            }
            Paint();
            return bar;
        }

        private static void Paint()
        {
            foreach (KeyValuePair<string, Image> button in buttons)
            {
                button.Value.color = button.Key == Filter ? Ui.Selected : Ui.Idle;
            }
        }

        private static void SetFilter(string key)
        {
            Filter = key;
            Paint();
            Plugin.Guard("Build menu filter", () =>
            {
                Player player = Player.m_localPlayer;
                if (PlayerTable.GetValue(player) is PieceTable table && table)
                {
                    table.SetSelected(Vector2Int.zero);
                    RefreshPieces.Invoke(player, null);
                }
            });
        }

        private static void ShowLevels(Hud hud, List<Piece> pieces, StationModel stations)
        {
            var icons = (IList)PieceIcons.GetValue(hud);
            if (levelTexts.Count > 2 * icons.Count + 2)
            {
                levelTexts.Clear();
            }
            for (int i = 0; i < icons.Count; i++)
            {
                var icon = (GameObject)IconObject.GetValue(icons[i]);
                int level = 0;
                bool isUpgrade = Plugin.Cfg.UpgradeLevels.Value && stations != null && i < pieces.Count && stations.TryGetUpgrade(pieces[i], out _, out level);
                if (!levelTexts.TryGetValue(icon, out TMP_Text text) || !text)
                {
                    if (!isUpgrade)
                    {
                        continue;
                    }
                    text = levelTexts[icon] = MakeLevelText(hud, icon);
                }
                text.gameObject.SetActive(isUpgrade);
                if (isUpgrade)
                {
                    text.text = level.ToString();
                }
            }
        }

        // Sits right of the game's own upgrade arrow, which occupies the top-left 16 px of the icon.
        private static TMP_Text MakeLevelText(Hud hud, GameObject icon)
        {
            TMP_Text text = Ui.MakeText((RectTransform)icon.transform, hud.m_buildSelection, new Color(1f, 0.85f, 0.3f));
            text.gameObject.name = LevelObjectName;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.offsetMin = new Vector2(21f, -22f);
            rect.offsetMax = new Vector2(45f, -2f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.fontStyle = FontStyles.Bold;
            text.fontSize = 16f;
            return text;
        }

        [HarmonyPatch(typeof(PieceTable), nameof(PieceTable.UpdateAvailable))]
        [HarmonyPostfix]
        private static void AfterUpdateAvailable(PieceTable __instance)
        {
            Plugin.Guard("Build menu filter", () => ApplyFilter(__instance));
        }

        [HarmonyPatch(typeof(Hud), "UpdatePieceList")]
        [HarmonyPostfix]
        private static void AfterUpdatePieceList(Hud __instance, Player player, Piece.PieceCategory category)
        {
            Plugin.Guard("Build menu", () =>
            {
                var table = PlayerTable.GetValue(player) as PieceTable;
                StationModel stations = table ? ModelFor(table) : null;
                bool showBar = FilterEnabled() && stations != null && stations.Stations.Count > 0 && category == Piece.PieceCategory.Crafting;
                if (showBar)
                {
                    EnsureBar(__instance, table);
                }
                if (bar)
                {
                    bar.SetActive(showBar);
                }
                ShowLevels(__instance, player.GetBuildPieces(), Plugin.Cfg.Enabled.Value ? stations : null);
            });
        }

        [HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
        [HarmonyPostfix]
        private static void AfterSetupPieceInfo(Hud __instance, Piece piece)
        {
            if (!piece || !Plugin.Cfg.Enabled.Value || !Plugin.Cfg.UpgradeLevels.Value)
            {
                return;
            }
            Plugin.Guard("Upgrade level", () =>
            {
                Player player = Player.m_localPlayer;
                var table = player ? PlayerTable.GetValue(player) as PieceTable : null;
                if (table && ModelFor(table).TryGetUpgrade(piece, out string station, out int level))
                {
                    __instance.m_buildSelection.text += " (" + UpgradeLabel(station, level) + ")";
                }
            });
        }

        public static string UpgradeLabel(string station, int level)
        {
            return $"{Localization.instance.Localize(station)} {Label(2, "nv.")} {level}";
        }
    }
}
