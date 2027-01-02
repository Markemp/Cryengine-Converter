using CgfConverter.Models.Structs;
using CgfConverter.Renderers;
using CgfConverter.Renderers.USD.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class BodyZoneTests
{
    private static MeshSubset Subset(uint zone, int faces) => new() { NodeParentIndex = zone, NumIndices = faces * 3 };

    [TestMethod]
    public void EachFaceHasItsSubsetsZone() =>
        CollectionAssert.AreEqual(new[] { 15, 15, 3, 15 },
            RendererUtilities.FaceZones([Subset(15, 2), Subset(3, 1), Subset(15, 1)]));

    [TestMethod]
    public void AMeshInOnePieceHasNoZones() =>
        Assert.IsNull(RendererUtilities.FaceZones([Subset(0, 2), Subset(0, 1)]));

    [TestMethod]
    public void ZonesAreWrittenPerFace()
    {
        var text = new UsdIntList("primvars:zone", [1, 2], "uniform").Serialize(0);

        StringAssert.Contains(text, "int[] primvars:zone = [1, 2] (");
        StringAssert.Contains(text, "interpolation = \"uniform\"");
    }
}
