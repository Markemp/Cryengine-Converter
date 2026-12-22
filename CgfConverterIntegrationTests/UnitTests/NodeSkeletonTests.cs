using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CgfConverter;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class NodeSkeletonTests
{
    // Node transforms are row-vector matrices (translation in the last row), as the USD writer uses them.
    private static readonly Matrix4x4 Root = Matrix4x4.CreateTranslation(0, 0, 2);
    private static readonly Matrix4x4 Arm = Matrix4x4.CreateRotationZ(0.5f) * Matrix4x4.CreateTranslation(1, 0, 0);

    private static void AssertSame(Matrix4x4 expected, Matrix4x4 actual)
    {
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 4; c++)
                Assert.AreEqual(expected[r, c], actual[r, c], 1e-5f, $"[{r},{c}] {expected} vs {actual}");
    }

    [TestMethod]
    public void Bones_AreTheNodesWithTheirParents()
    {
        var bones = NodeSkeleton.Bones([("root", -1, Root), ("arm", 0, Arm), ("hand", 1, Matrix4x4.Identity)]);

        CollectionAssert.AreEqual(new[] { "root", "arm", "hand" }, bones.Select(b => b.BoneName).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, bones.Select(b => b.ObjectNodeIndex).ToArray());
        Assert.IsNull(bones[0].ParentBone);
        Assert.AreSame(bones[1], bones[2].ParentBone);
        Assert.AreEqual(0xFFFFFFFFu, bones[1].ControllerID);  // clips find parts by name
    }

    [TestMethod]
    public void Bones_BindPoseIsWorldToNode()
    {
        var bones = NodeSkeleton.Bones([("root", -1, Root), ("arm", 0, Arm)]);

        // The renderer's joint world is Transpose(Invert(BindPoseMatrix)): the node's world transform.
        Matrix4x4.Invert(bones[1].BindPoseMatrix, out var boneToWorld);
        AssertSame(Arm * Root, Matrix4x4.Transpose(boneToWorld));
    }

    [TestMethod]
    public void Bones_RestIsTheNodesOwnTransform()
    {
        var bones = NodeSkeleton.Bones([("root", -1, Root), ("arm", 0, Arm)]);

        // As UsdRenderer.GetRestTransforms computes a child's rest.
        Matrix4x4.Invert(bones[1].BindPoseMatrix, out var childToWorld);
        AssertSame(Arm, Matrix4x4.Transpose(bones[0].BindPoseMatrix * childToWorld));
    }

    [TestMethod]
    public void Bones_TakeNodesInAnyOrder()
    {
        var bones = NodeSkeleton.Bones([("arm", 1, Arm), ("root", -1, Root)]);

        Assert.AreSame(bones[1], bones[0].ParentBone);
        Matrix4x4.Invert(bones[0].BindPoseMatrix, out var boneToWorld);
        AssertSame(Arm * Root, Matrix4x4.Transpose(boneToWorld));
    }

    [TestMethod]
    public void Bones_TakeNodeMatricesWithAnEmptyLastColumn()
    {
        // Older nodes' matrices come with 0 where row-vector matrices have 1 (M44).
        var arm = Arm with { M44 = 0 };

        var bones = NodeSkeleton.Bones([("root", -1, Root with { M44 = 0 }), ("arm", 0, arm)]);

        Matrix4x4.Invert(bones[1].BindPoseMatrix, out var boneToWorld);
        AssertSame(Arm * Root, Matrix4x4.Transpose(boneToWorld));
    }
}

[TestClass]
[TestCategory("unit")]
public class NodeWorldTransformTests
{
    [TestMethod]
    public void WorldTransform_KeepsEveryParentsTranslationWhenTheLastColumnIsEmpty()
    {
        // A barrel two levels down: its world position needs both parents' translations.
        var chain = new[] { Matrix4x4.CreateTranslation(1, 0, 0), Matrix4x4.CreateTranslation(0, 2, 0), Matrix4x4.CreateTranslation(0, 0, 3) }
            .Select(m => m with { M44 = 0 }).ToList();

        Assert.AreEqual(new Vector3(1, 2, 3), CgfConverter.Renderers.USD.UsdRenderer.WorldTransform(chain).Translation);
    }

    [TestMethod]
    public void UniqueName_NumbersANameAlreadyTaken()
    {
        // Crysis 3's vtol_cutscene.cga: front_landing_gear_river's mesh and its child node share the name
        var used = new HashSet<string> { "front_landing_gear_river" };

        Assert.AreEqual("front_landing_gear_river_1", CgfConverter.Renderers.USD.UsdRenderer.UniqueName("front_landing_gear_river", used));
        Assert.AreEqual("front_landing_gear_river_2", CgfConverter.Renderers.USD.UsdRenderer.UniqueName("front_landing_gear_river", used));
        Assert.AreEqual("wheel", CgfConverter.Renderers.USD.UsdRenderer.UniqueName("wheel", used));
    }

    [TestMethod]
    public void NodeWorldTransform_OfASkinNodeKeepsItsOffset()
    {
        // Crysis 3's psycho_head.skin: vertices around zero, its node 1.63 m up (the skin's geomBindTransform)
        var node = new CgfConverter.CryEngineCore.ChunkNode_823
        {
            ParentNodeID = ~0,
            Transform = Matrix4x4.CreateTranslation(0, 0.06186f, 1.63168f) with { M44 = 0 }
        };

        Assert.AreEqual(new Vector3(0, 0.06186f, 1.63168f), CgfConverter.Renderers.USD.UsdRenderer.NodeWorldTransform(node).Translation);
    }
}
