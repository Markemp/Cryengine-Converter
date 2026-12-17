using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static Extensions.FileHandlingExtensions;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class CombineTextureTests
{
    private const int DataOffset = 148; // "DDS " + 124-byte header + 20-byte DX10 header
    private string _tempDir = null!;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CombineTextureTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [TestMethod]
    public void CombineTexture_SameFileFromManyThreads_CombinesItOnce()
    {
        // Models converted in parallel share textures, so -ut can combine one file from several threads.
        var path = WriteSplitDds("shared_diff.dds");

        Parallel.For(0, 16, _ => CombineTexture(path));

        // 64 + 16 + 4 + 1 blocks of 8 bytes, then the 8-byte CryEngine end marker
        Assert.AreEqual(DataOffset + 85 * 8 + 8, new FileInfo(path).Length);
    }

    // 32x32 BC1 with 4 mips: the largest mip lives in .dds.1, the three small ones follow the header.
    private string WriteSplitDds(string name)
    {
        var path = Path.Combine(_tempDir, name);
        using (var w = new BinaryWriter(File.Create(path)))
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
            w.Write("DX10"u8);
            for (var i = 0; i < 5; i++) w.Write(0);
            w.Write(0x1000);
            for (var i = 0; i < 4; i++) w.Write(0);
            w.Write(71u);                   // BC1_UNORM
            w.Write(3);
            w.Write(0);
            w.Write(1);
            w.Write(0);
            w.Write(new byte[21 * 8]);
        }
        File.WriteAllBytes(path + ".1", Enumerable.Repeat((byte)1, 64 * 8).ToArray());
        return path;
    }
}
