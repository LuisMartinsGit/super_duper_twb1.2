// PresentationSpawnSystem.ViewRebuild.cs
// A unit that became another unit in place (an Age 0 unit at age-up,
// AgeUpUnitSwap - decision 121) keeps its entity, so nothing would ever give
// it the new unit's model. The simulation asks for a rebuild; the old view
// dissolves into the new one on the next presentation frame, in the faction's
// colour, like a building's level change. Presentation only.

using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using TheWaningBorder.Rendering;
using TheWaningBorder.Bootstrap;
using TheWaningBorder.Core;

public partial class PresentationSpawnSystem
{
    private static readonly List<Entity> _pendingRebuilds = new();
    private const float RebuildDissolveSeconds = 2f;

    /// <summary>Rebuild <paramref name="entity"/>'s view from its current
    /// PresentationId. Safe to call from the simulation: it touches no GameObject.</summary>
    public static void RequestViewRebuild(Entity entity)
    {
        if (!_pendingRebuilds.Contains(entity)) _pendingRebuilds.Add(entity);
    }

    private void DrainViewRebuilds()
    {
        if (_pendingRebuilds.Count == 0 || EntityViewManager.Instance == null) return;
        for (int i = 0; i < _pendingRebuilds.Count; i++)
        {
            var entity = _pendingRebuilds[i];
            if (!_em.Exists(entity) || !_em.HasComponent<PresentationId>(entity)
                || !_em.HasComponent<LocalTransform>(entity)) continue;
            // No view yet: the normal spawn pass will draw the new unit.
            if (!EntityViewManager.Instance.TryGetView(entity, out var old) || old == null) continue;

            EntityViewManager.Instance.UnregisterView(entity);
            _spawnedEntities.Remove(entity);
            _viewSync.Remove(entity);
            var fresh = SpawnVisual(entity, _em.GetComponentData<PresentationId>(entity).Id,
                _em.GetComponentData<LocalTransform>(entity));
            if (fresh == null) { Destroy(old); continue; }
            fresh.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation);
            EntityViewManager.Instance.RegisterView(entity, fresh);
            _spawnedEntities.Add(entity);
            // The old model stops answering clicks and following the unit.
            foreach (var c in old.GetComponentsInChildren<Collider>()) c.enabled = false;
            Color edge = _em.HasComponent<FactionTag>(entity)
                ? FactionColors.Get(_em.GetComponentData<FactionTag>(entity).Value) : Color.white;
            TheWaningBorder.Rendering.BuildingDissolveTransition.Begin(old, fresh, RebuildDissolveSeconds, edge);
        }
        _pendingRebuilds.Clear();
    }
}
