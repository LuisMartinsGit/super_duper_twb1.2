// WallTiers.cs
// The wall levels (docs/Design/Age_1_Alanthor.md § The stone wall). Level 0
// is the PALISADE — a separate building since 2026-10-02 (`Palisade`,
// docs/Design/Age_0.md § Palisade), which never changes level. The stone
// wall (`Alanthor_Wall`, Alanthor only) is 1 stone — granted free by the
// culture pick; 2 battlemented and 3 shielded — bought AT THE WALL HUB.
//
// Every stone level is a BIGGER wall than the one before it (WallShape,
// 2026-12-26): level 1 a thin wall like the palisade, level 2 a deep one with
// a gallery that carries ballistas, level 3 a rampart with a wall-walk troops
// move on, whose hubs shoot and which carries cannons.
//
// A wall's level is a FACTION fact, not a per-wall one: everything the
// faction owns is re-clad the moment a tech lands, so there is never a
// patchwork. The level is stamped onto each piece as WallTier at creation
// (so the sim and the visuals read one value, not the research state on a
// hot path) and bumped in place by the tech applier.

using Unity.Entities;
using UnityEngine;

namespace TheWaningBorder.Entities
{
    public static class WallTiers
    {
        /// <summary>Timber palisade — Age 0, every culture.</summary>
        public const byte Palisade = 0;
        /// <summary>Coursed stone — granted free by the Alanthor culture
        /// pick, exactly as a building's Lv1 is.</summary>
        public const byte Stone = 1;
        /// <summary>Merlons, arrow loops and hoardings — Alanthor,
        /// `Battlements`, bought at the Wall Hub.</summary>
        public const byte Battlemented = 2;
        /// <summary>Hung shields + garrison slots — Alanthor,
        /// `ShieldedRamparts`, bought at the Wall Hub.</summary>
        public const byte Shielded = 3;

        /// <summary>Kept so older call sites reading "the top level" still
        /// compile and still mean the top level.</summary>
        public const byte Reinforced = Shielded;

        /// <summary>The highest level a wall can reach.</summary>
        public const byte MaxLevel = Shielded;

        /// <summary>
        /// The two wall techs. BOTH are bought, at the Hall, Alanthor-gated
        /// (2026-09-24, docs/Design/Age_1_Alanthor.md § The three wall levels).
        ///
        /// Level 2 used to be free — committing to Alanthor at age-up WAS the
        /// stone upgrade. That left the player with nothing to press: they
        /// looked for the wall upgrade button after aging up, found none, and
        /// read the feature as missing. One visible, purchasable button that
        /// turns every wooden wall to stone at once is the whole point of a
        /// faction-wide wall tier, so that is what it is now.
        /// </summary>
        public const string BattlementsTechId = "Battlements";
        public const string ShieldedTechId = "ShieldedRamparts";

        /// <summary>Old name for <see cref="ShieldedTechId"/>.</summary>
        public const string ReinforcedTechId = ShieldedTechId;

        /// <summary>RETIRED 2026-10-02: units stand on the wall instead of
        /// vanishing into it. Kept at 0 so nothing creates a
        /// WallGarrisonSlot.</summary>
        public const int ReinforcedGarrisonSlots = 0;

        /// <summary>Armour a foot unit gains on a Shielded deck — melee and
        /// ranged both (docs/Design/Age_1_Alanthor.md § The stone wall).
        /// Playtest placeholder.</summary>
        public const int DeckArmorBonus = 3;

        /// <summary>The stone wall's building id — the id its level SOs
        /// (Civs/Alanthor/Buildings/Wall/Wall_Lvl1..3) are filed under.</summary>
        private const string StoneWallId = "Alanthor_Wall";

        /// <summary>
        /// HP multiplier over the hub / segment SO's numbers: the stone wall
        /// level SO's hpMultiplier (Wall_Lvl1..3 — 1.6 / 2.3 / 3.0 as shipped;
        /// a code switch until 2026-10-03, unification item 34). The palisade
        /// has no levels and stands at its SO's own numbers. A missing level
        /// SO is reported by the TechCatalog audit and reads as x1.
        /// </summary>
        public static float HpMultiplier(byte level)
        {
            if (level < Stone) return 1f;
            return TechCatalog.TryGetBuildingLevel(Cultures.Alanthor, StoneWallId, level, out var def)
                ? def.hpMultiplier : 1f;
        }

        /// <summary>
        /// THE FERALDIS WOODEN WALL (2026-10-13, docs/Design/Age_1_Feraldis.md
        /// § Walls): a Feraldis faction's palisade is raised at age-up to its
        /// one cultured level, the level SO
        /// Civs/Feraldis/Buildings/Palisade/Palisade_Lvl1 (buildingId
        /// `Palisade`). True when <paramref name="faction"/> has that level —
        /// a completed Feraldis culture and the SO in this build.
        /// </summary>
        public static bool HasPalisadeLevel(EntityManager em, Faction faction, out TheWaningBorder.Data.BuildingLevelDefSO level)
        {
            level = null;
            return CultureConfig.GetCompletedCulture(em, faction) == Cultures.Feraldis
                && TechCatalog.TryGetBuildingLevel(Cultures.Feraldis, PalisadeLevelId, 1, out level);
        }

