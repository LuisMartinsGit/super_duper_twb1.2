// PaintedBuilding.cs
// One painted building in the game (docs/Design/Art_Direction.md § 6.8). Sits on
// the root of its prefab, finds out what building it is the view of, and tells
// what there is to see of it (PaintedBuildingBody): how far its work is, how badly
// it is hurt, that it falls. What falls is handed on to PaintedRemains, because
// this view is gone two seconds later.
//
// It does nothing on a placement ghost or a plan: those have no building behind
// them, or one that is only wished for. And nothing changes on a building out of
// the player's sight (LastSeenBuildings).
//
// Presentation only: it reads the simulation and writes nothing.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.World.Terrain;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class PaintedBuilding : MonoBehaviour
    {
        public PaintedBuildingModel model;
        public MeshRenderer body, flames;

        private const float LookEvery = 0.15f;

        private static readonly List<PaintedBuilding> _all = new List<PaintedBuilding>();

        private EntityWorld _world;
        private EntityManager _em;
        private Entity _entity;
        private bool _bound, _real;
        private PaintedBuildingBody _shown;
        private Vector3 _stoodAt;
        private Quaternion _stoodTurned;
        private int _terrainVersion = int.MinValue;
        private bool _unseen = true;                        // nobody has looked at it lately: it is as it is, not becoming so
        private float _nextLook;
        private float _raising, _raised;                    // it goes up by itself: in so many seconds, for so many already

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => _all.Clear();

        private void Awake()
        {
            if (Application.isPlaying && model != null) _shown = new PaintedBuildingBody(transform, model, body, flames);
        }

        private void OnEnable()
        {
            _all.Add(this);
            _unseen = true;
        }

        private void OnDisable() => _all.Remove(this);

        private void OnDestroy() => _shown?.Destroy();

        /// <summary>What a view shows of a building is painted, and has its own dust, smoke and collapse (BuildingEffectSystem). The
        /// piece of a wall is a child of its view, and the view of a wall's cell shows nothing itself (PaintedWallRun).</summary>
        public static bool Shows(Entity building, GameObject view)
            => view.TryGetComponent<PaintedBuilding>(out _) || PaintedWallRun.Shows(building) || view.GetComponentInChildren<PaintedBuilding>() != null;

        /// <summary>A painted building or its site stands right there.</summary>
        public static bool StandsAt(Vector3 place)
        {
            foreach (var b in _all)
                if (b._bound && b._real && b._shown != null && Off(b, place) < PaintedRemains.SamePlace) return true;
            return false;
        }

        /// <summary>One stands on what lies there, half so many metres wide, and is no rebuilding of it.</summary>
        public static bool StandsOn(Vector3 place, float half, string id)
        {
            foreach (var b in _all)
            {
                if (!b._bound || !b._real || b._shown == null) continue;
                float off = Off(b, place);
                if (off < half + b.model.body.bounds.extents.x - 1f && !(off < PaintedRemains.SamePlace && PaintedBuildingModel.Rebuilds(b.model.id, id))) return true;
            }
            return false;
        }

        private static float Off(PaintedBuilding b, Vector3 place)
        {
            Vector3 d = b.transform.position - place;
            return Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.z));
        }

        // ─── Construction (BuildingRiseData) ──────────────────────────────

        /// <summary>The work on it is this far, 0..1.</summary>
        public void Work(float progress)
        {
            if (_shown == null || _raising > 0f || (progress >= 1f && !_shown.IsSite)) return;
            _shown.Build(progress, _unseen && _shown.IsSite);
        }

        /// <summary>The work is done.</summary>
        public void Done() { if (_raising <= 0f) _shown?.Finish(); }

        /// <summary>It was put there finished, and nobody works on it: a Litharch's ward (WardPulseVfx). It goes up by itself in so many
        /// seconds; to the simulation it stands already.</summary>
        public void Raise(float seconds)
        {
            if (_shown == null || _raising > 0f || _shown.Rises) return;
            _raising = Mathf.Max(0.1f, seconds);
            _raised = 0f;
            _shown.Build(0f, true);
        }

        /// <summary>It goes up, or the last of it still lands.</summary>
        public bool Rises => _shown != null && _shown.Rises;

        /// <summary>The leaves of a gate are so far open, 0..1 (WallGateDoors). What opens on a ward's crystal is moved in the same way.</summary>
        public void Doors(float open) => _shown?.Doors(open);

        /// <summary>Light goes through its crystals (PaintedBuildingBody.Beat).</summary>
        public void Beat(Vector4 beat) => _shown?.Beat(beat);

        /// <summary>Somebody else has shown it going up so far: the wall it was put into (PaintedWallRun). It goes on from there.</summary>
        public void Adopt(PaintedBuildingBody shown, MeshRenderer itsBody, MeshRenderer itsFlames)
        {
            _shown?.Destroy();
            if (body != null) Destroy(body.gameObject);
            if (flames != null) Destroy(flames.gameObject);
            body = itsBody;
            flames = itsFlames;
            _shown = shown;
            _shown.MoveTo(transform);
            _shown.Stand();
            _shown.Finish();
        }

        // ─── Every frame ──────────────────────────────────────────────────

        private void LateUpdate()
        {
            if (_shown == null || (!_bound && !Bind()) || !_real) return;
            if (!_world.IsCreated || !_em.Exists(_entity)) return;
            if (LastSeenBuildings.IsFrozen(_entity)) { _unseen = true; _raised = _raising; return; }

            if (transform.position != _stoodAt || transform.rotation != _stoodTurned || _terrainVersion != TerrainUtility.TerrainVersion)
            {
                _stoodAt = transform.position;
                _stoodTurned = transform.rotation;
                _terrainVersion = TerrainUtility.TerrainVersion;
                _shown.Stand();
            }
            if (_em.HasComponent<BuildingCollapseState>(_entity))
            {
                if (Replaced()) return;                     // the new one falls
                PaintedRemains.Of(_shown, transform);
                _shown = null;
                return;
            }
            Look();
            if (_raising > 0f)
            {
                _raised += Time.deltaTime;
                if (_raised < _raising) _shown.Build(_raised / _raising, false);
                else { _raising = 0f; _shown.Finish(); }
            }
            _shown.Tick(Time.deltaTime, true);
            _unseen = false;
        }

        /// <summary>Which building this is the view of. False while nobody has said so (a ghost never does).</summary>
        private bool Bind()
        {
            var link = GetComponentInParent<EntityReference>();
            _world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (link == null || link.Entity == Entity.Null || _world == null || !_world.IsCreated) return false;
            _em = _world.EntityManager;
            _entity = link.Entity;
            if (!_em.Exists(_entity)) return false;
            _bound = true;
            _real = !_em.HasComponent<PlannedBuilding>(_entity);
            return true;
        }

        /// <summary>A level-up has just put another view in its place: it stays as it is, and goes with the wave.</summary>
        private bool Replaced()
        {
            var views = EntityViewManager.Instance;
            return views != null && views.TryGetView(_entity, out var current) && current != null && !transform.IsChildOf(current.transform);
        }

        /// <summary>How badly it is hurt, and which walls end at it. Health moves in hits, so this looks a few times a second.</summary>
        private void Look()
        {
            if (Time.time < _nextLook && !_unseen) return;
            _nextLook = Time.time + LookEvery;
            if (Replaced()) return;
            if (_em.HasComponent<WallHubTag>(_entity)) _shown.Gaps(PaintedWallGaps.OfHub(_em, _entity, transform));
            if (_em.HasComponent<RitualHall>(_entity)) _shown.Path(_em.GetComponentData<RitualHall>(_entity).Path);
            if (_shown.IsSite || !_em.HasComponent<Health>(_entity)) return;
            var health = _em.GetComponentData<Health>(_entity);
            if (health.Max > 0) _shown.Hurt((float)health.Value / health.Max, _unseen);
        }
    }
}
