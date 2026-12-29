// PaintedBuildingPass.cs
// EDITOR-ONLY: makes the painted buildings the game uses out of their art
// (docs/Design/Art_Direction.md § 6.8). The art comes from Blender by way of
// tools/blender/painted_buildings and lies in Assets/GameData/Art/PaintedBuildings:
//
//   Models/<id>.twbbuilding            a building as it stands (PaintedBuildingImporter)
//   Textures/Painted Brushwork.png     brushwork and the lands' grounds, a sheet of 8 x 5
//   Textures/Painted Pictures.png      woven, carved and flowing things, a sheet of 4 x 4
//   Textures/Painted Fire, Smoke, Burnt Earth
//   Resources/PaintedBuildings/<id>_fall, <id>_build   how each comes apart and goes up
//
// Three steps, each a menu item under Waning Border > Art > Painted Buildings:
//
//   Import Art And Build Prefabs    import settings, materials, the settings asset and one
//                                   prefab a state beside the model of before. Nothing in
//                                   the game changes yet.
//   Use In The Game                 the buildings' SOs name the painted prefabs, and where their
//                                   shots leave from. What they said before is written to Before.txt.
//   Go Back To The Models Of Before
//
// Re-runnable; the numbers of a material are written once, when it is made, and then
// tuned by hand. Reports to Temp/painted-buildings.txt.

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TheWaningBorder.Core.Maps.EditorTools;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class PaintedBuildingPass
    {
        private const string Home = "Assets/GameData/Art/PaintedBuildings";
        private const string ConfigPath = "Assets/GameSystems/Rendering/PaintedBuildings/PaintedBuildingArt.asset";
        private const string CatalogPath = "Assets/Resources/ComponentConfigCatalog.asset";
        private const string BeforePath = Home + "/Before.txt";
        private const string Tree = "Assets/GameData/TechTree/";
        private const string Report = "painted-buildings.txt";

        /// <summary>A state of a building: its file, the side of its plot (0: a piece of a wall), its prefab, the SO that shows it (none:
        /// nothing in the game asks for it yet; more than one, for a piece of a wall, with a | between them; with #Culture behind it, the
        /// look that culture gives a building without levels; with @slot behind it, that slot of a wall's level), and where its shots leave
        /// from: the axes of its towers, to the right, to the back, up.</summary>
        private readonly struct State
        {
            public readonly string Id, Prefab;
            public readonly string[] Owners;
            public readonly float Plot;
            public readonly Vector3[] Fire;
            public State(string id, float plot, string prefab, string owners = "", params Vector3[] fire)
            {
                Id = id;
                Plot = plot;
                Prefab = Tree + prefab + ".prefab";
                Owners = owners.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries).Select(Asset).ToArray();
                Fire = fire;
            }
            private static string Asset(string owner)
            {
                int more = owner.IndexOfAny(Marks);
                return Tree + (more < 0 ? owner + ".asset" : owner.Insert(more, ".asset"));
            }
        }

        private static readonly char[] Marks = { '#', '@' };

        /// <summary>A machine that stands on a wall's tower (PaintedEngine): its file, its prefab, the unit's SO, whether a bolt lies on
        /// it, how many metres a shot throws it back, how far up it looks, degrees, and where its smoke comes out.</summary>
        private readonly struct Machine
        {
            public readonly string Id, Prefab, Owner;
            public readonly bool Bolts;
            public readonly float Kick, LooksUp;
            public readonly Vector3 Muzzle;
            public Machine(string id, string prefab, string owner, bool bolts, float kick, float looksUp, Vector3 muzzle)
            {
                Id = id;
                Prefab = Tree + prefab + ".prefab";
                Owner = Tree + owner + ".asset";
                Bolts = bolts;
                Kick = kick;
                LooksUp = looksUp;
                Muzzle = muzzle;
            }
        }

        /// <summary>The four corner towers of a fortress.</summary>
        private static Vector3[] Towers(float up, params Vector3[] more)
        {
            const float C = 3.62f;
            return more.Concat(new[] { new Vector3(C, -C, up), new Vector3(C, C, up), new Vector3(-C, C, up), new Vector3(-C, -C, up) }).ToArray();
        }

        private const string Palisade = "Age0/Buildings/Palisade/Lvl0/", Stone = "Civs/Alanthor/Buildings/StoneWall/", Mounts = "Civs/Alanthor/Buildings/";
        private const string Cleanse = "Age0/Buildings/TempleOfRidan/Units/Litharch/Abilities/Cleanse/";

        /// <summary>A piece of the stone wall. slot: what WallLevelDefSO calls it; more: other SOs that show it.</summary>
        private static State Piece(string id, int level, string name, string slot, string more = "")
        {
            string at = $"{Stone}Lvl{level}/Wall_Lvl{level}";
            return new State(id, 0f, $"{Stone}Lvl{level}/Alanthor_Wall_{name}_lv{level}_Painted", string.Join("|", slot.Split(',').Select(s => at + "@" + s)) + (more.Length > 0 ? "|" + more : ""));
        }

        private static readonly Machine[] Machines =
        {
            new Machine("wallballista", Mounts + "BallistaEmplacement/Units/EmplacedBallista/EmplacedBallista_Painted", Mounts + "BallistaEmplacement/Units/EmplacedBallista/EmplacedBallista", true, 0.05f, 5f, Vector3.zero),
            new Machine("wallcannon", Mounts + "TrebuchetEmplacement/Units/EmplacedTrebuchet/EmplacedCannon_Painted", Mounts + "TrebuchetEmplacement/Units/EmplacedTrebuchet/EmplacedTrebuchet", false, 0.14f, 9f, new Vector3(0f, -1.62f, 1.34f)),
        };

        private static readonly State[] States =
        {
            new State("site1", 10f, "Age0/Buildings/Fortress/Art/Fortress_Site_Painted"),
            new State("age01", 10f, "Age0/Buildings/Fortress/Art/Fortress_Age_0_Painted", "Age0/Buildings/Fortress/Fortress", new Vector3(3.33f, 3.24f, 7.05f)),
            new State("al1", 10f, "Civs/Alanthor/Buildings/Fortress/Art/Alanthor_Fortress_lv1_Painted", "Civs/Alanthor/Buildings/Fortress/Fortress_Lvl1", Towers(4.9f)),
            new State("al2", 10f, "Civs/Alanthor/Buildings/Fortress/Art/Alanthor_Fortress_lv2_Painted", "Civs/Alanthor/Buildings/Fortress/Fortress_Lvl2", Towers(4.9f)),
            new State("al3", 10f, "Civs/Alanthor/Buildings/Fortress/Art/Alanthor_Fortress_lv3_Painted", "Civs/Alanthor/Buildings/Fortress/Fortress_Lvl3", Towers(4.9f, new Vector3(0f, 0.45f, 11.35f))),
            new State("houseal1", 4f, "Civs/Alanthor/Buildings/House/Art/Alanthor_House_lv1_Painted", "Civs/Alanthor/Buildings/House/House_Lvl1"),
            new State("houseal2", 4f, "Civs/Alanthor/Buildings/House/Art/Alanthor_House_lv2_Painted", "Civs/Alanthor/Buildings/House/House_Lvl2"),
            new State("houseal3", 4f, "Civs/Alanthor/Buildings/House/Art/Alanthor_House_lv3_Painted", "Civs/Alanthor/Buildings/House/House_Lvl3"),
            new State("garrison1", 8f, "Civs/Alanthor/Buildings/Garrison/Art/Alanthor_Garrison_lv1_Painted", "Civs/Alanthor/Buildings/Garrison/Garrison_Lvl1"),
            new State("garrison2", 8f, "Civs/Alanthor/Buildings/Garrison/Art/Alanthor_Garrison_lv2_Painted", "Civs/Alanthor/Buildings/Garrison/Garrison_Lvl2"),
            new State("garrison3", 8f, "Civs/Alanthor/Buildings/Garrison/Art/Alanthor_Garrison_lv3_Painted", "Civs/Alanthor/Buildings/Garrison/Garrison_Lvl3", new Vector3(0f, 2.18f, 7.14f)),
            new State("range1", 8f, "Civs/Alanthor/Buildings/ArcheryRange/Art/Alanthor_ArcheryRange_lv1_Painted", "Civs/Alanthor/Buildings/ArcheryRange/ArcheryRange_Lvl1"),
            new State("range2", 8f, "Civs/Alanthor/Buildings/ArcheryRange/Art/Alanthor_ArcheryRange_lv2_Painted", "Civs/Alanthor/Buildings/ArcheryRange/ArcheryRange_Lvl2"),
            new State("range3", 8f, "Civs/Alanthor/Buildings/ArcheryRange/Art/Alanthor_ArcheryRange_lv3_Painted", "Civs/Alanthor/Buildings/ArcheryRange/ArcheryRange_Lvl3"),
            new State("stable1", 8f, "Civs/Alanthor/Buildings/RoyalStable/Art/Alanthor_RoyalStable_lv1_Painted", "Civs/Alanthor/Buildings/RoyalStable/RoyalStable_Lvl1"),
            new State("stable2", 8f, "Civs/Alanthor/Buildings/RoyalStable/Art/Alanthor_RoyalStable_lv2_Painted", "Civs/Alanthor/Buildings/RoyalStable/RoyalStable_Lvl2"),
            new State("stable3", 8f, "Civs/Alanthor/Buildings/RoyalStable/Art/Alanthor_RoyalStable_lv3_Painted", "Civs/Alanthor/Buildings/RoyalStable/RoyalStable_Lvl3"),
            new State("siegeyard1", 8f, "Civs/Alanthor/Buildings/SiegeYard/Art/Alanthor_SiegeYard_lv1_Painted", "Civs/Alanthor/Buildings/SiegeYard/SiegeYard_Lvl1"),
            new State("siegeyard2", 8f, "Civs/Alanthor/Buildings/SiegeYard/Art/Alanthor_SiegeYard_lv2_Painted", "Civs/Alanthor/Buildings/SiegeYard/SiegeYard_Lvl2"),
            new State("siegeyard3", 8f, "Civs/Alanthor/Buildings/SiegeYard/Art/Alanthor_SiegeYard_lv3_Painted", "Civs/Alanthor/Buildings/SiegeYard/SiegeYard_Lvl3"),
            // The Battle Tower: the stone wall's parts on a plot of its own, equally tall at every level. Its shots leave from the axis of the turret.
            new State("battletower1", 4f, "Civs/Alanthor/Buildings/Tower/Art/Alanthor_BattleTower_lv1_Painted", "Civs/Alanthor/Buildings/Tower/Tower|Civs/Alanthor/Buildings/Tower/WatchTower_Lvl1", new Vector3(0f, 0f, 8.82f)),
            new State("battletower2", 4f, "Civs/Alanthor/Buildings/Tower/Art/Alanthor_BattleTower_lv2_Painted", "Civs/Alanthor/Buildings/Tower/WatchTower_Lvl2", new Vector3(0f, 0f, 8.82f)),
            new State("battletower3", 4f, "Civs/Alanthor/Buildings/Tower/Art/Alanthor_BattleTower_lv3_Painted", "Civs/Alanthor/Buildings/Tower/WatchTower_Lvl3", new Vector3(0f, 0f, 8.82f)),
            new State("guild1", 4f, "Civs/Alanthor/Buildings/Guild/Art/Alanthor_Guild_lv1_Painted", "Civs/Alanthor/Buildings/Guild/Guild_Lvl1"),
            new State("guild2", 4f, "Civs/Alanthor/Buildings/Guild/Art/Alanthor_Guild_lv2_Painted", "Civs/Alanthor/Buildings/Guild/Guild_Lvl2"),
            new State("guild3", 4f, "Civs/Alanthor/Buildings/Guild/Art/Alanthor_Guild_lv3_Painted", "Civs/Alanthor/Buildings/Guild/Guild_Lvl3"),
            new State("mine1", 4f, "Civs/Alanthor/Buildings/Mine/Art/Alanthor_Mine_lv1_Painted", "Civs/Alanthor/Buildings/Mine/Mine_Lvl1"),
            new State("mine2", 4f, "Civs/Alanthor/Buildings/Mine/Art/Alanthor_Mine_lv2_Painted", "Civs/Alanthor/Buildings/Mine/Mine_Lvl2"),
            new State("mine3", 4f, "Civs/Alanthor/Buildings/Mine/Art/Alanthor_Mine_lv3_Painted", "Civs/Alanthor/Buildings/Mine/Mine_Lvl3"),
            new State("veilmine1", 4f, "Civs/Alanthor/Buildings/VeilstoneMine/Art/Alanthor_VeilstoneMine_lv1_Painted", "Civs/Alanthor/Buildings/VeilstoneMine/VeilstoneMine_Lvl1"),
            new State("veilmine2", 4f, "Civs/Alanthor/Buildings/VeilstoneMine/Art/Alanthor_VeilstoneMine_lv2_Painted", "Civs/Alanthor/Buildings/VeilstoneMine/VeilstoneMine_Lvl2"),
            new State("veilmine3", 4f, "Civs/Alanthor/Buildings/VeilstoneMine/Art/Alanthor_VeilstoneMine_lv3_Painted", "Civs/Alanthor/Buildings/VeilstoneMine/VeilstoneMine_Lvl3"),
            new State("farm1", 4f, "Civs/Alanthor/Buildings/Farm/Art/Alanthor_Farm_lv1_Painted", "Civs/Alanthor/Buildings/Farm/Farm|Civs/Alanthor/Buildings/Farm/Farm_Lvl1"),
            new State("farm2", 4f, "Civs/Alanthor/Buildings/Farm/Art/Alanthor_Farm_lv2_Painted", "Civs/Alanthor/Buildings/Farm/Farm_Lvl2"),
            new State("farm3", 4f, "Civs/Alanthor/Buildings/Farm/Art/Alanthor_Farm_lv3_Painted", "Civs/Alanthor/Buildings/Farm/Farm_Lvl3"),
            new State("market", 6f, "Civs/Alanthor/Buildings/Market/Art/Alanthor_Market_Painted", "Civs/Alanthor/Buildings/Market/Market"),
            new State("templeal", 8f, "Civs/Alanthor/Buildings/TempleOfRidan/Art/Alanthor_TempleOfRidan_Painted", "Age0/Buildings/TempleOfRidan/TempleOfRidan#Alanthor"),
            // Age 0 builds this one too: the Vault is what ages a side up, and shows what is to come (Age_0.md, Age-up by landmark).
            new State("vaultal1", 8f, "Civs/Alanthor/Buildings/VaultOfAlmierra/Art/Alanthor_VaultOfAlmierra_lv1_Painted", "Age0/Buildings/VaultOfAlmierra/VaultOfAlmierra|Civs/Alanthor/Buildings/VaultOfAlmierra/VaultOfAlmierra_Lvl1"),
            new State("vaultal2", 8f, "Civs/Alanthor/Buildings/VaultOfAlmierra/Art/Alanthor_VaultOfAlmierra_lv2_Painted", "Civs/Alanthor/Buildings/VaultOfAlmierra/VaultOfAlmierra_Lvl2"),
            new State("vaultal3", 8f, "Civs/Alanthor/Buildings/VaultOfAlmierra/Art/Alanthor_VaultOfAlmierra_lv3_Painted", "Civs/Alanthor/Buildings/VaultOfAlmierra/VaultOfAlmierra_Lvl3"),
            // The buildings of Alanthor's sects, and the wards their Litharchs plant (one cell each): crystal in the colour of the sect.
            new State("stonehold", 8f, "Sects/Fortitude/Buildings/Stonehold/Art/Stonehold_Painted", "Sects/Fortitude/Buildings/Stonehold/Stonehold"),
            new State("reliquary", 8f, "Sects/Antiquity/Buildings/Reliquary/Art/Reliquary_Painted", "Sects/Antiquity/Buildings/Reliquary/Reliquary"),
            new State("mendinghall", 8f, "Sects/Renewal/Buildings/MendingHall/Art/MendingHall_Painted", "Sects/Renewal/Buildings/MendingHall/MendingHall"),
            new State("treasury", 8f, "Sects/Prosperity/Buildings/Treasury/Art/Treasury_Painted", "Sects/Prosperity/Buildings/Treasury/Treasury"),
            new State("wardcleanse", 2f, Cleanse + "Art/CleansingWard_Painted", Cleanse + "CleanseWardSystem@wardPrefab"),
            new State("wardheal", 2f, "Sects/Renewal/Abilities/HealingWard/Art/HealingWard_Painted", "Sects/Renewal/Abilities/HealingWard/RenewalHealingWard"),
            new State("wardlookout", 2f, "Sects/Antiquity/Abilities/CelestarLookout/Art/CelestarLookout_Painted", "Sects/Antiquity/Abilities/CelestarLookout/AntiquityCelestarLookout"),
            new State("wardbounty", 2f, "Sects/Prosperity/Abilities/BountyWard/Art/BountyWard_Painted", "Sects/Prosperity/Abilities/BountyWard/ProsperityBountyWard"),
            new State("wardrepair", 2f, "Sects/Fortitude/Abilities/RepairWard/Art/RepairWard_Painted", "Sects/Fortitude/Abilities/RepairWard/FortitudeRepairWard"),
            new State("warddrum", 2f, "Sects/War/Abilities/WarDrum/Art/WarDrum_Painted", "Sects/War/Abilities/WarDrum/WarWarDrum"),
            new State("wardember", 2f, "Sects/Ash/Abilities/EmberWard/Art/EmberWard_Painted", "Sects/Ash/Abilities/EmberWard/AshEmberWard"),
            new State("wardrust", 2f, "Sects/Ruin/Abilities/RustWard/Art/RustWard_Painted", "Sects/Ruin/Abilities/RustWard/RuinRustWard"),
            new State("wardgrudge", 2f, "Sects/Wrath/Abilities/GrudgeWard/Art/GrudgeWard_Painted", "Sects/Wrath/Abilities/GrudgeWard/WrathGrudgeWard"),
            new State("fe1", 10f, "Civs/Feraldis/Buildings/Fortress/Art/Feraldis_Fortress_lv1_Painted", "Civs/Feraldis/Buildings/Fortress/Fortress_Lvl1", Towers(5.7f)),
            new State("fe2", 10f, "Civs/Feraldis/Buildings/Fortress/Art/Feraldis_Fortress_lv2_Painted", "Civs/Feraldis/Buildings/Fortress/Fortress_Lvl2", Towers(5.7f)),
            new State("fe3", 10f, "Civs/Feraldis/Buildings/Fortress/Art/Feraldis_Fortress_lv3_Painted", "Civs/Feraldis/Buildings/Fortress/Fortress_Lvl3", Towers(5.7f)),
            new State("bloodhall1", 8f, "Civs/Feraldis/Buildings/WarHall/Art/Feraldis_HallOfBlood_lv1_Painted", "Civs/Feraldis/Buildings/WarHall/WarHall_Lvl1"),
            new State("bloodhall2", 8f, "Civs/Feraldis/Buildings/WarHall/Art/Feraldis_HallOfBlood_lv2_Painted", "Civs/Feraldis/Buildings/WarHall/WarHall_Lvl2"),
            new State("bloodhall3", 8f, "Civs/Feraldis/Buildings/WarHall/Art/Feraldis_HallOfBlood_lv3_Painted", "Civs/Feraldis/Buildings/WarHall/WarHall_Lvl3"),
            new State("arrowhall1", 8f, "Civs/Feraldis/Buildings/HallOfAxes/Art/Feraldis_HallOfArrows_lv1_Painted", "Civs/Feraldis/Buildings/HallOfAxes/HallOfAxes_Lvl1"),
            new State("arrowhall2", 8f, "Civs/Feraldis/Buildings/HallOfAxes/Art/Feraldis_HallOfArrows_lv2_Painted", "Civs/Feraldis/Buildings/HallOfAxes/HallOfAxes_Lvl2"),
            new State("arrowhall3", 8f, "Civs/Feraldis/Buildings/HallOfAxes/Art/Feraldis_HallOfArrows_lv3_Painted", "Civs/Feraldis/Buildings/HallOfAxes/HallOfAxes_Lvl3"),
            new State("wheelhall1", 8f, "Civs/Feraldis/Buildings/Pasture/Art/Feraldis_HallOfWheels_lv1_Painted", "Civs/Feraldis/Buildings/Pasture/RigYard_Lvl1"),
            new State("wheelhall2", 8f, "Civs/Feraldis/Buildings/Pasture/Art/Feraldis_HallOfWheels_lv2_Painted", "Civs/Feraldis/Buildings/Pasture/RigYard_Lvl2"),
            new State("wheelhall3", 8f, "Civs/Feraldis/Buildings/Pasture/Art/Feraldis_HallOfWheels_lv3_Painted", "Civs/Feraldis/Buildings/Pasture/RigYard_Lvl3"),
            new State("stonehall1", 8f, "Civs/Feraldis/Buildings/SiegeYard/Art/Feraldis_HallOfStones_lv1_Painted", "Civs/Feraldis/Buildings/SiegeYard/EngineWorks_Lvl1"),
            new State("stonehall2", 8f, "Civs/Feraldis/Buildings/SiegeYard/Art/Feraldis_HallOfStones_lv2_Painted", "Civs/Feraldis/Buildings/SiegeYard/EngineWorks_Lvl2"),
            new State("stonehall3", 8f, "Civs/Feraldis/Buildings/SiegeYard/Art/Feraldis_HallOfStones_lv3_Painted", "Civs/Feraldis/Buildings/SiegeYard/EngineWorks_Lvl3"),
            new State("slavehut1", 4f, "Civs/Feraldis/Buildings/SlavePens/Art/Feraldis_Hut_lv1_Painted", "Civs/Feraldis/Buildings/SlavePens/SlavePens_Lvl1"),
            new State("slavehut2", 4f, "Civs/Feraldis/Buildings/SlavePens/Art/Feraldis_Hut_lv2_Painted", "Civs/Feraldis/Buildings/SlavePens/SlavePens_Lvl2"),
            new State("slavehut3", 4f, "Civs/Feraldis/Buildings/SlavePens/Art/Feraldis_Hut_lv3_Painted", "Civs/Feraldis/Buildings/SlavePens/SlavePens_Lvl3"),
            new State("laborcamp1", 4f, "Civs/Feraldis/Buildings/WorkCamp/Art/Feraldis_LaborCamp_lv1_Painted", "Civs/Feraldis/Buildings/WorkCamp/WorkCamp_Lvl1"),
            new State("laborcamp2", 4f, "Civs/Feraldis/Buildings/WorkCamp/Art/Feraldis_LaborCamp_lv2_Painted", "Civs/Feraldis/Buildings/WorkCamp/WorkCamp_Lvl2"),
            new State("laborcamp3", 4f, "Civs/Feraldis/Buildings/WorkCamp/Art/Feraldis_LaborCamp_lv3_Painted", "Civs/Feraldis/Buildings/WorkCamp/WorkCamp_Lvl3"),
            new State("bloodmine1", 4f, "Civs/Feraldis/Buildings/Mine/Art/Feraldis_Mine_lv1_Painted", "Civs/Feraldis/Buildings/Mine/Mine_Lvl1"),
            new State("bloodmine2", 4f, "Civs/Feraldis/Buildings/Mine/Art/Feraldis_Mine_lv2_Painted", "Civs/Feraldis/Buildings/Mine/Mine_Lvl2"),
            new State("bloodmine3", 4f, "Civs/Feraldis/Buildings/Mine/Art/Feraldis_Mine_lv3_Painted", "Civs/Feraldis/Buildings/Mine/Mine_Lvl3"),
            new State("bloodtemple1", 8f, "Civs/Feraldis/Buildings/TempleOfRidan/Art/Feraldis_TempleOfRidan_Painted", "Age0/Buildings/TempleOfRidan/TempleOfRidan#Feraldis"),
            new State("crownkeep1", 12f, "Age0/Buildings/FiendstoneKeep/Art/FiendstoneKeep_Painted", "Age0/Buildings/FiendstoneKeep/FiendstoneKeep"),
            new State("bloodpool1", 8f, "Civs/Feraldis/Buildings/BloodPool/Art/Feraldis_BloodPool_Painted", "Civs/Feraldis/Buildings/BloodPool/BloodPool"),
            new State("greatforge1", 10f, "Civs/Feraldis/Buildings/GreatForge/Art/Feraldis_GreatForge_lv1_Painted", "Civs/Feraldis/Buildings/GreatForge/GreatForge_Lvl1|Civs/Feraldis/Buildings/GreatForge/GreatForge"),
            new State("greatforge2", 10f, "Civs/Feraldis/Buildings/GreatForge/Art/Feraldis_GreatForge_lv2_Painted", "Civs/Feraldis/Buildings/GreatForge/GreatForge_Lvl2"),
            new State("greatforge3", 10f, "Civs/Feraldis/Buildings/GreatForge/Art/Feraldis_GreatForge_lv3_Painted", "Civs/Feraldis/Buildings/GreatForge/GreatForge_Lvl3"),
            new State("shardmine1", 4f, "Civs/Feraldis/Buildings/VeilstoneMine/Art/Feraldis_VeilstoneMine_lv1_Painted", "Civs/Feraldis/Buildings/VeilstoneMine/Fer_VeilstoneMine_Lvl1"),
            new State("shardmine2", 4f, "Civs/Feraldis/Buildings/VeilstoneMine/Art/Feraldis_VeilstoneMine_lv2_Painted", "Civs/Feraldis/Buildings/VeilstoneMine/Fer_VeilstoneMine_Lvl2"),
            new State("shardmine3", 4f, "Civs/Feraldis/Buildings/VeilstoneMine/Art/Feraldis_VeilstoneMine_lv3_Painted", "Civs/Feraldis/Buildings/VeilstoneMine/Fer_VeilstoneMine_Lvl3"),
            // Feraldis' own look of the wall: one level, from the age-up on. No tower can be raised on it yet; its slot is filled all the same.
            new State("stakeseg1", 0f, "Civs/Feraldis/Buildings/Palisade/Art/Feraldis_Wall_Curtain_Painted", "Age0/Buildings/Wall/WallModuleArt@Feraldis/curtain"),
            new State("stakehub1", 0f, "Civs/Feraldis/Buildings/Palisade/Art/Feraldis_Wall_Hub_Painted", "Age0/Buildings/Wall/WallModuleArt@Feraldis/hub"),
            new State("stakegate1", 0f, "Civs/Feraldis/Buildings/Palisade/Art/Feraldis_Wall_Gate_Painted", "Age0/Buildings/Wall/WallModuleArt@Feraldis/gate"),
            new State("staketower1", 0f, "Civs/Feraldis/Buildings/Palisade/Art/Feraldis_Wall_Tower_Painted", "Age0/Buildings/Wall/WallModuleArt@Feraldis/tower"),
            // Of the four sects' buildings only the Muster Yard can be built so far; the others wait for theirs.
            new State("musteryard1", 8f, "Sects/War/Buildings/MusterYard/Art/MusterYard_Painted", "Sects/War/Buildings/MusterYard/MusterYard"),
            new State("ashpyre1", 8f, "Sects/Ash/Buildings/AshPyre/Art/AshPyre_Painted", "Sects/Ash/Buildings/AshPyre/AshPyre"),
            new State("brokenarch1", 8f, "Sects/Ruin/Buildings/Ruinworks/Art/Ruinworks_Painted", "Sects/Ruin/Buildings/Ruinworks/Ruinworks"),
            new State("chainaltar1", 8f, "Sects/Wrath/Buildings/ChainAltar/Art/ChainAltar_Painted", "Sects/Wrath/Buildings/ChainAltar/ChainAltar"),
            new State("templeru1", 8f, "Civs/Runai/Buildings/TempleOfRidan/Art/Runai_TempleOfRidan_Painted", "Age0/Buildings/TempleOfRidan/TempleOfRidan#Runai"),
            // Runai's smaller buildings; Trading Post, Mine and Sanctuary are built round a resource node, which stays in sight.
            new State("tradepost1", 4f, "Civs/Runai/Buildings/TradingPost/Art/Runai_TradingPost_lv1_Painted", "Civs/Runai/Buildings/TradingPost/TradingPost_Lvl1"),
            new State("tradepost2", 4f, "Civs/Runai/Buildings/TradingPost/Art/Runai_TradingPost_lv2_Painted", "Civs/Runai/Buildings/TradingPost/TradingPost_Lvl2"),
            new State("tradepost3", 4f, "Civs/Runai/Buildings/TradingPost/Art/Runai_TradingPost_lv3_Painted", "Civs/Runai/Buildings/TradingPost/TradingPost_Lvl3"),
            new State("pithead1", 4f, "Civs/Runai/Buildings/Mine/Art/Runai_Mine_lv1_Painted", "Civs/Runai/Buildings/Mine/Mine_Lvl1"),
            new State("pithead2", 4f, "Civs/Runai/Buildings/Mine/Art/Runai_Mine_lv2_Painted", "Civs/Runai/Buildings/Mine/Mine_Lvl2"),
            new State("pithead3", 4f, "Civs/Runai/Buildings/Mine/Art/Runai_Mine_lv3_Painted", "Civs/Runai/Buildings/Mine/Mine_Lvl3"),
            new State("sanctuary1", 4f, "Civs/Runai/Buildings/Sanctuary/Art/Runai_Sanctuary_lv1_Painted", "Civs/Runai/Buildings/Sanctuary/Sanctuary_Lvl1|Civs/Runai/Buildings/Sanctuary/Sanctuary"),
            new State("sanctuary2", 4f, "Civs/Runai/Buildings/Sanctuary/Art/Runai_Sanctuary_lv2_Painted", "Civs/Runai/Buildings/Sanctuary/Sanctuary_Lvl2"),
            new State("sanctuary3", 4f, "Civs/Runai/Buildings/Sanctuary/Art/Runai_Sanctuary_lv3_Painted", "Civs/Runai/Buildings/Sanctuary/Sanctuary_Lvl3"),
            new State("waystation1", 4f, "Civs/Runai/Buildings/Waystation/Art/Runai_Waystation_lv1_Painted", "Civs/Runai/Buildings/Waystation/Waystation_Lvl1", new Vector3(0f, 0.28f, 4.45f)),
            new State("waystation2", 4f, "Civs/Runai/Buildings/Waystation/Art/Runai_Waystation_lv2_Painted", "Civs/Runai/Buildings/Waystation/Waystation_Lvl2", new Vector3(0f, 0.28f, 5.7f)),
            new State("waystation3", 4f, "Civs/Runai/Buildings/Waystation/Art/Runai_Waystation_lv3_Painted", "Civs/Runai/Buildings/Waystation/Waystation_Lvl3", new Vector3(0f, 0.28f, 7.45f)),
            new State("routeguard1", 8f, "Civs/Runai/Buildings/RouteGuard/Art/Runai_RouteGuard_lv1_Painted", "Civs/Runai/Buildings/RouteGuard/RouteGuard_Lvl1"),
            new State("routeguard2", 8f, "Civs/Runai/Buildings/RouteGuard/Art/Runai_RouteGuard_lv2_Painted", "Civs/Runai/Buildings/RouteGuard/RouteGuard_Lvl2"),
            new State("routeguard3", 8f, "Civs/Runai/Buildings/RouteGuard/Art/Runai_RouteGuard_lv3_Painted", "Civs/Runai/Buildings/RouteGuard/RouteGuard_Lvl3"),
            new State("arrowyard1", 8f, "Civs/Runai/Buildings/Arrowyard/Art/Runai_Arrowyard_lv1_Painted", "Civs/Runai/Buildings/Arrowyard/Arrowyard_Lvl1|Civs/Runai/Buildings/Arrowyard/Arrowyard"),
            new State("arrowyard2", 8f, "Civs/Runai/Buildings/Arrowyard/Art/Runai_Arrowyard_lv2_Painted", "Civs/Runai/Buildings/Arrowyard/Arrowyard_Lvl2"),
            new State("arrowyard3", 8f, "Civs/Runai/Buildings/Arrowyard/Art/Runai_Arrowyard_lv3_Painted", "Civs/Runai/Buildings/Arrowyard/Arrowyard_Lvl3"),
            new State("grazing1", 8f, "Civs/Runai/Buildings/GrazingGrounds/Art/Runai_GrazingGrounds_lv1_Painted", "Civs/Runai/Buildings/GrazingGrounds/GrazingGrounds_Lvl1|Civs/Runai/Buildings/GrazingGrounds/GrazingGrounds"),
            new State("grazing2", 8f, "Civs/Runai/Buildings/GrazingGrounds/Art/Runai_GrazingGrounds_lv2_Painted", "Civs/Runai/Buildings/GrazingGrounds/GrazingGrounds_Lvl2"),
            new State("grazing3", 8f, "Civs/Runai/Buildings/GrazingGrounds/Art/Runai_GrazingGrounds_lv3_Painted", "Civs/Runai/Buildings/GrazingGrounds/GrazingGrounds_Lvl3"),
            new State("wagonworks1", 8f, "Civs/Runai/Buildings/SiegeWorkshop/Art/Runai_Wagonworks_lv1_Painted", "Civs/Runai/Buildings/SiegeWorkshop/Wagonworks_Lvl1|Civs/Runai/Buildings/SiegeWorkshop/SiegeWorkshop"),
            new State("wagonworks2", 8f, "Civs/Runai/Buildings/SiegeWorkshop/Art/Runai_Wagonworks_lv2_Painted", "Civs/Runai/Buildings/SiegeWorkshop/Wagonworks_Lvl2"),
            new State("wagonworks3", 8f, "Civs/Runai/Buildings/SiegeWorkshop/Art/Runai_Wagonworks_lv3_Painted", "Civs/Runai/Buildings/SiegeWorkshop/Wagonworks_Lvl3"),
            new State("crossing1", 8f, "Civs/Runai/Buildings/ThessarasCrossing/Art/Runai_ThessarasCrossing_Painted", "Age0/Buildings/ThessarasCrossing/ThessarasCrossing"),
            new State("ru1", 10f, "Civs/Runai/Buildings/Fortress/Art/Runai_Fortress_lv1_Painted", "Civs/Runai/Buildings/Fortress/Fortress_Lvl1", new Vector3(0.35f, 0.8f, 8.4f)),
            new State("ru2", 10f, "Civs/Runai/Buildings/Fortress/Art/Runai_Fortress_lv2_Painted", "Civs/Runai/Buildings/Fortress/Fortress_Lvl2", new Vector3(0.35f, 0.8f, 8.8f)),
            new State("ru3", 10f, "Civs/Runai/Buildings/Fortress/Art/Runai_Fortress_lv3_Painted", "Civs/Runai/Buildings/Fortress/Fortress_Lvl3", new Vector3(0.35f, 0.8f, 11.8f)),
            new State("house", 4f, "Age0/Buildings/Hut/Art/Hut_Age_0_Painted", "Age0/Buildings/Hut/Hut"),
            // The three that are built round a resource node, which stays in sight.
            new State("gatherer", 4f, "Age0/Buildings/GatherersHut/Art/GatherersHut_Age_0_Painted", "Age0/Buildings/GatherersHut/GatherersHut"),
            new State("ironpit", 4f, "Age0/Buildings/Mine/Art/Mine_Age_0_Painted", "Age0/Buildings/Mine/Mine"),
            new State("veilpit", 4f, "Age0/Buildings/VeilstoneMine/Art/VeilstoneMine_Age_0_Painted", "Age0/Buildings/VeilstoneMine/VeilstoneMine"),
            new State("barracks", 8f, "Age0/Buildings/Barracks/Barracks_Age_0_Painted", "Age0/Buildings/Barracks/Barracks"),
            new State("lookout", 4f, "Age0/Buildings/Lookout/Art/Lookout_Painted", "Age0/Buildings/Lookout/Lookout", new Vector3(0f, 0f, 4.6f)),
            new State("temple", 8f, "Age0/Buildings/TempleOfRidan/Art/TempleOfRidan_Age_0_Painted", "Age0/Buildings/TempleOfRidan/TempleOfRidan"),
            new State("vault", 8f, "Age0/Buildings/VaultOfAlmierra/Art/VaultOfAlmierra_Age_0_Painted"),                      // the people's own; the game shows vaultal1
            new State("palsection", 0f, Palisade + "Segment/Palisade_Curtain_L0_Painted", Palisade + "Segment/Palisade_Segment_lv0|Age0/Buildings/Palisade/PalisadeSegment"),
            new State("palhub", 0f, Palisade + "Hub/Palisade_Hub_L0_Painted", Palisade + "Hub/Palisade_Hub_lv0|Age0/Buildings/Palisade/Palisade"),
            new State("palgate", 0f, Palisade + "Gate/Palisade_Gate_L0_Painted", Palisade + "Gate/Palisade_Gate_lv0|Age0/Buildings/Wall/Gate/WallGate"),
            // The stone wall. What BuildingArtBinder.BindWalls gives the pieces' own SOs is what they get here.
            Piece("wallseg1", 1, "Segment", "segment,prefab", Stone + "WallSegment"),
            Piece("wallhub1", 1, "Hub", "hub", Stone + "WallHub"),
            Piece("walltower1", 1, "Tower", "tower,ballistaMount,trebuchetMount", Stone + "WallTower"),
            Piece("wallgate1", 1, "Gate", "gate"),
            Piece("wallseg2", 2, "Segment", "segment,prefab"),
            Piece("wallhub2", 2, "Hub", "hub"),
            Piece("walltower2", 2, "Tower", "tower"),
            Piece("wallgate2", 2, "Gate", "gate"),
            Piece("wallbal2", 2, "Ballista", "ballistaMount", Mounts + "BallistaEmplacement/BallistaEmplacement"),
            Piece("wallseg3", 3, "Segment", "segment,prefab"),
            Piece("wallhub3", 3, "Hub", "hub"),
            Piece("walltower3", 3, "Tower", "tower"),
            Piece("wallgate3", 3, "Gate", "gate"),
            Piece("wallbal3", 3, "Ballista", "ballistaMount"),
            Piece("wallcan3", 3, "Cannon", "trebuchetMount", Mounts + "TrebuchetEmplacement/TrebuchetEmplacement"),
        };

        /// <summary>How light each tile of the brushwork is on average: which way round the importer cut the sheet is found by looking.</summary>
        private static readonly float[] Means =
        {
            0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.300f, 0.279f, 0.185f, 0.158f,
            0.044f, 0.037f, 0.044f, 0.037f, 0.403f, 0.165f, 0.242f, 0.362f, 0.282f, 0.104f, 0.078f, 0.064f, 0.080f, 0.251f, 0.112f, 0.201f,
            0.236f, 0.503f, 0.503f, 0.503f, 0.503f, 0.503f, 0.503f, 0.503f,
        };

        private const string Menu = "Waning Border/Art/Painted Buildings/";

        [MenuItem(Menu + "1 Import Art And Build Prefabs")]
        public static void Build() => PaintedMapKit.Reported("Painted buildings", Report, Make);

        [MenuItem(Menu + "2 Use In The Game")]
        public static void Use() => PaintedMapKit.Reported("Painted buildings", Report, Bind);

        [MenuItem(Menu + "3 Go Back To The Models Of Before")]
        public static void GoBack() => PaintedMapKit.Reported("Painted buildings", Report, Unbind);

        // ─── 1: art ───────────────────────────────────────────────────────

        private static bool Make(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }
            int changed = ImportPictures();
            report.AppendLine($"import settings: {changed} picture(s) set");
            var brush = AssetDatabase.LoadAssetAtPath<Texture2DArray>(Picture("Painted Brushwork.png"));
            var pictures = AssetDatabase.LoadAssetAtPath<Texture2DArray>(Picture("Painted Pictures.png"));
            if (!Cut(brush, Means.Length, report) || pictures == null || pictures.depth != 16) { report.AppendLine("FAILED: the sheets did not arrive as they were painted"); return false; }

            MapAssetFolders.Ensure(Home + "/Materials");
            var cfg = Settings(brush, pictures, report);
            int made = 0;
            foreach (var state in States)
            {
                var model = Model(state.Id, report);
                if (model == null) return false;
                Prefab(state, model, brush, pictures, report);
                made++;
            }
            foreach (var machine in Machines)
            {
                var model = Model(machine.Id, report);
                if (model == null) return false;
                Prefab(machine, model, brush, pictures, report);
                made++;
            }
            report.AppendLine($"prefabs: {made}");
            Register(cfg);
            AssetDatabase.SaveAssets();
            ComponentConfig.Invalidate();
            return true;
        }

        private static string Picture(string file) => $"{Home}/Textures/{file}";

        /// <summary>The model of a file. One that came into the project before its importer did, or that could not be read, is
        /// imported once more, and what the importer says goes into the report.</summary>
        private static PaintedBuildingModel Model(string id, StringBuilder report)
        {
            string path = $"{Home}/Models/{id}.twbbuilding";
            var model = AssetDatabase.LoadAssetAtPath<PaintedBuildingModel>(path);
            if (model != null && model.body != null) return model;
            void Said(string text, string stack, LogType type)
            {
                if (type != LogType.Log) report.AppendLine($"  {type}: {text.Split('\n')[0]} | {(stack ?? "").Split('\n')[0]}");
            }
            Application.logMessageReceived += Said;
            try { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); }
            finally { Application.logMessageReceived -= Said; }
            model = AssetDatabase.LoadAssetAtPath<PaintedBuildingModel>(path);
            if (model != null && model.body != null) return model;
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            report.AppendLine($"FAILED: {id} did not arrive ({AssetImporter.GetAtPath(path)?.GetType().Name ?? "no importer"}, {(main != null ? main.GetType().Name : "nothing in it")})");
            return null;
        }

        private static int ImportPictures()
        {
            int changed = 0;
            changed += PaintedMapKit.ImportTexture(Picture("Painted Brushwork.png"), i => Sheet(i, 8, 5));
            changed += PaintedMapKit.ImportTexture(Picture("Painted Pictures.png"), i => Sheet(i, 4, 4));
            changed += PaintedMapKit.ImportTexture(Picture("Painted Fire.jpg"), i => Single(i, true, false));
            changed += PaintedMapKit.ImportTexture(Picture("Painted Smoke.jpg"), i => Single(i, false, false));
            changed += PaintedMapKit.ImportTexture(Picture("Painted Burnt Earth.png"), i => Single(i, true, true));
            return changed;
        }

        private static void Sheet(TextureImporter i, int columns, int rows)
        {
            i.textureShape = TextureImporterShape.Texture2DArray;
            var s = new TextureImporterSettings();
            i.ReadTextureSettings(s);
            s.flipbookColumns = columns;
            s.flipbookRows = rows;
            i.SetTextureSettings(s);
            i.sRGBTexture = true;
            i.alphaSource = TextureImporterAlphaSource.None;
            i.mipmapEnabled = true;
            PaintedMapKit.Tiled(i);
        }

        private static void Single(TextureImporter i, bool colour, bool alpha)
        {
            i.sRGBTexture = colour;
            i.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            i.alphaIsTransparency = alpha;
            i.wrapMode = TextureWrapMode.Clamp;
            i.filterMode = FilterMode.Trilinear;
            i.mipmapEnabled = true;
            i.maxTextureSize = 1024;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        /// <summary>Is every tile where the shader looks for it?</summary>
        private static bool Cut(Texture2DArray sheet, int tiles, StringBuilder report)
        {
            if (sheet == null || sheet.depth != tiles) { report.AppendLine($"FAILED: the brushwork has {(sheet != null ? sheet.depth : 0)} tiles, not {tiles}"); return false; }
            float off = 0f;
            int worst = 0;
            for (int i = 0; i < tiles; i++)
            {
                float d = Mathf.Abs(Light(sheet, i) - Means[i]);
                if (d > off) { off = d; worst = i; }
            }
            report.AppendLine($"brushwork: {tiles} tiles, lightness within {off:F3} (tile {worst})");
            return off < 0.035f;
        }

        private static float Light(Texture2DArray sheet, int slice)
        {
            var small = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var active = RenderTexture.active;
            var pixels = new Texture2D(64, 64, TextureFormat.RGBAFloat, false, true);
            try
            {
                Graphics.Blit(sheet, small, slice, 0);
                RenderTexture.active = small;
                pixels.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                float sum = 0f;
                foreach (var c in pixels.GetPixels()) sum += c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
                return sum / 4096f;
            }
            finally
            {
                RenderTexture.active = active;
                Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(small);
            }
        }

        // ─── Materials ────────────────────────────────────────────────────

        private static Material Mat(string name, string shader, System.Action<Material> references, System.Action<Material> numbers = null)
        {
            string path = $"{Home}/Materials/{name}.mat";
            var s = Shader.Find(shader);
            if (s == null) throw new System.InvalidOperationException("no shader " + shader);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, path);
                numbers?.Invoke(mat);
            }
            if (mat.shader != s) mat.shader = s;
            mat.enableInstancing = true;
            references?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Body(string name, string variant, Texture2DArray brush, Texture2DArray pictures, System.Action<Material> more = null)
            => Mat(name, "TWB/Buildings/Painted", m =>
            {
                m.SetTexture("_Brush", brush);
                m.SetTexture("_Pictures", pictures);
                foreach (var v in new[] { "_TWB_FALLING", "_TWB_CLOTH", "_TWB_RISING" })
                    if (v == variant) m.EnableKeyword(v); else m.DisableKeyword(v);
                // What stands is wound and thinned out for one side; what flies and falls shows both.
                m.SetFloat("_Cull", (float)(variant == null ? CullMode.Back : CullMode.Off));
                more?.Invoke(m);
            });

        // ─── The settings ─────────────────────────────────────────────────

        private static PaintedBuildingArtConfig Settings(Texture2DArray brush, Texture2DArray pictures, StringBuilder report)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<PaintedBuildingArtConfig>(ConfigPath);
            bool made = cfg == null;
            if (made)
            {
                cfg = ScriptableObject.CreateInstance<PaintedBuildingArtConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
                cfg.damagedBelow = 0.5f;
                cfg.criticalBelow = 0.2f;
                cfg.repairedAbove = 0.04f;
                cfg.catchUp = 2.4f;
                cfg.rubbleStays = 40f;
                cfg.rubbleSinks = 8f;
                cfg.lampsOnGround = 3;
                cfg.faintest = 0.012f;
            }
            cfg.standing = Body("Painted Building", null, brush, pictures);
            cfg.falling = Body("Painted Building Falling", "_TWB_FALLING", brush, pictures);
            cfg.cloth = Body("Painted Building Cloth", "_TWB_CLOTH", brush, pictures);
            cfg.rising = Body("Painted Building Rising", "_TWB_RISING", brush, pictures);
            var fire = AssetDatabase.LoadAssetAtPath<Texture2D>(Picture("Painted Fire.jpg"));
            cfg.flame = Mat("Painted Flame", "TWB/Buildings/Painted Flame", m => m.SetTexture("_FirePictures", fire));
            cfg.smoke = Mat("Painted Smoke", "TWB/Buildings/Painted Smoke", m => m.SetTexture("_SmokePictures", AssetDatabase.LoadAssetAtPath<Texture2D>(Picture("Painted Smoke.jpg"))));
            cfg.footing = Mat("Painted Footing", "TWB/Buildings/Painted Footing", m =>
            {
                m.SetTexture("_Brush", brush);
                m.SetTexture("_BurntMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Picture("Painted Burnt Earth.png")));
            });
            EditorUtility.SetDirty(cfg);
            report.AppendLine($"settings: {(made ? "made" : "kept as they were tuned")}");
            return cfg;
        }

        private static void Register(PaintedBuildingArtConfig cfg)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ComponentConfigCatalog>(CatalogPath);
            if (catalog == null || catalog.configs.Contains(cfg)) return;
            catalog.configs.Add(cfg);
            EditorUtility.SetDirty(catalog);
        }

        // ─── Prefabs ──────────────────────────────────────────────────────

        /// <summary>The model at its true size in the middle of its plot, looking along +Z, with the corners it stands on
        /// (BuildingAnchors): it is lifted until all of them are out of the ground, and what is under it shows on the low side.</summary>
        private static void Prefab(State state, PaintedBuildingModel model, Texture2DArray brush, Texture2DArray pictures, StringBuilder report)
        {
            string name = Path.GetFileNameWithoutExtension(state.Prefab);
            var root = new GameObject(name);
            try
            {
                var painted = root.AddComponent<PaintedBuilding>();
                painted.model = model;
                painted.body = Stands(root, state.Id, model, brush, pictures);
                if (model.flames != null)
                {
                    var fire = AssetDatabase.LoadAssetAtPath<Texture2D>(Picture("Painted Fire.jpg"));
                    painted.flames = Part(root, "Flames", model.flames, Mat("Painted " + state.Id + " Flames", "TWB/Buildings/Painted Flame", m =>
                    {
                        m.SetTexture("_FirePictures", fire);
                        m.SetTexture("_Pieces", model.pieces);
                    }), ShadowCastingMode.Off);
                }

                // The corners of its plot. A piece of a wall has none: WallModuleArt takes it as it is.
                float h = state.Plot * 0.5f;
                void Mark(string marker, float x, float z, float y = 0f)
                {
                    var t = new GameObject(marker).transform;
                    t.SetParent(root.transform, false);
                    t.localPosition = new Vector3(x, y, z);
                }
                if (h > 0f)
                {
                    Mark("N_corner", -h, -h);
                    Mark("E_corner", -h, h);
                    Mark("S_corner", h, h);
                    Mark("W_corner", h, -h);
                    Mark("NE_corner", -h, 0f);
                    Mark("SE_corner", 0f, h);
                    Mark("SW_corner", h, 0f);
                    Mark("NW_corner", 0f, -h);
                    Mark("Footprint_center", 0f, 0f);
                    Mark("Footprint", 0f, 0f);
                }
                foreach (var f in state.Fire) { var p = PaintedBuildingMesh.FromOwn(f); Mark(FirePoint, p.x, p.z, p.y); }

                Save(root, state.Prefab, model, report);
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>A machine turns by itself: it stands on a part of its own below the unit's root.</summary>
        private static void Prefab(Machine machine, PaintedBuildingModel model, Texture2DArray brush, Texture2DArray pictures, StringBuilder report)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(machine.Prefab));
            try
            {
                var engine = root.AddComponent<PaintedEngine>();
                var place = new GameObject("Machine");
                place.transform.SetParent(root.transform, false);
                engine.model = model;
                engine.place = place.transform;
                engine.body = Stands(place, machine.Id, model, brush, pictures);
                engine.laysBolts = machine.Bolts;
                engine.kick = machine.Kick;
                engine.looksUp = machine.LooksUp;
                engine.muzzle = machine.Muzzle;
                Save(root, machine.Prefab, model, report);
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>How many signs of a path the model carries (feraldis/kit_fh.py, sign). A site, a ghost and the icon show none of them; the
        /// game shows the one of the path the building follows (PaintedBuildingBody.Path).</summary>
        private static int Signs(string id) => id.StartsWith("bloodhall") || id.StartsWith("stonehall") ? 2 : id.StartsWith("arrowhall") || id.StartsWith("wheelhall") ? 3
            : id.StartsWith("crownkeep") ? 1 : id.StartsWith("bloodpool") ? 4 : id.StartsWith("greatforge") ? 8 : 0;      // which of them is seen when: PaintedSigns

        /// <summary>The model as it stands, in its own paint.</summary>
        private static MeshRenderer Stands(GameObject root, string id, PaintedBuildingModel model, Texture2DArray brush, Texture2DArray pictures)
            => Part(root, "Body", model.body, Body("Painted " + id, null, brush, pictures, m =>
            {
                m.SetTexture("_Pieces", model.pieces);
                m.SetFloat("_Top", model.top);
                m.SetFloat("_LampCount", Mathf.Min(model.lamps.Length, PaintedBuildingMesh.Lamps));
                m.SetVector("_Gaps", new Vector4((1 << Signs(id)) - 1, 0f, 0f, 0f));
            }), ShadowCastingMode.On);

        private static void Save(GameObject root, string path, PaintedBuildingModel model, StringBuilder report)
        {
            MapAssetFolders.Ensure(Path.GetDirectoryName(path).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            var b = model.body.bounds;
            report.AppendLine($"  {(saved ? "" : "FAILED ")}{root.name}: {model.body.GetIndexCount(0) / 3} triangles, {model.body.vertexCount} corners, {model.height:F1} m high, {b.size.x:F1} x {b.size.z:F1} m, {model.lamps.Length} lamps");
        }

        private static MeshRenderer Part(GameObject root, string name, Mesh mesh, Material material, ShadowCastingMode shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows;
            r.receiveShadows = shadows != ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        /// <summary>Where a building's shots leave from (BuildingFirePointBaker).</summary>
        public const string FirePoint = "Fire_point";

        // ─── 2 and 3: the game ────────────────────────────────────────────

        private static bool Bind(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }
            var before = File.Exists(BeforePath) ? File.ReadAllLines(BeforePath).ToList() : new List<string>();
            foreach (var (path, so, shots) in States.SelectMany(s => s.Owners.Select(o => (s.Prefab, o, s.Fire))).Concat(Machines.Select(m => (m.Prefab, m.Owner, new Vector3[0]))))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { report.AppendLine($"FAILED: {path} is not there; build the prefabs first"); return false; }
                if (!Slot(so, out var owner, out var slot, report)) return false;
                string was = slot.objectReferenceValue != null ? AssetDatabase.GetAssetPath(slot.objectReferenceValue) : "", shot = Written(owner.FindProperty("firePoints"));
                slot.objectReferenceValue = prefab;
                // The view stands 180 degrees round from the building (PresentationSpawnSystem).
                var fire = owner.FindProperty("firePoints");
                if (fire != null && shots.Length > 0) Write(fire, shots.Select(f => new Vector3(f.x, f.z, f.y)).ToArray());
                if (!owner.hasModifiedProperties) continue;
                if (!before.Any(l => l.StartsWith(so + "|"))) before.Add(so + "|" + was + "|" + shot);
                owner.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(owner.targetObject);
                report.AppendLine($"  {Path.GetFileNameWithoutExtension(so)}: {Path.GetFileNameWithoutExtension(was)} -> {prefab.name}");
            }
            File.WriteAllLines(BeforePath, before);
            AssetDatabase.ImportAsset(BeforePath);
            AssetDatabase.SaveAssets();
            WallModuleArt.Invalidate();
            return true;
        }

        private static bool Unbind(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }
            if (!File.Exists(BeforePath)) { report.AppendLine("nothing to go back to: the painted buildings are not in the game"); return true; }
            foreach (var line in File.ReadAllLines(BeforePath))
            {
                var p = line.Split('|');
                if (p.Length != 3 || !Slot(p[0], out var owner, out var slot, report)) continue;
                slot.objectReferenceValue = p[1].Length > 0 ? AssetDatabase.LoadAssetAtPath<GameObject>(p[1]) : null;
                var fire = owner.FindProperty("firePoints");
                if (fire != null) Write(fire, p[2].Split(';').Where(s => s.Length > 0).Select(Read).ToArray());
                owner.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(owner.targetObject);
                report.AppendLine($"  {Path.GetFileNameWithoutExtension(p[0])}: {Path.GetFileNameWithoutExtension(p[1])}");
            }
            AssetDatabase.SaveAssets();
            return true;
        }

        private static string Written(SerializedProperty points)
        {
            var all = new List<string>();
            for (int i = 0; points != null && i < points.arraySize; i++)
            {
                var v = points.GetArrayElementAtIndex(i).vector3Value;
                all.Add(string.Format(CultureInfo.InvariantCulture, "{0:R} {1:R} {2:R}", v.x, v.y, v.z));
            }
            return string.Join(";", all);
        }

        private static Vector3 Read(string written)
        {
            var v = written.Split(' ').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(v[0], v[1], v[2]);
        }

        private static void Write(SerializedProperty points, Vector3[] all)
        {
            points.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++) points.GetArrayElementAtIndex(i).vector3Value = all[i];
        }

        /// <summary>The model slot of a building's SO, a unit's, or one of a building's levels: all call it prefab. With #Culture behind
        /// the path it is the look that culture gives a building without levels (BuildingDefSO.culturePrefabs), with @slot the one of
        /// that name (WallLevelDefSO has one for every piece of the wall), with @Culture/piece that culture's own wall (WallModuleArt).</summary>
        private static bool Slot(string path, out SerializedObject owner, out SerializedProperty slot, StringBuilder report)
        {
            owner = null;
            slot = null;
            var at = path.Split(Marks);
            var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(at[0]);
            if (so != null)
            {
                owner = new SerializedObject(so);
                slot = at.Length == 1 ? owner.FindProperty("prefab") : path.Contains("@") ? at[1].Contains("/") ? WallOf(owner.FindProperty("cultureSets"), at[1].Split('/')) : owner.FindProperty(at[1]) : LookOf(owner.FindProperty("culturePrefabs"), at[1]);
            }
            if (slot != null) return true;
            report.AppendLine($"FAILED: {path} has no slot for a model");
            return false;
        }

        /// <summary>The machine that stands on an emplacement, and how high: for its picture. Null: this model is no emplacement.</summary>
        public static GameObject MachineOn(string id, out float up)
        {
            up = 0f;
            bool cannon = id.StartsWith("wallcan");
            if (!cannon && !id.StartsWith("wallbal") || id == "wallballista" || id == "wallcannon") return null;
            up = TheWaningBorder.Entities.WallShape.MountHeight((byte)(id[id.Length - 1] - '0'));
            return AssetDatabase.LoadAssetAtPath<GameObject>(Machines[cannon ? 1 : 0].Prefab);
        }

        /// <summary>The pictures of the machines themselves: the action that puts a new one in place shows it. The files that were
        /// written.</summary>
        public static IEnumerable<string> DrawMachines(StringBuilder log)
        {
            foreach (var machine in Machines)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(machine.Prefab);
                var unit = AssetDatabase.LoadAssetAtPath<TheWaningBorder.Data.UnitDefSO>(machine.Owner);
                if (prefab == null || unit == null) continue;
                string path = $"Assets/Resources/UI/Icons/Units/{unit.id}_L0.png";
                if (PaintedBuildingIcons.Draw(prefab, path, log)) yield return path;
            }
        }

        /// <summary>A piece of a culture's own wall; its set is made if there is none.</summary>
        private static SerializedProperty WallOf(SerializedProperty sets, string[] piece)
        {
            byte culture = piece[0] == "Feraldis" ? Cultures.Feraldis : piece[0] == "Runai" ? Cultures.Runai : Cultures.Alanthor;
            for (int i = 0; i < sets.arraySize; i++)
                if (sets.GetArrayElementAtIndex(i).FindPropertyRelative("culture").intValue == culture)
                    return sets.GetArrayElementAtIndex(i).FindPropertyRelative(piece[1]);
            sets.arraySize++;
            var set = sets.GetArrayElementAtIndex(sets.arraySize - 1);
            foreach (string part in new[] { "curtain", "hub", "gate", "tower", "ballistaMount", "trebuchetMount" })
                set.FindPropertyRelative(part).objectReferenceValue = null;
            set.FindPropertyRelative("culture").intValue = culture;
            return set.FindPropertyRelative(piece[1]);
        }

        private static SerializedProperty LookOf(SerializedProperty looks, string culture)
        {
            for (int i = 0; looks != null && i < looks.arraySize; i++)
            {
                var look = looks.GetArrayElementAtIndex(i);
                if (look.FindPropertyRelative("culture").stringValue == culture) return look.FindPropertyRelative("prefab");
            }
            return null;
        }
    }
}
