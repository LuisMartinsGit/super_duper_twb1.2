// PaintedEngineSite.cs
// A ballista or a cannon that is put together on its platform (docs/Design/
// Art_Direction.md § 6.8). There is no such machine in the simulation yet: the first
// one goes up while its tower is finished (PaintedWallRun), every later one while its
// owner's Replace Equipment order runs (PaintedMount). Whoever knows how far that is
// says so every frame; the machine's own view takes it over the moment it is there
// (PaintedEngine). If nobody says anything any more, the work was given up, and what
// stands there goes.
//
// Presentation only.

using System.Collections.Generic;
using TheWaningBorder.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedEngineSite : MonoBehaviour
    {
        private const float Awaited = 1.2f;                 // seconds without a word

        private static readonly Dictionary<Entity, PaintedEngineSite> _all = new Dictionary<Entity, PaintedEngineSite>();

        private Entity _platform;
        private PaintedBuildingBody _shown;
        private MeshRenderer _body;
        private float _told;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => _all.Clear();

        /// <summary>The work on the machine of this platform is so far, 0..1. up: how high over the ground it stands.</summary>
        public static void Work(EntityManager em, Entity platform, in FixedString32Bytes engine, float up, float progress)
        {
            if (!_all.TryGetValue(platform, out var site) || site == null)
            {
                site = Make(em, platform, engine.ToString(), up);
                if (site == null) return;
                _all[platform] = site;
            }
            site._told = Time.time;
            site._shown?.Build(Mathf.Clamp01(progress), false);
        }

        private static PaintedEngineSite Make(EntityManager em, Entity platform, string engine, float up)
        {
            int shows = engine == EmplacedTrebuchet.Id ? EmplacedTrebuchet.PresentationID : EmplacedBallista.PresentationID;
            var pattern = TechCatalog.TryGetPrefab(shows, out var prefab) && prefab != null ? prefab.GetComponent<PaintedEngine>() : null;
            if (pattern == null || pattern.model == null || PaintedBuildingArt.Config == null) return null;
            var stands = em.GetComponentData<LocalTransform>(platform);
            var go = new GameObject("Engine Site");
            go.transform.SetPositionAndRotation((Vector3)stands.Position + Vector3.up * up, EmplacementEquipment.FacingOf(em, platform));
            var site = go.AddComponent<PaintedEngineSite>();
            site._platform = platform;
            site._body = Instantiate(pattern.body, go.transform);
            site._body.transform.localPosition = Vector3.zero;
            site._body.transform.localRotation = Quaternion.identity;
            site._shown = new PaintedBuildingBody(go.transform, pattern.model, site._body, null, true);
            if (em.HasComponent<FactionTag>(platform)) site._shown.Own(FactionColors.Get(em.GetComponentData<FactionTag>(platform).Value));
            site._shown.Build(0f, false);
            return site;
        }

        /// <summary>The finished machine's own view goes on with what stands there.</summary>
        public static bool Take(Entity platform, PaintedBuildingModel model, out PaintedBuildingBody shown, out MeshRenderer body)
        {
            shown = null;
            body = null;
            if (!_all.TryGetValue(platform, out var site) || site == null || site._shown == null || site._shown.Model != model) return false;
            shown = site._shown;
            body = site._body;
            body.transform.SetParent(null, false);
            site._shown = null;
            Destroy(site.gameObject);
            return true;
        }

        private void LateUpdate()
        {
            if (_shown == null) return;
            if (Time.time - _told > Awaited)
            {
                PaintedRemains.Of(_shown, transform);
                _shown = null;
                Destroy(gameObject);
                return;
            }
            _shown.Tick(Time.deltaTime, true);
        }

        private void OnDestroy()
        {
            _shown?.Destroy();
            if (_all.TryGetValue(_platform, out var site) && site == this) _all.Remove(_platform);
        }
    }

    /// <summary>On the view of an emplacement: while a new machine is paid for and on its way, it goes up on the platform.</summary>
    public sealed class PaintedMount : MonoBehaviour
    {
        public Entity Platform;

        private void LateUpdate()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            if (!em.Exists(Platform) || !em.HasComponent<EmplacementCrew>(Platform) || em.HasComponent<BuildingCollapseState>(Platform)) return;
            var crew = em.GetComponentData<EmplacementCrew>(Platform);
            if (crew.Restore <= 0f || crew.RestoreTime <= 0f || (crew.Engine != Entity.Null && em.Exists(crew.Engine)) || LastSeenBuildings.IsFrozen(Platform)) return;
            PaintedEngineSite.Work(em, Platform, crew.EngineId, crew.MountHeight, 1f - crew.Restore / crew.RestoreTime);
        }
    }
}
