using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BiomeMenus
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
                if (!piece)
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

    // The build menu is BuildUi: tabs on top, a tag list on the left and the piece grid on the right.
    // The station bar appears above the grid while the crafting tag of the first tab is selected.
    internal static class BuildMenu
    {
        private const float BarHeight = 30f;

        private static readonly FieldInfo PieceLists = AccessTools.Field(typeof(BuildUi), "m_pieceLists");
        private static readonly FieldInfo CurrentList = AccessTools.Field(typeof(BuildUi), "m_currentPieceList");
        private static readonly FieldInfo CurrentTag = AccessTools.Field(typeof(BuildUi), "m_currentTagId");
        private static readonly FieldInfo CurrentTool = AccessTools.Field(typeof(BuildUi), "m_currentBuildTool");
        private static readonly FieldInfo PieceView = AccessTools.Field(typeof(BuildUi), "m_pieceView");
        private static readonly FieldInfo ShowAllButton = AccessTools.Field(typeof(BuildUi), "m_showAllTagsButton");
        private static readonly MethodInfo UpdatePieceButtons = AccessTools.Method(typeof(BuildUi), "UpdatePieceButtons");
        private static readonly FieldInfo UpgradeArrow = AccessTools.Field(typeof(BuildUiPieceButton), "m_upgradeArrow");

        // null shows everything; otherwise a station name or StationModel.Other.
        public static string Filter { get; internal set; }

        private static PieceTable modelTable;
        private static int modelPieces;
        private static StationModel model;

        private static GameObject bar;
        private static BuildUi barUi;
        private static PieceTable barTable;
        private static RectTransform pieceView;
        private static float pieceViewTop;
        private static readonly List<KeyValuePair<string, Image>> buttons = new List<KeyValuePair<string, Image>>();
        private static readonly List<KeyValuePair<TMP_Text, string>> labels = new List<KeyValuePair<TMP_Text, string>>();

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
            SetBarVisible(false);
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
            string[] configured = ModConfig.SplitList(Plugin.Cfg.BuildLabels.Value).ToArray();
            return index < configured.Length ? configured[index] : fallback;
        }

        private static bool IsCraftingTag(ByUsagePieceList list, int tagId)
        {
            return tagId >= 0 && list.GetTagById(tagId) == Piece.UsageTagFlags.Crafting;
        }

        public static GameObject EnsureBar(BuildUi ui, PieceTable table)
        {
            if (bar && barUi == ui && barTable == table)
            {
                return bar;
            }
            Reset();
            barUi = ui;
            barTable = table;
            buttons.Clear();
            labels.Clear();
            StationModel stations = ModelFor(table);

            pieceView = (RectTransform)PieceView.GetValue(ui);
            pieceViewTop = pieceView.offsetMax.y;
            bar = new GameObject("BiomeMenus_stations", typeof(RectTransform));
            bar.layer = pieceView.gameObject.layer;
            bar.transform.SetParent(pieceView.parent, false);

            var tagButton = ShowAllButton.GetValue(ui) as Component;
            TMP_Text template = tagButton ? tagButton.GetComponentInChildren<TMP_Text>(true) : null;
            var entries = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>(null, Label(0, "Todo")) };
            entries.AddRange(stations.Stations.Select(name => new KeyValuePair<string, string>(name, Localization.instance.Localize(name))));
            entries.Add(new KeyValuePair<string, string>(StationModel.Other, Label(1, "Otros")));
            for (int i = 0; i < entries.Count; i++)
            {
                string key = entries[i].Key;
                Image background = Ui.MakeButton((RectTransform)bar.transform, template, entries[i].Value, Color.white,
                    new Vector2(i / (float)entries.Count, 0f), new Vector2((i + 1f) / entries.Count, 1f), out TMP_Text text, () => SetFilter(key));
                buttons.Add(new KeyValuePair<string, Image>(key, background));
                labels.Add(new KeyValuePair<TMP_Text, string>(text, entries[i].Value));
            }
            bar.SetActive(false);
            Paint();
            return bar;
        }

        // The bar takes its strip from the top of the piece view, whose left edge the game moves when the tag list hides.
        public static void SetBarVisible(bool visible)
        {
            if (!bar || !pieceView)
            {
                return;
            }
            bar.SetActive(visible);
            pieceView.offsetMax = new Vector2(pieceView.offsetMax.x, visible ? pieceViewTop - BarHeight : pieceViewTop);
            Layout();
            if (visible)
            {
                // Labels are fitted to the button width, which is only final once the bar is placed and active.
                foreach (KeyValuePair<TMP_Text, string> label in labels)
                {
                    Ui.SetLabel(label.Key, label.Value);
                }
            }
        }

        private static void Layout()
        {
            var rect = (RectTransform)bar.transform;
            rect.anchorMin = new Vector2(pieceView.anchorMin.x, pieceView.anchorMax.y);
            rect.anchorMax = pieceView.anchorMax;
            rect.offsetMin = new Vector2(pieceView.offsetMin.x, pieceViewTop - BarHeight);
            rect.offsetMax = new Vector2(pieceView.offsetMax.x, pieceViewTop);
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
            Plugin.Guard("Build menu filter", () => UpdatePieceButtons.Invoke(barUi, null));
        }

        [HarmonyPatch(typeof(ByUsagePieceList), nameof(ByUsagePieceList.GetAvailablePiecesWithTag))]
        [HarmonyPostfix]
        private static void AfterGetPieces(ByUsagePieceList __instance, int tagId, PieceTable pieceTable, IList<Piece> resultOut)
        {
            if (Filter == null || !FilterEnabled() || !IsCraftingTag(__instance, tagId))
            {
                return;
            }
            Plugin.Guard("Build menu filter", () =>
            {
                StationModel stations = ModelFor(pieceTable);
                if (stations.Stations.Count == 0)
                {
                    return;
                }
                for (int i = resultOut.Count - 1; i >= 0; i--)
                {
                    Piece piece = resultOut[i];
                    if (!piece.m_repairPiece && !piece.m_removePiece && stations.GroupOf(piece) != Filter)
                    {
                        resultOut.RemoveAt(i);
                    }
                }
            });
        }

        [HarmonyPatch(typeof(BuildUi), "UpdatePieceButtons")]
        [HarmonyPostfix]
        private static void AfterUpdatePieceButtons(BuildUi __instance)
        {
            Plugin.Guard("Build menu", () =>
            {
                var table = CurrentTool.GetValue(__instance) as PieceTable;
                var lists = (IList)PieceLists.GetValue(__instance);
                bool show = FilterEnabled() && table
                    && lists[(int)CurrentList.GetValue(__instance)] is ByUsagePieceList list
                    && IsCraftingTag(list, (int)CurrentTag.GetValue(__instance))
                    && ModelFor(table).Stations.Count > 0;
                if (show)
                {
                    EnsureBar(__instance, table);
                }
                SetBarVisible(show);
            });
        }

        [HarmonyPatch(typeof(BuildUiPieceButton), nameof(BuildUiPieceButton.Setup))]
        [HarmonyPostfix]
        private static void AfterButtonSetup(BuildUiPieceButton __instance, Piece pieceInfo)
        {
            Plugin.Guard("Upgrade level", () => ShowLevel(__instance, pieceInfo));
        }

        // The number is a child of the game's upgrade arrow, so it shows and hides with it.
        private static void ShowLevel(BuildUiPieceButton button, Piece piece)
        {
            var arrow = UpgradeArrow.GetValue(button) as Image;
            Player player = Player.m_localPlayer;
            PieceTable table = player ? player.GetBuildTool() : null;
            if (!arrow || !table)
            {
                return;
            }
            Transform existing = arrow.transform.Find(LevelObjectName);
            int level = 0;
            bool show = Plugin.Cfg.Enabled.Value && Plugin.Cfg.UpgradeLevels.Value && ModelFor(table).TryGetUpgrade(piece, out _, out level);
            if (!existing && !show)
            {
                return;
            }
            TMP_Text text = existing ? existing.GetComponent<TMP_Text>() : MakeLevelText(arrow.rectTransform);
            text.gameObject.SetActive(show);
            text.text = level.ToString();
        }

        private const string LevelObjectName = "BiomeMenus_level";

        public static TMP_Text MakeLevelText(RectTransform arrow)
        {
            TMP_Text template = Hud.instance ? Hud.instance.m_buildSelection : null;
            TMP_Text text = Ui.MakeText(arrow, template, new Color(1f, 0.85f, 0.3f));
            text.gameObject.name = LevelObjectName;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = new Vector2(1f, -3f);
            rect.offsetMax = new Vector2(31f, 3f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true;
            text.fontSizeMin = 8f;
            text.fontSizeMax = 30f;
            return text;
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
                PieceTable table = player ? player.GetBuildTool() : null;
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
