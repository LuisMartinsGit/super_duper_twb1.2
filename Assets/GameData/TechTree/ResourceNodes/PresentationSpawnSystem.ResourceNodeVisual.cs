// PresentationSpawnSystem.ResourceNodeVisual.cs
// The painted resource nodes as views (ResourceNodeVisual.cs says how they look).
// Supplies, iron and veilstone all come through here; each kind's own partial keeps
// what it drew before, for a project without the art. The curse's nodes are not
// resource nodes but what became of them (PresentationSpawnSystem.SmallNode.cs), and
// its wells keep the purple gem.

using UnityEngine;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Rendering;

public partial class PresentationSpawnSystem
{
    /// <summary>The painted view of a node, or null when its art is missing.</summary>
    private GameObject CreatePaintedNode(NodeKind kind, Vector3 center, Entity entity)
    {
        // Saved with the match and equal on every client; entity.Index is neither.
        int id = _em.HasComponent<NetworkedEntity>(entity) ? _em.GetComponentData<NetworkedEntity>(entity).NetworkId : entity.Index;
        var node = ResourceNodeVisual.Spawn(kind, center, id);
        if (node == null) return null;
        var root = node.gameObject;
        root.name = $"{kind}_{entity.Index}";

        // SyncTransforms gives the view the entity's scale, which sized the models of
        // before. These are in true metres: it is taken back out.
        root.AddComponent<ProceduralScaleTag>().BaseScale = 1f / CellColliderScaleFor(entity, 1f);

        // Takes the view over when the node is spent (CleanupDestroyedEntities).
        root.AddComponent<VeilstoneOutcroppingCrystalAnimator>();

        // Supplies are ground to build on: nothing to click.
        if (kind != NodeKind.Supplies)
        {
            FitCellBoxCollider(root, 1f, cellsAcross: BuildGrid.ResourceNodeCells);
            root.AddComponent<EntityReference>().Entity = entity;
        }
        return root;
    }
}
