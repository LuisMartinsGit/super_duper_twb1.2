// PaintedActor.cs
// What a painted building that comes apart (PaintedBuildingFall) and one that
// goes up (PaintedBuildingRise) have in common (docs/Design/Art_Direction.md
// § 6.8): the meshes of its clip, the small texture that tells the shader how it
// is right now (TWBPaintedBuilding.hlsl, "this building now"), its lamps, the
// clocks of its machines, and the wear it takes over from the standing building:
// the owner's colour, the land, the slope, a level-up passing over it.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheWaningBorder.Rendering
{
    public abstract class PaintedActor
    {
        private struct Part { public MeshRenderer Renderer; public Material Own; }

        private static readonly int LiveId = Shader.PropertyToID("_Live"), PiecesId = Shader.PropertyToID("_Pieces");

        protected readonly GameObject Root;
        protected readonly PaintedBuildingClip Clip;
        /// <summary>The texels of _Live, Width in a row.</summary>
        protected readonly Color[] Now;
        protected readonly int Width;
        /// <summary>How long every machine has been working, seconds. The standing building's all go by Time.time.</summary>
        protected readonly float[] Run;
        protected readonly List<PaintedFooting.Lamp> Lamps = new List<PaintedFooting.Lamp>(40);

        /// <summary>A section of a wall follows the wall (PaintedBend); nothing for any other building.</summary>
        public Vector4 Bend;
        /// <summary>How far its doors are open, 0..1.</summary>
        public float Doors;

        private readonly Texture2D _live;
        private readonly float[] _rounds;
        private readonly List<Part> _parts = new List<Part>(2);
        private Material _like;
        private bool _waved;

        private static readonly Comparison<PaintedFooting.Lamp> Stronger = (a, b) => b.Strength.CompareTo(a.Strength);

        protected PaintedActor(Transform home, int layer, PaintedBuildingClip clip, string name, int width, int rows, float[] rounds, float running)
        {
            Clip = clip;
            Width = width;
            Now = new Color[width * rows];
            _live = PaintedBuildingMesh.Texels(name + " now", width, rows, Now, false);
            _rounds = rounds;
            Run = new float[rounds.Length];
            for (int j = 0; j < Run.Length; j++) Run[j] = running;
            Root = new GameObject(name) { layer = layer };
            Root.transform.SetParent(home, false);
        }

        /// <summary>A mesh of the clip with a material of its own.</summary>
        protected Material Add(string name, Mesh mesh, Material shared)
        {
            var go = new GameObject(name) { layer = Root.layer };
            go.transform.SetParent(Root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = shared;
            var own = r.material;
            own.SetTexture(PiecesId, Clip.Pieces);
            own.SetTexture(LiveId, _live);
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _parts.Add(new Part { Renderer = r, Own = own });
            return own;
        }

        public void MoveTo(Transform home) => Root.transform.SetParent(home, false);

        public void Show(bool there) { if (Root.activeSelf != there) Root.SetActive(there); }

        /// <summary>Takes over what the standing building wears. A level-up's wave may dress this one itself, or only the standing
        /// building it was put in the place of; then the wave is followed.</summary>
        public void Wear(Material like, bool anew)
        {
            if (like == null) return;
            bool wave = PaintedBuildingArt.Waves(like);
            if (!anew && like == _like && !wave && !_waved) return;
            _like = like;
            _waved = wave;
            foreach (var part in _parts)
            {
                if (part.Renderer == null) continue;
                var worn = part.Renderer.sharedMaterial;
                PaintedBuildingArt.CopyWear(like, part.Own);
                if (worn == part.Own) PaintedBuildingArt.CopyWave(like, worn);
                else if (worn != null) PaintedBuildingArt.CopyWear(like, worn);
            }
        }

        /// <summary>A ward pulses (PaintedBuildingBody.Beat).</summary>
        public void Beat(Vector4 beat)
        {
            foreach (var part in _parts) if (part.Renderer != null) PaintedBuildingArt.SetBeat(part.Renderer.sharedMaterial, beat);
        }

        /// <summary>What it wears right now: its own material, or a wave's copy of it.</summary>
        public Material Worn => _parts.Count > 0 && _parts[0].Renderer != null ? _parts[0].Renderer.sharedMaterial : null;

        /// <summary>The strongest lamps into the first two rows, as many as the shader looks at. Returns how many.</summary>
        protected int WriteLamps(float there)
        {
            Lamps.Sort(Stronger);
            int n = Mathf.Min(Lamps.Count, PaintedBuildingMesh.Lamps);
            for (int i = 0; i < n; i++)
            {
                var l = Lamps[i];
                Now[i] = new Color(l.Place.x, l.Place.y, l.Place.z, l.Reach);
                Now[Width + i] = new Color(l.Light.x * there, l.Light.y * there, l.Light.z * there, 0f);
            }
            Now[2 * Width] = new Color(0f, Doors, 0f, 0f);
            for (int j = 0; j < Run.Length; j++) Now[2 * Width + j] = new Color(Run[j], Doors, 0f, 0f);
            return n;
        }

        protected void Send()
        {
            _live.SetPixelData(Now, 0);
            _live.Apply(false, false);
        }

        /// <summary>Before the standing building takes over again every machine has to go with the one clock its machines go by: a
        /// little faster or slower for a while. True once all of them do.</summary>
        protected bool FallIn(float dt)
        {
            bool all = true;
            for (int j = 0; j < Run.Length; j++)
            {
                float round = _rounds[j], off = Mathf.Repeat(Time.time - Run[j] - dt + round * 0.5f, round) - round * 0.5f;
                float step = Mathf.Clamp(off, -0.6f * dt, 0.6f * dt);
                Run[j] += dt + step;
                if (Mathf.Abs(off - step) > 1e-3f) all = false;
            }
            return all;
        }

        public virtual void Destroy()
        {
            foreach (var part in _parts) if (part.Own != null) Object.Destroy(part.Own);
            if (Root != null) Object.Destroy(Root);
            Object.Destroy(_live);
        }

        // ─── Small sums both of them do ───────────────────────────────────

        internal static float Soft(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Where something of the building's own space is in the world.</summary>
        protected Vector3 World(in Matrix4x4 at, Vector3 own) => at.MultiplyPoint3x4(PaintedBuildingMesh.FromOwn(PaintedBend.Follow(Bend, own)));

        protected void Burn(in Matrix4x4 at, in PaintedFallData.Card card, Vector3 foot, float size)
            => PaintedAir.Add(new PaintedAir.Flame { Place = World(at, foot), Width = card.Width * size, Height = card.Height * size, Picture = card.Picture, Mirror = card.Mirror, Glow = card.Glow });

        /// <summary>A puff of dust some seconds after it was thrown up.</summary>
        protected void Throw(in Matrix4x4 at, in PaintedFallData.Dust d, float since, Vector3 colour, float there, Vector4 ground)
        {
            if (since <= 0f || since >= d.Lives) return;
            float k = since / d.Lives, thick = d.Thick * Mathf.Min(1f, since / 0.14f) * Mathf.Pow(1f - k, 1.15f) * there;
            if (thick < 0.004f) return;
            float e = (1f - Mathf.Exp(-since / 0.9f)) * 0.9f, w = d.From + (d.To - d.From) * (1f - Mathf.Exp(-since / 0.70f));
            var p = new Vector3(d.Place.x + d.Way.x * e, d.Place.y + d.Way.y * e, d.Place.z + d.Way.z * e + w * 0.10f);
            PaintedAir.Add(new PaintedAir.Puff
            {
                Place = World(at, p), Size = w, Turn = d.Turn + since * 0.10f * d.Mirror, Mirror = d.Mirror, Picture = d.Picture,
                Height = p.z - (ground.x * p.x + ground.y * p.y + ground.z),
                Colour = new Vector4(colour.x, colour.y, colour.z, 2f + Mathf.Min(0.999f, thick)),
            });
        }
    }
}
