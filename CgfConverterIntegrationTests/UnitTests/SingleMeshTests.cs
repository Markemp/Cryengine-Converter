using CgfConverter;
using CgfConverter.CryEngineCore;
using CgfConverter.Renderers.USD;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class SingleMeshTests
{
    private static readonly Matrix4x4 Offset = Matrix4x4.CreateRotationZ(1) * Matrix4x4.CreateTranslation(72, -413, 0);

    [TestMethod]
    public void TheOnlyMesh_LosesItsOffset_AndTheRestStayPut()
    {
        // MWO's forestcolony_rock_face_d.cgf: a helper holding the one mesh, which holds an occluder and a collision shape
        var root = Helper("root", Matrix4x4.CreateTranslation(0, 0, 5));
        var rock = Mesh("fc_rock_face_d", Offset with { M44 = 0 }, root);
        var occluder = Mesh("$occlusion", Matrix4x4.CreateTranslation(1, 0, 0), rock);
        var proxy = Mesh("$physics_proxy_1", Matrix4x4.Identity, rock);
        var before = new[] { root, occluder, proxy }.Select(UsdRenderer.NodeWorldTransform).ToList();

        SingleMesh.DropOffset([root, rock, occluder, proxy]);

        AssertSame(Matrix4x4.Identity, UsdRenderer.NodeWorldTransform(rock));
        foreach (var (expected, node) in before.Zip([root, occluder, proxy]))
            AssertSame(expected, UsdRenderer.NodeWorldTransform(node));
    }

    [TestMethod]
    public void SeveralMeshes_KeepTheirOffsets()
    {
        var root = Helper("root", Matrix4x4.Identity);
        var (first, second) = (Mesh("base", Offset, root), Mesh("part1", Matrix4x4.Identity, root));

        SingleMesh.DropOffset([root, first, second]);

        Assert.AreEqual(Offset, first.Transform);
    }

    [TestMethod]
    public void AMeshWithJoints_KeepsItsOffset()
    {
        var wall = Mesh("wall", Offset, null);

        SingleMesh.DropOffset([wall, Helper("$joint01", Matrix4x4.Identity)]);

        Assert.AreEqual(Offset, wall.Transform);
    }

    private static int _id;

    private static ChunkNode_823 Helper(string name, Matrix4x4 transform) =>
        new() { ID = ++_id, Name = name, ParentNodeID = ~0, Transform = transform, ChunkHelper = new ChunkHelper_744() };

    private static ChunkNode_823 Mesh(string name, Matrix4x4 transform, ChunkNode? parent)
    {
        var node = new ChunkNode_823 { ID = ++_id, Name = name, ParentNodeID = ~0, Transform = transform, MeshData = new ChunkMesh_802() };
        if (parent is not null)
        {
            node.ParentNode = parent;
            parent.Children.Add(node);
        }
        return node;
    }

    private static void AssertSame(Matrix4x4 expected, Matrix4x4 actual)
    {
        for (var row = 0; row < 4; row++)
            for (var column = 0; column < 4; column++)
                Assert.AreEqual(expected[row, column], actual[row, column], 1e-3f, $"row {row}, column {column}");
    }
}
