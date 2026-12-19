using System;
using System.IO;
using CgfConverter;
using CgfConverter.Renderers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

[TestClass]
[TestCategory("unit")]
public class RendererUtilitiesTests
{
    private string _tempDir = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "RendererUtilitiesTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    private Args ArgsFor(params string[] options)
    {
        var model = Path.Combine(_tempDir, "model.cgf");
        File.WriteAllText(model, "");
        var handler = new ArgsHandler();
        Assert.AreEqual(0, handler.ProcessArgs([model, "-outputdir", _tempDir, .. options]));
        return handler.Args;
    }

    [TestMethod]
    [DataRow("food.chr", "food.chr.usda")]
    [DataRow("food.skin", "food.skin.usda")]
    [DataRow("FOOD.CHR", "FOOD.CHR.usda")]
    [DataRow("food.cgf", "food.usda")]
    [DataRow("food.cga", "food.usda")]
    public void FormatOutputFileName_KeepExtension_KeepsSkinnedModelsExtensions(string input, string expected)
    {
        // A .chr or .skin often shares its name with a .cgf (Star Citizen's food_grub_1_a): keep them apart
        var output = ArgsFor("-keepext").FormatOutputFileName(".usda", Path.Combine("objects", input));

        Assert.AreEqual(expected, output.Name);
    }

    [TestMethod]
    public void FormatOutputFileName_WithoutKeepExtension_DropsTheExtension()
    {
        var output = ArgsFor().FormatOutputFileName(".usda", Path.Combine("objects", "food.chr"));

        Assert.AreEqual("food.usda", output.Name);
    }
}
