// Portraits.cs
// The faces in the round frames: who is selected, who marches in the army, who
// waits in a queue. They are the pictures the game renders of its own models
// (Resources/UI/Icons/Units and Buildings), a unit as its hall turns it out now
// and a building as it stands, so that the frame shows what is on the field.
// What has no picture yet keeps its pictogram (GameUICatalog.entitySymbols).

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Buildings;
using TheWaningBorder.Data;
using TheWaningBorder.Entities;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    internal static class Portraits
    {
        private const int TopLevel = 3;

        // How a picture sits in a round frame, in shares of the frame's width: a unit
        // comes closer, its head under the upper rim; a building is shown whole.
        private const float UnitSize = 1.32f, UnitDrop = 0.17f, BuildingSize = 0.96f, SignSize = 0.6f;

        private static readonly Dictionary<Texture2D, Sprite> Made = new Dictionary<Texture2D, Sprite>();
        private static Dictionary<string, string> _halls;

        public static Sprite Unit(EntityManager em, Entity unit)
        {
            if (!em.HasComponent<UnitTypeId>(unit)) return null;
            var faction = em.HasComponent<FactionTag>(unit)
                ? em.GetComponentData<FactionTag>(unit).Value : GameSettings.ViewFactionOrLocal;
            return Unit(em, faction, em.GetComponentData<UnitTypeId>(unit).Value.ToString());
        }

        public static Sprite Unit(EntityManager em, Faction faction, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string hall = Hall(id);
            int level = hall != null ? FactionBuildingLevels.Get(em, faction, hall) : 0;
            var tex = ActionIcons.Unit(id, level);
            if (tex == null && level < TopLevel) tex = ActionIcons.Unit(id, TopLevel);
            if (tex == null) tex = ActionIcons.Unit(CultureGate.BaseUnit(id), 0);
            return Of(tex);
        }

        public static Sprite Building(EntityManager em, Entity building)
        {
            string id = BuildingIds.Of(building, em);
            if (id == null) return null;
            byte culture = em.HasComponent<FactionTag>(building)
                ? CultureConfig.GetCompletedCulture(em, em.GetComponentData<FactionTag>(building).Value) : Cultures.None;
            int level = em.HasComponent<BuildingUpgradeState>(building)
                ? em.GetComponentData<BuildingUpgradeState>(building).Level : 0;
            return Of(ActionIcons.Building(id, culture, level));
        }

        /// <summary>Puts a picture in a round frame whose middle is c, c and whose width is
        /// given, in points. What the look has drawn itself is worn small, as a sign.</summary>
        public static void Seat(Image icon, Sprite face, Sprite sign, bool unit, float c, float width)
        {
            Sprite s = face;
            float size = unit ? UnitSize : BuildingSize, drop = unit ? UnitDrop : 0f;
            if (s == null)
            {
                s = sign;
                size = SignSize;
                drop = 0f;
                if (s != null && UISkins.TryIcon(s.name, out var own)) s = own;
            }
            if (icon.sprite != s) icon.sprite = s;
            icon.enabled = s != null;
            Kit.PlaceMiddle(icon.rectTransform, c, c - drop * width, size * width, size * width);
        }

        internal static Sprite Of(Texture2D tex)
        {
            if (tex == null) return null;
            if (Made.TryGetValue(tex, out var s) && s != null) return s;
            s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            s.name = tex.name;
            Made[tex] = s;
            return s;
        }

        /// <summary>The building that trains a unit; its level is the unit's look.</summary>
        private static string Hall(string unitId)
        {
            if (_halls == null)
            {
                _halls = new Dictionary<string, string>();
                foreach (var b in TechCatalog.GetAllBuildings())
                    if (b?.trains != null)
                        foreach (var u in b.trains)
                            if (!string.IsNullOrEmpty(u) && !_halls.ContainsKey(u)) _halls[u] = b.id;
            }
            return _halls.TryGetValue(unitId, out var hall) ? hall : null;
        }
    }
}
