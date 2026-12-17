using System.Numerics;
using CgfConverter.CryEngineCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// CryEngine shades from the tangent stream: normal = cross(tangent, bitangent) * sign(tangent.w).
/// MWO's separate normals stream can be stale, so normals come from the tangents when they exist.
/// </summary>
[TestClass]
[TestCategory("unit")]
public class TangentNormalTests
{
    private const float Delta = 1e-5f;

    private static void AssertVector(Vector3 expected, Vector3 actual)
    {
        Assert.AreEqual(expected.X, actual.X, Delta);
        Assert.AreEqual(expected.Y, actual.Y, Delta);
        Assert.AreEqual(expected.Z, actual.Z, Delta);
    }

    [TestMethod]
    public void NormalFromTangents_RightHanded_IsCrossProduct() =>
        AssertVector(Vector3.UnitZ, ChunkDataStream.NormalFromTangents(new(1, 0, 0, 1), new(0, 1, 0, 1)));

    [TestMethod]
    public void NormalFromTangents_MirroredUv_FlipsWithTangentW() =>
        AssertVector(-Vector3.UnitZ, ChunkDataStream.NormalFromTangents(new(1, 0, 0, -1), new(0, 1, 0, -1)));

    [TestMethod]
    public void NormalFromTangents_RavenVentFrame_MatchesItsNormalsStream() =>
        // rvn_left_torso_2x4x_vent.cga vertex 0: its normals stream says (0, 1, 0).
        AssertVector(Vector3.UnitY, ChunkDataStream.NormalFromTangents(new(-1, 0, 0, -1), new(0, 0, -1, -1)));

    [TestMethod]
    public void NormalFromTangents_ShortSnormVectors_GiveUnitLength() =>
        AssertVector(Vector3.UnitZ, ChunkDataStream.NormalFromTangents(new(0.5f, 0, 0, 1), new(0, 0.9999695f, 0, 1)));

    [TestMethod]
    public void NormalFromTangents_ParallelTangents_IsZero() =>
        AssertVector(Vector3.Zero, ChunkDataStream.NormalFromTangents(new(1, 0, 0, 1), new(1, 0, 0, 1)));
}
