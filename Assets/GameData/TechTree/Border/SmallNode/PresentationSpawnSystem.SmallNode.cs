// PresentationSpawnSystem.SmallNode.cs
// A node of the curse as a view: the resource node it grew on, taken
// (CursedNodeVisual.cs says how that looks). It shares its presentation id with the
// veilstone outcropping, whose partial comes here first and keeps the purple gem of
// before for a project without the art.

using UnityEngine;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Rendering;

public partial class PresentationSpawnSystem
{
    /// <summary>The view of a curse node, or null when its art is missing.</summary>
    private GameObject CreateCursedNode(Vector3 center, Entity entity)
    {
        // Saved with the match and equal on every client; entity.Index is neither.
        int id = _em.HasComponent<NetworkedEntity>(entity) ? _em.GetComponentData<NetworkedEntity>(entity).NetworkId : entity.Index;
        var node = CursedNodeVisual.Spawn(center, id);
        if (node == null) return null;
        var root = node.gameObject;
        root.name = $"CursedNode_{entity.Index}";

        // SyncTransforms gives the view the entity's scale, which sized the gem of
        // before. These are in true metres: it is taken back out.
        root.AddComponent<ProceduralScaleTag>().BaseScale = 1f / CellColliderScaleFor(entity, 1f);

        // Takes the view over when the entity is gone (CleanupDestroyedEntities).
        root.AddComponent<VeilstoneOutcroppingCrystalAnimator>();
        root.AddComponent<EntityReference>().Entity = entity;
        return root;
    }
}
