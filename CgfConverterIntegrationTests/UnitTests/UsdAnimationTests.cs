using System;
using System.Linq;
using System.Numerics;
using CgfConverter.CryEngineCore;
using CgfConverter.Renderers.USD;
using CgfConverter.Renderers.USD.Attributes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class UsdAnimationTests
{
    private static readonly Vector3 RestT = new(1, 2, 3);
    private static readonly Quaternion RestQ = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
    private static readonly Quaternion DeltaQ = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.3f);

    private static void AssertSameRotation(Quaternion expected, Quaternion actual) =>
        Assert.AreEqual(1f, MathF.Abs(Quaternion.Dot(expected, actual)), 1e-5f, $"{expected} vs {actual}");

    [TestMethod]
    public void AdditiveRotation_IsDeltaAppliedOnRest_AsTheEngineDoes()
    {
        var (_, q) = UsdRenderer.BakeAdditive(RestT, RestQ, null, DeltaQ);
        AssertSameRotation(DeltaQ * RestQ, q);
    }

    [TestMethod]
    public void AdditiveJointWithoutRotationTrack_StaysAtRestRotation()
    {
        var (_, q) = UsdRenderer.BakeAdditive(RestT, RestQ, new Vector3(0, 0, 0.5f), null);
        AssertSameRotation(RestQ, q);
    }

    [TestMethod]
    public void AdditiveTranslation_IsRestPlusDelta_OrRestWithoutATrack()
    {
        Assert.AreEqual(new Vector3(1, 2, 3.5f), UsdRenderer.BakeAdditive(RestT, RestQ, new Vector3(0, 0, 0.5f), null).translation);
        Assert.AreEqual(RestT, UsdRenderer.BakeAdditive(RestT, RestQ, null, DeltaQ).translation);
    }

    [TestMethod]
    public void VectorAndQuaternionAttributes_SerializeAsFloat3AndQuatf()
    {
        Assert.AreEqual("uniform float3 cryengine:startPosition = (1, 2.5, -3)",
            new UsdAttribute<Vector3>("cryengine:startPosition", new Vector3(1, 2.5f, -3), true).Serialize(0));
        // USD quatf is (w, x, y, z)
        Assert.AreEqual("uniform quatf cryengine:startRotation = (0.5, 0.1, 0.2, 0.3)",
            new UsdAttribute<Quaternion>("cryengine:startRotation", new Quaternion(0.1f, 0.2f, 0.3f, 0.5f), true).Serialize(0));
    }

    [TestMethod]
    public void MotionAttributes_RecordAdditiveFlagAndMotionParams()
    {
        var mp = new ChunkController_905.MotionParams905
        {
            AssetFlags = ChunkController_905.AssetFlags.Additive | ChunkController_905.AssetFlags.Cycle,
            MoveSpeed = 4.25f,
            Distance = 8.5f,
            StartLocationQ = new Quaternion(0, 0, -0.7071068f, 0.7071068f),
            EndLocationV = new Vector3(0.1f, 8.5f, 0),
        };
        var lines = UsdRenderer.MotionAttributes(mp).Select(a => a.Serialize(0).Trim()).ToList();

        CollectionAssert.Contains(lines, "uniform bool cryengine:additive = 1");
        CollectionAssert.Contains(lines, "uniform float cryengine:moveSpeed = 4.25");
        CollectionAssert.Contains(lines, "uniform float cryengine:distance = 8.5");
        CollectionAssert.Contains(lines, "uniform quatf cryengine:startRotation = (0.7071068, 0, 0, -0.7071068)");
        CollectionAssert.Contains(lines, "uniform float3 cryengine:endPosition = (0.1, 8.5, 0)");
    }

    [TestMethod]
    public void MotionAttributes_NonAdditiveClipIsMarkedFalse()
    {
        var mp = new ChunkController_905.MotionParams905 { AssetFlags = ChunkController_905.AssetFlags.Cycle };
        CollectionAssert.Contains(UsdRenderer.MotionAttributes(mp).Select(a => a.Serialize(0).Trim()).ToList(),
            "uniform bool cryengine:additive = 0");
    }
}
