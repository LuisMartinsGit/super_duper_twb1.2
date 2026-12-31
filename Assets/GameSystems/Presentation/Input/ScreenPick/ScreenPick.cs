using UnityEngine;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.Input
{
    /// <summary>
    /// Screen point -> entity under the cursor.
    ///
    /// One implementation. RTSInputManager and SelectionSystem each carried
    /// their own copy of this walk, identical but for variable names.
    /// </summary>
    public static class ScreenPick
    {
        static ScreenPickConfig _cfg;
        static ScreenPickConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<ScreenPickConfig>());

        /// <summary>
        /// The nearest entity under the mouse, or Entity.Null.
        ///
        /// RaycastAll + nearest-valid rather than Raycast: a stray collider that
        /// does NOT resolve to an entity (loot piles, decor, dead visuals) must
        /// not swallow a click aimed at the unit behind it. Per hit the whole
        /// hierarchy is walked upward, because a prefab may carry its collider
        /// on a deep child.
        /// </summary>
        public static Entity EntityUnderMouse(LayerMask mask, EntityManager em)
            => EntityUnderMouse(mask, em, null);

        /// <summary>
        /// The same pick, looking THROUGH every entity <paramref name="skip"/>
        /// accepts: such a hit is treated as if its collider were not there,
        /// so whatever stands behind it (or the ground) takes the click. The
        /// right-click order pick uses it to ignore the army's own side
        /// (SelectionOrders.OrderClickSkipsFriendlyUnits).
        /// </summary>
        public static Entity EntityUnderMouse(LayerMask mask, EntityManager em,
            System.Func<Entity, bool> skip)
            => EntityAt(UnityEngine.Input.mousePosition, mask, em, skip);

        /// <summary>The same pick at any point of the screen.</summary>
        public static Entity EntityAt(Vector3 screen, LayerMask mask, EntityManager em,
            System.Func<Entity, bool> skip)
        {
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            if (cam == null) return Entity.Null;

            var cfg = Cfg;
            if (cfg == null) return Entity.Null;   // the error is already logged by Require

            var ray = cam.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, cfg.rayLength, mask);

            // Nearest entity overall, nearest BUILDING and nearest UNIT, tracked apart.
            Entity bestUnit = Entity.Null;
            float bestUnitDist = float.MaxValue;
            // A building whose box the ray enters without meeting the building:
            // it takes the click only when nothing else does.
            Entity missed = Entity.Null;
            float missedDist = float.MaxValue;
            // A unit whose body the ray passes by, but that comes down inside the
            // ring round its feet: the same, and before the ground of a building.
            Entity ringed = Entity.Null;
            float ringedOff = float.MaxValue;
            Entity best = Entity.Null;
            float bestDist = float.MaxValue;
            Entity bestBuilding = Entity.Null;
            float bestBuildingDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                float d = hits[i].distance;
                for (var t = hits[i].collider.transform; t != null; t = t.parent)
                {
                    var link = t.GetComponent<EntityReference>();
                    if (link != null && em.Exists(link.Entity))
                    {
                        if (skip != null && skip(link.Entity)) break;
                        if (FriendlyBalloon(em, link.Entity)) break;
                        bool building = em.HasComponent<BuildingTag>(link.Entity);
                        bool unit = !building && em.HasComponent<UnitTag>(link.Entity);
                        if (unit && !UnitBodyShape.Of(link.gameObject).Meets(ray, cfg.unitBodyThickness, cfg.unitPartSlack, ref d))
                        {
                            float off = RingOff(link, ray, em);
                            if (off <= 1f && off < ringedOff) { ringed = link.Entity; ringedOff = off; }
                            break;
                        }
                        if (building && !MeetsShape(link, ray, cfg.buildingShapeSlack, ref d, out bool overGround))
                        {
                            if (overGround && d < missedDist) { missed = link.Entity; missedDist = d; }
                            break;
                        }
                        if (d < bestDist) { best = link.Entity; bestDist = d; }
                        if (building && d < bestBuildingDist)
                        {
                            bestBuilding = link.Entity;
                            bestBuildingDist = d;
                        }
                        if (unit && d < bestUnitDist)
                        {
                            bestUnit = link.Entity;
                            bestUnitDist = d;
                        }
                        break;
                    }
                }
            }

            if (best == Entity.Null) return ringed != Entity.Null ? ringed : missed;

            // A resource node's box is its whole cell: a unit beside or behind
            // it is what is meant (2026-12-28).
            if (bestUnit != Entity.Null && best != bestUnit && bestUnitDist < bestBuildingDist
                && ResourceNodeQuery.IsGatherable(em, best))
                return bestUnit;

            // A RESOURCE NODE YIELDS TO THE BUILDING STANDING ON IT
            // (2026-09-26). An extractor (Mine, Veilstone Mine)
            // sits on its node, and the node keeps its 2 m
            // cell box (PresentationSpawnSystem.FitCellBoxCollider). The
            // building's fitted box is floored at 2 m tall but centred on the
            // art, so on a low model the node's box pokes out of the
            // building's top and the ray met the NODE first: right-clicking
            // an enemy Mine picked the iron deposit and became a move order.
            // A node only wins when no building face is within the yield of
            // it along the ray.
            if (best != Entity.Null && bestBuilding != Entity.Null && best != bestBuilding
                && ResourceNodeQuery.IsGatherable(em, best)
                && bestBuildingDist - bestDist <= cfg.resourceNodeYield)
                return bestBuilding;

            return best;
        }

        /// <summary>
        /// The place in the world a point of the screen shows, for an order or an
        /// aim: the ground (or a deck) under it, or the building it lies on. Units
        /// stand on the ground that is meant and are looked through, and so are
        /// balloons and the air beside a building.
        /// </summary>
        public static bool PointAt(Vector3 screen, float reach, LayerMask mask, EntityManager em, out Vector3 point)
        {
            point = default;
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            var cfg = Cfg;
            if (cam == null || cfg == null) return false;

            var ray = cam.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, reach, mask);
            float near = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                float d = hits[i].distance;
                var link = hits[i].collider.GetComponentInParent<EntityReference>();
                if (link != null && em.Exists(link.Entity))
                {
                    if (em.HasComponent<UnitTag>(link.Entity) && !em.HasComponent<BuildingTag>(link.Entity)) continue;
                    if (em.HasComponent<ScoutBalloon>(link.Entity)) continue;
                    if (em.HasComponent<BuildingTag>(link.Entity) && !MeetsShape(link, ray, cfg.buildingShapeSlack, ref d, out _)) continue;
                }
                if (d < near) near = d;
            }
            if (near == float.MaxValue) return false;
            point = ray.GetPoint(near);
            return true;
        }

        /// <summary>One's own scouting balloon, or an ally's, takes no order and hangs
        /// over what is meant: every pick looks through it. A hostile one can be shot at.</summary>
        private static bool FriendlyBalloon(EntityManager em, Entity e)
            => em.HasComponent<ScoutBalloon>(e) && em.HasComponent<FactionTag>(e)
               && !Alliances.AreHostile(em.GetComponentData<FactionTag>(e).Value, GameSettings.LocalPlayerFaction);

        /// <summary>How far from a unit's feet the ray comes down, 1 being the ring that is drawn round them.</summary>
        private static float RingOff(EntityReference link, Ray ray, EntityManager em)
        {
            if (ray.direction.y >= 0f || !em.HasComponent<Radius>(link.Entity)) return float.MaxValue;
            Vector3 feet = link.transform.position;
            Vector3 at = ray.GetPoint((feet.y - ray.origin.y) / ray.direction.y) - feet;
            float ring = em.GetComponentData<Radius>(link.Entity).Value * UnitSelectionRing.Scale;
            return ring > 0f ? new Vector2(at.x, at.z).magnitude / ring : float.MaxValue;
        }

        /// <summary>
        /// Does the ray meet the building itself, not only the box round it?
        /// <paramref name="d"/> becomes the distance to where it does. One whose
        /// shape is not known counts as its box. <paramref name="overGround"/>:
        /// it misses, but comes down on the ground the building stands on.
        /// </summary>
        private static bool MeetsShape(EntityReference link, Ray ray, float slack, ref float d, out bool overGround)
        {
            overGround = false;
            var painted = link.GetComponentInChildren<PaintedBuilding>();
            if (painted == null || !PaintedBuildingShape.Has(painted.model)) return true;
            var place = painted.transform;
            var own = new Ray(place.InverseTransformPoint(ray.origin), place.InverseTransformVector(ray.direction));
            float scale = place.InverseTransformVector(ray.direction).magnitude;
            if (PaintedBuildingShape.Hit(painted.model, own, slack, out float along))
            {
                d = along / Mathf.Max(1e-4f, scale);
                return true;
            }
            if (own.direction.y < 0f)
            {
                Vector3 foot = own.GetPoint(-own.origin.y / own.direction.y);
                var o = painted.model.shapeOver;
                overGround = foot.x >= o.x && foot.x <= o.x + o.z && foot.z >= o.y && foot.z <= o.y + o.w;
            }
            return false;
        }
    }
}
