using System;
using System.IO;
using System.Numerics;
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

    [TestMethod]
    public void UnpackVertex_PackedVertex_IsScaledToTheBox()
    {
        // Star Citizen packs VertsUVs vertices into -1..1 of the mesh's bounding box
        var vertex = RendererUtilities.UnpackVertex(new(0.5f, -1, 1), true, new(6, 12, 2), new(0, 3, 1));

        Assert.AreEqual(new Vector3(3, -9, 3), vertex);
    }

    [TestMethod]
    public void UnpackVertex_VertexInUnits_IsKept()
    {
        // KCD2 stores them in metres: a house's merged mesh came out 6-12 times too large
        var vertex = RendererUtilities.UnpackVertex(new(5.2f, -11, 17), false, new(6, 12, 2), new(0, 3, 1));

        Assert.AreEqual(new Vector3(5.2f, -11, 17), vertex);
    }
}
