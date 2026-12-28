// CurseCreatures.cs
// Draws the curse's three creatures (docs/Design/Art_Direction.md § 6.13), once a frame, after
// the views have been put in their places:
//
//   what each is doing      CurseCreatureView (.Acts: by which clock, and its light)
//   where its parts are     CurseCreaturePoses, mixed on the worker threads for those in sight
//   what they throw         CurseCreatures.Shots.cs: every dart and ball is the projectile the
//                           simulation flies; ProjectileVisualSystem leaves them alone
//   what links them         CurseCreatures.Links.cs: the light between Crystallings, the point
//                           Veilstingers shoot at, the shot that leaps on
//   what that leaves        CurseAir and CurseLights
//
// The creatures themselves are ordinary renderers, one each: culling, shadows and the fog of
// war treat them like everybody else. Nothing else here is an object.
//
// Presentation only: it reads the simulation and writes nothing.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Audio;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.Core.Settings;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    [DefaultExecutionOrder(500)]
    public sealed partial class CurseCreatures : MonoBehaviour
    {
        /// <summary>A creature this far out of sight may still throw its shadow into it, metres.</summary>
        private const float ShadowReach = 9f;

        // What a motion over the others moves: the Veilstinger's neck and all it carries, the Godsplinter's prisms.
        private static readonly string[][] Upper =
        {
            new string[0], new[] { "NeckA" }, new[] { "Turret0", "Turret1", "Turret2", "Turret3", "Turret4" },
        };

        private static CurseCreaturesConfig _asset;

        internal CurseCreaturesConfig Cfg { get; private set; }
        internal CurseCreatureMoves[] Moves { get; private set; }
        internal CurseCreaturePoses Poses { get; private set; }
        internal CurseAir Air { get; private set; }

        private readonly List<int> _rows = new List<int>();

        /// <summary>For the probes: how many creatures were posed last, how many sheets of light were drawn, how long it took on the main thread (ms).</summary>
        public static int LastPosed { get; private set; }
        public static int LastLights { get; private set; }
        public static double LastMs { get; private set; }

        private static CurseCreaturesConfig Asset => _asset != null ? _asset : (_asset = ComponentConfig.Require<CurseCreaturesConfig>());

        /// <summary>For the loading screen (EffectWarmUp). The light has no mesh and is drawn from a buffer: it is not among them.</summary>
        internal static void WarmUp(List<Material> meshed)
        {
            if (Asset == null) return;
            foreach (var kind in Asset.kinds) meshed.Add(kind.material);
            meshed.Add(Asset.dartPaint);
            meshed.Add(Asset.greatPaint);
            meshed.Add(Asset.burstPaint);
            meshed.Add(Asset.chipPaint);
        }

        private void OnEnable()
        {
            // A match without a screen has nobody to show them to.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) { enabled = false; return; }
            Cfg = Asset;
            if (Cfg == null) { enabled = false; return; }
            if (Cfg.kinds == null || Cfg.kinds.Length != Upper.Length)
            {
                Debug.LogError("[CurseCreatures] CurseCreatures.asset has not its three creatures. Run Waning Border > Art > Curse Creatures: Import Art.");
                enabled = false;
                return;
            }
            Moves = new CurseCreatureMoves[Cfg.kinds.Length];
            for (int i = 0; i < Moves.Length; i++) Moves[i] = new CurseCreatureMoves(Cfg.kinds[i].moves);
            Poses = new CurseCreaturePoses(Moves, Upper);
            Air = new CurseAir(Cfg);
            Listen(true);
        }

        private void OnDisable()
        {
            Listen(false);
            Poses?.Dispose();
            Air?.Lights.Dispose();
            Poses = null;
            Air = null;
        }

        private void LateUpdate()
        {
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            // A replay that is being wound forward shows nothing of what it passes.
            if (ReplaySession.FastForwarding) { Forget(); return; }
            double began = Time.realtimeSinceStartupAsDouble;
            var em = world.EntityManager;
            float dt = Time.deltaTime;

            var all = CurseCreatureView.All;
            for (int i = 0; i < all.Count; i++) all[i].Follow(em, this, dt);

            Poses.Clear();
            _rows.Clear();
            for (int i = 0; i < all.Count; i++)
                _rows.Add(all[i].Ready && ProceduralRigCulling.Visible(all[i].At, ShadowReach) ? Poses.Ask(all[i].Pose()) : 0);
            Poses.Run();
            bool eye = ProceduralRigCulling.TryGetCameraPosition(out var from);
            float close = Cfg.detailWithin * Cfg.detailWithin;
            for (int i = 0; i < all.Count; i++)
            {
                int row = _rows[i];
                all[i].Show(row, row > 0 ? Poses.Gathered(row) : 0f, 1f);
                if (row > 0) all[i].Shine(this, !eye || (all[i].At - from).sqrMagnitude < close);
            }

            LinkUp(em, dt, eye, from, close);
            Fly(em, dt);
            Air.Step(dt);
            Air.Draw();

            LastPosed = 0;
            for (int i = 0; i < _rows.Count; i++) if (_rows[i] > 0) LastPosed++;
            LastLights = Air.Lights.LastDrawn;
            LastMs = (Time.realtimeSinceStartupAsDouble - began) * 1000.0;
        }

        /// <summary>One breaks out of the ground before one's eyes.</summary>
        internal void Hatch(CurseCreatureView who, float big)
        {
            Air.Hatch(who.At, big);
            GameSounds.PlayAt(Sfx.CreatureRises, who.At);
            if (who.kind == CurseCreatureKind.Godsplinter) Shake(who.At, 0.7f);
        }

        internal void Shake(Vector3 at, float how)
        {
            if (Cfg.shake > 0f) SimSignals.Shake(at, how * Cfg.shake, Cfg.shakeWithin);
        }

        private void Forget()
        {
            Air.Clear();
            _shots.Clear();
            _groups.Clear();
            _bolts.Clear();
            ChainLights.Clear();
        }
    }
}
