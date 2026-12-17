using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// cryengine:mtl paths are relative to the game directory, the same whether the
/// file is loose or in a pack file; absolute only when there's no game directory
/// or the file lies outside it.
/// </summary>
[TestClass]
[TestCategory("unit")]
public class GameRelativePathTests
{
    private static readonly string GameDir = Path.Combine(Path.GetTempPath(), "game");
    private static string Slashed(string path) => path.Replace('\\', '/');

    [TestMethod]
    public void RelativePath_IsKeptRelativeToTheGameDir() =>
        Assert.AreEqual("Objects/mechs/raven/raven_body.mtl",
            CgfConverter.CryEngine.GameRelativePath(@"Objects\mechs\raven\raven_body.mtl", GameDir));

    [TestMethod]
    public void AbsolutePathInsideTheGameDir_BecomesRelative() =>
        Assert.AreEqual("Objects/mechs/raven/raven_body.mtl",
            CgfConverter.CryEngine.GameRelativePath(Path.Combine(GameDir, "Objects", "mechs", "raven", "raven_body.mtl"), GameDir));

    [TestMethod]
    public void GameDirWithTrailingSeparator_Works() =>
        Assert.AreEqual("Objects/crate.mtl",
            CgfConverter.CryEngine.GameRelativePath(Path.Combine(GameDir, "Objects", "crate.mtl"), GameDir + Path.DirectorySeparatorChar));

    [TestMethod]
    public void PathOutsideTheGameDir_StaysAbsolute()
    {
        var outside = Path.Combine(Path.GetTempPath(), "elsewhere", "crate.mtl");
        Assert.AreEqual(Slashed(outside), CgfConverter.CryEngine.GameRelativePath(outside, GameDir));
    }

    [TestMethod]
    public void NoGameDir_GivesTheAbsolutePath()
    {
        var file = Path.Combine(Path.GetTempPath(), "crate.mtl");
        Assert.AreEqual(Slashed(file), CgfConverter.CryEngine.GameRelativePath(file, null));
    }
}
