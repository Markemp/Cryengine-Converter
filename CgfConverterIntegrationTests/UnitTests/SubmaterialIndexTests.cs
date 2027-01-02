using CgfConverter.Models.Materials;
using CgfConverter.Renderers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class SubmaterialIndexTests
{
    [TestMethod]
    public void AMtlWithoutSubmaterialsIsTheMaterialOfEveryIndex()
    {
        // Star Citizen's parr_t1_brows_material.mtl is one material; his eyebrows ask for number 7
        var material = new Material();
        material.SubMaterials = [material];  // As MaterialUtilities reads it

        Assert.AreEqual(0, RendererUtilities.SubmaterialIndex(material, 7));
    }

    [TestMethod]
    public void OtherwiseTheIndexStands()
    {
        var material = new Material { SubMaterials = [new Material()] };

        Assert.AreEqual(0, RendererUtilities.SubmaterialIndex(material, 0));
        Assert.AreEqual(7, RendererUtilities.SubmaterialIndex(material, 7));
        Assert.AreEqual(7, RendererUtilities.SubmaterialIndex(null, 7));
    }
}
