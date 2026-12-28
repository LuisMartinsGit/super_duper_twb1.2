// FeraldisSectsVfx.cs
// What lasts of the Feraldis sects' powers (docs/Design/Sects.md § 6), shown where
// it is: flames on burning ground (whoever lit it), the smoke of an Ashen Veil,
// marks on units alight, under Final Hour or walking the Pyre, and the chains of
// One Chain; the heroes' part is in FeraldisSectsVfx.Heroes.cs. Fire and smoke are PaintedAir's, as those
// of a burning building. The landing of each power is SectPowerVfx's. Presentation only.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.World.Terrain;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    public sealed partial class FeraldisSectsVfx : MonoBehaviour
    {
        private static FeraldisSectsVfxConfig _cfg;
        private static FeraldisSectsVfxConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<FeraldisSectsVfxConfig>());

        private EntityQuery _fire, _smoke, _alight, _hour, _walk, _chained;
        private EntityManager _queryOwner;

        /// <summary>Where the flames or puffs of one patch of ground stand, and since when it is shown.</summary>
        private sealed class Patch { public Vector3[] Places; public float Since; public int Frame; }
        private readonly Dictionary<Entity, Patch> _patches = new();
        private readonly List<Entity> _gone = new();

        private readonly List<LineRenderer> _links = new();
        private readonly List<(int group, float angle, Vector3 at)> _ring = new();
        private readonly Dictionary<int, (Vector3 sum, int n)> _middles = new();
        private Material _chainMaterial;

        void Update()
        {
            var cfg = Cfg;
            if (cfg == null) return;
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            if (_queryOwner != em || _fire == default)
            {
                _fire = new EntityQueryBuilder(Allocator.Temp).WithAll<BurningGround, LocalTransform>().Build(em);
                _smoke = new EntityQueryBuilder(Allocator.Temp).WithAll<SmokeCloud, LocalTransform>().Build(em);
                _alight = new EntityQueryBuilder(Allocator.Temp).WithAll<AshBurn, UnitTag>().Build(em);
                _hour = new EntityQueryBuilder(Allocator.Temp).WithAll<FinalHour, UnitTag>().Build(em);
                _walk = new EntityQueryBuilder(Allocator.Temp).WithAll<PyreWalker, UnitTag>().Build(em);
                _chained = new EntityQueryBuilder(Allocator.Temp).WithAll<Chained, UnitTag>().Build(em);
                HeroQueries(em);
                _queryOwner = em;
            }
            Fires(em, cfg);
            Clouds(em, cfg);
            Forget();
            Burning(_alight, cfg, 3);
            Burning(_walk, cfg, 4);
            Hours(cfg);
            Chains(em, cfg);
            Heroes(em, cfg);
        }

        private static bool Seen(Vector3 at)
        {
            var fog = FogOfWarManager.Instance;
            var viewer = GameSettings.ViewFaction;
            return fog == null || viewer == null || fog.IsVisible(viewer.Value, at);
        }

        /// <summary>A die that always falls the same for the same piece.</summary>
        private static float Die(int i, float turn) => Mathf.Repeat(i * 0.618034f + turn, 1f);

        private Patch PatchOf(Entity e, Vector3 at, float radius, float spacing, int most)
        {
            if (!_patches.TryGetValue(e, out var patch))
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(4f * radius * radius / (spacing * spacing)), 1, most);
                patch = new Patch { Places = new Vector3[n], Since = Time.time };
                float turn = e.Index * 0.7f;
                // Evenly strewn, as a sunflower has its seeds, and none in a row.
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2.39996f + turn, d = n == 1 ? 0f : Mathf.Min(radius, radius * Mathf.Sqrt((i + 0.5f) / n) + (Die(i, turn) - 0.5f) * spacing * 0.6f);
                    var p = at + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                    p.y = TerrainUtility.SnapToTerrain(p).y;
                    patch.Places[i] = p;
                }
                _patches[e] = patch;
            }
            patch.Frame = Time.frameCount;
            return patch;
        }

        private void Forget()
        {
            _gone.Clear();
            foreach (var kv in _patches) if (kv.Value.Frame != Time.frameCount) _gone.Add(kv.Key);
            foreach (var e in _gone) _patches.Remove(e);
        }

        private static float Strength(Patch patch, float left, FeraldisSectsVfxConfig cfg)
            => Mathf.Clamp01(Mathf.Min(Time.time - patch.Since, left) / cfg.fadeSeconds);

        private void Fires(EntityManager em, FeraldisSectsVfxConfig cfg)
        {
            if (_fire.IsEmpty) return;
            using var ents = _fire.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                Vector3 at = em.GetComponentData<LocalTransform>(e).Position;
                if (!Seen(at)) continue;
                var ground = em.GetComponentData<BurningGround>(e);
                var patch = PatchOf(e, at, ground.Radius, cfg.flameSpacing, cfg.flamesPerFire);
                float strong = Strength(patch, ground.TimeRemaining, cfg);
                for (int i = 0; i < patch.Places.Length; i++)
                {
                    float die = Die(i, e.Index * 0.31f), size = strong * (0.6f + 0.8f * die);
                    PaintedAir.Add(new PaintedAir.Flame
                    {
                        Place = patch.Places[i], Width = cfg.flameSize.x * size, Height = cfg.flameSize.y * size,
                        Picture = die * 16f, Mirror = (i & 1) == 0 ? 1f : -1f, Glow = cfg.flameGlow,
                    });
                    if (i % cfg.hazeEvery != 0) continue;
                    var c = cfg.hazeColour;
                    float sway = Time.time * 0.3f + die * 6.283f;
                    PaintedAir.Add(new PaintedAir.Puff
                    {
                        Place = patch.Places[i] + new Vector3(Mathf.Sin(sway) * 0.5f, 0.35f, Mathf.Cos(sway) * 0.5f),
                        Size = cfg.hazeSize * (0.7f + 0.6f * die), Turn = sway * 0.5f, Mirror = 1f, Picture = Mathf.Floor(die * 16f),
                        Height = 0.6f, Glow = cfg.hazeGlow * strong, Colour = new Vector4(c.r, c.g, c.b, c.a * strong),
                    });
                }
            }
        }

        private void Clouds(EntityManager em, FeraldisSectsVfxConfig cfg)
        {
            if (_smoke.IsEmpty) return;
            using var ents = _smoke.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                Vector3 at = em.GetComponentData<LocalTransform>(e).Position;
                if (!Seen(at)) continue;
                var cloud = em.GetComponentData<SmokeCloud>(e);
                var patch = PatchOf(e, at, cloud.Radius - cfg.puffSize * 0.4f, cfg.puffSpacing, cfg.puffsPerCloud);
                float strong = Strength(patch, cloud.TimeRemaining, cfg);
                for (int i = 0; i < patch.Places.Length; i++)
                {
                    float die = Die(i, e.Index * 0.31f), sway = Time.time * 0.25f + die * 6.283f, high = 0.8f + die * 1.6f;
                    var c = cfg.puffColour;
                    PaintedAir.Add(new PaintedAir.Puff
                    {
                        Place = patch.Places[i] + new Vector3(Mathf.Sin(sway) * 0.8f, high, Mathf.Cos(sway) * 0.8f),
                        Size = cfg.puffSize * (0.75f + 0.5f * die), Turn = sway * 0.4f, Mirror = (i & 1) == 0 ? 1f : -1f,
                        Picture = Mathf.Floor(die * 16f), Height = high, Colour = new Vector4(c.r, c.g, c.b, c.a * strong),
                    });
                }
            }
        }

        /// <summary>A few flames that go round the unit's feet.</summary>
        private void Burning(EntityQuery units, FeraldisSectsVfxConfig cfg, int flames)
        {
            if (units.IsEmpty) return;
            using var ents = units.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                if (!VfxSpawn.TryVisibleView(e, out var view)) continue;
                float tall = Mathf.Min(HeightOf(e, view), 4f), wide = tall * 0.25f;
                for (int i = 0; i < flames; i++)
                {
                    float die = Die(i, e.Index * 0.31f), a = i * 6.283f / flames + e.Index;
                    PaintedAir.Add(new PaintedAir.Flame
                    {
                        Place = view.transform.position + new Vector3(Mathf.Cos(a) * wide, 0f, Mathf.Sin(a) * wide),
                        Width = tall * cfg.unitFlame.x, Height = tall * cfg.unitFlame.y * (0.7f + 0.6f * die),
                        Picture = die * 16f, Mirror = (i & 1) == 0 ? 1f : -1f, Glow = cfg.flameGlow,
                    });
                }
            }
        }

        /// <summary>A red haze that rises from whoever cannot fall.</summary>
        private void Hours(FeraldisSectsVfxConfig cfg)
        {
            if (_hour.IsEmpty) return;
            using var ents = _hour.ToEntityArray(Allocator.Temp);
            var c = cfg.hourColour;
            foreach (var e in ents)
            {
                if (!VfxSpawn.TryVisibleView(e, out var view)) continue;
                float tall = Mathf.Min(HeightOf(e, view), 4f);
                for (int i = 0; i < 4; i++)
                {
                    float up = Mathf.Repeat(Time.time * 0.6f + i * 0.25f + e.Index * 0.31f, 1f), a = i * 1.571f + e.Index;
                    PaintedAir.Add(new PaintedAir.Puff
                    {
                        Place = view.transform.position + new Vector3(Mathf.Cos(a) * tall * 0.2f, tall * (0.15f + up), Mathf.Sin(a) * tall * 0.2f),
                        Size = tall * (0.35f + 0.35f * up), Turn = a + up, Mirror = 1f, Picture = (i * 5 + e.Index) & 15,
                        Height = tall * (0.3f + up), Glow = 0.35f * (1f - up), Colour = new Vector4(c.r, c.g, c.b, c.a * Mathf.Sin(up * 3.1416f)),
                    });
                }
            }
        }

        private readonly Dictionary<Entity, float> _heights = new();
        private float HeightOf(Entity e, GameObject view)
        {
            if (_heights.TryGetValue(e, out float h)) return h;
            if (_heights.Count > 512) _heights.Clear();
            return _heights[e] = VfxSpawn.Height(view);
        }

        /// <summary>Every group drawn as one ring, from each unit to the next round its middle.</summary>
        private void Chains(EntityManager em, FeraldisSectsVfxConfig cfg)
        {
            int used = HeroLinks(em, cfg);
            if (!_chained.IsEmpty)
            {
                _ring.Clear(); _middles.Clear();
                using var ents = _chained.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    if (!VfxSpawn.TryVisibleView(e, out var view)) continue;
                    int g = em.GetComponentData<Chained>(e).Group;
                    var at = view.transform.position + Vector3.up;
                    _middles.TryGetValue(g, out var m);
                    _middles[g] = (m.sum + at, m.n + 1);
                    _ring.Add((g, 0f, at));
                }
                for (int i = 0; i < _ring.Count; i++)
                {
                    var (g, _, at) = _ring[i];
                    var off = at - _middles[g].sum / _middles[g].n;
                    _ring[i] = (g, Mathf.Atan2(off.z, off.x), at);
                }
                _ring.Sort((a, b) => a.group != b.group ? a.group.CompareTo(b.group) : a.angle.CompareTo(b.angle));
                for (int i = 0, first = 0; i < _ring.Count; i++)
                {
                    if (_ring[i].group != _ring[first].group) first = i;
                    bool last = i + 1 == _ring.Count || _ring[i + 1].group != _ring[i].group;
                    int size = _middles[_ring[i].group].n;
                    if (size < 2 || (last && size == 2)) continue;
                    var to = last ? _ring[first].at : _ring[i + 1].at;
                    Link(cfg, used++, _ring[i].at, to, cfg.chainSag);
                }
            }
            for (int i = used; i < _links.Count; i++) if (_links[i].enabled) _links[i].enabled = false;
        }

        private void Link(FeraldisSectsVfxConfig cfg, int i, Vector3 from, Vector3 to, float sag)
        {
            if (i == _links.Count) _links.Add(NewLink(cfg));
            var line = _links[i];
            line.enabled = true;
            for (int k = 0; k < line.positionCount; k++)
            {
                float t = k / (line.positionCount - 1f);
                line.SetPosition(k, Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t)));
            }
        }

        private LineRenderer NewLink(FeraldisSectsVfxConfig cfg)
        {
            if (_chainMaterial == null)
                _chainMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")) { color = cfg.chainColour };
            var go = new GameObject("One Chain link");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = _chainMaterial;
            line.widthMultiplier = cfg.chainWidth;
            line.positionCount = 9;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        void OnDestroy()
        {
            if (_chainMaterial != null) Destroy(_chainMaterial);
        }
    }
}
