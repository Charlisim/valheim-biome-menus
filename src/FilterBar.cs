using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BiomeFoodMenu
{
    // A strip of filter buttons that takes its room from the top of the recipe list frame,
    // so it cannot overlap anything else in the crafting panel.
    internal static class FilterBar
    {
        private static readonly MethodInfo UpdateCraftingPanel = AccessTools.Method(typeof(InventoryGui), "UpdateCraftingPanel");

        private static readonly Color[] BiomeColors =
        {
            new Color32(0x9c, 0xb4, 0x6b, 0xff), new Color32(0x5f, 0x94, 0x74, 0xff), new Color32(0x8f, 0x8a, 0x52, 0xff),
            new Color32(0xb7, 0xc5, 0xcf, 0xff), new Color32(0xd2, 0xb0, 0x5c, 0xff), new Color32(0x9d, 0x8f, 0xbb, 0xff),
            new Color32(0xc4, 0x60, 0x4a, 0xff), new Color32(0x7c, 0xc4, 0xd9, 0xff),
        };

        public static Biome? Filter { get; private set; }
        public static SortStat Sort { get; internal set; }

        private static bool sortInitialized;
        private static GameObject bar;
        private static RectTransform frame;
        private static Vector2 frameOffsetMax;
        private static bool shown;
        private static readonly List<KeyValuePair<Biome?, Image>> filterButtons = new List<KeyValuePair<Biome?, Image>>();
        private static TMP_Text sortLabel;

        public static void SetVisible(InventoryGui gui, bool visible, bool sortable)
        {
            if (!sortInitialized)
            {
                Sort = Plugin.Cfg.DefaultSort.Value;
                sortInitialized = true;
            }
            if (visible && !bar)
            {
                Build(gui);
            }
            if (!bar)
            {
                return;
            }
            // Only food has stats to sort by.
            sortLabel.transform.parent.gameObject.SetActive(sortable);
            if (visible == shown)
            {
                return;
            }
            shown = visible;
            bar.SetActive(visible);
            frame.offsetMax = visible ? frameOffsetMax - new Vector2(0f, BarHeight()) : frameOffsetMax;
        }

        public static void Reset()
        {
            if (bar)
            {
                frame.offsetMax = frameOffsetMax;
                Object.Destroy(bar);
            }
            bar = null;
            shown = false;
        }

        private static int Columns()
        {
            return Mathf.Clamp(Plugin.Cfg.Columns.Value, 1, 9);
        }

        // "All", one cell per biome, and the sort button in the cell after them.
        private static readonly int Cells = ModConfig.RealBiomes.Length + 2;

        private static int Rows()
        {
            return Mathf.CeilToInt(Cells / (float)Columns());
        }

        private static float BarHeight()
        {
            return Rows() * Mathf.Max(12f, Plugin.Cfg.RowHeight.Value);
        }

        private static void Build(InventoryGui gui)
        {
            frame = gui.m_recipeEnsureVisible
                ? (RectTransform)gui.m_recipeEnsureVisible.transform
                : (RectTransform)gui.m_recipeListRoot.parent;
            frameOffsetMax = frame.offsetMax;
            shown = false;
            filterButtons.Clear();

            bar = new GameObject("BiomeFoodMenu_bar", typeof(RectTransform));
            bar.layer = frame.gameObject.layer;
            var rect = (RectTransform)bar.transform;
            rect.SetParent(frame.parent, false);
            rect.SetSiblingIndex(frame.GetSiblingIndex() + 1);
            rect.anchorMin = new Vector2(frame.anchorMin.x, frame.anchorMax.y);
            rect.anchorMax = frame.anchorMax;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(frame.offsetMin.x, frameOffsetMax.y - BarHeight());
            rect.offsetMax = frameOffsetMax;

            TMP_Text template = gui.m_craftingStationName;
            string[] labels = ModConfig.SplitList(Plugin.Cfg.FilterLabels.Value).ToArray();
            int columns = Columns();
            int rows = Rows();

            for (int i = 0; i <= ModConfig.RealBiomes.Length; i++)
            {
                Biome? biome = i == 0 ? (Biome?)null : ModConfig.RealBiomes[i - 1];
                string label = i < labels.Length ? labels[i] : (biome?.ToString() ?? "All");
                Color color = biome.HasValue ? BiomeColors[(int)biome.Value] : Color.white;
                int column = i % columns;
                int row = i / columns;
                Image background = Ui.MakeButton(rect, template, label, color,
                    new Vector2(column / (float)columns, 1f - (row + 1f) / rows),
                    new Vector2((column + 1f) / columns, 1f - row / (float)rows),
                    out _,
                    () =>
                    {
                        Filter = biome;
                        Refresh(gui);
                    });
                filterButtons.Add(new KeyValuePair<Biome?, Image>(biome, background));
            }

            int sortCell = Cells - 1;
            Ui.MakeButton(rect, template, "", Color.white,
                new Vector2(sortCell % columns / (float)columns, 1f - (sortCell / columns + 1f) / rows),
                new Vector2(1f, 1f - sortCell / columns / (float)rows), out sortLabel, () =>
            {
                Sort = (SortStat)(((int)Sort + 1) % 3);
                Refresh(gui);
            });
            bar.SetActive(false);
            Paint();
        }

        private static void Refresh(InventoryGui gui)
        {
            Paint();
            Plugin.Guard("Recipe list refresh", () => UpdateCraftingPanel.Invoke(gui, new object[] { false }));
        }

        private static void Paint()
        {
            foreach (KeyValuePair<Biome?, Image> button in filterButtons)
            {
                button.Value.color = button.Key == Filter ? Ui.Selected : Ui.Idle;
            }
            string[] labels = ModConfig.SplitList(Plugin.Cfg.SortLabels.Value).ToArray();
            Ui.SetLabel(sortLabel, (int)Sort < labels.Length ? labels[(int)Sort] : Sort.ToString());
        }
    }
}
