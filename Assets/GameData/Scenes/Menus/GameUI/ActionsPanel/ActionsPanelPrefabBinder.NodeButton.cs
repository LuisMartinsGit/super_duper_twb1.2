// ActionsPanelPrefabBinder.NodeButton.cs
// EXTRACTORS ARE BUILT FROM THE NODE (2026-11-13, docs/Design/Regions.md §4):
// with a Worker selected, pointing at a free resource node raises ONE button
// over it — the Gatherer's Hut line on a supply spot, the Mine on an iron
// deposit, the Veilstone Mine (Runai Sanctuary) on a veilstone outcropping.
// Clicking it places that building on the node and sends the selected Workers
// (WorkerCommandPanel.PlaceNow — the same checks and orders a ghost click
// runs). These buildings are not in the build palette. The same button rebuilds
// a fallen keystone — Fortress, Temple, landmark or sect building — over its
// rubble, for a share of its price (decision 69); the Fortress is never in the
// palette, nor any keystone whose rubble lies.
//
// It is a cell like the dock's own - the same tint, icon, tooltip and afford /
// locked states (FillSlot) - but HEXAGONAL (developer, 2026-11-13), so nobody
// takes it for one of the panel's. It hangs off the HUD canvas rather than the
// panel, as the first sibling, so every HUD panel draws over it.

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;
using TheWaningBorder.World.Regions;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        /// <summary>Width of the node button, in screen points.</summary>
        private const float NodeButtonSize = 76f;
        /// <summary>Metres above the node's base the button is centred on —
        /// under the node's reserve bar (NodeReserveBars.Lift).</summary>
        private const float NodeButtonLift = 1f;

        private Slot _nodeSlot;
        private RectTransform _nodeRect;
        private RectTransform _nodeCanvasRect;
        private Canvas _nodeRootCanvas;
        private Camera _nodeWorldCam;

        /// <summary>The builder's actions as of the last refresh; null in
        /// every other mode, which is what hides the node button.</summary>
        private List<ActionButton> _builderActions;

        // The node the button stands on, and the building it would raise.
        private bool _nodeHas;
        private string _nodeId;
        private float3 _nodePos;
        /// <summary>Re-evaluate and repaint: set by a target change and by
        /// the panel's own refresh tick (prices, bank, territory move).</summary>
        private bool _nodeDirty;
        private bool _nodeUsable;
        /// <summary>The node just ordered: no button there until the pointer
        /// leaves it (its plan does not make the node "taken").</summary>
        private bool _nodeDone;
        private float3 _nodeDonePos;

        /// <summary>Editor probes only: a ground point treated as the one
        /// under the pointer, so a capture can show the button without a
        /// mouse. Null in play.</summary>
        public static float3? HoverOverride;

        /// <summary>A pristine, inactive copy of an authored action button,
        /// made in Awake: the node button's fallback art.</summary>
        private Transform _nodeFallback;

        /// <summary>Side of the hexagonal button's own rect when the prefab
        /// does not say (Synty Button_FantasyMenus_Radial_Item_04).</summary>
        private const float HexNativeSize = 380f;
        /// <summary>Side of the building picture inside the hexagon, in the
        /// button's own (unscaled) units.</summary>
        private const float HexIconSize = 250f;

        /// <summary>A cell of the look, on the canvas itself and not in the dock: it
        /// stands over the node on the ground, under every panel.</summary>
        private void BuildNodeButton()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            _nodeRootCanvas = canvas.rootCanvas;
            _nodeCanvasRect = canvas.transform as RectTransform;
            _nodeRect = Kit.Rect(canvas.transform, "NodeBuildButton");
            // First sibling: under every panel.
            _nodeRect.SetAsFirstSibling();
            _nodeRect.anchorMin = _nodeRect.anchorMax = new Vector2(0.5f, 0.5f);
            _nodeRect.pivot = new Vector2(0.5f, 0.5f);
            _nodeRect.sizeDelta = new Vector2(NodeButtonSize, NodeButtonSize) * Kit.U;
            _nodeSlot = MakeCell(_nodeRect, "Button", NodeButtonSize * 0.5f, NodeButtonSize * 0.5f, 1f, mark: false, kind: "hex");
            ClearSlot(_nodeSlot);
            _nodeRect.gameObject.SetActive(false);
        }


        private void DestroyNodeButton()
        {
            if (_nodeRect != null) Destroy(_nodeRect.gameObject);
            _nodeSlot = null;
            _nodeRect = null;
        }

        private void HideNodeButton()
        {
            _nodeHas = false;
            if (_nodeSlot != null && _nodeSlot.Root.activeSelf) ClearSlot(_nodeSlot);
            if (_nodeRect != null && _nodeRect.gameObject.activeSelf) _nodeRect.gameObject.SetActive(false);
        }

        private Camera NodeUiCamera =>
            _nodeRootCanvas == null || _nodeRootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : _nodeRootCanvas.worldCamera;

        /// <summary>Every frame: which node is pointed at, and the button on it.</summary>
        private void UpdateNodeButton()
        {
            if (_nodeSlot == null || _nodeRect == null) return;

            var em = EM(out bool ok);
            if (!ok || _builderActions == null || GameSettings.IsSpectating
                || PresentationState.PlacingBuilding
                || TheWaningBorder.UI.World.AimingInput.HoldsPointer
                || SandboxPanel.IsPlacing)
            {
                HideNodeButton();
                _nodeDone = false;
                return;
            }

            Vector2 mouse = UnityEngine.Input.mousePosition;
            var faction = OwnFaction(em);

            // The pointer ON the button keeps the node it stands on: the
            // button covers the node, so the ground under the pointer is no
            // longer the question.
            bool onButton = !HoverOverride.HasValue && _nodeHas && _nodeSlot.Root.activeSelf
                && RectTransformUtility.RectangleContainsScreenPoint(_nodeRect, mouse, NodeUiCamera);
            if (onButton)
            {
                // ...unless the node was taken meanwhile (the rubble: unless
                // the rebuild was ordered or the rubble is gone).
                bool still = TheWaningBorder.Entities.KeystoneRubbles.IsKeystone(_nodeId)
                    ? TheWaningBorder.Entities.KeystoneRubbles.TryFind(em, faction, _nodeId, out _, out _)
                      && !TheWaningBorder.Entities.KeystoneRubbles.Has(em, faction, _nodeId)
                    : TerritoryOwnership.TrySnapToNode(em, _nodeId, _nodePos, out _);
                if (!still) { HideNodeButton(); return; }
            }
            else
            {
                bool overUi = UnityEngine.EventSystems.EventSystem.current != null
                    && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                // A held button is a drag (selection box, camera): not a hover.
                bool held = UnityEngine.Input.GetMouseButton(0) || UnityEngine.Input.GetMouseButton(1)
                    || UnityEngine.Input.GetMouseButton(2);
                Vector3 ground = default;
                if (HoverOverride.HasValue) { overUi = held = false; ground = HoverOverride.Value; }
                if (overUi || held
                    || (!HoverOverride.HasValue && !WorkerCommandPanel.TryMouseGround(out ground))
                    || !ResolveNodeAt(em, faction, (float3)ground, out string id, out float3 pos))
                {
                    HideNodeButton();
                    if (!overUi) _nodeDone = false;
                    return;
                }
                if (_nodeDone)
                {
                    if (math.distancesq(pos.xz, _nodeDonePos.xz) < 0.01f) { HideNodeButton(); return; }
                    _nodeDone = false;
                }
                if (!_nodeHas || id != _nodeId || math.distancesq(pos.xz, _nodePos.xz) > 0.01f)
                    _nodeDirty = true;
                _nodeHas = true;
                _nodeId = id;
                _nodePos = pos;
            }

            if (_nodeDirty && !PaintNodeButton(em, faction)) { HideNodeButton(); return; }
            _nodeDirty = false;
            if (!_nodeUsable) { HideNodeButton(); return; }

            // Lay it on the node.
            var cam = _nodeWorldCam != null ? _nodeWorldCam : (_nodeWorldCam = Camera.main);
            if (cam == null) { HideNodeButton(); return; }
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(_nodePos.x, _nodePos.y + NodeButtonLift, _nodePos.z));
            if (sp.z <= 0f
                || !RectTransformUtility.ScreenPointToWorldPointInRectangle(
                        _nodeCanvasRect, new Vector2(sp.x, sp.y), NodeUiCamera, out Vector3 at))
            { HideNodeButton(); return; }
            _nodeRect.position = at;
        }

        /// <summary>
        /// The free node within reach of this ground point and the building
        /// that stands on its kind: the supply extractor, or whichever ore
        /// extractor this faction raises there. Nearest wins.
        /// </summary>
        private static bool ResolveNodeAt(EntityManager em, Faction faction, float3 ground,
            out string id, out float3 pos)
        {
            id = null;
            pos = default;
            float best = float.MaxValue;
            if (TerritoryOwnership.TrySnapToNode(em, "GatherersHut", ground, out var hut))
            {
                best = math.distancesq(hut.xz, ground.xz);
                id = "GatherersHut";
                pos = hut;
            }
            if (TerritoryOwnership.ResolveExtractorAt(em, faction, ground, out var mineId, out var mine)
                && math.distancesq(mine.xz, ground.xz) < best)
            {
                best = math.distancesq(mine.xz, ground.xz);
                id = mineId;
                pos = mine;
            }
            // KEYSTONE RUBBLE (decision 69): the faction's own fallen
            // Fortress, Temple or landmark is rebuilt from the same button,
            // laid over its rubble — never from the palette.
            TheWaningBorder.Entities.KeystoneRubbles.All(em, faction, _rubbleHits);
            for (int i = 0; i < _rubbleHits.Count; i++)
            {
                var (rid, rubble) = _rubbleHits[i];
                float d2 = math.distancesq(rubble.xz, ground.xz);
                if (d2 > RubbleHoverRadius * RubbleHoverRadius || d2 >= best) continue;
                if (TheWaningBorder.Entities.KeystoneRubbles.Has(em, faction, rid)) continue;
                best = d2;
                id = rid;
                pos = rubble;
            }
            if (id == null) return false;
            pos.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(pos.x, pos.z);
            return true;
        }

        /// <summary>How near the rubble's centre the pointer raises the
        /// rebuild button, in metres — about the Fortress's footprint.</summary>
        private const float RubbleHoverRadius = 10f;

        private static readonly List<(string id, float3 pos)> _rubbleHits = new List<(string id, float3 pos)>();

        /// <summary>
        /// Fill the button for the current node. False when there is nothing
        /// to offer there: ground the player has never seen, a building this
        /// faction is not offered (culture, tutorial stage), or a node its
        /// own plan already stands on.
        /// </summary>
        private bool PaintNodeButton(EntityManager em, Faction faction)
        {
            _nodeUsable = false;
            if (!TheWaningBorder.World.FogOfWar.FogOfWarSystem.IsRevealedToFaction(faction, _nodePos))
                return false;

            int index = -1;
            for (int i = 0; i < _builderActions.Count && index < 0; i++)
                if (_builderActions[i].Id == _nodeId) index = i;
            ActionButton b;
            if (index >= 0) b = _builderActions[index];
            else if (TheWaningBorder.Entities.KeystoneRubbles.IsKeystone(_nodeId))
            {
                // A landmark is not in the builder's list after the age-up:
                // its rebuild button is made here, at the rebuild price (a
                // share of its own, BuildCosts.For).
                string name = TechCatalog.TryGetBuilding(_nodeId, out var def)
                    && !string.IsNullOrEmpty(def.name) ? Loc.T(def.name) : _nodeId;
                var price = TheWaningBorder.Data.BuildCosts.For(em, faction, _nodeId);
                bool afford = TheWaningBorder.Economy.FactionEconomy.CanAfford(em, faction, price);
                b = new ActionButton
                {
                    Id = _nodeId,
                    Label = name,
                    Tooltip = name + "\n" + Loc.T("Rebuild it on its rubble.")
                        + "\n" + Loc.T("Cost: ") + UIHelpers.FormatCostRich(price,
                            EntityActionExtractor.GetFactionResourcesAsCostPublic(em, faction)),
                    Cost = price,
                    Enabled = true,
                    CanAfford = afford,
                };
            }
            else return false;

            var refusal = WorkerCommandPanel.EvaluateNow(_nodeId, _nodePos);
            if (refusal == PlacementRefusal.Overlap) return false;
            if (refusal != PlacementRefusal.None)
            {
                b.Enabled = false;
                b.Tooltip = (b.Tooltip ?? b.Label) + "\n<color=#FF6A5E>"
                    + PlacementRefusalText.Of(refusal, _nodeId) + "</color>";
            }

            string id = _nodeId;
            float3 pos = _nodePos;
            FillSlot(_nodeSlot, b, BuildingCategory(id), null,
                b.Enabled ? (System.Action)(() => NodeButtonClicked(id, pos)) : null, em);
            if (!_nodeRect.gameObject.activeSelf) _nodeRect.gameObject.SetActive(true);
            _nodeUsable = true;
            return true;
        }

        private void NodeButtonClicked(string id, float3 pos)
        {
            if (!WorkerCommandPanel.PlaceNow(id, pos)) { _nodeDirty = true; return; }
            _nodeDone = true;
            _nodeDonePos = pos;
            HideNodeButton();
        }
    }
}
