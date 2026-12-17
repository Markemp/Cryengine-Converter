using System.Numerics;
using CgfConverter.Renderers.USD.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class UsdNormalsListTests
{
    [TestMethod]
    public void Serialize_UnitComponents_AreWrittenAsOneAndZero()
    {
        // CleanNumbers trims 7-decimal values; 8 decimals turned 1.0 into "10" and 0.0 into "00".
        var usda = new UsdNormalsList("normals", [new Vector3(1, 0, -1)]).Serialize(0);

        StringAssert.Contains(usda, "normal3f[] normals = [(1, 0, -1)]");
    }

    [TestMethod]
    public void Serialize_FractionalComponents_KeepTheirValue()
    {
        var usda = new UsdNormalsList("normals", [new Vector3(0.5f, -0.25f, 0.9009674f)]).Serialize(0);

        StringAssert.Contains(usda, "(0.5000000, -0.2500000, 0.9009674)");
    }
}
