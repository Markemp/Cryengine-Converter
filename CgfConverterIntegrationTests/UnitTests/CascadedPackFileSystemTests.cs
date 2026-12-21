using System;
using System.IO;
using System.Threading.Tasks;
using CgfConverter.PackFileSystem;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class CascadedPackFileSystemTests
{
    private string _tempDir = null!;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CascadedPackFileSystemTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [TestMethod]
    public void Exists_FromManyThreads_FindsEveryFile()
    {
        // Models are converted in parallel and all look their files up through one file system.
        const int count = 2000;
        for (var i = 0; i < count; i++)
            File.WriteAllBytes(Path.Combine(_tempDir, $"file_{i}.mtl"), []);
        var fs = new CascadedPackFileSystem();
        fs.Add(new RealFileSystem(_tempDir));

        for (var round = 0; round < 5; round++)
            Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = 16 },
                i => Assert.IsTrue(fs.Exists($"file_{i}.mtl")));
    }
}
