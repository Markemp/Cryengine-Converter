using CgfConverter.CryEngineCore;
using CgfConverter.Renderers.USD;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace CgfConverter;

/// <summary>
/// The engine loads a .cgf with one mesh as that mesh alone, in its own space: where its node stands in the
/// file, often left over from the artist's scene, is never used (CStatObj::LoadCGF_Int). Checked against the
/// boxes MWO's and Crysis 3's levels keep of every brush.
/// </summary>
internal static class SingleMesh
{
    /// <summary>Puts a .cgf's only mesh at the origin; every other node stays where it stands.</summary>
    internal static void DropOffset(IReadOnlyList<ChunkNode> nodes)
    {
        var meshes = nodes.Where(IsMesh).Take(2).ToList();
        if (meshes.Count != 1 || nodes.Any(n => n.Name.StartsWith("$joint", StringComparison.Ordinal)))
            return;

        var mesh = meshes[0];
        if (UsdRenderer.NodeWorldTransform(mesh) == Matrix4x4.Identity)
            return;

        var children = mesh.Children.Select(child => (child, UsdRenderer.NodeWorldTransform(child))).ToList();
        var parent = mesh.ParentNode is { } p ? UsdRenderer.NodeWorldTransform(p) : Matrix4x4.Identity;
        if (!Matrix4x4.Invert(parent, out var inverse))
            return;

        mesh.Transform = inverse;
        foreach (var (child, world) in children)
            child.Transform = world;
    }

    /// <summary>The engine takes nodes named $... and physics proxies for helpers.</summary>
    private static bool IsMesh(ChunkNode node) =>
        node.ChunkHelper is null
        && !node.Name.StartsWith('$')
        && !node.Name.Contains("PhysicsProxy", StringComparison.OrdinalIgnoreCase);
}
