// BoundTrialProbe.cs
// Drives the Bound Trial scenario from the Editor for checks and screenshots.
//
//   Waning Border > Debug > Bound Trial: Launch   (play mode, from any scene)
//   Waning Border > Debug > Bound Trial: Run Orders
//       runs Temp/bound-orders.txt, one order a line:
//         cam <x> <z> <zoom> [yaw]      holds the camera there until play stops
//         wave <0|1|2>      blood      restart
//         select <1-3>      slot <Arms|Armour|Relic>
//         fit <1-3> <slot> <binding id>        (the real rules: research, Forge, price)
//         research <binding id>
//         burn <1-3> <0|1>  relic <1-3>  move <1-3> <x> <z>
//         state             logs every Reaver
//         watch <1-3>       for 5 s logs the Rune of Rebuke: units inside, shots by side
//         ground <x> <z>    logs the blood there and how the ground is drawn

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Influence;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.EditorTools
{
    public static class BoundTrialProbe
    {
        const string Orders = "Temp/bound-orders.txt";

        [MenuItem("Waning Border/Debug/Bound Trial: Launch")]
        public static void Launch()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[BoundTrial] enter play mode first."); return; }
            SceneManager.LoadScene(ScenarioCatalog.Prepare(ScenarioType.BoundTrial));
        }

        [MenuItem("Waning Border/Debug/Bound Trial: Run Orders")]
        public static void Run()
        {
            var panel = Object.FindFirstObjectByType<BoundTrialPanel>();
            if (!EditorApplication.isPlaying || panel == null) { Debug.LogWarning("[BoundTrial] not running."); return; }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            foreach (string line in File.ReadAllLines(Orders))
            {
                var a = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (a.Length == 0) continue;
                string result = "ok";
                switch (a[0])
                {
                    case "cam":
                        // Held there: a cursor left at the screen edge would scroll the view away.
                        _follow = Entity.Null;
                        _pin = new Vector3(F(a[1]), 0f, F(a[2]));
                        CameraController.FocusOn(_pin, true);
                        EditorApplication.update -= Hold;
                        EditorApplication.update += Hold;
                        Rig("_targetZoom", F(a[3]));
                        if (a.Length > 4) Rig("_targetRotation", F(a[4]));
                        break;
                    case "follow":   // follow n zoom yaw
                        _follow = Unit(panel, a[1]);
                        EditorApplication.update -= Hold;
                        EditorApplication.update += Hold;
                        Rig("_targetZoom", F(a[2]));
                        Rig("_targetRotation", F(a[3]));
                        break;
                    case "wave": panel.SendWave(int.Parse(a[1])); break;
                    case "blood": panel.SpillBlood(); break;
                    case "restart": panel.Restart(); break;
                    case "select": panel.Select(Unit(panel, a[1])); break;
                    case "slot": panel.ShowSlot(Slot(a[1])); break;
                    case "research":
                        if (!BoundBindings.Research(em, Faction.Blue, BoundBindings.IndexOf(a[1]), out string r)) result = r;
                        break;
                    case "fit":
                        if (!BoundBindings.Fit(em, Unit(panel, a[1]), Slot(a[2]), BoundBindings.IndexOf(a[3]), out string w)) result = w;
                        break;
                    case "burn": BoundBindings.SetUnravel(em, Unit(panel, a[1]), a[2] == "1"); break;
                    case "relic":
                        if (!BoundBindings.CastRelic(em, Unit(panel, a[1]), out string c)) result = c;
                        break;
                    case "move":
                        CommandRouter.IssueAttackMove(em, Unit(panel, a[1]), TerrainUtility.SnapToTerrain(new float3(F(a[2]), 0f, F(a[3]))));
                        break;
                    case "glow":     // glow n value
                        var gl = em.GetComponentData<BoundGlow>(Unit(panel, a[1]));
                        gl.Value = F(a[2]);
                        em.SetComponentData(Unit(panel, a[1]), gl);
                        break;
                    case "red":      // health of every Red building
                        result = "";
                        using (var q = em.CreateEntityQuery(typeof(BuildingTag), typeof(Health), typeof(FactionTag)))
                        using (var all = q.ToEntityArray(Unity.Collections.Allocator.Temp))
                            foreach (var b in all)
                                if (em.GetComponentData<FactionTag>(b).Value == Faction.Red)
                                    result += em.GetComponentData<Health>(b).Value + "/" + em.GetComponentData<Health>(b).Max + " ";
                        break;
                    case "watch":
                        _watched = Unit(panel, a[1]);
                        _watchEnd = EditorApplication.timeSinceStartup + 5;
                        _watchNext = 0;
                        EditorApplication.update -= Watch;
                        EditorApplication.update += Watch;
                        break;
                    case "dry": BloodMap.Drain(0f, 0f, 170f); break;
                    case "state": result = State(em, panel.Reavers) + " | " + panel.Report(); break;
                    case "ground":
                        result = $"blood ready {BloodMap.Ready}, at {a[1]} {a[2]}: {BloodMap.SampleWorld(F(a[1]), F(a[2])):0.00}, mask live {InfluenceMaskTexture.Live}, "
                            + $"terrain material {UnityEngine.Terrain.activeTerrain.materialTemplate?.name} / {UnityEngine.Terrain.activeTerrain.materialTemplate?.shader?.name} on {Shader.GetGlobalFloat("_TWB_OverlaysEnabled")} st {Shader.GetGlobalVector("_TWB_MaskST")} "
                            + $"pixel {((Texture2D)Shader.GetGlobalTexture("_TWB_BloodMask")).GetPixelBilinear((F(a[1]) + 120f) / 240f, (F(a[2]) + 120f) / 240f)} terrain {UnityEngine.Terrain.activeTerrain.GetPosition()} {UnityEngine.Terrain.activeTerrain.terrainData.size} x{UnityEngine.Terrain.activeTerrains.Length}";
                        break;
                    default: result = "unknown order"; break;
                }
                Debug.Log($"[BoundTrial] {line}: {result}");
            }
        }

        static string State(EntityManager em, List<Entity> reavers)
        {
            string s = "";
            foreach (var e in reavers)
            {
                if (!em.Exists(e)) { s += "gone; "; continue; }
                var hp = em.GetComponentData<Health>(e);
                var g = em.GetComponentData<BoundGlow>(e);
                s += $"hp {hp.Value}/{hp.Max} burned {g.Burned:0} glow {g.Value:0.0}/{g.Max:0} +{g.Refill:0.0}-{g.Drain:0.0} stiff {g.Stiff} drink {g.Drinking} burn {g.Burning} dmg x{g.DamageMult:0.00} speed x{g.SpeedMult:0.00}; ";
            }
            return s;
        }

        static Entity _watched;
        static double _watchEnd, _watchNext;
        static void Watch()
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlaying || now > _watchEnd) { EditorApplication.update -= Watch; return; }
            if (now < _watchNext) return;
            _watchNext = now + 0.25;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            if (!em.Exists(_watched)) return;
            var at = em.GetComponentData<Unity.Transforms.LocalTransform>(_watched).Position;
            int inside = 0, red = 0, blue = 0, alive = 0, archers = 0;
            using (var q = em.CreateEntityQuery(typeof(UnitTag), typeof(Health), typeof(FactionTag), typeof(Unity.Transforms.LocalTransform)))
            using (var all = q.ToEntityArray(Unity.Collections.Allocator.Temp))
                foreach (var u in all)
                {
                    if (em.GetComponentData<Health>(u).Value <= 0 || em.GetComponentData<FactionTag>(u).Value != Faction.Red) continue;
                    alive++;
                    if (em.HasComponent<ArcherTag>(u)) archers += em.GetComponentData<Health>(u).Value;
                    if (math.distance(em.GetComponentData<Unity.Transforms.LocalTransform>(u).Position.xz, at.xz) <= 7f) inside++;
                }
            using (var q = em.CreateEntityQuery(typeof(Projectile)))
            using (var all = q.ToComponentDataArray<Projectile>(Unity.Collections.Allocator.Temp))
                foreach (var p in all) if (p.Faction == Faction.Red) red++; else blue++;
            Debug.Log($"[BoundTrial] watch: sphere {em.GetComponentData<BoundTimers>(_watched).RelicActive:0.00} s, hp {em.GetComponentData<Health>(_watched).Value}, red inside {inside} of {alive}, shots red {red} turned {blue}, archers' health {archers}");
        }

        static Vector3 _pin;
        static Entity _follow;
        static void Hold()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (EditorApplication.isPlaying && world != null && world.EntityManager.Exists(_follow))
                _pin = world.EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(_follow).Position;
            if (!EditorApplication.isPlaying) EditorApplication.update -= Hold;
            else if (Object.FindFirstObjectByType<CameraController>() != null) Rig("_targetPosition", _pin);
        }

        static void Rig(string field, object value)
            => typeof(CameraController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(Object.FindFirstObjectByType<CameraController>(), value);

        static Entity Unit(BoundTrialPanel p, string n) => p.Reavers[int.Parse(n) - 1];
        static BoundSlot Slot(string s) => (BoundSlot)System.Enum.Parse(typeof(BoundSlot), s);
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
