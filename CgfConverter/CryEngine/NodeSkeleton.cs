using CgfConverter.CryEngineCore;
using CgfConverter.Models;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace CgfConverter;

/// <summary>
/// A skeleton made of a .cga's nodes, one joint per node, so its .anm clips can play: each part's mesh binds
/// wholly to its own node's joint (SC's .cga files come with such a skeleton; older ones animate the nodes).
/// </summary>
internal static class NodeSkeleton
{
    /// <summary>Skinning info whose bones are these nodes, by their order in the list.</summary>
    public static SkinningInfo FromNodes(IReadOnlyList<ChunkNode> nodes)
    {
        var index = nodes.Select((n, i) => (n, i)).ToDictionary(x => x.n, x => x.i);
        var bones = Bones(nodes.Select(n => (n.Name,
            n.ParentNode is { } p && index.TryGetValue(p, out var pi) ? pi : -1, n.Transform)).ToList());
        // The skeleton grows from the first bone (SkinningInfo.RootBone).
        return new SkinningInfo { CompiledBones = bones.OrderBy(b => b.ParentBone is null ? 0 : 1).ToList() };
    }

    /// <summary>
    /// A node's row-vector matrix with its last column (0, 0, 0, 1): older nodes' leave it empty (M44 = 0),
    /// which neither inverts nor carries a parent's translation through a product.
    /// </summary>
    public static Matrix4x4 Affine(Matrix4x4 m) => m with { M14 = 0, M24 = 0, M34 = 0, M44 = 1 };

    /// <summary>
    /// One bone per node (name, parent's index or -1, row-vector local transform). A bone's
    /// BindPoseMatrix is its node's world-to-node transform in Cryengine's column-vector convention.
    /// </summary>
    public static List<CompiledBone> Bones(IReadOnlyList<(string Name, int Parent, Matrix4x4 Local)> nodes)
    {
        bool HasParent(int i) => nodes[i].Parent >= 0 && nodes[i].Parent < nodes.Count && nodes[i].Parent != i;
        var worlds = new Matrix4x4?[nodes.Count];
        Matrix4x4 Local(int i) => Affine(nodes[i].Local);
        Matrix4x4 World(int i, int depth) => worlds[i] ??=
            HasParent(i) && depth < nodes.Count ? Local(i) * World(nodes[i].Parent, depth + 1) : Local(i);

        var bones = nodes.Select((node, i) =>
        {
            Matrix4x4.Invert(World(i, 0), out var worldToNode);
            return new CompiledBone
            {
                BoneName = node.Name,
                ControllerID = 0xFFFFFFFF,
                ObjectNodeIndex = i,
                ParentIndex = HasParent(i) ? node.Parent : -1,
                BindPoseMatrix = Matrix4x4.Transpose(worldToNode)
            };
        }).ToList();
        foreach (var bone in bones.Where(b => b.ParentIndex >= 0))
            bone.ParentBone = bones[bone.ParentIndex];
        return bones;
    }
}
