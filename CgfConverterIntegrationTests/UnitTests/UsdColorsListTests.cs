using CgfConverter.Models.Structs;
using CgfConverter.Renderers.USD.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class UsdColorsListTests
{
    [TestMethod]
    public void Serialize_Colours_AreWrittenInZeroToOne()
    {
        // Colours are already 0-1 when read; dividing by 255 again made them near-black.
        var usda = new UsdColorsList("displayColor", [new IRGBA(1, 0.5f, 0, 0.25f)]).Serialize(0);

        StringAssert.Contains(usda, "color3f[] primvars:displayColor = [(1, 0.5000000, 0)]");
    }

    [TestMethod]
    public void Serialize_Alpha_IsWrittenAsDisplayOpacity()
    {
        // SC's HardSurface shader keeps a mask in vertex alpha.
        var usda = new UsdColorsList("displayColor", [new IRGBA(1, 0.5f, 0, 0.25f), new IRGBA(0, 0, 0, 1)]).Serialize(0);

        StringAssert.Contains(usda, "float[] primvars:displayOpacity = [0.2500000, 1] (");
        Assert.AreEqual(2, usda.Split("interpolation = \"vertex\"").Length - 1);
    }
}
