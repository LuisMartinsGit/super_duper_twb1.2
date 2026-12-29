// SkillLight.cs
// Draws the shapes of light the unit skills are made of (docs/Design/
// Art_Direction.md § 6.11): many copies of a few meshes, each mesh in as few
// draw calls as can be. Whoever has one to show adds it, every frame it is to
// be seen (UnitSkillVfx, ProjectileVisualSystem, AetherEngine); UnitSkillVfx
// draws them all at the end of the frame.
//
// There are no objects behind them: a battle has hundreds at once.
//
// Presentation only.

using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>The order of UnitSkillVfx.asset's shapes: append only.</summary>
    public enum SkillShape : byte
    {
        /// <summary>A ball of hexagon tiles, a metre from its middle.</summary>
        ParryShell,
        /// <summary>A curved wall of tiles, two metres wide and high; it stands at its foot.</summary>
        ChargeWall,
        TowerShield,
        Pavise,
        /// <summary>A sail of tiles that bends back over an engine; it stands at its foot.</summary>
        SiegeScreens,
        /// <summary>The bow wave before a rider.</summary>
        Prow,
        /// <summary>A blade that goes once round, a metre long.</summary>
        Sweep,
        /// <summary>A ring that runs out over the ground, a metre from its middle and a metre high.</summary>
        Wave,
        Orb,
        /// <summary>The light about an arrow.</summary>
        Glow,
        /// <summary>What draws in to a charge.</summary>
        Gather,
        /// <summary>A broken ring that turns, across its own Z.</summary>
        Ring,
        /// <summary>A ring with marks, as of a sight.</summary>
        Sight,
        /// <summary>The bolt of a charged shot.</summary>
        Lance,
        /// <summary>What breaks out of a muzzle, along its own Z.</summary>
        Flash,
        /// <summary>A real arrow, for those of a shower that only fall to be seen.</summary>
        Arrow,
        /// <summary>No light but its opposite: the shadow of an arrow on the ground.</summary>
        Streak,
        /// <summary>A cannon's shrapnel: needles out of one point, a metre long, along its own Z.</summary>
        Fan,
    }

    public static class SkillLight
    {
        private const int PerCall = 200;

        private static readonly int HowId = Shader.PropertyToID("_How"), WhoseId = Shader.PropertyToID("_Whose");

        private sealed class Batch
        {
            public readonly Matrix4x4[] At = new Matrix4x4[PerCall];
            public readonly Vector4[] How = new Vector4[PerCall], Whose = new Vector4[PerCall];
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
            public int Many;
            public float Reach;                 // metres from its middle to its farthest corner
            public Mesh Mesh;
            public RenderParams Params;
        }

        private static Batch[] _batches;
        private static UnitSkillVfxConfig _cfg;

        /// <summary>How many shapes were added since the last <see cref="Flush"/>. For the probes.</summary>
        public static int Added { get; private set; }
        public static int LastAdded { get; private set; }

        internal static UnitSkillVfxConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<UnitSkillVfxConfig>());

        /// <summary>
        /// One shape, for this frame. <paramref name="far"/>: how far along it is, 0..1 (what that means, its shader says).
        /// <paramref name="strong"/>: how bright. <paramref name="own"/>: a number of its own, 0..1.
        /// </summary>
        public static void Add(SkillShape shape, in Matrix4x4 at, float far, float strong, float own)
            => Add(shape, at, new Vector4(far, 0f, 0f, strong), new Vector4(own, 0f, 0f, 0f));

        /// <summary>The same for a shape of tiles: how much of it has come, how far it has flown apart, how lately it was
        /// struck, how strong it is; and its own number and, in its own x and z, where it was struck from.</summary>
        public static void Add(SkillShape shape, in Matrix4x4 at, Vector4 how, Vector4 whose)
        {
            if (how.w <= 0.004f || !Ready()) return;
            var b = _batches[(int)shape];
            if (b.Mesh == null) return;
            float scale = Mathf.Max(((Vector3)at.GetColumn(0)).magnitude, ((Vector3)at.GetColumn(1)).magnitude, ((Vector3)at.GetColumn(2)).magnitude);
            if (!ProceduralRigCulling.Visible(at.GetColumn(3), scale * b.Reach)) return;
            if (b.Many == PerCall) Draw(b);
            how.w *= _cfg.strength;
            b.At[b.Many] = at;
            b.How[b.Many] = how;
            b.Whose[b.Many++] = whose;
            Added++;
        }

        /// <summary>The shadow of an arrow: it is no light, and as dark as it is however strong the effects are.</summary>
        internal static void AddStreak(in Matrix4x4 at, float dark)
        {
            if (Cfg != null && _cfg.strength > 0f) Add(SkillShape.Streak, at, new Vector4(dark, 0f, 0f, 1f), Vector4.zero);
        }

        /// <summary>Draws what was added. Once a frame, after everything that adds.</summary>
        internal static void Flush()
        {
            LastAdded = Added;
            Added = 0;
            if (_batches == null) return;
            for (int i = 0; i < _batches.Length; i++) if (_batches[i].Many > 0) Draw(_batches[i]);
        }

        private static void Draw(Batch b)
        {
            b.Block.SetVectorArray(HowId, b.How);
            b.Block.SetVectorArray(WhoseId, b.Whose);
            b.Params.camera = TheWaningBorder.Core.PresentationState.GameplayCamera;
            Graphics.RenderMeshInstanced(b.Params, b.Mesh, 0, b.At, b.Many);
            b.Many = 0;
        }

        private static bool Ready()
        {
            if (_batches != null) return true;
            var cfg = Cfg;
            if (cfg == null || cfg.shapes == null || !SystemInfo.supportsInstancing) return false;
            var made = new Batch[System.Enum.GetValues(typeof(SkillShape)).Length];
            for (int i = 0; i < made.Length; i++)
            {
                var b = made[i] = new Batch();
                if (i >= cfg.shapes.Length || cfg.shapes[i].mesh == null || cfg.shapes[i].material == null)
                {
                    Debug.LogError("[UnitSkillVfx] UnitSkillVfx.asset has no " + (SkillShape)i);
                    continue;
                }
                b.Mesh = cfg.shapes[i].mesh;
                var box = b.Mesh.bounds;
                b.Reach = box.center.magnitude + box.extents.magnitude;
                b.Params = new RenderParams(cfg.shapes[i].material)
                {
                    worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f),      // what is out of sight was never added
                    shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = 0, matProps = b.Block,
                };
            }
            _batches = made;
            return true;
        }

        /// <summary>One of each, for one frame of that camera alone: the loading screen's. They are drawn instanced, which is
        /// another variant of their shaders than its stand-ins ask for.</summary>
        public static void WarmUp(Camera camera, Vector3 at, int layer)
        {
            if (!Ready()) return;
            foreach (var b in _batches)
            {
                if (b.Mesh == null) continue;
                b.At[0] = Matrix4x4.Translate(at);
                b.How[0] = new Vector4(0.5f, 0f, 0f, 1f);
                b.Whose[0] = Vector4.zero;
                b.Block.SetVectorArray(HowId, b.How);
                b.Block.SetVectorArray(WhoseId, b.Whose);
                var once = b.Params;
                once.camera = camera;
                once.layer = layer;
                Graphics.RenderMeshInstanced(once, b.Mesh, 0, b.At, 1);
            }
        }

        /// <summary>The asset has been given other shapes (the editor's author): look at it again.</summary>
        public static void Forget() { _batches = null; _cfg = null; }
    }
}