        /// <summary>The building id the palisade's level SO is filed under.</summary>
        public const string PalisadeLevelId = "Palisade";

        /// <summary>HP multiplier the palisade of <paramref name="faction"/>
        /// stands at: the Wooden Wall level SO's for Feraldis, x1 for everyone
        /// else (their palisade has no levels).</summary>
        public static float PalisadeHpMultiplier(EntityManager em, Faction faction)
            => HasPalisadeLevel(em, faction, out var level) && level.hpMultiplier > 0f
                ? level.hpMultiplier : 1f;

        /// <summary>A Feraldis Wooden Wall carries wall towers (its two
        /// fittings are the tower and the gate); no other palisade does.</summary>
        public static bool PalisadeAllowsTowers(EntityManager em, Faction faction)
            => HasPalisadeLevel(em, faction, out _);

        /// <summary>Garrison slots a curtain module of this level offers —
        /// none, at any level (retired 2026-10-02).</summary>
        public static int GarrisonSlots(byte level) => 0;

        /// <summary>
        /// The level <paramref name="faction"/>'s STONE wall stands at right
        /// now — the highest wall tech it has researched, and never below
        /// Stone. A palisade does not ask: it is level 0 for its whole life
        /// (AlanthorWall reads the kind off the piece, not the faction).
        /// </summary>
        public static byte LevelFor(EntityManager em, Faction faction)
        {
            var research = TheWaningBorder.Economy.FactionResearchState.Instance;
            if (research != null)
            {
                if (research.HasResearched(faction, ShieldedTechId)) return Shielded;
                if (research.HasResearched(faction, BattlementsTechId)) return Battlemented;
            }
            return Stone;
        }

        /// <summary>The level a NEW piece of this kind is raised at.</summary>
        public static byte LevelFor(EntityManager em, Faction faction, bool palisade)
            => palisade ? Palisade : LevelFor(em, faction);

        /// <summary>
        /// May <paramref name="faction"/> raise NEW wall of this kind
        /// (docs/Design/Age_0.md § Palisade, Age_1_Alanthor.md § The stone
        /// wall)? The palisade is every culture's in Age 0, and Feraldis's and
        /// Alanthor's after (Alanthor kept it on 2026-11-18: the developer's
        /// Age 1 builder layout lists Palisade first in the Defense row);
        /// only Runai lose it at age-up. The stone wall is
        /// Alanthor's from the age-up on. Read by the build panel AND every
        /// wall executor, so a stale panel cannot raise the wrong wall.
        /// </summary>
        public static bool CanBuild(EntityManager em, Faction faction, bool palisade)
        {
            byte culture = CultureConfig.GetCompletedCulture(em, faction);
            if (palisade) return culture != Cultures.Runai;
            return culture == Cultures.Alanthor;
        }

        /// <summary>
        /// What the player calls this wall. The id stays `Alanthor_Wall`
        /// everywhere (renaming it would ripple through the recipe table,
        /// footprints, costs, build times, the name resolver and the AI), but
        /// an Age 0 palisade is NOT "the Alanthor Wall" and must not read as
        /// one — it is every culture's timber fence.
        /// </summary>
        public static string DisplayName(byte level) => level switch
        {
            Shielded => "Shielded Wall",
            Battlemented => "Battlemented Wall",
            Stone => "Stone Wall",
            _ => "Palisade",
        };

        /// <summary>Towers are masonry: a timber palisade cannot carry one;
        /// every stone level can (docs/Design/Age_1_Alanthor.md § The stone
        /// wall).</summary>
        public static bool AllowsTowers(byte level) => level >= Stone;

        /// <summary>A Ballista mount needs the wall level its emplacement SO
        /// names (BallistaEmplacement.asset minWallLevel: 2, Battlemented).</summary>
        public static bool AllowsBallista(byte level)
            => level >= Stone && level >= MinWallLevel("Alanthor_BallistaEmplacement");

        /// <summary>A Trebuchet mount needs the wall level its emplacement SO
        /// names (TrebuchetEmplacement.asset minWallLevel: 3, Shielded).</summary>
        public static bool AllowsTrebuchet(byte level)
            => level >= Stone && level >= MinWallLevel("Alanthor_TrebuchetEmplacement");

        /// <summary>An emplacement SO's minWallLevel (read off the asset, no
        /// def refresh — the build panel asks this every frame). A mount
        /// with no SO can never be raised.</summary>
        private static int MinWallLevel(string emplacementId)
            => TechCatalog.TryGetBuildingSO(emplacementId, out var so) ? so.minWallLevel : MaxLevel + 1;

