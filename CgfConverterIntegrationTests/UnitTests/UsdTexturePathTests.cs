using System;
using System.IO;
using System.Linq;
using CgfConverter.Renderers.USD;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static Extensions.FileHandlingExtensions;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class UsdTexturePathTests
{
    private string _tempDir = null!;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "UsdTexturePathTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [TestMethod]
    public void TextureFile_SplitWithHeaderInDds0_IsTheCombinedDds()
    {
        // Crysis 3 ships no bare .dds: the header is in .dds.0, so the texture resolves to .dds.1.
        // With -ut the USD must name the .dds the combiner writes, not the raw mip file.
        var dds = WriteSplitDds("barrel_a.dds");

        Assert.AreEqual(dds, UsdRenderer.TextureFile(dds + ".1", unsplit: true, CombineTexture));
        Assert.IsTrue(File.Exists(dds));
    }

    [TestMethod]
    public void TextureFile_WithoutUnsplit_IsTheResolvedFile()
    {
        var dds = WriteSplitDds("crate.dds");

        Assert.AreEqual(dds + ".1", UsdRenderer.TextureFile(dds + ".1", unsplit: false, CombineTexture));
        Assert.IsFalse(File.Exists(dds));
    }

    // 32x32 BC1 with 4 mips, split as Crysis 3 does: header and the three small mips in .dds.0,
    // the largest mip in .dds.1.
    private string WriteSplitDds(string name)
    {
        var path = Path.Combine(_tempDir, name);
        using (var w = new BinaryWriter(File.Create(path + ".0")))
        {
            w.Write("DDS "u8);
            w.Write(124);
            w.Write(0x1 | 0x2 | 0x4 | 0x1000 | 0x20000);
            w.Write(32);                    // height
            w.Write(32);                    // width
            w.Write(0);
            w.Write(0);
            w.Write(4);                     // mips
            for (var i = 0; i < 11; i++) w.Write(0);
            w.Write(32);
            w.Write(0x4);
            w.Write("DXT1"u8);
            for (var i = 0; i < 5; i++) w.Write(0);
            w.Write(0x1000);
            for (var i = 0; i < 4; i++) w.Write(0);
            w.Write(new byte[21 * 8]);
        }
        File.WriteAllBytes(path + ".1", Enumerable.Repeat((byte)1, 64 * 8).ToArray());
        return path.Replace('\\', '/');
    }
}
