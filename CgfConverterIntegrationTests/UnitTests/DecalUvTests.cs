using CgfConverter.Models.Structs;
using CgfConverter.Renderers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class DecalUvTests
{
    [TestMethod]
    [DataRow(0, 246, 159, -1 / 1024f, 1f)]        // Where the Odyssey undersuit parks what has no decal
    [DataRow(0x00, 0x02, 0xA0, 0f, 0f)]           // 0xA00 (2560), 0x200 (512)
    [DataRow(0x00, 0x04, 0xC0, 0.5f, 0.5f)]       // 0xC00 (3072), 0x400 (1024)
    [DataRow(255, 255, 255, 1535 / 1024f, 3583 / 1024f)]
    public void RedGreenAndBlueHoldTwo12BitNumbers(int r, int g, int b, float u, float v)
    {
        var uv = RendererUtilities.UnpackDecalUv(new IRGBA(r / 255f, g / 255f, b / 255f, 1));

        Assert.AreEqual(u, uv.U, 1e-6f);
        Assert.AreEqual(v, uv.V, 1e-6f);
    }
}
