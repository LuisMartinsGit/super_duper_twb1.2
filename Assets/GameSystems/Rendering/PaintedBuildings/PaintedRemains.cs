// PaintedRemains.cs
// What is left of a painted building (docs/Design/Art_Direction.md § 6.8). It
// takes over what there was to see of it the moment it is destroyed, plays its
// collapse to the end, and lies there: for a while, and then the ground takes it.
// The rubble of a keystone stays until the building stands again (KeystoneRubble,
// shown by FortressRubbleVisual), and the old stones of a fortress for good.
//
// A site on top of it sweeps it up as the work goes on (PaintedBuildingRise). A
// site that is destroyed itself just sinks away in its dust.
//
// The wreck of a machine lies on the platform of its tower (OnPlatform). There is
// no ground there to take it: it is carried off piece by piece. When the tower
// falls, it falls with it.
//
// Presentation only.

using System.Collections.Generic;
using TheWaningBorder.Buildings;
using TheWaningBorder.World.FogOfWar;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedRemains : MonoBehaviour
    {
        private const float LookEvery = 0.4f;
        public const float SamePlace = 1f;                  // metres
        private const float SweptBack = 0.09f;              // of the work, each second, when a site on top of it is gone

        private static readonly List<PaintedRemains> _all = new List<PaintedRemains>();

        private PaintedBuildingBody _shown;
        private bool _site;                                 // it was never finished: it sinks at once
        private bool _keystone, _leaves, _inSight = true;
        private float _lain, _gone, _nextLook;
        private float _swept = -1f, _sweptLast;
        private PaintedBuildingFall.Way _way;
        private Vector2 _wave;
        private Vector3 _stood;

        private Entity _platform;                           // it lies on this one
        private bool _aloft;
        private float _drops = -1f, _carried;               // seconds since its tower gave way; how far it has been carried off, 0..1
        private bool _whole;                                // it goes down with its tower, and breaks when that does
        private float _sought;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => _all.Clear();

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);
        private void OnDestroy() => _shown?.Destroy();

        /// <summary>The building falls: from now on this shows it.</summary>
        public static PaintedRemains Of(PaintedBuildingBody shown, Transform view) => Of(shown, view, true);

        private static PaintedRemains Of(PaintedBuildingBody shown, Transform view, bool breaks)
        {
            if (shown.Rises && !shown.IsSite) shown.Raised();
            var made = Make(shown.Model, view.position, view.rotation, view.lossyScale);
            made._shown = shown;
            made._site = made._leaves = shown.IsSite;
            shown.MoveTo(made.transform);
            if (!made._site && breaks) shown.Become(PaintedBuildingFall.Rubble, false);
            made._whole = !made._site && !breaks;
            return made;
        }

        /// <summary>A machine is destroyed on its platform, or goes down with it.</summary>
        public static PaintedRemains OnPlatform(PaintedBuildingBody shown, Transform view, Entity platform)
        {
            bool goesDown = GoesDown(platform);
            var made = Of(shown, view, !goesDown);
            made._platform = platform;
            made._aloft = true;
            if (goesDown) made._drops = 0f;
            return made;
        }

        /// <summary>That tower has lost its last strength, or is gone.</summary>
        private static bool GoesDown(Entity platform)
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return false;
            var em = world.EntityManager;
            return platform == Entity.Null || !em.Exists(platform) || em.HasComponent<BuildingCollapseState>(platform);
        }

        private const float GivesWay = 0.55f;               // seconds from the first stone of the tower to its platform
        private const float OnHeap = 0.5f;                  // metres: it comes to lie on what is left of the tower
        private const float Seeks = 0.3f;                   // seconds till what is left of the tower must be there

        /// <summary>A tower that was whole breaks where it stands before it comes down.</summary>
        private bool TowerStands(float dt)
        {
            foreach (var r in _all)
                if (r != this && r._shown != null && !r._aloft && Flat(r._stood, _stood) < SamePlace) return !r._shown.Falls && !r._shown.CannotFall;
            _sought += dt;
            return _sought < Seeks;
        }

        /// <summary>Down with the tower.</summary>
        private void Drop(float dt)
        {
            float ground = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(_stood.x, _stood.z) + OnHeap;
            if (_stood.y <= ground || _drops <= 0f && TowerStands(dt)) return;
            if (_whole) _shown.Become(PaintedBuildingFall.Rubble, false);
            _whole = false;
            float was = Mathf.Max(0f, _drops - GivesWay);
            _drops += dt;
            float now = Mathf.Max(0f, _drops - GivesWay);
            _stood.y = Mathf.Max(ground, _stood.y - 4.9f * (now * now - was * was));
            transform.position = _stood;
            if (_stood.y <= ground) _aloft = false;         // now the ground may take it
        }

        private static PaintedRemains Make(PaintedBuildingModel model, Vector3 at, Quaternion turned, Vector3 scale)
        {
            var go = new GameObject("Remains " + model.id);
            go.transform.SetPositionAndRotation(at, turned);
            go.transform.localScale = scale;
            var made = go.AddComponent<PaintedRemains>();
            made._stood = at;
            return made;
        }

        /// <summary>The remains a building of this kind goes up on: its own, at its own place. Every fortress stands on the same old
        /// stones.</summary>
        public static PaintedRemains At(Vector3 place, string id)
        {
            foreach (var r in _all)
                if (r._shown != null && !r._leaves && Flat(r._stood, place) < SamePlace && PaintedBuildingModel.Rebuilds(id, r._shown.Model.id)) return r;
            return null;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>
        /// The remains that show a keystone's rubble: those of the building that fell there, or laid down now, when it fell
        /// before anybody saw it. False: that building is not a painted one. heap is null while there is nothing to show yet.
        /// </summary>
        public static bool Show(EntityManager em, Entity rubble, out GameObject heap)
        {
            heap = null;
            var what = em.GetComponentData<KeystoneRubble>(rubble);
            var stands = em.GetComponentData<LocalTransform>(rubble);
            Vector3 at = stands.Position;
            PaintedRemains here = null;
            foreach (var r in _all)
                if (r._shown != null && !r._leaves && Flat(r._stood, at) < SamePlace) here = r;
            if (here == null)
            {
                if (!PresentationSpawnSystem.ResolveFinishedVisual(em, what.BuildingId.ToString(), what.Owner, out var prefab, out _) || prefab == null) return false;
                var painted = prefab.GetComponent<PaintedBuilding>();
                if (painted == null || painted.model == null || PaintedBuildingArt.Config == null) return false;
                // For a player who has not seen it fall it still stands there; and it may only just be about to fall.
                if (!InSight(at) || PaintedBuilding.StandsAt(at)) return true;
                Quaternion turned = (Quaternion)stands.Rotation * Quaternion.Euler(0f, 180f, 0f);
                at.y = BuildingAnchors.For(prefab).GroundY(at, turned, 1f, at.y);
                here = Make(painted.model, at, turned, Vector3.one);
                here._shown = new PaintedBuildingBody(here.transform, painted.model, null, null);
                here._shown.Own(FactionColors.Get(what.Owner));
                here._shown.Become(PaintedBuildingFall.Rubble, true);
                here._shown.Stand();
            }
            here._keystone = true;
            heap = here.gameObject;
            return true;
        }

        /// <summary>The keystone stands again, or its owner is out of the match. False: these are no painted remains.</summary>
        public static bool LetGo(GameObject heap)
        {
            var r = heap != null ? heap.GetComponent<PaintedRemains>() : null;
            if (r == null) return false;
            r._keystone = false;
            if (r._swept >= PaintedBuildingBody.Swept) Destroy(heap);
            return true;
        }

        /// <summary>A site goes up on top of it; called every frame by the building that does (PaintedBuildingBody).</summary>
        public void Sweep(float progress, float since, PaintedBuildingFall.Way way, Vector2 wave)
        {
            _swept = progress;
            _sweptLast = Time.time;
            _way = way;
            _wave = wave;
            _shown?.Sweep(progress, since, way, wave);
        }

        private void LateUpdate()
        {
            var cfg = PaintedBuildingArt.Config;
            if (_shown == null || cfg == null) return;
            float dt = Time.deltaTime;
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + LookEvery;
                _inSight = InSight(_stood);
                if (_aloft && _drops < 0f && GoesDown(_platform)) _drops = 0f;
                // Whatever is built over it that is no rebuilding of it pushes it into the ground.
                if (!_leaves && _swept < 0f && _shown.Lies && PaintedBuilding.StandsOn(_stood, _shown.Model.body.bounds.extents.x, _shown.Model.id)) _leaves = true;
            }
            if (_drops >= 0f) Drop(dt);
            if (_swept >= 0f && Time.time - _sweptLast > 0.3f)
            {
                // The site is gone, or finished.
                if (_swept >= 0.99f && !_keystone) { Destroy(gameObject); return; }
                if (_swept < 0.99f)
                {
                    _swept = Mathf.Min(_swept, 1.1f * PaintedBuildingBody.Swept) - SweptBack * dt;
                    _shown.Sweep(_swept, 1.1f * Mathf.Max(0f, _swept) / PaintedBuildingBody.Swept, _way, _wave);
                }
            }
            if (!_leaves && !_keystone && !_shown.Model.HasRuin && _swept < 0f && _shown.Lies)
            {
                _lain += dt;
                _leaves = _lain > cfg.rubbleStays;
            }
            if (_shown.CannotFall) _leaves = true;
            if (_leaves && _aloft && !_shown.CannotFall)
            {
                _carried += dt / Mathf.Max(0.5f, cfg.rubbleSinks);
                if (_carried >= 1f) { Destroy(gameObject); return; }
                _shown.Sweep(_carried * PaintedBuildingBody.Swept, _carried * cfg.rubbleSinks, PaintedBuildingFall.Way.CarriedOff, new Vector2(0f, 0.02f));
            }
            else if (_leaves)
            {
                _gone += dt / (_site ? 1.7f : Mathf.Max(0.5f, cfg.rubbleSinks));
                if (_gone >= 1f) { Destroy(gameObject); return; }
                float deep = _site || _shown.CannotFall ? _shown.Model.height : _shown.HeightOfRubble + 0.6f;
                transform.position = _stood + Vector3.down * (deep * _gone * (_site ? _gone : 1f));
            }
            _shown.Tick(dt, _inSight, _leaves ? Mathf.Clamp01(1f - 1.6f * _gone) : 1f);
        }

        /// <summary>The player looking at the screen sees that place now.</summary>
        private static bool InSight(Vector3 place)
        {
            var fog = FogOfWarManager.Instance;
            var viewer = GameSettings.ViewFaction;
            return fog == null || viewer == null || fog.IsVisible(viewer.Value, place);
        }
    }
}
