// GreatUnitStand.cs
// Builds the Great Unit Stand (ScenarioType.GreatUnitStand): Blue Feraldis with
// twelve great units, each bonded to its own ritual building at the top rank
// of a path, and 100 Thralls in front of them; Red Alanthor with a full
// population of every arm, marching on them from the start. Both sides hold
// every research and building level of their culture.
// docs/Design/Age_1_Feraldis.md (amendment 2026-12-20).

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Buildings;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Bootstrap
{
    internal static class GreatUnitStand
    {
        public const float FieldSize = 320f;

        // Layout round the scenario's origin: Feraldis west, Alanthor east.
        private const float FortressX = -142f;
        private const float HomesX = -124f;      // two columns of ritual buildings
        private const float HomePitch = 16f;
        private const float PoolX = -92f;
        private const float GreatX = -84f;
        private const float GreatGap = 7f;
        private const float ThrallX = -70f;
        private const float RedX = 70f;
        private const float FootGap = 1.8f;
        private const float HorseGap = 3f;

        /// <summary>One ritual building for each great unit, and the path built
        /// onto it (-1: the Keep, which borrows a path).</summary>
        private static readonly (string building, int path)[] Homes =
        {
            ("Barracks", 0), ("Barracks", 1), ("Barracks", 0),
            ("Feraldis_HallOfAxes", 0), ("Feraldis_HallOfAxes", 1), ("Feraldis_HallOfAxes", 2),
            ("Feraldis_Pasture", 0), ("Feraldis_Pasture", 1), ("Feraldis_Pasture", 2),
            ("Feraldis_SiegeYard", 0), ("Feraldis_SiegeYard", 1),
            ("FiendstoneKeep", -1),
        };

        /// <summary>The path the Keep's giant borrows: this building's first.</summary>
        private const string BorrowedFrom = "Barracks";

        /// <summary>Builds the scenario; returns where the camera looks first.</summary>
        internal static float3 Spawn(EntityManager em)
        {
            Side(em, Faction.Blue, Cultures.Feraldis, 1);
            Side(em, Faction.Red, Cultures.Alanthor, 2);

            SpawnFeraldis(em);
            SpawnAlanthor(em);

            // After the units stand: the research event stamps them, as a
            // finished research does in a match.
            GrantResearch(Faction.Blue, Cultures.Feraldis);
            GrantResearch(Faction.Red, Cultures.Alanthor);
            return new float3(ThrallX, 0f, 0f);
        }

        private static void Side(EntityManager em, Faction f, byte culture, byte team)
        {
            FactionColors.SetFactionCulture(f, culture);
            // A finished age-up: rituals, blood frenzy and level grants ask for it.
            CultureConfig.RecordCulture(em, f, culture);
            Alliances.SetTeam(f, team);
        }

        private static float3 At(float x, float z) => TerrainUtility.SnapToTerrain(new float3(x, 0f, z));

        // ── Feraldis ──────────────────────────────────────────────────────

        private static void SpawnFeraldis(EntityManager em)
        {
            var fortress = BuildingFactory.Create(em, "Fortress", At(FortressX, 0f), Faction.Blue);
            if (fortress != Entity.Null) ScenarioSetup.StampCulture(em, fortress, Cultures.Feraldis);

            foreach (float z in new[] { -24f, 24f })
            {
                var pool = BuildingFactory.Create(em, Rituals.BloodPoolId, At(PoolX, z), Faction.Blue);
                if (pool != Entity.Null)
                    em.SetComponentData(pool, new BloodPoolState { Stored = Rituals.Cfg.poolCapacity });
            }

            // Runes are bought while a Great Forge stands, with iron and veilstone.
            FactionEconomy.Add(em, Faction.Blue, Cost.Of(iron: 5000, veilstone: 5000));
            BuildingFactory.Create(em, "Feraldis_GreatForge", At(FortressX, 44f), Faction.Blue);

            var homes = new Entity[Homes.Length];
            for (int i = 0; i < Homes.Length; i++)
                homes[i] = BuildingFactory.Create(em, Homes[i].building,
                    At(HomesX + i % 2 * HomePitch, (i / 2 - 2.5f) * HomePitch), Faction.Blue);
            RaiseLevels(em, Faction.Blue, Cultures.Feraldis);

            // Every path first: the Keep's giant wears the rank its path has
            // on that path's own building.
            for (int i = 0; i < Homes.Length; i++)
            {
                if (homes[i] == Entity.Null) continue;
                var def = Rituals.Def(Homes[i].building);
                var hall = new RitualHall();
                if (def.borrows) hall.Path = Rituals.Borrow(RitualIndex(BorrowedFrom), 0);
                else
                {
                    hall.Path = (byte)(Homes[i].path + 1);
                    hall.Rank = (byte)def.paths[Homes[i].path].ranks.Length;
                }
                if (em.HasComponent<RitualHall>(homes[i])) em.SetComponentData(homes[i], hall);
                else em.AddComponentData(homes[i], hall);
            }

            var east = quaternion.RotateY(math.PI * 0.5f);
            for (int i = 0; i < Homes.Length; i++)
            {
                if (homes[i] == Entity.Null) continue;
                var at = At(GreatX, (i - (Homes.Length - 1) * 0.5f) * GreatGap);
                var unit = UnitFactory.Create(em, Rituals.Def(Homes[i].building).unit, at, Faction.Blue);
                if (unit == Entity.Null) continue;
                em.SetComponentData(unit, LocalTransform.FromPositionRotation(at, east));

                // The bond: a great unit with no living home dies (RitualSystem).
                var great = em.GetComponentData<GreatUnit>(unit);
                great.Home = homes[i];
                em.SetComponentData(unit, great);
                em.SetComponentData(unit, Rituals.Loadout(em, homes[i]));
                var hall = em.GetComponentData<RitualHall>(homes[i]);
                hall.Unit = unit;
                em.SetComponentData(homes[i], hall);
            }

            Block(em, FeraldisEconomy.ThrallId, Faction.Blue, 100, 50, ThrallX, 0f, 1.6f);
        }

        private static int RitualIndex(string building)
        {
            var all = Rituals.Cfg.rituals;
            for (int i = 0; i < all.Length; i++) if (all[i].building == building) return i;
            return 0;
        }

        // ── Alanthor ──────────────────────────────────────────────────────

        /// <summary>300 population, the most a faction may field: 110 foot, 90
        /// bows, 36 horse (52 population), 7 engines (35), 10 Litharchs and the King.</summary>
        private static void SpawnAlanthor(EntityManager em)
        {
            Block(em, "Alanthor_Swordsman", Faction.Red, 60, 20, RedX, 0f, FootGap);
            Block(em, "Alanthor_Spearman", Faction.Red, 25, 9, RedX, -30f, FootGap);
            Block(em, "Alanthor_Spearman", Faction.Red, 25, 9, RedX, 30f, FootGap);

            Block(em, "Alanthor_Archer", Faction.Red, 30, 15, RedX + 10f, -15f, FootGap);
            Block(em, "Alanthor_Crossbowman", Faction.Red, 30, 15, RedX + 10f, 15f, FootGap);
            Block(em, "King Lexor", Faction.Red, 1, 1, RedX + 15f, 0f, FootGap);
            Block(em, "Alanthor_Longbowman", Faction.Red, 30, 15, RedX + 18f, 0f, FootGap);
            Block(em, "Alanthor_Litharch", Faction.Red, 10, 10, RedX + 24f, 0f, 5f);

            foreach (float wing in new[] { -1f, 1f })
            {
                Block(em, "Alanthor_Cataphract", Faction.Red, 8, 4, RedX + 4f, wing * 50f, HorseGap);
                Block(em, "Alanthor_Outrider", Faction.Red, 10, 5, RedX + 4f, wing * 66f, HorseGap);
            }

            Block(em, "Alanthor_Catapult", Faction.Red, 4, 4, RedX + 30f, 0f, 16f);
            Block(em, "Alanthor_Trebuchet", Faction.Red, 3, 3, RedX + 40f, 0f, 20f);
            RaiseLevels(em, Faction.Red, Cultures.Alanthor);
        }

        /// <summary>A block of one unit, <paramref name="files"/> wide, its front
        /// rank at <paramref name="frontX"/> facing the enemy. Red marches on
        /// the Feraldis line at once, each file straight ahead.</summary>
        private static void Block(EntityManager em, string id, Faction f, int count, int files,
            float frontX, float midZ, float gap)
        {
            float back = f == Faction.Blue ? -1f : 1f;
            var facing = quaternion.RotateY(-back * math.PI * 0.5f);
            for (int i = 0; i < count; i++)
            {
                var at = At(frontX + back * (i / files) * gap, midZ + (i % files - (files - 1) * 0.5f) * gap);
                var e = UnitFactory.Create(em, id, at, f);
                if (e == Entity.Null) continue;
                em.SetComponentData(e, LocalTransform.FromPositionRotation(at, facing));
                if (f == Faction.Red)
                    CommandRouter.IssueAttackMove(em, e, At(ThrallX, at.z), CommandSource.AI);
            }
        }

        // ── full upgrades ─────────────────────────────────────────────────

        /// <summary>Every building ladder the culture authors, at its top level
        /// (a level is faction-wide; standing buildings take it now).</summary>
        private static void RaiseLevels(EntityManager em, Faction f, byte culture)
        {
            foreach (string id in TechCatalog.AllBuildings.Keys)
                for (byte level = 3; level >= 1; level--)
                {
                    if (!TechCatalog.TryGetBuildingLevel(culture, id, level, out _)) continue;
                    FactionBuildingLevels.ApplyToAll(em, f, id, level);
                    break;
                }
        }

        /// <summary>Every research a faction of this culture can buy at a
        /// building, prerequisites first. Sect research and ruin finds (no
        /// host building) are not upgrades and stay out.</summary>
        private static void GrantResearch(Faction f, byte culture)
        {
            var research = FactionResearchState.Instance;
            if (research == null)
            {
                Debug.LogError("[GreatUnitStand] no FactionResearchState: nobody is upgraded.");
                return;
            }
            string own = CultureConfig.Names[culture];
            var left = new List<TechnologyDef>();
            foreach (var t in TechCatalog.GetAllTechnologies())
            {
                if (string.IsNullOrEmpty(t.researchAt) || t.researchAt.StartsWith("Sect_")) continue;
                if (!string.IsNullOrEmpty(t.culture) && t.culture != own) continue;
                // The Archery Range is Alanthor's alone, though its Age 0 techs name no culture.
                if (t.researchAt == "ArcheryRange" && culture != Cultures.Alanthor) continue;
                left.Add(t);
            }

            int granted = left.Count;
            for (bool any = true; any;)
            {
                any = false;
                for (int i = 0; i < left.Count; i++)
                {
                    if (!research.MeetsPrerequisites(f, left[i].prerequisites)) continue;
                    research.CompleteResearch(f, left[i].id);
                    left.RemoveAt(i--);
                    any = true;
                }
            }
            // A prerequisite outside the set (another culture's, a sect's): granted all the same.
            foreach (var t in left) research.CompleteResearch(f, t.id);
            TWBLog.Log($"[GreatUnitStand] {f} ({own}): {granted} technologies researched.");
        }
    }
}
