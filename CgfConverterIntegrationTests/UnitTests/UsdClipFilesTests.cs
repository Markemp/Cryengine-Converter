using CgfConverter.Renderers.USD;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgfConverterTests.UnitTests;

/// <summary>
/// A model's single clip is embedded in its .usda, but clips chosen with -animdb always get
/// their own &lt;model&gt;_anim_&lt;clip&gt;.usda: the importer converts a cutscene actor's one clip at a time,
/// and embedding it rewrote the character's model file and wrote no clip file.
/// </summary>
[TestClass]
[TestCategory("unit")]
public class UsdClipFilesTests
{
    [TestMethod]
    public void AModelsOnlyClip_IsEmbedded() => Assert.IsTrue(UsdRenderer.EmbedsClip(clipCount: 1, clipsChosen: false));

    [TestMethod]
    public void AChosenClip_GetsItsOwnFile() => Assert.IsFalse(UsdRenderer.EmbedsClip(clipCount: 1, clipsChosen: true));

    [TestMethod]
    public void SeveralClips_GetTheirOwnFiles() => Assert.IsFalse(UsdRenderer.EmbedsClip(clipCount: 2, clipsChosen: false));
}
