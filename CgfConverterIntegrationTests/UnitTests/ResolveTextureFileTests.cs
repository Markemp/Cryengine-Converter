using System.Collections.Generic;
using System.IO;
using CgfConverter.PackFileSystem;
using Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// Texture paths resolve against the game folder (-gamedir), never the working directory: the
/// importer runs the converter from Blender's, where -ut would try to combine files.
/// </summary>
[TestClass]
[TestCategory("unit")]
public class ResolveTextureFileTests
{
    private string _game = null!;

    [TestInitialize]
    public void Setup()
    {
        _game = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(Path.Combine(_game, "textures"));
        File.WriteAllText(Path.Combine(_game, "textures", "loose.dds"), "");
    }

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_game, true);

    private string Resolve(string file) =>
        FileHandlingExtensions.ResolveTextureFile(file, new RealFileSystem(_game), new List<string> { _game });

    private string InGame(string path) => Path.Combine(_game, path).Replace('\\', '/');

    // SC's EngineAssets aren't in the extracted Data folder.
    [TestMethod]
    public void MissingTexture_ResolvesInTheGameFolder() =>
        Assert.AreEqual(InGame("EngineAssets/Textures/ScreenInterference/pixel_layout_crt.dds"),
            Resolve("EngineAssets/Textures/ScreenInterference/pixel_layout_crt.tif"));

    // Found only by its file name under textures/ (a fallback search), still in the game folder.
    [TestMethod]
    public void TextureFoundByFileName_ResolvesInTheGameFolder() =>
        Assert.AreEqual(InGame("textures/loose.dds"), Resolve("objects/gone/loose.tif"));

    // Models share textures: 100 Carrack models asked to combine 117 textures 16,360 times, each
    // call reading the whole file twice. A run combines each texture once.
    [TestMethod]
    public void ATextureIsCombinedOncePerRun()
    {
        var texture = InGame("textures/loose.dds");
        var calls = 0;
        var combiner = FileHandlingExtensions.Combiner;
        FileHandlingExtensions.Combiner = path => { calls++; return path; };
        try
        {
            for (var i = 0; i < 3; i++)
                Assert.AreEqual(texture, FileHandlingExtensions.CombineTexture(texture));
        }
        finally
        {
            FileHandlingExtensions.Combiner = combiner;
        }
        Assert.AreEqual(1, calls);
    }

    // -ut on a missing texture: nothing to combine, and no warning for it.
    [TestMethod]
    public void CombiningAMissingTexture_DoesNothing() =>
        Assert.AreEqual(InGame("EngineAssets/gone.dds"), FileHandlingExtensions.CombineTexture(InGame("EngineAssets/gone.dds")));
}
