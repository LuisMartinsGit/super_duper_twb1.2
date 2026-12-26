// ActionsPanelPrefabBinder.ReligionPanel.cs
// THE WORKER'S SECOND BUILD PANEL (developer, 2026-11-18: "draw another panel
// to the side. the worker now has two build panels, one for normal buildings
// and one for religion buildings"; docs/Design/Overview.md § The actions
// panel): tray B of the dock while Workers are selected, 3 columns x 4 rows of
// the palette's own cells:
//
//   Age 0      row 0: the three age-up landmarks, each in its culture's
//              column (Vault - Alanthor, Keep - Feraldis, Crossing - Runai),
//              greyed where the edition does not ship it; row 1, centre:
//              the Temple of Ridan. No column frames.
//   Age 1      one column per culture's sect cluster - Alanthor, Feraldis,
//              Runai - each framed in its culture's colours
//              (ActionsPanelPrefabBinder.asset), one row per sect in
//              SectConfig.AllSectIds order. A sect building the faction
//              cannot build yet is shown locked with its reason; a sect with
//              no building yet, or one the edition strips, is a greyed
//              placeholder - the 3 x 4 always reads whole. UNTIL religion
//              is unlocked (a standing Temple, or a sect adopted - the
//              Religion menu's rule) the panel shows ONLY the Temple, in the
//              Age 0 Temple cell (developer, 2026-11-18: "panel 2 shows only
//              a temple until it is built and religion is unlocked").
//
// The cells are a slot array of their own: nothing in the building / unit /
// Vault / Market paths ever touches them. They carry no hotkeys (the palette
// has none either).

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Skin;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        /// <summary>The religion panel's grid: 3 columns (one per culture)
        /// x 4 rows (one per sect of a cluster).</summary>
        private const int ReligionCols = 3;
        private const int ReligionRows = 4;
        private const int ReligionCells = ReligionCols * ReligionRows;

        private const string TempleId = "TempleOfRidan";

        /// <summary>The column of each cluster, left to right (developer,
        /// 2026-11-18): Alanthor, Feraldis, Runai.</summary>
        private static readonly SectCluster[] ReligionColumnClusters =
            { SectCluster.Alanthor, SectCluster.Feraldis, SectCluster.Runaii };

        /// <summary>Age 0: each landmark sits in its culture's column of row 0.</summary>
        private static readonly string[] LandmarkColumn =
            { "VaultOfAlmierra", "FiendstoneKeep", "ThessarasCrossing" };

        private ActionsPanelPrefabBinderConfig _cfg;
        private ActionsPanelPrefabBinderConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<ActionsPanelPrefabBinderConfig>());

        private RectTransform _sectsRoot;
        private Slot[] _religionSlots;
        private readonly Image[] _columnEdges = new Image[ReligionCols];
        private readonly Image[] _columnFills = new Image[ReligionCols];

        /// <summary>An id the second panel draws, never the palette.</summary>
        private static bool IsReligionPanelBuilding(string id) => ReligionBuildings.Contains(id);

        private void BuildReligionPanel()
        {
            _sectsRoot = Kit.Fill(_trayB, "Sects");
            const float x0 = MatchDock.BX + 33f, pitch = 52f;
            for (int c = 0; c < ReligionCols; c++)
            {
                // The column of a culture: its ground, and a line of its colour.
                float x = x0 + c * pitch - 25.5f, y = MatchDock.AY + 5f, h = MatchDock.AH - 10f;
                _columnEdges[c] = Kit.Flat(_sectsRoot, "ColumnEdge" + c, Color.clear);
                Kit.Place(_columnEdges[c].rectTransform, x, y, 51f, h);
                _columnFills[c] = Kit.Flat(_sectsRoot, "ColumnFill" + c, Color.clear);
                float e = Cfg.sectColumnEdgeWidth / Kit.U;
                Kit.Place(_columnFills[c].rectTransform, x + e, y + e, 51f - 2f * e, h - 2f * e);
            }
            _religionSlots = new Slot[ReligionCells];
            for (int i = 0; i < ReligionCells; i++)
                _religionSlots[i] = MakeCell(_sectsRoot, "Sect" + i, x0 + (i % ReligionCols) * pitch,
                    GridY - (i / ReligionCols) * CellPitch, CellScale * 0.96f, mark: true);
        }

        /// <summary>What the tray is called depends on what is in it.</summary>
        private string SectsCaption => _landmarks ? Loc.T("Landmarks") : Loc.T("Sect buildings");
        private bool _landmarks;


        private void SetColumnFrames(bool on)
        {
            for (int c = 0; c < ReligionCols; c++)
            {
                Color edge = Color.clear, fill = Color.clear;
                if (on)
                    switch (ReligionColumnClusters[c])
                    {
                        case SectCluster.Alanthor: edge = Cfg.alanthorColumnEdge; fill = Cfg.alanthorColumnFill; break;
                        case SectCluster.Feraldis: edge = Cfg.feraldisColumnEdge; fill = Cfg.feraldisColumnFill; break;
                        default: edge = Cfg.runaiColumnEdge; fill = Cfg.runaiColumnFill; break;
                    }
                // Quietly: the tray is the look's, the column says whose sects these are.
                edge.a *= 0.55f;
                fill.a *= 0.85f;
                _columnEdges[c].color = Kit.Seen(edge);
                _columnFills[c].color = Kit.Seen(fill);
            }
        }

        /// <summary>Fills the second panel from the builder's religion
        /// buildings. Every one of the twelve cells is held (blank, filled or
        /// a placeholder), so the grid never reflows. Returns the cells filled.</summary>
        private int RenderReligionPanel(EntityManager em, List<ActionButton> religion, bool aged, bool placing)
        {
            if (_religionSlots == null || _religionSlots.Length < ReligionCells) return 0;
            _landmarks = !aged || !ReligionUnlocked(em, OwnFaction(em));
            for (int i = 0; i < _religionSlots.Length; i++) BlankSlot(_religionSlots[i]);

            var byId = new Dictionary<string, ActionButton>(religion.Count);
            foreach (var b in religion) byId[b.Id] = b;

            int used = 0;
            if (aged && !ReligionUnlocked(em, OwnFaction(em)))
            {
                SetColumnFrames(false);
                if (byId.TryGetValue(TempleId, out var t1))
                { FillBuildCell(_religionSlots[ReligionCols + 1], t1, placing, em); used++; }
                return used;
            }
            if (!aged)
            {
                SetColumnFrames(false);
                for (int c = 0; c < LandmarkColumn.Length && c < ReligionCols; c++)
                    if (byId.TryGetValue(LandmarkColumn[c], out var lm))
                    { FillBuildCell(_religionSlots[c], lm, placing, em); used++; }
                // The Temple: row 1, the middle column.
                if (byId.TryGetValue(TempleId, out var temple))
                { FillBuildCell(_religionSlots[ReligionCols + 1], temple, placing, em); used++; }
                return used;
            }

            SetColumnFrames(true);
            for (int c = 0; c < ReligionCols; c++)
            {
                var cluster = ReligionColumnClusters[c];
                int row = 0;
                for (int s = 0; s < SectConfig.AllSectIds.Length && row < ReligionRows; s++)
                {
                    string sectId = SectConfig.AllSectIds[s];
                    if (SectConfig.ClusterOf(sectId) != cluster) continue;
                    var slot = _religionSlots[row * ReligionCols + c];
                    row++;
                    string buildingId = SectConfig.BuildingIdFor(sectId);
                    if (buildingId != null && byId.TryGetValue(buildingId, out var sb))
                    {
                        FillBuildCell(slot, sb, placing, em);
                        used++;
                        continue;
                    }
                    FillSlot(slot, SectPlaceholder(sectId, buildingId), Category.Religion, null, null, em);
                }
            }
            return used;
        }

        /// <summary>Religion is unlocked once a Temple stands or a sect is
        /// adopted — the Religion menu's own rule (Religion_Menu.md).</summary>
        private static bool ReligionUnlocked(EntityManager em, Faction faction)
        {
            if (SectQuery.HasStandingTemple(em, faction)) return true;
            return SectQuery.TryGetAdoptionState(em, faction, out var st) && st.AdoptedCount() > 0;
        }

        /// <summary>A greyed cell for a sect whose building the faction is
        /// not offered: the edition strips its cluster, or the sect has no
        /// building yet.</summary>
        private static ActionButton SectPlaceholder(string sectId, string buildingId)
        {
            string name = string.Format(Loc.T("Sect of {0}"), SectInfo.ShortName(sectId));
            string reason = !SectConfig.IsInEdition(sectId)
                ? Loc.T("Unavailable in this edition.")
                : buildingId == null
                    ? Loc.T("This sect has no building yet.")
                    : Loc.T("Not available.");
            return new ActionButton
            {
                Id = "SectPlaceholder_" + sectId,
                Label = name,
                Tooltip = "<b>" + name + "</b>\n<color=#C08040>" + reason + "</color>",
                Enabled = false,
                CanAfford = false,
                ShownWhenLocked = true,
            };
        }
    }
}