        /// <summary>A Shielded wall's hubs are towers (they shoot).</summary>
        public static bool HubIsTower(byte level) => level >= Shielded;

        /// <summary>Only a level 3 wall carries a wall-walk: a thin wall has
        /// no room for one, and level 2's gallery is roofed over.</summary>
        public static bool IsWalkable(byte level) => level >= Shielded;

        /// <summary>The level a standing wall piece was clad at (1 when it
        /// carries no tier, which is every pre-2026-09-21 save).</summary>
        public static byte Of(EntityManager em, Entity wallPiece)
        {
            if (wallPiece == Entity.Null || !em.Exists(wallPiece)) return Palisade;
            if (!em.HasComponent<WallTier>(wallPiece)) return Palisade;
            byte lvl = em.GetComponentData<WallTier>(wallPiece).Level;
            return lvl > MaxLevel ? Palisade : lvl;
        }

        /// <summary>
        /// The level a piece's ART is picked at (WallModuleArt.asset): its
        /// <see cref="Of"/> level, except a palisade whose faction holds the
        /// palisade's cultured level (the Feraldis Wooden Wall,
        /// <see cref="HasPalisadeLevel"/>), which draws at that level SO's
        /// `level` from its culture's wall set — the palisade's sim level stays
        /// 0, only its cladding changes. Read with <see cref="ArtCultureOf"/>.
        /// </summary>
        public static byte ArtLevelOf(EntityManager em, Entity wallPiece)
        {
            if (wallPiece == Entity.Null || !em.Exists(wallPiece)) return Palisade;
            if (em.HasComponent<PalisadeTag>(wallPiece) && em.HasComponent<FactionTag>(wallPiece)
                && HasPalisadeLevel(em, em.GetComponentData<FactionTag>(wallPiece).Value, out var level)
                && level != null && level.level > 0)
                return (byte)Mathf.Min(level.level, MaxLevel);
            return Of(em, wallPiece);
        }

        /// <summary>
        /// <see cref="ArtLevelOf"/> for a piece not raised yet: the art level a
        /// NEW piece of this kind would draw at for <paramref name="faction"/>
        /// (the placement ghost).
        /// </summary>
        public static byte ArtLevelFor(EntityManager em, Faction faction, bool palisade)
        {
            if (palisade && HasPalisadeLevel(em, faction, out var level) && level != null && level.level > 0)
                return (byte)Mathf.Min(level.level, MaxLevel);
            return LevelFor(em, faction, palisade);
        }

        /// <summary>The owner culture whose wall SET (WallModuleArt.asset
        /// `cultureSets`) a piece's art may come from: the faction's completed
        /// culture, Cultures.None before age-up or for an ownerless piece.</summary>
        public static byte ArtCultureOf(EntityManager em, Entity wallPiece)
        {
            if (wallPiece == Entity.Null || !em.Exists(wallPiece) || !em.HasComponent<FactionTag>(wallPiece))
                return Cultures.None;
            return CultureConfig.GetCompletedCulture(em, em.GetComponentData<FactionTag>(wallPiece).Value);
        }

        /// <summary>True for the two BOUGHT wall levels.</summary>
        public static bool IsLevelTech(string techId)
            => techId == BattlementsTechId || techId == ShieldedTechId;

        /// <summary>
        /// THE WALL LOCK (docs/Design/Age_1_Alanthor.md § The four wall
        /// levels): true from the moment a wall level is queued anywhere for
        /// <paramref name="faction"/> until it completes or is cancelled.
        /// While it holds, no standing wall piece may be converted (tower,
        /// gate, hub, emplacement) or extended from, and the level button is
        /// replaced by the research's progress. The UI greys the actions and
        /// the executors refuse the commands on this same test, so the lock
        /// holds identically on every lockstep peer.
        /// </summary>
        public static bool LevelResearchActive(EntityManager em, Faction faction)
            => TryGetLevelResearch(em, faction, out _, out _, out _);

        /// <summary>
        /// The wall level in flight for <paramref name="faction"/>: which
        /// tech, the building whose queue holds it, and its slot there (for a
        /// cancel). False when none is queued.
        /// </summary>
        public static bool TryGetLevelResearch(EntityManager em, Faction faction,
            out Entity host, out int slot, out string techId)
        {
            techId = BattlementsTechId;
            if (TheWaningBorder.Core.Commands.CommandRouter.IsResearchQueued(
                    em, faction, BattlementsTechId, out host, out slot))
                return true;
            techId = ShieldedTechId;
            if (TheWaningBorder.Core.Commands.CommandRouter.IsResearchQueued(
                    em, faction, ShieldedTechId, out host, out slot))
                return true;
            techId = null;
            return false;
        }

        /// <summary>Scale a Lv0 (timber) stat off the SO into this level's value.</summary>
        public static int ScaleHp(float baseHp, byte level)
            => Mathf.Max(1, Mathf.RoundToInt(baseHp * HpMultiplier(level)));
    }
}
