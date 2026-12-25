// BoundTrialDriver.cs
// Runs the Bound Trial (ScenarioType.BoundTrial, docs/Design/Feraldis_The_Bound.md):
// three Barrow Reavers beside a Great Forge, a field part-soaked in blood, and
// Red Alanthor waves sent from BoundTrialPanel. Wave results are shown on the
// panel and logged as "[BoundTrial]".

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Buildings;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Influence;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Bootstrap
{
    public sealed class BoundTrialDriver : MonoBehaviour
    {
        public const float FieldSize = 240f;

        // Layout, round the scenario's origin: Forge west, blood in the middle, Red east.
        private const string ForgeId = "Feraldis_GreatForge";
        private static readonly float3 ForgeAt = new float3(-34f, 0f, 0f);
        private static readonly float3 RedAt = new float3(52f, 0f, 0f);

        /// <summary>Something for the Rune Maul to break.</summary>
        private const string TargetId = "Barracks";
        private static readonly float3 TargetAt = new float3(44f, 0f, 30f);

        /// <summary>The blood already on the ground: x, z, radius.</summary>
        private static readonly Vector3[] Pools =
        {
            new Vector3(-6f, 9f, 7f), new Vector3(8f, -8f, 8f), new Vector3(20f, 8f, 6f), new Vector3(-12f, -12f, 5f),
        };

        private readonly List<Entity> _reavers = new List<Entity>();
        private Entity _target;
        private readonly List<Entity> _wave = new List<Entity>();
        private float2 _shift;
        private bool _bloodSpilled;
        private int _forgeLevel;
        private float _waveStarted;
        private int _waveSize;
        private string _report = "Select a Reaver, fit it beside the Forge, then send a wave.";

        public IReadOnlyList<Entity> Reavers => _reavers;
        public BoundTrialPanel Panel { get; private set; }

        /// <summary>Builds the trial; returns where the camera looks first.</summary>
        internal static float3 Spawn(EntityManager em)
        {
            FactionColors.SetFactionCulture(Faction.Blue, Cultures.Feraldis);
            FactionColors.SetFactionCulture(Faction.Red, Cultures.Alanthor);
            Alliances.SetTeam(Faction.Blue, 1);
            Alliances.SetTeam(Faction.Red, 2);
            // A finished age-up: blood frenzy asks for it.
            CultureConfig.RecordCulture(em, Faction.Blue, Cultures.Feraldis);
            CultureConfig.RecordCulture(em, Faction.Red, Cultures.Alanthor);
            FactionEconomy.Add(em, Faction.Blue, Cost.Of(iron: 5000, veilstone: 5000));
            BoundBindings.TrialForgeLevel = 1;
            BoundBindings.TrialVeilstoneTerritories = 2;

            BuildingFactory.Create(em, ForgeId, TerrainUtility.SnapToTerrain(ForgeAt), Faction.Blue);

            var d = new GameObject("BoundTrialDriver").AddComponent<BoundTrialDriver>();
            d.SpawnReavers(em);
            d.SpawnTarget(em);
            d.Panel = d.gameObject.AddComponent<BoundTrialPanel>();
            d.Panel.Reavers = d._reavers;
            d.Panel.SendWave = d.SendWave;
            d.Panel.SpillBlood = d.SpillBlood;
            d.Panel.Restart = d.Restart;
            d.Panel.Report = () => d._report;
            return new float3(-20f, 0f, 0f);
        }

        /// <summary>RecenterScenario moves the entities; this moves the layout.</summary>
        public void Shift(float dx, float dz) => _shift += new float2(dx, dz);

        private float3 At(float x, float z) => TerrainUtility.SnapToTerrain(new float3(x + _shift.x, 0f, z + _shift.y));

        private void SpawnReavers(EntityManager em)
        {
            _reavers.Clear();
            for (int i = 0; i < 3; i++)
            {
                var e = UnitFactory.Create(em, BarrowReaver.Id, At(ForgeAt.x + 11f, (i - 1) * 6f), Faction.Blue);
                em.SetComponentData(e, LocalTransform.FromPositionRotation(
                    em.GetComponentData<LocalTransform>(e).Position, quaternion.RotateY(math.PI * 0.5f)));
                _reavers.Add(e);
            }
            // The first is dressed; the other two are yours to fit.
            Dress(em, _reavers[0], "HookedAxes", "GravePlate", "WakingFury");
        }

        private void SpawnTarget(EntityManager em)
        {
            if (em.Exists(_target)) return;
            _target = BuildingFactory.Create(em, TargetId, At(TargetAt.x, TargetAt.z), Faction.Red);
            FactionBuildingLevels.Raise(em, Faction.Red, TargetId, 1);
            FactionBuildingLevels.ApplyToAll(em, Faction.Red, TargetId, 1);
        }

        private static void Dress(EntityManager em, Entity e, string arms, string armour, string relic)
            => em.SetComponentData(e, new BoundLoadout
            {
                Arms = BoundBindings.IndexOf(arms),
                Armour = BoundBindings.IndexOf(armour),
                Relic = BoundBindings.IndexOf(relic),
            });

        private void Update()
        {
            // The blood grid is sized on the first simulation ticks, not at spawn.
            if (!_bloodSpilled && BloodMap.Ready) { _bloodSpilled = true; SpillBlood(); }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            // The Forge itself follows the panel's level (a building never goes down).
            if (BoundBindings.TrialForgeLevel > _forgeLevel)
            {
                _forgeLevel = BoundBindings.TrialForgeLevel;
                FactionBuildingLevels.Raise(em, Faction.Blue, ForgeId, (byte)_forgeLevel);
                FactionBuildingLevels.ApplyToAll(em, Faction.Blue, ForgeId, (byte)_forgeLevel);
            }
            if (_waveSize == 0) return;

            int red = Count(em, _wave), ours = Count(em, _reavers);
            float t = SimClock.Now - _waveStarted;
            _report = $"Wave: {_waveSize - red} of {_waveSize} killed in {t:0} s. Reavers standing: {ours} of {_reavers.Count}.";
            if (red > 0 && ours > 0) return;
            TWBLog.Log($"[BoundTrial] {_report} {Describe(em)}");
            _waveSize = 0;
        }

        /// <summary>Health and Glow of every Reaver, for the log.</summary>
        public string Describe(EntityManager em)
        {
            string s = "";
            for (int i = 0; i < _reavers.Count; i++)
            {
                if (!em.Exists(_reavers[i])) { s += $"| {i + 1}: gone "; continue; }
                var hp = em.GetComponentData<Health>(_reavers[i]);
                var g = em.GetComponentData<BoundGlow>(_reavers[i]);
                s += $"| {i + 1}: hp {hp.Value}/{hp.Max} burned {g.Burned:0} glow {g.Value:0}/{g.Max:0}{(g.Stiff != 0 ? " stiff" : "")} ";
            }
            return s;
        }

        private static int Count(EntityManager em, List<Entity> units)
        {
            int n = 0;
            foreach (var e in units)
                if (em.Exists(e) && em.GetComponentData<Health>(e).Value > 0) n++;
            return n;
        }

        // ── what the panel asks for ───────────────────────────────────────

        public void SendWave(int size)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            int swords = size == 0 ? 20 : size == 1 ? 14 : 36;
            int archers = size == 0 ? 0 : size == 1 ? 8 : 16;
            int bolts = size == 0 ? 0 : size == 1 ? 6 : 12;
            if (Count(em, _wave) == 0) { _wave.Clear(); _waveSize = 0; _waveStarted = SimClock.Now; }
            Block(em, "Alanthor_Swordsman", swords, 0f);
            Block(em, "Alanthor_Archer", archers, 10f);
            Block(em, "Alanthor_Crossbowman", bolts, 16f);
            _waveSize += swords + archers + bolts;
            TWBLog.Log($"[BoundTrial] wave: {swords} swordsmen, {archers} archers, {bolts} crossbowmen. {Describe(em)}");
        }

        private void Block(EntityManager em, string id, int count, float back)
        {
            const int files = 10;
            const float gap = 1.8f;
            for (int i = 0; i < count; i++)
            {
                var p = At(RedAt.x + back + i / files * gap, (i % files - (files - 1) * 0.5f) * gap);
                var e = UnitFactory.Create(em, id, p, Faction.Red);
                _wave.Add(e);
                CommandRouter.IssueAttackMove(em, e, At(ForgeAt.x + 10f, (i % files - (files - 1) * 0.5f) * gap), CommandSource.AI);
            }
        }

        public void SpillBlood()
        {
            var rng = new Unity.Mathematics.Random(7u);
            foreach (var p in Pools)
                for (float a = 0f; a < p.z * p.z; a += 1.1f)
                {
                    var o = rng.NextFloat2Direction() * p.z * math.sqrt(rng.NextFloat());
                    BloodMap.AddBlood(At(p.x + o.x, p.y + o.y), 0.5f);
                }
        }

        public void Restart()
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            // Units die, never vanish: health to zero and DeathSystem does the rest.
            foreach (var list in new[] { _wave, _reavers })
                foreach (var e in list)
                {
                    if (!em.Exists(e)) continue;
                    if (em.HasComponent<BoundTimers>(e)) em.SetComponentData(e, new BoundTimers { Unbound = 1 });
                    var hp = em.GetComponentData<Health>(e);
                    hp.Value = 0;
                    em.SetComponentData(e, hp);
                }
            _wave.Clear();
            _waveSize = 0;
            SpawnReavers(em);
            SpawnTarget(em);
            SpillBlood();
            _report = "Three fresh Reavers stand by the Forge.";
        }
    }
}
