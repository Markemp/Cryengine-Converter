using System.Linq;
using CgfConverter.Models.Materials;
using CgfConverter.Renderers.USD;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class UsdLayerTexturesTests
{
    [TestMethod]
    public void LayerTextures_AreEveryLayersFilesWhateverTheirMap()
    {
        // HardSurface draws from all its layers (Primary, Wear...) and their blend and detail maps,
        // though only the Primary's mapped textures go into the USD: -ut must combine them all.
        var material = new Material
        {
            MatLayers = new MatLayers { Layers = [new Layer { Path = "base.mtl" }, new Layer { Path = "wear.mtl" }] },
            SubMaterials =
            [
                new Material { Textures = [new Texture { MapString = "TexSlot1", File = "base_diff.tif" },
                                           new Texture { MapString = "TexSlot8", File = "base_blend.tif" }] },
                new Material { Textures = [new Texture { MapString = "TexSlot1", File = "wear_diff.tif" }] },
                null!,
            ],
        };

        CollectionAssert.AreEqual(new[] { "base_diff.tif", "base_blend.tif", "wear_diff.tif" },
                                  UsdRenderer.LayerTextures(material).ToArray());
    }

    [TestMethod]
    public void LayerTextures_NoneWithoutLayers()
    {
        var material = new Material { SubMaterials = [new Material { Textures = [new Texture { File = "x.tif" }] }] };

        Assert.AreEqual(0, UsdRenderer.LayerTextures(material).Count());
    }
}
