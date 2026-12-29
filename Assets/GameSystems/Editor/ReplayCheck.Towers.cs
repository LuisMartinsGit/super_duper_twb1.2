// ReplayCheck.Towers.cs
// What no computer player does (Unification_Decisions_2026-10-03.md, 149 and 150). The order
//         towers <s>             (before "match") at that second three Watch Towers and a Vault stand
//                                before blue's capital. The towers are made into Battle Towers one after
//                                the other, 10 s apart, while soldiers of red's come at them; the Vault gets
//                                a part of its first bar every 10 s, and once a few men too few for the next.
//                                A save asked for is made while one of the towers is being made over
// It happens in the match and in every replay of it at the same tick, as in
// ReplayCheck.Skills.cs.

using System.Text;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.World.Terrain;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        static float _towersAt;

        static readonly ComponentType[] QT_Wooden = { typeof(LookoutTag), typeof(FactionTag), typeof(LocalTransform) },
            QT_Battle = { typeof(WatchTowerTag), typeof(FactionTag), typeof(LocalTransform) },
            QT_Vault = { typeof(VaultStorage), typeof(FactionTag), typeof(LocalTransform) };
        static CachedEntityQuery QC_Wooden, QC_Battle, QC_Vault;

        static void Towers(float at)
        {
            _towersAt = at;
            LockstepManager.Hashed += TowersTick;
            _back.Add(() => { LockstepManager.Hashed -= TowersTick; _towersAt = 0f; });
        }

        static void TowersTick(int tick)
        {
            int past = tick / LockstepTiming.TicksPerSecond - (int)_towersAt;
            if (past < 0 || past > 70) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            em.CompleteAllTrackedJobs();
            using var capitals = InOrder(em, QC_Capitals.Get(em, QT_Capitals), Ours);
            if (capitals.Length == 0) { if (past == 0) Say("towers: blue has no capital"); return; }
            float3 from = em.GetComponentData<LocalTransform>(capitals[0]).Position;
            float3 at = from + math.normalizesafe(-new float3(from.x, 0f, from.z)) * 34f;
            float3 P(float x, float z)
            {
                var p = at + new float3(x, 0f, z);
                return TerrainUtility.SnapToTerrain(new float3(math.round(p.x / 2f) * 2f, 0f, math.round(p.z / 2f) * 2f));
            }

            if (past == 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    var e = BuildingFactory.Create(em, i < 3 ? "Lookout" : "VaultOfAlmierra", i < 3 ? P(-12 + 12 * i, 0) : P(0, -12), Ours);
                    if (em.HasComponent<UnderConstruction>(e)) em.RemoveComponent<UnderConstruction>(e);
                }
                FactionEconomy.Add(em, Ours, Cost.Of(supplies: 3000, iron: 5000, veilstone: 3000));
                Say($"towers: they stand at ({at.x:F0}, {at.z:F0}) at {SimClock.Now:F1} s");
            }
            if (past % 10 == 1 && past < 30)
            {
                // The one next in line that is not being made over yet.
                using var wooden = InOrder(em, QC_Wooden.Get(em, QT_Wooden), Ours);
                foreach (var w in wooden)
                    if (!UpgradeBuildingCommandHelper.IsUpgradeQueued(em, w)) { UpgradeBuildingCommandHelper.ApplyDirect(em, w); break; }
            }
            if (past % 10 == 2)
            {
                using var vaults = InOrder(em, QC_Vault.Get(em, QT_Vault), Ours);
                if (vaults.Length > 0)
                    CommandRouter.VaultTransferDirect(em, vaults[0], 2, past == 32 ? 299 : 300, true);
            }
            if (past % 10 == 3 && past < 50)
                for (int i = 0; i < 6; i++)
                    Lasting(em, UnitFactory.Create(em, "Spearman", P(-8 + 3f * i, 16), Theirs), 900);
            if (past % 10 == 9) Say(TowersNow(em));
        }

        /// <summary>Is one of them being made over?</summary>
        static bool Converting()
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            using var wooden = InOrder(em, QC_Wooden.Get(em, QT_Wooden), Ours);
            foreach (var w in wooden) if (TransientState.Active<BuildingUpgrading>(em, w)) return true;
            return false;
        }

        static string TowersNow(EntityManager em)
        {
            var to = new StringBuilder($"towers at {SimClock.Now:F1} s:");
            using var wooden = InOrder(em, QC_Wooden.Get(em, QT_Wooden), Ours);
            using var battle = InOrder(em, QC_Battle.Get(em, QT_Battle), Ours);
            using var vaults = InOrder(em, QC_Vault.Get(em, QT_Vault), Ours);
            foreach (var w in wooden)
                to.Append($" [wooden, {em.GetComponentData<Health>(w).Value} hp{(TransientState.Active<BuildingUpgrading>(em, w) ? $", {em.GetComponentData<BuildingUpgrading>(w).Progress:F1} s done" : "")}]");
            foreach (var b in battle) to.Append($" [battle, {em.GetComponentData<Health>(b).Value} hp]");
            foreach (var v in vaults)
            {
                var s = em.GetComponentData<VaultStorage>(v);
                int level = VaultBars.LevelOf(em, v);
                to.Append($"; a Vault holds {s.Fill0} {s.Fill1} {s.Fill2} {s.Fill3} and pays {VaultBars.IncomePerMinute(s, level, 2)} iron a minute");
            }
            return to.ToString();
        }
    }
}
